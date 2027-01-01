using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using VillaDelChef.Network.Registro;
using VillaDelChef.Characters;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.Narrative;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Social;
using VillaDelChef.Workers;

namespace VillaDelChef.UI
{
    /// <summary>
    /// VDC-PH-04: Aplicaciones del lanzador 4x4 del teléfono:
    /// Mi día (estadísticas de hoy + historial 7 días en PlayerPrefs VDC_DayHistory),
    /// Personal (ayudante activo + acceso a StaffMenuUI),
    /// Álbum (acceso seguro a AlbumUI + resumen de NotebookService) y
    /// Ajustes (volumen música/efectos en AudioManager + tamaño de texto VDC_TextScale).
    /// </summary>
    public sealed partial class PhoneUIController
    {
        public const string MusicVolumePrefsKey = "VDC_MusicVolume";
        public const string SfxVolumePrefsKey = "VDC_SfxVolume";
        // Misma clave que CustomRadioManager (persistencia propia de Radio Elqui, R29).
        public const string RadioVolumePrefsKey = "VDC_RadioVolume";
        public const string TextScalePrefsKey = UIFontHelper.TextScalePrefsKey;

        // =========================================================================
        // APP: MI DÍA
        // =========================================================================
        public void ShowMiDia()
        {
            if (screenContent == null) EnsureUIBuilt();
            BeginScreen(View.MiDia, "MI DÍA");

            int income = DayStatsTracker.Income;
            int customers = DayStatsTracker.CustomersServed;
            int tips = DayStatsTracker.Tips;
            int miracles = DayStatsTracker.MiraclesUsed;
            int quests = DayStatsTracker.QuestsProgressed;
            int coins = EconomyManager.Instance != null
                ? EconomyManager.Instance.Coins
                : ((SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave?.coins : (int?)null) ?? 0);

            // Tarjeta 1: Estadísticas de hoy
            RectTransform todayCard = AddCard("MiDiaTodayCard", 216);
            VerticalLayoutGroup tvlg = todayCard.gameObject.AddComponent<VerticalLayoutGroup>();
            tvlg.childAlignment = TextAnchor.UpperCenter;
            tvlg.childControlWidth = true;
            tvlg.childControlHeight = true;
            tvlg.childForceExpandWidth = true;
            tvlg.childForceExpandHeight = false;
            tvlg.spacing = 8;
            tvlg.padding = new RectOffset(12, 12, 10, 10);

            int currentDay = WorldClockManager.Instance != null
                ? Mathf.Max(1, (int)WorldClockManager.Instance.DayOfPlaythrough)
                : 1;
            AddLabel(todayCard, $"RESUMEN DE HOY · DÍA {currentDay}", 16, TextAnchor.MiddleLeft, GoldenTitle, true, 24);

            RectTransform row1 = CreateAppsHorizontalRow(todayCard, "MiDiaStatsRow1", 52, 8);
            AddMiDiaStatTile(row1, "Ingresos", ChileanCurrency.Format(income), EmeraldGreen);
            AddMiDiaStatTile(row1, "Propinas", ChileanCurrency.Format(tips), WarmAmber);
            AddMiDiaStatTile(row1, "Clientes", customers.ToString(), DarkText);

            RectTransform row2 = CreateAppsHorizontalRow(todayCard, "MiDiaStatsRow2", 52, 8);
            AddMiDiaStatTile(row2, "Milagros", miracles.ToString(), GoldenTitle);
            AddMiDiaStatTile(row2, "Misiones", quests.ToString(), EmeraldGreen);
            AddMiDiaStatTile(row2, "Saldo", ChileanCurrency.Format(coins), DarkText);

            AddLabel(todayCard, $"Total del día (ventas + propinas): {ChileanCurrency.Format(income + tips)}", 15, TextAnchor.MiddleLeft, MutedText, false, 24);

            // Tarjeta 2: Historial de los últimos 7 días (PlayerPrefs VDC_DayHistory)
            List<DayStatsTracker.DayHistoryEntry> history = DayStatsTracker.LoadDayHistory();

            RectTransform histHeader = AddCard("MiDiaHistoryHeader", 42, SageLight);
            AddFullText(histHeader, $"HISTORIAL · ÚLTIMOS {DayStatsTracker.MaxHistoryDays} DÍAS ({history.Count})", 15, TextAnchor.MiddleCenter, DarkText, true);

            if (history.Count == 0)
            {
                RectTransform emptyCard = AddCard("MiDiaHistoryEmptyCard", 84);
                VerticalLayoutGroup evlg = emptyCard.gameObject.AddComponent<VerticalLayoutGroup>();
                evlg.childAlignment = TextAnchor.MiddleCenter;
                evlg.childControlWidth = true;
                evlg.childControlHeight = true;
                evlg.childForceExpandWidth = true;
                evlg.childForceExpandHeight = false;
                evlg.padding = new RectOffset(12, 12, 8, 8);
                AddLabel(emptyCard, "Aún no hay jornadas cerradas. Al cerrar el restaurante se guardará aquí el balance de los últimos 7 días.", 15, TextAnchor.MiddleCenter, MutedText, false, 64);
            }
            else
            {
                for (int i = 0; i < history.Count; i++)
                {
                    DayStatsTracker.DayHistoryEntry entry = history[i];
                    RectTransform rowCard = AddCard($"DayHistoryRow_{i}", 68);
                    VerticalLayoutGroup rvlg = rowCard.gameObject.AddComponent<VerticalLayoutGroup>();
                    rvlg.childAlignment = TextAnchor.MiddleLeft;
                    rvlg.childControlWidth = true;
                    rvlg.childControlHeight = true;
                    rvlg.childForceExpandWidth = true;
                    rvlg.childForceExpandHeight = false;
                    rvlg.spacing = 2;
                    rvlg.padding = new RectOffset(12, 12, 6, 6);

                    string topLine = $"Día {entry.day}  ·  Ingresos {ChileanCurrency.Format(entry.income)}  ·  Propinas {ChileanCurrency.Format(entry.tips)}";
                    string subLine = $"Clientes: {entry.customers}  ·  Milagros: {entry.miracles}  ·  Misiones: {entry.quests}";
                    AddLabel(rowCard, topLine, 15, TextAnchor.MiddleLeft, DarkText, true, 26);
                    AddLabel(rowCard, subLine, 15, TextAnchor.MiddleLeft, MutedText, false, 24);
                }
            }

            CreateButton("Volver al Inicio del Teléfono", SageLight, ShowHome, 44);
        }

