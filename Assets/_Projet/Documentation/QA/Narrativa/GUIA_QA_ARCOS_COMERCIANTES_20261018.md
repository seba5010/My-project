# Guía de QA — Generador de Quests de Arcos de Comerciantes

- **Fecha:** 19 de octubre de 2026 (madrugada; continuación de la sesión del 18)
- **Origen:** entrada `VDC-NARRATIVA-ARCOS-01` de la bitácora (`Documentation/AI_SESSION_LOG.md`).
- **Ejecutar desde:** `Tools > Villa del Chef > Generar Quests de Arcos de Comerciantes`
- **Script canónico:** `Assets/_Projet/Scripts/Core/Editor/MerchantQuestArcGenerator.cs`
- **Contexto narrativo:** `Character_Narrative_Vitacora.md` §12, `Character_Histories_and_Stories.md`, `Merchant_Mission_Integration_Plan.md`.
- **Guía relacionada:** `GUIA_QA_GENERADOR_COMERCIANTES_20261018.md` (los CharacterSO de los 7 comerciantes; su campo `relatedQuests` ya apunta a estos 21 quests).

---

## 0. Estado de partida verificado (en disco, antes de la primera ejecución)

| Comprobación | Resultado |
|---|---|
| `Assets/_Projet/Resources/Quests` | 11 quests existentes (7 laterales de comerciante + 4 genéricas). **Ninguno** del arco (`quest_<id>_01..03`) existe todavía |
| Triggers reales de progreso | `CollectIngredients` (VendorController/MarketUI), `CookDishes` (CookingStation), `CraftItems` (CraftingStation/ApplianceWorkstation), `BuyFurniture` (BuildManager), `UnlockExpansion` (ExpansionManager), `ServeCustomers` (CustomerController), `EarnCoins` (EconomyManager) |
| Targets usados por los arcos | Verificados como assets reales: `ing_lettuce`, `ing_apple`, `ing_carne_vacuno`, `ing_salmon`, `rec_ensalada_chilena`, `rec_churrasco_italiano`, `rec_pan_amasado`, `rec_hallulla`, `rec_pescado_frito`, `rec_cazuela_pollo`, `craft_congelar_vacuno`, `craft_te`, `craft_salsa_tartara`, `craft_chimichurri`, `table_round`, `table_bistro_small`, `kitchen_worktop`, `exp_crops` |
| Recompensas | 21 platos reales de `Resources/Recipes` (uno por misión, sin repetidos); se conceden como desbloqueo temprano vía `RecipeManager.UnlockRecipe` |
| `QuestManager` | Reparado en esta entrega: restaurar relaciones/capítulos desde la partida (`LoadMerchantRelationshipsFromSave`), claves minúsculas (`elena`…) y progreso de arco robusto |
| Quests laterales rotas | Reparadas: `quest_marina_salmon` → `rec_salmon_grill`; `quest_serve_burgers` → tipo `CookDishes` (0) |

> Nota: los assets vivían sin generarse porque el paso de autoría (vitácora §7, prioridad 2) quedó pendiente del cierre anterior.

---

## 1. Precondiciones

- [ ] Unity 6000.6.x abierto en el clon de trabajo correcto; consola **sin errores de compilación**.
- [ ] Publicar la ejecución en la bitácora si hay otros agentes trabajando; respetar reservas vigentes (`CookStationUI`, `KitchenActor` y la lista congelada por Codex en `COORDINACION_ACTUAL.md`).
- [ ] Anotar `git status --short` antes de ejecutar (no hay que tocar escenas ni partidas reales).
- [ ] No ejecutar en paralelo con otras pruebas de escena / Play Mode sobre el mismo clon.

---

## 2. Pasos y resultados esperados

### Paso 1 — Primera ejecución

Ejecutar el menú y observar la consola.

Esperado:
- 21 líneas `[MerchantQuestArcGenerator] Creado QuestSO: .../quest_<id>_0N.asset`
- Diálogo final: **"21 quests nuevos creados · 0 actualizados"**.
- Sin errores, excepciones ni warnings nuevos (si aparece `No se encontró la receta de recompensa…`, FAIL: anotar cuál).

Evidencia: captura completa de la consola.

### Paso 2 — Existencia en disco (deben ser 21 assets)

```powershell
Get-ChildItem "Assets\_Projet\Resources\Quests" -Filter "quest_*.asset" |
  Where-Object { $_.Name -match "^quest_(elena|bruno|tomas|marina|amelia|lucas|sofia)_0[1-3]\.asset$" }
```

