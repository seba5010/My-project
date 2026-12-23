# Auditoría de audio y ajustes del jugador — Villa del Chef

- **Fecha:** 21-12-2026
- **Modo:** solo lectura. No se ejecutó Unity ni se modificó ningún archivo del proyecto (único archivo creado: este informe).
- **Alcance:** `AudioManager` (música, SFX, monedas, cocina, ambientes), menú de pausa y opciones
  (`PauseMenuUI`, `MainMenuController`, ajustes del teléfono en `PhoneUIController.Apps`),
  persistencia de volúmenes/silencio, duplicidad de música entre escenas
  `02_Restaurant` / `05_Vicuna` / `04_ShopInterior`, audio durante la pausa, clips nulos o
  ausentes y dobles disparos por doble suscripción a eventos.
- **Restricción verificada:** la persistencia de Radio Elqui activa no toca `SaveData.cs`.
  La biblioteca vive en `Application.persistentDataPath/RadioElqui/musica_usuario.json`
  (`Assets/_Projet/Scripts/Phone/UnifiedMusicHub.cs:118`). `SaveData.cs:506-517` solo contiene
  titulares narrativos de radio (`radioHeadlines`, `radioNotifiedFlags`), no playlist ni volumen.
- **Limitación:** al no ejecutar Unity, todo hallazgo se sostiene en evidencia estática
  (código y YAML de escena). Lo no demostrable por esa vía se lista como «descartado» o
  «latente», nunca como hallazgo confirmado.

## Resumen ejecutivo

| ID | Hallazgo | Severidad |
|---|---|---|
| A1 | Dos fuentes de verdad de volumen (`PlayerPrefs` vs `SaveData`): los ajustes del menú principal se pierden/revierten al reabrir | **Alta** |
| A2 | La pausa (`Time.timeScale = 0`) no pausa ni silencia ningún audio: BGM y radio siguen, y la radio sigue avanzando de pista | **Alta** |
| A3 | `PauseMenuUI` no tiene controles de volumen/silencio y su bloqueador impide alcanzar el teléfono para bajar el volumen en pausa | Media |
| A4 | Volumen de la radio fijo en 0.85: sin UI que lo controle, sin persistencia y ajeno al deslizador «Música» del teléfono | Media |
| A5 | Los 6 clips ambientales día/noche están en `null` en escena, sin archivos en disco y sin resolución automática: eventos mudos | Media |
| A6 | `SetMusicVolume/SetSFXVolume` no llaman a `MarkDirty()`: el volcado a `SaveData` depende de cierres puntuales (no del autosave) | Media-baja |
| A7 | Sin `AudioManager` en `05_Vicuna` ni `04_ShopInterior`: la música depende al 100 % del singleton persistente previo | Baja |
| A8 | Latente: cambio de clip BGM entre escenas reinicia la pista; si la radio está activa, campo y clip reproducido divergen | Baja (latente) |
| A9 | Valores por defecto inconsistentes de volumen (0.8 vs 1.0 según la vía) | Baja |
| A10 | `PlayLevelUp()` usado como jingle genérico de éxito, sin dedupe (doble disparo no demostrado en flujos actuales) | Baja |

Descarte global importante: **no se encontró ningún camino demostrable de doble suscripción
ni de doble disparo de sonido** en los flujos actuales (ver §3). Los duplicados de escena se
resuelven en `Awake` antes de cualquier `Start`, y moneda/clic tienen dedupe por frame/tiempo.

---

## 1. Hallazgos demostrados

### A1 — Los volúmenes del menú principal no sobreviven: `PlayerPrefs` pisa a `SaveData` al arrancar

**Severidad: Alta** (el ajuste del jugador se pierde silenciosamente al reabrir el juego).

**Evidencia**

- `Assets/_Projet/Scripts/Managers/AudioManager.cs:317-333` — `SetMusicVolume`/`SetSFXVolume`
  escriben únicamente `SaveManager.CurrentSave.musicVolume/sfxVolume`. Nunca escriben `PlayerPrefs`.
