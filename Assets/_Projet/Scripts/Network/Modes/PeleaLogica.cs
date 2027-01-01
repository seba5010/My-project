using System;

namespace VillaDelChef.Network.Modes
{
    public enum EstadoPelea { Guardia, Caminar, Carrera, Agachado, Salto, Puno, Patada, Barrida, Gancho, Remate, PatadaAerea, Defensa, Golpeado, Caido, Victoria }

    /// <summary>Lo que aprieta el jugador en un instante. Saltar, Puno, Patada y Carrera valen solo al apretar; Abajo y Defensa, mientras se mantienen.</summary>
    public struct ControlPelea
    {
        public float Mover;
        public bool Saltar, Puno, Patada, Carrera, Abajo, Defensa;
    }

    /// <summary>Un golpe que conectó. El que pega lo calcula y el que lo recibe decide cuánto le duele.</summary>
    public struct GolpePelea
    {
        public int Dano;
        public float Empuje, Aturde;
        public bool Derriba;
        /// <summary>Con qué fuerza levanta al que recibe. En 0 se usa la caída normal.</summary>
        public float Sube;
    }

    public enum ResultadoGolpe { Nada, Bloqueado, RompeGuardia, Golpe, Derribo, Nocaut }

    /// <summary>
    /// Un chef de la pelea en tiempo real. Se mide en pasos: la arena va de -Borde a Borde y el piso está en Y = 0.
    /// Cada equipo mueve solo a su chef; del rival recibe el estado, y la vida la lleva siempre su dueño.
    /// Un golpe que conecta se puede encadenar con otro antes de recoger el brazo: así se arman los combos.
    /// </summary>
    public sealed class Peleador
    {
        public const int VidaMaxima = 150;
        public const float GuardiaMaxima = 100f;
        public const float Borde = 6.9f;
        public const float Separacion = 1.75f;
        private const float Paso = 5.2f, Impulso = 11.5f, Gravedad = 30f;
        private const float SegundosEnPiso = 0.55f, SegundosProtegido = 0.7f, SegundosCarrera = 0.2f;
        /// <summary>Golpes que se le pueden dar a un rival en el aire antes de que caiga protegido.</summary>
        public const int GolpesEnElAire = 3;
        private static readonly float[] Desgaste = { 1f, 1f, 0.9f, 0.8f, 0.7f, 0.6f, 0.5f };

        public float X, Y, VelX, VelY;
        public int Mira = 1;
        public int Vida = VidaMaxima;
        public float Guardia = GuardiaMaxima;
        public EstadoPelea Estado = EstadoPelea.Guardia;
        /// <summary>Segundos que lleva en el estado actual.</summary>
        public float Tiempo;
        /// <summary>1, 2 o 3: qué puño de la seguidilla es. El tercero derriba.</summary>
        public int Cadena;

        /// <summary>Golpes seguidos que lleva sin que el rival alcance a reaccionar.</summary>
        public int Combo;

        private bool _yaPego, _caeDerribado;
        private float _aturdido, _protegido, _desdeGolpe = 9f;
        private int _enElAire;
        private EstadoPelea _pedido; // el golpe que sigue; Guardia = ninguno

        /// <summary>El ataque en curso ya tocó al rival, así que se puede encadenar.</summary>
        public bool YaPego => Atacando && _yaPego;

        public bool EnElAire => Y > 0f || VelY > 0f;
        public bool Protegido => _protegido > 0f || (Estado == EstadoPelea.Golpeado && _enElAire >= GolpesEnElAire) || Estado == EstadoPelea.Caido || Estado == EstadoPelea.Victoria;
        public bool Atacando => Estado >= EstadoPelea.Puno && Estado <= EstadoPelea.PatadaAerea;
        private bool Libre => Estado == EstadoPelea.Guardia || Estado == EstadoPelea.Caminar || Estado == EstadoPelea.Carrera
            || Estado == EstadoPelea.Agachado || Estado == EstadoPelea.Defensa;

