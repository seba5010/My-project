# VILLA DEL CHEF — LOTE 04: carritos y estanterías

## 1. Inventario auditado en Git
Repositorio: `https://github.com/seba5010/My-project` (rama predeterminada, consultada el 22-10-2026).

**YA EXISTEN Y DEBEN REUTILIZARSE SIN RECREAR** (no se duplican ni sobrescriben en este ZIP):

- `Assets/_Projet/Art/Furniture/Kitchen/Stations/rack_pots_pans.png` + `_back.png` + `_side.png`: colgador de ollas, 3 vistas; es un objeto de pared, no una estantería de suelo.
- `Assets/_Projet/Art/Furniture/Kitchen/Stations/shelf_kitchen_spices.png` + `_back.png` + `_side.png`: estante de especias, 3 vistas.
- `Assets/_Projet/Art/Furniture/Kitchen/Shelves/wall_rack_pots.png`: colgador de pared ya detallado.
- `Assets/_Projet/Art/Furniture/Kitchen/Shelves/wall_shelf_spices.png`: estantería mural de condimentos ya detallada.
- `Assets/_Projet/Art/Furniture/Kitchen/Stations/station_refrigerator_tall.png` (y direcciones): refrigerador en buen estado, conservar.
- `Assets/_Projet/Art/Environment/Decorations/decor_carrito_feria_elqui.png`: carrito **exterior de feria**, NO debe actuar como carrito interior de servicio.
- `Assets/_Projet/Art/Furniture/Kitchen/Counters/counter_kitchen_steel_cabinet.png` y `counter_kitchen_steel_drawers.png`: no reconstruirlos.
- `Assets/_Projet/Resources/Furniture/kitchen_spice_shelf.asset`: FurnitureSO ya configurado para especias; conservar ID y enlaces.

**NUEVOS Y OPCIONALES** (el usuario decide si usarlos):

1. `cart_service_wood_front.png`, `_back.png`, `_side.png` — mismo carrito móvil, tres archivos, una sola vista por PNG. Es decorativo; los platos ilustrados no corresponden a pedidos ni recetas reales.
2. `shelf_pantry_wood_front.png`, `_back.png`, `_side.png` — misma despensa rústica, tres archivos, una sola vista por PNG. Los ingredientes ilustrados no cuentan como inventario.

**No generar 10 muebles artificialmente**: seis imágenes nuevas son suficientes porque el Git ya tiene estantes y soportes aprovechables. Los 6 archivos nuevos son 256×256 RGBA con alfa recortado, sin franja blanca. Las vistas laterales izquierdas se resuelven por `FurnitureSO.GetDirectionalSprite(270, out flipX)` al no asignarse spriteSideLeft.

## 2. Contrato de Unity

- Ruta de importación de los seis PNG: `Assets/_Projet/Art/Furniture/Kitchen/Lote04/`.
- Importar desde `Villa del Chef > Lote 04 > 1 - Configurar 6 PNG nuevos`: Sprite (2D), Point, PPU=128, pivot=(0.5,0.06), sin compresión, sin mipmaps, alfa.
- **Paso optativo** `2 - Crear 2 FurnitureSO opcionales (sin colocarlos)`: se crean solo los IDs NUEVOS `cart_service_wood_l04` y `shelf_pantry_wood_l04`, usando `FurnitureCategory.Decoracion` y huella inicial 2×1. No se modifican los FurnitureSO existentes, la economía real ni escenas. Los precios y desbloqueos propuestos (nivel 2, $95; nivel 3, $120) son una configuración de partida para revisar antes de aprobar.
- No instanciar ambos como estaciones de cocción ni conectarlos sin diseño a `KitchenWorkSurface`, `DeliveryCounter`, recetas o inventarios.
- El carrito puede decorar cocina/comedor; la estantería, solo cocina (y expansiones marcadas Kitchen). El jugador puede rotarlos y moverlos mediante las reglas actuales de Construir si la zona, terreno y colisiones lo permiten.
- Mantener identidades y sprites ya definidos para `counter_delivery`, `kitchen_worktop`, `kitchen_spice_shelf` y estaciones V4.

## 3. Guía de coordenadas (grilla real, NO pixeles de captura)

`GridManager`: `gridWidth=32`, `gridHeight=24`, `cellSize=1f`, `gridOrigin=(-16,-12)` **por código**. Comprobar valores serializados en Inspector antes de trasladar cualquier mueble. Cocina inicial `RectInt(8,1,16,6)` => x=8..23, y=1..6. Comedor `RectInt(8,7,16,9)` => x=8..23, y=7..15.

