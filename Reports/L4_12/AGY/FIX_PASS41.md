# FIX_PASS41 — Corrección de 3 fallos (QuestSO Historias, recetas ocultas, armonización de acompañantes)

**Proyecto:** Villa del Chef · **Agente:** dsh (PROGRAMAR) · **Fecha:** 2026-12-18  
**Unity ejecutado:** NO (verificación estática por instrucción)

---

## 1. Archivos creados / modificados

### Nuevos (4 pares `.asset` + `.meta` con GUID único de 32 hex)
- `Assets/_Projet/Resources/Quests/HistoriasRestaurante/quest_hist_03_fix.asset`
- `Assets/_Projet/Resources/Quests/HistoriasRestaurante/quest_hist_03_fix.asset.meta` (`guid: b41f03a1c2d3e4f5061728394a5b6c7d`)
- `Assets/_Projet/Resources/Quests/HistoriasRestaurante/quest_hist_05_fix.asset`
- `Assets/_Projet/Resources/Quests/HistoriasRestaurante/quest_hist_05_fix.asset.meta` (`guid: b41f05a1c2d3e4f5061728394a5b6c7e`)
- `Assets/_Projet/Resources/Quests/HistoriasRestaurante/quest_hist_16_fix.asset`
- `Assets/_Projet/Resources/Quests/HistoriasRestaurante/quest_hist_16_fix.asset.meta` (`guid: b41f16a1c2d3e4f5061728394a5b6c7f`)
- `Assets/_Projet/Resources/Quests/HistoriasRestaurante/quest_hist_19_fix.asset`
- `Assets/_Projet/Resources/Quests/HistoriasRestaurante/quest_hist_19_fix.asset.meta` (`guid: b41f19a1c2d3e4f5061728394a5b6c80`)

### Modificados
- `Assets/_Projet/Resources/Quests/HistoriasRestaurante/quest_hist_11.asset` — `targetID: rec_cazuela` → `rec_cazuela_pollo`
- `Assets/_Projet/Resources/Quests/HistoriasRestaurante/quest_hist_17.asset` — `targetID: rec_cazuela` → `rec_cazuela_pollo`
- `Assets/_Projet/Scripts/Managers/RecipeManager.cs` — Factor C (armonización de mesa con postre)

### No tocados
- `rec_cazuela.asset` ni ninguna otra receta.
- `.meta` existentes, `QuestSO` canónicos preexistentes, escenas, arte, tests, paquetes, backend/plaza/construcción/milagros/afinidad.
- No se borraron ni movieron archivos.

---

## 2. Fallo 1 — `NoQuestPointsToHiddenRecipe`

**Causa real:** las quests `quest_hist_11` y `quest_hist_17` tenían `targetID: rec_cazuela`, que es una receta con `hiddenInV1: 1` (`rec_cazuela.asset:43`). Además, al recuperar la carga de `quest_hist_05` (ver fallo 2), su asset original también apuntaba a `rec_cazuela`, por lo que su copia cargable (`quest_hist_05_fix`) se corrigió igualmente para no reaparecer como infractor.

**Receta elegida:** `rec_cazuela_pollo` (`Assets/_Projet/Resources/Recipes/rec_cazuela_pollo.asset`)
- `hiddenInV1: 0` (visible; `RecipeManager.IsHiddenInV1(recipe)` devuelve false).
- `icon` no nulo: GUID `9d059565293b454b8741b2ccac972d73` → `Art/Food/InUse/PreparedDishes/rec_cazuela_pollo.png.meta`.
- `recipeID: rec_cazuela_pollo`, `recipeName: Cazuela de Pollo de Campo`, `category: 0` (PlatoPrincipal), `requiredStation: 0`, `unlockLevel: 8`.
- Encaja semánticamente con las historias de cazuela (título/descripción se conservan).

**Cambio:** sólo se cambió `targetID` en `quest_hist_11.asset`, `quest_hist_17.asset` y en la nueva copia `quest_hist_05_fix.asset`. No se modificó `rec_cazuela.asset` ni otras recetas.

---

## 3. Fallo 2 — `CarganTodasLas20HistoriasDelRestaurante` (esperaba 20, cargó 16)

**Causa real verificada antes de crear nada:** de los 20 `.meta` existentes bajo `Resources/Quests/HistoriasRestaurante`, 4 tenían `guid` con longitud inválida (no 32 hex), por lo que Unity no importa/carga esos 4 assets (20 − 4 = 16 cargados):

