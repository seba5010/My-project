# Plan de lanzamiento: jugabilidad, misiones y retención — Villa del Chef

**Fecha:** 2026-12-15
**Dirección y supervisión:** Claude Code. Desde el 2026-12-15 el propietario reasignó los roles: "a Codex tareas de diseño de assets o frames, a Antigravity que se encargue de desarrollar y tú te centras en supervisar". Claude no implementa: reserva, despacha, verifica, acepta o devuelve.
**Desarrollo:** Antigravity (agente `agy`). **Arte, assets y frames:** Codex (plugin `codex` en Claude Code).
**Otros agentes** (OpenCode, NVIDIA): si se reactivan, toman tarjetas solo con asignación de la dirección.
**Reglas que siguen vigentes:** `AGENTS.md` (todas) y `PROTOCOLO_DIRECCION_BITACORA.md` (reservas, turno único de Unity, plantillas, estados). Este plan no las reemplaza; define **qué** se hace y **en qué orden**.
**Prefijo de tarjetas:** `VDC-L` (L = Lanzamiento). Las tarjetas previas del backlog conservan su ID y su estado.

---

## 0. Cómo usar este documento (para cualquier IA)

1. Leer `AGENTS.md`, este plan y la última entrada de `AI_SESSION_LOG.md`.
2. Tomar **solo** una tarjeta de tu rol (§6) con estado `POR_TOMAR` y dependencias cumplidas.
3. Registrar `RESERVA` en `AI_SESSION_LOG.md` (o en tu bitácora exclusiva) con rutas exactas, según §4 del protocolo.
4. No tocar archivos reservados por la dirección (§7). Si tu tarea los necesita, pídelo en la bitácora.
5. Entregar con la plantilla `ENTREGA_PARA_REVISION`. La dirección revisa y cambia el estado.
6. Sin commit ni push sin autorización expresa del propietario.

---

## 1. Diagnóstico (revisión del 2026-12-15, HEAD `cc02e72a`)

Todo lo de esta sección fue verificado en el código o en los assets; las rutas permiten repetir la comprobación.

### D1. Infraestructura: el proyecto cambió de carpeta y las herramientas apuntan a la ruta vieja

- El proyecto vive en `D:\escritorio\juego creado\My project`, pero **los 28 scripts `.ps1`/`.bat` de la raíz**, `Assembly-CSharp.csproj` y los comandos de `PROTOCOLO_DIRECCION_BITACORA.md` §11.2 usan `D:\escritorio\My project`, que ya no existe.
- Consecuencia: `dotnet build Assembly-CSharp.csproj` falla con `CS0006` (analizador no encontrado) y ningún script de pruebas o build funciona tal cual. Cualquier IA que siga el protocolo al pie de la letra queda bloqueada.
- Con una copia temporal del `.csproj` con la ruta corregida: **runtime 0 errores / 15 advertencias, editor 0 errores / 5 advertencias**. El código compila; lo roto es el entorno.

### D2. Seis sistemas de progresión en paralelo, sin una columna central

El jugador no sabe "qué hago ahora" porque conviven, sin coordinarse:

| Sistema | Archivo | Estado en partida |
|---|---|---|
| Tutorial de 5 pasos | `Scripts/Managers/TutorialManager.cs` | Guardado en `SaveData` |
| Tips contextuales | `Scripts/Managers/ContextualTutorialManager.cs` | `PlayerPrefs` |
| 32 misiones (11 generales + 21 de arco) | `Scripts/Managers/QuestManager.cs`, `Resources/Quests/` | Guardado |
| Contrato de campaña CH01–CH10/12 (20 objetivos) | `Scripts/Narrative/CampaignContract.cs`, `Resources/CampaignContracts/Default.asset` | — |
| 24 "capítulos" C# | `Scripts/Narrative/Chapters/Chapter01..24_*.cs` (creados por `RestaurantBootstrap`) | Los nombres son funciones de desarrollo (`Chapter23_AudioCompleto`, `Chapter18_GuardadoAvanzado`), no capítulos de historia |
| 40 episodios + misión milagro de Nico | `Scripts/StoryEpisodes/`, `Scripts/MiracleQuest/` | — |

No hay una sola fuente que diga "siguiente objetivo". Esto es la causa principal de que las misiones "no sean coherentes".

### D3. Incoherencias concretas en las misiones

1. **Todo se activa a la vez.** `QuestSO` no tiene `requiredLevel` ni prerrequisitos. `QuestManager.LoadQuests()` activa las **11 misiones generales desde el nivel 1**. Ejemplos imposibles al inicio:
   - `quest_marina_salmon` pide `rec_salmon_grill` (unlockLevel **9**).
   - `quest_lucas_terrace` pide comprar una expansión.
2. **Duplicados que confunden:** `quest_serve_burgers` y `quest_bruno_grill` piden lo mismo (`rec_burger`); `quest_harvest_strawberries` y `quest_elena_garden` también (`crop_strawberry`). Además, `quest_amelia_kitchen`, `quest_bruno_grill`, `quest_marina_salmon`, `quest_lucas_terrace`, `quest_sofia_prestige`, `quest_tomas_flour` y `quest_elena_garden` llevan el nombre de un comerciante pero tienen `merchantID` vacío: no cuentan para su relación ni su arco.
3. **Arcos que se aceptan sin poder completarse.** `CanAcceptArcQuest` solo exige haber cerrado la misión anterior y, a veces, la actitud. No revisa el nivel de la receta:
   - `quest_bruno_03` → `rec_churrasco_italiano` (nivel 4)
   - `quest_amelia_02` → `rec_cazuela_pollo` (nivel 7)
   - `quest_marina_03` → `rec_pescado_frito` (nivel 7)
