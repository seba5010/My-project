using System;

namespace VillaDelChef.Network.Modes
{
    public enum GolpePelea
    {
        Ninguno = 0,
        Rapido = 1,
        Fuerte = 2,
        Cubrirse = 3
    }

    /// <summary>
    /// Pelea de desempate. Los dos eligen a la vez, por eso el retraso de internet no le da ventaja a nadie:
    /// el rápido se adelanta al fuerte, el fuerte rompe la guardia y la guardia responde al rápido.
    /// </summary>
    public sealed class PeleaLogica
    {
        public const int VidaInicial = 3;
        public const int RondasMaximas = 9;

        public int VidaLocal { get; private set; } = VidaInicial;
        public int VidaRival { get; private set; } = VidaInicial;
        public int Ronda { get; private set; } = 1;
        public bool Terminada => VidaLocal <= 0 || VidaRival <= 0 || Ronda > RondasMaximas;

        /// <summary>1 = gana el primero, -1 = gana el segundo, 0 = nadie recibe daño.</summary>
        public static int Comparar(GolpePelea a, GolpePelea b)
        {
            if (a == b) return 0;
            if (b == GolpePelea.Ninguno) return a == GolpePelea.Cubrirse ? 0 : 1;
            if (a == GolpePelea.Ninguno) return b == GolpePelea.Cubrirse ? 0 : -1;
            bool gana = a == GolpePelea.Rapido && b == GolpePelea.Fuerte
                || a == GolpePelea.Fuerte && b == GolpePelea.Cubrirse
                || a == GolpePelea.Cubrirse && b == GolpePelea.Rapido;
            return gana ? 1 : -1;
        }

        public int Jugar(GolpePelea local, GolpePelea rival)
        {
            if (Terminada) throw new InvalidOperationException("La pelea ya terminó.");
            int resultado = Comparar(local, rival);
            if (resultado > 0) VidaRival--;
            else if (resultado < 0) VidaLocal--;
            Ronda++;
            return resultado;
        }

        /// <summary>
        /// Quién queda en pie. Si se acaban las rondas con la misma vida gana quien vendió más,
        /// y si ni así hay diferencia decide la semilla que comparten los dos equipos.
        /// </summary>
        public bool GanaLocal(int ventasLocal, int ventasRival, int semilla, bool soyAnfitrion)
        {
            if (VidaLocal != VidaRival) return VidaLocal > VidaRival;
            if (ventasLocal != ventasRival) return ventasLocal > ventasRival;
            return (semilla & 1) == 0 == soyAnfitrion;
        }
    }
}
