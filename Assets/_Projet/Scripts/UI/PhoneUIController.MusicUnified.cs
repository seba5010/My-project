using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using VillaDelChef.Phone;
using VillaDelChef.Phone.MusicProviders;

namespace VillaDelChef.UI
{
    // Extiende la UI REAL del telefono del restaurante, no crea un Canvas paralelo.
    public sealed partial class PhoneUIController
    {
        private enum MusicPage { Buscar, Cola, Listas, Historial }
        public bool RadioElquiV5IsVisible => opened && currentView == View.Musica && isActiveAndEnabled;
        private bool musicImportOpen;
        private bool musicImportArtistFirst = true;
        private string musicImportText = "";
        private string musicImportName = "";
        private MusicPage musicPage = MusicPage.Buscar;
        private UnifiedMusicHub musicHub;
        private DeviceNowPlayingService deviceMusic;
        private bool showingDeviceAccess;
        private Text deviceSongLabel;
        private bool musicHubSubscribed;
        private bool musicIsRendering;
        private string musicSearchText = "";
        private string musicPlaylistText = "";
        private static readonly Color MusicInk = new Color(0.075f, 0.13f, 0.15f, 1f);
        private static readonly Color MusicAccent = new Color(0.11f, 0.51f, 0.39f, 1f);
        private static readonly Color MusicSecondary = new Color(0.18f, 0.32f, 0.38f, 1f);
        private static readonly Color MusicSoft = new Color(0.91f, 0.96f, 0.94f, 1f);
        private static readonly Color MusicInactive = new Color(0.78f, 0.88f, 0.84f, 1f);

        public static float RadioElquiControlHeightForScale(float physicalScale)
        {
            return Mathf.Clamp(46f / Mathf.Max(0.01f, physicalScale), 48f, 76f);
        }

        private float MusicPhysicalScale()
        {
            float canvasScale = phoneCanvas != null ? phoneCanvas.scaleFactor : 1f;
            float panelScale = panel != null ? Mathf.Abs(panel.localScale.y) : 1f;
            return Mathf.Max(0.01f, canvasScale * panelScale);
        }

        private float MusicControlHeight() => RadioElquiControlHeightForScale(MusicPhysicalScale());

        private int MusicReadableFont(int authoredSize)
        {
            // R28.4: nunca dividir el tamaño de fuente por el factor de escala; garantizar mínimo 14 pt.
            return Mathf.Clamp(Mathf.Max(14, authoredSize), 14, 28);
        }

        private void EnsureMusicHub()
        {
            musicHub = musicHub != null ? musicHub : ((UnifiedMusicHub.Instance is var unifiedMusicHubRef && unifiedMusicHubRef != null ? unifiedMusicHubRef : GetComponent<UnifiedMusicHub>()));
            if (musicHub == null)
            {
                CustomRadioManager.EnsurePersistentInstance();
                musicHub = (UnifiedMusicHub.Instance is var unifiedMusicHubRef2 && unifiedMusicHubRef2 != null ? unifiedMusicHubRef2 : gameObject.AddComponent<UnifiedMusicHub>());
            }
            if (!musicHubSubscribed)
            {
                musicHub.OnUpdated += HandleMusicHubUpdated;
                UIFontHelper.OnTextScaleChanged -= HandleMusicTextScaleChanged;
                UIFontHelper.OnTextScaleChanged += HandleMusicTextScaleChanged;
                musicHubSubscribed = true;
            }
        }

        private void DisconnectMusicHub()
        {
            if (deviceMusic != null) deviceMusic.Changed -= RefreshDeviceSong;
            UIFontHelper.OnTextScaleChanged -= HandleMusicTextScaleChanged;
            if (musicHub != null && musicHubSubscribed)
                musicHub.OnUpdated -= HandleMusicHubUpdated;
            musicHubSubscribed = false;
        }

        private void HandleMusicTextScaleChanged(float _)
        {
            HandleMusicHubUpdated();
        }

        private void HandleMusicHubUpdated()
        {
            if (musicIsRendering || !opened || currentView != View.Musica || !isActiveAndEnabled) return;
            ShowMusic();
        }

        private void RenderUnifiedMusic()
        {
            EnsureMusicHub();
            musicIsRendering = true;
            try
            {
                BeginScreen(View.Musica, "RADIO ELQUI");
                // RadioElquiMobilePatch_v1: el buscador debe ser lo primero que se ve.
                RenderMusicNavigation();
                if (musicPage == MusicPage.Buscar)
                {
                    RenderMusicSearch();
                    RenderMusicPlayer();
                    RenderDeviceMusic();
                    RenderMusicSearchResults();
                }
                else
                {
                    RenderMusicPlayer();
                    RenderDeviceMusic();
                    if (musicPage == MusicPage.Cola)
                        RenderMusicQueue();
                    else if (musicPage == MusicPage.Listas)
                        RenderMusicPlaylists();
                    else
                        RenderMusicHistory();
                }
            }
            finally { musicIsRendering = false; }
        }