4. **Las compras del teléfono no cuentan para misiones.** `CollectIngredients` solo se emite desde `NPC/VendorController.cs` y `UI/MarketUI.cs`. `Phone/PhoneShopService.cs` nunca lo emite, y además entrega una variante congelada (`GetFrozenDeliveryVariant`) con otro `itemID`, así que aunque lo emitiera no coincidiría con `targetID`. Afecta a `quest_elena_01`, `quest_elena_03`, `quest_bruno_01` y `quest_marina_01`.
5. **Las recompensas alimentan otras misiones.** `EconomyManager.AddCoins` emite `EarnCoins` para *cualquier* ingreso, incluido el cobro de una misión. Cobrar una misión hace avanzar `quest_earn_coins`, `quest_sofia_prestige` y `quest_sofia_03`.
6. **Recompensas sin peso económico.** `ChileEconomyPrices` reescala en tiempo de ejecución `rewardCoins ×40` (con tope entre 2.500 y 40.000 CLP). Una misión paga entre 4.400 y 14.000 CLP; las expansiones cuestan entre 200.000 y 650.000 CLP y el capital inicial es de 250.000 CLP. Las misiones casi no mueven la economía y por eso no motivan.
7. **Mentor con dos nombres.** El tutorial y `ContextualTutorialManager` hablan del "Chef Matías"; `AGENTS.md` define como mentor a **Don Mateo**. Hay que confirmar si son dos personajes. Si no lo son, se unifica.
8. **Primer paso del tutorial ("cosecha tu primer ingrediente").** Hay que comprobar en Play Mode que las 3 parcelas iniciales (`RestaurantBootstrap.cs:1135`, gridPosition (8,17), (13,17), (18,17)) estén listas o tengan semilla. Si el jugador tiene que sembrar y esperar sin que nadie se lo diga, el primer minuto se estanca. También hay que verificar que esa ubicación no contradiga R20 (huerto oeste, nada frente al restaurante).

### D4. Estados técnicos sin prueba humana

El backlog tiene **111 tarjetas `ACEPTADA_TECNICA` contra 18 `ACEPTADA`**. Todas las P0 de la prueba humana (UAT-003, 007, 016, 017, 018, 021, 030, 032, 037, 043, 049) están en `ACEPTADA_TECNICA`, pero ninguna volvió a jugarse con una persona después del arreglo. Hoy no hay evidencia de que una partida nueva sea disfrutable durante 30 minutos.

### D5. Sistemas de retención que ya existen pero no se ven

Maestría de recetas (`RecipeMasteryManager`), Milagros, Estaciones/feriados, Frenesí, Álbum, Cuaderno, Mensajes de la villa y relación con comerciantes (0–10) ya existen. Ninguno aparece como "meta siguiente" en el HUD. **Tampoco hay cierre del día con resumen ni encargos diarios**: son los dos ganchos de retorno más baratos y no existen.

### D6. Higiene de lanzamiento

Hay más de 30 logs, `.docx` y scripts de prueba en la raíz; `Scripts/UI/PhoneUIController.cs.radioelqui.bak` está dentro de `Assets`; `02_Restaurant_Plaza.unity` está en Build Settings y hay que decidir si va en 1.0. Las escenas de prueba no deben entrar al build.

---

## 2. Qué significa "jugable" y "adictivo" (criterios medibles)

Una partida nueva, jugada por una persona que no conoce el juego, en PC y en móvil 20:9:

| Momento | Meta | Cómo se mide |
|---|---|---|
| Primer control | ≤ 60 s desde "Nueva partida" hasta mover al chef | Cronómetro en la prueba humana |
| Primer plato cocinado | ≤ 3 min | Evento `CookDishes` con marca de tiempo |
| Primer cliente que paga | ≤ 5 min | `OnCustomerServed(satisfied=true)` |
| Primera misión cobrada | ≤ 8 min | `OnQuestCompleted` |
| Nivel 2 | 10–12 min | `OnLevelUp` |
| Primer arco de comerciante aceptado | ≤ 15 min | `OnMerchantMissionStarted` |
| Primera expansión comprable | 45–60 min de juego | Simulación económica (L3-02) |
| Sin bloqueos | 0 momentos de "no sé qué hacer" de más de 30 s | Notas del observador |
| Sin errores | 0 excepciones en consola durante 30 min | Log de Play Mode |

**Regla de diseño central:** siempre hay **exactamente un "Próximo objetivo"** visible en la esquina (R14), con texto de acción ("Compra 3 lechugas a Elena en la Verdulería") y, cuando aplica, una pista de dónde ir.

**Ciclos de juego que deben quedar enganchados:**

- **Corto (30–90 s):** pedido → cocinar → servir → propina.
- **Medio (5–15 min):** misión con recompensa visible y celebración.
- **Largo (1–3 sesiones):** arco de comerciante, capítulo de historia, expansión.
- **Diario:** 3 encargos del día, racha y resumen al cerrar el restaurante ("mañana: …").

---

## 3. Arquitectura objetivo: la Columna de Progresión

**Decisión de dirección:** `QuestSO` + `QuestManager` es la **única fuente de verdad** para los objetivos del jugador. Los demás sistemas se conectan a ella o se apagan para 1.0.

