using System;
using System.Threading.Tasks;
using UnityEngine;

namespace VillaDelChef.Network.Transport
{
    /// <summary>
    /// Espera compartida por todos los clientes del servidor. Tras un fallo de conexión nadie vuelve
    /// a intentar hasta que pase el plazo (30 s, 1, 2, 5 y 10 min), salvo que el jugador lo pida.
    /// </summary>
    public static class EsperaServidor
    {
        public static readonly float[] Segundos = { 30f, 60f, 120f, 300f, 600f };
        public const int PlazoPantallaMs = 8000;
        public const string Mensaje = "Sin conexión con el servidor";

        /// <summary>Reloj en segundos; las pruebas lo reemplazan.</summary>
        public static Func<double> Reloj = () => Time.realtimeSinceStartupAsDouble;

        private static double _proximo;

        public static int Fallos { get; private set; }
        public static double FaltanSegundos => Math.Max(0d, _proximo - Reloj());
        public static bool PuedeIntentar => Reloj() >= _proximo;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reiniciar()
        {
            Fallos = 0;
            _proximo = 0d;
        }

        /// <summary>El jugador abrió una pantalla o pidió reintentar. No borra la cuenta de fallos.</summary>
        public static void Forzar() => _proximo = 0d;

        /// <summary>Anota el resultado de un pedido HTTP: sin respuesta (0) o error 5xx es un fallo.</summary>
        public static void Registrar(long codigoHttp)
        {
            if (codigoHttp != 0 && codigoHttp < 500)
            {
                Reiniciar();
                return;
            }
            // Varios pedidos lanzados juntos cuentan como un solo fallo.
            if (!PuedeIntentar) return;
            _proximo = Reloj() + Segundos[Math.Min(Fallos, Segundos.Length - 1)];
            Fallos++;
        }

        /// <summary>false si la tarea sigue pendiente al cumplirse el plazo de la pantalla.</summary>
        public static async Task<bool> EnPlazo(Task tarea, int milisegundos = PlazoPantallaMs) =>
            tarea.IsCompleted || await Task.WhenAny(tarea, Task.Delay(milisegundos)) == tarea;
    }
}
