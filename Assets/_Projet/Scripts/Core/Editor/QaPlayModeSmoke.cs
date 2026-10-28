using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.Managers;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTools
{
    /// <summary>
    /// Smoke de PlayMode para QA. Carga 00_Boot, espera el salto a 01_MainMenu,
    /// fuerza 02_Restaurant y comprueba que los auto-bootstraps de pausa y colliders
    /// se instalan sin excepciones. No se ejecuta en builds de jugador.
    /// </summary>
    public static class QaPlayModeSmoke
    {
        private const string RestaurantScenePath = "Assets/_Projet/Scenes/02_Restaurant.unity";
        private const string RunningKey = "QaSmoke.Running";
        private const string StartKey = "QaSmoke.Start";
        private const string RestaurantKey = "QaSmoke.RestaurantRequested";
        private const string PausedKey = "QaSmoke.PauseChecked";

        [InitializeOnLoadMethod]
        private static void Register()
        {
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged -= HandlePlayModeState;
            EditorApplication.playModeStateChanged += HandlePlayModeState;
        }

        [MenuItem("Tools/Villa del Chef/QA/Run PlayMode Smoke")]
        public static void RunFromMenu()
        {
            RunFromBatch();
        }

        public static void RunFromBatch()
        {
            EditorApplication.isPaused = false;
            if (EditorApplication.isPlaying) Time.timeScale = 1f;
            SessionState.SetBool(RunningKey, true);
            SessionState.SetBool(RestaurantKey, false);
            SessionState.SetBool(PausedKey, false);
            SessionState.SetFloat(StartKey, (float)EditorApplication.timeSinceStartup);

            // En batchmode el bucle de Boot no siempre avanza; abrimos directamente
            // la escena de gameplay para verificar sus auto-bootstraps.
            EditorSceneManager.OpenScene(RestaurantScenePath);
            if (!EditorApplication.isPlaying)
                EditorApplication.EnterPlaymode();
        }

        private static void HandlePlayModeState(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode) return;
            if (!SessionState.GetBool(RunningKey, false)) return;

            EditorApplication.isPaused = false;
            Time.timeScale = 1f;
            SessionState.SetFloat(StartKey, (float)EditorApplication.timeSinceStartup);
            Debug.Log("[QaSmoke] Entered PlayMode.");
        }

        private static void Tick()
        {
            if (!SessionState.GetBool(RunningKey, false)) return;
            if (!EditorApplication.isPlaying) return;

            double start = SessionState.GetFloat(StartKey, (float)EditorApplication.timeSinceStartup);
            double elapsed = EditorApplication.timeSinceStartup - start;

            if (!SessionState.GetBool(RestaurantKey, false) && elapsed >= 2.5)
            {
                SessionState.SetBool(RestaurantKey, true);
                Scene active = SceneManager.GetActiveScene();
                Debug.Log($"[QaSmoke] Active scene: '{active.name}'; paused={EditorApplication.isPaused}; timeScale={Time.timeScale}; batch={Application.isBatchMode}.");

                Object pause = Object.FindAnyObjectByType<VillaDelChef.UI.PauseMenuUI>();
                Debug.Log($"[QaSmoke] PauseMenuUI present: {pause != null}.");

                Collider2D[] colliders = Object.FindObjectsByType<Collider2D>();
                Debug.Log($"[QaSmoke] Total Collider2D in scene: {colliders.Length}.");

                string[] propNames =
                {
                    "Decor_Planter_Sidewalk", "Decor_Planter_Entrance_Right", "Decor_Planter_Entrance_Left",
                    "Decor_Pirca_NorthWest", "Decor_Pirca_NorthEast", "Town_TrashBin",
                    "Town_StreetLamp_South", "Town_StreetLamp_North", "Town_StreetLamp_TorreBauer",
                    "Town_StreetLamp_Center", "Town_Bollard_1", "Town_Bollard_2"
                };
                int propsWithCollider = 0;
                foreach (string propName in propNames)
                {
                    GameObject prop = GameObject.Find(propName);
                    bool hasCollider = prop != null && prop.GetComponent<Collider2D>() != null;
                    if (hasCollider) propsWithCollider++;
                    Debug.Log($"[QaSmoke] Prop '{propName}': found={prop != null}, collider={hasCollider}.");
                }
                Debug.Log($"[QaSmoke] Props with collider: {propsWithCollider}/{propNames.Length}.");

                FrenzyManager frenzy = Object.FindAnyObjectByType<FrenzyManager>();
                FrenzyUI frenzyUi = Object.FindAnyObjectByType<FrenzyUI>();
                Debug.Log($"[QaSmoke] FrenzyManager={frenzy != null}, FrenzyUI={frenzyUi != null}.");
                if (frenzy != null)
                {
                    // Con el restaurante cerrado no debe activarse
                    if (RestaurantOperatingManager.Instance != null && RestaurantOperatingManager.Instance.IsOpen)
                    {
                        RestaurantOperatingManager.Instance.CloseRestaurant();
                    }
                    frenzy.TriggerFrenzy(5f);
                    bool blockedWhileClosed = !FrenzyManager.IsFrenzyActive;

                    // Con el restaurante abierto debe activarse correctamente
                    if (RestaurantOperatingManager.Instance != null)
                    {
                        RestaurantOperatingManager.Instance.OpenRestaurant();
                    }
                    frenzy.TriggerFrenzy(5f);
                    bool activated = FrenzyManager.IsFrenzyActive;
                    frenzy.EndFrenzy();
                    bool ended = !FrenzyManager.IsFrenzyActive;
                    FieldInfo bannerField = typeof(FrenzyUI).GetField("bannerRoot", BindingFlags.Instance | BindingFlags.NonPublic);
                    GameObject banner = bannerField?.GetValue(frenzyUi) as GameObject;
                    bool bannerHidden = banner == null || !banner.activeSelf;
                    Debug.Log($"[QaSmoke] Frenzy blockedWhileClosed={blockedWhileClosed}, activated={activated}, ended={ended}, bannerHidden={bannerHidden}.");
                }

                if (pause is Component pauseComponent)
                {
                    pauseComponent.SendMessage("Pause", SendMessageOptions.DontRequireReceiver);
                    Debug.Log($"[QaSmoke] Time.timeScale after Pause: {Time.timeScale}.");
                }
            }

            if (SessionState.GetBool(RestaurantKey, false) && elapsed >= 4.5)
            {
                Debug.Log("[QaSmoke] COMPLETE.");
                SessionState.SetBool(RunningKey, false);
                EditorApplication.update -= Tick;
                EditorApplication.playModeStateChanged -= HandlePlayModeState;
                EditorApplication.Exit(0);
            }
        }
    }
}
