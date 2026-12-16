using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Aplicación dedicada "Misiones de la Villa" dentro del Smartphone (PhoneUIController).
    /// Permite al jugador revisar objetivos por pestaña (Historia, Comerciantes, Diarias y Hechas),
    /// consultar la racha y bono diario de L3-01, seguir el progreso en tiempo real y cobrar
    /// recompensas directamente desde el teléfono sin obstruir el centro del restaurante (R14).
    /// </summary>
    public sealed partial class PhoneUIController
    {
        public enum MissionTab
        {
            Historia = 0,
            Comerciantes = 1,
            Diarias = 2,
            Hechas = 3,
            // Valores heredados conservados para preservar compatibilidad de API pública
            Todas = 4,
            EnCurso = 5,
            Completadas = 6
        }

        private MissionTab currentMissionTab = MissionTab.Historia;
        private Sprite iconMissions;

        public MissionTab CurrentMissionTab => NormalizeMissionTab(currentMissionTab);

        public static MissionTab NormalizeMissionTab(MissionTab tab)
        {
            switch (tab)
            {
                case MissionTab.Todas:
                case MissionTab.EnCurso:
                    return MissionTab.Historia;
                case MissionTab.Completadas:
                    return MissionTab.Hechas;
                default:
                    return tab;
            }
        }

        public void SelectMissionTab(MissionTab tab)
        {
            currentMissionTab = NormalizeMissionTab(tab);
            ShowMissions();
        }

        public static bool IsMerchantMission(ActiveQuest quest)
        {
            if (quest == null || quest.questData == null) return false;
            return quest.isPartOfArc
                || !string.IsNullOrEmpty(quest.merchantID)
                || quest.questData.isPartOfArc
                || !string.IsNullOrEmpty(quest.questData.merchantID)
                || quest.questData.category == QuestCategory.Comerciante;
        }

        public static bool IsDailyMission(ActiveQuest quest)
        {
            if (quest == null || quest.questData == null) return false;
            if (IsMerchantMission(quest)) return false;
            return QuestManager.GetEffectiveCategory(quest.questData) == QuestCategory.Diaria;
        }

        public static bool IsStoryMission(ActiveQuest quest)
        {
            if (quest == null || quest.questData == null) return false;
            if (IsMerchantMission(quest)) return false;
            return QuestManager.GetEffectiveCategory(quest.questData) == QuestCategory.Historia;
        }

        public static int GetClaimableMissionsCount(QuestManager questMgr = null)
        {
            QuestManager mgr = questMgr != null ? questMgr : QuestManager.Instance;
            if (mgr == null || mgr.activeQuests == null) return 0;

            int count = 0;
            for (int i = 0; i < mgr.activeQuests.Count; i++)
            {
                ActiveQuest q = mgr.activeQuests[i];
                if (q != null && q.questData != null && !q.isCompleted && mgr.IsReadyToClaim(q))
                {
                    count++;
                }
            }
            return count;
        }

        public static int GetPendingDailyMissionsCount(QuestManager questMgr = null)
        {
            QuestManager mgr = questMgr != null ? questMgr : QuestManager.Instance;
            if (mgr == null || mgr.activeQuests == null) return 0;

            int count = 0;
            for (int i = 0; i < mgr.activeQuests.Count; i++)
            {
                ActiveQuest q = mgr.activeQuests[i];
                if (q != null && q.questData != null && !q.isCompleted && IsDailyMission(q))
                {
                    count++;
                }
            }
            return count;
        }

        public static List<ActiveQuest> FilterMissionsForTab(IEnumerable<ActiveQuest> quests, MissionTab tab)
        {
            var result = new List<ActiveQuest>();
            if (quests == null) return result;

            MissionTab normalized = NormalizeMissionTab(tab);
            foreach (ActiveQuest q in quests)
            {
                if (q == null || q.questData == null) continue;
                switch (normalized)
                {
                    case MissionTab.Historia:
                        if (!q.isCompleted && IsStoryMission(q))
                            result.Add(q);
                        break;
                    case MissionTab.Comerciantes:
                        if (!q.isCompleted && IsMerchantMission(q))
                            result.Add(q);
                        break;
                    case MissionTab.Diarias:
                        if (IsDailyMission(q))
                            result.Add(q);
                        break;
                    case MissionTab.Hechas:
                        if (q.isCompleted)
                            result.Add(q);
                        break;
                }
            }
            return result;
        }

        public static void GetDailyStreakDisplayInfo(
            QuestManager questMgr,
            SaveData save,
            IReadOnlyList<ActiveQuest> dailyQuests,
            out int currentStreak,
            out int todayBonusCoins,
            out bool bonusClaimedToday,
            out int completedToday,
            out int totalToday)
        {
            currentStreak = questMgr != null
                ? questMgr.DailyStreak
                : (save != null ? Mathf.Max(0, save.dailyStreak) : 0);

            bonusClaimedToday = questMgr != null
                ? questMgr.DailyBonusClaimedToday
                : (save != null && save.dailyBonusClaimedToday);

            if (bonusClaimedToday)
            {
                todayBonusCoins = QuestManager.CalculateDailyStreakBonus(Mathf.Max(1, currentStreak));
            }
            else
            {
                int projectedStreak;
                if (save != null && save.dailyQuestsDay > 0 && save.lastDailyStreakDay > 0)
                {
                    projectedStreak = (save.lastDailyStreakDay == save.dailyQuestsDay - 1 && currentStreak > 0)
                        ? currentStreak + 1
                        : 1;
                }
                else if (currentStreak > 0)
                {
                    projectedStreak = currentStreak + 1;
                }
                else
                {
                    projectedStreak = 1;
                }

                todayBonusCoins = QuestManager.CalculateDailyStreakBonus(projectedStreak);
            }

            completedToday = 0;
            totalToday = 0;

            if (dailyQuests != null && dailyQuests.Count > 0)
            {
                totalToday = dailyQuests.Count;
                for (int i = 0; i < dailyQuests.Count; i++)
                {
                    if (dailyQuests[i] != null && dailyQuests[i].isCompleted)
                        completedToday++;
                }
            }
            else if (save != null && save.dailyQuestIDs != null && save.dailyQuestIDs.Count > 0)
            {
                totalToday = save.dailyQuestIDs.Count;
                if (save.dailyCompletedQuestIDs != null)
                {
                    for (int i = 0; i < save.dailyQuestIDs.Count; i++)
                    {
                        if (save.dailyCompletedQuestIDs.Contains(save.dailyQuestIDs[i]))
                            completedToday++;
                    }
                }
            }

            if (totalToday <= 0)
            {
                totalToday = QuestManager.DailyQuestsPerDay;
            }
            completedToday = Mathf.Clamp(completedToday, 0, totalToday);
        }

        private void LoadMissionsResources()
        {
            if (iconMissions == null)
            {
                iconMissions = Resources.Load<Sprite>("UI/Phone/icon_app_missions");
            }
        }

        public void ShowMissions()
        {
            if (screenContent == null) EnsureUIBuilt();
            currentMissionTab = NormalizeMissionTab(currentMissionTab);

            BeginScreen(View.Misiones, "MISIONES DE LA VILLA");
            LoadMissionsResources();

            // Garantizar RectMask2D en el viewport del scroll (R27)
            if (contentScroll != null && contentScroll.viewport != null &&
                contentScroll.viewport.GetComponent<RectMask2D>() == null)
            {
                contentScroll.viewport.gameObject.AddComponent<RectMask2D>();
            }

            var questMgr = QuestManager.Instance;
            var save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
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

            string claimMsg = claimableCount > 0 ? $" · <color=#2E7D32><b>¡{claimableCount} para cobrar!</b></color>" : "";
            AddLabel(headerCard, $"Objetivos del Restaurante ({activeCount} activas{claimMsg})", 18, TextAnchor.MiddleLeft, GoldenTitle, true, 26);
            string attitudeStr = questMgr != null ? questMgr.playerAttitude.ToString() : "Pragmático";
            AddLabel(headerCard, $"Actitud: <b>{attitudeStr}</b> · Completadas: {completedCount}", 15, TextAnchor.MiddleLeft, MutedText, false, 22);

            // 2. Barra de Pestañas de Filtrado: Historia | Comerciantes | Diarias | Hechas
            RectTransform tabRow = AddCard("MissionsFilterTabs", 48);
            HorizontalLayoutGroup thlg = tabRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            thlg.spacing = 6;
            thlg.childControlWidth = true;
            thlg.childControlHeight = true;
            thlg.childForceExpandWidth = true;
            thlg.childForceExpandHeight = true;
            thlg.padding = new RectOffset(6, 6, 4, 4);

            int pendingDailiesCount = GetPendingDailyMissionsCount(questMgr);

            CreateMissionFilterPill(tabRow, MissionTab.Historia, "Historia", 1.0f);
            CreateMissionFilterPill(tabRow, MissionTab.Comerciantes, "Comerciantes", 1.35f);
            CreateMissionFilterPill(tabRow, MissionTab.Diarias, "Diarias", 0.95f, pendingDailiesCount);
            CreateMissionFilterPill(tabRow, MissionTab.Hechas, "Hechas", 0.95f);

            // 3. Filtrar misiones según pestaña activa
            List<ActiveQuest> filtered = FilterMissionsForTab(quests, currentMissionTab);

            // 3b. Panel de Racha y Bono del Día en la pestaña Diarias (L3-01)
            if (currentMissionTab == MissionTab.Diarias)
            {
                CreateDailyStreakCard(questMgr, save, filtered);
            }

            if (filtered.Count == 0)
            {
                string emptyMsg = currentMissionTab == MissionTab.Hechas
                    ? "Aún no has completado misiones.\n¡Cocina platos y atiende clientes para avanzar!"
                    : currentMissionTab == MissionTab.Comerciantes
                    ? "Visita a los comerciantes en la plaza para desbloquear sus arcos del Valle de Elqui."
                    : currentMissionTab == MissionTab.Diarias
                    ? "No hay encargos diarios activos hoy.\nVuelve al iniciar el siguiente día de servicio."
                    : "No hay misiones de historia activas en este momento.\n¡Sigue cocinando y subiendo de nivel!";
                AddInfoText(emptyMsg, 74);
            }
            else
            {
                // Ordenar: primero listas para cobrar, luego en curso, luego completadas; desempate por capítulo y orden
                var sorted = filtered
                    .OrderByDescending(q => questMgr != null && questMgr.IsReadyToClaim(q))
                    .ThenBy(q => q.isCompleted)
                    .ThenBy(q => q.questData.chapter)
                    .ThenBy(q => q.questData.sortOrder)
                    .ToList();

                foreach (var q in sorted)
                {
                    CreateMissionItemCard(q);
                }
            }

            // 4. Acceso al Libro de Historias desde el canal oficial de Misiones.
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

        private void CreateDailyStreakCard(QuestManager questMgr, SaveData save, IReadOnlyList<ActiveQuest> dailyQuests)
        {
            GetDailyStreakDisplayInfo(
                questMgr,
                save,
                dailyQuests,
                out int currentStreak,
                out int todayBonusCoins,
                out bool bonusClaimedToday,
                out int completedToday,
                out int totalToday);

            RectTransform card = AddCard("DailyStreakCard", 122, SageLight);
            VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.spacing = 4;
            vlg.padding = new RectOffset(16, 16, 10, 10);

            string dayLabel = currentStreak == 1 ? "día" : "días";
            Text streakTxt = AddLabel(
                card,
                $"Racha diaria: {currentStreak} {dayLabel}  ·  Hoy: {completedToday}/{totalToday}",
                16,
                TextAnchor.MiddleLeft,
                GoldenTitle,
                true,
                24);
            streakTxt.gameObject.name = "DailyStreakLabel";

            string bonusStr = bonusClaimedToday
                ? $"Bono del día: +{ChileanCurrency.Format(todayBonusCoins)} (¡Cobrado hoy!)"
                : $"Bono del día ({totalToday}/{totalToday}): +{ChileanCurrency.Format(todayBonusCoins)}";
            Text bonusTxt = AddLabel(
                card,
                bonusStr,
                15,
                TextAnchor.MiddleLeft,
                DarkText,
                true,
                22);
            bonusTxt.gameObject.name = "DailyBonusLabel";

            // Barra de progreso de encargos diarios completados hoy
            float ratio = totalToday > 0 ? Mathf.Clamp01((float)completedToday / totalToday) : 0f;
            RectTransform barBg = NewUIObject("DailyProgressBarBg", card).GetComponent<RectTransform>();
            LayoutElement barLe = barBg.gameObject.AddComponent<LayoutElement>();
            barLe.minHeight = barLe.preferredHeight = 14;
            Image bgImg = barBg.gameObject.AddComponent<Image>();
            bgImg.color = new Color(0.85f, 0.82f, 0.78f, 1f);
            bgImg.raycastTarget = false;

            RectTransform barFill = NewUIObject("Fill", barBg).GetComponent<RectTransform>();
            barFill.anchorMin = Vector2.zero;
            barFill.anchorMax = new Vector2(ratio, 1f);
            barFill.offsetMin = barFill.offsetMax = Vector2.zero;
            Image fillImg = barFill.gameObject.AddComponent<Image>();
            fillImg.color = bonusClaimedToday || completedToday >= totalToday
                ? EmeraldGreen
                : WarmAmber;
            fillImg.raycastTarget = false;

            string subNote = bonusClaimedToday
                ? "Vuelve mañana para mantener tu racha activa."
                : "Completa los encargos de hoy para sumar racha y cobrar el bono.";
            AddLabel(card, subNote, 14, TextAnchor.MiddleLeft, MutedText, false, 20);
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
            AddLabel(card, $"{ChileanCurrency.Format(questData.rewardCoins)}  ·  {questData.rewardXP} XP",
                17, TextAnchor.MiddleCenter, DarkText, true, 34);
            if (questData.rewardReputation > 0)
                AddLabel(card, "Reputación +" + questData.rewardReputation, 15,
                    TextAnchor.MiddleCenter, DarkText, false, 28);
            if (completed.relationshipChange != 0)
                AddLabel(card, "Relación con comerciante +" + completed.relationshipChange, 15,
                    TextAnchor.MiddleCenter, DarkText, false, 28);
            if (questData.unlockedRecipeReward != null)
                AddLabel(card, "Receta desbloqueada: " + questData.unlockedRecipeReward.recipeName,
                    15, TextAnchor.MiddleCenter, DarkText, true, 28);
            CreateButton("Volver a Misiones", SageLight, ShowMissions, 48);
            CreateButton("Inicio del Teléfono", SageLight, ShowHome, 44);
        }

        private void CreateMissionFilterPill(RectTransform parent, MissionTab tab, string label, float flexibleWidth = 1f, int badgeCount = 0)
        {
            bool isActive = CurrentMissionTab == tab;
            // Norma visual: texto oscuro siempre sobre superficies claras.
            Color bg = isActive ? SageLight : ScreenCreamColor;
            Color textCol = DarkText;

            RectTransform pill = NewUIObject("Pill_" + tab, parent).GetComponent<RectTransform>();
            LayoutElement le = pill.gameObject.AddComponent<LayoutElement>();
            le.flexibleWidth = flexibleWidth;
            le.minHeight = 36f;

            Image img = pill.gameObject.AddComponent<Image>();
            ApplySprite(img, isActive ? pillActiveSprite : pillInactiveSprite, bg);

            Button btn = pill.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            ApplyButtonColors(btn);
            btn.onClick.AddListener(() => SelectMissionTab(tab));

            Text t = AddFullText(pill, label, 15, TextAnchor.MiddleCenter, textCol, isActive);
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 14;
            t.resizeTextMaxSize = 15;
            t.raycastTarget = false;

            if (badgeCount > 0)
            {
                RectTransform badge = NewUIObject("Badge", pill).GetComponent<RectTransform>();
                badge.anchorMin = badge.anchorMax = new Vector2(1f, 1f);
                badge.pivot = new Vector2(1f, 1f);
                badge.anchoredPosition = new Vector2(2f, 4f);
                badge.sizeDelta = new Vector2(20f, 20f);
                Image bImg = badge.gameObject.AddComponent<Image>();
                bImg.color = new Color(0.92f, 0.18f, 0.18f, 1f);
                bImg.raycastTarget = false;
                Text bTxt = AddFullText(badge, badgeCount.ToString(), 14, TextAnchor.MiddleCenter, Color.white, true);
                bTxt.raycastTarget = false;
            }
        }

        private void CreateMissionItemCard(ActiveQuest quest)
        {
            QuestSO data = quest.questData;
            bool canClaim = QuestManager.Instance != null && QuestManager.Instance.IsReadyToClaim(quest);
            // Reservar espacio para descripción, progreso, recompensa, fijación y botón Cobrar.
            int cardHeight = quest.isCompleted ? 132 : (canClaim ? 224 : 182);

            RectTransform card = AddCard("QuestCard_" + data.questID, cardHeight, ScreenCreamColor);
            VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.spacing = 4;
            vlg.padding = new RectOffset(16, 16, 10, 10);

            // Título y Estado
            RectTransform topRow = NewUIObject("TopRow", card).GetComponent<RectTransform>();
            HorizontalLayoutGroup trhlg = topRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            trhlg.childControlWidth = true;
            trhlg.childControlHeight = true;
            trhlg.childForceExpandWidth = true;
            trhlg.spacing = 6;
            LayoutElement topLe = topRow.gameObject.AddComponent<LayoutElement>();
            topLe.minHeight = topLe.preferredHeight = 26;

            Text titleTxt = AddLabel(topRow, data.title, 17, TextAnchor.MiddleLeft, GoldenTitle, true, 24);
            titleTxt.gameObject.name = "QuestTitle";

            string badgeStr = quest.isCompleted ? "<color=#2E7D32>✓ Hecha</color>"
                            : canClaim ? "<color=#D84315><b>¡Lista!</b></color>"
                            : "<color=#E65100>En curso</color>";
            Text statusTxt = AddLabel(topRow, badgeStr, 14, TextAnchor.MiddleRight, DarkText, true, 24);
            statusTxt.gameObject.name = "QuestStatus";

            // Descripción
            if (!string.IsNullOrEmpty(data.description))
            {
                AddLabel(card, data.description, 14, TextAnchor.MiddleLeft, DarkText, false, 20);
            }

            // Barra de Progreso y Objetivo
            int target = Mathf.Max(1, data.requiredAmount);
            int cur = Mathf.Clamp(quest.currentProgress, 0, target);
            float progressRatio = Mathf.Clamp01((float)cur / target);

            RectTransform progressRow = NewUIObject("ProgressRow", card).GetComponent<RectTransform>();
            HorizontalLayoutGroup prhlg = progressRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            prhlg.childAlignment = TextAnchor.MiddleLeft;
            prhlg.childControlWidth = true;
            prhlg.childControlHeight = true;
            prhlg.childForceExpandWidth = false;
            prhlg.spacing = 8;
            LayoutElement prLe = progressRow.gameObject.AddComponent<LayoutElement>();
            prLe.minHeight = prLe.preferredHeight = 22;

            // Barra visual (anclada en Vector2.zero por R28.3)
            RectTransform barBg = NewUIObject("ProgressBarBg", progressRow).GetComponent<RectTransform>();
            LayoutElement barLe = barBg.gameObject.AddComponent<LayoutElement>();
            barLe.minHeight = barLe.preferredHeight = 14;
            barLe.minWidth = 220;
            barLe.flexibleWidth = 1f;
            Image bgImg = barBg.gameObject.AddComponent<Image>();
            bgImg.color = new Color(0.85f, 0.82f, 0.78f, 1f);
            bgImg.raycastTarget = false;

            RectTransform barFill = NewUIObject("Fill", barBg).GetComponent<RectTransform>();
            barFill.anchorMin = Vector2.zero;
            barFill.anchorMax = new Vector2(progressRatio, 1f);
            barFill.offsetMin = barFill.offsetMax = Vector2.zero;
            Image fillImg = barFill.gameObject.AddComponent<Image>();
            fillImg.color = quest.isCompleted || canClaim ? EmeraldGreen : WarmAmber;
            fillImg.raycastTarget = false;

            // Texto numérico de progreso
            Text progLabel = AddLabel(progressRow, $"{cur} / {target}", 14, TextAnchor.MiddleRight, MutedText, true, 20);
            progLabel.gameObject.name = "ProgressLabel";
            LayoutElement progLe = progLabel.GetComponent<LayoutElement>() ?? progLabel.gameObject.AddComponent<LayoutElement>();
            progLe.minWidth = 76;
            progLe.preferredWidth = 84;

            // Recompensas
            string rewardStr = $"Recompensa: {ChileanCurrency.Format(data.rewardCoins)} · {data.rewardXP} XP";
            if (data.rewardReputation > 0)
            {
                rewardStr += $" · +{data.rewardReputation} rep";
            }
            if (quest.relationshipChange != 0)
            {
                rewardStr += $" · Relación +{quest.relationshipChange}";
            }
            Text rewardTxt = AddLabel(card, rewardStr, 14, TextAnchor.MiddleLeft, new Color(0.40f, 0.28f, 0.15f), false, 20);
            rewardTxt.gameObject.name = "RewardLabel";

            // El jugador decide qué misión mostrar en el HUD; mantiene pestaña activa al refrescar.
            if (!quest.isCompleted)
            {
                bool isPinned = QuestManager.Instance != null && QuestManager.Instance.PinnedQuestID == data.questID;
                CreateSmallPillButton(card, isPinned ? "✓ Quitar seguimiento" : "Fijar en pantalla", () =>
                {
                    QuestManager manager = QuestManager.Instance;
                    if (manager == null) return;
                    string targetID = manager.PinnedQuestID == data.questID ? "" : data.questID;
                    if (!manager.SetPinnedQuest(targetID)) return;
                    QuestHUDTrackerUI.Instance?.RefreshDisplay();
                    ShowMissions();
                }, SageLight, 42f);
            }

            // Botón Cobrar si está lista (entrega idempotente)
            if (canClaim)
            {
                CreateSmallPillButton(card, "Cobrar", () =>
                {
                    QuestManager manager = QuestManager.Instance;
                    if (manager == null || !manager.IsReadyToClaim(quest)) return;
                    manager.CompleteQuest(quest);
                    if (!quest.isCompleted) return;
                    AudioManager.Instance?.PlayCoin();
                    FloatingTextManager.Instance?.ShowGold(data.rewardCoins, Vector3.zero);
                    QuestHUDTrackerUI.Instance?.RefreshDisplay();
                    ShowMissionRewardSummary(data, quest);
                }, EmeraldGreen, 46f);
            }
        }
    }
}
