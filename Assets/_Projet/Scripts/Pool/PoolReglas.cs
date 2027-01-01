using System;
using System.Collections.Generic;
using UnityEngine;

namespace VillaDelChef.Pool
{
    public enum GrupoPool
    {
        Ninguno = 0,
        Lisas = 1,   // 1..7
        Rayadas = 2  // 9..15
    }

    public enum EstadoPartidaPool
    {
        Jugando = 0,
        Terminada = 1
    }

    public enum SucesoPool
    {
        Ninguno = 0,
        InicioPractica = 1,
        SaqueInicial = 2,
        PracticaBlanca = 3,
        PracticaAcierto = 4,
        PracticaFallo = 5,
        VictoriaOcho = 6,
        DerrotaOchoConBlanca = 7,
        DerrotaOchoAntesDeTiempo = 8,
        FaltaBlanca = 9,
        FaltaSinContacto = 10,
        FaltaOchoAntesDeTiempo = 11,
        FaltaBolaRival = 12,
        SigueTirando = 13,
        CambioTurno = 14,
        FaltaTiempo = 15
    }

    /// <summary>
    /// Reglas oficiales de Bola 8 sencilla para Villa del Chef:
    /// saque, asignación de grupos tras el saque, faltas con bola en mano,
    /// reposición de la 8 si cae en el saque y condiciones de victoria o derrota.
    /// </summary>
    public sealed class PoolReglas
    {
        public readonly PoolFisica Fisica;
        public readonly GrupoPool[] Grupos = new GrupoPool[2];
        public readonly List<int> MetidasJugador0 = new List<int>(8);
        public readonly List<int> MetidasJugador1 = new List<int>(8);

        public int TurnoActual { get; private set; }
        public bool EsSaque { get; private set; }
        public bool BolaEnMano { get; private set; }
        public bool PracticaLibre { get; private set; }
        public EstadoPartidaPool Estado { get; private set; }
        public int Ganador { get; private set; } = -1;
        public string MensajeEstado { get; private set; } = "Saca desde la cabecera.";
        public string UltimaFalta { get; private set; } = "";
        public SucesoPool UltimoSuceso { get; private set; } = SucesoPool.SaqueInicial;
        public int ActorUltimoSuceso { get; private set; }
        public int NumeroTiro { get; private set; }

        [Serializable]
        public sealed class EstadoSincronizado
        {
            public float[] posX = new float[PoolFisica.CantidadBolas];
            public float[] posY = new float[PoolFisica.CantidadBolas];
            public bool[] enMesa = new bool[PoolFisica.CantidadBolas];
            public int turnoActual;
            public int grupo0;
            public int grupo1;
            public bool esSaque;
            public bool bolaEnMano;
            public int estado;
            public int ganador;
            public string mensajeEstado;
            public string ultimaFalta;
            public int ultimoSuceso;
            public int actorSuceso;
            public int numeroTiro;
            public int[] metidas0;
            public int[] metidas1;
        }

        public PoolReglas(PoolFisica fisica = null)
        {
            Fisica = fisica ?? new PoolFisica();
        }

        public void IniciarPartida(int jugadorQueSaca = 0, bool practicaLibre = false)
        {
            PracticaLibre = practicaLibre;
            TurnoActual = Mathf.Clamp(jugadorQueSaca, 0, 1);
            Grupos[0] = GrupoPool.Ninguno;
            Grupos[1] = GrupoPool.Ninguno;
            MetidasJugador0.Clear();
            MetidasJugador1.Clear();
            EsSaque = true;
            BolaEnMano = true;
            Estado = EstadoPartidaPool.Jugando;
            Ganador = -1;
            NumeroTiro = 0;
            UltimaFalta = "";
            ActorUltimoSuceso = TurnoActual;
            UltimoSuceso = practicaLibre ? SucesoPool.InicioPractica : SucesoPool.SaqueInicial;
            MensajeEstado = FormatearEstado(dosEnAparato: false, indiceObservador: 0);

            ArmarTriangulo();
        }

