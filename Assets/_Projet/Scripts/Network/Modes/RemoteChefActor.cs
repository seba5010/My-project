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
        private Vector2 _lastMoveVector;
        private bool _isCooking;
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

            // Cargar sprite inicial de referencia del personaje
            var charSo = Resources.Load<CharacterSO>($"Characters/{CharacterId}");
            if (charSo != null && characterRenderer != null)
            {
                characterRenderer.sprite = charSo.normalPreview;
            }
        }

        public void ApplyTransformSync(TransformSyncPayload payload)
        {
            if (payload == null) return;

            _targetPosition = new Vector3(payload.posX, payload.posY, 0);
            _lastMoveVector = new Vector2(payload.moveX, payload.moveY);
            _isCooking = payload.isCooking;

            // Voltear sprite según dirección horizontal
            if (characterRenderer != null && Mathf.Abs(payload.moveX) > 0.05f)
            {
                characterRenderer.flipX = payload.moveX < 0;
            }

            // Sincronizar plato transportado
            if (_currentDishId != payload.heldDishId)
            {
                _currentDishId = payload.heldDishId;
                UpdateHeldDishVisual(_currentDishId);
            }
        }

        private void Update()
        {
            // Interpolación suave de posición (Dead-Reckoning ligero)
            transform.position = Vector3.Lerp(transform.position, _targetPosition, Time.deltaTime * 14f);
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
