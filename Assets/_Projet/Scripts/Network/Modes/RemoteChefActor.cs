using System;
using UnityEngine;
using VillaDelChef.Network.Protocol;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Network.Modes
{
    /// <summary>
    /// Representa al segundo jugador (Chef Invitado) en el modo multijugador cooperativo o versus.
    /// Interpola suavemente la posición, sincroniza animación, dirección y plato transportado.
    /// </summary>
    public class RemoteChefActor : MonoBehaviour
    {
        [Header("Visual References")]
        [SerializeField] private SpriteRenderer characterRenderer;
        [SerializeField] private SpriteRenderer heldDishRenderer;
        [SerializeField] private TextMesh nameTagText;

        public string PlayerName { get; private set; } = "Segundo Chef";
        public string CharacterId { get; private set; } = "camilo";

        private Vector3 _targetPosition;
        private Animator _animator;
        private string _currentDishId;

        private void Awake()
        {
            if (characterRenderer == null)
            {
                characterRenderer = GetComponentInChildren<SpriteRenderer>();
                if (characterRenderer == null)
                {
                    var visualGo = new GameObject("Visual");
                    visualGo.transform.SetParent(transform, false);
                    characterRenderer = visualGo.AddComponent<SpriteRenderer>();
                    characterRenderer.sortingOrder = 5;
                }
            }

            if (heldDishRenderer == null)
            {
                var dishGo = new GameObject("HeldDish");
                dishGo.transform.SetParent(transform, false);
                dishGo.transform.localPosition = new Vector3(0, 0.7f, 0);
                heldDishRenderer = dishGo.AddComponent<SpriteRenderer>();
                heldDishRenderer.sortingOrder = 8;
            }

            if (nameTagText == null)
            {
                var textGo = new GameObject("NameTag");
                textGo.transform.SetParent(transform, false);
                textGo.transform.localPosition = new Vector3(0, 1.2f, 0);
                nameTagText = textGo.AddComponent<TextMesh>();
                nameTagText.fontSize = 24;
                nameTagText.characterSize = 0.08f;
                nameTagText.alignment = TextAlignment.Center;
                nameTagText.anchor = TextAnchor.MiddleCenter;
                nameTagText.color = new Color(0.95f, 0.85f, 0.3f);
            }

            _targetPosition = transform.position;
        }

        public void SetupIdentity(string playerName, string characterId, string outfit)
        {
            PlayerName = !string.IsNullOrEmpty(playerName) ? playerName : "Segundo Chef";
            CharacterId = !string.IsNullOrEmpty(characterId) ? characterId : "camilo";

            if (nameTagText != null)
            {
                nameTagText.text = $"★ {PlayerName}";
            }

            var charSo = Characters.CharacterCatalog.Load(CharacterId);
            if (charSo == null || characterRenderer == null) return;
            var traje = Enum.TryParse(outfit, true, out CharacterOutfit pedido) ? pedido : CharacterOutfit.ChefWhite;
            var apariencia = characterRenderer.GetComponent<Characters.CharacterAppearanceController>();
            if (apariencia == null) apariencia = characterRenderer.gameObject.AddComponent<Characters.CharacterAppearanceController>();
            apariencia.ApplyCharacter(charSo, traje);
            _animator = characterRenderer.GetComponent<Animator>();
        }

        public void ApplyTransformSync(TransformSyncPayload payload)
        {
            if (payload == null) return;

            _targetPosition = new Vector3(payload.posX, payload.posY, 0);

            // Sincronizar plato transportado
            if (_currentDishId != payload.heldDishId)
            {
                _currentDishId = payload.heldDishId;
                UpdateHeldDishVisual(_currentDishId);
            }
        }

        private void Update()
        {
            Vector3 falta = _targetPosition - transform.position;
            bool camina = falta.sqrMagnitude > 0.0009f;
            // Por la red llega 12 veces por segundo.
            transform.position = Vector3.Lerp(transform.position, _targetPosition, Time.deltaTime * 14f);
            if (characterRenderer != null) characterRenderer.sortingOrder = Characters.PlayerController.GetDepthSortingOrder(transform.position.y);
            if (_animator == null || !_animator.isActiveAndEnabled || _animator.runtimeAnimatorController == null) return;
            _animator.SetFloat("Speed", camina ? 1f : 0f);
            if (!camina) return;
            bool horizontal = Mathf.Abs(falta.x) >= Mathf.Abs(falta.y);
            _animator.SetFloat("MoveX", horizontal ? Mathf.Sign(falta.x) : 0f);
            _animator.SetFloat("MoveY", horizontal ? 0f : Mathf.Sign(falta.y));
        }

        private void UpdateHeldDishVisual(string recipeId)
        {
            if (heldDishRenderer == null) return;

            if (string.IsNullOrEmpty(recipeId))
            {
                heldDishRenderer.sprite = null;
                heldDishRenderer.enabled = false;
                return;
            }

            var recipe = Resources.Load<RecipeSO>($"Recipes/{recipeId}");
            if (recipe != null && (recipe.finishedDishSprite != null || recipe.icon != null))
            {
                heldDishRenderer.sprite = recipe.finishedDishSprite != null ? recipe.finishedDishSprite : recipe.icon;
                heldDishRenderer.enabled = true;
            }
            else
            {
                heldDishRenderer.enabled = false;
            }
        }
    }
}
