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
| Suite EditMode oficial | 379 de 379 PASS; 0 fallos; 0 omitidos | `Temp/codex_preandroid_baseline_editmode.xml` |
| Suite EditMode concurrente | 379 de 379 PASS; 0 fallos; 0 omitidos | `Logs/editmode_results.xml` |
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
| PA-BASE-01 | Baseline reproducible y sin mezcla de ramas | Git, Unity, documentación | B | Todo el proyecto | Alto | Preservar cambios locales y separar evidencia por ejecución | HEAD identificado, suite fresca y diff inventariado | Pendiente | Local y `origin/main` coinciden; árbol deliberadamente sucio |
| PA-P0-QUEST-01 | Teléfono usa el modelo real de `QuestSO` | `PhoneUIController.Missions`, `QuestSO`, `QuestManager` | B | Economía, Save, HUD | Crítico | Confirmar cobro único y restauración sin recompensa duplicada | Progreso, reclamo una vez, recarga, segundo reclamo sin pago | Pendiente PlayMode | Campos coherentes; overload público; EditMode PASS |
| PA-P0-SAVE-01 | Roundtrip integral sin pérdida ni duplicación | `SaveManager`, parciales de `SaveData` | B | Todos los managers | Crítico | Ejecutar fixture compuesto y cierre/reapertura de aplicación | Estado completo idéntico después de guardar, cerrar y continuar | Pendiente | Callbacks de diccionarios existen; suite EditMode PASS |
| PA-P0-SAVE-02 | Migración y recuperación atómica | `SaveManager` | B | Esquema v15, filesystem | Crítico | Probar save antiguo, truncado, interrupción y `.bak` | Recuperación sin sobrescribir el último backup válido | Pendiente | Pruebas unitarias existentes; E2E de proceso no ejecutado en este corte |
| PA-P0-CLOCK-01 | 00:00 válida y reloj canónico persistente | `WorldClockManager`, `SaveData` | B | DayNight, comercios, menú | Alto | Verificar cambio de día, límites y ciclo completo | 00:00 se conserva; 1439→0 incrementa día una sola vez | Pendiente PlayMode | Tests focales y 379 EditMode PASS |
| PA-P1-TIME-01 | Ciclo visual completo y legible | controladores DayNight y luces | B | Reloj, escena, sorting | Alto | Recorrer nueve horarios sin overlay opaco | Capturas 08:00–06:00; cocina y HUD legibles | Pendiente visual | Evidencia histórica existe, no recertificada tras últimos cambios |
| PA-P1-NPC-01 | Comerciantes cumplen horario sin bloquear historias | NPC, vendors, stalls | B | Reloj, misiones, diálogo | Alto | Validar apertura, cierre, interacción y misión activa | Comerciante cierra sin perder conversación ni misión | Pendiente PlayMode | Implementación y tests parciales presentes |
| PA-P1-MENU-01 | Franja horaria filtra pedidos preparables | recetas, clientes, inventario | B | Clock, RecipeManager | Alto | Auditar adquiribilidad y estación requerida antes de pedir | Cero pedidos sin ruta válida de obtención y preparación | Pendiente | 119 assets de receta; grafo dinámico no recertificado |
| PA-P2-SERVICE-01 | Ciclo completo del cliente | Customer, Table, Worker, Kitchen | B | Navegación, economía, Save | Crítico | Ejecutar servicio observable y recuperable | Llegada→mesa→pedido→plato→pago→salida→mesa libre | Pendiente E2E | EditMode PASS; PlayMode actual no ejecutado |
| PA-P2-SEATING-01 | Sillas únicas y grupos correctos | Table, Chair, Party | B | Grid, pathfinding | Alto | Stress de ocupación y liberación | Ninguna silla duplicada en 100 ciclos | Pendiente | Cobertura unitaria existente |
| PA-P2-ORDERS-01 | Comandas muestran estado real | `TableOrderNotesUI` y servicios | B | Eventos de pedidos | Alto | Comparar pizarra con estados reales | Mesa, plato, cantidad, paciencia y entrega sincronizados | Pendiente visual | Layout probado estructuralmente; estado runtime pendiente |
| PA-P2-KITCHEN-01 | Todas las estaciones operan sin bloquear pasillo | estaciones y layout 16×6 | B | Build, Inventory, Recipes | Crítico | Probar receta, capacidad, timer y salida por estación | Flujo válido por cada estación; pasillo y=2..4 libre | Pendiente E2E | Canon estructural y EditMode PASS |
| PA-P2-BUILD-01 | Muebles se guardan una vez y no se duplican | `BuildManager`, escena restaurante | B | Grid, Save | Crítico | Repetir colocar, guardar, restaurar y segundo guardado | Conteo e IDs estables; cero mesa duplicada | Pendiente PlayMode | R01–R13 63/63 tras fix R04; falta cierre real |
| PA-P2-MOVE-01 | Rutas y colisiones sin atravesar muros | Pathfinding, colliders, actors | B | Grid, muebles | Alto | Recorrer rutas con escena densa | Cero softlocks, solapes o teletransportes | Pendiente PlayMode | Pruebas unitarias de perímetro PASS |
| PA-P3-STORY-01 | CH01 a CH24 con continuidad persistente | campaña y recursos narrativos | B | Quest, Save, Dialogue | Alto | Trazar prerrequisitos, fallbacks y reanudación por capítulo | Ningún avance arbitrario ni bloqueo permanente | Pendiente | Contenido existe; no se acepta su certificación histórica sin rerun |
| PA-P3-DIALOGUE-01 | Voces chilenas naturales y no repetitivas | diálogos y NPC | B | Relación, hora, capítulo | Medio | Auditoría editorial y prueba en contexto | Voz distinguible, duración útil, variante contextual | Pendiente | Biblia narrativa revisada; integración completa no recertificada |
| PA-P4-PHONE-01 | Smartphone coherente y funcional | módulos `PhoneUIController` | B | Shop, Quest, Recipe, Save | Alto | Recorrer todas las aplicaciones y navegación inversa | Sin pantalla vacía, botón bloqueado ni dato simulado | Pendiente PlayMode | Tienda/misiones con tests EditMode; UX runtime pendiente |
| PA-P5-ART-01 | Arte aprobado permanece intacto | alimentos y patrimonio | A estático | Importadores, Git | Crítico | Mantener guardas y comparar hashes | Hashes/GUID protegidos; cero sobrescritura | A estático | Lotes blindados; Gabriela v5 y Torre Bauer v4 recuperadas |
| PA-P5-ANIM-01 | Personajes conservan identidad y animación anatómica | Friends y AnimatorControllers | B | Importación, Animator | Alto | QA strips y PlayMode por actor modificado | Sin torso cortado, arrastre, cambio de identidad ni escala | Pendiente visual | Amaro fue reserializado concurrentemente; requiere revisión visual |
| PA-AUDIO-01 | Música y SFX no se duplican | AudioManager y recursos | B | Pausa, escenas | Medio | Probar cambio de escena, pausa y reanudación | Una instancia por loop y volumen persistente | Pendiente PlayMode | Sistema existe; no probado en este corte |
| PA-REL-01 | Windows pre Android certificable | Build Settings, escenas | B | Todos los anteriores | Crítico | Build limpia y Golden Path completo | 0 C0/C1; build Windows arranca y guarda | Pendiente | Solo compilación y EditMode disponibles |
| PA-ANDROID-01 | Publicación y preparación Android | PlayerSettings y build móvil | E | Fase posterior | Fuera de alcance | No intervenir en esta operación | Sin cambios Android | E | Exclusión expresa del Prompt Maestro |