- `Assets/_Projet/Scripts/UI/MainMenuController.cs:112-141` — los deslizadores del menú usan solo
  esa vía (líneas 120 y 135) y escriben además el mismo campo de `SaveData` (123, 138).
  Tampoco escriben `PlayerPrefs`. Su valor inicial se lee solo de `SaveData` (116, 131).
- `Assets/_Projet/Scripts/UI/PhoneUIController.Apps.cs:25-26,625-649` — los ajustes del teléfono
  sí escriben `PlayerPrefs` (`VDC_MusicVolume`/`VDC_SfxVolume`) con `PlayerPrefs.Save()` inmediato
  (628-629, 641-642) **y además** llaman a `AudioManager.SetMusicVolume/SetSFXVolume` (634, 647),
  que actualiza `SaveData` en memoria.
- `Assets/_Projet/Scripts/Managers/AudioManager.cs:141-156` — al arrancar, `Start()` aplica primero
  `SaveData` (145-146) y **después** sobrescribe con `PlayerPrefs` si existe la clave (149-156).
  Precedencia efectiva: `PlayerPrefs` > `SaveData`, siempre.

**Escenario concreto**

1. El jugador abre los Ajustes del teléfono y baja Música al 30 %
   → `PlayerPrefs.VDC_MusicVolume = 0.3` y `SaveData.musicVolume = 0.3`.
2. Vuelve al menú principal y sube Música al 80 % → fuente de audio al 80 % y
   `SaveData.musicVolume = 0.8`; `PlayerPrefs` sigue en 0.3.
3. Cierra el juego y lo reabre → `AudioManager.Start()` aplica 0.8 y acto seguido lo pisa con 0.3.
   El deslizador del menú muestra además el valor de `SaveData` releído (0.3 en memoria tras el
   setter de `Start`), así que el ajuste del 80 % desaparece sin aviso en ambas pantallas.

**Impacto:** cualquier ajuste hecho desde el menú principal es revertido en el siguiente arranque
si el jugador alguna vez tocó el deslizador del teléfono. Simétricamente, «Nueva partida»
reinicia `SaveData` a 1.0 (`SaveData.cs:393-394`, vía `SaveManager.cs:1193-1211`) pero no borra las
claves de `PlayerPrefs` (`SaveManager.cs:1178-1191` solo borra claves del tutorial) ni reaplica
volúmenes a las fuentes persistentes: en la misma sesión se sigue oyendo el volumen anterior
mientras el menú muestra 100 %, y al reabrir manda el `PlayerPrefs` heredado de la partida anterior.

**Corrección sugerida (sin aplicar):** una única fuente de verdad. O bien el menú escribe también
`PlayerPrefs` + `Save()`, o bien `AudioManager.Start()` elimina la doble capa y deja una sola
precedencia documentada con sincronización total (escribir siempre en ambos almacenes).

### A2 — La pausa no pausa ningún audio (ni BGM, ni radio, ni SFX)

**Severidad: Alta** (incumple directamente «el audio no suena durante la pausa»).

**Evidencia**

- `Assets/_Projet/Scripts/UI/PauseMenuUI.cs:660-668` — `Pause()` solo hace `Time.timeScale = 0f` y
  muestra el modal. No hay `AudioListener.pause`, ni llamada a `AudioManager.PauseMusic()`, ni
  pausa de la radio en todo el archivo (0 coincidencias de `AudioManager`/`Volume`/`Mute`).
- `Assets/_Projet/Scripts/Managers/AudioManager.cs:190-207` — existen `PauseMusic()`/`ResumeMusic()`
  pero **no tienen ningún llamador en producción** (solo el test
  `AudioSystemEditModeTests.cs:129-132`). `PauseMenuUI.Resume()` (670-679) tampoco los llama.
- `Assets/_Projet/Scripts/Phone/CustomRadioManager.cs:177` — la fuente de radio se crea con
  `ignoreListenerPause = true` (inmune incluso si alguien activara `AudioListener.pause`) y su
  `Update()` (197-205) detecta fin de pista y llama a `NextTrack()` sin consultar el estado de pausa
  del juego: con `timeScale = 0` los `Update` siguen corriendo, así que la radio **sigue sonando y
  cambia de canción durante la pausa**.
