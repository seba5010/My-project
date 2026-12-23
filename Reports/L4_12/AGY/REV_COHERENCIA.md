# REV_COHERENCIA · Auditoría de coherencia del restaurante (`02_Restaurant`)

- **Proyecto:** Villa del Chef (Unity 6, 2D) · `D:\escritorio\juego creado\My project`
- **Fecha:** 2026-12-18
- **Agente:** opencode (revisión, SOLO LECTURA)
- **Pregunta del dueño:** *«¿Cómo va el restaurante en general, es todo coherente: la cocina, los personajes?»*
- **Método:** lectura de `AGENTS.md`, de los informes `Reports/L4_12/AGY/` (QA_*, FIX_*, MUEBLES_*, HORNO_LENA, ANIM_COCCION) y `Reports/L4_12/FRAMES/` (FRAMES_RESTO, AMARO_RIGHT, idle_integrado_1218.csv), cruzados con el código y la escena real cuando el dato era verificable. Se consultó además el último pase de pruebas (`Reports/L4_12/pass49/editmode.xml`).
- **No se ejecutó Unity**, no se hizo git y no se modificó nada más que este informe.
- **Convención:** `VERIFICADO` = comprobado directamente en código/escena/assets en esta revisión o por un pase de pruebas real. `SOSPECHA` = solo puede confirmarse en ejecución (Play Mode / dispositivo), o viene de un informe y no lo pude verificar.

---

## Respuesta corta al dueño

El restaurante está **estructuralmente coherente y jugable**, con la cocina R15 bien ordenada, el comedor según tu decisión de mesas humildes y el flujo de clientes con sus bugs grandes ya corregidos. La última pasada EditMode está en verde: **1326 aprobadas, 0 fallidas, 3 omitidas de 1329** (`Reports/L4_12/pass49/editmode.xml:2`).

Lo que impide decir «100% listo» son tres frentes:

1. **Queda un bloqueante real de cocina**: el mostrador de despacho guarda los platos sin su estado térmico y los «recalienta» en cada carga; tras dos recargas un plato fresco queda inservible (`DeliveryCounter.cs:145-153,201-204` + `DishInstance.cs:209-216`). No lo cerró ningún FIX.
2. **La integración visual nueva de cocina y personajes está hecha como arte/curvas, pero aún no se ha visto dentro de Unity**: 34 hojas de animación de cocina, 36 variantes de muebles unidos, fusión modular y la olla están pendientes de importación y comprobación en juego (ANIM_COCCION, MUEBLES_UNIDOS_V2, MUEBLES_FUSION).
3. **Las hojas de personajes están a medias**: de la auditoría de frames quedan **56 hojas candidatas sin integrar y 215 celdas rojas**, y 8 personajes del paseo del menú quedaron fuera por márgenes asimétricos (FRAMES_RESTO.md:3; FIX_PASS44.md:13).

**Estimación global: ≈80 %** de coherencia (ver justificación por área abajo). No es un restaurante roto: es un restaurante con un bloqueante concreto y una cola de pulido visual pendiente de validación en el motor.

---

## Porcentaje estimado por área

| # | Área | % estimado | Justificación breve |
|---|---|---:|---|
| 1 | **Cocina** (R15, unión modular, fusión, horno a leña, animaciones) | **85 %** | R15 y horno fuera: 100 % verificado en plan/escena/código. Arte modular y animaciones implementados pero sin verificar en Unity. A-01/A-02 abiertos y el ciclo del plato tiene un BLOQUEANTE. |
| 2 | **Comedor** (mesas humildes, sillas, decoración, coherencia de estilo) | **88 %** | 4 mesas `table_wood` + 16 sillas verificadas; orientación de sillas corregida y con prueba en verde. Pendiente: política de profundidad mixta y contraste de estilo cocina premium vs. comedor humilde (intencional). |
| 3 | **Personajes** (jugador, ayudante, clientes: animación, idle, pies, ropa) | **72 %** | Roles de ropa correctos y bugs de grupo/servicio cerrados. Pero la integración de frames está incompleta (56 hojas, 215 celdas), 8 fichas fuera del paseo del menú y algunos idle aún imperfectos. |
| 4 | **Flujo de la primera sesión** (tutorial, abrir, cliente, pedido, cocinar, servir, cobrar, guardar) | **78 %** | B-01 (guía), C-01 y C-02 corregidos y con pruebas verdes; guardado QG-01..05 corregido. Queda C-03 y varias menores; no hay una pasada real de Play Mode. |
| 5 | **Hallazgos QA cerrados tras los FIX** | **55 %** | De ~66 hallazgos/sospechas contabilizados en los 9 QA: ~36 cerrados (corregidos, descartados o por diseño) y ~30 abiertos o parciales. El más grave es el bloqueante de cocina. |

