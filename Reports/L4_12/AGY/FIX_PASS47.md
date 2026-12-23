# FIX_PASS47 · 18 de diciembre de 2026

Fuente: `Reports/L4_12/pass47/editmode.xml` y `tests.log` — 1.298 pruebas, 8 fallas, 3 omitidas.
No se ejecutó Unity en esta pasada: los cambios son estáticos y quedan pendientes compilación y EditMode.

> **Nota de método sobre `git diff`:** este entorno de agente no expone una herramienta de shell,
> así que no fue posible ejecutar `git diff`. La causa de las dos regresiones de código se trazó
> con los informes de los propios agentes anteriores (`Reports/L4_12/AGY/QA_CAPAS.md` §8 y
> `Reports/L4_12/AGY/FIX_TEXTOS.md`) más la lectura del estado final de los archivos.

---

## 1. Fallas de economía (6)

Nemotron cambió `ChileEconomyPrices.cs`, `TutorialManager.cs`, `LevelUpModalUI.cs` y `QuestManager.cs`
según `Reports/Dispatch/dsh/ECONOMIA_PRECIOS.txt` pero se cortó antes de actualizar las pruebas
(no existe `Reports/L4_12/AGY/ECONOMIA_PRECIOS.md`). El código cumple lo pedido; se actualizaron las
expectativas antiguas de las pruebas, sin borrar ni debilitar casos.

### 1.1 `StreakIncreases_AndBonusIsPaidOnlyOncePerDay`
- **Mensaje:** `Expected: 50 · But was: 2000` (`DailyOrdersEditModeTests.cs:234`).
- **Causa:** `QuestManager.DailyStreakBonusPerDay` ahora vale 2000 (`QuestManager.cs:85`) y el tope 20000 (`:86`); la prueba fijaba el bono antiguo de 50 y el del día 2 de 100.
- **Cambio:** `DailyOrdersEditModeTests.cs:224,234-236,250,258-259` → día 1 = 2.000, día 2 = 4.000 (comentarios incluidos).

### 1.2 `FirstSession_NewSave_TutorialEvents_Story01Claim_ReachesLevel2`
- **Mensaje:** `Expected: 250050 · But was: 265000` (capital 250.000 + 15.000).
- **Causa:** `TutorialManager.CompleteTutorial` paga 15.000 (`TutorialManager.cs:245`); la prueba esperaba +50.
- **Cambio:** `FirstSessionFlowTests.cs:237-238` → `coinsBeforeTutorialFinish + 15000`.

### 1.3 `TutorialReward_UsesCoinSourceRecompensa_AndDoesNotAdvanceEarnCoinsQuests`
- **Mensaje:** `Expected: 250050 · But was: 265000`.
- **Causa:** misma recompensa de tutorial; la prueba esperaba +50.
- **Cambio:** `FirstSessionFlowTests.cs:366-367` → `coinsBefore + 15000`. La verificación de que no avanza misiones `EarnCoins` queda intacta.

### 1.4 `HandleLevelUp_ShowsTopRightPanel_CreditsBonus_AndCloseHides`
- **Mensaje:** `Expected: 250150 · But was: 265000` (nivel 3: 3 × 5.000).
- **Causa:** `LevelUpModalUI.HandleLevelUp` acredita `newLevel * 5000` (`LevelUpModalUI.cs:164`); la prueba esperaba 50 por nivel (150 para nivel 3).
- **Cambio:** `LevelUpModalEditModeTests.cs:219` → `coinsBefore + 15000`.

### 1.5 `DiariasTab_ShowsCurrentStreak_AndTodayBonus_FromQuestManagerAndSaveData`
- **Mensaje:** `Expected: String containing "250" · But was: "Bono del día (3/3): +$10.000"`.
- **Causa:** la tarjeta formatea el bono con `ChileanCurrency` a partir de `QuestManager.CalculateDailyStreakBonus`. Con racha proyectada 5 el bono es 5 × 2.000 = 10.000 (antes 5 × 50 = 250) y, ya cobrado, 4 × 2.000 = 8.000 (antes 200). La lógica de `PhoneUIController.Missions.cs:150-204` está correcta.
- **Cambio:** `PhoneMissionsTabEditModeTests.cs:190-191` (`"10.000"`) y `:200` (`"8.000"`).