Esperado: **21**. Los 11 quests preexistentes no deben haber cambiado de GUID; los dos reparados (`quest_marina_salmon`, `quest_serve_burgers`) mantienen su GUID y solo cambió el campo indicado.

### Paso 3 — Inspección de campos (Inspector, spot-check ≥ 3 quests)

Por cada quest del arco:

- [ ] `questID` = nombre de archivo; `title`/`description` en español chileno coherentes con el objetivo
- [ ] `questType`/`targetID`/`requiredAmount` según la tabla de §5
- [ ] `storySpeakerName` = nombre del comerciante (Elena, Bruno, Tomás, Marina, Amelia, Lucas, Sofía)
- [ ] `merchantID` = `elena|bruno|tomas|marina|amelia|lucas|sofia`
- [ ] `relationshipChange` = **1**; `rewardCoins`/`rewardXP`/`rewardReputation` cargados
- [ ] `isPartOfArc` = **true**; `parentArcID` = id del comerciante; `parentArc` = true solo en `_01`
- [ ] `unlockedRecipeReward` = plato de la tabla §5 (no null)
- [ ] `icon` no nulo (se copió del quest lateral del comerciante; no se sobrescriben iconos ya puestos a mano)

### Paso 4 — Idempotencia (segunda ejecución)

Repetir el menú.

Esperado:
- Diálogo: **"0 quests nuevos · 0 actualizados"** (la segunda pasada no debe declarar cambios).
- Sin assets nuevos ni duplicados; GUID de los 21 `.asset` y `.meta` sin cambios.

Si la segunda pasada reporta "actualizados" > 0 de forma repetida → revisar qué campo fluctúa y anotarlo.

### Paso 5 — QA funcional en Play Mode (escena `02_Restaurant`)

Progresión por tipo de objetivo (basta 1 misión por tipo; las demás siguen el mismo contrato):

- [ ] `CollectIngredients` (elena_01): comprar 3 `ing_lettuce` en el puesto real (VendorController) o mercado → progreso 3/3 → completa.
- [ ] `CookDishes` (tomas_01): cocinar 1 `rec_pan_amasado` en estación válida → completa.
- [ ] `CraftItems` (sofia_02): elaborar 1 `craft_chimichurri` (o `craft_te` en Tomas_02) → completa.
- [ ] `BuyFurniture` (amelia_01): comprar/colocar 1 `table_round` → completa.
- [ ] `UnlockExpansion` (lucas_03): desbloquear `exp_crops` → completa.
- [ ] `ServeCustomers` (sofia_01): atender 3 clientes → completa.
- [ ] `EarnCoins` (sofia_03): acumular 350 monedas ganadas → completa.

Narrativa y persistencia:

- [ ] Al completar una misión: `[QuestManager] Relación con <id> actualizada a 1` (relación +1, tope 0–10).
- [ ] Al completar las 3 del arco: `merchantStoryChapters[<id>] = 3` y evento `OnCharacterStoryProgressed` (ver log).
- [ ] Guardar, salir y volver a cargar: relaciones y capítulos **persisten** (era el defecto reparado en `QuestManager`).
- [ ] Los iconos de las cartas se ven en `QuestUI`; sin excepciones al abrir el panel.

### Paso 6 — Regresión de quests preexistentes

- [ ] `quest_marina_salmon` ahora progresa al cocinar `rec_salmon_grill` (2 veces).
- [ ] `quest_serve_burgers` ahora progresa al cocinar `rec_burger` (5 veces).
- [ ] Las otras 9 quests preexistentes siguen funcionando igual.
- [ ] Sin errores runtime nuevos en consola durante la prueba.

---

## 3. Evidencia a guardar

Carpeta: `Documentation/QA/Narrativa/Runs/<UTC>-<id>/`

- Log/captura de consola de la 1.ª y 2.ª ejecución (pasos 1 y 4).
- Salida PowerShell del paso 2 + `git status --short` de los `.meta` involucrados.
- Captura de log por cada tipo de trigger probado en el paso 5 (misión completada + relación).
- Captura del Inspector de al menos 3 quests (uno por comerciante distinto).
- Resultado **PASS/FAIL por paso**.

---

## 4. Criterios y recuperación

**PASS:** pasos 1–4 correctos, paso 5 con al menos un trigger por tipo completando, persistencia de relación/capítulo verificada, paso 6 sin regresiones.

**FAIL:** anotar el paso exacto, adjuntar evidencia y **no borrar los assets a mano** sin decisión del usuario. Reportar en la bitácora con ID de run y siguiente paso.

---

## 5. Tabla canónica de los 21 quests (contrato del generador)

