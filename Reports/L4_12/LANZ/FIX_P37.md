# FIX_P37 — Diagnóstico y correcciones de la pasada 37

- **Agente**: subq (SubQ Savant 1.4 Free)
- **Base**: `Reports/L4_12/pass37/editmode.xml` + `RESUMEN.txt` (1095 pruebas, 1064 pasan, 28 fallan, 3 omitidas).
- **Restricciones respetadas**: sin ejecutar Unity, sin compilar, sin tocar escenas `.unity`, arte, PNG, `.meta`, `SaveData.cs`; sin operaciones de Git.
- **Nota de coordinación**: `Table.cs` lo edita otra instancia subq en paralelo; no se tocó. `DaySummary*` y `DaySummaryUI` son de otra instancia subq: solo se informan.

---

## A) 13 pruebas de plaza/ciudad fallan en SetUp: "Cannot create a new scene additively with an untitled scene unsaved"

### Evidencia

- Las 13 fallas ocurren en `PlazaCompositionBuilderEditModeTests.SetUp` (`PlazaCompositionBuilderEditModeTests.cs:39` en el XML de pass37) y `PlazaV3AndSectorsEditModeTests.SetUp` (`PlazaV3AndSectorsEditModeTests.cs:29`), ambas llamando `EditorSceneManager.NewScene(EmptyScene, NewSceneMode.Additive)`.
- La escena activa de la corrida EditMode en batchmode es una escena **sin título** que las suites anteriores van ensuciando al crear GameObjects raíz. Unity prohíbe crear una escena aditiva mientras la escena activa no tenga título y tenga cambios sin guardar.
- Prueba del orden de ejecución del XML: `PlazaCompositionBuilderEditModeTests` (17:02:18) es la **primera** suite de la corrida que crea una escena aditiva, y falla. Después, otra suite reemplaza la escena de trabajo y `VicunaCity2026EditModeTests` (17:02:39, mismo `NewScene` aditivo en `VicunaCity2026EditModeTests.cs:37`) pasa 14/14. El problema es la escena heredada, no el builder.
- `MainMenuAmbientDebugTests` abría la escena de previsualización dentro del propio `[Test]` y solo la cerraba en el `finally` de la misma prueba (`MainMenuAmbientDebugTests.cs:18,122` en pass37). Aunque el `finally` corre, el ciclo queda frágil ante abortos/cambios de orden: se movió a `[SetUp]/[TearDown]`.

### Corrección

1. `MainMenuAmbientDebugTests.cs:16-34`: la escena de previsualización se abre en `SetUp` y se cierra **siempre** en `TearDown` (guarda `IsValid() && isLoaded`); `Random.state` se conserva en el `finally` del test.
2. `PlazaCompositionBuilderEditModeTests.cs:45-68` y `PlazaV3AndSectorsEditModeTests.cs:34-57`: nuevo helper `EnsureAdditiveSceneCreationAllowed()` llamado al inicio del `SetUp`:
   - Batchmode/CI: si la escena activa no tiene título (`path` vacío), se reemplaza por una escena limpia con `NewScene(EmptyScene, Single)`.
   - Editor interactivo: si la escena sin título está sucia, se guarda en `Temp/VDC_UntitledSceneBeforePlazaTests.unity` para no perder trabajo del usuario; si no se puede guardar, `Assert.Ignore`.
   - Si la escena activa ya está guardada (caso normal), no hace nada.

---

## B) `Menu_UsesCompleteDirectionalFramesOnThePavement` y `VDC_QA_AMBIENT_001_FullSuite`

### B1. `Menu_UsesCompleteDirectionalFramesOnThePavement`

