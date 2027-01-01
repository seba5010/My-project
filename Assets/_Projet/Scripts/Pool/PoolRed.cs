using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Network.Protocol;

namespace VillaDelChef.Pool
{
    /// <summary>
    /// Controlador de red para Pool Bola 8 (Wi-Fi / Online / en memoria para pruebas).
    /// Anfitrión = jugador 0 (saca primero); Invitado = jugador 1.
    /// Valida turnos, descarta paquetes repetidos/viejos/inválidos, corrige divergencias
    /// y maneja el reloj de 45 s, revancha mutua y caída del rival.
    /// </summary>
    public sealed class PoolRed
    {
        public const float TiempoTurnoSegundos = 45f;
        public const float IntervaloApuntaSegundos = 1f / 8f;
        public const float TimeoutEstadoRemotoSegundos = 6f;

        public readonly PoolReglas Reglas;
        public readonly int MiIndiceJugador; // 0 = anfitrión, 1 = invitado
        public bool RivalDesconectado { get; private set; }
        public float TiempoRestanteTurno { get; private set; } = TiempoTurnoSegundos;
        public bool PideRevanchaLocal { get; private set; }
        public bool PideRevanchaRemota { get; private set; }

        public float AnguloRemoto { get; private set; }
        public float EfectoXRemoto { get; private set; }
        public float EfectoYRemoto { get; private set; }
        public string TacoRemotoId { get; private set; } = "pool_taco";
        public bool HayCorreccionSuave { get; private set; }
        public readonly Vector2[] PosicionesObjetivoCorreccion = new Vector2[PoolFisica.CantidadBolas];
        public float ProgresoCorreccion { get; private set; }

        public bool SimulandoRemotoEnCurso => _simulandoRemotoEnCurso;
        public bool EsperandoEstadoRemoto => _esperandoEstadoTrasParada;
        public int CantidadTirosEnCola => _colaTirosPendientes.Count;

        private readonly Action<NetworkPacket> _enviar;
        private int _ultimoTiroProcesado = -1;
        private int _ultimoEstadoProcesado = -1;
        private float _acumuladorApunta;
        private bool _simulandoRemotoEnCurso;
        private bool _esperandoEstadoTrasParada;
        private float _tiempoEsperandoEstado;
        private PoolReglas.EstadoSincronizado _estadoPendiente;
        private readonly Queue<PoolTiroPayload> _colaTirosPendientes = new Queue<PoolTiroPayload>();

        public event Action<PoolTiroPayload> TiroRemotoRecibido;
        public event Action<string> RivalSeFueEvento;
        public event Action<int> RevanchaLista;

        public bool EsMiTurno => !RivalDesconectado && !_simulandoRemotoEnCurso && !_esperandoEstadoTrasParada &&
                                 Reglas.Estado == EstadoPartidaPool.Jugando && Reglas.TurnoActual == MiIndiceJugador;

        public PoolRed(PoolReglas reglas, bool soyAnfitrion, Action<NetworkPacket> enviar)
        {
            Reglas = reglas ?? throw new ArgumentNullException(nameof(reglas));
            MiIndiceJugador = soyAnfitrion ? 0 : 1;
            _enviar = enviar;
            ReiniciarRelojTurno();
        }

        public void ReiniciarRelojTurno()
        {
            TiempoRestanteTurno = TiempoTurnoSegundos;
        }

        public void ActualizarTiempo(float dt, bool bolasEnMovimiento)
        {
            if (RivalDesconectado || Reglas.Estado != EstadoPartidaPool.Jugando)
                return;

            if (_esperandoEstadoTrasParada && !bolasEnMovimiento)
            {
                _tiempoEsperandoEstado += Mathf.Max(0f, dt);
                if (_tiempoEsperandoEstado >= TimeoutEstadoRemotoSegundos)
                {
                    // Si el estado remoto no llegó en 6 s tras detenerse las bolas, usamos el resultado propio y seguimos.
                    _esperandoEstadoTrasParada = false;
                    _simulandoRemotoEnCurso = false;
                    _tiempoEsperandoEstado = 0f;
                    _estadoPendiente = null;
                    Reglas.EvaluarFinDeTiro();
                    ReiniciarRelojTurno();
                    DespacharSiguienteTiroEnCola();
                }
                return;
            }

            if (bolasEnMovimiento || _simulandoRemotoEnCurso)
                return;

            TiempoRestanteTurno -= Mathf.Max(0f, dt);
            if (TiempoRestanteTurno <= 0f)
            {
                TiempoRestanteTurno = TiempoTurnoSegundos;
                if (EsMiTurno)
                {
                    Reglas.PasarTurnoPorTiempo();
                    EnviarEstadoFinal();
                }
            }
        }

