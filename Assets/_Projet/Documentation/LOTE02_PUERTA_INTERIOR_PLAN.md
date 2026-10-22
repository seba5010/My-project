# LOTE 02 — puerta interior de Villa del Chef

## Auditoría del Git (rama predeterminada, 2026-10-22)

Se reutilizan **sin retocar** los 8 PNG existentes en `Assets/_Projet/Art/Construction/Doors/`:

| Estilo | Cerrada | Abierta | Resultado |
| --- | --- | --- | --- |
| Roble (nivel 1) | `door_kitchen_closed.png` | `door_kitchen_open.png` | Reutilizar |
| Bistró menta | `door_kitchen_bistro_closed.png` | `door_kitchen_bistro_open.png` | Reutilizar |
| Taberna rústica | `door_kitchen_rustic_closed.png` | `door_kitchen_rustic_open.png` | Reutilizar |
| Acero industrial | `door_kitchen_steel_closed.png` | `door_kitchen_steel_open.png` | Reutilizar |

Cada PNG ya mide **32×64 píxeles RGBA**; la importación original usa **16 Pixels Per Unit, Filter Point, sin compresión**. No se cambian GUIDs ni `.meta`, tampoco sprites de buena calidad ni niveles de desbloqueo.

## Problema comprobado por lectura del código

En `RestaurantSceneSetupEditor.cs`:
- Muro izquierdo x8..11, y6, altura 1.
- `Door_Kitchen` en **(12, 6)** con `DoorController`, dos sprites y trigger.
- **Hueco lateral sin muro** en **(13,6) y (14,6)**.
- `counter_delivery` en **(15..17, 6)**.
- Muro derecho x18..23, y6.

Hay riesgo de saltarse visualmente la puerta por el hueco 13..14; además, `GridManager.RegisterWallObstacles()` solo marca el perímetro exterior y no todas las paredes internas. Este paquete añade un segmento de pared de 2×1 y un sincronizador de celdas que responde a los colliders reales de las paredes. **No cambia el diseño del comedor o de la cocina y no reorganiza muebles.**

## Plano de colocación propuesto (solo inicial)

| Objeto | x inicio | y inicio | huella en celdas | Colisión |
| --- | ---: | ---: | --- | --- |
| Muro izquierdo | 8 | 6 | 4×1 | sólido |
| Puerta de vaivén | 12 | 6 | vano 1×1, sprite 1×2 | trigger, transitable |
| **Muro central nuevo** | 13 | 6 | 2×1 | sólido |
| Mostrador pase | 15 | 6 | 3×1 | `GridObject` actual; conservar |
| Muro derecho | 18 | 6 | 6×1 | sólido |

**Cálculo:** `GridToWorld(new Vector2Int(13, 6), 2, 1)` con `gridOrigin=(-16,-12)`, `cellSize=1` da **mundo (-2, -5.5)**. La puerta en `(12,6)` se centra en **(-3.5,-5.5)** y el arte se eleva 0.5 unidades (**(-3.5,-5.0)**). Confirmar origen/escala real en Inspector; estos valores corresponden a los parámetros del repositorio.

## Integración sin pisar elementos buenos

1. **Crear copia o commit** del proyecto antes de importar.
2. Arrastrar solamente los scripts nuevos `KitchenPartitionGridSync.cs` y `Lote02PuertaInteriorEditor.cs` a las carpetas indicadas. Los 8 PNG del ZIP son copias **idénticas** a los que ya están en el Git, de modo que **no es necesario sobrescribirlos**.
3. Abrir `Assets/_Projet/Scenes/02_Restaurant.unity`, ejecutar menú **Villa del Chef > Lote 02 > 1 - Diagnosticar puerta interior**.
4. Revisar que `(13..14,6)` no tenga mobiliario. Ejecutar **2 - Reparar vano en escena abierta**, confirmar y guardar escena.
5. Ejecutar Play Mode para comprobar que el `DoorController` cambia sprite y suena al acercarse, el jugador no cruza la pared y puede pasar por la puerta; comprobar también IA y rutas de trabajadores. Debe permanecer libre la trayectoria desde puerta al mesón de entrega.
6. Al generar la escena desde cero con `RestaurantSceneSetupEditor.cs`, **integrar la pared central (x13..14,y6) en la rutina generadora**, y el componente de sincronización en `Door_Kitchen`; si no, una regeneración de escena podría eliminar el ajuste manual. No sobrescribir este gran archivo automáticamente sin revisar modificaciones recientes.
7. La edición libre de muros/terrenos del jugador debe integrarse con su sistema actual de construcción. La herramienta de este lote aplica solo a la **escena inicial**, nunca al cargar partidas guardadas.

## Reglas de colliders

- La puerta **no bloquea físicamente** el paso: su `BoxCollider2D` se usa como `isTrigger=true`, con `DoorController` y Rigidbody2D cinemático.
- Las paredes colindantes tienen `isTrigger=false`, colisión física y celdas marcadas como no transitables mediante el nuevo componente.
- Muebles, estaciones de cocina, sillas y aparatos conservan sus propios colliders y `GridObject` sin reconstrucción ni copias.
- No crear barreras invisibles que impidan usar la puerta, ni obstruir el mostrador de pase x15..17.

## QA (validación pendiente en Unity)

- [ ] La escena carga sin errores de compilación.
- [ ] La puerta solo aparece en la división cocina/comedor; no hay puerta exterior adicional.
- [ ] El jugador cruza por (12,6), activa sprites abiertos/cerrados y sonidos.
- [ ] Intentar cruzar por (13,6) o (14,6) falla por pared física y pathfinding.
- [ ] No hay huecos laterales ni solapes de muebles con los muros añadidos.
- [ ] El pase x15..17 permanece operativo.
- [ ] El personaje puede llegar a fregadero, cocina, parrilla y mesa de servicio.
- [ ] El botón Construir sigue funcionando y el layout personalizado del jugador se guarda sin resetear.
- [ ] Al ampliar/modificar muros no quedan celdas marcadas obsoletas.
- [ ] Cerrar, continuar partida y restaurar guardado antiguo no cambia el mobiliario.

**Nota:** código y arte se auditaron de forma estática. No se ejecutó Unity ni se afirma que los tests de Play Mode estén aprobados.


## Actualizacion: referencia de restaurante completo y mesas/sillas

El ZIP incluye ahora `REFERENCIAS_VISUALES/01_Referencia_Aprobada_Restaurante_Completo.png`,
`02_Referencia_Cocina_Puerta_Interior.png` y la panoramica original del propietario.
Leer primero `PLAN_DISTRIBUCION_REFERENCIAS_Y_MOBILIARIO.md`.

**Regla del nuevo diseño inicial:** las mesas y sillas de clientes van sobre suelo de
madera en comedor (y7..15), NO sobre el damero de cocina (y1..6). No confundir
mesones de preparacion con mesas de comensales. Las variantes artisticas del Lote
01 pueden integrarse por separado; ninguna imagen de referencia sustituye PNGs
individuales ni respalda crear catalogo completo en nivel 1.

Menu de auditoria nueva (solo lectura):
`Villa del Chef > Lote 02 > 3 - Auditar distribucion inicial`.