| Comerciante | Quest ID | Título | Objetivo (tipo → target ×cantidad) | Receta de recompensa |
|---|---|---|---|---|
| Elena | `quest_elena_01` | La caja justa | CollectIngredients → `ing_lettuce` ×3 | `rec_ensalada_chilena` |
| Elena | `quest_elena_02` | Antes de que se eche a perder | CookDishes → `rec_ensalada_chilena` ×1 | `rec_humitas` |
| Elena | `quest_elena_03` | La lista compartida | CollectIngredients → `ing_apple` ×3 | `rec_kuchen_de_manzana` |
| Bruno | `quest_bruno_01` | Corte y cuenta | CollectIngredients → `ing_carne_vacuno` ×2 | `rec_chacarero` |
| Bruno | `quest_bruno_02` | La cadena de frío | CraftItems → `craft_congelar_vacuno` ×1 | `rec_carbonada` |
| Bruno | `quest_bruno_03` | El pedido difícil | CookDishes → `rec_churrasco_italiano` ×1 | `rec_lomito_italiano` |
| Tomás | `quest_tomas_01` | La primera hornada | CookDishes → `rec_pan_amasado` ×1 | `rec_dobladitas` |
| Tomás | `quest_tomas_02` | Una once con horario | CraftItems → `craft_te` ×2 | `rec_roscas` |
| Tomás | `quest_tomas_03` | Promesas anotadas | CookDishes → `rec_hallulla` ×3 | `rec_queque_chocolate` |
| Marina | `quest_marina_01` | Dos maneras correctas | CollectIngredients → `ing_salmon` ×2 | `rec_pescado_frito` |
| Marina | `quest_marina_02` | Preparar antes de prender | CraftItems → `craft_salsa_tartara` ×1 | `rec_caldillo_de_congrio` |
| Marina | `quest_marina_03` | La versión del barrio | CookDishes → `rec_pescado_frito` ×2 | `rec_paila_marina` |
| Amelia | `quest_amelia_01` | Listo el espacio | BuyFurniture → `table_round` ×1 | `rec_arroz_con_leche` |
| Amelia | `quest_amelia_02` | Se acabó el ingrediente | CookDishes → `rec_cazuela_pollo` ×1 | `rec_leche_asada` |
| Amelia | `quest_amelia_03` | Que quede tiempo para conversar | ServeCustomers → (cualquiera) ×5 | `rec_mote_con_huesillos` |
| Lucas | `quest_lucas_01` | La mesa atravesada | BuyFurniture → `table_bistro_small` ×1 | `rec_sopaipillas` |
| Lucas | `quest_lucas_02` | Cada cosa a su escala | BuyFurniture → `kitchen_worktop` ×1 | `rec_empanada_queso` |
| Lucas | `quest_lucas_03` | Una mejora con sentido | UnlockExpansion → `exp_crops` ×1 | `rec_empanada_pino` |
| Sofía | `quest_sofia_01` | El pedido no es un número | ServeCustomers → (cualquiera) ×3 | `rec_pebre` |
| Sofía | `quest_sofia_02` | Un error recuperable | CraftItems → `craft_chimichurri` ×1 | `rec_milcao` |
| Sofía | `quest_sofia_03` | Lo que se ve al final | EarnCoins → (cualquiera) ×350 | `rec_tomatican` |

† La tabla es informativa; ante duda, verificar el `recipeID` real en el Inspector de `Resources/Recipes`.

Todas las misiones: `relationshipChange = 1`, `isPartOfArc = true`, `parentArcID` = id del comerciante; `parentArc` solo en `_01`.

---

## 6. Fuera de alcance (pendientes declarados)

- **Bloqueo por actitud/relación/orden**: `QuestManager` carga todos los quests como activos al arrancar; `requiredAttitude` y `CanStartQuestWithAttitude` existen pero ningún sistema los aplica aún. Los arcos se pueden completar en cualquier orden.
- **`StartMerchantMission`**: definido, sin llamadores todavía (puestos de comerciante en el mundo = integración de escena pendiente, fases 3–5).
- **UI narrativa**: `RelationshipUI` / `StoryProgressUI` no implementadas; `QuestUI` lista todas las quests activas sin filtros (32 tarjetas tras esta entrega).
- **21 recetas nuevas**: decisión registrada — se mapearon las 21 recompensas a platos reales existentes (recompensa útil inmediata) en lugar de crear 21 recetas nuevas sin diseño de contenido; si se quieren variantes exclusivas, es trabajo de contenido futuro.
- **Ejecución de Unity por la IA de apoyo**: la sesión Unity la controlan root/NVIDIA.
- **Commits/push**: requieren autorización expresa del usuario.