        private void AddMiDiaStatTile(RectTransform parent, string label, string value, Color valueColor)
        {
            RectTransform box = NewUIObject("Stat_" + label, parent).GetComponent<RectTransform>();
            LayoutElement le = box.gameObject.AddComponent<LayoutElement>();
            le.flexibleWidth = 1f;
            le.minHeight = 52f;
            le.preferredHeight = 52f;

            Image img = box.gameObject.AddComponent<Image>();
            PaintSurface(img, new Color(0.96f, 0.94f, 0.90f, 0.96f), 10f);

            VerticalLayoutGroup vlg = box.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.padding = new RectOffset(4, 4, 3, 3);
            vlg.spacing = 1;

            AddLabel(box, value, 16, TextAnchor.MiddleCenter, valueColor, true, 22);
            AddLabel(box, label, 15, TextAnchor.MiddleCenter, MutedText, false, 20);
        }

        // =========================================================================
        // APP: PERSONAL
        // =========================================================================
        public void ShowPersonal()
        {
            if (screenContent == null) EnsureUIBuilt();
            BeginScreen(View.Personal, "PERSONAL");

            ResolveActiveHelperForPhone(out WorkerController activeWorker, out CharacterSO helperSO);

            if (activeWorker == null && helperSO == null)
            {
                // Regla AGENTS 4.5: sin ayudante contratado no se muestra ni instancia ningún dummy.
                RectTransform emptyCard = AddCard("PersonalNoHelperCard", 176);
                VerticalLayoutGroup evlg = emptyCard.gameObject.AddComponent<VerticalLayoutGroup>();
                evlg.childAlignment = TextAnchor.MiddleCenter;
                evlg.childControlWidth = true;
                evlg.childControlHeight = true;
                evlg.childForceExpandWidth = true;
                evlg.childForceExpandHeight = false;
                evlg.spacing = 8;
                evlg.padding = new RectOffset(14, 14, 12, 12);

                Text title = AddLabel(emptyCard, "Sin ayudante contratado", 17, TextAnchor.MiddleCenter, GoldenTitle, true, 28);
                title.gameObject.name = "PersonalEmptyTitle";

                Text help = AddLabel(
                    emptyCard,
                    "Aún no tienes un ayudante en la cocina. Abre el Menú de Personal para contratar a uno de tus amigos y recibir apoyo sirviendo platos y limpiando mesas.",
                    15,
                    TextAnchor.MiddleCenter,
                    MutedText,
                    false,
                    112);
                help.gameObject.name = "PersonalEmptyHelpText";
            }
            else
            {
                CharacterOutfit outfit = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.SaveData?.helperChefOutfit : (CharacterOutfit?)null) ?? CharacterOutfit.ChefWhite;
                string helperName = ResolveHelperDisplayName(activeWorker, helperSO);
                string helperStatus = FormatWorkerState(activeWorker);
                Sprite portrait = ResolveHelperPortrait(helperSO, outfit);

                RectTransform helperCard = AddCard("PersonalHelperCard", 136);
                HorizontalLayoutGroup hlg = helperCard.gameObject.AddComponent<HorizontalLayoutGroup>();
                hlg.childAlignment = TextAnchor.MiddleLeft;
                hlg.childControlWidth = true;
                hlg.childControlHeight = false;
                hlg.childForceExpandWidth = false;
                hlg.childForceExpandHeight = false;
                hlg.spacing = 12;
                hlg.padding = new RectOffset(14, 14, 12, 12);

                RectTransform avatarBox = NewUIObject("HelperAvatarFrame", helperCard).GetComponent<RectTransform>();
                LayoutElement avLe = avatarBox.gameObject.AddComponent<LayoutElement>();
                avLe.minWidth = 76;
                avLe.preferredWidth = 76;
                avLe.minHeight = 76;
                avLe.preferredHeight = 76;
                Image avBg = avatarBox.gameObject.AddComponent<Image>();
                PaintSurface(avBg, SageLight, 12f);

                RectTransform avIconRt = NewUIObject("HelperAvatarIcon", avatarBox).GetComponent<RectTransform>();
                avIconRt.anchorMin = Vector2.zero;
                avIconRt.anchorMax = Vector2.one;
                avIconRt.offsetMin = new Vector2(6, 6);
                avIconRt.offsetMax = new Vector2(-6, -6);
                Image avImg = avIconRt.gameObject.AddComponent<Image>();
                avImg.sprite = portrait;
                avImg.preserveAspect = true;
                avImg.raycastTarget = false;
                // R27: nunca dejar un Image visible con sprite == null.
                avImg.enabled = portrait != null;
                if (portrait == null)
                {
                    string initial = string.IsNullOrEmpty(helperName) ? "?" : helperName.Substring(0, 1).ToUpperInvariant();
                    AddFullText(avatarBox, initial, 24, TextAnchor.MiddleCenter, EmeraldGreen, true);
                }

                RectTransform infoCol = NewUIObject("HelperInfoCol", helperCard).GetComponent<RectTransform>();
                LayoutElement infoLe = infoCol.gameObject.AddComponent<LayoutElement>();
                infoLe.flexibleWidth = 1f;
                infoLe.minHeight = 108;
                infoLe.preferredHeight = 108;
                VerticalLayoutGroup ivlg = infoCol.gameObject.AddComponent<VerticalLayoutGroup>();
                ivlg.childAlignment = TextAnchor.MiddleLeft;
                ivlg.childControlWidth = true;
                ivlg.childControlHeight = true;
                ivlg.childForceExpandWidth = true;
                ivlg.childForceExpandHeight = false;
                ivlg.spacing = 4;

                Text nameTxt = AddLabel(infoCol, helperName, 18, TextAnchor.MiddleLeft, DarkText, true, 28);
                nameTxt.gameObject.name = "PersonalHelperName";

                string outfitLabel = outfit == CharacterOutfit.ChefBlack ? "Uniforme Chef Negro" : "Uniforme Chef Blanco";
                AddLabel(infoCol, $"Ayudante de cocina · {outfitLabel}", 15, TextAnchor.MiddleLeft, GoldenTitle, false, 24);

                Text statusTxt = AddLabel(infoCol, $"Estado: {helperStatus}", 15, TextAnchor.MiddleLeft, EmeraldGreen, true, 40);
                statusTxt.gameObject.name = "PersonalHelperStatus";
            }

