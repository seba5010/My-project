# REV_LANZ — Revisión de LANZ_SOLO_RESTAURANTE y LANZ2

- **Fecha:** 2026-12-17
- **Revisor:** subq-savant (SubQ Savant 1.4 Free, OpenCode)
- **Entregas revisadas:** `Reports/L4_12/LANZ/LANZ_SOLO_RESTAURANTE.md` y `Reports/L4_12/LANZ/LANZ2.md`
- **Estado:** revisión con correcciones aplicadas y observaciones menores abiertas
- **Sin tocar:** `QASceneCaptureTool.cs`, `SaveData.cs`, escenas `.unity`, arte, `.meta` existentes. Sin operaciones Git ni borrados.

---

## 1. Evidencia de las pasadas

| Pasada | Resultado | Fuente |
| :--- | :--- | :--- |
| 32 | 1030 tests · 1026 pasan · 1 falla · 3 skipped | `Reports/L4_12/pass32/editmode.xml:2` |
| 33 | 1037 tests · 1033 pasan · 1 falla · 3 skipped | `TestResults.xml` persistido por Unity (ver nota) |

- La pasada 32 falla solo en `LanzSoloRestauranteEditModeTests.ArcQuest_CanBeAcceptedFromPhoneMissions_WhenCityLocked` (`pass32/editmode.xml:2085`).
- **La pasada 33 no tiene `Reports/L4_12/pass33/editmode.xml` en el repositorio.** Solo existen `tests.log`, `step1.log` y `antes.unity.bak`; el `tests.log` termina abruptamente en su línea 59496 (en medio del post-proceso de cierre), por lo que el XML no llegó a archivarse. Los resultados de esa misma suite se recuperaron del XML que Unity sí persistió fuera del repo (`C:\Users\seba5\AppData\LocalLow\Seba5010\Villa del Chef\TestResults.xml`): 1037 tests, 1033 pasan, 1 falla, 3 skipped; `Lanz2EditModeTests` **7/7 PASS** (`TestResults.xml:2078`) y `LanzSoloRestauranteEditModeTests` 6/7 (`TestResults.xml:2104`), con la misma falla de tracker (`TestResults.xml:2111-2126`).
- Recomendación de proceso: conservar el `editmode.xml` de cada pasada dentro del repo antes de cerrar la corrida.

---

## 2. Fallo de la pasada 32/33: `MissingReferenceException` en `QuestHUDTrackerUI`

### 2.1 Evidencia

```
QuestHUDTrackerUI.EnsureLayout (QuestHUDTrackerUI.cs:163)
  <- QuestHUDTrackerUI.RefreshDisplay (QuestHUDTrackerUI.cs:497)
  <- PhoneUIController.<CreateMerchantArcOfferCard>b__0 (PhoneUIController.Missions.cs:581)
  <- LanzSoloRestauranteEditModeTests.ArcQuest_CanBeAcceptedFromPhoneMissions_WhenCityLocked (LanzSoloRestauranteEditModeTests.cs:230)
```

### 2.2 Causa decidida

**La causa primaria no está en el flujo de aceptación**: es un defecto de robustez en el código de producción (`?.` sobre un objeto Unity), desencadenado por contaminación estática entre fixtures. El aislamiento del test también se corrigió, pero por sí solo habría ocultado el defecto sin arreglar el patrón.

