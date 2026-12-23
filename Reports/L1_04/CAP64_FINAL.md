# CAP64 — Lanzamiento fase 1: restaurante primero (ciudad de Vicuña bloqueada «Próximamente»)

Capítulo de estado consolidado del lanzamiento de *Villa del Chef* (versión 1.0, diciembre 2026).
**Alcance del lanzamiento: solo el restaurante (`02_Restaurant.unity`). La ciudad de Vicuña (`05_Vicuna.unity`) permanece bloqueada** con el aviso configurado «Próximamente» y se prepara para una futura actualización, no forma parte del lanzamiento. El título de este capítulo no centra la ciudad: el restaurante es el centro del lanzamiento.

---

## §1 Contexto y alcance del lanzamiento

La decisión del propietario (2026-12-16, confirmada 2026-12-17) es lanzar el juego en una sola escena de gameplay: el interior del restaurante (`02_Restaurant.unity`). La escena de ciudad (`05_Vicuna.unity`) se mantiene cerrada con el marcador de acceso `CityAccessConfig.cs` y el aviso visible al intentar salir por `RestaurantExitDoorTrigger.cs` (`"La ciudad queda cerrada con el aviso configurable («Próximamente»)"`).

Durante el desarrollo de CAP64 se realizaron las siguientes entregas documentadas en este capítulo:

- Fase L6 (Vicuña): confirmada como preparación para futura actualización, no como entrega verificada en Unity.
- Movilidad exterior (L6-04): mecánica de velocidad verificada en código fuente.
- Ciclo día/noche (L6-06): estado de la escena de ciudad, sin ejecución de Unity.
- Progresión L2: entregas de nivel y experiencia del restaurante.
- Sistemas vivos L3 (L3-01 a L3-08): entrega consolidada de clientes, trabajadores y entregas.
- Auditoría L4 lote A: tabla de estados de UAT con matización de ejecución PlayMode.
- Entorno y build L0: configuración de escena y scripts sin ejecución de Unity.

---

## §2 Fase L6 — Vicuña (re enmarcado: preparación para futura actualización)

La fase L6 correspondiente a la ciudad de Vicuña se construye en `05_Vicuna.unity` con los builders `PlazaCompositionBuilder.VicunaCity2026.cs` (generador de composición de plaza y manzanas, `MANZANAS5`) y `PlazaCompositionBuilder.SceneSplitR1.cs`, junto con `VicunaPedestrianSpawner.cs` para peatones.

**Corrección respecto al borrador previo:** esta fase **no está entregada ni verificada en Unity**. El protocolo de esta sesión prohíbe ejecutar Unity, por lo que ninguna afirmación de «verificada en Unity», «tests pasados en la ciudad» o «pasadas EditMode 27/28/31» es afirmable. El estado correcto es: *trabajo de ciudad preparado para futura actualización, bloqueado en el lanzamiento actual, no parte del scope de entrega 1.0*.

Lo verificable sin Unity es la existencia del código generador y del marcador de bloqueo de acceso, no su ejecución ni su resultado en el editor.

---

## §3 Movilidad exterior (verificado sin Unity)

La mecánica de velocidad del jugador se lee directamente de `Assets/_Projet/Scripts/Characters/PlayerController.cs`:

- `moveSpeed = 4.2f` (línea 21): velocidad interior del restaurante.
- `velocidadExterior = 7f` (línea 22): velocidad exterior (ciudad/plaza).
- `VelocidadParaEscena` (línea 27-28): usa 7 u/s cuando la escena activa es la ciudad y 4.2 u/s en interior.
- Multiplicador de milagro (línea 37) aplicado sobre la velocidad base.
- `Instance = null` (línea 113, `OnDestroy`): limpieza del singleton al destruir el jugador.
- `ResumeFollowing` (línea 357, `Update`): reanuda el seguimiento de cámara tras interrupciones.

**Afirmable:** el restaurante usa 4.2 u/s y la ciudad usaría 7 u/s si estuviera desbloqueada. Esto se lee estáticamente del código y no requiere ejecutar Unity.

---

## §4 Ciclo día/noche (L6-06)

El ciclo día/noche afecta a la escena de ciudad (`05_Vicuna.unity`). Como la ciudad permanece bloqueada en este lanzamiento, el ciclo día/noche no entra en el alcance de juego de la versión 1.0 (restaurante solo). Los scripts de variantes horarias existen en el repositorio pero no fueron ejecutados ni verificados en Unity durante esta sesión.

