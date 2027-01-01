using System;
using System.Security.Cryptography;

namespace VillaDelChef.Casino
{
    /// <summary>
    /// Lógica pura de Súper Pichanga: 8 equipos, anillo de 20 casillas en sentido del reloj,
    /// apuesta por créditos de $250, pozo acumulado, retorno teórico exacto y sorteo parejo sin manipulación.
    /// </summary>
    public sealed class PichangaLogica
    {
        public const int CantidadEquipos = 8;
        public const int CantidadCasillas = 20;
        public const int ValorCredito = 250;
        public const int MaxCreditosPorEquipo = 4;
        public const int MinCreditosTotales = 2;
        public const int MinApuestaTotal = MinCreditosTotales * ValorCredito; // $500
        public const int MultiplicadorEquipo = 8;
        public const int MultiplicadorCopa = 2;
        public const int PozoInicial = 2000;
        public const int PasosBaseAnillo = 40;
        public const double AportePozoPorPeso = 0.01;

        public static readonly string[] Equipos =
        {
            "Los Completos",
            "Real Empanada",
            "Deportivo Choclo",
            "Unión Palta",
            "Sopaipilla FC",
            "Cazuela United",
            "Atlético Mote",
            "Marraqueta Central"
        };

        public enum TipoCasilla
        {
            Acumulado,
            AlPalo,
            Equipo,
            TiraDeNuevo,
            LaCopa
        }

        public readonly struct CasillaAnillo
        {
            public readonly int Indice;
            public readonly TipoCasilla Tipo;
            public readonly int Equipo; // 0..7 si Tipo == Equipo, -1 en otro caso

            public CasillaAnillo(int indice, TipoCasilla tipo, int equipo)
            {
                Indice = indice;
                Tipo = tipo;
                Equipo = equipo;
            }

            public string Nombre
            {
                get
                {
                    switch (Tipo)
                    {
                        case TipoCasilla.Acumulado: return "ACUMULADO";
                        case TipoCasilla.AlPalo: return "AL PALO";
                        case TipoCasilla.TiraDeNuevo: return "TIRA DE NUEVO";
                        case TipoCasilla.LaCopa: return "LA COPA";
                        case TipoCasilla.Equipo: return Equipos[Equipo];
                        default: return "";
                    }
                }
            }
        }

        public sealed class ResultadoBola
        {
            public int Hoyo { get; }
            public int K { get; }
            public int CasillaInicial { get; }
            public int Pasos { get; }
            public int CasillaFinal { get; }
            public TipoCasilla Tipo { get; }
            public int Equipo { get; }
            public int ApuestaTotal { get; }
            public int Premio { get; }
            public bool EsBolaAcumulado { get; }
            public bool GanoAcumulado { get; }
            public bool DaBolaExtra { get; }
            public bool SiguienteEsAcumulado { get; }

            public ResultadoBola(
                int hoyo,
                int k,
                int casillaInicial,
                int pasos,
                int casillaFinal,
                TipoCasilla tipo,
                int equipo,
                int apuestaTotal,
                int premio,
                bool esBolaAcumulado,
                bool ganoAcumulado,
                bool daBolaExtra,
                bool siguienteEsAcumulado)
            {
                Hoyo = hoyo;
                K = k;
                CasillaInicial = casillaInicial;
                Pasos = pasos;
                CasillaFinal = casillaFinal;
                Tipo = tipo;
                Equipo = equipo;
                ApuestaTotal = apuestaTotal;
                Premio = premio;
                EsBolaAcumulado = esBolaAcumulado;
                GanoAcumulado = ganoAcumulado;
                DaBolaExtra = daBolaExtra;
                SiguienteEsAcumulado = siguienteEsAcumulado;
            }
        }

        public readonly struct ResultadoSimulacion
        {
            public readonly int PremioTotal;
            public readonly bool GanoAcumulado;
            public readonly int BolasJugadas;

            public ResultadoSimulacion(int premioTotal, bool ganoAcumulado, int bolasJugadas)
            {
                PremioTotal = premioTotal;
                GanoAcumulado = ganoAcumulado;
                BolasJugadas = bolasJugadas;
            }
        }

        private readonly Random _rng;

        public PichangaLogica() : this(new Random(SemillaCriptografica()))
        {
        }

        public PichangaLogica(Random rng)
        {
            _rng = rng ?? new Random(SemillaCriptografica());
        }

        public static int SemillaCriptografica()
        {
            using (var crypto = RandomNumberGenerator.Create())
            {
                byte[] bytes = new byte[4];
                crypto.GetBytes(bytes);
                return BitConverter.ToInt32(bytes, 0);
            }
        }

        /// <summary>Información de la casilla i (0..19) en sentido del reloj, 0 arriba al centro.</summary>
        public static CasillaAnillo ObtenerCasilla(int indice)
        {
            int i = ((indice % CantidadCasillas) + CantidadCasillas) % CantidadCasillas;
            if (i == 0) return new CasillaAnillo(i, TipoCasilla.Acumulado, -1);
            if (i == 1) return new CasillaAnillo(i, TipoCasilla.AlPalo, -1);
            if (i >= 2 && i <= 9) return new CasillaAnillo(i, TipoCasilla.Equipo, i - 2);
            if (i >= 10 && i <= 17) return new CasillaAnillo(i, TipoCasilla.Equipo, i - 10);
            if (i == 18) return new CasillaAnillo(i, TipoCasilla.TiraDeNuevo, -1);
            return new CasillaAnillo(i, TipoCasilla.LaCopa, -1);
        }