        public void ArmarTriangulo()
        {
            Fisica.ResetearBolas(true);
            var m = Fisica.DatosMesa;
            float r = m.RadioBola;

            // Blanca en cabecera
            Fisica.Posiciones[0] = new Vector2(m.CabeceraX, m.CentroY);
            Fisica.EnMesa[0] = true;

            // Orden estándar de bola 8: 8 en el centro (fila 2, col 1),
            // esquinas traseras con una lisa y una rayada.
            int[] orden =
            {
                1,
                9, 2,
                3, 8, 10,
                11, 4, 12, 5,
                6, 13, 7, 14, 15
            };

            float sepX = r * 1.75f + 0.35f;
            float sepY = r * 2.02f + 0.35f;
            int idx = 0;

            for (int col = 0; col < 5; col++)
            {
                float x = m.PieX + col * sepX;
                float yInicio = m.CentroY - col * sepY * 0.5f;
                for (int fila = 0; fila <= col; fila++)
                {
                    int bola = orden[idx++];
                    Fisica.Posiciones[bola] = new Vector2(x, yInicio + fila * sepY);
                    Fisica.EnMesa[bola] = true;
                }
            }
        }

        public static GrupoPool GrupoDeBola(int bola)
        {
            if (bola >= 1 && bola <= 7) return GrupoPool.Lisas;
            if (bola >= 9 && bola <= 15) return GrupoPool.Rayadas;
            return GrupoPool.Ninguno;
        }

        public int BolasRestantesDeGrupo(GrupoPool grupo)
        {
            if (grupo == GrupoPool.Ninguno) return 7;
            int inicio = grupo == GrupoPool.Lisas ? 1 : 9;
            int fin = grupo == GrupoPool.Lisas ? 7 : 15;
            int cuenta = 0;
            for (int b = inicio; b <= fin; b++)
            {
                if (Fisica.EnMesa[b]) cuenta++;
            }
            return cuenta;
        }

        public bool PuedeTirarLaOcho(int jugador)
        {
            var g = Grupos[jugador];
            return g != GrupoPool.Ninguno && BolasRestantesDeGrupo(g) == 0;
        }

        public bool ColocarBlanca(Vector2 pos)
        {
            if (!BolaEnMano || Estado != EstadoPartidaPool.Jugando) return false;
            if (EsSaque)
            {
                var m = Fisica.DatosMesa;
                pos.x = Mathf.Clamp(pos.x, m.X0 + m.RadioBola, m.CabeceraX);
            }
            if (!Fisica.EsPosicionBlancaValida(pos)) return false;
            Fisica.Posiciones[0] = pos;
            Fisica.Velocidades[0] = Vector2.zero;
            Fisica.EnMesa[0] = true;
            return true;
        }

        public void PrepararTiro(float anguloRad, float fuerza, float efectoX = 0f, float efectoY = 0f)
        {
            if (Estado != EstadoPartidaPool.Jugando) return;
            BolaEnMano = false;
            NumeroTiro++;
            Fisica.AplicarTiro(anguloRad, fuerza, efectoX, efectoY);
        }

        public void EjecutarTiroCompleto(float anguloRad, float fuerza, float efectoX = 0f, float efectoY = 0f)
        {
            if (Estado != EstadoPartidaPool.Jugando) return;
            PrepararTiro(anguloRad, fuerza, efectoX, efectoY);
            while (Fisica.HayBolasEnMovimiento())
            {
                Fisica.Paso(registrarAudio: false);
            }
            EvaluarFinDeTiro();
        }

