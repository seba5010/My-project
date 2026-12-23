# REV_CAPITULOS (L4_12 / AGY)

**Alcance revisado (solo lectura/cambios permitidos):** `Assets/_Projet/Scripts/Narrative/Chapters/Chapter01_16*.cs`, `ChapterEventBridge.cs`, `ChapterGameEvents.cs`, `StoryProgressTracker.cs`, `StoryResumeDirector.cs`, `ChaptersInitializer.cs`, `CampaignContract.cs` y prueba nueva en `Assets/_Projet/Scripts/Core/Editor/`.
**No tocado:** `SaveData`/`Save/`, `Phone/`, radio/build scripts, escenas, arte, QuestSO original. No se ejecutó Unity ni git.

## Contexto verificado
- Lanzamiento = solo restaurante (`02_Restaurant`): la ciudad `05_Vicuna` está bloqueada por regla de proyecto (AGENTS R31/R37 y tarea).
- Puente real de eventos: `ChapterEventBridge` traduce eventos de `VillaDelChef.Core.GameEvents` al bus narrativo (`ChapterGameEvents`). Solo avanza lo que ocurre en gameplay real.
- `CampaignContract` (CH01-CH12) bloquea secuencialmente por capítulo anterior (`CampaignContract.IsChapterUnlocked`: previo completado). Los scripts CH04+ se suscriben igual, pero el contrato canónico queda atascado si un capítulo previo no completa.
- Duplicado reportado (sin editar): `CustomRadioManager` existe en `Assets/_Projet/Scripts/Narrative/CustomRadioManager.cs:34` y también en `Assets/_Projet/Scripts/Phone/CustomRadioManager.cs:18` (+ `.radioelqui.bak`). No se tocó por instrucción.

## Tabla de capítulos (CH01-CH16)

