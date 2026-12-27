using System;
using System.Collections.Generic;
using VillaDelChef.Network.Modes;
using Celda = VillaDelChef.Network.Modes.Junta3Logica.Celda;

namespace VillaDelChef.Casino
{
    /// <summary>
    /// Metas, premios y reglas de costo de Junta y Gana (una sola clase de constantes para ajustar fácil).
    /// </summary>
    public static class JuntaYGanaMetas
    {
        public const int JugadasTotales = 20;
        public const int PuntosPorPlatillo = 10;
        public const int TopeMultiplicadorCadena = 4;
        public const int CostoEntrada = 2000;
        public const int MaxPartidasPagadasPorDia = 3;

        // Medido con 1.500 partidas simuladas: quien juega al azar recupera cerca de $780 por entrada,
        // quien pone atención cerca de $1.600 y quien busca siempre la mejor jugada cerca de $2.750.
        public static readonly int[] MetasPuntos = { 2800, 3800, 5000, 6500 };
        public static readonly int[] PremiosPesos = { 1000, 2000, 4000, 8000 };

        public static int PremioPorPuntaje(int puntaje)
        {
            int premio = 0;
            for (int i = 0; i < MetasPuntos.Length; i++)
            {
                if (puntaje >= MetasPuntos[i])
                    premio = PremiosPesos[i];
            }
            return premio;
        }
    }

    /// <summary>
    /// Lógica pura de Junta y Gana para una persona: usa Junta3Logica sin modificarla.
    /// 20 jugadas sin reloj; los cambios inválidos no gastan jugada.
    /// </summary>
    public sealed class JuntaYGanaLogica
    {
        public Junta3Logica Tablero { get; }
        public bool EsPractica { get; }
        public int JugadasRestantes { get; private set; }
        public int Puntaje { get; private set; }
        public bool Terminada => JugadasRestantes <= 0;

        public int PremioActual => EsPractica ? 0 : JuntaYGanaMetas.PremioPorPuntaje(Puntaje);

        public JuntaYGanaLogica(int semilla, bool esPractica = false)
        {
            Tablero = new Junta3Logica(semilla);
            EsPractica = esPractica;
            JugadasRestantes = JuntaYGanaMetas.JugadasTotales;
            Puntaje = 0;
        }

        /// <summary>
        /// Intenta intercambiar dos celdas vecinas. Si no junta nada, devuelve false y NO gasta jugada.
        /// </summary>
        public bool IntentarIntercambio(Celda a, Celda b)
        {
            if (Terminada) return false;
            if (!Tablero.Intercambiar(a, b)) return false;
            JugadasRestantes--;
            return true;
        }

        /// <summary>Calcula los puntos de una lista de grupos eliminados en la cadena actual (1..N).</summary>
        public static int CalcularPuntosPaso(List<Junta3Logica.Grupo> grupos, int cadena)
        {
            if (grupos == null || grupos.Count == 0) return 0;
            int multCadena = Math.Max(1, Math.Min(cadena, JuntaYGanaMetas.TopeMultiplicadorCadena));
            int total = 0;
            for (int i = 0; i < grupos.Count; i++)
            {
                var g = grupos[i];
                if (g == null) continue;
                int n = g.Celdas.Count;
                int multGrupo = n >= 5 ? 3 : (n == 4 ? 2 : 1);
                total += n * JuntaYGanaMetas.PuntosPorPlatillo * multGrupo * multCadena;
            }
            return total;
        }

        public void SumarPuntos(int puntos)
        {
            if (puntos > 0) Puntaje += puntos;
        }

        /// <summary>Resuelve todas las cascadas en modo instantáneo (para simulación/pruebas).</summary>
        public int ResolverCascadasInstantaneo()
        {
            int ganado = 0;
            for (int cadena = 1; ; cadena++)
            {
                var grupos = Tablero.Quitar();
                if (grupos.Count == 0) break;
                int pts = CalcularPuntosPaso(grupos, cadena);
                ganado += pts;
                Puntaje += pts;
                Tablero.Caer();
            }
            Tablero.MezclarSiHaceFalta();
            return ganado;
        }

        /// <summary>
        /// Calcula los puntos que da una jugada en su primer paso (sin mutar el tablero),
        /// útil para estrategias de simulación o pistas.
        /// </summary>
        public static int EvaluarPrimerPaso(Junta3Logica tablero, Celda a, Celda b)
        {
            // Para no mutar el tablero original, buscamos grupos sobre una copia rápida o simulamos.
            // Como Junta3Logica no expone clonado, creamos una evaluación local sobre la grilla 7x7.
            int L = Junta3Logica.Lado;
            int[,] g = new int[L, L];
            for (int x = 0; x < L; x++)
                for (int y = 0; y < L; y++)
                    g[x, y] = tablero[x, y];

            int tmp = g[a.X, a.Y];
            g[a.X, a.Y] = g[b.X, b.Y];
            g[b.X, b.Y] = tmp;

            var marcadas = new bool[L, L];
            int[] dx = { 1, 0, 1, 1 };
            int[] dy = { 0, 1, 1, -1 };

            for (int y = 0; y < L; y++)
            {
                for (int x = 0; x < L; x++)
                {
                    int tipo = g[x, y];
                    for (int r = 0; r < 4; r++)
                    {
                        int c = 1;
                        for (int k = 1; ; k++)
                        {
                            int nx = x + dx[r] * k, ny = y + dy[r] * k;
                            if (nx < 0 || nx >= L || ny < 0 || ny >= L || g[nx, ny] != tipo) break;
                            c++;
                        }
                        for (int k = 1; ; k++)
                        {
                            int nx = x - dx[r] * k, ny = y - dy[r] * k;
                            if (nx < 0 || nx >= L || ny < 0 || ny >= L || g[nx, ny] != tipo) break;
                            c++;
                        }
                        if (c >= 3) { marcadas[x, y] = true; break; }
                    }
                }
            }

            int total = 0;
            var pila = new Stack<Celda>();
            for (int y = 0; y < L; y++)
            {
                for (int x = 0; x < L; x++)
                {
                    if (!marcadas[x, y]) continue;
                    int tipo = g[x, y];
                    int count = 0;
                    marcadas[x, y] = false;
                    pila.Push(new Celda(x, y));
                    while (pila.Count > 0)
                    {
                        var c = pila.Pop();
                        count++;
                        for (int r = 0; r < 4; r++)
                        {
                            TryPush(c.X + dx[r], c.Y + dy[r]);
                            TryPush(c.X - dx[r], c.Y - dy[r]);
                        }
                    }
                    int multGrupo = count >= 5 ? 3 : (count == 4 ? 2 : 1);
                    total += count * JuntaYGanaMetas.PuntosPorPlatillo * multGrupo;

                    void TryPush(int nx, int ny)
                    {
                        if (nx < 0 || nx >= L || ny < 0 || ny >= L) return;
                        if (!marcadas[nx, ny] || g[nx, ny] != tipo) return;
                        marcadas[nx, ny] = false;
                        pila.Push(new Celda(nx, ny));
                    }
                }
            }

            return total;
        }
    }
}
