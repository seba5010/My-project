# LANZ2 — Entrega para revisión

- **Fecha:** 2026-12-17
- **Agente:** subq-savant (SubQ Savant 1.4 Free, OpenCode)
- **Tarjeta:** LANZ2 (segunda pasada del lanzamiento solo restaurante)
- **Estado:** ENTREGADA_PARA_REVISION
- **Base:** `Reports/L4_12/LANZ/AUDIT_SOLO_RESTAURANTE.md` (§1.4, tutorial y pendientes 1 y 3) y `Reports/L4_12/LANZ/LANZ_SOLO_RESTAURANTE.md` (entrega anterior con `CityAccessConfig`).

---

## 1. Archivos entregados

| Tipo | Archivo |
| :--- | :--- |
| Editado | `Assets/_Projet/Scripts/Core/GameEvents.cs` |
| Editado | `Assets/_Projet/Scripts/Phone/PhoneShopService.cs` |
| Editado | `Assets/_Projet/Scripts/Managers/TutorialManager.cs` |
| Editado | `Assets/_Projet/Scripts/Discovery/RecipeDiscoveryWorldBootstrap.cs` |
| Nuevo | `Assets/_Projet/Scripts/Core/Editor/Lanz2EditModeTests.cs` |
| Nuevo | `Reports/L4_12/LANZ/LANZ2.md` (este informe) |
| Append | `Assets/_Projet/Documentation/AI_SESSION_LOG.md` (entrada al final) |

Sin cambios en `SaveData.cs`, escenas `.unity`, arte, `.meta` existentes, alimentos Lotes 01–08, memorial de Gabriela Mistral ni Torre Bauer. Sin operaciones Git ni borrados.

---

## 2. Qué se implementó

### 2.1 Tutorial: el paso 0 también se cumple comprando por teléfono si no hay huerto

No existía un evento de compra en `GameEvents` (la compra del teléfono solo emitía progreso de misión `CollectIngredients` en `PhoneShopService.cs:191,337`), así que se agregó uno nuevo siguiendo R34:

| Cambio | Archivo:línea |
| :--- | :--- |
| `OnPhoneShopPurchased` + `TriggerPhoneShopPurchased` (usa `SafeInvokeAction`, que ya implementa `GetInvocationList`, omisión de destruidos y try-catch por suscriptor) | `Assets/_Projet/Scripts/Core/GameEvents.cs:76-78` |
| Disparo tras compra directa/paquete confirmada y guardada | `Assets/_Projet/Scripts/Phone/PhoneShopService.cs:192` |
| Disparo por cada línea del carrito tras el cobro y guardado | `Assets/_Projet/Scripts/Phone/PhoneShopService.cs:337-341` |
| Mensaje del paso 0 según huerto (constantes y helper) | `Assets/_Projet/Scripts/Managers/TutorialManager.cs:39-49` |
| Suscripción a `OnPhoneShopPurchased` | `TutorialManager.cs:102` |
| Handler: avanza a `CookFirstDish` solo si `exp_crops` no está desbloqueado | `TutorialManager.cs:115-124` |
| Predicado puro `ShouldAdvanceAfterPhonePurchase` | `TutorialManager.cs:137-144` |
| Baja de la suscripción en `OnDestroy` | `TutorialManager.cs:157` |
| Uso del mensaje según huerto | `TutorialManager.cs:213` |

- El estado del huerto se consulta con `QuestManager.IsCropsExpansionUnlocked()` (ExpansionManager y respaldo en `save.unlockedExpansions`), reutilizando la lógica de la entrega anterior.
- Sin huerto, el mensaje pasa a: «¡Bienvenido a Villa del Chef! Abre el teléfono y compra tus primeros ingredientes en la tienda.»
- Con huerto, se conserva el mensaje original de cosecha y la cosecha sigue avanzando el paso por `OnCropHarvested` sin cambios.
- No se tocaron recompensas ni el botón Saltar (`SkipTutorial`/`CompleteTutorial` intactos).
- Ajuste menor de coherencia: el mensaje del paso 1 decía «¡Excelente cosecha!» incluso si el avance vino de una compra; ahora dice «¡Excelente! Ahora toca la Cocina a Gas…» (`TutorialManager.cs:215`).

### 2.2 Fragmentos de `rec_pastel_choclo_abuela` dentro de 02_Restaurant con la ciudad bloqueada

`RecipeDiscoveryWorldBootstrap` tenía un retorno temprano si existía *cualquier* `SecretRecipeCache` en escena (`02_Restaurant` ya trae serializada la caja de `pastel_abue_01` en `(6, 2.5)`), por lo que era imposible añadir nada más. Se reemplazó por una instalación idempotente por `fragmentID`:

| Cambio | Archivo:línea |
| :--- | :--- |
| `SpotSpec` (definición pura de escondite) | `RecipeDiscoveryWorldBootstrap.cs:22-53` |
| `EnsureDiscoverySpots(Scene)` ahora delega en la versión por nombre | `RecipeDiscoveryWorldBootstrap.cs:68-72` |
| `EnsureDiscoverySpotsForScene(string)` con reparto según `CityAccessConfig` | `RecipeDiscoveryWorldBootstrap.cs:74-90` |
| `GetSpotSpecs(sceneName, cityAccessible)` (puro, testeable) | `RecipeDiscoveryWorldBootstrap.cs:92-131` |
| Con ciudad bloqueada, hojas 2 y 3 también en el restaurante | `RecipeDiscoveryWorldBootstrap.cs:113-120` |
| Con ciudad abierta, 02/03 siguen solo en `05_Vicuna` (comportamiento actual) | `RecipeDiscoveryWorldBootstrap.cs:122-128` |
| Detección de fragmentos ya presentes en escena | `RecipeDiscoveryWorldBootstrap.cs:151-163` |
| `InstallMissingSpots` (crea solo lo que falte, devuelve cuántos) | `RecipeDiscoveryWorldBootstrap.cs:172-188` |

