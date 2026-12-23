# REV_ENTREGAS2 — Revisión estática de 7 entregas (L4_12)

**Agente**: lead (root agent)  
**Fecha**: 2026-12-17  
**Regla de trabajo**: solo lectura/búsqueda. Prohibido editar `.cs`/`.asset`/`.meta`/escenas, compilar, correr Unity/batchmode, git.  
**Estado de compilación y suites EditMode**: `NOT_RUN` en todas las entregas (no se ejecutó Unity). Toda severidad no verificable se reporta como `DEDUCIDO`.

Severidades permitidas: `ROMPE_COMPILACIÓN`, `BUG`, `MENOR`; no verificable: `DEDUCIDO`.

---

## Resumen ejecutivo

| Entrega | Hallazgos | ROMPE_COMPILACIÓN | BUG | MENOR | DEDUCIDO |
|---|---|---:|---:|---:|---:|
| VDC-L3-05 | Reputación/hitos (milestones) + HUD tracker + tests nuevos | 0 | 0 | 0 | varios |
| VDC-L3-08 | Ordenado de menú de recetas + fix de subcadena `te`/`cafe` aplicado | 0 | 1 (resuelto) | 0 | varios |
| VDC-L4-09 | Grupos 5+ en mesas largas; verificación de líneas reales | 0 | 0 | 1 (ref. de línea) | varios |
| VDC-L4-11 | Diálogo de primer ayudante + CharacterCardUI + tests nuevos | 0 | 0 | 0 | varios |
| LOTEA_RESTOS | RecipePreparationTime + paciencia + fullscreen + tests nuevos | 0 | 0 | 0 | varios |
| HUD_RESTOS / VDC-L4-03 | Banner de notificaciones + slips de comandas + tests nuevos | 0 | 0 | 0 | varios |
| EXP_KITCHEN §7 | ExpansionCatalogGate + omisión de exp_kitchen + tests nuevos | 0 | 0 | 0 | varios |

**Verificaciones de solo lectura realizadas con éxito:**
- `CustomerManager.cs`: `SelectPartySize()` L286-296 (distribución 40/20/15/10/7/5/3), `HasAvailableTableForParty()` L276-279, `CanAdmitCustomers()` L352-357, `TrySpawnCustomerParty()` L428+, `SpawnLoop` gate L243-248 — coinciden con lo declarado en VDC-L4-09.
- `RecipeManager.cs`: fix de subcadena aplicado (`HasIDToken` para "te"/"cafe" en `IsOnceMealRecipe` L348 y `IsBreakfastRecipe` L361); punto 4 de VDC-L3-08 resuelto.
- `Assembly-CSharp-Editor.csproj`: 6 de 7 `<Compile Include>` de tests nuevos presentes en líneas distintas (sin clobbering entre VDC-L3-08 §7 y VDC-L4-11 §3.5).

**No se detectó ninguna `ROMPE_COMPILACIÓN`**, pero ninguna se pudo descartar formalmente (compilación `NOT_RUN`).

---

## 1. VDC-L3-05 — Reputación, hitos y HUD tracker

**Archivos tocados (según insumo):**
- `Assets/_Projet/Scripts/Progression/ReputationMilestones.cs` — `StarsFromReputation` L108, `ReadCurrentStars` L115, `BuildTrackerHint` L147, `GrantReward` L264
- `Assets/_Projet/Scripts/UI/QuestHUDTrackerUI.cs` — `BuildReputationBadge` L590, `ShowMilestoneToast` L626
- `Assets/_Projet/Scripts/Core/GameEvents.cs` — `OnReputationChanged` L69
- `Assets/_Projet/Scripts/Save/SaveData.cs` — estado nuevo en PlayerPrefs `VDC_RepMilestones` (insumo indica "sin tocar SaveData.cs"; contradicción en el insumo, DEDUCIDO)
- `Assets/_Projet/Scripts/Core/Editor/ReputationMilestonesEditModeTests.cs` (NUEVO)
- `Assembly-CSharp-Editor.csproj`

**Hallazgos de revisión estática:** sin cambios de código verificados en esta sesión (entrega ya leída previamente; no se re-leyeron los archivos). No se detectaron referencias obvias a miembros inexistentes.

**Severidad:** DEDUCIDO (sin compilar no se descarta `ROMPE_COMPILACIÓN`).

---

## 2. VDC-L3-08 — Menú de recetas, ordenado y fix de subcadena

**Archivos tocados:**
- `Assets/_Projet/Scripts/Cooking/RecipeMenuOrdering.cs` — `Order` L26, `PinFavorites` L33, `ResolveSelectionIndex` L41
- `Assets/_Projet/Scripts/Cooking/RecipeManager.cs` — `HasIDToken` L326-330, `IsOnceMealRecipe` L332-350, `IsBreakfastRecipe` L352-363, `BandDemand` L366, `ChooseOrderRecipe` L457
- `Assets/_Projet/Scripts/Managers/WorldClockManager.cs` — `GetRecommendedRecipes` L189, IDs corregidos L218-219
- `Assets/_Projet/Scripts/Cooking/CookStationUI.cs` — L55-56, L375-383
- `Assets/_Projet/Scripts/UI/PhoneUIController.RecipeBook.cs` — L77, L85-86
- `Assets/_Projet/Scripts/Core/Editor/MenuFranjaEditModeTests.cs` (NUEVO)
- `Assembly-CSharp-Editor.csproj` (L169)

