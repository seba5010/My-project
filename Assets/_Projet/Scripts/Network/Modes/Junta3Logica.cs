using System;
using System.Collections.Generic;

namespace VillaDelChef.Network.Modes
{
    /// <summary>
    /// Reglas del tablero "junta 3 platillos", sin nada de pantalla. Con la misma semilla y las mismas jugadas
    /// el resultado es idéntico, así cada equipo puede mostrar también el tablero del rival.
    /// </summary>
    public sealed class Junta3Logica
    {
        public const int Lado = 7;
        public const int Tipos = 6;
        private const int Vacia = -1;

        public readonly struct Celda : IEquatable<Celda>
        {
            public readonly int X;
            public readonly int Y; // 0 = fila de abajo
            public Celda(int x, int y) { X = x; Y = y; }
            public bool Dentro => X >= 0 && X < Lado && Y >= 0 && Y < Lado;
            public bool EsVecina(Celda o) => Math.Abs(X - o.X) + Math.Abs(Y - o.Y) == 1;
            public bool Equals(Celda o) => X == o.X && Y == o.Y;
            public override bool Equals(object obj) => obj is Celda c && Equals(c);
            public override int GetHashCode() => Y * Lado + X;
        }

        public sealed class Grupo
        {
            public int Tipo;
            public readonly List<Celda> Celdas = new List<Celda>();
        }

        public readonly struct Caida
        {
            public readonly int X, Desde, Hasta; // Desde >= Lado: platillo nuevo que entra por arriba
            public Caida(int x, int desde, int hasta) { X = x; Desde = desde; Hasta = hasta; }
        }

        private readonly int[,] _fichas = new int[Lado, Lado];
        // Cada columna repone en su propio orden: jugar distinto no cambia la suerte de cada chef.
        private readonly Random[] _reponer = new Random[Lado];
        private readonly Random _mezclar;

        public Junta3Logica(int semilla)
        {
            _mezclar = new Random(semilla);
            for (int x = 0; x < Lado; x++) _reponer[x] = new Random(unchecked(semilla * 31 + x + 1));
            do
            {
                for (int x = 0; x < Lado; x++)
                    for (int y = 0; y < Lado; y++)
                        do _fichas[x, y] = _mezclar.Next(Tipos);
                        while (Repetida(x, y, -1, 0) || Repetida(x, y, 0, -1));
            }
            while (!BuscarJugada(out _, out _));
        }

        public int this[Celda c] => _fichas[c.X, c.Y];
        public int this[int x, int y] => _fichas[x, y];

        /// <summary>Cambia dos platillos vecinos. Si no juntan nada, los deja como estaban y devuelve false.</summary>
        public bool Intercambiar(Celda a, Celda b)
        {
            if (!JuntaAlgo(a, b)) return false;
            Cambiar(a, b);
            return true;
        }

        /// <summary>Quita los grupos que haya. Devuelve una lista vacía cuando el tablero está quieto.</summary>
        public List<Grupo> Quitar()
        {
            var grupos = BuscarGrupos();
            foreach (var g in grupos)
                foreach (var c in g.Celdas) _fichas[c.X, c.Y] = Vacia;
            return grupos;
        }

        /// <summary>Hace caer los platillos sobre los huecos y repone por arriba.</summary>
        public List<Caida> Caer()
        {
            var caidas = new List<Caida>();
            for (int x = 0; x < Lado; x++)
            {
                int libre = 0;
                for (int y = 0; y < Lado; y++)
                {
                    if (_fichas[x, y] == Vacia) continue;
                    if (y != libre)
                    {
                        _fichas[x, libre] = _fichas[x, y];
                        _fichas[x, y] = Vacia;
                        caidas.Add(new Caida(x, y, libre));
                    }
                    libre++;
                }
                for (int arriba = Lado; libre < Lado; libre++, arriba++)
                {
                    _fichas[x, libre] = _reponer[x].Next(Tipos);
                    caidas.Add(new Caida(x, arriba, libre));
                }
            }
            return caidas;
        }

