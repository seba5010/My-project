#!/usr/bin/env python3
"""Parchea Radio Elqui V5 sobre la versión actual V2/V4; dry-run por defecto.
Uso: py aplicar_radio_elqui_v5.py "D:\\escritorio\\My project" --dry-run
     py aplicar_radio_elqui_v5.py "D:\\escritorio\\My project"
"""
from __future__ import annotations
import argparse
import datetime
import re
import shutil
import sys
from pathlib import Path

BASE = Path(__file__).resolve().parents[1]
TRACK = 'Assets/_Projet/Scripts/Phone/RadioElquiFederatedProviders.cs'
EDITOR_TEST = 'Assets/_Projet/Scripts/Core/Editor/RadioElquiFederatedTests.cs'
HUB = 'Assets/_Projet/Scripts/Phone/UnifiedMusicHub.cs'
RADIO = 'Assets/_Projet/Scripts/Phone/CustomRadioManager.cs'
UI = 'Assets/_Projet/Scripts/UI/PhoneUIController.MusicUnified.cs'
AGENTS = 'AGENTS.md'


def once(data, old, new, label):
    n = data.count(old)
    if n != 1:
        raise ValueError(f'{label}: marcador esperado una vez, encontrado {n}')
    return data.replace(old, new, 1)


def add_after(data, needle, extra, label):
    return once(data, needle, needle + extra, label)


def replace_method(content, signature, new_method):
    pos = content.find(signature)
    if pos < 0 or content.count(signature) != 1:
        raise ValueError('No se encontro firma de método única: '+signature)
    opening = content.find('{', pos)
    depth = 0
    # delimitador robusto para los métodos actuales: ignora llaves dentro de strings y comentarios de línea
    state='code'
    i=opening
    while i < len(content):
        c=content[i]; nxt=content[i+1] if i+1 < len(content) else ''
        if state=='code':
            if c=='"': state='string'
            elif c=="'": state='char'
            elif c=='/' and nxt=='/': state='line'; i+=1
            elif c=='/' and nxt=='*': state='block'; i+=1
            elif c=='{': depth+=1
            elif c=='}':
                depth-=1
                if depth==0: return content[:pos]+new_method+content[i+1:]
        elif state=='string':
            if c=='\\': i+=1
            elif c=='"': state='code'
        elif state=='char':
            if c=='\\': i+=1
            elif c=="'": state='code'
        elif state=='line':
            if c=='\n': state='code'
        elif state=='block':
            if c=='*' and nxt=='/': state='code'; i+=1
        i+=1
    raise ValueError('Llaves sin cerrar para '+signature)


