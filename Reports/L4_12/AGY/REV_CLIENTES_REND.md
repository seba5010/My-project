# REV_CLIENTES_REND — Revisión de la corrección de clientes, arranque y ayudante

**Fecha:** 2026-12-22
**Tipo:** Revisión de **solo lectura**. No se editó ningún archivo de código, escena, arte ni datos.
**Estado de ejecución:** Unity **NO** ejecutado en esta sesión (revisión estática). Las conclusiones sobre pruebas son de compilación/lógica, no de ejecución.
**Documento revisado:** `Reports/L4_12/AGY/FIX_CLIENTES_REND.md`
**Archivos revisados:** `Assets/_Projet/Scripts/Customers/CustomerController.cs`, `Assets/_Projet/Scripts/Managers/CustomerManager.cs`, `Assets/_Projet/Scripts/Core/RestaurantBootstrap.cs`, `Assets/_Projet/Scripts/UI/HelperIntroDialogUI.cs`, más consumidores (`StaffMenuUI.cs`, `Chapter04_HelperFriend.cs`) y las pruebas EditMode de `Assets/_Projet/Scripts/Core/Editor/`.

---

## Resumen ejecutivo

| # | Hallazgo | Ubicación | Veredicto |
|---|---|---|---|
| 1 | El ancla de la burbuja no se recalcula cuando se **activa la barra de paciencia** (la barra no forma parte de la clave de caché) | `CustomerController.cs:670-679`, `1557-1559`, `1618-1620`, `918-930` | **Bug real** (introducido por la caché) |
| 2 | `recipeNameText` puede quedar sin posición/escala durante toda la ventana `WaitingForOrderTaking` ("¡Tomar Pedido!") | `CustomerController.cs:670-679`, `903`, `995`, `1525` | **Bug real** (introducido por la caché) |
| 3 | `_cachedDepthSortingOrder` no se invalida en `UpdateSeatedSortingOrder` ni en el pool | `CustomerController.cs:2795-2800`, `2989-3018` | **Bug menor** (1 frame o más con orden incorrecto) |
| 4 | `HandleOperatingStateChanged` detiene `restoreRoutine` sin limpiar `IsRestoringWaitingDiners` ni garantizar el reinicio | `CustomerManager.cs:285-299` | **Riesgo real** (comensales sin restaurar si Unity no ejecuta el `finally`) |
| 5 | El retorno temprano de `Update()` ¿impide abrir/generar clientes? | `CustomerManager.cs:268-283` | **No**: no bloquea apertura ni spawning (verificado) |
| 6 | Caché de relleno/color/contador de paciencia | `CustomerController.cs:355-357`, `370-408` | **Correcto** en lo esencial (con matices de 1 frame) |
| 7 | Relevo voluntario de ayudante desde `StaffMenuUI` | `StaffMenuUI.cs:404`, `HelperIntroDialogUI.cs:518-553` | **Sigue funcionando** (verificado) |
| 8 | Reutilización de búsquedas en `RestaurantBootstrap` | `RestaurantBootstrap.cs:1308-1391` | **Correcto**, sin cambio de comportamiento |

---

## 1. `CustomerController` — caché de presentación de la burbuja

### 1.1 BUG REAL: activar la barra de paciencia no reposiciona la burbuja

**Evidencia:**
- La clave de caché solo mira sprite de personaje, sprite de icono, pose sentada, estado, diálogo, escala y posición X/Y (`CustomerController.cs:670-679`).
- El ancla vertical de la burbuja **sí depende de qué hijos están activos**: `baseWorldAnchor.y = ... + OrderBubbleHeadPadding + GetBubbleBottomOffset()` (`CustomerController.cs:787` y `:792`), y `GetBubbleBottomOffset()` descarta los renderers inactivos (`CustomerController.cs:918-930`, en concreto `:926`).
- En el flujo normal, el último layout con la barra **inactiva** ocurre en `RefreshOrderBubblePresentation()` (`CustomerController.cs:1557`) y la barra se activa **después**: `patienceBar.SetActive(true)` (`CustomerController.cs:1559`). Lo mismo en la restauración de partida: `RefreshOrderBubblePresentation()` (`:1618`) y después `patienceBar.SetActive(true)` (`:1620`).
- Como `currentState` ya es `WaitingForFood` durante ese layout, el siguiente `Update()` no ve ningún cambio en la clave: el comensal está sentado con el frame `Sit` retenido (`holdLastFrame`, animator desactivado: `CharacterExtendedAnimationPlayer.cs:35-51` y `:106-112`), la posición no cambia y el icono tampoco.