- La música de fondo queda en bucle (`AudioManager.cs:170-171`, `loop = true`): nada la suspende
  al pausar. Los SFX (`PlayOneShot`, `AudioManager.cs:248`) tampoco dependen de `timeScale`.

**Escenario concreto:** jugador en `02_Restaurant` con Radio Elqui sonando → pulsa Esc/PAUSA →
el mundo se congela pero la radio continúa, termina la pista en plena pausa y arranca la siguiente
a volumen fijo 0.85; tras reanudar, la pista ya no es la que el jugador pausó. Con BGM del juego
(si la radio está apagada) ocurre lo mismo en bucle.

**Impacto:** pausa incumplida en lo audible; además el jugador no puede bajar el volumen desde la
propia pausa (ver A3), queda atrapado escuchando hasta reanudar.

### A3 — El menú de pausa no ofrece volumen ni silencio, y bloquea el acceso al teléfono

**Severidad: Media.**

**Evidencia**

- `Assets/_Projet/Scripts/UI/PauseMenuUI.cs:289-302` — el modal solo contiene Reanudar, Guardar y
  volver al menú, (Ajustes táctiles en móvil | Pantalla completa en escritorio) y Guardar y salir.
  No existe ningún deslizador de música/SFX ni botón de silencio en todo el archivo.
- `Assets/_Projet/Scripts/UI/PauseMenuUI.cs:211-216` — el fondo del modal es un `Image` con
  `raycastTarget = true` a pantalla completa en un Canvas con `sortingOrder = 5000` (línea 175):
  mientras la pausa está abierta, ningún toque alcanza la pestaña del teléfono
  (`phoneTab`) para abrir los Ajustes de sonido del teléfono (`PhoneUIController.Apps.cs:540-554`).

**Escenario concreto:** en pausa con la radio al 85 % (A2+A4), el jugador busca bajar el volumen →
no hay control en el modal y el teléfono es inalcanzable tras el bloqueador → debe reanudar,
abrir el teléfono y volver a pausar (momento en que la radio ya avanzó).

### A4 — Volumen de Radio Elqui fijo en 0.85: sin control, sin persistencia, ajeno a los ajustes

**Severidad: Media.**

**Evidencia**

- `Assets/_Projet/Scripts/Phone/CustomRadioManager.cs:45` — `radioVolume = 0.85f` por defecto;
  `:633-637` — `SetVolume()` solo actualiza el campo y la fuente, sin `PlayerPrefs` ni archivo.
- `Assets/_Projet/Scripts/Phone/UnifiedMusicHub.cs` — 0 coincidencias de `volume`/`Volume` en todo
  el archivo: el `musica_usuario.json` (`:118`) guarda la biblioteca, no el volumen.
- Ningún llamador en producción a `CustomRadioManager.SetVolume` (solo el test
  `PhoneMusicTests.cs:90`). `Assets/_Projet/Scripts/UI/RadioUI.cs` no contiene ningún control de
  volumen (0 coincidencias). El deslizador «Música» del teléfono actúa sobre
  `AudioManager.musicSource` (`PhoneUIController.Apps.cs:634`), nunca sobre `radioSource`.

**Escenario concreto:** el jugador pone «Música: 10 %» en Ajustes del teléfono esperando silencio
casi total → la BGM baja al 10 %, pero si activa la radio suena al 85 % fijo en cada sesión
porque el valor nunca se guarda ni se puede cambiar desde la UI vigente. Al reabrir, la radio
vuelve a 0.85 aunque el resto de ajustes sí se restauren.

**Impacto:** ajuste de radio irrecuperable y contradictorio con el deslizador de «Música».

### A5 — Los seis sonidos ambientales día/noche son `null` eternos (sin clips ni resolución)

**Severidad: Media** (funcionalidad completa muerta en silencio; no hay error visible).

**Evidencia**

- `Assets/_Projet/Scenes/02_Restaurant.unity:7561-7566` — `dawnChorusClip`, `dayStartClip`,
  `noonBellsClip`, `sunsetCallClip`, `nightFallClip`, `nightDeepClip` serializados a `{fileID: 0}`.
