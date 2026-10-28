# VILLA DEL CHEF — PLAN REAL DE INTEGRACIÓN UI EXTERIOR v2

## Alcance corregido
Este ZIP es **para interfaces FUERA del teléfono**. No reemplaza ni rediseña apps del teléfono: Radio Elqui, Chat Social, Tienda Online, Libro de Recetas, Perfil, etc. Los assets son elementos visuales individuales en PNG, no prefabs ya conectados.

## Menús objetivo
1. **Menú principal y selección de personaje:** fondo horizontal de madera/pergamino, controles grandes, retratos ya existentes del jugador, Nueva partida/Continuar/Opciones/Salir.
2. **HUD restaurante y comandas:** barras de monedas/XP/reloj, lista plegable con ScrollRect interior, tarjetas por pedido, paciencia visible, misión fijada condicional. Eliminar botón lateral redundante de Misiones si ya existe en el teléfono.
3. **Menús de estaciones culinarias:** parrilla, cocina, horno, batidora, juguera, microondas, tostadora, cafetera, marmita, procesador, prensa láctea, congelador, freidora y refrigerador sólo cuando existan en el proyecto. Cada estación debe mostrar recetas compatibles, ingredientes, progreso y acciones de cocinar/experimentar.
4. **Experimentación:** menú abierto desde estación, slots marcados al seleccionar, bloquear ingredientes incompatibles y dar explicaciones; tutorial de interacción.
5. **Construcción y decoración:** categorías, catálogo con scroll propio, vista previa de colocación, rotar/cancelar/comprar, datos reales del inventario y coste.
6. **Comerciantes NPC:** cabecera fija, retrato, horario real, diálogo, catálogo dentro de ScrollRect, precio y compra única; corregir textos/imágenes que pisan botones.
7. **Inventario y almacén del mundo:** menús que realmente se abren fuera del teléfono; NO duplicar accesos del teléfono. Categorías, cantidades, iconografía y estados vacíos.
8. **Diálogos y tutoriales del mundo:** burbujas con cola, diálogos ambientales, elecciones, notificaciones de tutorial sin tapar personaje ni comandas.
9. **Pausa y ajustes:** ventanas centradas; cuando teléfono esté abierto, la pausa del HUD debe ocultarse o colocarse correctamente detrás.
10. **Notificaciones y sistema Frenesí:** indicadores aparecen/desaparecen, barras de progreso, recompensas, urgencia, ayudas contextuales. El audio de activación/desactivación se implementa aparte; este ZIP no contiene sonidos.

## Principios obligatorios
- **Texto oscuro sobre fondos claros. NO letras blancas ni demasiado claras.** TMP en Unity; PNG sin texto incrustado.
- Coherencia cálida en pixel art, con colores y bordes compartidos.
- Cada sprite `_9slice` debe importarse como Sprite (2D and UI), Mesh Full Rect, filtro Point, compresión None, mipmaps desactivados. Configurar borde en sprite editor/importador.
- Los estados de botones son: normal, hover, presionado, deshabilitado. Vincular todos en Unity a Button Transition: SpriteSwap.
- No usar fondos de menú como overlays opacos del juego si ocultan al mundo. Para HUD, utilizar paneles transparentes PNG sobre la escena.
- UI móvil: Canvas Scaler Scale With Screen Size + referencias por orientación, Safe Area, áreas táctiles amplias y ScrollRect por catálogo.
- No estirar íconos, burbujas con cola, retratos ni sprites de pixel art salvo a escalas enteras; las ventanas sí permiten 9-slice.
- Mantener data bindings y controladores reales. No reemplazar scripts funcionales a ciegas.

## Fases de implementación
**P0 — Audit & Map.** Inventariar Canvas, prefabs y clases antes de editar. Identificar qué se monta en bootstrap vs escena, controlar orden de Canvas/SortOrder. Capturar pantallas originales.

**P1 — Theme.** Crear carpeta Assets/_Projet/Art/UI/MenusExternos, importar PNG y preparar 9-slice. Crear fábrica de componentes/prefabs reutilizables (Button, Header, Panel, ScrollCard, Tooltip, Modal) usando scripts actuales.

**P2 — HUD y comandas.** Fijar cabecera con monedas/XP/horario; cola con un ScrollRect interno; visual de pedidos completados/urgentes; que nunca se oculte la interacción. Ocultar misión fijada si no hay una elegida; no duplicar botón de Misiones.

**P3 — Cocina y experimentación.** Reutilizar lógica de RecipeSO/inventario, mostrar métodos y acciones por estación. Ingredientes incompatibles deshabilitados con explicación. Validar eventos y tutoriales.

**P4 — Comerciantes/Construcción/Inventario.** Encabezado fijo, grillas adaptativas, scroll solo en área de elementos, botones claros, diálogo con NPC y precios CLP obtenidos del sistema de economía; no escribir precios fijos en sprites.

**P5 — Menú Principal/Pausa/Ajustes/Diálogos.** Ajustar navegación y superposición de UI con teléfono; crear burbujas sobre NPC sin tapar pedidos; centralizar animación y eventos de Frenesí.

**P6 — QA.** Probar Windows 1920x1080/1366x768 y Android 1080x1920/720x1600. Verificar SafeArea, controles táctiles, textos legibles, scroll, datos guardados, compras sin duplicar, 100 servicios, snapshots de antes/después.

## Mapeo de recursos
- `01_Fondos`: escenas de menús completos; no usar el de teléfono.
- `02_Botones_9Slice`: Button SpriteSwap por acción. Añadir etiqueta TextMeshPro con color #32261D.
- `03_Ventanas_Paneles_9Slice`: ventanas modales, tarjetas, cabeceras y layouts.
- `04_HUD_Comandas`: overlay restaurante, paciencia, temporizadores, moneda y progreso.
- `05_Cocina_Experimentos`: slots, cabeceras por estación y feedback culinario.
- `06_Construccion_Tiendas`: grid de construcción y catálogo de comerciantes.
- `07_Dialogos_Tutorial`: bocadillos y mensajes contextuales.
- `08_Iconos_Acciones`: iconografía funcional transparente (no son apps de teléfono).
- `09_Decoracion_Estados`: insignias, separadores y notificaciones.

## Resultado y límites
Son PNG modulares listos para importar, **no una implementación ya conectada al motor**. Los previews son composiciones conceptuales. Al integrar, mantener texto y precio dinámicos y reutilizar sistemas actuales, sin crear gameplay nuevo. No hay sonidos ni animaciones ensambladas. Si el sistema requiere Android vertical, reorganizar el layout, no deformar el sprite de PC.