**Escenario concreto:** jugador en el restaurante, un comensal pide su plato y entra en `WaitingForFood`. La barra de paciencia se muestra, pero la nube queda anclada como si la barra no existiera. La barra cuelga por debajo de la nube consumiendo el margen de seguridad previsto sobre la cabeza (puede llegar a tocarla), y así permanece hasta que ocurra otro cambio de clave (primer diálogo, servir el plato, etc.).

**Corrección sugerida (para quien edite):** incluir en `needsFullLayout` un valor cacheado de `patienceBar != null && patienceBar.activeSelf` (o llamar a `RefreshOrderBubblePresentation()` después de activar la barra, o activar la barra antes del `Refresh`).

### 1.2 BUG REAL: texto "¡Tomar Pedido!" sin layout

**Evidencia:**
- `LayoutBubbleTexts` solo posiciona/escala `recipeNameText` si `shouldShow` es verdadero en el momento del layout: `bool shouldShow = recipeNameVisibleInBubble && !isDialogueActive;` (`CustomerController.cs:903`).
- `recipeNameVisibleInBubble` **no** forma parte de la clave de caché (`CustomerController.cs:670-679`).
- `RefreshOrderBubblePresentation()` hace **primero** el layout (`CustomerController.cs:719`) y **después** actualiza texto y visibilidad (`CustomerController.cs:732` → `UpdateBubbleContentVisibility()` en `:987-997`, que activa el texto en `:995`).

**Escenario concreto:** al pasar a `WaitingForOrderTaking` (`CustomerController.cs:1523-1526`) el layout corre con `recipeNameVisibleInBubble == false`, y acto seguido el texto se vuelve visible con "¡Tomar Pedido!". Su transform sigue con los valores por defecto de `EnsureBubbleText`: `localPosition = (0, 2.80, 0)` y escala 1 (`CustomerController.cs:600-605`), mientras la burbuja está escalada a una fracción (típicamente ≈0.3-0.5), de modo que el texto queda muy por encima de la nube y con una escala varias veces mayor que la prevista (la que aplica `LayoutBubbleTexts` como inversa de la escala de la burbuja) durante toda la espera de toma de comanda (hasta 25 s, `CustomerController.cs:1528-1535`), hasta que otro cambio de la clave (un diálogo, servir el plato, etc.) fuerce un layout completo. Antes de la caché, el `Update()` siguiente lo recolocaba en un frame.

**Corrección sugerida:** añadir `recipeNameVisibleInBubble` (y el texto actual) a la clave, o invertir el orden en `RefreshOrderBubblePresentation()` (texto antes que layout).

### 1.3 Verificado correcto: relleno, color y contador de paciencia

- `_lastPatienceBarRatio`, `_lastPatienceColorRatio` y `_lastPatienceCountdownSecond` (`CustomerController.cs:355-357`) se comparan contra un mapeo determinista: escala = `patienceFillBaseScale * ratio` (`:373-381`), color = función pura de `ratio` (`:382-392`) y texto = `mm:ss` de `floor(patience)` (`:393-401`). Si el ratio/segundo es igual al cacheado, el valor visible ya es el correcto, así que saltarse la escritura es seguro.
- El `Update()` ya no formatea strings cada frame y `patienceCountdownUI.Refresh()` ocurre como máximo una vez por segundo (`:396-400`). Esto cumple lo que dice el informe.
- **Matiz menor:** `OnSpawnFromPool()`/`OnReturnToPool()` no reinician `_lastPatience*` (`CustomerController.cs:1069-1189`). Por la propiedad determinista anterior no hay error persistente, pero puede haber un frame con relleno viejo y, en un caso muy improbable (segundo cacheado igual al nuevo `maxPatience`), un texto de `Bind()` desfasado hasta un segundo. Reiniciarlos en `OnSpawnFromPool` sería más robusto.