1. `QuestSO` gana campos (aditivos y compatibles con saves, porque el guardado es por `questID`):
   - `requiredLevel` (int, 1 por defecto)
   - `prerequisiteQuestIDs` (string[])
   - `category` (`Historia`, `Comerciante`, `Diaria`, `Secundaria`)
   - `chapter` (int) y `sortOrder` (int)
   - `hintText` (texto de "dónde ir / qué hacer")
2. `QuestManager` calcula el estado de cada misión: `Bloqueada → Disponible → Activa → ListaParaCobrar → Completada`.
   - Como máximo 1 de historia + 3 secundarias activas a la vez. El resto queda en cola, sin desaparecer.
   - API nueva: `GetNextObjective()`, la usan el tracker del HUD y el teléfono.
   - Las misiones de arco exigen `requiredLevel` ≥ `unlockLevel` de la receta objetivo, o desbloquean esa receta al aceptarse.
3. `TutorialManager` sigue siendo el presentador del primer minuto; al completarse habilita el Capítulo 1. `ContextualTutorialManager` solo muestra tips, no gobierna el progreso.
4. `CampaignContract`, `Chapter01..24`, `StoryEpisodes` y `MiracleQuest` se auditan (L3-06): **mapear a QuestSO, dejar como contenido de fondo o desactivar para 1.0**. No se borra nada; se decide con el propietario.
5. Toda fuente de progreso se emite con el `itemID` **canónico**: compras del teléfono (al entregarse o retirarse el paquete), vendedores y cosecha, según la definición de cada tipo. Los ingresos por recompensa no cuentan como `EarnCoins`.

---

## 4. Fases y tarjetas

Calendario de referencia: **S1** 15–21 dic · **S2** 22–28 dic · **S3** 29 dic–4 ene · **S4** 5–11 ene · **S5** 12–18 ene · **S6** 19–25 ene 2027.

### Fase L0 — Entorno que funciona (S1)

| ID | P | Estado | Rol | Depende | Entregable y aceptación |
|---|---|---|---|---|---|
| `VDC-L0-01` | P0 | `ACEPTADA_TECNICA` | Antigravity | — | Los 28 `.ps1`/`.bat` resuelven la ruta del proyecto con `$PSScriptRoot` / `%~dp0` en lugar de la ruta fija. Se corrige §11.2 del protocolo y la guía de pruebas. Aceptación: `grep "escritorio\\My project"` = 0 en scripts activos; un script focal corre de punta a punta. |
| `VDC-L0-02` | P0 | `ACEPTADA` | Claude (supervisión) | L0-01 | Abrir el proyecto en Unity 6000.6.2f1 para regenerar los `.csproj`. Correr la suite EditMode completa y publicar total/pass/fail/skip, XML y log como baseline de diciembre. Aceptación: `dotnet build` de runtime y editor en 0 errores sin copias temporales. |
| `VDC-L0-03` | P1 | `ACEPTADA_TECNICA` | Claude | — | `COORDINACION_ACTUAL.md` y `BACKLOG_MAESTRO_ACTIVO.md` apuntan a este plan como guía vigente; los documentos históricos quedan marcados como contexto. |

### Fase L1 — Línea base de juego real (S1)

| ID | P | Estado | Rol | Depende | Entregable y aceptación |
|---|---|---|---|---|---|
| `VDC-L1-01` | P0 | `POR_TOMAR` | Propietario + Claude (observador) | L0-02 | Prueba humana de 30 min con partida nueva (Boot → Menú → Prólogo → Restaurante), en PC y, si se puede, en móvil. Se llena la tabla de §2 con tiempos reales y se registra cada momento de confusión, bug o aburrimiento con hora y captura. Resultado: lista priorizada de bloqueos `VDC-L1-xx`. |
| `VDC-L1-02` | P0 | `POR_TOMAR` | Antigravity | L0-02 | Prueba PlayMode "primera sesión": save nuevo y aislado → tutorial completo con eventos simulados → primer cobro de misión → nivel 2. Debe fallar hoy si D3.1 o D3.4 bloquean, y pasar después de L2. Sin tocar el save real. |
| `VDC-L1-03` | P1 | `POR_TOMAR` | Claude (Play Mode, tras L0-02) | L0-02 | Verificar en Play Mode el estado inicial de las parcelas (D3.8), el nombre del mentor (D3.7) y las 11 P0 de UAT en una sola pasada. Una línea PASS/FAIL por P0, con captura. |
| `VDC-L1-04` | P0 | `ACEPTADA_TECNICA` | Antigravity (solo lectura) | L0-01 | **Matriz de trazabilidad con los 3 documentos Word del propietario** (GDD Actualizado, Documento Maestro v1, Auditoría Prueba Humana v2). Por cada objetivo: `IMPLEMENTADO` (archivo:línea), `PARCIAL`, `AUSENTE` o `REQUIERE_PLAYMODE`. Cubre GDD §0.1, §2, §11, §13, §17, §23, §31.1, §32, §45–60; Maestro §35, §42, §65; UAT-001…052. Entregable: `Documentation/PlanLanzamiento/TRAZABILIDAD_WORD_V1.md`. Claude convierte cada `AUSENTE`/`PARCIAL` en tarjeta. |

### Fase L2 — Columna de misiones coherente (S2–S3) — **desarrolla Antigravity, aprueba Claude**

