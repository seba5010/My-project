# Auditoría de Sonidos Faltantes (`02_Restaurant` y `03_Prologue`) — Villa del Chef

**Fecha:** 2026-12-24  
**Tipo:** Auditoría de solo lectura (sin cambios en código, escenas, prefabs ni assets)  
**Referencia previa:** [FIX_RUTAS_RESOURCES.md](file:///D:/escritorio/juego%20creado/My%20project/Reports/L4_12/AGY/FIX_RUTAS_RESOURCES.md)  
**Ámbito:** Todos los eventos de audio que el código intenta reproducir en `02_Restaurant.unity` y `03_Prologue.unity` (`AudioManager`, `PlayCoin`, `PlayServiceSfx`, `PlayAmbientEvent`, música de fondo, Radio Elqui por defecto, `CookingStation`, `DoorController`, clics de UI y milagros).

---

## 1. Inventario de clips de audio existentes en el proyecto

Actualmente existen **12 clips únicos** (23 archivos `.wav` en total: 1 música en `Assets/_Projet/Audio/Music/` y 11 SFX duplicados entre `Assets/_Projet/Audio/SFX/` y `Assets/_Projet/Resources/SFX/`):

| Clip | Ruta en `Audio/` (GUID) | Ruta en `Resources/` (GUID) |
|---|---|---|
| `cozy_restaurant_bgm.wav` | `Assets/_Projet/Audio/Music/cozy_restaurant_bgm.wav` (`395270520828db64796c9df053a306b0`) | **No existe** en `Resources/Music/` |
| `button_click.wav` | `Assets/_Projet/Audio/SFX/button_click.wav` (`836307cdb7109b24b88de168ef6de7c5`) | `Assets/_Projet/Resources/SFX/button_click.wav` (`6f42d50cf26e449ba452acb7e723d182`) |
| `coin_clink.wav` | `Assets/_Projet/Audio/SFX/coin_clink.wav` (`e692a6e6f988f214a896c90afd6a557e`) | `Assets/_Projet/Resources/SFX/coin_clink.wav` (`22bf9f529b194960b8944d7ba963f6b9`) |
| `cooking_sizzle.wav` | `Assets/_Projet/Audio/SFX/cooking_sizzle.wav` (`34a015d9e624e5c4488c18a31c077d4b`) | `Assets/_Projet/Resources/SFX/cooking_sizzle.wav` (`aa170e72174548b6ab37fcb4570f6962`) |
| `crop_harvest.wav` | `Assets/_Projet/Audio/SFX/crop_harvest.wav` (`d1011317319c54145bb99f709ae23b33`) | `Assets/_Projet/Resources/SFX/crop_harvest.wav` (`5fbd9cc459ed4fa2a8ab927c98ef59b2`) |
| `dish_ready.wav` | `Assets/_Projet/Audio/SFX/dish_ready.wav` (`5d7f40d94a746b24d8a2b6ec5484fd17`) | `Assets/_Projet/Resources/SFX/dish_ready.wav` (`187301c78f5a4158addc49e6acb07a40`) |
| `door_close.wav` | `Assets/_Projet/Audio/SFX/door_close.wav` (`c288a6d8820d42deb3306b8a106fe560`) | `Assets/_Projet/Resources/SFX/door_close.wav` (`930ae7a53e334594b9f5bfe36c686619`) |
| `door_open.wav` | `Assets/_Projet/Audio/SFX/door_open.wav` (`d79c1708281a4bc0bd20eb9858325212`) | `Assets/_Projet/Resources/SFX/door_open.wav` (`ee5a383d596f40b1891589dd68420718`) |
| `level_up.wav` | `Assets/_Projet/Audio/SFX/level_up.wav` (`fc788f2d3697aa24aae9d09c4267ba59`) | `Assets/_Projet/Resources/SFX/level_up.wav` (`4f69f3eb741d4ed5889a0a9f4846ef47`) |
| `microwave_hum.wav` | `Assets/_Projet/Audio/SFX/microwave_hum.wav` (`a81204b689034e31899e6912fbcd8811`) | `Assets/_Projet/Resources/SFX/microwave_hum.wav` (`467855487b0f4d879285aa4964eb27ca`) |
| `oven_flame.wav` | `Assets/_Projet/Audio/SFX/oven_flame.wav` (`b91204c789034e31899e6912fbcd9922`) | `Assets/_Projet/Resources/SFX/oven_flame.wav` (`fa4853be1a3c40a4ae1ae743265d9c92`) |
| `touch_pop.wav` | `Assets/_Projet/Audio/SFX/touch_pop.wav` (`c01204d889034e31899e6912fbcd0033`) | `Assets/_Projet/Resources/SFX/touch_pop.wav` (`81d181cb96164b4fa0197c287ade5cda`) |

---

## 2. Detalle completo por evento de sonido (`02_Restaurant` y `03_Prologue`)

### 2.1 Música de fondo y Radio Elqui

| Evento / Canal | Origen en código | Estado hoy | Cómo resuelve / Diagnóstico | Reemplazo posible |
|---|---|---|---|---|
| **Música de fondo (`backgroundMusic`)** | `AudioManager.EnsureMusicPlaying()` / `PlayMusic()` (`AudioManager.cs:408-431`), `PrologueVisualController.cs:75` | **SUENA** | En `02_Restaurant.unity:7549` y `03_Prologue.unity:2537` está asignado por GUID (`395270520828db64796c9df053a306b0` → `cozy_restaurant_bgm.wav`). *Nota:* `Resources.Load("Music/cozy_restaurant_bgm")` en `AudioManager.cs:337` devuelve `null` porque falta en `Resources/Music/`, lo que solo afectaría si se creara un `AudioManager` dinámico en build sin escena. | Ya suena |
| **Radio Elqui por defecto** | `CustomRadioManager.cs`, `UnifiedMusicHub.cs` | **EN SILENCIO** | No incluye ninguna pista de audio embebida por defecto ni carpeta pre-cargada. Al abrir sin internet y sin archivos del jugador en `persistentDataPath/RadioLocal`, la cola y playlist están vacías. | Sin archivo propio (diseñado para música local del usuario o streaming online; opcionalmente `cozy_restaurant_bgm.wav` si se quisiera una pista de demostración) |
| **Estática de Radio Local (`radio_static`)** | `RadioUI.OnListenClicked()` → `GetRadioStaticClip()` (`RadioUI.cs:219, 237-238`) | **SUENA (con fallback)** | `Resources.Load<AudioClip>("Audio/SFX/radio_static")` devuelve `null` (no existe), pero la línea 238 hace fallback inmediato a `AudioManager.Instance.buttonClickSFX` (`button_click.wav`). | Ya suena vía `button_click.wav` (si se quiere sonido de estática real, requiere clip nuevo) |

### 2.2 SFX principales de Gameplay, Cocina, Puertas y UI

| Evento | Origen en código | Estado hoy | Cómo resuelve / Diagnóstico | Reemplazo posible |
|---|---|---|---|---|
| **Clics de UI / Botones (`PlayButtonClick`)** | `PrologueController.cs:779`, `JuicyButton.cs:185`, `MainMenuController.cs`, `PhoneUIController.Milagros.cs:250`, `PhoneUIController.Missions.cs:691`, `CropSelectionUI.cs:289`, `MerchantStall.cs:45`, `RestaurantExitDoorTrigger.cs:160`, `VendorBuilding.cs:81`, `FastTravelStop.cs:129`, `AudioManager.HandleBuildModeToggledSFX` | **SUENA** | `02_Restaurant.unity:7555` asignado por GUID (`836307cdb7109b24b88de168ef6de7c5`); en `03_Prologue` resuelve en `AutoResolveClips()` vía `Resources/SFX/button_click.wav`. | Ya suena |
| **Monedas / Cobros (`PlayCoin`)** | `AudioManager.HandleCoinsChangedSFX` (`EconomyManager.cs`), `BuildManager.cs:1356`, `CustomerController.cs:2903`, `TouchInputManager.cs:732`, `FrenzyManager.cs:160`, `MarketUI.cs:488,513`, `PhoneUIController.cs:2424,2640`, `QuestHUDTrackerUI.cs:617`, `Table.cs:116`, `FastTravelStop.cs:214`, `MoteCartVendor.cs:54` | **SUENA** | `02_Restaurant.unity:7550` asignado por GUID (`e692a6e6f988f214a896c90afd6a557e`); en `03_Prologue` vía `Resources/SFX/coin_clink.wav`. | Ya suena |
| **Cosecha de cultivos (`PlayHarvest`)** | `AudioManager.HandleCropHarvestedSFX` ← `CropPlot.cs:330` | **SUENA** | `02_Restaurant.unity:7552` asignado por GUID (`d1011317319c54145bb99f709ae23b33`); en `03_Prologue` vía `Resources/SFX/crop_harvest.wav`. | Ya suena |
| **Plato listo (`PlayDishReady`)** | `AudioManager.HandleDishReadySFX` ← `CookingStation.cs:410`, `DeliveryCounter.cs:400`; y `ServiceCartFunction.cs:191` | **SUENA** | `02_Restaurant.unity:7553` asignado por GUID (`5d7f40d94a746b24d8a2b6ec5484fd17`); en `03_Prologue` vía `Resources/SFX/dish_ready.wav`. | Ya suena |
| **Subida de nivel / Expansión / Frenesí / Diálogo (`PlayLevelUp`)** | `AudioManager.HandleLevelUpSFX` ← `ProgressionManager.cs:170`; `ExpansionManager.cs:215`, `FrenzyManager.cs:161`, `TutorialManager.cs:535`, `FrenzyUI.cs:415`, `MiracleHUDButton.cs:220`, `NPCConversationDialogueUI.cs:473` | **SUENA** | `02_Restaurant.unity:7554` asignado por GUID (`fc788f2d3697aa24aae9d09c4267ba59`); en `03_Prologue` vía `Resources/SFX/level_up.wav`. | Ya suena |
| **Cocción estándar (`CookingStation` → `PlayCookingForStation`)** | `CookingStation.cs:336` (`GameEvents.TriggerCookingStarted`) → `AudioManager.cs:625` | **SUENA** | `02_Restaurant.unity:7551` asignado por GUID (`34a015d9e624e5c4488c18a31c077d4b`); en `03_Prologue` vía `Resources/SFX/cooking_sizzle.wav`. | Ya suena |
| **Cocción en Microondas (`PlayCookingForStation` / `PlayMicrowave`)** | `AudioManager.cs:631` cuando el ID contiene `"microondas"` | **SUENA** | `02_Restaurant.unity` tiene `microwaveHumSFX: {fileID: 0}`, pero `AutoResolveClips()` (`AudioManager.cs:319`) lo carga desde `Resources/SFX/microwave_hum.wav`. | Ya suena |
| **Cocción en Horno (`PlayCookingForStation` / `PlayOven`)** | `AudioManager.cs:636` cuando el ID contiene `"horno"` | **SUENA** | `02_Restaurant.unity` tiene `ovenFlameSFX: {fileID: 0}`, pero `AutoResolveClips()` (`AudioManager.cs:320`) lo carga desde `Resources/SFX/oven_flame.wav`. | Ya suena |
| **Puerta abrir (`PlayDoorOpen`)** | `DoorController.cs:284` | **SUENA** | `02_Restaurant.unity:2499,27923` asigna `sfxDoorOpen` en `DoorController`, y `AudioManager.AutoResolveClips()` (`AudioManager.cs:313`) carga `Resources/SFX/door_open.wav`. | Ya suena |
| **Puerta cerrar (`PlayDoorClose`)** | `DoorController.cs:302` | **SUENA** | `02_Restaurant.unity:2500,27924` asigna `sfxDoorClose` en `DoorController`, y `AudioManager.AutoResolveClips()` (`AudioManager.cs:314`) carga `Resources/SFX/door_close.wav`. | Ya suena |
| **Toque en objetos / Plantas / Especiero / Basurero (`PlayTouchPop`)** | `WorldObjectJuice.cs:145` (`CropPlot.cs:261`), `PlantWateringFunction.cs:81`, `SpiceShelfFunction.cs:48`, `WasteBinFunction.cs:42` | **SUENA** | `02_Restaurant.unity` tiene `touchPopSFX: {fileID: 0}`, pero `AutoResolveClips()` (`AudioManager.cs:315`) lo carga desde `Resources/SFX/touch_pop.wav`. | Ya suena |

### 2.3 Eventos de Servicio (`PlayServiceSfx(ServiceSfx)` en `AudioManager.cs`)

Todos los campos `sfx*` en `02_Restaurant.unity:7568-7577` están en `{fileID: 0}` y `AudioManager.GetCachedServiceSfxResource()` (`AudioManager.cs:739`) busca `Resources.Load<AudioClip>("Audio/SFX/sfx_...")`. La carpeta `Resources/Audio/SFX/` y estos 10 clips **no existen** en el proyecto:

| Evento (`ServiceSfx`) | Ruta buscada en `Resources` | Dónde se dispara | Estado hoy | Reemplazo posible en el proyecto |
|---|---|---|---|---|
| `CustomerArrived` | `Audio/SFX/sfx_customer_arrived` | `CustomerManager.cs:671, 902` → `GameEvents.OnCustomerArrived` | **EN SILENCIO** | `door_open.wav` (entrada de cliente) o `touch_pop.wav` |
| `CustomerSeated` | `Audio/SFX/sfx_customer_seated` | `CustomerController.cs:1598` | **EN SILENCIO** | `touch_pop.wav` (sonido corto y suave) |
| `DishBurnt` | `Audio/SFX/sfx_dish_burnt` | `CookingStation.cs:459` → `GameEvents.OnDishBurnt` | **EN SILENCIO** | `oven_flame.wav` o `cooking_sizzle.wav` (solo aproximación de fuego; no existe alarma negativa real) |
| `DishServed` | `Audio/SFX/sfx_dish_served` | `KitchenActor.cs:341`, `CustomerController.cs:270`, `WorkerController.cs:1224` → `GameEvents.OnDishDelivered` | **EN SILENCIO** | `dish_ready.wav` o `touch_pop.wav` |
| `TipReceived` | `Audio/SFX/sfx_tip_received` | `CustomerController.cs:2219` → `GameEvents.OnCustomerServed(..., true)` | **EN SILENCIO** | `coin_clink.wav` *(nota: cuando cambian las monedas en el mismo frame, `OnCoinsChanged` ya dispara `PlayCoin()`, con debounce por frame)* |
| `CustomerLeftHappy` | `Audio/SFX/sfx_customer_left_happy` | `CustomerController.cs:2219` → `GameEvents.OnCustomerServed(..., true)` | **EN SILENCIO** | `level_up.wav` (feedback positivo) o `door_close.wav` |
| `CustomerLeftAngry` | `Audio/SFX/sfx_customer_left_angry` | `CustomerController.cs:1898` → `GameEvents.OnCustomerServed(..., false)` | **EN SILENCIO** | **Sin reemplazo adecuado** (no hay ningún SFX de enojo/negativo en el proyecto) |
| `ParcelArrived` | `Audio/SFX/sfx_parcel_arrived` | `PhoneShopService.cs:648` → `GameEvents.OnPhoneShopParcelClaimed` | **EN SILENCIO** | `door_open.wav` o `dish_ready.wav` |
| `RestaurantOpened` | `Audio/SFX/sfx_restaurant_opened` | `RestaurantOperatingManager.cs:147` | **EN SILENCIO** | `door_open.wav` o `level_up.wav` |
| `RestaurantClosed` | `Audio/SFX/sfx_restaurant_closed` | `RestaurantOperatingManager.cs:164` | **EN SILENCIO** | `door_close.wav` |

### 2.4 Eventos Ambientales Día/Noche (`PlayAmbientEvent` en `AudioManager.cs`)

Los 6 campos en `02_Restaurant.unity:7562-7567` están en `{fileID: 0}` y `AudioManager.AutoResolveClips()` (`AudioManager.cs:326-331`) busca `Resources.Load<AudioClip>("SFX/...")`. Ninguno de los 6 clips existe en el proyecto:

| Evento (`PlayAmbientEvent`) | Ruta buscada en `Resources` | Dónde se dispara | Estado hoy | Reemplazo posible en el proyecto |
|---|---|---|---|---|
| `DawnChorus` (06:00) | `SFX/dawn_chorus` | `DayNightVisualController.cs:737` | **EN SILENCIO** | Sin archivo (no hay cantos de aves) |
| `DayStart` (08:00) | `SFX/day_start` | `DayNightVisualController.cs:738` *(y chequeado en `ServiceCartFunction.cs:190`, que cae a `PlayDishReady()`)* | **EN SILENCIO** en ciclo día/noche *(en `ServiceCartFunction` sí suena `dish_ready.wav`)* | Sin archivo (o `dish_ready.wav` si se quisiera una campanita) |
| `NoonBells` (12:00) | `SFX/noon_bells` | `DayNightVisualController.cs:739` | **EN SILENCIO** | Sin archivo (o `dish_ready.wav` como campanilla simple, aunque no es campana de reloj) |
| `SunsetCall` (18:00) | `SFX/sunset_call` | `DayNightVisualController.cs:740` | **EN SILENCIO** | Sin archivo |
| `NightFall` (20:30) | `SFX/night_fall` | `DayNightVisualController.cs:741` | **EN SILENCIO** | Sin archivo (no hay grillos/búho) |
| `NightDeep` (23:30) | `SFX/night_deep` | `DayNightVisualController.cs:742` | **EN SILENCIO** | Sin archivo |

### 2.5 Otros eventos de audio en `02_Restaurant` / `03_Prologue`

| Evento | Origen en código | Estado hoy | Diagnóstico | Reemplazo posible |
|---|---|---|---|---|
| **Activación de Milagro (`miracle.activationSFX`)** | `MiracleManager.cs:229` (`PlaySFX(miracle.activationSFX)`) | **EN SILENCIO** en `MiracleManager` | Los 8 `MiracleSO` en `Assets/_Projet/Resources/Miracles/*.asset` tienen `activationSFX: {fileID: 0}`. *(Nota: al activar desde el botón del HUD, `MiracleHUDButton.cs:220` sí llama a `PlayLevelUp()`, así que el usuario escucha `level_up.wav` por esa vía).* | `level_up.wav` |

---

## 3. Resumen en tres listas

### A) Suena hoy (12 eventos / canales)
1. **Música de fondo (`AudioManager.backgroundMusic`)** — `cozy_restaurant_bgm.wav` asignado por GUID en `02_Restaurant.unity` y `03_Prologue.unity` *(pendiente copiar a `Resources/Music/` solo si se requiere fallback sin escena)*.
2. **UI Clicks / Botones (`PlayButtonClick`, `HandleBuildModeToggledSFX`)** — `button_click.wav`.
3. **Estática de Radio Local (`RadioUI.GetRadioStaticClip`)** — suena mediante fallback a `button_click.wav`.
4. **Monedas / Cobros (`PlayCoin`)** — `coin_clink.wav`.
5. **Cosecha de cultivos (`PlayHarvest`)** — `crop_harvest.wav`.
6. **Plato listo (`PlayDishReady`)** — `dish_ready.wav`.
7. **Subida de nivel / Expansión / Frenesí / Milagro HUD (`PlayLevelUp`)** — `level_up.wav`.
8. **Cocción estándar (`CookingStation` → `PlayCookingForStation`)** — `cooking_sizzle.wav`.
9. **Cocción en Microondas (`PlayCookingForStation` / `PlayMicrowave`)** — `microwave_hum.wav` (vía `Resources/SFX/`).
10. **Cocción en Horno (`PlayCookingForStation` / `PlayOven`)** — `oven_flame.wav` (vía `Resources/SFX/`).
11. **Puertas abrir / cerrar (`DoorController` → `PlayDoorOpen` / `PlayDoorClose`)** — `door_open.wav` y `door_close.wav`.
12. **Toque en objetos / Plantas / Especiero / Basurero (`PlayTouchPop`)** — `touch_pop.wav` (vía `Resources/SFX/`).

### B) En silencio con reemplazo posible (10 eventos)
1. `ServiceSfx.CustomerArrived` (`sfx_customer_arrived`) → reutilizable: `door_open.wav` o `touch_pop.wav`.
2. `ServiceSfx.CustomerSeated` (`sfx_customer_seated`) → reutilizable: `touch_pop.wav`.
3. `ServiceSfx.DishBurnt` (`sfx_dish_burnt`) → aproximación parcial: `oven_flame.wav` o `cooking_sizzle.wav` *(no hay alarma negativa real)*.
4. `ServiceSfx.DishServed` (`sfx_dish_served`) → reutilizable: `dish_ready.wav` o `touch_pop.wav`.
5. `ServiceSfx.TipReceived` (`sfx_tip_received`) → reutilizable: `coin_clink.wav`.
6. `ServiceSfx.CustomerLeftHappy` (`sfx_customer_left_happy`) → reutilizable: `level_up.wav` o `door_close.wav`.
7. `ServiceSfx.ParcelArrived` (`sfx_parcel_arrived`) → reutilizable: `door_open.wav` o `dish_ready.wav`.
8. `ServiceSfx.RestaurantOpened` (`sfx_restaurant_opened`) → reutilizable: `door_open.wav` o `level_up.wav`.
9. `ServiceSfx.RestaurantClosed` (`sfx_restaurant_closed`) → reutilizable: `door_close.wav`.
10. `MiracleManager.cs:229` (`miracle.activationSFX` en los 8 `MiracleSO`) → reutilizable: `level_up.wav` *(que ya usa `MiracleHUDButton.cs:220`)*.

### C) En silencio sin archivo (8 eventos)
1. **Radio Elqui por defecto (`CustomRadioManager` / `UnifiedMusicHub`)** — sin pista local incluida por defecto (requiere música del usuario o streaming online).
2. `ServiceSfx.CustomerLeftAngry` (`sfx_customer_left_angry`) — no existe ningún SFX de enojo o feedback negativo.
3. `PlayAmbientEvent("DawnChorus")` (`SFX/dawn_chorus`) — no hay canto de pájaros.
4. `PlayAmbientEvent("DayStart")` (`SFX/day_start`) — no hay sonido de inicio de día en ambiente.
5. `PlayAmbientEvent("NoonBells")` (`SFX/noon_bells`) — no hay campanas de mediodía.
6. `PlayAmbientEvent("SunsetCall")` (`SFX/sunset_call`) — no hay ambiente de atardecer.
7. `PlayAmbientEvent("NightFall")` (`SFX/night_fall`) — no hay grillos ni búho.
8. `PlayAmbientEvent("NightDeep")` (`SFX/night_deep`) — no hay ambiente nocturno.
