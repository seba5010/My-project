# EXP_KITCHEN — Determinación de `exp_kitchen` (¿legado, usado o bloqueante?)

- **Ámbito**: `Assets/_Projet/Scripts/Core/RestaurantBootstrap.cs`, `Assets/_Projet/Scripts/Managers/ExpansionManager.cs`, `Assets/_Projet/Scripts/Building/GridManager.cs`, `Assets/_Projet/Scripts/Core/Editor/*`, `Assets/_Projet/Resources/Expansions/*`, `Assets/_Projet/Scenes/02_Restaurant.unity` (solo lectura).
- **Origen**: auditoría `Reports/L1_04/nv_AUDIT_LANZAMIENTO.md` bloqueo 4 (línea 10) y `Reports/L4_12/LANZ/AUDIT_SOLO_RESTAURANTE.md:220`.
- **Fecha**: 2026-12-17 · **Agente**: subq-savant (SubQ Savant 1.4 Free).
- **Tarjeta**: `EXP_KITCHEN` no existe como tarjeta en `PLAN_LANZAMIENTO_JUGABILIDAD_2026_12.md` (llega por brief, marco VDC-L4-12, igual que MENU_PIES). No se inventó estado de tarjeta.
- **Cambios de código**: **ninguno**. Según la regla de la tarea, al estar `exp_kitchen` en uso (ExpansionManager y una prueba), no se modifica nada. Este informe documenta qué falta.

---

## 1. Veredicto

| Pregunta | Respuesta | Certeza |
|---|---|---|
| ¿Es legado? | **Parcialmente**: su integración de escena (sala, cartel serializado, misión, teléfono) es legado del layout anterior a la separación R37, pero **no está inerte**: se carga, se bloquea, se expone y se aplica en runtime. | Alta (por código y escena) |
| ¿Alguna misión la usa? | **No** | Alta |
| ¿Alguna UI la usa? | **No dedicada**. El cartel de expansión es la única puerta a `ExpansionUI` y se crea en runtime (no está serializado). | Alta (estático) / Media (runtime sin Play Mode) |
| ¿ExpansionManager la usa? | **Sí**, de forma genérica y específica: carga todos los `ExpansionSO` de `Resources`, bloquea su zona al inicio, y tiene una rama dedicada `targetZone == Kitchen`. | Alta |
| ¿La tienda del teléfono la usa? | **No** | Alta |
| ¿Alguna prueba la usa? | **Sí**: `BuildingTransactionsEditModeTests.T9` | Alta |
| ¿Un jugador puede quedar bloqueado por ella? | **No** para progresar. Sí hay un riesgo blando de gastar 47 630 CLP sin beneficio visible. | Alta |

No se considera "legado sin uso", por lo que **no se excluyó de ninguna lista ni se creó `ExpKitchenEditModeTests.cs`** (esa rama de la tarea es solo para el caso "legado sin uso").

---

## 2. Evidencia archivo:línea

### 2.1 El asset y su geometría

| Hecho | Evidencia |
|---|---|
| `exp_kitchen` existe con `expansionID: exp_kitchen`, `targetZone: 0` (Kitchen), `gridBounds (2,1,6,6)`, nivel 2, 47 630 de oro, 2 estrellas y posición de cartel `(-8.5,-8.5)` | `Assets/_Projet/Resources/Expansions/exp_kitchen.asset:15-29`; `targetZone` se lee contra `enum ZoneType { Kitchen, ... }` en `Assets/_Projet/Scripts/Building/GridManager.cs:6-16` |
| La cocina canónica ocupa `x 8..23, y 1..6` | `Assets/_Projet/Scripts/Building/GridManager.cs:51` (`kitchenBounds = new RectInt(8, 1, 16, 6)`) |
| El muro oeste lógico de la cocina está en `x = 7` | `Assets/_Projet/Scripts/Building/GridManager.cs:173-176` |
| Por tanto, el área de `exp_kitchen` (`x 2..7`) cae **fuera** de la cocina actual, al oeste del muro, en la zona negra exterior que R37/R18 exigen fuera del edificio interior | `exp_kitchen.asset:20-24` + `GridManager.cs:51,173-176` + AGENTS.md R37/R18 |

### 2.2 La escena `02_Restaurant.unity` (solo búsqueda, no editada)

