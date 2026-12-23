# QA_CONSTRUCCION — Revisión estática del modo construcción (Villa del Chef)

**Fecha:** 2026-12-18  
**Agente:** opencode  
**Alcance:** `02_Restaurant.unity` / `BuildManager`, `BuildUI`, `GridManager`, `GridObject`, `KitchenLayoutPlan`, `DiningLayoutPlan` y soporte directo (mesas/sillas, superficies, input, guardado, pathfinding).  
**Método:** lectura estática de código C# y YAML de escena. **No se ejecutó Unity.** No se editó código ni assets; este informe es el único archivo escrito.  
**Fuera de alcance:** `05_Vicuna.unity` (bloqueada), arte en general, audio y misiones.

---

## 1. Resumen ejecutivo

| ID | Severidad | Hallazgo | Confirmado por código |
|---|---|---|---|
| F1 | `GRAVE` | Cancelar un movimiento de mesa/mesón deja los objetos apoyados desvinculados (`AwaitingSurface`) | Sí |
| F2 | `GRAVE` | Mover/vender/almacenar una superficie no reubica ni re-monta los aparatos que contenía | Sí |
| F3 | `GRAVE` | Textos del catálogo de construcción quedan por debajo del mínimo 14 pt exigido por R28.4 | Sí |
| F4 | `MENOR` | Colocar aparato de encimera falla en silencio si falta `EconomyManager`, sin aviso al jugador | Sí |
| F5 | `SOSPECHA` (`MENOR`) | `GridObject.TryRotate()` no valida pasillo ni navegación; hoy no tiene llamada en runtime | Parcial |
| F6 | `SOSPECHA` (`MENOR`) | El fantasma omite validación de pasillo/navegación/colisión para puertas (y pisos) | Parcial |
| F7 | `SOSPECHA` (`MENOR`) | Dos mesas del catálogo están desbloqueadas en nivel 1 | Parcial |

**Conclusión de lanzamiento:** no hay bloqueantes que impidan entrar en modo construcción ni colocar muebles. Antes de release móvil conviene corregir F1/F2 (pueden inutilizar estaciones de cocina de forma persistente) y F3 (incumple directiva tipográfica explícita).

---

## 2. Hallazgos confirmados

### F1 — `GRAVE` — Cancelar un movimiento rompe los objetos apoyados en la superficie

**Evidencia**
- `Assets/_Projet/Scripts/Building/BuildManager.cs:490`: `StartMovingObject()` llama a `DetachOccupantsBeforeRemoval(obj)` **antes** de saber si el jugador confirmará el movimiento.
- `Assets/_Projet/Scripts/Building/BuildManager.cs:869-895`: `CancelSelection()` solo reactiva (`873`), re-registra (`874`) y re-linka sillas (`877-884`) del mueble en movimiento; **no re-monta** los ocupantes desvinculados.
- `Assets/_Projet/Scripts/Building/KitchenWorkSurface.cs:54-58`: `DetachAll()` deja `SurfaceHost=null`, `SurfaceSlot=-1`, `AwaitingSurface=true`.
- `Assets/_Projet/Scripts/Building/GridObject.cs:273-280`: `ClearSocketSurface()` hace lo mismo para ocupantes de sockets.
- `Assets/_Projet/Scripts/Restaurant/FurnitureSocketHost.cs:706-733`: `DetachAllOccupants()` desvincula sin reposicionar ni re-montar.
- Consecuencia posterior: `Assets/_Projet/Scripts/Managers/RecipeManager.cs:283` y `Assets/_Projet/Scripts/Workers/WorkerController.cs:812` excluyen estaciones con `AwaitingSurface`, y `BuildManager.cs:1196` guarda esos aparatos con `surfaceSlot = -2`, que `RestoreFromSave` no re-monta (`BuildManager.cs:1359`).

**Cómo reproducirlo (estático)**
1. Abrir modo CONSTRUIR y pulsar/mantener sobre `kitchen_worktop` (16,5) con `station_microondas`/`station_molino` montados (`TouchInputManager.cs:664` o `:738` → `StartMovingObject`).
2. Pulsar `✕ CANCELAR` (`BuildUI.cs:489-492`).
3. El mesón vuelve a su sitio, pero los aparatos quedan `AwaitingSurface=true`; la IA y las recetas dejan de verlos. Tras guardar, persisten con `-2`.

**Impacto:** una acción cancelada —que debería ser inocua— inutiliza estaciones de cocina y se guarda así.

**Corrección propuesta:** diferir `DetachOccupantsBeforeRemoval()` hasta la confirmación (`TryPlaceObject` / `SellObject` / `StoreObject`), o capturar la lista `(ocupante, host, slot)` al iniciar el movimiento y restaurarla en `CancelSelection()`. Mientras tanto, serializar el `surfaceHostID/slot` original en lugar de `-2` cuando la cancelación ocurra.

---

### F2 — `GRAVE` — Mover/vender/almacenar una superficie abandona sus aparatos en la posición anterior