        public static float Duracion(EstadoPelea e, int cadena)
        {
            switch (e)
            {
                case EstadoPelea.Puno: return cadena >= 3 ? 0.42f : 0.28f;
                case EstadoPelea.Patada: return 0.46f;
                case EstadoPelea.PatadaAerea: return 0.40f;
                case EstadoPelea.Barrida: return 0.50f;
                case EstadoPelea.Gancho: return 0.56f;
                case EstadoPelea.Remate: return 0.58f;
                case EstadoPelea.Carrera: return SegundosCarrera;
                case EstadoPelea.Caido: return SegundosEnPiso;
                default: return 0.4f;
            }
        }

        public void Avanzar(float dt, ControlPelea c, float xRival)
        {
            Tiempo += dt;
            _desdeGolpe += dt;
            if (_protegido > 0f) _protegido -= dt;
            if (Estado != EstadoPelea.Defensa) Guardia = Math.Min(GuardiaMaxima, Guardia + 14f * dt);

            switch (Estado)
            {
                case EstadoPelea.Puno:
                case EstadoPelea.Patada:
                case EstadoPelea.Barrida:
                case EstadoPelea.Gancho:
                case EstadoPelea.Remate:
                    var pide = Pedir(c);
                    if (pide != EstadoPelea.Guardia) _pedido = pide;
                    if (!_yaPego || !Encadenar(c.Mover)) if (Tiempo >= Duracion(Estado, Cadena)) Pasar(EstadoPelea.Guardia);
                    break;
                case EstadoPelea.Golpeado:
                    if (!_caeDerribado && Tiempo >= _aturdido) Pasar(EstadoPelea.Guardia);
                    break;
                case EstadoPelea.Caido:
                    if (Vida > 0 && Tiempo >= SegundosEnPiso)
                    {
                        Pasar(EstadoPelea.Guardia);
                        _protegido = SegundosProtegido; // se levanta sin que lo puedan rematar
                    }
                    break;
                case EstadoPelea.Salto:
                    if (c.Puno || c.Patada) Golpear(EstadoPelea.PatadaAerea, 0);
                    break;
            }

            if (Libre)
            {
                if (Math.Abs(xRival - X) > 0.05f) Mira = xRival > X ? 1 : -1;
                VelX = Estado == EstadoPelea.Defensa ? VelX * Math.Max(0f, 1f - 9f * dt) : 0f; // el golpe bloqueado también empuja
                var ataque = Pedir(c);
                if (ataque == EstadoPelea.Salto) Despegar(c.Mover);
                else if (ataque != EstadoPelea.Guardia) Golpear(ataque, ataque == EstadoPelea.Puno ? 1 : 0);
                else if (Estado == EstadoPelea.Carrera && Tiempo < SegundosCarrera) VelX = Cadena * Paso * 2.5f;
                else if (c.Carrera && Math.Abs(c.Mover) > 0.25f)
                {
                    Pasar(EstadoPelea.Carrera);
                    Cadena = c.Mover > 0f ? 1 : -1;
                    VelX = Cadena * Paso * 2.5f;
                }
                else if (c.Defensa) { if (Estado != EstadoPelea.Defensa) Pasar(EstadoPelea.Defensa); }
                else if (c.Abajo) { if (Estado != EstadoPelea.Agachado) Pasar(EstadoPelea.Agachado); }
                else if (Math.Abs(c.Mover) > 0.25f)
                {
                    if (Estado != EstadoPelea.Caminar) Pasar(EstadoPelea.Caminar);
                    float v = Limitar(c.Mover) * Paso;
                    VelX = v * Mira < 0f ? v * 0.75f : v; // retroceder es más lento
                }
                else if (Estado != EstadoPelea.Guardia) Pasar(EstadoPelea.Guardia);
            }
            else if (!EnElAire) VelX *= Math.Max(0f, 1f - 8f * dt);

            X += VelX * dt;
            if (EnElAire)
            {
                Y += VelY * dt;
                VelY -= Gravedad * dt;
                if (Y <= 0f)
                {
                    Y = 0f;
                    VelY = 0f;
                    if (Estado == EstadoPelea.Golpeado && _caeDerribado) { _caeDerribado = false; Pasar(EstadoPelea.Caido); }
                    else if (Estado == EstadoPelea.Salto || Estado == EstadoPelea.PatadaAerea) Pasar(EstadoPelea.Guardia);
                }
            }
            // No se atraviesan caminando, pero sí se puede saltar por encima.
            float distancia = X - xRival;
            if (Y < 1.1f && Estado != EstadoPelea.Caido && Math.Abs(distancia) < Separacion)
            {
                float lado = distancia == 0f ? -Mira : Math.Sign(distancia);
                X += lado * Math.Min(Separacion - Math.Abs(distancia), 7f * dt);
            }
            X = Math.Max(-Borde, Math.Min(Borde, X));
        }