### 1.6 `Economy_FurnitureAndEquipmentPrices_ScaledProportionallyAcrossTiers_VDC_UAT_042`
- **Mensaje:** `Mesa de madera debe costar $51.400 CLP. Expected: 51400 · But was: 36000` (`UatP0RegressionTests.cs:1180`).
- **Causa:** la tabla `FurniturePrices` ahora fija precios explícitos (`ChileEconomyPrices.cs:90-109`): `table_wood:36000`, `crop_plot:29000`, `station_batidora:36000`, `stove_01:105000`, `station_horno_industrial:108000`. La prueba conservaba valores previos al reescalado. Además la prueba habría fallado después en `plots` (29.300 vs 29.000), `mixer` (52.100 vs 36.000), `stove` (312.400 vs 105.000) y `industrialOven` (1.171.000 vs 108.000): el XML solo muestra la primera aserción.
- **Cambio:** `UatP0RegressionTests.cs:1178-1197`:
  - valores exactos nuevos (36.000 / 29.000 / 36.000 / 105.000 / 108.000);
  - las relaciones antiguas `stove > mixer × 4` e `industrialOven > stove × 3` son incompatibles con el contrato nuevo (mueble normal ≤ 36.000-40.000, estación grande ≤ 108.000). Se reemplazaron por `stove > mixer × 2` e `industrialOven ≥ stove`, y se añadieron comprobaciones explícitas de rango (`≤ 40.000` para muebles normales; `54.000–108.000` para estaciones grandes), de modo que la prueba queda más estricta respecto del contrato, no más laxa.
  - las aserciones de `sellPrice` (mitad del costo) se mantienen.

### Observación (no cubierta por las 8 fallas)
En pass47 `ChileEconomyPrices.ApplyToLoadedResources` aplicaba solo el piso de 8.000 y el redondeo a 500 a las recompensas de misión, y el escalado por categoría del punto 1 de `ECONOMIA_PRECIOS.txt` quedó pendiente. **Ya fue implementado** en la pasada ECONOMIA_CATEGORIAS: ver la sección 6 «Recompensas por categoría» al final de este informe.

---

## 2. Regresiones de código (2)

### 2.1 `TimedLightProp_PreassignedHalo_IsConfiguredAndToggled`
- **Mensaje:** `El halo debe renderizarse por delante del prop base. Expected: greater than 0 · But was: 0` (`DayNightLightingEditModeTests.cs:188`).
- **Causa:** otro agente (FIX_CAPAS) cambió `haloRenderer.sortingOrder` de `prop + 1` a `prop - 1` (documentado en `QA_CAPAS.md` §8 como sospecha condicional de R10). El prop y el halo quedaban ambos en 0 y el halo detrás.
- **¿Contradice AGENTS.md?** No. R10 prohíbe halos frontales en **estaciones de cocina** (su FX vive en `CookingStation.EnsureCookingFX`, que sigue poniendo el halo detrás y no se tocó). `TimedLightProp` se usa para velas de mesa (`DayNightVisualController.cs:421`) y luces de puestos (`StallVisualStateController.cs:38`), no para estaciones de cocina: no hay instancias serializadas en escenas/prefabs (búsqueda del GUID `b956ff66216cb5743bade65a689cf0cf`).
- **Cambio:** `TimedLightProp.cs:214` → `sortingOrder + 1` (fallback 10), con comentario que remite a R10 y a `CookingStation`.

### 2.2 `Narrativa1_02_DiscoveryMessage_ConCiudadPermitida_NombraVicuna`
- **Mensaje:** `El mensaje con ciudad permitida debe nombrar a Vicuña. Expected: True · But was: False` (`Narrativa1EditModeTests.cs:100`).
- **Causa:** FIX_TEXTOS cambió en `ContextualTutorialManager.cs` "Explora Vicuña…" por "Explora la zona…" (`FIX_TEXTOS.md`), aplicando también a la ciudad permitida una restricción que el dueño limita al estado bloqueado.
- **Cambio:** `ContextualTutorialManager.cs:100` restaura "Explora Vicuña, conversa con los vecinos…". La rama bloqueada (`:97`, recetario + teléfono) queda intacta. Se actualizó el comentario XML (`:88-92`).
- **Pruebas dependientes:** `TextosJugadorEditModeTests.cs:37-61` afirmaba lo contrario (que aun con la ciudad accesible no se nombrara Vicuña y que se dijera "la zona"), reproduciendo la interpretación errónea. Se corrigieron a `NombraVicunaCuandoCiudadAccesible` e `InvitaAExplorarVicuna`; no se eliminó ningún caso.

---

## 3. Tabla de valores de economía finales (antes → ahora)

"Antes" = valor que fijaban las pruebas de pass47 / documentación previa; "ahora" = valor real del código.

