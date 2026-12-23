# REV_AUDIO.md — Revisión de audio (AudioManager, Android/PC)

- **Fecha:** 2026-12-22
- **Alcance:** `Assets/_Projet/Scripts/Managers/AudioManager.cs` (único archivo editable). Contexto leído en modo solo lectura: `UI/PauseMenuUI.cs`, `Phone/CustomRadioManager.cs`, `Save/SaveManager.cs`, `UI/PhoneUIController.Apps.cs`, escenas `00_Boot`, `01_MainMenu`, `03_Prologue`, `02_Restaurant` y suites de audio en `Scripts/Core/Editor/`.
- **Modo:** revisión estática con lectura de código y `grep`. **No se ejecutó Unity** (lo corre Claude después). No se tocó arte, escenas, `QuestSO`, `SaveData` ni fórmulas de precios/tiempos.
- **Regla de evidencia:** cada afirmación cita `archivo:línea` verificada en el código actual.

## Resultado

**No se encontró ningún bug real y verificable en `AudioManager.cs`. Se realizaron 0 correcciones de código** (el archivo quedó intacto). El único archivo escrito es este informe. Los puntos del checklist se verificaron uno a uno abajo, con las observaciones no bloqueantes al final.

## Verificación por punto del checklist

### 1) La música no se duplica ni se reinicia entre 00_Boot → 01_MainMenu → 03_Prologue → 02_Restaurant → menú

- **Un solo AudioManager persistente.** `AudioManager.cs:75-88`: la primera instancia se registra (`_instance = this`, `:77-79`) y se hace `DontDestroyOnLoad(gameObject)` en Play (`:80-81`). Los duplicados de escena se descartan en `Awake` (`AudioManager.cs:89-120`, `Destroy(this)` en objeto compartido o `Destroy(gameObject)` en objeto dedicado, `:111-119`), sin tocar estáticos (`OnDestroy` sale si `_instance != this`, `:126`).
- **Una sola instancia por escena.** Búsqueda del GUID de script `12eb149ad4601404e80c654a02099298`: `00_Boot.unity` → 0 coincidencias; `01_MainMenu.unity:382`; `03_Prologue.unity:2532`; `02_Restaurant.unity:7810`. No hay dos en la misma escena.
- **Mimo BGM en las tres escenas de juego.** Mismo GUID de clip `395270520828db64796c9df053a306b0`: `01_MainMenu.unity:387`, `03_Prologue.unity:2537`, `02_Restaurant.unity:7815`. El único `PlayMusic` fuera del propio método es el del duplicado (`AudioManager.cs:105-109`), y solo dispara si el clip difiere; con clips idénticos no se reinicia.
- **Guardas antirreinicio.** `PlayMusic` retorna si el mismo clip ya suena (`AudioManager.cs:341`); `EnsureMusicPlaying` retorna si `musicSource.isPlaying` (`:327`). `MainMenuJuiceController.EnsureBackgroundMusic()` solo llama a esa vía segura (`MainMenuJuiceController.cs:65,132-138`).
- **Retorno al menú.** `PauseMenuUI.SaveAndReturnToMenu()` libera la pausa antes de cargar el menú (`PauseMenuUI.cs:849-854`); el `AudioManager` persistente conserva la fuente y su posición. No hay ningún `StopMusic`/`musicSource.Stop()` en producción (grep: solo definiciones en `AudioManager.cs`).
- **Radio sin duplicación.** `CustomRadioManager.EnsurePersistentInstance()` reutiliza el host `RadioElqui_Persistent` (`CustomRadioManager.cs:127-166`); mientras la radio tiene canal, `AudioManager` bloquea el BGM (`AudioManager.cs:315-322,335-337`).

### 2) Los AudioSource de efectos no se crean sin límite (pool/reutilización)

- `AudioManager` crea como máximo **3 fuentes fijas y reutilizadas**: `musicSource` y `sfxSource` una vez (`AudioManager.cs:82-83`) y una auxiliar con pitch creada perezosamente una sola vez (`:439-446`).
- Los efectos se lanzan con `PlayOneShot` sobre esas fuentes (`:416`, `:451`, `:600`), que no crea `AudioSource` nuevos.
- Grep global de `AddComponent<AudioSource>` en `Scripts/`: solo `AudioManager.cs:82-83,441`, `CustomRadioManager.cs:180` (una radio) y editores/tests. No hay creación por sonido ni por frame.

### 3) Android: al perder foco/minimizar el audio se detiene y al volver respeta la pausa

- **Handlers:** `OnApplicationPause` (`AudioManager.cs:174-178`) y `OnApplicationFocus` (`:180-187`, solo móvil; en PC no silencia, que es la política documentada en `:182-183` y el requisito es Android).
- **Suspender:** idempotente por `backgroundSuspended` (`:154,189-192`); `AudioListener.pause = true` (`:193`), pausa música y SFX (`:194-195`) y suspende la radio (`:196-197`), que es inmune al listener (`CustomRadioManager.cs:185,220-225`).
- **Reanudar:** recalcula el listener con `PlaybackPaused` (`AudioManager.cs:171,204`), des-suspende la radio (`:205-206`) y, si el menú de pausa sigue abierto, repausa música/SFX y retorna (`:208-214`); si no, reanuda (`:216-217`). `PauseSFX/ResumeSFX` cubren también la fuente con pitch (`:362-375`) y `ResumeSFX` respeta `PlaybackPaused` (`:372`).
- **Pausa del dueño:** `MenuPaused` mantiene `AudioListener.pause` coherente (`:160-169`); `PauseMenuUI` ordena la liberación correctamente (`PauseMenuUI.cs:800-837`) y libera en `OnDestroy` (`PauseMenuUI.cs:109-113`).
- Cobertura existente: `Core/Editor/AudioRevisionEditModeTests.cs:77-145` (pausa/segundo plano solapados, destrucción del dueño vs. duplicado).