1. `QuestHUDTrackerUI.Instance` es un singleton estático. Al momento del clic, apuntaba a un `QuestHUDTrackerUI` **ya destruido** (el "falso null" de Unity: `== null` es verdadero por el operador de Unity, pero la referencia C# no es null).
2. El test que falla **nunca crea un tracker** (`LanzSoloRestauranteEditModeTests.cs` solo crea `SaveManager`, `ProgressionManager`, `QuestManager` y `PhoneUIController`). La referencia fantasma la dejó otra suite anterior (no identificable desde el XML) que destruyó su tracker sin que el estático quedara limpio en ese instante: las suites EditMode comparten dominio y estáticos entre fixtures, y un `Destroy` diferido marca el objeto antes de ejecutar `OnDestroy`.
3. El teléfono nunca guarda una referencia propia ni se suscribe a eventos del tracker: solo consulta el singleton. El defecto es usar `?.` sobre un `UnityEngine.Object`, ya que `?.` evalúa el null de C# y **no** el operador de Unity. Con el objeto destruido, `?.` entra igual a `RefreshDisplay()` y revienta al tocar `transform`.
4. `QuestHUDTrackerUI.OnDestroy` sí se desuscribe correctamente (`QuestHUDTrackerUI.cs:90-95`), por eso el fallo no ocurrió antes, en `RaiseQuestsChanged()` de `QuestManager.cs:502`, sino solo en la llamada explícita del teléfono.

### 2.3 Correcciones aplicadas

**Producción** (`Assets/_Projet/Scripts/UI/PhoneUIController.Missions.cs`), las tres llamadas señaladas:

| Antes | Ahora | Línea actual |
| :--- | :--- | :--- |
| `QuestHUDTrackerUI.Instance?.RefreshDisplay();` (aceptar oferta) | `if (QuestHUDTrackerUI.Instance != null) { ... }` | `:582-585` |
| `QuestHUDTrackerUI.Instance?.RefreshDisplay();` (fijar seguimiento) | `if (QuestHUDTrackerUI.Instance != null) { ... }` | `:696-699` |
| `QuestHUDTrackerUI.Instance?.RefreshDisplay();` (cobrar) | `if (QuestHUDTrackerUI.Instance != null) { ... }` | `:716-719` |

**Aislamiento de tests** (`Assets/_Projet/Scripts/Core/Editor/LanzSoloRestauranteEditModeTests.cs`):

- `SetUp` limpia un `QuestHUDTrackerUI.Instance` que esté destruido (y solo en ese caso, sin tocar un tracker vivo): `:65-67` con el helper `ResetDestroyedTrackerSingleton` en `:466-476`.
- `SetUp`/`TearDown` aíslan y restauran `ExpansionManager` y `TutorialManager` (`:69-73` y `:126-130`), para que las pruebas del huerto y de la puerta no dependan de estáticos heredados de otra suite.
- `TearDown` vuelve a limpiar el singleton fantasma para no exportarlo a la suite siguiente (`:104-107`).
- Nuevo test de regresión `ArcQuest_AcceptAfterTrackerDestroyed_DoesNotThrow` (`:257-287`): crea un tracker inactivo, lo destruye, deja `Instance` apuntando al objeto destruido (falso null) y verifica que pulsar Aceptar no lanza y que el encargo queda aceptado. Sin la corrección de producción este test falla con la misma `MissingReferenceException`.

### 2.4 Propuesta descartada (Nemotron)

**No** se aplicó `if (Instance != null && Instance != this) Instance = null;` en `QuestHUDTrackerUI.Awake`:

- Es innecesaria: `Instance == null` en `Awake` ya usa el operador de Unity y da verdadero para un objeto destruido, por lo que un tracker nuevo se registra igual.
- Es peligrosa: con un duplicado **vivo**, borraría el singleton del original y el duplicado se quedaría con el puesto en vez de autodestruirse, rompiendo la semántica de `Awake` (`QuestHUDTrackerUI.cs:58-71`).

### 2.5 Corrección de la propuesta de Qwen

Qwen concluyó que las llamadas `?.` restantes "ya están correctas" (`qwen_DIAG_TRACKER_LANZ.md:89-94`). Es incorrecto: `?.` no protege frente a objetos Unity destruidos. La revisión de Nemotron (`nv_REV_QWEN_TRACKER_...md:3,7`) sí detectó esto, y es la línea que se aplicó.

---

## 3. Barrido de `?.` sobre `UnityEngine.Object` en archivos de LANZ/LANZ2

Solo son peligrosas las expresiones donde el receptor puede ser un objeto Unity destruido. Estado:

| Archivo:línea | Expresión | Objeto | Estado |
| :--- | :--- | :--- | :--- |
| `PhoneUIController.Missions.cs:582-585` | guarda con `!= null` | `QuestHUDTrackerUI` | **Corregido** |
| `PhoneUIController.Missions.cs:696-699` | guarda con `!= null` | `QuestHUDTrackerUI` | **Corregido** |
| `PhoneUIController.Missions.cs:716-719` | guarda con `!= null` | `QuestHUDTrackerUI` | **Corregido** |
| `PhoneUIController.Missions.cs:580` | `AudioManager.Instance?.PlayButtonClick()` | `AudioManager` | Reportado |
| `PhoneUIController.Missions.cs:713` | `AudioManager.Instance?.PlayCoin()` | `AudioManager` | Reportado |
| `PhoneUIController.Missions.cs:714` | `FloatingTextManager.Instance?.ShowGold(...)` | `FloatingTextManager` | Reportado |
| `RestaurantExitDoorTrigger.cs:130` | `SaveManager.ExistingInstance?.SaveGame()` | `SaveManager` | Reportado |
| `RestaurantExitDoorTrigger.cs:131` | `CustomerManager.Instance?.ReleaseAllActiveCustomersToPool()` | `CustomerManager` | Reportado |
| `RestaurantExitDoorTrigger.cs:148` | `AudioManager.Instance?.PlayButtonClick()` | `AudioManager` | Reportado |
| `PhoneShopService.cs:510,511,521,522` | `SaveManager.Instance?.MarkDirty()/SaveGame()` | `SaveManager` | Reportado |
| `TutorialManager.cs:236,237,238,240` | `EconomyManager/ProgressionManager/AudioManager/QuestManager` | managers | Reportado |
| `TutorialManager.cs:205,242` | `OnTutorialStepChanged?.Invoke`, `OnTutorialFinished?.Invoke` | eventos C# | Seguro |
| `RecipeDiscoveryWorldBootstrap.cs:184` | `alreadyPresent?.Add(...)` | `HashSet<string>` | Seguro |

Recomendación: los "Reportado" son el mismo patrón latente, pero no están implicados en el fallo y son singletons de managers que persisten en runtime. Conviene convertirlos a `if (X.Instance != null) X.Instance.Metodo();` en una tarjeta de higiene aparte para no mezclar alcances.

---

## 4. Revisión de LANZ_SOLO_RESTAURANTE

### 4.1 Lógica de acceso por nivel

- **Correcta**: `CityAccessConfig.IsCityAccessible` (`CityAccessConfig.cs:86-105`) abre en `PorNivel` cuando `GetCurrentPlayerLevel() >= Mathf.Max(1, requiredLevel)`, y `GetCurrentPlayerLevel` (`:117-135`) toma el máximo entre guardado y `ProgressionManager`, tolerando que cualquiera falte.
- **Corregido**: `GetCurrentPlayerLevel` usaba `SaveManager.Instance` (`:121` original), cuyo getter puede **crear** un `SaveManager` y cargar la partida como efecto lateral de una consulta de solo lectura (prompt de puerta, reparto de fragmentos). Ahora usa `SaveManager.ExistingInstance` (`CityAccessConfig.cs:123`).
- El modo por defecto es `Bloqueada` con texto sano (`BlockedMessage`, `:78-80`), y sin asset en `Resources/Config` la ciudad queda cerrada. Correcto.

### 4.2 Precedencia tutorial/ciudad

- **Correcta**: `RestaurantExitDoorTrigger.IsCityAccessAllowed` (`RestaurantExitDoorTrigger.cs:76-91`) evalúa primero el tutorial (comportamiento original) y después la ciudad. Conserva `IsExitAllowedByTutorial()` y `TutorialBlockedMessage` (`:19,54-69`) y el feedback con el motivo real (`:136-149`).
- **Observación menor (sin cambio)**: `PhoneUIController.IsCityAccessLockedForPhone` (`PhoneUIController.Missions.cs:502-505`) y `RecipeDiscoveryWorldBootstrap` (`:81`) consultan solo `CityAccessConfig`, no la puerta con tutorial. En modo `Abierta` con tutorial activo, el teléfono no ofrece arcos y los fragmentos 02/03 quedan en la ciudad aunque el jugador aún no pueda salir. Está documentado como supuesto en la entrega y el tutorial es corto/saltable; si dirección prefiere coherencia estricta, deberían usar `RestaurantExitDoorTrigger.IsCityAccessAllowed`.

### 4.3 Ofertas de arcos

- **Correcto**: `CollectMerchantArcOffers` (`PhoneUIController.Missions.cs:512-532`) delega en `CanAcceptArcQuest` (`QuestManager.cs:435-478`), descarta aceptadas (`IsArcQuestAccepted`), ordena por `questID` y acepta con `AcceptArcQuest` (`QuestManager.cs:483-506`), que emite `MerchantMissionStarted`/`StartMerchantMission` y persiste. `story_03_elena` tiene `targetID: quest_elena_01` y `questType: 11`, por lo que el avance de historia funciona.
- **Observación menor (sin cambio)**: con la ciudad bloqueada, el mensaje de pestaña vacía invita a «Visita a los comerciantes en la plaza…» (`PhoneUIController.Missions.cs:309-313`), lo que contradice el bloqueo. Conviene un texto alternativo cuando `IsCityAccessLockedForPhone()`.
- **Observación menor (sin cambio)**: `CanAcceptArcQuest` no evalúa `prerequisiteQuestIDs` (igual que `VendorUI`, documentado en la entrega). Si dirección quiere prerrequisitos en el canal telefónico, debe añadirse allí una sola vez.
- **Observación (pre-existente)**: el orden del arco depende de `string.CompareOrdinal(questID)` (`QuestManager.cs:350`); con IDs sin ceros a la izquierda (`quest_elena_10` vs `quest_elena_2`) el orden sería incorrecto.
- **Observación (sin cambio)**: `IsArcQuestAccepted` trata igual aceptadas y completadas (`QuestManager.cs:357-365`); las ofertas excluyen ambas, así que no hay ofertas repetidas.

### 4.4 Diarias de cosecha sin huerto

- **Correcto**: la sobrecarga nueva (`QuestManager.cs:1332-1372`) solo filtra `HarvestCrops` de categoría Diaria cuando `cropsExpansionUnlocked = false`; la sobrecarga antigua (`:1321-1324`) mantiene el comportamiento previo. `IsCropsExpansionUnlocked` (`:1388-1399`) tolera managers ausentes y lista de guardado nula.
- **Observación (documentada)**: una diaria de cosecha ya sorteada en un save previo se restaura ese día (`EnsureDailyQuestsForDay`, `:1449-1478`); se re-sortea al día siguiente. No se mutó el guardado.

### 4.5 Otros caminos a la ciudad y pendientes de dirección

- Único camino desde el restaurante: la puerta (`RestaurantExitDoorTrigger`). `FastTravelStop` es intra-ciudad y conserva su compuerta tutorial. `PauseMenuUI` solo ofrece volver.
- **Observación (documentada)**: saves antiguos con `currentSceneName = 05_Vicuna` arrancan dentro de la ciudad; se decidió no tocarlo porque los tests de ciudad fijan ese comportamiento. Requiere decisión de dirección.
- `story_03_elena` sigue mencionando visitar la verdulería; con la ciudad cerrada el canal real es el teléfono. Es contenido, no código.

---

## 5. Revisión de LANZ2

### 5.1 Evento `OnPhoneShopPurchased` y tutorial

- **Correcto**: el evento se define con `SafeInvokeAction` (`GameEvents.cs:76-78`, regla R34) y se emite **solo tras cobro y guardado exitosos**: pedido directo/paquete (`PhoneShopService.cs:192`) y cada línea del carrito tras el cobro (`:337-341`). No se emite al retirar un paquete del buzón.
- **Correcto**: `TutorialManager` se suscribe en `RegisterEvents` (`TutorialManager.cs:102`), decide con el predicado puro `ShouldAdvanceAfterPhonePurchase` (`:141-144`) y se da de baja en `OnDestroy` (`:152-163`). Con huerto desbloqueado la compra no avanza y la cosecha sigue siendo el camino.
- **Observación (diseño, documentada)**: un pedido en modalidad «Paquete» avanza el paso 0 al comprarlo, aunque el ingrediente llegue al buzón 2 minutos después.
- **Observación menor (documentada)**: si `exp_crops` se compra con el paso 0 activo, el mensaje del tutorial no se refresca hasta el siguiente cambio de paso.
- **Detalle menor**: `HandlePhoneShopPurchased(string itemID, int quantity)` no usa los parámetros; podrían nombrarse `_` para intención explícita (sin impacto).

### 5.2 Fragmentos de `rec_pastel_choclo_abuela` en el comedor

- **Correcto**: la instalación es idempotente por `fragmentID` (`RecipeDiscoveryWorldBootstrap.cs:79-90, 151-188`), con reparto según `CityAccessConfig` (`:96-131`). Con la ciudad cerrada, hojas 2 y 3 van al comedor; con la abierta permanecen en `05_Vicuna`.
- **Correcto**: `SecretRecipeCache.Awake` tolera `clue` nulo (`SecretRecipeCache.cs:28-34`); asignar la pista después de `AddComponent` no rompe.
- **Observación menor (sin cambio)**: `FindOrCreateContainer` usa `GameObject.Find` (`:165-170`), que solo encuentra objetos activos; si el contenedor existiera inactivo se crearía un duplicado. En la práctica el contenedor se crea activo.
- **Observación menor (sin cambio)**: `CollectExistingFragmentIDs` (`:152-163`) deduplica entre todas las escenas cargadas. Durante una transición en la que restaurante y ciudad coexistan brevemente, un fragmento ya presente en una escena podría impedir su instalación en la otra hasta la siguiente carga.
- **Pendiente de verificación visual**: las posiciones `(-7.0, 2.75)` y `(7.0, -2.0)` se validaron por aritmética de grilla (fuera de la cocina 16×6 y del pasillo), pero no en Play Mode; el propio informe LANZ2 ya lo deja pendiente.

### 5.3 Tests LANZ2

- 7/7 PASS en la pasada 33 (`TestResults.xml:2078`). Cobertura suficiente para el predicado del tutorial, reparto por escena, no duplicación y aislamiento de `ExpansionManager`/`TutorialManager`.
- Sugerencia menor: `PastelFragments_StayInCity_WhenCityOpen` no comprueba que no haya fragmentos `pastel_abue_02/03` bajo el restaurante cuando la ciudad está bloqueada por *nivel* (solo prueba `cityAccessible` explícito), pero el reparto puro ya queda cubierto.

---

## 6. Resumen de problemas

| # | Severidad | Archivo:línea | Problema | Estado |
| :--- | :--- | :--- | :--- | :--- |
| 1 | Alta | `PhoneUIController.Missions.cs:581,691,707` (originales) | `?.` sobre `QuestHUDTrackerUI` destruido → `MissingReferenceException` | **Corregido** |
| 2 | Media | `LanzSoloRestauranteEditModeTests.cs` (sin aislamiento) | Estáticos compartidos (`QuestHUDTrackerUI`, `ExpansionManager`, `TutorialManager`) entre fixtures | **Corregido** |
| 3 | Media | `CityAccessConfig.cs:121` (original) | Consulta de solo lectura podía crear/cargar `SaveManager` | **Corregido** |
| 4 | Baja | `PhoneUIController.Missions.cs:310-313` | Mensaje de plaza con la ciudad bloqueada | Reportado |
| 5 | Baja | `PhoneUIController.Missions.cs:502-505`, `RecipeDiscoveryWorldBootstrap.cs:81` | El canal telefónico/fragmentos no consideran el tutorial | Reportado (documentado) |
| 6 | Baja | `PhoneUIController.Missions.cs:580,713,714`; `RestaurantExitDoorTrigger.cs:130,131,148`; `PhoneShopService.cs:510,511,521,522`; `TutorialManager.cs:236,237,238,240` | Otros `?.` sobre objetos Unity | Reportado |
| 7 | Baja | `RecipeDiscoveryWorldBootstrap.cs:165-170` | `GameObject.Find` no ve contenedores inactivos | Reportado |
| 8 | Baja | `Reports/L4_12/pass33/` | Falta `editmode.xml` de la pasada 33 | Reportado |

---

## 7. Verificación

- **Unity/EditMode: `NOT_RUN`** en esta sesión (no se ejecutó Unity; lo corre Claude después). Los cambios son estáticos y verificables por inspección.
- **Compilación C#: `NOT_RUN`** (sin terminal en esta sesión). Se revisaron firmas, usings y tipos: `PhoneUIController.Missions.cs` sigue en `VillaDelChef.UI`; el test usa `UnityEngine.Object`, `Button` y tipos ya importados; `SaveManager.ExistingInstance` es público en `VillaDelChef.Save`.
- **Sin cambios** en `SaveData.cs`, escenas `.unity`, arte, `.meta` existentes, alimentos Lotes 01-08, memorial de Gabriela Mistral, Torre Bauer, `QASceneCaptureTool.cs` ni operaciones Git.
- Quedan para la próxima pasada: `LanzSoloRestauranteEditModeTests` (de 7 a 8 tests con el nuevo caso de regresión), `Lanz2EditModeTests` (7) y el resto de la suite.