---

## 1. Cocina

### 1.1 Orden R15 y unión modular

| Ítem | Estado | Evidencia |
|---|---|---|
| Cocina 16×6 (`x: 8..23, y: 1..6`) con 15 slots y pasillo `y = 2..4` libre | **VERIFICADO** | `KitchenLayoutPlan.cs:46-72`; `GridManager` acota la zona; el plano no tiene slots en `y = 2..4`. |
| Pared sur actual: cocina (9,1), freidora (11,1), parrilla (12,1), mesón auxiliar (14,1), horno industrial (15,1), mesón sur (17,1), despacho (20,1) | **VERIFICADO** | Escena: `Station_MesonSur` `02_Restaurant.unity:4527` con `gridPosition: {x: 17, y: 1}` (`:4561`); `DeliveryCounter` (20,1) (`:26884`); `Station_MesonAuxiliar` (14,1) (`:30934`). |
| Pared norte: fregadero (9,5), procesador (11,5), amasado (14,5), preparación (16,5), congelador (18,5), refrigerador (19,5), molino (21,5), microondas (22,5) | **VERIFICADO** | `KitchenLayoutPlan.cs:59-71`; objetos serializados presentes (`Station_Fregadero Doble`, `Station_Mesa de Preparacion`, `CraftingStation_Mesa de Amasado`, `Station_Arcón Congelador`, etc.). |
| Módulos unidos/fusionados (`KitchenModuleJoin`, 36 variantes `Unidos/`) | **SOSPECHA** | `MUEBLES_UNIDOS_V2.md:9-18` y `MUEBLES_FUSION.md:7-9`: compilado por Roslyn y verificado en PNG, pero «quedan pendientes la importación real, la ejecución EditMode y la inspección en juego». |
| Animaciones de cocción (34 hojas) y olla (17 celdas) | **SOSPECHA** | `ANIM_COCCION.md:9-15` y `MUEBLES_FUSION.md:15`: 8 cuadros a 9 fps, PPU 32, Point; pendiente importación y comprobación en juego de parejas con estados distintos y visibilidad de platos. |

**Lectura:** la cocina *funcional/espacial* está sólida y coincide con el canon R15. La cocina *visual nueva* (módulos unidos, fusión, animaciones) está entregada como arte y código con verificación estática, pero nadie la ha visto todavía dentro de Unity.

### 1.2 Horno a leña fuera del arranque

| Ítem | Estado | Evidencia |
|---|---|---|
| El horno a leña ya no está en la cocina inicial; su casilla (17,1) la ocupa el mesón sur | **VERIFICADO** | `Station_MesonSur` en (17,1) (`02_Restaurant.unity:4527,4561`). `HORNO_LENA.md:5`: «Station_MesonSur, un kitchen_worktop de dos casillas en (17,1)». |
| El horno a leña se compra y queda condicionado a `exp_crops` | **VERIFICADO** | `BuildManager.cs:388-393`: `CanPurchaseFurniture` bloquea `station_horno` y `station_horno_stone` hasta que `exp_crops` esté desbloqueada. `HORNO_LENA.md:11`. |
| Recetas de horno cocinables en horno industrial mientras no haya horno a leña | **VERIFICADO** (código) / **SOSPECHA** (juego) | `HORNO_LENA.md:15`: `ProductionProfiles.CanCook` acepta `HornoIndustrial` para `Horno`. Pendiente prueba en motor. |

> Dato: `QA_RESTAURANTE.md` (A.1) aún describe `Station_Horno a la Piedra` en (17,1). Es un informe **desactualizado**: la escena actual tiene el mesón. Manda `HORNO_LENA.md` + escena real.

### 1.3 Hallazgos de cocina abiertos

