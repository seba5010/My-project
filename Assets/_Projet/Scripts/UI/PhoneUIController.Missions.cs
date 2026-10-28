using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Aplicación dedicada "Misiones de la Villa" dentro del Smartphone (PhoneUIController).
    /// Permite al jugador revisar objetivos, seguir el progreso en tiempo real y reclamar
    /// recompensas de oro y reputación directamente desde el teléfono sin obstruir el centro
    /// del restaurante ni la cocina (Regla Canónica 14 de AGENTS.md).
    /// </summary>
    public sealed partial class PhoneUIController
    {
        public enum MissionTab { Todas, EnCurso, Completadas, Comerciantes }
        private MissionTab currentMissionTab = MissionTab.Todas;
        private Sprite iconMissions;

        private void LoadMissionsResources()
        {
            if (iconMissions == null)
            {
                iconMissions = Resources.Load<Sprite>("UI/Phone/icon_app_missions");
            }
        }

        public void ShowMissions()
        {
            BeginScreen(View.Misiones, "MISIONES DE LA VILLA");
            LoadMissionsResources();

            var questMgr = QuestManager.Instance;
            var quests = questMgr != null && questMgr.activeQuests != null
                ? questMgr.activeQuests.Where(q => q != null && q.questData != null).ToList()
                : new List<ActiveQuest>();

            int activeCount = quests.Count(q => !q.isCompleted);
            int claimableCount = quests.Count(q => questMgr != null && questMgr.IsReadyToClaim(q));
            int completedCount = quests.Count(q => q.isCompleted);

            // 1. Tarjeta de Cabecera con resumen y actitud narrativa
            RectTransform headerCard = AddCard("MissionsHeaderCard", 96, ScreenCreamColor);
            VerticalLayoutGroup hvlg = headerCard.gameObject.AddComponent<VerticalLayoutGroup>();
            hvlg.childAlignment = TextAnchor.MiddleLeft;
            hvlg.childControlWidth = true;
            hvlg.childControlHeight = true;
            hvlg.childForceExpandWidth = true;
            hvlg.childForceExpandHeight = false;
            hvlg.spacing = 3;
            hvlg.padding = new RectOffset(16, 16, 10, 10);

            string claimMsg = claimableCount > 0 ? $" · <color=#2E7D32><b>¡{claimableCount} por reclamar!</b></color>" : "";
            AddLabel(headerCard, $"Objetivos del Restaurante ({activeCount} activas{claimMsg})", 18, TextAnchor.MiddleLeft, GoldenTitle, true, 26);
            string attitudeStr = questMgr != null ? questMgr.playerAttitude.ToString() : "Pragmático";
            AddLabel(headerCard, $"Actitud: <b>{attitudeStr}</b> · Total completadas: {completedCount}", 15, TextAnchor.MiddleLeft, MutedText, false, 22);

            // 2. Barra de Pestañas de Filtrado
            RectTransform tabRow = AddCard("MissionsFilterTabs", 46);
            HorizontalLayoutGroup thlg = tabRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            thlg.spacing = 8;
            thlg.childControlWidth = true;
            thlg.childForceExpandWidth = true;
            thlg.padding = new RectOffset(6, 6, 4, 4);

            CreateMissionFilterPill(tabRow, MissionTab.Todas, "Todas");
            CreateMissionFilterPill(tabRow, MissionTab.EnCurso, $"En Curso ({activeCount})");
            CreateMissionFilterPill(tabRow, MissionTab.Completadas, $"Hechas ({completedCount})");
            CreateMissionFilterPill(tabRow, MissionTab.Comerciantes, "Historias");

            // 3. Filtrar misiones según pestaña
            List<ActiveQuest> filtered = new List<ActiveQuest>();
            switch (currentMissionTab)
            {
                case MissionTab.EnCurso:
                    filtered = quests.Where(q => !q.isCompleted).ToList();
                    break;
                case MissionTab.Completadas:
                    filtered = quests.Where(q => q.isCompleted).ToList();
                    break;
                case MissionTab.Comerciantes:
                    filtered = quests.Where(q => q.isPartOfArc || !string.IsNullOrEmpty(q.merchantID)).ToList();
                    break;
                default:
                    filtered = quests;
                    break;
            }

            if (filtered.Count == 0)
            {
                string emptyMsg = currentMissionTab == MissionTab.Completadas
                    ? "Aún no has completado misiones.\n¡Cocina platos y atiende clientes para avanzar!"
                    : currentMissionTab == MissionTab.Comerciantes
                    ? "Visita a los comerciantes en la plaza para desbloquear historias del Valle de Elqui."
                    : "No hay misiones en esta categoría.\n¡Continúa gestionando tu restaurante!";
                AddInfoText(emptyMsg, 70);
            }
            else
            {
                // Ordenar: primero las listas para reclamar, luego en curso, luego completadas
                var sorted = filtered.OrderByDescending(q => questMgr != null && questMgr.IsReadyToClaim(q))
                                     .ThenBy(q => q.isCompleted)
                                     .ToList();

                foreach (var q in sorted)
                {
                    CreateMissionItemCard(q);
                }
            }

            // 4. Acceso al Libro de Historias desde el canal oficial de Misiones.
            // La narrativa CH01-CH24 vive aquí, sin añadir botones redundantes al HUD.
            StoryCampaignUI storyBook = StoryCampaignUI.ResolveInstance();
            if (storyBook != null)
            {
                CreateButton("Libro de Historias", SageLight, () =>
                {
                    if (opened) TogglePhone();
                    storyBook.Open();
                }, 44);
            }

            // 5. Botón inferior para volver al inicio del smartphone
            CreateButton("Volver al Inicio del Teléfono", SageLight, ShowHome, 44);
        }

        /// <summary>Resumen visible solo después del cobro idempotente en QuestManager.</summary>
        private void ShowMissionRewardSummary(QuestSO questData, ActiveQuest completed)
        {
            if (questData == null || completed == null || !completed.isCompleted) return;
            BeginScreen(View.Misiones, "¡MISIÓN COMPLETADA!");
            RectTransform card = AddCard("QuestRewardSummary", 210, ScreenCreamColor);
            VerticalLayoutGroup layout = card.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(16, 16, 16, 16);
            layout.spacing = 7;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            AddLabel(card, "✓ " + questData.title, 19, TextAnchor.MiddleCenter, DarkText, true, 40);
            AddLabel(card, $"🪙 {Economy.ChileanCurrency.Format(questData.rewardCoins)}  ·  ⭐ {questData.rewardXP} XP",
                17, TextAnchor.MiddleCenter, DarkText, true, 34);
            if (questData.rewardReputation > 0)
                AddLabel(card, "Reputación +" + questData.rewardReputation, 15,
                    TextAnchor.MiddleCenter, DarkText, false, 28);
            if (completed.relationshipChange != 0)
                AddLabel(card, "Relación con comerciante +" + completed.relationshipChange, 15,
                    TextAnchor.MiddleCenter, DarkText, false, 28);
            if (questData.unlockedRecipeReward != null)
                AddLabel(card, "🍲 Receta desbloqueada: " + questData.unlockedRecipeReward.recipeName,
                    15, TextAnchor.MiddleCenter, DarkText, true, 28);
            CreateButton("Volver a Misiones", SageLight, ShowMissions, 48);
            CreateButton("Inicio del Teléfono", SageLight, ShowHome, 44);
        }

        private void CreateMissionFilterPill(RectTransform parent, MissionTab tab, string label)
        {
            bool isActive = currentMissionTab == tab;
            // Norma visual: texto oscuro siempre sobre superficies claras.
            Color bg = isActive ? SageLight : ScreenCreamColor;
            Color textCol = DarkText;

            RectTransform pill = NewUIObject("Pill_" + tab, parent).GetComponent<RectTransform>();
            Image img = pill.gameObject.AddComponent<Image>();
            img.sprite = isActive ? pillActiveSprite : pillInactiveSprite;
            img.type = Image.Type.Sliced;
            img.color = bg;

            Button btn = pill.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() =>
            {
                currentMissionTab = tab;
                ShowMissions();
            });

            Text t = AddFullText(pill, label, 13, TextAnchor.MiddleCenter, textCol, true);
            t.raycastTarget = false;
        }

        private void CreateMissionItemCard(ActiveQuest quest)
        {
            QuestSO data = quest.questData;
            bool canClaim = QuestManager.Instance != null && QuestManager.Instance.IsReadyToClaim(quest);
            // Reservar espacio para fijación y cobro sin recortar botones en móviles.
            int cardHeight = quest.isCompleted ? 124 : (canClaim ? 216 : 176);

            RectTransform card = AddCard("QuestCard_" + data.questID, cardHeight, ScreenCreamColor);
            VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.spacing = 3;
            vlg.padding = new RectOffset(16, 16, 10, 10);

            // Título y Estado
            RectTransform topRow = NewUIObject("TopRow", card).GetComponent<RectTransform>();
            HorizontalLayoutGroup trhlg = topRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            trhlg.childControlWidth = true;
            trhlg.childForceExpandWidth = true;

            string titlePrefix = quest.isPartOfArc ? "📖 " : "📜 ";
            Text titleTxt = AddLabel(topRow, titlePrefix + data.title, 17, TextAnchor.MiddleLeft, GoldenTitle, true, 24);
            titleTxt.rectTransform.anchorMin = new Vector2(0, 0);
            titleTxt.rectTransform.anchorMax = new Vector2(0.72f, 1);

            string badgeStr = quest.isCompleted ? "<color=#2E7D32>✓ Completada</color>"
                            : canClaim ? "<color=#D84315><b>¡Reclamar!</b></color>"
                            : "<color=#E65100>⏳ En curso</color>";
            Text statusTxt = AddLabel(topRow, badgeStr, 14, TextAnchor.MiddleRight, DarkText, true, 24);
            statusTxt.rectTransform.anchorMin = new Vector2(0.72f, 0);
            statusTxt.rectTransform.anchorMax = new Vector2(1, 1);

            // Descripción
            if (!string.IsNullOrEmpty(data.description))
            {
                AddLabel(card, data.description, 14, TextAnchor.MiddleLeft, DarkText, false, 20);
            }

            // Barra de Progreso y Objetivo
            int cur = Mathf.Clamp(quest.currentProgress, 0, data.requiredAmount);
            int target = Mathf.Max(1, data.requiredAmount);
            float progressRatio = Mathf.Clamp01((float)cur / target);

            RectTransform progressRow = NewUIObject("ProgressRow", card).GetComponent<RectTransform>();
            HorizontalLayoutGroup prhlg = progressRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            prhlg.childControlWidth = true;
            prhlg.childForceExpandWidth = true;
            prhlg.spacing = 8;

            // Barra visual
            RectTransform barBg = NewUIObject("ProgressBarBg", progressRow).GetComponent<RectTransform>();
            LayoutElement barLe = barBg.gameObject.AddComponent<LayoutElement>();
            barLe.minHeight = barLe.preferredHeight = 14;
            barLe.minWidth = 240;
            barLe.preferredWidth = 280;
            Image bgImg = barBg.gameObject.AddComponent<Image>();
            bgImg.color = new Color(0.85f, 0.82f, 0.78f, 1f);

            RectTransform barFill = NewUIObject("Fill", barBg).GetComponent<RectTransform>();
            barFill.anchorMin = Vector2.zero;
            barFill.anchorMax = new Vector2(progressRatio, 1f);
            barFill.offsetMin = barFill.offsetMax = Vector2.zero;
            Image fillImg = barFill.gameObject.AddComponent<Image>();
            fillImg.color = quest.isCompleted || canClaim ? new Color(0.18f, 0.65f, 0.32f, 1f) : new Color(0.92f, 0.60f, 0.15f, 1f);

            // Texto numérico
            Text progLabel = AddLabel(progressRow, $"{cur} / {target}", 13, TextAnchor.MiddleRight, MutedText, true, 20);
            progLabel.rectTransform.sizeDelta = new Vector2(80, 20);

            // Recompensas
            string rewardStr = $"Recompensas: 🪙 {Economy.ChileanCurrency.Format(data.rewardCoins)} · ⭐ {data.rewardXP} XP";
            if (quest.relationshipChange != 0)
            {
                rewardStr += $" · ❤️ Relación +{quest.relationshipChange}";
            }
            AddLabel(card, rewardStr, 13, TextAnchor.MiddleLeft, new Color(0.40f, 0.28f, 0.15f), false, 18);

            // El jugador decide qué misión mostrar en el HUD; no hay autoselección.
            if (!quest.isCompleted)
            {
                bool isPinned = QuestManager.Instance != null && QuestManager.Instance.PinnedQuestID == data.questID;
                CreateSmallPillButton(card, isPinned ? "✓ Quitar seguimiento" : "📌 Fijar misión en pantalla", () =>
                {
                    QuestManager manager = QuestManager.Instance;
                    if (manager == null) return;
                    string targetID = manager.PinnedQuestID == data.questID ? "" : data.questID;
                    if (!manager.SetPinnedQuest(targetID)) return;
                    QuestHUDTrackerUI.Instance?.RefreshDisplay();
                    ShowMissions();
                }, SageLight, 44f);
            }

            // Entrega idempotente: no reproducir animaciones si ya se cobró.
            if (canClaim)
            {
                CreateSmallPillButton(card, "✨ ¡Reclamar Recompensa!", () =>
                {
                    QuestManager manager = QuestManager.Instance;
                    if (manager == null || !manager.IsReadyToClaim(quest)) return;
                    manager.CompleteQuest(quest);
                    if (!quest.isCompleted) return;
                    AudioManager.Instance?.PlayCoin();
                    FloatingTextManager.Instance?.ShowGold(data.rewardCoins, Vector3.zero);
                    QuestHUDTrackerUI.Instance?.RefreshDisplay();
                    ShowMissionRewardSummary(data, quest);
                }, SageLight, 48f);
            }
        }
    }
}