        /// <summary>
        /// Notifica que las bolas terminaron de rodar en pantalla tras un tiro remoto o local.
        /// Para tiros remotos: aplica el estado pendiente si ya llegó, o espera hasta 6 s antes de evaluar localmente.
        /// </summary>
        public void NotificarBolasDetenidas()
        {
            if (_simulandoRemotoEnCurso)
            {
                if (_estadoPendiente != null)
                {
                    var est = _estadoPendiente;
                    _estadoPendiente = null;
                    _simulandoRemotoEnCurso = false;
                    _esperandoEstadoTrasParada = false;
                    _tiempoEsperandoEstado = 0f;
                    AplicarEstadoConCorreccion(est);
                    DespacharSiguienteTiroEnCola();
                }
                else
                {
                    _esperandoEstadoTrasParada = true;
                    _tiempoEsperandoEstado = 0f;
                }
                return;
            }

            Reglas.EvaluarFinDeTiro();
            if (Reglas.NumeroTiro > 0)
                EnviarEstadoFinal();
        }

        public void EnviarApuntado(float angulo, float efectoX, float efectoY, Vector2 posBlanca, bool bolaEnMano, float dt, string tacoId = null)
        {
            if (!EsMiTurno || _enviar == null) return;
            _acumuladorApunta += dt;
            if (_acumuladorApunta < IntervaloApuntaSegundos) return;
            _acumuladorApunta = 0f;

            if (!EsFinito(angulo) || !EsFinito(efectoX) || !EsFinito(efectoY)) return;

            var payload = new PoolApuntaPayload
            {
                angulo = angulo,
                efectoX = Mathf.Clamp(efectoX, -1f, 1f),
                efectoY = Mathf.Clamp(efectoY, -1f, 1f),
                blancaX = posBlanca.x,
                blancaY = posBlanca.y,
                bolaEnMano = bolaEnMano,
                tacoId = string.IsNullOrEmpty(tacoId) ? "pool_taco" : tacoId
            };
            _enviar(new NetworkPacket(NetworkPacketType.PoolApunta, "Local", payload));
        }

        public bool EnviarTiroLocal(float angulo, float fuerza, float efectoX, float efectoY, Vector2 posBlanca, bool colocoBlanca)
        {
            if (!EsMiTurno) return false;
            if (!EsFinito(angulo) || !EsFinito(fuerza) || !EsFinito(efectoX) || !EsFinito(efectoY)) return false;

            fuerza = Mathf.Clamp(fuerza, 1f, PoolFisica.FuerzaMaxima);
            efectoX = Mathf.Clamp(efectoX, -1f, 1f);
            efectoY = Mathf.Clamp(efectoY, -1f, 1f);

            if (colocoBlanca)
                Reglas.ColocarBlanca(posBlanca);

            Reglas.PrepararTiro(angulo, fuerza, efectoX, efectoY);
            _ultimoTiroProcesado = Math.Max(_ultimoTiroProcesado, Reglas.NumeroTiro);

            var payload = new PoolTiroPayload
            {
                angulo = angulo,
                fuerza = fuerza,
                efectoX = efectoX,
                efectoY = efectoY,
                blancaX = Reglas.Fisica.Posiciones[0].x,
                blancaY = Reglas.Fisica.Posiciones[0].y,
                colocoBlanca = colocoBlanca,
                numeroTiro = Reglas.NumeroTiro
            };
            _enviar?.Invoke(new NetworkPacket(NetworkPacketType.PoolTiro, "Local", payload));
            ReiniciarRelojTurno();
            return true;
        }

        public void EnviarEstadoFinal()
        {
            if (_enviar == null) return;
            var est = Reglas.ExportarEstado();
            var payload = new PoolEstadoPayload
            {
                posX = est.posX,
                posY = est.posY,
                enMesa = est.enMesa,
                turnoActual = est.turnoActual,
                grupo0 = est.grupo0,
                grupo1 = est.grupo1,
                esSaque = est.esSaque,
                bolaEnMano = est.bolaEnMano,
                estado = est.estado,
                ganador = est.ganador,
                mensajeEstado = string.Empty,
                ultimaFalta = string.Empty,
                ultimoSuceso = est.ultimoSuceso,
                actorSuceso = est.actorSuceso,
                numeroTiro = est.numeroTiro,
                metidas0 = est.metidas0,
                metidas1 = est.metidas1
            };
            _ultimoEstadoProcesado = Math.Max(_ultimoEstadoProcesado, est.numeroTiro);
            _enviar(new NetworkPacket(NetworkPacketType.PoolEstado, "Local", payload));
        }