- `Assets/_Projet/Scripts/Managers/AudioManager.cs:126-139` — `AutoResolveClips()` carga los 11 SFX
  de gameplay desde `Resources/SFX/…`, pero **no** los 6 ambientales ni el BGM (el BGM llega por
  serialización de escena, ver §3).
- Inventario en disco: `Assets/_Projet/Audio/` contiene solo `Music/cozy_restaurant_bgm.wav` y
  11 `.wav` de SFX; `Assets/_Projet/Resources/` contiene exactamente los mismos 11 SFX.
  No existe ningún archivo de amanecer/campanas/grillos en el proyecto.
- `Assets/_Projet/Scripts/Environment/DayNightVisualController.cs:670-679` dispara los 6 eventos
  a lo largo del día; `AudioManager.cs:335-372` los resuelve a esos campos siempre `null` y
  retorna sin sonar (guardas en 368). El único llamador con degradación es
  `Assets/_Projet/Scripts/Restaurant/ServiceCartFunction.cs:190-191`, que al ser `dayStartClip`
  siempre `null` reproduce en su lugar el jingle de «plato listo».

**Escenario concreto:** partida normal de un día completo en `02_Restaurant` → nunca se oyen
pájaros del amanecer, campanas de mediodía ni ambiente nocturno, pese a que el controlador los
dispara en el horario previsto. Sin telemetría ni log: la guarda `if (clip != null …)` lo silencia.

### A6 — Cambiar un volumen en el menú no marca el guardado como sucio: depende de cierres puntuales

**Severidad: Media-baja.**

**Evidencia**

- `Assets/_Projet/Scripts/Managers/AudioManager.cs:317-333` — los setters no llaman a
  `SaveManager.MarkDirty()` (definido en `SaveManager.cs:89-92`).
- `Assets/_Projet/Scripts/Save/SaveManager.cs:291-305` — el autosave (60 s) solo guarda si
  `isSaveDirty && hasStartedGame`; un cambio de volumen a solas nunca ensucia el guardado.
- Vías de volcado que sí salvan el valor en memoria: cerrar Opciones en el menú
  (`MainMenuController.cs:569-583` → `SaveGame()`), guardar/salir desde la pausa
  (`PauseMenuUI.cs:681-713`), `OnApplicationPause` (`SaveManager.cs:308-315`, incondicional) y
  `OnApplicationQuit` (`SaveManager.cs:325-343`).
- La vía del teléfono es inmune: `PlayerPrefs.Save()` inmediato (`PhoneUIController.Apps.cs:629,642`).

**Escenario concreto:** jugador nuevo (sin `PlayerPrefs` de volumen nunca escritos) arrastra el
deslizador en el menú y el proceso muere por force-kill/crash en Android sin pasar por
`OnApplicationPause`/`OnApplicationQuit` fiables → al reabrir, volumen por defecto. En uso normal
(cerrar Opciones, salir, pasar la app a segundo plano) el valor sí persiste por las vías anteriores,
por eso la severidad no es mayor. Este hueco se suma a A1 para la vía menú.

### A7 — `05_Vicuna` y `04_ShopInterior` no tienen `AudioManager` de escena: música solo por persistencia previa

**Severidad: Baja** (el flujo normal Boot→Menú→… funciona; el riesgo es de entrada directa).

**Evidencia**

- 0 coincidencias de `m_Name: AudioManager` en
  `Assets/_Projet/Scenes/05_Vicuna.unity` y en `Assets/_Projet/Scenes/04_ShopInterior.unity`,
  frente a presencia serializada en `01_MainMenu.unity:387` y `02_Restaurant.unity:7549`.
- `Assets/_Projet/Scripts/Managers/AudioManager.cs:12-32` — si el singleton no existe, el getter
  crea un `GameObject` nuevo con el componente; su `Awake()` (75-85) ejecuta `AutoResolveClips()`,
  que **no carga BGM** (126-139) → `backgroundMusic` queda `null` y `EnsureMusicPlaying()` (167)
  no hace nada.
