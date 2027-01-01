using System;
using System.Collections.Generic;
using UnityEngine;

namespace VillaDelChef.URBAN.Interiores
{
    [Serializable]
    public class InteriorRectanguloDatos
    {
        public float x;
        public float y;
        public float ancho;
        public float alto;
    }

    [Serializable]
    public class InteriorMuebleDatos
    {
        public string sprite;
        public float x;
        public float pieY;
        public float desdePieSprite;
        public InteriorRectanguloDatos colisionador;
    }

    [Serializable]
    public class InteriorPuntoDatos
    {
        public string id;
        public float x;
        public float y;
        public float radio = 26f;
        public string texto;
        public string accion;
        public string dice;
    }

    [Serializable]
    public class InteriorPersonaDatos
    {
        public string personaje;
        public float x;
        public float pieY;
        public string mirada = "abajo";
    }

    [Serializable]
    public class InteriorPasoDatos
    {
        public string id;
        public float x;
        public float y;
        public float radio = 26f;
        public string destino;
        public string destinoPaso;
        public string texto;
        public float llegadaX;
        public float llegadaY;
    }

    [Serializable]
    public class InteriorLocalDatos
    {
        public string id;
        public string nombre;
        public float anchoPx;
        public float altoPx;
        public string fondo;
        public float entradaX;
        public float entradaY;
        public InteriorRectanguloDatos salida;
        public List<InteriorRectanguloDatos> muros = new List<InteriorRectanguloDatos>();
        public List<InteriorMuebleDatos> muebles = new List<InteriorMuebleDatos>();
        public List<InteriorPuntoDatos> puntos = new List<InteriorPuntoDatos>();
        public List<InteriorPersonaDatos> personas = new List<InteriorPersonaDatos>();
        public List<InteriorPasoDatos> pasos = new List<InteriorPasoDatos>();
    }

    /// <summary>
    /// Carga y valida definiciones JSON de interiores desde Resources/Interiores/{id}.json.
    /// Todas las medidas estan en pixeles con origen (0,0) en la esquina inferior izquierda (y hacia arriba).
    /// </summary>
    public static class InteriorLocalCatalogo
    {
        public const float PxPorCasilla = 32f;
        private const string CarpetaResources = "Interiores";

        public static bool Existe(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return false;
            TextAsset asset = Resources.Load<TextAsset>($"{CarpetaResources}/{id.Trim()}");
            return asset != null && !string.IsNullOrWhiteSpace(asset.text);
        }

        public static bool TieneDatosYFondo(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return false;
            TextAsset asset = Resources.Load<TextAsset>($"{CarpetaResources}/{id.Trim()}");
            if (asset == null || string.IsNullOrWhiteSpace(asset.text)) return false;

            InteriorLocalDatos datos;
            try
            {
                datos = JsonUtility.FromJson<InteriorLocalDatos>(asset.text);
            }
            catch
            {
                return false;
            }

            if (datos == null || string.IsNullOrWhiteSpace(datos.fondo)) return false;
            if (datos.id == "gimnasio") return VillaDelChef.UI.Multiplayer.GimnasioUI.Disponible;
            return Resources.Load<Sprite>(datos.fondo.Trim()) != null;
        }

        public static InteriorLocalDatos Cargar(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                Debug.LogWarning("[InteriorLocalCatalogo] ID de interior vacio o nulo.");
                return null;
            }

            string ruta = $"{CarpetaResources}/{id.Trim()}";
            TextAsset asset = Resources.Load<TextAsset>(ruta);
            if (asset == null || string.IsNullOrWhiteSpace(asset.text))
            {
                Debug.LogWarning($"[InteriorLocalCatalogo] No se encontro el archivo Resources/{ruta}.json.");
                return null;
            }

            return CargarDesdeJson(asset.text, id.Trim());
        }

