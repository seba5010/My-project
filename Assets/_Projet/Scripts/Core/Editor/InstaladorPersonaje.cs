#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Core.Editor;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTools
{
    /// <summary>
    /// Instalador individual de personajes canonicos (sin recorrer ni reescribir otros personajes).
    /// Configura importadores con paridad respecto a Conny, genera CharacterSO, Animators,
    /// perfil de extraccion y set de animaciones extendidas.
    /// </summary>
    public static class InstaladorPersonaje
    {
        private const int CellSize = 128;
        private const int Columns = 4;
        private const int Rows = 16;

        [MenuItem("Tools/Villa del Chef/Characters/Instalar Valentin", priority = 30)]
        public static void InstalarValentinMenu()
        {
            InstalarValentinBatch();
        }

        public static bool InstalarValentinBatch()
        {
            return Instalar("valentin", "Valentín");
        }

        [MenuItem("Tools/Villa del Chef/Characters/Instalar Yisus", priority = 31)]
        public static void InstalarYisusMenu() => InstalarYisusBatch();

        public static bool InstalarYisusBatch()
        {
            return Instalar("yisus", "Yisus") && AgregarRetrato("yisus");
        }

        /// <summary>Agrega la tarjeta del personaje a RetratosPersonajes si todavía no está.</summary>
        private static bool AgregarRetrato(string id)
        {
            var personaje = Resources.Load<CharacterSO>("Characters/" + id);
            var retratos = Resources.Load<RetratosPersonajesSO>(RetratosPersonajesSO.Ruta);
            if (personaje == null || retratos == null)
            {
                Debug.LogError($"InstaladorPersonaje: no se pudo agregar el retrato de '{id}'.");
                return false;
            }
            var entrada = retratos.Buscar(id);
            if (entrada == null)
            {
                entrada = new RetratosPersonajesSO.Entrada { id = id };
                retratos.entradas = retratos.entradas.Append(entrada)
                    .OrderBy(e => e.id, StringComparer.Ordinal).ToArray();
            }
            entrada.nombre = personaje.displayName;
            entrada.retrato = personaje.portrait;
            entrada.puedeAyudar = personaje.selectableAsHelper;
            EditorUtility.SetDirty(retratos);
            AssetDatabase.SaveAssets();
            return true;
        }

        public static bool Instalar(string id, string nombreVisible)
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(nombreVisible))
            {
                Debug.LogError("InstaladorPersonaje: id o nombreVisible vacio.");
                return false;
            }

            string charId = id.Trim().ToLowerInvariant();
            string displayName = nombreVisible.Trim();

            string previewNormalPath = $"Assets/_Projet/Art/Characters/Friends/{charId}/{charId}_rnormal.png";
            string previewBlackPath = $"Assets/_Projet/Art/Characters/Friends/{charId}/{charId}_rnchef.png";
            string previewWhitePath = $"Assets/_Projet/Art/Characters/Friends/{charId}/{charId}_rbchef.png";

            string sheetNormalPath = $"Assets/_Projet/Generated/CharacterSprites/{charId}/movimientos_rnormal_reconstructed.png";
            string sheetBlackPath = $"Assets/_Projet/Generated/CharacterSprites/{charId}/movimientos_rnchef_reconstructed.png";
            string sheetWhitePath = $"Assets/_Projet/Generated/CharacterSprites/{charId}/movimientos_rbchef_reconstructed.png";
            string sheetExtendedPath = $"Assets/_Projet/Generated/CharacterSprites/{charId}/Extended/movimientos_extended_reconstructed.png";

            string avatarPath = $"Assets/_Projet/Resources/UI/Phone/Avatars/{charId}.png";
            string portraitPath = $"Assets/_Projet/Resources/NarrativeV8/Portraits/{charId}.png";

            string[] requiredFiles =
            {
                previewNormalPath, previewBlackPath, previewWhitePath,
                sheetNormalPath, sheetBlackPath, sheetWhitePath,
                sheetExtendedPath, avatarPath, portraitPath
            };

            foreach (string path in requiredFiles)
            {
                if (!File.Exists(path))
                {
                    Debug.LogError($"InstaladorPersonaje: falta el archivo requerido '{path}'.");
                    return false;
                }
            }

            try
            {
                // 1. Configurar importadores de fotos sueltas, avatares y retrato (copiando valores de conny)
                ConfigureSingleSprite(previewNormalPath, "Assets/_Projet/Art/Characters/Friends/conny/conny_rnormal.png", 16f);
                ConfigureSingleSprite(previewBlackPath, "Assets/_Projet/Art/Characters/Friends/conny/conny_rnchef.png", 16f);
                ConfigureSingleSprite(previewWhitePath, "Assets/_Projet/Art/Characters/Friends/conny/conny_rbchef.png", 16f);
                ConfigureSingleSprite(avatarPath, "Assets/_Projet/Resources/UI/Phone/Avatars/conny.png", 100f);
                ConfigureSingleSprite(portraitPath, "Assets/_Projet/Resources/NarrativeV8/Portraits/conny.png", 100f);

                // 2. Configurar hojas de movimiento 4x16 (128x128, BottomCenter, archivo_indice)
                ConfigureCanonicalSheet(sheetNormalPath, "Assets/_Projet/Generated/CharacterSprites/conny/movimientos_rnormal_reconstructed.png");
                ConfigureCanonicalSheet(sheetBlackPath, "Assets/_Projet/Generated/CharacterSprites/conny/movimientos_rnchef_reconstructed.png");
                ConfigureCanonicalSheet(sheetWhitePath, "Assets/_Projet/Generated/CharacterSprites/conny/movimientos_rbchef_reconstructed.png");

                Sprite normalPreview = AssetDatabase.LoadAssetAtPath<Sprite>(previewNormalPath);
                Sprite blackPreview = AssetDatabase.LoadAssetAtPath<Sprite>(previewBlackPath);
                Sprite whitePreview = AssetDatabase.LoadAssetAtPath<Sprite>(previewWhitePath);
                if (normalPreview == null || blackPreview == null || whitePreview == null)
                {
                    Debug.LogError($"InstaladorPersonaje: no se pudieron cargar los previews de '{charId}'.");
                    return false;
                }

                Sprite[] normalSprites = LoadCanonicalSprites(sheetNormalPath);
                if (normalSprites.Length != 64)
                {
                    Debug.LogError($"InstaladorPersonaje: '{sheetNormalPath}' debe tener 64 sprites y tiene {normalSprites.Length}.");
                    return false;
                }

                // 3. Crear o actualizar CharacterSO con paridad de campos respecto a conny.asset
                string soPath = $"Assets/_Projet/Resources/Characters/{charId}.asset";
                CharacterSO character = AssetDatabase.LoadAssetAtPath<CharacterSO>(soPath);
                bool isNew = character == null;
                if (isNew)
                {
                    character = ScriptableObject.CreateInstance<CharacterSO>();
                }

                character.characterID = charId;
                character.displayName = displayName;
                character.selectableAsPlayer = true;
                character.selectableAsHelper = true;
                character.canAppearAsCustomer = true;

                character.normalPreview = normalPreview;
                character.blackChefPreview = blackPreview;
                character.whiteChefPreview = whitePreview;
                character.portrait = normalPreview;
                character.normalMovementSprites = normalSprites;

                character.menuIdleSolePixels = new Vector2Int(6, 6);
                character.enableChibiMoldFallback = false;
                character.usesCustomLayout = false;
                if (character.customActionSequences == null)
                    character.customActionSequences = new List<ActionSequenceMapping>();
                else
                    character.customActionSequences.Clear();

                character.description = $"Chef y amigo de la villa: {displayName}.";
                character.hasStoryArc = false;
                character.currentStoryChapter = 0;
                character.isMerchant = false;
                character.merchantType = CharacterSO.MerchantType.None;
                character.relationshipLevel = 0;
                character.preferredAttitude = NarrativeAttitude.Pragmatico;

                if (isNew)
                {
                    AssetDatabase.CreateAsset(character, soPath);
                }

                // Construir los 3 animadores reutilizando CharacterPipelineEditor
                string animDir = $"Assets/_Projet/Art/Animations/Characters/{charId}";
                Directory.CreateDirectory(animDir);

                character.normalAnimator = CharacterPipelineEditor.BuildOutfitAnimator(
                    charId, "Normal", sheetNormalPath, animDir, character);
                character.blackChefAnimator = CharacterPipelineEditor.BuildOutfitAnimator(
                    charId, "ChefBlack", sheetBlackPath, animDir, character);
                character.whiteChefAnimator = CharacterPipelineEditor.BuildOutfitAnimator(
                    charId, "ChefWhite", sheetWhitePath, animDir, character);

                if (character.normalAnimator == null || character.blackChefAnimator == null || character.whiteChefAnimator == null)
                {
                    Debug.LogError($"InstaladorPersonaje: fallo al construir los animadores de '{charId}'.");
                    return false;
                }

                // Construir perfil de extraccion (escala y desplazamientos identicos a conny)
                if (!AmbientCharacterProfileRepairEditor.TryBuildProfile(
                        character, out CharacterSpriteExtractionProfile profile, out string profileError))
                {
                    Debug.LogError($"InstaladorPersonaje: fallo al construir extractionProfile de '{charId}': {profileError}");
                    return false;
                }
                character.extractionProfile = profile;
                EditorUtility.SetDirty(character);

                // 4. Importar hoja extendida (Sit, Jump, Eat, Talk) solo para este personaje
                CharacterExtendedAnimationSetSO extendedSet = CharacterExtendedAnimationImporter.ImportCharacter(charId);
                if (extendedSet == null)
                {
                    Debug.LogError($"InstaladorPersonaje: fallo al importar animaciones extendidas de '{charId}'.");
                    return false;
                }

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

                Debug.Log($"InstaladorPersonaje: LISTO {charId}");
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"InstaladorPersonaje: error instalando '{charId}': {ex.Message}\n{ex.StackTrace}");
                return false;
            }
        }

        private static void ConfigureSingleSprite(string assetPath, string referencePath, float fallbackPpu)
        {
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                throw new InvalidOperationException($"No se encontro TextureImporter para {assetPath}");
            }

            CopyReferenceSettings(importer, referencePath);

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;

            TextureImporter refImporter = AssetImporter.GetAtPath(referencePath) as TextureImporter;
            importer.spritePixelsPerUnit = refImporter != null ? refImporter.spritePixelsPerUnit : fallbackPpu;

            importer.SaveAndReimport();
        }

        private static void ConfigureCanonicalSheet(string assetPath, string referencePath)
        {
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                throw new InvalidOperationException($"No se encontro TextureImporter para {assetPath}");
            }

            CopyReferenceSettings(importer, referencePath);

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = 16f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;

            string baseName = Path.GetFileNameWithoutExtension(assetPath);
            var metadata = new SpriteMetaData[Columns * Rows];
            for (int visualRow = 0; visualRow < Rows; visualRow++)
            {
                for (int column = 0; column < Columns; column++)
                {
                    int index = visualRow * Columns + column;
                    metadata[index] = new SpriteMetaData
                    {
                        name = $"{baseName}_{index:D2}",
                        rect = new Rect(column * CellSize, (Rows - 1 - visualRow) * CellSize, CellSize, CellSize),
                        alignment = (int)SpriteAlignment.BottomCenter,
                        pivot = new Vector2(0.5f, 0f)
                    };
                }
            }

#pragma warning disable CS0618
            importer.spritesheet = metadata;
#pragma warning restore CS0618
            importer.SaveAndReimport();
        }

        private static void CopyReferenceSettings(TextureImporter target, string referencePath)
        {
            TextureImporter refImporter = AssetImporter.GetAtPath(referencePath) as TextureImporter;
            if (refImporter == null) return;

            var settings = new TextureImporterSettings();
            refImporter.ReadTextureSettings(settings);
            target.SetTextureSettings(settings);

            string[] platforms = { "DefaultTexturePlatform", "Standalone", "Android", "WebGL", "iOS" };
            foreach (string platform in platforms)
            {
                TextureImporterPlatformSettings ps = refImporter.GetPlatformTextureSettings(platform);
                if (ps != null)
                {
                    target.SetPlatformTextureSettings(ps);
                }
            }
        }

        private static Sprite[] LoadCanonicalSprites(string path)
        {
            Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToArray();
            return CharacterAnimationUtility.GetCanonicalSprites(sprites);
        }
    }
}
#endif