- En el flujo normal el persistente nace en el menú (`01_MainMenu.unity:387`, mismo GUID de BGM
  que en restaurante) y sobrevive con `DontDestroyOnLoad` (`AudioManager.cs:80-81`); la radio
  igual vía `CustomRadioManager.cs:128-160,166-169` + llamadas desde
  `PhoneUIController.cs:237,258-265`.

**Escenario concreto:** abrir directamente `05_Vicuna.unity` en el editor (QA de la ciudad sin
pasar por menú/restaurante) → ciudad muda hasta que algo cree el persistente… y aun creado, sin
BGM. En build de jugador saliendo de `02_Restaurant` no se reproduce. Relacionado: `PauseMenuUI`
tampoco se crea en `04_ShopInterior` (puerta de escenas en `PauseMenuUI.cs:76` solo admite
`02_Restaurant` y `05_Vicuna`): dentro de la tienda no hay botón de pausa ni Esc de pausa.

### A8 — (Latente) BGM distinto por escena reiniciaría la pista; con radio activa campo y clip divergen

**Severidad: Baja, latente — no demostrable con los assets actuales.**

**Evidencia**

- `Assets/_Projet/Scripts/Managers/AudioManager.cs:102-106` — si el `AudioManager` duplicado de la
  escena entrante trae un `backgroundMusic` distinto del persistente, lo asigna y llama a
  `PlayMusic()`, que reinicia la pista desde el principio (184-186); el guarda de misma-pista
  (183) solo protege el caso idéntico.
- `Assets/_Projet/Scripts/Managers/AudioManager.cs:177-179` — si Radio Elqui está sonando o
  cargando, `PlayMusic()` retorna sin tocar la fuente, pero la asignación del campo (104) ya
  ocurrió: el campo apunta a la pista nueva mientras `musicSource.clip` conserva la anterior;
  `ResumeGameBGM` (volver a sonar) hace `UnPause()` sobre la anterior
  (`CustomRadioManager.cs:679-686`) y nadie reconcilia hasta un nuevo `Start`, que el persistente
  no repite.

**Por qué latente hoy:** `01_MainMenu.unity:387` y `02_Restaurant.unity:7549` comparten el mismo
GUID `39527052…` (`Assets/_Projet/Audio/Music/cozy_restaurant_bgm.wav`), `03_Prologue` trae el
campo a `null` y `05_Vicuna`/`04_ShopInterior` no traen `AudioManager`. Se activaría en cuanto
una escena asigne una pista BGM propia distinta.

### A9 — Valores por defecto de volumen inconsistentes entre vías (0.8 vs 1.0)

**Severidad: Baja.**

**Evidencia:** `SaveData.cs:393-394` define `musicVolume = 1f` y `sfxVolume = 1f`;
`AudioManager.cs:151,155` usa por defecto `PlayerPrefs.GetFloat(…, 1f)`;
`PhoneUIController.Apps.cs:598,613,607,622` usa 0.8 como defecto y como último recurso.
**Escenario:** instalación recién hecha sin `AudioManager` vivo aún (p. ej. Ajustes del teléfono
consultados antes de crear el persistente) puede mostrar 80 % mientras la fuente suena al 100 %
cuando el `AudioManager` de escena aplica el 1.0 de `SaveData`. Discrepancia cosmética al mostrar
el deslizador, sin pérdida de datos.

### A10 — `PlayLevelUp()` como sonido genérico de éxito, sin protección anti-doble

**Severidad: Baja** (uso semántico incorrecto; el doble disparo **no** está demostrado).

**Evidencia**

- `Assets/_Projet/Scripts/UI/NPCConversationDialogueUI.cs:430` — al aceptar una misión suena el
  jingle de subida de nivel; `Assets/_Projet/Scripts/UI/MiracleHUDButton.cs:162` — al activar un
  milagro, lo mismo (sin `AddExperience` en `MiracleManager.cs`, por lo que no hay evento de nivel
  simultáneo que duplique).