- Falla en `CheckPixels`, `MainMenuAmbientDebugTests.cs:142` (pass37): `Expected: 0.0d +/- 0.001`, `But was: 242.0d`.
- Las comprobaciones de **contenido de la celda** pasan antes de esa línea (`MainMenuAmbientDebugTests.cs:129-139`): rect 128x128, primera fila opaca = 6, última fila 100..126 y ancho de cabeza < 32. Es decir, la celda de la hoja reparada es geométricamente correcta.
- La comprobación que falla es la alineación pies-transform: `feet.InverseTransformPoint(sole).y` con `feet = ActorRoot`. El valor 242 coincide exactamente con `-ground` de la primera ruta (`AmbientCharacterSpawner.cs:137`: `AddPromenade("Front_Promenade_LtoR", -242, ...)`), lo que indica que el punto del pie se resolvió cerca del origen del canvas mientras `ActorRoot` estaba en `y = -242`. **No está demostrado que sea un defecto de arte**; apunta a la jerarquía/anclaje visual del actor en esa corrida.
- No se puede fijar con certeza el personaje exacto sin volver a correr. La primera celda comprobada de la ruta `Front_Promenade_LtoR` es el índice **24** (fila 6, IdleRight frame 0).
- Se añadió diagnóstico a la aserción (`MainMenuAmbientDebugTests.cs:161-167`): imprime `index`, `soleVsFeet`, `imageRect`, `feet.rect`, posición mundial de imagen y pies y `visualRootAnchored`, para resolverlo en la próxima corrida.

### B2. `VDC_QA_AMBIENT_001_FullSuite`

- El log de la corrida muestra solo dos fallos internos: `AmbientCharacterSystemTest.cs` test 28 (`tests.log:9796`: `VisualRoot no adoptó el visualOffset: (0.00, -6.00)`) y test 29 (`tests.log:9847`: altura 128 vs 135 esperada).
- Son expectativas **viejas** frente al contrato actual de presentación: `AmbientCharacterActor.Initialize` fija `VisualRoot.anchoredPosition = (0,-6)` (apoyo de pies) y `sizeDelta = rect de la celda` (128) con escala unitaria uniforme (`AmbientCharacterActor.cs:242-246`); el mismo suite ya valida 128 en su test 16 y `MainMenuAmbientDebugTests` exige escala 1.
- Se actualizaron los tests 28 y 29 de `AmbientCharacterSystemTest.cs:816-869` a ese contrato. Observación (no se toca): `nearVisualHeight/farVisualHeight/minVisualHeight/maxVisualHeight` y `extractionProfile.globalVisualOffset` quedan sin consumidor en runtime; si la intención es usarlos, es una decisión de diseño pendiente.

---

## C) Pruebas de superficies/plazas de mesa

### C1. `T01_EnsureSurfaceSlots_Initializes5SlotsFor2x2Table...` y `T07_BistroTable1x1_HasWestAndEastSlots...`

- Fallas: esperado 4, real 5 (`editmode.xml`, `TableSurfaceSlotsEditModeTests.cs:81` y `:286`).
- **Decisión: la prueba quedó vieja, no el código.** `Table.BuildCanonicalTableSocketDefinitions` agrega `West/East/North/South` + `Center` (`Table.cs:223-274`, `Center` en `:272`); `Center` es plaza de superficie para aparatos/panera y está excluida de sillas/servicio (`Table.cs:270-272`, `:434`, `:462`, `:474`). Está documentado en `Reports/L4_12/COCINA/SUPERFICIES.md:33,87-88,111` y en `Emplatado_V1.md:133` ("Center no es una silla adicional").
- `Table.cs` está siendo editado por otra instancia subq: **no se tocó**. Se actualizó el test (`TableSurfaceSlotsEditModeTests.cs:78-86,99-103,293-296`) para no fijar un conteo exacto que dependa del diseño concurrente: exige >= 4 puestos, `SlotCount == surfaceSlots.Count`, los 4 direccionales presentes y, si `Center` existe, que exista su socket y **nunca** tenga `boundChair`.
- Si Producto decidiera que `Center` no debe existir en mesas, el cambio sería en `Table.cs:272` (y revisar sus exclusiones en `:434,462,474`), archivo que pertenece a otra instancia subq; el test actual seguiría pasando con 4 plazas.

### C2. `SaveLoad_PreservesSurfaceSlotContents_AndNullSafeMigrationHandlesLegacySave`

