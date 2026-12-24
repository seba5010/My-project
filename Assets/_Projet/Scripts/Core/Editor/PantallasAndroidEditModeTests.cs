#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Pruebas EditMode de compatibilidad para pantallas Android (19.5:9, 20:9 y tablets 4:3):
    /// 1. Verifica en código fuente que todo CanvasScaler creado por código (ScreenSpace) use ScaleWithScreenSize.
    /// 2. Verifica SafeAreaFitter con rects simulados de 19.5:9 (notch + barra de gestos) y 4:3 (tablet).
    /// </summary>
    [TestFixture]
    [Category("PANTALLAS_ANDROID")]
    public class PantallasAndroidEditModeTests
    {
        private readonly List<GameObject> spawned = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            for (int i = 0; i < spawned.Count; i++)
            {
                if (spawned[i] != null) UnityEngine.Object.DestroyImmediate(spawned[i]);
            }
            spawned.Clear();
        }

        [Test]
        public void ProgrammaticCanvasScalers_InRestaurantIntroMenu_UseScaleWithScreenSize()
        {
            string scriptsRoot = Path.Combine(Application.dataPath, "_Projet", "Scripts");
            Assert.IsTrue(Directory.Exists(scriptsRoot), $"No existe el directorio: {scriptsRoot}");

            string[] files = Directory.GetFiles(scriptsRoot, "*.cs", SearchOption.AllDirectories);
            var scalerCreationRegex = new Regex(
                @"typeof\s*\(\s*(?:UnityEngine\.UI\.)?CanvasScaler\s*\)|AddComponent\s*<\s*(?:UnityEngine\.UI\.)?CanvasScaler\s*>",
                RegexOptions.Compiled);

            int auditedFiles = 0;
            var failures = new List<string>();

            for (int i = 0; i < files.Length; i++)
            {
                string path = files[i];
                string normalized = path.Replace('/', '\\');
                if (normalized.IndexOf("\\Editor\\", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                if (normalized.IndexOf("\\Town\\", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                if (normalized.IndexOf("\\Vicuna\\", StringComparison.OrdinalIgnoreCase) >= 0) continue;

                string source = File.ReadAllText(path);
                if (!scalerCreationRegex.IsMatch(source)) continue;

                // Los Canvas WorldSpace (ej. FloatingTextManager) usan dynamicPixelsPerUnit, no ScaleWithScreenSize.
                if (source.Contains("RenderMode.WorldSpace") && !source.Contains("RenderMode.ScreenSpaceOverlay") && !source.Contains("RenderMode.ScreenSpaceCamera"))
                {
                    continue;
                }

                auditedFiles++;
                if (!source.Contains("ScaleMode.ScaleWithScreenSize"))
                {
                    failures.Add(normalized);
                }
            }

            Assert.Greater(auditedFiles, 0, "Debe auditarse al menos un script que cree CanvasScaler por código.");
            Assert.IsEmpty(failures,
                "Los siguientes scripts crean CanvasScaler ScreenSpace sin configurar ScaleMode.ScaleWithScreenSize:\n" +
                string.Join("\n", failures));
        }

        [Test]
        public void SafeAreaFitter_Simulated19_5_By_9_LandscapeAndPortrait_SetsNormalizedAnchors()
        {
            var go = new GameObject("SafeArea_19_5_9", typeof(RectTransform), typeof(SafeAreaFitter));
            spawned.Add(go);

            var rt = go.GetComponent<RectTransform>();
            var fitter = go.GetComponent<SafeAreaFitter>();

            // 19.5:9 Landscape (2340x1080) con notch lateral (132px izq/der) y barra de gestos inferior (63px)
            fitter.ApplySafeArea(new Rect(132f, 63f, 2076f, 1017f), 2340, 1080);

            Assert.AreEqual(132f / 2340f, rt.anchorMin.x, 1e-4f, "19.5:9 Landscape anchorMin.x");
            Assert.AreEqual(63f / 1080f, rt.anchorMin.y, 1e-4f, "19.5:9 Landscape anchorMin.y");
            Assert.AreEqual(2208f / 2340f, rt.anchorMax.x, 1e-4f, "19.5:9 Landscape anchorMax.x");
            Assert.AreEqual(1f, rt.anchorMax.y, 1e-4f, "19.5:9 Landscape anchorMax.y");
            Assert.AreEqual(Vector2.zero, rt.offsetMin);
            Assert.AreEqual(Vector2.zero, rt.offsetMax);

            // 19.5:9 Portrait (1080x2340) con notch superior (140px) y barra de gestos inferior (80px)
            fitter.ApplySafeArea(new Rect(0f, 80f, 1080f, 2120f), 1080, 2340);

            Assert.AreEqual(0f, rt.anchorMin.x, 1e-4f, "19.5:9 Portrait anchorMin.x");
            Assert.AreEqual(80f / 2340f, rt.anchorMin.y, 1e-4f, "19.5:9 Portrait anchorMin.y");
            Assert.AreEqual(1f, rt.anchorMax.x, 1e-4f, "19.5:9 Portrait anchorMax.x");
            Assert.AreEqual(2200f / 2340f, rt.anchorMax.y, 1e-4f, "19.5:9 Portrait anchorMax.y");
            Assert.AreEqual(Vector2.zero, rt.offsetMin);
            Assert.AreEqual(Vector2.zero, rt.offsetMax);
        }

        [Test]
        public void SafeAreaFitter_Simulated4_3_Tablet_SetsNormalizedAnchors_AndGuardsZeroScreen()
        {
            var go = new GameObject("SafeArea_4_3", typeof(RectTransform), typeof(SafeAreaFitter));
            spawned.Add(go);

            var rt = go.GetComponent<RectTransform>();
            var fitter = go.GetComponent<SafeAreaFitter>();

            // 4:3 Tablet Landscape (2048x1536) sin notch
            fitter.ApplySafeArea(new Rect(0f, 0f, 2048f, 1536f), 2048, 1536);

            Assert.AreEqual(Vector2.zero, rt.anchorMin, "4:3 Landscape anchorMin");
            Assert.AreEqual(Vector2.one, rt.anchorMax, "4:3 Landscape anchorMax");
            Assert.AreEqual(Vector2.zero, rt.offsetMin);
            Assert.AreEqual(Vector2.zero, rt.offsetMax);

            // 4:3 Tablet Portrait (1536x2048) con barra superior/inferior de 40px
            fitter.ApplySafeArea(new Rect(0f, 40f, 1536f, 1968f), 1536, 2048);

            Assert.AreEqual(0f, rt.anchorMin.x, 1e-4f, "4:3 Portrait anchorMin.x");
            Assert.AreEqual(40f / 2048f, rt.anchorMin.y, 1e-4f, "4:3 Portrait anchorMin.y");
            Assert.AreEqual(1f, rt.anchorMax.x, 1e-4f, "4:3 Portrait anchorMax.x");
            Assert.AreEqual(2008f / 2048f, rt.anchorMax.y, 1e-4f, "4:3 Portrait anchorMax.y");

            // Guarda contra pantalla 0x0 (batchmode / primer frame) sin producir NaN
            fitter.ApplySafeArea(new Rect(0f, 0f, 0f, 0f), 0, 0);
            Assert.IsFalse(float.IsNaN(rt.anchorMin.x) || float.IsNaN(rt.anchorMax.y));
        }
    }
}
#endif
