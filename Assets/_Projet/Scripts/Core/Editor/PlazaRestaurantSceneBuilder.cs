using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using VillaDelChef.URBAN;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Inventory;
using VillaDelChef.Save;
using VillaDelChef.PlayerInput;
using VillaDelChef.Managers;

namespace VillaDelChef.EditorTools
{
    /// <summary>
    /// Editor tool to create the dedicated Plaza + Restaurant scene (02_Restaurant_Plaza)
    /// with VicunaCityWorldManager in plazaOnly mode.
    /// </summary>
    public static class PlazaRestaurantSceneBuilder
    {
        private const string ScenePath = "Assets/_Projet/Scenes/02_Restaurant_Plaza.unity";
        private const string RestaurantScenePath = "Assets/_Projet/Scenes/02_Restaurant.unity";

        [MenuItem("Tools/Villa del Chef/Urbanismo/Crear Escena Plaza + Restaurante (02_Restaurant_Plaza)", false, 210)]
        public static void CreatePlazaRestaurantScene()
        {
            // 1. Crear nueva escena
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = "02_Restaurant_Plaza";

            // 2. Configurar cámara principal
            SetupMainCamera();

            // 3. Crear City World Manager - CIUDAD COMPLETA (plazaOnly = false)
            var cityRoot = new GameObject("[City_Vicuna_World]");
            var cityManager = cityRoot.AddComponent<VicunaCityWorldManager>();
            cityManager.plazaOnly = false;  // CIUDAD COMPLETA
            cityManager.buildOnStart = true;
            cityManager.plazaCenterGrid = new Vector2Int(42, 14);
            cityManager.plazaSize = new Vector2Int(28, 28);
            cityManager.gridUnit = 1f;
            cityManager.build45POIMap = false; // Expansión 45 POI para futura versión
            
            // Asignar memorial de la plaza (pileta con rostro de Mistral)
            var memorialSprite = Resources.Load<Sprite>("Decorations/decor_pileta_mistral") 
                                ?? Resources.Load<Sprite>("Decorations/decor_monumento_mistral");
            if (memorialSprite != null)
            {
                cityManager.memorialPlazaOverride = memorialSprite;
                Debug.Log("[PlazaRestaurantSceneBuilder] Memorial de plaza asignado: " + memorialSprite.name);
            }
            else
            {
                Debug.LogWarning("[PlazaRestaurantSceneBuilder] No se encontró sprite de memorial en Resources/Decorations/");
            }

            // 4. Crear managers básicos del restaurante
            CreateCoreManagers();

            // 5. Construir la plaza (se ejecuta en Awake por buildOnStart)
            cityManager.BuildOrRebuildCity(true);

            // 6. Configurar iluminación
            SetupLighting();

            // 7. Guardar escena
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"<color=#27AE60><b>[PlazaRestaurantSceneBuilder]</b></color> Escena Plaza + Restaurante creada en {ScenePath}");
        }