| Cap | Evento que completa (código) | Ocurre en 02_Restaurant al inicio | Bloquea por ciudad / atascable | Resume sin repetir recompensa | Estado |
|---|---|---|---|---|---|
| CH01 Primeros Pasos | `OnCustomerServed` (`Chapter01_02_PrimerFuego.cs:80-99`) => 1 cliente servido (`:121-145`) | Sí, cliente en restaurante | No | Sí (flag `ch01Completed` en save) | OK |
| CH02 Primer Fuego | `OnRecipeCooked`/`OnCustomerServed` (`Chapter01_02_PrimerFuego.cs:107-176`) => receta cocinada | Sí, cocina/restaurante | No | **BUG real corregido** (ver hallazgos) | Corregido |
| CH03 Ingrediente Faltante | `OnIngredientPurchased`/`OnInventoryChanged`/`OnOrderCompleted` (`Chapter03_IngredienteFaltante.cs:74-191`) | Inventario sí; proveedores de ciudad no | **Riesgo real**: proveedores de ciudad no disponibles en lanzamiento; además el conteo por prefijo no coincidía con IDs reales y la compra no está cableada por bridge | Al desbloquear guarda `ch03Unlocked` (no repetía) | Corregido (modo restaurante) |
| CH04 Helper Friend | `OnOrderServed` (ayudante) / `OnMerchantHired` (`Chapter04_HelperFriend.cs:73-188`) | Posible en restaurante si se contrata helper; no requiere ciudad | No por ciudad; depende de contratar helper (diseño) | Sí (`ch04Unlocked`) | OK |
| CH05 Memoria Servicios | `OnCustomerServedWithRecipe` (`Chapter05_MemoriaServicios.cs:77-211`) | Sí | No | Sí (`ch05Unlocked`) | OK |
| CH06 Modo Frenesí | `OnFrenzyModeChanged` (`Chapter06_ModoFrenesi.cs:68-167`) | Sí, si el frenesí se activa en restaurante | No por ciudad | Sí (`ch06Unlocked`) | OK |
| CH07 Reputación | `OnCustomerServedWithRecipe` / `OnTipReceived` (`Chapter07_ReputacionResenas.cs:67-181`) | Sí | No | Sí (`ch07Unlocked`) | OK |
| CH08 Reseñas Feedback | `OnCustomerServedWithRecipe` genera reseñas (`Chapter08_ResenasFeedback.cs:79-242`) | Sí | No | Sí (`ch08Unlocked`) | OK |
| CH09 Inventario Ingredientes | `Core.GameEvents.OnInventoryUpdated` + `OnRecipeStarted` (`Chapter09_InventoryIngredientes.cs:67-234`) | Sí | No | Sí (`ch09Unlocked`) | OK |
| CH10 Sistema Pedidos | `OnOrderStarted` / `OnOrderCompletedWithResult` (`Chapter10_SistemaPedidos.cs:72-210`) | Sí | No | Sí (`ch10Unlocked`) | OK |
| CH11 Progresión Final | `OnExperienceGained` / `OnLevelUp` (`Chapter11_ProgresionFinal.cs:70-206`) | Sí (XP/nivel en restaurante) | No por ciudad | Sí (`campañaCompletada` flag del capítulo) | OK |
| CH12 Campaña Completa | `ChapterUnlockedEvents.OnChapterUnlocked` (`Chapter12_CampanaCompleta.cs:75-109`) | Depende de otros capítulos | No por ciudad; pero contaba mal IDs y podía duplicar conteo | Parcial (lee save), pero tenía bug de parseo/duplicado | Corregido |
| CH13 Misiones | `OnMissionStarted`/`OnMissionCompleted` (`Chapter13_SistemaMisiones.cs:57-122`) | Solo si el bus de misiones dispara esos eventos | No por ciudad; `TriggerMissionStarted/Completed` no aparece cableado por bridge | Sí (`ch13Unlocked`) | Pendiente de wiring externo |
| CH14 Logros Trofeos | `ActualizarProgresoLogro()` (`Chapter14_LogrosTrofeos.cs:287-346`) | No se dispara solo: ningún caller en código | No por ciudad; **atascado por falta de wiring** (no bloquea CH01-12) | Guardaba estado, pero emitía unlock por logro individual | Corregido (no-duplicación) / wiring pendiente |
| CH15 Eventos Estacionales | `OnGameTimeChanged` / `SincronizarEstacionConFechaReal()` (`Chapter15_EventosEstacionales.cs:84-209`) | Sí (fecha real), no requiere ciudad | No por ciudad; requiere pasar por estaciones (espera temporal, no bloquea otros) | **BUG real corregido** (duplicaba activación al reinicializar) | Corregido |
| CH16 Minijuegos Opcionales | `JugarMiniJuego()` (`Chapter16_MiniJuegosOpcionales.cs:150-251`) | Solo si UI/sistema lo invoca | No por ciudad; **atascado por falta de invocación** (no bloquea CH01-12) | Sí (`ch16Unlocked`) | Pendiente de wiring externo |

## Hallazgos verificados (archivo:línea) y corrección

1. **CH02 se reanudaba mal y podía repetir unlock al cargar partida** (real).
   - Evidencia: `Chapter01_02_PrimerFuego.cs:64-67` restauraba CH02 desbloqueado como `EnProgreso` si `ch02RecipesCooked > 0`; no existía `ch02Completed` en `SaveData_Chapters.cs` (solo `ch02Unlocked` + contadores).
   - Efecto: al reabrir, un CH02 ya completado volvía a `EnProgreso` y `CheckCH02Progress()` (`:150-175` antiguo) podía volver a disparar `TriggerChapterUnlocked("CH02"... )` al siguiente cliente.
   - Corrección mínima: `Chapter01_02_PrimerFuego.cs` ahora restaura `Completado` cuando `ch02Unlocked && ch01Completed && ch02RecipesCooked >= 1`; `UnlockCH02(resetProgress)` evita resetear progreso en reconciliación; `OnRecipeCooked` llama `CheckCH02Progress()` para no quedar atascado tras cocinar.

2. **CH02 usaba bus de unlock distinto al resto / evento muerto** (real).
   - Evidencia: CH02 disparaba `ChapterGameEvents.TriggerChapterUnlocked(...)` (`Chapter01_02_PrimerFuego.cs:168` antiguo). CH03-CH16 usan `ChapterUnlockedEvents.Trigger(...)`; `Chapter12` escucha `ChapterUnlockedEvents.OnChapterUnlocked` (`Chapter12_CampanaCompleta.cs:75-76`). `ChapterGameEvents.OnChapterUnlocked` no tiene suscriptores (solo `ChapterEventBridge` lo publica).
   - Corrección mínima: CH02 ahora usa `ChapterUnlockedEvents.Trigger("CH02","Primer Fuego")`.

