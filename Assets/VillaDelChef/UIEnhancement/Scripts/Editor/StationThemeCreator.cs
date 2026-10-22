#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UIEnhancement.Editor
{
    public static class StationThemeCreator
    {
        private const string AssetsPath = "Assets/VillaDelChef/UIEnhancement/Resources/VillaDelChef/UIEnhancement";
        [MenuItem("Tools/Villa del Chef/UI Addon/Crear temas visuales (sin sobrescribir)")]
        public static void CreateThemes()
        {
            var dir = AssetsPath + "/Themes";
            Directory.CreateDirectory(dir);
            string[] keys = { "cocina", "parrilla", "horno", "freidora", "cafetera" };
            StationType[] types = { StationType.Cocina, StationType.Parrilla, StationType.Horno, StationType.Freidora, StationType.Cafetera };
            AssetDatabase.Refresh();
            for (int i = 0; i < keys.Length; i++)
            {
                string path = dir + "/Theme_" + keys[i] + ".asset";
                if (AssetDatabase.LoadAssetAtPath<StationThemePreset>(path) != null) continue;
                var preset = ScriptableObject.CreateInstance<StationThemePreset>();
                preset.station = types[i];
                preset.heading = keys[i].ToUpperInvariant();
                preset.background = AssetDatabase.LoadAssetAtPath<Sprite>(AssetsPath + "/Backgrounds/bg_" + keys[i] + "_scene.png");
                preset.icon = AssetDatabase.LoadAssetAtPath<Sprite>(AssetsPath + "/Icons/icon_" + keys[i] + ".png");
                AssetDatabase.CreateAsset(preset, path);
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[VillaDelChef UI Addon] Temas creados/reutilizados. Gameplay intacto.");
        }
    }
}
#endif
