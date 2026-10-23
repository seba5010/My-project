using UnityEngine;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Restaurant
{
    /// <summary>
    /// Mantiene la pizarra del "Especial del día" sincronizada con el
    /// ChefSpecialService. El texto y el icono nunca deben anunciar un plato
    /// distinto del que el servicio considera especial.
    /// </summary>
    [DisallowMultipleComponent]
    public class ChefSpecialBlackboard : MonoBehaviour
    {
        [SerializeField] private TextMesh dishLabel;
        [SerializeField] private SpriteRenderer dishIcon;
        [SerializeField] private Sprite fallbackIcon;

        private ChefSpecialService _service;
        private bool _refreshing;

        public void Bind(TextMesh label, SpriteRenderer icon, Sprite fallback = null)
        {
            dishLabel = label;
            dishIcon = icon;
            fallbackIcon = fallback;
            Subscribe();
            Refresh();
        }

        private void Start()
        {
            Subscribe();
            Refresh();
        }

        private void OnDestroy()
        {
            if (_service == null) return;
            _service.OnSpecialSelected -= HandleSpecialSelected;
            _service.OnSpecialCleared -= HandleSpecialCleared;
        }

        private void Subscribe()
        {
            ChefSpecialService service = ChefSpecialService.Instance;
            if (service == null || service == _service) return;
            if (_service != null)
            {
                _service.OnSpecialSelected -= HandleSpecialSelected;
                _service.OnSpecialCleared -= HandleSpecialCleared;
            }
            _service = service;
            _service.OnSpecialSelected += HandleSpecialSelected;
            _service.OnSpecialCleared += HandleSpecialCleared;
        }

        private void HandleSpecialSelected(string recipeId) => Refresh();

        private void HandleSpecialCleared() => Refresh();

        private void Refresh()
        {
            if (_refreshing) return;
            _refreshing = true;
            try
            {
                Subscribe();
                RecipeSO recipe = _service != null ? _service.GetSpecial() : null;
                if (recipe == null && _service != null) recipe = _service.CurrentSpecialRecipe;

                if (dishLabel != null)
                {
                    dishLabel.text = recipe != null && !string.IsNullOrEmpty(recipe.recipeName)
                        ? recipe.recipeName
                        : "Sin especial";
                }

                if (dishIcon != null)
                {
                    Sprite sprite = recipe != null
                        ? (recipe.finishedDishSprite != null ? recipe.finishedDishSprite : recipe.icon)
                        : null;
                    if (sprite == null) sprite = fallbackIcon;
                    dishIcon.sprite = sprite;
                    dishIcon.enabled = sprite != null;
                }
            }
            finally
            {
                _refreshing = false;
            }
        }
    }
}