        public void EvaluarFinDeTiro()
        {
            if (Estado != EstadoPartidaPool.Jugando) return;

            int tirador = TurnoActual;
            int otro = 1 - tirador;
            var caidas = Fisica.BolasCaidasEnTiro;
            int primera = Fisica.PrimeraBolaTocada;

            bool cayoBlanca = false;
            bool cayoOcho = false;
            for (int i = 0; i < caidas.Count; i++)
            {
                if (caidas[i] == 0) cayoBlanca = true;
                else if (caidas[i] == 8) cayoOcho = true;
            }

            if (PracticaLibre)
            {
                if (cayoBlanca)
                {
                    Fisica.Posiciones[0] = Fisica.BuscarPosicionBlancaLibre(new Vector2(Fisica.DatosMesa.CabeceraX, Fisica.DatosMesa.CentroY));
                    Fisica.EnMesa[0] = true;
                    BolaEnMano = true;
                    UltimoSuceso = SucesoPool.PracticaBlanca;
                }
                else
                {
                    UltimoSuceso = caidas.Count > 0 ? SucesoPool.PracticaAcierto : SucesoPool.PracticaFallo;
                }
                ActorUltimoSuceso = 0;
                MensajeEstado = FormatearEstado(dosEnAparato: false, indiceObservador: 0);
                if (cayoOcho)
                {
                    ReponerBolaEnPie(8);
                }
                EsSaque = false;
                return;
            }

            bool teniaGrupo = Grupos[tirador] != GrupoPool.Ninguno;
            bool grupoLimpioAntes = PuedeTirarLaOcho(tirador);

            // Regla especial: la 8 en el saque se vuelve a poner (salvo que además caiga la blanca -> falta, sigue el juego)
            if (EsSaque && cayoOcho)
            {
                ReponerBolaEnPie(8);
                cayoOcho = false;
            }

            // Victoria o derrota por bola 8 fuera del saque
            if (cayoOcho)
            {
                if (cayoBlanca)
                {
                    Finalizar(otro, SucesoPool.DerrotaOchoConBlanca, tirador);
                    return;
                }
                if (!grupoLimpioAntes)
                {
                    Finalizar(otro, SucesoPool.DerrotaOchoAntesDeTiempo, tirador);
                    return;
                }
                Finalizar(tirador, SucesoPool.VictoriaOcho, tirador);
                return;
            }

            // Detección de faltas
            SucesoPool sucesoFalta = SucesoPool.Ninguno;
            string motivoFalta = "";
            if (cayoBlanca)
            {
                sucesoFalta = SucesoPool.FaltaBlanca;
                motivoFalta = "Metiste la blanca.";
            }
            else if (primera < 0)
            {
                sucesoFalta = SucesoPool.FaltaSinContacto;
                motivoFalta = "No tocaste ninguna bola.";
            }
            else if (!EsSaque && teniaGrupo)
            {
                var gPrimera = GrupoDeBola(primera);
                if (primera == 8)
                {
                    if (!grupoLimpioAntes)
                    {
                        sucesoFalta = SucesoPool.FaltaOchoAntesDeTiempo;
                        motivoFalta = "Tocaste la bola 8 antes de tiempo.";
                    }
                }
                else if (gPrimera != Grupos[tirador])
                {
                    sucesoFalta = SucesoPool.FaltaBolaRival;
                    motivoFalta = "Tocaste primero una bola del rival.";
                }
            }

            // Registrar bolas metidas por cada jugador (excluye blanca y 8)
            for (int i = 0; i < caidas.Count; i++)
            {
                int b = caidas[i];
                if (b <= 0 || b == 8) continue;
                var g = GrupoDeBola(b);
                if (!teniaGrupo && !EsSaque && sucesoFalta == SucesoPool.Ninguno)
                {
                    Grupos[tirador] = g;
                    Grupos[otro] = g == GrupoPool.Lisas ? GrupoPool.Rayadas : GrupoPool.Lisas;
                    teniaGrupo = true;
                }

                if (Grupos[0] == g) MetidasJugador0.Add(b);
                else if (Grupos[1] == g) MetidasJugador1.Add(b);
            }

            bool metioPropia = false;
            if (sucesoFalta == SucesoPool.Ninguno)
            {
                for (int i = 0; i < caidas.Count; i++)
                {
                    int b = caidas[i];
                    if (b <= 0 || b == 8) continue;
                    if (!teniaGrupo || GrupoDeBola(b) == Grupos[tirador])
                    {
                        metioPropia = true;
                        break;
                    }
                }
            }

            EsSaque = false;
            ActorUltimoSuceso = tirador;

            if (sucesoFalta != SucesoPool.Ninguno)
            {
                UltimaFalta = motivoFalta;
                if (!Fisica.EnMesa[0])
                {
                    Fisica.Posiciones[0] = Fisica.BuscarPosicionBlancaLibre(new Vector2(Fisica.DatosMesa.CabeceraX, Fisica.DatosMesa.CentroY));
                    Fisica.Velocidades[0] = Vector2.zero;
                    Fisica.EnMesa[0] = true;
                }
                TurnoActual = otro;
                BolaEnMano = true;
                UltimoSuceso = sucesoFalta;
            }
            else
            {
                UltimaFalta = "";
                BolaEnMano = false;
                if (metioPropia)
                {
                    UltimoSuceso = SucesoPool.SigueTirando;
                }
                else
                {
                    TurnoActual = otro;
                    UltimoSuceso = SucesoPool.CambioTurno;
                }
            }
            MensajeEstado = FormatearEstado(dosEnAparato: false, indiceObservador: 0);
        }