        private static void MusicVertical(RectTransform root, int padding = 12, int spacing = 6)
        {
            var layout = root.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(padding, padding, padding, padding);
            layout.spacing = spacing;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childForceExpandWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
        }

        private static void MusicHorizontal(RectTransform root, int padding = 8, int spacing = 6)
        {
            var layout = root.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(padding, padding, padding, padding);
            layout.spacing = spacing;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childForceExpandWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
        }

        private RectTransform MusicRow(Transform parent, string name, float height, Color? background = null)
        {
            var row = NewUIObject(name, parent).GetComponent<RectTransform>();
            var le = row.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;
            if (background.HasValue)
            {
                var image = row.gameObject.AddComponent<Image>();
                ApplySprite(image, cardSprite, background.Value);
            }
            return row;
        }

        private void MusicButton(Transform parent, string title, float width, UnityAction action, Color? color = null, bool flexibleWidth = false)
        {
            var btn = NewUIObject("Music_" + title, parent).GetComponent<RectTransform>();
            var le = btn.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = width;
            le.minWidth = width;
            if (flexibleWidth) le.flexibleWidth = 1f;
            float controlHeight = UIFontHelper.IsLargeTextEnabled() ? Mathf.Max(MusicControlHeight(), 58f) : MusicControlHeight();
            le.preferredHeight = controlHeight;
            le.minHeight = controlHeight;
            // Color plano deliberado: evita tintes claros de las pill sprites y texto invisible.
            var image = btn.gameObject.AddComponent<Image>();
            image.sprite = null;
            image.type = Image.Type.Simple;
            image.color = color ?? MusicAccent;
            var button = btn.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            ApplyButtonColors(button);
            button.onClick.AddListener(action);
            int baseFont = MusicReadableFont(20);
            var label = AddFullText(btn, title, baseFont, TextAnchor.MiddleCenter, Color.white, true);
            UIFontHelper.RegisterScaledText(label, Mathf.Max(15, baseFont), 15);
            label.resizeTextForBestFit = false;
            label.raycastTarget = false;
        }

        private void MusicDisabledButton(Transform parent, string title, float width)
        {
            var btn = NewUIObject("MusicDisabled_" + title, parent).GetComponent<RectTransform>();
            var layout = btn.gameObject.AddComponent<LayoutElement>();
            layout.preferredWidth = layout.minWidth = width;
            layout.preferredHeight = layout.minHeight = UIFontHelper.IsLargeTextEnabled() ? Mathf.Max(MusicControlHeight(), 58f) : MusicControlHeight();
            var image = btn.gameObject.AddComponent<Image>();
            image.sprite = null;
            image.color = new Color(0.45f, 0.49f, 0.50f, 1f);
            int baseFont = MusicReadableFont(18);
            var label = AddFullText(btn, title, baseFont, TextAnchor.MiddleCenter, Color.white, true);
            UIFontHelper.RegisterScaledText(label, Mathf.Max(15, baseFont), 15);
            label.raycastTarget = false;
        }

        private void RenderMusicPlayer()
        {
            float controlHeight = MusicControlHeight();
            RectTransform hero = AddCard("MusicPlayer", 318f + controlHeight * 2f, MusicInk);
            MusicVertical(hero, 12, 8);
            AddLabel(hero, "RADIO ELQUI  •  AHORA SUENA", 21, TextAnchor.MiddleLeft,
                new Color(0.67f, 0.96f, 0.81f), true, 30);
            VillaMusicTrack current = musicHub.Current;
            AddLabel(hero, current != null ? current.title : "Selecciona una canción", 25,
                TextAnchor.MiddleLeft, Color.white, true, 36);
            AddLabel(hero, current != null ? current.artist + "  •  " + current.genre : "Tu música, a tu ritmo", 20,
                TextAnchor.MiddleLeft, new Color(0.83f, 0.92f, 0.93f), false, 31);

            RenderMusicSeekBar(hero);

            RectTransform buttons = MusicRow(hero, "TransportControls", controlHeight + 4f);
            MusicHorizontal(buttons, 0, 6);
            MusicButton(buttons, "<<", 50, () => musicHub.Previous(), MusicSecondary);
            MusicButton(buttons, "-10s", 52, () => musicHub.SkipSeconds(-10f), MusicSecondary);
            MusicButton(buttons, musicHub.IsPlaying ? "Pausar" : (musicHub.IsLoading ? "Cargando" : "Reproducir"),
                86, () => musicHub.TogglePlayback(), MusicAccent);
            MusicButton(buttons, "+10s", 52, () => musicHub.SkipSeconds(10f), MusicSecondary);
            MusicButton(buttons, ">>", 50, () => musicHub.Next(), MusicSecondary);

            RectTransform repeat = MusicRow(hero, "RepeatControls", controlHeight + 4f);
            MusicHorizontal(repeat, 0, 4);
            MusicButton(repeat, musicHub.RepeatMode == 0 ? "Bucle: apagado" :
                musicHub.RepeatMode == 1 ? "Bucle: toda la cola" : "Bucle: una pista",
                304, () => musicHub.CycleRepeat(), musicHub.RepeatMode == 0 ? MusicSecondary : MusicAccent);
            AddLabel(hero, musicHub.Info, 18, TextAnchor.MiddleLeft,
                new Color(0.82f, 0.98f, 0.90f), false, 38);
        }