| ID | P | Estado | Rol | Depende | Entregable y aceptación |
|---|---|---|---|---|---|
| `VDC-L2-01` | P0 | `ACEPTADA_TECNICA` | Antigravity | L0-02 | Campos nuevos en `QuestSO` (§3.1), con valores por defecto que no cambian el comportamiento de los saves existentes. Test de migración: un save v16 con misiones cargadas conserva progreso y cobros. |
| `VDC-L2-02` | P0 | `ACEPTADA_TECNICA` | Antigravity | L2-01 | `QuestManager`: estados, límite de activas, cola y `GetNextObjective()`. Tests EditMode: bloqueo por nivel, prerrequisitos, límite, desbloqueo al subir de nivel, idempotencia al recargar. |
| `VDC-L2-03` | P0 | `POR_TOMAR` | Antigravity | L2-01 | Corregir fuentes de progreso: el teléfono emite `CollectIngredients` con el ID base canónico al entregar o retirar; `AddCoins` recibe un origen y las recompensas de misión no cuentan para `EarnCoins`. Tests por fuente. |
| `VDC-L2-04` | P0 | `POR_TOMAR` | Antigravity | L2-02 | Arcos: `CanAcceptArcQuest` valida nivel contra `unlockLevel` de la receta objetivo; `VendorUI` muestra "Disponible en nivel N". Tests para bruno_03, amelia_02 y marina_03. |
| `VDC-L2-05` | P0 | `POR_TOMAR` | Antigravity (datos) — diseño aprobado por propietario 2026-12-15 | L2-02 | Pase de datos sobre las 32 misiones: niveles, prerrequisitos, duplicados resueltos (fusionar o reasignar a su comerciante) y **Historia Cap. 1–5** (unas 15 misiones con contenido que ya existe). Orden propuesto de comerciantes: Elena (N1) → Tomás (N2) → Bruno (N3) → Sofía (N4) → Lucas (N5) → Marina (N6) → Amelia (N7). Entregable previo: tabla de diseño en `Documentation/PlanLanzamiento/MISIONES_COLUMNA_V1.md` para aprobación **antes** de tocar assets. |
| `VDC-L2-06` | P1 | `POR_TOMAR` | Antigravity | L2-05, L1-03 | Tutorial → Capítulo 1: al terminar el tutorial se activa la primera misión de historia. Se unifica el nombre del mentor según decisión del propietario. El paso 1 funciona con las parcelas reales. |
| `VDC-L2-07` | P0 | `POR_TOMAR` | Antigravity (lógica) + Codex (arte) | L2-02 | `QuestHUDTrackerUI` muestra siempre el Próximo objetivo (R14: esquina superior derecha, sin modal central), con barra de progreso, pista y acceso a la app Misiones del teléfono. Capturas 16:9 y 20:9. |
| `VDC-L2-08` | P1 | `POR_TOMAR` | Antigravity (lógica) + Codex (arte) | L2-02 | Celebración de cobro (moneda, XP, sonido `PlayCoin`) y `LevelUpModalUI` con "Desbloqueaste: …" y "En nivel N+1: …". Sin tapar la cocina (R10, R14). |

### Fase L3 — Ciclo que engancha (S3–S4)

| ID | P | Estado | Rol | Depende | Entregable y aceptación |
|---|---|---|---|---|---|
| `VDC-L3-01` | P0 | `POR_TOMAR` | Antigravity | L2-02 | Encargos diarios: 3 misiones `Diaria` sorteadas cada día de juego desde un pool por nivel, con racha y bono al completar las 3. Persistido en `SaveData` con migración (requiere reserva exclusiva de `SaveData.cs`). |
| `VDC-L3-02` | P0 | `POR_TOMAR` | Antigravity | L0-02 | Simulador económico de Editor: ingreso por hora de servicio en cada nivel contra costos de expansiones, muebles e ingredientes. Propuesta de curva y de recompensas de misión (reemplazar el ×40 por valores explícitos en CLP). Meta: primera expansión a los 45–60 min. Solo informe y tabla; el cambio de datos lo integra Claude. |
| `VDC-L3-03` | P1 | `POR_TOMAR` | Antigravity | L2-05 | Cierre del día: al cerrar el restaurante, un resumen con ingresos, clientes, propinas, estrellas, misiones avanzadas y "mañana: …" (siguiente objetivo o encargo). Esquina o panel inferior, nunca modal central. |
| `VDC-L3-04` | P1 | `POR_TOMAR` | Antigravity | L2-05 | Relación con comerciantes con beneficios visibles en `VendorUI`: descuento por nivel, ingrediente exclusivo y receta al cerrar el arco. |
| `VDC-L3-05` | P2 | `POR_TOMAR` | Antigravity | L3-02 | Hitos de reputación (estrellas del restaurante) que desbloquean muebles o recetas, conectados al tracker. |
| `VDC-L3-06` | P1 | `POR_TOMAR` | Codex (auditoría) → Claude (decisión) → propietario | L2-02 | Auditoría de `CampaignContract`, `Chapter01..24`, `StoryEpisodes`, `MiracleQuest` y `ContextualTutorialManager`: qué ve el jugador, qué emite eventos y qué choca con la Columna. Propuesta por sistema: mapear, mantener de fondo o desactivar en 1.0. No se borra nada. |
| `VDC-L3-07` | P0 | `POR_TOMAR` | Antigravity (lógica) + Codex (iconos y aura) | L1-04 | **Milagros configurados y jugables** (GDD §17, UAT-052; el propietario confirmó el 2026-12-15 que aún no están configurados). `MiracleManager` existe; falta: los 4 `MiracleSO` del GDD §17.2 (Enfoque total, Manos rápidas, Tiempo lento, Servicio impecable) con duración, recarga y fatiga, botón de activación en el HUD sin tapar la cocina (R10, R14), estado de fatiga visible y desbloqueo por hazaña (decisión por defecto §9.7). Tests del ciclo disponible → activo → fatiga → recarga → disponible, y de que no se puede activar otro durante la fatiga. |
| `VDC-L3-08` | P2 | `POR_TOMAR` | Antigravity | L1-04 | Menú por franja (GDD §45.2, §49.2): el panel de recetas reordena al cambiar de franja y admite **Favoritos** fijados arriba sin alterar la demanda real. La demanda por franja ya existe (`RecipeManager.cs:351`); falta UI y favoritos. |
| `VDC-L3-09` | P1 | `POR_TOMAR` | Antigravity (auditoría y datos) | L1-04 | **Recetario coherente con GDD §35 y la investigación de Vicuña §6.** Hay 82 recetas `rec_*` y 37 `prep_*`. Se auditan los duplicados (`rec_mote_con_huesillos`/`rec_mote_huesillos`, `rec_pastel_choclo`/`rec_pastel_de_choclo`/`rec_pastel_choclo_abuela`, `rec_cazuela`/`_pollo`/`_vacuno`) y las recetas extranjeras (ramen, sushi, tacos, pizza, waffle): cada una se mantiene con un rol claro o se oculta para 1.0, sin borrar assets. Se revisan la curva de `unlockLevel`, que cada receta tenga estación existente, ingredientes obtenibles y sprite canónico, y su franja horaria (§45–48). Primero se entrega la propuesta en `PlanLanzamiento/RECETARIO_V1.md`; Claude la aprueba y después se aplica. |

