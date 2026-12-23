# AUDIT_AUDIO.md — Auditoría de audio del lanzamiento

- **Fecha:** 22-12-2026
- **Modo:** solo lectura. **No se ejecutó Unity.** No se tocó código, arte, escenas, `QuestSO`, paquetes ni Git. Único archivo escrito: este informe.
- **Alcance del lanzamiento:** `02_Restaurant` + intro `03_Prologue`, en Android y PC. Se revisan `AudioManager`, música de fondo, efectos, Radio Elqui (R29) y la pausa nueva que silencia música y radio (`PauseMenuUI`).
- **Regla de evidencia:** todo hallazgo cita `archivo:línea` verificable en el código, el YAML de escena o el inventario de archivos. Lo que no se pudo demostrar estáticamente se excluye. Máximo 12 hallazgos.
- **Contexto:** las correcciones de la auditoría previa (`AUDIT_AUDIO_AJUSTES.md`, 21-12-2026) ya están presentes: fuente única de volumen con migración única (`AudioManager.cs:141-192`), `MarkDirty()` en los setters (`AudioManager.cs:349-378`) y pausa que llama a `SetMenuPaused(true)` (`PauseMenuUI.cs:681-682`). Los hallazgos de abajo son los que **quedan** en ese estado actual.

## Resumen ejecutivo

| ID | Hallazgo | Severidad |
|---|---|---|
| F1 | Ningún handler detiene/silencia el audio al backgrounding en Android (`AudioListener.pause` nunca se usa; radio inmune) | **Alta** |
| F2 | La pausa no silencia los SFX: `sfxSource` nunca se pausa | **Alta** |
| F3 | Volumen de Radio Elqui fijo en 0.85, sin persistencia y sin setter en producción | **Media** |
| F4 | Suelo artificial de 0.05 impide silenciar la radio al cambiar de pista | **Media** |
| F5 | Los SFX de puerta usan un `AudioSource` propio a 0.85 e ignoran el volumen guardado | **Media** |
| F6 | Doble SFX al cosechar (`touch_pop` + `crop_harvest`) | **Media** |
| F7 | Doble SFX al sembrar (`touch_pop` + `crop_harvest`) | **Media** |
| F8 | Seis clips ambientales día/noche nulos, sin archivos ni resolución: eventos mudos | **Media** |
| F9 | La pausa bypasea `PauseMusic()/ResumeMusic()` y su guarda de radio | **Baja** |
| F10 | Dos `AudioSource` sin clip y `PlayOnAwake = 1` en `02_Restaurant` | **Baja** |
| F11 | `03_Prologue` trae el `AudioManager` sin BGM: entrada directa sin música | **Baja** |
| F12 | «Nueva partida» resetea volúmenes en `SaveData` pero no en las fuentes persistentes | **Baja** |

---

## Hallazgos

### F1 — El audio no se detiene cuando la app pasa a segundo plano en Android
**Severidad: Alta**

**Evidencia**
- `Assets/_Projet/Scripts/Managers/AudioManager.cs`: no hay `OnApplicationPause` ni `OnApplicationFocus` en todo el archivo; `musicSource` se deja en bucle (`loop = true`, líneas 202 y 217) desde `Start()/EnsureMusicPlaying()` (171, 194-205).
- `Assets/_Projet/Scripts/Phone/CustomRadioManager.cs`: tampoco tiene `OnApplicationPause`/`OnApplicationFocus`; en `Awake()` se crea con `radioSource.ignoreListenerPause = true` (línea 179).
- Búsqueda en `Assets/_Projet/Scripts/**/*.cs`: **0 usos de `AudioListener.pause` en producción** (solo apariciones en editor/tests). `Assets/_Projet/Scripts/Save/SaveManager.cs:308-325` (`OnApplicationPause`) únicamente guarda la partida; no toca audio.

**Escenario**
Jugador en Android con BGM (o Radio Elqui) sonando, en `02_Restaurant` o en la intro, envía la app a segundo plano. No existe código que haga `Pause()`/`Stop()` ni que silencie `musicSource`/`radioSource`; el estado de reproducción queda entregado al motor sin control del juego, y la radio además está marcada como inmune a la pausa del listener.

**Arreglo (2 líneas)**
```csharp
// CustomRadioManager.cs:179 → radioSource.ignoreListenerPause = false;
// AudioManager.cs → private void OnApplicationPause(bool paused) => AudioListener.pause = paused;
```

### F2 — La pausa nueva silencia música y radio, pero no los efectos
**Severidad: Alta**

