# FIX_AUDIO.md — Correcciones de audio L4_12 (F1, F2, F6, F7, F9, F10)

- **Fecha:** 22-12-2026
- **Base:** `Reports/L4_12/AGY/AUDIT_AUDIO.md` (leído). **No se ejecutó Unity.** Sin Git (commit/push/reset/checkout/clean/stash/add), sin borrar archivos, sin tocar escenas, arte, `QuestSO`, `SaveData`, paquetes ni fórmulas.
- **Archivos editados (solo permitidos):**
  - `Assets/_Projet/Scripts/Managers/AudioManager.cs`
  - `Assets/_Projet/Scripts/UI/PauseMenuUI.cs`
  - `Assets/_Projet/Scripts/Phone/CustomRadioManager.cs`
  - `Assets/_Projet/Scripts/Farming/CropPlot.cs`
- **No editado:** `Assets/_Projet/Scripts/Narrative/CustomRadioManager.cs` (clase homónima en namespace `VillaDelChef.Narrative`, no referenciada por `PauseMenuUI` que usa `Phone.CustomRadioManager`), `AudioManager.cs.radioelqui.bak` (backup, no compila), escenas, `CropSelectionUI.cs`, `SaveManager.cs`.

---

## Verificación previa de los hallazgos (todos confirmados en código)

| ID | Confirmado en | Nota |
|---|---|---|
| F1 | `AudioManager.cs` (sin `OnApplicationPause/Focus`), `CustomRadioManager.cs:179` `ignoreListenerPause = true` | Cierto. Además se verificó con grep que `ignoreListenerPause` solo aparece en `CustomRadioManager.cs` (única fuente inmune al listener), así que `AudioListener.pause` cubre todo el resto (SFX, puertas, `WorldObjectJuice`, ambientes). |
| F2 | `PauseMenuUI.Pause/ReleasePause` no tocaban `sfxSource`; `AudioManager.PlaySFX` usa `PlayOneShot` | Cierto. |
| F6 | `CropPlot.cs:235` (`playSound: true` → `touch_pop`) + `TriggerCropHarvested` → `AudioManager.cs:270,276-282` (`harvestSFX`) | Cierto. |
| F7 | `CropPlot.cs:194` (`playSound: true`) + `CropSelectionUI.cs:449-450` (`PlayHarvest()` inmediatamente tras `Plant`) | Cierto. |
| F9 | `PauseMenuUI.cs:675-680,693` manipulaban `musicPausedByMenu` directamente; `AudioManager.PauseMusic/ResumeMusic` sin llamadores en producción | Cierto. |
| F10 | `DisablePlayOnAwake...` no existía; los `AudioSource` de escena (`02_Restaurant.unity:7351-7353,7448-7450`) tienen `clip: {fileID: 0}` y `m_PlayOnAwake: 1` | Cierto y mitigado por código (la escena no se toca). |

**Uso de firmas en `Assets/_Projet/Scripts/Core/Editor/` (grep previo):**
- `PauseMusic`/`ResumeMusic`: solo `AudioSystemEditModeTests.cs:131-132` (test `T05`, únicamente `Assert.DoesNotThrow`). Se conservan las firmas y el test sigue siendo válido.
- `PauseMenuUI`: `CodexPlayModeUat.cs:458`, `OwnerDecisionsEditModeTests.cs:194,230`, `UiCocinaHudFixEditModeTests.cs:152-156`, `VillaChefAuditMcpBridge.cs:251` (`SendMessage("TogglePause")`). Ninguno referencia `musicPausedByMenu` ni `Pause()/ReleasePause()` directamente; se conservan nombres y firmas.
- `sfxSource` en tests: `AudioSystemEditModeTests.cs:93-95`, `AudioVolumePersistenceEditModeTests.cs:74-182`, `PhoneAppsV2EditModeTests.cs:201-220` (solo volumen). Sin impacto.
- `PlayOnAwake`/`AudioListener` en tests: sin aserciones sobre estos campos.

---

## Cambios aplicados (`archivo:línea` actual)

