#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace VillaDelChef.EditorTools
{
    /// <summary>
    /// Ejecutor maestro de importación y configuración para Lotes 01 al 06.
    /// Configura texturas a Sprite (2D y UI), Point Filter, Sin Compresión y genera prefabs seguros.
    /// </summary>
    public static class Lotes01a06MasterImporterRunner
    {
        [MenuItem("Tools/Villa del Chef/Lotes 01-06/Ejecutar Todos los Importadores")]
        public static void RunAllImporters()
        {
            Debug.Log("[Lotes01-06 Master] Iniciando configuración de todos los lotes...");

            // Lote 01
            Debug.Log("[Lotes01-06 Master] Ejecutando Lote 01...");
            Lote01FurnitureSpriteImporter.ConfigureSprites();

            // Lote 04
            Debug.Log("[Lotes01-06 Master] Ejecutando Lote 04...");
            Lote04CarritosDespensaEditor.ImportTextures();

            // Lote 05
            Debug.Log("[Lotes01-06 Master] Ejecutando Lote 05...");
            Lote05DecoracionesImporter.ImportSprites();

            // Lote 06
            Debug.Log("[Lotes01-06 Master] Ejecutando Lote 06...");
            Lote06AccesoriosImporter.ConfigureSprites();
            Lote06AccesoriosImporter.CreatePrefabs();
            Lote06AccesoriosImporter.ValidatePrefabs();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Lotes01-06 Master] Configuración y validación de todos los lotes completada con éxito.");
        }

        public static void RunAllImportersFromBatch()
        {
            try
            {
                RunAllImporters();
                EditorApplication.Exit(0);
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[Lotes01-06 Master] Error en ejecución batch: {ex}");
                EditorApplication.Exit(1);
            }
        }
    }
}
#endif