        public void PasarTurnoPorTiempo()
        {
            if (Estado != EstadoPartidaPool.Jugando || PracticaLibre) return;
            int infractor = TurnoActual;
            EsSaque = false;
            TurnoActual = 1 - infractor;
            BolaEnMano = true;
            ActorUltimoSuceso = infractor;
            UltimoSuceso = SucesoPool.FaltaTiempo;
            UltimaFalta = "Se acabó el tiempo de tiro.";
            MensajeEstado = FormatearEstado(dosEnAparato: false, indiceObservador: 0);
        }

        private void ReponerBolaEnPie(int bola)
        {
            var m = Fisica.DatosMesa;
            Vector2 basePos = new Vector2(m.PieX, m.CentroY);
            float r = m.RadioBola;
            float minDist2 = (2f * r + 0.5f) * (2f * r + 0.5f);

            Vector2 elegido = basePos;
            for (float dx = 0f; dx <= 120f; dx += 4f)
            {
                Vector2 cand = new Vector2(Mathf.Min(m.X1 - r, basePos.x + dx), basePos.y);
                bool libre = true;
                for (int i = 0; i < PoolFisica.CantidadBolas; i++)
                {
                    if (i == bola || !Fisica.EnMesa[i]) continue;
                    if ((Fisica.Posiciones[i] - cand).sqrMagnitude < minDist2)
                    {
                        libre = false;
                        break;
                    }
                }
                if (libre)
                {
                    elegido = cand;
                    break;
                }
            }

            Fisica.Posiciones[bola] = elegido;
            Fisica.Velocidades[bola] = Vector2.zero;
            Fisica.EnMesa[bola] = true;
        }

        private void Finalizar(int ganador, SucesoPool suceso, int actor)
        {
            Estado = EstadoPartidaPool.Terminada;
            Ganador = ganador;
            BolaEnMano = false;
            UltimaFalta = "";
            UltimoSuceso = suceso;
            ActorUltimoSuceso = actor;
            MensajeEstado = FormatearEstado(dosEnAparato: false, indiceObservador: 0);
        }

        /// <summary>
        /// Arma el mensaje del marcador en un solo lugar según quien mira:
        /// un jugador / red (tú vs nombre del rival) o dos en el mismo aparato (Jugador 1 / Jugador 2).
        /// </summary>
        public string FormatearEstado(bool dosEnAparato, int indiceObservador, string nombreRival = "el rival")
        {
            return FormatearSuceso(UltimoSuceso, ActorUltimoSuceso, TurnoActual, Ganador, dosEnAparato, indiceObservador, nombreRival);
        }

