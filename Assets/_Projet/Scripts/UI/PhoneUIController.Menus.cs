using System;
using UnityEngine;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Construir, Inventario y Almacén se abren solo desde el teléfono (pedido del dueño
    /// 2026-12-24): así la pantalla de juego queda sin botones al costado.
    /// </summary>
    public sealed partial class PhoneUIController
    {
        private void OpenBuildFromPhone() => LeavePhoneAnd(hud => hud.OpenBuildMode());
        private void OpenInventoryFromPhone() => LeavePhoneAnd(hud => hud.ToggleInventory());
        private void OpenStorageFromPhone() => LeavePhoneAnd(hud => hud.OpenStorage());

        private void LeavePhoneAnd(Action<HUDController> open)
        {
            HUDController hud = HUDController.Instance;
            if (hud == null) return;
            ForceClosePhone();
            if (InventoryUI.IsBlockedByPhoneOrTutorial())
            {
                HUDController.NotifyPlayer("Termina primero este paso del tutorial.", 3f);
                return;
            }
            open(hud);
        }

        /// <summary>Cocción sola y, si faltan etapas previas, lo que toma de verdad con la despensa actual.</summary>
        internal static string RecipeTimeText(VillaDelChef.ScriptableObjects.RecipeSO recipe)
        {
            string text = "Cocci\u00f3n: " + recipe.cookTimeSeconds.ToString("0.#") + " s";
            var work = VillaDelChef.Cooking.RecipePreparationTime.EstimateService(recipe);
            if (work.stages <= 0) return text + "\nSin preparaciones previas";
            float total = work.seconds + work.stages * VillaDelChef.Customers.CustomerController.StageHandlingSeconds;
            int rounded = Mathf.CeilToInt(total / 5f) * 5;
            string time = rounded < 60 ? rounded + " s" : (rounded / 60) + " min" + (rounded % 60 > 0 ? " " + (rounded % 60) + " s" : "");
            return text + "\nCon " + work.stages + (work.stages == 1 ? " preparaci\u00f3n previa: " : " preparaciones previas: ") + time;
        }
    }
}