### 1.4 Observación (pre-existente, no de la caché)

`ShowNarrativeDialogue` oculta la barra de paciencia (`CustomerController.cs:2465`) y al terminar solo restaura los textos (`:2479-2482`), nunca la barra. Tras cualquier diálogo durante `WaitingForFood` el temporizador visual desaparece aunque la paciencia siga bajando. No lo causó `FIX_CLIENTES_REND`, pero está en el área revisada y conviene registrarlo.

---

## 2. `CustomerController` — caché de `sortingOrder`

### 2.1 BUG MENOR: `_cachedDepthSortingOrder` sobrevive al sentado y al pool

**Evidencia:**
- Campos: `_lastSortingState`, `_lastSortingPosY`, `_cachedDepthSortingOrder` (`CustomerController.cs:2989-2991`).
- `LateUpdate` solo reasigna si cambió el estado, cambió Y (>0.005) **y** el nuevo orden de profundidad difiere de `_cachedDepthSortingOrder` (`CustomerController.cs:3007-3018`).
- `UpdateSeatedSortingOrder()` reinicia estado y Y (`CustomerController.cs:2797-2798`) pero **no** `_cachedDepthSortingOrder` (`:2795-2826`).
- `OnSpawnFromPool()` tampoco lo reinicia (`CustomerController.cs:1069-1113`).

**Escenario concreto:** el comensal entra caminando (se cachea, p. ej., `D = 100` en Y = -9), se sienta (`UpdateSeatedSortingOrder` deja `sortingOrder = tableOrder + 4 = 14`) y al levantarse para irse vuelve a estar en la misma Y que al entrar. El primer `LateUpdate` en `Leaving` calcula el mismo `D = 100`, ve que coincide con la caché y **no** reasigna: el comensal conserva el orden de sentado (14) mientras camina. Se corrige en el siguiente frame en que se mueva en Y, pero si la ruta está bloqueada el orden incorrecto puede durar varios segundos (el comensal se dibuja detrás de la mesa).

**Corrección sugerida:** `_cachedDepthSortingOrder = int.MinValue;` dentro de `UpdateSeatedSortingOrder()` y en `OnSpawnFromPool()`.

**Lo que está bien:** la comprobación de estado/Y evita la reasignación por frame que describe el informe, y `UpdateSeatedSortingOrder()` no se llama desde `LateUpdate` (la afirmación del informe es correcta: solo se llama en las rutas de sentado, hoy `CustomerController.cs:1597` y `:2740`; el informe cita `1487`/`2630`, números que ya no coinciden con el archivo actual, probablemente por ediciones posteriores).

---

## 3. `CustomerManager` — restauración de comensales y retorno temprano

### 3.1 RIESGO REAL: detener `restoreRoutine` sin limpiar el flag

**Evidencia:**
- `HandleOperatingStateChanged` (al abrir el restaurante) hace `StopCoroutine(restoreRoutine); restoreRoutine = null;` (`CustomerManager.cs:292-296`) **sin** tocar `IsRestoringWaitingDiners`.
- Ese flag solo se limpia en el `finally` de la corrutina (`CustomerManager.cs:193-197`) o en `OnDisable` (`:124-131`).
- No está garantizado que Unity ejecute el bloque `finally` al detener una corrutina con `StopCoroutine` (el propio proyecto ya asume lo contrario en `OnDisable`, donde lo limpia a mano con el comentario "Desactivar el GameObject detiene la corrutina").
- Mientras `IsRestoringWaitingDiners` siga en `true`, `Update()` no relanza la restauración (`CustomerManager.cs:272-276`) y los comensales guardados en `waitingDiners` no se restauran en esa sesión; además `RestaurantOperatingManager` los seguirá considerando "en restauración" (`RestaurantOperatingManager.cs:152-154`).

