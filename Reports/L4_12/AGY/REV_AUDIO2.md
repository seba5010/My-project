# REV_AUDIO2.md — Revisión de fixes de audio (post FIX_AUDIO5)

- **Fecha:** 2026-12-22
- **Modo:** solo lectura (sin Unity, sin Git, sin borrar archivos). No se editó código.
- **Base revisada:** `Reports/L4_12/AGY/REV_AUDIO.md`, `Reports/L4_12/AGY/FIX_AUDIO5.md` y código actual de:
  - `Assets/_Projet/Scripts/Managers/AudioManager.cs`
  - `Assets/_Projet/Scripts/UI/PauseMenuUI.cs`
  - `Assets/_Projet/Scripts/Phone/CustomRadioManager.cs`
  - `Assets/_Projet/Scripts/Farming/CropPlot.cs`
  - `Assets/_Projet/Scripts/UI/CropSelectionUI.cs`
  - `Assets/_Projet/Scripts/Restaurant/DoorController.cs`
  - (contexto) `Assets/_Projet/Scripts/Utilities/WorldObjectJuice.cs`, `Assets/_Projet/Scripts/Narrative/CustomRadioManager.cs`

## Resultado

Los 5 hallazgos de `REV_AUDIO.md` quedan cubiertos en el código revisado. No encontré un bug real nuevo en las categorías pedidas (retorno de audio tras pausa/segundo plano, radio reanudándose con pausa abierta, fuentes auxiliares fuera de volumen/mute, `AudioListener.pause` pegado, doble/ausente al sembrar/cosechar, ni fuga de estado estático). Dejo 1 observación menor de consistencia (no reproducible por la API normal).

## Comprobaciones por hallazgo previo

1. **BGM sobre radio al cerrar pausa (antes ALTO): corregido.** `PauseMenuUI.ReleasePause()` limpia `MenuPaused`, llama `radio.SetMenuPaused(false)` y solo después `audio.ResumeMusic()/ResumeSFX()` (`PauseMenuUI.cs:689-705`). Además `AudioManager.ResumeMusic()/EnsureMusicPlaying()/PlayMusic()` quedan bloqueados por `MusicBlocked`, y `BlocksGameMusic` considera carga/pausa/propiedad de la radio (`AudioManager.cs:315-360`, `CustomRadioManager.cs:55-59`). El caso de carga pendiente también queda cubierto porque `LoadAndPlayRoutine` espera mientras `menuPaused || appSuspended` antes de reproducir (`CustomRadioManager.cs:577-600`).

2. **`pitchedSfxSource` no seguía volumen/mute de Efectos (antes MEDIO): corregido por la vía normal.** `SetSFXVolume()` sincroniza la fuente auxiliar (`AudioManager.cs:549-563`), `PlaySFX(clip,volume,pitch)` sincroniza antes de sonar (`AudioManager.cs:448-452`) y `LateUpdate()` espeja `mute` (`AudioManager.cs:461-466`).

3. **SFX pitcheado podía reanudarse al volver de segundo plano con menú abierto (antes MEDIO): corregido.** `PauseSFX()/ResumeSFX()` actúan sobre `sfxSource` y `pitchedSfxSource` (`AudioManager.cs:362-375`); al volver de background con menú abierto se repausan ambas y se mantiene el listener en pausa (`AudioManager.cs:200-218`); `PlaybackPaused` mantiene `AudioListener.pause` coherente (`AudioManager.cs:160-173`).

4. **Estado estático/global arrastrado entre escenas/pruebas (antes MEDIO): corregido.** `OnDestroy()` solo limpia si es la instancia dueña y resetea `backgroundSuspended`, `MenuPaused` (setter que recalcula `AudioListener.pause`) y los flags externos de la radio (`AudioManager.cs:123-137`). El duplicado de `AudioManager` se destruye sin tocar estáticos (`AudioManager.cs:89-121`).

5. **Pop de siembra mutaba pitch del `sfxSource` principal (antes BAJO/MEDIO): corregido.** `WorldObjectJuice.PlayPopSound()` delega en `AudioManager.Instance.PlayTouchPop(pitch: Random.Range(0.94f, 1.08f))` (`WorldObjectJuice.cs:143-146`), que usa la sobrecarga con pitch/`pitchedSfxSource` (`AudioManager.cs:430-452,527-529`).

## Comprobaciones específicas pedidas

- **Pausa/segundo plano Android:** `OnApplicationPause` suspende/reanuda siempre; `OnApplicationFocus` solo actúa en móvil (`AudioManager.cs:174-187`). La suspensión es idempotente, pausa listener+BGM+SFX y suspende radio; la reanudación restaura listener según `PlaybackPaused`, des-suspende radio antes de música y, si el menú sigue abierto, mantiene música/SFX/radio pausadas (`AudioManager.cs:189-218`, `CustomRadioManager.cs:209-247`).
- **Radio no se reanuda sola con menú abierto:** `SetAppSuspended(false)` no reanuda si `menuPaused` es true; `SetMenuPaused(false)` no reanuda si `appSuspended` es true; la intención de reanudar se conserva/consume con `resumeTrackAfterPause` (`CustomRadioManager.cs:209-247`).
- **Sembrar/cosechar:** siembra reproduce un único pop desde `CropPlot.Plant()` vía `WorldObjectJuice.PlayTouchFeedback(playSound:true)` (`CropPlot.cs:186-200`); `CropSelectionUI` ya no reproduce cosecha al sembrar (`CropSelectionUI.cs:448-455`). Cosecha no reproduce pop (`CropPlot.cs:236-240`) y el SFX de cosecha sale una vez por el evento `OnCropHarvested` (`AudioManager.cs:382-410`).
- **Puertas:** `DoorController` no crea `AudioSource` propio; usa `AudioManager.ExistingInstance?.PlayDoorOpen/Close(pitch...)` (`DoorController.cs:41-45,267-288`), por lo que pasa por volumen/mute/pausa del canal de SFX.

## Observación menor (no bloqueante)

### 1) [BAJO] Volumen de `pitchedSfxSource` solo se re-sincroniza por API, mute sí por frame
- **Archivo/línea:** `Assets/_Projet/Scripts/Managers/AudioManager.cs:461-466` y `549-563`.
- **Escenario:** `SetSFXVolume()` y `PlaySFX(..., pitch)` sí copian volumen a `pitchedSfxSource`, pero `LateUpdate()` solo corrige `mute`. Si algún código externo modifica `sfxSource.volume` directamente (campo público) mientras hay un one-shot pitcheado en curso, ese one-shot conservaría el volumen anterior hasta el próximo `SetSFXVolume()` o la próxima reproducción pitcheada. La API normal del proyecto no hace esto.
- **Arreglo (2 líneas):**
  1. En `LateUpdate()`, espejar también `pitchedSfxSource.volume = sfxSource.volume;` cuando difiera.
  2. Opcionalmente encapsular `sfxSource` para forzar cambios por `SetSFXVolume()`.

## Limitaciones

- No se compiló ni se ejecutó Unity; revisión estática.
- No se validó en dispositivo Android el comportamiento real de foco/pausa, ni la mezcla audible de radio+BGM en hardware.
- Confirmé que existe otro `CustomRadioManager` en `Assets/_Projet/Scripts/Narrative/CustomRadioManager.cs` (namespace distinto); no es el usado por `PauseMenuUI`/`AudioManager` y no fue parte de estos fixes.
