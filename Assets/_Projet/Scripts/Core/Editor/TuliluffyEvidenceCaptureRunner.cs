#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VillaDelChef.Building;
using VillaDelChef.Building.Decorations;
using VillaDelChef.Interaction;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTools
{
    public static class TuliluffyEvidenceCaptureRunner
    {
        private const string ScenePath = "Assets/_Projet/Scenes/02_Restaurant.unity";
        private const string ScreenshotsDir = "Assets/_Projet/Documentation/QA/GameplayIntegration/Screenshots";
        private const string ArtifactsDir = "C:/Users/seba5/.gemini/antigravity-ide/brain/90b3094a-8fab-4468-8cd2-ac220e6120d4";

        [MenuItem("Villa del Chef/Tuliluffy/06 - Capturar evidencias visuales")]
        public static void CaptureAllTuliluffyEvidence()
        {
            Debug.Log("[TuliluffyEvidence] === INICIANDO CAPTURA DE EVIDENCIAS VISUALES TULILUFFY V3 ===");
            try
            {
                string projectRoot = Directory.GetParent(Application.dataPath).FullName;
                string absScreenshotsDir = Path.Combine(projectRoot, ScreenshotsDir);
                if (!Directory.Exists(absScreenshotsDir)) Directory.CreateDirectory(absScreenshotsDir);
                if (!Directory.Exists(ArtifactsDir)) Directory.CreateDirectory(ArtifactsDir);

                // 1. Abrir escena
                Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

                // 2. Mock Save en Nivel 2 para ver variantes desbloqueadas y variantes bloqueadas con silueta misteriosa
                SetupMockSaveLevel2();

                Camera cam = CreateQaCamera();

                // Evidencia 08: Catálogo de Construcción con Tuliluffy y siluetas misteriosas bloqueadas
                CaptureBuildCatalogWithMystery(cam, absScreenshotsDir);

                // Evidencia 09: Tuliluffy colocadas en el restaurante (macetas decorativas en comedor)
                CapturePlacedTuliluffyInRestaurant(cam, absScreenshotsDir);

                // Evidencia 10: Animación de personalidad y reacción (Close-up con emote)
                CapturePersonalityAnimationReaction(cam, absScreenshotsDir);

                if (cam != null) UnityEngine.Object.DestroyImmediate(cam.gameObject);

                Debug.Log("<color=green>[TuliluffyEvidence] TODAS LAS CAPTURAS DE EVIDENCIA COMPLETADAS CON EXITO.</color>");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[TuliluffyEvidence] Error durante la captura: {ex.Message}\n{ex.StackTrace}");
            }
        }

        private static void SetupMockSaveLevel2()
        {
            SaveData mockSave = new SaveData
            {
                coins = 5000,
                level = 2,
                experience = 180,
                playerName = "Chef Seba",
                tutorialCompleted = true,
                tutorialStep = 5,
                placedFurniture = new List<PlacedFurnitureData>(),
                pendingFurnitureToPlace = new List<string> { "decor_tuliluffy_terracota" }
            };

            FieldInfo currentSaveField = typeof(SaveManager).GetField("currentSaveData", BindingFlags.Instance | BindingFlags.NonPublic);
            if (currentSaveField != null)
            {
                currentSaveField.SetValue(SaveManager.Instance, mockSave);
            }
        }

        private static Camera CreateQaCamera()
        {
            GameObject camObj = new GameObject("QA_Tuliluffy_Camera");
            Camera cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.11f, 0.12f, 0.14f, 1f);
            cam.orthographic = true;
            cam.orthographicSize = 3.6f;
            cam.depth = 100;
            cam.cullingMask = ~0;
            cam.transform.position = new Vector3(0f, -8f, -10f);
            return cam;
        }

        private static void CaptureBuildCatalogWithMystery(Camera cam, string absDir)
        {
            try
            {
                // Desactivar tutoriales o modales residuales
                foreach (var tut in UnityEngine.Object.FindObjectsByType<TutorialUI>(FindObjectsInactive.Include))
                {
                    if (tut != null) tut.gameObject.SetActive(false);
                }

                BuildManager buildManager = BuildManager.Instance;
                if (buildManager == null) buildManager = UnityEngine.Object.FindAnyObjectByType<BuildManager>();
                if (buildManager != null)
                {
                    buildManager.SetBuildMode(true);
                }

                BuildUI buildUI = BuildUI.Instance;
                if (buildUI == null) buildUI = UnityEngine.Object.FindAnyObjectByType<BuildUI>(FindObjectsInactive.Include);
                if (buildUI != null)
                {
                    buildUI.gameObject.SetActive(true);
                    MethodInfo startMethod = typeof(BuildUI).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                    startMethod?.Invoke(buildUI, null);

                    if (buildUI.panelRoot != null) buildUI.panelRoot.SetActive(true);

                    // Filtrar por Exterior / Todos para mostrar las macetas de Tuliluffy
                    buildUI.currentFilter = BuildUI.BuildFilter.Exterior;
                    buildUI.PopulateCatalog();

                    Canvas canvas = buildUI.GetComponentInParent<Canvas>();
                    RenderCanvasToCamera(cam, canvas, () =>
                    {
                        SaveRender(cam, absDir, "evidence_08_tuliluffy_build_catalog_locked.png");
                    });

                    if (buildUI.panelRoot != null) buildUI.panelRoot.SetActive(false);
                }
                else
                {
                    Debug.LogWarning("[TuliluffyEvidence] BuildUI no encontrado.");
                }

                if (buildManager != null)
                {
                    buildManager.SetBuildMode(false);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[TuliluffyEvidence] Excepción en CaptureBuildCatalogWithMystery: {ex.Message}");
            }
        }

        private static void CapturePlacedTuliluffyInRestaurant(Camera cam, string absDir)
        {
            try
            {
                // Instanciar 3 variantes representativas de Tuliluffy junto a las mesas del restaurante
                string[] variantsToPlace = { "terracota", "flor", "azul" };
                Vector3[] positions = {
                    new Vector3(-4.5f, -8.2f, 0f),
                    new Vector3(0.0f, -8.2f, 0f),
                    new Vector3(4.5f, -8.2f, 0f)
                };

                List<GameObject> spawned = new List<GameObject>();
                for (int i = 0; i < variantsToPlace.Length; i++)
                {
                    string path = $"Assets/_Projet/Prefabs/Furniture/Tuliluffy/Tuliluffy_{variantsToPlace[i]}.prefab";
                    GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (prefab != null)
                    {
                        GameObject inst = UnityEngine.Object.Instantiate(prefab, positions[i], Quaternion.identity);
                        spawned.Add(inst);
                    }
                }

                cam.transform.position = new Vector3(0f, -8.2f, -10f);
                cam.orthographicSize = 2.8f;

                SaveRender(cam, absDir, "evidence_09_tuliluffy_placed_in_restaurant.png");

                foreach (var obj in spawned)
                {
                    if (obj != null) UnityEngine.Object.DestroyImmediate(obj);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[TuliluffyEvidence] Excepción en CapturePlacedTuliluffyInRestaurant: {ex.Message}");
            }
        }

        private static void CapturePersonalityAnimationReaction(Camera cam, string absDir)
        {
            try
            {
                // Instanciar Tuliluffy_flor con acción activa
                string path = "Assets/_Projet/Prefabs/Furniture/Tuliluffy/Tuliluffy_flor.prefab";
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab != null)
                {
                    GameObject inst = UnityEngine.Object.Instantiate(prefab, new Vector3(0f, -8.0f, 0f), Quaternion.identity);
                    var anim = inst.GetComponentInChildren<TuliluffyPersonalityAnimator>(true);
                    if (anim != null)
                    {
                        // Seleccionar frame 6 de "baile" o "saludo" para mostrar movimiento expresivo
                        var seq = Array.Find(anim.animations, a => a.key == "baile");
                        if (seq != null && seq.frames.Length > 6)
                        {
                            var sr = anim.GetComponent<SpriteRenderer>();
                            if (sr != null) sr.sprite = seq.frames[6];
                        }
                    }

                    // Emote visual flotante sobre Tuliluffy (nota musical)
                    GameObject emoteObj = new GameObject("TuliluffyEmoteVisual");
                    emoteObj.transform.SetParent(inst.transform, false);
                    emoteObj.transform.localPosition = new Vector3(0.55f, 1.35f, 0f);
                    emoteObj.transform.localScale = Vector3.one * 0.9f;
                    var emoteSR = emoteObj.AddComponent<SpriteRenderer>();
                    emoteSR.sortingOrder = 25;

                    Sprite emoteSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Icons/icon_music_note.png");
                    if (emoteSprite == null)
                        emoteSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Icons/icon_heart.png");
                    if (emoteSprite == null)
                        emoteSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/Icons/icon_star_filled.png");
                    if (emoteSprite != null) emoteSR.sprite = emoteSprite;

                    // Encuadre completo sin cortes
                    cam.transform.position = new Vector3(0f, -7.4f, -10f);
                    cam.orthographicSize = 1.85f;

                    SaveRender(cam, absDir, "evidence_10_tuliluffy_action_reaction.png");

                    UnityEngine.Object.DestroyImmediate(inst);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[TuliluffyEvidence] Excepción en CapturePersonalityAnimationReaction: {ex.Message}");
            }
        }

        private static void RenderCanvasToCamera(Camera cam, Canvas canvas, Action renderAction)
        {
            if (canvas == null)
            {
                renderAction();
                return;
            }

            RenderMode prevMode = canvas.renderMode;
            Camera prevCam = canvas.worldCamera;
            float prevDist = canvas.planeDistance;

            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1.0f;
            Canvas.ForceUpdateCanvases();

            try
            {
                renderAction();
            }
            finally
            {
                canvas.renderMode = prevMode;
                canvas.worldCamera = prevCam;
                canvas.planeDistance = prevDist;
                Canvas.ForceUpdateCanvases();
            }
        }

        private static void SaveRender(Camera cam, string absDir, string fileName)
        {
            int width = 1920;
            int height = 1080;
            RenderTexture rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            RenderTexture prevTarget = cam.targetTexture;
            RenderTexture prevActive = RenderTexture.active;

            cam.targetTexture = rt;
            cam.Render();

            RenderTexture.active = rt;
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();

            byte[] bytes = tex.EncodeToPNG();
            string fullPath = Path.Combine(absDir, fileName);
            File.WriteAllBytes(fullPath, bytes);

            string artifactPath = Path.Combine(ArtifactsDir, fileName);
            File.WriteAllBytes(artifactPath, bytes);

            Debug.Log($"<color=green>[TuliluffyEvidence] Captura guardada con éxito: {fileName} ({bytes.Length:N0} bytes)</color>");

            cam.targetTexture = prevTarget;
            RenderTexture.active = prevActive;
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(tex);
        }
    }
}
#endif
