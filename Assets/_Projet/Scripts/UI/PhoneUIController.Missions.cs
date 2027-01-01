using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Characters;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.NPC;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.URBAN;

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

        internal void OpenTrackedMission(ActiveQuest quest)
        {
            if (quest != null)
                currentMissionTab = IsMerchantMission(quest) ? MissionTab.Comerciantes
                    : IsDailyMission(quest) ? MissionTab.Diarias : MissionTab.Historia;
            OpenToView(View.Misiones);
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

        public static bool CanClaimMissionInPhone(QuestManager questMgr, ActiveQuest quest)
        {
            if (questMgr == null || quest == null || quest.questData == null || quest.isCompleted)
                return false;
            if (IsCityAccessLockedForPhone() && QuestManager.IsCityBoundDailyQuest(quest.questData))
                return false;
            return questMgr.IsReadyToClaim(quest);
        }

        public static int GetClaimableMissionsCount(QuestManager questMgr = null)
        {
            QuestManager mgr = questMgr != null ? questMgr : QuestManager.Instance;
            if (mgr == null || mgr.activeQuests == null) return 0;

            int count = 0;
            for (int i = 0; i < mgr.activeQuests.Count; i++)
            {
                ActiveQuest q = mgr.activeQuests[i];
                if (CanClaimMissionInPhone(mgr, q))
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
                    // Misiones diarias de ciudad/mapa bloqueadas no cuentan como pendientes imposibles.
                    if (IsCityAccessLockedForPhone() && QuestManager.IsCityBoundDailyQuest(q.questData))
                        continue;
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
                        if (!q.isCompleted && !IsMerchantMission(q) &&
                            (IsStoryMission(q) || QuestManager.GetEffectiveCategory(q.questData) == QuestCategory.Secundaria))
                            result.Add(q);
                        break;
                    case MissionTab.Comerciantes:
                        if (!q.isCompleted && IsMerchantMission(q))
                            result.Add(q);
                        break;
                    case MissionTab.Diarias:
                        if (IsDailyMission(q))
                        {
                            // Ciudad bloqueada: ocultar diarias de mapa/ciudad que no se pueden completar.
                            if (!q.isCompleted && IsCityAccessLockedForPhone() && QuestManager.IsCityBoundDailyQuest(q.questData))
                                break;
                            result.Add(q);
                        }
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
            int claimableCount = quests.Count(q => CanClaimMissionInPhone(questMgr, q));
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
            AjustarTarjetaAlContenido(headerCard, 96f);

            string claimMsg = claimableCount > 0 ? $" · <color=#2E7D32><b>¡{claimableCount} para cobrar!</b></color>" : "";
            Text headerTxt = AddLabel(headerCard, $"Objetivos del Restaurante ({activeCount} activas{claimMsg})", 18, TextAnchor.MiddleLeft, GoldenTitle, true, 26);
            headerTxt.verticalOverflow = VerticalWrapMode.Overflow;
            headerTxt.resizeTextForBestFit = true;
            headerTxt.resizeTextMinSize = 14;
            headerTxt.resizeTextMaxSize = headerTxt.fontSize;
            LayoutElement headerTxtLe = headerTxt.GetComponent<LayoutElement>();
            if (headerTxtLe != null) headerTxtLe.preferredHeight = -1f;
            string attitudeStr = questMgr != null ? QuestManager.GetAttitudeDisplayName(questMgr.playerAttitude) : "Pragmático";
            Text attitudeTxt = AddLabel(headerCard, $"Actitud: <b>{attitudeStr}</b> · Completadas: {completedCount}", 15, TextAnchor.MiddleLeft, MutedText, false, 22);
            attitudeTxt.verticalOverflow = VerticalWrapMode.Overflow;
            attitudeTxt.resizeTextForBestFit = true;
            attitudeTxt.resizeTextMinSize = 14;
            attitudeTxt.resizeTextMaxSize = attitudeTxt.fontSize;
            LayoutElement attitudeLe = attitudeTxt.GetComponent<LayoutElement>();
            if (attitudeLe != null) attitudeLe.preferredHeight = -1f;

            // 2. Barra de Pestañas de Filtrado: Historia | Comerciantes | Diarias | Hechas
            RectTransform tabRow = AddCard("MissionsFilterTabs", 52);
            // Con letra más grande los cuatro nombres no caben en una línea: van de a dos.
            bool dosFilas = UIFontHelper.ScaleFontSize(100) > 100;
            RectTransform filaA = tabRow, filaB = tabRow;
            if (dosFilas)
            {
                CrearColumnaTarjeta(tabRow, 6, 4, 6);
                filaA = NewUIObject("FilaA", tabRow).GetComponent<RectTransform>();
                filaB = NewUIObject("FilaB", tabRow).GetComponent<RectTransform>();
            }
            foreach (RectTransform fila in dosFilas ? new[] { filaA, filaB } : new[] { tabRow })
            {
                HorizontalLayoutGroup thlg = fila.gameObject.AddComponent<HorizontalLayoutGroup>();
                thlg.spacing = 6;
                thlg.childControlWidth = true;
                thlg.childControlHeight = true;
                thlg.childForceExpandWidth = true;
                thlg.childForceExpandHeight = false; // si no, la barra se estira y se come la pantalla
                thlg.padding = dosFilas ? new RectOffset() : new RectOffset(6, 6, 4, 4);
            }
            AjustarTarjetaAlContenido(tabRow, 52f);

            int pendingDailiesCount = GetPendingDailyMissionsCount(questMgr);

            CreateMissionFilterPill(filaA, MissionTab.Historia, "Historia", 0.95f);
            CreateMissionFilterPill(filaA, MissionTab.Comerciantes, "Comerciantes", 1.48f);
            CreateMissionFilterPill(filaB, MissionTab.Diarias, "Diarias", 0.92f, pendingDailiesCount);
            CreateMissionFilterPill(filaB, MissionTab.Hechas, "Hechas", 0.90f);

            // 2b. Fichas de beneficio por comerciante (VDC-L3-04): relación, descuento
            // actual y siguiente, más receta/ingrediente del cierre del arco.
            if (currentMissionTab == MissionTab.Comerciantes)
            {
                CreateMerchantBenefitsSection();
            }

            // 3. Filtrar misiones según pestaña activa
            List<ActiveQuest> filtered = FilterMissionsForTab(quests, currentMissionTab);

            // 3a. Con la ciudad bloqueada, la pestaña Comerciantes ofrece aceptar los
            // encargos de arco desde el teléfono (misma lógica de QuestManager que VendorUI).
            List<QuestSO> arcOffers = currentMissionTab == MissionTab.Comerciantes
                ? CollectMerchantArcOffers()
                : null;

            // 3b. Panel de Racha y Bono del Día en la pestaña Diarias (L3-01)
            if (currentMissionTab == MissionTab.Diarias)
            {
                CreateDailyStreakCard(questMgr, save, filtered);
            }

            if (filtered.Count == 0 && (arcOffers == null || arcOffers.Count == 0))
            {
                string emptyMsg = currentMissionTab == MissionTab.Hechas
                    ? "Aún no has completado misiones.\n¡Cocina platos y atiende clientes para avanzar!"
                    : currentMissionTab == MissionTab.Comerciantes
                    ? IsCityAccessLockedForPhone()
                        ? "Los comerciantes te enviarán encargos por teléfono."
                        : "Visita a los comerciantes en la plaza para desbloquear sus arcos del Valle de Elqui."
                    : currentMissionTab == MissionTab.Diarias
                    ? "No hay encargos diarios activos hoy.\nVuelve al iniciar el siguiente día de servicio."
                    : "No hay misiones de historia activas en este momento.\n¡Sigue cocinando y subiendo de nivel!";
                AddInfoText(emptyMsg, 74);
            }
            else
            {
                // Ordenar: primero listas para cobrar, luego en curso, luego completadas; desempate por capítulo y orden
                var sorted = filtered
                    .OrderByDescending(q => CanClaimMissionInPhone(questMgr, q))
                    .ThenBy(q => q.isCompleted)
                    .ThenBy(q => q.questData.chapter)
                    .ThenBy(q => q.questData.sortOrder)
                    .ToList();

                foreach (var q in sorted)
                {
                    CreateMissionItemCard(q);
                }

                if (arcOffers != null)
                    foreach (var offer in arcOffers) CreateMerchantArcOfferCard(offer);
            }

            // 3c. Encargo especial de Seba (rec_v2_7): entregar palitos de pollo desde el teléfono
            if (VillaDelChef.StoryEpisodes.RecuerdosService.IsPalitosDeliveryPending(save))
            {
                CreatePalitosDeliveryCard();
            }

            // 4. Sección Recuerdos al final (solo si hay recuerdos vividos)
            CreateRecuerdosSection(save);

            // 5. Acceso al Libro de Historias desde el canal oficial de Misiones.
            StoryCampaignUI storyBook = StoryCampaignUI.ResolveInstance();
            if (storyBook != null)
            {
                CreateButton("Libro de Historias", SageLight, () =>
                {
                    if (opened) TogglePhone();
                    storyBook.Open();
                }, 44);
            }

            // 6. Botón inferior para volver al inicio del smartphone
            CreateButton("Volver al Inicio del Teléfono", SageLight, ShowHome, 44);
        }

        private void CreatePalitosDeliveryCard()
        {
            RectTransform card = AddCard("RecuerdoPalitosCard", 120, ScreenCreamColor);
            VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.spacing = 4;
            vlg.padding = new RectOffset(16, 16, 10, 10);

            AddLabel(card, "Pedido de Seba: Palitos de pollo", 16, TextAnchor.MiddleLeft, GoldenTitle, true, 24);
            AddLabel(card, "Entrega un plato preparado de palitos de pollo (+2 reputación).", 14, TextAnchor.MiddleLeft, DarkText, false, 28);
            CreateSmallPillButton(card, "Entregar Palitos", () =>
            {
                if (VillaDelChef.StoryEpisodes.RecuerdosService.TryDeliverPalitosFromPhone())
                {
                    AudioManager.Instance?.PlayButtonClick();
                    SetStatus("¡Palitos entregados a Seba! (+2 reputación)");
                    ShowMissions();
                }
                else
                {
                    SetStatus("Necesitas un plato preparado de palitos de pollo listo para entregar.");
                }
            }, EmeraldGreen, 44f);
        }

        private void CreateRecuerdosSection(SaveData save)
        {
            var recuerdos = VillaDelChef.StoryEpisodes.RecuerdosService.GetRecuerdosVistosParaUI(save);
            if (recuerdos == null || recuerdos.Count == 0) return;

            RectTransform header = AddCard("RecuerdosSectionHeader", 42, SageLight);
            header.gameObject.name = "RecuerdosSectionHeader";
            AddFullText(header, $"RECUERDOS ({recuerdos.Count})", 16, TextAnchor.MiddleCenter, GoldenTitle, true);

            for (int i = 0; i < recuerdos.Count; i++)
            {
                var r = recuerdos[i];
                RectTransform card = AddCard("RecuerdoItem_" + r.id, 108, ScreenCreamColor);
                VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
                vlg.childAlignment = TextAnchor.UpperLeft;
                vlg.childControlWidth = true;
                vlg.childControlHeight = true;
                vlg.childForceExpandWidth = true;
                vlg.childForceExpandHeight = false;
                vlg.spacing = 3;
                vlg.padding = new RectOffset(16, 16, 8, 8);

                AddLabel(card, $"{r.titulo} · Día {r.dia}", 16, TextAnchor.MiddleLeft, GoldenTitle, true, 24);
                AddLabel(card, r.fraseFinal, 14, TextAnchor.MiddleLeft, DarkText, false, 52);
            }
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

            RectTransform card = AddCard("DailyStreakCard", 144, SageLight);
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
            AddLabel(card, subNote, 14, TextAnchor.MiddleLeft, MutedText, false, 40);
        }

        /// <summary>
        /// AUDIT_PROGRESION H-05: true si la receta que premia la misión ya estaba
        /// desbloqueada antes de cobrarla (RecipeManager o, si no existe, el guardado).
        /// </summary>
        private static bool IsRecipeRewardAlreadyUnlocked(QuestSO questData)
        {
            if (questData == null || questData.unlockedRecipeReward == null) return false;
            RecipeSO reward = QuestManager.ResolveVisibleRecipeReward(questData.unlockedRecipeReward);
            if (reward == null || string.IsNullOrEmpty(reward.recipeID)) return false;

            RecipeManager recipes = RecipeManager.Instance;
            if (recipes != null) return recipes.IsRecipeUnlocked(reward.recipeID);

            return SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null &&
                SaveManager.Instance.CurrentSave.unlockedRecipes != null &&
                SaveManager.Instance.CurrentSave.unlockedRecipes.Contains(reward.recipeID);
        }

        /// <summary>Resumen visible solo después del cobro idempotente en QuestManager.</summary>
        private void ShowMissionRewardSummary(QuestSO questData, ActiveQuest completed, bool recipeAlreadyUnlocked = false)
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
            if (questData.unlockedRecipeReward != null && !recipeAlreadyUnlocked)
            {
                RecipeSO visibleReward = QuestManager.ResolveVisibleRecipeReward(questData.unlockedRecipeReward);
                if (visibleReward != null)
                    AddLabel(card, "Receta desbloqueada: " + visibleReward.recipeName,
                        15, TextAnchor.MiddleCenter, DarkText, true, 28);
            }
            CreateButton("Volver a Misiones", SageLight, ShowMissions, 48);
            CreateButton("Inicio del Teléfono", SageLight, ShowHome, 44);
        }

        private void CreateMissionFilterPill(RectTransform parent, MissionTab tab, string label, float flexibleWidth = 1f, int badgeCount = 0)
        {
            bool isActive = CurrentMissionTab == tab;
            Color bg = isActive ? EmeraldGreen : ScreenCreamColor;
            Color textCol = isActive ? Color.white : DarkText;

            RectTransform pill = NewUIObject("Pill_" + tab, parent).GetComponent<RectTransform>();
            LayoutElement le = pill.gameObject.AddComponent<LayoutElement>();
            le.flexibleWidth = flexibleWidth;
            le.minHeight = 44f;

            Image img = pill.gameObject.AddComponent<Image>();
            img.color = bg;
            ApplyButtonFrame(pill.gameObject, isActive, isActive ? EmeraldGreen : new Color(0.38f, 0.25f, 0.14f, 0.70f));
            EnsureTouchHeight(img, le.minHeight);

            Button btn = pill.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            ApplyButtonColors(btn);
            btn.onClick.AddListener(() => SelectMissionTab(tab));

            Text t = AddFullText(pill, label, 15, TextAnchor.MiddleCenter, textCol, isActive);
            t.rectTransform.offsetMin = new Vector2(3f, 2f);
            t.rectTransform.offsetMax = new Vector2(-3f, -2f);
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 14;
            t.resizeTextMaxSize = t.fontSize;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;

            if (badgeCount > 0)
            {
                RectTransform badge = NewUIObject("Badge", pill).GetComponent<RectTransform>();
                badge.anchorMin = badge.anchorMax = new Vector2(1f, 1f);
                badge.pivot = new Vector2(1f, 1f);
                badge.anchoredPosition = new Vector2(2f, 4f);
                badge.sizeDelta = new Vector2(24f, 24f);
                Image bImg = badge.gameObject.AddComponent<Image>();
                bImg.color = new Color(0.92f, 0.18f, 0.18f, 1f);
                bImg.raycastTarget = false;
                Text bTxt = AddFullText(badge, badgeCount.ToString(), 14, TextAnchor.MiddleCenter, Color.white, true);
                bTxt.resizeTextForBestFit = true;
                bTxt.resizeTextMinSize = 10;
                bTxt.resizeTextMaxSize = bTxt.fontSize;
                bTxt.raycastTarget = false;
            }
        }

        /// <summary>
        /// Con la ciudad cerrada (CityAccessConfig), el teléfono es el canal para aceptar
        /// encargos de arco de mercaderes sin entrar a 05_Vicuna (R12).
        /// </summary>
        public static bool IsCityAccessLockedForPhone()
        {
            return !CityAccessConfig.IsCityAccessAllowed(out _);
        }

        /// <summary>
        /// Encargos aceptables o pendientes de nivel o actitud. No duplica reglas: delega en
        /// <see cref="QuestManager.CanAcceptArcQuest"/> (orden del arco, actitud y nivel),
        /// exactamente igual que la tarjeta de VendorUI.
        /// </summary>
        private List<QuestSO> CollectMerchantArcOffers()
        {
            var offers = new List<QuestSO>();
            QuestManager manager = QuestManager.Instance;
            if (manager == null || manager.allQuests == null) return offers;
            if (QuestManager.TutorialBlocksOffers() || !IsCityAccessLockedForPhone()) return offers;

            var seenIDs = new HashSet<string>();
            for (int i = 0; i < manager.allQuests.Count; i++)
            {
                QuestSO candidate = manager.allQuests[i];
                if (candidate == null || !candidate.isPartOfArc) continue;
                if (string.IsNullOrEmpty(candidate.questID) || !seenIDs.Add(candidate.questID)) continue;
                if (!manager.EvaluateArcOffer(candidate, out _, out int lockedUntil, out bool needsAttitude) &&
                    lockedUntil == 0 && !needsAttitude)
                    continue;
                offers.Add(candidate);
            }

            return offers.OrderBy(q => string.IsNullOrEmpty(q.merchantID))
                .ThenBy(QuestManager.GetArcRequiredLevel)
                .ThenBy(q => q.questID, StringComparer.Ordinal).ToList();
        }

        /// <summary>
        /// Ficha visible por comerciante en la app Misiones (VDC-L3-04): nivel de relación,
        /// descuento actual, siguiente beneficio y receta/ingrediente del cierre del arco.
        /// Lee la misma fuente que VendorUI y la tienda del teléfono (MerchantBenefitsService).
        /// </summary>
        private void CreateMerchantBenefitsSection()
        {
            AddInfoText("Relación con comerciantes · el descuento se aplica en la tienda del teléfono y en sus puestos.", 44);

            IReadOnlyList<string> merchantIDs = MerchantBenefitsService.MerchantIDs;
            for (int i = 0; i < merchantIDs.Count; i++)
            {
                string merchantID = merchantIDs[i];
                MerchantBenefitInfo info = MerchantBenefitsService.GetBenefitInfo(merchantID);
                string arcLine = MerchantBenefitsService.FormatArcBenefit(info);

                RectTransform card = AddCard("MerchantBenefitCard_" + merchantID,
                    string.IsNullOrEmpty(arcLine) ? 112f : 142f, ScreenCreamColor);
                card.gameObject.name = "MerchantBenefitCard_" + merchantID;

                VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
                vlg.childAlignment = TextAnchor.UpperLeft;
                vlg.childControlWidth = true;
                vlg.childControlHeight = true;
                vlg.childForceExpandWidth = true;
                vlg.childForceExpandHeight = false;
                vlg.spacing = 2;
                vlg.padding = new RectOffset(14, 14, 6, 6);

                AddLabel(card, MerchantBenefitsService.FormatBenefitTitle(info),
                    16, TextAnchor.MiddleLeft, GoldenTitle, true, 26).gameObject.name = "MerchantBenefitTitle";
                AddLabel(card, MerchantBenefitsService.FormatCurrentBenefit(info),
                    14, TextAnchor.MiddleLeft, DarkText, false, 28).gameObject.name = "MerchantBenefitCurrent";
                AddLabel(card, MerchantBenefitsService.FormatNextBenefit(info),
                    14, TextAnchor.MiddleLeft, MutedText, false, 28).gameObject.name = "MerchantBenefitNext";

                if (!string.IsNullOrEmpty(arcLine))
                {
                    AddLabel(card, arcLine, 14, TextAnchor.MiddleLeft,
                        info.arcComplete ? EmeraldGreen : WarmAmber, false, 28).gameObject.name = "MerchantBenefitArc";
                }
            }
        }

        /// <summary>
        /// Tarjeta de oferta de encargo de arco en la pestaña Comerciantes del teléfono.
        /// Aceptar reutiliza QuestManager.AcceptArcQuest (dispara StartMerchantMission para
        /// story_03_elena y siguientes y persiste el diario).
        /// </summary>
        private void CreateMerchantArcOfferCard(QuestSO offer)
        {
            if (offer == null || QuestManager.TutorialBlocksOffers()) return;

            RectTransform card = AddCard("QuestOffer_" + offer.questID, 246, ScreenCreamColor);
            VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.spacing = 4;
            vlg.padding = new RectOffset(16, 16, 10, 10);

            string merchantName = !string.IsNullOrEmpty(offer.storySpeakerName)
                ? offer.storySpeakerName
                : (!string.IsNullOrEmpty(offer.merchantID) ? offer.merchantID : "la villa");
            Text title = AddLabel(card, "📜 Encargo de " + merchantName + ": " + offer.title,
                17, TextAnchor.MiddleLeft, GoldenTitle, true, 44);
            title.gameObject.name = "OfferTitle";

            string objective = QuestManager.GetObjectiveText(offer);
            if (!string.IsNullOrEmpty(objective))
            {
                AddLabel(card, objective, 14, TextAnchor.MiddleLeft, DarkText, false, 42);
            }

            string rewardStr = $"Recompensa: {ChileanCurrency.Format(offer.rewardCoins)} · {offer.rewardXP} XP";
            if (offer.relationshipChange != 0)
            {
                string relSign = offer.relationshipChange > 0 ? "+" : "";
                rewardStr += $" · Relación {relSign}{offer.relationshipChange}";
            }
            Text reward = AddLabel(card, rewardStr, 14, TextAnchor.MiddleLeft, new Color(0.40f, 0.28f, 0.15f), false, 20);
            reward.gameObject.name = "OfferRewardLabel";

            var quests = QuestManager.Instance;
            if (quests == null) return;
            if (!quests.EvaluateArcOffer(offer, out string reason, out _, out bool needsAttitude))
            {
                AddLabel(card, reason, 15, TextAnchor.MiddleLeft, DarkText, true, 24)
                    .gameObject.name = "OfferLockReason";
                if (needsAttitude) CreateAttitudeButtons(card, quests.playerAttitude);
                return;
            }

            AddLabel(card, "Nivel del encargo: " + QuestManager.GetArcRequiredLevel(offer),
                14, TextAnchor.MiddleLeft, MutedText, false, 20);

            CreateSmallPillButton(card, "Aceptar", () =>
            {
                QuestManager manager = QuestManager.Instance;
                if (manager == null || !manager.AcceptArcQuest(offer)) return;
                var audio = AudioManager.Instance; if (audio != null) audio.PlayButtonClick();
                // `?.` no detecta objetos Unity destruidos (falso null): usar el operador de Unity.
                if (QuestHUDTrackerUI.Instance != null)
                {
                    QuestHUDTrackerUI.Instance.RefreshDisplay();
                }
                ShowMissions();
            }, SageLight, 44f);
        }

        private void CreateAttitudeButtons(Transform card, NarrativeAttitude current)
        {
            var row = NewUIObject("AttitudeButtons", card);
            var layout = row.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 6;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            foreach (NarrativeAttitude attitude in Enum.GetValues(typeof(NarrativeAttitude)))
            {
                CreateSmallPillButton(row.transform, QuestManager.GetAttitudeDisplayName(attitude), () =>
                {
                    var dialogue = DialogueManager.Instance;
                    if (dialogue == null) return;
                    dialogue.SetPlayerAttitude(attitude);
                    if (SaveManager.Instance != null) SaveManager.Instance.MarkDirty();
                    ShowMissions();
                }, SageLight, 44f, attitude == current);
            }
        }

        private void CreateMissionItemCard(ActiveQuest quest)
        {
            QuestSO data = quest.questData;
            bool cityLockedQuest = IsCityAccessLockedForPhone() && QuestManager.IsCityBoundDailyQuest(data);
            bool canClaim = CanClaimMissionInPhone(QuestManager.Instance, quest);
            // Reservar espacio para descripción, progreso, recompensa, fijación, guía y botón Cobrar.
            GuiaCiudad.DestinoCiudad missionPlace = !quest.isCompleted ? GuiaCiudad.ResolverDestinoPorMision(data) : null;
            bool showHint = !quest.isCompleted && !canClaim && data.questID == "quest_tomas_02"
                && !string.IsNullOrEmpty(data.hintText);
            int cardHeight = quest.isCompleted ? 172 : (canClaim ? 274 : showHint ? 252 : 228);
            if (missionPlace != null) cardHeight += 48;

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
                            : cityLockedQuest ? "<color=#795548>Ciudad bloqueada</color>"
                            : "<color=#E65100>En curso</color>";
            Text statusTxt = AddLabel(topRow, badgeStr, 14, TextAnchor.MiddleRight, DarkText, true, 24);
            statusTxt.gameObject.name = "QuestStatus";

            // Descripción
            string objective = QuestManager.GetObjectiveText(data);
            if (!string.IsNullOrEmpty(objective))
            {
                AddLabel(card, objective, 14, TextAnchor.MiddleLeft, DarkText, false, 42);
            }

            // Barra de Progreso y Objetivo
            if (showHint) AddLabel(card, data.hintText, 14, TextAnchor.MiddleLeft, DarkText, true, 24);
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
            LayoutElement progLe = (progLabel.GetComponent<LayoutElement>() is var layoutElementRef && layoutElementRef != null ? layoutElementRef : progLabel.gameObject.AddComponent<LayoutElement>());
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
                string relSign = quest.relationshipChange > 0 ? "+" : "";
                rewardStr += $" · Relación {relSign}{quest.relationshipChange}";
            }
            Text rewardTxt = AddLabel(card, rewardStr, 14, TextAnchor.MiddleLeft, new Color(0.40f, 0.28f, 0.15f), false, 36);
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
                    // `?.` no detecta objetos Unity destruidos (falso null): usar el operador de Unity.
                    if (QuestHUDTrackerUI.Instance != null)
                    {
                        QuestHUDTrackerUI.Instance.RefreshDisplay();
                    }
                    ShowMissions();
                }, SageLight, 42f);

                if (missionPlace != null)
                {
                    bool cityLocked = IsCityAccessLockedForPhone();
                    CreateSmallPillButton(card, cityLocked ? "Llévame ahí (ciudad cerrada)" : "Llévame ahí", () =>
                    {
                        if (cityLocked) return;
                        GuiaCiudad.ActivarGuia(missionPlace);
                        _selectedDestinationId = missionPlace.Id;
                        SetStatus($"Guía activa hacia {missionPlace.Nombre}");
                        ShowMapa();
                    }, cityLocked ? MutedText : EmeraldGreen, 44f, !cityLocked);
                }
            }

            // Botón Cobrar si está lista (entrega idempotente + guardia anti doble toque)
            if (canClaim)
            {
                int beforeCount = card.childCount;
                bool claimTriggered = false;
                Button claimButton = null;
                CreateSmallPillButton(card, "Cobrar", () =>
                {
                    if (claimTriggered) return;
                    QuestManager manager = QuestManager.Instance;
                    if (!CanClaimMissionInPhone(manager, quest)) return;
                    claimTriggered = true;
                    if (claimButton != null) claimButton.interactable = false;

                    // Se consulta antes del cobro: CompleteQuest desbloquea la receta y
                    // después ya no se podría distinguir si era nueva (H-05).
                    bool recipeAlreadyUnlocked = IsRecipeRewardAlreadyUnlocked(data);
                    manager.CompleteQuest(quest);
                    if (!quest.isCompleted)
                    {
                        claimTriggered = false;
                        if (claimButton != null) claimButton.interactable = true;
                        return;
                    }
                    RefreshBadge();
                    // `?.` no detecta objetos Unity destruidos (falso null): usar el operador de Unity.
                    if (QuestHUDTrackerUI.Instance != null)
                    {
                        QuestHUDTrackerUI.Instance.RefreshDisplay();
                    }
                    ShowMissionRewardSummary(data, quest, recipeAlreadyUnlocked);
                }, EmeraldGreen, 46f);
                if (card.childCount > beforeCount)
                {
                    claimButton = card.GetChild(card.childCount - 1).GetComponent<Button>();
                }
            }
        }
    }
}