**Evidencia**
- `Assets/_Projet/Scripts/UI/PauseMenuUI.cs:670-686` (`Pause()`) pausa `musicSource` (678-679) y llama a `radio.SetMenuPaused(true)` (682). **No hay ninguna referencia a `sfxSource`** en el archivo.
- `Assets/_Projet/Scripts/Managers/AudioManager.cs:51,276-282` — los efectos se disparan con `sfxSource.PlayOneShot(clip, volume)`, que no depende de `Time.timeScale` (puesto a `0` en `PauseMenuUI.cs:674`).

**Escenario**
En `02_Restaurant`, el jugador pulsa Esc justo cuando suena un efecto (cocción, moneda, puerta, cosecha): el mundo se congela pero el `PlayOneShot` ya lanzado sigue sonando durante la pausa.

**Arreglo (2 líneas)**
```csharp
// PauseMenuUI.Pause(), tras la línea 679: Managers.AudioManager.ExistingInstance?.sfxSource?.Pause();
// PauseMenuUI.ReleasePause(), tras la línea 693: Managers.AudioManager.ExistingInstance?.sfxSource?.UnPause();
```

### F3 — Volumen de Radio Elqui fijo en 0.85: no se guarda ni se puede cambiar en producción
**Severidad: Media**

**Evidencia**
- `Assets/_Projet/Scripts/Phone/CustomRadioManager.cs:47` — `private float radioVolume = 0.85f;`; `:181` y `:553` aplican ese campo a la fuente.
- `CustomRadioManager.cs:659-663` — `SetVolume()` solo actualiza campo y fuente: **sin `PlayerPrefs`, sin `SaveData`, sin archivo**. Búsqueda de `SetVolume(` en `Assets/_Projet/Scripts/**/*.cs`: único llamador en producción es ninguno (solo `Core/Editor/PhoneMusicTests.cs:90`).
- `Assets/_Projet/Scripts/UI/PhoneUIController.Apps.cs:638-669` — el deslizador «Música» llama a `audioMgr.SetMusicVolume` (649), que actúa sobre `AudioManager.musicSource`, nunca sobre `radioSource`. `Assets/_Projet/Scripts/Phone/UnifiedMusicHub.cs` no contiene ninguna escritura de volumen (`:118` guarda solo la biblioteca en `RadioElqui/musica_usuario.json`).

**Escenario**
En PC o Android el jugador baja «Música» al 10 % esperando casi silencio; si activa Radio Elqui esta suena al 85 % fijo, y al reiniciar vuelve a 0.85 aunque el resto de ajustes se restauren.

**Arreglo (2 líneas)**
```csharp
// CustomRadioManager.Awake (:181): radioSource.volume = radioVolume = PlayerPrefs.GetFloat("VDC_RadioVolume", 0.85f);
// CustomRadioManager.SetVolume (:661): PlayerPrefs.SetFloat("VDC_RadioVolume", radioVolume); PlayerPrefs.Save();
```

### F4 — Suelo de volumen 0.05: la radio nunca llega a silenciarse
**Severidad: Media**

**Evidencia**
- `Assets/_Projet/Scripts/Phone/CustomRadioManager.cs:553` — al iniciar cada pista: `radioSource.volume = Mathf.Max(0.05f, radioVolume);`.
- `CustomRadioManager.cs:659-663` — `SetVolume()` sí acepta `0` (`Mathf.Clamp01`), pero el valor se vuelve a elevar a 0.05 en la siguiente pista (`:554` reproduced).

**Escenario**
Con la radio configurada en 0 (o con un futuro deslizador enlazado a «Música» en 0), al terminar la canción entra la siguiente a 5 % y vuelve a oírse, aunque el ajuste diga silencio.

**Arreglo (1 línea)**
```csharp
radioSource.volume = radioVolume; // reemplaza CustomRadioManager.cs:553
```

### F5 — SFX de puerta: `AudioSource` paralelo a 0.85 que ignora el volumen guardado
**Severidad: Media**

**Evidencia**
- `Assets/_Projet/Scripts/Restaurant/DoorController.cs:42-49` — si no hay `AudioSource`, crea uno propio y fija `_audioSource.volume = 0.85f` (línea 48).
- `DoorController.cs:273-277` y `:293-297` — reproducen `sfxDoorOpen`/`sfxDoorClose` en ese source con `PlayOneShot(..., 0.9f/0.85f)`.
- `Assets/_Projet/Scripts/Managers/AudioManager.cs:343-344` — existen `PlayDoorOpen()`/`PlayDoorClose()` centralizados (que sí respetan `sfxSource.volume`, `AudioManager.cs:365-378`), pero búsqueda de esos métodos en `Assets/_Projet/Scripts/**/*.cs` devuelve **solo las definiciones**: ningún llamador en producción.

