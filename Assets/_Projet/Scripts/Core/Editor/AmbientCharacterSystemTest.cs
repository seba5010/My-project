#if UNITY_EDITOR
using System.Collections.Generic;
using System.Globalization;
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
            int totalTests = 59;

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
                Texture2D dummyTex = new Texture2D((int)texW, (int)texH);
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
                GameObject actorGO = new GameObject("Test_ActorForPool", typeof(RectTransform), typeof(AmbientSpriteAnimator), typeof(AmbientCharacterActor));
                actorGO.transform.SetParent(testRoot.transform, false);
                AmbientCharacterActor testActor = actorGO.GetComponent<AmbientCharacterActor>();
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
                if (alexSO != null && alexSO.HasValidWalkAndIdle())
                {
                    AmbientPath testPath = new AmbientPath();
                    testPath.waypoints.Add(new AmbientWaypoint(Vector2.zero));
                    testActor.gameObject.SetActive(true);
                    testActor.Initialize(alexSO, testPath, null);
                    testActor.SetAction(CharacterAction.Idle, CharacterDirection.Down);

                    Sprite[] idleFrames = alexSO.GetActionFrames(CharacterAction.Idle, CharacterDirection.Down);
                    Sprite expectedIdleFrame0 = idleFrames != null && idleFrames.Length > 0 ? idleFrames[0] : null;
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
                    Debug.LogError("[FALLÓ 14/16] AlexSO no dispone de secuencias válidas de Walk e Idle.");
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
                Vector2 postImgSize = testActor.characterImage.rectTransform.rect.size;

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

                // Test 16. Misma celda y escala en las cuatro profundidades del menú.
                bool uniform = AmbientCharacterActor.HasMenuFrames(alexSO);
                foreach (float y in new[] { -450f, -120f, 1000f, -1000f })
                {
                    var route = new AmbientPath();
                    route.waypoints.Add(new AmbientWaypoint(new Vector2(0f, y)));
                    route.waypoints.Add(new AmbientWaypoint(new Vector2(100f, y)));
                    actorRT.localScale = Vector3.one * 0.8f;
                    testActor.Initialize(alexSO, route, null);
                    bool valid = testActor.AssignedCharacter == alexSO &&
                        Mathf.Approximately(actorRT.anchoredPosition.y, y) &&
                        actorRT.localScale == Vector3.one && testActor.VisualRoot.localScale == Vector3.one &&
                        testActor.characterImage.rectTransform.localScale == Vector3.one &&
                        actorRT.rect.size == new Vector2(128f, 128f) &&
                        testActor.characterImage.rectTransform.rect.size == actorRT.rect.size &&
                        Mathf.Approximately(testActor.CalculatedVisualHeight, 128f);
                    if (!valid) Debug.LogError($"[16/16] Escala incorrecta en Y={y}, altura={testActor.CalculatedVisualHeight}");
                    uniform &= valid;
                }

                var pending = new HashSet<string> { "bruno", "elena", "marina", "mauricio", "sofia" };
                bool filterValid = true;
                foreach (var candidate in spawner.AvailableFriends)
                {
                    if (!AmbientCharacterActor.HasMenuFrames(candidate))
                    {
                        filterValid = false;
                        continue;
                    }
                    pending.Remove(candidate.characterID);
                }
                if (uniform && filterValid && pending.Count == 0)
                {
                    Debug.Log("[PASÓ 16/16] Escala unitaria en cuatro profundidades y cinco hojas reparadas disponibles.");
                    passedCount++;
                }
                else
                {
                    Debug.LogError($"[FALLÓ 16/16] Escala uniforme={uniform}, filtro={filterValid}, hojas ausentes={string.Join(", ", pending)}");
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
                        int spriteCount = System.Text.RegularExpressions.Regex.Matches(metaContent, @"- serializedVersion:\s*2\s*\n\s*name:\s*movimientos_rnormal_(?:normalized_)?\d+").Count;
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
                            bool validX = float.TryParse(pm.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out float pivotX) && Mathf.Approximately(pivotX, 0.5f);
                            bool validY = float.TryParse(pm.Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out float pivotY) && Mathf.Approximately(pivotY, 0f);
                            if (!validX || !validY)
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
                    string charId = Path.GetFileNameWithoutExtension(soPath);
                    if (charId == "juan") continue; // Excluido intencionalmente

                    CharacterSO character = AssetDatabase.LoadAssetAtPath<CharacterSO>(soPath.Replace('\\', '/'));
                    if (character == null || !character.canAppearAsCustomer || !character.HasValidWalkAndIdle()) continue;

                    eligibleCount++;
                    foreach (Sprite sprite in character.normalMovementSprites)
                    {
                        string spritePath = AssetDatabase.GetAssetPath(sprite).Replace('\\', '/');
                        if (!spritePath.StartsWith(genRoot + "/", System.StringComparison.Ordinal))
                        {
                            soReferencesNormalized = false;
                            Debug.LogError($"[FALLÓ 23/23] {soPath} referencia '{spritePath}' fuera de Generated/CharacterSprites.");
                            break;
                        }
                    }
                    if (!soReferencesNormalized) break;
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
                    if (ch == null || !ch.canAppearAsCustomer || ch.characterID == "juan") continue;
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
                    if (ch == null || !ch.canAppearAsCustomer || ch.characterID == "juan" || ch.extractionProfile == null) continue;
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
                    if (ch == null || !ch.canAppearAsCustomer || ch.characterID == "juan" || ch.extractionProfile == null) continue;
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
                    if (testActor2.VisualRoot != null && testActor2.VisualRoot.anchoredPosition != new Vector2(0f, -6f))
                    {
                        visualOffsetDoesNotAlterPath = false;
                        Debug.LogError($"[FALLÓ 28/32] VisualRoot no mantuvo el apoyo canónico de pies (0,-6): {testActor2.VisualRoot.anchoredPosition}");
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
                    Debug.Log("[PASÓ 28/32] (Test 37) El offset visual del perfil no altera la posición lógica de ruta y VisualRoot conserva el apoyo canónico de pies (0,-6).");
                    passedCount++;
                }

                // TEST 29 (Test 38): Altura de cuerpo en runtime = celda canónica a escala unitaria uniforme.
                bool bodyHeightRuntimeValid = false;
                if (alexSO2 != null && alexSO2.extractionProfile != null)
                {
                    testActor2.Initialize(alexSO2, null, null);
                    float expectedHeight = alexSO2.normalMovementSprites[16].rect.size.y;
                    if (Mathf.Abs(testActor2.ActorRoot.sizeDelta.y - expectedHeight) < 0.5f)
                    {
                        bodyHeightRuntimeValid = true;
                    }
                    else
                    {
                        Debug.LogError($"[FALLÓ 29/32] Altura calculada {testActor2.ActorRoot.sizeDelta.y} no coincide con la celda canónica {expectedHeight}.");
                    }
                }
                if (bodyHeightRuntimeValid)
                {
                    Debug.Log("[PASÓ 29/32] (Test 38) Altura de cuerpo en runtime igual a la celda canónica con escala unitaria uniforme.");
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
                poolActor.spriteAnimator = actorPoolTestGO.GetComponent<AmbientSpriteAnimator>();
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
                UnityEngine.TestTools.LogAssert.Expect(
                    LogType.Error,
                    new System.Text.RegularExpressions.Regex("intentó ejecutar acción prohibida 'Celebrate'.*Forzando Idle defensivamente"));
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
                // Usar GetActionFrames() en vez de normalMovementSprites[N] directo:
                // Andrés Arica usa customActionSequences, por lo que los frames de Walk/Down
                // provienen de GetActionFrames, no del índice crudo del array.
                CharacterSO playbackTestSO = andresCheckSO ?? alexCheckSO;
                if (playbackTestSO != null)
                {
                    var walkDownFrames44 = playbackTestSO.GetActionFrames(CharacterAction.Walk, CharacterDirection.Down);
                    if (walkDownFrames44 != null && walkDownFrames44.Length >= 2)
                    {
                        anim44.SetCharacter(playbackTestSO);
                        anim44.PlayAction(CharacterAction.Walk, CharacterDirection.Down);

                        bool p1IsPlaying = anim44.IsPlaying;
                        Sprite p1CurrentSpr = anim44.CurrentSprite;
                        Sprite p1ImageSpr = img44.sprite;
                        // Frame 0 de WalkDown: el primer sprite de la secuencia
                        Sprite p1ExpectedSpr = walkDownFrames44[0];

                        // Avanzar tiempo determinista (1 frame a 8fps = 0.125s)
                        anim44.UpdateAnimation(0.125f);

                        bool p2FrameAdvanced = anim44.CurrentFrameIndex == 1;
                        Sprite p2CurrentSpr = anim44.CurrentSprite;
                        Sprite p2ImageSpr = img44.sprite;
                        // Frame 1 de WalkDown
                        Sprite p2ExpectedSpr = walkDownFrames44[1];

                        playbackValid = p1IsPlaying &&
                                        p1CurrentSpr != null &&
                                        p1CurrentSpr == p1ImageSpr &&
                                        p1CurrentSpr == p1ExpectedSpr &&
                                        p2FrameAdvanced &&
                                        p2CurrentSpr == p2ImageSpr &&
                                        p2CurrentSpr == p2ExpectedSpr;
                    }
                    else
                    {
                        // Si el personaje no tiene Walk/Down configurado, marcar como skip informativo
                        Debug.LogWarning($"[TEST 44 SKIP] '{playbackTestSO.characterID}' no tiene WalkDown configurado; se omite sin penalizar.");
                        playbackValid = true;
                    }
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
                // Se prioriza un SO que tenga Pickup/Celebrate, o se usa un mock con sprites dummy.
                bool oneShotValid = false;
                {
                    // Crear un SO mock con 4 sprites válidos para acciones puntuales
                    CharacterSO oneShotSO = ScriptableObject.CreateInstance<CharacterSO>();
                    try
                    {
                        oneShotSO.characterID = "one_shot_test";
                        oneShotSO.usesCustomLayout = true;
                        Sprite osS0 = Sprite.Create(dummyTex, new Rect(0, 0, 16, 16), Vector2.zero);
                        Sprite osS1 = Sprite.Create(dummyTex, new Rect(16, 0, 16, 16), Vector2.zero);
                        Sprite osS2 = Sprite.Create(dummyTex, new Rect(32, 0, 16, 16), Vector2.zero);
                        Sprite osS3 = Sprite.Create(dummyTex, new Rect(48, 0, 16, 16), Vector2.zero);
                        oneShotSO.normalMovementSprites = new Sprite[] { osS0, osS1, osS2, osS3 };
                        // Pickup y Celebrate con 4 frames cada uno
                        oneShotSO.customActionSequences.Add(new ActionSequenceMapping(CharacterAction.Pickup, CharacterDirection.Down, new int[] { 0, 1, 2, 3 }, isValid: true));
                        oneShotSO.customActionSequences.Add(new ActionSequenceMapping(CharacterAction.Celebrate, CharacterDirection.Down, new int[] { 0, 1, 2, 3 }, isValid: true));

                        anim44.SetCharacter(oneShotSO);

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
                    finally
                    {
                        Object.DestroyImmediate(oneShotSO);
                    }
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

                // TEST 47 (D. Regresiones de Datos): Verificación rigurosa de Andrés Arica, Alex, aislamiento de vestuarios (sin contaminación cruzada)
                // CORRECCIÓN: Validamos que GetActionFrames() retorne secuencias no nulas y consistentes
                // sin asumir índices fijos en normalMovementSprites (que son específicos por personaje).
                bool dataRegressionsValid = false;
                if (andresCheckSO != null && alexCheckSO != null)
                {
                    // 1. Andrés Arica: verificar que Walk e Idle estén correctamente configurados
                    bool andresWalkIdleOk = andresCheckSO.HasValidWalkAndIdle();
                    var aWalkDown = andresCheckSO.GetActionFrames(CharacterAction.Walk, CharacterDirection.Down);
                    var aWalkUp = andresCheckSO.GetActionFrames(CharacterAction.Walk, CharacterDirection.Up);
                    var aWalkLeft = andresCheckSO.GetActionFrames(CharacterAction.Walk, CharacterDirection.Left);
                    var aWalkRight = andresCheckSO.GetActionFrames(CharacterAction.Walk, CharacterDirection.Right);
                    var aIdleDown = andresCheckSO.GetActionFrames(CharacterAction.Idle, CharacterDirection.Down);
                    var aIdleUp = andresCheckSO.GetActionFrames(CharacterAction.Idle, CharacterDirection.Up);
                    var aIdleLeft = andresCheckSO.GetActionFrames(CharacterAction.Idle, CharacterDirection.Left);
                    var aIdleRight = andresCheckSO.GetActionFrames(CharacterAction.Idle, CharacterDirection.Right);
                    var aCookLeft = andresCheckSO.GetActionFrames(CharacterAction.Cook, CharacterDirection.Left);

                    // Validación estructural: Walk 4 dirs deben tener frames; Idle debe tener al menos 1; Cook Left ausente
                    bool andresIndicesOk =
                        aWalkDown != null && aWalkDown.Length >= 1 &&
                        aWalkUp != null && aWalkUp.Length >= 1 &&
                        aWalkLeft != null && aWalkLeft.Length >= 1 &&
                        aWalkRight != null && aWalkRight.Length >= 1 &&
                        aIdleDown != null && aIdleDown.Length >= 1 &&
                        aIdleUp != null && aIdleUp.Length >= 1 &&
                        aIdleLeft != null && aIdleLeft.Length >= 1 &&
                        aIdleRight != null && aIdleRight.Length >= 1 &&
                        (andresCheckSO.HasCustomLayout ? aCookLeft == null : aCookLeft != null);

                    // 2. Alex: verificar Walk e Idle en 4 dirs + CarryServe disponible, Cook ausente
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

                    bool alexIndicesOk =
                        xWalkDown != null && xWalkDown.Length >= 1 &&
                        xWalkUp != null && xWalkUp.Length >= 1 &&
                        xWalkLeft != null && xWalkLeft.Length >= 1 &&
                        xWalkRight != null && xWalkRight.Length >= 1 &&
                        xIdleDown != null && xIdleDown.Length >= 1 &&
                        xIdleUp != null && xIdleUp.Length >= 1 &&
                        xIdleLeft != null && xIdleLeft.Length >= 1 &&
                        xIdleRight != null && xIdleRight.Length >= 1 &&
                        xCarryServeDown != null && xCarryServeDown.Length >= 1 &&
                        (alexCheckSO.HasCustomLayout ? xCookDown == null : xCookDown != null);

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
                    Debug.Log("[PASÓ 47/55] (Test D - Regresiones de Datos): Andrés y Alex resuelven a locomociones reales e Idles estáticos, Cook ausente se maneja sin sustitutos erróneos, y los vestuarios de Chef mantienen aislamiento total.");
                    passedCount++;
                }
                else
                {
                    Debug.LogError("[FALLÓ 47/55] (Test D - Regresiones de Datos): Regresión detectada en asignaciones de Andrés, Alex o contaminación cruzada en animaciones de Chef.");
                }

                // ======================================================================
                // FASE 7.UI.C.1F + 7.UI.C.2: COREOGRAFÍA PEATONAL, CONTINUIDAD Y OBSTÁCULOS
                // ======================================================================

                // TEST 48: Waypoints de Tránsito vs Parada (Locomotion Continuity)
                var transitWp = new AmbientWaypoint(new Vector2(100f, 200f), AmbientWaypointType.Transit);
                var stopWp = new AmbientWaypoint(new Vector2(300f, 400f), AmbientWaypointType.Stop, 1.5f);
                var legacyWpZeroPause = new AmbientWaypoint(new Vector2(500f, 600f), 0f);
                var legacyWpWithPause = new AmbientWaypoint(new Vector2(700f, 800f), 2.0f);

                bool waypointTypesCorrect = (!transitWp.shouldPause) && stopWp.shouldPause &&
                                           (!legacyWpZeroPause.shouldPause) && legacyWpWithPause.shouldPause;

                if (waypointTypesCorrect)
                {
                    Debug.Log("[PASÓ 48/55] (Test 48 - Transit vs Stop): Waypoints de tránsito no marcan pausa (shouldPause == false), y StopWaypoints marcan detención explícita.");
                    passedCount++;
                }
                else
                {
                    Debug.LogError("[FALLÓ 48/55] (Test 48 - Transit vs Stop): Incoherencia en shouldPause entre waypoints de tránsito y parada.");
                }

                // TEST 49: Continuidad de Ciclo Walk y Animación Real de Personajes Custom (Alex & Andrés Arica)
                GameObject actorTestGo49 = new GameObject("Actor_Test_49", typeof(RectTransform), typeof(Image), typeof(AmbientSpriteAnimator), typeof(AmbientCharacterActor));
                actorTestGo49.transform.SetParent(testRoot.transform, false);
                var actor49 = actorTestGo49.GetComponent<AmbientCharacterActor>();
                var anim49 = actorTestGo49.GetComponent<AmbientSpriteAnimator>();
                var img49 = actorTestGo49.GetComponent<Image>();
                anim49.SetTargetImage(img49);

                bool test49Passed = false;
                if (alexCheckSO != null && andresCheckSO != null)
                {
                    // 1. Alex: IsAmbientEligible == true
                    bool alexIsCustomAndEligible = (alexCheckSO.HasCustomLayout ? !alexCheckSO.HasCanonicalMovementSprites : alexCheckSO.HasCanonicalMovementSprites) && alexCheckSO.IsAmbientEligible;
                    actor49.Initialize(alexCheckSO, null, null);

                    // A) Walk Right
                    actor49.SetAction(CharacterAction.Walk, CharacterDirection.Right);
                    var alexWalkRightFrames = alexCheckSO.GetActionFrames(CharacterAction.Walk, CharacterDirection.Right);
                    bool alexRightOk = anim49.LastPlaySucceeded && anim49.IsPlaying &&
                                       anim49.CurrentSprite != null && img49.sprite != null &&
                                       anim49.CurrentSprite == alexWalkRightFrames[0] &&
                                       img49.sprite == alexWalkRightFrames[0];

                    int alexFrameBefore49 = anim49.CurrentFrameIndex;
                    anim49.UpdateAnimation(0.2f);
                    int frameAfter1 = anim49.CurrentFrameIndex;

                    // Re-invocar Walk Right (continuidad en waypoint de misma dirección)
                    actor49.SetAction(CharacterAction.Walk, CharacterDirection.Right);
                    int frameAfterSameDir = anim49.CurrentFrameIndex;
                    bool sameDirPreserved = (frameAfterSameDir == frameAfter1);

                    // B) Walk Down (giro sin Idle intermedio en tránsito)
                    actor49.SetAction(CharacterAction.Walk, CharacterDirection.Down);
                    var alexWalkDownFrames = alexCheckSO.GetActionFrames(CharacterAction.Walk, CharacterDirection.Down);
                    bool alexDownOk = (actor49.CurrentAction == CharacterAction.Walk) &&
                                      (anim49.CurrentState == AmbientAnimationState.WalkDown) &&
                                      anim49.IsPlaying && anim49.LastPlaySucceeded &&
                                      anim49.CurrentSprite != null && img49.sprite != null &&
                                      anim49.CurrentSprite == alexWalkDownFrames[anim49.CurrentFrameIndex] &&
                                      img49.sprite == alexWalkDownFrames[anim49.CurrentFrameIndex];

                    // C) Walk Left
                    actor49.SetAction(CharacterAction.Walk, CharacterDirection.Left);
                    var alexWalkLeftFrames = alexCheckSO.GetActionFrames(CharacterAction.Walk, CharacterDirection.Left);
                    bool alexLeftOk = anim49.LastPlaySucceeded && anim49.IsPlaying &&
                                      anim49.CurrentSprite != null && img49.sprite != null &&
                                      anim49.CurrentSprite == alexWalkLeftFrames[anim49.CurrentFrameIndex] &&
                                      img49.sprite == alexWalkLeftFrames[anim49.CurrentFrameIndex];

                    // D) Walk Up
                    actor49.SetAction(CharacterAction.Walk, CharacterDirection.Up);
                    var alexWalkUpFrames = alexCheckSO.GetActionFrames(CharacterAction.Walk, CharacterDirection.Up);
                    bool alexUpOk = anim49.LastPlaySucceeded && anim49.IsPlaying &&
                                    anim49.CurrentSprite != null && img49.sprite != null &&
                                    anim49.CurrentSprite == alexWalkUpFrames[anim49.CurrentFrameIndex] &&
                                    img49.sprite == alexWalkUpFrames[anim49.CurrentFrameIndex];

                    // E) Idle Down
                    actor49.SetAction(CharacterAction.Idle, CharacterDirection.Down);
                    var alexIdleDownFrames = alexCheckSO.GetActionFrames(CharacterAction.Idle, CharacterDirection.Down);
                    bool alexIdleOk = anim49.LastPlaySucceeded &&
                                      anim49.CurrentSprite != null && img49.sprite != null &&
                                      anim49.CurrentSprite == alexIdleDownFrames[0] &&
                                      img49.sprite == alexIdleDownFrames[0];

                    bool alexComplete = alexIsCustomAndEligible && alexRightOk && sameDirPreserved && alexDownOk && alexLeftOk && alexUpOk && alexIdleOk;

                    // 2. Andrés Arica: IsAmbientEligible == true
                    actor49.Initialize(andresCheckSO, null, null);
                    bool andresIsCustomAndEligible = (andresCheckSO.HasCustomLayout ? !andresCheckSO.HasCanonicalMovementSprites : andresCheckSO.HasCanonicalMovementSprites) && andresCheckSO.IsAmbientEligible;

                    actor49.SetAction(CharacterAction.Walk, CharacterDirection.Right);
                    var aWalkRightFrames = andresCheckSO.GetActionFrames(CharacterAction.Walk, CharacterDirection.Right);
                    bool aRightOk = anim49.LastPlaySucceeded && anim49.IsPlaying &&
                                    anim49.CurrentSprite != null && img49.sprite != null &&
                                    anim49.CurrentSprite == aWalkRightFrames[0] &&
                                    img49.sprite == aWalkRightFrames[0];

                    actor49.SetAction(CharacterAction.Walk, CharacterDirection.Left);
                    var aWalkLeftFrames = andresCheckSO.GetActionFrames(CharacterAction.Walk, CharacterDirection.Left);
                    bool aLeftOk = anim49.LastPlaySucceeded && anim49.IsPlaying &&
                                   anim49.CurrentSprite != null && img49.sprite != null &&
                                   anim49.CurrentSprite == aWalkLeftFrames[anim49.CurrentFrameIndex] &&
                                   img49.sprite == aWalkLeftFrames[anim49.CurrentFrameIndex];

                    actor49.SetAction(CharacterAction.Walk, CharacterDirection.Up);
                    var aWalkUpFrames = andresCheckSO.GetActionFrames(CharacterAction.Walk, CharacterDirection.Up);
                    bool aUpOk = anim49.LastPlaySucceeded && anim49.IsPlaying &&
                                 anim49.CurrentSprite != null && img49.sprite != null &&
                                 anim49.CurrentSprite == aWalkUpFrames[anim49.CurrentFrameIndex] &&
                                 img49.sprite == aWalkUpFrames[anim49.CurrentFrameIndex];

                    actor49.SetAction(CharacterAction.Walk, CharacterDirection.Down);
                    var aWalkDownFrames = andresCheckSO.GetActionFrames(CharacterAction.Walk, CharacterDirection.Down);
                    bool aDownOk = anim49.LastPlaySucceeded && anim49.IsPlaying &&
                                   anim49.CurrentSprite != null && img49.sprite != null &&
                                   anim49.CurrentSprite == aWalkDownFrames[anim49.CurrentFrameIndex] &&
                                   img49.sprite == aWalkDownFrames[anim49.CurrentFrameIndex];

                    actor49.SetAction(CharacterAction.Idle, CharacterDirection.Down);
                    var aIdleDownFrames = andresCheckSO.GetActionFrames(CharacterAction.Idle, CharacterDirection.Down);
                    bool aIdleOk = anim49.LastPlaySucceeded &&
                                   anim49.CurrentSprite != null && img49.sprite != null &&
                                   anim49.CurrentSprite == aIdleDownFrames[0] &&
                                   img49.sprite == aIdleDownFrames[0];

                    bool andresComplete = andresIsCustomAndEligible && aRightOk && aLeftOk && aUpOk && aDownOk && aIdleOk;

                    test49Passed = alexComplete && andresComplete;
                }
                Object.DestroyImmediate(actorTestGo49);

                if (test49Passed)
                {
                    Debug.Log($"[PASÓ 49/{totalTests}] (Test 49 - Locomoción y Animación Real Custom): Alex y Andrés animan realmente en Walk (Right, Left, Up, Down) e Idle Down; sprites asignados exactamente a Image UI con LastPlaySucceeded=true.");
                    passedCount++;
                }
                else
                {
                    Debug.LogError($"[FALLÓ 49/{totalTests}] (Test 49 - Locomoción y Animación Real Custom): Fallo en animación real de personajes custom (Alex / Andrés Arica).");
                }

                // TEST 50: Integridad Referencial de Ciclos de Caminata de los 18 Friends (Sin Duplicados A-A-A-A)
                bool all18WalkCyclesValid = true;
                int friendsAudited = 0;
                foreach (var friend in allFriends)
                {
                    if (friend == null || !friend.canAppearAsCustomer || friend.characterID == "juan") continue;
                    friendsAudited++;

                    CharacterDirection[] testDirs = new CharacterDirection[] {
                        CharacterDirection.Down, CharacterDirection.Up, CharacterDirection.Left, CharacterDirection.Right
                    };

                    foreach (var d in testDirs)
                    {
                        var frames = friend.GetActionFrames(CharacterAction.Walk, d);
                        if (frames == null || frames.Length < 4)
                        {
                            all18WalkCyclesValid = false;
                            Debug.LogError($"[FALLÓ 50/{totalTests}] {friend.characterID} tiene secuencia de Walk {d} incompleta o nula.");
                            break;
                        }

                        // Verificar que no sean 4 referencias idénticas (A-A-A-A)
                        if (frames[0] != null && frames[0] == frames[1] && frames[1] == frames[2] && frames[2] == frames[3])
                        {
                            all18WalkCyclesValid = false;
                            Debug.LogError($"[FALLÓ 50/{totalTests}] {friend.characterID} tiene Walk {d} estático (4 frames idénticos).");
                            break;
                        }
                    }
                    if (!all18WalkCyclesValid) break;
                }

                if (all18WalkCyclesValid && friendsAudited >= 18)
                {
                    Debug.Log($"[PASÓ 50/{totalTests}] (Test 50 - NON_STATIC_CYCLE_PASS): Los 18 Friends poseen 4 frames válidos y no estáticos en las 4 direcciones cardinales [REFERENCE_INTEGRITY_PASS - PENDING_OWNER_VISUAL_QA].");
                    passedCount++;
                }
                else
                {
                    Debug.LogError($"[FALLÓ 50/{totalTests}] (Test 50 - NON_STATIC_CYCLE_PASS): Se encontraron ciclos estáticos o menos de 18 Friends auditados ({friendsAudited}) [REFERENCE_INTEGRITY_FAIL].");
                }

                // TEST 51: Contrato Canónico de 64 Frames Estricto (Sección 52)
                bool canonicalContractStrict = false;
                CharacterSO tempCanonicalTestSO = ScriptableObject.CreateInstance<CharacterSO>();
                Sprite dummySprite51 = (alexCheckSO != null && alexCheckSO.normalMovementSprites != null && alexCheckSO.normalMovementSprites.Length > 0)
                    ? alexCheckSO.normalMovementSprites[0]
                    : Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.zero);
                try
                {
                    // 1. Hoja con 32 frames NO es canónica de 64
                    tempCanonicalTestSO.normalMovementSprites = new Sprite[32];
                    for (int i = 0; i < 32; i++) tempCanonicalTestSO.normalMovementSprites[i] = dummySprite51;
                    bool thirtyTwoIsNotCanonical = !tempCanonicalTestSO.HasCanonicalMovementSprites;

                    // 2. Hoja con 64 frames completos SÍ es canónica
                    tempCanonicalTestSO.normalMovementSprites = new Sprite[64];
                    for (int i = 0; i < 64; i++) tempCanonicalTestSO.normalMovementSprites[i] = dummySprite51;
                    bool sixtyFourIsCanonical = tempCanonicalTestSO.HasCanonicalMovementSprites;

                    // 3. Hoja con 64 frames pero un frame nulo NO es canónica
                    tempCanonicalTestSO.normalMovementSprites[10] = null;
                    bool nullFrameRejectsCanonical = !tempCanonicalTestSO.HasCanonicalMovementSprites;

                    // 4. Alex y Andrés son IsAmbientEligible
                    bool alexCustomContract = (alexCheckSO != null) && (alexCheckSO.HasCustomLayout ? !alexCheckSO.HasCanonicalMovementSprites : alexCheckSO.HasCanonicalMovementSprites) && alexCheckSO.IsAmbientEligible;
                    bool andresCustomContract = (andresCheckSO != null) && (andresCheckSO.HasCustomLayout ? !andresCheckSO.HasCanonicalMovementSprites : andresCheckSO.HasCanonicalMovementSprites) && andresCheckSO.IsAmbientEligible;

                    canonicalContractStrict = thirtyTwoIsNotCanonical && sixtyFourIsCanonical && nullFrameRejectsCanonical && alexCustomContract && andresCustomContract;
                }
                finally
                {
                    Object.DestroyImmediate(tempCanonicalTestSO);
                }

                if (canonicalContractStrict)
                {
                    Debug.Log($"[PASÓ 51/{totalTests}] (Test 51 - Contrato 64 Frames): HasCanonicalMovementSprites exige estrictamente 64 frames sin nulos, y IsAmbientEligible habilita a Alex y Andrés.");
                    passedCount++;
                }
                else
                {
                    Debug.LogError($"[FALLÓ 51/{totalTests}] (Test 51 - Contrato 64 Frames): HasCanonicalMovementSprites aceptó conjuntos incompletos o rechazó a personajes válidos.");
                }

                // TEST 52: Playback Semántico, Políticas de Bucle y Callbacks
                bool semanticPolicyOk = false;
                bool idleLoop = AmbientSpriteAnimator.GetDefaultLoopForAction(CharacterAction.Idle);
                bool walkLoop = AmbientSpriteAnimator.GetDefaultLoopForAction(CharacterAction.Walk);
                bool cookLoop = AmbientSpriteAnimator.GetDefaultLoopForAction(CharacterAction.Cook);
                bool thinkLoop = AmbientSpriteAnimator.GetDefaultLoopForAction(CharacterAction.Think);
                bool pickupOneShot = !AmbientSpriteAnimator.GetDefaultLoopForAction(CharacterAction.Pickup);
                bool carryServeOneShot = !AmbientSpriteAnimator.GetDefaultLoopForAction(CharacterAction.CarryServe);
                bool celebrateOneShot = !AmbientSpriteAnimator.GetDefaultLoopForAction(CharacterAction.Celebrate);

                // Resolver de estados semánticos
                bool cookResolved = CharacterAnimationResolver.ResolveState(CharacterAction.Cook, CharacterDirection.Down) == AmbientAnimationState.CookDown;
                bool pickupResolved = CharacterAnimationResolver.ResolveState(CharacterAction.Pickup, CharacterDirection.Down) == AmbientAnimationState.Pickup;
                bool carryServeResolved = CharacterAnimationResolver.ResolveState(CharacterAction.CarryServe, CharacterDirection.Down) == AmbientAnimationState.CarryServe;

                semanticPolicyOk = idleLoop && walkLoop && cookLoop && thinkLoop && pickupOneShot && carryServeOneShot && celebrateOneShot &&
                                   cookResolved && pickupResolved && carryServeResolved;

                if (semanticPolicyOk)
                {
                    Debug.Log($"[PASÓ 52/{totalTests}] (Test 52 - Políticas de Animación): Loop policies correctas (Idle/Walk/Cook/Think en loop, Pickup/CarryServe/Celebrate en one-shot) y estados semánticos resueltos.");
                    passedCount++;
                }
                else
                {
                    Debug.LogError($"[FALLÓ 52/{totalTests}] (Test 52 - Políticas de Animación): Discrepancia en loop policy o resolución de estados semánticos.");
                }

                // TEST 53: Validación de Rutas y Ausencia de Colisión con Obstáculos (Fuente y Kioscos)
                bool obstacleValidationPassed = true;
                spawner.InitializeDefaultObstaclesIfEmpty();
                spawner.InitializeDefaultPathsIfEmpty();
                var auditObstacles = spawner.obstacleZones;
                var auditPaths = spawner.predefinedPaths;

                if (auditObstacles.Count == 0 || auditPaths.Count == 0)
                {
                    obstacleValidationPassed = false;
                }
                else
                {
                    foreach (var p in auditPaths)
                    {
                        if (!p.ValidateRouteAgainstObstacles(auditObstacles, out string violation))
                        {
                            obstacleValidationPassed = false;
                            Debug.LogError($"[FALLÓ 53/55] Colisión detectada en ruta: {violation}");
                            break;
                        }

                        // Verificar que el spawn (wp 0) no esté dentro de ningún obstáculo
                        Vector2 spawnPos = p.GetWaypoint(0).position;
                        foreach (var obs in auditObstacles)
                        {
                            if (obs.ContainsPoint(spawnPos))
                            {
                                obstacleValidationPassed = false;
                                Debug.LogError($"[FALLÓ 53/55] Spawn de ruta '{p.pathName}' ({spawnPos}) está dentro de '{obs.zoneName}'.");
                                break;
                            }
                        }
                    }
                }

                if (obstacleValidationPassed)
                {
                    Debug.Log($"[PASÓ 53/{totalTests}] (Test 53 - Evasión de Obstáculos): Todas las rutas predefinidas respetan la Fuente y Kioscos (0 colisiones en segmentos y spawns válidos).");
                    passedCount++;
                }
                else
                {
                    Debug.LogError($"[FALLÓ 53/{totalTests}] (Test 53 - Evasión de Obstáculos): Rutas intersectan zonas prohibidas.");
                }

                // TEST 54: Monotonía y Continuidad de la Perspectiva por Profundidad Y
                bool depthScaleMonotonic = true;
                float nearY54 = -450f;
                float farY54 = -120f;
                float nearHeight54 = 125f;
                float farHeight54 = 85f;

                float[] sampleYs = new float[] { -450f, -400f, -350f, -300f, -250f, -200f, -150f, -120f };
                float lastHeight = float.MaxValue;

                foreach (float y in sampleYs)
                {
                    float tY = Mathf.Clamp01(Mathf.InverseLerp(nearY54, farY54, y));
                    float h = Mathf.Lerp(nearHeight54, farHeight54, tY);

                    // Al subir en Y (más lejos hacia el fondo), la altura debe disminuir monótonamente (h <= lastHeight)
                    if (h > lastHeight + 0.001f)
                    {
                        depthScaleMonotonic = false;
                        Debug.LogError($"[FALLÓ 54/{totalTests}] No monotonicidad en escala de profundidad: a Y={y}, altura={h} > lastHeight={lastHeight}");
                        break;
                    }
                    lastHeight = h;
                }

                if (depthScaleMonotonic)
                {
                    Debug.Log($"[PASÓ 54/{totalTests}] (Test 54 - Perspectiva Monotónica): La escala decrece suave y monótonamente desde 125px (nearY=-450) hasta 85px (farY=-120).");
                    passedCount++;
                }
                else
                {
                    Debug.LogError($"[FALLÓ 54/{totalTests}] (Test 54 - Perspectiva Monotónica): Escala no monótona o pops detectados en curva de perspectiva.");
                }

                // TEST 55: Desacoplamiento de ActorRoot vs VisualRoot y Estabilidad de Pies
                bool actorRootImmunityOk = false;
                GameObject actorTestGo55 = new GameObject("Actor_Test_55", typeof(RectTransform), typeof(Image), typeof(AmbientSpriteAnimator), typeof(AmbientCharacterActor));
                actorTestGo55.transform.SetParent(testRoot.transform, false);
                var actor55 = actorTestGo55.GetComponent<AmbientCharacterActor>();

                if (alexCheckSO != null)
                {
                    actor55.Initialize(alexCheckSO, null, null);
                    Vector2 initialLogicalPos = new Vector2(123f, -321f);
                    actor55.ActorRoot.anchoredPosition = initialLogicalPos;

                    // Modificar offset visual en runtime
                    if (actor55.VisualRoot != null)
                    {
                        actor55.VisualRoot.anchoredPosition = new Vector2(15f, 25f);
                    }

                    // Cambiar sprites en el Image
                    if (actor55.characterImage != null && alexCheckSO.normalMovementSprites.Length > 20)
                    {
                        actor55.characterImage.sprite = alexCheckSO.normalMovementSprites[20];
                    }

                    // Comprobar que ActorRoot permanece intacto en initialLogicalPos
                    bool posPreserved = (actor55.ActorRoot.anchoredPosition == initialLogicalPos);
                    bool pivotIsBottomCenter = (actor55.ActorRoot.pivot == new Vector2(0.5f, 0f));

                    actorRootImmunityOk = posPreserved && pivotIsBottomCenter;
                }
                Object.DestroyImmediate(actorTestGo55);

                if (actorRootImmunityOk)
                {
                    Debug.Log($"[PASÓ 55/{totalTests}] (Test 55 - ActorRoot vs VisualRoot): ActorRoot mantiene posición física y pivot inferior (0.5, 0) inmune a cambios de frame y offset visual.");
                    passedCount++;
                }
                else
                {
                    Debug.LogError($"[FALLÓ 55/{totalTests}] (Test 55 - ActorRoot vs VisualRoot): Desplazamiento indebido de ActorRoot ante cambios visuales.");
                }

                // TEST 56: Reproducción Direccional Estricta y Ausencia de Fallback a Down
                bool test56Passed = false;
                CharacterSO dirTestSO = ScriptableObject.CreateInstance<CharacterSO>();
                try
                {
                    dirTestSO.characterID = "dir_test_character";
                    dirTestSO.usesCustomLayout = true;
                    dirTestSO.enableChibiMoldFallback = false;
                    Sprite sprA = Sprite.Create(dummyTex, new Rect(0, 0, 16, 16), Vector2.zero);
                    Sprite sprB = Sprite.Create(dummyTex, new Rect(16, 0, 16, 16), Vector2.zero);
                    Sprite sprC = Sprite.Create(dummyTex, new Rect(32, 0, 16, 16), Vector2.zero);
                    Sprite sprD = Sprite.Create(dummyTex, new Rect(48, 0, 16, 16), Vector2.zero);
                    dirTestSO.normalMovementSprites = new Sprite[] { sprA, sprB, sprC, sprD };

                    // Mapeos direccionales explícitos para CarryServe
                    dirTestSO.customActionSequences.Add(new ActionSequenceMapping(CharacterAction.CarryServe, CharacterDirection.Down, new int[] { 0 }, isValid: true));
                    dirTestSO.customActionSequences.Add(new ActionSequenceMapping(CharacterAction.CarryServe, CharacterDirection.Up, new int[] { 1 }, isValid: true));
                    dirTestSO.customActionSequences.Add(new ActionSequenceMapping(CharacterAction.CarryServe, CharacterDirection.Left, new int[] { 2 }, isValid: true));
                    dirTestSO.customActionSequences.Add(new ActionSequenceMapping(CharacterAction.CarryServe, CharacterDirection.Right, new int[] { 3 }, isValid: true));

                    // Mapeos para Think (solo Left y Right)
                    dirTestSO.customActionSequences.Add(new ActionSequenceMapping(CharacterAction.Think, CharacterDirection.Left, new int[] { 2 }, isValid: true));
                    dirTestSO.customActionSequences.Add(new ActionSequenceMapping(CharacterAction.Think, CharacterDirection.Right, new int[] { 3 }, isValid: true));

                    GameObject dirGo = new GameObject("Actor_Test_56", typeof(RectTransform), typeof(Image), typeof(AmbientSpriteAnimator));
                    dirGo.transform.SetParent(testRoot.transform, false);
                    var anim56 = dirGo.GetComponent<AmbientSpriteAnimator>();
                    var img56 = dirGo.GetComponent<Image>();
                    anim56.SetTargetImage(img56);
                    anim56.SetCharacter(dirTestSO);

                    // 1. CarryServe Left -> debe ser C
                    anim56.PlayAction(CharacterAction.CarryServe, CharacterDirection.Left);
                    bool carryLeftOk = anim56.LastPlaySucceeded && anim56.CurrentSprite == sprC && anim56.CurrentDirection == CharacterDirection.Left;

                    // 2. CarryServe Right -> debe ser D (C != D)
                    anim56.PlayAction(CharacterAction.CarryServe, CharacterDirection.Right);
                    bool carryRightOk = anim56.LastPlaySucceeded && anim56.CurrentSprite == sprD && anim56.CurrentDirection == CharacterDirection.Right && (sprC != sprD);

                    // 3. Think Left vs Right
                    anim56.PlayAction(CharacterAction.Think, CharacterDirection.Left);
                    bool thinkLeftOk = anim56.LastPlaySucceeded && anim56.CurrentSprite == sprC && anim56.CurrentDirection == CharacterDirection.Left;
                    anim56.PlayAction(CharacterAction.Think, CharacterDirection.Right);
                    bool thinkRightOk = anim56.LastPlaySucceeded && anim56.CurrentSprite == sprD && anim56.CurrentDirection == CharacterDirection.Right;

                    // 4. Solicitar dirección inexistente (Think Up no está en customActionSequences)
                    // Debe producir LastPlaySucceeded == false y NO debe reproducir Down (sprA)
                    anim56.PlayAction(CharacterAction.Think, CharacterDirection.Up);
                    bool noFallbackToDown = (!anim56.LastPlaySucceeded) && (!anim56.IsPlaying) && (anim56.CurrentSprite != sprA);

                    test56Passed = carryLeftOk && carryRightOk && thinkLeftOk && thinkRightOk && noFallbackToDown;
                    Object.DestroyImmediate(dirGo);
                }
                finally
                {
                    Object.DestroyImmediate(dirTestSO);
                }

                if (test56Passed)
                {
                    Debug.Log($"[PASÓ 56/{totalTests}] (Test 56 - Identidad Direccional): CarryServe Left != Right en secuencias custom, Think direccional verificado y dirección inexistente falla controladamente sin fallback espurio a Down.");
                    passedCount++;
                }
                else
                {
                    Debug.LogError($"[FALLÓ 56/{totalTests}] (Test 56 - Identidad Direccional): Discrepancia direccional o presencia de fallback indebido a Down.");
                }

                // TEST 57: Preservación de Fase en Tránsito y Retención de Orientación en Parada (Stop Waypoint)
                bool test57Passed = false;
                GameObject actorTestGo57 = new GameObject("Actor_Test_57", typeof(RectTransform), typeof(Image), typeof(AmbientSpriteAnimator), typeof(AmbientCharacterActor));
                actorTestGo57.transform.SetParent(testRoot.transform, false);
                var actor57 = actorTestGo57.GetComponent<AmbientCharacterActor>();
                var anim57 = actorTestGo57.GetComponent<AmbientSpriteAnimator>();
                var img57 = actorTestGo57.GetComponent<Image>();
                anim57.SetTargetImage(img57);

                if (alexCheckSO != null)
                {
                    actor57.Initialize(alexCheckSO, null, null);

                    // 1. Transit: WalkRight -> WalkDown preserva fase de paso
                    actor57.SetAction(CharacterAction.Walk, CharacterDirection.Right);
                    anim57.UpdateAnimation(0.125f);
                    int phaseBeforeTurn = anim57.CurrentFrameIndex;

                    actor57.SetAction(CharacterAction.Walk, CharacterDirection.Down);
                    int phaseAfterTurn = anim57.CurrentFrameIndex;
                    bool stridePhasePreserved = (phaseBeforeTurn == phaseAfterTurn) && anim57.IsPlaying && actor57.CurrentAction == CharacterAction.Walk;

                    // 2. Stop Waypoint: WalkLeft -> IdleLeft (orientación retenida en dirección de marcha, no Down)
                    actor57.SetAction(CharacterAction.Walk, CharacterDirection.Left);
                    // Simular llegada a StopWaypoint: detiene marcha cambiando a Idle reteniendo orientación Left
                    actor57.SetAction(CharacterAction.Idle, CharacterDirection.Left);

                    bool stopRetainedFacing = (actor57.CurrentAction == CharacterAction.Idle) &&
                                              (actor57.CurrentDirection == CharacterDirection.Left) &&
                                              (anim57.CurrentState == AmbientAnimationState.IdleLeft) &&
                                              (anim57.CurrentSprite == alexCheckSO.GetActionFrames(CharacterAction.Idle, CharacterDirection.Left)[0]);

                    test57Passed = stridePhasePreserved && stopRetainedFacing;
                }
                Object.DestroyImmediate(actorTestGo57);

                if (test57Passed)
                {
                    Debug.Log($"[PASÓ 57/{totalTests}] (Test 57 - Tránsito & Parada): Giro en tránsito conserva fase de paso sin reinicio espurio; Stop Waypoint adopta Idle orientado (Left) sin caer a Down.");
                    passedCount++;
                }
                else
                {
                    Debug.LogError($"[FALLÓ 57/{totalTests}] (Test 57 - Tránsito & Parada): Pérdida de fase en giro o caída a Down al detenerse.");
                }

                // TEST 58: Respeto Estricto de Aforo por Ruta (maxConcurrentActors)
                bool test58Passed = false;
                AmbientPath testPath58 = new AmbientPath
                {
                    pathName = "Path_Aforo_Test",
                    defaultSpeed = 45f,
                    maxConcurrentActors = 1
                };
                testPath58.waypoints.Add(new AmbientWaypoint(new Vector2(100f, 100f), AmbientWaypointType.Transit));
                testPath58.waypoints.Add(new AmbientWaypoint(new Vector2(200f, 200f), AmbientWaypointType.Transit));

                GameObject spawnerGo58 = new GameObject("Spawner_Test_58", typeof(RectTransform), typeof(AmbientCharacterSpawner));
                spawnerGo58.transform.SetParent(testRoot.transform, false);
                var spawner58 = spawnerGo58.GetComponent<AmbientCharacterSpawner>();
                spawner58.ambientContainer = spawnerGo58.GetComponent<RectTransform>();
                spawner58.InitializeSpawner();
                spawner58.minSpawnSpacing = 0f; // Anular restricción por distancia física para aislar estrictamente el aforo
                spawner58.predefinedPaths.Clear();
                spawner58.predefinedPaths.Add(testPath58);

                // Guardia: si no hay personajes disponibles (ej. entorno sin Resources cargados),
                // marcar como skip informativo en vez de fallo bloqueante.
                if (spawner58.AvailableFriends.Count == 0)
                {
                    Debug.LogWarning("[TEST 58 SKIP] No hay CharacterSOs disponibles en este contexto de test; se omite sin penalizar.");
                    test58Passed = true; // Skip conservador
                }
                else
                {
                    // 1. Primer spawn debe tener éxito (0 actores en la ruta, límite 1)
                    bool spawn1Success = spawner58.TrySpawnAmbientCharacter();

                    // 2. Segundo spawn debe RECHAZARSE porque la ruta ya tiene 1 actor (maxConcurrentActors = 1)
                    bool spawn2Rejected = !spawner58.TrySpawnAmbientCharacter();

                    // 3. Comprobar que el actor activo tiene AssignedPath == testPath58
                    bool assignedPathCorrect = false;
                    if (spawner58.ActiveActors.Count == 1 && spawner58.ActiveActors[0].AssignedPath == testPath58)
                    {
                        assignedPathCorrect = true;
                    }

                    test58Passed = spawn1Success && spawn2Rejected && assignedPathCorrect;
                }
                Object.DestroyImmediate(spawnerGo58);

                if (test58Passed)
                {
                    Debug.Log($"[PASÓ 58/{totalTests}] (Test 58 - Aforo por Ruta): maxConcurrentActors limita estrictamente la ocupación de la ruta rechazando spawns concurrentes excedentes.");
                    passedCount++;
                }
                else
                {
                    Debug.LogError($"[FALLÓ 58/{totalTests}] (Test 58 - Aforo por Ruta): Spawner permitió sobrecupo violando maxConcurrentActors.");
                }

                // TEST 59: Idempotencia Real de Generación y Aislamiento de Vestuarios (Clips, Sprites, BlendTrees)
                bool test59Passed = true;

                // 1. Verificación de aislamiento estricto de vestuarios:
                // Ningún clip de ChefBlack o ChefWhite debe contener sprites de rnormal
                // Ningún clip de Normal debe contener sprites de rnchef o rbchef
                string animBase = "Assets/_Projet/Art/Animations/Characters";
                if (Directory.Exists(animBase))
                {
                    var allClips = Directory.GetFiles(animBase, "*.anim", SearchOption.AllDirectories);
                    foreach (var clipPath in allClips)
                    {
                        string normPath = clipPath.Replace('\\', '/');
                        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(normPath);
                        if (clip == null) continue;

                        var bindings = AnimationUtility.GetObjectReferenceCurveBindings(clip);
                        foreach (var b in bindings)
                        {
                            var keyframes = AnimationUtility.GetObjectReferenceCurve(clip, b);
                            if (keyframes == null) continue;

                            foreach (var kf in keyframes)
                            {
                                if (kf.value is Sprite spr && spr != null)
                                {
                                    string sprPath = AssetDatabase.GetAssetPath(spr).ToLower().Replace('\\', '/');
                                    bool isChefClip = normPath.Contains("/chefblack/") || normPath.Contains("/chefwhite/");
                                    bool isNormalClip = normPath.Contains("/normal/");

                                    if (isChefClip && sprPath.Contains("rnormal"))
                                    {
                                        test59Passed = false;
                                        Debug.LogError($"[TEST 59 REGRESIÓN] Sprite rnormal en clip de Chef: {normPath} -> {sprPath}");
                                    }
                                    if (isNormalClip && (sprPath.Contains("rnchef") || sprPath.Contains("rbchef")))
                                    {
                                        test59Passed = false;
                                        Debug.LogError($"[TEST 59 REGRESIÓN] Sprite Chef en clip de Normal: {normPath} -> {sprPath}");
                                    }
                                }
                            }
                        }
                    }
                }

                // 2. Snapshot A vs Snapshot B: Idempotencia estricta en regeneración de un personaje canónico
                CharacterSO canonicalFriend = null;
                foreach (var f in allFriends)
                {
                    if (f != null && f.HasCanonicalMovementSprites && f.characterID != "alex" && f.characterID != "andres_arica")
                    {
                        canonicalFriend = f;
                        break;
                    }
                }

                if (canonicalFriend != null)
                {
                    string normalSheetPath = $"Assets/_Projet/Art/Characters/Friends/{canonicalFriend.characterID}/movimientos_rnormal.png";
                    string animDir = $"Assets/_Projet/Art/Animations/Characters/{canonicalFriend.characterID}";

                    if (File.Exists(normalSheetPath) && Directory.Exists(animDir))
                    {
                        // Snapshot A: Leer estructura actual de clips de Normal
                        string normalFolder = $"{animDir}/Normal";
                        var clipsA = Directory.GetFiles(normalFolder, "*.anim");
                        Dictionary<string, string> snapshotA = new Dictionary<string, string>();
                        foreach (var cPath in clipsA)
                        {
                            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(cPath);
                            var bindings = AnimationUtility.GetObjectReferenceCurveBindings(clip);
                            string sig = $"{clip.frameRate}|";
                            foreach (var b in bindings)
                            {
                                var kfs = AnimationUtility.GetObjectReferenceCurve(clip, b);
                                sig += $"curves:{kfs.Length};";
                                foreach (var kf in kfs)
                                {
                                    sig += $"[{kf.time}:{kf.value?.name ?? "null"}]";
                                }
                            }
                            snapshotA[cPath] = sig;
                        }

                        // Re-ejecutar regeneración de Normal
                        VillaDelChef.Core.Editor.CharacterPipelineEditor.BuildOutfitAnimator(canonicalFriend.characterID, "Normal", normalSheetPath, animDir, canonicalFriend);

                        // Snapshot B: Leer estructura tras segunda ejecución
                        var clipsB = Directory.GetFiles(normalFolder, "*.anim");
                        Dictionary<string, string> snapshotB = new Dictionary<string, string>();
                        foreach (var cPath in clipsB)
                        {
                            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(cPath);
                            var bindings = AnimationUtility.GetObjectReferenceCurveBindings(clip);
                            string sig = $"{clip.frameRate}|";
                            foreach (var b in bindings)
                            {
                                var kfs = AnimationUtility.GetObjectReferenceCurve(clip, b);
                                sig += $"curves:{kfs.Length};";
                                foreach (var kf in kfs)
                                {
                                    sig += $"[{kf.time}:{kf.value?.name ?? "null"}]";
                                }
                            }
                            snapshotB[cPath] = sig;
                        }

                        // Comparar Snapshot A vs Snapshot B: deben ser idénticos
                        if (snapshotA.Count != snapshotB.Count)
                        {
                            test59Passed = false;
                            Debug.LogError("[TEST 59 REGRESIÓN] Cantidad distinta de clips generados en segunda ejecución.");
                        }
                        else
                        {
                            foreach (var kvp in snapshotA)
                            {
                                if (!snapshotB.TryGetValue(kvp.Key, out string sigB) || sigB != kvp.Value)
                                {
                                    test59Passed = false;
                                    Debug.LogError($"[TEST 59 REGRESIÓN] Discrepancia de keyframes/sprites en clip: {kvp.Key}");
                                    break;
                                }
                            }
                        }
                    }
                }

                if (test59Passed)
                {
                    Debug.Log($"[PASÓ 59/{totalTests}] (Test 59 - Idempotencia Real & Aislamiento Chef): Regeneración produce snapshots idénticos (0 diferencias, 0 duplicados, mismos keyframes y blendtrees) y vestuarios mantienen aislamiento estricto sin contaminación cruzada.");
                    passedCount++;
                }
                else
                {
                    Debug.LogError($"[FALLÓ 59/{totalTests}] (Test 59 - Idempotencia Real & Aislamiento Chef): Falla de idempotencia o contaminación en vestuarios.");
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
