#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.Environment;
using VillaDelChef.Managers;
using VillaDelChef.Save;

namespace VillaDelChef.EditorTools
{
    [InitializeOnLoad]
    public static class DayNightVisualQARunner
    {
        public static string FlagFilePath => Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Temp", "DayNightVisualQA_Active.flag");
        private static bool isEnteringPlaymode = false;

        static DayNightVisualQARunner()
        {
            EditorApplication.update += CheckAndRun;
        }

        public static void RunFromBatch()
        {
            string flag = FlagFilePath;
            string tempDir = Path.GetDirectoryName(flag);
            if (!Directory.Exists(tempDir)) Directory.CreateDirectory(tempDir);
            File.WriteAllText(flag, DateTime.Now.ToString("O"));

            AssetDatabase.DisallowAutoRefresh();
            EditorApplication.LockReloadAssemblies();

            var targetScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/_Projet/Scenes/02_Restaurant.unity");
            EditorSceneManager.playModeStartScene = targetScene;
            EditorSceneManager.OpenScene("Assets/_Projet/Scenes/02_Restaurant.unity", OpenSceneMode.Single);

            Debug.Log("[DayNightVisualQA] RunFromBatch: Escena 02_Restaurant fijada como PlayMode start scene.");
            EditorApplication.EnterPlaymode();
        }

        private static void CheckAndRun()
        {
            if (!File.Exists(FlagFilePath)) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;

            string resultJson = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Reports", "DayNightVisualQA", "result.json");
            if (File.Exists(resultJson))
            {
                if (!EditorApplication.isPlaying && !EditorApplication.isPlayingOrWillChangePlaymode)
                {
                    try { File.Delete(FlagFilePath); } catch { }
                    EditorApplication.UnlockReloadAssemblies();
                    AssetDatabase.AllowAutoRefresh();
                    EditorApplication.Exit(0);
                    return;
                }
            }

            if (!EditorApplication.isPlaying && !EditorApplication.isPlayingOrWillChangePlaymode && !isEnteringPlaymode)
            {
                isEnteringPlaymode = true;
                var targetScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/_Projet/Scenes/02_Restaurant.unity");
                EditorSceneManager.playModeStartScene = targetScene;
                EditorSceneManager.OpenScene("Assets/_Projet/Scenes/02_Restaurant.unity", OpenSceneMode.Single);
                EditorApplication.EnterPlaymode();
            }
        }
    }

    public sealed class DayNightVisualQADriver : MonoBehaviour
    {
        [Serializable]
        public sealed class CaptureResult
        {
            public string label;
            public int minutes;
            public string state;
            public string file;
            public float averageLuma;
            public bool overlaySafe;
            public bool gameplayUnlit;
            public bool passed;
        }

        [Serializable]
        public sealed class QaResult
        {
            public string executedAt;
            public int width;
            public int height;
            public bool passed;
            public List<CaptureResult> captures = new List<CaptureResult>();
        }

        private static readonly int[] Times = {
            8 * 60,           // 08:00 Amanecer / Día temprano
            12 * 60,          // 12:00 Mediodía / Pleno sol
            18 * 60,          // 18:00 Atardecer temprano
            20 * 60,          // 20:00 Atardecer tardío / Cierre de puestos
            21 * 60,          // 21:00 Noche temprana / Luces encendidas
            23 * 60,          // 23:00 Noche plena / Medianoche
            2 * 60,           // 02:00 Madrugada profunda
            5 * 60,           // 05:00 Alba / Cielo estrellado
            6 * 60            // 06:00 Amanecer lavanda
        };
        private static readonly string[] Labels = {
            "0800_dia_temprano",
            "1200_dia_pleno",
            "1800_atardecer_inicio",
            "2000_atardecer_cierre",
            "2100_noche_luces",
            "2300_noche_plena",
            "0200_madrugada",
            "0500_madrugada_estrellada",
            "0600_amanecer"
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoInjectDriver()
        {
            string flag = DayNightVisualQARunner.FlagFilePath;
            if (!File.Exists(flag)) return;

            if (UnityEngine.Object.FindAnyObjectByType<DayNightVisualQADriver>() == null)
            {
                GameObject go = new GameObject("DayNightVisualQADriver");
                UnityEngine.Object.DontDestroyOnLoad(go);
                go.AddComponent<DayNightVisualQADriver>();
                Debug.Log("[DayNightVisualQA] Driver inyectado en PlayMode.");
            }
        }

        private void Start()
        {
            StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            if (SceneManager.GetActiveScene().name != "02_Restaurant")
            {
                Debug.Log($"[DayNightVisualQA] Escena activa es {SceneManager.GetActiveScene().name}. Cargando 02_Restaurant...");
                SceneManager.LoadScene("02_Restaurant");
                yield return new WaitForSecondsRealtime(1f);
            }

            Debug.Log("[DayNightVisualQA] Esperando inicialización de subsistemas...");
            float deadline = Time.realtimeSinceStartup + 30f;
            while ((WorldClockManager.Instance == null || DayNightVisualController.Instance == null) && Time.realtimeSinceStartup < deadline)
                yield return null;

            if (WorldClockManager.Instance == null || DayNightVisualController.Instance == null)
            {
                Debug.LogError("[DayNightVisualQA] TIMEOUT: Faltan WorldClockManager o DayNightVisualController.");
                Finish(false);
                yield break;
            }

            yield return new WaitForSecondsRealtime(2f);

            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.enabled = false;
                SaveManager.Instance.StopAllCoroutines();
            }

            string outputDir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Reports", "DayNightVisualQA");
            if (!Directory.Exists(outputDir)) Directory.CreateDirectory(outputDir);

            Camera cam = Camera.main ?? UnityEngine.Object.FindAnyObjectByType<Camera>();
            if (cam == null)
            {
                Debug.LogError("[DayNightVisualQA] No se encontró cámara principal.");
                Finish(false);
                yield break;
            }

            var result = new QaResult
            {
                executedAt = DateTime.Now.ToString("O"),
                width = 1920,
                height = 1080
            };

            for (int i = 0; i < Times.Length; i++)
            {
                int minute = Times[i];
                string label = Labels[i];

                SetClock(minute);
                DayNightVisualController.Instance.ApplyGameplayVisibilityPolicy();
                DayNightVisualController.Instance.UpdateDayNightVisuals(true);
                yield return new WaitForSecondsRealtime(0.3f);

                string filePath = Path.Combine(outputDir, label + ".png");
                CaptureCameraToPng(cam, 1920, 1080, filePath);

                float luma = CalculateAverageLuminance(filePath);
                bool safeOverlay = OverlayIsSafe();
                bool unlitValid = GameplayRenderersAreUnlit();
                bool capturePass = File.Exists(filePath) && safeOverlay && unlitValid && luma >= 0.08f;

                Debug.Log($"[DayNightVisualQA] Capture '{label}' @ {minute / 60:D2}:{minute % 60:D2} -> Luma={luma:F3}, OverlaySafe={safeOverlay}, Unlit={unlitValid}, Pass={capturePass}");

                result.captures.Add(new CaptureResult
                {
                    label = label,
                    minutes = minute,
                    state = DayNightVisualController.GetVisualState(minute / 60f).ToString(),
                    file = filePath,
                    averageLuma = luma,
                    overlaySafe = safeOverlay,
                    gameplayUnlit = unlitValid,
                    passed = capturePass
                });
            }

            result.passed = result.captures.Count == Times.Length && result.captures.All(c => c.passed);
            string json = JsonUtility.ToJson(result, true);
            string resultPath = Path.Combine(outputDir, "result.json");
            File.WriteAllText(resultPath, json);

            Debug.Log($"[DayNightVisualQA] RESULTADO FINAL: {(result.passed ? "PASS (100% ÉXITO)" : "FAIL")}. Archivo: {resultPath}");
            Finish(result.passed);
        }

