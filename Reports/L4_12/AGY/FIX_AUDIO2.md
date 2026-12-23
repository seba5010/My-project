# FIX_AUDIO2.md — Cierre F7 + correcciones F3, F4, F5, F8, F11 y F12 (L4_12)

- **Fecha:** 22-12-2026
- **Base:** `Reports/L4_12/AGY/FIX_AUDIO.md` (sección de pendientes) y `Reports/L4_12/AGY/AUDIT_AUDIO.md` (leídos). **No se ejecutó Unity.** Sin Git (commit/push/reset/checkout/clean/stash/add), sin borrar archivos, sin instalar paquetes, sin tocar escenas, arte, `QuestSO`, `SaveData.cs`, paquetes ni fórmulas de precios/tiempos.
- **Archivos editados (solo permitidos, ninguno ocupado):**
  - `Assets/_Projet/Scripts/UI/CropSelectionUI.cs`
  - `Assets/_Projet/Scripts/Farming/CropPlot.cs`
  - `Assets/_Projet/Scripts/Phone/CustomRadioManager.cs`
  - `Assets/_Projet/Scripts/Restaurant/DoorController.cs`
  - `Assets/_Projet/Scripts/Managers/AudioManager.cs`
  - `Assets/_Projet/Scripts/Save/SaveManager.cs`
  - `Reports/L4_12/AGY/FIX_AUDIO2.md` (este informe)
- **No editados:** archivos ocupados por otros agentes (`PhoneUIController.Missions.cs`, `PhoneUIController.RecipeBook.cs`, `QuestManager.cs`, `PrologueController.cs`, `RecipeMasteryUI.cs`, `InventoryUI.cs`, `MarketUI.cs`, `BuildUI.cs`, `QuestUI.cs`, `CustomerController.cs`, `KitchenVisualOverlayAddon.cs`, `OrderBoardService.cs`, `DayNightVisualController.cs`, `PreservationManager.cs`, `FrenzyManager.cs`, `.asset` de `Resources/Quests`, `Resources/Recipes`, `Resources/Ingredients`), escenas (`02_Restaurant.unity`, `03_Prologue.unity`), `SaveData.cs`, `PhoneUIController.Apps.cs`, `RadioUI.cs`, `PauseMenuUI.cs`, `RestaurantBootstrap.cs`, tests de `Core/Editor`, arte y audio (`Assets/_Projet/Audio/**`, `Resources/SFX/**`).

---

## Verificación previa de los hallazgos (todos confirmados en código)

| ID | Confirmado en | Nota |
|---|---|---|
| F7 | `CropPlot.cs:194-196` (`playSound: false`) + `CropSelectionUI.cs:449-450` (`Plant` + `PlayHarvest`) | Cierto. `touch_pop.wav` existe en `Resources/SFX/touch_pop.wav` y `Audio/SFX/touch_pop.wav`; `WorldObjectJuice.PlayPopSound` lo resuelve por `Resources.Load("SFX/touch_pop")`. `GameEvents.OnCropPlanted` no reproduce audio (`FarmingManager.HandleCropPlanted` solo guarda; `AudioManager` no se suscribe). |
| F3 | `Phone/CustomRadioManager.cs:49-50` (`radioVolume = 0.85f`), `:183`, `:576`, `:682-686` (`SetVolume` sin persistencia; único llamador de producción: ninguno) | Cierto. `Volume` se aplica a `radioSource`; `SetVolume` solo cambia campo y fuente. |
| F4 | `Phone/CustomRadioManager.cs:576` (`Mathf.Max(0.05f, radioVolume)`) | Cierto. Suelo 0.05 al iniciar cada pista. |
| F5 | `DoorController.cs:28,42-49,273-277,293-297` (`AudioSource` propio a `0.85f`, `PlayOneShot` directo) vs `AudioManager.cs:435-436` (`PlayDoorOpen/PlayDoorClose` sin llamadores) | Cierto. |
| F8 | `AudioManager.cs:68-73,199-212` (6 campos ambientales sin resolver en `AutoResolveClips`), `PlayAmbientEvent` (`:472-509`) sale sin sonido si el clip es `null`; inventario de audio: no existen `.wav` ambientales | Cierto. Sigue sin haber archivos de audio ambientales en el proyecto. |
| F11 | `03_Prologue.unity` AudioManager con `backgroundMusic` nulo; `AutoResolveClips` no resuelve BGM; `EnsureMusicPlaying` exige `backgroundMusic != null` | Cierto. No se tocó la escena (prohibido); se añadió respaldo por código en `AutoResolveClips`. |
| F12 | `SaveManager.cs:1195-1216` (`StartNewGame` → `ResetSaveData`, sin tocar fuentes de audio); `SaveData.cs:395-396` (`musicVolume = 1f`, `sfxVolume = 1f`) | Cierto. |

