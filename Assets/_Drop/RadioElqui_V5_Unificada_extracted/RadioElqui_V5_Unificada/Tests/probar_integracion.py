#!/usr/bin/env python3
"""Pruebas en fixture: NO son pruebas Unity ni consultas HTTP reales."""
import sys, tempfile, pathlib, zipfile, subprocess
ROOT=pathlib.Path(__file__).resolve().parents[1]
sys.path.insert(0,str(ROOT/'Tools'))
import aplicar_radio_elqui_v5 as mod

V2ZIP=pathlib.Path('/mnt/data/Radio_Elqui_Playlists_v2_Unity.zip')

def make_fixture(tmp):
    project=tmp/'My project';(project/'ProjectSettings').mkdir(parents=True)
    (project/'Assets').mkdir()
    with zipfile.ZipFile(V2ZIP) as z:
        pre='Radio_Elqui_Playlists_v2/Assets/_Projet/Scripts/'
        for path in ('Phone/UnifiedMusicHub.cs','UI/PhoneUIController.MusicUnified.cs'):
            target=project/'Assets/_Projet/Scripts'/path;target.parent.mkdir(parents=True,exist_ok=True)
            target.write_bytes(z.read(pre+path))
    target=project/mod.RADIO;target.parent.mkdir(parents=True,exist_ok=True)
    target.write_text('''using System;
namespace VillaDelChef.Phone {
public sealed class CustomRadioManager {
    private sealed class LocalTrack {
            public string audiusId;
            public string filePath;
            public UnityEngine.AudioType audioType;
    }
    private object radioSource; private object loadedClip;
    private string radioVolume;private int currentTrackIndex;
    public void PlayUnifiedTrack(VillaMusicTrack music)
    {
            if (music.provider == "audius")
            {
                if (string.IsNullOrEmpty(music.id)) return;
                type = AudioType.MPEG;
                audiusId = music.id;
            }
            else if (music.provider == "local" && !string.IsNullOrEmpty(path))
            {
            }
            if (type == AudioType.UNKNOWN) return;
            StartLoad(new LocalTrack { title = music.title, filePath = path, audiusId = audiusId, audioType = type });
    }
    private void LoadAndPlayRoutine(LocalTrack track)
    {
            if (!string.IsNullOrEmpty(track.audiusId))
                url = "https://api.audius.co/v1/tracks/" + track.audiusId + "/stream";
            else if (!string.IsNullOrEmpty(track.filePath) && File.Exists(track.filePath))
                url = track.filePath;
    }
}
}''',encoding='utf-8')
    (project/'AGENTS.md').write_text('la API pública de Audius y a los archivos locales personales del jugador',encoding='utf-8')
    return project

def run():
    assert V2ZIP.exists(),'Fixture V2 original unavailable'
    with tempfile.TemporaryDirectory(prefix='radioelqui_v5_') as d:
        project=make_fixture(pathlib.Path(d)); script=ROOT/'Tools/aplicar_radio_elqui_v5.py'
        cmd=[sys.executable,str(script),str(project)]
        first=subprocess.run(cmd+['--dry-run'],capture_output=True,text=True)
        assert first.returncode==0,first.stdout+first.stderr
        assert not (project/mod.TRACK).exists(), 'dry-run no puede escribir'
        applied=subprocess.run(cmd,capture_output=True,text=True)
        assert applied.returncode==0, applied.stdout+applied.stderr
        assert (project/mod.TRACK).exists()
        assert 'RadioElquiFederatedProviders.Search' in (project/mod.HUB).read_text()
        assert 'sourceUrl = ' in (project/mod.RADIO).read_text()
        assert 'RadioElquiV5IsVisible' in (project/mod.UI).read_text()
        assert 'Openverse' in (project/'AGENTS.md').read_text()
        assert len(list((project/'RadioElqui_Backups').rglob('*.cs')))>=3
        again=subprocess.run(cmd,capture_output=True,text=True)
        assert again.returncode!=0,'doble instalación debe negarse'
        print('PASS: dry-run no escribe; instalación; backup; modificaciones; doble instalación bloqueada')
    # Verificar estructura de vistas y filtros con expresiones clave.
    source=(ROOT/mod.TRACK).read_text()
    for expected in ('ParseAudius','ParseCcMixter','ParseOpenverse','HasValidStream',
                     'HideFailedApi','HideFailedTrack','VisibleCached','MaxResults = 55',
                     'license=cc0,by','lic=by','https://','EditorMergeForTests'):
        assert expected in source,expected
    print('PASS: 12 validaciones estructurales del proveedor combinado')

if __name__=='__main__': run()
