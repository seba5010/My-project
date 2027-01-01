#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.Characters;
using VillaDelChef.Environment;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.URBAN;
using VillaDelChef.URBAN.Interiores;

namespace VillaDelChef.EditorTools
{
    public static partial class PlazaCompositionBuilder
    {
        public const string TerminalPatioJsonAssetPath =
            "Assets/_Projet/Resources/Ciudad/Terminal/terminal.json";

        public static float TerminalOriginX =>
            RedVialCiudad.CityVerticalAxes["Arturo Prat"] - 4.5f - 28f;

        public static float TerminalOriginY =>
            RedVialCiudad.CityHorizontalAxes["O'Higgins"] + 4.5f;

        public static readonly RectInt TerminalTerrainReserveRect = new RectInt(57, -39, 28, 22);

        [Serializable]
        public sealed class TerminalPatioData
        {
            public int ancho = 28;
            public int alto = 21;
            public TerminalPiezaData[] piezas;
            public TerminalPersonaData[] personas;
            public TerminalVehiculoData[] vehiculos;
        }

        [Serializable]
        public sealed class TerminalPiezaData
        {
            public string id;
            public float x;
            public float y;
            public float @base;
            public bool plano;
            public string cuando;
            public TerminalColisionData[] colisiones;
        }

        [Serializable]
        public sealed class TerminalColisionData
        {
            public float x;
            public float y;
            public float w;
            public float h;
        }

        [Serializable]
        public sealed class TerminalPersonaData
        {
            public string id;
            public string rol;
            public float x;
            public float y;
            public string cuando;
        }

        [Serializable]
        public sealed class TerminalVehiculoData
        {
            public string id;
            public string vista;
            public float x;
            public float y;
        }

        public static bool TryLoadTerminalPatioData(out TerminalPatioData data, out string error)
        {
            data = null;
            error = null;

            string jsonText = null;
            if (File.Exists(TerminalPatioJsonAssetPath))
            {
                jsonText = File.ReadAllText(TerminalPatioJsonAssetPath, Encoding.UTF8);
            }
            else
            {
                TextAsset ta = Resources.Load<TextAsset>("Ciudad/Terminal/terminal");
                if (ta != null) jsonText = ta.text;
            }

            if (string.IsNullOrWhiteSpace(jsonText))
            {
                error = $"No se encontró {TerminalPatioJsonAssetPath}.";
                return false;
            }

            try
            {
                data = JsonUtility.FromJson<TerminalPatioData>(jsonText);
            }
            catch (Exception ex)
            {
                error = $"Error al leer terminal.json: {ex.Message}";
                return false;
            }

            if (data == null || data.ancho <= 0 || data.alto <= 0 || data.piezas == null || data.piezas.Length == 0)
            {
                error = "terminal.json inválido o sin piezas.";
                return false;
            }

            // Validar que todos los sprites de piezas existan antes de construir (nada de cuadros blancos)
            for (int i = 0; i < data.piezas.Length; i++)
            {
                TerminalPiezaData p = data.piezas[i];
                if (p == null || string.IsNullOrEmpty(p.id)) continue;
                Sprite sp = CargarSpriteTerminal(p.id);
                if (sp == null)
                {
                    error = $"Falta dibujo en Resources/Ciudad/Terminal/{p.id}.png";
                    return false;
                }
            }

            return true;
        }