### Fase L4 — Pulido y bugs en paralelo (S2–S5)

| ID | P | Estado | Rol | Depende | Entregable y aceptación |
|---|---|---|---|---|---|
| `VDC-L4-01` | P0 | `POR_TOMAR` | Antigravity | L1-01 | Corregir los bloqueos P0 que salgan de la prueba humana y no estén en archivos reservados por la dirección. Una tarjeta `VDC-L1-xx` por bloqueo. |
| `VDC-L4-02` | P1 | `POR_TOMAR` | Codex (arte) + Antigravity (integración) | L2-07 | Arte del tracker, la celebración y el resumen del día con el estándar premium (reglas 6 y 21, R27): sin placeholders blancos, `raycastTarget=false` en fondos y botón ✕ al frente. |
| `VDC-L4-03` | P1 | `POR_TOMAR` | Antigravity | L2-07 | Pasada móvil 20:9: joystick y botón de acción (R28), toque sobre UI que no mueve la cámara (R32), legibilidad mínima de 14–16 pt. |
| `VDC-L4-04` | P2 | `POR_TOMAR` | Codex | — | Solo assets que el propietario pida expresamente (regla 5). Ningún reemplazo masivo. |
| `VDC-L4-08` | P0 | `POR_TOMAR` | Antigravity | L1-04 | **Lote A de la Auditoría v2** (pérdida de dinero, bloqueos y controles): UAT-003, 007, 016, 017, 018, 021, 030, 032, 037, 043, 049. Solo los que L1-04 marque abiertos; una entrega por ítem con prueba. |
| `VDC-L4-09` | P2 | `POR_TOMAR` | Antigravity | L1-04 | Grupos de 5 o más clientes en mesas largas y elección de la mesa compatible más pequeña (GDD §9, TRAZABILIDAD: `CustomerManager.cs:373`). |
| `VDC-L4-10` | P1 | `POR_TOMAR` | Antigravity | L1-04 | Construcción: grilla visible al construir y validación de que el objeto fantasma no bloquee el paso (GDD §14.1). |
| `VDC-L4-11` | P1 | `POR_TOMAR` | Antigravity + Codex (silueta) | L2-06 | Primer ayudante según GDD §11: silueta negra, diálogo con el desconocido, aceptar o rechazar, y reparación del bug del prefab de tarjetas (`HelperIntroDialogUI.cs:169-174`). |
| `VDC-L4-12` | P0 | `POR_TOMAR` | Antigravity | L0-02 | Dejar verde la suite: los 7 tests que fallan desde el commit `cc02e72a` (`PolishedWorldMultiplayerMapTests` ×5, `Kitchen_All14CoreStations`, `SeasonsAndEvents.T04`). Se corrige la causa, no el test, salvo que el test contradiga una regla de AGENTS.md. |

### Fase L6 — Vicuña viva: plaza, movilidad y ciclo día/tarde/noche (S2–S5)

Pedido del propietario (2026-12-15): "mi idea es hacer un restaurante como en Vicuña; la plaza está estéticamente al 7 %, muy simple, no agarra visualmente, y falta diseño y movilidad". También: "configurar el día, tarde y noche lo logré a medias; quiero simularlo perfecto". Las capturas de octubre y noviembre (`QA/UAT/20261021/.../caso_13_peatones_plaza.png`, `QA/GameplayIntegration/Screenshots/evidence_02_vicuna_plaza_matias_caches.png`) muestran pisos planos repetidos, montones de piedra como única decoración y fachadas flotando. Todo se rige por R16–R25, la regla 8 (vegetación) y el patrimonio protegido de Gabriela Mistral v5 y la Torre Bauer v4.