| Elemento | Antes | Ahora |
|---|---|---|
| Recompensa al completar tutorial | 50 | **15.000** |
| Bono por subir de nivel | nivel × 50 | **nivel × 5.000** |
| Bono de racha diaria por día | 50 | **2.000** |
| Tope del bono de racha | 500 | **20.000** |
| Piso de recompensa de misión | sin piso (×40 solo si < 2.000) | **8.000, redondeo a 500** |
| Silla de madera (`chair_wood`) | 18.900 | 18.900 |
| Mesa de madera (`table_wood`) | 51.400 | **36.000** |
| Sembradero (`crop_plot`) | 29.300 | **29.000** |
| Batidora (`station_batidora`) | 52.100 | **36.000** |
| Cocina a gas (`stove_01`) | 312.400 | **105.000** |
| Horno industrial (`station_horno_industrial`) | 1.171.000 | **108.000** |
| Fallback categoría Cocina | 117.000 | **108.000** |
| Fallback categoría Mesa | 51.400 | **36.000** |
| Fallback categoría MesaEntrega | 81.300 | **36.000** |

Los tres fallbacks se ajustaron en `ChileEconomyPrices.cs:167-170` para que ningún mueble fuera de la tabla supere los topes del contrato (mueble normal ≤ 36.000-40.000; estación grande ≤ 108.000). `sellPrice` sigue siendo la mitad del costo.

---

## 4. Archivos modificados

| Archivo | Motivo |
|---|---|
| `Assets/_Projet/Scripts/Environment/TimedLightProp.cs:214` | Restaurar halo delante del prop (regresión FIX_CAPAS). |
| `Assets/_Projet/Scripts/Managers/ContextualTutorialManager.cs:88-100` | Nombrar Vicuña solo con la ciudad permitida (regresión FIX_TEXTOS). |
| `Assets/_Projet/Scripts/Economy/ChileEconomyPrices.cs:167-170` | Alinear fallbacks de precio con el contrato 2026. |
| `Assets/_Projet/Scripts/Core/Editor/DailyOrdersEditModeTests.cs:224-259` | Expectativas de racha 2.000 / 4.000. |
| `Assets/_Projet/Scripts/Core/Editor/DailyQuestsEditModeTests.cs:20,224` | Comentarios de racha alineados (sin cambios de aserciones). |
| `Assets/_Projet/Scripts/Core/Editor/FirstSessionFlowTests.cs:237-238,366-367` | Recompensa de tutorial 15.000. |
| `Assets/_Projet/Scripts/Core/Editor/LevelUpModalEditModeTests.cs:219` | Bono de nivel 5.000 por nivel. |
| `Assets/_Projet/Scripts/Core/Editor/PhoneMissionsTabEditModeTests.cs:190-191,200` | Textos de bono 10.000 / 8.000. |
| `Assets/_Projet/Scripts/Core/Editor/UatP0RegressionTests.cs:1178-1197` | Precios nuevos y relaciones compatibles con los rangos. |
| `Assets/_Projet/Scripts/Core/Editor/TextosJugadorEditModeTests.cs:37-61` | Corregir la interpretación de FIX_TEXTOS sobre Vicuña accesible. |

## 5. Validación pendiente

- Compilación de `Assembly-CSharp-Editor` y suite EditMode completa en Unity 6 (no ejecutada aquí).
- Las 8 fallas deberían quedar resueltas; conviene revisar que `TextosJugador_01` (ciudad bloqueada) siga pasando.

---

## 6. Recompensas por categoría

Implementa el punto 1 pendiente de `Reports/Dispatch/dsh/ECONOMIA_PRECIOS.txt` en
`ChileEconomyPrices.ApplyQuestRewardBands` (invocado desde `ApplyToLoadedResources`).
La categoría se deduce únicamente con datos existentes de `QuestSO`: prefijo de
`questID`, `category`, `merchantID` e `isPartOfArc`.

- **Diarias** (`daily_*` o `category == Diaria`): **8.000–20.000**.
- **Comerciantes** (`category == Comerciante`, `merchantID` no vacío o `isPartOfArc`): **10.000–30.000**.
- **Historias del restaurante** (`quest_hist_*`, o `category == Historia` que no sea `story_*`): **15.000–45.000**.
- **Historia principal** (`story_*`): **sin reescalado** (solo piso de 8.000 y redondeo a 500, que no altera sus valores actuales de 12.000–60.000).
- **Secundarias**: solo piso de 8.000 y redondeo a 500.
- Piso universal de 8.000 y redondeo a 500 en toda misión con recompensa mayor que 0.

**Orden relativo:** dentro de cada banda las misiones se ordenan por su recompensa
original y se distribuyen entre el mínimo y el máximo de la banda. Una misión que hoy
paga más que otra de su misma banda sigue pagando más o igual; recompensas iguales
quedan iguales. `requiredLevel` solo desempata recompensas iguales: usar el nivel como
eje principal invertiría el orden real de los assets (por ejemplo `quest_hist_05`,
nivel 3, paga 250; `quest_hist_07`, nivel 4, paga 160).

