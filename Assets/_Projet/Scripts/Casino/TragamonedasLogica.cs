using System;
using System.Collections.Generic;
using System.Security.Cryptography;

namespace VillaDelChef.Casino
{
    /// <summary>
    /// Lógica pura de la máquina tragamonedas de 3 rodillos por 3 filas y 5 líneas activas.
    /// El resultado se sortea por completo antes de animar usando azar real sin manipulación.
    /// </summary>
    public sealed class TragamonedasLogica
    {
        public const int Rodillos = 3;
        public const int Filas = 3;
        public const int CantidadSimbolos = 7;
        public const int SimboloCompleto = 6;
        public const int LineasActivas = 5;

        public static readonly int[] ApuestasValidas = { 500, 1000, 2000, 5000 };
        public static readonly int[] MultiplicadoresOllas = { 1, 2, 3, 5, 9 };

        public readonly struct SimboloInfo
        {
            public readonly int Indice;
            public readonly string RecetaId;
            public readonly int Peso;
            public readonly int PremioMultiplicador;

            public SimboloInfo(int indice, string recetaId, int peso, int premioMultiplicador)
            {
                Indice = indice;
                RecetaId = recetaId;
                Peso = peso;
                PremioMultiplicador = premioMultiplicador;
            }
        }

        public static readonly SimboloInfo[] Simbolos =
        {
            new SimboloInfo(0, "rec_te",                10, 2),
            new SimboloInfo(1, "rec_fries",              8, 4),
            new SimboloInfo(2, "rec_ensalada_chilena",   7, 6),
            new SimboloInfo(3, "rec_humitas",            6, 10),
            new SimboloInfo(4, "rec_leche_asada",        4, 20),
            new SimboloInfo(5, "rec_mote_huesillos",     3, 50),
            new SimboloInfo(6, "rec_completo_italiano",  2, 100)
        };

        /// <summary>Cinco líneas siempre activas: 3 filas y 2 diagonales, cada una como (col, fila).</summary>
        public static readonly (int col, int fila)[][] Lineas =
        {
            new[] { (0, 0), (1, 0), (2, 0) }, // Fila superior
            new[] { (0, 1), (1, 1), (2, 1) }, // Fila central
            new[] { (0, 2), (1, 2), (2, 2) }, // Fila inferior
            new[] { (0, 0), (1, 1), (2, 2) }, // Diagonal \
            new[] { (0, 2), (1, 1), (2, 0) }  // Diagonal /
        };

        public readonly struct LineaGanadora
        {
            public readonly int IndiceLinea;
            public readonly int Simbolo;
            public readonly int Multiplicador;
            public readonly int Premio;

            public LineaGanadora(int indiceLinea, int simbolo, int multiplicador, int premio)
            {
                IndiceLinea = indiceLinea;
                Simbolo = simbolo;
                Multiplicador = multiplicador;
                Premio = premio;
            }
        }

        public sealed class ResultadoGiro
        {
            public int Apuesta { get; }
            public int[,] Grilla { get; }
            public List<LineaGanadora> LineasGanadoras { get; }
            public int PremioLineas { get; }
            public int CantidadCompletos { get; }
            public bool ActivaBonoOllas { get; }
            public int[] OllasMultiplicadores { get; }
            public int OllaElegida { get; private set; } = -1;
            public int PremioBono { get; private set; }
            public int PremioTotal => PremioLineas + PremioBono;

            public ResultadoGiro(
                int apuesta,
                int[,] grilla,
                List<LineaGanadora> lineasGanadoras,
                int premioLineas,
                int cantidadCompletos,
                int[] ollasMultiplicadores)
            {
                Apuesta = apuesta;
                Grilla = grilla;
                LineasGanadoras = lineasGanadoras;
                PremioLineas = premioLineas;
                CantidadCompletos = cantidadCompletos;
                ActivaBonoOllas = ollasMultiplicadores != null;
                OllasMultiplicadores = ollasMultiplicadores;
            }

            /// <summary>Destapa una olla (0..4) una sola vez y fija el premio del bono.</summary>
            public int ElegirOlla(int indice)
            {
                if (!ActivaBonoOllas || OllasMultiplicadores == null || OllasMultiplicadores.Length == 0)
                    return 0;
                if (OllaElegida >= 0)
                    return PremioBono;

                int clamped = Math.Max(0, Math.Min(indice, OllasMultiplicadores.Length - 1));
                OllaElegida = clamped;
                PremioBono = Apuesta * OllasMultiplicadores[clamped];
                return PremioBono;
            }
        }

        private readonly Random _rng;
        private readonly int _pesoTotal;

        public TragamonedasLogica() : this(new Random(SemillaCriptografica()))
        {
        }

