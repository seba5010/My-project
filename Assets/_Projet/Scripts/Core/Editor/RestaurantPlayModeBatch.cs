#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.Core;
using VillaDelChef.Cooking;
using VillaDelChef.Customers;
using VillaDelChef.Economy;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.NPC;
using VillaDelChef.Phone;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTools
{
    [InitializeOnLoad]
    internal static class RestaurantPlayModeBatch
    {
        const string Key = "VDC.RestaurantBatch.";
        static bool Service => SessionState.GetBool("VDC.Service.Memory", false);
        static bool Active => Service || SessionState.GetBool("VDC.FirstSession.Memory", false);
        static string Report => "Reports/L4_12/LANZ/" + (Service ? "servicio_e2e" : "primera_sesion") + "_playmode.txt";
        static IEnumerator scenario;
        static string stage;
        static double deadline;
        internal static int Phase => SessionState.GetInt(Key + "Phase", 0);

        static RestaurantPlayModeBatch()
        {
            EditorApplication.playModeStateChanged += StateChanged;
            EditorApplication.update += Tick;
            if (Active) Listen();
        }

        static void Listen()
        {
            Application.logMessageReceived -= OnLog;
            Application.logMessageReceived += OnLog;
        }

        internal static void Launch(bool service)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || Active)
                throw new InvalidOperationException("Inicia la prueba desde Edit Mode.");
            SessionState.SetBool(service ? "VDC.Service.Memory" : "VDC.FirstSession.Memory", true);
            SessionState.SetInt(Key + "Phase", 0);
            SessionState.EraseString("VDC.Service.Snapshot");
            SessionState.SetString(Key + "Previous", AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            SessionState.SetBool(Key + "Failed", false);
            Directory.CreateDirectory(Path.GetDirectoryName(Report));
            File.WriteAllText(Report, DateTime.Now.ToString("O") + "\n");
            Enter();
        }

        static void Enter()
        {
            SessionState.SetBool(Key + "Done", false);
            Listen();
            try
            {
                var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/_Projet/Scenes/02_Restaurant.unity");
                if (scene == null) throw new FileNotFoundException("02_Restaurant");
                EditorSceneManager.playModeStartScene = scene;
                EditorApplication.EnterPlaymode();
            }
            catch (Exception ex)
            {
                Fail(ex.ToString());
                Finish();
            }
        }

        static void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert)
                Fail(message + "\n" + stack);
        }

        static void Fail(string reason)
        {
            SessionState.SetBool(Key + "Failed", true);
            File.AppendAllText(Report, $"FAIL {stage ?? "PlayMode"} | {reason}\n");
        }

        static void StateChanged(PlayModeStateChange state)
        {
            if (!Active) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                Begin("Inicialización");
                scenario = Service ? ServicioE2EPlayModeRunner.Run() : FirstSessionSoloRestaurantePlayModeRunner.Run();
            }
            if (state == PlayModeStateChange.ExitingPlayMode)
            {
                scenario = null;
                if (Service) ServicioE2EPlayModeRunner.Unsubscribe();
                else FirstSessionSoloRestaurantePlayModeRunner.Unsubscribe();
            }
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                if (Service && Phase < 2 && Passed)
                {
                    SessionState.SetInt(Key + "Phase", Phase + 1);
                    EditorApplication.delayCall += Enter;
                }
                else Finish();
            }
        }

        static bool Passed => SessionState.GetBool(Key + "Done", false) && !SessionState.GetBool(Key + "Failed", true);

        static void Finish()
        {
            Application.logMessageReceived -= OnLog;
            string path = Report;
            SessionState.SetBool(Service ? "VDC.Service.Memory" : "VDC.FirstSession.Memory", false);
            SessionState.EraseString("VDC.Service.Snapshot");
            string previous = SessionState.GetString(Key + "Previous", "");
            EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(previous)
                ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previous);
            bool ok = Passed;
            File.AppendAllText(path, ok ? "PASS sesión completa sin errores\n" : "FAIL sesión incompleta o con errores\n");
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 2);
        }

        static void Tick()
        {
            if (scenario == null) return;
            try
            {
                if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException(
                    $"{stage} | escena={SceneManager.GetActiveScene().name}, frame={Time.frameCount}, escala={Time.timeScale}, " +
                    $"faltan=[{string.Join(", ", Missing())}] " + (Service ? ServicioE2EPlayModeRunner.Status() : ""));
                if (!SessionState.GetBool(Key + "Failed", false))
                {
                    if (scenario.MoveNext()) return;
                    SessionState.SetBool(Key + "Done", true);
                }
            }
            catch (Exception ex) { Fail(ex.ToString()); }
            scenario = null;
            EditorApplication.ExitPlaymode();
        }

        internal static void Begin(string name, int seconds = 90)
        {
            stage = name;
            deadline = EditorApplication.timeSinceStartup + seconds;
        }

        internal static void Check(bool condition, string detail = "")
        {
            if (!condition) throw new InvalidOperationException(stage + " " + detail);
            File.AppendAllText(Report, $"PASS {stage} {detail}\n");
        }

        internal static System.Collections.Generic.IEnumerable<string> Missing()
        {
            if (SaveManager.ExistingInstance == null) yield return "SaveManager.ExistingInstance";
            if (TutorialManager.Instance == null) yield return "TutorialManager.Instance";
            if (PhoneShopService.Instance == null) yield return "PhoneShopService.Instance";
            if (CustomerManager.Instance == null) yield return "CustomerManager.Instance";
            if (RestaurantOperatingManager.Instance == null) yield return "RestaurantOperatingManager.Instance";
            if (KitchenActor.DefaultActor == null) yield return "KitchenActor.DefaultActor";
            if (DeliveryCounter.Instance == null) yield return "DeliveryCounter.Instance";
            if (QuestManager.Instance == null) yield return "QuestManager.Instance";
            if (EconomyManager.Instance == null) yield return "EconomyManager.Instance";
            if (InventoryManager.Instance == null) yield return "InventoryManager.Instance";
            if (Service && Building.BuildManager.Instance == null) yield return "BuildManager.Instance";
            if (Service && (RecipeManager.Instance == null || !RecipeManager.Instance.IsInitialized))
                yield return "RecipeManager.Instance.IsInitialized";
        }
    }
}
#endif
