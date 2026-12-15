# Especificación de misiones: Columna de Progresión v1 (VDC-L2-05)

**Estado:** BORRADOR PARA APROBACIÓN DEL PROPIETARIO. Ningún agente modifica assets de misiones hasta que el propietario lo apruebe en `AI_SESSION_LOG.md`.
**Autor:** Claude Code (dirección), 2026-12-15. **Implementa:** Antigravity, cuando estén `VDC-L2-01` y `VDC-L2-02`.
**Base:** plan `PLAN_LANZAMIENTO_JUGABILIDAD_2026_12.md` §1 D3 y §3. Datos leídos de `Resources/Quests`, `Resources/Recipes` y `Resources/Crops` en HEAD `cc02e72a`.

## 1. Reglas de diseño

1. **Una historia, siempre visible.** En todo momento hay exactamente 1 misión de Historia activa. Es la que muestra el tracker como "Próximo objetivo".
2. **Como máximo 3 secundarias activas.** Las demás quedan en cola (`Disponible`) y se ven en la app Misiones del teléfono.
3. **Nada imposible.** Una misión no se activa si su receta, cultivo, mueble o expansión objetivo no se puede conseguir en el nivel del jugador: `requiredLevel` ≥ `unlockLevel` del objetivo.
4. **Los comerciantes se presentan de a uno.** Cada arco se abre con una misión de Historia que lleva al jugador al puesto. El orden sigue la progresión de recetas.
5. **Nada de duplicados.** Dos misiones activas nunca piden el mismo objetivo.
6. **Las recompensas pesan.** Son valores explícitos en CLP (no el ×40 en tiempo de ejecución). Los montos de la §5 son provisorios hasta el simulador `VDC-L3-02`.

## 2. Historia: capítulos 1 a 5 (misiones nuevas, `category = Historia`)

El mentor aparece como **"el mentor"** hasta que el propietario decida su nombre (decisión §9.1 del plan). Los IDs son nuevos; ningún asset existente se renombra.

| ID | Cap. | Nivel | Prerrequisito | Tipo → objetivo | Pista (`hintText`) |
|---|---|---|---|---|---|
| `story_01_abrir` | 1 | 1 | tutorial completo | ServeCustomers ×3 | "Abre el restaurante y atiende a tus primeros 3 clientes." |
| `story_02_completo` | 1 | 1 | story_01 | CookDishes `rec_completo_italiano` ×3 | "Prepara completos italianos: la especialidad de la casa." |
| `story_03_elena` | 1 | 1 | story_02 | StartMerchantMission `quest_elena_01` ×1 | "Visita a Elena en la Verdulería del bulevar norte y acepta su encargo." |
| `story_04_huerta` | 2 | 2 | story_03 | HarvestCrops `crop_tomate` ×4 | "Siembra y cosecha tomates en tu huerto." |
| `story_05_tomas` | 2 | 2 | quest_elena_01 | StartMerchantMission `quest_tomas_01` ×1 | "Tomás, el panadero, necesita ayuda con su primera hornada." |
| `story_06_reputacion` | 2 | 3 | story_05 | ServeCustomers ×15 | "Haz que la villa hable de ti: atiende 15 clientes." |
| `story_07_bruno` | 3 | 3 | story_06 | StartMerchantMission `quest_bruno_01` ×1 | "Bruno, de la Carnicería, quiere conocerte." |
| `story_08_sofia` | 3 | 4 | story_07 | StartMerchantMission `quest_sofia_01` ×1 | "Sofía, de Especias y Condimentos, tiene una lección sobre los pedidos." |
| `story_09_ampliar` | 3 | 5 | story_08 | UnlockExpansion `exp_terrace` ×1 | "Tu restaurante se queda chico: abre la terraza." |
| `story_10_lucas` | 4 | 5 | story_09 | StartMerchantMission `quest_lucas_01` ×1 | "Lucas te propone ordenar el salón." |
| `story_11_maestria` | 4 | 6 | story_10 | ReachTotalMasteryStars ×5 | "Perfecciona tus recetas hasta juntar 5 estrellas de maestría." |
| `story_12_marina` | 4 | 6 | story_11 | StartMerchantMission `quest_marina_01` ×1 | "Marina llegó con pescado fresco a la Pescadería." |
| `story_13_amelia` | 5 | 7 | story_12 | StartMerchantMission `quest_amelia_01` ×1 | "Amelia, del Hotel Terral, busca un restaurante de confianza." |
| `story_14_arcos` | 5 | 8 | story_13 | CompleteMerchantMission (los 3 capítulos finales) ×3 | "Cierra las historias de tres comerciantes." |
| `story_15_gran_cena` | 5 | 9 | story_14 | ServeCustomers ×40 | "La gran cena de la villa: atiende 40 clientes en una noche." |

**Requisito técnico para Antigravity:** hoy `StartMerchantMission` solo se emite desde `DialogueManager.cs:267`. `QuestManager.AcceptArcQuest` debe emitir también `TriggerQuestProgressMade(StartMerchantMission, quest.questID, 1)` para que aceptar en el puesto cuente. Esto se cubre con un test.