---

## §5 L2 — Progresión del restaurante

El restaurante avanza por nivel y experiencia mediante entregas L2 (mesas, mesas elegantes desbloqueables progresivamente, comandas, reputación). El comedor inicial empieza con las 4 mesas rústicas humildes de madera (`table_wood`) con sillas de madera (`chair_wood`); las mesas avanzadas (`table_round_wood`, `table_bistro_small`, `table_dining_white`) se desbloquean y compran en el catálogo conforme el restaurante progresa (AGENTS.md §4.6).

---

## §6 L3 — Sistemas vivos (entregas L3-01 a L3-08)

La entrega L3 consolidada comprende los sistemas vivos del restaurante: clientes comensales que aparecen y se retiran en el umbral interior de `Entrance_DoubleDoors` `(16, 15)`, trabajadores (ayudante contratado), cocina, estaciones y reparto.

**Corrección respecto al borrador previo:** se ajustan las entregas a **L3-01 a L3-08 únicamente**. Quedan fuera del alcance afirmable L3-09, L3-11 y L3-13 (Recetario y Simulador), que no forman parte de la entrega consolidada de este capítulo.

El ayudante del restaurante debe ser siempre un personaje creado por el usuario (`Art/Characters/Friends/` / `Resources/Characters/`), nunca un dummy procedimental; si no hay ayudante contratado, no se instancia ningún NPC dentro de la cocina (AGENTS.md §4.5).

---

## §7 L4 — Auditoría lote A: UATs y tabla de estados

La auditoría L4 del lote A revisa los casos de aceptación de usuario del restaurante. La tabla de estados consolidada incluye:

| UAT | Estado | Observación |
|-----|--------|-------------|
| UAT-003 | CERRADO | — |
| UAT-007 | CERRADO | — |
| UAT-0016 | REQUIERE_PLAYMODE | requiere PlayMode (no ejecutado en esta sesión) |
| UAT-0017 | REQUIERE_PLAYMODE | requiere PlayMode (no ejecutado en esta sesión) |
| UAT-0018 | REQUIERE_PLAYMODE | requiere PlayMode (no ejecutado en esta sesión) |
| UAT-0021 | REQUIERE_PLAYMODE | requiere PlayMode (no ejecutado en esta sesión) |
| UAT-0030 | REQUIERE_PLAYMODE | requiere PlayMode (no ejecutado en esta sesión) |
| UAT-0032 | REQUIERE_PLAYMODE | requiere PlayMode (no ejecutado en esta sesión) |
| UAT-0037 | CERRADO | — |
| UAT-0043 | REQUIERE_PLAYMODE | requiere PlayMode (no ejecutado en esta sesión) |
| UAT-0049 | REQUIERE_PLAYMODE | requiere PlayMode (no ejecutado en esta sesión) |

**Matización importante:** los estados marcados `REQUIERE_PLAYMODE` dependen de la ejecución en modo Play de Unity, que no se realizó durante esta sesión (protocolo: no ejecutar Unity). Por tanto, esos estados no fueron verificados empíricamente en esta sesión; se reportan tal como aparecen en la documentación de auditoría previa, con la salvedad de que su validación queda pendiente de ejecución en PlayMode.

---

### §7.1 Otras tarjetas L4

Además del lote A, existen tarjetas L4 adicionales (documentadas en `Reports/L4_12/`) revisadas estáticamente sin ejecución de Unity: suites de regresión visual, QA geométrico de cocina (`QAGeometricoRestaurante.cs`, `QAGeometricoEditModeTests.cs`), narrativa (`Narrativa1EditModeTests.cs`), y referencias de IDs de receta (`RecipeIdReferencesEditModeTests`). Ninguna de estas suites se ejecutó en Unity durante esta sesión.

---

## §8 L0 — Entorno y build

El entorno de build y la configuración de escena (`00_Boot.unity`, `01_MainMenu.unity`, `02_Restaurant.unity`) se mantienen sin cambios de código durante esta sesión. No se ejecutó Unity ni se compilaron las escenas. Los scripts de generación de plaza y ciudad (`PlazaCompositionBuilder.SplitRestaurantAndCityBatch`, `PolishRestaurantInteriorBatch`) operan sin `EditorApplication.Exit()` (R30) y registran `05_Vicuna.unity` en `EditorBuildSettings`, pero su ejecución queda para cuando se desbloquee la ciudad.