Posiciones nuevas en el comedor de `02_Restaurant` (límites interiores del comedor: X ≈ −8…7, Y ≈ −5…3):

- `pastel_abue_02` (`Spot_Atril_Comedor`): `(-7.0, 2.75)` — esquina noroeste, junto al muro, detrás de la mesa oeste.
- `pastel_abue_03` (`Spot_Tarro_Despensa`): `(7.0, -2.0)` — muro este, al sur de la caja existente `(6, 2.5)`.

Ninguna cae en la cocina 16×6 (R15): las filas de cocina 2, 3 y 4 están en Y ≈ −9.5, −8.5 y −7.5, y ambos puntos están en el comedor (Y = 2.75 y −2.0), lejos de mesas/sillas y del pasillo central. Son `isTrigger`, no bloquean el movimiento.

- La pista `clue_04_pista_mision` (ligada a `quest_elena_03`) no se tocó.
- Los requisitos de las pistas 02 y 03 no cambian: `clue_02` exige `quest_elena_03` completada y `clue_03` amistad 2 con Elena en horario 09:00–19:00; ambos arcos ya se pueden aceptar y cobrar por teléfono según la entrega LANZ1.
- La escala de los escondites creados en runtime pasa a `0.5` para igualar los ya serializados en ambas escenas (antes 1.0; en la práctica nunca se creaban porque estaban horneados).

---

## 3. Tests EditMode nuevos

Archivo: `Assets/_Projet/Scripts/Core/Editor/Lanz2EditModeTests.cs` (categoría `LANZ2`, mock polimórfico R19 de `SaveManager`, sin tocar el save real; ExpansionManager y TutorialManager de escena se aíslan y restauran).

| Test | Línea | Verifica |
| :--- | :--- | :--- |
| `TutorialStep0_AdvancesOnPhonePurchase_WhenCropsLocked` | `:106` | Sin huerto, una compra por teléfono avanza el paso 0 a `CookFirstDish` con el evento real. |
| `TutorialStep0_StillRequiresHarvest_WhenCropsUnlocked` | `:118` | Con `exp_crops`, la compra por teléfono NO avanza; la cosecha sí. |
| `TutorialStep0_PurePredicate_MatchesBothStates` | `:134` | Predicado puro para ambos estados, paso incorrecto y tutorial inactivo. |
| `TutorialStep0_Message_GuidesToPhoneShop_OnlyWhenCropsLocked` | `:147` | Mensaje de teléfono sin huerto y de cosecha con huerto. |
| `PastelFragments_AreInstalledInRestaurant_WhenCityLocked` | `:161` | Con ciudad bloqueada se instalan las hojas 2 y 3 dentro del comedor (Y entre −5 y 3, X entre −8 y 7). |
| `PastelFragments_StayInCity_WhenCityOpen` | `:189` | Con ciudad abierta no se agrega nada al restaurante y las hojas 2/3 siguen en el reparto de `05_Vicuna`. |
| `PastelFragments_AreNotDuplicated_OnSecondPass` | `:217` | Una segunda pasada no duplica escondites. |

---

## 4. Verificación

- **Compilación:** `NOT_RUN` en esta sesión (sin terminal ni Unity). Revisión estática de firmas y usos.
- **Tests EditMode:** `NOT_RUN` por el mismo motivo; los 7 tests quedan listos para la sesión licenciada de Unity.
- **Escenas, arte, `.meta`, `SaveData.cs`:** sin cambios (verificado por el listado de archivos tocados).

---

## 5. Supuestos

1. `PhoneShopService` es el único canal de compra del teléfono (pedido directo, paquete y carrito); el evento se emite al confirmarse el cobro y guardado, no al retirar el paquete del buzón.
2. «Sin huerto» significa `QuestManager.IsCropsExpansionUnlocked() == false` (ExpansionManager o `save.unlockedExpansions`), el mismo criterio que el sorteo de diarias de la entrega LANZ1.
3. Las posiciones del comedor se eligieron por los límites de grilla (`GridManager.diningBounds 8..23 × 7..15`) y las mesas en (−5,−3), (−5,1), (3,−3), (3,1) con sus sillas; son triggers y no bloquean pasillos. Falta confirmación visual en Play Mode.
4. Con la ciudad bloqueada los escondites de 02/03 se crean en el restaurante; si el jugador ya los hubiera recogido en la ciudad, `SecretRecipeCache` los desactiva por fragmento ya coleccionado.

---

## 6. Pendientes / notas para revisión

1. Validar visualmente en Play Mode las dos posiciones nuevas del comedor (solape con decoración de muros) y el mensaje del tutorial comprando por teléfono.
2. La aceptación de arcos por teléfono y el cobro de `quest_elena_03` siguen dependiendo de la entrega LANZ1; sin ese canal, las hojas 2/3 son visibles pero no cobrables por sus requisitos.
3. Ejecutar la suite EditMode completa y confirmar que los tests existentes de tutorial, ciudad, teléfono y diarias siguen verdes.
4. Si dirección quiere el aviso del tutorial también cuando `exp_crops` se compra con el paso 0 activo, habría que refrescar el mensaje al desbloquear; hoy no se refresca.
