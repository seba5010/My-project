#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using VillaDelChef.Building.Decorations;

namespace VillaDelChef.EditorTools
{
    /// <summary>
    /// Se ejecuta DESPUÉS del instalador del pack Tuliluffy original.
    /// Modifica solamente los siete prefabs Tuliluffy ya existentes y añade secuencias.
    /// No cambia escenas, FurnitureSO, inventario, partida guardada ni scripts anteriores.
    /// Idempotente; el mismo prefab se actualiza sin componentes duplicados.
    /// </summary>
    public static class TuliluffyExtraAnimationsInstaller
    {
        private const string Root = "Assets/_Projet/Art/Furniture/Decorations/Tuliluffy";
        private const string Prefabs = "Assets/_Projet/Prefabs/Furniture/Tuliluffy";
        private static readonly string[] Variants = {
            "terracota", "azul", "crema", "verde", "roja", "madera", "flor"
        };
        private static readonly string[] Actions = {
            "parpadeo", "saludo", "feliz", "saltito", "sorpresa", "siesta",
            "despertar", "riego", "viento", "brillo", "curioso", "baile", "triste"
        };
        private static readonly float[] Fps = {
            7.5f, 8f, 8f, 9f, 8f, 5f, 8f, 8f, 9f, 7f, 7f, 9f, 6f
        };
        // Riego/viento/tristeza/sorpresa requieren contexto o interacción explícita.
        // Despertar sigue a la siesta. El resto puede ejecutarse esporádicamente.
        private static readonly float[] Weight = {
            6f, 2.5f, 1.7f, 0.7f, 0f, 0.25f, 0f, 0f, 0f, 0.8f, 1.5f, 0.6f, 0f
        };

        [MenuItem("Villa del Chef/Tuliluffy/03 - Instalar 13 animaciones nuevas")]
        public static void InstallExtra()
        {
            AssetDatabase.Refresh();
            // Pre-configurar todos los TextureImporters de las 13 animaciones extra en un solo lote
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string v in Variants)
                {
                    for (int a = 0; a < Actions.Length; a++)
                    {
                        int length = Actions[a] == "parpadeo" ? 8 : 12;
                        for (int f = 0; f < length; f++)
                        {
                            string path = $"{Root}/AnimacionesExtra/{v}/{Actions[a]}/tuliluffy_{v}_{Actions[a]}_{f:00}.png";
                            ConfigureSprite(path);
                        }
                    }
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            AssetDatabase.Refresh();

            int installed = 0;
            foreach (string variant in Variants)
            {
                string prefabPath = $"{Prefabs}/Tuliluffy_{variant}.prefab";
                if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null)
                {
                    Debug.LogError($"[Tuliluffy V2] Falta {prefabPath}. Ejecuta primero 01 - Instalar pack.");
                    continue;
                }

                TuliluffyAnimationSequence[] sequences = new TuliluffyAnimationSequence[Actions.Length];
                bool failed = false;
                for (int a = 0; a < Actions.Length; a++)
                {
                    int length = Actions[a] == "parpadeo" ? 8 : 12;
                    Sprite[] frames = new Sprite[length];
                    for (int f = 0; f < length; f++)
                    {
                        string path = $"{Root}/AnimacionesExtra/{variant}/{Actions[a]}/tuliluffy_{variant}_{Actions[a]}_{f:00}.png";
                        frames[f] = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                        if (frames[f] == null) { failed = true; Debug.LogError("[Tuliluffy V2] Sprite nulo: " + path); break; }
                    }
                    if (failed) break;
                    sequences[a] = new TuliluffyAnimationSequence {
                        key = Actions[a], frames = frames,
                        framesPerSecond = Fps[a], ambientWeight = Weight[a]
                    };
                }
                if (failed) continue;

                GameObject prefabRoot = PrefabUtility.LoadPrefabContents(prefabPath);
                try
                {
                    Transform visual = prefabRoot.transform.Find("Visual");
                    if (visual == null) { Debug.LogError("[Tuliluffy V2] Falta hijo Visual: " + variant); continue; }
                    var oldSway = visual.GetComponent<TuliluffySwayAnimator>();
                    var extra = visual.GetComponent<TuliluffyPersonalityAnimator>();
                    if (extra == null) extra = visual.gameObject.AddComponent<TuliluffyPersonalityAnimator>();
                    Sprite[] idle = null;
                    if (oldSway != null && oldSway.frames != null && oldSway.frames.Length > 0)
                        idle = (Sprite[])oldSway.frames.Clone();
                    else if (extra.idleFrames != null && extra.idleFrames.Length > 0)
                        idle = extra.idleFrames;
                    else
                    {
                        idle = new Sprite[16];
                        for (int f = 0; f < 16; f++)
                        {
                            string png = $"{Root}/{variant}/tuliluffy_{variant}_sway_{f:00}.png";
                            if (!ConfigureSprite(png)) { failed = true; break; }
                            idle[f] = AssetDatabase.LoadAssetAtPath<Sprite>(png);
                        }
                    }
                    if (failed || idle == null || idle.Length == 0) continue;
                    extra.idleFrames = idle;
                    extra.idleFramesPerSecond = 8f;
                    extra.animations = sequences;
                    extra.minSecondsBetweenActions = 4.5f;
                    extra.maxSecondsBetweenActions = 10f;
                    if (oldSway != null) Object.DestroyImmediate(oldSway);
                    PrefabUtility.SaveAsPrefabAsset(prefabRoot, prefabPath);
                    installed++;
                }
                finally { PrefabUtility.UnloadPrefabContents(prefabRoot); }
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[Tuliluffy V2] {installed}/7 prefabs ampliados con 13 acciones cada uno; guardados y escenas intactos.");
        }