**Uso de firmas/uso en `Assets/_Projet/Scripts/Core/Editor/` (grep previo; no se cambió ninguna firma):**
- `CropSelectionUI`: solo `RestaurantSceneSetupEditor.cs:1606` (`AddComponent<CropSelectionUI>()`). Sin referencias a campos/métodos eliminados.
- `.Plant(`: **0** usos en `Core/Editor`. En producción: `CropSelectionUI.cs:451`, `CropPlot.cs` (rama de respaldo `OnInteract`) y `RestaurantBootstrap.cs:1954`. La firma `bool Plant(CropSO crop)` no cambió.
- `PlayHarvest`: **0** referencias en `Core/Editor`. Se conserva la definición pública en `AudioManager.cs:423` (sin cambios de firma).
- `PlayTouchPop`: **0** referencias en `Core/Editor`; llamadores de producción (`PlantWateringFunction.cs:81`, `SpiceShelfFunction.cs:48`, `WasteBinFunction.cs:42`) intactos.
- `CustomRadioManager.SetVolume` / `.Volume`: solo `PhoneMusicTests.cs:89-91` (`Volume ≈ 0.85` tras invocar `Awake` por reflexión en EditMode y luego `SetVolume(0.5f)`). **Ver nota F3:** se protegió la persistencia con `Application.isPlaying` para que el test EditMode siga siendo determinista y no quede contaminado por `PlayerPrefs` de ejecuciones previas.
- `DoorController`: `RestaurantSceneSetupEditor.cs:587-592, 2161-2177, 2264-2268` asignan `sfxDoorOpen`/`sfxDoorClose` y añaden el componente (campos públicos conservados). Tests (`CharacterAndRestaurantVisualRegressionTests.cs:262`, `CodexPlayModeUat.cs:399`, `Protocol26Uat.cs:1297`, `VillaChefAuditMcpBridge.cs:722,1179`) solo usan el componente / `IsOpen`; `_audioSource` (privado) no se referencia en ningún lado.
- `AudioManager.AutoResolveClips`: `AudioSystemEditModeTests.cs:22,68-81` (solo afirma que los 11 SFX no son nulos). Sin impacto.
- `SetMusicVolume`/`SetSFXVolume`: `AudioSystemEditModeTests.cs:86,92`, `AudioVolumePersistenceEditModeTests.cs:152-165`, `PhoneAppsV2EditModeTests.cs:220`. Firmas sin cambios.
- `StartNewGame`: **0** usos en `Core/Editor` (`Protocol26Uat.cs:260` usa `ResetSaveData()`, no modificado). `AudioManager.ExistingInstance` ya existe (`AudioManager.cs:40-47`) y es usado por `PauseMenuUI` y `PhoneUIController.Apps`.

---

## Cambios aplicados (`archivo:línea` actual)

### F7 — Siembra con un solo sonido correcto (`touch_pop`, nunca `crop_harvest`)
- `CropSelectionUI.cs:448-452` — eliminada la línea `audioManagerRef.PlayHarvest();` tras `targetPlot.Plant(crop)`. Se conserva el texto flotante y el cierre del modal. La UI ya no dispara el jingle de cosecha al sembrar.
- `CropPlot.cs:194-196` — `Plant()` vuelve a llamar `WorldObjectJuice.PlayTouchFeedback(transform, playSound: true, punchAmount: 0.12f)`. Resultado:
  - Siembra desde el selector (`CropSelectionUI`): **un solo** `touch_pop` (vía `WorldObjectJuice.PlayPopSound` → `Resources.Load("SFX/touch_pop")` → `AudioManager.sfxSource.PlayOneShot(..., 0.45f)`).
  - Rama de respaldo `CropPlot.OnInteract` (`CropSelectionUI.Instance == null`): también suena **un solo** `touch_pop` (antes quedaba muda).
  - `CropPlot.Harvest` sigue sin `touch_pop` (F6 de `FIX_AUDIO.md` intacto: solo `harvestSFX`).

