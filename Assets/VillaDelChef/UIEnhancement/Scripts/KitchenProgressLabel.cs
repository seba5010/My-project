using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Cooking;
using VillaDelChef.UI;

namespace VillaDelChef.UIEnhancement
{
    /// <summary>Componente opcional para un prefab de HUD existente; no sobreescribe KitchenStationView.</summary>
    public sealed class KitchenProgressLabel : MonoBehaviour
    {
        public CookingStation source;
        public Text remainingLabel;
        public Image fillImage;
        private void Update()
        {
            if (source == null) return;
            if (remainingLabel != null)
                remainingLabel.text = source.State == StationState.Cooking
                    ? KitchenReferenceLayout.Duration(KitchenTimingReadOnly.RemainingCook(source))
                    : source.State.ToString();
            if (fillImage != null && fillImage.type == Image.Type.Filled)
                fillImage.fillAmount = KitchenTimingReadOnly.CookRatio(source);
        }
    }
}
