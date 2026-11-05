#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using VillaDelChef.EditorTests;

namespace VillaDelChef.EditorTools
{
    /// <summary>
    /// Ejecuta las pruebas focales de fachadas y horarios sin cerrar el Editor
    /// y deja evidencia en Logs/storefront_bake_focal.txt.
    /// </summary>
    public static class StorefrontBakeFocalLauncher
    {
        private static readonly string ProjectRoot = Directory.GetParent(Application.dataPath).FullName;
        private static readonly string Marker = Path.Combine(ProjectRoot, "Library", "VillaChefAuditMcp", "run_storefront_bake.flag");
        private static readonly string Evidence = Path.Combine(ProjectRoot, "Logs", "storefront_bake_focal.txt");

        private static readonly string[] Tests =
        {
            nameof(StorefrontScheduleAndColliderEditModeTests.StallVisualState_MorningDawn_DisplaysDawnSprite),
            nameof(StorefrontScheduleAndColliderEditModeTests.StallVisualState_Midday_DisplaysOpenSprite),
            nameof(StorefrontScheduleAndColliderEditModeTests.StallVisualState_AfternoonSunset_DisplaysSunsetSprite),
            nameof(StorefrontScheduleAndColliderEditModeTests.StallVisualState_NightLit_DisplaysNightSprite),
            nameof(StorefrontScheduleAndColliderEditModeTests.StallVisualState_MidnightDark_DisplaysClosedDarkSprite),
            nameof(StorefrontScheduleAndColliderEditModeTests.VendorSchedule_BusinessHours_Open0600To2030),
            nameof(StorefrontScheduleAndColliderEditModeTests.RestaurantScene_Storefronts_ArePositionedInAuthoredPlaza_WithFullSolidCollider)
        };

        [InitializeOnLoadMethod]
        private static void CheckRequestedRun()
        {
            EditorApplication.delayCall += () =>
            {
                if (!File.Exists(Marker)) return;
                try { File.Delete(Marker); } catch { }
                RunNow();
            };
        }

        [MenuItem("Tools/Villa del Chef/QA/Validar Fachadas e Interiores Horneados", false, 901)]
        public static void RunFromMenu()
        {
            RunNow();
        }

        public static void RunNow()
        {
            var results = new System.Collections.Generic.List<string>();
            int passed = 0;
            int failed = 0;

            Type fixtureType = typeof(StorefrontScheduleAndColliderEditModeTests);
            foreach (string testName in Tests)
            {
                MethodInfo method = fixtureType.GetMethod(testName, BindingFlags.Instance | BindingFlags.Public);
                var fixture = new StorefrontScheduleAndColliderEditModeTests();

                try
                {
                    if (method == null) throw new MissingMethodException(fixtureType.FullName, testName);
                    fixture.Setup();
                    method.Invoke(fixture, null);
                    passed++;
                    results.Add("PASS " + testName);
                }
                catch (TargetInvocationException exception)
                {
                    failed++;
                    results.Add("FAIL " + testName + " :: " + exception.InnerException);
                }
                catch (Exception exception)
                {
                    failed++;
                    results.Add("FAIL " + testName + " :: " + exception);
                }
                finally
                {
                    try { fixture.TearDown(); }
                    catch (Exception cleanup) { results.Add("CLEANUP " + testName + " :: " + cleanup); }
                }
            }

            Directory.CreateDirectory(Path.GetDirectoryName(Evidence));
            File.WriteAllLines(Evidence, new[]
            {
                "timestamp=" + DateTimeOffset.Now.ToString("O"),
                "unity=" + Application.unityVersion,
                "passed=" + passed,
                "failed=" + failed
            });
            File.AppendAllLines(Evidence, results);

            Debug.Log($"[StorefrontBakeQA] Focal finalizado: {passed} PASS, {failed} FAIL. Evidencia: {Evidence}");
        }
    }
}
#endif
