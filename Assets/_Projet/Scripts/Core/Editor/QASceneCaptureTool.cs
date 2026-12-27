#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Discovery;

namespace VillaDelChef.EditorTools
{
    /// <summary>
    /// Capturas QA para el propietario (L6-07): renderiza zonas de la escena a PNG en Reports/QA_Capturas.
    /// Solo lectura: abre la escena, crea una cámara temporal, renderiza y no guarda la escena.
    /// Requiere ejecutar Unity sin -nographics.
    /// </summary>
    public static class QASceneCaptureTool
    {
        private const string OutDir = "Reports/QA_Capturas";

        [MenuItem("Tools/Villa del Chef/QA/Capturas Dueño")]
        public static void CaptureOwnerShots()
        {
            Directory.CreateDirectory(OutDir);

            // 1. Escena interior del restaurante (02_Restaurant.unity)
            EditorSceneManager.OpenScene("Assets/_Projet/Scenes/02_Restaurant.unity", OpenSceneMode.Single);
            Shot("03_cocina", new Vector3(0f, -8.5f, 0f), 4.5f);
            Shot("04_comedor_cocina", new Vector3(0f, -4f, 0f), 9f);

            // QA_CAPTURAS: áreas del restaurante que 03/04 no encuadraban (nombres 12-15,
            // las capturas existentes no cambian ni se renumeran).
            // 12: Entrance_DoubleDoors en (0, 4.75) y la fila superior del comedor completa.
            Shot("12_entrada_comedor_norte", new Vector3(0f, 3f, 0f), 4.5f);
            // 13: las 4 salas de expansión alrededor del edificio, bloqueadas y con sus carteles
            // (Huerto -8.5,-0.5 · Terraza -5.5,5 · Taller 8.5,1.25 · Mercado 8.5,-4.2).
            Shot("13_salas_expansion_bloqueadas", new Vector3(0f, 0.5f, 0f), 8f);
            // 14: cocina 16x6 completa, más cerca que 04 y con el centro más al norte que 03
            // para ver esquinas y lo que queda detrás de los objetos altos.
            Shot("14_rincones_cocina", new Vector3(0f, -7.8f, 0f), 4.8f);
            // 15: comedor completo con los fragmentos de receta pastel_abue_02 (-7, 2.75)
            // y pastel_abue_03 (7, -2). En modo edición no corre el RuntimeInitializeOnLoadMethod
            // que los instala en partida; se fuerzan solo para esta captura y se retiran después.
            Transform forcedDiscovery = InstallDiscoverySpotsForCapture();
            try
            {
                Shot("15_comedor_fragmentos", new Vector3(0f, -0.5f, 0f), 5.5f);
            }
            finally
            {
                if (forcedDiscovery != null) Object.DestroyImmediate(forcedDiscovery.gameObject);
            }

            // 16: cocina con la presentación modular de runtime activada (lo que ve el dueño
            // en Play). En edición no corren RestaurantBootstrap ni el instalador de la franja
            // de mesones; se fuerzan aquí y se retiran después para no ensuciar la escena.
            var forcedPresentations = new List<KitchenFurniturePresentation>();
            try
            {
                // La franja se instala antes de forzar las presentaciones para que los
                // aparatos de encimera vean el plano del mesón y no dupliquen su soporte.
                KitchenRunContinuity.Install(force: true);
                foreach (GridObject gridObject in Object.FindObjectsByType<GridObject>(FindObjectsInactive.Exclude))
                {
                    if (gridObject == null || gridObject.furnitureData == null) continue;
                    if (gridObject.GetComponent<KitchenFurniturePresentation>() == null)
                        forcedPresentations.Add(gridObject.gameObject.AddComponent<KitchenFurniturePresentation>());
                    KitchenFurniturePresentation.Ensure(gridObject);
                }
                Shot("16_cocina_runtime", new Vector3(0f, -7.6f, 0f), 4.8f);
            }
            finally
            {
                KitchenRunContinuity.Clear();
                foreach (KitchenFurniturePresentation presentation in forcedPresentations)
                    if (presentation != null) Object.DestroyImmediate(presentation);
            }

            // 2. Escena de ciudad de Vicuña (05_Vicuna.unity, R37 + R2)
            const string cityScenePath = "Assets/_Projet/Scenes/05_Vicuna.unity";
            if (File.Exists(cityScenePath))
            {
                EditorSceneManager.OpenScene(cityScenePath, OpenSceneMode.Single);
            }

            Vector3 torre = FindPos("Landmark_Torre_Bauer", new Vector3(16f, 53f, 0f));
            Vector3 muni = FindPos("Landmark_Municipalidad_Vicuna", new Vector3(14.5f, 45.5f, 0f));
            Vector3 mid = (torre + muni) * 0.5f;

            Shot("01_torre_municipalidad_cerca", mid + new Vector3(0f, 1.5f, 0f), 6f);
            Shot("02_torre_municipalidad_contexto", mid + new Vector3(0f, 1.5f, 0f), 13f);
            Shot("06_plaza_completa", new Vector3(56f, 27f, 0f), 28f);
            Shot("07_plaza_centro_memorial", new Vector3(56f, 27f, 0f), 10f);

            // Activar todos los chunks temporalmente solo para las vistas panorámicas (solo lectura, no se guarda la escena)
            var culler = Object.FindAnyObjectByType<VillaDelChef.URBAN.VicunaChunkCuller>();
            Shot("08_mapa_general", new Vector3(56f, 27f, 0f), 95f);

            if (File.Exists(cityScenePath))
            {
                Shot("09_ciudad_general", new Vector3(56f, 20f, 0f), 58f);
                Vector3 facadePos = FindPos("RestaurantFacade", new Vector3(56f, -11f, 0f));
                Shot("10_ciudad_fachada_restaurante", facadePos + new Vector3(0f, 3.0f, 0f), 11f);

                // 11_ciudad_barrios (CORR1): cámara alejada mostrando barrios exteriores y el Río Elqui
                if (culler != null)
                {
                    foreach (var ch in culler.Chunks)
                        if (ch?.root != null) ch.root.SetActive(true);
                }
                Shot("11_ciudad_barrios", new Vector3(70f, 45f, 0f), 215f);
                if (culler != null)
                    culler.UpdateCulling(new Vector2(56f, 27f));
            }

            // 3. Escena interior de tiendas (04_ShopInterior.unity)
            if (File.Exists("Assets/_Projet/Scenes/04_ShopInterior.unity"))
            {
                EditorSceneManager.OpenScene("Assets/_Projet/Scenes/04_ShopInterior.unity", OpenSceneMode.Single);
                Shot("05_tienda_interior", Vector3.zero, 8f);
            }
            Debug.Log("[QASceneCaptureTool] Capturas listas en " + Path.GetFullPath(OutDir));
        }