### F3 — Persistencia del volumen de Radio Elqui (sin tocar `SaveData`)
- `CustomRadioManager.cs:49` — nueva constante privada `RadioVolumePrefsKey = "VDC_RadioVolume"` (clave propia, distinta de las legacy `VDC_MusicVolume`/`VDC_SfxVolume` que `AudioManager` consume y borra).
- `CustomRadioManager.cs:184-188` — en `Awake()`, si `Application.isPlaying`, restaura `radioVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(RadioVolumePrefsKey, radioVolume))` antes de aplicarlo a `radioSource.volume`.
- `CustomRadioManager.cs:688-699` — `SetVolume()` guarda `PlayerPrefs.SetFloat("VDC_RadioVolume", radioVolume)` + `PlayerPrefs.Save()` solo si `Application.isPlaying`. En EditMode no escribe ni lee `PlayerPrefs`, preservando `PhoneMusicTests.cs:89-91` (valor por defecto `0.85`).
- R29 respetado: no se tocó `SaveData.cs` ni `RadioElqui/musica_usuario.json`.

### F4 — Eliminado el suelo artificial 0.05 de la radio
- `CustomRadioManager.cs:581-582` — `radioSource.volume = Mathf.Max(0.05f, radioVolume);` → `radioSource.volume = radioVolume;`. Con `radioVolume = 0` la pista siguiente entra en silencio real. `Awake` (`:188`) ya aplicaba `radioVolume` directo.

### F5 — SFX de puertas por la vía centralizada de `AudioManager`
- `DoorController.cs:27-28` — eliminado el campo privado `_audioSource`.
- `DoorController.cs:41-43` — eliminado el bloque de `Awake()` que hacía `GetComponent<AudioSource>()` / `AddComponent<AudioSource>()` con `volume = 0.85f`.
- `DoorController.cs:267-268` — `OpenDoor()`: `VillaDelChef.Managers.AudioManager.ExistingInstance?.PlayDoorOpen();`.
- `DoorController.cs:284-285` — `CloseDoor()`: `VillaDelChef.Managers.AudioManager.ExistingInstance?.PlayDoorClose();`.
- Se conservan los campos públicos serializados `sfxDoorOpen`/`sfxDoorClose` (`:20-21`) y su auto-resolución (`:76-96`) para compatibilidad con `RestaurantSceneSetupEditor` y escenas ya serializadas. Ahora las puertas usan `sfxSource` de `AudioManager`, por lo que respetan el volumen de Efectos y la pausa del menú (F2).

### F8 — Cableado de los 6 eventos ambientales (audio aún pendiente de asset)
- `AudioManager.cs:213-221` — `AutoResolveClips()` añade carga por `Resources` para:
  - `dawnChorusClip` ← `SFX/dawn_chorus`
  - `dayStartClip` ← `SFX/day_start`
  - `noonBellsClip` ← `SFX/noon_bells`
  - `sunsetCallClip` ← `SFX/sunset_call`
  - `nightFallClip` ← `SFX/night_fall`
  - `nightDeepClip` ← `SFX/night_deep`
- **Estado real:** los 6 `.wav` no existen en el proyecto, así que `Resources.Load` sigue devolviendo `null` y `PlayAmbientEvent` (`:472-509`) continúa sin sonar. No se crearon archivos de audio (crear assets nuevos queda fuera de los archivos permitidos de esta tarea y requiere autoría de audio). El cableado queda listo para que al añadir los clips en `Assets/_Projet/Resources/SFX/` con esos nombres exactos los eventos dejen de estar mudos.

### F11 — Respaldo de BGM para apertura directa de `03_Prologue` (sin tocar la escena)
- `AudioManager.cs:223-234` — `AutoResolveClips()` completa `backgroundMusic` si es `null`:
  - `Resources.Load<AudioClip>("Music/cozy_restaurant_bgm")` (no existe hoy en `Resources/`, inofensivo).
  - `#if UNITY_EDITOR`: `UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Projet/Audio/Music/cozy_restaurant_bgm.wav")` (archivo existente y mismo usado por `RestaurantSceneSetupEditor.cs:1646,3162`).
- En `Awake()` (`:84`) se llama a `AutoResolveClips()` antes de `Start()` → `EnsureMusicPlaying()` (`:244`), por lo que al abrir `03_Prologue` directamente en el Editor el AudioManager de `PrologueManagers` ya obtiene el BGM y suena. No se modificó `03_Prologue.unity`.

### F12 — «Nueva partida» sincroniza los volúmenes de las fuentes persistentes
- `SaveManager.cs:1199-1206` — en `StartNewGame()`, justo después de `ResetSaveData()`:
  ```csharp
  if (currentSaveData != null)
  {
      VillaDelChef.Managers.AudioManager.ExistingInstance?.SetMusicVolume(currentSaveData.musicVolume);
      VillaDelChef.Managers.AudioManager.ExistingInstance?.SetSFXVolume(currentSaveData.sfxVolume);
  }
  ```
  `ResetSaveData()` deja `musicVolume`/`sfxVolume` en `1f` (default de `SaveData.cs:395-396`), y los setters (existentes) aplican ese valor a `musicSource.volume`/`sfxSource.volume` sin cambiar el esquema ni las fórmulas. Null-safe si no hay `AudioManager`. No se tocó `SaveData.cs`.

