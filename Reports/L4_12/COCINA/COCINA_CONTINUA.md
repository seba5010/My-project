# COCINA_CONTINUA + Auditoría de Superficies

**Fecha:** 2026-12-17
**Agente:** subq-savant via opencode (SubQ Savant 1.4 Free)
**Tarjeta:** COCINA_CONTINUA (reporte del dueño) + SUPERFICIES partes 1-3
**Reporte del dueño:** `Reports/QA_Capturas/cocina_norte_dueno_2026-12-17.png` — "no parece cocina si los muebles están muy separados".
**Reglas respetadas:** R15 (zonificación 16x6), R18 (pisos/muros), R30 (sin `EditorApplication.Exit`), R37.
**No se ejecutó Unity** (el dueño lo tiene abierto). Sin commit, push, reset ni checkout. Sin tocar arte, `.meta` existentes ni `SaveData.cs`.

> Nota de concurrencia: durante esta sesión otra instancia estuvo editando
> `KitchenFurniturePresentation.cs`, `FurnitureSocketHost.cs`, `FurnitureSO.cs` y
> `SuperficiesEditModeTests.cs`. Las referencias de este informe se verificaron en el
> estado del árbol al cierre de la sesión. Lo que ya estaba integrado por esa instancia se
> documenta como estado verificado, no como trabajo propio.

---

## 1. Diagnóstico (archivo:línea)

### 1.1 Por qué los sprites quedan más angostos que sus casillas

1. **Margen horizontal artificial del 10%.** El ajuste de cada módulo usaba
   `width * cell * 0.9f` (muebles bajos) y `0.72f` (aparatos de cubierta), dejando huecos
   garantizados entre muebles contiguos. Estaba en
   `KitchenFurniturePresentation.cs:238` (línea previa a la corrección).
2. **Ajuste por el mínimo de aspecto.** `Fit` (`KitchenFurniturePresentation.cs:321`) calcula
   `scale = Min(width / b.size.x, height / b.size.y)`. Con una altura fija
   (`1.55` baja / `2.3` alta) cualquier sprite más alto que ancho se ajusta por altura y
   queda **más angosto que su huella**, aunque la casilla sea de 2 celdas.
3. **Huella lógica por objeto, no por arte.** `KitchenModuleRules.Dimensions`
   (`KitchenFurniturePresentation.cs:66-76`) devuelve 1x1 para microondas / procesador /
   molino (`kitchenModuleWidth = 1` en `Resources/Furniture/station_microondas.asset:34`,
   `station_procesador.asset:34`, `station_molino.asset:34`) y 2x1 para el refrigerador
   (`station_refrigerador.asset:34`). Cada objeto se estira dentro de su propia huella con
   una regla distinta → escalas que no concuerdan entre sí.
4. **Refrigerador "enorme".** Su `FurnitureSO` no tiene sprites asignados
   (`Resources/Furniture/station_refrigerador.asset:39-42`); el sprite lo pone la escena, y
   la presentación lo ajustaba a `2.3` celdas de alto (la mayor de la fila).
5. **Sin cuerpos bajos continuos en la escena.** `02_Restaurant.unity` no tiene gabinetes
   ni mesones de relleno en las paredes (solo `DeliveryCounter`, `Prop_DishCounterBase`,
   `Station_Mesa de Preparacion`, etc.); el generador solo instancia estaciones
   (`RestaurantSceneSetupEditor.cs:1921-1952`). Entre estación y estación queda piso.

### 1.2 Por qué el microondas no se apoya en un mesón

1. `GridObject.Setup` marca `AwaitingSurface = true` para aparatos de cubierta sin
   anfitrión (`GridObject.cs:67`); `RegisterWithGrid` entonces no ocupa la celda
   (`GridObject.cs:147-156`). El objeto queda "a la espera" pero **no hay ninguna
   superficie debajo en la escena** (el mesón de (16,5) está a 6 celdas de distancia).
2. `KitchenFurniturePresentation.Refresh` considera "mounted" solo si hay
   `SurfaceHost` o `SocketSurfaceHost` (`KitchenFurniturePresentation.cs:233`). Sin
   anfitrión, el aparato se dibuja como mueble de piso, con la base elevada
   (`-depth*0.5 + 0.93` de celda), es decir **pegado/flotando contra la pared**.