        private void RenderDeviceMusic()
        {
            if (deviceMusic != null) deviceMusic.Changed -= RefreshDeviceSong;
            deviceMusic = DeviceNowPlayingService.Instance;
            if (deviceMusic == null) return;
            deviceMusic.Changed += RefreshDeviceSong;
            float height = MusicControlHeight();
            float textScale = UIFontHelper.GetTextScale();
            bool largeText = UIFontHelper.IsLargeTextEnabled();
            float switchHeight = largeText ? Mathf.Max(height, 58f) : height;
            float songHeight = Mathf.Ceil(60f * textScale);
            float accessNoticeHeight = Mathf.Ceil(120f * textScale);
            float accessBtnHeight = largeText ? Mathf.Max(height, 58f) : height;
            float itunesNoteHeight = Mathf.Ceil(30f * textScale);
            showingDeviceAccess = deviceMusic.NeedsAccess;
            float cardMinHeight = songHeight + switchHeight * 2f + itunesNoteHeight +
                (showingDeviceAccess ? accessNoticeHeight + accessBtnHeight + 18f : 0f) + 48f;
            var card = AddCard("DeviceMusic", cardMinHeight, MusicInk);
            var cardLe = card.GetComponent<LayoutElement>();
            if (cardLe != null)
            {
                cardLe.minHeight = cardMinHeight;
                cardLe.preferredHeight = -1f;
            }
            var fitter = card.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            MusicVertical(card);
            deviceSongLabel = AddLabel(card, "", 18, TextAnchor.MiddleLeft, Color.white, true, songHeight);
            UIFontHelper.RegisterScaledText(deviceSongLabel, 18, 15);
            deviceSongLabel.supportRichText = false;
            RefreshDeviceSong();
            void Switch(string caption, bool active, UnityAction action)
            {
                var row = MusicRow(card, caption, switchHeight);
                MusicHorizontal(row, 0, 8);
                var captionLabel = AddLabel(row, caption, 16, TextAnchor.MiddleLeft, Color.white, true, switchHeight);
                UIFontHelper.RegisterScaledText(captionLabel, 16, 15);
                var captionLe = captionLabel.GetComponent<LayoutElement>();
                if (captionLe != null) captionLe.flexibleWidth = 1f;
                MusicButton(row, active ? "Sí" : "No", 72f, action,
                    active ? MusicAccent : MusicSecondary);
            }
            Switch("Detectar música del equipo", deviceMusic.Detect, () =>
            {
                deviceMusic.Configure(!deviceMusic.Detect, deviceMusic.Lookup);
                HandleMusicHubUpdated();
            });
            if (showingDeviceAccess)
            {
                var noticeLabel = AddLabel(card, "Para detectar música, permite el acceso a notificaciones de Villa del Chef en Android. Solo consultamos título, artista y estado de reproducción.", 16,
                    TextAnchor.MiddleLeft, Color.white, false, accessNoticeHeight);
                UIFontHelper.RegisterScaledText(noticeLabel, 16, 15);
                var accessRow = MusicRow(card, "NotificationAccess", accessBtnHeight);
                MusicHorizontal(accessRow, 0);
                MusicButton(accessRow, "Abrir ajustes de acceso", 240f,
                    deviceMusic.OpenNotificationSettings, MusicAccent, true);
            }
            Switch("Buscar género en internet", deviceMusic.Lookup, () =>
            {
                deviceMusic.Configure(deviceMusic.Detect, !deviceMusic.Lookup);
                HandleMusicHubUpdated();
            });
            var itunesNote = AddLabel(card, "La búsqueda envía título y artista a iTunes.", 15,
                TextAnchor.MiddleLeft, Color.white, false, itunesNoteHeight);
            UIFontHelper.RegisterScaledText(itunesNote, 15, 15);
        }