            CreateButton("Abrir Menú de Personal", EmeraldGreen, OpenStaffMenuFromPhone, 48);
            CreateButton("Volver al Inicio del Teléfono", SageLight, ShowHome, 44);
        }

        private void OpenStaffMenuFromPhone()
        {
            ForceClosePhone();

            StaffMenuUI staffMenu = StaffMenuUI.Instance;
            if (staffMenu == null)
            {
                staffMenu = UnityEngine.Object.FindAnyObjectByType<StaffMenuUI>(FindObjectsInactive.Include);
            }

            if (staffMenu != null)
            {
                staffMenu.gameObject.SetActive(true);
                staffMenu.Open();
                return;
            }

            StaffMenuUI.CreateFallbackModal();
        }

        private static void ResolveActiveHelperForPhone(out WorkerController activeWorker, out CharacterSO helperSO)
        {
            activeWorker = null;
            helperSO = null;

            WorkerManager wm = WorkerManager.Instance;
            if (wm != null && wm.activeWorkers != null)
            {
                for (int i = 0; i < wm.activeWorkers.Count; i++)
                {
                    if (wm.activeWorkers[i] != null)
                    {
                        activeWorker = wm.activeWorkers[i];
                        break;
                    }
                }
            }

            string helperID = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.SaveData?.selectedHelperCharacterID : null);
            if (!string.IsNullOrWhiteSpace(helperID))
            {
                helperSO = VillaDelChef.Characters.CharacterCatalog.Load(helperID);
            }
        }

        private static string ResolveHelperDisplayName(WorkerController worker, CharacterSO helperSO)
        {
            if (helperSO != null && !string.IsNullOrWhiteSpace(helperSO.displayName))
                return helperSO.displayName.Trim();
            if (worker != null && worker.workerData != null && !string.IsNullOrWhiteSpace(worker.workerData.workerName))
                return worker.workerData.workerName.Trim();
            if (worker != null && !string.IsNullOrWhiteSpace(worker.gameObject.name))
                return worker.gameObject.name;
            return "Ayudante";
        }

        private static Sprite ResolveHelperPortrait(CharacterSO helperSO, CharacterOutfit outfit)
        {
            if (helperSO == null) return null;
            return (helperSO.GetPreviewSprite(outfit, allowCrossOutfitFallback: false) is var spriteRef && spriteRef != null ? spriteRef
                : (helperSO.portrait != null ? helperSO.portrait
                : helperSO.normalPreview));
        }

        public static string FormatWorkerState(WorkerController worker)
        {
            if (worker == null) return "Asignado (en descanso)";

            string baseState;
            switch (worker.currentState)
            {
                case WorkerState.Idle:
                    baseState = "En espera en cocina";
                    break;
                case WorkerState.WalkingToCounter:
                    baseState = "Yendo al mostrador";
                    break;
                case WorkerState.PickingDish:
                    baseState = "Recogiendo plato";
                    break;
                case WorkerState.DeliveringToTable:
                    baseState = "Sirviendo una mesa";
                    break;
                case WorkerState.SearchingDirtyTable:
                    baseState = "Buscando mesa sucia";
                    break;
                case WorkerState.WalkingToDirtyTable:
                    baseState = "Yendo a limpiar mesa";
                    break;
                case WorkerState.Cleaning:
                    baseState = "Limpiando mesa";
                    break;
                case WorkerState.ReturningDish:
                    baseState = "Devolviendo plato";
                    break;
                case WorkerState.WaitingCounterSpace:
                    baseState = "Esperando espacio en mostrador";
                    break;
                case WorkerState.ReturningToIdle:
                    baseState = "Volviendo a la cocina";
                    break;
                case WorkerState.WalkingToTakeOrder:
                    baseState = "Yendo a tomar comanda";
                    break;
                case WorkerState.TakingOrder:
                    baseState = "Tomando comanda";
                    break;
                default:
                    baseState = worker.currentState.ToString();
                    break;
            }

            if (worker.currentBlockReason != BlockReason.None)
            {
                string blockDetail = worker.GetBlockReasonText();
                if (!string.IsNullOrWhiteSpace(blockDetail))
                    return $"{baseState} · {blockDetail}";
            }

            return baseState;
        }

        // =========================================================================
        // APP: ÁLBUM Y CUADERNO
        // =========================================================================
        public void ShowAlbum()
        {
            if (screenContent == null) EnsureUIBuilt();
            BeginScreen(View.Album, "ÁLBUM");

            // 1. Resumen de postales (AlbumService)
            AlbumService albumService = (AlbumService.Instance is var albumServiceRef && albumServiceRef != null ? albumServiceRef
                : UnityEngine.Object.FindAnyObjectByType<AlbumService>(FindObjectsInactive.Include));

            List<AlbumPostal> postals = albumService != null ? albumService.GetPostalsReverse() : new List<AlbumPostal>();
            bool canCapture = false;
            string captureHint = "Abre el álbum para ver y capturar postales de tus hitos.";
            if (albumService != null)
            {
                canCapture = albumService.CanCaptureToday(out string reason);
                captureHint = canCapture
                    ? "¡Hoy tienes un hito listo para capturar una postal!"
                    : (string.IsNullOrWhiteSpace(reason) ? captureHint : reason);
            }

            RectTransform albumCard = AddCard("AlbumPostalsCard", 142);
            VerticalLayoutGroup avlg = albumCard.gameObject.AddComponent<VerticalLayoutGroup>();
            avlg.childAlignment = TextAnchor.UpperLeft;
            avlg.childControlWidth = true;
            avlg.childControlHeight = true;
            avlg.childForceExpandWidth = true;
            avlg.childForceExpandHeight = false;
            avlg.spacing = 6;
            avlg.padding = new RectOffset(14, 14, 10, 10);

            AddLabel(albumCard, "POSTALES DEL VALLE DE ELQUI", 16, TextAnchor.MiddleLeft, GoldenTitle, true, 24);
            AddLabel(albumCard, $"Postales guardadas: {postals.Count} / 50", 16, TextAnchor.MiddleLeft, DarkText, true, 24);
            AddLabel(albumCard, captureHint, 15, TextAnchor.MiddleLeft, canCapture ? EmeraldGreen : MutedText, false, 64);

            CreateButton("Abrir Álbum de Postales", EmeraldGreen, OpenAlbumUIFromPhone, 48);

            // 2. Resumen del Cuaderno de Cocina (NotebookService)
            NotebookService notebook = (NotebookService.Instance is var notebookServiceRef && notebookServiceRef != null ? notebookServiceRef
                : UnityEngine.Object.FindAnyObjectByType<NotebookService>(FindObjectsInactive.Include));

            RectTransform nbHeader = AddCard("AlbumNotebookHeader", 42, SageLight);
            if (notebook == null)
            {
                AddFullText(nbHeader, "CUADERNO DE COCINA", 15, TextAnchor.MiddleCenter, DarkText, true);

                RectTransform nbEmpty = AddCard("AlbumNotebookUnavailableCard", 78);
                VerticalLayoutGroup nevlg = nbEmpty.gameObject.AddComponent<VerticalLayoutGroup>();
                nevlg.childAlignment = TextAnchor.MiddleCenter;
                nevlg.childControlWidth = true;
                nevlg.childControlHeight = true;
                nevlg.childForceExpandWidth = true;
                nevlg.childForceExpandHeight = false;
                nevlg.padding = new RectOffset(12, 12, 8, 8);
                AddLabel(nbEmpty, "Tu cuaderno registrará las historias y recuerdos del valle a medida que cocines y conozcas a los vecinos.", 15, TextAnchor.MiddleCenter, MutedText, false, 58);
            }
            else
            {
                List<NotebookPage> unlocked = notebook.GetUnlockedPages() ?? new List<NotebookPage>();
                IReadOnlyDictionary<string, NotebookPage> allPages = notebook.GetAllPages();
                int totalPages = allPages != null ? allPages.Count : unlocked.Count;

                AddFullText(nbHeader, $"CUADERNO DE COCINA ({unlocked.Count}/{totalPages})", 15, TextAnchor.MiddleCenter, DarkText, true);

                if (unlocked.Count == 0)
                {
                    RectTransform nbEmpty = AddCard("AlbumNotebookEmptyCard", 82);
                    VerticalLayoutGroup nevlg = nbEmpty.gameObject.AddComponent<VerticalLayoutGroup>();
                    nevlg.childAlignment = TextAnchor.MiddleCenter;
                    nevlg.childControlWidth = true;
                    nevlg.childControlHeight = true;
                    nevlg.childForceExpandWidth = true;
                    nevlg.childForceExpandHeight = false;
                    nevlg.padding = new RectOffset(12, 12, 8, 8);
                    AddLabel(nbEmpty, "Aún no has desbloqueado páginas del cuaderno. Compra a Elena, sirve platos regionales y sube tus recetas a 5★.", 15, TextAnchor.MiddleCenter, MutedText, false, 62);
                }
                else
                {
                    for (int i = 0; i < unlocked.Count; i++)
                    {
                        NotebookPage page = unlocked[i];
                        if (page == null) continue;

                        RectTransform pageCard = AddCard($"NotebookEntry_{i}", 86);
                        VerticalLayoutGroup pvlg = pageCard.gameObject.AddComponent<VerticalLayoutGroup>();
                        pvlg.childAlignment = TextAnchor.UpperLeft;
                        pvlg.childControlWidth = true;
                        pvlg.childControlHeight = true;
                        pvlg.childForceExpandWidth = true;
                        pvlg.childForceExpandHeight = false;
                        pvlg.spacing = 3;
                        pvlg.padding = new RectOffset(12, 12, 8, 8);

                        string dayTag = page.unlockedDay > 0 ? $" · Día {page.unlockedDay}" : "";
                        AddLabel(pageCard, $"{page.title}{dayTag}", 15, TextAnchor.MiddleLeft, DarkText, true, 24);

                        string snippet = BuildNotebookSnippet(page.content, 92);
                        AddLabel(pageCard, snippet, 15, TextAnchor.UpperLeft, MutedText, false, 42);
                    }
                }
            }

            CreateButton("Volver al Inicio del Teléfono", SageLight, ShowHome, 44);
        }

        private void OpenAlbumUIFromPhone()
        {
            AlbumUI albumUI = AlbumUI.EnsureInstance();
            if (albumUI == null)
            {
                SetStatus("No se pudo abrir el Álbum en esta pantalla.");
                return;
            }

            ForceClosePhone();
            albumUI.Show();
        }

        private static string BuildNotebookSnippet(string content, int maxChars)
        {
            if (string.IsNullOrWhiteSpace(content)) return "Recuerdo registrado en tu cuaderno.";
            string trimmed = content.Trim();
            if (trimmed.Length <= maxChars) return trimmed;
            return trimmed.Substring(0, maxChars - 1).TrimEnd() + "…";
        }

        // =========================================================================
        // APP: AJUSTES
        // =========================================================================
        public void ShowAjustes()
        {
            if (screenContent == null) EnsureUIBuilt();
            BeginScreen(View.Ajustes, "AJUSTES");

            var presencia = SavingsRow("PresenciaCiudad", 52);
            CreateSettingsToggleButton(presencia, "VermeCiudad", "VERME EN LA CIUDAD", URBAN.CiudadEnLinea.Visible, () =>
            {
                URBAN.CiudadEnLinea.Visible = !URBAN.CiudadEnLinea.Visible;
                ShowAjustes();
            });
            float musicVol = GetSavedMusicVolume();
            float sfxVol = GetSavedSfxVolume();
            float radioVol = GetSavedRadioVolume();
            bool isLargeText = UIFontHelper.IsLargeTextEnabled();

            // 1. Audio (Música, Radio Elqui y Efectos)
            RectTransform audioCard = AddCard("SettingsAudioCard", 278);
            VerticalLayoutGroup avlg = audioCard.gameObject.AddComponent<VerticalLayoutGroup>();
            avlg.childAlignment = TextAnchor.UpperCenter;
            avlg.childControlWidth = true;
            avlg.childControlHeight = true;
            avlg.childForceExpandWidth = true;
            avlg.childForceExpandHeight = false;
            avlg.spacing = 8;
            avlg.padding = new RectOffset(22, 22, 14, 14);

            AddLabel(audioCard, "SONIDO Y VOLUMEN", 16, TextAnchor.MiddleLeft, GoldenTitle, true, 24);

            Text musicLabel = AddLabel(audioCard, $"Música: {Mathf.RoundToInt(musicVol * 100f)}%", 15, TextAnchor.MiddleLeft, DarkText, true, 24);
            musicLabel.gameObject.name = "MusicVolumeLabel";
            Slider musicSlider = CreateSettingsSlider(audioCard, "MusicVolumeSlider", musicVol, v =>
            {
                SetMusicVolumeSetting(v);
                musicLabel.text = $"Música: {Mathf.RoundToInt(Mathf.Clamp01(v) * 100f)}%";
            });
            musicSlider.SetValueWithoutNotify(musicVol);

            Text radioLabel = AddLabel(audioCard, $"Radio: {Mathf.RoundToInt(radioVol * 100f)}%", 15, TextAnchor.MiddleLeft, DarkText, true, 24);
            radioLabel.gameObject.name = "RadioVolumeLabel";
            Slider radioSlider = CreateSettingsSlider(audioCard, "RadioVolumeSlider", radioVol, v =>
            {
                SetRadioVolumeSetting(v);
                radioLabel.text = $"Radio: {Mathf.RoundToInt(Mathf.Clamp01(v) * 100f)}%";
            });
            radioSlider.SetValueWithoutNotify(radioVol);

            Text sfxLabel = AddLabel(audioCard, $"Efectos: {Mathf.RoundToInt(sfxVol * 100f)}%", 15, TextAnchor.MiddleLeft, DarkText, true, 24);
            sfxLabel.gameObject.name = "SfxVolumeLabel";
            Slider sfxSlider = CreateSettingsSlider(audioCard, "SfxVolumeSlider", sfxVol, v =>
            {
                SetSfxVolumeSetting(v);
                sfxLabel.text = $"Efectos: {Mathf.RoundToInt(Mathf.Clamp01(v) * 100f)}%";
            });
            sfxSlider.SetValueWithoutNotify(sfxVol);

            // 2. Tamaño de letra e interfaz (Normal / Grande / Muy grande, PlayerPrefs VDC_TextScale, R28.4)
            bool isVeryLargeText = UIFontHelper.IsVeryLargeTextEnabled();
            bool isLargeOnly = isLargeText && !isVeryLargeText;
            RectTransform textCard = AddCard("SettingsTextScaleCard", isLargeText ? 188f : 156f);
            VerticalLayoutGroup tvlg = textCard.gameObject.AddComponent<VerticalLayoutGroup>();
            tvlg.childAlignment = TextAnchor.UpperCenter;
            tvlg.childControlWidth = true;
            tvlg.childControlHeight = true;
            tvlg.childForceExpandWidth = true;
            tvlg.childForceExpandHeight = false;
            tvlg.spacing = 8;
            tvlg.padding = new RectOffset(22, 22, 14, 14);
            AjustarTarjetaAlContenido(textCard, isLargeText ? 188f : 156f);

            Text titleLabel = AddLabel(textCard, "LEGIBILIDAD · TAMAÑO DE LETRA E INTERFAZ", 16, TextAnchor.MiddleLeft, GoldenTitle, true, isLargeText ? 36f : 26f);
            titleLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
            titleLabel.verticalOverflow = VerticalWrapMode.Overflow;

            string scaleLabel = isVeryLargeText
                ? "Tamaño actual: Muy grande (máxima lectura)"
                : (isLargeOnly ? "Tamaño actual: Grande (lectura ampliada)" : "Tamaño actual: Normal (estándar)");
            Text scaleStatus = AddLabel(textCard, scaleLabel, 15, TextAnchor.MiddleLeft, MutedText, false, isLargeText ? 44f : 28f);
            scaleStatus.gameObject.name = "TextScaleStatusLabel";
            scaleStatus.horizontalOverflow = HorizontalWrapMode.Wrap;
            scaleStatus.verticalOverflow = VerticalWrapMode.Overflow;

            RectTransform btnRow = CreateAppsHorizontalRow(textCard, "TextScaleButtonsRow", isVeryLargeText ? 58f : (isLargeText ? 50f : 44f), 8);
            CreateSettingsToggleButton(btnRow, "BtnTextScale_Normal", "Normal", !isLargeText, () =>
            {
                SetTextScaleSetting(false);
                SetStatus("Tamaño de texto: Normal");
                ShowAjustes();
            });
            CreateSettingsToggleButton(btnRow, "BtnTextScale_Large", "Grande", isLargeOnly, () =>
            {
                SetTextScaleSetting(true);
                SetStatus("Tamaño de texto: Grande");
                ShowAjustes();
            });
            CreateSettingsToggleButton(btnRow, "BtnTextScale_ExtraLarge", "Muy grande", isVeryLargeText, () =>
            {
                SetTextScaleSettingExtraLarge();
                SetStatus("Tamaño de texto: Muy grande");
                ShowAjustes();
            });

            // 3. Compartir mi actividad (estadísticas para administrador)
            bool shareActivity = EstadisticasClient.CompartirActividadHabilitado;
            RectTransform activityCard = AddCard("SettingsActivityCard", isLargeText ? 192f : 170f);
            VerticalLayoutGroup actVlg = activityCard.gameObject.AddComponent<VerticalLayoutGroup>();
            actVlg.childAlignment = TextAnchor.UpperCenter;
            actVlg.childControlWidth = true;
            actVlg.childControlHeight = true;
            actVlg.childForceExpandWidth = true;
            actVlg.childForceExpandHeight = false;
            actVlg.spacing = 8;
            actVlg.padding = new RectOffset(22, 22, 14, 14);
            AjustarTarjetaAlContenido(activityCard, isLargeText ? 192f : 170f);

            Text actTitle = AddLabel(activityCard, "COMPARTIR MI ACTIVIDAD", 16, TextAnchor.MiddleLeft, GoldenTitle, true, isLargeText ? 32f : 26f);
            actTitle.horizontalOverflow = HorizontalWrapMode.Wrap;
            actTitle.verticalOverflow = VerticalWrapMode.Overflow;

            Text actDesc = AddLabel(
                activityCard,
                "Quien administra el juego ve tu nivel, tu tiempo jugado y tus resultados.",
                15,
                TextAnchor.MiddleLeft,
                MutedText,
                false,
                isLargeText ? 58f : 44f);
            actDesc.gameObject.name = "ShareActivityDescLabel";
            actDesc.horizontalOverflow = HorizontalWrapMode.Wrap;
            actDesc.verticalOverflow = VerticalWrapMode.Overflow;

            RectTransform actBtnRow = CreateAppsHorizontalRow(activityCard, "ShareActivityButtonsRow", isVeryLargeText ? 58f : (isLargeText ? 50f : 44f), 10);
            CreateSettingsToggleButton(actBtnRow, "BtnShareActivity_On", "Encendida", shareActivity, () =>
            {
                EstadisticasClient.CompartirActividadHabilitado = true;
                SetStatus("Compartir actividad: Encendida");
                ShowAjustes();
            });
            CreateSettingsToggleButton(actBtnRow, "BtnShareActivity_Off", "Apagada", !shareActivity, () =>
            {
                EstadisticasClient.CompartirActividadHabilitado = false;
                SetStatus("Compartir actividad: Apagada");
                ShowAjustes();
            });

            // Informes de errores (registro para reparar fallas)
            bool sendErrors = RegistroErrores.Activo;
            RectTransform errorCard = AddCard("SettingsErrorReportsCard", isLargeText ? 224f : 192f);
            VerticalLayoutGroup errVlg = errorCard.gameObject.AddComponent<VerticalLayoutGroup>();
            errVlg.childAlignment = TextAnchor.UpperCenter;
            errVlg.childControlWidth = true;
            errVlg.childControlHeight = true;
            errVlg.childForceExpandWidth = true;
            errVlg.childForceExpandHeight = false;
            errVlg.spacing = 8;
            errVlg.padding = new RectOffset(22, 22, 14, 14);
            AjustarTarjetaAlContenido(errorCard, isLargeText ? 224f : 192f);

            Text errTitle = AddLabel(errorCard, "ENVIAR INFORMES DE ERRORES", 16, TextAnchor.MiddleLeft, GoldenTitle, true, isLargeText ? 32f : 26f);
            errTitle.horizontalOverflow = HorizontalWrapMode.Wrap;
            errTitle.verticalOverflow = VerticalWrapMode.Overflow;

            Text errDesc = AddLabel(errorCard, RegistroErrores.Explicacion, 15, TextAnchor.MiddleLeft, MutedText, false, isLargeText ? 90f : 66f);
            errDesc.horizontalOverflow = HorizontalWrapMode.Wrap;
            errDesc.verticalOverflow = VerticalWrapMode.Overflow;

            RectTransform errBtnRow = CreateAppsHorizontalRow(errorCard, "ErrorReportsButtonsRow", isVeryLargeText ? 58f : (isLargeText ? 50f : 44f), 10);
            CreateSettingsToggleButton(errBtnRow, "BtnErrorReports_On", "Encendido", sendErrors, () =>
            {
                RegistroErrores.Activo = true;
                SetStatus("Informes de errores: Encendido");
                ShowAjustes();
            });
            CreateSettingsToggleButton(errBtnRow, "BtnErrorReports_Off", "Apagado", !sendErrors, () =>
            {
                RegistroErrores.Activo = false;
                SetStatus("Informes de errores: Apagado");
                ShowAjustes();
            });

            // 4. Controles táctiles (solo en el celular)
            if (MobileTouchControlsUI.IsMobilePlatform())
                CreateButton("CONTROLES", SageLight, () => { ForceClosePhone(); MisControlesUI.Abrir(); }, 52);

            CreateButton("GUARDAR EN LA NUBE", EmeraldGreen, AbrirGuardadoNubeDesdeAjustes, 52);

            CreateButton("Volver al Inicio del Teléfono", SageLight, ShowHome, 44);
        }

        private void AbrirGuardadoNubeDesdeAjustes()
        {
            ForceClosePhone();
            CloudSaveConflictUI.MostrarLoginCorreo();
        }

        public static float GetSavedMusicVolume()
        {
            // A1: SaveData.musicVolume es la única fuente de verdad. Si ya tiene un
            // valor guardado por el jugador (distinto del defecto 1f), gana sobre
            // cualquier PlayerPrefs antiguo del teléfono. PlayerPrefs queda solo
            // como fallback legacy previo a la migración de AudioManager.Start.
            float? savedVolume = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave?.musicVolume : (float?)null);
            if (savedVolume.HasValue && !Mathf.Approximately(savedVolume.Value, 1f))
                return Mathf.Clamp01(savedVolume.Value);

            if (PlayerPrefs.HasKey(MusicVolumePrefsKey))
                return Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolumePrefsKey, 0.8f));

            AudioManager audioMgr = AudioManager.ExistingInstance;
            if (audioMgr != null && audioMgr.musicSource != null)
                return Mathf.Clamp01(audioMgr.musicSource.volume);

            if (savedVolume.HasValue)
                return Mathf.Clamp01(savedVolume.Value);

            return 0.8f;
        }

        public static float GetSavedSfxVolume()
        {
            // A1: ídem GetSavedMusicVolume (SaveData.sfxVolume manda).
            float? savedVolume = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave?.sfxVolume : (float?)null);
            if (savedVolume.HasValue && !Mathf.Approximately(savedVolume.Value, 1f))
                return Mathf.Clamp01(savedVolume.Value);

            if (PlayerPrefs.HasKey(SfxVolumePrefsKey))
                return Mathf.Clamp01(PlayerPrefs.GetFloat(SfxVolumePrefsKey, 0.8f));

            AudioManager audioMgr = AudioManager.ExistingInstance;
            if (audioMgr != null && audioMgr.sfxSource != null)
                return Mathf.Clamp01(audioMgr.sfxSource.volume);

            if (savedVolume.HasValue)
                return Mathf.Clamp01(savedVolume.Value);

            return 0.8f;
        }

        public static void SetMusicVolumeSetting(float volume)
        {
            // A1: se mantiene la escritura en PlayerPrefs del teléfono (compatibilidad),
            // pero la fuente de verdad pasa a ser SaveData vía AudioManager.SetMusicVolume.
            float clamped = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat(MusicVolumePrefsKey, clamped);
            PlayerPrefs.Save();

            AudioManager audioMgr = AudioManager.ExistingInstance;
            if (audioMgr != null)
            {
                audioMgr.SetMusicVolume(clamped);
            }
            else if (SaveManager.Instance is var saveManagerRef && saveManagerRef != null && saveManagerRef.CurrentSave != null)
            {
                // Sin AudioManager vivo: sincronizar SaveData directamente (A1/A6).
                saveManagerRef.CurrentSave.musicVolume = clamped;
                saveManagerRef.MarkDirty();
            }
        }

        public static void SetSfxVolumeSetting(float volume)
        {
            // A1: ídem SetMusicVolumeSetting.
            float clamped = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat(SfxVolumePrefsKey, clamped);
            PlayerPrefs.Save();

            AudioManager audioMgr = AudioManager.ExistingInstance;
            if (audioMgr != null)
            {
                audioMgr.SetSFXVolume(clamped);
            }
            else if (SaveManager.Instance is var saveManagerRef && saveManagerRef != null && saveManagerRef.CurrentSave != null)
            {
                saveManagerRef.CurrentSave.sfxVolume = clamped;
                saveManagerRef.MarkDirty();
            }
        }

        /// <summary>
        /// Volumen de Radio Elqui. Reutiliza el volumen vivo de CustomRadioManager y su
        /// persistencia en PlayerPrefs (VDC_RadioVolume); no toca SaveData (R29).
        /// </summary>
        public static float GetSavedRadioVolume()
        {
            VillaDelChef.Phone.CustomRadioManager radio = VillaDelChef.Phone.CustomRadioManager.Instance;
            if (radio != null) return Mathf.Clamp01(radio.Volume);
            return Mathf.Clamp01(PlayerPrefs.GetFloat(RadioVolumePrefsKey, 0.85f));
        }

        public static void SetRadioVolumeSetting(float volume)
        {
            float clamped = Mathf.Clamp01(volume);
            VillaDelChef.Phone.CustomRadioManager radio = VillaDelChef.Phone.CustomRadioManager.Instance;
            if (radio != null)
            {
                // SetVolume aplica a la fuente y persiste la clave propia de la radio.
                radio.SetVolume(clamped);
                return;
            }

            // Sin radio viva: conservar la preferencia para la próxima sesión, con la
            // misma guarda que SetVolume para no contaminar los tests EditMode.
            if (!Application.isPlaying) return;
            PlayerPrefs.SetFloat(RadioVolumePrefsKey, clamped);
            PlayerPrefs.Save();
        }

        public static void SetTextScaleSetting(bool large)
        {
            UIFontHelper.SetLargeTextEnabled(large);
        }

        public static void SetTextScaleSettingExtraLarge()
        {
            UIFontHelper.SetVeryLargeTextEnabled(true);
        }

        private Slider CreateSettingsSlider(RectTransform parent, string name, float initialValue, UnityAction<float> onChanged)
        {
            RectTransform root = NewUIObject(name, parent).GetComponent<RectTransform>();
            LayoutElement le = root.gameObject.AddComponent<LayoutElement>();
            le.minHeight = 32f;
            le.preferredHeight = 32f;
            le.flexibleWidth = 1f;

            Image touchBg = root.gameObject.AddComponent<Image>();
            EnsureTouchHeight(touchBg, le.minHeight);
            touchBg.color = new Color(1f, 1f, 1f, 0.01f);

            RectTransform track = NewUIObject("Track", root).GetComponent<RectTransform>();
            track.anchorMin = new Vector2(0f, 0.5f);
            track.anchorMax = new Vector2(1f, 0.5f);
            track.offsetMin = new Vector2(12f, -5f);
            track.offsetMax = new Vector2(-12f, 5f);
            Image trackImg = track.gameObject.AddComponent<Image>();
            trackImg.color = new Color(0.84f, 0.80f, 0.74f, 1f);
            trackImg.raycastTarget = false;

            RectTransform fill = NewUIObject("Fill", track).GetComponent<RectTransform>();
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.one;
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;
            Image fillImg = fill.gameObject.AddComponent<Image>();
            fillImg.color = EmeraldGreen;
            fillImg.raycastTarget = false;

            RectTransform handleArea = NewUIObject("HandleArea", root).GetComponent<RectTransform>();
            // Sin alto propio: el Slider estira la perilla a todo el alto de esta zona.
            handleArea.anchorMin = new Vector2(0f, 0.5f);
            handleArea.anchorMax = new Vector2(1f, 0.5f);
            handleArea.offsetMin = new Vector2(12f, 0f);
            handleArea.offsetMax = new Vector2(-12f, 0f);

            RectTransform handle = NewUIObject("Handle", handleArea).GetComponent<RectTransform>();
            handle.anchorMin = new Vector2(0f, 0.5f);
            handle.anchorMax = new Vector2(0f, 0.5f);
            handle.pivot = new Vector2(0.5f, 0.5f);
            handle.anchoredPosition = Vector2.zero;
            handle.sizeDelta = new Vector2(24f, 24f);
            Image handleImg = handle.gameObject.AddComponent<Image>();
            handleImg.color = WarmAmber;
            handleImg.raycastTarget = false;
            handleImg.sprite = Resources.Load<Sprite>("UI/Touch/ui_touch_joystick_knob");
            if (handleImg.sprite != null) handleImg.color = Color.white;

            Slider slider = root.gameObject.AddComponent<Slider>();
            slider.targetGraphic = touchBg;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.SetValueWithoutNotify(Mathf.Clamp01(initialValue));
            if (onChanged != null) slider.onValueChanged.AddListener(onChanged);

            return slider;
        }

        private void CreateSettingsToggleButton(RectTransform parent, string name, string label, bool isActive, UnityAction onClick)
        {
            RectTransform btnRt = NewUIObject(name, parent).GetComponent<RectTransform>();
            LayoutElement le = btnRt.gameObject.AddComponent<LayoutElement>();
            le.flexibleWidth = 1f;
            le.minHeight = 44f;
            le.preferredHeight = 44f;
            le.flexibleHeight = 1f;

            Image img = btnRt.gameObject.AddComponent<Image>();
            Color bgColor = isActive ? EmeraldGreen : new Color(0.92f, 0.90f, 0.86f, 1f);
            img.color = bgColor;
            ApplyButtonFrame(btnRt.gameObject, isActive, isActive ? EmeraldGreen : new Color(0.38f, 0.25f, 0.14f, 0.75f));
            EnsureTouchHeight(img, le.minHeight);

            Button btn = btnRt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            ApplyButtonColors(btn);
            if (onClick != null) btn.onClick.AddListener(onClick);

            string caption = (isActive ? GetSelectedCheckPrefix() : "") + label;
            Color txtColor = isActive ? Color.white : DarkText;
            Text txt = AddFullText(btnRt, caption, 15, TextAnchor.MiddleCenter, txtColor, true);
            txt.rectTransform.offsetMin = new Vector2(4f, 2f);
            txt.rectTransform.offsetMax = new Vector2(-4f, -2f);
            txt.resizeTextForBestFit = true;
            txt.resizeTextMinSize = 14;
            txt.resizeTextMaxSize = txt.fontSize;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;
        }

        private RectTransform CreateAppsHorizontalRow(RectTransform parent, string name, float height, float spacing)
        {
            RectTransform row = NewUIObject(name, parent).GetComponent<RectTransform>();
            LayoutElement le = row.gameObject.AddComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;
            le.flexibleWidth = 1f;

            HorizontalLayoutGroup hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = false;
            hlg.spacing = spacing;
            return row;
        }
    }
}