3. No existía una línea de encimera compartida que sirviera de plano de apoyo a los
   aparatos de la fila.

---

## 2. Correcciones aplicadas

### 2.1 Escala y base unificadas (`KitchenFurniturePresentation.cs`)

- Nuevas constantes compartidas (`KitchenFurniturePresentation.cs:8-13`):
  `CounterTopHeight = 1.45`, `TallModuleHeight = 1.95`, `CounterApplianceHeight = 0.62`.
- `KitchenModuleRules.IsCounterAppliance` (`:30-39`): clasifica microondas, procesador,
  molino, frascos, batidora, etc. como aparatos que deben apoyarse en una encimera.
- `KitchenModuleRules.ComputeModuleSize` (`:46-58`): tamaño uniforme por módulo.
  La altura manda (misma línea de encimera para todos los muebles bajos), el ancho nunca
  excede la huella en celdas, los altos se topan a 1.95 y los aparatos de encimera se
  dibujan pequeños. Se usa como base de ajuste en `:238`.
- La calibración fina por sprite (`FitFront`, `KitchenFurniturePresentation.cs:283+`) que
  la instancia concurrente dejó en el archivo consume las mismas constantes.

### 2.2 Línea continua de mesones (`KitchenRunContinuity.cs`, nuevo)

`Assets/_Projet/Scripts/Building/KitchenRunContinuity.cs`:

- Franja visual continua en las paredes norte (y=5) y sur (y=1), usando sprites del set
  existente (`Furniture/kitchen_drawer_cabinet` y, en su defecto, `Furniture/kitchen_worktop`).
- Se corta en la puerta interior `(13,5)` (`ComputeSegments`, `InteriorDoorX = 13`) y
  **nunca** entra al corredor central y=2..4.
- **Es solo presentación**: no crea `GridObject`, colliders ni ocupación de grilla, y no
  participa del guardado (objetos con `HideFlags.DontSave`).
- Idempotente: `Install()` no repite si ya está; `Install(force:true)` reconstruye;
  `Clear()` limpia. Expone `TryGetCounterTop(...)` como plano de encimera compartido para
  que los aparatos de cubierta lo consulten.
- Se autoinstala en partida con `[RuntimeInitializeOnLoadMethod(AfterSceneLoad)]`.

### 2.3 Aparatos de encimera

- `IsCounterAppliance` + `ComputeModuleSize` los dibujan chicos y a altura de aparato.
- El camino de soporte visual del microondas que ya existía en `Refresh`
  (`KitchenFurniturePresentation.cs:244-256`) los apoya sobre una pieza de mesón existente.
- La franja continua provee el plano `TryGetCounterTop` para los que quedan entre muebles.

### 2.4 Lo que no se hizo aquí

- No se modificó `RestaurantBootstrap.cs`, `Table.cs`, `Chair.cs`, `CustomerController.cs`
  ni `Scripts/UI/MainMenu` (coordinación).
- No se editó la escena `.unity` a mano.

---

## 3. Captura QA

`QASceneCaptureTool.cs` ahora incluye la toma **`16_cocina_runtime.png`**
(`QASceneCaptureTool.cs:54-75`): antes de capturar fuerza `KitchenFurniturePresentation`
en los objetos de cocina e instala la franja de mesones (`KitchenRunContinuity.Install`),
y al terminar limpia todo en `finally` (la escena no se guarda). Así la captura muestra lo
mismo que el dueño ve en Play. Requiere ejecutar `Tools > Villa del Chef > QA > Capturas Dueño`
sin `-nographics`.

---

## 4. Tests EditMode

Nuevo `Assets/_Projet/Scripts/Core/Editor/KitchenContinuityEditModeTests.cs`
(categoría `VDC_COCINA_CONTINUA`):

