using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Characters;
using VillaDelChef.Core;

namespace VillaDelChef.URBAN.Interiores
{
    /// <summary>
    /// Construye la jerarquia 2D de un interior a partir de <see cref="InteriorLocalDatos"/>.
    /// Escala canonica: 32 pixeles = 1 casilla (unidad de mundo).
    /// </summary>
    public static class InteriorLocalConstructor
    {
        public const float PxPorCasilla = InteriorLocalCatalogo.PxPorCasilla;
        public const int OrdenFondo = -100;

        private static readonly HashSet<string> HojasPersonalFaltantesAvisadas =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            HojasPersonalFaltantesAvisadas.Clear();
        }

        /// <summary>
        /// Calcula el sortingOrder segun la coordenada Y de los pies en unidades de mundo,
        /// usando exactamente el mismo criterio que <see cref="PlayerController.GetDepthSortingOrder"/>.
        /// </summary>
        public static int OrdenPorPie(float yMundo)
        {
            return PlayerController.GetDepthSortingOrder(yMundo);
        }

        /// <summary>
        /// Esquina inferior izquierda del local en el mundo. El criterio de profundidad del jugador
        /// se aplana sobre y = 0,4, así que el salón completo queda por debajo de y = 0.
        /// </summary>
        public static Vector3 OrigenMundo(InteriorLocalDatos datos)
        {
            return datos == null ? Vector3.zero : new Vector3(0f, -datos.altoPx / PxPorCasilla, 0f);
        }

        public static GameObject Construir(InteriorLocalDatos datos, Transform padre = null)
        {
            if (datos == null)
            {
                Debug.LogWarning("[InteriorLocalConstructor] No se puede construir un interior con datos nulos.");
                return null;
            }

            if (!InteriorLocalCatalogo.Validar(datos, out string error))
            {
                Debug.LogWarning($"[InteriorLocalConstructor] Datos invalidos para '{datos.id}': {error}");
                return null;
            }

            var root = new GameObject($"Interior_{datos.id}");
            if (padre != null)
            {
                root.transform.SetParent(padre, false);
            }

            ConstruirFondo(datos, root.transform);
            ConstruirMuros(datos, root.transform);
            ConstruirSalida(datos, root.transform);
            ConstruirMuebles(datos, root.transform);
            ConstruirPersonas(datos, root.transform);
            ConstruirPuntos(datos, root.transform);
            ConstruirPasos(datos, root.transform);

            return root;
        }

        private static void ConstruirFondo(InteriorLocalDatos datos, Transform root)
        {
            var fondoGo = new GameObject("Fondo");
            fondoGo.transform.SetParent(root, false);

            Sprite sprite = !string.IsNullOrWhiteSpace(datos.fondo)
                ? Resources.Load<Sprite>(datos.fondo.Trim())
                : null;

            if (sprite == null)
            {
                Debug.LogWarning($"[InteriorLocalConstructor] Falta el sprite de fondo '{datos.fondo}' para '{datos.id}'.");
                return;
            }

            float anchoMundo = datos.anchoPx / PxPorCasilla;
            float altoMundo = datos.altoPx / PxPorCasilla;
            float spriteAncho = Mathf.Max(0.0001f, sprite.rect.width / sprite.pixelsPerUnit);
            float spriteAlto = Mathf.Max(0.0001f, sprite.rect.height / sprite.pixelsPerUnit);

            float scaleX = anchoMundo / spriteAncho;
            float scaleY = altoMundo / spriteAlto;

            fondoGo.transform.localScale = new Vector3(scaleX, scaleY, 1f);
            fondoGo.transform.localPosition = new Vector3(
                (sprite.pivot.x / sprite.pixelsPerUnit) * scaleX,
                (sprite.pivot.y / sprite.pixelsPerUnit) * scaleY,
                0f);

            var sr = fondoGo.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = OrdenFondo;
        }

        private static void ConstruirMuros(InteriorLocalDatos datos, Transform root)
        {
            if (datos.muros == null || datos.muros.Count == 0) return;

            var murosRoot = new GameObject("Muros");
            murosRoot.transform.SetParent(root, false);

            for (int i = 0; i < datos.muros.Count; i++)
            {
                InteriorRectanguloDatos r = datos.muros[i];
                if (r == null || r.ancho <= 0f || r.alto <= 0f) continue;

                var muroGo = new GameObject($"Muro_{i}");
                muroGo.transform.SetParent(murosRoot.transform, false);
                muroGo.transform.localPosition = new Vector3(
                    (r.x + r.ancho * 0.5f) / PxPorCasilla,
                    (r.y + r.alto * 0.5f) / PxPorCasilla,
                    0f);

                var box = muroGo.AddComponent<BoxCollider2D>();
                box.isTrigger = false;
                box.size = new Vector2(r.ancho / PxPorCasilla, r.alto / PxPorCasilla);
            }
        }