| ID | P | Estado | Rol | Depende | Entregable y aceptación |
|---|---|---|---|---|---|
| `VDC-L6-01` | P0 | `ACEPTADA` | Codex | — | **Dirección de arte de la plaza.** Inventario de lo que hoy se pinta en la plaza y su entorno (`VicunaCityWorldManager`, `PlazaGabrielaMistralManager`, `Street*Manager`, los 50 decorados de `Art/Environment/Decorations`), diagnóstico de por qué se ve plana y una composición objetivo a escala de grilla: jardines de césped con bordes, senderos peatonales, pileta, árboles (pimiento, palmera), bancas, faroles, escenario, memorial, feria artesanal y zonas de sombra. Debe basarse en `Investigacion_Vicuna_Unificada_2026.docx`. Entregables: `PlanLanzamiento/Plaza/DIRECCION_ARTE_PLAZA_V1.md` y una maqueta PNG de la plaza completa, más la lista de assets nuevos que se necesitan. Sin tocar escenas ni assets existentes. |
| `VDC-L6-02` | P0 | `POR_TOMAR` | Codex | L6-01 aprobada | Lote de assets nuevos de la plaza en `PlanLanzamiento/Arte/Candidatos/Plaza/`, al estándar premium (reglas 6–8, mínimo 4× supersampling), con su variante de amanecer, atardecer y noche por R33. El propietario los aprueba antes de integrarlos. |
| `VDC-L6-03` | P0 | `POR_TOMAR` | Antigravity | L6-02 aprobada | Componer la plaza en la escena según la maqueta: suelo en capas (césped, senderos y bordes), decoración con sombra de contacto, colisionadores y `sortingOrder` correctos (R16, R18, R23, R24). Prueba de regresión que fija posiciones clave y verifica que no queden zonas negras. |
| `VDC-L6-04` | P0 | `POR_TOMAR` | Antigravity | L6-03 | **Movilidad.** Que recorrer la Villa sea cómodo: velocidad y aceleración del jugador en exterior, encuadre y zoom de cámara en exterior, rutas peatonales curadas sin atascos, ningún colisionador que deje al jugador atrapado y un atajo "volver al restaurante". Puntos de interacción en la plaza: sentarse en una banca, comprar en el carrito de mote con huesillo. Tests de navegación (jugador de restaurante a cada tienda y a la plaza en un tiempo máximo, cero atascos). |
| `VDC-L6-05` | P1 | `POR_TOMAR` | Antigravity | L6-03, L2-05 | **Misiones que llevan a la plaza.** Misiones de historia y encargos diarios que obligan a ir a la plaza o a las tiendas (feria, comerciantes, eventos del escenario), coherentes con `MISIONES_COLUMNA_V1.md`. El tracker apunta al lugar. |
| `VDC-L6-06` | P0 | `POR_TOMAR` | Antigravity (lógica) + Codex (variantes faltantes) | L1-04 | **Ciclo día/tarde/noche unificado.** Hoy está repartido en 5 controladores y en `Light2D` dentro de 4 managers de calles, y R21 y R33 no coinciden en la hora de la tarde. Se crea una sola tabla canónica de fases (§9.6) que leen todos. La luz global y el tinte interpolan sin saltos. Faroles, ventanas y puestos cambian a la hora correcta. Codex lista los sprites a los que les falta variante y las genera con gradación cromática pura (R33). Tests: a las 07:00, 13:00, 19:00, 22:00 y 02:00 cada sistema queda en la fase esperada; no hay saltos al pasar la medianoche ni al cargar una partida. Cubre UAT-038 y UAT-039. |
| `VDC-L6-07` | P0 | `POR_TOMAR` | Claude | L6-03, L6-06 | QA visual: capturas de la plaza y el restaurante antes y después, a las 07:00, 13:00, 19:00 y 22:00, en 1920×1080 y 2400×1080, comparadas lado a lado y presentadas al propietario para su aprobación. |

### Fase L5 — Lanzamiento (S5–S6)

| ID | P | Estado | Rol | Depende | Entregable y aceptación |
|---|---|---|---|---|---|
| `VDC-L5-01` | P0 | `POR_TOMAR` | Claude (builds) + propietario (dispositivo) | L2, L3-01, L4-01 | Build Windows y APK Android: hash, instalación en dispositivo real, 60 FPS en cocina llena, pausa/reanudar y save tras matar la app. |
| `VDC-L5-02` | P1 | `POR_TOMAR` | Codex | — | Higiene: logs y documentos de raíz a `Reports/` o `_Archived/`, `.bak` fuera de `Assets`, escenas de prueba fuera de Build Settings y decisión sobre `02_Restaurant_Plaza`. Lotes reversibles y con autorización (continúa `VDC-CLEAN-002`). |
| `VDC-L5-03` | P1 | `POR_TOMAR` | Codex | — | Revisión legal y de tienda: `LEGAL_MANIFEST_AND_ATTRIBUTIONS.md` al día, licencias de audio, política de privacidad (Radio Elqui usa APIs públicas, R29), ficha de tienda y capturas. |
| `VDC-L5-04` | P0 | `POR_TOMAR` | Propietario + Claude | L5-01 | Beta cerrada con 5–10 personas: % que llega a nivel 3, % que cobra 3 misiones, % que vuelve al día siguiente y lista de bugs. Criterio de salida: cumplir §2 en al menos 4 de 5 testers. |

---

## 5. Orden de ejecución (camino crítico)

```
L0-01 → L0-02 → L1-01 ─┬→ L2-01 → L2-02 → L2-03/L2-04 → L2-05 → L2-06/L2-07/L2-08
                       │                                   └→ L3-01 → L3-03/L3-04
                       ├→ L1-02 (se pone en verde cuando termina L2)
                       └→ L4-01 (bugs P0, en paralelo)
L3-02 (simulador) corre en paralelo desde L0-02 y alimenta L2-05 y L3-05.
L5 empieza cuando L2 completa, L3-01 y L4-01 estén ACEPTADA.
```

