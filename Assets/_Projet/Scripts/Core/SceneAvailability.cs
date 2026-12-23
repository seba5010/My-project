using UnityEngine;
using VillaDelChef.NPC;

namespace VillaDelChef.Core
{
    public static class SceneAvailability
    {
        private const string Prologue = "03_Prologue";

        public static string GetInitialGameplayScene()
        {
            return CanLoad(Prologue) ? Prologue : ShopTransitionManager.RestaurantSceneName;
        }

#if UNITY_EDITOR
        // Permite probar perfiles de escenas sin modificar la configuración del proyecto.
        internal static System.Func<string, bool> CanLoadForTests;
#endif

        internal static bool CanLoad(string sceneName)
        {
#if UNITY_EDITOR
            if (CanLoadForTests != null) return CanLoadForTests(sceneName);
            // En EditMode la lista de escenas habilitadas define el perfil, incluso en batch.
            if (!Application.isPlaying)
            {
                foreach (var scene in UnityEditor.EditorBuildSettings.scenes)
                {
                    if (!scene.enabled) continue;
                    string name = System.IO.Path.GetFileNameWithoutExtension(scene.path);
                    if (string.Equals(name, sceneName, System.StringComparison.OrdinalIgnoreCase)
                        && System.IO.File.Exists(scene.path))
                        return true;
                }
                return false;
            }
#endif
            return Application.CanStreamedLevelBeLoaded(sceneName);
        }
    }
}