**Escenario concreto:** arranque con una partida que tiene comensales esperando en mesas y el restaurante cerrado. La restauración está esperando a que `BuildManager.FurnitureLayoutInitialized` sea verdadero (`CustomerManager.cs:186`). El jugador pulsa "ABIERTO" antes de que termine: `HandleOperatingStateChanged(true)` detiene la corrutina. Si el `finally` no se ejecuta, no se restauran los comensales y `Update` nunca reintenta.

**Corrección sugerida:** tras `StopCoroutine`, asignar `IsRestoringWaitingDiners = false;` explícitamente (y dejar que `Update` relance si `!restoredDiners`), o no detener la restauración al abrir.

### 3.2 CORRECTO: el retorno temprano de `Update()` no impide abrir ni generar clientes

`Update()` solo se encarga de (a) relanzar la restauración y (b) fijar `openedAt` como respaldo (`CustomerManager.cs:268-283`). La apertura la controla `RestaurantOperatingManager` (`OpenRestaurant`), y la generación la gobierna `SpawnLoop`, que es independiente y consulta `RestaurantOperatingManager.Instance.IsOpen` directamente (`CustomerManager.cs:396-446`). El retorno temprano (`:270`) no corta ninguna de esas dos cosas. El único efecto es que, si `openedAt` ya quedó fijado y el `RestaurantOperatingManager` fuera reemplazado sin que el evento esté suscrito, el respaldo de `:278-282` no se reevaluaría; no bloquea apertura ni clientes (solo afecta a la rampa de primeros 30 s).

### 3.3 Observación: `ReevaluateOperatingState()` se pierde en los `yield break`

En `RestoreWaitingDiners`, la llamada final `RestaurantOperatingManager.Instance?.ReevaluateOperatingState()` (`CustomerManager.cs:198`) está **después** del `finally`, por lo que no se ejecuta si el iterador termina con `yield break` (`:183` y `:187`). En esos caminos `RestaurantOperatingManager` queda esperando la señal hasta su timeout de seguridad. No es nuevo de esta corrección, pero convive con ella.

---

## 4. `HelperIntroDialogUI` y relevo de ayudante

### 4.1 CORRECTO: `StaffMenuUI` sigue pudiendo relevar al ayudante

- `StaffMenuUI.OnConfirmSelectionClicked` llama a la sobrecarga de dos argumentos: `HelperIntroDialogUI.TryHireHelper(pendingSelectedFriend, pendingSelectedOutfit)` (`StaffMenuUI.cs:404`).
- Esa sobrecarga delega en `allowReplace: true` (`HelperIntroDialogUI.cs:518-521`), por lo que no pasa por el bloqueo `HasHiredHelper` (`:533-542`) y completa el relevo. Verificado también en `Chapter04_HelperFriend.HireHelper` (`Chapter04_HelperFriend.cs:198`), que usa la misma sobrecarga.
- `OnDismissHelperClicked` vacía `selectedHelperCharacterID` y reconcilia (`StaffMenuUI.cs:243-256`); después, `HasHiredHelper` devuelve `false` correctamente.

### 4.2 CORRECTO: el bloqueo de la invitación repetida

- `HasHiredHelper` (`HelperIntroDialogUI.cs:107-120`) exige ID no vacío, resolución a un `CharacterSO` `selectableAsHelper` y distinto del protagonista.
- `TryMarkHelperIntroSeenIfAlreadyHired` (`:122-136`) marca `helperIntroTriggered` y guarda solo si cambió.
- Las rutas de invitación inicial usan `allowReplace: false` (`:327`, `:506`) y abortan con `HideTransient()` (`:160-164`, `:291-295`, `:485-489`).
- `CustomerManager.HandleCustomerServed` (`CustomerManager.cs:351-376`) incrementa el contador y, si ya hay ayudante, marca el intro como visto y retorna sin mostrar el diálogo (`:357-366`).