---

## 6. Roles

> **Reasignación del 2026-12-15 (propietario):** Antigravity desarrolla, Codex hace arte y frames y Claude supervisa. Esta tabla reemplaza el reparto original y manda sobre cualquier mención de rol en §4.

| Agente | Rol en este plan | Tarjetas |
|---|---|---|
| **Claude Code** | Dirección y supervisión: reserva y despacha tarjetas, diseña las especificaciones (por ejemplo, la tabla de misiones de L2-05 se diseña con el propietario), repite compilación y tests de cada entrega, revisa el arte contra AGENTS y decide `ACEPTADA` / `DEVUELTA`. No implementa producto. | L0-03, L1-01 (observador), L3-06 (auditoría y decisión), L5-03, L5-04 (coordinación), revisión de todas |
| **Antigravity** | Desarrollo: C#, datos (ScriptableObjects), escenas, tests EditMode/PlayMode, turno de Unity, builds. | L0-01, L0-02, L1-02, L1-03, L2-01…L2-06, L2-07 y L2-08 (lógica), L3-01…L3-05, L4-01, L4-03, L5-01, L5-02 |
| **Codex** | Arte: diseño de assets de UI, sprites y frames de personajes con el estándar premium de AGENTS (reglas 4 a 9 y 27). Entrega propuestas en carpetas de candidatos; no reemplaza originales ni integra en escena sin aprobación del propietario. | L2-07 y L2-08 (visual), L4-02, L4-04, L4-05 (frames) |
| **Propietario** | Juega, aprueba textos y arte y autoriza commits. | L1-01, aprobación de L2-05, decisión de L3-06, L5-04 |

Tarjeta nueva por la reasignación:

| ID | P | Estado | Rol | Depende | Entregable y aceptación |
|---|---|---|---|---|---|
| `VDC-L4-05` | P1 | `POR_TOMAR` | Codex | — | Auditoría de frames de personajes de las observaciones UAT-019/024/025/027 (recortes, transparencia, halos blancos, anclaje). Usa `SPRITESHEET_INGESTION_GUIDE.md` y tiras QA con línea roja de piso. Informe por personaje en `Documentation/PlanLanzamiento/Arte/FRAMES_AUDIT_L4_05.md` y correcciones **solo como candidatos nuevos** en `Documentation/PlanLanzamiento/Arte/Candidatos/`; ningún PNG ni `.meta` original se toca. |

---

## 7. Archivos reservados para la Fase L2 (solo Antigravity, con tarjeta asignada)

Mientras la Fase L2 esté abierta, solo Antigravity edita estos archivos, y solo con una tarjeta L2 asignada por la dirección. Codex no los toca:

- `Assets/_Projet/Scripts/ScriptableObjects/QuestSO.cs`
- `Assets/_Projet/Scripts/Managers/QuestManager.cs`
- `Assets/_Projet/Scripts/Managers/TutorialManager.cs`
- `Assets/_Projet/Scripts/UI/QuestHUDTrackerUI.cs`, `QuestUI.cs`, `LevelUpModalUI.cs`
- `Assets/_Projet/Scripts/Phone/PhoneShopService.cs`
- `Assets/_Projet/Scripts/Economy/EconomyManager.cs` (solo la firma de `AddCoins`)
- `Assets/_Projet/Resources/Quests/*.asset`
- `Assets/_Projet/Scripts/Save/SaveData.cs` (cuando empiece L3-01)

---

## 8. Instrucciones copiables por agente

> **Vigentes desde el 2026-12-15 (reasignación):** la dirección despacha cada tarjeta con un brief propio que se registra en `AI_SESSION_LOG.md`. Bases para cada agente:
>
> **Antigravity (desarrollo):** Lee `AGENTS.md`, este plan y el brief de tu tarjeta en la bitácora. Edita solo las rutas del brief. Sin commit ni push. Al terminar, escribe tu `ENTREGA_PARA_REVISION` (plantilla del protocolo §5) con archivos, qué probaste y qué no. Claude repite la compilación y los tests antes de aceptar.
>
> **Codex (arte y frames):** Lee `AGENTS.md` (reglas 2.3, 2.4 y 5 a 9, 27) y el brief de tu tarjeta. Todo asset nuevo va a una carpeta de candidatos con PPU 16, Point y sin compresión. Ningún original, `.meta` ni GUID se modifica. Entrega con QA visual (antes/después y conteo de colores) y espera la aprobación del propietario.

Las instrucciones siguientes son la versión original del 2026-12-15 y quedan como referencia histórica:

**NVIDIA**
> Lee `AGENTS.md` y `Documentation/PLAN_LANZAMIENTO_JUGABILIDAD_2026_12.md`. Espera a que `VDC-L0-01` esté `ENTREGADA_PARA_REVISION` en `AI_SESSION_LOG.md`. Luego reserva `COMPILACION_UNITY` y ejecuta `VDC-L0-02`: abre el proyecto en Unity 6000.6.2f1 desde `D:\escritorio\juego creado\My project`, deja que regenere los `.csproj`, corre la suite EditMode completa sin `-quit` y publica total/pass/fail/skip, exit code y las rutas del XML y el log. Después toma `VDC-L1-03`. No edites los archivos de §7.

**OpenCode**
> Lee `AGENTS.md` y el plan. Cuando `VDC-L0-02` publique el baseline, reserva `VDC-L1-02` (prueba PlayMode de primera sesión con save aislado; debe fallar hoy por D3.1/D3.4 y documentar el porqué). En paralelo, `VDC-L3-02`: simulador económico de Editor solo de lectura que produce `Documentation/PlanLanzamiento/SIM_ECONOMIA_V1.md` con tablas por nivel. No cambies datos de juego.