3. **CH03 podía atascar campaña en lanzamiento solo-restaurante** (real).
   - Evidencia: objetivo/contrato pide 3 proveedores (`CampaignContract.cs:156-165`), pero la ciudad está bloqueada al lanzamiento. Además `OnIngredientPurchased` no es disparado por el bridge (`grep TriggerIngredientPurchased` = solo definición/uso local) y `CountUniqueSuppliers()` devolvía `""` para IDs sin `_` (`Chapter03_IngredienteFaltante.cs:196-206` antiguo), haciendo imposible el unlock con IDs normales.
   - Efecto: CH03 no completaba => `CampaignContract` bloquea CH04+ por cadena secuencial.
   - Corrección mínima: `OnInventoryChanged` añade/actualiza claves nuevas y CH03 desbloquea por inventario real distinto en stock (>=3 ingredientes distintos) como progreso válido de restaurante; sin tocar SaveData ni economía.

4. **CH12 parseaba mal CH10-CH16 y podía duplicar conteo** (real).
   - Evidencia: `ExtraerNumeroCapitulo` tomaba el primer dígito (`Chapter12_CampanaCompleta.cs:143-156` antiguo) => `CH10/11/12` se leían como `1`.
   - Corrección mínima: parser multi-dígito + `HashSet` por sesión para no contar dos veces el mismo capítulo.

5. **CH14 emitía unlock de capítulo por cada logro individual** (real).
   - Evidencia: `ActualizarProgresoLogro` hacía `ChapterUnlockedEvents.Trigger("CH14", "Logro Desbloqueado: ...")` y guardaba `ch14Unlocked=true` por cada logro (`Chapter14_LogrosTrofeos.cs:297-314` antiguo).
   - Efecto: spam de eventos CH14 y conteo duplicado en CH12.
   - Corrección mínima: solo persiste progreso del logro; el unlock del capítulo se emite únicamente en `CheckCH14Progress()` al umbral.

6. **CH15 duplicaba progreso/historial al reinicializar** (real).
   - Evidencia: `ActivarEvento()` incrementaba siempre `eventosEstacionalesActivados` (`Chapter15_EventosEstacionales.cs:150-182` antiguo). `Initialize()` no sincronizaba en carga normal y podía reactivar en rutas de init.
   - Corrección mínima: sincroniza estación real en init e idempotencia por estación (no repite la misma estación).

7. **CH13 tenía comentario XML/método incompleto** (real, menor).
   - Evidencia: `Chapter13_SistemaMisiones.cs:212-216` antiguo dejaba `/// Registra progreso en la misión.` sin método/cierre limpio.
   - Corrección mínima: se removió el stub colgado.

## Hallazgos no corregidos (fuera de mínimo seguro / alcance)

- **CH13/CH14/CH16 sin wiring completo:** `TriggerMissionStarted/Completed` y `ActualizarProgresoLogro()` no tienen callers; CH16 solo avanza si alguien llama `JugarMiniJuego()`. No bloquean CH01-CH12 y no dependen de ciudad; quedan pendientes de integración por el sistema dueño (UI/misiones/logros).
- **CampaignContract gating CH04-CH12:** el contrato canónico es secuencial aunque CH04-CH06 estén marcados `isMandatory=false`. No lo cambié para no alterar semántica global de campaña.
- **CH06.OnGoldChanged** acumula oro de frenesí de forma aproximada/inconsistente (`Chapter06_ModoFrenesi.cs:125-140`); no bloquea ni duplica recompensa de unlock.
- **`CustomRadioManager` duplicado Narrative/Phone**: reportado, no editado.

## Prueba EditMode añadida
- `Assets/_Projet/Scripts/Core/Editor/ChapterCampaignResumeEditModeTests.cs`
  - Reanuda CH02 completado sin reemitir unlock y completa CH02 al cocinar.
  - CH03 desbloquea con inventario de restaurante (3 ingredientes distintos).
  - CH12 parsea `CH10/CH11` y no duplica.
  - CH14 no emite unlock por logro individual; sí al umbral.
  - CH15 no duplica progreso al reinicializar.

**Ejecución de tests:** no ejecutada (Unity no disponible en este entorno; la tarea prohíbe ejecutar Unity).