def change_hub(text):
    if 'RadioElquiFederatedProviders' in text:
        raise ValueError('Radio Elqui V5 ya fue integrado, no repetir')
    text = add_after(text,'        public string creditUrl;', '''
        public string streamUrl; // URL autorizada, HTTPS y validada, nunca usar en canciones importadas
        public string mediaType; // audio/mpeg, audio/ogg o audio/wav
        public string licenseUrl;
        public string licenseCode;
        public string attribution;''','campos proveedor')
    text = add_after(text, '        private Coroutine searchRoutine;', '''
        private readonly List<Coroutine> providerRoutines = new List<Coroutine>();
        private float nextRadioElquiV5Check;''','campos federados')
    text = once(text, '''            query = (text ?? "").Trim();
            if (searchRoutine != null) StopCoroutine(searchRoutine);''', '''            query = (text ?? "").Trim();
            if (searchRoutine != null) StopCoroutine(searchRoutine);
            RadioElquiFederatedProviders.CancelRunning(this, providerRoutines);''', 'cancelación búsquedas')
    # La sustitución anterior solo cambia la primera ocurrencia (en SearchOnline).
    text = once(text, '            if (importMatchRoutine != null) StopCoroutine(importMatchRoutine);', '''            if (importMatchRoutine != null) StopCoroutine(importMatchRoutine);
            if (searchRoutine != null) StopCoroutine(searchRoutine);
            RadioElquiFederatedProviders.CancelRunning(this, providerRoutines);''', 'cancelar OnDisable')
    text = once(text, '''        public void ShowLocalLibrary()
        {''', '''        public void ShowLocalLibrary()
        {
            RadioElquiFederatedProviders.CancelRunning(this, providerRoutines);''', 'cancelar proveedor al pasar a biblioteca local')
    text = replace_method(text, 'private IEnumerator SearchAudius(string term, int token)', '''private IEnumerator SearchAudius(string term, int token)
        {
            searching = true;
            info = "Buscando en Audius, ccMixter y Openverse...";
            Notify();
            yield return RadioElquiFederatedProviders.Search(this, providerRoutines, term, audiusApiKey,
                (songs, status) =>
                {
                    if (token != searchToken) return;
                    results.Clear();
                    results.AddRange(songs);
                    info = status + " | " + results.Count + " canciones únicas.";
                    Notify();
                });
            if (token == searchToken)
            {
                searching = false;
                searchRoutine = null;
                Notify();
            }
        }
''')
    # Saltar canciones temporalmente no disponibles y no atascar la cola al final.
    text = replace_method(text, 'private void OnTrackEnded()', '''private void OnTrackEnded()
        {
            int next = -1;
            if (library.repeatMode == 2 && Current != null && RadioElquiFederatedProviders.Visible(Current))
                next = library.currentIndex;
            else next = NextAvailable(library.currentIndex, 1, library.repeatMode == 1);
            if (next >= 0) PlayIndex(next);
            else
            {
                started = false;
                radio?.StopRadio();
                OnGenreChanged?.Invoke(null);
                info = "Cola finalizada o sin canciones disponibles";
                Persist(); Notify();
            }
        }

        private int NextAvailable(int origin, int direction, bool wrap)
        {
            int n = library.queue.Count;
            if (n == 0) return -1;
            for (int step = 1; step <= n; step++)
            {
                int index = origin + step * direction;
                if (wrap) index = ((index % n) + n) % n;
                else if (index < 0 || index >= n) return -1;
                var song = library.queue[index];
                if (song != null && song.provider != "import" &&
                    (song.provider == "local" || RadioElquiFederatedProviders.Visible(song))) return index;
            }
            return -1;
        }
''')
    text = replace_method(text, 'public void Next()', '''public void Next()
        {
            int index = NextAvailable(library.currentIndex, 1, true);
            if (index >= 0) PlayIndex(index);
            else { info = "La cola no tiene canciones disponibles"; Notify(); }
        }
''')
    text = replace_method(text, 'public void Previous()', '''public void Previous()
        {
            int index = NextAvailable(library.currentIndex, -1, true);
            if (index >= 0) PlayIndex(index);
            else { info = "La cola no tiene canciones disponibles"; Notify(); }
        }
''')
    # En fail callback, ocultar solo en resultados, conservar persistencia en queue/playlists.
    text = once(text, '''            started = false;
            OnGenreChanged?.Invoke(null);
            info = message;
            Notify();''', '''            started = false;
            VillaMusicTrack bad = Current;
            if (bad != null && bad.provider != "local")
            {
                RadioElquiFederatedProviders.HideFailedTrack(bad);
                results.Clear();
                results.AddRange(RadioElquiFederatedProviders.VisibleCached(query));
                if (bad.provider == "ccmixter" || bad.provider == "openverse")
                    info = "Pista temporalmente oculta (reintento en 5 min): " + message;
                else info = message;
            }
            else info = message;
            OnGenreChanged?.Invoke(null);
            Notify();
            if (bad != null && bad.provider != "local")
                StartCoroutine(RadioElquiAdvanceAfterFailure(library.currentIndex, bad.id));''', 'ocultar canción fallida')
    text = once(text, '        private void Notify() { OnUpdated?.Invoke(); }', '''        private IEnumerator RadioElquiAdvanceAfterFailure(int failedIndex, string id)
        {
            yield return null; // evita parar la corutina que está notificando el fallo
            if (failedIndex != library.currentIndex || Current == null || Current.id != id || started) yield break;
            int next = NextAvailable(failedIndex, 1, library.repeatMode != 0);
            if (next >= 0 && next != failedIndex) PlayIndex(next);
        }

        private void Notify() { OnUpdated?.Invoke(); }''', 'avance después de fallo')
    text = once(text, '            if (track == null || track.provider == "import" || library.queue.Count >= 200)', '''            if (track == null || track.provider == "import" ||
                (track.provider != "local" && !RadioElquiFederatedProviders.Visible(track)) || library.queue.Count >= 200)''', 'validar cola')
    text = once(text, '''        public void PlayNow(VillaMusicTrack track)
        {
            if (track == null || track.provider == "import")''', '''        public void PlayNow(VillaMusicTrack track)
        {
            if (track == null || track.provider == "import" ||
                (track.provider != "local" && !RadioElquiFederatedProviders.Visible(track)))''', 'validar reproducir')
    # No permitir reproducción de resultados previamente desactivados.
    text = once(text, '''            var track = library.queue[index];
            started = true;''', '''            var track = library.queue[index];
            if (track != null && track.provider != "local" && !RadioElquiFederatedProviders.Visible(track))
            {
                info = "Esta canción no está disponible. Prueba otra pista o espera el reintento.";
                Notify();
                return;
            }
            started = true;''', 'playindex')
    text = once(text, '''                if (track == null || track.provider == "import") { pending++; continue; }''', '''                if (track == null || track.provider == "import" ||
                    (track.provider != "local" && !RadioElquiFederatedProviders.Visible(track)))
                { pending++; continue; }''', 'listas preservadas')
    text = add_after(text, '''                creditUrl = src.creditUrl''', ''',
                streamUrl = src.streamUrl,
                mediaType = src.mediaType,
                licenseUrl = src.licenseUrl,
                licenseCode = src.licenseCode,
                attribution = src.attribution''', 'clone metadatos')
    # recovery when one of API cool-downs expires, only while music phone is visible.
    insert = '''        private void Update()
        {
            if (Time.unscaledTime < nextRadioElquiV5Check) return;
            nextRadioElquiV5Check = Time.unscaledTime + 6f;
            if (searching || string.IsNullOrEmpty(query)) return;
            var phone = GetComponent<VillaDelChef.UI.PhoneUIController>();
            if (phone != null && phone.RadioElquiV5IsVisible && RadioElquiFederatedProviders.HasExpiredFailures())
                SearchOnline(query);
        }

'''
    text = once(text, '        private void Awake()', insert + '        private void Awake()', 'auto reintento')
    return text