### 4.3 Observaciones menores (no fallos de los tests)

1. `HasHiredHelper` devuelve `true` si `selectedHelperCharacterID` no resuelve (`HelperIntroDialogUI.cs:119`). Es conservador (no reemplaza), pero con un ID obsoleto el intro queda suprimido para siempre aunque no haya ayudante real en cocina.
2. `RejectStrangerOffer` (`:337-348`) no comprueba si ya hay ayudante: si el modal quedó abierto mientras se contrataba por otro canal, "Ahora no" sobrescribe `helperSelectionSkipped = true` sin necesidad.
3. La sobrecarga de dos argumentos es ahora un API "reemplazar permitido" compartido por StaffMenuUI y Chapter04. Si la intención de producto es que solo el menú de personal reemplace, Chapter04 debería pasar `allowReplace: false` o revisarse aparte.

---

## 5. `RestaurantBootstrap`

### 5.1 CORRECTO: reutilización de arreglos por `out`

`RepairCanonicalSceneLayoutAtRuntime(out VendorBuilding[], out CropPlot[], out ExpansionSign[], out Transform[])` (`RestaurantBootstrap.cs:1308-1312`) los llena con `FindObjectsSortMode.None` (`:1325`, `:1335`, `:1354`, `:1361`) y `RegisterExistingSceneObjects` los reutiliza (`:1382-1391`). Verificado:
- Los consumidores aceptan `null` y tienen fallback: `:1674`, `:1769`.
- Los arreglos cacheados pueden incluir objetos inactivos (`FindObjectsInactive.Include`), pero los bucles filtran (`activeInHierarchy` en `:1772`, `activeInHierarchy` en `:1842`, y `IsActiveVendor` en `:1680/1695`), igual que antes. No hay cambio de comportamiento apreciable.
- `cachedPlots` y `cachedSigns` sí se usan (`:1614-1631`, `:1838-1847`); no quedaron variables muertas.

### 5.2 CORRECTO: `EnsureCoreManagers`

La comprobación previa de `Instance`/`ExistingInstance` antes de `FindAnyObjectByType<T>()` (`RestaurantBootstrap.cs:316-321` y siguientes) es segura: `SaveManager.ExistingInstance` no crea objetos (`SaveManager.cs:20`), y los `Instance` que sí tienen efecto de creación simplemente evitan la búsqueda redundante. No se detecta regresión funcional.

---

## 6. Pruebas EditMode que tocan estos archivos

Recordando la premisa: en EditMode no corren `Awake`/`Start`; cada test debe invocar a mano lo que necesita.

### 6.1 Que NO deberían fallar (según el código actual)

| Prueba | Motivo |
|---|---|
| `FirstHelperEditModeTests.ShowIfAvailable_ShowsBlackSilhouette...` (`FirstHelperEditModeTests.cs:363-403`) | En cada test el mock arranca con `selectedHelperCharacterID = ""` (`:92-98`), así que el nuevo guard no bloquea el modal. |
| `FirstHelperEditModeTests.AcceptStrangerOffer_Hires...` (`:427-463`) | Igual: sin ayudante previo, `TryHireHelper(..., allowReplace: false)` procede y `WorkerManager` del test instancia el ayudante. |
| `FirstHelperEditModeTests.RejectStrangerOffer...` (`:465-482`) | No pasa por el guard nuevo. |
| `CustomerOrderBubbleTests.SeatedCustomer_SortingOrder...` (`CustomerOrderBubbleTests.cs:282-325`) | `UpdateSeatedSortingOrder` sigue asignando el orden directamente; el reinicio de `_lastSorting*` no lo altera. |
| `OrderPresentationEditModeTests.T3_CustomerPoolLifecycle...` (`OrderPresentationEditModeTests.cs:57-71`) | `OnSpawnFromPool` sigue ocultando la barra (`CustomerController.cs:1099-1100`). |
| `OrderBoardServiceEditModeTests` (`OrderBoardServiceEditModeTests.cs:313-323`), `OrderLifecycleEditModeTests`, `RutasClientes2EditModeTests`, `ServiceRecoveryPresenterEditModeTests`, `Qc07...`, `PulidoC2...` | Solo usan `OnSpawnFromPool`/`OnReturnToPool`/`EnsureOrderBubbleVisual`; la caché nueva no se ejerce porque no invocan `Update`. |
| `TableSurfaceSlotsEditModeTests` (`:337-342`) | Igual que el test de sorting de arriba. |
| `FinDeDiaFix2EditModeTests.RestauracionTardia_TrasVencerPlazo_PublicaUnSoloCierre` (`FinDeDiaFix2EditModeTests.cs:201-239`) | Hace `Dispose()` manual del iterador, que sí ejecuta el `finally` de C#; por eso `IsRestoringWaitingDiners` queda en `false` (`:231`). **No cubre** el caso real `StopCoroutine` de `HandleOperatingStateChanged`. |
| `PapaTeOrdenesFixEditModeTests.Comandas_EventoUnico...` (`PapaTeOrdenesFixEditModeTests.cs:140-185`) | El `Update` invocado es el del addon de overlay, no el del comensal. |
| `NPCIntegrationSuiteEditModeTests` (`:72-87`) y `AyudanteInvitacionEditModeTests:212-216` | `EnsureNavigationPhysics` mantiene `feet.isTrigger = false` (`CustomerController.cs:2846`). |

