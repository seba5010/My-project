# Auditoría pre Android 2026 10 22

## Propósito y alcance

Este documento fija la línea base verificable para completar Villa del Chef antes de iniciar cualquier trabajo Android. La certificación cubre Unity Editor y Windows PC. Android, monetización, publicación móvil, casas interiores y expansión completa de la ciudad quedan fuera de alcance.

Una clase existente o una prueba aislada no convierten un sistema en terminado. Para pasar a estado A, el sistema debe compilar, superar sus pruebas automatizadas y demostrar su flujo de aceptación en una escena jugable después del último cambio relevante.

## Contrato de ejecución

- **Modo:** implementación y depuración por fases.
- **Planificación:** profunda.
- **Contexto:** grafo de dependencias.
- **Verificación:** impacto y suite completa; PlayMode y recorrido jugable para cerrar sistemas visibles.
- **Delegación:** ninguna durante esta línea base; existe trabajo concurrente de Antigravity y se preserva mediante revisión de diffs y exclusión de archivos activos.
- **No objetivos:** Android, publicación, monetización, gemas, tickets, energía obligatoria, casas interiores, multiplayer y regeneración masiva de arte.
- **Protecciones:** no commit ni push sin autorización expresa; no sobreescribir arte aprobado; no modificar los Lotes de alimentos 01 a 08 ni el patrimonio visual inmutable.

## Línea base observada

| Dato | Resultado | Evidencia |
|---|---:|---|
| Rama | `main` | `git branch --show-current` |
| HEAD local y remoto | `c2780c4c580b2fe8a889920c12dc0510ba4faa4a` | `git fetch origin main`; divergencia `0 0` |
| Unity | `6000.6.2f1` | `ProjectSettings/ProjectVersion.txt` |
| Árbol de trabajo | 22 modificados y 4 sin seguimiento al corte | `git status --porcelain` |
| Scripts C# | 391 | inventario `rg --files` |
| Escenas Unity | 11 | inventario `Assets/_Projet/Scenes` |
| ScriptableObjects `.asset` | 597 | inventario `rg --files` |
| Archivos de pruebas Editor | 47 | inventario `*Tests.cs` |
| Suite EditMode oficial | 381 de 381 PASS; 0 fallos; 0 omitidos; 8.74 s | `Logs/editmode_results.xml` (2026-10-23 00:05) |
| Suite EditMode concurrente | 381 de 381 PASS; 0 fallos; 0 omitidos | `Logs/editmode_results.xml` |
| Suite R01 a R13 | 63 PASS; 0 FAIL después de corregir el fixture R04 | `Logs/qa_r01_r13_results.log` |
| Build runtime | 0 errores; 1 warning CS0618 | `dotnet build Assembly-CSharp.csproj --no-restore` |
| Build Editor | 0 errores; 0 warnings | `dotnet build Assembly-CSharp-Editor.csproj --no-restore` |

La suite EditMode demuestra integridad unitaria y estructural, pero no reemplaza PlayMode, recorrido E2E, revisión visual ni cierre y reapertura real de la aplicación.

## Escala de estados

- **A Completo:** integrado y probado en su contexto jugable actual.
- **B Parcial:** existe y posee evidencia parcial, pero falta integración o aceptación dinámica.
- **C Defectuoso:** existe y tiene un fallo reproducido o evidencia contradictoria.
- **D Pendiente:** requerido para esta fase y no implementado.
- **E Descartado justificadamente:** fuera del alcance pre Android.

## Matriz inicial de trazabilidad