def change_radio(text):
    if 'RadioElquiFederatedProviders' in text: raise ValueError('Radio Elqui V5 ya se instaló en la radio')
    text = add_after(text, '            public string audiusId;', '''
            public string sourceUrl;''', 'URL remota')
    # Asegurar que tipo sea determinado solo por MIME / URL autorizados.
    text = once(text, '''            else if (music.provider == "local" && !string.IsNullOrEmpty(path))''', '''            else if ((music.provider == "ccmixter" || music.provider == "openverse") &&
                     RadioElquiFederatedProviders.HasValidStream(music))
            {
                string mime = RadioElquiFederatedProviders.GetSupportedAudioType(music.mediaType, music.streamUrl);
                type = mime == "audio/mpeg" ? AudioType.MPEG :
                       mime == "audio/ogg" ? AudioType.OGGVORBIS :
                       mime == "audio/wav" ? AudioType.WAV : AudioType.UNKNOWN;
            }
            else if (music.provider == "local" && !string.IsNullOrEmpty(path))''', 'proveedores audio')
    text = once(text, '''            StartLoad(new LocalTrack { title = music.title, filePath = path, audiusId = audiusId, audioType = type });''', '''            StartLoad(new LocalTrack {
                title = music.title, filePath = path, audiusId = audiusId,
                sourceUrl = (music.provider == "ccmixter" || music.provider == "openverse") ? music.streamUrl : null,
                audioType = type
            });''', 'SourceUrl')
    text = once(text, '''            else if (!string.IsNullOrEmpty(track.filePath) && File.Exists(track.filePath))''', '''            else if (!string.IsNullOrEmpty(track.sourceUrl) &&
                     track.sourceUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                url = track.sourceUrl;
            else if (!string.IsNullOrEmpty(track.filePath) && File.Exists(track.filePath))''', 'reproducir URL')
    return text