## 3. Arcos de comerciante (assets existentes, `category = Comerciante`)

Se mantienen las 21 misiones de arco. Se agregan `requiredLevel` y un prerrequisito para entrar al arco:

| Comerciante | Entra con | Misión 01 | Misión 02 | Misión 03 | Nota |
|---|---|---|---|---|---|
| Elena | story_03 | N1 | N2 | N2 | — |
| Tomás | story_05 | N2 | N2 | N3 | — |
| Bruno | story_07 | N3 | N3 | **N4** | `rec_churrasco_italiano` es de nivel 4 |
| Sofía | story_08 | N4 | N4 | N5 | sofia_03 pasa a contar ingresos por servicio, no recompensas (L2-03) |
| Lucas | story_10 | N5 | N5 | N6 | lucas_03 compra `exp_crops`; validar el precio con L3-02 |
| Marina | story_12 | N6 | N6 | **N7** | `rec_pescado_frito` es de nivel 7 |
| Amelia | story_13 | N7 | **N7** | N8 | `rec_cazuela_pollo` es de nivel 7 |

## 4. Secundarias (las 11 generales existentes, `category = Secundaria`)

| Asset | Cambio | Nivel | Prerrequisito |
|---|---|---|---|
| `quest_serve_burgers` | sin cambio (rec_burger ×5) | 1 | story_01 |
| `quest_amelia_kitchen` | sin cambio de objetivo (rec_fries ×5); queda sin comerciante | 1 | story_02 |
| `quest_earn_coins` | sin cambio de objetivo; cuenta solo ingresos por servicio | 2 | story_03 |
| `quest_bake_pizzas` | sin cambio (rec_pizza ×3) | 2 | story_04 |
| `quest_harvest_strawberries` | sin cambio (crop_strawberry ×8) | 2 | story_04 |
| `quest_elena_garden` | **objetivo nuevo:** `crop_choclo` ×6 (antes duplicaba frutillas); `merchantID = elena` sin arco | 3 | quest_elena_03 |
| `quest_tomas_flour` | sin cambio (craft_flour ×3); `merchantID = tomas` sin arco | 3 | quest_tomas_01 |
| `quest_bruno_grill` | **objetivo nuevo:** `rec_steak` ×4 (antes duplicaba hamburguesas); `merchantID = bruno` sin arco | 3 | quest_bruno_01 |
| `quest_lucas_terrace` | **se retira de la cola:** story_09 ya pide la terraza. Queda como `Completada` automática si el jugador ya la compró, para no romper saves | — | — |
| `quest_sofia_prestige` | sin cambio de objetivo; cuenta solo ingresos por servicio | 6 | quest_sofia_03 |
| `quest_marina_salmon` | sin cambio (rec_salmon_grill ×2) | **9** | quest_marina_03 |

**Compatibilidad de saves:** si una partida guardada ya tiene progreso o cobro en una misión que ahora pide un nivel mayor, la misión se respeta tal como está (no se bloquea ni se pierde el cobro). Las reglas nuevas solo deciden la activación de misiones que no tienen entrada en el save. Antigravity lo cubre con un test de migración.

## 5. Recompensas provisorias (CLP; se recalibran con `VDC-L3-02`)

| Categoría | Monedas | XP | Extra |
|---|---|---|---|
| Historia cap. 1–2 | 12.000–20.000 | 60–90 | — |
| Historia cap. 3–5 | 25.000–60.000 | 100–180 | story_09: el 50 % del costo de la terraza se devuelve al completarla |
| Arco 01 / 02 | 8.000 / 12.000 | 40 / 55 | +1 relación |
| Arco 03 (final) | 20.000 | 80 | +2 relación, receta del arco y descuento del 5 % en el puesto (L3-04) |
| Secundaria | 6.000–15.000 | 35–60 | — |

## 6. Criterios de aceptación de la implementación (para la revisión de Claude)

1. En una partida nueva, después del tutorial: 1 Historia activa y 0–2 secundarias. Ninguna misión con objetivo inalcanzable al nivel del jugador.
2. Al subir de nivel, entran a la cola las misiones que se desbloquearon y se muestra un aviso.
3. Aceptar un arco en el puesto avanza la misión de Historia correspondiente.
4. Un save v16 con misiones a medias carga sin perder progreso ni cobros, y sin cobros dobles.
5. Tests EditMode nuevos en verde. La suite completa no tiene regresiones frente al baseline de `VDC-L0-02`.

## 7. Decisiones del propietario

- [ ] Aprobar el orden de los comerciantes (Elena → Tomás → Bruno → Sofía → Lucas → Marina → Amelia).
- [ ] Aprobar los nuevos objetivos de `quest_elena_garden` (choclo) y `quest_bruno_grill` (steak).
- [ ] Aprobar el retiro de `quest_lucas_terrace` en favor de story_09.
- [ ] Nombre del mentor.
- [ ] Revisar y ajustar los textos de las pistas (`hintText`).
