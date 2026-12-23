#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Core.Editor
{
    public static class CharacterPipelineEditor
    {
        private const string FriendsRoot = "Assets/_Projet/Art/Characters/Friends";
        private const string ResourcesCharactersRoot = "Assets/_Projet/Resources/Characters";
        private const string AnimationsRoot = "Assets/_Projet/Art/Animations/Characters";

        [MenuItem("Tools/Villa del Chef/Characters/1. Process All Character Spritesheets & Previews", priority = 20)]
        public static void ProcessAllCharacterSprites()
        {
            if (!Directory.Exists(FriendsRoot))
            {
                Debug.LogError($"[CharacterPipeline] No se encontró la ruta: {FriendsRoot}");
                return;
            }

            string[] directories = Directory.GetDirectories(FriendsRoot);
            int processedPreviews = 0;
            int processedSheets = 0;

            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string dir in directories)
                {
                    string folderName = Path.GetFileName(dir);
                    string[] pngFiles = Directory.GetFiles(dir, "*.png");

                    foreach (string pngPath in pngFiles)
                    {
                        string fileName = Path.GetFileName(pngPath).ToLower();
                        string unityPath = pngPath.Replace('\\', '/');

                        if (fileName.StartsWith("movimientos"))
                        {
                            // Spritesheet de movimiento (4 columnas x 16 filas)
                            if (ConfigureMovementSpritesheet(unityPath))
                            {
                                processedSheets++;
                            }
                        }
                        else
                        {
                            // Preview estático individual (Single Sprite)
                            if (ConfigureStaticPreview(unityPath))
                            {
                                processedPreviews++;
                            }
                        }
                    }
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }

            Debug.Log($"<color=green><b>[CharacterPipeline] Procesamiento completado: {processedPreviews} previews estáticos, {processedSheets} spritesheets de movimiento.</b></color>");
        }

        private static bool ConfigureStaticPreview(string assetPath)
        {
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return false;

            bool changed = false;
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                changed = true;
            }
            if (importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                changed = true;
            }
            if (importer.filterMode != FilterMode.Point)
            {
                importer.filterMode = FilterMode.Point;
                changed = true;
            }
            if (importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                changed = true;
            }
            if (importer.mipmapEnabled)
            {
                importer.mipmapEnabled = false;
                changed = true;
            }
            if (importer.spritePixelsPerUnit != 16)
            {
                importer.spritePixelsPerUnit = 16;
                changed = true;
            }

            if (changed)
            {
                importer.SaveAndReimport();
            }
            return true;
        }

        private static bool GetPngDimensions(string physicalPath, out int width, out int height)
        {
            width = 0;
            height = 0;
            try
            {
                using (var fs = new FileStream(physicalPath, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    byte[] header = new byte[24];
                    if (fs.Read(header, 0, 24) == 24)
                    {
                        if (header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47)
                        {
                            width = (header[16] << 24) | (header[17] << 16) | (header[18] << 8) | header[19];
                            height = (header[20] << 24) | (header[21] << 16) | (header[22] << 8) | header[23];
                            return true;
                        }
                    }
                }
            }
            catch { }
            return false;
        }

        private static bool ConfigureMovementSpritesheet(string assetPath)
        {
            // REGLA CRÍTICA 1 (Sección 6): NUNCA escribir cambios sobre PNG ni .meta fuente de Friends
            if (assetPath.Contains("Art/Characters/Friends"))
            {
                return false;
            }

            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return false;

            string physicalPath = Path.Combine(Directory.GetCurrentDirectory(), assetPath.Replace('/', Path.DirectorySeparatorChar));
            int width = 0;
            int height = 0;

            if (!GetPngDimensions(physicalPath, out width, out height) || width <= 0 || height <= 0)
            {
                Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
                width = tex != null ? tex.width : 1024;
                height = tex != null ? tex.height : 1536;
            }

            string characterID = Path.GetFileName(Path.GetDirectoryName(assetPath));

            // REGLA CRÍTICA 2 (Sección 6): Exigir geometría verificada o un perfil específico.
            // Eliminar la suposición ciega de height / 16f para hojas sin calibración.
            string profPath = $"Assets/_Projet/Generated/CharacterProfiles/{characterID}_sprite_profile.asset";
            CharacterSpriteExtractionProfile profile = AssetDatabase.LoadAssetAtPath<CharacterSpriteExtractionProfile>(profPath);

            bool isVerifiedGeometry = (profile != null && profile.validationStatus == ProfileValidationStatus.Valid);

            // Si ya contiene sprites rebanados y consistentes, preservarlos
#pragma warning disable CS0618
            var existingSheet = importer.spritesheet;
#pragma warning restore CS0618
            if (existingSheet != null && existingSheet.Length > 0)
            {
                if (existingSheet.Length == 64 || (profile != null && existingSheet.Length == profile.frameRects.Length))
                {
                    return true;
                }
            }

            if (!isVerifiedGeometry)
            {
                Debug.LogWarning($"[CharacterPipeline] NeedsReview: {characterID} ({assetPath}, {width}x{height}) no cuenta con geometría verificada ni perfil de calibración específico. Se preserva el asset intacto.");
                return false;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.spritePixelsPerUnit = 16;

            string baseName = Path.GetFileNameWithoutExtension(assetPath);
            int totalFrames = profile.frameRects.Length;
            SpriteMetaData[] sheet = new SpriteMetaData[totalFrames];

            for (int i = 0; i < totalFrames; i++)
            {
                var r = profile.frameRects[i];
                sheet[i] = new SpriteMetaData
                {
                    name = $"{baseName}_{i}",
                    rect = new Rect(r.x, r.y, r.width, r.height),
                    alignment = (int)SpriteAlignment.BottomCenter,
                    pivot = new Vector2(0.5f, 0f)
                };
            }

#pragma warning disable CS0618
            importer.spritesheet = sheet;
#pragma warning restore CS0618
            importer.SaveAndReimport();
            return true;
        }

        [MenuItem("Tools/Villa del Chef/Characters/2. Build Character Database & Animators", priority = 21)]
        public static void BuildCharacterDatabaseAndAnimators()
        {
            if (!Directory.Exists(ResourcesCharactersRoot))
            {
                Directory.CreateDirectory(ResourcesCharactersRoot);
            }
            if (!Directory.Exists(AnimationsRoot))
            {
                Directory.CreateDirectory(AnimationsRoot);
            }

            string[] directories = Directory.GetDirectories(FriendsRoot);
            int createdOrUpdatedCount = 0;

            Debug.Log("<color=cyan><b>========================================================================================</b></color>");
            Debug.Log("<color=cyan><b>[CharacterPipeline] INFORME DE AUDITORÍA Y SINCRONIZACIÓN DE PERSONAJES</b></color>");
            Debug.Log("<color=cyan><b>========================================================================================</b></color>");

            foreach (string dir in directories)
            {
                string folderName = Path.GetFileName(dir);
                string characterID = NormalizeCharacterID(folderName);
                string displayName = FormatDisplayName(folderName);

                string normalPreviewPath = null;
                string blackChefPreviewPath = null;
                string whiteChefPreviewPath = null;

                string normalMovPath = null;
                string blackChefMovPath = null;
                string whiteChefMovPath = null;

                List<string> warnings = new List<string>();

                string[] pngs = Directory.GetFiles(dir, "*.png");
                foreach (string png in pngs)
                {
                    string fName = Path.GetFileName(png).ToLower();
                    string uPath = png.Replace('\\', '/');

                    var reviewed = VillaDelChef.EditorTools.CharacterSourceReview.Find(uPath);
                    if (reviewed != null && reviewed.approvedForLink && reviewed.characterID == characterID)
                    {
                        if (reviewed.movement)
                        {
                            if (reviewed.outfit == CharacterOutfit.Normal) normalMovPath = uPath;
                            else if (reviewed.outfit == CharacterOutfit.ChefBlack) blackChefMovPath = uPath;
                            else whiteChefMovPath = uPath;
                        }
                        else
                        {
                            if (reviewed.outfit == CharacterOutfit.Normal) normalPreviewPath = uPath;
                            else if (reviewed.outfit == CharacterOutfit.ChefBlack) blackChefPreviewPath = uPath;
                            else whiteChefPreviewPath = uPath;
                        }
                        continue;
                    }

                    if (fName.StartsWith("movimientos"))
                    {
                        if (fName == "movimientos_rnormal.png") normalMovPath = uPath;
                        else if (fName == "movimientos_rnchef.png") blackChefMovPath = uPath;
                        else if (fName == "movimientos_rbchef.png") whiteChefMovPath = uPath;
                        else if (fName == "movimientos.png")
                        {
                            warnings.Add("movimientos.png sin sufijo de vestuario (ambiguo)");
                            // REGLA CRÍTICA JUAN (Sección 4): NO asumir silenciosamente que es movimientos_rnormal
                        }
                    }
                    else
                    {
                        if (fName.EndsWith("_rnormal.png") || fName == "frente.png") normalPreviewPath = uPath;
                        else if (fName.EndsWith("_rnchef.png")) blackChefPreviewPath = uPath;
                        else if (fName.EndsWith("_rbchef.png")) whiteChefPreviewPath = uPath;
                        else if (fName.Contains("rbnormal"))
                        {
                            warnings.Add($"{fName}: Clave 'rbnormal' no oficial (no es ChefWhite)");
                        }
                    }
                }

                // Cargar Sprites estáticos
                Sprite normalPreview = !string.IsNullOrEmpty(normalPreviewPath) ? AssetDatabase.LoadAssetAtPath<Sprite>(normalPreviewPath) : null;
                if (normalPreview == null)
                {
                    // Fallback provisional al Molde Chibi si el modelo de IA no ha generado aún el preview de ropa normal (Decisión 46)
                    normalPreview = ChibiMoldProvider.GetMoldFrame(0);
                }
                Sprite blackChefPreview = !string.IsNullOrEmpty(blackChefPreviewPath) ? AssetDatabase.LoadAssetAtPath<Sprite>(blackChefPreviewPath) : null;
                Sprite whiteChefPreview = !string.IsNullOrEmpty(whiteChefPreviewPath) ? AssetDatabase.LoadAssetAtPath<Sprite>(whiteChefPreviewPath) : null;

                // Cargar o crear CharacterSO primero para disponer de overrides y secuencias personalizadas
                string soPath = $"{ResourcesCharactersRoot}/{characterID}.asset";
                CharacterSO charSO = AssetDatabase.LoadAssetAtPath<CharacterSO>(soPath);
                bool isNew = false;
                if (charSO == null)
                {
                    charSO = ScriptableObject.CreateInstance<CharacterSO>();
                    charSO.characterID = characterID;
                    isNew = true;
                }

                // Preferir hoja derivada normalizada si existe
                string derivedMovPath = $"Assets/_Projet/Generated/CharacterSprites/{characterID}/movimientos_rnormal_normalized.png";
                string effectiveNormalMovPath = ResolveNormalSheet(characterID,
                    File.Exists(derivedMovPath) ? derivedMovPath : normalMovPath);

                string derivedBlackChefMovPath = $"Assets/_Projet/Generated/CharacterSprites/{characterID}/movimientos_rnchef_normalized.png";
                string effectiveBlackChefMovPath = File.Exists(derivedBlackChefMovPath) ? derivedBlackChefMovPath : blackChefMovPath;

                string derivedWhiteChefMovPath = $"Assets/_Projet/Generated/CharacterSprites/{characterID}/movimientos_rbchef_normalized.png";
                string effectiveWhiteChefMovPath = File.Exists(derivedWhiteChefMovPath) ? derivedWhiteChefMovPath : whiteChefMovPath;

                charSO.displayName = displayName;
                charSO.normalPreview = normalPreview;
                charSO.blackChefPreview = blackChefPreview;
                charSO.whiteChefPreview = whiteChefPreview;
                charSO.portrait = normalPreview;

                // Enlazar extractionProfile si existe y no está asignado
                if (charSO.extractionProfile == null)
                {
                    string profPath = $"Assets/_Projet/Generated/CharacterProfiles/{characterID}_sprite_profile.asset";
                    var prof = AssetDatabase.LoadAssetAtPath<CharacterSpriteExtractionProfile>(profPath);
                    if (prof != null) charSO.extractionProfile = prof;
                }

                // Cargar y validar referencias de sprites ANTES de construir los animadores
                if (!string.IsNullOrEmpty(effectiveNormalMovPath))
                {
                    Object[] allAssets = AssetDatabase.LoadAllAssetsAtPath(effectiveNormalMovPath);
                    List<Sprite> sprList = new List<Sprite>();
                    foreach (var a in allAssets)
                    {
                        if (a is Sprite s) sprList.Add(s);
                    }

                    if (sprList.Count >= 32 || (charSO.HasCustomLayout && sprList.Count > 0))
                    {
                        charSO.normalMovementSprites = CharacterAnimationUtility.GetCanonicalSprites(sprList);
                    }
                    else if (charSO.normalMovementSprites != null && charSO.normalMovementSprites.Length >= 32)
                    {
                        // Conservar asignación previa válida
                    }
                    else
                    {
                        warnings.Add($"movimientos_rnormal tiene {sprList.Count} sprites en lugar de un set completo (poses ausentes suplementadas con Molde Chibi)");
                        if (charSO.normalMovementSprites == null || charSO.normalMovementSprites.Length == 0)
                        {
                            charSO.normalMovementSprites = sprList.Count > 0 ? CharacterAnimationUtility.GetCanonicalSprites(sprList) : new Sprite[0];
                        }
                    }
                }
                else if (charSO.normalMovementSprites == null || charSO.normalMovementSprites.Length == 0)
                {
                    charSO.normalMovementSprites = ChibiMoldProvider.GetAllMoldSprites();
                }

                // Crear / Actualizar AnimationClips & Animators por Outfit
                string charAnimDir = $"{AnimationsRoot}/{characterID}";
                if (!Directory.Exists(charAnimDir)) Directory.CreateDirectory(charAnimDir);

                RuntimeAnimatorController normalAnimator = BuildOutfitAnimator(characterID, "Normal", effectiveNormalMovPath, charAnimDir, charSO);
                RuntimeAnimatorController blackChefAnimator = BuildOutfitAnimator(characterID, "ChefBlack", effectiveBlackChefMovPath, charAnimDir, charSO);
                RuntimeAnimatorController whiteChefAnimator = BuildOutfitAnimator(characterID, "ChefWhite", effectiveWhiteChefMovPath, charAnimDir, charSO);

                charSO.normalAnimator = normalAnimator;
                charSO.blackChefAnimator = blackChefAnimator;
                charSO.whiteChefAnimator = whiteChefAnimator;

                if (string.IsNullOrEmpty(charSO.description))
                {
                    charSO.description = $"Chef y amigo de la villa: {displayName}.";
                }

                bool hasNormalOutfit = charSO.normalPreview != null && charSO.normalAnimator != null;
                bool hasChefOutfit = (charSO.blackChefPreview != null && charSO.blackChefAnimator != null) ||
                                     (charSO.whiteChefPreview != null && charSO.whiteChefAnimator != null);
                charSO.canAppearAsCustomer = true;
                charSO.selectableAsPlayer = hasNormalOutfit;
                charSO.selectableAsHelper = hasChefOutfit;
                if (isNew)
                {
                    AssetDatabase.CreateAsset(charSO, soPath);
                }
                else
                {
                    EditorUtility.SetDirty(charSO);
                }

                createdOrUpdatedCount++;

                // Log audit table row
                string warnStr = warnings.Count > 0 ? string.Join(", ", warnings) : "OK";
                string normPrevOk = normalPreview != null ? "OK" : "FALTA";
                string blackPrevOk = blackChefPreview != null ? "OK" : "FALTA";
                string whitePrevOk = whiteChefPreview != null ? "OK" : "FALTA";
                string normMovOk = normalAnimator != null ? "OK" : "FALTA";
                string blackMovOk = blackChefAnimator != null ? "OK" : "FALTA";
                string whiteMovOk = whiteChefAnimator != null ? "OK" : "FALTA";
                string canonicalSprOk = (charSO.normalMovementSprites != null && charSO.normalMovementSprites.Length == 64) ? "64 FRAMES (PASS)" : "NO (INCOMPLETE/AMBIGUOUS)";

                Debug.Log($"<b>[{characterID}]</b> {displayName} | Canonical 64: {canonicalSprOk} | Preview: Normal={normPrevOk}, Black={blackPrevOk}, White={whitePrevOk} | Mov: Normal={normMovOk}, Black={blackMovOk}, White={whiteMovOk} | Warn: {warnStr}");
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"<color=green><b>[CharacterPipeline] Base de datos completada: {createdOrUpdatedCount} CharacterSO sincronizados con éxito.</b></color>");
        }

        // La prueba de idempotencia pasa la ruta original al regenerar un solo vestuario.
        private static string ResolveNormalSheet(string characterID, string source)
        {
            if (characterID != "amaro") return source;
            const string reconstructed = "Assets/_Projet/Generated/CharacterSprites/amaro/movimientos_rnormal_reconstructed.png";
            return File.Exists(reconstructed) ? reconstructed : source;
        }

        public static RuntimeAnimatorController BuildOutfitAnimator(string characterID, string outfitName, string spritesheetPath, string animDir, CharacterSO charSO = null)
        {
            if (outfitName == "Normal") spritesheetPath = ResolveNormalSheet(characterID, spritesheetPath);
            if (string.IsNullOrEmpty(spritesheetPath))
            {
                if (outfitName == "Normal")
                {
                    spritesheetPath = ChibiMoldProvider.EditorAssetPath;
                }
                else
                {
                    return null;
                }
            }

            // Cargar los sprites rebanados
            Object[] allAssets = AssetDatabase.LoadAllAssetsAtPath(spritesheetPath);
            List<Sprite> rawFrames = new List<Sprite>();
            foreach (var a in allAssets)
            {
                if (a is Sprite s) rawFrames.Add(s);
            }

            if (rawFrames.Count == 0) return null;

            // Ordenar por orden canónico visual geométrico (Y descendente, X ascendente)
            Sprite[] canonicalArray = CharacterAnimationUtility.GetCanonicalSprites(rawFrames);
            List<Sprite> frames = new List<Sprite>(canonicalArray);

            string outfitFolder = $"{animDir}/{outfitName}";
            if (!Directory.Exists(outfitFolder)) Directory.CreateDirectory(outfitFolder);

            // Generar o actualizar los 16 AnimationClips respetando customActionSequences de charSO si existen
            var clipIdleDown = GetOrCreateClip($"{outfitFolder}/Idle_Down.anim", GetOutfitActionFrames(charSO, outfitName, frames, CharacterAction.Idle, CharacterDirection.Down, 0), 6f, true);
            var clipWalkDown = GetOrCreateClip($"{outfitFolder}/Walk_Down.anim", GetOutfitActionFrames(charSO, outfitName, frames, CharacterAction.Walk, CharacterDirection.Down, 1), 8f, true);
            var clipIdleUp = GetOrCreateClip($"{outfitFolder}/Idle_Up.anim", GetOutfitActionFrames(charSO, outfitName, frames, CharacterAction.Idle, CharacterDirection.Up, 2), 6f, true);
            var clipWalkUp = GetOrCreateClip($"{outfitFolder}/Walk_Up.anim", GetOutfitActionFrames(charSO, outfitName, frames, CharacterAction.Walk, CharacterDirection.Up, 3), 8f, true);
            var clipIdleLeft = GetOrCreateClip($"{outfitFolder}/Idle_Left.anim", GetOutfitActionFrames(charSO, outfitName, frames, CharacterAction.Idle, CharacterDirection.Left, 4), 6f, true);
            var clipWalkLeft = GetOrCreateClip($"{outfitFolder}/Walk_Left.anim", GetOutfitActionFrames(charSO, outfitName, frames, CharacterAction.Walk, CharacterDirection.Left, 5), 8f, true);
            var clipIdleRight = GetOrCreateClip($"{outfitFolder}/Idle_Right.anim", GetOutfitActionFrames(charSO, outfitName, frames, CharacterAction.Idle, CharacterDirection.Right, 6), 6f, true);
            var clipWalkRight = GetOrCreateClip($"{outfitFolder}/Walk_Right.anim", GetOutfitActionFrames(charSO, outfitName, frames, CharacterAction.Walk, CharacterDirection.Right, 7), 8f, true);
            var clipCookDown = GetOrCreateClip($"{outfitFolder}/Cook_Down.anim", GetOutfitActionFrames(charSO, outfitName, frames, CharacterAction.Cook, CharacterDirection.Down, 8), 8f, true);
            var clipCookUp = GetOrCreateClip($"{outfitFolder}/Cook_Up.anim", GetOutfitActionFrames(charSO, outfitName, frames, CharacterAction.Cook, CharacterDirection.Up, 9), 8f, true);
            var clipCookLeft = GetOrCreateClip($"{outfitFolder}/Cook_Left.anim", GetOutfitActionFrames(charSO, outfitName, frames, CharacterAction.Cook, CharacterDirection.Left, 10), 8f, true);
            var clipCookRight = GetOrCreateClip($"{outfitFolder}/Cook_Right.anim", GetOutfitActionFrames(charSO, outfitName, frames, CharacterAction.Cook, CharacterDirection.Right, 11), 8f, true);
            var clipThink = GetOrCreateClip($"{outfitFolder}/Think.anim", GetOutfitActionFrames(charSO, outfitName, frames, CharacterAction.Think, CharacterDirection.Down, 12), 6f, true);
            var clipPickup = GetOrCreateClip($"{outfitFolder}/Pickup.anim", GetOutfitActionFrames(charSO, outfitName, frames, CharacterAction.Pickup, CharacterDirection.Down, 13), 8f, false);
            var clipCarryServe = GetOrCreateClip($"{outfitFolder}/Carry_Serve.anim", GetOutfitActionFrames(charSO, outfitName, frames, CharacterAction.CarryServe, CharacterDirection.Down, 14), 8f, true);
            var clipCelebrate = GetOrCreateClip($"{outfitFolder}/Celebrate.anim", GetOutfitActionFrames(charSO, outfitName, frames, CharacterAction.Celebrate, CharacterDirection.Down, 15), 8f, false);

            // Generar o actualizar AnimatorController
            string controllerPath = $"{outfitFolder}/{characterID}_{outfitName}_Controller.controller";
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            }

            // Asegurar parámetros requeridos (Regla 29)
            EnsureControllerParameter(controller, "MoveX", AnimatorControllerParameterType.Float, 0f);
            EnsureControllerParameter(controller, "MoveY", AnimatorControllerParameterType.Float, -1f); // Default mirando hacia abajo
            EnsureControllerParameter(controller, "Speed", AnimatorControllerParameterType.Float, 0f);
            EnsureControllerParameter(controller, "IsCooking", AnimatorControllerParameterType.Bool, 0f);
            EnsureControllerParameter(controller, "IsThinking", AnimatorControllerParameterType.Bool, 0f);
            EnsureControllerParameter(controller, "IsCarrying", AnimatorControllerParameterType.Bool, 0f);
            EnsureControllerParameter(controller, "Pickup", AnimatorControllerParameterType.Trigger, 0f);
            EnsureControllerParameter(controller, "Serve", AnimatorControllerParameterType.Trigger, 0f);
            EnsureControllerParameter(controller, "Celebrate", AnimatorControllerParameterType.Trigger, 0f);

            var rootStateMachine = controller.layers[0].stateMachine;

            // Limpiar estados y transiciones previas para reconstruir arquitectura direccional limpia
            while (rootStateMachine.anyStateTransitions.Length > 0)
            {
                rootStateMachine.RemoveAnyStateTransition(rootStateMachine.anyStateTransitions[0]);
            }
            var existingStates = rootStateMachine.states;
            for (int i = existingStates.Length - 1; i >= 0; i--)
            {
                rootStateMachine.RemoveState(existingStates[i].state);
            }

            // REGLA CRÍTICA FASE 7.0.2 (Sección 33): Limpiar sub-assets BlendTree huérfanos antes de recrear para garantizar idempotencia
            Object[] existingSubAssets = AssetDatabase.LoadAllAssetsAtPath(controllerPath);
            foreach (var sub in existingSubAssets)
            {
                if (sub is BlendTree bt && !AssetDatabase.IsMainAsset(sub))
                {
                    Object.DestroyImmediate(sub, true);
                }
            }

            // 1. Blend Tree: Idle (Direccional 2D con MoveX y MoveY)
            AnimatorState stateIdle = controller.CreateBlendTreeInController("Idle_Tree", out BlendTree idleTree);
            stateIdle.name = "Idle";
            idleTree.name = "Idle_Tree";
            idleTree.blendType = BlendTreeType.SimpleDirectional2D;
            idleTree.blendParameter = "MoveX";
            idleTree.blendParameterY = "MoveY";
            idleTree.AddChild(clipIdleDown, new Vector2(0f, -1f));
            idleTree.AddChild(clipIdleUp, new Vector2(0f, 1f));
            idleTree.AddChild(clipIdleLeft, new Vector2(-1f, 0f));
            idleTree.AddChild(clipIdleRight, new Vector2(1f, 0f));

            rootStateMachine.defaultState = stateIdle;

            // 2. Blend Tree: Walk (Direccional 2D con MoveX y MoveY)
            AnimatorState stateWalk = controller.CreateBlendTreeInController("Walk_Tree", out BlendTree walkTree);
            stateWalk.name = "Walk";
            walkTree.name = "Walk_Tree";
            walkTree.blendType = BlendTreeType.SimpleDirectional2D;
            walkTree.blendParameter = "MoveX";
            walkTree.blendParameterY = "MoveY";
            walkTree.AddChild(clipWalkDown, new Vector2(0f, -1f));
            walkTree.AddChild(clipWalkUp, new Vector2(0f, 1f));
            walkTree.AddChild(clipWalkLeft, new Vector2(-1f, 0f));
            walkTree.AddChild(clipWalkRight, new Vector2(1f, 0f));

            // 3. Blend Tree: Cook (Direccional 2D según dirección orientada)
            AnimatorState stateCook = controller.CreateBlendTreeInController("Cook_Tree", out BlendTree cookTree);
            stateCook.name = "Cook";
            cookTree.name = "Cook_Tree";
            cookTree.blendType = BlendTreeType.SimpleDirectional2D;
            cookTree.blendParameter = "MoveX";
            cookTree.blendParameterY = "MoveY";
            cookTree.AddChild(clipCookDown, new Vector2(0f, -1f));
            cookTree.AddChild(clipCookUp, new Vector2(0f, 1f));
            cookTree.AddChild(clipCookLeft, new Vector2(-1f, 0f));
            cookTree.AddChild(clipCookRight, new Vector2(1f, 0f));

            // 4. Estados adicionales
            var stateCarry = rootStateMachine.AddState("Carry");
            stateCarry.motion = clipCarryServe;

            var stateThink = rootStateMachine.AddState("Think");
            stateThink.motion = clipThink;

            var statePickup = rootStateMachine.AddState("Pickup");
            statePickup.motion = clipPickup;

            var stateServe = rootStateMachine.AddState("Serve");
            stateServe.motion = clipCarryServe;

            var stateCelebrate = rootStateMachine.AddState("Celebrate");
            stateCelebrate.motion = clipCelebrate;

            // Transiciones Locomoción: Idle <-> Walk
            var toWalk = stateIdle.AddTransition(stateWalk);
            toWalk.AddCondition(AnimatorConditionMode.Greater, 0.05f, "Speed");
            toWalk.hasExitTime = false;
            toWalk.duration = 0.05f;

            var toIdle = stateWalk.AddTransition(stateIdle);
            toIdle.AddCondition(AnimatorConditionMode.Less, 0.05f, "Speed");
            toIdle.hasExitTime = false;
            toIdle.duration = 0.05f;

            // Transiciones de Carga de Platos (Carry)
            var idleToCarry = stateIdle.AddTransition(stateCarry);
            idleToCarry.AddCondition(AnimatorConditionMode.If, 0, "IsCarrying");
            idleToCarry.hasExitTime = false;
            idleToCarry.duration = 0.05f;

            var walkToCarry = stateWalk.AddTransition(stateCarry);
            walkToCarry.AddCondition(AnimatorConditionMode.If, 0, "IsCarrying");
            walkToCarry.hasExitTime = false;
            walkToCarry.duration = 0.05f;

            var carryToIdle = stateCarry.AddTransition(stateIdle);
            carryToIdle.AddCondition(AnimatorConditionMode.IfNot, 0, "IsCarrying");
            carryToIdle.AddCondition(AnimatorConditionMode.Less, 0.05f, "Speed");
            carryToIdle.hasExitTime = false;
            carryToIdle.duration = 0.05f;

            var carryToWalk = stateCarry.AddTransition(stateWalk);
            carryToWalk.AddCondition(AnimatorConditionMode.IfNot, 0, "IsCarrying");
            carryToWalk.AddCondition(AnimatorConditionMode.Greater, 0.05f, "Speed");
            carryToWalk.hasExitTime = false;
            carryToWalk.duration = 0.05f;

            // Transiciones AnyState -> Cocina
            var toCook = rootStateMachine.AddAnyStateTransition(stateCook);
            toCook.canTransitionToSelf = false;
            toCook.AddCondition(AnimatorConditionMode.If, 0, "IsCooking");
            toCook.hasExitTime = false;
            toCook.duration = 0.05f;

            var fromCook = stateCook.AddTransition(stateIdle);
            fromCook.AddCondition(AnimatorConditionMode.IfNot, 0, "IsCooking");
            fromCook.hasExitTime = false;
            fromCook.duration = 0.05f;

            // Transiciones AnyState -> Think
            var toThink = rootStateMachine.AddAnyStateTransition(stateThink);
            toThink.canTransitionToSelf = false;
            toThink.AddCondition(AnimatorConditionMode.If, 0, "IsThinking");
            toThink.hasExitTime = false;
            toThink.duration = 0.05f;

            var fromThink = stateThink.AddTransition(stateIdle);
            fromThink.AddCondition(AnimatorConditionMode.IfNot, 0, "IsThinking");
            fromThink.hasExitTime = false;
            fromThink.duration = 0.05f;

            // Triggers: Pickup, Serve, Celebrate
            var toPickup = rootStateMachine.AddAnyStateTransition(statePickup);
            toPickup.canTransitionToSelf = false;
            toPickup.AddCondition(AnimatorConditionMode.If, 0, "Pickup");
            toPickup.hasExitTime = false;
            toPickup.duration = 0.05f;

            var fromPickup = statePickup.AddTransition(stateIdle);
            fromPickup.hasExitTime = true;
            fromPickup.exitTime = 1f;
            fromPickup.duration = 0.05f;

            var toServe = rootStateMachine.AddAnyStateTransition(stateServe);
            toServe.canTransitionToSelf = false;
            toServe.AddCondition(AnimatorConditionMode.If, 0, "Serve");
            toServe.hasExitTime = false;
            toServe.duration = 0.05f;

            var fromServe = stateServe.AddTransition(stateIdle);
            fromServe.hasExitTime = true;
            fromServe.exitTime = 1f;
            fromServe.duration = 0.05f;

            var toCelebrate = rootStateMachine.AddAnyStateTransition(stateCelebrate);
            toCelebrate.canTransitionToSelf = false;
            toCelebrate.AddCondition(AnimatorConditionMode.If, 0, "Celebrate");
            toCelebrate.hasExitTime = false;
            toCelebrate.duration = 0.05f;

            var fromCelebrate = stateCelebrate.AddTransition(stateIdle);
            fromCelebrate.hasExitTime = true;
            fromCelebrate.exitTime = 1f;
            fromCelebrate.duration = 0.05f;

            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static void EnsureControllerParameter(AnimatorController ctrl, string name, AnimatorControllerParameterType type, float defaultFloat = 0f)
        {
            foreach (var p in ctrl.parameters)
            {
                if (p.name == name) return;
            }

            ctrl.AddParameter(new AnimatorControllerParameter
            {
                name = name,
                type = type,
                defaultFloat = defaultFloat
            });
        }

        private static AnimationClip GetOrCreateClip(string clipPath, List<Sprite> spriteFrames, float sampleRate, bool loop)
        {
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            bool isNew = false;
            if (clip == null)
            {
                clip = new AnimationClip();
                isNew = true;
            }

            clip.frameRate = sampleRate;
            if (loop)
            {
                var settings = AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime = true;
                AnimationUtility.SetAnimationClipSettings(clip, settings);
            }

            EditorCurveBinding binding = new EditorCurveBinding
            {
                type = typeof(SpriteRenderer),
                path = "",
                propertyName = "m_Sprite"
            };

            if (spriteFrames == null || spriteFrames.Count == 0)
            {
                // Secuencia ausente en este vestuario: limpiar curvas para no dejar referencias residuales
                AnimationUtility.SetObjectReferenceCurve(clip, binding, new ObjectReferenceKeyframe[0]);
                if (isNew)
                {
                    AssetDatabase.CreateAsset(clip, clipPath);
                }
                else
                {
                    EditorUtility.SetDirty(clip);
                }
                return clip;
            }

            ObjectReferenceKeyframe[] keyframes = new ObjectReferenceKeyframe[spriteFrames.Count];
            float frameDuration = 1f / sampleRate;
            for (int i = 0; i < spriteFrames.Count; i++)
            {
                keyframes[i] = new ObjectReferenceKeyframe
                {
                    time = i * frameDuration,
                    value = spriteFrames[i]
                };
            }

            AnimationUtility.SetObjectReferenceCurve(clip, binding, keyframes);

            if (isNew)
            {
                AssetDatabase.CreateAsset(clip, clipPath);
            }
            else
            {
                EditorUtility.SetDirty(clip);
            }

            return clip;
        }

        private static List<Sprite> GetOutfitActionFrames(CharacterSO charSO, string outfitName, List<Sprite> outfitFrames, CharacterAction action, CharacterDirection direction, int canonicalRow)
        {
            // REGLA CRÍTICA (Sección 3 & 10): Aislamiento absoluto por vestuario.
            // Normal = rnormal, ChefBlack = rnchef, ChefWhite = rbchef.
            // Decisión Técnica 46: Si una pose no está disponible en la hoja del personaje, se reemplaza por el Molde Chibi.
            CharacterOutfit outfit = CharacterOutfit.Normal;
            if (outfitName == "ChefBlack") outfit = CharacterOutfit.ChefBlack;
            else if (outfitName == "ChefWhite") outfit = CharacterOutfit.ChefWhite;

            if (outfit == CharacterOutfit.Normal)
            {
                if (charSO != null && charSO.HasCustomLayout)
                {
                    Sprite[] seq = charSO.GetActionFrames(action, direction);
                    if (seq != null && seq.Length > 0)
                    {
                        return new List<Sprite>(seq);
                    }
                    // Decisión Técnica 46: Fallback a Molde Chibi si no encuentra la pose en el layout personalizado
                    var mold = ChibiMoldProvider.GetMoldActionFrames(action, direction);
                    if (mold != null && mold.Length > 0)
                    {
                        return new List<Sprite>(mold);
                    }
                    return new List<Sprite>();
                }

                if (outfitFrames != null && outfitFrames.Count == 64)
                {
                    var slice = GetFramesSlice(outfitFrames, canonicalRow * 4, 4);
                    bool hasNull = false;
                    for (int i = 0; i < slice.Count; i++)
                    {
                        if (slice[i] == null) { hasNull = true; break; }
                    }
                    if (!hasNull && slice.Count == 4) return slice;

                    // Si algún frame es nulo, completar con el molde chibi
                    var mold = ChibiMoldProvider.GetMoldActionFrames(action, direction);
                    List<Sprite> res = new List<Sprite>();
                    for (int i = 0; i < 4; i++)
                    {
                        if (i < slice.Count && slice[i] != null) res.Add(slice[i]);
                        else if (mold != null && i < mold.Length) res.Add(mold[i]);
                    }
                    return res;
                }

                // Si la hoja no tiene 64 frames (ej. hojas cortas con solo caminata o reposo)
                if (outfitFrames != null && outfitFrames.Count > 0)
                {
                    int start = canonicalRow * 4;
                    var slice = GetFramesSlice(outfitFrames, start, 4);
                    if (slice != null && slice.Count == 4 && slice[0] != null)
                    {
                        return slice;
                    }
                }

                // Decisión Técnica 46: Fallback a Molde Chibi
                var fallbackMold = ChibiMoldProvider.GetMoldActionFrames(action, direction);
                return fallbackMold != null ? new List<Sprite>(fallbackMold) : new List<Sprite>();
            }

            // Para ChefBlack y ChefWhite:
            // 1. Si el personaje declara mapeo explícito verificado para este outfit:
            if (charSO != null && charSO.TryGetCustomSequence(action, direction, out int[] chefIndices, outfit))
            {
                List<Sprite> res = new List<Sprite>();
                for (int i = 0; i < chefIndices.Length; i++)
                {
                    int idx = chefIndices[i];
                    if (outfitFrames != null && idx >= 0 && idx < outfitFrames.Count && outfitFrames[idx] != null)
                    {
                        res.Add(outfitFrames[idx]);
                    }
                }
                if (res.Count > 0) return res;
            }

            // 2. Si el vestuario Chef tiene 64 frames estándar:
            if (outfitFrames != null && outfitFrames.Count == 64 && (charSO == null || charSO.HasCanonicalMovementSprites || !charSO.HasCustomLayout))
            {
                int start = canonicalRow * 4;
                var slice = GetFramesSlice(outfitFrames, start, 4);
                bool hasNull = false;
                for (int i = 0; i < slice.Count; i++)
                {
                    if (slice[i] == null) { hasNull = true; break; }
                }
                if (!hasNull && slice.Count == 4) return slice;

                var mold = ChibiMoldProvider.GetMoldActionFrames(action, direction);
                List<Sprite> res = new List<Sprite>();
                for (int i = 0; i < 4; i++)
                {
                    if (i < slice.Count && slice[i] != null) res.Add(slice[i]);
                    else if (mold != null && i < mold.Length) res.Add(mold[i]);
                }
                return res;
            }

            // 2.5. Si el vestuario Chef tiene frames disponibles (ej. hoja parcial de 32 o 52 frames):
            if (outfitFrames != null && outfitFrames.Count > 0)
            {
                int start = canonicalRow * 4;
                var slice = GetFramesSlice(outfitFrames, start, 4);
                if (slice.Count > 0)
                {
                    var mold = ChibiMoldProvider.GetMoldActionFrames(action, direction);
                    List<Sprite> res = new List<Sprite>();
                    for (int i = 0; i < 4; i++)
                    {
                        if (i < slice.Count && slice[i] != null) res.Add(slice[i]);
                        else if (mold != null && i < mold.Length) res.Add(mold[i]);
                    }
                    if (res.Count > 0) return res;
                }
            }

            // 3. Decisión Técnica 46: Para personajes que no tienen vestuario Chef verificado (ej. Alex, Andrés Arica)
            // o vestuarios incompletos: fallback al Molde Chibi neutral (plantilla_movimientos_16x4).
            // NOTA: Molde Chibi NO viola aislamiento de vestuario (no usa ropa normal del personaje).
            var chefMoldFallback = ChibiMoldProvider.GetMoldActionFrames(action, direction);
            return chefMoldFallback != null ? new List<Sprite>(chefMoldFallback) : new List<Sprite>();
        }

        private static List<Sprite> GetFramesSlice(List<Sprite> allFrames, int start, int count)
        {
            List<Sprite> slice = new List<Sprite>();
            for (int i = start; i < start + count && i < allFrames.Count; i++)
            {
                slice.Add(allFrames[i]);
            }
            return slice;
        }

        private static int ExtractIndex(string name)
        {
            int lastUnderscore = name.LastIndexOf('_');
            if (lastUnderscore >= 0 && lastUnderscore < name.Length - 1)
            {
                if (int.TryParse(name.Substring(lastUnderscore + 1), out int val))
                {
                    return val;
                }
            }
            return 0;
        }

        public static string NormalizeCharacterID(string folderName)
        {
            // Reemplazar espacios y caracteres especiales por guiones bajos
            string normalized = folderName.Trim().ToLower().Replace(' ', '_').Replace('.', '_').Replace('-', '_');
            return normalized;
        }

        public static string FormatDisplayName(string folderName)
        {
            // Devolver nombre legible (ej: "diego serena" -> "Diego Serena", "andres_arica" -> "Andrés Arica")
            string clean = folderName.Replace('_', ' ').Replace('.', ' ').Trim();
            var words = clean.Split(' ');
            for (int i = 0; i < words.Length; i++)
            {
                if (words[i].Length > 0)
                {
                    words[i] = char.ToUpper(words[i][0]) + words[i].Substring(1).ToLower();
                }
            }
            return string.Join(" ", words);
        }
    }
}
#endif
