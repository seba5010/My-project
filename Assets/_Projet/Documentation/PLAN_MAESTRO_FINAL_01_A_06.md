# VILLA DEL CHEF — PLAN MAESTRO FINAL, LOTES 01–06

**Proyecto:** https://github.com/seba5010/My-project  
**Objetivo:** mejorar solamente lo que falta en el restaurante de Vicuña, conservar assets originales correctos, mantener jugabilidad y libre construcción.  
**Estado:** paquete de assets y herramientas **preparado para integrar, no validado dentro de Unity**. Ninguna modificación fue enviada al repositorio.

## 0. Jerarquía de decisiones

1. El Git local actualizado de Villa del Chef y la escena real son la fuente principal de verdad para geometría, colisiones, jerarquías, fondos y desbloqueos.
2. La captura original del usuario muestra el estado a corregir; `REFERENCIAS_VISUALES/01_Referencia_Aprobada_Restaurante_Completo.png` es **guía de composición**, no un plano de coordenadas exactas ni un sprite.
3. Los PNG dentro de `Assets/_Projet/Art/.../Lote*` son sprites individuales para probar. Los sprites originales de la puerta ya existen en Git; **no sobrescribir `.meta`/GUID existentes**.
4. Solo crear/completar lo que hace falta. No recrear buenos assets, no poner mesas ni sillas de clientes en la cocina, no fusionar sillas con mesas ni equipos con sus soportes.
5. La distribución predeterminada SOLO se construye al iniciar una **partida nueva**. El jugador debe poder mover, ampliar, rotar, cambiar pisos y paredes en modo Construir según desbloqueos y reglas del proyecto. No reordenar partidas antiguas automáticamente.
6. **No** ejecutar scripts de Editor sin primero compilar en copia del proyecto y revisar la escena. Los scripts opcionales de los lotes anteriores se conservan; cada uno requiere QA propio.

## 1. Auditoría de assets existentes — conservados

Conservar del Git los assets profesionales de cocina y de comida que ya existen, entre ellos:

- `Assets/_Projet/Art/Kitchen/BasicPack/chef_knife.png`
- `Assets/_Projet/Art/Kitchen/BasicPack/cutting_board.png`
- `Assets/_Projet/Art/Kitchen/BasicPack/dish_rack.png`
- `Assets/_Projet/Art/Kitchen/BasicPack/ingredient_containers.png`
- `Assets/_Projet/Art/Kitchen/BasicPack/kitchen_scale.png`
- `Assets/_Projet/Art/Kitchen/BasicPack/waste_bin.png`
- `Assets/_Projet/Art/Furniture/Kitchen/Shelves/wall_rack_pots.png`
- `Assets/_Projet/Art/Furniture/Kitchen/Shelves/wall_shelf_spices.png`
- `Assets/_Projet/Art/Furniture/Kitchen/Stations/station_prep_table_steel.png`
- `Assets/_Projet/Art/Furniture/Kitchen/Stations/counter_service_steel.png`
- `Assets/_Projet/Art/Furniture/Plants/plant_rosas_rosadas.png`, `plant_potted.png`, `plant_monstera.png`, etc.

No duplicarlos en la escena ni importarlos otra vez desde el ZIP. Se referencian para comparar estilo y completar el espacio de trabajo.

## 2. Inventario de lotes recibidos

| Lote | Entregado | PNG | Qué hacer |
|---|---|---:|---|
| 01 | Mesas con mantel, sillas de madera y tapizadas | 10 | Solo en comedor; conservar SO de mesas y sillas; vistas pendientes usar las existentes |
| 02 | Puertas: madera, bistró, rústica, acero (cerrada/abierta) | 8 | **Reutilización original del Git**; comprobar `DoorController` y colliders |
| 03 | Mostrador de despacho, 3 orientaciones | 3 | Skin opcional de `counter_delivery`, sin duplicar la estación |
| 04 | Carrito de servicio y estantería de despensa | 6 | Opcionales; no instanciar dentro del pasillo por defecto |
| 05 | Farol, pizarra, cuadro Torre Bauer, reloj, lámpara colgante | 5 | Decoración sobre pared o colgada, sin collider sólido |
| **06** | **Porta-comandas, cubiertero, servilletero e indicador de pedidos** | **4** | **Nuevos**, uno por PNG, opcionales y sin collider sólido |
| TOTAL | | **36** | De ellos 8 pertenecen al Git y se conservan tal cual |

