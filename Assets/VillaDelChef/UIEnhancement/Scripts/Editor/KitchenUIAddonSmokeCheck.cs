#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace VillaDelChef.UIEnhancement.Editor
{
    public static class KitchenUIAddonSmokeCheck
    {
        [MenuItem("Tools/Villa del Chef/UI Addon/Validar recursos básicos")]
        public static void Run()
        {
            string[] keys = {"cocina", "parrilla", "horno", "freidora", "cafetera"};
            int ok = 0;
            foreach (string key in keys)
            {
                var source = Resources.Load<Sprite>("VillaDelChef/UIEnhancement/Backgrounds/bg_" + key + "_scene");
                if (source == null) Debug.LogError("Falta background: " + key);
                else ok++;
                var icon = Resources.Load<Sprite>("VillaDelChef/UIEnhancement/Icons/icon_" + key);
                if (icon == null) Debug.LogError("Falta icono: " + key);
                else ok++;
            }
            Debug.Log("[UI Addon] " + ok + "/10 referencias PNG halladas. Esto no sustituye PlayMode/QA.");
        }
    }
}
#endif
