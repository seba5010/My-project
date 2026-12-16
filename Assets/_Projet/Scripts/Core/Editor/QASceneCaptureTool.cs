#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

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
            var culler = Object.FindFirstObjectByType<VillaDelChef.URBAN.VicunaChunkCuller>();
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

        private static Vector3 FindPos(string name, Vector3 fallback)
        {
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (t.name == name) return t.position;
            Debug.LogWarning("[QASceneCaptureTool] No se encontró " + name);
            return fallback;
        }

        private static void Shot(string file, Vector3 center, float orthoSize)
        {
            const int w = 1920, h = 1080;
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