| ID | Estado | Evidencia | Comentario |
|---|---|---|---|
| **QA_COCINA Bug 1 (BLOQUEANTE)** | **ABIERTO · VERIFICADO** | `DeliveryCounter.cs:145-153` no persiste `reheatCount`, `preservationState` ni `stateChangedTimestampSeconds`; `:201-204` llama `ReheatDish()` para todo plato fresco; `DishInstance.cs:209-216` incrementa `reheatCount` y reinicia la edad. | `FIX_RESTAURANTE2.md:9` lo dejó «PARCIAL/Pendiente». Tras 1 recarga el plato ya no se puede refrigerar; tras 2 deja de ser servible y ocupa plaza del mostrador sin salida jugable. |
| **QA_COCINA Bug 2 (GRAVE)** | **PARCIAL** | `KitchenActor.cs:269-279` libera `isReserved` al terminar, pero no vuelve a guardar el plato. | El plato deja de estar «perdido»: queda disponible para otra orden compatible (`DeliveryCounter.cs:271`). No se auto-conserva en frío. `FIX_RESTAURANTE2.md:10` lo dejó a decisión. |
| **QA_COCINA Bug 3 (GRAVE)** | **CERRADO** | `DeliveryCounter.cs:17` ahora dice «Opciones de frío»; `FIX_RESTAURANTE2.md:11` corrigió el aviso silencioso en `PreservationUI.cs:163-201`. | El prompt ya no promete una acción que no ocurre. |
| **QA_COCINA Bug 4 (MENOR)** | **ABIERTO** | Mismo contrato de persistencia incompleto (`DeliveryCounter.cs:145-153`). | La edad del plato se reinicia al cargar. Se cierra junto con el Bug 1. |
| **A-01 (MENOR)** | **ABIERTO · VERIFICADO** | `stove_01.asset:43-46`, `station_fregadero.asset:43-46`, `station_refrigerador.asset:39-42`, `crop_plot.asset:24-27`: los 4 sprites direccionales siguen en `{fileID: 0}`. | Contrato §4.7 de tres variantes incumplido; en escena no se ve roto porque hay respaldo `shopIcon`. |
| **A-02 (MENOR)** | **ABIERTO · VERIFICADO** | `KitchenLayoutPlan.cs:81-88` sigue incluyendo `station_prensalactea` y `station_marmitadulce`, sin slot en `Slots`. | Sin llamadores hoy; riesgo de consistencia. |

---

## 2. Comedor

| Ítem | Estado | Evidencia |
|---|---|---|
| 4 mesas humildes `table_wood` 2×2 en (11,9), (19,9), (11,12), (19,12) | **VERIFICADO** | `DiningLayoutPlan.cs:164-169`; escena: `Table_11_9` (`02_Restaurant.unity:18460`), `Table_19_9` (`:4340`), `Table_11_12` (`:5730`), `Table_19_12` (`:3414`). |
| 16 sillas `chair_wood` (4 por mesa) | **VERIFICADO** | `DiningLayoutPlan.cs:179-203`. |
| Orientación de sillas (sur 180° con `chair_wood_back`, norte 0°) | **VERIFICADO** | `FIX_PASS44.md:17-19`; prueba `ChairFacing_RestoresDirectionalSpriteAfterLoad` en verde (`pass49/editmode.xml:61`). |
| Umbral de entrada/salida `(16,15)` y fila `y = 15` libre | **VERIFICADO** | `CustomerManager.cs:26,28`; `DiningLayoutPlan.cs:40-44`. |
| Decoración de muros/planters sin bloquear ejes | **VERIFICADO** (plano) / **SOSPECHA** (visual) | `DiningLayoutPlan.cs:215-222`; `FIX_RESTAURANTE1.md:12`. |
| Profundidad de dibujo coherente | **SOSPECHA · ABIERTO** | La política sigue mezclada: mesa `sortingOrder = 2` (`RestaurantSceneSetupEditor.cs:2570`), silla `1` (`:2631`), plantas `3` (`:2643`), mientras los personajes usan Y-sort con mínimo 6 (`PlayerController.cs:291-292`). Un personaje detrás de una mesa puede dibujarse encima. Sin verificación en juego. |
| Coherencia de estilo con la cocina nueva | **OBSERVACIÓN** | La cocina se rediseñó a un estilo premium (acero/cobre, 18 frentes y 17 espaldas, `MUEBLES_REDISENO.md`), mientras el comedor arranca con madera humilde por tu decisión del 2026-12-17. Es coherente con la progresión «humilde → elegante», pero el contraste visual entre cocina y comedor es hoy muy marcado. |

---

## 3. Personajes

