using UnityEngine;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Characters
{
    /// <summary>
    /// Componente reutilizable para aplicar apariencia y animaciones según CharacterSO y CharacterOutfit (Fase 7).
    /// Compatible con el protagonista (Player) y los empleados/ayudantes (Workers).
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class CharacterAppearanceController : MonoBehaviour
    {
        [Header("Current Configuration")]
        [SerializeField] private CharacterSO currentCharacter;
        [SerializeField] private CharacterOutfit currentOutfit = CharacterOutfit.ChefBlack;

        [Header("Components")]
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Animator animator;

        public CharacterSO CurrentCharacter => currentCharacter;
        public CharacterOutfit CurrentOutfit => currentOutfit;

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (animator == null) animator = GetComponent<Animator>();
        }

        /// <summary>
        /// Aplica un personaje y vestuario específicos, actualizando preview estático y AnimatorController.
        /// Si allowCrossOutfitFallback es false, rechaza terminantemente mezclar uniformes de chef en comensales.
        /// </summary>
        public void ApplyCharacter(CharacterSO character, CharacterOutfit outfit, bool allowCrossOutfitFallback = true)
        {
            if (character == null)
            {
                Debug.LogWarning("[CharacterAppearanceController] Intentando aplicar un CharacterSO nulo.");
                return;
            }

            currentCharacter = character;

            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (animator == null) animator = GetComponent<Animator>();

            var runtimeController = character.GetAnimator(outfit, allowCrossOutfitFallback, out var appliedOutfit);
            currentOutfit = appliedOutfit;
            // Limpiar el traje anterior antes de evaluar el animador.
            if (spriteRenderer != null)
            {
                spriteRenderer.sprite = appliedOutfit == CharacterOutfit.Normal ? character.GetIdleSprite(appliedOutfit) : null;
                spriteRenderer.flipX = false;
            }

            // 2. Asignar Animator Controller emparejado exactamente
            if (runtimeController != null)
            {
                if (animator == null) animator = GetComponent<Animator>();
                if (animator == null) animator = gameObject.AddComponent<Animator>();
                animator.runtimeAnimatorController = runtimeController;
                animator.enabled = true;

                // Forzar rebind y evaluación inmediata en t=0 para que el Animator proyecte el frame chibi exacto (Idle)
                try
                {
                    animator.Rebind();
                    animator.Update(0f);
                }
                catch (System.Exception ex)
                {
                    Debug.LogWarning($"[CharacterAppearanceController] Fallo al reiniciar y evaluar el Animator de {character.characterID}: {ex.Message}");
                }
            }
            else if (animator != null)
            {
                animator.runtimeAnimatorController = null;
                animator.enabled = false;
            }

            // Si el Animator aún no proyectó un frame válido, usar el reposo del mismo traje, nunca un retrato.
            if (spriteRenderer != null && (spriteRenderer.sprite == null ||
                spriteRenderer.sprite.rect.width > 500 || spriteRenderer.sprite.rect.height > 500))
            {
                spriteRenderer.sprite = character.GetIdleSprite(appliedOutfit);
            }

            // Respaldo final anti-invisibilidad: si no hay frame de reposo ni Animator válido, usar preview o molde Chibi.
            if (spriteRenderer != null && spriteRenderer.sprite == null)
            {
                spriteRenderer.sprite = character.GetPreviewSprite(appliedOutfit, allowCrossOutfitFallback);
                if (spriteRenderer.sprite == null && allowCrossOutfitFallback)
                {
                    var mold = VillaDelChef.Core.ChibiMoldProvider.GetMoldActionFrames(
                        VillaDelChef.Core.CharacterAction.Idle,
                        VillaDelChef.Core.CharacterDirection.Down);
                    if (mold != null && mold.Length > 0)
                    {
                        spriteRenderer.sprite = mold[0];
                    }
                }
            }

            CalibrateWorldScale();
        }

        public const float TargetWorldHeight = 1.20f;

        private void Start()
        {
            CalibrateWorldScale();
        }

        private void LateUpdate()
        {
            // Salvaguarda canónica continua: mantiene al personaje en escala humana chibi de 1.20 unidades
            // absorbiendo dinámicamente cualquier cambio de fotograma del Animator (Idle, Walk, Cook, etc.)
            if (spriteRenderer != null && spriteRenderer.sprite != null)
            {
                CalibrateWorldScale();
            }
        }

        /// <summary>
        /// Calibra la escala local del personaje para que su altura en unidades de mundo
        /// coincida exactamente con la escala arquitectónica de mesas, sillas y estaciones (~1.20 unidades).
        /// </summary>
        public void CalibrateWorldScale()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer != null && spriteRenderer.sprite != null)
            {
                float currentHeight = spriteRenderer.sprite.rect.height / spriteRenderer.sprite.pixelsPerUnit;
                if (currentHeight > 0.05f)
                {
                    float desiredScale = TargetWorldHeight / currentHeight;
                    if (Mathf.Abs(transform.localScale.y - desiredScale) > desiredScale * 0.04f)
                    {
                        transform.localScale = new Vector3(desiredScale, desiredScale, 1f);
                    }
                }
            }
        }

        /// <summary>
        /// Limpia cualquier vestigio visual previo (sprites, animators o identidades anteriores).
        /// Obligatorio al retornar o extraer comensales del ObjectPool.
        /// </summary>
        public void ResetAppearance()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (animator == null) animator = GetComponent<Animator>();

            if (spriteRenderer != null) spriteRenderer.sprite = null;
            if (animator != null)
            {
                animator.runtimeAnimatorController = null;
                animator.enabled = false;
            }
            currentCharacter = null;
        }

        /// <summary>
        /// Cambia únicamente el vestuario del personaje actual (ej: Alternar ChefBlack <-> ChefWhite).
        /// </summary>
        public void SetOutfit(CharacterOutfit outfit)
        {
            if (currentCharacter != null)
            {
                ApplyCharacter(currentCharacter, outfit);
            }
            else
            {
                currentOutfit = outfit;
            }
        }
    }
}