**Escenario**
En el restaurante, el jugador pone «Efectos» al 20 % en el teléfono: los sonidos de cocina/monedas bajan, pero el batiente de la puerta interior y de entrada sigue a 0.85 porque no pasa por `AudioManager`.

**Arreglo (2 líneas)**
```csharp
// DoorController.cs:276 → Managers.AudioManager.Instance?.PlayDoorOpen();
// DoorController.cs:296 → Managers.AudioManager.Instance?.PlayDoorClose();
```

### F6 — Doble SFX al cosechar
**Severidad: Media**

**Evidencia**
- `Assets/_Projet/Scripts/Farming/CropPlot.cs:235` — `Harvest()` llama a `WorldObjectJuice.PlayTouchFeedback(transform, playSound: true, ...)`, que en `Assets/_Projet/Scripts/Utilities/WorldObjectJuice.cs:139-166` hace `sfxSource.PlayOneShot(touch_pop, 0.45f)`.
- `CropPlot.cs:243` — el mismo método dispara `GameEvents.TriggerCropHarvested`; `Assets/_Projet/Scripts/Managers/AudioManager.cs:249,270` lo escucha y hace `PlaySFX(harvestSFX)` (`AudioManager.cs:276-282`) sobre el **mismo** `sfxSource`.

**Escenario**
Al cosechar cualquiera de las 6 parcelas del huerto del restaurante suenan simultáneamente `touch_pop` y `crop_harvest`, uno encima del otro.

**Arreglo (1 línea)**
```csharp
WorldObjectJuice.PlayTouchFeedback(transform, playSound: false, punchAmount: 0.18f); // CropPlot.cs:235
```

### F7 — Doble SFX al sembrar
**Severidad: Media**

**Evidencia**
- `Assets/_Projet/Scripts/Farming/CropPlot.cs:194` — `Plant()` ya llama a `WorldObjectJuice.PlayTouchFeedback(..., playSound: true, ...)` → `touch_pop` (`WorldObjectJuice.cs:145-166`).
- `Assets/_Projet/Scripts/UI/CropSelectionUI.cs:449-450` — inmediatamente después de `targetPlot.Plant(crop)` llama a `audioManagerRef.PlayHarvest()` → `crop_harvest` (`AudioManager.cs:308-311`).

**Escenario**
Al sembrar desde el selector de cultivos suenan a la vez el `touch_pop` de la parcela y el jingle de cosecha; además el segundo es semánticamente incorrecto (suena a cosecha al sembrar). `Assets/_Projet/Scripts/Managers/FarmingManager.cs:53` (`HandleCropPlanted`) solo guarda, no añade más audio.

**Arreglo (1 línea: eliminar)**
```csharp
// CropSelectionUI.cs:450 → if (AudioManager.Instance is var audioManagerRef && audioManagerRef != null) audioManagerRef.PlayHarvest();
```

### F8 — Seis clips ambientales día/noche nulos y sin archivos: eventos mudos
**Severidad: Media**

**Evidencia**
- `Assets/_Projet/Scripts/Managers/AudioManager.cs:67-73` — campos `dawnChorusClip`, `dayStartClip`, `noonBellsClip`, `sunsetCallClip`, `nightFallClip`, `nightDeepClip`.
- `AudioManager.cs:126-139` — `AutoResolveClips()` resuelve los 11 SFX de gameplay, **pero no estos seis ni el BGM**.
- `Assets/_Projet/Scenes/02_Restaurant.unity:7561-7566` — los seis campos serializados a `{fileID: 0}`.
- Inventario `Assets/_Projet/Audio/**` y `Assets/_Projet/Resources/SFX/*`: solo `cozy_restaurant_bgm.wav` y los 11 SFX; no existe ningún `.wav` de amanecer, campanas, atardecer ni grillos.
- `AudioManager.cs:380-417` — `PlayAmbientEvent()` selecciona el clip y sale sin sonido si está `null` (guarda en 413).

**Escenario**
Una jornada completa en `02_Restaurant` transcurre sin pájaros, campanas de mediodía ni ambiente nocturno, sin log ni error visible.