        /// <summary>
        /// QA_CAPTURAS: en modo edición no se ejecuta el RuntimeInitializeOnLoadMethod de
        /// <see cref="RecipeDiscoveryWorldBootstrap"/>, así que los fragmentos pastel_abue_02/03
        /// (que en partida se instalan cuando la ciudad está bloqueada) no existen en la escena.
        /// Se instalan con la misma API pública del bootstrap en un contenedor temporal y se
        /// retiran tras la captura; no se cambia la lógica del juego ni se guarda la escena.
        /// </summary>
        private static Transform InstallDiscoverySpotsForCapture()
        {
            List<RecipeDiscoveryWorldBootstrap.SpotSpec> specs =
                RecipeDiscoveryWorldBootstrap.GetSpotSpecs("02_Restaurant", cityAccessible: false);
            HashSet<string> existing = RecipeDiscoveryWorldBootstrap.CollectExistingFragmentIDs();
            specs.RemoveAll(spec => existing.Contains(spec.fragmentID));
            if (specs.Count == 0) return null;

            var container = new GameObject("QA_Temp_RecipeDiscovery");
            try
            {
                RecipeDiscoveryWorldBootstrap.InstallMissingSpots(container.transform, specs, existing);
            }
            catch
            {
                Object.DestroyImmediate(container);
                throw;
            }
            return container.transform;
        }