        private void RefreshDeviceSong()
        {
            if (deviceSongLabel == null || deviceMusic == null) return;
            if (showingDeviceAccess != deviceMusic.NeedsAccess)
            {
                HandleMusicHubUpdated();
                return;
            }
            var song = deviceMusic.Current;
            deviceSongLabel.text = song == null ? "Música del equipo" :
                "Escuchando: " + song.title + (song.artist.Length == 0 ? "" : " - " + song.artist) +
                (song.genre == "Desconocido" ? "" : " (" + song.genre + ")");
        }

        private void RenderMusicSeekBar(RectTransform hero)
        {
            // Contenedor con barra de progreso y tiempos; no reconstruirlo en Update.
            RectTransform barRow = MusicRow(hero, "RadioElquiSeekRow", 58f);
            MusicVertical(barRow, 0, 3);
            RectTransform touchRow = MusicRow(barRow, "SeekTouchArea", 29f);
            RectTransform root = NewUIObject("SeekSlider", touchRow).GetComponent<RectTransform>();
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;

            Image touch = root.gameObject.AddComponent<Image>();
            touch.color = new Color(1f, 1f, 1f, 0.015f); // Captura toques en toda la linea.

            RectTransform track = NewUIObject("SeekTrack", root).GetComponent<RectTransform>();
            track.anchorMin = new Vector2(0f, 0.5f);
            track.anchorMax = new Vector2(1f, 0.5f);
            track.offsetMin = new Vector2(14f, -5f);
            track.offsetMax = new Vector2(-14f, 5f);
            Image trackImage = track.gameObject.AddComponent<Image>();
            trackImage.color = new Color(0.34f, 0.46f, 0.46f, 1f);
            trackImage.raycastTarget = false;

            RectTransform fill = NewUIObject("SeekFill", track).GetComponent<RectTransform>();
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.one;
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;
            Image fillImage = fill.gameObject.AddComponent<Image>();
            fillImage.color = new Color(0.43f, 0.91f, 0.67f, 1f);
            fillImage.raycastTarget = false;

            RectTransform knobArea = NewUIObject("SeekHandleArea", root).GetComponent<RectTransform>();
            knobArea.anchorMin = Vector2.zero;
            knobArea.anchorMax = Vector2.one;
            knobArea.offsetMin = new Vector2(14f, 0f);
            knobArea.offsetMax = new Vector2(-14f, 0f);
            RectTransform knob = NewUIObject("SeekHandle", knobArea).GetComponent<RectTransform>();
            knob.anchorMin = new Vector2(0f, 0.5f);
            knob.anchorMax = new Vector2(0f, 0.5f);
            knob.sizeDelta = new Vector2(23f, 23f);
            Image knobImage = knob.gameObject.AddComponent<Image>();
            knobImage.color = Color.white;
            knobImage.raycastTarget = false;

            Slider slider = root.gameObject.AddComponent<Slider>();
            slider.targetGraphic = touch;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.fillRect = fill;
            slider.handleRect = knob;
            slider.SetValueWithoutNotify(0f);

            RectTransform timings = MusicRow(barRow, "SeekTimes", 25f);
            MusicHorizontal(timings, 0, 2);
            Text elapsed = AddLabel(timings, "0:00", 18, TextAnchor.MiddleLeft, Color.white, true, 24f);
            elapsed.GetComponent<LayoutElement>().flexibleWidth = 1;
            Text duration = AddLabel(timings, "--:--", 18, TextAnchor.MiddleRight, Color.white, true, 24f);
            duration.GetComponent<LayoutElement>().flexibleWidth = 1;
            root.gameObject.AddComponent<RadioElquiTimelineView>().Initialize(slider, elapsed, duration, musicHub);
        }

        private void RenderMusicNavigation()
        {
            // Dos botones por linea en vez de comprimir cuatro etiquetas.
            float controlHeight = MusicControlHeight();
            RectTransform tabs = AddCard("RadioElquiNavigation", 32f + controlHeight * 2f, MusicSoft);
            MusicVertical(tabs, 9, 4);
            RectTransform first = MusicRow(tabs, "MusicTabsTop", controlHeight + 4f);
            MusicHorizontal(first, 1, 8);
            MusicTabButton(first, MusicPage.Buscar, "Buscar");
            MusicTabButton(first, MusicPage.Cola, "Cola");
            RectTransform second = MusicRow(tabs, "MusicTabsBottom", controlHeight + 4f);
            MusicHorizontal(second, 1, 8);
            MusicTabButton(second, MusicPage.Listas, "Listas");
            MusicTabButton(second, MusicPage.Historial, "Historial");
        }