        public void SolicitarRevancha()
        {
            if (RivalDesconectado) return;
            PideRevanchaLocal = true;
            int quienSaca = Reglas.Ganador >= 0 ? 1 - Reglas.Ganador : 0;
            _enviar?.Invoke(new NetworkPacket(NetworkPacketType.PoolOtra, "Local", new PoolOtraPayload
            {
                pideRevancha = true,
                jugadorQueSaca = quienSaca
            }));
            IntentarIniciarRevancha(quienSaca);
        }

        public void MarcarRivalDesconectado()
        {
            if (RivalDesconectado) return;
            RivalDesconectado = true;
            RivalSeFueEvento?.Invoke("El rival se desconectó. Puedes seguir contra el bot Normal.");
        }

        public bool RecibirPaquete(NetworkPacket packet, bool simularEnMemoria = false)
        {
            if (packet == null) return false;

            switch (packet.Type)
            {
                case NetworkPacketType.PoolApunta:
                {
                    if (EsMiTurno || Reglas.Estado != EstadoPartidaPool.Jugando) return false;
                    var p = packet.GetPayload<PoolApuntaPayload>();
                    if (p == null || !EsFinito(p.angulo) || !EsFinito(p.efectoX) || !EsFinito(p.efectoY)) return false;
                    AnguloRemoto = p.angulo;
                    EfectoXRemoto = Mathf.Clamp(p.efectoX, -1f, 1f);
                    EfectoYRemoto = Mathf.Clamp(p.efectoY, -1f, 1f);
                    TacoRemotoId = string.IsNullOrEmpty(p.tacoId) ? "pool_taco" : p.tacoId;
                    if (p.bolaEnMano && Reglas.BolaEnMano && EsFinito(p.blancaX) && EsFinito(p.blancaY))
                    {
                        Reglas.ColocarBlanca(new Vector2(p.blancaX, p.blancaY));
                    }
                    return true;
                }

                case NetworkPacketType.PoolTiro:
                {
                    if (Reglas.Estado != EstadoPartidaPool.Jugando) return false;
                    if (!_simulandoRemotoEnCurso && !_esperandoEstadoTrasParada && EsMiTurno) return false; // fuera de turno
                    var p = packet.GetPayload<PoolTiroPayload>();
                    if (p == null) return false;
                    if (p.numeroTiro <= _ultimoTiroProcesado) return false; // repetido o viejo
                    if (!EsFinito(p.angulo) || !EsFinito(p.fuerza) || !EsFinito(p.efectoX) || !EsFinito(p.efectoY)) return false;
                    if (p.fuerza <= 0f || p.fuerza > PoolFisica.FuerzaMaxima * 1.05f) return false;
                    if (Mathf.Abs(p.efectoX) > 1.05f || Mathf.Abs(p.efectoY) > 1.05f) return false;

                    if (!simularEnMemoria && (_simulandoRemotoEnCurso || _esperandoEstadoTrasParada || Reglas.Fisica.HayBolasEnMovimiento()))
                    {
                        // Si llega un tiro siguiente mientras las bolas aún ruedan o esperan estado, se encola en orden.
                        if (!EstaTiroEnCola(p.numeroTiro))
                            _colaTirosPendientes.Enqueue(p);
                        return true;
                    }

                    AplicarTiroRemoto(p, simularEnMemoria);
                    return true;
                }

                case NetworkPacketType.PoolEstado:
                {
                    var p = packet.GetPayload<PoolEstadoPayload>();
                    if (p == null || p.numeroTiro < _ultimoEstadoProcesado) return false;

                    var est = new PoolReglas.EstadoSincronizado
                    {
                        posX = p.posX,
                        posY = p.posY,
                        enMesa = p.enMesa,
                        turnoActual = p.turnoActual,
                        grupo0 = p.grupo0,
                        grupo1 = p.grupo1,
                        esSaque = p.esSaque,
                        bolaEnMano = p.bolaEnMano,
                        estado = p.estado,
                        ganador = p.ganador,
                        mensajeEstado = p.mensajeEstado,
                        ultimaFalta = p.ultimaFalta,
                        ultimoSuceso = p.ultimoSuceso,
                        actorSuceso = p.actorSuceso,
                        numeroTiro = p.numeroTiro,
                        metidas0 = p.metidas0,
                        metidas1 = p.metidas1
                    };

                    if (!simularEnMemoria && Reglas.Fisica.HayBolasEnMovimiento())
                    {
                        // No cortar en seco la animación: guardar para aplicar al detenerse las bolas.
                        if (_estadoPendiente == null || est.numeroTiro >= _estadoPendiente.numeroTiro)
                            _estadoPendiente = est;
                        return true;
                    }

                    _simulandoRemotoEnCurso = false;
                    _esperandoEstadoTrasParada = false;
                    _tiempoEsperandoEstado = 0f;
                    _estadoPendiente = null;

                    if (!AplicarEstadoConCorreccion(est)) return false;
                    DespacharSiguienteTiroEnCola();
                    return true;
                }

                case NetworkPacketType.PoolOtra:
                {
                    var p = packet.GetPayload<PoolOtraPayload>();
                    if (p == null || !p.pideRevancha) return false;
                    PideRevanchaRemota = true;
                    int quienSaca = Reglas.Ganador >= 0 ? 1 - Reglas.Ganador : Mathf.Clamp(p.jugadorQueSaca, 0, 1);
                    IntentarIniciarRevancha(quienSaca);
                    return true;
                }
            }

            return false;
        }