        public static string FormatearSuceso(
            SucesoPool suceso,
            int actor,
            int turnoActual,
            int ganador,
            bool dosEnAparato,
            int indiceObservador,
            string nombreRival = "el rival")
        {
            string rival = string.IsNullOrWhiteSpace(nombreRival) ? "el rival" : nombreRival.Trim();
            int obs = Mathf.Clamp(indiceObservador, 0, 1);

            string NombreJugador(int idx)
            {
                if (dosEnAparato) return idx == 0 ? "Jugador 1" : "Jugador 2";
                return idx == obs ? "tú" : rival;
            }

            string ParaQuien(int idx)
            {
                if (dosEnAparato) return idx == 0 ? "Jugador 1" : "Jugador 2";
                return idx == obs ? "ti" : rival;
            }

            bool actorSoyYo = !dosEnAparato && actor == obs;
            bool ganadorSoyYo = !dosEnAparato && ganador == obs;
            bool turnoSoyYo = !dosEnAparato && turnoActual == obs;
            string quienActor = NombreJugador(actor);
            string quienTurno = ParaQuien(turnoActual);
            string quienGanador = NombreJugador(ganador);

            switch (suceso)
            {
                case SucesoPool.InicioPractica:
                    return "Práctica libre: apunta y tira.";
                case SucesoPool.PracticaBlanca:
                    return "Metiste la blanca. Ponla donde quieras.";
                case SucesoPool.PracticaAcierto:
                    return "¡Buena! Sigue practicando.";
                case SucesoPool.PracticaFallo:
                    return "Tira de nuevo.";
                case SucesoPool.SaqueInicial:
                    if (dosEnAparato) return $"Saca {NombreJugador(turnoActual)}.";
                    return turnoSoyYo ? "Sacas tú." : $"Saca {rival}.";
                case SucesoPool.VictoriaOcho:
                    if (dosEnAparato) return $"¡Ganó {quienGanador}!";
                    return ganadorSoyYo ? "¡Ganaste la partida!" : $"¡Ganó {rival}!";
                case SucesoPool.DerrotaOchoConBlanca:
                    if (dosEnAparato) return $"{quienActor} metió la 8 junto con la blanca. ¡Ganó {quienGanador}!";
                    return actorSoyYo
                        ? "Metiste la 8 junto con la blanca. Perdiste."
                        : $"{rival} metió la 8 junto con la blanca. ¡Ganaste!";
                case SucesoPool.DerrotaOchoAntesDeTiempo:
                    if (dosEnAparato) return $"¡{quienActor} metió la 8 antes de tiempo! ¡Ganó {quienGanador}!";
                    return actorSoyYo
                        ? "¡Metiste la 8 antes de tiempo! Perdiste."
                        : $"¡{rival} metió la 8 antes de tiempo! ¡Ganaste!";
                case SucesoPool.FaltaBlanca:
                    if (dosEnAparato) return $"{quienActor} metió la blanca. Bola en mano para {quienTurno}.";
                    return actorSoyYo
                        ? $"Metiste la blanca. Bola en mano para {rival}."
                        : $"{rival} metió la blanca. Bola en mano para ti.";
                case SucesoPool.FaltaSinContacto:
                    if (dosEnAparato) return $"{quienActor} no tocó ninguna bola. Bola en mano para {quienTurno}.";
                    return actorSoyYo
                        ? $"No tocaste ninguna bola. Bola en mano para {rival}."
                        : $"{rival} no tocó ninguna bola. Bola en mano para ti.";
                case SucesoPool.FaltaOchoAntesDeTiempo:
                    if (dosEnAparato) return $"{quienActor} tocó la bola 8 antes de tiempo. Bola en mano para {quienTurno}.";
                    return actorSoyYo
                        ? $"Tocaste la bola 8 antes de tiempo. Bola en mano para {rival}."
                        : $"{rival} tocó la bola 8 antes de tiempo. Bola en mano para ti.";
                case SucesoPool.FaltaBolaRival:
                    if (dosEnAparato) return $"{quienActor} tocó primero una bola del otro. Bola en mano para {quienTurno}.";
                    return actorSoyYo
                        ? $"Tocaste primero una bola de {rival}. Bola en mano para {rival}."
                        : $"{rival} tocó primero una bola tuya. Bola en mano para ti.";
                case SucesoPool.SigueTirando:
                    if (dosEnAparato) return $"¡Bien! {quienActor} sigue tirando.";
                    return turnoSoyYo ? "¡Bien! Sigues tirando." : $"{rival} sigue tirando.";
                case SucesoPool.CambioTurno:
                    if (dosEnAparato) return $"Turno de {NombreJugador(turnoActual)}.";
                    return turnoSoyYo ? "Tu turno." : $"Turno de {rival}.";
                case SucesoPool.FaltaTiempo:
                    if (dosEnAparato) return $"Se le acabó el tiempo a {quienActor}. Bola en mano para {quienTurno}.";
                    return actorSoyYo
                        ? $"Se te acabó el tiempo. Bola en mano para {rival}."
                        : $"Se le acabó el tiempo a {rival}. Bola en mano para ti.";
                default:
                    return "Saca desde la cabecera.";
            }
        }

