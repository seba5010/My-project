#!/usr/bin/env python3
"""Parche de legibilidad y busqueda Radio Elqui, Unity. No escribe Git.
Reemplaza solo metodos definidos por delimitadores verificados.
"""
import argparse
from datetime import datetime
from pathlib import Path
import shutil
import sys

UI_PATH = Path('Assets/_Projet/Scripts/UI/PhoneUIController.MusicUnified.cs')
HUB_PATH = Path('Assets/_Projet/Scripts/Phone/UnifiedMusicHub.cs')
MARKER = 'RadioElquiMobilePatch_v1'


def replace_section(content: str, begin: str, end: str, replacement: str) -> str:
    if content.count(begin) != 1 or content.count(end) != 1:
        raise ValueError('El codigo difiere de la version revisada: ' + begin + ' / ' + end)
    start = content.index(begin)
    stop = content.index(end, start)
    return content[:start] + replacement.rstrip() + '\n\n        ' + content[stop:]


def patch_ui(content: str) -> str:
    if MARKER in content:
        raise ValueError('El parche movil ya esta instalado.')
    required = ['private enum MusicPage { Buscar, Cola, Listas, Historial }',
                'MusicButton(row, "Buscar", 76', 'private void MusicTrackList(']
    if any(s not in content for s in required):
        raise ValueError('La interfaz difiere de la version V2 examinada. No se modifico.')

    content = replace_section(content,
        'private void RenderUnifiedMusic()',
        'private static void MusicVertical(', '''private void RenderUnifiedMusic()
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
                    RenderMusicSearchResults();
                    RenderMusicPlayer();
                }
                else
                {
                    RenderMusicPlayer();
                    if (musicPage == MusicPage.Cola)
                        RenderMusicQueue();
                    else if (musicPage == MusicPage.Listas)
                        RenderMusicPlaylists();
                    else
                        RenderMusicHistory();
                }
            }
            finally { musicIsRendering = false; }
        }''')

    content = replace_section(content,
        'private void MusicButton(',
        'private void RenderMusicPlayer()', '''private void MusicButton(Transform parent, string title, float width, UnityAction action, Color? color = null)
        {
            var btn = NewUIObject("Music_" + title, parent).GetComponent<RectTransform>();
            var le = btn.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = width;
            le.minWidth = width;
            le.preferredHeight = 48f;
            le.minHeight = 48f;
            // Color plano deliberado: evita tintes claros de las pill sprites y texto invisible.
            var image = btn.gameObject.AddComponent<Image>();
            image.sprite = null;
            image.type = Image.Type.Simple;
            image.color = color ?? MusicAccent;
            var button = btn.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            ApplyButtonColors(button);
            button.onClick.AddListener(action);
            var label = AddFullText(btn, title, 20, TextAnchor.MiddleCenter, Color.white, true);
            label.resizeTextForBestFit = false;
            label.raycastTarget = false;
        }''')

    content = replace_section(content,
        'private void RenderMusicPlayer()',
        'private void RenderMusicNavigation()', '''private void RenderMusicPlayer()
        {
            RectTransform hero = AddCard("MusicPlayer", 295, MusicInk);
            MusicVertical(hero, 12, 6);
            AddLabel(hero, "REPRODUCTOR  ·  Radio Elqui", 21, TextAnchor.MiddleLeft,
                new Color(0.68f, 0.96f, 0.81f), true, 30);
            var current = musicHub.Current;
            AddLabel(hero, current != null ? current.title : "Sin canción", 25,
                TextAnchor.MiddleLeft, Color.white, true, 34);
            AddLabel(hero, current != null ? current.artist + " · " + current.genre : "Elige una pista para comenzar", 20,
                TextAnchor.MiddleLeft, new Color(0.86f, 0.93f, 0.94f), false, 28);
            var ctrl = MusicRow(hero, "PlayerControls", 50f);
            MusicHorizontal(ctrl, 0, 6);
            MusicButton(ctrl, "Anterior", 100, () => musicHub.Previous(), MusicSecondary);
            MusicButton(ctrl, musicHub.IsPlaying ? "Pausar" : (musicHub.IsLoading ? "Cargando" : "Play"),
                96, () => musicHub.TogglePlayback(), MusicAccent);
            MusicButton(ctrl, "Siguiente", 100, () => musicHub.Next(), MusicSecondary);
            var repeat = MusicRow(hero, "RepeatControls", 50f);
            MusicHorizontal(repeat, 0, 4);
            MusicButton(repeat, musicHub.RepeatMode == 0 ? "Bucle: apagado" :
                musicHub.RepeatMode == 1 ? "Bucle: toda la cola" : "Bucle: una pista",
                304, () => musicHub.CycleRepeat(), musicHub.RepeatMode == 0 ? MusicSecondary : MusicAccent);
            AddLabel(hero, musicHub.Info, 18, TextAnchor.MiddleLeft,
                new Color(0.82f, 0.98f, 0.90f), false, 31);
        }''')

    content = replace_section(content,
        'private void RenderMusicNavigation()',
        'private void MusicTabButton(', '''private void RenderMusicNavigation()
        {
            // Dos botones por linea en vez de comprimir cuatro etiquetas.
            RectTransform tabs = AddCard("RadioElquiNavigation", 136, MusicSoft);
            MusicVertical(tabs, 9, 4);
            RectTransform first = MusicRow(tabs, "MusicTabsTop", 53);
            MusicHorizontal(first, 1, 8);
            MusicTabButton(first, MusicPage.Buscar, "Buscar");
            MusicTabButton(first, MusicPage.Cola, "Cola");
            RectTransform second = MusicRow(tabs, "MusicTabsBottom", 53);
            MusicHorizontal(second, 1, 8);
            MusicTabButton(second, MusicPage.Listas, "Listas");
            MusicTabButton(second, MusicPage.Historial, "Historial");
        }''')

    content = replace_section(content,
        'private void MusicTabButton(',
        'private InputField MusicInput(', '''private void MusicTabButton(Transform parent, MusicPage page, string title)
        {
            MusicButton(parent, title, 158, () => { musicPage = page; ShowMusic(); },
                musicPage == page ? MusicAccent : MusicSecondary);
        }''')

    content = replace_section(content,
        'private InputField MusicInput(',
        'private void RenderMusicSearch()', '''private InputField MusicInput(Transform parent, string hint, string original, Action<string> onChanged)
        {
            RectTransform root = NewUIObject("MusicInput", parent).GetComponent<RectTransform>();
            var le = root.gameObject.AddComponent<LayoutElement>();
            le.minHeight = 55f;
            le.preferredHeight = 55f;
            le.flexibleWidth = 1f;
            var bg = root.gameObject.AddComponent<Image>();
            bg.sprite = null;
            bg.color = Color.white;
            var field = root.gameObject.AddComponent<InputField>();
            var entry = AddFullText(root, "", 23, TextAnchor.MiddleLeft, MusicInk);
            entry.rectTransform.offsetMin = new Vector2(14, 0);
            entry.rectTransform.offsetMax = new Vector2(-14, 0);
            var placeholder = AddFullText(root, hint, 20, TextAnchor.MiddleLeft, MutedText);
            placeholder.rectTransform.offsetMin = new Vector2(14, 0);
            placeholder.rectTransform.offsetMax = new Vector2(-14, 0);
            field.textComponent = entry;
            field.placeholder = placeholder;
            field.characterLimit = 100;
            field.text = original;
            field.onValueChanged.AddListener(value => onChanged(value));
            return field;
        }''')

    content = replace_section(content,
        'private void RenderMusicSearch()',
        'private void RenderMusicQueue()', '''private void RenderMusicSearch()
        {
            RectTransform card = AddCard("RadioElquiSearch", 193, MusicSoft);
            MusicVertical(card, 12, 8);
            AddLabel(card, "BUSCAR MÚSICA", 23, TextAnchor.MiddleLeft, MusicInk, true, 31);
            MusicInput(card, "Escribe canción o artista...", musicSearchText,
                text => musicSearchText = text);
            var searchRow = MusicRow(card, "MusicSearchAction", 53);
            MusicHorizontal(searchRow, 0, 4);
            MusicButton(searchRow, musicHub.IsSearching ? "Buscando..." : "BUSCAR EN AUDIUS", 300,
                () => musicHub.SearchOnline(musicSearchText), MusicAccent);

            RectTransform actions = AddCard("RadioElquiLocalAction", 70, MusicSoft);
            MusicHorizontal(actions, 9, 8);
            MusicButton(actions, "Archivos locales", 176,
                () => musicHub.ShowLocalLibrary(), MusicSecondary);
            MusicButton(actions, "Actualizar", 129,
                () => musicHub.SearchOnline(musicSearchText), MusicAccent);
        }

        private void RenderMusicSearchResults()
        {
            MusicTrackList("Resultados", musicHub.Results, false, false, false);
            AddInfoText("Catálogo Audius. No incluye necesariamente la música de Spotify o YouTube. " +
                "Un resultado no garantiza que la pista pueda reproducirse.", 110);
        }''')

    content = replace_section(content,
        'private void MusicTrackList(',
        'private static void OpenMusicCredits(', '''private void MusicTrackList(string title, IReadOnlyList<VillaMusicTrack> tracks,
            bool queueMode, bool playlistMode, bool historyMode)
        {
            float visible = Mathf.Min(4, Mathf.Max(1, tracks.Count));
            float panelHeight = 63f + visible * 151f;
            RectTransform card = AddCard("MusicList_" + title, panelHeight, CardBgLight);
            MusicVertical(card, 10, 6);
            AddLabel(card, title + " (" + tracks.Count + ")", 23,
                TextAnchor.MiddleLeft, MusicInk, true, 37);
            var viewport = MusicRow(card, "Viewport", visible * 146f);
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
                MusicRowText(content, "Todavía no hay canciones. Busca otra vez.");
                return;
            }
            for (int i = 0; i < tracks.Count; i++)
            {
                int at = historyMode ? tracks.Count - 1 - i : i;
                VillaMusicTrack song = tracks[at];
                if (song == null) continue;
                var row = MusicRow(content, "Pista_" + at, 139,
                    i % 2 == 0 ? MusicSoft : new Color(0.975f, 0.985f, 0.98f, 1f));
                MusicVertical(row, 7, 2);
                var titleText = AddLabel(row, song.title, 22, TextAnchor.MiddleLeft,
                    MusicInk, true, 37);
                titleText.horizontalOverflow = HorizontalWrapMode.Wrap;
                var subtitle = AddLabel(row, song.artist + " · " +
                    (song.provider == "import" ? "Sin audio disponible" : song.genre),
                    19, TextAnchor.MiddleLeft, MutedText, false, 28);
                subtitle.horizontalOverflow = HorizontalWrapMode.Wrap;
                var buttons = MusicRow(row, "PistaAcciones", 52);
                MusicHorizontal(buttons, 0, 5);
                if (queueMode)
                {
                    MusicButton(buttons, "Reproducir", 135, () => musicHub.PlayIndex(at));
                    MusicButton(buttons, "Quitar", 110, () => musicHub.RemoveFromQueue(at), MusicSecondary);
                }
                else if (playlistMode)
                {
                    if (song.provider == "import")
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
                    MusicButton(buttons, "Play", 62, () => musicHub.PlayNow(song));
                    MusicButton(buttons, "Cola", 65, () => musicHub.AddToQueue(song), MusicSecondary);
                    MusicButton(buttons, "Guardar", 99, () => musicHub.AddToSelectedPlaylist(song), MusicAccent);
                    if (song.provider == "audius")
                        MusicButton(buttons, "Info", 63, () => OpenMusicCredits(song.creditUrl), MusicSecondary);
                }
            }
        }''')

    return content