        [MenuItem("Villa del Chef/Tuliluffy/04 - Validar animaciones nuevas")]
        public static void ValidateExtra()
        {
            int failed = 0, ok = 0;
            foreach (string variant in Variants)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Prefabs}/Tuliluffy_{variant}.prefab");
                var anim = prefab == null ? null : prefab.GetComponentInChildren<TuliluffyPersonalityAnimator>(true);
                if (anim == null || anim.idleFrames == null || anim.idleFrames.Length != 16 ||
                    anim.animations == null || anim.animations.Length != 13)
                { Debug.LogError("[Tuliluffy V2] Datos de animación incompletos: " + variant); failed++; continue; }
                for (int i = 0; i < anim.animations.Length; i++)
                {
                    var sequence = anim.animations[i];
                    int expected = Actions[i] == "parpadeo" ? 8 : 12;
                    if (sequence == null || sequence.key != Actions[i] || sequence.frames == null || sequence.frames.Length != expected)
                        { Debug.LogError("[Tuliluffy V2] Secuencia incompleta: " + variant + "/" + Actions[i]); failed++; }
                    else ok++;
                }
            }
            if (failed == 0) Debug.Log($"[Tuliluffy V2] PASS: {ok} clips ({Variants.Length}x{Actions.Length}) correctamente vinculados.");
            else Debug.LogError($"[Tuliluffy V2] FAIL: {failed} errores en prefabs/secuencias.");
        }

        private static bool ConfigureSprite(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return false;
            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            bool update = importer.textureType != TextureImporterType.Sprite ||
                importer.spriteImportMode != SpriteImportMode.Single ||
                importer.spritePixelsPerUnit != 16 || importer.filterMode != FilterMode.Point ||
                importer.mipmapEnabled || !importer.alphaIsTransparency || importer.textureCompression != TextureImporterCompression.Uncompressed ||
                settings.spriteAlignment != (int)SpriteAlignment.Custom ||
                Vector2.Distance(settings.spritePivot, new Vector2(0.5f, 0.02f)) > 0.001f;
            if (update)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 16;
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = new Vector2(0.5f, 0.02f);
                importer.SetTextureSettings(settings);
                importer.spritePivot = new Vector2(0.5f, 0.02f);
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.maxTextureSize = 256;
                importer.SaveAndReimport();
            }
            return true;
        }
    }
}
#endif