«Antes» = `rewardCoins` del asset; «Ahora» = valor efectivo tras `ApplyToLoadedResources`.
El código anterior dejaba todas estas misiones en 8.000 porque ninguna superaba el piso.
La aplicación es idempotente: una segunda llamada deja los mismos valores.

### 6.1 Diarias (8.000–20.000)

| Misión | Antes | Ahora |
|---|---|---|
| `daily_01_serve_3` | 1500 | **8000** |
| `daily_02_earn_5000` | 1500 | **8000** |
| `daily_03_cook_completo` | 1800 | **11000** |
| `daily_04_cook_pan_amasado` | 1800 | **11000** |
| `daily_05_harvest_tomate` | 1600 | **9500** |
| `daily_06_cook_ensalada` | 1800 | **11000** |
| `daily_07_serve_6` | 2200 | **14000** |
| `daily_08_cook_sopaipillas` | 2400 | **15500** |
| `daily_09_harvest_any` | 2000 | **12500** |
| `daily_10_cook_ave_palta` | 2800 | **17000** |
| `daily_11_earn_15000` | 3200 | **18500** |
| `daily_12_serve_10` | 3800 | **20000** |

### 6.2 Comerciantes (10.000–30.000)

| Misión | Antes | Ahora |
|---|---|---|
| `quest_amelia_01` | 130 | **13500** |
| `quest_amelia_02` | 200 | **22000** |
| `quest_amelia_03` | 250 | **25000** |
| `quest_bruno_01` | 120 | **12000** |
| `quest_bruno_02` | 170 | **17000** |
| `quest_bruno_03` | 260 | **27000** |
| `quest_elena_01` | 110 | **10000** |
| `quest_elena_02` | 160 | **15000** |
| `quest_elena_03` | 240 | **23500** |
| `quest_lucas_01` | 130 | **13500** |
| `quest_lucas_02` | 190 | **20000** |
| `quest_lucas_03` | 270 | **28500** |
| `quest_marina_01` | 120 | **12000** |
| `quest_marina_02` | 180 | **18500** |
| `quest_marina_03` | 270 | **28500** |
| `quest_sofia_01` | 120 | **12000** |
| `quest_sofia_02` | 180 | **18500** |
| `quest_sofia_03` | 280 | **30000** |
| `quest_tomas_01` | 110 | **10000** |
| `quest_tomas_02` | 170 | **17000** |
| `quest_tomas_03` | 250 | **25000** |

### 6.3 Historias del restaurante (15.000–45.000)

| Misión | Antes | Ahora |
|---|---|---|
| `quest_hist_01` | 150 | **20000** |
| `quest_hist_02` | 120 | **15000** |
| `quest_hist_03` | 200 | **32500** |
| `quest_hist_04` | 180 | **27500** |
| `quest_hist_05` | 250 | **45000** |
| `quest_hist_06` | 220 | **37500** |
| `quest_hist_07` | 160 | **22500** |
| `quest_hist_08` | 140 | **17500** |
| `quest_hist_09` | 210 | **35000** |
| `quest_hist_10` | 190 | **30000** |
| `quest_hist_11` | 200 | **32500** |
| `quest_hist_12` | 230 | **40000** |
| `quest_hist_13` | 170 | **25000** |
| `quest_hist_14` | 150 | **20000** |
| `quest_hist_15` | 220 | **37500** |
| `quest_hist_16` | 200 | **32500** |
| `quest_hist_17` | 210 | **35000** |
| `quest_hist_18` | 240 | **42500** |
| `quest_hist_19` | 180 | **27500** |
| `quest_hist_20` | 250 | **45000** |

### 6.4 Historia principal y secundarias

`story_01_abrir` … `story_15_gran_cena` conservan sus valores (12.000 a 60.000, ya por
encima del piso y múltiplos de 500). Las misiones secundarias sin banda
(`quest_bake_pizzas`, `quest_harvest_strawberries`, `quest_serve_burgers`,
`quest_amelia_kitchen`, `quest_bruno_grill`, `quest_elena_garden`, `quest_lucas_terrace`,
`quest_marina_salmon`, `quest_sofia_prestige`, `quest_tomas_flour`, `quest_earn_coins`)
pasan al piso de 8.000.

### 6.5 Archivos de esta pasada

| Archivo | Motivo |
|---|---|
| `Assets/_Projet/Scripts/Economy/ChileEconomyPrices.cs` | Bandas por categoría, piso y orden relativo (`ApplyQuestRewardBands`). |
| `Assets/_Projet/Scripts/Core/Editor/EconomiaRecompensasEditModeTests.cs` | Suite EditMode nueva (el archivo no existía): rangos, piso, redondeo, orden, idempotencia y `story_` intacta. |

No se editaron `.asset`, `.meta`, escenas, arte ni `QuestSO`.
