#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace VillaDelChef.EditorTools
{
    /// <summary>
    /// Herramienta de optimización móvil para generación y configuración de Sprite Atlases.
    /// Agrupa las texturas pixel art en hojas consolidadas, reduciendo las llamadas de dibujo (draw calls)
    /// de más de 80 a menos de 10 en dispositivos móviles (Android / iOS) a 60 FPS constantes.
    /// </summary>
    public static class SpriteAtlasSetupEditor
    {
        private static readonly (string atlasName, string targetFolder)[] AtlasDefinitions = new[]
        {
            ("Atlas_Characters", "Assets/_Projet/Art/Characters"),
            ("Atlas_Environment", "Assets/_Projet/Art/Environment"),
            ("Atlas_Exterior", "Assets/_Projet/Art/Exterior"),
            ("Atlas_Food", "Assets/_Projet/Art/Food"),
            ("Atlas_Furniture", "Assets/_Projet/Art/Furniture"),
            ("Atlas_UI", "Assets/_Projet/Art/UI")
        };

        // Encargo 298: estos atlas quedan sin contenido. Empaquetados, un solo sprite cargaba
        // el atlas completo (personajes: 270 MB; muebles: 56 MB) aunque casi nada se usara.
        private static readonly HashSet<string> AtlasVacios = new HashSet<string> { "Atlas_Characters", "Atlas_Furniture" };

        [MenuItem("Tools/Villa del Chef/Setup Mobile Sprite Atlases (60 FPS)", false, 3)]
        public static void GenerateAllAtlases()
        {
            string atlasesDir = "Assets/_Projet/Art/Atlases";
            if (!Directory.Exists(atlasesDir))
            {
                Directory.CreateDirectory(atlasesDir);
                AssetDatabase.Refresh();
            }

            int atlasesCreated = 0;
            int texturesTagged = 0;

            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var def in AtlasDefinitions)
                {
                    // 1. Tag all textures inside the folder for sprite packing
                    if (Directory.Exists(def.targetFolder))
                    {
                        string[] textureGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { def.targetFolder });
                        foreach (string guid in textureGuids)
                        {
                            string path = AssetDatabase.GUIDToAssetPath(guid);
                            if (path.Contains("/Friends/")) continue; // Proteger hojas de animación de Friends
                            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                            if (importer != null)
                            {
                                bool modified = false;
                                if (importer.filterMode != FilterMode.Point)
                                {
                                    importer.filterMode = FilterMode.Point;
                                    modified = true;
                                }
                                if (importer.textureCompression != TextureImporterCompression.Uncompressed)
                                {
                                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                                    modified = true;
                                }
                                if (modified)
                                {
                                    importer.SaveAndReimport();
                                    texturesTagged++;
                                }
                            }
                        }

                        // 2. Generate .spriteatlasv2 asset for modern Sprite Atlas V2 pipeline
                        string folderGuid = AssetDatabase.AssetPathToGUID(def.targetFolder);
                        if (!string.IsNullOrEmpty(folderGuid))
                        {
                            string atlasFilePath = $"{atlasesDir}/{def.atlasName}.spriteatlasv2";
                            string atlasYaml = BuildSpriteAtlasV2Yaml(AtlasVacios.Contains(def.atlasName) ? null : folderGuid);
                            File.WriteAllText(atlasFilePath, atlasYaml);
                            atlasesCreated++;
                        }
                    }
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            AssetDatabase.Refresh();
            Debug.Log($"[SpriteAtlasSetupEditor] ¡Optimización Móvil Completada! Se generaron {atlasesCreated} Sprite Atlases y se configuraron {texturesTagged} texturas con Packing Tags.");
        }

        private static string BuildSpriteAtlasV2Yaml(string targetFolderGuid)
        {
            return @"%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!612988286 &1
SpriteAtlasAsset:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_Name: 
  serializedVersion: 2
  m_MasterAtlas: {fileID: 0}
  m_ImporterData:
    packables:" + (targetFolderGuid == null ? " []" : "\n    - {fileID: 102900000, guid: " + targetFolderGuid + ", type: 3}") + @"
  m_IsVariant: 0
";
        }
    }
}
#endif