        public static bool TryBuildTerminalPatioInCity(
            Scene scene,
            Transform cityRoot,
            List<Transform> allExisting)
        {
            if (!TryLoadTerminalPatioData(out TerminalPatioData data, out string error))
            {
                Debug.LogWarning($"[PlazaCompositionBuilder.Terminal] {error} Se mantiene fachada VIC-032 actual.");
                return false;
            }

            float ox = TerminalOriginX;
            float oy = TerminalOriginY;
            float ancho = data.ancho > 0 ? data.ancho : 28f;
            float alto = data.alto > 0 ? data.alto : 21f;

            // Eliminar restos previos del patio si existen
            Transform prev = cityRoot.Find("Terminal_Patio_Vicuna");
            if (prev != null)
                UnityEngine.Object.DestroyImmediate(prev.gameObject);

            // Retirar fachada genérica vieja de VIC-032 si ya existía en escena
            if (allExisting != null)
            {
                for (int i = allExisting.Count - 1; i >= 0; i--)
                {
                    Transform t = allExisting[i];
                    if (t != null && t.name.StartsWith("POI_vic_032", StringComparison.OrdinalIgnoreCase))
                    {
                        UnityEngine.Object.DestroyImmediate(t.gameObject);
                        allExisting.RemoveAt(i);
                    }
                }
            }

            GameObject root = new GameObject("Terminal_Patio_Vicuna");
            if (root.scene != scene)
                SceneManager.MoveGameObjectToScene(root, scene);
            root.transform.SetParent(cityRoot, false);
            root.transform.position = new Vector3(ox, oy, 0f);

            var objetosAbierto = new List<GameObject>();
            var objetosCerrado = new List<GameObject>();

            // 1. Piezas del patio (incluye piezas con id vacío que solo traen colisiones)
            for (int i = 0; i < data.piezas.Length; i++)
            {
                TerminalPiezaData p = data.piezas[i];
                if (p == null) continue;

                bool tieneDibujo = !string.IsNullOrEmpty(p.id);
                Sprite daySprite = tieneDibujo ? CargarSpriteTerminal(p.id) : null;
                if (tieneDibujo && daySprite == null) continue;

                var piezaGo = new GameObject(tieneDibujo ? $"TerminalPieza_{i:00}_{p.id}" : $"TerminalColision_{i:00}");
                piezaGo.transform.SetParent(root.transform, false);

                if (tieneDibujo)
                {
                    var sr = piezaGo.AddComponent<SpriteRenderer>();
                    sr.sprite = daySprite;
                    sr.enabled = true;

                    // Posicionar de modo que la esquina inferior izquierda coincida con (ox + p.x, oy + p.y)
                    Vector2 pivotOffset = daySprite.pivot / Mathf.Max(1f, daySprite.pixelsPerUnit);
                    piezaGo.transform.position = new Vector3(ox + p.x + pivotOffset.x, oy + p.y + pivotOffset.y, 0f);
                    float baseWorldY = oy + p.@base;
                    sr.sortingOrder = p.plano ? -32 : PlayerController.GetDepthSortingOrder(baseWorldY);

                    // Variantes horarias (_dawn, _sunset, _night_lit, _night_unlit, _night)
                    ConectarVariantesHorariasTerminal(piezaGo, p.id, daySprite);
                }
                else
                {
                    piezaGo.transform.position = new Vector3(ox + p.x, oy + p.y, 0f);
                }

                // Colisiones de la pieza en coordenadas del terreno
                if (p.colisiones != null)
                {
                    for (int c = 0; c < p.colisiones.Length; c++)
                    {
                        TerminalColisionData col = p.colisiones[c];
                        if (col == null || col.w <= 0f || col.h <= 0f) continue;

                        var colGo = new GameObject($"Col_{c:00}");
                        colGo.transform.SetParent(piezaGo.transform, false);
                        float cx = ox + col.x + col.w * 0.5f;
                        float cy = oy + col.y + col.h * 0.5f;
                        colGo.transform.position = new Vector3(cx, cy, 0f);
                        var box = colGo.AddComponent<BoxCollider2D>();
                        box.isTrigger = false;
                        box.size = new Vector2(col.w, col.h);
                    }
                }

                // Boletería interactuable dentro de oficinas
                if (tieneDibujo && string.Equals(p.id, "oficinas", StringComparison.OrdinalIgnoreCase))
                {
                    var boleteriaGo = new GameObject("Boleteria");
                    boleteriaGo.transform.SetParent(piezaGo.transform, false);
                    boleteriaGo.transform.position = new Vector3(ox + 14.6f, oy + 17.0f, 0f);
                    var trigger = boleteriaGo.AddComponent<BoxCollider2D>();
                    trigger.isTrigger = true;
                    trigger.size = new Vector2(3.2f, 1.6f);
                    var inter = boleteriaGo.AddComponent<TerminalInteractable>();
                    inter.Configurar("boletera");
                }

                RegistrarSegunCuando(piezaGo, p.cuando, objetosAbierto, objetosCerrado);
            }

            // 2. Vehículos estacionados (buses y colectivos interurbanos: ventanas apagadas de noche)
            if (data.vehiculos != null)
            {
                for (int i = 0; i < data.vehiculos.Length; i++)
                {
                    TerminalVehiculoData v = data.vehiculos[i];
                    if (v == null || string.IsNullOrEmpty(v.id)) continue;

                    var vehGo = new GameObject($"TerminalVehiculo_{i:00}_{v.id}");
                    vehGo.transform.SetParent(root.transform, false);
                    float wx = ox + v.x;
                    float wy = oy + v.y;
                    vehGo.transform.position = new Vector3(wx, wy, 0f);

                    Sprite sp = CargarSpriteVehiculoTerminal(v.id, v.vista);
                    var sr = vehGo.AddComponent<SpriteRenderer>();
                    sr.sprite = sp;
                    sr.enabled = sp != null;
                    sr.spriteSortPoint = SpriteSortPoint.Pivot;
                    sr.sortingOrder = PlayerController.GetDepthSortingOrder(wy);
                    vehGo.AddComponent<TerminalVehiculoTinteNocturno>();

                    float spriteW = sp != null ? sp.bounds.size.x : 1.8f;
                    float spriteH = sp != null ? sp.bounds.size.y : 1.8f;
                    float colW = spriteW * 0.90f;
                    float colH = spriteH * 0.60f;

                    var box = vehGo.AddComponent<BoxCollider2D>();
                    box.isTrigger = false;
                    box.size = new Vector2(colW, colH);
                    box.offset = new Vector2(0f, colH * 0.5f);

                    var triggerBox = vehGo.AddComponent<BoxCollider2D>();
                    triggerBox.isTrigger = true;
                    triggerBox.size = new Vector2(colW + 0.8f, colH + 0.8f);
                    triggerBox.offset = new Vector2(0f, colH * 0.5f);

                    string rol = v.id.IndexOf("bus", StringComparison.OrdinalIgnoreCase) >= 0
                        ? "chofer_bus"
                        : "chofer_colectivo";
                    var inter = vehGo.AddComponent<TerminalInteractable>();
                    inter.Configurar(rol);
                }
            }

            // 3. Personas del terminal (Personal nuevo; nunca personajes del dueño)
            GameObject guardiaExterior = null;
            if (data.personas != null)
            {
                for (int i = 0; i < data.personas.Length; i++)
                {
                    TerminalPersonaData per = data.personas[i];
                    if (per == null) continue;

                    var perGo = new GameObject($"TerminalPersona_{i:00}_{per.rol}");
                    perGo.transform.SetParent(root.transform, false);
                    float wx = ox + per.x;
                    float wy = oy + per.y;
                    perGo.transform.position = new Vector3(wx, wy, 0f);

                    var sr = perGo.AddComponent<SpriteRenderer>();
                    sr.spriteSortPoint = SpriteSortPoint.Pivot;
                    sr.sortingOrder = PlayerController.GetDepthSortingOrder(wy);

                    Texture2D hoja = !string.IsNullOrEmpty(per.id)
                        ? Resources.Load<Texture2D>($"Interiores/Personal/{per.id}")
                        : null;
                    if (hoja != null)
                    {
                        var anim = perGo.AddComponent<InteriorPersonal>();
                        anim.Configurar(hoja, sr);
                    }
                    else
                    {
                        Sprite gen = CargarSpriteTranseunteGenerico();
                        sr.sprite = gen;
                        sr.enabled = gen != null;
                    }

                    var col = perGo.AddComponent<BoxCollider2D>();
                    col.isTrigger = true;
                    col.size = new Vector2(1.4f, 1.6f);

                    var inter = perGo.AddComponent<TerminalInteractable>();
                    inter.Configurar(per.rol);

                    if (string.Equals(per.rol, "guardia", StringComparison.OrdinalIgnoreCase))
                        guardiaExterior = perGo;

                    RegistrarSegunCuando(perGo, per.cuando, objetosAbierto, objetosCerrado);
                }
            }

            var horario = root.AddComponent<TerminalHorarioController>();
            horario.Configurar(
                new Rect(ox + 0.5f, oy + 0.5f, ancho - 1f, alto - 1f),
                new Vector2(85.5f, -28f),
                objetosAbierto,
                objetosCerrado,
                guardiaExterior);
            // Al armar la escena dejar activas las piezas/personas de día
            horario.AplicarEstadoHorario(true, false);

            EditorUtility.SetDirty(root);
            return true;
        }