**Codex**
> Lee `AGENTS.md` y el plan. Prepara la planilla de observación de `VDC-L1-01` (tabla §2, columnas: minuto, qué intentaba el jugador, qué pasó, captura, severidad) en `Documentation/PlanLanzamiento/PRUEBA_HUMANA_L1_01.md`. Después toma `VDC-L3-06` (auditoría de los 6 sistemas de progresión, solo lectura). Revisa como QA independiente cada entrega de Claude repitiendo sus tests.

**Antigravity**
> Lee `AGENTS.md` (reglas 5, 6, 10, 12, 21 y 22) y el plan. No hay trabajo de arte hasta que `VDC-L2-07` publique el layout del tracker. Entonces propone en `Documentation/PlanLanzamiento/Visual/` 2 variantes del tracker y de la celebración de cobro con el estándar premium, sin integrar en escena hasta que el propietario apruebe. No reemplaces ningún asset existente.

---

## 9. Decisiones que necesita el propietario

1. **Mentor:** ¿"Chef Matías" y "Don Mateo" son el mismo personaje? ¿Qué nombre queda?
2. **Alcance 1.0 de la historia:** ¿Capítulos 1–5 con los 7 comerciantes alcanzan para 1.0, y los 40 episodios y el milagro de Nico quedan para una actualización?
3. **Plataforma de lanzamiento:** ¿PC primero (itch.io/Steam) y Android después, o Android directo?
4. **Escena `02_Restaurant_Plaza`:** ¿forma parte de 1.0?
5. **Modo Chef VS Chef:** sigue bloqueado (R35); se confirma fuera de 1.0.
6. **Tabla única del ciclo diario:** R21 empieza la tarde a las 17:00 y R33 a las 18:00. Por defecto se usa R33 (mañana 05:00–08:30, día 08:30–18:00, tarde 18:00–20:30, noche 20:30–05:00). Para los puestos se mantienen los estados de R21: 20:30–23:30 cerrado con luz y 23:30–05:00 cerrado a oscuras.
7. **Milagros:** por defecto se desbloquean por hazaña (GDD §17.3): el primero al dominar 3 recetas y los demás con hitos de servicio. El set inicial son los 4 del GDD §17.2.
8. **Calendario y feriados (GDD §37):** por defecto quedan fuera de 1.0, salvo Fiestas Patrias si sobra tiempo.

---

## 10. Registro de cambios de este plan

| Fecha | Autor | Cambio |
|---|---|---|
| 2026-12-15 | Claude Code | Versión inicial: diagnóstico D1–D6, criterios §2, arquitectura §3 y 28 tarjetas VDC-L. |
| 2026-12-15 | Claude Code | Roles actualizados (Antigravity desarrolla, Codex hace arte y auditorías, Claude supervisa y aprueba). Nuevas tarjetas tomadas de los 3 documentos Word: L1-04 (trazabilidad), L3-07 (Milagros, P0), L3-08 (menú por franja), L4-08 (Lote A UAT). Nueva Fase L6 por pedido del propietario: plaza, movilidad, misiones en la plaza y ciclo día/tarde/noche. Decisiones §9.6–9.8. |

## 10. Reparto de agentes (dirección, 2026-12-15 12:20)

**Principio:** cada encargo es **cerrado y autocontenido**. Trae archivos exactos, pasos numerados, nombres de campos y tests esperados, para que el agente ejecute sin tener que reconstruir el contexto. Así se corrige lo que falló con Nemotron. Todos cumplen la regla de bitácora (protocolo §13).

| Agente | Modelo (gratis/medio) | Fortaleza | Tarjetas asignadas, en orden |
|---|---|---|---|
| **Antigravity** | `gemini-4-neon-medium` (datos/generadores), `claude-sonnet-5-5-medium` (lógica UI); nunca high | Código C# grande con lectura de varios archivos | L2-05 generador de las 15 misiones de Historia → L4-07 mensajes del ayudante al jugador → L2-06 tutorial cap. 1 con Don Mateo → L2-07 tracker → L2-08 celebración → L3-07d/e enseñanza y teléfono de Milagros |
| **DeepSeek** (opencode) | `opencode/deepseek-v4.1-flash-free` | Tareas C# acotadas con especificación exacta | L6-06-DEV-A horario unificado `DayPhaseSchedule` en 5 controladores → L3-07b tope de multiplicadores → L3-11 paciencia por franja horaria → L3-03 resumen del día |
| **Codex** | Codex | Arte pixel y auditorías | L6-03-ART plano de composición de la plaza (posiciones exactas de los 104 assets aprobados; escenario en (42,6)) → integración de los íconos de Milagros en `Art/UI/Miracles` → L4-06-ART estanterías finales de las tiendas |
| **Claude** (dirección) | — | Revisión, pruebas Unity e integración binaria | Revisar cada entrega; copiar y meter en `Art/`/`Resources/` las variantes horarias aprobadas (L6-06-DEV-B, binarios que opencode no puede copiar); pasadas Unity; QA final L4-08 |

**Ruta crítica a "jugable y coherente" (versión 1.0 jugable):**
1. Misiones: columna de Historia + tutorial + tracker.
2. Ciclo de día unificado con arte integrado.
3. Ayudante sin popups.
4. Plaza compuesta y transitable.
5. Milagros con enseñanza.
6. Suite en verde + QA Play Mode de una jornada completa.