def patch_hub(content: str) -> str:
    if MARKER in content:
        raise ValueError('El parche movil ya esta instalado.')
    if 'private IEnumerator SearchAudius(string term, int token)' not in content:
        raise ValueError('No se encontro el buscador Audius original de Radio Elqui V2.')
    return replace_section(content, 'private IEnumerator SearchAudius(string term, int token)',
        'public void ShowLocalLibrary()', '''private IEnumerator SearchAudius(string term, int token)
        {
            searching = true;
            info = "Conectando con Audius...";
            Notify();
            string url = "https://api.audius.co/v1/tracks/search?query=" +
                UnityWebRequest.EscapeURL(term) + "&limit=35&sort_method=relevant";
            using (var request = UnityWebRequest.Get(url))
            {
                request.timeout = 15;
                if (!string.IsNullOrEmpty(audiusApiKey)) request.SetRequestHeader("x-api-key", audiusApiKey);
                yield return request.SendWebRequest();
                if (token != searchToken) yield break;
                results.Clear();
                if (request.result != UnityWebRequest.Result.Success)
                {
                    info = request.responseCode == 429 ? "Audius está limitando las consultas. Intenta más tarde." :
                        "No se pudo conectar con Audius (HTTP " + request.responseCode + ").";
                    Debug.LogWarning("[RadioElqui] Busqueda Audius: " + request.error + " HTTP " + request.responseCode);
                }
                else
                {
                    AudiusSearchResponse found = null;
                    try { found = JsonUtility.FromJson<AudiusSearchResponse>(request.downloadHandler.text); }
                    catch (Exception ex) { Debug.LogWarning("[RadioElqui] Respuesta inesperada de Audius: " + ex.Message); }
                    var ranked = new List<VillaMusicTrack>();
                    var scores = new List<int>();
                    int received = found != null && found.data != null ? found.data.Length : 0;
                    if (found != null && found.data != null)
                    {
                        foreach (var track in found.data)
                        {
                            if (track == null || string.IsNullOrEmpty(track.id) || !track.is_streamable) continue;
                            int score = MusicRelevance(term, track);
                            if (score <= 0) continue; // No mostrar canciones ajenas a la consulta.
                            string pageUrl = "https://audius.co";
                            if (!string.IsNullOrEmpty(track.permalink))
                            {
                                if (track.permalink.StartsWith("https://audius.co/", StringComparison.OrdinalIgnoreCase))
                                    pageUrl = track.permalink;
                                else if (track.permalink.StartsWith("/", StringComparison.Ordinal))
                                    pageUrl += track.permalink;
                            }
                            var song = new VillaMusicTrack
                            {
                                id = track.id,
                                title = string.IsNullOrEmpty(track.title) ? "Sin título" : track.title,
                                artist = track.user != null ? track.user.name : "Artista sin identificar",
                                genre = string.IsNullOrEmpty(track.genre) ? "Desconocido" : track.genre,
                                provider = "audius",
                                creditUrl = pageUrl
                            };
                            int pos = 0;
                            while (pos < scores.Count && scores[pos] >= score) pos++;
                            ranked.Insert(pos, song);
                            scores.Insert(pos, score);
                        }
                    }
                    results.AddRange(ranked);
                    if (found == null || found.data == null)
                        info = "Audius respondió, pero los datos no se pudieron interpretar.";
                    else if (results.Count > 0)
                        info = "Audius conectado: " + results.Count + " coincidencias para «" + term + "».";
                    else
                        info = "Audius conectado (" + received + " resultados), pero ninguno coincide " +
                            "claramente con «" + term + "». Revisa la escritura o prueba otro artista.";
                    Debug.Log("[RadioElqui] Consulta '" + term + "': HTTP " + request.responseCode +
                              ", recibidos=" + received + ", relevantes=" + results.Count);
                }
                searching = false;
                searchRoutine = null;
                Notify();
            }
        }

        // RadioElquiMobilePatch_v1: coincidencia por titulo/artista/genero, con tolerancia a errores leves.
        private static int MusicRelevance(string term, AudiusSearchTrack track)
        {
            string q = MusicNormalize(term);
            string title = MusicNormalize(track.title);
            string artist = MusicNormalize(track.user != null ? track.user.name : "");
            string genre = MusicNormalize(track.genre);
            if (string.IsNullOrEmpty(q)) return 0;
            if (artist == q || title == q) return 120;
            if (artist.StartsWith(q) || title.StartsWith(q)) return 100;
            if (artist.Contains(q) || title.Contains(q)) return 85;
            if (genre == q) return 65;
            var terms = term.Split(new[] { ' ', '-', ',' }, StringSplitOptions.RemoveEmptyEntries);
            if (terms.Length > 1)
            {
                string combined = title + artist;
                bool all = true;
                foreach (string raw in terms)
                    if (!combined.Contains(MusicNormalize(raw))) { all = false; break; }
                if (all) return 75;
            }
            if (q.Length >= 7 && artist.Length >= 7 && artist.Length <= 80 &&
                MusicEditDistance(q, artist) <= 2) return 60;
            return 0;
        }

        private static string MusicNormalize(string value)
        {
            if (string.IsNullOrEmpty(value)) return "";
            var text = value.Normalize(System.Text.NormalizationForm.FormD).ToLowerInvariant();
            var builder = new System.Text.StringBuilder(text.Length);
            foreach (char c in text)
            {
                if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) ==
                    System.Globalization.UnicodeCategory.NonSpacingMark) continue;
                if (char.IsLetterOrDigit(c)) builder.Append(c);
            }
            return builder.ToString();
        }

        private static int MusicEditDistance(string a, string b)
        {
            int[] previous = new int[b.Length + 1];
            int[] current = new int[b.Length + 1];
            for (int j = 0; j <= b.Length; j++) previous[j] = j;
            for (int i = 1; i <= a.Length; i++)
            {
                current[0] = i;
                for (int j = 1; j <= b.Length; j++)
                    current[j] = Math.Min(Math.Min(current[j - 1] + 1, previous[j] + 1),
                        previous[j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
                var temp = previous;
                previous = current;
                current = temp;
            }
            return previous[b.Length];
        }''')