        private static void RegistrarSegunCuando(
            GameObject go,
            string cuando,
            List<GameObject> abiertos,
            List<GameObject> cerrados)
        {
            if (go == null || string.IsNullOrEmpty(cuando)) return;
            string c = cuando.Trim().ToLowerInvariant();
            if (c == "abierto")
                abiertos.Add(go);
            else if (c == "cerrado")
                cerrados.Add(go);
        }

        private static Sprite CargarSpriteTerminal(string id)
        {
            Sprite sp = Resources.Load<Sprite>($"Ciudad/Terminal/{id}");
            if (sp != null) return sp;
            return AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/_Projet/Resources/Ciudad/Terminal/{id}.png");
        }

        private static Sprite CargarSpriteVehiculoTerminal(string id, string vista)
        {
            string v = string.IsNullOrEmpty(vista) ? "lado" : vista;
            Sprite sp = Resources.Load<Sprite>($"Vehiculos/{id}_{v}_0");
            if (sp != null) return sp;
            sp = Resources.Load<Sprite>($"Vehiculos/{id}_lado_0");
            if (sp != null) return sp;
            return CargarSpriteTerminal(id);
        }

        private static void ConectarVariantesHorariasTerminal(GameObject go, string id, Sprite daySprite)
        {
            Sprite dawn = CargarSpriteTerminal(id + "_dawn") ?? daySprite;
            Sprite sunset = CargarSpriteTerminal(id + "_sunset") ?? daySprite;
            Sprite night = CargarSpriteTerminal(id + "_night");
            Sprite nightLit = CargarSpriteTerminal(id + "_night_lit") ?? night ?? daySprite;
            Sprite nightUnlit = CargarSpriteTerminal(id + "_night_unlit") ?? night ?? daySprite;

            var wlc = go.AddComponent<WindowLightController>();
            wlc.dayFacade = daySprite;
            wlc.dawnFacade = dawn;
            wlc.sunsetFacade = sunset;
            wlc.nightLitFacade = nightLit;
            wlc.nightUnlitFacade = nightUnlit;
        }

        private static Sprite CargarSpriteTranseunteGenerico()
        {
            CharacterSO[] chars = Resources.LoadAll<CharacterSO>("Characters");
            if (chars == null) return null;
            for (int i = 0; i < chars.Length; i++)
            {
                CharacterSO c = chars[i];
                if (c != null && c.canAppearAsCustomer && !c.isMerchant && c.normalPreview != null)
                    return c.normalPreview;
            }
            return null;
        }
    }
}
#endif