**Arreglo (2 líneas de cableado; requiere además añadir los seis `.wav` al proyecto)**
```csharp
if (dawnChorusClip == null) dawnChorusClip = Resources.Load<AudioClip>("SFX/dawn_chorus");
if (nightFallClip == null) nightFallClip = Resources.Load<AudioClip>("SFX/night_fall"); // ídem para los otros 4
```

### F9 — La pausa manipula la fuente directamente y bypasea la guarda de radio
**Severidad: Baja**

**Evidencia**
- `Assets/_Projet/Scripts/UI/PauseMenuUI.cs:675-680` — en vez de `AudioManager.PauseMusic()`, guarda `musicPausedByMenu = audio.musicSource` y llama a `musicPausedByMenu.Pause()`; en `:693` hace `UnPause()` directo.
- `Assets/_Projet/Scripts/Managers/AudioManager.cs:230-239` — `ResumeMusic()` tiene una guarda que **retorna si Radio Elqui está sonando o cargando** (232-234). Búsqueda de `PauseMusic(`/`ResumeMusic(` en `Assets/_Projet/Scripts/**/*.cs`: **solo las definiciones y el test** `Core/Editor/AudioSystemEditModeTests.cs:131-132`; ningún llamador en producción.

**Escenario**
El contrato «radio activa → BGM callada» depende de un método (`ResumeMusic`) que la pausa nunca usa. Si la radio entra en reproducción mientras el menú está abierto (la tecla `P` abre el teléfono incluso con `Time.timeScale = 0`: `PhoneUIController.cs:526`, sin guarda de pausa), al reanudar se hace `UnPause()` del BGM por encima de la radio.

**Arreglo (2 líneas)**
```csharp
// PauseMenuUI.Pause() (678-679) → Managers.AudioManager.ExistingInstance?.PauseMusic();
// PauseMenuUI.ReleasePause() (693) → Managers.AudioManager.ExistingInstance?.ResumeMusic();
```

### F10 — `AudioSource` sin clip y `PlayOnAwake = 1` en la escena del restaurante
**Severidad: Baja**

**Evidencia**
- `Assets/_Projet/Scenes/02_Restaurant.unity:7351-7353` y `:7448-7450` — los dos `AudioSource` del GameObject `AudioManager` (`:7335`) tienen `m_audioClip: {fileID: 0}` y `m_PlayOnAwake: 1`.

**Escenario**
En el flujo normal el duplicado se destruye en `Awake()` (`AudioManager.cs:108-117`), así que no suena; pero al abrir `02_Restaurant` directamente (QA del restaurante, sin singleton previo) quedan dos fuentes activas sin clip, marcadas para reproducir al despertar. No hay error visible: simplemente no emiten.

**Arreglo (2 líneas)**
```yaml
# 02_Restaurant.unity:7353  m_PlayOnAwake: 1 → m_PlayOnAwake: 0
# 02_Restaurant.unity:7450  m_PlayOnAwake: 1 → m_PlayOnAwake: 0
```

### F11 — `03_Prologue` trae el `AudioManager` sin BGM
**Severidad: Baja**

**Evidencia**
- `Assets/_Projet/Scenes/03_Prologue.unity:2517` — GO `PrologueManagers` con `AudioManager` (`:2533-2543`): `musicSource`, `sfxSource`, `backgroundMusic` y los SFX a `{fileID: 0}`.
- `Assets/_Projet/Scripts/Managers/AudioManager.cs:126-139` — `AutoResolveClips()` no carga `backgroundMusic`; `:199-205` (`EnsureMusicPlaying`) exige `backgroundMusic != null`.

**Escenario**
En el lanzamiento normal (`00_Boot` → `01_MainMenu` → `03_Prologue`) la intro sí tiene música porque el `AudioManager` persistente del menú trae el BGM (`01_MainMenu.unity:387`, mismo GUID que `02_Restaurant.unity:7549`). Pero si se abre `03_Prologue` directamente, no hay música en ningún momento de la intro.

**Arreglo (1 línea en YAML)**
```yaml
# 03_Prologue.unity:2537 → backgroundMusic: {fileID: 8300000, guid: 395270520828db64796c9df053a306b0, type: 3}
```

### F12 — «Nueva partida» resetea volúmenes en el guardado pero no en las fuentes
**Severidad: Baja**