### F1 — Audio en segundo plano (Android) pausa todo, incluida la radio, y respeta la pausa del menú
- `AudioManager.cs:139-151` — bloque F1: `backgroundSuspended` (static) y `public static bool MenuPaused { get; set; }` (lo activa/desactiva `PauseMenuUI`).
- `AudioManager.cs:153-157` — `OnApplicationPause(bool)`: suspende/reanuda.
- `AudioManager.cs:159-166` — `OnApplicationFocus(bool)`: suspende/reanuda **solo en móvil** (`Application.isMobilePlatform`), para no silenciar el juego al hacer alt-tab en PC/Editor. Es idempotente junto con `OnApplicationPause` (ambos pueden llegar en cualquier orden).
- `AudioManager.cs:168-177` — `SuspendAudioForBackground()`: `AudioListener.pause = true` (cubre música, SFX, puertas, `WorldObjectJuice`, ambientes y cualquier `AudioSource` de escena), `musicSource.Pause()`, `sfxSource.Pause()` y `CustomRadioManager.Instance.SetAppSuspended(true)`.
- `AudioManager.cs:179-197` — `ResumeAudioFromBackground()`: `AudioListener.pause = false`, `radio.SetAppSuspended(false)`; si `MenuPaused` está activo re-pausa `musicSource`/`sfxSource` y retorna (la pausa del menú sigue mandando); si no, `ResumeMusic()` + `sfxSource.UnPause()`.
- `CustomRadioManager.cs:41-42` — nuevos flags `appSuspended` / `resumeTrackAfterSuspend` (independientes de `menuPaused`, para que la pausa del menú y el segundo plano coexistan sin pisarse).
- `CustomRadioManager.cs:219-238` — `SetAppSuspended(bool)`: al suspender guarda si la radio estaba sonando y hace `radioSource.Pause()`; al volver hace `UnPause()` solo si estaba sonando y el menú no está en pausa; si no había pista iniciada, restaura el BGM por la vía existente.
- `CustomRadioManager.cs:240-242` — `Update()`: `if (menuPaused || appSuspended) return;` (no cambia de pista en segundo plano).
- `CustomRadioManager.cs:569` — el coroutine de carga espera también mientras `appSuspended` (no arranca música con la app en segundo plano).
- `CustomRadioManager.cs:628` — `TogglePlayPause()` bloqueado también con `appSuspended`.
- `CustomRadioManager.cs:213` y `CustomRadioManager.cs:732` — `SetMenuPaused(false)` y `ResumeGameBGM()` no reanudan radio/BGM si `appSuspended` (p. ej. si el menú se cierra o se destruye mientras la app está en background).
- **Decisión de diseño:** `radioSource.ignoreListenerPause = true` (`CustomRadioManager.cs:179` original) se **mantiene**; la radio se pausa explícitamente con `SetAppSuspended`. Así la radio conserva su control de pausa propio (`isPaused`, `menuPaused`) y no depende de la ambigüedad de `AudioListener.pause` al reanudar.

### F2 — La pausa del menú también pausa los SFX
- `AudioManager.cs:319-323` — `PauseSFX()` (`sfxSource.Pause()`).
- `AudioManager.cs:325-331` — `ResumeSFX()` (no reanuda si `backgroundSuspended`).
- `PauseMenuUI.cs:680-681` — `Pause()`: `audio.PauseMusic(); audio.PauseSFX();`.
- `PauseMenuUI.cs:701-702` — `ReleasePause()`: `audio.ResumeMusic(); audio.ResumeSFX();`.

### F9 — La pausa usa `PauseMusic()/ResumeMusic()` con su guarda de radio
- `PauseMenuUI.cs:53-54` — eliminado el campo `musicPausedByMenu` (ya no se manipula el `AudioSource` directamente).
- `PauseMenuUI.cs:674-682` — `Pause()`: `Managers.AudioManager.MenuPaused = true;` y `audio.PauseMusic()`.
- `PauseMenuUI.cs:695-703` — `ReleasePause()`: `Managers.AudioManager.MenuPaused = false;` y `audio.ResumeMusic()` (que conserva la guarda `IsPlaying || IsLoading` de la radio en `AudioManager.cs:307-309`).
- `AudioManager.cs:303-317` — `ResumeMusic()`: añadida guarda `if (backgroundSuspended) return;` (F1) y se sustituyó la condición `!musicSource.isPlaying` por `musicSource.clip != null`. Motivo: en Unity `AudioSource.isPlaying` puede seguir siendo `true` en una fuente pausada, por lo que la condición anterior habría impedido que la pausa del menú reanudara la música al usar `ResumeMusic()`. `UnPause()` sobre una fuente activa es inocuo.

### F6 — Doble SFX al cosechar (queda solo `harvestSFX`)
- `CropPlot.cs:237-239` — `Harvest()`: `PlayTouchFeedback(transform, playSound: false, punchAmount: 0.18f)` (se conserva el "punch" visual). El único sonido pasa a ser `harvestSFX` vía `GameEvents.TriggerCropHarvested` → `AudioManager.cs:270,276-282`.