| Test | Qué verifica |
|---|---|
| `ComputeModuleSize_LowModule_SharesCounterHeight` | Todos los muebles bajos comparten altura de encimera y el ancho no excede la huella. |
| `ComputeModuleSize_WideModule_NeverExceedsFootprintWidth` | Un sprite muy ancho no invade la casilla vecina. |
| `ComputeModuleSize_TallModule_IsCappedBelowLegacyHeight` | El refrigerador queda topado (antes 2.3). |
| `ComputeModuleSize_CounterAppliance_IsSmallAndRestsLow` | Microondas pequeño, no mueble de piso. |
| `IsCounterAppliance_FlagsMicrowaveProcessorMill` | Clasificación de aparatos de encimera. |
| `ComputeSegments_ExcludesInteriorDoorAndStaysContinuous` | La franja solo se corta en la puerta y cubre el resto de la pared. |
| `ComputeSegments_SouthWallIsOneContinuousRun` | Pared sur sin cortes. |
| `CanonicalKitchenLayout_KeepsCentralAisleFree` | R15: nada en y=2,3,4. |
| `CanonicalKitchenLayout_KeepsInteriorDoorCellClear` | Ningún mueble ocupa (13,5). |
| `CounterAppliances_AreOnWallRunRowsInsideKitchen` | Microondas/procesador/molino caen sobre un tramo de mesón (superficie asignada). |
| `Microwave_OnWorktopSocket_RestsOnSupportAndSortsAbove` | Apoyo en la cubierta y sorting por encima del mesón. |
| `RemoveMountedObject_ClearsSurfaceReference_AndKeepsObjectAlive` | Retirar del socket limpia la referencia sin destruir el objeto. |

Los 3 tests pedidos en la parte 3 ya existían en
`SuperficiesEditModeTests.cs` (apoyo + sorting, retiro de mesa, rotación) y se conservan
junto con los que la instancia concurrente agregó (altura de soporte por `FurnitureSO`,
margen del socket automático, plaza ocupada no ofrecida a comensales).

---

## 5. Arte faltante (para Codex)

1. `counter_kitchen_steel_cabinet.png` existe en `Art/Furniture/Kitchen/Counters/` pero
   **no está expuesto por ningún `FurnitureSO` de `Resources/`**, así que no puede cargarse
   en tiempo de ejecución; la franja usa `kitchen_drawer_cabinet`/`kitchen_worktop`.
   Se necesita un `FurnitureSO` en `Resources/Furniture/` que lo referencie.
2. Pieza de unión/esquina de mesón bajo (izquierda/derecha) para rematar la franja en las
   esquinas de la cocina.
3. Variantes de perspectiva (`_back`, lateral) para microondas, procesador y molino si se
   los monta sobre mesones orientados al norte: hoy solo hay frente/side y el apoyo usa el
   sprite frontal.

---

## 6. Auditoría de Superficies (partes 1-3)

### Parte 1.1 — Cómo funciona hoy

- **Qué muebles son superficie.** Cualquier `GridObject` con `FurnitureSocketHost`
  (`FurnitureSocketHost.cs:34`): mesas (`Table.cs:223-275`), mesones de cocina, estantes,
  refrigerador, estaciones, mostrador de despacho. Los mesones de trabajo tienen además
  `KitchenWorkSurface` (`KitchenWorkSurface.cs:7`) con ranuras propias.
- **Qué objetos pueden ir encima.** `GridObject` (aparatos) vía `MountGridObject`
  (`FurnitureSocketHost.cs:476-513`), platos (`DishInstance`), props decorativos vía
  `AttachDecorativeProp` (`:846-878`) y objetos genéricos vía `Place/PlaceInSlot`
  (`:404-471`).
- **Altura y punto de apoyo.** El socket se posiciona con los bounds del renderer visible
  del anfitrión (`FurnitureSocketHost.cs:251-294`; `KitchenSurfaceAnchor.TryResolveHostVisual`
  `KitchenSurfaceAnchor.cs:172-247`). Para sockets automáticos: `bounds.max.y - margen`
  (`surfaceTopMargin` del SO o `autoTopMargin`; `FurnitureSocketHost.cs:136-147`).
  Para sockets explícitos: `center + localPos` (`:281-287`), espejado en X a 270° (`:266`).
  El ocupante se emparenta al socket y se desplaza para que su `bounds.min.y` coincida con
  el socket (`ComputeSupportDeltaY`, `:543-554`).