**Evidencia**
- `Assets/_Projet/Scripts/Save/SaveManager.cs:1195-1216` — `StartNewGame()` llama a `ResetSaveData()` (1198) y restaura monedas/reputación/campaña, pero **no llama** a `AudioManager.SetMusicVolume/SetSFXVolume`.
- `Assets/_Projet/Scripts/Save/SaveData.cs:395-396` — los valores por defecto son `1f`.
- `Assets/_Projet/Scripts/Managers/AudioManager.cs:349-378` — los setters son el único sitio que sincroniza `SaveData` con `musicSource.volume`/`sfxSource.volume`.

**Escenario**
Tras «Nueva partida» desde el menú (`MainMenuController.cs:358-363` → `03_Prologue`), el guardado dice 100 % pero las fuentes persistentes siguen con el volumen de la partida anterior (p. ej. 20 %) hasta que se toque un deslizador.

**Arreglo (2 líneas)**
```csharp
// SaveManager.StartNewGame(), tras ResetSaveData() (:1198):
VillaDelChef.Managers.AudioManager.ExistingInstance?.SetMusicVolume(currentSaveData.musicVolume);
VillaDelChef.Managers.AudioManager.ExistingInstance?.SetSFXVolume(currentSaveData.sfxVolume);
```

---

## Verificado correcto / descartado (con evidencia)

1. **Doble fuente de volumen resuelta.** `AudioManager.cs:141-192` (`ResolveInitialVolume`) consume la clave legacy y hace ganar a `SaveData`; `PhoneUIController.Apps.cs:595-669` lee/escribe la misma fuente. Los setters marcan el guardado sucio (`AudioManager.cs:349-378`).
2. **Pausa BGM/radio ya implementada.** `PauseMenuUI.cs:670-686` y `PauseMenuUI.cs:688-697` junto con `CustomRadioManager.cs:199-215` (`SetMenuPaused`) pausan y reanudan ambas fuentes; `CustomRadioManager.Update()` está bloqueado con `if (menuPaused) return;` (`:217-219`), así que la radio **no cambia de pista durante la pausa**. Quedan F2 y F9.
3. **Sin doble suscripción de eventos.** `AudioManager.cs:243-267` usa `eventsRegistered`; `OnDestroy` desuscribe y limpia el singleton (`:120-124`); el duplicado de escena se destruye en `Awake` antes de `Start` (`:86-117`).
4. **Monedas y clics con dedupe.** `PlayCoin()` ignora repetidas en el mismo frame (`AudioManager.cs:293-301`); `PlayButtonClick()` tiene ventana de 50 ms (`:284-291`). No se encontró ruta en `02_Restaurant`/`03_Prologue` que dispare el mismo sonido dos veces por estos canales.
5. **Radio no se duplica entre escenas.** Host `DontDestroyOnLoad` `RadioElqui_Persistent` (`CustomRadioManager.cs:123-162,164-171`); duplicados destruidos por componente en `:166`.
6. **R29 (fuentes e interfaz).** `Assets/_Projet/Scripts/Phone/SpotifyRemoteBridge.cs:5` deja todo el puente tras `#if VDC_ENABLE_STREAMING_BRIDGES` (símbolo no definido); la persistencia vive en `Application.persistentDataPath/RadioElqui/musica_usuario.json` (`UnifiedMusicHub.cs:118`) y no en `SaveData`.
7. **Los 11 SFX de gameplay sí se resuelven.** `AudioManager.cs:126-139` + archivos presentes en `Assets/_Projet/Audio/SFX/` y `Assets/_Projet/Resources/SFX/`; los campos nulos de `02_Restaurant.unity:7556-7560` quedan cubiertos por esa vía.
8. **Cocina con vía única.** `PlayCookingForStation()` (`AudioManager.cs:323-341`) es el único despacho de `OnCookingStarted` (`:252,273`); no hay `AudioSource` paralelo en las estaciones de `02_Restaurant`.
9. **Sin `AudioListener.pause` en producción:** confirmado por búsqueda en `Assets/_Projet/Scripts/**/*.cs`; por eso F1 se plantea como ausencia de control, no como pausa defectuosa del motor.

## Conclusión

El transporte (singleton persistente, dedupes, ducking BGM/radio y resolución de los 11 SFX) está sólido y la pausa nueva ya cumple su función principal con música y radio. Los riesgos que quedan para el lanzamiento en Android/PC son: **el audio no se detiene al backgrounding (F1)**, **los efectos siguen sonando en pausa (F2)**, la radio con volumen fijo y sin guardar (F3/F4), los SFX de puerta fuera del control de volumen (F5), los dobles disparos en huerto (F6/F7) y los seis ambientes mudos (F8). Prioridad sugerida: F1 → F2 → F5/F6/F7 → F3/F4/F8 → F9–F12.