---

## Pendientes / limitaciones (documentados)

1. **F8 — faltan los 6 clips ambientales:** sigue siendo un hallazgo funcionalmente abierto hasta añadir `dawn_chorus.wav`, `day_start.wav`, `noon_bells.wav`, `sunset_call.wav`, `night_fall.wav`, `night_deep.wav` en `Assets/_Projet/Resources/SFX/`. El código ya los busca con esos nombres exactos. No se generaron WAVs sintéticos por estar fuera de los archivos permitidos y requerir criterio de audio.
2. **F11 — builds sin Resources:** en el flujo normal (`00_Boot` → `01_MainMenu` → `03_Prologue`) el `AudioManager` persistente ya trae el BGM. La apertura directa de `03_Prologue` queda cubierta en el Editor (vía `AssetDatabase`). En un build que arrancara directamente en `03_Prologue` sin `AudioManager` previo, `Resources.Load("Music/cozy_restaurant_bgm")` devolvería `null` porque el WAV vive en `Audio/Music/` y no en `Resources/`; la solución definitiva sería asignar `backgroundMusic` en el YAML de la escena (prohibido en esta tarea) o copiar el BGM a `Resources/Music` (asset nuevo no autorizado).
3. **F3 — sin control de volumen de radio en la UI de producción:** se añadió persistencia y lectura/escritura en `SetVolume`, pero `SetVolume` sigue sin llamadores en producción (el deslizador «Música» del teléfono controla solo el BGM vía `AudioManager.SetMusicVolume`). No se tocó `PhoneUIController.Apps.cs` ni `RadioUI.cs` por no estar en el alcance de archivos indicado. Queda como seguimiento enlazar un control de volumen de Radio Elqui a `CustomRadioManager.SetVolume` si se desea que el jugador pueda regularla desde la UI.
4. **F7 — observación en `RestaurantBootstrap.cs:1954`:** `SpawnCropPlot` llama `plot.Plant(initialCrop)` en la rama procedural de respaldo (cuando no existe la escena pre-horneada y el tutorial ya está completo). Con `Plant()` sonando de nuevo, en ese caso borde podrían oírse hasta 2 `touch_pop` durante el bootstrap. En `02_Restaurant` pre-horneado no ocurre (early-return en `RestaurantBootstrap.cs:1229-1236`). `RestaurantBootstrap.cs` no estaba en los archivos permitidos de esta tarea, así que no se editó; si se quiere silenciar esa carga, en una tarea posterior podría usarse `RestoreState` o añadir `Plant(crop, playSound: false)` y pasar `false` desde esa llamada.
5. **F5 — sin variación de pitch:** el camino anterior aplicaba `Random.Range(0.96f, 1.04f)` al `AudioSource` propio. `AudioManager.PlayDoorOpen/PlayDoorClose` no aceptan pitch; se perdió esa micro-variación (volumen y pausa ahora coherentes). Si se desea recuperar, se puede añadir un parámetro opcional de pitch en `AudioManager` en otra tarea. Además, si algún test aislado ejecuta `DoorController.OpenDoor()` sin ningún `AudioManager` en escena, `ExistingInstance` es `null` y no suena (en `02_Restaurant`, `03_Prologue` y escenas con persistente hay `AudioManager`).
6. **F4 — semántica de volumen:** al eliminar el suelo, `radioVolume = 0` silencia la radio de verdad; contrapartida esperada, no es regresión.
7. **Tests EditMode y `PlayerPrefs`:** `PhoneMusicTests.cs:77-94` invoca `Awake()` por reflexión en EditMode. Sin la guarda `Application.isPlaying`, `SetVolume(0.5f)` habría persistido `VDC_RadioVolume = 0.5` y la siguiente ejecución del test habría fallado en `Assert.AreEqual(0.85f, radio.Volume, 0.05f)`. La guarda mantiene el test estable y no afecta a builds ni Play Mode (donde `Application.isPlaying` es `true`).

---