| Hecho | Evidencia |
|---|---|
| Solo hay **4 carteles** serializados: `ExpansionSign_exp_crops`, `_terrace`, `_crafting`, `_market` | `Assets/_Projet/Scenes/02_Restaurant.unity:11325` (crops), `:5720` (terrace), `:3289` (crafting), `:20491` (market); `expansionData` en `:11358`, `:5753`, `:3322`, `:20524` |
| `exp_kitchen` **no aparece** en la escena: su GUID `d7f1945ab23146e2978baec34510ff91` solo existe en su propio `.meta` (búsqueda en todo el proyecto) | `Assets/_Projet/Resources/Expansions/exp_kitchen.asset.meta:2`; cero coincidencias en `.unity`/prefabs/otros assets |
| Solo hay 4 `RestaurantExpansionRoom`: `exp_terrace`, `exp_crafting`, `exp_crops`, `exp_market` | `02_Restaurant.unity:6057`, `:18295`, `:20339`, `:21619` |
| El `ExpansionManager` de la escena tiene la lista vacía, así que al arrancar carga **todas** las expansiones de `Resources` (incluida `exp_kitchen`) | `02_Restaurant.unity:13446-13447` (`allExpansions: []`) + `Assets/_Projet/Scripts/Managers/ExpansionManager.cs:46-53` |
| `buildMVPLayoutOnStart` está activo, así que el bootstrap corre en runtime | `02_Restaurant.unity:13419` + `Assets/_Projet/Scripts/Core/RestaurantBootstrap.cs:29,39-45` |

### 2.3 Quién la usa de verdad

| Sistema | ¿La usa? | Evidencia |
|---|---|---|
| **ExpansionManager** | **Sí** | Carga desde `Resources` (`ExpansionManager.cs:46-53`); bloquea su zona al iniciar (`:55-67`); al comprarse/cargarse aplica `ExpandKitchenArea` y piso (`:133-148`); genera el suelo de damero y quita muros lógicos (`:248-286`) |
| **RestaurantBootstrap (cartel runtime)** | **Sí**: si no existe `ExpansionSign_exp_kitchen`, lo crea en `(-8.5,-8.5)` con el sprite dedicado | `RestaurantBootstrap.cs:1252-1253` → `:2479-2503`; arte resuelto en `:2496-2499`. `GetOrFallbackSprite` quita `.png` y busca en `Resources/Construction/sign_expansion_kitchen` (`:1943-1957`) |
| **Prueba** | **Sí** | `Assets/_Projet/Scripts/Core/Editor/BuildingTransactionsEditModeTests.cs:157-180` (`T9_KitchenExpansion_ExpandsKitchenBoundsAndAllowsPlacement` carga `Expansions/exp_kitchen`) |
| **Economía / herramientas** | **Sí** | `ChileEconomyPrices.cs:110-113` (precio 476 300) y `:229-233`; `EconomySimulator.cs:81`; documentado en `PRECIOS_PROPUESTA_V1.md:278,326,350,492` |
| **Misiones** | **No** | Las únicas misiones `UnlockExpansion` apuntan a `exp_crops` (`Resources/Quests/quest_lucas_03.asset:20`) y `exp_terrace` (`quest_lucas_terrace.asset:20`, `story_09_ampliar.asset:20`) |
| **Teléfono** | **No** | Sin coincidencias de "Expansion" en `Phone*.cs` ni en `Assets/_Projet/Scripts/Phone` |
| **UI** | **No dedicada** | `ExpansionUI` se abre solo desde un `ExpansionSign` (`Assets/_Projet/Scripts/Building/ExpansionSign.cs:55-83`); no hay catálogo de expansiones en HUD ni en el teléfono |
| **Save / Álbum / Radio** | **Genérica**: si una partida tiene `exp_kitchen` desbloqueada, aparece por ID en `unlockedExpansions` | `SaveData.cs:354-355`; `AlbumService.cs:505-511`; `CustomRadioManager.cs:593-599`; `RestaurantFacadeStage.cs:65-83` |

### 2.4 Documentación que la trata como viva

- `BACKLOG_MAESTRO_ACTIVO.md:86` (`VDC-UAT-034`, `ACEPTADA_TECNICA`): la expansión transaccional se verificó con `exp_crops, exp_crafting, exp_terrace, exp_kitchen, exp_market`.
- `AUDIT_SOLO_RESTAURANTE.md:17`: el auditor asumió las 5 `ExpansionSO` comprables dentro de `02_Restaurant`.
- En contra: AGENTS.md R37 y §4.6 hablan canónicamente de **4** expansiones (`exp_crops`, `exp_terrace`, `exp_crafting`, `exp_market`), y la escena solo tiene esas 4 salas y 4 carteles.

---

