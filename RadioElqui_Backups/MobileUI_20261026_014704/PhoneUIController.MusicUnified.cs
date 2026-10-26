using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using VillaDelChef.Phone;

namespace VillaDelChef.UI
{
    // Extiende la UI REAL del telefono del restaurante, no crea un Canvas paralelo.
    public sealed partial class PhoneUIController
    {
        private enum MusicPage { Buscar, Cola, Listas, Historial }
        private bool musicImportOpen;
        private bool musicImportArtistFirst = true;
        private string musicImportText = "";
        private string musicImportName = "";
        private MusicPage musicPage = MusicPage.Buscar;
        private UnifiedMusicHub musicHub;
        private bool musicHubSubscribed;
        private bool musicIsRendering;
        private string musicSearchText = "";
        private string musicPlaylistText = "";
        private static readonly Color MusicInk = new Color(0.075f, 0.13f, 0.15f, 1f);
        private static readonly Color MusicAccent = new Color(0.11f, 0.51f, 0.39f, 1f);
        private static readonly Color MusicSecondary = new Color(0.18f, 0.32f, 0.38f, 1f);
        private static readonly Color MusicSoft = new Color(0.91f, 0.96f, 0.94f, 1f);
        private static readonly Color MusicInactive = new Color(0.78f, 0.88f, 0.84f, 1f);

        private void EnsureMusicHub()
        {
            musicHub = musicHub != null ? musicHub : GetComponent<UnifiedMusicHub>();
            if (musicHub == null) musicHub = gameObject.AddComponent<UnifiedMusicHub>();
            if (!musicHubSubscribed)
            {
                musicHub.OnUpdated += HandleMusicHubUpdated;
                musicHubSubscribed = true;
            }
        }

