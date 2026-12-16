using UnityEngine;

namespace VillaDelChef.ScriptableObjects
{
    [CreateAssetMenu(fileName = "NewNPC", menuName = "VillaDelChef/NPC")]
    public class NPCSO : ScriptableObject
    {
        [Header("Identity")]
        public string npcID;
        public string npcName;
        public string roleTitle;

        [Header("Character Reference (Friends Art)")]
        public CharacterSO characterReference;

        [Header("Art")]
        public Sprite portrait;
        public Sprite worldSprite;

        [Header("Animation (Optional)")]
        public RuntimeAnimatorController animatorController;

        [Header("Dialogue")]
        [TextArea(2, 4)]
        public string greetingDialogue = "¡Hola! Bienvenido a mi puesto en Villa del Chef.";

        public Sprite GetPortrait()
        {
            if (portrait != null) return portrait;
            if (characterReference != null && characterReference.portrait != null)
            {
                return characterReference.portrait;
            }
            if (characterReference != null && characterReference.normalPreview != null)
            {
                return characterReference.normalPreview;
            }
            return worldSprite;
        }

        public Sprite GetWorldSprite()
        {
            if (characterReference != null && characterReference.normalMovementSprites != null && characterReference.normalMovementSprites.Length > 0)
            {
                Sprite movementSprite = characterReference.normalMovementSprites[0];
                if (IsUsableWorldSprite(movementSprite)) return movementSprite;
            }
            if (worldSprite != null && IsUsableWorldSprite(worldSprite)) return worldSprite;
            if (characterReference != null && characterReference.normalPreview != null &&
                IsUsableWorldSprite(characterReference.normalPreview))
            {
                return characterReference.normalPreview;
            }
            // Nunca devolver el retrato de UI como sprite de mundo: si no hay arte de mundo válido,
            // el llamador debe dejar el SpriteRenderer deshabilitado.
            return null;
        }

        private bool IsUsableWorldSprite(Sprite candidate)
        {
            if (candidate == null) return false;
            if (portrait != null && candidate == portrait) return false;
            if (characterReference != null && characterReference.portrait != null &&
                candidate == characterReference.portrait)
            {
                return false;
            }
            return true;
        }

        public RuntimeAnimatorController GetAnimator()
        {
            if (characterReference != null && characterReference.normalAnimator != null)
            {
                return characterReference.normalAnimator;
            }
            return animatorController;
        }

        [Header("Associated Vendor Catalog")]
        public VendorSO vendorData;

        [Header("Progression")]
        public int unlockLevel = 1;
    }
}