- `Assets/_Projet/Scripts/Managers/QuestManager.cs:592` (`AcceptArcQuest`) no concede XP; la
  concesión está en el flujo de completar (`:1340-1341`), que no pasa por ese botón. Por tanto el
  evento `OnLevelUp` (`AudioManager.cs:240`, `PlaySFX` directo) no coincide en el mismo frame.
- `AudioManager.cs:271-274` — `PlayLevelUp()` no tiene ninguna guarda de dedupe, a diferencia de
  `PlayCoin()` (261-269) y `PlayButtonClick()` (254-259): si en el futuro un llamador directo
  concede XP y sube de nivel en el mismo frame, habría doble jingle.

---

## 2. Matriz por escena (puntos pedidos en el encargo)

| Escena | ¿`AudioManager` de escena? | ¿Música al entrar? | ¿Riesgo de duplicidad? | ¿Pausa con audio? | ¿Volumen restaurable? |
|---|---|---|---|---|---|
| `02_Restaurant` | Sí (`02_Restaurant.unity:7547-7566`) | Sí: persistente DDOL o el de escena si es la primera (mismo BGM) | No: duplicado destruido en `Awake` (`AudioManager.cs:86-117`), fuentes de escena sin clip (`:7348-7353,7448-7450`) | Sí suena en pausa (A2) | Sí, con la salvedad A1/A6 según la vía |
| `05_Vicuna` | No | Solo si el persistente ya existe (flujo normal: sí, continúa sin corte) | No hay segunda fuente posible en escena | Sí suena en pausa (A2) | Igual que arriba; crear persistente desde cero dejaría BGM `null` (A7) |
| `04_ShopInterior` | No | Igual: solo persistente previo | No | **No hay menú de pausa en esta escena** (`PauseMenuUI.cs:76`) | Igual que arriba (teléfono disponible) |

Radio Elqui en las tres: host `DontDestroyOnLoad` creado por `EnsurePersistentInstance()`
(`CustomRadioManager.cs:128-160`) desde `PhoneUIController.cs:237,258-265`; al cambiar de escena
el host sobrevive y la reproducción no se duplica (duplicados destruidos por componente en
`CustomRadioManager.cs:164`). Al activarse pausa la BGM del juego con `Pause()` y al desactivarse
reanuda con `UnPause()` conservando la posición (`CustomRadioManager.cs:669-686`) — correcto.

---

## 3. Verificado correcto / descartado (con evidencia)

1. **Sin doble suscripción del `AudioManager`.** Registro guardado por `eventsRegistered`
   (`AudioManager.cs:211-235`); `OnDestroy` desuscribe y limpia el singleton (`:120-124`). La
   instancia duplicada de escena se destruye en `Awake`, antes de que su `Start` pueda registrar
   eventos (`:108-117`). Coincide con la regresión previa
   `D20_07_AudioManager_OnDestroy_CleansSingletonAndEventSubscriptions` (Passed en
   `Reports/L4_12/pass63/editmode.xml`, ejecución anterior a esta auditoría; aquí no se ejecutó Unity).
2. **Monedas: sin eco doble en el mismo frame.** `PlayCoin()` ignora llamadas repetidas dentro del
   mismo frame (`AudioManager.cs:261-269`). Los flujos que combinan cambio de saldo (evento
   `OnCoinsChanged` → `HandleCoinsChangedSFX`, `:237`) y llamada directa (p. ej.
   `MarketUI.cs:465,489` tras `SpendCoins`, `PhoneUIController.cs:2322,2535`,
   `CustomerController.cs:2420`, `TouchInputManager.cs:714`) emiten ambos en el mismo frame, así
   que el segundo queda suprimido. No se encontró ningún flujo que separe ambos en dos frames.
3. **Clics de UI: dedupe de 50 ms** en `PlayButtonClick()` (`AudioManager.cs:254-259`). El toggle de
   construcción suena una sola vez por evento (`BuildManager.cs:273` → `AudioManager.cs:242`) y su
   botón del HUD no añade clic propio (`HUDController.cs:823`). `JuicyButton` solo se usa en el
   menú principal, donde se desactiva su sonido precisamente para evitar el doble
   (`MainMenuController.cs:72`; `JuicyButton.cs:21,181-186`).