        private void DisconnectMusicHub()
        {
            if (musicHub != null && musicHubSubscribed)
                musicHub.OnUpdated -= HandleMusicHubUpdated;
            musicHubSubscribed = false;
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
                RenderMusicPlayer();
                RenderMusicNavigation();
                if (musicPage == MusicPage.Buscar) RenderMusicSearch();
                else if (musicPage == MusicPage.Cola) RenderMusicQueue();
                else if (musicPage == MusicPage.Listas) RenderMusicPlaylists();
                else RenderMusicHistory();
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

        private void MusicButton(Transform parent, string title, float width, UnityAction action, Color? color = null)
        {
            var btn = NewUIObject("Music_" + title, parent).GetComponent<RectTransform>();
            var le = btn.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = width;
            le.minWidth = width;
            le.preferredHeight = 44f;
            var image = btn.gameObject.AddComponent<Image>();
            Color buttonColor = color ?? MusicAccent;
            ApplySprite(image, pillActiveSprite, buttonColor);
            var button = btn.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            ApplyButtonColors(button);
            button.onClick.AddListener(action);
            Color textColor = buttonColor.grayscale >= 0.62f ? MusicInk : Color.white;
            var text = AddFullText(btn, title, 17, TextAnchor.MiddleCenter, textColor, true);
            text.raycastTarget = false;
            if (textColor == Color.white)
                AddTextShadow(text, new Color(0.02f, 0.08f, 0.07f, 0.9f), new Vector2(1f, -1f));
        }

        private void RenderMusicPlayer()
        {
            RectTransform hero = AddCard("MusicPlayer", 182, MusicInk);
            MusicVertical(hero, 12, 5);
            AddLabel(hero, "RADIO ELQUI  •  Tu música en la Villa", 17, TextAnchor.MiddleLeft, new Color(0.68f, 0.96f, 0.81f), true, 25);
            var current = musicHub.Current;
            AddLabel(hero, current != null ? current.title : "Selecciona una canción", 19, TextAnchor.MiddleLeft, Color.white, true, 27);
            AddLabel(hero, current != null ? current.artist + "  ·  " + current.genre : "Busca música o abre tus archivos locales", 15,
                TextAnchor.MiddleLeft, new Color(0.8f, 0.88f, 0.91f), false, 26);
            var ctrl = MusicRow(hero, "PlayerControls", 42f);
            MusicHorizontal(ctrl, 0, 6);
            MusicButton(ctrl, "|◀", 50, () => musicHub.Previous(), MusicSecondary);
            MusicButton(ctrl, musicHub.IsPlaying ? "||" : (musicHub.IsLoading ? "···" : "▶"), 50,
                () => musicHub.TogglePlayback(), MusicAccent);
            MusicButton(ctrl, "▶|", 50, () => musicHub.Next(), MusicSecondary);
            MusicButton(ctrl, musicHub.RepeatMode == 0 ? "Bucle: OFF" : musicHub.RepeatMode == 1 ? "Bucle: TODO" : "Bucle: 1",
                116, () => musicHub.CycleRepeat(), musicHub.RepeatMode == 0 ? MusicSecondary : MusicAccent);
            AddLabel(hero, musicHub.Info, 14, TextAnchor.MiddleLeft, new Color(0.68f, 0.96f, 0.81f), false, 24);
        }

        private void RenderMusicNavigation()
        {
            RectTransform tabRow = AddCard("RadioElquiNavigation", 59, MusicSoft);
            MusicHorizontal(tabRow, 7, 4);
            MusicTabButton(tabRow, MusicPage.Buscar, "Buscar");
            MusicTabButton(tabRow, MusicPage.Cola, "Cola");
            MusicTabButton(tabRow, MusicPage.Listas, "Listas");
            MusicTabButton(tabRow, MusicPage.Historial, "Historial");
        }

        private void MusicTabButton(Transform parent, MusicPage page, string title)
        {
            MusicButton(parent, title, 76, () => { musicPage = page; ShowMusic(); },
                musicPage == page ? MusicAccent : MusicInactive);
        }

        private InputField MusicInput(Transform parent, string hint, string original, Action<string> onChanged)
        {
            RectTransform root = NewUIObject("MusicInput", parent).GetComponent<RectTransform>();
            var le = root.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = 44;
            le.flexibleWidth = 1;
            var bg = root.gameObject.AddComponent<Image>();
            ApplySprite(bg, cardSprite, Color.white);
            var field = root.gameObject.AddComponent<InputField>();
            var entry = AddFullText(root, "", 17, TextAnchor.MiddleLeft, MusicInk);
            entry.rectTransform.offsetMin = new Vector2(12, 0);
            entry.rectTransform.offsetMax = new Vector2(-8, 0);
            var placeholder = AddFullText(root, hint, 16, TextAnchor.MiddleLeft, MutedText);
            placeholder.rectTransform.offsetMin = new Vector2(12, 0);
            placeholder.rectTransform.offsetMax = new Vector2(-8, 0);
            field.textComponent = entry;
            field.placeholder = placeholder;
            field.characterLimit = 90;
            field.text = original;
            field.onValueChanged.AddListener(value => onChanged(value));
            return field;
        }

        private void RenderMusicSearch()
        {
            RectTransform card = AddCard("RadioElquiSearch", 127, MusicSoft);
            MusicVertical(card, 12, 7);
            AddLabel(card, "Encuentra canciones y artistas", 17, TextAnchor.MiddleLeft, MusicInk, true, 27);
            var row = MusicRow(card, "SearchRow", 50);
            MusicHorizontal(row, 0, 6);
            MusicInput(row, "Canción o artista...", musicSearchText, s => musicSearchText = s);
            MusicButton(row, "Buscar", 76, () => musicHub.SearchOnline(musicSearchText));

            RectTransform actions = AddCard("RadioElquiLocalAction", 51, MusicSoft);
            MusicHorizontal(actions, 8, 4);
            MusicButton(actions, "Mis archivos locales", 190, () => musicHub.ShowLocalLibrary(), MusicSecondary);
            MusicButton(actions, "Actualizar", 102, () => musicHub.SearchOnline(musicSearchText), MusicAccent);

            MusicTrackList("Resultados", musicHub.Results, false, false, false);
            AddInfoText("Catálogo Audius y archivos personales. La disponibilidad depende del artista y la conexión. Créditos en el perfil de cada pista.", 76);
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
            RectTransform card = AddCard("RadioElquiNewList", 128, MusicSoft);
            MusicVertical(card, 12, 7);
            AddLabel(card, "Crear una playlist", 17, TextAnchor.MiddleLeft, MusicInk, true, 28);
            var row = MusicRow(card, "NewListRow", 50);
            MusicHorizontal(row, 0, 6);
            MusicInput(row, "Nombre de playlist", musicPlaylistText, s => musicPlaylistText = s);
            MusicButton(row, "Crear", 70, () => { musicHub.CreatePlaylist(musicPlaylistText); musicPlaylistText = ""; });

            CreateButton(musicImportOpen ? "Cerrar importador" : "Importar playlist TXT / CSV", MusicSecondary, () =>
            { musicImportOpen = !musicImportOpen; ShowMusic(); }, 44);
            if (musicImportOpen) RenderMusicImporter();

            var names = AddCard("RadioElquiLists", Mathf.Max(86f, 50f + musicHub.Playlists.Count * 49f), CardBgLight);
            MusicVertical(names, 10, 4);
            AddLabel(names, "Tus playlists guardadas", 17, TextAnchor.MiddleLeft, MusicInk, true, 28);
            for (int i = 0; i < musicHub.Playlists.Count; i++)
            {
                int index = i;
                var list = musicHub.Playlists[i];
                var listRow = MusicRow(names, "ListRow", 42);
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
                "Encontrar canciones disponibles (Audius)", MusicSecondary,
                () => musicHub.ResolveSelectedPlaylist(), 44);
            CreateButton("▶ Reproducir playlist", MusicAccent, () => musicHub.PlaySelectedPlaylist(), 45);
            if (selected != null) MusicTrackList("Canciones guardadas", selected.tracks, false, true, false);
        }

        private void RenderMusicImporter()
        {
            var card = AddCard("RadioElquiImport", 440, MusicSoft);
            MusicVertical(card, 12, 7);
            AddLabel(card, "Trae tus listas sin vincular cuentas", 17, TextAnchor.MiddleLeft, MusicInk, true, 29);
            AddLabel(card, "Exporta TXT/CSV desde una herramienta compatible. Sólo se importan títulos y artistas; no audio.",
                15, TextAnchor.MiddleLeft, MutedText, false, 59);
            var titleRow = MusicRow(card, "ImportName", 48);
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
            var actions = MusicRow(card, "ImportActions", 42);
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
            float visible = Mathf.Min(5, Mathf.Max(1, tracks.Count));
            float panelHeight = 53 + visible * 77;
            RectTransform card = AddCard("MusicList_" + title, panelHeight, CardBgLight);
            MusicVertical(card, 11, 7);
            AddLabel(card, title + " (" + tracks.Count + ")", 17, TextAnchor.MiddleLeft, MusicInk, true, 28);
            var viewport = MusicRow(card, "Viewport", visible * 76);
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
            layout.spacing = 4;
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
            scroll.scrollSensitivity = 28;

            if (tracks.Count == 0)
            {
                MusicRowText(content, "Todavía no hay canciones en esta sección.");
                return;
            }
            for (int i = 0; i < tracks.Count; i++)
            {
                int at = historyMode ? tracks.Count - 1 - i : i;
                VillaMusicTrack song = tracks[at];
                if (song == null) continue;
                var row = MusicRow(content, "Pista_" + at, 72, i % 2 == 0 ? MusicSoft : new Color(0.965f, 0.975f, 0.965f, 1f));
                MusicHorizontal(row, 5, 3);
                string line = song.title + "\n" + song.artist + " · " +
                    (song.provider == "import" ? "Pendiente de encontrar" : song.genre);
                var label = AddLabel(row, line, 15, TextAnchor.MiddleLeft, MusicInk, false, 62);
                var sizing = label.GetComponent<LayoutElement>();
                sizing.flexibleWidth = 1;
                label.horizontalOverflow = HorizontalWrapMode.Wrap;
                if (queueMode)
                {
                    MusicButton(row, "▶", 36, () => musicHub.PlayIndex(at));
                    MusicButton(row, "×", 34, () => musicHub.RemoveFromQueue(at), MusicSecondary);
                }
                else if (playlistMode)
                {
                    if (song.provider == "import")
                        MusicButton(row, "Buscar", 66, () =>
                        { musicSearchText = song.title; musicPage = MusicPage.Buscar; musicHub.SearchOnline(musicSearchText); }, MusicSecondary);
                    else MusicButton(row, "+", 36, () => musicHub.AddToQueue(song));
                    MusicButton(row, "×", 34, () => musicHub.RemoveFromSelectedPlaylist(at), MusicSecondary);
                }
                else
                {
                    MusicButton(row, "▶", 34, () => musicHub.PlayNow(song));
                    MusicButton(row, "+", 34, () => musicHub.AddToQueue(song), MusicSecondary);
                    MusicButton(row, "♡", 34, () => musicHub.AddToSelectedPlaylist(song), MusicAccent);
                    if (song.provider == "audius")
                        MusicButton(row, "ⓘ", 34, () => OpenMusicCredits(song.creditUrl), MusicSecondary);
                }
            }
        }

        private static void OpenMusicCredits(string url)
        {
            if (string.IsNullOrEmpty(url)) return;
            // No abrir URLs externas arbitrarias recibidas en JSON.
            Uri uri;
            if (Uri.TryCreate(url, UriKind.Absolute, out uri) &&
                uri.Scheme == Uri.UriSchemeHttps &&
                (uri.Host == "audius.co" || uri.Host.EndsWith(".audius.co", StringComparison.OrdinalIgnoreCase)))
                Application.OpenURL(url);
        }

        private void MusicRowText(Transform parent, string caption)
        {
            var row = MusicRow(parent, "EmptyListMessage", 48);
            var label = AddLabel(row, caption, 15, TextAnchor.MiddleCenter, MutedText, false, 48);
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
        }
    }
}