| Archivo `.meta` | GUID actual | Longitud | Consecuencia |
|---|---|---:|---|
| `quest_hist_03.asset.meta` | `0011223344556677889900aabbccddeeff` | 34 | asset ignorado |
| `quest_hist_05.asset.meta` | `11223344556677889900aabbccddeeff00` | 34 | asset ignorado |
| `quest_hist_16.asset.meta` | `ccaddeeff010203040506070809000102` | 33 | asset ignorado |
| `quest_hist_19.asset.meta` | `f010203040506070809000102030405` | 31 | asset ignorado |

Los otros 16 `.meta` tienen GUID de 32 hex y sus assets sí cargan (16), coincidiendo exactamente con el fallo reportado. Los assets `.asset` en sí tenían `m_Script` correcto (`guid: a8f6fc367763c88409678cdcc8338cf9`, `QuestSO`), `questType: 16`, `category: 0`, `isPartOfArc: 1`, `parentArcID: historias_restaurante`, `requiredLevel` 1–9 e IDs únicos.

**Decisión respetando la prohibición de editar `.meta` existentes:** no se modificaron esos 4 `.meta` ni se borraron/movieron los assets originales. Se crearon 4 pares nuevos `.asset` + `.meta` con GUID único válido de 32 hex (`quest_hist_03_fix`, `quest_hist_05_fix`, `quest_hist_16_fix`, `quest_hist_19_fix`), cada uno con el `questID` canónico `quest_hist_03`, `quest_hist_05`, `quest_hist_16`, `quest_hist_19` y los mismos campos que el asset original. Con los 16 existentes cargables + 4 nuevos cargables = 20 quests `quest_hist_*` cargadas por `Resources.LoadAll<QuestSO>("Quests/HistoriasRestaurante")`.

**Ajuste adicional en la copia de 05:** `quest_hist_05_fix.asset` usa `targetID: rec_cazuela_pollo` (el original apuntaba a la receta oculta `rec_cazuela`, que habría hecho fallar `NoQuestPointsToHiddenRecipe` al cargarse).

---

## 4. Fallo 3 — `CompanionWithDessert_HarmonizesWithDessertOrTeaOverHeavyStew`

**Test leído:** `Assets/_Projet/Scripts/Core/Editor/TableOrderCohesionAndVariationEditModeTests.cs:121-140`.  
Prueba 100 iteraciones de `RecipeManager.ChooseOrderRecipe(candidates: [cazuela(PlatoPrincipal), cake(Postre), tea(Bebida)], tableCompanionDish: cakeRecipe)`. Exige `sweetOrTeaCount > 90` y `cazuelaCount <= 10`. No se modificó el test.

**Causa real en la lógica del juego (`RecipeManager.cs:457-569`):** en la rama de armonización con acompañante `Postre` (Factor C, líneas 511-532), el plato principal no-OnOnce sólo se penalizaba con `weight *= 0.05f`. En franja `Almuerzo` (`WorldClockManager` nulo → `interval = Almuerzo`): cazuela ≈ `4.0 * 0.05 = 0.20`, queque ≈ `0.05 * 3.5 = 0.175`, té ≈ `0.8 * 2.5 = 2.0`; la probabilidad de elegir cazuela era ≈8.4%, lo que hace que en 100 tiradas supere a menudo el límite de 10 (`cazuelaCount <= 10`), incumpliendo también `sweetOrTeaCount > 90`.

**Cambio realizado en `RecipeManager.cs` (sólo Factor C, rama `tableCompanionDish.category == RecipeCategory.Postre`):**
- Plato principal no-OnOnce (`!IsOnceMealRecipe`): `weight *= 0.05f` → `weight *= 0.005f` (suprime cazuelas/guisos pesados en mesa de postre/once).
- Postre: `weight *= 3.5f` → `weight *= 4.0f`.
- Bebida: `weight *= 2.5f` → `weight *= 3.0f`.
- Plato principal Once (`IsOnceMealRecipe == true`) se mantiene en `1.5f`.

Con la franja Almuerzo: cazuela ≈ `4.0 * 0.005 = 0.02`, queque ≈ `0.05 * 4 = 0.20`, té ≈ `0.8 * 3 = 2.4` → probabilidad de dulce/bebida ≈99.2%, cazuela ≈0.8%. Los demás Factores A/B/D y el resto de `ChooseOrderRecipe` quedan intactos, preservando las otras pruebas (`CompanionWithMainDish...`, `CrossTableRotation...`).

---

## 5. Lista de grep / miembros verificados