| ID | Requisito | Archivos o sistema | Estado inicial | Dependencias | Riesgo | Corrección necesaria | Prueba de aceptación | Estado final | Evidencia actual |
|---|---|---|---|---|---|---|---|---|---|
| PA-BASE-01 | Baseline reproducible y sin mezcla de ramas | Git, Unity, documentación | B | Todo el proyecto | Alto | Preservar cambios locales y separar evidencia por ejecución | HEAD identificado, suite fresca y diff inventariado | A | HEAD c2780c4c; suite EditMode 381/381 el 2026-10-23 00:05; árbol concurrente preservado sin revert |
| PA-P0-QUEST-01 | Teléfono usa el modelo real de `QuestSO` | `PhoneUIController.Missions`, `QuestSO`, `QuestManager` | B | Economía, Save, HUD | Crítico | Confirmar cobro único y restauración sin recompensa duplicada | Progreso, reclamo una vez, recarga, segundo reclamo sin pago | A | P0 PlayMode 9/9 PASS: botón Reclamar real, oro 200→277, segundo cobro 277, recarga 277; 0 errores |
| PA-P0-SAVE-01 | Roundtrip integral sin pérdida ni duplicación | `SaveManager`, parciales de `SaveData` | B | Todos los managers | Crítico | Ejecutar fixture compuesto y cierre/reapertura de aplicación | Estado completo idéntico después de guardar, cerrar y continuar | A | Roundtrip compuesto + 17/17 migración/backup; P0 PlayMode `SaveGame`→`LoadOrCreateData` conserva quest/oro; reapertura lógica sobre el mismo binario |
| PA-P0-SAVE-02 | Migración y recuperación atómica | `SaveManager` | B | Esquema v15, filesystem | Crítico | Probar save antiguo, truncado, interrupción y `.bak` | Recuperación sin sobrescribir el último backup válido | A | T4–T7 y T12–T16 PASS: truncados, backup válido, rotación, fallos de listeners; 17/17 en suite 381/381 |
| PA-P0-CLOCK-01 | 00:00 válida y reloj canónico persistente | `WorldClockManager`, `SaveData` | B | DayNight, comercios, menú | Alto | Verificar cambio de día, límites y ciclo completo | 00:00 se conserva; 1439→0 incrementa día una sola vez | A | P0 PlayMode: 1439→00:00, día 7→8; save `minutos=0`, `día=8`, `worldClockInitialized=true`; reload conserva 00:00 |
| PA-P1-TIME-01 | Ciclo visual completo y legible | controladores DayNight y luces | B | Reloj, escena, sorting | Alto | Recorrer nueve horarios sin overlay opaco | Capturas 08:00–06:00; cocina y HUD legibles | Pendiente visual | Evidencia histórica existe, no recertificada tras últimos cambios |
| PA-P1-NPC-01 | Comerciantes cumplen horario sin bloquear historias | NPC, vendors, stalls | B | Reloj, misiones, diálogo | Alto | Validar apertura, cierre, interacción y misión activa | Comerciante cierra sin perder conversación ni misión | Pendiente PlayMode | Implementación y tests parciales presentes |
| PA-P1-MENU-01 | Franja horaria filtra pedidos preparables | recetas, clientes, inventario | B | Clock, RecipeManager | Alto | Auditar adquiribilidad y estación requerida antes de pedir | Cero pedidos sin ruta válida de obtención y preparación | Pendiente | 119 assets de receta; grafo dinámico no recertificado |
| PA-P2-SERVICE-01 | Ciclo completo del cliente | Customer, Table, Worker, Kitchen | B | Navegación, economía, Save | Crítico | Ejecutar servicio observable y recuperable | Llegada→mesa→pedido→plato→pago→salida→mesa libre | Pendiente E2E | EditMode PASS; PlayMode actual no ejecutado |
| PA-P2-SEATING-01 | Sillas únicas y grupos correctos | Table, Chair, Party | B | Grid, pathfinding | Alto | Stress de ocupación y liberación | Ninguna silla duplicada en 100 ciclos | Pendiente | Cobertura unitaria existente |
| PA-P2-ORDERS-01 | Comandas muestran estado real | `TableOrderNotesUI` y servicios | B | Eventos de pedidos | Alto | Comparar pizarra con estados reales | Mesa, plato, cantidad, paciencia y entrega sincronizados | Pendiente visual | Layout probado estructuralmente; estado runtime pendiente |
| PA-P2-KITCHEN-01 | Todas las estaciones operan sin bloquear pasillo | estaciones y layout 16×6 | B | Build, Inventory, Recipes | Crítico | Probar receta, capacidad, timer y salida por estación | Flujo válido por cada estación; pasillo y=2..4 libre | Pendiente E2E | Canon estructural y EditMode PASS |
| PA-P2-BUILD-01 | Muebles se guardan una vez y no se duplican | `BuildManager`, escena restaurante | B | Grid, Save | Crítico | Repetir colocar, guardar, restaurar y segundo guardado | Conteo e IDs estables; cero mesa duplicada | A | R04 `furnitureLayoutInitialized=true`; R01–R13 63/63; suite 381/381 |
| PA-P2-MOVE-01 | Rutas y colisiones sin atravesar muros | Pathfinding, colliders, actors | B | Grid, muebles | Alto | Recorrer rutas con escena densa | Cero softlocks, solapes o teletransportes | Pendiente PlayMode | Pruebas unitarias de perímetro PASS |
| PA-P3-STORY-01 | CH01 a CH24 con continuidad persistente | campaña y recursos narrativos | B | Quest, Save, Dialogue | Alto | Trazar prerrequisitos, fallbacks y reanudación por capítulo | Ningún avance arbitrario ni bloqueo permanente | Pendiente | Contenido existe; no se acepta su certificación histórica sin rerun |
| PA-P3-DIALOGUE-01 | Voces chilenas naturales y no repetitivas | diálogos y NPC | B | Relación, hora, capítulo | Medio | Auditoría editorial y prueba en contexto | Voz distinguible, duración útil, variante contextual | Pendiente | Biblia narrativa revisada; integración completa no recertificada |
| PA-P4-PHONE-01 | Smartphone coherente y funcional | módulos `PhoneUIController` | B | Shop, Quest, Recipe, Save | Alto | Recorrer todas las aplicaciones y navegación inversa | Sin pantalla vacía, botón bloqueado ni dato simulado | A | P0 PlayMode: 8 vistas abiertas/cerradas sin excepciones; app Misiones cobra con botón real y `IsReadyToClaim`; 0 errores |
| PA-P5-ART-01 | Arte aprobado permanece intacto | alimentos y patrimonio | A estático | Importadores, Git | Crítico | Mantener guardas y comparar hashes | Hashes/GUID protegidos; cero sobrescritura | A estático | Lotes blindados; Gabriela v5 y Torre Bauer v4 recuperadas |
| PA-P5-ANIM-01 | Personajes conservan identidad y animación anatómica | Friends y AnimatorControllers | B | Importación, Animator | Alto | QA strips y PlayMode por actor modificado | Sin torso cortado, arrastre, cambio de identidad ni escala | Pendiente visual | Amaro fue reserializado concurrentemente; requiere revisión visual |
| PA-AUDIO-01 | Música y SFX no se duplican | AudioManager y recursos | B | Pausa, escenas | Medio | Probar cambio de escena, pausa y reanudación | Una instancia por loop y volumen persistente | Pendiente PlayMode | Sistema existe; no probado en este corte |
| PA-REL-01 | Windows pre Android certificable | Build Settings, escenas | B | Todos los anteriores | Crítico | Build limpia y Golden Path completo | 0 C0/C1; build Windows arranca y guarda | Pendiente | Solo compilación y EditMode disponibles |
| PA-ANDROID-01 | Publicación y preparación Android | PlayerSettings y build móvil | E | Fase posterior | Fuera de alcance | No intervenir en esta operación | Sin cambios Android | E | Exclusión expresa del Prompt Maestro |