        /// <summary>Mezcla el tablero si ya no queda ninguna jugada. Devuelve true si tuvo que mezclar.</summary>
        public bool MezclarSiHaceFalta()
        {
            if (BuscarJugada(out _, out _)) return false;
            do
            {
                for (int i = Lado * Lado - 1; i > 0; i--)
                {
                    int j = _mezclar.Next(i + 1);
                    Cambiar(new Celda(i % Lado, i / Lado), new Celda(j % Lado, j / Lado));
                }
            }
            while (BuscarGrupos().Count > 0 || !BuscarJugada(out _, out _));
            return true;
        }

        public bool BuscarJugada(out Celda a, out Celda b)
        {
            var jugadas = Jugadas();
            a = jugadas.Count > 0 ? jugadas[0].Key : default;
            b = jugadas.Count > 0 ? jugadas[0].Value : default;
            return jugadas.Count > 0;
        }

        public List<KeyValuePair<Celda, Celda>> Jugadas()
        {
            var jugadas = new List<KeyValuePair<Celda, Celda>>();
            for (int y = 0; y < Lado; y++)
                for (int x = 0; x < Lado; x++)
                {
                    var a = new Celda(x, y);
                    var derecha = new Celda(x + 1, y);
                    var arriba = new Celda(x, y + 1);
                    if (JuntaAlgo(a, derecha)) jugadas.Add(new KeyValuePair<Celda, Celda>(a, derecha));
                    if (JuntaAlgo(a, arriba)) jugadas.Add(new KeyValuePair<Celda, Celda>(a, arriba));
                }
            return jugadas;
        }

        private bool JuntaAlgo(Celda a, Celda b)
        {
            if (!a.Dentro || !b.Dentro || !a.EsVecina(b) || this[a] == this[b]) return false;
            Cambiar(a, b);
            bool junta = Tramo(a) || Tramo(b);
            Cambiar(a, b);
            return junta;
        }

        private bool Tramo(Celda c) => 1 + Contar(c, 1, 0) + Contar(c, -1, 0) >= 3 || 1 + Contar(c, 0, 1) + Contar(c, 0, -1) >= 3;

        private int Contar(Celda c, int dx, int dy)
        {
            int total = 0;
            for (var o = new Celda(c.X + dx, c.Y + dy); o.Dentro && this[o] == this[c]; o = new Celda(o.X + dx, o.Y + dy)) total++;
            return total;
        }

        private bool Repetida(int x, int y, int dx, int dy) =>
            x + 2 * dx >= 0 && y + 2 * dy >= 0 && _fichas[x + dx, y + dy] == _fichas[x, y] && _fichas[x + 2 * dx, y + 2 * dy] == _fichas[x, y];

        private List<Grupo> BuscarGrupos()
        {
            var marcadas = new bool[Lado, Lado];
            for (int y = 0; y < Lado; y++)
                for (int x = 0; x < Lado; x++)
                    if (_fichas[x, y] != Vacia) marcadas[x, y] = Tramo(new Celda(x, y));

            // Las marcadas del mismo platillo que se tocan son una sola venta (también en L o en T).
            var grupos = new List<Grupo>();
            var porVer = new Stack<Celda>();
            for (int y = 0; y < Lado; y++)
                for (int x = 0; x < Lado; x++)
                {
                    if (!marcadas[x, y]) continue;
                    var grupo = new Grupo { Tipo = _fichas[x, y] };
                    marcadas[x, y] = false;
                    porVer.Push(new Celda(x, y));
                    while (porVer.Count > 0)
                    {
                        var c = porVer.Pop();
                        grupo.Celdas.Add(c);
                        Visitar(new Celda(c.X + 1, c.Y));
                        Visitar(new Celda(c.X - 1, c.Y));
                        Visitar(new Celda(c.X, c.Y + 1));
                        Visitar(new Celda(c.X, c.Y - 1));
                    }
                    grupos.Add(grupo);

                    void Visitar(Celda v)
                    {
                        if (!v.Dentro || !marcadas[v.X, v.Y] || this[v] != grupo.Tipo) return;
                        marcadas[v.X, v.Y] = false;
                        porVer.Push(v);
                    }
                }
            return grupos;
        }

        private void Cambiar(Celda a, Celda b)
        {
            int t = _fichas[a.X, a.Y];
            _fichas[a.X, a.Y] = _fichas[b.X, b.Y];
            _fichas[b.X, b.Y] = t;
        }
    }
}