**Referencias iniciales que NUNCA debe bloquear el nuevo mobiliario:**

- Puerta interior: (12,6), paso frente a ella (12,5), (12,7). Mantener hueco y `DoorController` trigger.
- Divisor izquierdo: x8..11, y6; muro corrector x13..14, y6; mostrador `counter_delivery` x15..17, y6; divisor derecho x18..23, y6. Antes de usar, resolver conflicto histórico `KitchenLayoutPlan` (14,6) vs `RestaurantSceneSetupEditor` (15,6).
- Zonas de trabajo del plano canónico original: estaciones en y1; preparación en (13,4), (17,4), amasado (20,4); corredor central, y3/y5, acceso x12.

**Opciones de colocación SOLO SI ESTÁN LIBRES** en una nueva partida, no se aplican desde el ZIP:

| Mueble nuevo | Ancla de ejemplo | Huella | Condiciones |
|---|---|---|---|
| Estantería de despensa | (8,4) | x8..9,y4 | Validar `GridManager.IsAreaAvailable`, límites Kitchen, separación real frente al frigorífico, un pasillo libre y distancia a puerta. |
| Carrito de servicio | (22,4) | x22..23,y4 | Validar `IsAreaAvailable` y que no choque con mesa de amasado x20..21, muros ni interacciones. Alternativa: no colocarlo hasta la primera expansión. |

Las coordenadas son **sugerencias de prueba**, nunca un parche automático ni un requerimiento de nivel 1. Los objetos están dibujados altos y pueden sobresalir visualmente de su huella: verificar render sorting, collider y camino NPC. Mantener como mínimo 1 celda de tránsito libre donde el sistema de movimiento lo requiera; idealmente corredor de 2 celdas cuando haya trabajadores. No usar coordenadas rígidas después de que el jugador cambie muros/pisos o expanda el restaurante.

## 4. Orden seguro de ejecución para la IA

1. Hacer copia de seguridad y crear una rama; comprobar estado de Git y no reescribir archivos con cambios posteriores al ZIP.
2. Descomprimir sobre una **copia** del proyecto. No eliminar ni sustituir `Assets/` completo. No importar los PNG de `REFERENCIAS_VISUALES/` como muebles.
3. Usar menú Lote 04 opción 1 para importar seis imágenes individuales.
4. Inspeccionar escala visual real frente al personaje (el sprite debe parecer 1–2 casillas de ancho; evitar tamaño gigante). Ajustar PPU solo si está técnicamente justificado en todas las vistas.
5. Usar opción 2 solo con autorización del diseñador para registrar dos FurnitureSO en el catálogo; no se instancian al pulsar.
6. Verificar colisiones: jamás superponer huellas `GridObject`, estantería con puerta, ni carrito con estaciones. Verificar superficie de trabajo de aparatos ya existentes y su `SurfaceHost` antes de moverla.
7. Auditar (opción 3 solo Play Mode), corregir reportes **manualmente** y repetir. Validar movimiento del chef, ayudantes y NPC con pathfinding y colisiones 2D.
8. Probar nueva partida, mover/rotar los dos muebles mediante Construir, expandir, guardar/reiniciar/reabrir; verificar que siguen donde los dejó el jugador.
9. No alterar partidas anteriores ni mover muebles en carga. No anunciar pruebas PASS sin evidencia del Editor/Play Mode. Documentar compilación y capturas de antes/después.

## 5. Criterios de rechazo y QA

- Cualquier PNG contiene 2+ muebles independientes o varios ángulos en la misma imagen.
- Halo o línea blanca alrededor del contorno. Alfa de borde no transparente.
- Sprite de proporciones diferentes respecto a otras vistas del mismo mueble.
- Sustituye muebles ya detallados en Git (estantería mural, refrigerador, puerta, mesón).
- Ubicación fija que bloquea puertas, estaciones, pasillos o la expansión posterior.
- Crea inventario ficticio por alimentos dibujados en un sprite decorativo.
- Cambia guardados existentes, IDs históricos, recetas, clientes, tiempo, UI o economía sin solicitud expresa.

## Estado honesto
- 6 PNG individuales nuevos: creados, separados y revisados con PIL (256×256, bordes RGBA transparentes).
- Código de editor: redactado, **no compilado en Unity**.
- Integración con la escena y el sistema de tienda: **no ejecutada**. Los dos FurnitureSO son opcionales y el comando solo prepara los datos.
- Lotes 5 y 6: **pendientes**.
