#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using VillaDelChef.Environment;

namespace VillaDelChef.EditorTools
{
    public static partial class PlazaCompositionBuilder
    {
        public const string PlazaPiezasNuevasJsonPath =
            "Assets/_Projet/Documentation/PlanLanzamiento/Arte/Plaza/plaza_piezas_nuevas.json";

        public const string ArtEnvironmentPlazaNuevaFolder =
            "Assets/_Projet/Art/Environment/PlazaNueva";

        [Serializable]
        public sealed class PlazaNuevaData
        {
            public PlazaNuevaPiletaData pileta;
            public PlazaNuevaPiezaData[] piezas;
        }

        [Serializable]
        public sealed class PlazaNuevaPiletaData
        {
            public float x;
            public float y;
            public float @base;
        }

        [Serializable]
        public sealed class PlazaNuevaPiezaData
        {
            public string pieza;
            public float x;
            public float y;
            public float ancho;
            public float fondo;
            public float @base;
            public float escala; // tamano del dibujo respecto de las personas; 0 = 1 (ancho, fondo y base ya vienen escalados)
        }

        private static readonly string[] PlazaNuevaLampSuffixes =
        {
            "", "_dawn", "_sunset", "_night", "_night_lit", "_night_unlit"
        };

        private static readonly string[] PlazaNuevaStandardSuffixes =
        {
            "", "_dawn", "_sunset", "_night"
        };

        public static bool TryLoadPlazaNuevaData(out PlazaNuevaData data)
        {
            data = null;
            if (!File.Exists(PlazaPiezasNuevasJsonPath))
                return false;

            string json = File.ReadAllText(PlazaPiezasNuevasJsonPath, Encoding.UTF8);
            if (string.IsNullOrWhiteSpace(json))
                return false;

            try
            {
                data = JsonUtility.FromJson<PlazaNuevaData>(json);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[PlazaCompositionBuilder] Error al leer plaza_piezas_nuevas.json: " + ex.Message);
                data = null;
                return false;
            }

            return data != null && data.pileta != null && data.piezas != null && data.piezas.Length > 0;
        }

        public static bool HasPlazaNuevaAssets(out PlazaNuevaData data)
        {
            if (!TryLoadPlazaNuevaData(out data))
                return false;

            string piletaPath = ArtEnvironmentPlazaNuevaFolder + "/plaza_pileta.png";
            if (!File.Exists(piletaPath))
                return false;

            for (int i = 0; i < data.piezas.Length; i++)
            {
                PlazaNuevaPiezaData p = data.piezas[i];
                if (p == null || string.IsNullOrEmpty(p.pieza))
                    continue;
                string piezaPath = ArtEnvironmentPlazaNuevaFolder + "/plaza_" + p.pieza + ".png";
                if (!File.Exists(piezaPath))
                    return false;
            }

            return true;
        }

        public static void ConfigurePlazaNuevaSpriteImporters(PlazaNuevaData data)
        {
            if (data == null)
                return;

            // Pileta y sus variantes: pivote al centro
            for (int i = 0; i < PlazaNuevaStandardSuffixes.Length; i++)
            {
                string path = ArtEnvironmentPlazaNuevaFolder + "/plaza_pileta" + PlazaNuevaStandardSuffixes[i] + ".png";
                if (File.Exists(path))
                    ConfigurePixelArtSpriteImporter(path, true);
            }

            if (data.piezas == null)
                return;

            HashSet<string> configuredPieces = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < data.piezas.Length; i++)
            {
                PlazaNuevaPiezaData p = data.piezas[i];
                if (p == null || string.IsNullOrEmpty(p.pieza))
                    continue;
                if (!configuredPieces.Add(p.pieza))
                    continue;

                string[] suffixes = string.Equals(p.pieza, "farol_alto", StringComparison.OrdinalIgnoreCase)
                    ? PlazaNuevaLampSuffixes
                    : PlazaNuevaStandardSuffixes;

                for (int s = 0; s < suffixes.Length; s++)
                {
                    string path = ArtEnvironmentPlazaNuevaFolder + "/plaza_" + p.pieza + suffixes[s] + ".png";
                    if (File.Exists(path))
                        ConfigurePixelArtSpriteImporter(path, false);
                }
            }
        }