        private void MusicTabButton(Transform parent, MusicPage page, string title)
        {
            MusicButton(parent, title, 158, () => { musicPage = page; ShowMusic(); },
                musicPage == page ? MusicAccent : MusicSecondary);
        }

        private InputField MusicInput(Transform parent, string hint, string original, Action<string> onChanged)
        {
            RectTransform root = NewUIObject("MusicInput", parent).GetComponent<RectTransform>();
            var le = root.gameObject.AddComponent<LayoutElement>();
            float controlHeight = MusicControlHeight();
            le.minHeight = controlHeight;
            le.preferredHeight = controlHeight;
            le.flexibleWidth = 1f;
            var bg = root.gameObject.AddComponent<Image>();
            bg.sprite = null;
            bg.color = Color.white;
            var field = root.gameObject.AddComponent<InputField>();
            var entry = AddFullText(root, "", MusicReadableFont(23), TextAnchor.MiddleLeft, MusicInk);
            entry.rectTransform.offsetMin = new Vector2(14, 0);
            entry.rectTransform.offsetMax = new Vector2(-14, 0);
            var placeholder = AddFullText(root, hint, MusicReadableFont(20), TextAnchor.MiddleLeft, MutedText);
            placeholder.rectTransform.offsetMin = new Vector2(14, 0);
            placeholder.rectTransform.offsetMax = new Vector2(-14, 0);
            field.textComponent = entry;
            field.placeholder = placeholder;
            field.characterLimit = 100;
            field.shouldHideMobileInput = false;
            field.keyboardType = TouchScreenKeyboardType.Default;
            field.text = original;
            field.onValueChanged.AddListener(value => onChanged(value));
            return field;
        }

        private void RenderMusicSearch()
        {
            float controlHeight = MusicControlHeight();
            RectTransform card = AddCard("RadioElquiSearch", 89f + controlHeight * 2f, MusicSoft);
            MusicVertical(card, 12, 8);
            AddLabel(card, "BUSCAR MÚSICA", 23, TextAnchor.MiddleLeft, MusicInk, true, 31);
            MusicInput(card, "Escribe canción o artista...", musicSearchText,
                text => musicSearchText = text);
            var searchRow = MusicRow(card, "MusicSearchAction", controlHeight + 4f);
            MusicHorizontal(searchRow, 0, 4);
            MusicButton(searchRow, musicHub.IsSearching ? "Buscando..." : "BUSCAR", 300,
                () => musicHub.SearchOnline(musicSearchText), MusicAccent);

            RectTransform actions = AddCard("RadioElquiLocalAction", controlHeight * 3f + 206f, MusicSoft);
            MusicVertical(actions, 9, 6);
            AddLabel(actions, "MI MÚSICA", 20, TextAnchor.MiddleLeft, MusicInk, true, 28);
            RectTransform localTop = MusicRow(actions, "LocalImportAction", controlHeight + 4f);
            MusicHorizontal(localTop, 0, 8);
            MusicButton(localTop, "Elegir mi música", 305,
                () => musicHub.SelectLocalAudio(), MusicAccent);
            RectTransform localBottom = MusicRow(actions, "LocalLibraryAction", controlHeight + 4f);
            MusicHorizontal(localBottom, 0, 8);
            MusicButton(localBottom, "Ver mi biblioteca", 305,
                () => musicHub.ShowLocalLibrary(), MusicSecondary);
            AddLabel(actions, "Elige canciones de tu equipo (MP3, WAV u OGG) para escucharlas en el restaurante.",
                15, TextAnchor.MiddleLeft, MutedText, false, 42);
            RenderMusicShareOptIn(actions, controlHeight);
        }

        private void RenderMusicSearchResults()
        {
            MusicTrackList("Resultados", musicHub.Results, false, false, false);
            AddInfoText("Búsqueda unificada en fuentes autorizadas y archivos personales. " +
                "Audius + ccMixter + Openverse. Resultados únicos. Las pistas caídas se ocultan temporalmente; se reintentan después. Respetar atribución y licencias individuales.", 110);
        }

        private void RenderMusicQueue()
        {
            var current = musicHub.Current;
            AddInfoText("Cola: " + musicHub.Queue.Count + " canción(es). Ahora: " + (current == null ? "ninguna" : current.title), 68);
            MusicTrackList("Cola de reproducción", musicHub.Queue, true, false, false);
            CreateButton("Vaciar cola", MusicSecondary, () => musicHub.ClearQueue(), 44);
        }