### F7 — Doble SFX al sembrar (queda uno)
- `CropPlot.cs:194-196` — `Plant()`: `PlayTouchFeedback(transform, playSound: false, punchAmount: 0.12f)` (se conserva el "punch" visual). El sonido que queda es `crop_harvest` disparado por `CropSelectionUI.cs:450` mediante `AudioManager.PlayHarvest()`.
- **Motivo de elegir este lado:** `CropSelectionUI.cs` no está en la lista de archivos permitidos, así que el único punto editable para eliminar el doble disparo era `CropPlot.Plant`. `FarmingManager.HandleCropPlanted` no añade audio (verificado), y `AudioManager` no escucha `OnCropPlanted`.

### F10 — `AudioSource` sin clip con `PlayOnAwake`
- `AudioManager.cs:129-137` — `DisablePlayOnAwakeWithoutClip(AudioSource)`: si `source != null && source.clip == null` → `source.playOnAwake = false`.
- `AudioManager.cs:85-87` — se invoca en `Awake()` (rama singleton) sobre `musicSource` y `sfxSource`, tras `AutoResolveClips()`. No afecta a fuentes con clip asignado. No se tocó el YAML de `02_Restaurant.unity`; la escena sigue con `m_PlayOnAwake: 1` pero queda neutralizada en runtime. El duplicado de escena se sigue destruyendo en `Awake` (`AudioManager.cs:111-119`).

---

## Pendientes / limitaciones (documentadas, fuera de alcance)

1. **F7 semántico (pendiente, requiere otro agente):** `CropSelectionUI.cs:450` sigue llamando a `PlayHarvest()` al sembrar, por lo que el sonido restante al sembrar es `crop_harvest` (audit lo considera semánticamente incorrecto). Si se elimina esa línea en `CropSelectionUI.cs`, restaurar `playSound: true` en `CropPlot.cs:196` para que `Plant()` vuelva a sonar con `touch_pop`.
2. **Rama de respaldo de siembra sin sonido:** `CropPlot.cs:154-161` (`OnInteract`, solo si `CropSelectionUI.Instance == null` y se siembra vía `FarmingManager.GetSelectedOrAvailableCrop`) ahora llama a `Plant()` sin `touch_pop`. También `RestaurantBootstrap.cs:1954` (`plot.Plant(initialCrop)` al cargar partida) queda mudo, lo cual es deseable. Si se quiere recuperar sonido en esa rama de respaldo, debe hacerse en `CropPlot.OnInteract` o resolviendo el punto 1.
3. **F1 — caso borde:** si la app se suspende mientras la radio está cargando una pista y el BGM estaba sonando, y esa carga falla al volver, el BGM queda pausado hasta el siguiente `EnsureMusicPlaying()` (p. ej. cambio de escena). No se forzó `UnPause` del BGM durante `IsLoading` porque pisaría el ducking BGM/radio existente (`PauseGameBGM`).
4. **F1 — `OnApplicationFocus` solo en móvil:** en PC/Editor el audio no se silencia al perder foco (alt-tab). Si se desea silenciar también en escritorio, quitar la guarda `Application.isMobilePlatform` en `AudioManager.cs:163`.
5. **Hallazgos de auditoría NO corregidos por no estar en la tarea / archivos permitidos:** F3 (volumen radio fijo/sin persistencia), F4 (suelo 0.05), F5 (`DoorController.cs` SFX fuera de `AudioManager`), F8 (6 clips ambientales nulos), F11 (`03_Prologue` sin BGM), F12 (`SaveManager.StartNewGame` sin resetear volúmenes).
6. **Observación:** existe `Assets/_Projet/Scripts/Managers/AudioManager.cs.radioelqui.bak` dentro de `Scripts/`. No termina en `.cs` (no compila) y no se tocó; conviene retirarlo en otra tarea autorizada.

## Validación estática realizada
- Revisión manual de las secciones editadas (lectura de los archivos tras cada edición).
- Grep de `musicPausedByMenu`: 0 coincidencias restantes.
- Grep de `SetMenuPaused`, `SetAppSuspended`, `PauseSFX`, `ResumeSFX`, `SuspendAudioForBackground`, `ResumeAudioFromBackground`: todos los llamadores resuelven a miembros existentes y públicos/internos del mismo ensamblado (`Assets/_Projet/Scripts` no tiene `.asmdef`, todo va a `Assembly-CSharp`, por lo que `internal` es accesible).
- `PauseMenuUI.cs` conserva `Managers.AudioManager` (resuelve a `VillaDelChef.Managers.AudioManager`, ya usado antes en el mismo archivo).
- **No compilado ni ejecutado** (según instrucción).