**Evidencia**
- Mismo `DetachOccupantsBeforeRemoval` en `BuildManager.cs:490` (mover), `:738` (vender) y `:790` (almacenar).
- `KitchenWorkSurface.DetachAll()` (`KitchenWorkSurface.cs:54-58`) no llama a `UpdateWorldPosition()`; los aparatos conservan el `transform` anterior.
- `GridObject.cs:141-145`: sin `SurfaceHost` ni `SocketSurfaceHost`, `UpdateWorldPosition()` los deja en la celda lógica antigua; `RegisterWithGrid()`/`UnregisterFromGrid()` retornan temprano cuando `AwaitingSurface` (`GridObject.cs:150,161`), por lo que no ocupan ni bloquean.
- `EnsureAllCountertopSupports()` solo se invoca al inicializar (`BuildManager.cs:164,177`) y `EnsureCountertopSupport()` en el restore diferido (`BuildManager.cs:1380`); **no hay re-mount tras mover/vender/almacenar**.
- `BuildManager.cs:1196` persiste `surfaceSlot=-2`; `RestoreFromSave` (`BuildManager.cs:1359`) salta el re-mount exactamente para ese valor.

**Cómo reproducirlo (estático)**
1. Modo CONSTRUIR → long press sobre el mesón (16,5) con microondas montado → mover a otra casilla libre → tap para confirmar (`TouchInputManager.cs:654`, `BuildManager.cs:581-698`).
2. El mesón se coloca en la nueva celda; el microondas sigue en la coordenada anterior y con `AwaitingSurface=true`.
3. Igual resultado con `💰 VENDER` (`BuildManager.cs:700-751`) o `📦 ALMACENAR` (`BuildManager.cs:753-828`).

**Impacto:** la cocina queda visual y funcionalmente rota: aparatos flotando sobre el hueco que dejó el mesón y estaciones descartadas por `RecipeManager`/workers. Los comentarios del código dicen que los ocupantes "sobreviven", pero sobreviven **fuera del sistema jugable**.

**Corrección propuesta:** tras confirmar el movimiento, re-montar los ocupantes en el host destino (mismo `slot` si la huella lo permite) o, si no hay sitio, añadirlos a `pendingFurnitureToPlace` y mostrar un aviso flotante; invocar `EnsureCountertopSupport()` para los que quedaron `AwaitingSurface`. Aplicar el mismo criterio a vender/almacenar.

---

### F3 — `GRAVE` — Tipografía del catálogo por debajo del mínimo R28.4 en móvil

**Evidencia**
- `Assets/_Projet/Scripts/UI/BuildUI.cs:337`: nombre del producto con `ApplyCozyStyle(nt, 11, ...)`.
- `Assets/_Projet/Scripts/UI/BuildUI.cs:356`, `:361`, `:366`: precio/estado con tamaño `12`.
- `Assets/_Projet/Scripts/UI/UIFontHelper.cs:55-62`: `ScaleFontSize()` devuelve `Mathf.Max(baseSize, Mathf.Max(floor, scaled))` con `floor = Mathf.Min(baseSize, minSize)`; es decir **nunca eleva** un `baseSize=11` hasta 14.
- `Assets/_Projet/Scripts/UI/UIFontHelper.cs:14,27`: escala por defecto `1.0`, por lo que en una partida normal el resultado es 11/12 pt.
- Regla `AGENTS.md` R28.4: "En móvil, los textos de menú, estado y misiones deben tener un tamaño mínimo de 14-16 pt".

**Cómo reproducirlo (estático)**
1. Abrir `CONSTRUIR` en un dispositivo con escala de texto por defecto.
2. Observar nombre y precio de cada tarjeta: 11 pt y 12 pt.

**Impacto:** incumplimiento directo de la directiva de legibilidad móvil; catálogo de construcción difícil de leer en pantalla pequeña.

**Corrección propuesta:** pasar `14`/`16` como tamaños base en `BuildUI.cs:337,356,361,366`, o corregir `ScaleFontSize` a `Mathf.Max(minSize, Mathf.Max(baseSize, scaled))` para que el piso 14 se aplique realmente.

---

### F4 — `MENOR` — Colocación de aparato de encimera sin `EconomyManager` falla en silencio

**Evidencia**
- `Assets/_Projet/Scripts/Building/BuildManager.cs:1485-1490`: rama `purchase` hace `if(level<unlockLevel || EconomyManager.Instance==null || !SpendCoins(...)) return false;`, sin `FloatingTextManager` ni log.
- El camino general sí avisa: `BuildManager.cs:619-624` (nivel) y `:630` (monedas).

**Cómo reproducirlo (estático)**
1. Seleccionar un aparato de encimera (p. ej. `station_microondas`) desde el catálogo sin un `EconomyManager` activo.
2. Tocar una superficie válida: no aparece el objeto y no hay feedback.

**Impacto:** confusión del jugador en escenarios donde el manager no está presente (bootstrap parcial); además la rama de ítems pendientes omite la comprobación de nivel (`BuildManager.cs:1485`, coherente con `:608-612`, pero conviene revisarlo).