        public static void CaptureBancoPatito()
        {
            Directory.CreateDirectory(OutDir);
            const string cityScenePath = "Assets/_Projet/Scenes/05_Vicuna.unity";
            if (!File.Exists(cityScenePath))
            {
                Debug.LogError("[QASceneCaptureTool] No se encontró " + cityScenePath);
                return;
            }

            EditorSceneManager.OpenScene(cityScenePath, OpenSceneMode.Single);
            var culler = Object.FindAnyObjectByType<VillaDelChef.URBAN.VicunaChunkCuller>();
            try
            {
                if (culler != null)
                {
                    foreach (var ch in culler.Chunks)
                        if (ch?.root != null) ch.root.SetActive(true);
                }

                Vector3 bankPos = FindPos("Store_BancoPatito_Vicuna", new Vector3(75f, -9f, 0f));
                Shot("12_banco_patito_cerca", bankPos + new Vector3(0f, 2.5f, 0f), 5f);
                Shot("13_banco_patito_calle", bankPos, 12f);
                Shot("14_ciudad_chacabuco", new Vector3(56f, -4f, 0f), 20f);
            }
            finally
            {
                if (culler != null)
                    culler.UpdateCulling(new Vector2(56f, 27f));
            }
        }

        private static Vector3 FindPos(string name, Vector3 fallback)
        {
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
                if (t.name == name) return t.position;
            Debug.LogWarning("[QASceneCaptureTool] No se encontró " + name);
            return fallback;
        }

        /// <summary>
        /// Imágenes limpias para el video de apertura y revisión del comedor: cocina base en 4K
        /// sin carteles de expansión ni jugador (en Play tampoco se ven). No guarda la escena.
        /// </summary>
        public static void CaptureIntroShots()
        {
            Directory.CreateDirectory(OutDir);
            EditorSceneManager.OpenScene("Assets/_Projet/Scenes/02_Restaurant.unity", OpenSceneMode.Single);
            foreach (ExpansionSign sign in Object.FindObjectsByType<ExpansionSign>(FindObjectsInactive.Include))
                sign.gameObject.SetActive(false);
            foreach (var player in Object.FindObjectsByType<VillaDelChef.Characters.PlayerController>(FindObjectsInactive.Include))
                player.gameObject.SetActive(false);

            KitchenRunContinuity.Install(force: true);
            foreach (GridObject gridObject in Object.FindObjectsByType<GridObject>(FindObjectsInactive.Exclude))
            {
                if (gridObject != null && gridObject.furnitureData != null) KitchenFurniturePresentation.Ensure(gridObject);
            }
            Shot("intro_cocina_4k", new Vector3(0f, -7.6f, 0f), 4.5f, 3840, 2160);
            Shot("intro_restaurante", new Vector3(0f, -3.2f, 0f), 8.6f);
            Shot("intro_comedor_sillas", new Vector3(0f, -0.4f, 0f), 5f);
        }

        private static void Shot(string file, Vector3 center, float orthoSize, int w = 1920, int h = 1080)
        {
            var go = new GameObject("QA_TempCamera");
            try
            {
                var cam = go.AddComponent<Camera>();
                cam.orthographic = true;
                cam.orthographicSize = orthoSize;
                cam.transform.position = new Vector3(center.x, center.y, -20f);
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Camera.main != null ? Camera.main.backgroundColor : new Color(0.1f, 0.1f, 0.12f, 1f);
                cam.nearClipPlane = 0.01f;
                cam.farClipPlane = 1000f;
                var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
                cam.targetTexture = rt;
                // Warm-up render so URP 2D finishes binding sprite textures on the very first frame in batchmode
                cam.Render();
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(OutDir, file + ".png"), tex.EncodeToPNG());
                RenderTexture.active = null;
                cam.targetTexture = null;
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(tex);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
#endif