## Validación estática realizada
- Lectura posterior de cada sección editada en los 6 archivos `.cs`.
- Grep de `PlayHarvest`: solo quedan la definición (`AudioManager.cs:423`) y comentarios (`CropPlot.cs:195`, `CropSelectionUI.cs:449`); 0 llamadas en `CropSelectionUI` y 0 en producción.
- Grep de `_audioSource`: 0 coincidencias (campo y creación eliminados de `DoorController`).
- Grep de `Mathf.Max(0.05f, radioVolume)`: 0 coincidencias.
- Grep de `RadioVolumePrefsKey`: `CustomRadioManager.cs:49,187,696` (definición y ambos usos).
- Grep de `.Plant(`: sin cambios de firma; únicos llamadores `CropSelectionUI.cs:451`, `CropPlot.cs` (respaldo) y `RestaurantBootstrap.cs:1954`.
- Grep de `sfxDoorOpen`/`sfxDoorClose`: campos públicos conservados y compatibles con `RestaurantSceneSetupEditor.cs:591-592, 2176-2177, 2267-2268`.
- Grep de `backgroundMusic`/`AutoResolveClips` en `Core/Editor`: solo `RestaurantSceneSetupEditor.cs:1646,3162` y `AudioSystemEditModeTests.cs:22`; sin aserciones que se rompan.
- `VillaDelChef.Managers.AudioManager` resuelve en `SaveManager.cs` y `DoorController.cs` por namespace completamente calificado.
- **No compilado ni ejecutado** (según instrucción; sin Git).

---

## Seguimiento F7 — Siembra inicial silenciosa en `RestaurantBootstrap.cs:1954` (22-12-2026)

- **Archivo permitido para código:** `Assets/_Projet/Scripts/Core/RestaurantBootstrap.cs` (una línea). **No editado.** Solo se editó este informe (`Reports/L4_12/AGY/FIX_AUDIO2.md`).
- **Verificación realizada (solo lectura de `CropPlot.cs`):**
  - `CropPlot.cs:186` define únicamente `public bool Plant(CropSO crop)`. **No existe** la sobrecarga ni parámetro `playSound` en `Plant` (`grep` de `Plant|playSound` en `CropPlot.cs`: líneas 61, 68, 136, 156-159, 186, 194-196, 198, 239).
  - `Plant()` (líneas 194-196) llama siempre a `WorldObjectJuice.PlayTouchFeedback(transform, playSound: true, punchAmount: 0.12f)`; el único punto de audio de `Plant`. `RestoreState(crop, timestamp, fertilized)` (líneas 202-218) y `UpdateVisuals()` no reproducen audio.
  - Llamada actual en `RestaurantBootstrap.cs:1954`: `plot.Plant(initialCrop);` (rama `tutorialPending == false` de `SpawnCropPlot`, solo en el bootstrap procedural de respaldo).
- **Resultado:** la premisa «usa la sobrecarga de `Plant` sin sonido (`playSound: false`) si existe en `CropPlot.cs`» es un **falso positivo**: la sobrecarga no existe. No se cambió `plot.Plant(initialCrop)` a `plot.Plant(initialCrop, playSound: false)` porque no compilaría, y no se tocó `CropPlot.cs` (solo lectura en esta tarea). El punto 4 de pendientes de este informe sigue vigente.
- **Grep en `Assets/_Projet/Scripts/Core/Editor/`:** 0 llamadas a `.Plant(`. Solo se referencia `CropPlot` para inspección/reparación de escena y `RestaurantSceneSetupEditor.cs:2662` llama a `plot.RestoreState(...)` (sin audio). No hay firmas cambiadas.
- **Pendiente (requiere otro archivo o autorización):**
  1. Opción recomendada: añadir en `CropPlot.cs` la firma `public bool Plant(CropSO crop, bool playSound = true)` (compatible con los llamadores actuales `CropSelectionUI.cs:451`, `CropPlot.cs:159` y `RestaurantBootstrap.cs:1954`), envolver la línea 196 en `if (playSound)` y pasar `plot.Plant(initialCrop, playSound: false);` en `RestaurantBootstrap.cs:1954`. Requiere incluir `CropPlot.cs` entre los archivos permitidos (actualmente ocupado/solo lectura).
  2. Alternativa sin tocar `CropPlot.cs`: en `RestaurantBootstrap.cs:1954`, usar la ruta silenciosa ya existente `plot.RestoreState(initialCrop, System.DateTimeOffset.UtcNow.ToUnixTimeSeconds());` (réplica del estado `Growing` recién sembrado de `Plant`, sin SFX ni punch). No aplicada porque la instrucción pedía explícitamente la sobrecarga `playSound: false` y un cambio de una línea sujeto a que esta existiera.
- **Sin cambios en:** `RestaurantBootstrap.cs`, `CropPlot.cs`, escenas, arte, `SaveData.cs` ni fórmulas. **No ejecutado Unity.**