### 4) Los volúmenes guardados se aplican al arrancar

- `AudioManager.Start()` aplica `SaveData.musicVolume/sfxVolume` (`AudioManager.cs:265-277`), con migración única de `PlayerPrefs` legado (`:296-313`) y fallback solo si no hay SaveData (`:278-290`).
- Los setters escriben el valor en las fuentes y en `SaveData`, y marcan el guardado sucio (`AudioManager.cs:533-563`). El teléfono pasa por esos setters (`PhoneUIController.Apps.cs:650-688`). «Nueva partida» resincroniza las fuentes (`SaveManager.cs:1269-1298`).
- La partida se carga en `SaveManager.Awake` (`SaveManager.cs:205-246,468-520`) antes del `Start` del `AudioManager` de `01_MainMenu`, por lo que al arrancar el valor aplicado es el guardado.

### 5) Sin Debug.Log ni FindObjectOfType por frame

- `AudioManager.cs` no contiene ningún `Debug.Log` (grep de `Debug.` → 0 coincidencias).
- Las búsquedas de instancia solo ocurren si `_instance == null` (`AudioManager.cs:19,21`) o al pedir `ExistingInstance` sin singleton (`:45`). `LateUpdate` (`:461-466`) solo espeja `mute` y no busca ni registra nada.

### 6) Batchmode o sin dispositivo de audio: sin excepciones

- Todas las rutas de reproducción validan clip y fuente antes de usarlos (`AudioManager.cs:324-333`, `:335-346`, `:412-418`, `:596-602`).
- El `AudioManager` de runtime no llama a `AudioSettings`, `AudioClip.Create` ni APIs que exijan salida de audio; `AudioListener.pause` es estático y no requiere dispositivo.
- Las pruebas que sí necesitan salida audible se omiten con `Assert.Ignore` cuando `Application.isBatchMode || AudioSettings.outputSampleRate <= 0` (ej. `OwnerDecisionsEditModeTests.cs:218-219`).

## Hallazgos revisados y descartados (no son bugs reales / fuera de alcance)

1. **[BAJO] `LateUpdate` sincroniza `mute` pero no `volume` de la fuente con pitch** — `AudioManager.cs:461-466`. Grep de `sfxSource.volume =` en producción: solo `AudioManager.cs:551` (`SetSFXVolume`, que sí sincroniza la auxiliar vía `SyncPitchedSFX`, `:454-459`). Ningún código de producción escribe el volumen directamente, así que no es reproducible por la API normal. No se cambió para respetar «solo bugs reales».
2. **Foco perdido en PC no silencia** (`AudioManager.cs:180-187`). Es intencional y el requisito de detención por foco es para Android; no se consideró bug.
3. **[PENDIENTE, no editable aquí] Respaldo de BGM por `Resources`** — `AudioManager.cs:250-259` hace `Resources.Load("Music/cozy_restaurant_bgm")` y, en build, ese recurso no existe (glob `**/Resources/Music/**` → vacío; el wav vive en `Assets/_Projet/Audio/Music/`). Hoy no afecta porque las 3 escenas de juego serializan `backgroundMusic`; si se añadiera una escena sin él, el fallback solo funcionaría en el Editor. Requiere tocar assets/Resources, fuera de mi archivo permitido.
4. **[PENDIENTE, no editable aquí] Seis clips ambientales sin asset** — `AudioManager.cs:241-246` los resuelve y `PlayAmbientEvent` es inocuo si faltan (`:596-602`). No existen `.wav` de amanecer/campanas/grillos en `Assets/_Projet/Audio/SFX/`; es una tarea de arte/audio, no de código.

## PauseMenuUI (revisado, NO editado)

Lo edita Antigravity. No encontré bug de audio en su código actual: `Pause()` pausa música/SFX y radio en el orden correcto (`PauseMenuUI.cs:800-819`), `ReleasePause()` libera el listener, luego la radio y solo después reanuda música/SFX (`:821-837`), y `OnDestroy` llama a `ReleasePause()` (`:109-113`), evitando que `MenuPaused` quede pegado entre escenas. Sin hallazgos que reportar.

## Limitaciones

- Revisión estática: no se validó audio audible ni comportamiento real de foco/pausa en un dispositivo Android, ni el orden real de `Awake/Start/OnDestroy` en PlayMode. Todo lo anterior se apoya en el ciclo de vida documentado de Unity y en el código.
- No se ejecutaron las suites (`AudioRevisionEditModeTests`, `AudioVolumePersistenceEditModeTests`, `AudioSystemEditModeTests`); su compilación/ejecución corresponde al runner de Unity.