## 3. ¿Puede un jugador quedar bloqueado por `exp_kitchen`?

**No para progresar.** Análisis:

1. `isUnlocked` solo restringe **colocación** de muebles (`GridManager.cs:254-275`, `:370-380`), no el caminar: `IsWalkable` solo consulta `isWalkable` (`GridManager.cs:328-332`). El pathfinding no consulta `isUnlocked` (solo aparece en `GridManager` y `BuildManager.cs:2237`).
2. El bloqueo inicial de `exp_kitchen` (`x 2..7, y 1..6`, `ExpansionManager.cs:55-67` vía `LockZoneArea`, `GridManager.cs:399-412`) no cubre la cocina actual (`x 8..23`) ni el comedor (`x 8..23, y 7..15`) ni el mercado (`y 19..23`). Está detrás del muro oeste.
3. Sí se solapa en la fila `y = 6` con `exp_crops` (`x 0..7, y 6..15`). No bloquea: al cargar una partida con `exp_crops` comprada, `LoadFromSaveData` se ejecuta **después** del bloqueo y vuelve a desbloquear el área (`ExpansionManager.cs:40-44, 219-236`); al comprarla, `UnlockZoneArea` hace lo mismo (`:133-147`).
4. Ninguna misión exige comprarla, así que no hay bloqueo de progresión.

**Riesgo blando (no bloqueo)**: el cartel creado en runtime permite comprarla por 47 630 CLP (el precio del asset; el capital inicial es 250 000). Al comprarla se pinta un piso de damero de 6×6 en `(-11,-8)` con `sortingOrder -50`, fuera de la huella del edificio y sin que la cámara expanda sus límites (la cámara solo suma `RestaurantExpansionRoom`, `CameraController2D.cs:383-404`), por lo que el dinero se gastaría sin un beneficio visible. No se verificó en Play Mode.

---

## 4. Qué falta (cartel, sala, arte)

- **Cartel**: falta el `ExpansionSign_exp_kitchen` **serializado** en `02_Restaurant.unity` (los otros 4 sí están). En runtime el bootstrap lo crea (`RestaurantBootstrap.cs:2479-2503`), pero su posición `(-8.5,-8.5)` coincide con el muro `Wall_Left` (`02_Restaurant.unity:20927` posición `(-8.5,-3.5)`; `:20977` collider `1×15`, es decir `x -9..-8, y -11..4`). La alcanzabilidad del trigger no está validada.
- **Sala**: falta la habitación. No hay `RestaurantExpansionRoom` para `exp_kitchen`, ni muros/puerta/bloqueador/piso de sala, ni integración con los límites de cámara. Su `gridBounds` cae fuera del edificio interior (R37/R18), en zona negra.
- **Misión / teléfono**: no hay misión ni entrada de tienda que la requiera o la ofrezca.
- **Arte**: **NO falta** para el cartel: `sign_expansion_kitchen.png` existe en `Assets/_Projet/Art/Construction/` y en `Assets/_Projet/Resources/Construction/`, y el asset tiene icono asignado (`exp_kitchen.asset:18`). Si se decide integrarla como sala, haría falta arte de sala (muros/puerta) a cargo de Codex; este agente no dibuja PNG.

---

## 5. Cambios realizados

**Ninguno.** No se tocó código, escena, arte, `.meta` ni `SaveData.cs`. No se creó `ExpKitchenEditModeTests.cs` porque esa rama aplica solo a "legado sin uso".

**Recomendación para dirección (sin ejecutar)**: decidir con el propietario entre (a) integrarla formalmente (cartel serializado, sala con `RestaurantExpansionRoom`, límites de cámara, misión/teléfono y arte de sala), o (b) ocultarla al jugador en el generador de carteles de `RestaurantBootstrap` y en la lista de `ExpansionManager`, conservando el asset para `BuildingTransactionsEditModeTests.T9` y las herramientas de economía. La opción (b) sería el arreglo mínimo, pero es una decisión de producto que esta sesión no tomó.

---

## 6. Limitaciones

- No se ejecutó Unity (regla de la tarea): el runtime del cartel y la alcanzabilidad del trigger son conclusiones de lectura de código, no de Play Mode.
- La escena se leyó solo para buscar; no se editó.
- No se corrieron las suites EditMode; `BuildingTransactionsEditModeTests.T9` no se ejecutó en esta sesión (`NOT_RUN`).

---

## 7. EXP_KITCHEN2 (2026-12-17) — cierre mínimo: dejar de venderla hasta que tenga sala