## Hallazgos iniciales

1. La evidencia histórica de “100%” no certifica el árbol actual. El corte fresco solo permite afirmar compilación y EditMode.
2. La incompatibilidad de nombres de misión ya no aparece en el código actual: el teléfono usa `title`, `requiredAmount`, `rewardCoins` y `rewardXP`; `QuestManager` expone cobro por `QuestSO` y por `ActiveQuest`.
3. El flujo de misiones actual es de reclamo explícito. La recompensa se protege mediante `isCompleted`, pero falta demostrar el caso completo después de cerrar y reabrir la aplicación.
4. El reloj distingue una medianoche inicializada de un save antiguo sin marcador. La prueba dinámica de 24 horas sigue pendiente.
5. `SaveData` ya implementa `ISerializationCallbackReceiver`; no debe crearse una segunda implementación.
6. El build runtime conserva una advertencia obsoleta en `RestaurantBootstrap`; no es bloqueante de compilación, pero debe eliminarse antes de la puerta final de cero warnings.
7. Antigravity trabaja concurrentemente sobre muebles, reloj y animación de Amaro. Sus archivos no deben editarse en paralelo; primero se revisa el diff y la evidencia que produzca.

## Próxima puerta

La siguiente puerta es cerrar P0 con evidencia dinámica: misión reclamada y recargada, roundtrip compuesto de SaveData, restauración de muebles sin duplicados y transición 23:59→00:00. Solo después se habilita la certificación de los flujos P1 y P2.

VERDICT: FAIL -- la versión pre Android todavía no está certificada; faltan PlayMode, E2E, persistencia de proceso y revisión visual posteriores a los últimos cambios.