        /// <summary>Si el ataque en curso toca al rival, entrega el golpe. Cada ataque pega una sola vez.</summary>
        public bool Conecta(Peleador rival, out GolpePelea golpe)
        {
            golpe = default;
            if (!Atacando || _yaPego || rival.Protegido || rival.Vida <= 0) return false;
            float dx = (rival.X - X) * Mira, dy = rival.Y - Y;
            switch (Estado)
            {
                case EstadoPelea.Puno:
                    // Agachándose se esquiva el puño.
                    if (Tiempo < 0.07f || Tiempo > 0.17f || dx < -0.3f || dx > 2.45f || Math.Abs(dy) > 1.3f || rival.Estado == EstadoPelea.Agachado) return false;
                    golpe = Cadena >= 3
                        ? new GolpePelea { Dano = 9, Empuje = 7f, Aturde = 0.5f, Derriba = true }
                        : new GolpePelea { Dano = 5, Empuje = 2.2f, Aturde = 0.30f };
                    break;
                case EstadoPelea.Patada:
                    if (Tiempo < 0.14f || Tiempo > 0.28f || dx < -0.3f || dx > 2.85f || dy > 1.7f || dy < -1.2f) return false;
                    golpe = new GolpePelea { Dano = 9, Empuje = 4.5f, Aturde = 0.36f };
                    break;
                case EstadoPelea.Barrida:
                    if (Tiempo < 0.13f || Tiempo > 0.28f || dx < -0.3f || dx > 2.9f || dy > 0.5f) return false;
                    golpe = new GolpePelea { Dano = 7, Empuje = 3f, Aturde = 0.5f, Derriba = true, Sube = 4f };
                    break;
                case EstadoPelea.Gancho:
                    if (Tiempo < 0.08f || Tiempo > 0.26f || dx < -0.4f || dx > 2.4f || dy > 2.6f) return false;
                    golpe = new GolpePelea { Dano = 8, Empuje = 1.6f, Aturde = 0.6f, Derriba = true, Sube = 11.5f };
                    break;
                case EstadoPelea.Remate:
                    if (Tiempo < 0.16f || Tiempo > 0.34f || dx < -0.3f || dx > 2.95f || dy > 2f) return false;
                    golpe = new GolpePelea { Dano = 12, Empuje = 8.5f, Aturde = 0.6f, Derriba = true, Sube = 7.5f };
                    break;
                default:
                    if (Tiempo < 0.05f || dx < -0.7f || dx > 2.3f || dy > 1.1f || dy < -2.4f) return false;
                    golpe = new GolpePelea { Dano = 9, Empuje = 2.5f, Aturde = 0.45f }; // a uno que está parado no lo bota: deja seguir por abajo
                    break;
            }
            _yaPego = true;
            // Sigue el combo si el otro todavía no se recupera. Lo del tiempo cubre el atraso de la red.
            Combo = rival.Estado == EstadoPelea.Golpeado || (_desdeGolpe < 0.3f && rival.Estado != EstadoPelea.Defensa) ? Combo + 1 : 1;
            _desdeGolpe = 0f;
            // Cada golpe del combo duele un poco menos, para que uno solo no decida la pelea.
            golpe.Dano = Math.Max(1, (int)Math.Round(golpe.Dano * Desgaste[Math.Min(Combo, Desgaste.Length) - 1]));
            return true;
        }