- **Sorting.** `ApplySlotSortingToOccupant` (`:556-584`): orden del anfitrión +
  `sortingOffset` del socket; hijos +1. Los props decorativos hijos del socket reciben el
  mismo criterio en `ApplySortingToDecorativeChildren` (`:296-313`).
- **Orientación.** `GridObject.ApplyRotationVisuals` (`GridObject.cs:92-114`) cambia el
  sprite direccional (`GetDirectionalSprite`, `FurnitureSO.cs:96-122`), aplica `flipX` y
  fuerza `transform.rotation = identity` (regla 4.7). El host recalcula sockets con
  `ApplyRotation` (`FurnitureSocketHost.cs:319-332`).
- **Rotar / mover / vender la mesa con objeto encima.**
  - Rotar: `Table.ApplyRotationVisuals` reconstruye las definiciones y reusa sockets por id
    (`Table.cs:281-289`); el ocupante sigue emparentado y conserva su `localPosition`.
  - Mover: el ocupante es hijo del socket, se mueve con la mesa.
  - Vender/guardar: `BuildManager` lo bloquea si hay `GridObject` montado
    (`BuildManager.cs:457, 685, 740-743, 815-820`).
  - Destruir la mesa directamente: `FurnitureSocketHost.OnDestroy`
    (`FurnitureSocketHost.cs:921-943`) desvincula, limpia la superficie y marca el aparato
    como "a la espera" sin destruirlo.

### Parte 1.2 — Matriz de cobertura

Leyenda: **OK** funciona; **Parcial** funciona con una limitación; **Falta** no existe.

| Superficie \ Objeto | Microondas (GridObject) | Procesador / Molino (GridObject) | Frascos / plantas (prop) | Platos (DishInstance) | Bandejas |
|---|---|---|---|---|---|
| `table_wood` 2x2 | OK — socket Center, apoyo y sorting | Parcial — se monta, pero se dibuja como mueble de piso (no es "top") | OK — `AttachDecorativeProp`/`Place` | OK — slots West/East/North/South | Falta — no hay socket de bandeja |
| `table_round_wood` 2x2 | OK | Parcial (igual) | OK | OK | Falta |
| `table_bistro_small` 1x1 | OK — 4 sockets + Center | Parcial (igual) | OK | OK | Falta |
| `table_dining_white` 2x2 | OK — altura 0.484375 si no hay `surfaceSupportHeight` | Parcial (igual) | OK | OK | Falta |
| `kitchen_worktop` (mesón 2x1) | OK — socket Center/cubierta | OK | OK | OK | Falta |
| `station_mesaamasado` | OK | OK | OK — tabla/cuchillo | OK | Falta |
| `kitchen_drawer_cabinet` | OK | OK | OK | OK | Falta |
| `station_refrigerador` | No aplica (mueble alto) | No aplica | OK — repisa_sup | OK | Falta |
| `station_fregadero` | OK — 2 cubiertas | OK | OK | OK | Falta |
| `DeliveryCounter` | Parcial | Parcial | OK | OK | OK — bandeja_1..3 |

Observaciones de la matriz:
- **Flotando/hundido:** con socket explícito el apoyo es correcto; con socket automático
  depende de `surfaceTopMargin`/`autoTopMargin` (calibrar viendo capturas).
- **Orden de dibujo:** el ocupante se ordena al colocar; no se refresca después.
- **Variante de perspectiva:** microondas/procesador/molino no tienen `_back` ni lateral
  propio en el `FurnitureSO`; montados en una pared norte se ven de frente.

### Parte 1.3 — Casos borde

