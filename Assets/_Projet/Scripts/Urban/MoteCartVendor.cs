using UnityEngine;
using VillaDelChef.Economy;
using VillaDelChef.Interaction;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.URBAN
{
    /// <summary>
    /// Carrito callejero de mote con huesillos de la Plaza Gabriela Mistral (VDC-L6-04B).
    /// Vende una unidad por el precio CLP serializado, registra el gasto con origen
    /// <see cref="CoinSpendSource.Compra"/>, agrega la receta canónica
    /// <c>rec_mote_huesillos</c> al inventario y avisa únicamente por el canal de
    /// notificaciones de esquina del HUD (R14), nunca con modales centrales.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider2D))]
    public sealed class MoteCartVendor : MonoBehaviour, IInteractable
    {
        public const string DefaultItemID = "rec_mote_huesillos";
        public const int DefaultPriceClp = 1500;

        [Header("Identidad del Carrito")]
        [SerializeField] private string displayName = "Mote con Huesillos";

        [Header("Venta")]
        [Tooltip("Precio de una unidad en pesos chilenos (CLP).")]
        [SerializeField, Min(1)] private int priceClp = DefaultPriceClp;
        [SerializeField] private CoinSpendSource spendSource = CoinSpendSource.Compra;
        [Tooltip("Ruta dentro de Resources de la receta canónica que define el ID del ítem.")]
        [SerializeField] private string recipeResourcePath = "Recipes/rec_mote_huesillos";
        [Tooltip("ID de respaldo si no se encuentra el RecipeSO en Resources.")]
        [SerializeField] private string fallbackItemID = DefaultItemID;
        [SerializeField, Min(0.5f)] private float noticeDuration = 4.5f;
        [SerializeField] private bool playCoinSound = true;

        public string DisplayName => displayName;
        public int PriceClp => priceClp;
        public CoinSpendSource SpendSource => spendSource;
        public float NoticeDuration => noticeDuration;

        public string InteractionPrompt =>
            displayName + "\n" + ChileanCurrency.Format(priceClp) + " CLP\n[Tocar para comprar]";

        public bool CanInteract => true;

        public void Interact()
        {
            bool purchased = TryBuyOne(out string message);
            if (purchased && playCoinSound)
                { if (AudioManager.Instance is var audioManagerRef && audioManagerRef != null) audioManagerRef.PlayCoin(); }

            ShowNotice(message);
        }

        /// <summary>
        /// Intenta comprar una unidad usando los managers e ícono canónicos activos.
        /// Devuelve el resultado y el mensaje para el aviso de esquina.
        /// </summary>
        public bool TryBuyOne(out string message)
        {
            return TryBuyOne(out message, null, null, null);
        }

        /// <summary>
        /// Variante testeable de la compra con dependencias opcionales.
        /// Si el cobro se concreta pero no se puede agregar el ítem al inventario,
        /// se revierte el saldo al valor previo.
        /// </summary>
        public bool TryBuyOne(
            out string message,
            EconomyManager economyOverride,
            InventoryManager inventoryOverride,
            RecipeSO recipeOverride = null)
        {
            message = string.Empty;

            if (priceClp <= 0)
            {
                message = "El precio del " + displayName + " no es válido.";
                return false;
            }

            EconomyManager economy = economyOverride != null ? economyOverride : EconomyManager.Instance;
            if (economy == null)
            {
                message = "No se encontró el gestor de monedas para comprar el " + displayName + ".";
                return false;
            }

            InventoryManager inventory = inventoryOverride != null ? inventoryOverride : InventoryManager.Instance;
            if (inventory == null)
            {
                message = "No se encontró el inventario para comprar el " + displayName + ".";
                return false;
            }

            string itemID = ResolveItemID(recipeOverride);
            if (string.IsNullOrWhiteSpace(itemID))
            {
                message = "No se encontró la receta canónica del " + displayName + ".";
                return false;
            }

            int previousCoins = economy.Coins;
            if (!economy.HasCoins(priceClp) || !economy.SpendCoins(priceClp, spendSource))
            {
                message = "No tienes monedas suficientes para el " + displayName +
                          " (" + ChileanCurrency.Format(priceClp) + " CLP).";
                return false;
            }

            if (!inventory.TryAddPurchase(itemID, 1))
            {
                economy.RestoreCoinsSnapshot(previousCoins);
                message = "No se pudo guardar el " + displayName + " en el inventario. No se realizó el cobro.";
                return false;
            }

            if (SaveManager.ExistingInstance is var saveManagerRef && saveManagerRef != null) saveManagerRef.MarkDirty();
            message = "Compraste " + displayName + " por " + ChileanCurrency.Format(priceClp) + " CLP.";
            return true;
        }

        private string ResolveItemID(RecipeSO recipeOverride)
        {
            RecipeSO recipe = recipeOverride;
            if (recipe == null && !string.IsNullOrWhiteSpace(recipeResourcePath))
                recipe = Resources.Load<RecipeSO>(recipeResourcePath);

            if (recipe != null && !string.IsNullOrWhiteSpace(recipe.recipeID))
                return recipe.recipeID.Trim();

            if (!string.IsNullOrWhiteSpace(fallbackItemID))
                return fallbackItemID.Trim();

            return DefaultItemID;
        }

        private void ShowNotice(string message)
        {
            if (string.IsNullOrWhiteSpace(message))
                return;

            HUDController.NotifyPlayer(message, noticeDuration);
        }
    }
}