**Corrección propuesta:** usar `HasCoins()` y mostrar el mismo aviso flotante que la ruta general; unificar validaciones de nivel/compra entre `TryPlaceObject` y `TryPlaceCountertop`.

---

## 3. SOSPECHAS (no verificadas en runtime)

### F5 — `SOSPECHA` / `MENOR` — `TryRotate()` no valida pasillo ni navegación
`Assets/_Projet/Scripts/Building/GridObject.cs:206-233` comprueba `IsAreaAvailable`, `IsAreaUnlocked` y zonas, pero **no** `BlocksRestrictedPassage` (`BuildManager.cs:353-367`) ni `ValidateNavigationSafety` (`BuildManager.cs:1914-2025`) ni `IsDiningDoorwayCell` (`:375-382`).  
No se encontró llamada en runtime: `Rotate()` (`GridObject.cs:201-204`) solo aparece referenciado en `BuildingTransactionsEditModeTests.cs:60,78`; `BuildManager.RotateSelection()` (`BuildManager.cs:514-522`) rota el **fantasma**, no el objeto. **Si** en el future se expone `TryRotate()` a la UI, podría girar un mueble 2×1 dentro del pasillo `y=2..4` o del vano `(13,5)`.  
*Corrección preventiva:* enrutar la rotación real por `BuildManager` y reutilizar la validación del fantasma.

### F6 — `SOSPECHA` / `MENOR` — Fantasma exime a puertas de las validaciones de ruta
`BuildManager.cs:551-570`: `isFloor` y `isDoor` saltan `blocksPassage`, `IsNavigationSafeForPlacement` y `GhostWouldVisuallyCollide`. Para pisos es correcto (no registran ocupación, `GridObject.cs:151-152,162-163`), pero no se verificó si algún `FurnitureSO` de puerta puede declarar `blocksWalkability=true` y caer en la cocina `y=2..4`.  
*Corrección preventiva:* mantener la exención solo para `Piso` y aplicar `BlocksRestrictedPassage` también a puertas, o documentar la excepción con una prueba.

### F7 — `SOSPECHA` / `MENOR` — Mesas desbloqueadas en nivel 1
`Assets/_Projet/Resources/Furniture/table_round.asset:57` y `table_terrace_wicker.asset:57` tienen `unlockLevel: 1`, mientras las canónicas elegantes sí están diferidas: `table_round_wood.asset:57` (2), `table_dining_white.asset:57` (3), `table_bistro_small.asset:57` (2). No se verificó si las dos primeras se consideran "elegantes" a efectos de R13.6; revisar su catalización antes de release.

---

## 4. Verificaciones positivas (sin hallazgo)

- **Pasillo central y puertas protegidos:** `BuildManager.cs:25-26,353-382`; límites de cocina `x=8,y=1,w=16,h=6` en `02_Restaurant.unity:14985-14989`; `IsKitchenCentralCorridorCell` (`BuildManager.cs:369-373`) cubre `y=2..4`; vano interior `(13,5..7)` y exterior `(14..17,15..17)` en `:375-382`.
- **Doble validación fantasma → colocación:** `BuildManager.cs:534-579` y `:591-600`; navegación temporal restaura el estado exacto de `isWalkable` (`:1926-1940`, `:2012-2022`).
- **Plano canónico de cocina:** `KitchenLayoutPlan.cs:46-71` respeta zonas R15 (cocción y=1, lavado/preparación/almacenamiento y=5, pasillo libre). `AisleProbe=(12,3)` en `:17`.
- **Comedor inicial humilde:** 4 mesas `table_wood` en `(11,9)`, `(19,9)`, `(11,12)`, `(19,12)` (`DiningLayoutPlan.cs:164-170`) y 16 sillas (`:179-204`); mesas premium con unlock 2/3 (ver F7).
- **Vinculación mesa/silla:** al colocar (`BuildManager.cs:666-674`), al cancelar (`:877-884`), al restaurar (`:1383-1390`); `Table.AutoDetectAdjacentChairs` respeta `Capacity`, `Chair.AutoDetectAdjacentTable` escanea vecinos.
- **Pisos interiores:** `Floor_Kitchen` y `Floor_Dining` con `m_SortingOrder: -30` (`02_Restaurant.unity:10208,32538`) y sin ocupación de grilla (`GridObject.cs:151-152,162-163`), coherente con R18.
- **Pathfinding multicelda:** `GridPathfinding.cs:28-100,213-245` resuelve huellas y perímetros; no se reporta falso "mesa inalcanzable".
- **Tarjetas del catálogo:** `BuildUI.furnitureCardPrefab` está a `{fileID: 0}` en `02_Restaurant.unity:24782`, por lo que se usa la rama construida por código (`BuildUI.cs:296-368`); no hay riesgo de iconos en blanco por ese campo.
- **Persistencia polimórfica:** `SaveManager.CurrentSave`/`MarkDirty` virtuales (R19) y mock de tests coherente; no se detectó escritura de datos de radio en `SaveData`.
- **No se ejecutó Unity**, por lo que nada de lo aquí marcado como `SOSPECHA` debe considerarse confirmado en runtime.