        /// <param name="direccion">1 si el golpe empuja hacia la derecha, -1 hacia la izquierda.</param>
        public ResultadoGolpe Recibir(GolpePelea g, int direccion)
        {
            if (Vida <= 0 || Protegido) return ResultadoGolpe.Nada;
            if (Estado == EstadoPelea.Defensa && Mira == -direccion)
            {
                Guardia -= g.Dano * 3.2f;
                VelX = direccion * g.Empuje * 0.7f;
                if (Guardia > 0f)
                {
                    Vida = Math.Max(1, Vida - 1); // bloqueando no se pierde la pelea
                    return ResultadoGolpe.Bloqueado;
                }
                Guardia = GuardiaMaxima * 0.5f;
                Pasar(EstadoPelea.Golpeado);
                _aturdido = 0.95f;
                return ResultadoGolpe.RompeGuardia;
            }
            Vida = Math.Max(0, Vida - g.Dano);
            _aturdido = g.Aturde;
            _enElAire = EnElAire ? _enElAire + 1 : 0;
            _caeDerribado = g.Derriba || Vida == 0 || EnElAire;
            Pasar(EstadoPelea.Golpeado);
            Mira = -direccion;
            VelX = direccion * g.Empuje;
            if (_caeDerribado) VelY = Vida == 0 ? 9f : g.Sube > 0f ? g.Sube : 6.5f;
            return Vida == 0 ? ResultadoGolpe.Nocaut : _caeDerribado ? ResultadoGolpe.Derribo : ResultadoGolpe.Golpe;
        }

        /// <summary>Copia el estado que mandó el dueño de este chef. La posición se acerca aparte, para que no salte.</summary>
        public void Reflejar(EstadoPelea estado, float tiempo, int cadena, int mira, int vida, float guardia, bool protegido)
        {
            if (Estado != estado || Cadena != cadena || tiempo < Tiempo - 0.12f) Tiempo = tiempo;
            Estado = estado;
            Cadena = cadena;
            Mira = mira < 0 ? -1 : 1;
            Vida = Math.Max(0, Math.Min(VidaMaxima, vida));
            Guardia = guardia;
            _protegido = protegido ? 1f : 0f;
        }

        public void Celebrar()
        {
            VelX = 0f;
            Pasar(EstadoPelea.Victoria);
        }

        private void Golpear(EstadoPelea ataque, int cadena)
        {
            Pasar(ataque);
            Cadena = cadena;
            _yaPego = false;
            _pedido = EstadoPelea.Guardia;
            switch (ataque)
            {
                case EstadoPelea.Puno: VelX = Mira * (cadena >= 3 ? 5f : 3f); break;
                case EstadoPelea.Patada: VelX = Mira * 4f; break;
                case EstadoPelea.Barrida: VelX = Mira * 3.5f; break;
                case EstadoPelea.Gancho: VelX = Mira * 3f; break;
                case EstadoPelea.Remate: VelX = Mira * 5.5f; break;
            }
        }

        /// <summary>Qué ataque piden los botones. Guardia significa ninguno.</summary>
        private static EstadoPelea Pedir(ControlPelea c)
        {
            if (c.Puno) return c.Abajo ? EstadoPelea.Gancho : EstadoPelea.Puno;
            if (c.Patada) return c.Abajo ? EstadoPelea.Barrida : EstadoPelea.Patada;
            return c.Saltar ? EstadoPelea.Salto : EstadoPelea.Guardia;
        }