Miembros y símbolos usados verificados con grep en el código/datos reales antes de editar:
- `RecipeManager.ChooseOrderRecipe` — `RecipeManager.cs:457` (firma existente), llamadas en `CustomerController.cs:2012,2034,2052`.
- `RecipeManager.IsHiddenInV1` — `RecipeManager.cs:213` (`recipe != null && recipe.hiddenInV1`).
- `RecipeManager.IsOnceMealRecipe` — `RecipeManager.cs:332`.
- `RecipeSO.hiddenInV1` — `RecipeSO.cs:70`.
- `RecipeSO.icon`, `recipeID`, `unlockLevel`, `finishedDishSprite` — `RecipeSO.cs:44-68`.
- `RecipeCategory.Postre`, `RecipeCategory.Bebida`, `RecipeCategory.PlatoPrincipal`, `RecipeCategory.Acompanamiento` — `RecipeSO.cs:14-20`.
- `tableCompanionDish.category`, `recipe.category`, `weight`, `Random.value`, `Mathf.Max`, `IsRecipeOrderable` — `RecipeManager.cs:467-562`.
- `QuestManager.IsCityBoundDailyQuest`, `QuestSO.questID/questType/category/isPartOfArc/parentArcID/requiredLevel/targetID` — usados por `HistoriasCocinaEditModeTests.cs` y `CoherenceFixesEditModeTests.cs`.

Greps ejecutados (resultados relevantes):
- `grep NoQuestPointsToHiddenRecipe|CarganTodasLas20HistoriasDelRestaurante|CompanionWithDessert_HarmonizesWithDessertOrTeaOverHeavyStew` → 3 tests localizados.
- `grep hiddenInV1: 1` en `Resources/Recipes` → 6 recetas ocultas: `rec_apple_pie`, `rec_burger`, `rec_cazuela`, `rec_hotdog`, `rec_mote_con_huesillos`, `rec_pastel_de_choclo`.
- `grep targetID:` en `HistoriasRestaurante` → antes: 05/11/17 apuntaban a `rec_cazuela`; después: 11 y 17 → `rec_cazuela_pollo`; copia 05 → `rec_cazuela_pollo`; ninguna otra quest apunta a receta oculta.
- `grep 9d059565293b454b8741b2ccac972d73` → `rec_cazuela_pollo.asset` + `rec_cazuela_pollo.png.meta` existentes (icono válido).
- `grep` de los 4 GUID nuevos `b41f03a1...`, `b41f05a1...`, `b41f16a1...`, `b41f19a1...` → sin coincidencias previas; únicos en sus nuevos `.meta`.
- `grep guid:` en `HistoriasRestaurante` → 4 GUID inválidos por longitud (03, 05, 16, 19) y 16 válidos; nuevos `_fix` con GUID de 32 hex.
- `grep recording/ChooseOrderRecipe` → `RecordTableOrder`, `ClearRecentTableOrders`, `RecentTableOrderIDs` intactos (`RecipeManager.cs:307-323`).

---

## 6. Verificación estática final

- `quest_hist_11.asset` y `quest_hist_17.asset`: `targetID: rec_cazuela_pollo` (visible, icono no nulo).
- `quest_hist_05_fix.asset`: `targetID: rec_cazuela_pollo`; `quest_hist_03_fix/16_fix/19_fix`: `rec_completo_italiano`, `rec_empanada_pino`, `rec_humitas` (todas visibles).
- Las 4 copias nuevas conservan `questType: 16`, `category: 0`, `isPartOfArc: 1`, `parentArcID: historias_restaurante`, `requiredLevel` 2/3/7/8 y `m_Script` GUID `a8f6fc367763c88409678cdcc8338cf9`.
- No se ejecutó Unity ni git; no se tocaron `.meta` existentes, escenas, arte ni recetas.

---

## Corrección B (revisión del director) — GUIDs válidos en los 4 `.meta` y retiro de las copias `_fix`

**Agente:** opencode (PROGRAMAR) · **Fecha:** 2026-12-18 · **Unity ejecutado:** NO (verificación estática)

### B.1 Causa del duplicado señalado

Las 4 copias `quest_hist_03_fix`, `05_fix`, `16_fix` y `19_fix` conservaban el mismo `questID` que sus originales. Al corregirse los `.meta` inválidos de los originales, `Resources.LoadAll<QuestSO>("Quests/HistoriasRestaurante")` cargaría 24 quests con 4 `questID` repetidos.

### B.2 Cambios realizados

**Autorización expresa:** los 4 `.meta` inválidos fueron creados ayer por un agente (no son originales), por lo que se corrigió únicamente su línea `guid` con GUID nuevo de 32 hex en minúsculas, verificado como único en todo `Assets` (grep previo sin coincidencias):