## Corte de cierre P0 y UAT visual (2026-10-23)

| Evidencia | Resultado | Ruta |
|---|---|---|
| Suite EditMode completa | 381/381 PASS; 0 fallos; 0 omitidos; 8.74 s | `Logs/editmode_results.xml` |
| Migración, backup y roundtrip | 17/17 PASS (T1-T16, incluidos T15 y T16) | `Logs/editmode_results.xml` |
| R01-R13 | 63/63 PASS; R04 corregido | `Logs/qa_r01_r13_results.log` |
| P0 PlayMode runtime | 9/9 PASS; 0 errores de consola | `Library/P0PlayModeUat/latest/p0_runtime_results.json` |
| Codex PlayMode UAT | 8/8 PASS; 0 errores; 1920x1080 | `Library/CodexUat/20261021/Codex_PlayMode_1920x1080/runtime_results.json` |
| Capturas visuales | Menú principal y HUD revisados; pausa y reloj sin solape | `Library/CodexUat/20261021/Codex_PlayMode_1920x1080/caso_01_main_menu.png`, `caso_02_hud_pausa.png` |

Cierre P0:

- La app Misiones usa `QuestManager.IsReadyToClaim`; el cobro es explícito y único (oro 200 -> 277; segundo intento permanece en 277).
- `WorldClockManager` distingue una medianoche válida; 1439 -> 00:00 incrementa el día y persiste `worldClockInitialized=true`.
- `SaveManager` conserva la misión y el oro tras guardar y recargar; los 17 fixtures cubren migración, backup, truncados y fallos de listeners.
- `BuildManager` no duplica el layout restaurado (R04).
- El teléfono recorrió ocho vistas sin excepciones.
- El UAT visual corrigió la expectativa obsoleta 2x2 a 2x1 (canon R15), reveló el panel antes de buscar el pergamino y separó el botón PAUSA del reloj.