def change_ui(text):
    if 'RadioElquiV5IsVisible' in text: raise ValueError('Radio Elqui V5 UI ya instalado')
    text = once(text, '        private enum MusicPage { Buscar, Cola, Listas, Historial }', '''        private enum MusicPage { Buscar, Cola, Listas, Historial }
        public bool RadioElquiV5IsVisible => opened && currentView == View.Musica && isActiveAndEnabled;''', 'visibilidad')
    text = text.replace('"BUSCAR EN AUDIUS"', '"BUSCAR EN 3 FUENTES"').replace('"Encontrar canciones disponibles (Audius)"', '"Buscar canciones disponibles (Audius)"')
    text = text.replace('"Catálogo Audius. No incluye necesariamente la música de Spotify o YouTube. " +\n                "Un resultado no garantiza que la pista pueda reproducirse."', '"Audius + ccMixter + Openverse. Resultados únicos. Las pistas caídas se ocultan temporalmente; " +\n                "se reintentan después. Respetar atribución y licencias individuales."')
    if '(song.provider == "import" ? "Sin audio disponible" : song.genre)' in text:
        old = '(song.provider == "import" ? "Sin audio disponible" : song.genre)'
    else:
        old = '(song.provider == "import" ? "Pendiente de encontrar" : song.genre)'
    text = once(text, old, '''(song.provider == "import" ? "Sin audio disponible" :
                    song.genre + " · " + song.provider +
                    (string.IsNullOrEmpty(song.licenseCode) ? "" : " · " + song.licenseCode))''', 'proveedor en filas')
    text = once(text, 'if (song.provider == "audius")', 'if (song.provider == "audius" || song.provider == "ccmixter" || song.provider == "openverse")', 'enlace créditos')
    # Dejar pasar exclusivamente URLs HTTPS; UI no ejecuta scripts ni reproduce enlaces externos arbitrarios.
    text = once(text, '''(uri.Host == "audius.co" || uri.Host.EndsWith(".audius.co", StringComparison.OrdinalIgnoreCase)))''', '''!uri.IsLoopback && uri.Host.Length > 3)''', 'créditos externos')
    return text


def change_agents(text):
    needle='la API pública de Audius y a los archivos locales personales del jugador'
    if needle not in text: return text # might be already updated; do not overwrite other rules
    return text.replace(needle, 'las APIs públicas autorizadas de Audius, ccMixter (solo CC BY) y Openverse (solo CC0/CC BY), y a los archivos locales personales del jugador',1)


def main():
    ap=argparse.ArgumentParser(description=__doc__)
    ap.add_argument('project',type=Path)
    ap.add_argument('--dry-run',action='store_true')
    args=ap.parse_args()
    project=args.project.expanduser().resolve()
    if not (project/'Assets').is_dir() or not (project/'ProjectSettings').is_dir():
        ap.error('La ruta no parece ser la raíz de un proyecto Unity (Assets/ y ProjectSettings/)')
    originals={}
    edited={}
    makers={HUB:change_hub,RADIO:change_radio,UI:change_ui,AGENTS:change_agents}
    try:
        for path,func in makers.items():
            file=project/path
            if not file.exists():
                if path==AGENTS: continue
                raise ValueError('Falta '+path)
            old=file.read_text(encoding='utf-8-sig')
            originals[path]=old
            edited[path]=func(old)
        for new_file in (TRACK, EDITOR_TEST):
            if (project/new_file).exists():
                raise ValueError('Existe '+new_file+'; abortar para no sobrescribir una integración')
    except Exception as ex:
        print('[ABORTADO]',ex,file=sys.stderr)
        return 2
    print('ARCHIVOS A MODIFICAR:')
    for k in edited:
        print(' -',k, '[cambia]' if originals[k]!=edited[k] else '[igual]')
    print('ARCHIVOS A AÑADIR:\n -',TRACK,'\n -',EDITOR_TEST)
    if args.dry_run:
        print('[OK] DRY-RUN: parches compatibles; no se modificó nada.')
        return 0
    backup=project/'RadioElqui_Backups'/('V5_'+datetime.datetime.now().strftime('%Y%m%d_%H%M%S'))
    for relative,original in originals.items():
        target=backup/relative
        target.parent.mkdir(parents=True,exist_ok=True)
        target.write_text(original,encoding='utf-8')
    try:
        for relative,updated in edited.items():
            if originals[relative] != updated:
                (project/relative).write_text(updated,encoding='utf-8')
        for new_file in (TRACK, EDITOR_TEST):
            destination=project/new_file
            destination.parent.mkdir(parents=True,exist_ok=True)
            shutil.copy2(BASE/new_file,destination)
    except Exception as ex:
        print('[ERROR] Restaurando backups por fallo:',ex,file=sys.stderr)
        for relative,original in originals.items():
            (project/relative).write_text(original,encoding='utf-8')
        for new_file in (TRACK, EDITOR_TEST):
            if (project/new_file).exists(): (project/new_file).unlink()
        return 3
    print('[OK] V5 integrado; respaldo:',backup)
    print('[PENDIENTE] Compilar Unity; ejecutar tests EditMode, PlayMode, Windows, APK Android, licencias y streaming.')
    return 0

if __name__=='__main__': sys.exit(main())
