#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using VillaDelChef.Core.Editor;
using VillaDelChef.Editor;
using VillaDelChef.EditorTools;

namespace VillaDelChef.EditorTools
{
    public static class Lotes01a06MasterSetup
    {
        [MenuItem("Villa del Chef/Recetario/Lotes 01 a 06 - Ejecutar configuracion completa")]
        public static void RunAllSetup()
        {
            Debug.Log("[MasterSetup] Iniciando configuración de Lotes 01 a 06...");

            try
            {
                Debug.Log("[MasterSetup] 1/6: Configurando Lote 01 (Experimentación)...");
                RecipeExperimentAssetSetup.Configure();
            }
            catch (System.Exception e) { Debug.LogError("[MasterSetup] Error en Lote 01: " + e.Message); }

            try
            {
                Debug.Log("[MasterSetup] 2/6: Importando sprites Lote 02 (Recetario Teléfono)...");
                RecipeBookArtImporter.ImportRecipeBookSprites();
            }
            catch (System.Exception e) { Debug.LogError("[MasterSetup] Error en Lote 02: " + e.Message); }

            try
            {
                Debug.Log("[MasterSetup] 3/6: Configurando Lote 03 (Hojas y Coleccionables)...");
                RecipeBookCollectiblesSetup.Prepare();
            }
            catch (System.Exception e) { Debug.LogError("[MasterSetup] Error en Lote 03: " + e.Message); }

            try
            {
                Debug.Log("[MasterSetup] 4/6: Configurando Lote 04 (Secretos y Pistas)...");
                SecretRecipeAssetSetup.Prepare();
            }
            catch (System.Exception e) { Debug.LogError("[MasterSetup] Error en Lote 04: " + e.Message); }

            try
            {
                Debug.Log("[MasterSetup] 5/6: Creando catálogo Lote 05 (Gastronomía Elquina)...");
                Lote05FoodCatalogSetup.Create();
            }
            catch (System.Exception e) { Debug.LogError("[MasterSetup] Error en Lote 05: " + e.Message); }

            try
            {
                Debug.Log("[MasterSetup] 6/6: Generando perfiles Lote 06 (Mockup del Libro)...");
                RecipeBookMockupSetup.MakeProfiles();
            }
            catch (System.Exception e) { Debug.LogError("[MasterSetup] Error en Lote 06: " + e.Message); }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MasterSetup] Configuración de Lotes 01 a 06 completada con éxito.");
        }
    }
}
#endif