**Decisión de dirección**: `exp_kitchen` **no se vende** hasta que exista su sala interior. Hoy el jugador gastaría 47 630 de oro sin ver nada (sin sala, sin muros, sin puerta y sin expansión de cámara). No se borra el asset, no se toca el arte y no se devuelve dinero a partidas antiguas.

### 7.1 Cambios realizados

| Archivo | Cambio |
|---|---|
| `Assets/_Projet/Scripts/Building/ExpansionCatalogGate.cs` (NUEVO) | Compuerta única del catálogo. `KitchenExpansionID = "exp_kitchen"`, bandera única `KitchenExpansionSellable = false`, motivo canónico `NotSellableReason` y `IsSellable(id)`. Reactivar la venta = poner la bandera en `true`. |
| `Assets/_Projet/Scripts/Core/RestaurantBootstrap.cs` | `SpawnInitialExpansionSigns()` omite `exp_kitchen` antes de crear su `ExpansionSign` runtime (comentario con el motivo y la bandera). |
| `Assets/_Projet/Scripts/Managers/ExpansionManager.cs` | Cambio mínimo en `CanUnlockExpansion`: si `ExpansionCatalogGate.IsSellable` es falso, devuelve `false` con el motivo canónico antes de mirar nivel, monedas o maestría. `UnlockExpansion` ya pasa por ahí, así que es la única compuerta de compra. |
| `Assets/_Projet/Scripts/Core/Editor/ExpKitchenEditModeTests.cs` (NUEVO) | 3 pruebas EditMode (cartel no creado, compra rechazada, save antiguo con `exp_kitchen` comprada carga y se conserva al re-guardar). |
| `Assets/_Projet/Scripts/Core/Editor/ExpKitchenEditModeTests.cs` (FIX UNITY 6) | `CollectSignInstanceIds` y `CollectSpawnedSigns`: `sign.gameObject.GetInstanceID()` (obsoleto CS0619 en Unity 6) reemplazado por `sign.gameObject.GetEntityId()`; `HashSet<int>` cambiado a `HashSet<ulong>` para que compile en Unity 6 (pasada 40). |
| `Assembly-CSharp.csproj` / `Assembly-CSharp-Editor.csproj` | Líneas `<Compile Include>` de los dos archivos nuevos (artefactos generados por Unity). |

### 7.2 Rutas de compra auditadas

- **Cartel de expansión → `ExpansionUI` → `ExpansionManager.UnlockExpansion`**: es la única ruta de compra en runtime (`ExpansionUI.cs:243`). El cartel runtime ya no se crea y `UnlockExpansion` rechaza por `CanUnlockExpansion`.
- **Tienda del teléfono**: no ofrece expansiones (sin referencias a `Expansion` en `Scripts/Phone`).
- **BuildUI**: no ofrece expansiones (sin referencias en `Scripts/UI/BuildUI.cs`).
- **Listas que ve el jugador**: `ExpansionManager.GetAllExpansions()` solo la consumen Álbum (`AlbumService.cs:511`), Radio personalizada (`CustomRadioManager.cs:599`) y fachada del restaurante (`RestaurantFacadeStage.cs:77`); no venden nada.
- **Carga de partidas**: `ExpansionManager.LoadFromSaveData` aplica `ApplyExpansion` directamente y **no** consulta la compuerta, así que un save con `exp_kitchen` comprada sigue funcionando igual (se conserva el ID, el piso de damero y el estado desbloqueado).

### 7.3 Preservado explícitamente

- `Assets/_Projet/Resources/Expansions/exp_kitchen.asset` y su `.meta`, su icono y `sign_expansion_kitchen.png` intactos.
- `Assets/_Projet/Scenes/02_Restaurant.unity`, `SaveData.cs`, arte PNG y `.meta` sin tocar.
- `BuildingTransactionsEditModeTests.T9` sigue cubriendo el asset y `ExpandKitchenArea`.

### 7.4 Limitaciones y pendientes

- No se ejecutó Unity ni se compiló (regla del brief): las 3 pruebas quedan `NOT_RUN` para la corrida EditMode de Claude.
- `RestaurantSceneSetupEditor.SpawnEditorExpansionSigns` (`:2726`) seguiría creando un cartel serializado de `exp_kitchen` si se regenera la escena desde el editor; no se tocó por estar fuera del alcance/coordinación. Aun así, la compra quedaría bloqueada por la compuerta de `ExpansionManager`.
- Para reactivar la venta falta la sala interior real (`RestaurantExpansionRoom`, muros, puerta, piso y límites de cámara) y arte de sala (Codex).