4. **Cocina: vía única.** `CookingStation.cs:309` es el único emisor de `OnCookingStarted` y la
   estación no reproduce sonido por su cuenta; el handler despacha microondas/horno/sartén en una
   sola llamada (`AudioManager.cs:241,291-309`). `PlayCooking()`/`PlayCookingForStation()` no
   tienen otros llamadores en producción.
5. **Siembra: sonido único.** `CropSelectionUI.cs:449-450` siembra y suena `PlayHarvest()` una vez;
   `Plant` no emite `OnCropHarvested`, así que no hay eco. (Nota semántica menor: se siembra con el
   sonido de cosecha; no afecta a la corrección del disparo.)
6. **Los 11 SFX de gameplay existen y se resuelven.** Archivos presentes en
   `Assets/_Projet/Resources/SFX/` y en `Assets/_Projet/Audio/SFX/` ∈
   {coin_clink, cooking_sizzle, crop_harvest, dish_ready, level_up, button_click, door_open,
   door_close, touch_pop, microwave_hum, oven_flame}; `AutoResolveClips()` los carga si la escena
   los deja a `null` (`AudioManager.cs:128-138`; en `02_Restaurant` puerta/touch/microondas/horno
   vienen a `null` en `:7556-7560` y quedan cubiertos por esa vía). Regresión previa
   `T02_AudioManager_AutoResolvesAll11SFXClipsFromResources` = Passed en los XML citados.
7. **BGM sin reinicio entre escenas en el contenido actual.** Mismo GUID en menú y restaurante
   (§A8) y guarda de misma-pista en reproducción (`AudioManager.cs:183`); las fuentes de las
   escenas no traen clip asignado (`02_Restaurant.unity:7351,7448`), así que ni siquiera hay un
   arranque fugaz duplicado antes de destruirse en `Awake`.
8. **Sin carrera de carga save-vs-audio en el arranque normal.** `SaveManager` carga en `Awake`
   (`SaveManager.cs:151-185`), antes de cualquier `Start`; cuando `AudioManager.Start()` lee
   `CurrentSave` (143-147) el dato ya está hidratado. La persistencia de volúmenes en `SaveData`
   es real (`SaveData.cs:393-394` serializados); el problema de A1 es de precedencia, no de carga.
9. **Silencio total sí es alcanzable** poniendo los deslizadores a 0: se aplican tal cual a
   `musicSource.volume`/`sfxSource.volume` sin suelo mínimo (`AudioManager.cs:317-333`); no se usa
   `AudioListener.volume` en producción (solo en un `.bak` inerte) y no hay ningún `mute` forzado
   sobre las fuentes del juego. Las guardas de clip `null` (`PlaySFX`, `:246-250`) degradan a
   silencio sin excepciones.
10. **Restricción Radio Elqui cumplida en la vía activa.** `musica_usuario.json` aparte
    (`UnifiedMusicHub.cs:118`), sin campos de radio en `SaveData` más allá de titulares
    (`SaveData.cs:506-517`). El segundo `CustomRadioManager` en `Scripts/Narrative/` (con
    persistencia legacy en `SaveData`, `:782-793`) no tiene ninguna instanciación en producción
    (sin escenas ni `AddComponent` fuera de tests del hub telefónico): código muerto latente,
    sin impacto demostrable hoy. Los `.bak` de esta auditoría (`*.cs.radioelqui.bak`) no compilan.

## 4. Conclusión

El transporte de audio (singleton persistente, dedupes, ducking de la radio, resolución de SFX) está
bien blindado contra duplicidades y cortes entre `02_Restaurant`, `05_Vicuna` y
`04_ShopInterior`. Los problemas reales están en la **capa de ajustes**: doble fuente de verdad de
volumen con precedencia que revierte lo hecho en el menú (A1), una pausa que no toca el audio y
deja a la radio avanzar como si nada (A2–A3), un volumen de radio inalcanzable e impersistente
(A4) y seis sonidos ambientales que nunca existieron como archivos (A5). Prioridad de corrección
sugerida: A1 → A2/A3 → A4 → A5, dejando A7–A10 como endurecimiento menor.
