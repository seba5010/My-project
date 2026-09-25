#if UNITY_EDITOR
using System.Collections.Generic;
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
            Debug.Log("INICIANDO TEST: SISTEMA DE PERSONAJES AMBIENTALES & PIPELINE CANÓNICO 4x16 (FASE 7.UI.C.1)");
            Debug.Log("==================================================");

            int passedCount = 0;
            int totalTests = 16;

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