| Ítem | Estado | Evidencia |
|---|---|---|
| Ropa por rol: jugador de chef (negro por defecto o guardado) | **VERIFICADO** | `RestaurantBootstrap.cs:728`; `PlayerController.cs:174`. |
| Ayudante con uniforme elegido por el jugador | **VERIFICADO** | `HelperIntroDialogUI.cs:467-478,490-540` aplica el `CharacterSO` elegido y su outfit. |
| Clientes con ropa normal (`rnormal`) | **VERIFICADO** | `CustomerController.cs:1090` aplica `CharacterOutfit.Normal`; `CustomerManager.cs:325` valida caminar/idle normal. |
| Parejas enamoradas ya no rompen el spawn (QC-01) | **VERIFICADO** | `CustomerManager.cs:490-491` usa `SelectPartyTypes` y valida el conteo antes de instanciar. |
| Los miembros del grupo se independizan al salir (QC-02) | **VERIFICADO** | `CustomerPartyController.cs:241` (`SetParent(null, true)`). |
| Mesa de grupo abandonada tras comer queda sucia (QC-03) | **VERIFICADO** | `CustomerPartyController.cs:254` llama `MarkDirty()` antes de destruir el padre. |
| Idle/animaciones de personajes | **SOSPECHA · PARCIAL** | `FRAMES_RESTO.md:3`: 215 celdas rojas, 56 hojas candidatas sin integrar. `idle_integrado_1218.csv` mide 376 clips; casi todos con centroide < 2 px, pero el CSV es previo al último reenlace de Amaro. |
| Pies/alineación al piso | **SOSPECHA · PARCIAL** | Las tiras QA de Amaro muestran suelas completas sobre la guía roja Y=121 (`AMARO_RIGHT.md:5`), pero las 56 hojas restantes siguen pendientes de revisión visual. |
| Amaro Normal Idle_Right | **PARCIAL** | Tras el reenlace a la hoja reconstruida (anim actual referencia `410f297d…`: `Idle_Right.anim:24-30,54-57`), la medición es 1,63 px / 9,5 % (`FRAMES_RESTO.md:77`): cumple el umbral (<2 px, <10 %) pero empeoró respecto de 1,32 px. |
| Paseo del menú | **ABIERTO** | `FIX_PASS44.md:13`: 8 fichas (amelia, carlos, nico, nikol, tori, zack, sebas, tomas) quedaron fuera por márgenes laterales distintos de (6,6); hay que corregir las celdas de origen para reincorporarlas. |

> Nota: `AMARO_RIGHT.md:18` afirma que `Idle_Right.anim` todavía referencia la hoja original; el archivo actual ya referencia la reconstruida. Se marca el informe como desactualizado, no la animación como rota.

---

## 4. Flujo de la primera sesión

| Etapa | Estado | Evidencia |
|---|---|---|
| Tutorial paso 1: solo recetas que producen plato (C-02) | **VERIFICADO** | `TutorialManager.cs:128-137` (`ProducesDish` exige `outputIngredient == null`). Prueba `Tutorial_OnlyDishRecipesCountForFirstCook` citada en `FIX_RESTAURANTE1.md:9`. |
| Tutorial paso 2: guía «Toca CERRADO para abrir» (B-01) | **VERIFICADO (código)** | `TutorialManager.cs:224`; la flecha apunta al botón de estado cuando está cerrado (`TutorialTargetIndicator.cs:108-137`). El restaurante sigue arrancando cerrado por diseño. |
| Tutorial paso 2: flecha apunta a la mesa/servicio, no al despacho (C-01) | **VERIFICADO** | `TutorialTargetIndicator.cs:136-158` busca mesa con plato listo («¡SERVIR!»), pedido pendiente («¡TOMAR PEDIDO!») o espera. |
| Abrir restaurante → cliente → pedido → cocinar → servir → cobrar | **VERIFICADO (código)** / **SOSPECHA (juego)** | `QA_RESTAURANTE.md:B.1` trazó el flujo completo en código; `FirstSessionFlowTests` 3/3 en verde (`pass49/editmode.xml:2561`). No hay evidencia de una pasada real de Play Mode en este ciclo. |
| Guardar/cargar en primera sesión | **PARCIAL** | QG-01..05 corregidos con pruebas (`FIX_GUARDADO.md:9-13`); QG-09..13 siguen abiertos (`FIX_GUARDADO.md:21-27`). |
| Paso 0 avanza con compra «Paquete» antes de recibirla (C-03) | **ABIERTO · VERIFICADO** | `TutorialManager.cs:122-126` no distingue modalidad de entrega. |