        private static void CaptureCameraToPng(Camera cam, int width, int height, string outputPath)
        {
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
            File.WriteAllBytes(outputPath, png);

            cam.targetTexture = prevTarget;
            RenderTexture.active = prevActive;

            UnityEngine.Object.DestroyImmediate(tex);
            UnityEngine.Object.DestroyImmediate(rt);
        }

        private static float CalculateAverageLuminance(string imagePath)
        {
            if (!File.Exists(imagePath)) return 0f;
            byte[] bytes = File.ReadAllBytes(imagePath);
            Texture2D tex = new Texture2D(2, 2);
            if (!tex.LoadImage(bytes))
            {
                UnityEngine.Object.DestroyImmediate(tex);
                return 0f;
            }

            Color[] pixels = tex.GetPixels();
            float totalLuma = 0f;
            int step = Mathf.Max(1, pixels.Length / 4000);
            int count = 0;
            for (int i = 0; i < pixels.Length; i += step)
            {
                Color c = pixels[i];
                float luma = 0.299f * c.r + 0.587f * c.g + 0.114f * c.b;
                totalLuma += luma;
                count++;
            }
            UnityEngine.Object.DestroyImmediate(tex);
            return count > 0 ? (totalLuma / count) : 0f;
        }

        private static void SetClock(int minutes)
        {
            FieldInfo field = typeof(WorldClockManager).GetField("currentMinutesOfDay", BindingFlags.Instance | BindingFlags.NonPublic);
            field?.SetValue(WorldClockManager.Instance, Mathf.Clamp(minutes, 0, 1439));
        }

        private static bool OverlayIsSafe()
        {
            var overlay = DayNightVisualController.Instance.ambientOverlayImage;
            return overlay == null || (!overlay.enabled && !overlay.raycastTarget && overlay.color.a <= 0.001f);
        }

        private static bool GameplayRenderersAreUnlit()
        {
            SpriteRenderer[] protectedRenderers = UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Exclude)
                .Where(DayNightVisualController.IsProtectedGameplayRenderer).ToArray();
            if (protectedRenderers.Length == 0) return false;
            bool allOk = true;
            foreach (var r in protectedRenderers)
            {
                bool isUnlit = r.sharedMaterial != null && r.sharedMaterial.shader != null &&
                    (r.sharedMaterial.shader.name.Contains("Sprite-Unlit") || r.sharedMaterial.shader.name == "Sprites/Default" || r.sharedMaterial.shader.name.Contains("Unlit"));
                if (!isUnlit)
                {
                    Debug.LogWarning($"[DayNightVisualQA] Renderer no unlit: {r.gameObject.name} (Padre: {r.transform.parent?.name}), Mat: {r.sharedMaterial?.name}, Shader: {r.sharedMaterial?.shader?.name}");
                    allOk = false;
                }
            }
            return allOk;
        }

        private static void Finish(bool passed)
        {
            try
            {
                if (File.Exists(DayNightVisualQARunner.FlagFilePath))
                    File.Delete(DayNightVisualQARunner.FlagFilePath);
            }
            catch { }

            EditorApplication.UnlockReloadAssemblies();
            AssetDatabase.AllowAutoRefresh();

            if (Application.isBatchMode)
            {
                EditorApplication.Exit(passed ? 0 : 1);
            }
            else
            {
                EditorApplication.isPlaying = false;
            }
        }
    }
}
#endif