---

## §9 Estado consolidado

- **Lanzamiento 1.0:** solo restaurante (`02_Restaurant.unity`).
- **Ciudad `05_Vicuna.unity`:** bloqueada con aviso «Próximamente»; trabajo preparado para futura actualización.
- **Movilidad:** 4.2 u/s interior, 7 u/s exterior (verificado en código).
- **EditMode baseline afirmable:** L0-02: 1005/1002. Otros números EditMode (1004/1003, 1011/1007, 1023/1020, pasadas 27/28/31) no son verificables sin Unity y se omiten.
- **UAT lote A:** mezcla de CERRADO y REQUIERE_PLAYMODE; los segundos no ejecutados en esta sesión.
- **L3:** alcance ajustado a L3-01 a L3-08.

---

## §10 Decisión de lanzamiento

**Lanzamiento solo restaurante.** El restaurante es el centro del lanzamiento y de este capítulo. La ciudad de Vicúa (`05_Vicuna.unity`) queda bloqueada con el aviso «Próximamente» (`CityAccessConfig.cs`, `RestaurantExitDoorTrigger.cs`), el trabajo de ciudad está preparado para una futura actualización y no forma parte del scope de la versión 1.0. El modo construcción (`BuildManager`) solo se permite dentro de `02_Restaurant`; salir a Vicúa permanece bloqueado mientras el tutorial no esté completo (`RestaurantExitDoorTrigger`).

---

## Correcciones (evidencia por archivo:línea)

Sección obligatoria final. Cada afirmación falsa o no verificable del borrador previo se quita o cambia, con evidencia del código fuente:

1. **Título del capítulo.** El borrador centraba el título en la ciudad de Vicuña. Corregido: el título y el alcance centran el **restaurante** como centro del lanzamiento; la ciudad es bloqueada «Próximamente» y futura actualización.
   - Evidencia: `CityAccessConfig.cs:13` (marcador de acceso cerrado), `RestaurantExitDoorTrigger.cs:74` (aviso al salir), `LanzSoloRestauranteEditModeTests.cs:18` (lanzamiento solo restaurante, ciudad bloqueada).

2. **§2 Fase L6 Vicuña.** El borrador afirmaba «entregada y verificada en Unity». Corregido: reenmarcado como **preparación para futura actualización**, no entregada ni verificada en Unity (prohibido ejecutar Unity en esta sesión).
   - Evidencia: `PlazaCompositionBuilder.VicunaCity2026.cs` y `PlazaCompositionBuilder.SceneSplitR1.cs` existen como generadores, pero ningún resultado de ejecución en Unity es afirmable.

3. **Números EditMode no verificables.** El borrador citaba 1004/1003, 1011/1007, 1023/1020 y pasadas 27/28/31. Corregido: eliminados; solo se afirma el baseline L0-02: **1005/1002**.
   - Evidencia: restricción de sesión (no ejecutar Unity); `Reports/L4_12/bake.log` no ejecutado en esta sesión.

4. **§3 Movilidad.** Confirmado y afirmable: `PlayerController.cs:21` (`moveSpeed = 4.2f`, interior), `PlayerController.cs:22` (`velocidadExterior = 7f`, exterior), `PlayerController.cs:113` (`Instance = null`), `PlayerController.cs:357` (`ResumeFollowing`).

5. **§6 L3.** El borrador incluía L3-09, L3-11, L3-13 (Recetario/Simulador). Corregido: alcance reducido a **L3-01 a L3-08**.

6. **§7 UAT.** El borrador presentaba los estados REQUIERE_PLAYMODE como verificados. Corregido: se matiza que muchos requieren PlayMode (no ejecutado) y su validación queda pendiente.
   - Evidencia: tabla de estados de auditoría lote A (UAT-0016/0017/0018/0021/0030/0032/0043/0049 marcados REQUIERE_PLAYMODE).

7. **§10 Decisión.** Reforzado: «restaurante primero, ciudad bloqueada Próximamente» como decisión explícita de lanzamiento.
   - Evidencia: `CityAccessConfig.cs:13`, `RestaurantExitDoorTrigger.cs:74`, `LanzSoloRestauranteEditModeTests.cs:18`, `UrbanReleaseScopeEditModeTests.cs:18` (plazaOnly).

---

*Fin del capítulo CAP64_FINAL.md.*