        private void RenderMusicPlaylists()
        {
            float controlHeight = MusicControlHeight();
            RectTransform card = AddCard("RadioElquiNewList", 78f + controlHeight, MusicSoft);
            MusicVertical(card, 12, 7);
            AddLabel(card, "Crear una playlist", 17, TextAnchor.MiddleLeft, MusicInk, true, 28);
            var row = MusicRow(card, "NewListRow", controlHeight + 4f);
            MusicHorizontal(row, 0, 6);
            MusicInput(row, "Nombre de playlist", musicPlaylistText, s => musicPlaylistText = s);
            MusicButton(row, "Crear", 70, () => { musicHub.CreatePlaylist(musicPlaylistText); musicPlaylistText = ""; });

            CreateButton(musicImportOpen ? "Cerrar importador" : "Importar playlist TXT / CSV", MusicSecondary, () =>
            { musicImportOpen = !musicImportOpen; ShowMusic(); }, 44);
            if (musicImportOpen) RenderMusicImporter();

            var names = AddCard("RadioElquiLists", Mathf.Max(86f, 52f + musicHub.Playlists.Count * (controlHeight + 10f)), CardBgLight);
            MusicVertical(names, 10, 4);
            AddLabel(names, "Tus playlists guardadas", 17, TextAnchor.MiddleLeft, MusicInk, true, 28);
            for (int i = 0; i < musicHub.Playlists.Count; i++)
            {
                int index = i;
                var list = musicHub.Playlists[i];
                var listRow = MusicRow(names, "ListRow", controlHeight + 4f);
                MusicHorizontal(listRow, 1, 4);
                var text = AddLabel(listRow,
                    (index == musicHub.SelectedPlaylistIndex ? "● " : "○ ") + list.name + " (" + list.tracks.Count + ")",
                    15, TextAnchor.MiddleLeft, MusicInk, false, 37);
                text.gameObject.GetComponent<LayoutElement>().flexibleWidth = 1;
                MusicButton(listRow, "Elegir", 65, () => musicHub.SelectPlaylist(index), MusicSecondary);
            }
            var selected = musicHub.Playlists.Count > 0 ? musicHub.Playlists[musicHub.SelectedPlaylistIndex] : null;
            AddInfoText(selected == null ? "Sin playlist" : "Seleccionada: " + selected.name, 55);
            CreateButton(musicHub.ResolvingImports ? "Buscando coincidencias..." :
                "Buscar en Audius + ccMixter + Openverse", MusicSecondary,
                () => musicHub.ResolveSelectedPlaylist(), 44);
            CreateButton("▶ Reproducir playlist", MusicAccent, () => musicHub.PlaySelectedPlaylist(), 45);
            if (selected != null) MusicTrackList("Canciones guardadas", selected.tracks, false, true, false);
        }

        private void RenderMusicImporter()
        {
            float controlHeight = MusicControlHeight();
            var card = AddCard("RadioElquiImport", 340f + controlHeight * 2f, MusicSoft);
            MusicVertical(card, 12, 7);
            AddLabel(card, "Trae tus listas sin vincular cuentas", 17, TextAnchor.MiddleLeft, MusicInk, true, 29);
            AddLabel(card, "Exporta TXT/CSV desde una herramienta compatible. Sólo se importan títulos y artistas; no audio.",
                15, TextAnchor.MiddleLeft, MutedText, false, 59);
            var titleRow = MusicRow(card, "ImportName", controlHeight + 4f);
            MusicHorizontal(titleRow, 0, 5);
            MusicInput(titleRow, "Nombre de playlist...", musicImportName, s => musicImportName = s);
            var data = MusicRow(card, "ImportText", 117, Color.white);
            var input = MusicInput(data, "Pega CSV o varias líneas: Artista - Canción", musicImportText,
                s => musicImportText = s);
            input.lineType = InputField.LineType.MultiLineNewline;
            input.characterLimit = 262144;
            input.GetComponent<RectTransform>().anchorMin = Vector2.zero;
            input.GetComponent<RectTransform>().anchorMax = Vector2.one;
            input.GetComponent<RectTransform>().offsetMin = new Vector2(6, 6);
            input.GetComponent<RectTransform>().offsetMax = new Vector2(-6, -6);
            var actions = MusicRow(card, "ImportActions", controlHeight + 4f);
            MusicHorizontal(actions, 0, 5);
            MusicButton(actions, musicImportArtistFirst ? "TXT: Artista - Tema" : "TXT: Tema - Artista", 186, () =>
            { musicImportArtistFirst = !musicImportArtistFirst; ShowMusic(); }, MusicSecondary);
            MusicButton(actions, "Importar", 103, () =>
            {
                if (musicHub.ImportPlaylistText(musicImportName, musicImportText, musicImportArtistFirst) > 0)
                { musicImportOpen = false; musicImportText = ""; musicImportName = ""; }
                ShowMusic();
            });
            CreateButton("Importar último CSV/TXT de carpeta (PC)", MusicSecondary, () =>
            {
                if (musicHub.ImportLatestFile(musicImportName, musicImportArtistFirst) > 0)
                { musicImportOpen = false; musicImportName = ""; }
                ShowMusic();
            }, 43);
        }

