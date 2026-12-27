using System;
using System.Collections.Generic;
using UnityEngine;

namespace VillaDelChef.URBAN.Interiores
{
    public readonly struct PasoPilaInterior
    {
        public readonly string IdInterior;
        public readonly string IdPaso;
        public readonly float LlegadaX;
        public readonly float LlegadaY;

        public PasoPilaInterior(string idInterior, string idPaso, float llegadaX, float llegadaY)
        {
            IdInterior = idInterior ?? string.Empty;
            IdPaso = idPaso ?? string.Empty;
            LlegadaX = llegadaX;
            LlegadaY = llegadaY;
        }
    }

    public readonly struct ResultadoPasoInterior
    {
        public readonly bool Valido;
        public readonly bool SalirALaCiudad;
        public readonly InteriorLocalDatos DatosDestino;
        public readonly Vector2 LlegadaPx;
        public readonly string MensajeError;

        public ResultadoPasoInterior(
            bool valido,
            bool salirALaCiudad,
            InteriorLocalDatos datosDestino,
            Vector2 llegadaPx,
            string mensajeError)
        {
            Valido = valido;
            SalirALaCiudad = salirALaCiudad;
            DatosDestino = datosDestino;
            LlegadaPx = llegadaPx;
            MensajeError = mensajeError ?? string.Empty;
        }
    }

    /// <summary>
    /// Mantiene la pila de recorrido entre interiores del mismo edificio (pisos, salas y @volver)
    /// y resuelve el destino y la posición de llegada sin depender de escenas ni MonoBehaviours.
    /// </summary>
    public sealed class RecorridoInterior
    {
        public const string DestinoVolver = "@volver";

        public static RecorridoInterior Actual { get; } = new RecorridoInterior();

        private readonly List<PasoPilaInterior> _pila = new List<PasoPilaInterior>();

        public int Profundidad => _pila.Count;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Actual.Limpiar();
        }

        public void Limpiar()
        {
            _pila.Clear();
        }

        public bool TryPeek(out PasoPilaInterior top)
        {
            if (_pila.Count == 0)
            {
                top = default;
                return false;
            }
            top = _pila[_pila.Count - 1];
            return true;
        }

        public ResultadoPasoInterior ResolverYAvanzar(
            InteriorLocalDatos datosActual,
            string idPaso,
            Func<string, InteriorLocalDatos> cargador = null)
        {
            if (datosActual == null || string.IsNullOrWhiteSpace(idPaso))
            {
                return new ResultadoPasoInterior(false, false, null, Vector2.zero, "Interior o paso no especificado.");
            }

            InteriorPasoDatos paso = BuscarPasoPorId(datosActual, idPaso.Trim());
            if (paso == null)
            {
                return new ResultadoPasoInterior(false, false, null, Vector2.zero, $"No se encontró el paso '{idPaso}' en '{datosActual.id}'.");
            }

            if (string.IsNullOrWhiteSpace(paso.destino))
            {
                return new ResultadoPasoInterior(false, false, null, Vector2.zero, $"El paso '{paso.id}' no tiene destino.");
            }

            Func<string, InteriorLocalDatos> resolver = cargador ?? InteriorLocalCatalogo.Cargar;
            string destinoId = paso.destino.Trim();

            if (string.Equals(destinoId, DestinoVolver, StringComparison.OrdinalIgnoreCase))
            {
                if (_pila.Count == 0)
                {
                    return new ResultadoPasoInterior(true, true, null, Vector2.zero, string.Empty);
                }

                PasoPilaInterior retorno = _pila[_pila.Count - 1];
                InteriorLocalDatos datosRetorno = resolver(retorno.IdInterior);
                if (datosRetorno == null)
                {
                    return new ResultadoPasoInterior(false, false, null, Vector2.zero, $"No se pudo cargar el interior de regreso '{retorno.IdInterior}'.");
                }

                _pila.RemoveAt(_pila.Count - 1);
                return new ResultadoPasoInterior(
                    true,
                    false,
                    datosRetorno,
                    new Vector2(retorno.LlegadaX, retorno.LlegadaY),
                    string.Empty);
            }

            InteriorLocalDatos datosDestino = resolver(destinoId);
            if (datosDestino == null)
            {
                return new ResultadoPasoInterior(false, false, null, Vector2.zero, $"El interior de destino '{destinoId}' no existe o no es válido.");
            }

            Vector2 llegadaPx = ResolverLlegada(datosActual.id, paso, datosDestino);
            _pila.Add(new PasoPilaInterior(datosActual.id, paso.id, paso.llegadaX, paso.llegadaY));

            return new ResultadoPasoInterior(true, false, datosDestino, llegadaPx, string.Empty);
        }

        public static Vector2 ResolverLlegada(
            string idInteriorOrigen,
            InteriorPasoDatos pasoOrigen,
            InteriorLocalDatos datosDestino)
        {
            if (datosDestino == null) return Vector2.zero;

            if (pasoOrigen != null && datosDestino.pasos != null)
            {
                if (!string.IsNullOrWhiteSpace(pasoOrigen.destinoPaso))
                {
                    InteriorPasoDatos porId = BuscarPasoPorId(datosDestino, pasoOrigen.destinoPaso.Trim());
                    if (porId != null)
                    {
                        return new Vector2(porId.llegadaX, porId.llegadaY);
                    }
                }
                else if (!string.IsNullOrWhiteSpace(idInteriorOrigen))
                {
                    string origen = idInteriorOrigen.Trim();
                    for (int i = 0; i < datosDestino.pasos.Count; i++)
                    {
                        InteriorPasoDatos candidato = datosDestino.pasos[i];
                        if (candidato != null &&
                            !string.IsNullOrWhiteSpace(candidato.destino) &&
                            string.Equals(candidato.destino.Trim(), origen, StringComparison.OrdinalIgnoreCase))
                        {
                            return new Vector2(candidato.llegadaX, candidato.llegadaY);
                        }
                    }
                }
            }

            return new Vector2(datosDestino.entradaX, datosDestino.entradaY);
        }

        private static InteriorPasoDatos BuscarPasoPorId(InteriorLocalDatos datos, string idPaso)
        {
            if (datos?.pasos == null || string.IsNullOrWhiteSpace(idPaso)) return null;
            for (int i = 0; i < datos.pasos.Count; i++)
            {
                InteriorPasoDatos p = datos.pasos[i];
                if (p != null && !string.IsNullOrWhiteSpace(p.id) &&
                    string.Equals(p.id.Trim(), idPaso, StringComparison.OrdinalIgnoreCase))
                {
                    return p;
                }
            }
            return null;
        }
    }
}