def main() -> int:
    parser = argparse.ArgumentParser(description='Parche accesibilidad móvil y resultados Audius para Radio Elqui V2')
    parser.add_argument('project', help='Carpeta raíz de Unity con Assets y ProjectSettings')
    parser.add_argument('--dry-run', action='store_true', help='Validar compatibilidad sin modificar archivos')
    args = parser.parse_args()
    root = Path(args.project).expanduser().resolve()
    if not (root/'Assets').is_dir() or not (root/'ProjectSettings').is_dir():
        print('ERROR: la ruta no parece un proyecto Unity:', root, file=sys.stderr)
        return 2
    ui, hub = root/UI_PATH, root/HUB_PATH
    try:
        original = [ui.read_text(encoding='utf-8-sig'), hub.read_text(encoding='utf-8-sig')]
        changed = [patch_ui(original[0]), patch_hub(original[1])]
        assert changed[0] != original[0] and changed[1] != original[1]
    except (OSError, ValueError) as exc:
        print('ERROR: no se aplica ningún cambio:', exc, file=sys.stderr)
        return 3
    if args.dry_run:
        print('OK: ambas fuentes son compatibles. No se modificó nada.')
        return 0
    # Crear respaldos fuera de Assets para que Unity no los importe como recursos.
    stamp = datetime.now().strftime('%Y%m%d_%H%M%S')
    backup_dir = root / 'RadioElqui_Backups' / f'MobileUI_{stamp}'
    backup_dir.mkdir(parents=True, exist_ok=False)
    try:
        for path in (ui, hub):
            shutil.copy2(path, backup_dir / path.name)
        ui.write_text(changed[0], encoding='utf-8')
        hub.write_text(changed[1], encoding='utf-8')
    except Exception as exc:
        print('ERROR de escritura. Restaurando archivos:', exc, file=sys.stderr)
        for path in (ui, hub):
            source = backup_dir / path.name
            if source.exists():
                shutil.copy2(source, path)
        return 4
    print('Parche aplicado sobre 2 archivos:')
    print(' -', UI_PATH)
    print(' -', HUB_PATH)
    print('Respaldos:', backup_dir)
    print('IMPORTANTE: abrir Unity, compilar y validar interfaz en 320x640, 360x800, 1080x1920 y Android.')
    return 0


if __name__ == '__main__':
    raise SystemExit(main())