### 6.2 Que PODRÍAN fallar o son frágiles

1. **`AyudanteInvitacionEditModeTests.CustomerController_CachesSortingOrderAndCountdown_AndKeepsFeetColliderPhysical` (`AyudanteInvitacionEditModeTests.cs:203-238`)** — Es el test más frágil:
   - Invoca por reflexión métodos privados `Update`/`LateUpdate` y lee campos privados (`:223`, `:228`, `:233`, `:224`). Cualquier renombrado de esos privados lo rompe.
   - Depende de que `Update()` entre en la rama de `orderBubble.activeSelf` y de que `patienceCountdownUI` exista; si `EnsureOrderBubbleVisual` cambia de orden con `Bind`, falla.
   - La aserción de pies físicos (`:216`) se cumple solo porque se evalúa **antes** de `EnsureOrderBubbleVisual()` (`:218`): esa función hace `col.isTrigger = true` sobre el mismo `CircleCollider2D` (`CustomerController.cs:607-616`). El nombre del test ("KeepsFeetColliderPhysical") puede inducir a error.
   - No reinicia `WorkerManager.Instance` ni `WorkerController.ShowHelperBubbles` en `SetUp` (a diferencia de `FirstHelperEditModeTests:66-110`), lo que puede filtrar estado entre fixtures según el orden de ejecución.
2. **`AyudanteInvitacionEditModeTests.TryHireHelper_AllowReplaceFalse...` (`:181-200`)** — Si quedara un `WorkerManager.Instance` vivo de otro fixture, la segunda llamada (`allowReplace: true`) ejecuta `ReconcileHelper` real; en EditMode eso puede instanciar prefabs y dejar trabajadores huérfanos. No es un fallo garantizado, pero el test no aísla ese singleton.
3. **`AyudanteInvitacionEditModeTests.OpenInviteModal_And_AcceptStrangerOffer...` (`:153-178`)** y **`:107-150`** dependen de que `Resources/Characters` tenga al menos 1–2 amigos elegibles con uniforme completo. En un checkout sin esos assets fallan por `Assert.GreaterOrEqual`, no por el guard.
4. **`AyudanteInvitacionEditModeTests` en general** — El mock `InMemorySaveManager` sobrescribe `CurrentSave`/`SaveData`, pero `SaveGame()` de la base lee el campo privado `currentSaveData` (`SaveManager.cs:1072-1074`), que el mock nunca asigna. Por eso los `SaveGame()` de estos tests son no-ops: los tests validan estado en memoria, **no** persistencia real en disco. No es un fallo, pero conviene saber qué cubren y qué no.
5. **`CustomerOrderBubbleTests.OrderBubble_PatienceBarHangsBelowCloudWithoutCoveringIt` (`CustomerOrderBubbleTests.cs:142-160`)** pasa porque en ese test la barra **nunca** se desactiva antes del `Refresh` (el `PatienceBarRoot` se crea activo). Por eso no detecta el bug 1.1, que solo ocurre cuando la barra se activa después del layout.