        public static InteriorLocalDatos CargarDesdeJson(string json, string idContexto = null)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                Debug.LogWarning($"[InteriorLocalCatalogo] JSON vacio para '{idContexto ?? "desconocido"}'.");
                return null;
            }

            InteriorLocalDatos datos;
            try
            {
                datos = JsonUtility.FromJson<InteriorLocalDatos>(json);
                if (datos?.id == "gimnasio") datos.nombre = VillaDelChef.Network.Modes.EscenarioPelea.NombreGimnasio;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[InteriorLocalCatalogo] Error al leer JSON de '{idContexto ?? "desconocido"}': {ex.Message}");
                return null;
            }

            NormalizarListas(datos);

            if (!Validar(datos, out string error))
            {
                Debug.LogWarning($"[InteriorLocalCatalogo] Datos invalidos en '{idContexto ?? datos?.id ?? "desconocido"}': {error}");
                return null;
            }

            return datos;
        }

        private static void NormalizarListas(InteriorLocalDatos datos)
        {
            if (datos == null) return;
            if (datos.muros == null) datos.muros = new List<InteriorRectanguloDatos>();
            if (datos.muebles == null) datos.muebles = new List<InteriorMuebleDatos>();
            if (datos.puntos == null) datos.puntos = new List<InteriorPuntoDatos>();
            if (datos.personas == null) datos.personas = new List<InteriorPersonaDatos>();
            if (datos.pasos == null) datos.pasos = new List<InteriorPasoDatos>();
        }

        public static bool Validar(InteriorLocalDatos datos, out string error)
        {
            if (datos == null)
            {
                error = "El objeto de datos es nulo.";
                return false;
            }

            NormalizarListas(datos);

            if (string.IsNullOrWhiteSpace(datos.id))
            {
                error = "Falta el campo 'id'.";
                return false;
            }

            if (datos.anchoPx <= 0f || datos.altoPx <= 0f)
            {
                error = $"Las medidas del salon deben ser positivas (actual: {datos.anchoPx}x{datos.altoPx}).";
                return false;
            }

            if (datos.entradaX < 0f || datos.entradaX > datos.anchoPx ||
                datos.entradaY < 0f || datos.entradaY > datos.altoPx)
            {
                error = $"La entrada ({datos.entradaX}, {datos.entradaY}) esta fuera del salon ({datos.anchoPx}x{datos.altoPx}).";
                return false;
            }

            bool tienePasos = datos.pasos != null && datos.pasos.Count > 0;
            bool salidaPositiva = datos.salida != null && datos.salida.ancho > 0f && datos.salida.alto > 0f;
            if (!salidaPositiva)
            {
                if (!tienePasos)
                {
                    error = "La zona de 'salida' debe tener ancho y alto positivos.";
                    return false;
                }
                if (datos.salida != null && (datos.salida.ancho < 0f || datos.salida.alto < 0f))
                {
                    error = "La zona de 'salida' no puede tener medidas negativas.";
                    return false;
                }
            }

            if (datos.muros != null)
            {
                for (int i = 0; i < datos.muros.Count; i++)
                {
                    InteriorRectanguloDatos muro = datos.muros[i];
                    if (muro == null || muro.ancho <= 0f || muro.alto <= 0f)
                    {
                        error = $"El muro en indice {i} tiene medidas no positivas.";
                        return false;
                    }
                    if (ContienePunto(muro.x, muro.y, muro.ancho, muro.alto, datos.entradaX, datos.entradaY))
                    {
                        error = $"La entrada ({datos.entradaX}, {datos.entradaY}) queda dentro del muro {i}.";
                        return false;
                    }
                }
            }

            if (datos.muebles != null)
            {
                for (int i = 0; i < datos.muebles.Count; i++)
                {
                    InteriorMuebleDatos mueble = datos.muebles[i];
                    if (mueble == null)
                    {
                        error = $"El mueble en indice {i} es nulo.";
                        return false;
                    }
                    if (mueble.colisionador != null && mueble.colisionador.ancho > 0f && mueble.colisionador.alto > 0f)
                    {
                        float rx = mueble.x + mueble.colisionador.x;
                        float ry = mueble.pieY + mueble.colisionador.y;
                        if (ContienePunto(rx, ry, mueble.colisionador.ancho, mueble.colisionador.alto, datos.entradaX, datos.entradaY))
                        {
                            error = $"La entrada ({datos.entradaX}, {datos.entradaY}) queda dentro del colisionador del mueble '{mueble.sprite}'.";
                            return false;
                        }
                    }
                }
            }

            if (datos.puntos != null)
            {
                var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < datos.puntos.Count; i++)
                {
                    InteriorPuntoDatos punto = datos.puntos[i];
                    if (punto == null || string.IsNullOrWhiteSpace(punto.id))
                    {
                        error = $"El punto en indice {i} no tiene 'id'.";
                        return false;
                    }
                    if (!ids.Add(punto.id.Trim()))
                    {
                        error = $"ID de punto repetido: '{punto.id}'.";
                        return false;
                    }
                    if (punto.radio <= 0f)
                    {
                        error = $"El punto '{punto.id}' debe tener radio positivo.";
                        return false;
                    }
                }
            }

            if (datos.pasos != null && datos.pasos.Count > 0)
            {
                string idPropio = datos.id.Trim();
                var idsPaso = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < datos.pasos.Count; i++)
                {
                    InteriorPasoDatos paso = datos.pasos[i];
                    if (paso == null || string.IsNullOrWhiteSpace(paso.id))
                    {
                        error = $"El paso en indice {i} no tiene 'id'.";
                        return false;
                    }
                    if (!idsPaso.Add(paso.id.Trim()))
                    {
                        error = $"ID de paso repetido: '{paso.id}'.";
                        return false;
                    }
                    if (paso.radio <= 0f)
                    {
                        error = $"El paso '{paso.id}' debe tener radio positivo.";
                        return false;
                    }
                    if (string.IsNullOrWhiteSpace(paso.destino))
                    {
                        error = $"El paso '{paso.id}' debe tener 'destino'.";
                        return false;
                    }
                    if (string.Equals(paso.destino.Trim(), idPropio, StringComparison.OrdinalIgnoreCase))
                    {
                        error = $"El paso '{paso.id}' no puede tener como destino el mismo interior '{datos.id}'.";
                        return false;
                    }
                    if (paso.llegadaX < 0f || paso.llegadaX > datos.anchoPx ||
                        paso.llegadaY < 0f || paso.llegadaY > datos.altoPx)
                    {
                        error = $"La llegada ({paso.llegadaX}, {paso.llegadaY}) del paso '{paso.id}' esta fuera del salon ({datos.anchoPx}x{datos.altoPx}).";
                        return false;
                    }
                    if (datos.muros != null)
                    {
                        for (int m = 0; m < datos.muros.Count; m++)
                        {
                            InteriorRectanguloDatos muro = datos.muros[m];
                            if (muro != null && ContienePunto(muro.x, muro.y, muro.ancho, muro.alto, paso.llegadaX, paso.llegadaY))
                            {
                                error = $"La llegada ({paso.llegadaX}, {paso.llegadaY}) del paso '{paso.id}' queda dentro del muro {m}.";
                                return false;
                            }
                        }
                    }
                    if (datos.muebles != null)
                    {
                        for (int mb = 0; mb < datos.muebles.Count; mb++)
                        {
                            InteriorMuebleDatos mueble = datos.muebles[mb];
                            if (mueble != null && mueble.colisionador != null && mueble.colisionador.ancho > 0f && mueble.colisionador.alto > 0f)
                            {
                                float rx = mueble.x + mueble.colisionador.x;
                                float ry = mueble.pieY + mueble.colisionador.y;
                                if (ContienePunto(rx, ry, mueble.colisionador.ancho, mueble.colisionador.alto, paso.llegadaX, paso.llegadaY))
                                {
                                    error = $"La llegada ({paso.llegadaX}, {paso.llegadaY}) del paso '{paso.id}' queda dentro del colisionador del mueble '{mueble.sprite}'.";
                                    return false;
                                }
                            }
                        }
                    }
                }
            }

            error = null;
            return true;
        }

        private static bool ContienePunto(float rx, float ry, float ancho, float alto, float px, float py)
        {
            return px >= rx && px <= rx + ancho && py >= ry && py <= ry + alto;
        }
    }
}