        private void RenderMusicHistory()
        {
            AddInfoText("Últimas canciones reproducidas (hasta 100). Guarda tus favoritas o añádelas de nuevo a la cola.", 77);
            MusicTrackList("Historial", musicHub.History, false, false, true);
            CreateButton("Borrar historial", MusicSecondary, () => musicHub.ClearHistory(), 44);
        }

        private void MusicTrackList(string title, IReadOnlyList<VillaMusicTrack> tracks,
            bool queueMode, bool playlistMode, bool historyMode)
        {
            float controlHeight = MusicControlHeight();
            float trackHeight = 176f + controlHeight;
            float visible = Mathf.Min(3, Mathf.Max(1, tracks.Count));
            float panelHeight = 70f + visible * (trackHeight + 7f);
            RectTransform card = AddCard("MusicList_" + title, panelHeight, CardBgLight);
            MusicVertical(card, 10, 6);
            AddLabel(card, title + " (" + tracks.Count + ")", 23,
                TextAnchor.MiddleLeft, MusicInk, true, 37);
            var viewport = MusicRow(card, "Viewport", visible * (trackHeight + 2f));
            viewport.gameObject.AddComponent<RectMask2D>();
            var vpImg = viewport.gameObject.AddComponent<Image>();
            vpImg.color = Color.clear;
            var content = NewUIObject("TrackContent", viewport).GetComponent<RectTransform>();
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(2, 2, 0, 0);
            layout.spacing = 7;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childForceExpandWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40;

            if (tracks.Count == 0)
            {
                AddLabel(content, "Todavía no hay canciones. Busca otra vez.",
                    MusicReadableFont(18), TextAnchor.MiddleCenter, MutedText, false, 48);
                return;
            }
            for (int i = 0; i < tracks.Count; i++)
            {
                int at = historyMode ? tracks.Count - 1 - i : i;
                VillaMusicTrack song = tracks[at];
                if (song == null) continue;
                var row = MusicRow(content, "Pista_" + at, trackHeight,
                    i % 2 == 0 ? MusicSoft : new Color(0.975f, 0.985f, 0.98f, 1f));
                MusicVertical(row, 7, 2);
                var titleText = AddLabel(row, song.title, MusicReadableFont(22), TextAnchor.MiddleLeft,
                    MusicInk, true, 37);
                titleText.horizontalOverflow = HorizontalWrapMode.Wrap;
                string source = string.IsNullOrWhiteSpace(song.sourceLabel) ? song.provider : song.sourceLabel;
                string availability = RadioElquiFederatedProviders.IsTrackHidden(song)
                    ? "OCULTA TEMPORALMENTE" : MusicRightsPolicy.AvailabilityLabel(song);
                string genre = string.IsNullOrWhiteSpace(song.genre) ? "Género no indicado" : song.genre;
                var subtitle = AddLabel(row, song.artist + "  ·  " + source + "  ·  " +
                    availability + "  ·  " + genre,
                    MusicReadableFont(18), TextAnchor.MiddleLeft, MutedText, false, 54);
                subtitle.horizontalOverflow = HorizontalWrapMode.Wrap;

                string license = string.IsNullOrWhiteSpace(song.licenseCode)
                    ? "Licencia no indicada" : "Licencia " + song.licenseCode;
                string attribution = string.IsNullOrWhiteSpace(song.attribution)
                    ? string.Empty : "  ·  " + song.attribution;
                var licenseLabel = AddLabel(row, license + attribution, MusicReadableFont(15),
                    TextAnchor.MiddleLeft, MutedText, false, 54);
                licenseLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
                licenseLabel.verticalOverflow = VerticalWrapMode.Truncate;

                var buttons = MusicRow(row, "PistaAcciones", controlHeight + 4f);
                MusicHorizontal(buttons, 0, 5);
                if (queueMode)
                {
                    if (MusicRightsPolicy.CanPlayNow(song))
                        MusicButton(buttons, "Reproducir", 135, () => musicHub.PlayIndex(at));
                    else if (RadioElquiFederatedProviders.IsTrackHidden(song))
                        MusicDisabledButton(buttons, "Oculta 5 min", 135);
                    else
                        MusicDisabledButton(buttons, "No disponible", 135);
                    MusicButton(buttons, "Quitar", 110, () => musicHub.RemoveFromQueue(at), MusicSecondary);
                }
                else if (playlistMode)
                {
                    if (!MusicRightsPolicy.CanPlayNow(song))
                        MusicButton(buttons, "Buscar", 118, () =>
                        { musicSearchText = song.title + " " + song.artist;
                          musicPage = MusicPage.Buscar;
                          musicHub.SearchOnline(musicSearchText); }, MusicSecondary);
                    else
                        MusicButton(buttons, "A cola", 115, () => musicHub.AddToQueue(song));
                    MusicButton(buttons, "Quitar", 112, () => musicHub.RemoveFromSelectedPlaylist(at), MusicSecondary);
                }
                else
                {
                    if (MusicRightsPolicy.CanPlayNow(song))
                    {
                        MusicButton(buttons, "Reproducir", 62, () => musicHub.PlayNow(song));
                        MusicButton(buttons, "Cola", 65, () => musicHub.AddToQueue(song), MusicSecondary);
                    }
                    else if (RadioElquiFederatedProviders.IsTrackHidden(song))
                        MusicDisabledButton(buttons, "Oculta", 132);
                    else MusicDisabledButton(buttons, "Sin audio", 132);
                    MusicButton(buttons, "Favoritos", 99, () => musicHub.AddToSelectedPlaylist(song), MusicAccent);
                    if (song.provider == "audius" || song.provider == "ccmixter" || song.provider == "openverse")
                        MusicButton(buttons, "Info", 63, () => OpenMusicCredits(song.creditUrl), MusicSecondary);
                }
            }
        }