        public static int ContarCreditos(int[] creditosPorEquipo)
        {
            if (creditosPorEquipo == null) return 0;
            int total = 0;
            int n = Math.Min(CantidadEquipos, creditosPorEquipo.Length);
            for (int i = 0; i < n; i++)
            {
                if (creditosPorEquipo[i] > 0)
                    total += creditosPorEquipo[i];
            }
            return total;
        }

        public static int CalcularApuestaTotal(int[] creditosPorEquipo)
        {
            return ContarCreditos(creditosPorEquipo) * ValorCredito;
        }

        public static bool EsApuestaValida(int[] creditosPorEquipo, out string motivo)
        {
            if (creditosPorEquipo == null || creditosPorEquipo.Length != CantidadEquipos)
            {
                motivo = "Faltan equipos en la apuesta.";
                return false;
            }

            int total = 0;
            for (int i = 0; i < CantidadEquipos; i++)
            {
                int c = creditosPorEquipo[i];
                if (c < 0 || c > MaxCreditosPorEquipo)
                {
                    motivo = $"Cada equipo admite entre 0 y {MaxCreditosPorEquipo} créditos.";
                    return false;
                }
                total += c;
            }

            if (total < MinCreditosTotales)
            {
                motivo = $"Apuesta mínima de {MinCreditosTotales} créditos ($500).";
                return false;
            }

            motivo = string.Empty;
            return true;
        }

        public int SortearK()
        {
            return _rng.Next(CantidadCasillas);
        }

        public int SortearHoyo()
        {
            return _rng.Next(1, CantidadCasillas + 1);
        }

        public ResultadoBola EvaluarBola(int[] creditosPorEquipo, int hoyoN, int k, int pozoActual, bool esBolaAcumulado)
        {
            if (!EsApuestaValida(creditosPorEquipo, out string motivo))
                throw new ArgumentException(motivo, nameof(creditosPorEquipo));

            int hoyo = Math.Max(1, Math.Min(CantidadCasillas, hoyoN));
            int kNorm = ((k % CantidadCasillas) + CantidadCasillas) % CantidadCasillas;
            int casillaInicial = hoyo - 1;
            int pasos = PasosBaseAnillo + kNorm;
            int casillaFinal = (casillaInicial + pasos) % CantidadCasillas;

            var casilla = ObtenerCasilla(casillaFinal);
            int apuestaTotal = CalcularApuestaTotal(creditosPorEquipo);

            if (esBolaAcumulado)
            {
                bool ganoPozo = casilla.Tipo == TipoCasilla.Acumulado;
                int premioPozo = ganoPozo ? Math.Max(PozoInicial, pozoActual) : 0;
                return new ResultadoBola(
                    hoyo, kNorm, casillaInicial, pasos, casillaFinal,
                    casilla.Tipo, casilla.Equipo, apuestaTotal, premioPozo,
                    esBolaAcumulado: true, ganoAcumulado: ganoPozo,
                    daBolaExtra: false, siguienteEsAcumulado: false);
            }

            int premio = 0;
            bool daBolaExtra = false;
            bool siguienteEsAcumulado = false;

            switch (casilla.Tipo)
            {
                case TipoCasilla.Equipo:
                    premio = creditosPorEquipo[casilla.Equipo] * ValorCredito * MultiplicadorEquipo;
                    break;
                case TipoCasilla.LaCopa:
                    premio = apuestaTotal * MultiplicadorCopa;
                    break;
                case TipoCasilla.TiraDeNuevo:
                    daBolaExtra = true;
                    siguienteEsAcumulado = false;
                    break;
                case TipoCasilla.Acumulado:
                    daBolaExtra = true;
                    siguienteEsAcumulado = true;
                    break;
                case TipoCasilla.AlPalo:
                default:
                    premio = 0;
                    break;
            }

            return new ResultadoBola(
                hoyo, kNorm, casillaInicial, pasos, casillaFinal,
                casilla.Tipo, casilla.Equipo, apuestaTotal, premio,
                esBolaAcumulado: false, ganoAcumulado: false,
                daBolaExtra: daBolaExtra, siguienteEsAcumulado: siguienteEsAcumulado);
        }

        /// <summary>Simula una jugada completa (incluyendo bolas extra) para verificación estadística.</summary>
        public ResultadoSimulacion SimularJugadaCompleta(int[] creditosPorEquipo, int pozoActual)
        {
            int premioTotal = 0;
            bool ganoAcumulado = false;
            bool esAcum = false;
            int bolas = 0;

            while (true)
            {
                bolas++;
                int hoyo = SortearHoyo();
                int k = SortearK();
                var res = EvaluarBola(creditosPorEquipo, hoyo, k, pozoActual, esAcum);
                premioTotal += res.Premio;
                if (res.GanoAcumulado) ganoAcumulado = true;
                if (!res.DaBolaExtra) break;
                esAcum = res.SiguienteEsAcumulado;
            }

            return new ResultadoSimulacion(premioTotal, ganoAcumulado, bolas);
        }

        /// <summary>
        /// Retorno teórico exacto por peso apostado (sin contar el 1% que alimenta el pozo).
        /// E = (18/19)*B + P/380 => RTP = 18/19 + pozo / (380 * apuestaTotal).
        /// </summary>
        public static double RetornoTeorico(int apuestaTotal, int pozo)
        {
            if (apuestaTotal <= 0) return 0.0;
            double p = Math.Max(0, pozo);
            return (18.0 / 19.0) + (p / (380.0 * apuestaTotal));
        }

        /// <summary>Retorno teórico incluyendo el 1% de cada apuesta pagada que alimenta el pozo.</summary>
        public static double RetornoTeoricoConAportePozo(int apuestaTotal, int pozo)
        {
            if (apuestaTotal <= 0) return 0.0;
            return RetornoTeorico(apuestaTotal, pozo) + AportePozoPorPeso;
        }
    }
}
