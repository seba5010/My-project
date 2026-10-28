using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace VillaDelChef.UI
{
    public enum ExteriorUIButtonStyle
    {
        Wood,
        Action,
        Success,
        Danger,
        Parchment
    }

    [Serializable]
    public sealed class ExteriorUIButtonSkin
    {
        public Sprite normal;
        public Sprite highlighted;
        public Sprite pressed;
        public Sprite disabled;
    }

    [Serializable]
    public sealed class ExteriorUIStationHeader
    {
        public string key;
        public Sprite sprite;
    }

    /// <summary>
    /// Catálogo runtime del paquete VillaChef_Menus_Externos_Descarga.
    /// El asset se genera en Resources, pero referencia los PNG originales
    /// ubicados en Art/UI/MenusExternos para no duplicar archivos.
    /// </summary>
    public sealed class ExteriorUITheme : ScriptableObject
    {
        public const string ResourcePath = "UI/ExteriorUITheme";

        private static ExteriorUITheme current;
        public static ExteriorUITheme Current => current != null
            ? current
            : current = Resources.Load<ExteriorUITheme>(ResourcePath);

        public static readonly Color Ink = new Color32(0x32, 0x26, 0x1D, 0xFF);
        public static readonly Color Bark = new Color32(0x51, 0x36, 0x28, 0xFF);

        [Header("HUD y comandas")]
        public Sprite hudPanel;
        public Sprite levelBar;
        public Sprite moneyBar;
        public Sprite clockBar;
        public Sprite orderListPanel;
        public Sprite orderNormal;
        public Sprite orderUrgent;
        public Sprite orderCompleted;
        public Sprite orderCancelled;
        public Sprite patienceTrack;
        public Sprite patienceFill;
        public Sprite pinnedMission;

        [Header("Botones")]
        public ExteriorUIButtonSkin woodButton = new ExteriorUIButtonSkin();
        public ExteriorUIButtonSkin actionButton = new ExteriorUIButtonSkin();
        public ExteriorUIButtonSkin successButton = new ExteriorUIButtonSkin();
        public ExteriorUIButtonSkin dangerButton = new ExteriorUIButtonSkin();
        public ExteriorUIButtonSkin parchmentButton = new ExteriorUIButtonSkin();

        [Header("Cocina y experimentación")]
        public Sprite kitchenWindow;
        public Sprite experimentWindow;
        public Sprite ingredientsPanel;
        public Sprite recipeCard;
        public Sprite ingredientSlotNormal;
        public Sprite ingredientSlotSelected;
        public Sprite ingredientSlotLocked;
        public Sprite ingredientSlotIncompatible;
        public List<ExteriorUIStationHeader> stationHeaders = new List<ExteriorUIStationHeader>();

        [Header("Iconos iniciales")]
        public Sprite coinIcon;
        public Sprite clockIcon;
        public Sprite buildIcon;
        public Sprite inventoryIcon;
        public Sprite missionsIcon;
        public Sprite experimentIcon;
        public Sprite closeIcon;

        public static void Reload()
        {
            current = null;
        }

        public ExteriorUIButtonSkin GetButtonSkin(ExteriorUIButtonStyle style)
        {
            switch (style)
            {
                case ExteriorUIButtonStyle.Action: return actionButton;
                case ExteriorUIButtonStyle.Success: return successButton;
                case ExteriorUIButtonStyle.Danger: return dangerButton;
                case ExteriorUIButtonStyle.Parchment: return parchmentButton;
                default: return woodButton;
            }
        }

        public void ApplyButton(Button button, ExteriorUIButtonStyle style)
        {
            if (button == null) return;
            ExteriorUIButtonSkin skin = GetButtonSkin(style);
            if (skin == null || skin.normal == null) return;

            Image image = button.GetComponent<Image>();
            if (image == null) image = button.gameObject.AddComponent<Image>();
            foreach (Graphic graphic in button.GetComponents<Graphic>())
                if (graphic != image) graphic.enabled = false;
            image.sprite = skin.normal;
            image.type = Image.Type.Sliced;
            image.color = Color.white;
            image.raycastTarget = true;
            button.targetGraphic = image;
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState
            {
                highlightedSprite = skin.highlighted,
                selectedSprite = skin.highlighted,
                pressedSprite = skin.pressed,
                disabledSprite = skin.disabled
            };

            foreach (Text label in button.GetComponentsInChildren<Text>(true))
                label.color = Ink;
        }

        public Sprite GetStationHeader(string stationName)
        {
            if (string.IsNullOrWhiteSpace(stationName)) return null;
            string normalized = stationName.ToLowerInvariant();
            foreach (ExteriorUIStationHeader entry in stationHeaders)
            {
                if (entry != null && entry.sprite != null && !string.IsNullOrEmpty(entry.key) &&
                    normalized.Contains(entry.key.ToLowerInvariant())) return entry.sprite;
            }
            return null;
        }

        public static void ApplySliced(Image image, Sprite sprite, bool raycastTarget = false)
        {
            if (image == null || sprite == null) return;
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.color = Color.white;
            image.raycastTarget = raycastTarget;
        }
    }
}