        public TragamonedasLogica(Random rng)
        {
            _rng = rng ?? new Random(SemillaCriptografica());
            int sum = 0;
            for (int i = 0; i < Simbolos.Length; i++)
                sum += Simbolos[i].Peso;
            _pesoTotal = sum;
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

        public static bool EsApuestaValida(int apuesta)
        {
            for (int i = 0; i < ApuestasValidas.Length; i++)
            {
                if (ApuestasValidas[i] == apuesta) return true;
            }
            return false;
        }

        public ResultadoGiro Girar(int apuesta)
        {
            if (!EsApuestaValida(apuesta))
                throw new ArgumentOutOfRangeException(nameof(apuesta), "Apuesta no válida: " + apuesta);

            var grilla = new int[Rodillos, Filas];
            for (int col = 0; col < Rodillos; col++)
            {
                for (int fila = 0; fila < Filas; fila++)
                {
                    grilla[col, fila] = SortearSimbolo();
                }
            }

            return EvaluarGrilla(apuesta, grilla);
        }

        /// <summary>Evalúa una grilla ya definida (útil para pruebas deterministas).</summary>
        public ResultadoGiro EvaluarGrilla(int apuesta, int[,] grilla)
        {
            if (grilla == null || grilla.GetLength(0) != Rodillos || grilla.GetLength(1) != Filas)
                throw new ArgumentException("La grilla debe ser de 3x3.", nameof(grilla));

            var copia = new int[Rodillos, Filas];
            int completos = 0;
            for (int col = 0; col < Rodillos; col++)
            {
                for (int fila = 0; fila < Filas; fila++)
                {
                    int s = grilla[col, fila];
                    copia[col, fila] = s;
                    if (s == SimboloCompleto) completos++;
                }
            }

            var ganadoras = new List<LineaGanadora>();
            int premioLineas = 0;

            for (int i = 0; i < Lineas.Length; i++)
            {
                var linea = Lineas[i];
                int s0 = copia[linea[0].col, linea[0].fila];
                int s1 = copia[linea[1].col, linea[1].fila];
                int s2 = copia[linea[2].col, linea[2].fila];

                if (s0 >= 0 && s0 < Simbolos.Length && s0 == s1 && s1 == s2)
                {
                    int mult = Simbolos[s0].PremioMultiplicador;
                    int premio = apuesta * mult;
                    ganadoras.Add(new LineaGanadora(i, s0, mult, premio));
                    premioLineas += premio;
                }
            }

            int[] ollas = null;
            if (completos >= 3)
            {
                ollas = (int[])MultiplicadoresOllas.Clone();
                for (int i = ollas.Length - 1; i > 0; i--)
                {
                    int j = _rng.Next(i + 1);
                    int tmp = ollas[i];
                    ollas[i] = ollas[j];
                    ollas[j] = tmp;
                }
            }

            return new ResultadoGiro(apuesta, copia, ganadoras, premioLineas, completos, ollas);
        }

        private int SortearSimbolo()
        {
            int tiro = _rng.Next(_pesoTotal);
            int acum = 0;
            for (int i = 0; i < Simbolos.Length; i++)
            {
                acum += Simbolos[i].Peso;
                if (tiro < acum) return Simbolos[i].Indice;
            }
            return Simbolos.Length - 1;
        }

        /// <summary>Probabilidad exacta de 3 iguales de un símbolo en una línea.</summary>
        public static double ProbabilidadLinea(int simboloIndice)
        {
            if (simboloIndice < 0 || simboloIndice >= Simbolos.Length) return 0.0;
            double total = 0.0;
            for (int i = 0; i < Simbolos.Length; i++) total += Simbolos[i].Peso;
            double p = Simbolos[simboloIndice].Peso / total;
            return p * p * p;
        }

        /// <summary>Retorno teórico de las 5 líneas (sin contar el bono).</summary>
        public static double RetornoTeoricoLineas()
        {
            double porLinea = 0.0;
            for (int i = 0; i < Simbolos.Length; i++)
            {
                porLinea += ProbabilidadLinea(i) * Simbolos[i].PremioMultiplicador;
            }
            return porLinea * LineasActivas;
        }

        /// <summary>Probabilidad exacta de que salgan 3 o más completos en las 9 casillas.</summary>
        public static double ProbabilidadBonoOllas()
        {
            double total = 0.0;
            for (int i = 0; i < Simbolos.Length; i++) total += Simbolos[i].Peso;
            double p = Simbolos[SimboloCompleto].Peso / total;
            double q = 1.0 - p;

            const int casillas = Rodillos * Filas;
            double p0 = Math.Pow(q, casillas);
            double p1 = casillas * p * Math.Pow(q, casillas - 1);
            double p2 = (casillas * (casillas - 1) / 2.0) * p * p * Math.Pow(q, casillas - 2);
            return Math.Max(0.0, 1.0 - (p0 + p1 + p2));
        }

        /// <summary>Retorno teórico del bono de las ollas.</summary>
        public static double RetornoTeoricoBono()
        {
            double suma = 0.0;
            for (int i = 0; i < MultiplicadoresOllas.Length; i++)
                suma += MultiplicadoresOllas[i];
            double promedio = suma / MultiplicadoresOllas.Length;
            return ProbabilidadBonoOllas() * promedio;
        }

        /// <summary>Retorno teórico total por peso apostado (líneas + bono de ollas).</summary>
        public static double RetornoTeorico()
        {
            return RetornoTeoricoLineas() + RetornoTeoricoBono();
        }
    }
}