        private static void ConstruirSalida(InteriorLocalDatos datos, Transform root)
        {
            InteriorRectanguloDatos r = datos.salida;
            if (r == null || r.ancho <= 0f || r.alto <= 0f) return;

            var salidaGo = new GameObject("Salida");
            salidaGo.transform.SetParent(root, false);
            salidaGo.transform.localPosition = new Vector3(
                (r.x + r.ancho * 0.5f) / PxPorCasilla,
                (r.y + r.alto * 0.5f) / PxPorCasilla,
                0f);

            var box = salidaGo.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(r.ancho / PxPorCasilla, r.alto / PxPorCasilla);

            var trigger = salidaGo.AddComponent<InteriorLocalSalidaTrigger>();
            trigger.Configurar(datos.id);
        }

        private static void ConstruirMuebles(InteriorLocalDatos datos, Transform root)
        {
            if (datos.muebles == null || datos.muebles.Count == 0) return;

            var mueblesRoot = new GameObject("Muebles");
            mueblesRoot.transform.SetParent(root, false);

            for (int i = 0; i < datos.muebles.Count; i++)
            {
                InteriorMuebleDatos m = datos.muebles[i];
                if (m == null) continue;

                var muebleGo = new GameObject($"Mueble_{i}_{LimpiarNombre(m.sprite)}");
                muebleGo.transform.SetParent(mueblesRoot.transform, false);

                float pieMundoY = m.pieY / PxPorCasilla;
                Sprite sprite = !string.IsNullOrWhiteSpace(m.sprite)
                    ? Resources.Load<Sprite>(m.sprite.Trim())
                    : null;

                if (sprite != null)
                {
                    float scale = sprite.pixelsPerUnit / PxPorCasilla;
                    muebleGo.transform.localScale = new Vector3(scale, scale, 1f);
                    muebleGo.transform.localPosition = new Vector3(
                        (m.x + sprite.pivot.x) / PxPorCasilla,
                        (m.pieY - m.desdePieSprite + sprite.pivot.y) / PxPorCasilla,
                        0f);

                    var sr = muebleGo.AddComponent<SpriteRenderer>();
                    sr.sprite = sprite;
                    sr.sortingOrder = OrdenPorPie(root.position.y + pieMundoY);
                }
                else
                {
                    Debug.LogWarning($"[InteriorLocalConstructor] Sprite de mueble ausente: '{m.sprite}' en '{datos.id}'.");
                    muebleGo.transform.localPosition = new Vector3(m.x / PxPorCasilla, pieMundoY, 0f);
                }

                if (m.colisionador != null && m.colisionador.ancho > 0f && m.colisionador.alto > 0f)
                {
                    var colGo = new GameObject("Colisionador");
                    colGo.transform.SetParent(muebleGo.transform, false);

                    // Posicion en espacio local del padre mueblesRoot (sin afectar por escala del sprite)
                    float invScaleX = Mathf.Abs(muebleGo.transform.localScale.x) > 0.0001f ? 1f / muebleGo.transform.localScale.x : 1f;
                    float invScaleY = Mathf.Abs(muebleGo.transform.localScale.y) > 0.0001f ? 1f / muebleGo.transform.localScale.y : 1f;

                    float centroMundoX = (m.x + m.colisionador.x + m.colisionador.ancho * 0.5f) / PxPorCasilla;
                    float centroMundoY = (m.pieY + m.colisionador.y + m.colisionador.alto * 0.5f) / PxPorCasilla;

                    colGo.transform.localPosition = new Vector3(
                        (centroMundoX - muebleGo.transform.localPosition.x) * invScaleX,
                        (centroMundoY - muebleGo.transform.localPosition.y) * invScaleY,
                        0f);
                    colGo.transform.localScale = new Vector3(invScaleX, invScaleY, 1f);

                    var box = colGo.AddComponent<BoxCollider2D>();
                    box.isTrigger = false;
                    box.size = new Vector2(m.colisionador.ancho / PxPorCasilla, m.colisionador.alto / PxPorCasilla);
                }
            }
        }

