#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using VillaDelChef.Cooking;
using VillaDelChef.Inventory;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTools
{
    public static class KitchenFlowValidation
    {
        [MenuItem("Tools/Villa del Chef/QA/Validate Kitchen Flow Rules")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Ejecuta esta prueba fuera de Play.");
            UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
            int passed = 0;
            void Check(bool ok, string name) { if (!ok) throw new Exception("Kitchen QA: " + name); passed++; }
            Check((int)StationState.Idle == 0 && (int)StationState.Cooking == 1 && (int)StationState.DishReady == 2, "Compatibilidad enum");
            Check(CookingRules.GracePeriod(10, 0) == 60, "Ventana mínima");
            Check(CookingRules.GracePeriod(120, 0) == 240, "Ventana proporcional");
            Check(CookingRules.GracePeriod(120, 12) == 12, "Ventana configurada");
            Check(CookingRules.MasteryStars(2) == 0 && CookingRules.MasteryStars(3) == 1, "Primer umbral");
            Check(CookingRules.MasteryStars(7) == 1 && CookingRules.MasteryStars(8) == 2, "Segundo umbral");
            Check(CookingRules.MasteryStars(19) == 2 && CookingRules.MasteryStars(20) == 3, "Tercer umbral");
            Check(Mathf.Approximately(CookingRules.EffectiveCookTime(100, 3), 85), "Eficiencia de maestría");
            Check(CookingRules.ReadyAgeAfterOffline(20, 30, 0, true, 5) == 0, "Cocción incompleta al cargar");
            Check(CookingRules.ReadyAgeAfterOffline(20, 30, 0, true, 20) == 10, "Exceso pasa a ventana listo");
            Check(CookingRules.ReadyAgeAfterOffline(30, 30, 15, false, 20) == 35, "No reiniciar ventana de listo");
            var legacy = JsonUtility.FromJson<CookingStationSaveEntry>("{\"isReadyToCollect\":true,\"currentTimer\":30,\"totalTimer\":30}");
            Check(legacy.isReadyToCollect && !legacy.isBurnt && legacy.readyElapsed == 0, "Leer snapshot antiguo");
            var burnt = new CookingStationSaveEntry { isBurnt = true, readyElapsed = 88, collectionGraceSeconds = 60 };
            var roundTrip = JsonUtility.FromJson<CookingStationSaveEntry>(JsonUtility.ToJson(burnt));
            Check(roundTrip.isBurnt && roundTrip.readyElapsed == 88 && roundTrip.collectionGraceSeconds == 60, "Persistencia quemado");

            var go = new GameObject("KitchenQA_Inventory");
            var ingredient = ScriptableObject.CreateInstance<IngredientSO>();
            try
            {
                ingredient.ingredientID = "qa_tomate";
                var inventory = go.AddComponent<InventoryManager>();
                inventory.AddItem("qa_tomate", 3);
                var repeated = new List<IngredientRequirement> {
                    new IngredientRequirement { ingredient = ingredient, amount = 2 },
                    new IngredientRequirement { ingredient = ingredient, amount = 2 } };
                Check(!inventory.HasIngredients(repeated), "Sumar requisitos repetidos");
                Check(!inventory.ConsumeIngredients(repeated) && inventory.GetItemCount("qa_tomate") == 3, "Sin débito parcial al fallar");
                repeated[1].amount = 1;
                Check(inventory.ConsumeIngredients(repeated) && inventory.GetItemCount("qa_tomate") == 0, "Consumir tanda una sola vez");
                Check(!inventory.HasIngredients(new List<IngredientRequirement> { null }), "Rechazar fila nula");
                Check(inventory.ConsumeIngredients(null), "Receta sin requisitos no lanza excepción");
            }
            finally { UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(ingredient); }
            Debug.Log($"[KitchenFlowValidation] {passed} comprobaciones aprobadas. Falta validar recorridos, UI y guardado real en Play/Android.");
        }
    }
}
#endif