        private void RenderMusicShareOptIn(RectTransform parent, float controlHeight)
        {
            bool enabled = UnifiedMusicHub.ShareListeningEnabled;
            var row = MusicRow(parent, "ShareListeningRow", controlHeight + 4f);
            MusicHorizontal(row, 0, 8);
            var caption = AddLabel(row, "Compartir lo que escucho", 16, TextAnchor.MiddleLeft, MusicInk, true, controlHeight);
            caption.supportRichText = false;
            var captionLe = caption.GetComponent<LayoutElement>();
            if (captionLe != null) captionLe.flexibleWidth = 1f;
            MusicButton(row, enabled ? "Sí" : "No", 72f, () =>
            {
                UnifiedMusicHub.SetShareListeningEnabled(!UnifiedMusicHub.ShareListeningEnabled);
                HandleMusicHubUpdated();
            }, enabled ? MusicAccent : MusicSecondary);

            var note = AddLabel(parent,
                "Apagado por defecto. Si lo activas, solo se envía título, artista y género para mejorar la radio. Nunca se envían archivos, rutas ni cuentas.",
                16, TextAnchor.MiddleLeft, MutedText, false, 72f);
            note.supportRichText = false;
            note.horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        private static void OpenMusicCredits(string url)
        {
            if (string.IsNullOrEmpty(url)) return;
            // Solo se abren fichas de credito conocidas; nunca URLs arbitrarias del JSON.
            Uri uri;
            if (!Uri.TryCreate(url, UriKind.Absolute, out uri) ||
                uri.Scheme != Uri.UriSchemeHttps || uri.IsLoopback) return;

            bool allowed = uri.Host.Equals("audius.co", StringComparison.OrdinalIgnoreCase) ||
                           uri.Host.EndsWith(".audius.co", StringComparison.OrdinalIgnoreCase) ||
                           uri.Host.Equals("ccmixter.org", StringComparison.OrdinalIgnoreCase) ||
                           uri.Host.EndsWith(".ccmixter.org", StringComparison.OrdinalIgnoreCase) ||
                           uri.Host.Equals("ccmixter.com", StringComparison.OrdinalIgnoreCase) ||
                           uri.Host.EndsWith(".ccmixter.com", StringComparison.OrdinalIgnoreCase) ||
                           uri.Host.Equals("openverse.org", StringComparison.OrdinalIgnoreCase) ||
                           uri.Host.EndsWith(".openverse.org", StringComparison.OrdinalIgnoreCase) ||
                           uri.Host.Equals("creativecommons.org", StringComparison.OrdinalIgnoreCase) ||
                           uri.Host.EndsWith(".creativecommons.org", StringComparison.OrdinalIgnoreCase);
            if (allowed) Application.OpenURL(uri.AbsoluteUri);
        }
    }
}