        public EstadoSincronizado ExportarEstado()
        {
            var e = new EstadoSincronizado
            {
                turnoActual = TurnoActual,
                grupo0 = (int)Grupos[0],
                grupo1 = (int)Grupos[1],
                esSaque = EsSaque,
                bolaEnMano = BolaEnMano,
                estado = (int)Estado,
                ganador = Ganador,
                mensajeEstado = MensajeEstado,
                ultimaFalta = UltimaFalta,
                ultimoSuceso = (int)UltimoSuceso,
                actorSuceso = ActorUltimoSuceso,
                numeroTiro = NumeroTiro,
                metidas0 = MetidasJugador0.ToArray(),
                metidas1 = MetidasJugador1.ToArray()
            };
            for (int i = 0; i < PoolFisica.CantidadBolas; i++)
            {
                e.posX[i] = Fisica.Posiciones[i].x;
                e.posY[i] = Fisica.Posiciones[i].y;
                e.enMesa[i] = Fisica.EnMesa[i];
            }
            return e;
        }

        public bool AplicarEstado(EstadoSincronizado e)
        {
            if (e == null || e.posX == null || e.posY == null || e.enMesa == null) return false;
            if (e.posX.Length != PoolFisica.CantidadBolas || e.posY.Length != PoolFisica.CantidadBolas || e.enMesa.Length != PoolFisica.CantidadBolas)
                return false;

            for (int i = 0; i < PoolFisica.CantidadBolas; i++)
            {
                if (!EsFinito(e.posX[i]) || !EsFinito(e.posY[i])) return false;
                if (e.posX[i] < 0f || e.posX[i] > Fisica.DatosMesa.Ancho || e.posY[i] < 0f || e.posY[i] > Fisica.DatosMesa.Alto)
                    return false;
            }

            for (int i = 0; i < PoolFisica.CantidadBolas; i++)
            {
                Fisica.Posiciones[i] = new Vector2(e.posX[i], e.posY[i]);
                Fisica.Velocidades[i] = Vector2.zero;
                Fisica.EnMesa[i] = e.enMesa[i];
            }

            TurnoActual = Mathf.Clamp(e.turnoActual, 0, 1);
            Grupos[0] = Enum.IsDefined(typeof(GrupoPool), e.grupo0) ? (GrupoPool)e.grupo0 : GrupoPool.Ninguno;
            Grupos[1] = Enum.IsDefined(typeof(GrupoPool), e.grupo1) ? (GrupoPool)e.grupo1 : GrupoPool.Ninguno;
            EsSaque = e.esSaque;
            BolaEnMano = e.bolaEnMano;
            Estado = Enum.IsDefined(typeof(EstadoPartidaPool), e.estado) ? (EstadoPartidaPool)e.estado : EstadoPartidaPool.Jugando;
            Ganador = e.ganador;
            UltimoSuceso = Enum.IsDefined(typeof(SucesoPool), e.ultimoSuceso) ? (SucesoPool)e.ultimoSuceso : SucesoPool.Ninguno;
            ActorUltimoSuceso = Mathf.Clamp(e.actorSuceso, 0, 1);
            if (UltimoSuceso != SucesoPool.Ninguno)
            {
                MensajeEstado = FormatearEstado(dosEnAparato: false, indiceObservador: 0);
                UltimaFalta = EsSucesoDeFalta(UltimoSuceso) ? MensajeEstado : "";
            }
            else
            {
                MensajeEstado = e.mensajeEstado ?? "";
                UltimaFalta = e.ultimaFalta ?? "";
            }
            NumeroTiro = e.numeroTiro;

            MetidasJugador0.Clear();
            if (e.metidas0 != null) MetidasJugador0.AddRange(e.metidas0);
            MetidasJugador1.Clear();
            if (e.metidas1 != null) MetidasJugador1.AddRange(e.metidas1);
            return true;
        }

        private static bool EsSucesoDeFalta(SucesoPool s)
        {
            return s == SucesoPool.FaltaBlanca ||
                   s == SucesoPool.FaltaSinContacto ||
                   s == SucesoPool.FaltaOchoAntesDeTiempo ||
                   s == SucesoPool.FaltaBolaRival ||
                   s == SucesoPool.FaltaTiempo;
        }

        private static bool EsFinito(float v) => !float.IsNaN(v) && !float.IsInfinity(v);
    }
}
