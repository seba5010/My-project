using System;

namespace VillaDelChef.Network.Modes
{
    public sealed class EntrenamientoReglas
    {
        public enum Accion { Puno, Patada, Gancho, Defensa }
        public const float Duracion = 45f;
        public const int MaxPagos = 3;
        public int Puntos { get; private set; }
        public int Combo { get; private set; }
        public Accion Pedido { get; private set; }
        public float Objetivo { get; private set; }
        public float Tiempo { get; private set; }
        public bool Terminado => Tiempo >= Duracion;
        public bool ATiempo => Math.Abs(Tiempo - Objetivo) <= .24f;
        private readonly Random azar;

        public EntrenamientoReglas(int semilla)
        {
            azar = new Random(semilla);
            Proximo();
        }
        private void Proximo()
        {
            Objetivo = Tiempo + 1.35f - Math.Min(Combo, 10) * .04f;
            Pedido = (Accion)azar.Next(4);
        }
        public bool Avanzar(float segundos, Accion? entrada)
        {
            if (Terminado) return false;
            Tiempo = Math.Min(Duracion, Tiempo + Math.Max(0f, segundos));
            if (Terminado || (!entrada.HasValue && Tiempo <= Objetivo + .24f)) return false;
            bool bien = entrada == Pedido && ATiempo;
            Combo = bien ? Combo + 1 : 0;
            if (bien) Puntos += 10 + Math.Min(Combo - 1, 10);
            Proximo();
            return bien;
        }
        public int Premio(int pagos) => Terminado && pagos >= 0 && pagos < MaxPagos ? Math.Min(500, Puntos) : 0;
    }
}