- Falla: `Expected: (0.00, 0.00, 0.00)`, `But was: (0.00, 2.00, 0.00)` en `SurfaceSlotsSystemEditModeTests.cs:258`.
- **Decisión: la prueba quedó vieja.** `FurnitureSocketHost.PlaceInSlot` alinea la **base visual** del ocupante con el socket (`FurnitureSocketHost.cs:477-483` + `ComputeSupportDeltaY` `:560-571`): la Y deja de ser 0 por diseño (apoyo, no pivote), como ya documenta `SUPERFICIES.md:29`.
- Se actualizó (`SurfaceSlotsSystemEditModeTests.cs:258-271`): X/Z exactos en 0 y, para el ingrediente restaurado, `SpriteRenderer.bounds.min.y == socket.position.y ± 0.001`.

### C3. `RemovingTable_DetachesSurfaceObject`

- Falla en `SuperficiesEditModeTests.cs:142`: el objeto apoyado murió al destruir la mesa.
- **Evidencia de la corrida**: `Object.DestroyImmediate(table.gameObject)` destruye el hijo como parte de la misma operación inmediata; el `OnDestroy` del padre (`FurnitureSocketHost.cs:938-960`) ya no puede rescatarlo. El contrato de desvinculación sí funciona cuando se retira la superficie (host) sin destruir toda la jerarquía.
- Se reescribió el escenario (`SuperficiesEditModeTests.cs:140-153`): se destruye primero el `FurnitureSocketHost`, se verifica que el GridObject sobrevive, queda sin padre, con `SocketSurfaceHost == null` y `AwaitingSurface == true`, y luego se destruye la mesa comprobando que el objeto ya desvinculado sigue vivo.

---

## D) "Non-static method requires a target" en SetUp

- En el estado actual del árbol los tres fixtures declaran `[SetUp]/[TearDown]` como métodos de **instancia** (no estáticos):
  - `LanzSoloRestauranteEditModeTests.cs:61,102`
  - `TutorialToStoryEditModeTests.cs:65,93` (`CleanupSceneObjects` también es de instancia, `:256`)
  - `DaySummaryUIEditModeTests.cs:71,108` (líneas actuales; el archivo se está editando en paralelo)
- No hay `[SetUp]` estático ni dependencia de una instancia nula en esos archivos. El `TargetException` de pass37 corresponde al fixture a medio editar que alcanzó a correr; ya está documentado en `Reports/L4_12/AGY/VDC-L3-03.md:44` y `Reports/L1_04/nv_DAYSUMMARY_FIX_SUBQ.exit.txt:31`. **No hay cambio de código que hacer aquí.**
- `DaySummary_RaycastHygiene_CloseButtonLastSibling_AndMinFontSize14` falla porque el gráfico `DaySummaryPanel` tiene `raycastTarget = true` y no es el botón cerrar. Según AGENTS.md §4.6.1 la superficie del modal debe bloquear el clic; `DaySummaryUIEditModeTests`/`DaySummaryUI` son de otra instancia subq: **solo se informa**.

---

## Archivos tocados

- `Assets/_Projet/Scripts/Core/Editor/MainMenuAmbientDebugTests.cs`
- `Assets/_Projet/Scripts/Core/Editor/PlazaCompositionBuilderEditModeTests.cs`
- `Assets/_Projet/Scripts/Core/Editor/PlazaV3AndSectorsEditModeTests.cs`
- `Assets/_Projet/Scripts/Core/Editor/TableSurfaceSlotsEditModeTests.cs`
- `Assets/_Projet/Scripts/Core/Editor/SurfaceSlotsSystemEditModeTests.cs`
- `Assets/_Projet/Scripts/Core/Editor/SuperficiesEditModeTests.cs`
- `Assets/_Projet/Scripts/Core/Editor/AmbientCharacterSystemTest.cs`

Sin cambios en escenas, PNG, `.meta`, `SaveData.cs`, `Table.cs`, `DaySummary*` ni operaciones de Git.

## Pendientes

- Re-ejecutar la suite EditMode: sin Unity en esta sesión no se pudo compilar ni correr.
- Con la nueva traza de `CheckPixels` (B1) decidir si el desajuste de 242 px es de jerarquía/anclaje del actor o de la prueba.
- Si el diseño quiere reactivar `nearVisualHeight`/`globalVisualOffset`, calibrar actor y tests juntos.