        /// <summary>Pasa al golpe pedido si el ataque actual lo permite. Después del gancho se puede saltar para seguir en el aire.</summary>
        private bool Encadenar(float mover)
        {
            if (Tiempo < (Estado == EstadoPelea.Puno ? 0.17f : 0.22f)) return false;
            bool puno = Estado == EstadoPelea.Puno && Cadena < 3, patada = Estado == EstadoPelea.Patada;
            switch (_pedido)
            {
                case EstadoPelea.Puno when puno: Golpear(EstadoPelea.Puno, Cadena + 1); return true;
                case EstadoPelea.Patada when puno: Golpear(Cadena == 2 ? EstadoPelea.Remate : EstadoPelea.Patada, 0); return true;
                case EstadoPelea.Barrida when puno || patada: Golpear(EstadoPelea.Barrida, 0); return true;
                case EstadoPelea.Gancho when puno || patada: Golpear(EstadoPelea.Gancho, 0); return true;
                case EstadoPelea.Salto when Estado == EstadoPelea.Gancho: Despegar(mover); return true;
                default: return false;
            }
        }

        private void Despegar(float mover)
        {
            Pasar(EstadoPelea.Salto);
            VelY = Impulso;
            VelX = Limitar(mover) * Paso * 1.1f;
        }

        private void Pasar(EstadoPelea e)
        {
            if (e != EstadoPelea.Golpeado) _enElAire = 0;
            Estado = e;
            Tiempo = 0f;
        }

        private static float Limitar(float v) => Math.Max(-1f, Math.Min(1f, v));
    }

    /// <summary>Rival de práctica: se acerca, ataca a distintas distancias, arma combos y a veces se cubre. No es perfecto a propósito.</summary>
    public sealed class RivalPelea
    {
        private readonly Random _azar;
        private float _piensa, _defiende;
        private ControlPelea _plan;
        // P puño, K patada, g gancho, b barrida, S salto.
        private static readonly string[] Combos = { "PPP", "PPK", "PPgS", "Pb", "KgS", "PKb" };
        private string _combo = "";
        private int _va;
        private EstadoPelea _respondido;
        private int _respondidaCadena;

        private readonly int dificultad;
        public RivalPelea(int semilla, int nivel = 1)
        {
            _azar = new Random(semilla);
            dificultad = Math.Max(0, Math.Min(2, nivel));
        }

        public ControlPelea Decidir(float dt, Peleador yo, Peleador otro)
        {
            _defiende -= dt;
            _piensa -= dt;
            float lejos = Math.Abs(otro.X - yo.X);
            int hacia = otro.X > yo.X ? 1 : -1;
            if (yo.Atacando) return Seguir(yo, hacia);
            _respondido = EstadoPelea.Guardia;
            if (_piensa <= 0f)
            {
                _piensa = (0.14f + (float)_azar.NextDouble() * 0.22f) * (dificultad == 0 ? 1.8f : dificultad == 2 ? .72f : 1f);
                double dado = _azar.NextDouble();
                _plan = default;
                if (otro.Atacando && lejos < 3f && dado < (0.3 + dificultad * 0.2)) _defiende = 0.35f;
                else if (otro.Estado == EstadoPelea.Caido) _plan.Mover = lejos < 2.6f ? -hacia : 0f; // deja que se levante
                else if (lejos > 3.6f)
                {
                    _plan.Mover = hacia;
                    _plan.Saltar = dado < 0.12;
                }
                else if (lejos > 2.5f)
                {
                    if (dado < 0.35) _plan.Patada = true;
                    else if (dado < 0.5) { _plan.Saltar = true; _plan.Mover = hacia; }
                    else if (dado < 0.85) _plan.Mover = hacia;
                    else _plan.Mover = -hacia;
                }
                else if (dado < 0.62)
                {
                    // Casi la mitad de las veces trae un combo pensado; el resto pega suelto.
                    _combo = _azar.NextDouble() < 0.45 ? Combos[_azar.Next(Combos.Length)] : dado < 0.45 ? "PP" : "K";
                    _va = 1;
                    Apretar(ref _plan, _combo[0]);
                }
                else if (dado < 0.72) { _plan.Abajo = true; _plan.Patada = true; }
                else if (dado < 0.86) _plan.Mover = -hacia;
                else _defiende = 0.4f;
            }
            var c = _plan;
            c.Defensa = _defiende > 0f;
            if (yo.Estado == EstadoPelea.Salto && yo.VelY < (otro.EnElAire ? 8f : 2f) && lejos < 2.7f) c.Patada = true;
            _plan.Puno = _plan.Patada = _plan.Saltar = _plan.Abajo = false; // cada botón se aprieta una vez
            return c;
        }