Límites de este corte:

- La recarga P0 se ejecutó con `LoadOrCreateData` sobre el mismo binario; no se mató y relanzó el proceso. La cobertura de inicio se apoya en los 17 fixtures de migración y backup.
- El UAT de batch se ejecutó a 640x480; la evaluación de layout HUD se marca no evaluable por debajo de 1280x720. La corrida GUI representativa fue a 1920x1080.
- No se ejecutó build Windows ni Golden Path completo.
- P1-P5 (ciclo visual de nueve horas, comerciantes, servicio E2E, comandas, estaciones, narrativa CH01-CH24, audio y animación de Amaro) siguen en certificación.
- No hay commit ni push; falta autorización humana expresa y revisión visual final del usuario.


## Hallazgos del corte inicial

1. La evidencia histórica de “100%” no certifica el árbol actual. El corte fresco solo permite afirmar compilación y EditMode.
2. La incompatibilidad de nombres de misión ya no aparece en el código actual: el teléfono usa `title`, `requiredAmount`, `rewardCoins` y `rewardXP`; `QuestManager` expone cobro por `QuestSO` y por `ActiveQuest`.
3. El flujo de misiones actual es de reclamo explícito. La recompensa se protege mediante `isCompleted`, pero falta demostrar el caso completo después de cerrar y reabrir la aplicación.
4. El reloj distingue una medianoche inicializada de un save antiguo sin marcador. La prueba dinámica de 24 horas sigue pendiente.
5. `SaveData` ya implementa `ISerializationCallbackReceiver`; no debe crearse una segunda implementación.
6. El build runtime conserva una advertencia obsoleta en `RestaurantBootstrap`; no es bloqueante de compilación, pero debe eliminarse antes de la puerta final de cero warnings.
7. Antigravity trabaja concurrentemente sobre muebles, reloj y animación de Amaro. Sus archivos no deben editarse en paralelo; primero se revisa el diff y la evidencia que produzca.

## Próxima puerta

La siguiente puerta es certificar P1-P5 con recorrido jugable, ejecutar una build Windows limpia y completar el Golden Path. Solo entonces se podrá declarar el cierre pre Android al 100%.

VERDICT: P0 CERRADO CON EVIDENCIA DINÁMICA Y VISUAL; P1-P5 Y BUILD WINDOWS PENDIENTES. La versión pre Android aún no se declara 100% certificada hasta completar esos flujos y obtener la revisión humana.