        public static void BuildPlazaNuevaInScene(
            Scene scene,
            PlazaNuevaData data,
            Transform sueloGroup,
            Transform vegGroup,
            Transform mobGroup,
            Transform hitoGroup,
            Transform luzGroup,
            List<Vector2> lampPositions)
        {
            if (data == null)
                return;

            ConfigurePlazaNuevaSpriteImporters(data);

            // 1. Pileta central en (56, 27), orden -4, PolygonCollider2D ovalado 24 pts (7.2 x 5.6)
            BuildPlazaNuevaPileta(sueloGroup, data.pileta);

            // 2. Piezas nuevas
            if (data.piezas == null)
                return;

            Dictionary<string, int> countsByPiece = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < data.piezas.Length; i++)
            {
                PlazaNuevaPiezaData p = data.piezas[i];
                if (p == null || string.IsNullOrEmpty(p.pieza))
                    continue;

                string piezaKey = p.pieza.Trim();
                countsByPiece.TryGetValue(piezaKey, out int idx);
                countsByPiece[piezaKey] = idx + 1;

                string goName = "Plaza_" + piezaKey + "_" + idx.ToString("D2");
                Transform group = ResolvePlazaNuevaGroup(piezaKey, vegGroup, mobGroup, hitoGroup, luzGroup);
                bool isFlat = IsPlazaNuevaFlatPiece(piezaKey);
                int sortingOrder = isFlat ? 5 : 6;

                GameObject go = new GameObject(goName);
                go.transform.SetParent(group, false);
                go.transform.localPosition = new Vector3(p.x, p.y, 0f);
                go.transform.localRotation = Quaternion.identity;
                go.transform.localScale = Vector3.one;

                if (!isFlat)
                {
                    SortingGroup sg = go.AddComponent<SortingGroup>();
                    sg.sortingOrder = 6;
                }

                GameObject visualGo = new GameObject("Visual");
                visualGo.transform.SetParent(go.transform, false);
                visualGo.transform.localPosition = new Vector3(0f, -p.@base, 0f);
                visualGo.transform.localRotation = Quaternion.identity;
                visualGo.transform.localScale = Vector3.one * (p.escala > 0f ? p.escala : 1f);

                SpriteRenderer sr = visualGo.AddComponent<SpriteRenderer>();
                sr.sortingOrder = sortingOrder;
                sr.spriteSortPoint = SpriteSortPoint.Pivot;

                string spritePath = ArtEnvironmentPlazaNuevaFolder + "/plaza_" + piezaKey + ".png";
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
                if (sprite != null)
                {
                    sr.sprite = sprite;
                    sr.enabled = true;
                    WireTimeOfDayVariants(visualGo, sprite, spritePath);
                }
                else
                {
                    sr.sprite = null;
                    sr.enabled = false;
                    Debug.LogWarning("[PlazaCompositionBuilder] Sprite PlazaNueva no encontrado para '" +
                                     goName + "': " + spritePath);
                }

                if (p.ancho > 0f && p.fondo > 0f)
                {
                    AddSolidBox(go, p.ancho, p.fondo, new Vector2(0f, p.fondo * 0.5f));
                }

                if (string.Equals(piezaKey, "farol_alto", StringComparison.OrdinalIgnoreCase))
                {
                    if (lampPositions != null)
                        lampPositions.Add(new Vector2(p.x, p.y));

                    AttachPlazaNuevaLampController(visualGo, sprite);
                }
            }
        }

        private static void BuildPlazaNuevaPileta(Transform sueloGroup, PlazaNuevaPiletaData pileta)
        {
            if (pileta == null)
                return;

            GameObject go = new GameObject("Plaza_pileta");
            go.transform.SetParent(sueloGroup, false);
            go.transform.localPosition = new Vector3(pileta.x, pileta.y, 0f);
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;

            GameObject visualGo = new GameObject("Visual");
            visualGo.transform.SetParent(go.transform, false);
            visualGo.transform.localPosition = new Vector3(0f, -pileta.@base, 0f);
            visualGo.transform.localRotation = Quaternion.identity;
            visualGo.transform.localScale = Vector3.one;

            SpriteRenderer sr = visualGo.AddComponent<SpriteRenderer>();
            sr.sortingOrder = -4;

            string spritePath = ArtEnvironmentPlazaNuevaFolder + "/plaza_pileta.png";
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            if (sprite != null)
            {
                sr.sprite = sprite;
                sr.enabled = true;
                WireTimeOfDayVariants(visualGo, sprite, spritePath);
            }
            else
            {
                sr.sprite = null;
                sr.enabled = false;
                Debug.LogWarning("[PlazaCompositionBuilder] Sprite no encontrado para Plaza_pileta: " + spritePath);
            }

            PolygonCollider2D poly = go.AddComponent<PolygonCollider2D>();
            poly.isTrigger = false;
            Vector2[] points = new Vector2[24];
            for (int i = 0; i < 24; i++)
            {
                float angle = (i / 24f) * Mathf.PI * 2f;
                points[i] = new Vector2(Mathf.Cos(angle) * 7.2f, Mathf.Sin(angle) * 5.6f);
            }
            poly.SetPath(0, points);
        }

        private static void AttachPlazaNuevaLampController(GameObject visualGo, Sprite daySprite)
        {
            if (visualGo == null)
                return;

            StreetLampController lamp = visualGo.GetComponent<StreetLampController>();
            if (lamp == null)
                lamp = visualGo.AddComponent<StreetLampController>();

            lamp.lampOff = daySprite;
            lamp.lampLit = AssetDatabase.LoadAssetAtPath<Sprite>(ArtEnvironmentPlazaNuevaFolder + "/plaza_farol_alto_night_lit.png")
                ?? AssetDatabase.LoadAssetAtPath<Sprite>(ArtEnvironmentPlazaNuevaFolder + "/plaza_farol_alto_night.png")
                ?? daySprite;
            // El resplandor y el charco de luz los crea el farol al arrancar el juego:
            // su material es temporal (HideAndDontSave) y quedaria nulo si se guardara en la escena.
        }

        private static Transform ResolvePlazaNuevaGroup(
            string pieza,
            Transform vegGroup,
            Transform mobGroup,
            Transform hitoGroup,
            Transform luzGroup)
        {
            if (string.Equals(pieza, "farol_alto", StringComparison.OrdinalIgnoreCase))
                return luzGroup;

            if (string.Equals(pieza, "busto", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(pieza, "bandera", StringComparison.OrdinalIgnoreCase))
                return hitoGroup;

            if (pieza.StartsWith("banca", StringComparison.OrdinalIgnoreCase) ||
                pieza.StartsWith("basurero", StringComparison.OrdinalIgnoreCase) ||
                pieza.StartsWith("jardinera", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(pieza, "mote", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(pieza, "globos", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(pieza, "palomas", StringComparison.OrdinalIgnoreCase))
                return mobGroup;

            return vegGroup;
        }

        private static bool IsPlazaNuevaFlatPiece(string pieza)
        {
            return pieza.StartsWith("cantero", StringComparison.OrdinalIgnoreCase) ||
                   pieza.StartsWith("lavanda", StringComparison.OrdinalIgnoreCase) ||
                   pieza.StartsWith("pasto", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(pieza, "palomas", StringComparison.OrdinalIgnoreCase);
        }
    }
}
#endif