        /// <summary>Cuando el golpe entra, aprieta lo que sigue del combo.</summary>
        private ControlPelea Seguir(Peleador yo, int hacia)
        {
            var c = new ControlPelea { Mover = hacia };
            if (!yo.YaPego || (_respondido == yo.Estado && _respondidaCadena == yo.Cadena)) return c;
            _respondido = yo.Estado;
            _respondidaCadena = yo.Cadena;
            if (_va < _combo.Length) Apretar(ref c, _combo[_va++]);
            return c;
        }

        private static void Apretar(ref ControlPelea c, char golpe)
        {
            c.Abajo = golpe == 'g' || golpe == 'b';
            c.Puno = golpe == 'P' || golpe == 'g';
            c.Patada = golpe == 'K' || golpe == 'b';
            c.Saltar = golpe == 'S';
        }
    }

    public enum ResultadoAsalto { GanaLocal = 1, GanaRival = -1, Empate = 0 }

    /// <summary>Reglas del resultado, iguales en los dos equipos.</summary>
    public static class PeleaLogica
    {
        public const float Segundos = 60f;

        /// <summary>
        /// Resultado de un asalto normal: si ambos caen a la vez hay empate; si hay un nocaut claro gana quien
        /// quedó de pie; si termina por tiempo hay empate cuando las vidas se diferencian en 5 % o menos de la mayor.
        /// </summary>
        public static ResultadoAsalto Resultado(int vidaLocal, int vidaRival)
        {
            if (vidaLocal <= 0 && vidaRival <= 0) return ResultadoAsalto.Empate;
            if (vidaLocal <= 0) return ResultadoAsalto.GanaRival;
            if (vidaRival <= 0) return ResultadoAsalto.GanaLocal;
            if (ChefVsChefController.EsEmpate(vidaLocal, vidaRival)) return ResultadoAsalto.Empate;
            return vidaLocal > vidaRival ? ResultadoAsalto.GanaLocal : ResultadoAsalto.GanaRival;
        }

        /// <summary>
        /// Resultado de la Ronda 4 (antes del Golpe de Oro): cualquier diferencia de vida decide al ganador;
        /// si están exactamente iguales queda Empate para pasar a Golpe de Oro (o empate definitivo si ambos cayeron).
        /// </summary>
        public static ResultadoAsalto ResultadoRonda4(int vidaLocal, int vidaRival)
        {
            if (vidaLocal <= 0 && vidaRival <= 0) return ResultadoAsalto.Empate;
            if (vidaLocal <= 0) return ResultadoAsalto.GanaRival;
            if (vidaRival <= 0) return ResultadoAsalto.GanaLocal;
            if (vidaLocal == vidaRival) return ResultadoAsalto.Empate;
            return vidaLocal > vidaRival ? ResultadoAsalto.GanaLocal : ResultadoAsalto.GanaRival;
        }

        /// <summary>Regla previa conservada por compatibilidad; usar <see cref="Resultado"/>.</summary>
        public static bool GanaLocal(int vidaLocal, int vidaRival, int ventasLocal, int ventasRival, int semilla, bool soyAnfitrion)
        {
            var r = Resultado(vidaLocal, vidaRival);
            if (r != ResultadoAsalto.Empate) return r == ResultadoAsalto.GanaLocal;
            if (ventasLocal != ventasRival) return ventasLocal > ventasRival;
            return (semilla & 1) == 0 == soyAnfitrion;
        }
    }
}