| Caso | Estado actual | Evidencia |
|---|---|---|
| Colocar en modo construcción | El aparato se monta si el cursor está sobre un socket libre; si no, queda `AwaitingSurface` sin ocupar celda | `BuildManager.cs:1180-1183`, `GridObject.cs:67,147-156` |
| Previsualización fantasma | Muestra el mueble y su presentación, pero **no** dibuja los sockets del mueble fantasma: no se ve dónde iría el aparato | `BuildManager.cs:1849`, `KitchenFurniturePresentation.cs:89-95` |
| Rotar la mesa con objeto encima | El objeto sigue apoyado; el sorting del ocupante no se recalcula si cambia el orden del anfitrión | `Table.cs:281-289`, `FurnitureSocketHost.cs:308` |
| Retirar la mesa con objeto encima | Bloqueado en venta/almacén; si se destruye, el objeto se desvincula y queda a la espera | `BuildManager.cs:685,740`, `FurnitureSocketHost.cs:921-943` |
| Guardado y carga de apilados | Hosts genéricos persisten por `surfaceSlotHosts`; mesas y despacho tienen persistencia dedicada; aparatos montados se guardan como muebles con `surfaceHostID/slot` y se montan en diferido | `FurnitureSocketHost.cs:949-1230`, `BuildManager.cs:1173-1193, 1265, 1337-1341, 1371` |
| Colisiones y caminabilidad | El aparato montado conserva su collider; en cocina la presentación lo vuelve trigger si está montado; en mesa sigue sólido a altura de mesa | `KitchenFurniturePresentation.cs:266-278` |
| Objeto más ancho que la mesa | `GridObject.CurrentSizeX/Y` devuelve el tamaño del anfitrión cuando está en socket | `GridObject.cs:32-46` |

### Parte 2 — Correcciones de bajo riesgo (estado del árbol al cierre)

Integradas durante la sesión (verificadas en disco):
- `FurnitureSO` gana `surfaceTopMargin`, `surfaceSortingOffset` y `surfaceSupportHeight`
  con valores por defecto neutros (`FurnitureSO.cs:45-51`); los consume
  `FurnitureSocketHost.ResolveAutoTopMargin` (`:136-147`) y `Table.cs:184-221`.
- `Remove(GameObject)` y `Remove(string)` limpian `SocketSurfaceHost` del ocupante antes
  de desemparentarlo (`FurnitureSocketHost.cs:590-642`).

Pendientes (no corregidas para no chocar con la instancia concurrente):
- Re-aplicar sorting al ocupante cuando cambie el orden del anfitrión.
- Previsualizar sockets en el fantasma de construcción.
- Re-registrar ocupación de piso al desvincular un prop no-encimera del socket.
- Asignar superficie real a microondas/procesador/molino de la escena (hoy la franja es
  solo visual); requiere decisión de dirección porque toca la escena generada.

### Parte 3 — Tests EditMode

`SuperficiesEditModeTests.cs` (existente en el árbol): microondas sobre mesa apoyado y por
encima en sorting, retiro de mesa desvincula, rotación mantiene apoyo, altura por
`FurnitureSO`, socket automático, plaza ocupada no ofrecida a comensales.
`KitchenContinuityEditModeTests.cs` (nuevo): ver §4.

---

## 7. Supuestos

- La escena `02_Restaurant.unity` está en la configuración canónica R15 y la cocina es 16x6.
- `cellSize = 1` y `kitchenBounds = (8,1,16,6)`; el grid se resuelve por las posiciones
  serializadas de los objetos, no por `GridManager` en modo edición.
- Los sprites de cocina están importados con PPU=16, Point y sin compresión (AGENTS regla 3).
- La franja de mesones es presentación: el dueño la verá en Play y en la captura 16; no
  modifica el guardado del restaurante.

## 8. Pendientes

- Regenerar/ajustar la escena con el generador para que los aparatos de encimera queden
  realmente sobre mesones persistidos (requiere turno de Unity y aprobación).
- Crear el `FurnitureSO` de `counter_kitchen_steel_cabinet` y las piezas de unión (§5).
- Calibrar `surfaceTopMargin` de mesas y mesones viendo la captura 16.

## 9. Archivos tocados por esta sesión

- `Assets/_Projet/Scripts/Building/KitchenFurniturePresentation.cs` (reglas y ajuste base)
- `Assets/_Projet/Scripts/Building/KitchenRunContinuity.cs` (nuevo)
- `Assets/_Projet/Scripts/Core/Editor/QASceneCaptureTool.cs` (toma 16)
- `Assets/_Projet/Scripts/Core/Editor/KitchenContinuityEditModeTests.cs` (nuevo)
- `Reports/L4_12/COCINA/COCINA_CONTINUA.md` (este informe)
- `Assets/_Projet/Documentation/AI_SESSION_LOG.md` (entrada de bitácora)