**Lote 06** — archivos nuevos: `porta_comandas_pared.png`, `organizador_cubiertos_meson.png`, `dispensador_servilletas.png`, `indicador_pedidos_muro.png`. Cada uno tiene **128×128 RGBA**, fondo transparente de verdad (no negro), sin halo blanco y una sola vista de un solo objeto. Son decoración visual sin lógica automática de órdenes o animación. Para vincular luces del indicador a órdenes reales debe adaptarse al sistema existente de pedidos sin crear estados paralelos.

## 3. Grid: límites y equivalencia con mundo

Constantes *declaradas en el Git al revisar* `GridManager.cs` (la escena serializada puede sobrescribirlas):

```
gridWidth = 32, gridHeight = 24, cellSize = 1f
gridOrigin = (-16,-12)
kitchenBounds = RectInt(8,1,16,6) -> x=8..23, y=1..6
diningBounds  = RectInt(8,7,16,9) -> x=8..23, y=7..15
mundo(x,y) = gridOrigin + ((x+0.5)*cellSize,(y+0.5)*cellSize)
```

No sumar offsets si usas `GridManager.GridToWorld`. Verificar `Transform.position`, origen/pivote del sprite, tamaño en celdas, rotación, colliders y *sorting* en escena. Las propuestas son **referencias, no instrucciones ciegas**.

## 4. División comedor/cocina (partida NUEVA)

- Pared divisoria horizontal y6, segmento izquierdo x8..11.
- **Puerta interior en (12,6), paso libre**, `DoorController` con `BoxCollider2D` **trigger**, y accesos frente y detrás despejados. Solo puede haber un `Door_Kitchen` funcional.
- Reforzar divisoria x13..14, y6 con pared real y celdas bloqueadas.
- Mostrador único `counter_delivery`: huella x15..17, y6, **origen (15,6)** si el inspector confirma 3×1. Muro derecho x18..23, y6.
- **INCONSISTENCIA REAL DETECTADA:** `KitchenLayoutPlan.cs` propone `counter_delivery` en `(14,6)`, mientras que `RestaurantSceneSetupEditor.cs` lo crea en `(15,6)`. Antigravity debe corregir ambos a **una única fuente de verdad**, sin migración no solicitada de partidas guardadas.
- Verificar que el muro x13..14 no invada el collider/trigger de puerta y que puerta+mostrador no solapen entre sí.
- Conservar los colliders sólidos de paredes; no poner un collider sólido en el vano de paso. Revisar nav/grilla cuando el usuario edite paredes y expansiones.

## 5. Distribución inicial: nunca aglomerar

### Comedor (x8..23,y7..15)

Conservar de `BuildManager.cs` solamente las cuatro mesas iniciales en orígenes:

| Mesa | Origen 2×2 | Silla izq. (1×1) | Silla der. (1×1) |
|---|---|---|---|
| 1 | (10,8) | (9,8) | (12,8) |
| 2 | (18,8) | (17,8) | (20,8) |
| 3 | (10,12) | (9,12) | (12,12) |
| 4 | (18,12) | (17,12) | (20,12) |

Prohibido colocar mesas o sillas de clientes en la cocina. Revisar que cada conjunto tenga su huella registrada y que los clientes puedan llegar a sus asientos. El mantel está integrado visualmente en el sprite de la mesa (si se usa variante con mantel). La planta del centro de mesa debe ser un elemento decorativo, no asiento ni nueva entidad funcional.

### Cocina (x8..23,y1..6)

- En el fondo, reutilizar refrigerador, fregadero, cocina, horno, parrilla y equipos iniciales ya contemplados en `KitchenLayoutPlan` (siempre validar dimensiones reales antes de generar).
- Mesones de trabajo existentes: slots `(13,4)`, `(17,4)`; amasado `(20,4)` según el plano base. Mantener filas de paso en y3/y5 donde las huellas lo permitan, sin imponer x fijo para todas las ampliaciones.
- No instanciar todos los electrodomésticos, carritos, estanterías y accesorios opcionales al nivel 1. No crear otros mesones de cocina por parecerse a las mesas del comedor.
- Evaluar ocupación de casilla rectangulares con: `GridWidth`, `GridDepth` + rotación; usar `GridManager.IsAreaAvailable`, comprobar zonas y expansión.
- Dejar acceso libre de al menos una casilla jugable real para NPC/chef (sujeto al tamaño del collider y a pruebas de pathfinding); preferir 2 casillas cuando el área lo permita. Nunca garantizar tránsito solo porque el sprite no se superpone: revisar collider y navegación.