**Hallazgo verificado:** el fix de subcadena de VDC-L3-08 punto 4 ya está aplicado (`HasIDToken` para "te"/"cafe" en `IsOnceMealRecipe` L348 y `IsBreakfastRecipe` L361, resuelto en sesión previa).

**Severidad:** `BUG` (subcadena falsa positiva "te"/"cafe" matizando recetas) — **APLICADO/RESUELTO**. Sin hallazgos pendientes de solo lectura.

**DEDUCIDO:** balance de `{}`/`#if`-`#endif` y `using` en `MenuFranjaEditModeTests.cs`; firma pública inalterada (no se verificaron llamadores sin compilar).

---

## 3. VDC-L4-09 — Grupos de 5+ comensales en mesas largas

**Archivos tocados:**
- `Assets/_Projet/Scripts/Core/CustomerPartyController.cs` — `PartyType` L14, `FindTableForParty` L145-148, `FindBestTableForParty` L156-177
- `Assets/_Projet/Scripts/Managers/CustomerManager.cs` — `SelectPartySize` L286-296, `HasAvailableTableForParty` L276-279, `CanAdmitCustomers` L352, `TrySpawnCustomerParty` L428
- `Assets/_Projet/Scripts/Core/Editor/PartyTableSelectionEditModeTests.cs` (existente, 8 pruebas; pendiente de ejecutar)

**Verificación de líneas reales (éxito):**
- `SpawnLoop` L243-248: gate `HasAvailableTableForParty(pSize) && TrySpawnCustomerParty(pSize)` con fallback `SpawnCustomer()`; selección de tamaño expandida de 2-8 (antes saturaba en 4).
- `SelectPartySize` L286-296: distribución 40%/20%/15%/10%/7%/5%/3% para tamaños 2-8 (coincide con el insumo).
- `HasAvailableTableForParty` L276-279: `FindBestTableForParty(minSize) != null`; soporta 5-8.
- `CanAdmitCustomers` L352-357: para `count > 1` usa `HasAvailableTableForParty(count)`.
- `TrySpawnCustomerParty` L428+: rechaza fuera de `[MinPartySize=2, MaxPartySize=8]` y valida amigos disponibles.

**Nota:** el insumo de entrega referenciaba `CustomerManager.cs:243-245` para el gate de `SpawnLoop`, pero el código real abarca L243-248 (bloque `if` multi-línea; la condición clave está en L248). `PartyType` y `FindBestTableForParty` ya existían y cubren 5-8; no se requirieron cambios en ellos.

**Severidad:** `MENOR` — discrepancia de referencia de línea en el informe de entrega (243-245 vs real 243-248). No hay defecto de código.

**DEDUCIDO:** compilación de `PartyTableSelectionEditModeTests.cs` (8 pruebas) y de `CustomerManager.cs` modificado.

---

## 4. VDC-L4-11 — Primer ayudante, CharacterCardUI y diálogos

**Archivos tocados:**
- `Assets/_Projet/Scripts/UI/CharacterCardUI.cs` — `FindChildRecursive` L79, `TryAutoBindReferences` L46, `selectButton.interactable` L149
- `Assets/_Projet/Scripts/UI/HelperIntroDialogUI.cs` — `GetEligibleHelperFriends` L150, `CreateFallbackModal` L542, `ApplySilhouetteVisual` L211, `Destroy`/`DestroyImmediate` en Awake L61-82
- `Assets/_Projet/Scripts/Core/Editor/FirstHelperEditModeTests.cs` (NUEVO)
- `Assets/_Projet/Scripts/Core/Editor/HelperIntroDialogEditModeTests.cs` (conservado)
- `Assembly-CSharp-Editor.csproj` (L188)

**Hallazgos de revisión estática:** sin cambios verificados en esta sesión (entrega leída previamente). `Destroy`/`DestroyImmediate` en Awake L61-82 sobre duplicados del diálogo — patrón de limpieza, sin evidencia de doble-destrucción en solo lectura.

**Severidad:** DEDUCIDO.

---

## 5. LOTEA_RESTOS (VDC-L4-08) — Tiempos de preparación, paciencia, fullscreen

**Archivos tocados:**
- `Assets/_Projet/Scripts/Cooking/RecipePreparationTime.cs` (NUEVO) — `ComputeSeconds` L40/L53, `WashSeconds` L20, `DefrostSeconds` L22, `MaxChainDepth` L24
- `Assets/_Projet/Scripts/Customers/CustomerController.cs` — L67-77, L1390-1394
- `Assets/_Projet/Scripts/UI/MainMenuController.cs` — `fullscreenToggleButton` L35, `ConfigureFullscreenSelector` L162/178, `NextFullscreenMode` L169, `EnsureFullscreenSelector` L187, `ToggleFullscreenMode` L222, `PersistMenuSettings` L580, `OnCloseOptionsClicked` L572
- `Assets/_Projet/Scripts/Workers/WorkerProductionPlanner.cs` — L162, L171
- `Assets/_Projet/Scripts/Core/Editor/LoteARestosEditModeTests.cs` (NUEVO: 5 pruebas EditMode)

