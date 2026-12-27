using System;

namespace VillaDelChef.Network.Modes
{
    public enum EleccionEmpate
    {
        Ninguna = 0,
        Empate = 1,
        Desempate = 2
    }

    public enum ResolucionEmpate
    {
        Pendiente = 0,
        Empatados = 1,
        JugarRonda4 = 2
    }

    /// <summary>
    /// Reglas puras del empate en Chef VS Chef y de la votación para quedar empatados o jugar la Ronda 4.
    /// Sin dependencia de MonoBehaviour para poder probarlas directamente en EditMode.
    /// </summary>
    public static class DesempateVs
    {
        public const float SegundosMenu = 15f;
        public const float SegundosEsperaRed = 25f;
        public const float DuracionRonda4Tablero = 60f;
        public const float DuracionGolpeDeOro = 15f;

        /// <summary>Semilla compartida para el tablero relámpago de la Ronda 4 en Solo Conecta 3.</summary>
        public static int SemillaRonda4(int semillaOriginal)
        {
            int derivada = unchecked(semillaOriginal ^ 0x4F1BBCDC);
            return derivada == 0 ? 1 : derivada;
        }

        /// <summary>Resuelve el modo Solo Conecta 3 tras las rondas normales (5 % de margen en ventas totales).</summary>
        public static string ResolverSoloConecta3(int rondasLocal, int rondasRival, int totalLocal, int totalRival)
        {
            if (rondasLocal != rondasRival) return rondasLocal > rondasRival ? "Local" : "Opponent";
            if (ChefVsChefController.EsEmpate(totalLocal, totalRival)) return "Empate";
            return totalLocal > totalRival ? "Local" : "Opponent";
        }

        /// <summary>
        /// Actualiza el marcador de Pura Pelea tras un asalto normal (máximo 3 asaltos, empate no da marca).
        /// </summary>
        public static void SiguienteAsaltoPuraPelea(
            ref int asaltosLocal,
            ref int asaltosRival,
            ResultadoAsalto resultado,
            int asaltoActual,
            out bool finPeleaNormal,
            out bool hayEmpatePartida)
        {
            if (resultado == ResultadoAsalto.GanaLocal) asaltosLocal++;
            else if (resultado == ResultadoAsalto.GanaRival) asaltosRival++;

            finPeleaNormal = asaltosLocal >= 2 || asaltosRival >= 2 || asaltoActual >= 3;
            hayEmpatePartida = finPeleaNormal && asaltosLocal == asaltosRival;
        }

        /// <summary>Estado de la votación entre los dos chefs tras un empate de partida.</summary>
        public sealed class Votacion
        {
            private EleccionEmpate _votoTemprano = EleccionEmpate.Ninguna;

            public bool EnVotacion { get; private set; }
            public EleccionEmpate MiEleccion { get; private set; } = EleccionEmpate.Ninguna;
            public EleccionEmpate SuEleccion { get; private set; } = EleccionEmpate.Ninguna;
            public ResolucionEmpate Resolucion { get; private set; } = ResolucionEmpate.Pendiente;
            public bool Resuelta => Resolucion != ResolucionEmpate.Pendiente;

            /// <summary>Limpia todo estado y cualquier voto temprano pendiente al iniciar o cerrar una partida.</summary>
            public void Limpiar()
            {
                EnVotacion = false;
                MiEleccion = EleccionEmpate.Ninguna;
                SuEleccion = EleccionEmpate.Ninguna;
                _votoTemprano = EleccionEmpate.Ninguna;
                Resolucion = ResolucionEmpate.Pendiente;
            }

            public void Iniciar()
            {
                EnVotacion = true;
                MiEleccion = EleccionEmpate.Ninguna;
                SuEleccion = _votoTemprano;
                _votoTemprano = EleccionEmpate.Ninguna;
                Resolucion = ResolucionEmpate.Pendiente;
                Evaluar();
            }

            public static bool EsValorValido(int choice) =>
                choice == (int)EleccionEmpate.Empate || choice == (int)EleccionEmpate.Desempate;

            public bool VotarLocal(int choice)
            {
                if (!EnVotacion || Resuelta || MiEleccion != EleccionEmpate.Ninguna || !EsValorValido(choice))
                    return false;
                MiEleccion = (EleccionEmpate)choice;
                Evaluar();
                return true;
            }

            public bool RecibirVotoRival(int choice)
            {
                if (!EsValorValido(choice))
                    return false;
                if (!EnVotacion)
                {
                    if (_votoTemprano != EleccionEmpate.Ninguna)
                        return false;
                    _votoTemprano = (EleccionEmpate)choice;
                    return true;
                }
                if (Resuelta || SuEleccion != EleccionEmpate.Ninguna)
                    return false;
                SuEleccion = (EleccionEmpate)choice;
                Evaluar();
                return true;
            }

            /// <summary>Al vencer los 15 s locales sin elegir, el jugador vota Empate (1) para enviarlo al rival.</summary>
            public bool AgotarTiempoLocal(out int choiceAEnviar)
            {
                choiceAEnviar = (int)EleccionEmpate.Empate;
                if (!EnVotacion || Resuelta || MiEleccion != EleccionEmpate.Ninguna)
                    return false;
                MiEleccion = EleccionEmpate.Empate;
                Evaluar();
                return true;
            }

            /// <summary>Si en 25 s no llega la elección del otro chef, la partida queda empatada.</summary>
            public bool AgotarEsperaRival()
            {
                if (!EnVotacion || Resuelta) return false;
                if (SuEleccion == EleccionEmpate.Ninguna) SuEleccion = EleccionEmpate.Empate;
                if (MiEleccion == EleccionEmpate.Ninguna) MiEleccion = EleccionEmpate.Empate;
                Resolucion = ResolucionEmpate.Empatados;
                return true;
            }

            /// <summary>
            /// Si este equipo ya había resuelto Ronda 4 pero recibe Empate por timeout del rival
            /// antes de iniciar la ronda, revierte a Empatados para no terminar distinto.
            /// </summary>
            public bool ForzarEmpatePorTimeout()
            {
                if (!EnVotacion || Resolucion != ResolucionEmpate.JugarRonda4) return false;
                SuEleccion = EleccionEmpate.Empate;
                Resolucion = ResolucionEmpate.Empatados;
                return true;
            }

            private void Evaluar()
            {
                if (MiEleccion == EleccionEmpate.Empate || SuEleccion == EleccionEmpate.Empate)
                {
                    Resolucion = ResolucionEmpate.Empatados;
                }
                else if (MiEleccion == EleccionEmpate.Desempate && SuEleccion == EleccionEmpate.Desempate)
                {
                    Resolucion = ResolucionEmpate.JugarRonda4;
                }
            }
        }
    }
}