### Lote 06: decoraciones montadas *sin ocupar casillas*

| Accesorio | Superficie / ancla recomendada | Celda visual de referencia | Reglas |
|---|---|---|---|
| Porta-comandas | Pared divisoria *lado cocina*, segmento derecho | Cerca de (18,6) | Visual hijo de pared, no `GridObject`, no `BoxCollider2D` sólido |
| Indicador de pedidos | Pared divisoria del lado cocina | Cerca de (20,6) | Solo decorativo, no temporizador paralelo |
| Organizador de cubiertos | Sobre superficie `kitchen_worktop` ya existente | Mesa de apoyo próxima a (17,4) | Como hijo visual de la superficie, un solo accesorio por ancla libre; respetar ranuras existentes |
| Dispensador de servilletas | Encima del mostrador real `counter_delivery` | (15,6) *ancla sobre el mueble* | No agregar entidad con huella 1×1 encima del mostrador; no tapar platos/pedidos |

Las posiciones *indican dónde examinar*, NO activan instanciación. Si alguna ancla real está ocupada, dejar accesorio guardado como prefab opcional sin ponerlo; jamás superponerlo a una estación funcional. Si la geometría visual no coincide, preferir una ubicación distinta validada.

## 6. QA obligatoria

1. Crear backup/rama; leer `ProjectSettings/ProjectVersion.txt`, abrir la escena real y revisar errores existentes antes de copiar scripts.
2. Copiar solo archivos nuevos del ZIP. Comparar conflictos sin sobrescribir archivos ya modificados en el Git local. Especialmente `.meta` existentes y piezas con mismo nombre.
3. `Assets/_Projet/Editor/Lote06AccesoriosImporter.cs` es **Editor-only**. Menú: `Villa del Chef > Lote 06 > 1. Preparar sprites sin colisiones`, luego opción 2 para prefabs visuales y opción 3 para revisión estática. Nada se coloca automáticamente.
4. Probar PNG en fondo madera, cocina ajedrezada, noche y día: no halo blanco, no estiramientos/temblores, no blur (Filter Mode Point, compresión sin pérdida, PPU=128 para lote 06).
5. Verificar distancia entre mesas/sillas/estaciones, superposición AABB, sort order, contornos y ubicación del pivote.
6. Probar acceso desde comedor a cocina y regreso, entrega de plato, inicio de preparación, movimiento por y3/y5, salida de clientes, ciclo día/noche y HUD sin oscurecimiento.
7. Guardar, cerrar y reabrir; **no** reinstanciar muebles opcionales ni resetear la decoración elegida por el jugador. Comprobar expansión de muros/pisos y re-validar zonas/caminabilidad.
8. Confirmar compilación sin nuevos errores; correr pruebas Edit Mode / Play Mode cuando el entorno las permita. No marcar PASS sin evidencia.

## 7. Entregables que debe producir Antigravity

- Informe por archivo: reutilizado, nuevo, mejorado, excluido y motivo.
- Backup de escena con fecha, diffs mínimos y plan de reversión.
- Capturas comparables antes/después y en juego con personaje; QA de colliders, orden visual, horas y rutas NPC.
- Lista concreta de bugs restantes con severidad y archivo, nunca asegurar que el juego está listo para 1.0 sin verificación real.

## 8. Integración con otras mejoras

La cola de comandas del restaurante, narrativa de los clientes, tiempo de espera decreciente y teléfono ya son sistemas que existen o se desarrollan por separado. Los accesorios del lote 06 **NO** introducen duplicados. Si quieres asociar visualmente el porta-comandas o semáforo, enlazar eventos del servicio actual de pedidos mediante un adaptador, sin nueva fuente de verdad ni spawns adicionales. Primero terminar organización visual/colisiones y QA; después activar efectos cosméticos si están justificados.