### 6.3 Cobertura ausente

- No hay test que ejercite `CustomerManager.Update()` ni el reinicio de la restauración tras detenerla.
- No hay test que ejercite `CustomerController.Update()` dos veces con la barra de paciencia activada después del layout (bug 1.1) ni la transición a `WaitingForOrderTaking` con "¡Tomar Pedido!" (bug 1.2).
- No hay test que verifique `_cachedDepthSortingOrder` tras `UpdateSeatedSortingOrder` (bug 2.1).

---

## 7. Contraste con las afirmaciones de `FIX_CLIENTES_REND.md`

| Afirmación del informe | Verificación |
|---|---|
| `Update()` recalculaba layout cada frame | Coherente con el diseño actual: ahora hay clave de caché (`CustomerController.cs:659-688`). No hay historial Git accesible en esta revisión para comparar el antes. |
| `UpdateSeatedSortingOrder()` no se llama desde `LateUpdate()` | **Confirmado** (`CustomerController.cs:2993-3022` no lo llama). Los números de línea citados en el informe (`1487`, `2630`) no coinciden con los actuales (`1597`, `2740`). |
| `feet.isTrigger = false` se conservó en `EnsureNavigationPhysics` | **Confirmado** (`CustomerController.cs:2846`; `NPCIntegrationSuiteEditModeTests.cs:87`). |
| Se reinició la caché en `UpdateSeatedSortingOrder()` manteniendo la firma pública | **Parcial**: reinicia `_lastSortingState` y `_lastSortingPosY` (`:2797-2798`), pero **no** `_cachedDepthSortingOrder`. |
| `restoreRoutine` se limpia en `finally`, `OnDisable` y `OnDestroy` | **Confirmado** (`CustomerManager.cs:193-197`, `:124-131`, `:338-342`), con la salvedad del punto 3.1. |
| Retorno temprano de `Update` | **Existe** (`CustomerManager.cs:270`) y no bloquea apertura ni spawning (punto 3.2). |
| Relevo desde `StaffMenuUI` preservado con `allowReplace = true` | **Confirmado** (`StaffMenuUI.cs:404`, `HelperIntroDialogUI.cs:518-521`). |
| `RestaurantBootstrap` reutiliza arreglos y evita búsquedas dobles | **Confirmado** (`RestaurantBootstrap.cs:1308-1391`). |

---

## 8. Recomendaciones priorizadas

1. **Alta:** incluir el estado activo de la barra de paciencia en la clave de layout (o activar la barra antes del `Refresh`) — `CustomerController.cs:670-679`, `1559`, `1620`.
2. **Alta:** incluir `recipeNameVisibleInBubble` en la clave (o actualizar texto antes del layout) — `CustomerController.cs:670-679`, `903`, `719-732`.
3. **Media:** limpiar explícitamente `IsRestoringWaitingDiners` al detener `restoreRoutine` en `HandleOperatingStateChanged` — `CustomerManager.cs:292-296`.
4. **Media:** invalidar `_cachedDepthSortingOrder` en `UpdateSeatedSortingOrder()` y `OnSpawnFromPool()` — `CustomerController.cs:2795-2800`, `1069-1113`.
5. **Baja:** reiniciar `_lastPatience*` en `OnSpawnFromPool()`; restaurar la barra de paciencia al terminar `ShowNarrativeDialogue`; añadir tests que invoquen `Update()` tras activar la barra y tras el pool.
6. **Baja (tests):** aislar `WorkerManager.Instance`/`WorkerController.ShowHelperBubbles` en `AyudanteInvitacionEditModeTests` y valorar si la aserción de pies físicos debe hacerse después de construir la burbuja o sobre un collider separado.
