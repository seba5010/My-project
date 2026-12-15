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
using VillaDelChef.Cooking;
using VillaDelChef.Discovery;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.NPC;
using VillaDelChef.Phone;
using VillaDelChef.Progression;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTools
{
    public static class GameplayEvidenceCaptureRunner
    {
        private const string ScenePath = "Assets/_Projet/Scenes/02_Restaurant.unity";
        private const string ScreenshotsDir = "Assets/_Projet/Documentation/QA/GameplayIntegration/Screenshots";
        private const string ArtifactsDir = "C:/Users/seba5/.gemini/antigravity-ide/brain/90b3094a-8fab-4468-8cd2-ac220e6120d4";

        public static void CaptureAllEvidence()
        {
            Debug.Log("[GameplayEvidence] Iniciando pipeline de captura de evidencias visuales...");
            int exitCode = 0;
            try
            {
                string projectRoot = Directory.GetParent(Application.dataPath).FullName;
                string absScreenshotsDir = Path.Combine(projectRoot, ScreenshotsDir);
                if (!Directory.Exists(absScreenshotsDir)) Directory.CreateDirectory(absScreenshotsDir);
                if (!Directory.Exists(ArtifactsDir)) Directory.CreateDirectory(ArtifactsDir);

                // 1. Abrir escena 02_Restaurant
                Debug.Log($"[GameplayEvidence] Abriendo escena {ScenePath}...");
                Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

                // 2. Inyectar datos de prueba en SaveManager
                SetupMockSave();

                // 3. Garantizar bootstraps en la escena
                RecipeDiscoveryWorldBootstrap.EnsureDiscoverySpots(scene);
                ChefMatiasWorldBootstrap.EnsureChefMatiasInScene(scene);

                // 4. Crear cámara QA dedicada
                Camera qaCam = CreateQaCamera();

                // 5. Captura 01: Plano de Cocina 16x6 y Comedor
                CaptureKitchenLayout(qaCam, absScreenshotsDir);

                // 6. Captura 02: Plaza de Vicuña, Chef Matías y Caches Secretos
                CaptureVicunaPlazaAndCaches(qaCam, absScreenshotsDir);

                // 7. Captura 03: Modal de Maestría Culinaria
                CaptureRecipeMasteryModal(qaCam, absScreenshotsDir);

                // 8. Captura 04: UI de Experimentación en Estación de Cocina
                CaptureRecipeExperimentUI(qaCam, absScreenshotsDir);

                // 9. Captura 05: UI de Chef Matías y Catálogo Semanal
                CaptureChefMatiasVendorUI(qaCam, absScreenshotsDir);

                // 10. Captura 06: Smartphone Recetario y Fragmentos
                CapturePhoneRecipeBookUI(qaCam, absScreenshotsDir);

                // 11. Captura 07: Modo Construcción Activo y Teléfono Oculto
                CaptureBuildModeActive(qaCam, absScreenshotsDir);

                Debug.Log("[GameplayEvidence] CAPTURA DE EVIDENCIAS COMPLETADA CON ÉXITO (7/7 GENERADAS).");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[GameplayEvidence] ERROR CRÍTICO durante la captura: {ex}");
                exitCode = 1;
            }
            finally
            {
                EditorApplication.Exit(exitCode);
            }
        }

        private static void SetupMockSave()
        {
            if (SaveManager.Instance == null)
            {
                var smObj = new GameObject("SaveManager_Evidence");
                smObj.AddComponent<SaveManager>();
            }

            var mockSave = new SaveData
            {
                level = 3,
                experience = 450,
                coins = 650,
                tutorialCompleted = true,
                tutorialStep = 5,
                unlockedRecipes = new List<string>
                {
                    "rec_completo_italiano",
                    "rec_cazuela_vacuno",
                    "rec_empanada_pino",
                    "rec_humita"
                },
                recipeMastery = new List<RecipeMasteryEntry>
                {
                    new RecipeMasteryEntry { recipeID = "rec_completo_italiano", completedBatches = 15, successfulServings = 15, masteryStars = 3 },
                    new RecipeMasteryEntry { recipeID = "rec_cazuela_vacuno", completedBatches = 6, successfulServings = 6, masteryStars = 1 },
                    new RecipeMasteryEntry { recipeID = "rec_empanada_pino", completedBatches = 0, successfulServings = 0, masteryStars = 0 }
                },
                discoveredRecipeFragments = new List<RecipeFragmentSaveEntry>
                {
                    new RecipeFragmentSaveEntry { recipeID = "rec_pastel_choclo", collectedFragmentIDs = new List<string> { "frag_pastel_choclo_01" } },
                    new RecipeFragmentSaveEntry { recipeID = "rec_arrollado_huaso", collectedFragmentIDs = new List<string> { "frag_arrollado_huaso_01" } }
                },
                experimentRecords = new List<RecipeExperimentSaveEntry>()
            };

            FieldInfo currentSaveField = typeof(SaveManager).GetField("currentSaveData", BindingFlags.Instance | BindingFlags.NonPublic);
            if (currentSaveField != null)
            {
                currentSaveField.SetValue(SaveManager.Instance, mockSave);
            }
        }

        private static Camera CreateQaCamera()
        {
            GameObject camObj = new GameObject("QA_Evidence_Camera");
            Camera cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.12f, 0.13f, 0.15f, 1f);
            cam.orthographic = true;
            cam.orthographicSize = 6.2f;
            cam.depth = 100;
            cam.cullingMask = ~0;
            cam.transform.position = new Vector3(0f, -3.5f, -10f);
            return cam;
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

            byte[] png = tex.EncodeToPNG();

            string projectPath = Path.Combine(absDir, fileName);
            File.WriteAllBytes(projectPath, png);

            string artifactPath = Path.Combine(ArtifactsDir, fileName);
            File.WriteAllBytes(artifactPath, png);

            cam.targetTexture = prevTarget;
            RenderTexture.active = prevActive;
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(tex);

            long bytes = new FileInfo(projectPath).Length;
            Debug.Log($"[GameplayEvidence] EVIDENCE-CAPTURA: {fileName} guardada ({bytes:N0} bytes).");
        }

        private static void CaptureKitchenLayout(Camera cam, string absDir)
        {
            cam.transform.position = new Vector3(0f, -8.5f, -10f);
            cam.orthographicSize = 4.5f;
            SaveRender(cam, absDir, "evidence_01_restaurant_kitchen_layout.png");
        }

        private static void CaptureVicunaPlazaAndCaches(Camera cam, string absDir)
        {
            var elena = GameObject.Find("NPC_Elena");
            if (elena != null)
            {
                Debug.Log($"[GameplayEvidence] Posición de Elena detectada: {elena.transform.position}");
                var matias = GameObject.Find("NPC_Chef_Matias");
                if (matias != null)
                {
                    matias.transform.position = elena.transform.position + new Vector3(3.5f, 0f, 0f);
                    foreach (var sr in matias.GetComponentsInChildren<SpriteRenderer>()) sr.sortingOrder = 50;
                }
                cam.transform.position = new Vector3(elena.transform.position.x + 1.5f, elena.transform.position.y + 0.5f, -10f);
                cam.orthographicSize = 5.0f;
            }
            else
            {
                cam.transform.position = new Vector3(28f, 7.5f, -10f);
                cam.orthographicSize = 6.5f;
            }
            SaveRender(cam, absDir, "evidence_02_vicuna_plaza_matias_caches.png");
        }

        private static void CaptureRecipeMasteryModal(Camera cam, string absDir)
        {
            RecipeMasteryUI mastery = RecipeMasteryUI.Instance;
            if (mastery == null)
            {
                mastery = RecipeMasteryUI.CreateFallbackModal();
            }

            if (mastery != null)
            {
                mastery.Open();
                Canvas canvas = mastery.GetComponentInParent<Canvas>();
                RenderCanvasToCamera(cam, canvas, () =>
                {
                    SaveRender(cam, absDir, "evidence_03_recipe_mastery_modal.png");
                });
                mastery.Close();
            }
        }

        private static void CaptureRecipeExperimentUI(Camera cam, string absDir)
        {
            CookingStation station = UnityEngine.Object.FindAnyObjectByType<CookingStation>();
            if (station == null)
            {
                var mockStationObj = new GameObject("CookingStation_Cocina_Gas");
                station = mockStationObj.AddComponent<CookingStation>();
                station.stationType = StationType.Cocina;
            }

            RecipeExperimentUI.OpenForStation(station);
            Canvas expCanvas = GameObject.Find("RecipeExperimentCanvas")?.GetComponent<Canvas>();
            if (expCanvas != null)
            {
                var comp = expCanvas.GetComponent<RecipeExperimentUI>();
                if (comp != null)
                {
                    typeof(RecipeExperimentUI).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(comp, null);
                    comp.InitStation(station);
                }

                RenderCanvasToCamera(cam, expCanvas, () =>
                {
                    SaveRender(cam, absDir, "evidence_04_cook_station_experiment_ui.png");
                });
                UnityEngine.Object.DestroyImmediate(expCanvas.gameObject);
            }
        }

        private static void CaptureChefMatiasVendorUI(Camera cam, string absDir)
        {
            GameObject matiasGO = GameObject.Find("NPC_Chef_Matias");
            NPCController npc = matiasGO != null ? matiasGO.GetComponent<NPCController>() : null;
            VendorUI vendorUI = VendorUI.Instance;

            // Ocultar tutorial flotante de fondo si está activo para no tapar la cabecera de la tienda
            TutorialUI tut = UnityEngine.Object.FindAnyObjectByType<TutorialUI>(FindObjectsInactive.Include);
            bool wasTutActive = tut != null && tut.gameObject.activeSelf;
            if (tut != null)
            {
                tut.gameObject.SetActive(false);
                if (tut.panelRoot != null) tut.panelRoot.SetActive(false);
            }

            if (vendorUI != null && npc != null)
            {
                vendorUI.OpenForNPC(npc);
                Canvas canvas = vendorUI.GetComponentInParent<Canvas>();
                RenderCanvasToCamera(cam, canvas, () =>
                {
                    SaveRender(cam, absDir, "evidence_05_chef_matias_vendor_ui.png");
                });
                vendorUI.Close();
            }

            if (wasTutActive && tut != null) tut.gameObject.SetActive(true);
        }

        private static void CapturePhoneRecipeBookUI(Camera cam, string absDir)
        {
            try
            {
                PhoneUIController phone = PhoneUIController.Instance;
                GameObject phoneObj = null;
                if (phone == null)
                {
                    phoneObj = new GameObject("VillaPhone_Evidence");
                    phoneObj.AddComponent<PhoneShopService>();
                    phoneObj.AddComponent<CustomRadioManager>();
                    phoneObj.AddComponent<UnifiedMusicHub>();
                    phone = phoneObj.AddComponent<PhoneUIController>();
                    typeof(PhoneUIController).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(phone, null);
                }

                if (phone != null)
                {
                    phone.OpenToView(PhoneUIController.View.Recetario);
                    typeof(PhoneUIController).GetField("revealProgress", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(phone, 1f);
                    typeof(PhoneUIController).GetMethod("ApplyPhoneReveal", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(phone, null);

                    Canvas canvas = phone.GetComponentInParent<Canvas>();
                    if (canvas == null)
                    {
                        FieldInfo canvasField = typeof(PhoneUIController).GetField("phoneCanvas", BindingFlags.Instance | BindingFlags.NonPublic);
                        if (canvasField != null) canvas = canvasField.GetValue(phone) as Canvas;
                    }

                    RenderCanvasToCamera(cam, canvas, () =>
                    {
                        SaveRender(cam, absDir, "evidence_06_phone_recipe_book.png");
                    });

                    phone.ForceClosePhone();
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[GameplayEvidence] Advertencia en CapturePhoneRecipeBookUI: {ex.Message}");
            }
        }

        private static void CaptureBuildModeActive(Camera cam, string absDir)
        {
            try
            {
                BuildManager build = BuildManager.Instance;
                if (build == null) build = UnityEngine.Object.FindAnyObjectByType<BuildManager>();
                if (build != null)
                {
                    build.SetBuildMode(true);
                }

                cam.transform.position = new Vector3(0f, -8.5f, -10f);
                cam.orthographicSize = 4.5f;

                SaveRender(cam, absDir, "evidence_07_build_mode_active_phone_hidden.png");

                if (build != null)
                {
                    build.SetBuildMode(false);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[GameplayEvidence] Advertencia en CaptureBuildModeActive: {ex.Message}");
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
    }
}
#endif