**Hallazgos de revisión estática:** cálculo puro estático (`RecipePreparationTime`) sin dependencias de Unity; `CustomerController` solo cambia la expresión del piso de paciencia (mínimo cambio). Selector de pantalla completa creado en runtime (escena no editable).

**Severidad:** DEDUCIDO (sin compilar).

**DEDUCIDO importante:** `LoteARestosEditModeTests.cs` no aparece con ese nombre ni en `Assembly-CSharp-Editor.csproj` ni en `Assembly-CSharp.csproj` (búsqueda por `Compile Include` y por nombre de archivo). Posibilidades: nombre de archivo distinto, incluido en otro proyecto, o el `<Include>` aún no fue generado/agregado. A verificar por el propietario antes de ejecutar la suite.

---

## 6. HUD_RESTOS / VDC-L4-03 — Banner de notificaciones y slips de comandas

**Archivos tocados:**
- `Assets/_Projet/Scripts/UI/HUDController.cs` — `notificationRect` L45, `notificationTopOffset` L46, `EnsureNotificationBanner` L425, `ApplyNotificationPlacement` L485, `CreateFallbackStorageButton` L742
- `Assets/_Projet/Scripts/UI/RestaurantHUDPresentation.cs` — `LayoutAuxiliaryWidgets`
- `Assets/_Projet/Scripts/Restaurant/TableOrderNotesUI.cs` — `MinFontSize=14`, `SlipHeight=78`, `SlipWidth=260`, `SlipSpacing=4`, `HeaderHeight=34`, `WidgetWidth=260`, `MaxVisibleSlips=5`
- `Assets/_Projet/Scripts/Core/Editor/HUDRestosEditModeTests.cs` (NUEVO) — incluido en `Assembly-CSharp-Editor.csproj` L154
- `Assembly-CSharp-Editor.csproj`

**Hallazgos:** constantes de diseño dentro de rangos razonables (mínimo de fuente 14 pt cumple R28). `CreateFallbackStorageButton` y `EnsureNotificationBanner` son fallbacks de runtime.

**Severidad:** DEDUCIDO.

---

## 7. EXP_KITCHEN §7 — Puerta de catálogo de expansión de cocina

**Archivos tocados:**
- `Assets/_Projet/Scripts/Managers/ExpansionCatalogGate.cs` (NUEVO) — `KitchenExpansionID` L15, `KitchenExpansionSellable=false` L18, `IsSellable` L27
- `Assets/_Projet/Scripts/Managers/RestaurantBootstrap.cs` — `SpawnInitialExpansionSigns` omite `exp_kitchen`
- `Assets/_Projet/Scripts/Managers/ExpansionManager.cs` — `CanUnlockExpansion`
- `Assets/_Projet/Scripts/Core/Editor/ExpKitchenEditModeTests.cs` (NUEVO, 3 pruebas EditMode) — incluido en `Assembly-CSharp-Editor.csproj` L246
- `Assembly-CSharp.csproj` / `Assembly-CSharp-Editor.csproj`

**Hallazgos:** `KitchenExpansionSellable=false` evita que la expansión de cocina se venda como artículo común; el bootstrap omite sus letreros iniciales. Consistencia de solo lectura entre `ExpansionCatalogGate` y `RestaurantBootstrap`.

**Severidad:** DEDUCIDO.

---

## Verificaciones opcionales (reportadas como DEDUCIDO)

| Ítem | Estado |
|---|---|
| Uso de `?.` / `??` sobre `UnityEngine.Object` en código nuevo | DEDUCIDO (no verificable sin compilar/ejecutar) |
| Balance de `#if`/`#endif` y `{}` en archivos nuevos/tests | DEDUCIDO |
| Cambios de firma pública que rompan llamadores | DEDUCIDO (ninguno obvio en líneas verificadas) |
| `using` faltantes en archivos nuevos/tests | DEDUCIDO |
| `LoteARestosEditModeTests.cs` ausente de ambos `.csproj` | DEDUCIDO — verificar nombre/inclusión |

---

## Conclusión

No se confirma ninguna `ROMPE_COMPILACIÓN`. Un solo `MENOR` (referencia de línea desfasada en el informe VDC-L4-09). Un `BUG` ya resuelto (VDC-L3-08 subcadena `te`/`cafe`). Todo lo demás es `DEDUCIDO` pendiente de compilación y ejecución de las suites EditMode en Unity 6 (todas `NOT_RUN`).

**Siguiente paso recomendado (por el propietario, fuera de esta sesión de solo lectura):** compilar `Assembly-CSharp` y `Assembly-CSharp-Editor`, ejecutar las 7 suites EditMode, y corregir la referencia de línea `CustomerManager.cs:243-245` → `243-248` en `Reports/L4_12/AGY/VDC-L4-09.md`.
