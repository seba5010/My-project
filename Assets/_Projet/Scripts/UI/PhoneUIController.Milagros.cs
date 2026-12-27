using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Aplicación "Milagros" del Smartphone (VDC-L3-07e).
    /// Lista todos los MiracleSO con icono (R27: Image.enabled = false si sprite es null),
    /// nombre, descripción, duración/recarga/fatiga, estado (bloqueado con progreso de hazaña
    /// vía MiracleManager.GetFeatProgress, desbloqueado o equipado) y botón Equipar.
    /// </summary>
    public sealed partial class PhoneUIController
    {
        private Sprite iconMilagros;

        private void LoadMilagrosResources()
        {
            if (iconMilagros != null) return;

            MiracleSO sample = (Resources.Load<MiracleSO>("Miracles/milagro_enfoque_total") is var miracleSORef && miracleSORef != null ? miracleSORef
                            : Resources.Load<MiracleSO>("Miracles/milagro_manos_rapidas"));
            if (sample != null && sample.icon != null)
            {
                iconMilagros = sample.icon;
                return;
            }

            iconMilagros = LoadSprite("UI/Icons/ui_icon_star_3d");
        }

        public void ShowMilagros()
        {
            if (screenContent == null) EnsureUIBuilt();
            BeginScreen(View.Milagros, "MILAGROS DEL CHEF");
            LoadMilagrosResources();

            // Garantizar RectMask2D en el viewport del scroll (R27 / L3-07e)
            if (contentScroll != null && contentScroll.viewport != null &&
                contentScroll.viewport.GetComponent<RectMask2D>() == null)
            {
                contentScroll.viewport.gameObject.AddComponent<RectMask2D>();
            }

            MiracleManager mgr = MiracleManager.Instance;
            SaveData save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            List<MiracleSO> miracles = CollectMiraclesForPhone(mgr);

            int unlockedCount = 0;
            for (int i = 0; i < miracles.Count; i++)
            {
                if (mgr != null && mgr.IsUnlocked(miracles[i].miracleID))
                    unlockedCount++;
            }

            MiracleSO equipped = mgr != null ? mgr.GetEquippedMiracle() : null;
            string equippedName = equipped != null && !string.IsNullOrWhiteSpace(equipped.miracleName)
                ? equipped.miracleName
                : "Ninguno equipado";

            // 1. Cabecera resumen
            RectTransform headerCard = AddCard("MiraclesHeaderCard", 104, ScreenCreamColor);
            VerticalLayoutGroup hvlg = headerCard.gameObject.AddComponent<VerticalLayoutGroup>();
            hvlg.childAlignment = TextAnchor.MiddleLeft;
            hvlg.childControlWidth = true;
            hvlg.childControlHeight = true;
            hvlg.childForceExpandWidth = true;
            hvlg.childForceExpandHeight = false;
            hvlg.spacing = 4;
            hvlg.padding = new RectOffset(16, 16, 10, 10);

            AddLabel(headerCard, $"Milagros disponibles ({unlockedCount}/{miracles.Count})", 18, TextAnchor.MiddleLeft, GoldenTitle, true, 26);
            AddLabel(headerCard, $"Equipado: <b>{equippedName}</b>", 15, TextAnchor.MiddleLeft, DarkText, false, 22);
            AddLabel(headerCard, "Al terminar un milagro deja fatiga breve y luego recarga.", 14, TextAnchor.MiddleLeft, MutedText, false, 20);

            // 2. Lista de tarjetas de MiracleSO
            if (miracles.Count == 0)
            {
                AddInfoText("Aún no hay milagros registrados en el catálogo.", 72);
            }
            else
            {
                for (int i = 0; i < miracles.Count; i++)
                {
                    CreateMiracleItemCard(miracles[i], mgr, save);
                }
            }

            // 3. Botón volver al inicio
            CreateButton("Volver al Inicio del Teléfono", SageLight, ShowHome, 44);
        }

        private static List<MiracleSO> CollectMiraclesForPhone(MiracleManager mgr)
        {
            var result = new List<MiracleSO>();
            if (mgr != null)
            {
                IReadOnlyList<MiracleSO> all = mgr.GetAllMiracles();
                if (all != null)
                {
                    for (int i = 0; i < all.Count; i++)
                    {
                        if (all[i] != null && !result.Contains(all[i]))
                            result.Add(all[i]);
                    }
                }
            }

            if (result.Count == 0)
            {
                MiracleSO[] loaded = Resources.LoadAll<MiracleSO>("Miracles");
                for (int i = 0; i < loaded.Length; i++)
                {
                    if (loaded[i] != null && !result.Contains(loaded[i]))
                        result.Add(loaded[i]);
                }
                result.Sort((a, b) =>
                {
                    int lvl = a.unlockLevel.CompareTo(b.unlockLevel);
                    return lvl != 0 ? lvl : string.CompareOrdinal(a.miracleName, b.miracleName);
                });
            }

            return result;
        }

        private void CreateMiracleItemCard(MiracleSO miracle, MiracleManager mgr, SaveData save)
        {
            if (miracle == null) return;

            bool isUnlocked = mgr != null && mgr.IsUnlocked(miracle.miracleID);
            bool isEquipped = isUnlocked && mgr != null && mgr.EquippedMiracleID == miracle.miracleID;
            float cardHeight = isUnlocked ? 256f : 238f;

            RectTransform card = AddCard("MiracleCard_" + miracle.miracleID, cardHeight, ScreenCreamColor);
            VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.spacing = 5;
            vlg.padding = new RectOffset(14, 14, 10, 10);

            // Fila superior: ícono + nombre + estado
            RectTransform topRow = NewUIObject("TopRow", card).GetComponent<RectTransform>();
            HorizontalLayoutGroup thlg = topRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            thlg.childAlignment = TextAnchor.MiddleLeft;
            thlg.childControlWidth = false;
            thlg.childControlHeight = true;
            thlg.childForceExpandWidth = false;
            thlg.childForceExpandHeight = false;
            thlg.spacing = 10;
            LayoutElement topLe = topRow.gameObject.AddComponent<LayoutElement>();
            topLe.minHeight = topLe.preferredHeight = 52;

            // Ícono con blindaje R27 (Image.enabled = false si sprite es null)
            RectTransform iconSlot = NewUIObject("MiracleIcon", topRow).GetComponent<RectTransform>();
            LayoutElement iconLe = iconSlot.gameObject.AddComponent<LayoutElement>();
            iconLe.minWidth = iconLe.preferredWidth = 48;
            iconLe.minHeight = iconLe.preferredHeight = 48;
            Image iconImg = iconSlot.gameObject.AddComponent<Image>();
            iconImg.sprite = miracle.icon;
            iconImg.color = Color.white;
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;
            iconImg.enabled = miracle.icon != null;

            RectTransform titleCol = NewUIObject("TitleCol", topRow).GetComponent<RectTransform>();
            LayoutElement titleColLe = titleCol.gameObject.AddComponent<LayoutElement>();
            titleColLe.minWidth = 250;
            titleColLe.preferredWidth = 310;
            titleColLe.flexibleWidth = 1;
            VerticalLayoutGroup titleVlg = titleCol.gameObject.AddComponent<VerticalLayoutGroup>();
            titleVlg.childAlignment = TextAnchor.MiddleLeft;
            titleVlg.childControlWidth = true;
            titleVlg.childControlHeight = true;
            titleVlg.childForceExpandWidth = true;
            titleVlg.childForceExpandHeight = false;
            titleVlg.spacing = 2;

            string displayName = string.IsNullOrWhiteSpace(miracle.miracleName) ? miracle.miracleID : miracle.miracleName;
            AddLabel(titleCol, displayName, 17, TextAnchor.MiddleLeft, GoldenTitle, true, 24);

            string statusText = isEquipped
                ? "<color=#1B5E20><b>✓ Equipado</b></color>"
                : isUnlocked
                    ? "<color=#2E7D32>Desbloqueado</color>"
                    : "<color=#8D4B16>Bloqueado</color>";
            AddLabel(titleCol, statusText, 14, TextAnchor.MiddleLeft, DarkText, true, 24);

            // Descripción
            string desc = string.IsNullOrWhiteSpace(miracle.description)
                ? "Habilidad especial del chef durante el servicio."
                : miracle.description;
            AddLabel(card, desc, 14, TextAnchor.UpperLeft, DarkText, false, 44);

            // Duración / Recarga / Fatiga
            string statsLine = $"Duración: {Mathf.RoundToInt(miracle.duration)} s · Recarga: {Mathf.RoundToInt(miracle.cooldown)} s · Fatiga: {Mathf.RoundToInt(miracle.fatigueDuration)} s";
            AddLabel(card, statsLine, 14, TextAnchor.MiddleLeft, MutedText, false, 36);

            // Progreso de hazaña si está bloqueado, o explicación de disponibilidad si está desbloqueado
            if (!isUnlocked)
            {
                string featLine = mgr == null
                    ? "Gestor de milagros no disponible en esta escena."
                    : FormatMiracleFeatProgress(miracle, save);
                Text featLabel = AddLabel(card, featLine, 14, TextAnchor.MiddleLeft, GoldenTitle, true, 34);
                featLabel.gameObject.name = "MiracleAvailabilityReason";
            }
            else
            {
                string reasonText = BuildMiracleAvailabilityReason(miracle, mgr, isEquipped, out Color reasonColor);
                Text reasonLabel = AddLabel(card, reasonText, 14, TextAnchor.MiddleLeft, reasonColor, true, 38);
                reasonLabel.gameObject.name = "MiracleAvailabilityReason";
            }

            // Botón Equipar
            RectTransform btnObj = NewUIObject("EquipButton_" + miracle.miracleID, card).GetComponent<RectTransform>();
            LayoutElement btnLe = btnObj.gameObject.AddComponent<LayoutElement>();
            btnLe.minHeight = btnLe.preferredHeight = 44;
            Image btnImg = btnObj.gameObject.AddComponent<Image>();
            Color btnBg = isEquipped ? SageLight : (isUnlocked ? EmeraldGreen : new Color(0.76f, 0.73f, 0.69f, 1f));
            btnImg.color = btnBg;
            ApplyButtonFrame(btnObj.gameObject, isUnlocked && !isEquipped);
            EnsureTouchHeight(btnImg, btnLe.minHeight);
            Button btn = btnObj.gameObject.AddComponent<Button>();
            btn.targetGraphic = btnImg;
            btn.interactable = isUnlocked && !isEquipped;

            string btnCaption = isEquipped ? "Equipado" : (isUnlocked ? "Equipar" : "Bloqueado");
            Color btnTextColor = isUnlocked && !isEquipped ? Color.white : DarkText;
            Text btnLabel = AddFullText(btnObj, btnCaption, 15, TextAnchor.MiddleCenter, btnTextColor, true);
            btnLabel.raycastTarget = false;

            if (isUnlocked && !isEquipped)
            {
                string targetId = miracle.miracleID;
                string targetName = displayName;
                bool equipTriggered = false;
                btn.onClick.AddListener(() =>
                {
                    if (equipTriggered) return;
                    equipTriggered = true;
                    btn.interactable = false;

                    if (MiracleManager.Instance != null && MiracleManager.Instance.EquipMiracle(targetId))
                    {
                        if (AudioManager.Instance is var audioManagerRef && audioManagerRef != null) audioManagerRef.PlayButtonClick();
                        SetStatus($"Milagro equipado: {targetName}");
                        ShowMilagros();
                    }
                    else
                    {
                        equipTriggered = false;
                        btn.interactable = true;
                    }
                });
            }
        }

        private static string BuildMiracleAvailabilityReason(MiracleSO miracle, MiracleManager mgr, bool isEquipped, out Color textColor)
        {
            if (MiracleManager.IsChefVsChefMatchActive())
            {
                textColor = new Color(0.55f, 0.24f, 0.12f, 1f);
                return "No disponible durante una partida Chef VS Chef.";
            }

            if (mgr != null && mgr.IsMiracleActive)
            {
                MiracleSO active = mgr.GetActiveMiracle();
                if (active != null && active.miracleID == miracle.miracleID)
                {
                    textColor = EmeraldGreen;
                    return $"Activo ahora ({Mathf.CeilToInt(mgr.GetActiveMiracleTimeRemaining())} s restantes).";
                }
                string activeName = active != null && !string.IsNullOrWhiteSpace(active.miracleName) ? active.miracleName : "otro milagro";
                textColor = new Color(0.55f, 0.24f, 0.12f, 1f);
                return $"No se puede usar: ya está activo {activeName}.";
            }

            if (mgr != null && mgr.IsInFatigue)
            {
                textColor = new Color(0.55f, 0.24f, 0.12f, 1f);
                return $"No se puede usar: chef en fatiga ({Mathf.CeilToInt(mgr.GetFatigueRemaining())} s).";
            }

            if (mgr != null && mgr.IsOnCooldown(miracle.miracleID))
            {
                textColor = new Color(0.55f, 0.24f, 0.12f, 1f);
                return $"No se puede usar: en recarga ({Mathf.CeilToInt(mgr.GetCooldownRemaining(miracle.miracleID))} s).";
            }

            if (RestaurantOperatingManager.Instance != null && !RestaurantOperatingManager.Instance.IsOpen)
            {
                textColor = new Color(0.55f, 0.24f, 0.12f, 1f);
                return "No se puede usar con el restaurante cerrado.";
            }

            textColor = isEquipped ? EmeraldGreen : MutedText;
            return isEquipped
                ? "Listo para activar desde el botón de Milagro en el HUD."
                : "Desbloqueado. Pulsa Equipar para usarlo desde el HUD.";
        }

        private static string FormatMiracleFeatProgress(MiracleSO miracle, SaveData save)
        {
            int progress = MiracleManager.GetFeatProgress(save, miracle.unlockFeat);
            int target = Mathf.Max(0, miracle.unlockFeatTarget);

            switch (miracle.unlockFeat)
            {
                case MiracleSO.MiracleFeat.ClientesAtendidos:
                    return $"Hazaña: {progress}/{target} clientes atendidos";
                case MiracleSO.MiracleFeat.RecetasDesbloqueadas:
                    return $"Hazaña: {progress}/{target} recetas desbloqueadas";
                case MiracleSO.MiracleFeat.NivelAlcanzado:
                    return $"Hazaña: Nivel {progress}/{target}";
                default:
                    return miracle.unlockLevel > 1
                        ? $"Requiere nivel {miracle.unlockLevel}"
                        : "Hazaña pendiente";
            }
        }
    }
}