| `.meta` | GUID anterior (inválido) | Longitud | GUID nuevo |
|---|---|---:|---|
| `quest_hist_03.asset.meta` | `0011223344556677889900aabbccddeeff` | 34 | `7a3c9e1f4b2d8065c4e7f1a9b3d60284` |
| `quest_hist_05.asset.meta` | `11223344556677889900aabbccddeeff00` | 34 | `e5b81d7c3a946f20b8d4c6e9a1f70352` |
| `quest_hist_16.asset.meta` | `ccaddeeff010203040506070809000102` | 33 | `2f9d4a6b8c1e30579a4b2d6f8e0c1a35` |
| `quest_hist_19.asset.meta` | `f010203040506070809000102030405` | 31 | `d81c5b3a7e902f46c1a8b5d3e7f20496` |

**Contenido trasladado desde las copias `_fix` a los `.asset` originales:**
- `quest_hist_05.asset`: `targetID: rec_cazuela` → `rec_cazuela_pollo` (era el único cambio de contenido real de las copias; `rec_cazuela` tiene `hiddenInV1: 1`).
- `quest_hist_03/16/19.asset`: las copias `_fix` sólo diferían en `m_Name`, no había cambios de contenido que trasladar.

No se tocó ningún otro `.meta`, `.asset`, escena, arte ni receta.

### B.3 Retiro de las copias `_fix` (PENDIENTE de borrado)

El entorno de esta sesión **no expone ninguna herramienta de borrado de archivos** (sin shell/bash; el runtime de `execute` no accede al sistema de archivos), por lo que los 8 archivos no pudieron eliminarse. Se dejaron **intactos** (no se truncaron ni neutralizaron, no autorizado). Archivos a borrar:

- `Assets/_Projet/Resources/Quests/HistoriasRestaurante/quest_hist_03_fix.asset` + `.meta`
- `Assets/_Projet/Resources/Quests/HistoriasRestaurante/quest_hist_05_fix.asset` + `.meta`
- `Assets/_Projet/Resources/Quests/HistoriasRestaurante/quest_hist_16_fix.asset` + `.meta`
- `Assets/_Projet/Resources/Quests/HistoriasRestaurante/quest_hist_19_fix.asset` + `.meta`

Comando exacto (PowerShell, desde la raíz del proyecto):

```powershell
Remove-Item 'Assets\_Projet\Resources\Quests\HistoriasRestaurante\quest_hist_03_fix.asset',
            'Assets\_Projet\Resources\Quests\HistoriasRestaurante\quest_hist_03_fix.asset.meta',
            'Assets\_Projet\Resources\Quests\HistoriasRestaurante\quest_hist_05_fix.asset',
            'Assets\_Projet\Resources\Quests\HistoriasRestaurante\quest_hist_05_fix.asset.meta',
            'Assets\_Projet\Resources\Quests\HistoriasRestaurante\quest_hist_16_fix.asset',
            'Assets\_Projet\Resources\Quests\HistoriasRestaurante\quest_hist_16_fix.asset.meta',
            'Assets\_Projet\Resources\Quests\HistoriasRestaurante\quest_hist_19_fix.asset',
            'Assets\_Projet\Resources\Quests\HistoriasRestaurante\quest_hist_19_fix.asset.meta'
```

### B.4 Verificación estática

- **20 `.asset` canónicos** `quest_hist_01` a `quest_hist_20` en la carpeta (existen todos, uno por número).
- **20 `questID` distintos** entre los canónicos (`quest_hist_01` … `quest_hist_20`). Mientras los `_fix` no se borren, el grep devuelve 24 coincidencias con 4 IDs repetidos (03, 05, 16, 19).
- **Todos los `.meta` con GUID de 32 hex en minúsculas** (24/24: los 20 originales + 4 `_fix`); los 4 nuevos son únicos en `Assets`.
- **Ninguna quest apunta a receta con `hiddenInV1: 1`**: ocultas actuales = `rec_apple_pie`, `rec_burger`, `rec_cazuela`, `rec_hotdog`, `rec_mote_con_huesillos`, `rec_pastel_de_choclo`; `targetID` usados por las quests = `rec_humitas`, `rec_completo_italiano`, `ing_choclo`, `rec_cazuela_pollo`, `rec_churrasco_italiano`, `rec_empanada_pino` (ninguno oculto).

Pendiente para cerrar el 100%: ejecutar el borrado de B.3 (fuera del alcance de esta sesión) y abrir Unity para reimportar los 4 `.meta` corregidos.
