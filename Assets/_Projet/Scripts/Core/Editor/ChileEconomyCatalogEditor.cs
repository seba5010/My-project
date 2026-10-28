#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using VillaDelChef.Economy;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTools
{
    public static class ChileEconomyCatalogEditor
    {
        [MenuItem("Villa del Chef/Economia/Guardar precios Chile 2026 en assets")]
        public static void ApplyAndSave()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[ChileEconomy] Guarda los precios desde el editor, fuera de Play Mode.");
                return;
            }

            ChileEconomyPrices.ApplyToLoadedResources();
            int count = 0;
            count += Mark<IngredientSO>("Ingredients");
            count += Mark<RecipeSO>("Recipes");
            count += Mark<FurnitureSO>("Furniture");
            count += Mark<CropSO>("Crops");
            count += Mark<ExpansionSO>("Expansions");
            count += Mark<WorkerSO>("Workers");
            count += Mark<VendorSO>("Vendors");
            count += Mark<QuestSO>("Quests");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ChileEconomy] Precios CLP 2026 guardados en " + count + " ScriptableObjects. Revisa los cambios antes de fusionar.");
        }

        private static int Mark<T>(string directory) where T : UnityEngine.Object
        {
            T[] resources = Resources.LoadAll<T>(directory);
            int count = 0;
            foreach (T resource in resources)
            {
                if (resource == null || !AssetDatabase.Contains(resource)) continue;
                EditorUtility.SetDirty(resource);
                count++;
            }
            return count;
        }
    }
}
#endif
