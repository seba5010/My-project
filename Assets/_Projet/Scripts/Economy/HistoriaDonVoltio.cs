using UnityEngine;
using VillaDelChef.Save;

namespace VillaDelChef.Economy
{
    /// <summary>Frases y memoria de las visitas de Don Voltio (electricista de la luz).</summary>
    public static class HistoriaDonVoltio
    {
        public const string Nombre = "Don Voltio";
        public const string PersonajePelea = "electricista";

        private const int VisitasTotales = 5;

        private static readonly string[] PrimeraVisita =
        {
            "Buenas, vecino. Vengo por la luz. Si no pagai, la tengo que cortar.",
            "Ojo, que todavía estamos a tiempo. Paga ahora y seguimos como si nada.",
            "No es nada personal, compadre. Son las cuentas nomás."
        };

        private static readonly string[] SegundaVisita =
        {
            "Nos volvemos a ver, vecino. Ya cachai por qué vine.",
            "Otra vez la boleta atrasada. Yo quiero ayudarte, pero hay que ponerse al día.",
            "La última vez la pasamos; esta vez está más peluda."
        };

        private static readonly string[] TerceraVisita =
        {
            "Vine con el Michi. Hasta él anda preocupado por tu luz.",
            "El Michi me acompañó a cobrar. Dice que pagues, que quiere ver tele.",
            "Mi gato me miró feo cuando salimos. Parece que ya te conoce."
        };

        private static readonly string[] CuartaVisitaRevancha =
        {
            "La otra vez me ganaste, ¿ah? Ahora vengo con la revancha lista.",
            "No se me olvida esa pelea. Hoy ando con más pilas, vecino.",
            "La vez pasada me doblaste la mano. Veamos ahora."
        };

        private static readonly string[] CuartaVisitaNormal =
        {
            "Ya van varias veces, vecino. Esto ya parece costumbre.",
            "Cuarta visita y seguimos en las mismas. Pongámosle fin.",
            "Mira, yo paso harto por aquí. Mejor arreglémosla."
        };

        private static readonly string[] QuintaVisita =
        {
            "Vecino, te hago una tregua. Pero aprende: paga antes y te ahorras problemas.",
            "Ya somos conocidos. Tip de amigo: apenas llegue la boleta, págala.",
            "Última tregua de buena onda. Si pagas a tiempo, no me ves llegar así."
        };

        private static readonly string[] SaludoAlDia =
        {
            "¡Vecino! Pasaba nomás. Se ve que andai al día, bien ahí.",
            "Qué bueno verte al día. Así da gusto pasar a saludar.",
            "Todo pagado y en orden. Sigue así, vecino."
        };

        private static string ClaveVisitas => PartidaNuevaLimpieza.Clave("donvoltio_visitas");
        private static string ClaveUltimoResultado => PartidaNuevaLimpieza.Clave("donvoltio_ultimo");
        private static string ClaveBoletasAlDia => PartidaNuevaLimpieza.Clave("donvoltio_al_dia");

        // Resultado de la última visita: 0=nada, 1=pagó, 2=ganó pelea, 3=perdió/empató/abandonó, 4=cortó sin pelear
        public const int ResultadoNinguno = 0;
        public const int ResultadoPago = 1;
        public const int ResultadoGanoPelea = 2;
        public const int ResultadoPerdioPelea = 3;
        public const int ResultadoCorto = 4;

        public static int Visitas
        {
            get => Mathf.Max(0, PlayerPrefs.GetInt(ClaveVisitas, 0));
            private set { PlayerPrefs.SetInt(ClaveVisitas, Mathf.Max(0, value)); }
        }

        public static int UltimoResultado
        {
            get => PlayerPrefs.GetInt(ClaveUltimoResultado, ResultadoNinguno);
            private set { PlayerPrefs.SetInt(ClaveUltimoResultado, value); }
        }

        public static int BoletasSeguidasAlDia
        {
            get => Mathf.Max(0, PlayerPrefs.GetInt(ClaveBoletasAlDia, 0));
            private set { PlayerPrefs.SetInt(ClaveBoletasAlDia, Mathf.Max(0, value)); }
        }

        public static bool ClienteAlDia => BoletasSeguidasAlDia >= 3;

        public static void RegistrarVisita(int resultado)
        {
            Visitas = Visitas + 1;
            UltimoResultado = resultado;
            PlayerPrefs.Save();
        }

        public static void RegistrarBoletaPagada(bool aTiempo)
        {
            BoletasSeguidasAlDia = aTiempo ? BoletasSeguidasAlDia + 1 : 0;
            PlayerPrefs.Save();
        }

        public static string FraseVisita()
        {
            if (ClienteAlDia)
                return SaludoAlDia[Indice(SaludoAlDia.Length, Visitas)];

            int visita = Mathf.Clamp(Visitas + 1, 1, VisitasTotales);
            switch (visita)
            {
                case 1: return PrimeraVisita[Indice(PrimeraVisita.Length, Visitas)];
                case 2: return SegundaVisita[Indice(SegundaVisita.Length, Visitas)];
                case 3: return TerceraVisita[Indice(TerceraVisita.Length, Visitas)];
                case 4:
                    return UltimoResultado == ResultadoGanoPelea
                        ? CuartaVisitaRevancha[Indice(CuartaVisitaRevancha.Length, Visitas)]
                        : CuartaVisitaNormal[Indice(CuartaVisitaNormal.Length, Visitas)];
                default:
                    return QuintaVisita[Indice(QuintaVisita.Length, Visitas)];
            }
        }

        public static string FraseSaludoAlDia()
        {
            return SaludoAlDia[Indice(SaludoAlDia.Length, Visitas)];
        }

        private static int Indice(int cantidad, int semilla)
        {
            if (cantidad <= 0) return 0;
            int valor = semilla % cantidad;
            return valor < 0 ? valor + cantidad : valor;
        }
    }
}