        private void IntentarIniciarRevancha(int quienSaca)
        {
            if (!PideRevanchaLocal || !PideRevanchaRemota) return;
            PideRevanchaLocal = false;
            PideRevanchaRemota = false;
            _ultimoTiroProcesado = -1;
            _ultimoEstadoProcesado = -1;
            _simulandoRemotoEnCurso = false;
            _esperandoEstadoTrasParada = false;
            _tiempoEsperandoEstado = 0f;
            _estadoPendiente = null;
            _colaTirosPendientes.Clear();
            Reglas.IniciarPartida(quienSaca, practicaLibre: false);
            ReiniciarRelojTurno();
            RevanchaLista?.Invoke(quienSaca);
        }

        private bool EstaTiroEnCola(int numeroTiro)
        {
            foreach (var item in _colaTirosPendientes)
            {
                if (item.numeroTiro == numeroTiro) return true;
            }
            return false;
        }

        private void AplicarTiroRemoto(PoolTiroPayload p, bool simularEnMemoria)
        {
            float fuerza = Mathf.Clamp(p.fuerza, 1f, PoolFisica.FuerzaMaxima);
            float ex = Mathf.Clamp(p.efectoX, -1f, 1f);
            float ey = Mathf.Clamp(p.efectoY, -1f, 1f);

            if (p.colocoBlanca)
            {
                if (!EsFinito(p.blancaX) || !EsFinito(p.blancaY)) return;
                var pos = new Vector2(p.blancaX, p.blancaY);
                if (!Reglas.Fisica.EsPosicionBlancaValida(pos))
                    pos = Reglas.Fisica.BuscarPosicionBlancaLibre(pos);
                Reglas.ColocarBlanca(pos);
            }

            _ultimoTiroProcesado = p.numeroTiro;
            ReiniciarRelojTurno();

            if (simularEnMemoria)
            {
                Reglas.EjecutarTiroCompleto(p.angulo, fuerza, ex, ey);
            }
            else
            {
                _simulandoRemotoEnCurso = true;
                _esperandoEstadoTrasParada = false;
                _tiempoEsperandoEstado = 0f;
                Reglas.PrepararTiro(p.angulo, fuerza, ex, ey);
                TiroRemotoRecibido?.Invoke(p);
            }
        }

        private bool AplicarEstadoConCorreccion(PoolReglas.EstadoSincronizado est)
        {
            var prev = new Vector2[PoolFisica.CantidadBolas];
            Array.Copy(Reglas.Fisica.Posiciones, prev, PoolFisica.CantidadBolas);

            if (!Reglas.AplicarEstado(est)) return false;
            _ultimoEstadoProcesado = est.numeroTiro;
            _ultimoTiroProcesado = Math.Max(_ultimoTiroProcesado, est.numeroTiro);

            float maxDiff = 0f;
            for (int i = 0; i < PoolFisica.CantidadBolas; i++)
            {
                PosicionesObjetivoCorreccion[i] = Reglas.Fisica.Posiciones[i];
                float d = Vector2.Distance(prev[i], Reglas.Fisica.Posiciones[i]);
                if (d > maxDiff) maxDiff = d;
            }
            if (maxDiff > 0.5f)
            {
                HayCorreccionSuave = true;
                ProgresoCorreccion = 0f;
            }
            ReiniciarRelojTurno();
            return true;
        }

        private void DespacharSiguienteTiroEnCola()
        {
            while (_colaTirosPendientes.Count > 0)
            {
                var sig = _colaTirosPendientes.Dequeue();
                if (sig.numeroTiro <= _ultimoTiroProcesado) continue;
                if (Reglas.Estado != EstadoPartidaPool.Jugando) break;
                AplicarTiroRemoto(sig, simularEnMemoria: false);
                break;
            }
        }

        private static bool EsFinito(float v) => !float.IsNaN(v) && !float.IsInfinity(v);
    }
}