        private static void ConstruirPersonas(InteriorLocalDatos datos, Transform root)
        {
            if (datos.personas == null || datos.personas.Count == 0) return;

            var personasRoot = new GameObject("Personas");
            personasRoot.transform.SetParent(root, false);

            for (int i = 0; i < datos.personas.Count; i++)
            {
                InteriorPersonaDatos p = datos.personas[i];
                if (p == null || string.IsNullOrWhiteSpace(p.personaje)) continue;

                string id = p.personaje.Trim();
                Texture2D hoja = Resources.Load<Texture2D>($"Interiores/Personal/{id}");
                if (hoja == null)
                {
                    if (HojasPersonalFaltantesAvisadas.Add(id))
                    {
                        Debug.LogWarning($"[InteriorLocalConstructor] Falta hoja de personal 'Interiores/Personal/{id}' en '{datos.id}'.");
                    }
                    // Si el ID pertenece al catalogo jugable y falta la hoja, no se dibuja a nadie.
                    if (CharacterCatalog.TryGetEntry(id, out _))
                    {
                        continue;
                    }
                    continue;
                }

                var personaGo = new GameObject($"Persona_{id}");
                personaGo.transform.SetParent(personasRoot.transform, false);

                float posMundoX = p.x / PxPorCasilla;
                float pieMundoY = p.pieY / PxPorCasilla;
                personaGo.transform.localPosition = new Vector3(posMundoX, pieMundoY, 0f);

                var sr = personaGo.AddComponent<SpriteRenderer>();
                sr.sortingOrder = OrdenPorPie(root.position.y + pieMundoY);

                var personal = personaGo.AddComponent<InteriorPersonal>();
                personal.Configurar(hoja, sr);

                if (sr.sprite != null)
                {
                    float anchoSprite = Mathf.Max(0.01f, sr.sprite.rect.width / sr.sprite.pixelsPerUnit);
                    float escala = 1.25f / anchoSprite;
                    personaGo.transform.localScale = new Vector3(escala, escala, 1f);
                }
            }
        }

        private static void ConstruirPuntos(InteriorLocalDatos datos, Transform root)
        {
            if (datos.puntos == null || datos.puntos.Count == 0) return;

            var puntosRoot = new GameObject("Puntos");
            puntosRoot.transform.SetParent(root, false);

            for (int i = 0; i < datos.puntos.Count; i++)
            {
                InteriorPuntoDatos pt = datos.puntos[i];
                if (pt == null) continue;

                var puntoGo = new GameObject($"Punto_{pt.id}");
                puntoGo.transform.SetParent(puntosRoot.transform, false);
                puntoGo.transform.localPosition = new Vector3(pt.x / PxPorCasilla, pt.y / PxPorCasilla, 0f);

                float radioMundo = pt.radio / PxPorCasilla;
                var col = puntoGo.AddComponent<CircleCollider2D>();
                col.isTrigger = true;
                col.radius = radioMundo;

                var interaccion = puntoGo.AddComponent<InteriorLocalInteraccion>();
                interaccion.Configurar(datos.id, pt.id, pt.texto, pt.accion, radioMundo, pt.dice);
            }
        }

        private static void ConstruirPasos(InteriorLocalDatos datos, Transform root)
        {
            if (datos.pasos == null || datos.pasos.Count == 0) return;

            var pasosRoot = new GameObject("Pasos");
            pasosRoot.transform.SetParent(root, false);

            for (int i = 0; i < datos.pasos.Count; i++)
            {
                InteriorPasoDatos paso = datos.pasos[i];
                if (paso == null) continue;

                var pasoGo = new GameObject($"Paso_{paso.id}");
                pasoGo.transform.SetParent(pasosRoot.transform, false);
                pasoGo.transform.localPosition = new Vector3(paso.x / PxPorCasilla, paso.y / PxPorCasilla, 0f);

                float radioMundo = paso.radio / PxPorCasilla;
                var col = pasoGo.AddComponent<CircleCollider2D>();
                col.isTrigger = true;
                col.radius = radioMundo;

                var interaccion = pasoGo.AddComponent<InteriorLocalInteraccion>();
                interaccion.Configurar(datos.id, paso.id, paso.texto, "paso", radioMundo);
            }
        }

        private static string LimpiarNombre(string ruta)
        {
            if (string.IsNullOrWhiteSpace(ruta)) return "SinSprite";
            int slash = ruta.LastIndexOf('/');
            return slash >= 0 && slash + 1 < ruta.Length ? ruta.Substring(slash + 1) : ruta;
        }
    }
}