        private static void SetupMainCamera()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var camGO = new GameObject("Main Camera");
                cam = camGO.AddComponent<Camera>();
                cam.tag = "MainCamera";
            }

            cam.orthographic = true;
            cam.orthographicSize = 14f;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            cam.backgroundColor = new Color(0.12f, 0.10f, 0.08f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.depth = 0f;

            // CameraController2D
            var camController = cam.gameObject.AddComponent<VillaDelChef.PlayerInput.CameraController2D>();
            camController.targetCamera = cam;
            camController.panDamping = 10f;
            camController.zoomSpeed = 0.1f;
            camController.minZoom = 4f;
            camController.maxZoom = 22f;

            // TouchInputManager
            if (Object.FindAnyObjectByType<VillaDelChef.PlayerInput.TouchInputManager>() == null)
            {
                var inputGO = new GameObject("TouchInputManager");
                inputGO.AddComponent<VillaDelChef.PlayerInput.TouchInputManager>();
            }
        }

        private static void CreateCoreManagers()
        {
            // EconomyManager
            if (Object.FindAnyObjectByType<EconomyManager>() == null)
            {
                var ecoGO = new GameObject("EconomyManager");
                ecoGO.AddComponent<EconomyManager>();
            }

            // InventoryManager
            if (Object.FindAnyObjectByType<InventoryManager>() == null)
            {
                var invGO = new GameObject("InventoryManager");
                invGO.AddComponent<InventoryManager>();
            }

            // SaveManager
            if (Object.FindAnyObjectByType<SaveManager>() == null)
            {
                var saveGO = new GameObject("SaveManager");
                saveGO.AddComponent<SaveManager>();
            }

            // RestaurantOperatingManager
            if (Object.FindAnyObjectByType<VillaDelChef.Managers.RestaurantOperatingManager>() == null)
            {
                var ropGO = new GameObject("RestaurantOperatingManager");
                ropGO.AddComponent<VillaDelChef.Managers.RestaurantOperatingManager>();
            }

            // FrenzyManager
            if (Object.FindAnyObjectByType<VillaDelChef.Managers.FrenzyManager>() == null)
            {
                var fzGO = new GameObject("FrenzyManager");
                fzGO.AddComponent<VillaDelChef.Managers.FrenzyManager>();
            }

            // FrenzyUI
            if (Object.FindAnyObjectByType<VillaDelChef.UI.FrenzyUI>() == null)
            {
                var fzUIGO = new GameObject("FrenzyUI");
                fzUIGO.AddComponent<VillaDelChef.UI.FrenzyUI>();
            }

            // CustomerManager
            if (Object.FindAnyObjectByType<VillaDelChef.Managers.CustomerManager>() == null)
            {
                var cmGO = new GameObject("CustomerManager");
                cmGO.AddComponent<VillaDelChef.Managers.CustomerManager>();
            }

            // WorkerManager
            if (Object.FindAnyObjectByType<VillaDelChef.Managers.WorkerManager>() == null)
            {
                var wmGO = new GameObject("WorkerManager");
                wmGO.AddComponent<VillaDelChef.Managers.WorkerManager>();
            }

            // RecipeManager
            if (Object.FindAnyObjectByType<VillaDelChef.Managers.RecipeManager>() == null)
            {
                var rmGO = new GameObject("RecipeManager");
                rmGO.AddComponent<VillaDelChef.Managers.RecipeManager>();
            }

            // GridManager
            if (Object.FindAnyObjectByType<VillaDelChef.Building.GridManager>() == null)
            {
                var gmGO = new GameObject("GridManager");
                var gm = gmGO.AddComponent<VillaDelChef.Building.GridManager>();
                gm.gridWidth = 64;
                gm.gridHeight = 48;
                gm.gridOrigin = new Vector2(-32f, -24f);
            }

            // BuildManager
            if (Object.FindAnyObjectByType<VillaDelChef.Building.BuildManager>() == null)
            {
                var bmGO = new GameObject("BuildManager");
                bmGO.AddComponent<VillaDelChef.Building.BuildManager>();
            }

            // AudioManager
            if (Object.FindAnyObjectByType<VillaDelChef.Managers.AudioManager>() == null)
            {
                var amGO = new GameObject("AudioManager");
                amGO.AddComponent<VillaDelChef.Managers.AudioManager>();
            }

            // QuestManager
            if (Object.FindAnyObjectByType<VillaDelChef.Managers.QuestManager>() == null)
            {
                var qmGO = new GameObject("QuestManager");
                qmGO.AddComponent<VillaDelChef.Managers.QuestManager>();
            }

            // RestaurantBootstrap (para asegurar managers faltantes)
            if (Object.FindAnyObjectByType<VillaDelChef.Core.RestaurantBootstrap>() == null)
            {
                var rbGO = new GameObject("RestaurantBootstrap");
                rbGO.AddComponent<VillaDelChef.Core.RestaurantBootstrap>();
            }
        }

        private static void SetupLighting()
        {
            // Luz direccional principal (sol)
            var sunGO = new GameObject("Sun_DirectionalLight");
            var sun = sunGO.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            sun.intensity = 1.2f;
            sun.color = new Color(1f, 0.96f, 0.88f);
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.6f;

            // Luz ambiental
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.45f, 0.5f, 0.6f);
            RenderSettings.ambientEquatorColor = new Color(0.35f, 0.4f, 0.45f);
            RenderSettings.ambientGroundColor = new Color(0.25f, 0.2f, 0.2f);
            RenderSettings.ambientIntensity = 0.8f;

            // Skybox procedural simple
            RenderSettings.skybox = null;
            RenderSettings.fog = false;
        }
    }
}