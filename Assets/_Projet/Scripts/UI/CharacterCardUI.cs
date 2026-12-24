using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Componente UI reutilizable para tarjetas de selección de personajes (Friends)
    /// utilizado en HelperIntroDialogUI, StaffMenuUI y pantallas de elenco social (Fase 7.0.2 / 7.0.3 — Secciones 14–23).
    /// </summary>
    public class CharacterCardUI : MonoBehaviour
    {
        [SerializeField] private Image previewImage;
        [SerializeField] private Text nameText;
        [SerializeField] private Text statusText;
        [SerializeField] private Button selectButton;

        public Image PreviewImage => previewImage;
        public Text NameText => nameText;
        public Text StatusText => statusText;
        public Button SelectButton => selectButton;

        public bool HasValidReferences => previewImage != null && nameText != null && statusText != null && selectButton != null;
        public bool IsConfigured { get; private set; }

        /// <summary>
        /// Asigna referencias internas manualmente si la tarjeta fue instanciada dinámicamente sin prefab.
        /// </summary>
        public void SetReferences(Image preview, Text name, Text status, Button button)
        {
            previewImage = preview;
            nameText = name;
            statusText = status;
            selectButton = button;
        }

        /// <summary>
        /// Intenta auto-vincular referencias faltantes por convención de nombres controlada:
        /// - Hijo 'Icon': Image del preview
        /// - Hijo 'Name': Text del nombre
        /// - Hijo 'Status': Text del estado
        /// - Root o hijo 'Button': Componente Button
        /// La búsqueda es jerárquica (R27): soporta elementos encapsulados en marcos
        /// decorativos como 'IconFrame/Icon' y nunca depende de que el hijo sea directo.
        /// </summary>
        public bool TryAutoBindReferences()
        {
            if (previewImage == null)
            {
                var iconChild = FindChildRecursive(transform, "Icon");
                if (iconChild != null) previewImage = iconChild.GetComponent<Image>();
            }

            if (nameText == null)
            {
                var nameChild = FindChildRecursive(transform, "Name");
                if (nameChild != null) nameText = nameChild.GetComponent<Text>();
            }

            if (statusText == null)
            {
                var statusChild = FindChildRecursive(transform, "Status");
                if (statusChild != null) statusText = statusChild.GetComponent<Text>();
            }

            if (selectButton == null)
            {
                selectButton = GetComponent<Button>();
                if (selectButton == null)
                {
                    var btnChild = FindChildRecursive(transform, "Button");
                    if (btnChild != null) selectButton = btnChild.GetComponent<Button>();
                }
            }

            return HasValidReferences;
        }

        private static Transform FindChildRecursive(Transform root, string childName)
        {
            if (root == null) return null;

            Transform direct = root.Find(childName);
            if (direct != null) return direct;

            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindChildRecursive(root.GetChild(i), childName);
                if (found != null) return found;
            }

            return null;
        }

        /// <summary>
        /// Enlaza los datos del personaje a los elementos visuales de la tarjeta.
        /// Retorna true si el binding fue exitoso, false si las referencias están incompletas o corruptas.
        /// </summary>
        public bool Bind(
            CharacterSO character,
            bool isUnavailable,
            System.Action<CharacterSO> onSelected
        )
        {
            if (character == null)
            {
                IsConfigured = false;
                return false;
            }

            if (!HasValidReferences)
            {
                TryAutoBindReferences();
            }

            if (!HasValidReferences)
            {
                Debug.LogError($"[CharacterCardUI] Tarjeta '{gameObject.name}' mal configurada: faltan referencias requeridas (Preview={previewImage != null}, Name={nameText != null}, Status={statusText != null}, Button={selectButton != null}).");
                IsConfigured = false;
                return false;
            }

            // REGLA CRÍTICA: Los comensales/amigos siempre se muestran en preview con ropa normal sin fallback a chef
            previewImage.sprite = (character.GetPreviewSprite(CharacterOutfit.Normal, allowCrossOutfitFallback: false) is var spriteRef && spriteRef != null ? spriteRef
                : character.portrait);
            previewImage.enabled = previewImage.sprite != null;
            previewImage.preserveAspect = true;
            previewImage.color = isUnavailable ? new Color(0.6f, 0.6f, 0.6f, 0.7f) : Color.white;

            if (previewImage.sprite == null)
            {
                Debug.LogError($"[CharacterCardUI] '{character.characterID}' no tiene preview Normal; la tarjeta no puede mostrarse correctamente.");
            }

            nameText.text = character.displayName;
            UIFontHelper.ApplyCozyStyle(nameText, 14, isUnavailable ? Color.gray : Color.white, true);

            statusText.text = isUnavailable ? "En restaurante" : "";
            UIFontHelper.ApplyCozyStyle(statusText, 14, new Color(1f, 0.75f, 0.25f), true);
            ConfigureCaption(nameText);
            ConfigureCaption(statusText);
            statusText.gameObject.SetActive(isUnavailable);

            selectButton.onClick.RemoveAllListeners();
            if (!isUnavailable && onSelected != null)
            {
                selectButton.onClick.AddListener(() => onSelected(character));
            }
            UIFontHelper.SetupButton(selectButton, 1.08f, 0.94f);
            // SetupButton fuerza interactable = true; la disponibilidad del comensal manda.
            selectButton.interactable = !isUnavailable;

            IsConfigured = true;
            return true;
        }

        /// <summary>
        /// Genera una tarjeta procedural completa con jerarquía y layout correctos.
        /// Usado como fallback si no existe prefab o si el prefab asignado está corrupto.
        /// </summary>
        public static GameObject CreateProceduralCard(
            Transform parent,
            CharacterSO character,
            bool isUnavailable,
            System.Action<CharacterSO> onSelected
        )
        {
            GameObject cardGO = new GameObject($"Card_{character.characterID}");
            cardGO.transform.SetParent(parent, false);

            Image cardBg = cardGO.AddComponent<Image>();
            cardBg.color = isUnavailable ? new Color(0.25f, 0.25f, 0.25f, 0.7f) : new Color(0.18f, 0.22f, 0.28f);

            var cardRT = cardGO.GetComponent<RectTransform>();
            cardRT.sizeDelta = new Vector2(114f, 144f);

            Button btn = cardGO.AddComponent<Button>();
            UIFontHelper.SetupButton(btn, 1.08f, 0.94f);

            // Imagen preview
            GameObject iconGO = new GameObject("Icon");
            iconGO.transform.SetParent(cardGO.transform, false);
            Image icon = iconGO.AddComponent<Image>();
            icon.raycastTarget = false;
            var iconRT = iconGO.GetComponent<RectTransform>();
            iconRT.anchorMin = new Vector2(0.5f, 0.80f);
            iconRT.anchorMax = new Vector2(0.5f, 0.80f);
            iconRT.sizeDelta = new Vector2(48f, 48f);

            // Nombre
            GameObject nameGO = new GameObject("Name");
            nameGO.transform.SetParent(cardGO.transform, false);
            Text nameTxt = nameGO.AddComponent<Text>();
            nameTxt.text = character.displayName;
            UIFontHelper.ApplyCozyStyle(nameTxt, 14, Color.white, true);
            nameTxt.alignment = TextAnchor.MiddleCenter;
            nameTxt.raycastTarget = false;
            var nameRT = nameGO.GetComponent<RectTransform>();
            nameRT.anchorMin = new Vector2(0f, 0.30f);
            nameRT.anchorMax = new Vector2(1f, 0.60f);
            nameRT.offsetMin = new Vector2(2f, 0f);
            nameRT.offsetMax = new Vector2(-2f, 0f);

            // Estado
            GameObject statusGO = new GameObject("Status");
            statusGO.transform.SetParent(cardGO.transform, false);
            Text statusTxt = statusGO.AddComponent<Text>();
            statusTxt.text = isUnavailable ? "En restaurante" : "";
            UIFontHelper.ApplyCozyStyle(statusTxt, 14, new Color(1f, 0.75f, 0.25f), true);
            statusTxt.alignment = TextAnchor.MiddleCenter;
            statusTxt.raycastTarget = false;
            var statusRT = statusGO.GetComponent<RectTransform>();
            statusRT.anchorMin = new Vector2(0f, 0f);
            statusRT.anchorMax = new Vector2(1f, 0.30f);
            statusRT.offsetMin = new Vector2(2f, 2f);
            statusRT.offsetMax = new Vector2(-2f, 0f);

            var cardUI = cardGO.AddComponent<CharacterCardUI>();
            cardUI.SetReferences(icon, nameTxt, statusTxt, btn);
            cardUI.Bind(character, isUnavailable, onSelected);

            return cardGO;
        }

        private static void ConfigureCaption(Text label)
        {
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 14;
            label.resizeTextMaxSize = Mathf.Max(14, label.fontSize);
        }
    }
}
