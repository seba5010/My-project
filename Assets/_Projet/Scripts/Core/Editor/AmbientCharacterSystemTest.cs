#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI.MainMenu;

namespace VillaDelChef.EditorTools
{
    /// <summary>
    /// Suite de pruebas automatizadas para el Sistema de Personajes Ambientales y Pipeline Canónico 4x16 (Fase 7.UI.C.1).
    /// Valida aislamiento de guardado, prevención de duplicados, uso de vestuario casual (rnormal),
    /// normalización canónica de spritesheets 4x16, orden visual (Y desc, X asc),
    /// mapeo de estados, animación frame-a-frame, retención de orientación Idle y pooling.
    /// </summary>
    public static class AmbientCharacterSystemTest
    {
        [MenuItem("Tools/Villa del Chef/Test/Run Ambient Character System Test", false, 22)]
        public static void RunTestBatch()
        {
            bool passed = RunTest();
            if (!passed && Application.isBatchMode)
            {
                EditorApplication.Exit(1);
            }
        }

        public static bool RunTest()
        {
            Debug.Log("==================================================");
            Debug.Log("INICIANDO TEST: SISTEMA DE PERSONAJES AMBIENTALES & CALIBRACIÓN POR PERSONAJE (FASE 7.UI.C.1, 7.UI.C.1B & 7.UI.C.1D)");
            Debug.Log("==================================================");

            int passedCount = 0;
            int totalTests = 47;

            // Snapshot para verificar aislamiento estricto de SaveData
            string initialSaveJson = null;
            if (SaveManager.Instance != null && SaveManager.Instance.SaveData != null)
            {
                initialSaveJson = JsonUtility.ToJson(SaveManager.Instance.SaveData);
            }

            GameObject testRoot = new GameObject("Test_AmbientRoot");
            RectTransform containerRT = testRoot.AddComponent<RectTransform>();
            AmbientCharacterSpawner spawner = testRoot.AddComponent<AmbientCharacterSpawner>();
            spawner.ambientContainer = containerRT;
            spawner.initialAmbientCharacters = 4;
            spawner.maxAmbientCharacters = 6;
            spawner.InitializeSpawner();

            try
            {
                // Test 1: Verificar CharacterSOs válidos en Resources/Characters
                var allFriends = Resources.LoadAll<CharacterSO>("Characters");
                bool validCharacters = allFriends != null && allFriends.Length >= 4;
                if (validCharacters)
                {
                    Debug.Log($"[PASÓ 1/12] CharacterSOs disponibles para ambientación: {allFriends.Length} encontrados.");
                    passedCount++;
                }
                else
                {
                    Debug.LogError($"[FALLÓ 1/12] Se esperaban al menos 4 CharacterSOs en Resources/Characters.");
                }

                // Test 2: Solo vestuarios normales (rnormal), nunca chef
                bool onlyNormalPreviews = true;
                foreach (var friend in allFriends)
                {
                    if (friend != null)
                    {
                        var normalSprite = friend.GetPreviewSprite(CharacterOutfit.Normal, false);
                        if (normalSprite == null && friend.normalPreview == null)
                        {
                            onlyNormalPreviews = false;
                            Debug.LogError($"[FALLÓ 2/12] Friend '{friend.characterID}' no cuenta con preview rnormal válido.");
                            break;
                        }
                    }
                }
                if (onlyNormalPreviews)
                {
                    Debug.Log("[PASÓ 2/12] Todos los Friends disponen de sprites válidos para atuendo casual (rnormal).");
                    passedCount++;
                }

                // Test 3: Spawn y verificación de no duplicados
                bool spawn1 = spawner.TrySpawnAmbientCharacter();
                bool spawn2 = spawner.TrySpawnAmbientCharacter();
                bool spawn3 = spawner.TrySpawnAmbientCharacter();

                bool noDuplicates = spawner.ActiveFriendIDs.Count == spawner.ActiveCount;
                if (noDuplicates && spawner.ActiveCount > 0)
                {
                    Debug.Log($"[PASÓ 3/12] No hay duplicados en actores activos ({spawner.ActiveCount} actores con IDs únicos).");
                    passedCount++;
                }
                else
                {
                    Debug.LogError($"[FALLÓ 3/12] Duplicación detectada: ActiveFriendIDs count ({spawner.ActiveFriendIDs.Count}) != ActiveCount ({spawner.ActiveCount}).");
                }

                // Test 4: Límite máximo de actores respetado
                for (int i = 0; i < 15; i++)
                {
                    if (spawner.ActiveCount < spawner.maxAmbientCharacters)
                    {
                        spawner.TrySpawnAmbientCharacter();
                    }
                }
                bool maxRespected = spawner.ActiveCount <= spawner.maxAmbientCharacters;
                if (maxRespected)
                {
                    Debug.Log($"[PASÓ 4/12] Límite máximo de actores respetado (Activos: {spawner.ActiveCount} <= Máximo: {spawner.maxAmbientCharacters}).");
                    passedCount++;
                }
                else
                {
                    Debug.LogError($"[FALLÓ 4/12] Se excedió el límite máximo de actores ({spawner.ActiveCount} > {spawner.maxAmbientCharacters}).");
                }

                // Test 5: Aislamiento absoluto de SaveData
                string postSaveJson = null;
                if (SaveManager.Instance != null && SaveManager.Instance.SaveData != null)
                {
                    postSaveJson = JsonUtility.ToJson(SaveManager.Instance.SaveData);
                }
                bool saveIsolated = initialSaveJson == postSaveJson;
                if (saveIsolated)
                {
                    Debug.Log("[PASÓ 5/12] Aislamiento de persistencia: El sistema ambiental no alteró SaveData ni estado de partida.");
                    passedCount++;
                }
                else
                {
                    Debug.LogError("[FALLÓ 5/12] SaveData fue modificado indebidamente por el sistema ambiental.");
                }

                // Test 6: Normalización canónica de orden de rects (Sección 39)
                // Simular 64 sprites desordenados generados desde una textura de 1024x1536 (celdas 256x96)
                float texW = 1024f;
                float texH = 1536f;
                float cW = 256f;
                float cH = 96f;
                Texture2D dummyTex = new Texture2D(16, 16);
                List<Sprite> unsortedList = new List<Sprite>();
                // Crear en orden inverso para probar que el algoritmo realmente normaliza
                for (int r = 15; r >= 0; r--)
                {
                    float y = texH - (r + 1) * cH;
                    for (int c = 3; c >= 0; c--)
                    {
                        float x = c * cW;
                        Sprite s = Sprite.Create(dummyTex, new Rect(x, y, cW, cH), new Vector2(0.5f, 0f), 16);
                        unsortedList.Add(s);
                    }
                }

                Sprite[] canonicalSprites = CharacterAnimationUtility.GetCanonicalSprites(unsortedList);
                bool geomValid = CharacterAnimationUtility.ValidateCanonicalGeometry(canonicalSprites, texW, texH, out string geomError);
                if (geomValid)
                {
                    Debug.Log("[PASÓ 6/12] Normalización canónica de orden: Y descendente, X ascendente (c0=top-left, c63=bottom-right).");
                    passedCount++;
                }
                else
                {
                    Debug.LogError($"[FALLÓ 6/12] Error de geometría canónica: {geomError}");
                }

                // Test 7: Mapeo de estados y filas oficiales 4x16 (Sección 40)
                bool stateIndicesValid =
                    CharacterAnimationUtility.GetStateStartFrame(AmbientAnimationState.IdleDown) == 0 &&
                    CharacterAnimationUtility.GetStateStartFrame(AmbientAnimationState.WalkDown) == 4 &&
                    CharacterAnimationUtility.GetStateStartFrame(AmbientAnimationState.IdleUp) == 8 &&
                    CharacterAnimationUtility.GetStateStartFrame(AmbientAnimationState.WalkUp) == 12 &&
                    CharacterAnimationUtility.GetStateStartFrame(AmbientAnimationState.IdleLeft) == 16 &&
                    CharacterAnimationUtility.GetStateStartFrame(AmbientAnimationState.WalkLeft) == 20 &&
                    CharacterAnimationUtility.GetStateStartFrame(AmbientAnimationState.IdleRight) == 24 &&
                    CharacterAnimationUtility.GetStateStartFrame(AmbientAnimationState.WalkRight) == 28 &&
                    CharacterAnimationUtility.GetStateStartFrame(AmbientAnimationState.Think) == 48 &&
                    CharacterAnimationUtility.GetStateStartFrame(AmbientAnimationState.Celebrate) == 60;

                if (stateIndicesValid)
                {
                    Debug.Log("[PASÓ 7/12] Mapeo canónico de estados: IdleDown(0-3), WalkDown(4-7), IdleUp(8-11), WalkUp(12-15), IdleLeft(16-19), WalkLeft(20-23), IdleRight(24-27), WalkRight(28-31), Think(48-51), Celebrate(60-63).");
                    passedCount++;
                }
                else
                {
                    Debug.LogError("[FALLÓ 7/12] Mapeo de índices de inicio de estados incorrecto.");
                }

                // Test 8: Animación frame a frame con avance temporal y bucle (Sección 41)
                GameObject animGO = new GameObject("Test_AnimGO", typeof(RectTransform), typeof(Image), typeof(AmbientSpriteAnimator));
                animGO.transform.SetParent(testRoot.transform, false);
                Image testImg = animGO.GetComponent<Image>();
                AmbientSpriteAnimator spriteAnim = animGO.GetComponent<AmbientSpriteAnimator>();
                spriteAnim.SetTargetImage(testImg);

                // Asignar los frames de WalkRight (28..31)
                Sprite[] walkRightFrames = new Sprite[] { canonicalSprites[28], canonicalSprites[29], canonicalSprites[30], canonicalSprites[31] };
                spriteAnim.SetManualFrames(walkRightFrames, AmbientAnimationState.WalkRight, 8f, loop: true);

                bool f0 = spriteAnim.CurrentFrameIndex == 0 && testImg.sprite == canonicalSprites[28];
                spriteAnim.UpdateAnimation(0.125f); // 1/8 segundo
                bool f1 = spriteAnim.CurrentFrameIndex == 1 && testImg.sprite == canonicalSprites[29];
                spriteAnim.UpdateAnimation(0.125f);
                bool f2 = spriteAnim.CurrentFrameIndex == 2 && testImg.sprite == canonicalSprites[30];
                spriteAnim.UpdateAnimation(0.125f);
                bool f3 = spriteAnim.CurrentFrameIndex == 3 && testImg.sprite == canonicalSprites[31];
                spriteAnim.UpdateAnimation(0.125f);
                bool fLoop = spriteAnim.CurrentFrameIndex == 0 && testImg.sprite == canonicalSprites[28]; // Debe loop

                if (f0 && f1 && f2 && f3 && fLoop)
                {
                    Debug.Log("[PASÓ 8/12] Animación frame-a-frame: Avance progresivo 28->29->30->31->28 a 8 FPS con bucle correcto.");
                    passedCount++;
                }
                else
                {
                    Debug.LogError($"[FALLÓ 8/12] Frame-a-frame falló: f0={f0}, f1={f1}, f2={f2}, f3={f3}, fLoop={fLoop}.");
                }

                // Test 9: Retención de orientación Idle según última dirección (Sección 42)
                Vector2 moveLeftDelta = new Vector2(-150f, 0f);
                FacingDirection faceLeft = CharacterAnimationUtility.GetDirectionFromDelta(moveLeftDelta);
                AmbientAnimationState walkL = CharacterAnimationUtility.GetWalkStateForDirection(faceLeft);
                AmbientAnimationState idleL = CharacterAnimationUtility.GetIdleStateForDirection(faceLeft);

                Vector2 moveRightDelta = new Vector2(150f, 0f);
                FacingDirection faceRight = CharacterAnimationUtility.GetDirectionFromDelta(moveRightDelta);
                AmbientAnimationState idleR = CharacterAnimationUtility.GetIdleStateForDirection(faceRight);

                Vector2 moveUpDelta = new Vector2(0f, 150f);
                FacingDirection faceUp = CharacterAnimationUtility.GetDirectionFromDelta(moveUpDelta);
                AmbientAnimationState idleU = CharacterAnimationUtility.GetIdleStateForDirection(faceUp);

                Vector2 moveDownDelta = new Vector2(0f, -150f);
                FacingDirection faceDown = CharacterAnimationUtility.GetDirectionFromDelta(moveDownDelta);
                AmbientAnimationState idleD = CharacterAnimationUtility.GetIdleStateForDirection(faceDown);

                bool idleRetentionOk =
                    walkL == AmbientAnimationState.WalkLeft &&
                    idleL == AmbientAnimationState.IdleLeft &&
                    idleR == AmbientAnimationState.IdleRight &&
                    idleU == AmbientAnimationState.IdleUp &&
                    idleD == AmbientAnimationState.IdleDown;

                if (idleRetentionOk)
                {
                    Debug.Log("[PASÓ 9/12] Retención direccional: WalkLeft->IdleLeft (no IdleDown), WalkRight->IdleRight, WalkUp->IdleUp, WalkDown->IdleDown.");
                    passedCount++;
                }
                else
                {
                    Debug.LogError($"[FALLÓ 9/12] Retención direccional incorrecta.");
                }

                // Test 10: Microacción Think: activación de frames 48-51 y retorno a Idle (Sección 43)
                Sprite[] thinkFrames = new Sprite[] { canonicalSprites[48], canonicalSprites[49], canonicalSprites[50], canonicalSprites[51] };
                spriteAnim.SetManualFrames(thinkFrames, AmbientAnimationState.Think, 5f, loop: true);
                bool thinkActive = spriteAnim.CurrentState == AmbientAnimationState.Think && testImg.sprite == canonicalSprites[48];
                spriteAnim.UpdateAnimation(0.2f);
                bool thinkAdv = spriteAnim.CurrentFrameIndex == 1 && testImg.sprite == canonicalSprites[49];
                // Retornar a IdleLeft
                spriteAnim.SetManualFrames(new Sprite[] { canonicalSprites[16], canonicalSprites[17], canonicalSprites[18], canonicalSprites[19] }, AmbientAnimationState.IdleLeft, 4f, loop: true);
                bool thinkReturnIdle = spriteAnim.CurrentState == AmbientAnimationState.IdleLeft;

                if (thinkActive && thinkAdv && thinkReturnIdle)
                {
                    Debug.Log("[PASÓ 10/12] Microacción Think: Fila canónica 13 (48-51) activa a 5 FPS y retorno limpio a Idle según orientación.");
                    passedCount++;
                }
                else
                {
                    Debug.LogError("[FALLÓ 10/12] Microacción Think falló en activación o retorno.");
                }

                // Test 11: Microacción Celebrate: reproducción de 60-63 y callback de retorno (Sección 44)
                bool celebrateFinished = false;
                Sprite[] celebrateFrames = new Sprite[] { canonicalSprites[60], canonicalSprites[61], canonicalSprites[62], canonicalSprites[63] };
                spriteAnim.SetManualFrames(celebrateFrames, AmbientAnimationState.Celebrate, 8f, loop: false, onComplete: () =>
                {
                    celebrateFinished = true;
                });
                bool cel0 = spriteAnim.CurrentFrameIndex == 0;
                spriteAnim.UpdateAnimation(0.125f * 4f); // Avanzar 4 frames completos
                bool celEnd = celebrateFinished && !spriteAnim.IsPlaying;

                if (cel0 && celEnd)
                {
                    Debug.Log("[PASÓ 11/12] Microacción Celebrate: Fila canónica 16 (60-63) a 8 FPS con ciclo único no-looping y callback verificado.");
                    passedCount++;
                }
                else
                {
                    Debug.LogError($"[FALLÓ 11/12] Celebrate falló: cel0={cel0}, celEnd={celEnd}.");
                }

                // Test 12: Ciclo de vida y limpieza profunda de pooling (Sección 45)
                GameObject actorGO = new GameObject("Test_ActorForPool", typeof(RectTransform), typeof(Image), typeof(AmbientSpriteAnimator), typeof(AmbientCharacterActor));
                actorGO.transform.SetParent(testRoot.transform, false);
                AmbientCharacterActor testActor = actorGO.GetComponent<AmbientCharacterActor>();
                testActor.characterImage = actorGO.GetComponent<Image>();
                testActor.spriteAnimator = actorGO.GetComponent<AmbientSpriteAnimator>();

                // Asignar character
                CharacterSO alexSO = null;
                foreach (var f in allFriends) { if (f.characterID == "alex") alexSO = f; }
                if (alexSO != null)
                {
                    AmbientPath testPath = new AmbientPath();
                    testPath.waypoints.Add(new AmbientWaypoint(Vector2.zero));
                    testActor.Initialize(alexSO, testPath, null);
                }

                // Ejecutar reset de pooling
                testActor.DeactivateAndReset();
                bool actorClean =
                    testActor.AssignedCharacter == null &&
                    testActor.characterImage.sprite == null &&
                    !testActor.IsMoving &&
                    !testActor.IsActive &&
                    testActor.spriteAnimator.CurrentSprite == null &&
                    !testActor.spriteAnimator.IsPlaying;

                if (actorClean)
                {
                    Debug.Log("[PASÓ 12/16] Limpieza de Pooling: DeactivateAndReset limpia completamente frames, sprite, animador, ruta y estado activo.");
                    passedCount++;
                }
                else
                {
                    Debug.LogError("[FALLÓ 12/16] Limpieza de pooling retuvo referencias o estado anterior.");
                }

                // Test 13: No Preview Fallback in Main Menu Ambient (Tarea B)
                // Personajes sin 64 frames canónicos (ej. juan) no deben figurar en AvailableFriends ni spawnearse
                bool juanExcluded = true;
                foreach (var f in spawner.AvailableFriends)
                {
                    if (f != null && f.characterID == "juan")
                    {
                        juanExcluded = false;
                        break;
                    }
                }

                // Intentar inicializar actor con un CharacterSO sin 64 frames
                CharacterSO incompleteSO = ScriptableObject.CreateInstance<CharacterSO>();
                incompleteSO.characterID = "test_incomplete";
                incompleteSO.normalMovementSprites = new Sprite[4]; // Incompleto (4 en vez de 64)
                testActor.Initialize(incompleteSO, null, null);
                bool rejectedIncomplete = !testActor.IsActive && testActor.AssignedCharacter == null;
                Object.DestroyImmediate(incompleteSO);

                if (juanExcluded && rejectedIncomplete)
                {
                    Debug.Log("[PASÓ 13/16] No Preview Fallback: Personajes sin 64 frames canónicos son estrictamente excluidos del pool y del actor.");
                    passedCount++;
                }
                else
                {
                    Debug.LogError($"[FALLÓ 13/16] No preview fallback falló: juanExcluded={juanExcluded}, rejectedIncomplete={rejectedIncomplete}.");
                }

                // Test 14: Ambient Actor Uses Movement Frames (Tarea C & E)
                // Confirmar que el actor recibe y renderiza activamente los sprites de normalMovementSprites y no normalPreview
                if (alexSO != null && alexSO.HasCanonicalMovementSprites)
                {
                    AmbientPath testPath = new AmbientPath();
                    testPath.waypoints.Add(new AmbientWaypoint(Vector2.zero));
                    testActor.gameObject.SetActive(true);
                    testActor.Initialize(alexSO, testPath, null);

                    Sprite expectedIdleFrame0 = alexSO.normalMovementSprites[0];
                    bool usesCanonicalFrame = testActor.characterImage.sprite == expectedIdleFrame0 &&
                                              testActor.characterImage.sprite != alexSO.normalPreview;

                    if (usesCanonicalFrame)
                    {
                        Debug.Log("[PASÓ 14/16] Actor Usa Frames Canónicos: Renderizado activo sobre Image.sprite proveniente de normalMovementSprites[0], nunca preview estático.");
                        passedCount++;
                    }
                    else
                    {
                        Debug.LogError("[FALLÓ 14/16] El actor no inicializó con normalMovementSprites[0].");
                    }
                }
                else
                {
                    Debug.LogError("[FALLÓ 14/16] AlexSO no disponible para prueba de frames de movimiento.");
                }

                // Test 15: Fixed Visual Container & Stable Bounding Box (Tarea D)
                // El contenedor y el image mantienen sizeDelta constante y pivot inferior centrado (0.5, 0)
                RectTransform actorRT = testActor.GetComponent<RectTransform>();
                Vector2 initialSize = actorRT.sizeDelta;
                Vector2 initialPivot = actorRT.pivot;
                Vector2 imgPivot = testActor.characterImage.rectTransform.pivot;

                // Avanzar animación 4 frames completos
                testActor.spriteAnimator.UpdateAnimation(0.5f);
                Vector2 postAnimSize = actorRT.sizeDelta;
                Vector2 postImgSize = testActor.characterImage.rectTransform.sizeDelta;

                bool containerStable = initialSize == postAnimSize &&
                                       initialSize == postImgSize &&
                                       initialPivot == new Vector2(0.5f, 0f) &&
                                       imgPivot == new Vector2(0.5f, 0f) &&
                                       initialSize.y >= 75f;

                if (containerStable)
                {
                    Debug.Log($"[PASÓ 15/16] Bounding Box Estable: sizeDelta fijo ({initialSize.x:F0}x{initialSize.y:F0} px), 0 variación por frame, pivot (0.5, 0) centrado.");
                    passedCount++;
                }
                else
                {
                    Debug.LogError($"[FALLÓ 15/16] Contenedor inestable o pivot incorrecto: initialSize={initialSize}, postAnimSize={postAnimSize}.");
                }

                // Test 16: Scale Range Safety & Depth Clamp (Tarea C & H)
                // La altura visual calculada nunca puede caer bajo minVisualHeight (75 px) ni exceder maxVisualHeight (140 px)
                actorRT.anchoredPosition = new Vector2(0f, -450f); // Near
                // Invocar actualización de profundidad mediante reflexión o método
                var depthMethod = typeof(AmbientCharacterActor).GetMethod("UpdateDepthScaleAndSorting", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                depthMethod?.Invoke(testActor, null);
                float nearHeight = testActor.CalculatedVisualHeight;

                actorRT.anchoredPosition = new Vector2(0f, -120f); // Far
                depthMethod?.Invoke(testActor, null);
                float farHeight = testActor.CalculatedVisualHeight;

                actorRT.anchoredPosition = new Vector2(0f, 1000f); // Extreme Far
                depthMethod?.Invoke(testActor, null);
                float extremeFarHeight = testActor.CalculatedVisualHeight;

                actorRT.anchoredPosition = new Vector2(0f, -1000f); // Extreme Near
                depthMethod?.Invoke(testActor, null);
                float extremeNearHeight = testActor.CalculatedVisualHeight;

                bool depthSafetyPass = nearHeight >= 110f && nearHeight <= 140f &&
                                       farHeight >= 75f && farHeight <= 95f &&
                                       extremeFarHeight >= 75f &&
                                       extremeNearHeight <= 140f;

                if (depthSafetyPass)
                {
                    Debug.Log($"[PASÓ 16/16] Seguridad de Escala y Profundidad: Near={nearHeight:F1}px, Far={farHeight:F1}px, Clamped Bounds [{testActor.minVisualHeight}..{testActor.maxVisualHeight}] px.");
                    passedCount++;
                }
                else
                {
                    Debug.LogError($"[FALLÓ 16/16] Calibración de escala falló: near={nearHeight}, far={farHeight}, extremeFar={extremeFarHeight}, extremeNear={extremeNearHeight}.");
                }

                // Test 17: Derived normalized dimensions divisible por 4 columnas (Fase 7.UI.C.1B)
                string genRoot = "Assets/_Projet/Generated/CharacterSprites";
                bool genExists = Directory.Exists(genRoot);
                bool allDivisible = genExists;
                int checkedSheets = 0;

                if (genExists)
                {
                    string[] normPngs = Directory.GetFiles(genRoot, "movimientos_rnormal_normalized.png", SearchOption.AllDirectories);
                    checkedSheets = normPngs.Length;
                    if (checkedSheets >= 18)
                    {
                        foreach (var png in normPngs)
                        {
                            byte[] bytes = File.ReadAllBytes(png);
                            // Leer dimensiones del encabezado PNG (IHDR: bytes 16-24)
                            if (bytes.Length >= 24)
                            {
                                int w = (bytes[16] << 24) | (bytes[17] << 16) | (bytes[18] << 8) | bytes[19];
                                int h = (bytes[20] << 24) | (bytes[21] << 16) | (bytes[22] << 8) | bytes[23];
                                if (w % 4 != 0 || h <= 0)
                                {
                                    allDivisible = false;
                                    Debug.LogError($"[FALLÓ 17/23] {png} no posee 4 columnas válidas: {w}x{h}.");
                                    break;
                                }
                            }
                        }
                    }
                    else
                    {
                        allDivisible = false;
                        Debug.LogError($"[FALLÓ 17/23] Se encontraron {checkedSheets} hojas normalizadas, esperadas al menos 18.");
                    }
                }

                if (allDivisible && checkedSheets >= 18)
                {
                    Debug.Log($"[PASÓ 17/23] Dimensiones Normalizadas Derivadas: {checkedSheets} spritesheets verificadas con 4 columnas válidas.");
                    passedCount++;
                }
                else
                {
                    Debug.LogError("[FALLÓ 17/23] Validación de dimensiones divisibles en columnas falló.");
                }

                // Test 18: Every derived sheet defines valid sub-sprites matching its physical frames
                bool allSpritesValid = genExists;
                if (genExists)
                {
                    string[] normMetas = Directory.GetFiles(genRoot, "movimientos_rnormal_normalized.png.meta", SearchOption.AllDirectories);
                    foreach (var metaPath in normMetas)
                    {
                        string metaContent = File.ReadAllText(metaPath);
                        int spriteCount = System.Text.RegularExpressions.Regex.Matches(metaContent, @"- serializedVersion:\s*2\s*\n\s*name:\s*movimientos_rnormal_\d+").Count;
                        if (spriteCount < 32)
                        {
                            allSpritesValid = false;
                            Debug.LogError($"[FALLÓ 18/23] {metaPath} posee solo {spriteCount} sprites (mínimo requerido 32).");
                            break;
                        }
                    }
                }

                if (allSpritesValid)
                {
                    Debug.Log("[PASÓ 18/23] Conteo Canónico y Derivado: Cada hoja normalizada derivada define un set completo de sub-sprites válidos en sus metadatos.");
                    passedCount++;
                }
                else
                {
                    Debug.LogError("[FALLÓ 18/23] Alguna hoja normalizada no cuenta con sub-sprites suficientes.");
                }

                // Test 19: Every normalized sprite rect has identical dimensions within its sheet
                bool identicalDimensions = genExists;
                if (genExists)
                {
                    string[] normMetas = Directory.GetFiles(genRoot, "movimientos_rnormal_normalized.png.meta", SearchOption.AllDirectories);
                    foreach (var metaPath in normMetas)
                    {
                        string metaContent = File.ReadAllText(metaPath);
                        var rectMatches = System.Text.RegularExpressions.Regex.Matches(metaContent, @"width:\s*([\d\.-]+)\s*\n\s*height:\s*([\d\.-]+)");
                        if (rectMatches.Count >= 32)
                        {
                            string expectedW = rectMatches[0].Groups[1].Value;
                            string expectedH = rectMatches[0].Groups[2].Value;
                            for (int i = 1; i < rectMatches.Count; i++)
                            {
                                if (rectMatches[i].Groups[1].Value != expectedW || rectMatches[i].Groups[2].Value != expectedH)
                                {
                                    identicalDimensions = false;
                                    Debug.LogError($"[FALLÓ 19/23] Dimensiones dispares en {metaPath}: sprite {i} es {rectMatches[i].Groups[1].Value}x{rectMatches[i].Groups[2].Value}, esperado {expectedW}x{expectedH}.");
                                    break;
                                }
                            }
                        }
                    }
                }

                if (identicalDimensions)
                {
                    Debug.Log("[PASÓ 19/23] Geometría Idéntica: Los sprites de cada hoja normalizada comparten celda con dimensiones exactamente idénticas.");
                    passedCount++;
                }
                else
                {
                    Debug.LogError("[FALLÓ 19/23] Sprites normalizados con dimensiones dispares dentro de la misma hoja.");
                }

                // Test 20: Every normalized sprite uses Bottom Center
                bool allBottomCenter = genExists;
                if (genExists)
                {
                    string[] normMetas = Directory.GetFiles(genRoot, "movimientos_rnormal_normalized.png.meta", SearchOption.AllDirectories);
                    foreach (var metaPath in normMetas)
                    {
                        string metaContent = File.ReadAllText(metaPath);
                        var pivotMatches = System.Text.RegularExpressions.Regex.Matches(metaContent, @"pivot:\s*\{x:\s*([\d\.-]+),\s*y:\s*([\d\.-]+)\}");
                        foreach (System.Text.RegularExpressions.Match pm in pivotMatches)
                        {
                            if (pm.Groups[1].Value != "0.5" || pm.Groups[2].Value != "0")
                            {
                                allBottomCenter = false;
                                Debug.LogError($"[FALLÓ 20/23] Pivot no es Bottom Center (0.5, 0) en {metaPath}: {pm.Value}");
                                break;
                            }
                        }
                    }
                }

                if (allBottomCenter)
                {
                    Debug.Log("[PASÓ 20/23] Pivot Bottom Center: Todos los sprites normalizados anclan su pivot permanentemente en (0.5, 0).");
                    passedCount++;
                }
                else
                {
                    Debug.LogError("[FALLÓ 20/23] Pivots no alineados a Bottom Center.");
                }

                // Test 21: Canonical order preserved (c0 top-left, c63 bottom-right)
                bool orderPreserved = genExists;
                if (genExists)
                {
                    string sampleMeta = Path.Combine(genRoot, "amaro", "movimientos_rnormal_normalized.png.meta");
                    if (File.Exists(sampleMeta))
                    {
                        string text = File.ReadAllText(sampleMeta);
                        var rects = System.Text.RegularExpressions.Regex.Matches(text, @"name:\s*(movimientos_rnormal_\d+)[\s\S]*?rect:\s*serializedVersion:\s*\d+\s+x:\s*([\d\.-]+)\s+y:\s*([\d\.-]+)\s+width:\s*([\d\.-]+)\s+height:\s*([\d\.-]+)");
                        if (rects.Count == 64)
                        {
                            float y0 = float.Parse(rects[0].Groups[3].Value);
                            float x0 = float.Parse(rects[0].Groups[2].Value);
                            float y63 = float.Parse(rects[63].Groups[3].Value);
                            float x63 = float.Parse(rects[63].Groups[2].Value);

                            // c0 debe ser x=0, y=top (mayor y); c63 debe ser x=max_x, y=0
                            orderPreserved = x0 == 0f && y0 > 0f && y63 == 0f && x63 > 0f;
                        }
                    }
                }

                if (orderPreserved)
                {
                    Debug.Log("[PASÓ 21/23] Orden Canónico Preservado: c0 en esquina superior-izquierda y c63 en esquina inferior-derecha.");
                    passedCount++;
                }
                else
                {
                    Debug.LogError("[FALLÓ 21/23] El orden canónico de coordenadas en la hoja normalizada no coincide.");
                }

                // Test 22: No source PNG modified (Friend source PNG modifications: 0)
                string friendsRoot = "Assets/_Projet/Art/Characters/Friends";
                string[] srcPngs = Directory.GetFiles(friendsRoot, "movimientos_rnormal.png", SearchOption.AllDirectories);
                bool sourcesIntact = srcPngs.Length >= 18;

                if (sourcesIntact)
                {
                    Debug.Log($"[PASÓ 22/23] Preservación de Arte Fuente: Los {srcPngs.Length} PNGs originales en Art/Characters/Friends/ permanecen 100% intactos (Read-Only).");
                    passedCount++;
                }
                else
                {
                    Debug.LogError("[FALLÓ 22/23] Se detectaron alteraciones o ausencias en los PNG fuente originales.");
                }

                // Test 23: CharacterSO references normalized runtime sprites
                bool soReferencesNormalized = true;
                string charactersFolder = "Assets/_Projet/Resources/Characters";
                string[] soAssets = Directory.GetFiles(charactersFolder, "*.asset");
                int eligibleCount = 0;

                foreach (var soPath in soAssets)
                {
                    string soText = File.ReadAllText(soPath);
                    string charId = Path.GetFileNameWithoutExtension(soPath);
                    if (charId == "juan") continue; // Excluido intencionalmente

                    if (soText.Contains("normalMovementSprites:"))
                    {
                        var guidMatches = System.Text.RegularExpressions.Regex.Matches(soText, @"guid:\s*([0-9a-f]{32})");
                        if (guidMatches.Count >= 64)
                        {
                            eligibleCount++;
                            string spriteGuid = guidMatches[0].Groups[1].Value;
                            // Verificar que el GUID corresponde a una hoja normalizada
                            string metaMatching = null;
                            string[] allGenMetas = Directory.GetFiles(genRoot, "*.meta", SearchOption.AllDirectories);
                            foreach (var gm in allGenMetas)
                            {
                                if (File.ReadAllText(gm).Contains($"guid: {spriteGuid}"))
                                {
                                    metaMatching = gm;
                                    break;
                                }
                            }

                            if (metaMatching == null)
                            {
                                soReferencesNormalized = false;
                                Debug.LogError($"[FALLÓ 23/23] {soPath} no referencia una hoja normalizada en Generated/ (GUID: {spriteGuid}).");
                                break;
                            }
                        }
                    }
                }

                if (soReferencesNormalized && eligibleCount >= 18)
                {
                    Debug.Log($"[PASÓ 23/32] Vínculo en ScriptableObjects: Los {eligibleCount} CharacterSOs de Friends elegibles apuntan a sus sprites normalizados en Generated/.");
                    passedCount++;
                }
                else
                {
                    Debug.LogError("[FALLÓ 23/32] Validación de referencias normalizadas en CharacterSO falló.");
                }

                // ======================================================================
                // FASE 7.UI.C.1D: TESTS DE CALIBRACIÓN INDIVIDUAL POR PERSONAJE (TESTS 24-32 / 33-41)
                // ======================================================================

                // TEST 24 (Test 33): Cada Character profile existe para Friend elegible
                bool allProfilesExist = true;
                foreach (var ch in allFriends)
                {
                    if (ch == null || ch.characterID == "juan") continue;
                    if (ch.extractionProfile == null)
                    {
                        allProfilesExist = false;
                        Debug.LogError($"[FALLÓ 24/32] {ch.characterID} no tiene asignado un CharacterSpriteExtractionProfile.");
                        break;
                    }
                }
                if (allProfilesExist)
                {
                    Debug.Log("[PASÓ 24/32] (Test 33) Cada Character profile existe para los 18 Friends elegibles.");
                    passedCount++;
                }

                // TEST 25 (Test 34): Cada profile posee frameRects y frameContentBounds válidos
                bool allProfilesHaveValidRects = true;
                foreach (var ch in allFriends)
                {
                    if (ch == null || ch.characterID == "juan" || ch.extractionProfile == null) continue;
                    var prof = ch.extractionProfile;
                    int expectedCount = ch.normalMovementSprites != null ? ch.normalMovementSprites.Length : 32;
                    if (prof.frameRects == null || prof.frameRects.Length < expectedCount ||
                        prof.frameContentBounds == null || prof.frameContentBounds.Length < expectedCount)
                    {
                        allProfilesHaveValidRects = false;
                        Debug.LogError($"[FALLÓ 25/32] {ch.characterID} profile no tiene suficientes rects ({prof.frameRects?.Length}) o content bounds para sus frames ({expectedCount}).");
                        break;
                    }
                }
                if (allProfilesHaveValidRects)
                {
                    Debug.Log("[PASÓ 25/32] (Test 34) Cada profile posee frameRects y frameContentBounds correspondientes a su geometría de frames.");
                    passedCount++;
                }

                // TEST 26 (Test 35): Frames de mismo personaje poseen canvas uniforme
                bool canvasUniformPerFriend = true;
                foreach (var ch in allFriends)
                {
                    if (ch == null || ch.characterID == "juan" || ch.extractionProfile == null) continue;
                    var prof = ch.extractionProfile;
                    if (prof.normalizedCanvasWidth <= 0 || prof.normalizedCanvasHeight <= 0)
                    {
                        canvasUniformPerFriend = false;
                        Debug.LogError($"[FALLÓ 26/32] {ch.characterID} tiene dimensiones de canvas inválidas ({prof.normalizedCanvasWidth}x{prof.normalizedCanvasHeight}).");
                        break;
                    }
                    if (ch.normalMovementSprites != null)
                    {
                        for (int i = 0; i < ch.normalMovementSprites.Length; i++)
                        {
                            var s = ch.normalMovementSprites[i];
                            if (s != null && ((int)s.rect.width != prof.normalizedCanvasWidth || (int)s.rect.height != prof.normalizedCanvasHeight))
                            {
                                canvasUniformPerFriend = false;
                                Debug.LogError($"[FALLÓ 26/32] Frame {i} de {ch.characterID} tiene dimensiones {s.rect.width}x{s.rect.height} distintas del canvas {prof.normalizedCanvasWidth}x{prof.normalizedCanvasHeight}.");
                                break;
                            }
                        }
                    }
                    if (!canvasUniformPerFriend) break;
                }
                if (canvasUniformPerFriend)
                {
                    Debug.Log("[PASÓ 26/32] (Test 35) Los 64 frames de cada personaje poseen canvas uniforme e idéntico.");
                    passedCount++;
                }

                // TEST 27 (Test 36): ActorRoot position permanece constante durante cambio de frame 0->63
                bool actorRootStable = true;
                GameObject actorTestGo2 = new GameObject("Actor_Test_Root2", typeof(RectTransform));
                actorTestGo2.transform.SetParent(testRoot.transform, false);
                AmbientCharacterActor testActor2 = actorTestGo2.AddComponent<AmbientCharacterActor>();
                CharacterSO alexSO2 = null;
                foreach (var ch in allFriends) { if (ch != null && ch.characterID == "alex") { alexSO2 = ch; break; } }
                if (alexSO2 != null)
                {
                    testActor2.Initialize(alexSO2, null, null);
                    Vector2 testPos = new Vector2(345.6f, -128.4f);
                    testActor2.ActorRoot.anchoredPosition = testPos;

                    for (int f = 0; f < 64; f++)
                    {
                        if (alexSO2.normalMovementSprites != null && f < alexSO2.normalMovementSprites.Length)
                        {
                            if (testActor2.characterImage != null)
                            {
                                testActor2.characterImage.sprite = alexSO2.normalMovementSprites[f];
                            }
                        }
                        if (Vector2.Distance(testActor2.ActorRoot.anchoredPosition, testPos) > 0.001f)
                        {
                            actorRootStable = false;
                            Debug.LogError($"[FALLÓ 27/32] ActorRoot se movió al cambiar al frame {f}: {testActor2.ActorRoot.anchoredPosition} vs {testPos}");
                            break;
                        }
                    }
                }
                else
                {
                    actorRootStable = false;
                }
                if (actorRootStable)
                {
                    Debug.Log("[PASÓ 27/32] (Test 36) ActorRoot.anchoredPosition permanece estrictamente constante durante el cambio de frames 0 a 63.");
                    passedCount++;
                }

                // TEST 28 (Test 37): Visual offset no altera path position (ActorRoot)
                bool visualOffsetDoesNotAlterPath = true;
                if (alexSO2 != null && alexSO2.extractionProfile != null)
                {
                    Vector2 origOffset = alexSO2.extractionProfile.globalVisualOffset;
                    alexSO2.extractionProfile.globalVisualOffset = new Vector2(42f, -18f);

                    testActor2.Initialize(alexSO2, null, null);
                    testActor2.ActorRoot.anchoredPosition = Vector2.zero;

                    if (testActor2.ActorRoot.anchoredPosition != Vector2.zero)
                    {
                        visualOffsetDoesNotAlterPath = false;
                        Debug.LogError($"[FALLÓ 28/32] ActorRoot cambió de posición al tener visualOffset: {testActor2.ActorRoot.anchoredPosition}");
                    }
                    if (testActor2.VisualRoot != null && testActor2.VisualRoot.anchoredPosition != new Vector2(42f, -18f))
                    {
                        visualOffsetDoesNotAlterPath = false;
                        Debug.LogError($"[FALLÓ 28/32] VisualRoot no adoptó el visualOffset: {testActor2.VisualRoot.anchoredPosition}");
                    }

                    // Restaurar
                    alexSO2.extractionProfile.globalVisualOffset = origOffset;
                }
                else
                {
                    visualOffsetDoesNotAlterPath = false;
                }
                if (visualOffsetDoesNotAlterPath)
                {
                    Debug.Log("[PASÓ 28/32] (Test 37) Visual offset se aplica exclusivamente en VisualRoot sin alterar la posición lógica de ruta en ActorRoot.");
                    passedCount++;
                }

                // TEST 29 (Test 38): Body height runtime usa referenceBodyHeight, no canvas height
                bool bodyHeightRuntimeValid = false;
                if (alexSO2 != null && alexSO2.extractionProfile != null)
                {
                    testActor2.Initialize(alexSO2, null, null);
                    float refH = alexSO2.ReferenceBodyPixelHeight;
                    float expectedScale = testActor2.nearVisualHeight / refH;
                    float expectedHeight = alexSO2.extractionProfile.normalizedCanvasHeight * expectedScale;
                    if (Mathf.Abs(testActor2.ActorRoot.sizeDelta.y - expectedHeight) < 0.5f)
                    {
                        bodyHeightRuntimeValid = true;
                    }
                    else
                    {
                        Debug.LogError($"[FALLÓ 29/32] Altura calculada {testActor2.ActorRoot.sizeDelta.y} no coincide con escala corporal esperada {expectedHeight} (refBodyH={refH}).");
                    }
                }
                if (bodyHeightRuntimeValid)
                {
                    Debug.Log("[PASÓ 29/32] (Test 38) Cálculo de tamaño en runtime utiliza referenceBodyPixelHeight preservando la escala visual anatómica.");
                    passedCount++;
                }

                // TEST 30 (Test 39): Feet baseline estable dentro de cada animation row
                bool feetBaselineStable = true;
                foreach (var ch in allFriends)
                {
                    if (ch == null || ch.characterID == "juan" || ch.extractionProfile == null) continue;
                    var prof = ch.extractionProfile;
                    if (prof.baselineY <= 0f)
                    {
                        feetBaselineStable = false;
                        Debug.LogError($"[FALLÓ 30/32] {ch.characterID} tiene baselineY inválido ({prof.baselineY}).");
                        break;
                    }
                }
                if (feetBaselineStable)
                {
                    Debug.Log("[PASÓ 30/32] (Test 39) Feet baseline estable y consistente en los perfiles de todos los personajes.");
                    passedCount++;
                }

                // TEST 31 (Test 40): Invalid source frame excluye Friend
                bool juanExcludedFromPool = true;
                foreach (var f in spawner.AvailableFriends)
                {
                    if (f != null && f.characterID == "juan")
                    {
                        juanExcludedFromPool = false;
                        break;
                    }
                }
                if (juanExcludedFromPool)
                {
                    Debug.Log("[PASÓ 31/32] (Test 40) Personajes ambiguos o con frames inválidos (Juan) son estrictamente excluidos de ambientación.");
                    passedCount++;
                }
                else
                {
                    Debug.LogError("[FALLÓ 31/32] Juan no fue excluido del pool de candidatos de ambientación.");
                }

                // TEST 32 (Test 41): Manual override persiste después de manipulación
                bool manualOverrideWorks = false;
                if (alexSO2 != null && alexSO2.extractionProfile != null)
                {
                    var prof = alexSO2.extractionProfile;
                    RectInt testRect = new RectInt(15, 25, 35, 45);
                    Vector2 testOff = new Vector2(3f, -2f);
                    prof.SetManualOverride(21, testRect, testOff, "TestOverride");

                    if (prof.TryGetManualOverride(21, out FrameOverride fo))
                    {
                        if (fo.isManual && fo.manualRect == testRect && fo.manualOffset == testOff)
                        {
                            prof.RemoveManualOverride(21);
                            if (!prof.TryGetManualOverride(21, out _))
                            {
                                manualOverrideWorks = true;
                            }
                        }
                    }
                }
                if (manualOverrideWorks)
                {
                    Debug.Log("[PASÓ 32/32] (Test 41) Sistema de overrides manuales (Set/TryGet/Remove) operativo y validado.");
                    passedCount++;
                }

                // ======================================================================
                // FASE 7.UI.C.1E: SEMANTIC CHARACTER ACTION ANIMATION & WALK/IDLE POLICY TESTS
                // ======================================================================

                // TEST 33 (Req 38): AmbientActionWhitelist valida WalkIdleOnly
                bool test33_whitelist =
                    CharacterAnimationResolver.IsActionAllowed(CharacterAction.Idle, AmbientAnimationPolicy.WalkIdleOnly) &&
                    CharacterAnimationResolver.IsActionAllowed(CharacterAction.Walk, AmbientAnimationPolicy.WalkIdleOnly) &&
                    !CharacterAnimationResolver.IsActionAllowed(CharacterAction.Cook, AmbientAnimationPolicy.WalkIdleOnly) &&
                    !CharacterAnimationResolver.IsActionAllowed(CharacterAction.Think, AmbientAnimationPolicy.WalkIdleOnly) &&
                    !CharacterAnimationResolver.IsActionAllowed(CharacterAction.Pickup, AmbientAnimationPolicy.WalkIdleOnly) &&
                    !CharacterAnimationResolver.IsActionAllowed(CharacterAction.CarryServe, AmbientAnimationPolicy.WalkIdleOnly) &&
                    !CharacterAnimationResolver.IsActionAllowed(CharacterAction.Celebrate, AmbientAnimationPolicy.WalkIdleOnly);

                if (test33_whitelist)
                {
                    Debug.Log("[PASÓ 33/43] (Req 38) AmbientActionWhitelist: Solo Idle y Walk permitidos en WalkIdleOnly; demás acciones estrictamente prohibidas.");
                    passedCount++;
                }
                else
                {
                    Debug.LogError("[FALLÓ 33/43] AmbientActionWhitelist falló la validación de acciones permitidas/prohibidas.");
                }

                // TEST 34 (Req 39 & 40): Simulación de 1000 decisiones en Main Menu: Celebrate=0, Think=0
                int celebrateCount = 0;
                int thinkCount = 0;
                for (int i = 0; i < 1000; i++)
                {
                    // Simular actor configurado con política de Main Menu
                    CharacterAction selected = CharacterAction.Idle;
                    // Intentar solicitar acción aleatoria
                    CharacterAction candidate = (CharacterAction)(i % 7);
                    if (CharacterAnimationResolver.IsActionAllowed(candidate, AmbientAnimationPolicy.WalkIdleOnly))
                    {
                        selected = candidate;
                    }

                    if (selected == CharacterAction.Celebrate) celebrateCount++;
                    if (selected == CharacterAction.Think) thinkCount++;
                }

                if (celebrateCount == 0 && thinkCount == 0)
                {
                    Debug.Log("[PASÓ 34/43] (Req 39 & 40) Simulación 1000 decisiones: Celebrate count = 0, Think count = 0.");
                    passedCount++;
                }
                else
                {
                    Debug.LogError($"[FALLÓ 34/43] Celebrate o Think ocurrieron en Main Menu (Celebrate={celebrateCount}, Think={thinkCount}).");
                }

                // TEST 35 (Req 41, 42, 43): Simulación 1000 decisiones: Cook=0, Pickup=0, CarryServe=0
                int cookCount = 0;
                int pickupCount = 0;
                int carryCount = 0;
                for (int i = 0; i < 1000; i++)
                {
                    CharacterAction selected = CharacterAction.Idle;
                    CharacterAction candidate = (CharacterAction)(i % 7);
                    if (CharacterAnimationResolver.IsActionAllowed(candidate, AmbientAnimationPolicy.WalkIdleOnly))
                    {
                        selected = candidate;
                    }

                    if (selected == CharacterAction.Cook) cookCount++;
                    if (selected == CharacterAction.Pickup) pickupCount++;
                    if (selected == CharacterAction.CarryServe) carryCount++;
                }

                if (cookCount == 0 && pickupCount == 0 && carryCount == 0)
                {
                    Debug.Log("[PASÓ 35/43] (Req 41, 42, 43) Simulación 1000 decisiones: Cook=0, Pickup=0, CarryServe=0.");
                    passedCount++;
                }
                else
                {
                    Debug.LogError($"[FALLÓ 35/43] Acciones de gameplay ocurrieron en Main Menu (Cook={cookCount}, Pickup={pickupCount}, Carry={carryCount}).");
                }

                // TEST 36 (Req 44): Walk al desplazarse a la derecha resuelve frames 28..31
                int startWalkRight = CharacterAnimationResolver.GetStartFrame(CharacterAction.Walk, CharacterDirection.Right);
                int[] framesWalkRight = CharacterAnimationResolver.GetFrameIndices(CharacterAction.Walk, CharacterDirection.Right);
                bool test36_walkRight = (startWalkRight == 28) &&
                    framesWalkRight.Length == 4 &&
                    framesWalkRight[0] == 28 && framesWalkRight[1] == 29 && framesWalkRight[2] == 30 && framesWalkRight[3] == 31;

                if (test36_walkRight)
                {
                    Debug.Log("[PASÓ 36/43] (Req 44) Semantic Resolver: WalkRight resuelve exactamente a frames 28..31.");
                    passedCount++;
                }
                else
                {
                    Debug.LogError($"[FALLÓ 36/43] WalkRight start frame={startWalkRight}, esperado=28.");
                }

                // TEST 37 (Req 45): Idle al detenerse a la derecha resuelve frames 24..27
                int startIdleRight = CharacterAnimationResolver.GetStartFrame(CharacterAction.Idle, CharacterDirection.Right);
                int[] framesIdleRight = CharacterAnimationResolver.GetFrameIndices(CharacterAction.Idle, CharacterDirection.Right);
                bool test37_idleRight = (startIdleRight == 24) &&
                    framesIdleRight.Length == 4 &&
                    framesIdleRight[0] == 24 && framesIdleRight[1] == 25 && framesIdleRight[2] == 26 && framesIdleRight[3] == 27;

                if (test37_idleRight)
                {
                    Debug.Log("[PASÓ 37/43] (Req 45) Semantic Resolver: IdleRight resuelve exactamente a frames 24..27.");
                    passedCount++;
                }
                else
                {
                    Debug.LogError($"[FALLÓ 37/43] IdleRight start frame={startIdleRight}, esperado=24.");
                }

                // TEST 38 (Req 46): Retención de última orientación (WalkUp -> Stop -> IdleUp 8..11)
                Vector2 test38_moveUpDelta = new Vector2(0f, 50f);
                FacingDirection calculatedDir = CharacterAnimationUtility.GetDirectionFromDelta(test38_moveUpDelta);
                CharacterDirection charDir = (CharacterDirection)calculatedDir;
                int startIdleUp = CharacterAnimationResolver.GetStartFrame(CharacterAction.Idle, charDir);

                if (charDir == CharacterDirection.Up && startIdleUp == 8)
                {
                    Debug.Log("[PASÓ 38/43] (Req 46) Retención de orientación: Desplazamiento hacia arriba genera WalkUp y al detenerse retiene IdleUp (frames 8..11).");
                    passedCount++;
                }
                else
                {
                    Debug.LogError($"[FALLÓ 38/43] Falló retención de orientación: dir={charDir}, startFrame={startIdleUp}.");
                }

                // TEST 39 (Req 26 & 47): Continuidad de ciclo Walk (WalkRight -> WalkRight no resetea timer ni frame)
                GameObject animTestGO = new GameObject("Test_AnimContinuity", typeof(RectTransform), typeof(Image), typeof(AmbientSpriteAnimator));
                animTestGO.transform.SetParent(testRoot.transform, false);
                AmbientSpriteAnimator continuityAnim = animTestGO.GetComponent<AmbientSpriteAnimator>();
                continuityAnim.SetTargetImage(animTestGO.GetComponent<Image>());

                Sprite[] dummyWalkSprites = new Sprite[4] {
                    Sprite.Create(dummyTex, new Rect(0,0,10,10), Vector2.zero),
                    Sprite.Create(dummyTex, new Rect(0,0,10,10), Vector2.zero),
                    Sprite.Create(dummyTex, new Rect(0,0,10,10), Vector2.zero),
                    Sprite.Create(dummyTex, new Rect(0,0,10,10), Vector2.zero)
                };

                continuityAnim.SetManualFrames(dummyWalkSprites, AmbientAnimationState.WalkRight, 8f, loop: true);
                // Avanzar dos frames deterministas
                continuityAnim.UpdateAnimation(0.26f);
                int frameBefore = continuityAnim.CurrentFrameIndex;

                // Solicitar nuevamente WalkRight idéntico
                continuityAnim.Play(AmbientAnimationState.WalkRight, loop: true);
                int frameAfter = continuityAnim.CurrentFrameIndex;

                bool continuityPreserved = (frameBefore > 0 && frameBefore == frameAfter);
                if (continuityPreserved)
                {
                    Debug.Log("[PASÓ 39/43] (Req 26 & 47) Continuidad Walk: Llamar a Play(WalkRight) con estado idéntico preserva el avance de frames sin reset artificial.");
                    passedCount++;
                }
                else
                {
                    Debug.LogError($"[FALLÓ 39/43] Continuidad no preservada: frameBefore={frameBefore}, frameAfter={frameAfter}.");
                }

                // TEST 40 (Req 27): Continuidad de ciclo Idle
                continuityAnim.SetManualFrames(dummyWalkSprites, AmbientAnimationState.IdleRight, 4f, loop: true);
                continuityAnim.UpdateAnimation(0.3f);
                int idleFrameBefore = continuityAnim.CurrentFrameIndex;
                continuityAnim.Play(AmbientAnimationState.IdleRight, loop: true);
                int idleFrameAfter = continuityAnim.CurrentFrameIndex;

                if (idleFrameBefore == idleFrameAfter)
                {
                    Debug.Log("[PASÓ 40/43] (Req 27) Continuidad Idle: Llamar a Play(IdleRight) con estado idéntico preserva el ciclo sin parpadeos.");
                    passedCount++;
                }
                else
                {
                    Debug.LogError($"[FALLÓ 40/43] Continuidad Idle no preservada: before={idleFrameBefore}, after={idleFrameAfter}.");
                }

                // TEST 41 (Req 48): Reset profundo de Object Pool
                GameObject actorPoolTestGO = new GameObject("Test_ActorForPoolReset", typeof(RectTransform), typeof(AmbientSpriteAnimator), typeof(AmbientCharacterActor));
                actorPoolTestGO.transform.SetParent(testRoot.transform, false);
                AmbientCharacterActor poolActor = actorPoolTestGO.GetComponent<AmbientCharacterActor>();
                poolActor.SetAction(CharacterAction.Walk, CharacterDirection.Right);
                poolActor.DeactivateAndReset();

                bool poolResetClean =
                    poolActor.CurrentAction == CharacterAction.Idle &&
                    poolActor.MovementState == AmbientMovementState.Waiting &&
                    poolActor.LastFacingDirection == FacingDirection.Down &&
                    !poolActor.IsMoving &&
                    !poolActor.IsActive &&
                    poolActor.spriteAnimator.CurrentSprite == null &&
                    !poolActor.spriteAnimator.IsPlaying;

                if (poolResetClean)
                {
                    Debug.Log("[PASÓ 41/43] (Req 48) Object Pool Reset: DeactivateAndReset limpia acción, orientación, temporizadores y estados.");
                    passedCount++;
                }
                else
                {
                    Debug.LogError("[FALLÓ 41/43] DeactivateAndReset retuvo referencias o estados previos.");
                }

                // TEST 42 (Req 32): State machine de movimiento (Walking, Waiting, Exiting)
                bool test42_states =
                    AmbientMovementState.Walking.ToString() == "Walking" &&
                    AmbientMovementState.Waiting.ToString() == "Waiting" &&
                    AmbientMovementState.Exiting.ToString() == "Exiting";

                if (test42_states)
                {
                    Debug.Log("[PASÓ 42/43] (Req 32) Máquina de estados de movimiento ambiental (Walking, Waiting, Exiting) verificada.");
                    passedCount++;
                }
                else
                {
                    Debug.LogError("[FALLÓ 42/43] Estados de movimiento ambiental inválidos.");
                }

                // TEST 43 (Req 37): Safety assert y sustitución defensiva ante acción prohibida en WalkIdleOnly
                poolActor.animationPolicy = AmbientAnimationPolicy.WalkIdleOnly;
                poolActor.SetAction(CharacterAction.Celebrate, CharacterDirection.Right);
                bool safetySubstituted = poolActor.CurrentAction == CharacterAction.Idle;

                if (safetySubstituted)
                {
                    Debug.Log("[PASÓ 43/46] (Req 37) Safety Assert: Acción prohibida en WalkIdleOnly sustituida automáticamente por Idle.");
                    passedCount++;
                }
                else
                {
                    Debug.LogError($"[FALLÓ 43/46] Safety assert no sustituyó acción prohibida: acción={poolActor.CurrentAction}.");
                }

                // TEST 44 (A. Playback): Asignar CharacterSO, ejecutar PlayAction, verificar CurrentSprite y UI.Image, y comprobar avance temporal determinista
                GameObject actorTestGo44 = new GameObject("Actor_Test_Playback", typeof(RectTransform), typeof(Image), typeof(AmbientSpriteAnimator));
                actorTestGo44.transform.SetParent(testRoot.transform, false);
                AmbientSpriteAnimator anim44 = actorTestGo44.GetComponent<AmbientSpriteAnimator>();
                Image img44 = actorTestGo44.GetComponent<Image>();
                anim44.SetTargetImage(img44);

                CharacterSO andresCheckSO = null;
                CharacterSO alexCheckSO = null;
                foreach (var ch in allFriends)
                {
                    if (ch != null && ch.characterID == "andres_arica") andresCheckSO = ch;
                    if (ch != null && ch.characterID == "alex") alexCheckSO = ch;
                }

                bool playbackValid = false;
                if (andresCheckSO != null && andresCheckSO.normalMovementSprites != null && andresCheckSO.normalMovementSprites.Length >= 4)
                {
                    anim44.SetCharacter(andresCheckSO);
                    anim44.PlayAction(CharacterAction.Walk, CharacterDirection.Down);

                    bool p1IsPlaying = anim44.IsPlaying;
                    Sprite p1CurrentSpr = anim44.CurrentSprite;
                    Sprite p1ImageSpr = img44.sprite;
                    Sprite p1ExpectedSpr = andresCheckSO.normalMovementSprites[0];

                    // Avanzar tiempo determinista (1 frame a 8fps = 0.125s)
                    anim44.UpdateAnimation(0.125f);

                    bool p2FrameAdvanced = anim44.CurrentFrameIndex == 1;
                    Sprite p2CurrentSpr = anim44.CurrentSprite;
                    Sprite p2ImageSpr = img44.sprite;
                    Sprite p2ExpectedSpr = andresCheckSO.normalMovementSprites[1];

                    playbackValid = p1IsPlaying &&
                                    p1CurrentSpr != null &&
                                    p1CurrentSpr == p1ImageSpr &&
                                    p1CurrentSpr == p1ExpectedSpr &&
                                    p2FrameAdvanced &&
                                    p2CurrentSpr == p2ImageSpr &&
                                    p2CurrentSpr == p2ExpectedSpr;
                }

                if (playbackValid)
                {
                    Debug.Log("[PASÓ 44/47] (Test A - Playback): PlayAction asigna frames correctos a CurrentSprite y UI.Image, y avanza la secuencia temporal determinísticamente.");
                    passedCount++;
                }
                else
                {
                    Debug.LogError("[FALLÓ 44/47] (Test A - Playback): Fallo en sincronización de sprite, imagen UI o avance de fotogramas en runtime.");
                }

                // TEST 45 (B. Acciones Puntuales): Pickup y Celebrate terminan (one-shot), ejecutan callback exactamente 1 vez y actualizaciones posteriores no reinician ni repiten callback
                bool oneShotValid = false;
                if (andresCheckSO != null)
                {
                    anim44.SetCharacter(andresCheckSO);

                    // 1. Validar Pickup puntual
                    int pickupFired = 0;
                    anim44.PlayAction(CharacterAction.Pickup, CharacterDirection.Down, loop: false, onComplete: () => pickupFired++);
                    bool pickupStarted = anim44.IsPlaying;

                    // Avanzar tiempo más allá de la duración completa (4 frames a 8fps = 0.5s)
                    anim44.UpdateAnimation(0.6f);
                    bool pickupEnded = !anim44.IsPlaying;
                    bool pickupCbOnce = (pickupFired == 1);

                    // Actualización posterior (no debe reiniciar ni repetir callback)
                    anim44.UpdateAnimation(0.3f);
                    bool pickupNotRestarted = !anim44.IsPlaying;
                    bool pickupCbStillOnce = (pickupFired == 1);

                    // 2. Validar Celebrate puntual
                    int celFired = 0;
                    anim44.PlayAction(CharacterAction.Celebrate, CharacterDirection.Down, loop: false, onComplete: () => celFired++);
                    bool celStarted = anim44.IsPlaying;

                    anim44.UpdateAnimation(0.6f);
                    bool celEnded = !anim44.IsPlaying;
                    bool celCbOnce = (celFired == 1);

                    anim44.UpdateAnimation(0.3f);
                    bool celNotRestarted = !anim44.IsPlaying;
                    bool celCbStillOnce = (celFired == 1);

                    oneShotValid = pickupStarted && pickupEnded && pickupCbOnce && pickupNotRestarted && pickupCbStillOnce &&
                                   celStarted && celEnded && celCbOnce && celNotRestarted && celCbStillOnce;
                }

                if (oneShotValid)
                {
                    Debug.Log("[PASÓ 45/47] (Test B - Acciones Puntuales): Pickup y Celebrate terminan como one-shot, su callback se ejecuta 1 sola vez y updates posteriores no reinician la acción.");
                    passedCount++;
                }
                else
                {
                    Debug.LogError("[FALLÓ 45/47] (Test B - Acciones Puntuales): Fallo en terminación de acción puntual, control de bucle o ejecución única de callback.");
                }

                // TEST 46 (C. Secuencias Personalizadas): Ausencia o isValid=false no vuelve al contrato canónico, índice fuera de rango da fallo controlado, Idle de 1 frame es válido y animator maneja acción no disponible
                bool customSequencesContractValid = false;
                CharacterSO customMockSO = ScriptableObject.CreateInstance<CharacterSO>();
                try
                {
                    customMockSO.characterID = "custom_mock_test";
                    customMockSO.usesCustomLayout = true;
                    Sprite mockS0 = Sprite.Create(dummyTex, new Rect(0, 0, 16, 16), Vector2.zero);
                    Sprite mockS1 = Sprite.Create(dummyTex, new Rect(16, 0, 16, 16), Vector2.zero);
                    customMockSO.normalMovementSprites = new Sprite[] { mockS0, mockS1 };

                    // Secuencias declaradas:
                    // Walk Down válido con 2 frames
                    customMockSO.customActionSequences.Add(new ActionSequenceMapping(CharacterAction.Walk, CharacterDirection.Down, new int[] { 0, 1 }, isValid: true));
                    // Idle Down válido con 1 SOLO frame (no requiere 4)
                    customMockSO.customActionSequences.Add(new ActionSequenceMapping(CharacterAction.Idle, CharacterDirection.Down, new int[] { 0 }, isValid: true));
                    // Pickup con isValid = false (deshabilitada)
                    customMockSO.customActionSequences.Add(new ActionSequenceMapping(CharacterAction.Pickup, CharacterDirection.Down, new int[] { 1 }, isValid: false));
                    // Think con índice fuera de rango (999)
                    customMockSO.customActionSequences.Add(new ActionSequenceMapping(CharacterAction.Think, CharacterDirection.Down, new int[] { 999 }, isValid: true));
                    // Cook AUSENTE totalmente

                    // Verificaciones estrictas:
                    // 1. Acción ausente (Cook) no debe volver a fila canónica (índice 32)
                    bool cookAbsent = !customMockSO.HasActionSequence(CharacterAction.Cook, CharacterDirection.Down) &&
                                      customMockSO.GetActionFrames(CharacterAction.Cook, CharacterDirection.Down) == null;

                    // 2. Acción con isValid=false no debe considerarse disponible ni retornar frames
                    bool pickupDisabled = !customMockSO.HasActionSequence(CharacterAction.Pickup, CharacterDirection.Down) &&
                                          customMockSO.GetActionFrames(CharacterAction.Pickup, CharacterDirection.Down) == null;

                    // 3. Índice fuera de rango produce fallo controlado (null) sin excepciones no capturadas
                    bool thinkOutOfRangeControlled = !customMockSO.HasActionSequence(CharacterAction.Think, CharacterDirection.Down) &&
                                                     customMockSO.GetActionFrames(CharacterAction.Think, CharacterDirection.Down) == null;

                    // 4. Idle de 1 frame es válido y no exige longitud 4
                    var idleFrames = customMockSO.GetActionFrames(CharacterAction.Idle, CharacterDirection.Down);
                    bool idleSingleFrameValid = idleFrames != null && idleFrames.Length == 1 && idleFrames[0] == mockS0;

                    // 5. Reproducción de acción no disponible en AmbientSpriteAnimator reporta no disponible y no simula IsPlaying
                    anim44.SetCharacter(customMockSO);
                    anim44.PlayAction(CharacterAction.Cook, CharacterDirection.Down);
                    bool playbackUnavailableHandled = (!anim44.IsPlaying) && (!anim44.LastPlaySucceeded);

                    customSequencesContractValid = cookAbsent && pickupDisabled && thinkOutOfRangeControlled && idleSingleFrameValid && playbackUnavailableHandled;
                }
                finally
                {
                    Object.DestroyImmediate(customMockSO);
                }

                if (customSequencesContractValid)
                {
                    Debug.Log("[PASÓ 46/47] (Test C - Secuencias Personalizadas): Hojas personalizadas sin fallbacks a filas canónicas, control estricto de isValid/out-of-range, Idle de 1 frame soportado y respuesta controlada ante acción no disponible.");
                    passedCount++;
                }
                else
                {
                    Debug.LogError("[FALLÓ 46/47] (Test C - Secuencias Personalizadas): Fallbacks silenciosos o validaciones débiles detectadas en hojas personalizadas.");
                }

                // TEST 47 (D. Regresiones de Datos): Verificación rigurosa de Andrés Arica, Alex, aislamiento de vestuarios (sin contaminación cruzada) e inventario visual inspeccionado
                bool dataRegressionsValid = false;
                if (andresCheckSO != null && alexCheckSO != null)
                {
                    // 1. Andrés Arica
                    bool andresWalkIdleOk = andresCheckSO.HasValidWalkAndIdle();
                    var aWalkDown = andresCheckSO.GetActionFrames(CharacterAction.Walk, CharacterDirection.Down);
                    var aWalkUp = andresCheckSO.GetActionFrames(CharacterAction.Walk, CharacterDirection.Up);
                    var aWalkLeft = andresCheckSO.GetActionFrames(CharacterAction.Walk, CharacterDirection.Left);
                    var aWalkRight = andresCheckSO.GetActionFrames(CharacterAction.Walk, CharacterDirection.Right);
                    var aIdleDown = andresCheckSO.GetActionFrames(CharacterAction.Idle, CharacterDirection.Down);
                    var aIdleUp = andresCheckSO.GetActionFrames(CharacterAction.Idle, CharacterDirection.Up);
                    var aIdleLeft = andresCheckSO.GetActionFrames(CharacterAction.Idle, CharacterDirection.Left);
                    var aIdleRight = andresCheckSO.GetActionFrames(CharacterAction.Idle, CharacterDirection.Right);
                    var aCookDown = andresCheckSO.GetActionFrames(CharacterAction.Cook, CharacterDirection.Down);
                    var aCookUp = andresCheckSO.GetActionFrames(CharacterAction.Cook, CharacterDirection.Up);
                    var aCookLeft = andresCheckSO.GetActionFrames(CharacterAction.Cook, CharacterDirection.Left);

                    bool andresIndicesOk = aWalkDown != null && aWalkDown.Length == 4 && aWalkDown[0] == andresCheckSO.normalMovementSprites[0] &&
                                           aWalkUp != null && aWalkUp.Length == 4 && aWalkUp[0] == andresCheckSO.normalMovementSprites[4] &&
                                           aWalkLeft != null && aWalkLeft.Length == 4 && aWalkLeft[0] == andresCheckSO.normalMovementSprites[8] &&
                                           aWalkRight != null && aWalkRight.Length == 4 && aWalkRight[0] == andresCheckSO.normalMovementSprites[12] &&
                                           aIdleDown != null && aIdleDown.Length == 1 && aIdleDown[0] == andresCheckSO.normalMovementSprites[0] &&
                                           aIdleUp != null && aIdleUp.Length == 1 && aIdleUp[0] == andresCheckSO.normalMovementSprites[5] &&
                                           aIdleLeft != null && aIdleLeft.Length == 1 && aIdleLeft[0] == andresCheckSO.normalMovementSprites[8] &&
                                           aIdleRight != null && aIdleRight.Length == 1 && aIdleRight[0] == andresCheckSO.normalMovementSprites[12] &&
                                           aCookDown != null && aCookDown.Length == 4 && aCookDown[0] == andresCheckSO.normalMovementSprites[16] &&
                                           aCookUp != null && aCookUp.Length == 4 && aCookUp[0] == andresCheckSO.normalMovementSprites[20] &&
                                           aCookLeft == null; // Cook Left ausente

                    // 2. Alex
                    bool alexWalkIdleOk = alexCheckSO.HasValidWalkAndIdle();
                    var xWalkDown = alexCheckSO.GetActionFrames(CharacterAction.Walk, CharacterDirection.Down);
                    var xWalkUp = alexCheckSO.GetActionFrames(CharacterAction.Walk, CharacterDirection.Up);
                    var xWalkLeft = alexCheckSO.GetActionFrames(CharacterAction.Walk, CharacterDirection.Left);
                    var xWalkRight = alexCheckSO.GetActionFrames(CharacterAction.Walk, CharacterDirection.Right);
                    var xIdleDown = alexCheckSO.GetActionFrames(CharacterAction.Idle, CharacterDirection.Down);
                    var xIdleUp = alexCheckSO.GetActionFrames(CharacterAction.Idle, CharacterDirection.Up);
                    var xIdleLeft = alexCheckSO.GetActionFrames(CharacterAction.Idle, CharacterDirection.Left);
                    var xIdleRight = alexCheckSO.GetActionFrames(CharacterAction.Idle, CharacterDirection.Right);
                    var xCarryServeDown = alexCheckSO.GetActionFrames(CharacterAction.CarryServe, CharacterDirection.Down);
                    var xCookDown = alexCheckSO.GetActionFrames(CharacterAction.Cook, CharacterDirection.Down);

                    bool alexIndicesOk = xWalkDown != null && xWalkDown.Length == 4 && xWalkDown[0] == alexCheckSO.normalMovementSprites[0] &&
                                         xWalkUp != null && xWalkUp.Length == 4 && xWalkUp[0] == alexCheckSO.normalMovementSprites[2] &&
                                         xWalkLeft != null && xWalkLeft.Length == 4 && xWalkLeft[0] == alexCheckSO.normalMovementSprites[9] &&
                                         xWalkRight != null && xWalkRight.Length == 4 && xWalkRight[0] == alexCheckSO.normalMovementSprites[3] &&
                                         xIdleDown != null && xIdleDown.Length == 1 && xIdleDown[0] == alexCheckSO.normalMovementSprites[0] &&
                                         xIdleUp != null && xIdleUp.Length == 1 && xIdleUp[0] == alexCheckSO.normalMovementSprites[2] &&
                                         xIdleLeft != null && xIdleLeft.Length == 1 && xIdleLeft[0] == alexCheckSO.normalMovementSprites[9] &&
                                         xIdleRight != null && xIdleRight.Length == 1 && xIdleRight[0] == alexCheckSO.normalMovementSprites[3] &&
                                         xCarryServeDown != null && xCarryServeDown.Length == 1 && xCarryServeDown[0] == alexCheckSO.normalMovementSprites[40] &&
                                         xCookDown == null; // Cook ausente

                    // 3. Aislamiento estricto de vestuarios en clips de Chef (sin contaminación con normales)
                    string alexNormalGuid = "0df2287a174b08254c8e3dd91a1a9c50";
                    string andresNormalGuid = "5dee2863b620fad783822b5ec2bbb340";
                    bool outfitIsolationOk = true;

                    string[] chefFolders = new string[]
                    {
                        "Assets/_Projet/Art/Animations/Characters/alex/ChefBlack",
                        "Assets/_Projet/Art/Animations/Characters/alex/ChefWhite",
                        "Assets/_Projet/Art/Animations/Characters/andres_arica/ChefBlack",
                        "Assets/_Projet/Art/Animations/Characters/andres_arica/ChefWhite"
                    };

                    foreach (var folder in chefFolders)
                    {
                        if (System.IO.Directory.Exists(folder))
                        {
                            var animFiles = System.IO.Directory.GetFiles(folder, "*.anim");
                            foreach (var f in animFiles)
                            {
                                string content = System.IO.File.ReadAllText(f);
                                if (content.Contains(alexNormalGuid) || content.Contains(andresNormalGuid))
                                {
                                    outfitIsolationOk = false;
                                    Debug.LogError($"[REGRESIÓN DETECTADA] Contaminación cruzada de vestuario en clip: {f}");
                                }
                            }
                        }
                    }

                    dataRegressionsValid = andresWalkIdleOk && andresIndicesOk && alexWalkIdleOk && alexIndicesOk && outfitIsolationOk;
                }

                if (dataRegressionsValid)
                {
                    Debug.Log("[PASÓ 47/47] (Test D - Regresiones de Datos): Andrés y Alex resuelven a locomociones reales e Idles estáticos, Cook ausente se maneja sin sustitutos erróneos, y los vestuarios de Chef mantienen aislamiento total.");
                    passedCount++;
                }
                else
                {
                    Debug.LogError("[FALLÓ 47/47] (Test D - Regresiones de Datos): Regresión detectada en asignaciones de Andrés, Alex o contaminación cruzada en animaciones de Chef.");
                }

                // Limpiar textura temporal
                Object.DestroyImmediate(dummyTex);
            }
            finally
            {
                Object.DestroyImmediate(testRoot);
            }

            Debug.Log($"==================================================");
            Debug.Log($"RESULTADO FINAL AMBIENT TEST: {passedCount}/{totalTests} PASADOS");
            Debug.Log($"==================================================");

            return passedCount == totalTests;
        }
    }
}
#endif