---

## 5. Hallazgos de los QA que siguen sin resolver después de los FIX

| Origen | Hallazgo | Estado |
|---|---|---|
| QA_COCINA | Bug 1 · corrupción de platos en el mostrador (BLOQUEANTE) | **Abierto** |
| QA_COCINA | Bug 2 · plato huérfano de reserva | **Parcial** |
| QA_COCINA | Bug 4 · edad del plato se reinicia | **Abierto** |
| QA_RESTAURANTE | A-01 · sprites direccionales faltantes (4 SO) | **Abierto** |
| QA_RESTAURANTE | A-02 · IDs extra en `StarterFurnitureIDs` | **Abierto** |
| QA_RESTAURANTE | C-03 · compra «Paquete» avanza el tutorial | **Abierto** |
| QA_CLIENTES | QC-04 · `ServiceRecoveryPresenter` sin ruta de grupo | **Abierto** (no conectado al runtime) |
| QA_CLIENTES | QC-05 · `StoryEpisodeService.OnCustomerLeftHandler` no-op | **Abierto** |
| QA_CLIENTES | QC-06 · ganchos de afinidad sin llamar | **Abierto** (la afinidad además ya se persiste tras QG-02) |
| QA_CLIENTES | QC-07 · sillas extra/diagonales sin orientar | **Abierto** |
| QA_AYUDANTE | Bug 3 · worker creado por sistema | **SOSPECHA** (ocurre solo al confirmar la contratación y aplica el Friend elegido; no verificado en juego) |
| QA_AYUDANTE | Bug 4 · reservas residuales al despawn | **Abierto** (menor) |
| QA_AYUDANTE | Bug 5 · pathfinding no prioriza corredor | **Abierto** (menor) |
| QA_HUD | `CookStationUI` shade con `raycastTarget = true` | **Abierto · VERIFICADO** (`CookStationUI.cs:120`) |
| QA_CAPAS | Política de profundidad mixta (muebles fijos vs. Y-sort) | **Abierto** (diseño, sin verificación en juego) |
| QA_GUARDADO | QG-09 · tiempo offline sin tope | **Abierto** |
| QA_GUARDADO | QG-10 · normalización divergente | **Abierto** |
| QA_GUARDADO | QG-11 · campos gemelos `campaña`/`campana` | **Abierto** |
| QA_GUARDADO | QG-12 · campos de guardado muertos | **Abierto** |
| QA_GUARDADO | QG-13 · carrera de `Start` recetas/maestría | **Abierto** |
| QA_RECETAS | R5 · recompensa de misión con receta oculta | **Abierto** |
| QA_RECETAS | R7 · curva V1 de 22 recetas vs. 71 automáticas | **Abierto** |
| QA_RECETAS | R8 · desbloqueos por nivel si `Start` corre antes | **Abierto** (misma raíz que QG-13) |
| QA_RECETAS | R9 · receta secreta podría ser inalcanzable sin ciudad | **Abierto** (SOSPECHA) |
| QA_RECETAS | R10 · estaciones declaradas que ningún mueble crea | **Abierto** |
| QA_EXPANSIONES | `lockedInteriorOverlay` nunca visible / `gridBounds` de `exp_terrace` desalineado | **Abierto** (decisión/playtest) |
| FRAMES | 56 hojas candidatas, 215 celdas rojas, 8 fichas del menú | **Abierto** |
| ANIM_COCCION / MUEBLES_* | Verificación en Unity de arte nuevo | **Pendiente** |
| HORNO_LENA | Pruebas EditMode, compra y carga de partidas del horno | **Pendiente** |
| FIX_PASS41 | Reimportar los 4 `.meta` corregidos en Unity | **Pendiente** (las copias `_fix` ya no existen: verificado) |

---

## 6. Divergencias entre informes y estado actual

Los QA se escribieron en distintos momentos del día y algunos puntos ya cambiaron:

| Informe | Afirma | Estado actual |
|---|---|---|
| `QA_RESTAURANTE.md` A.1 | Horno a la piedra en (17,1) | Mesón sur en (17,1) (`02_Restaurant.unity:4527`) |
| `QA_CAPAS.md` §1-2 | Pisos `-50`, muros `-40`, top walls `2` | Generadores ya usan pisos `-30` y muros `-20` (`RestaurantSceneSetupEditor.cs:2008-2100`; `RestaurantBootstrap.cs:2050-2150`); la escena tiene ambos pisos en `-30` y no tiene `-50`/`-40` |
| `QA_HUD.md` | No se encontró joystick móvil | Existe `MobileTouchControlsUI` con joystick y botón de acción, instalado por `HUDController` (`FIX_HUD.md:13`) |
| `QA_AYUDANTE.md` Bug 3 | Se instancia un dummy sin contratar | El spawn ocurre en la confirmación de contratación y aplica la apariencia del Friend elegido (`HelperIntroDialogUI.cs:490-540`) |
| `QA_AYUDANTE.md` Bugs 1-2 | BLOQUEANTE/GRAVE | Descartados como falso positivo por `FIX_RESTAURANTE2.md:7-8` (con evidencia de liberación de reservas) |
| `AMARO_RIGHT.md` | `Idle_Right.anim` aún apunta a la original | Apunta a la reconstruida (`Idle_Right.anim:24-30,54-57`) |
| `QA_RECETAS.md` R4/R6 | Pendientes | R4 ya codeado en `PhoneUIController.RecipeBook.cs:273`; R6 implementado en `CookStationUI.cs:406-483` |

---

## 7. Las 10 prioridades ordenadas

1. **[BLOQUEANTE] Persistencia del mostrador de despacho** (QA_COCINA Bug 1 + Bug 4): guardar `reheatCount`, `preservationState` y `stateChangedTimestampSeconds`; restaurar de forma idempotente en vez de llamar siempre `ReheatDish()`. Hoy un plato fresco se vuelve inservible tras dos cargas.
2. **[GRAVE] Plato huérfano al caducar la orden** (QA_COCINA Bug 2): al liberar una reserva cuyo pedido ya no existe, devolver el plato a conservación o dejarlo explícitamente disponible para otra orden con feedback.
3. **[GRAVE] Integración de hojas de personajes** (FRAMES): integrar las 56 hojas candidatas pendientes y corregir las 8 fichas del menú con márgenes asimétricos; revisar pies/centroide con las tiras QA.
4. **[GRAVE] Verificación en Unity del arte nuevo de cocina**: importar y probar ANIM_COCCION (34 hojas), MUEBLES_UNIDOS_V2 (36 variantes), fusión modular y olla; correr EditMode y una captura en juego.
5. **[MEDIA] Validar el flujo real de primera sesión en Play Mode**: abrir restaurante, cliente, pedido, cocinar, servir, cobrar y guardar; incluye verificar la orientación de la cámara/posición de la flecha del tutorial.
6. **[MENOR] Tutorial C-03**: no avanzar el paso 0 con compra «Paquete» hasta que el ingrediente llegue al inventario.
7. **[MENOR] A-01**: asignar sprites direccionales a `stove_01`, `station_fregadero`, `station_refrigerador` y `crop_plot`.
8. **[MENOR] Guardado restante** (QG-09 a QG-13): tope de tiempo offline, normalización única, campos gemelos `campaña`/`campana`, campos muertos y carrera de `Start`.
9. **[MENOR] Recetas restantes** (R5, R7, R8, R9, R10): recompensa oculta, curva V1, desbloqueo por nivel, alcanzabilidad de la receta secreta y estaciones inexistentes.
10. **[MENOR] Pulido de UI/clientes/expansiones**: `CookStationUI` shade raycast (`CookStationUI.cs:120`), A-02, QC-04..QC-07, bugs menores 4-5 del ayudante y `gridBounds` de `exp_terrace`.

---

## 8. Límites de esta revisión

- Todo es análisis estático. **No se ejecutó Unity ni Play Mode**, así que las conclusiones de juego en marcha van marcadas SOSPECHA.
- La única evidencia dinámica disponible es la suite EditMode de `pass49` (1329 pruebas, 1326 aprobadas, 0 fallidas, 3 omitidas), que cubre muy bien lógica de sistemas pero **no sustituye una partida real**.
- Los porcentajes son estimaciones cualitativas del estado de cada área, no una métrica automatizada; se justifican en la tabla del inicio.
- No se auditó `05_Vicuna` (fuera de alcance: las revisiones se centran en `02_Restaurant`).
