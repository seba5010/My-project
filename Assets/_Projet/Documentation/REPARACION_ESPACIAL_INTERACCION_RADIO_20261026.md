# Reparación espacial, interacción y Radio Elqui — 2026-10-26

## Defectos registrados

1. La caja de recetas aparecía desde el inicio. Causa: `RecipeDiscoveryWorldBootstrap` creaba el escondite sin condición de misión. Criterio: ocultar sprite y collider hasta aceptar `quest_elena_01`.
2. La feria estaba comprimida en una sola fila. Causa: siete `VendorBuilding` compartían `y = 20` y separaciones mínimas. Criterio: dos hileras legibles, elevadas y con pasillos entre puestos.
3. `CONSTRUIR` y `ALMACÉN` podían no abrir el panel. Causa: dependencia de referencias serializadas antiguas y de un evento emitido mientras `BuildUI` estaba inactivo. Criterio: referencias persistentes y apertura directa segura del panel/filtro.
4. Colliders de puestos, props, edificios y módulos de cocina cubrían el sprite completo o usaban cajas fijas sobredimensionadas. Criterio: collider físico limitado a la huella inferior visible.
5. Las líneas del asfalto horizontal estaban giradas. Causa: Gabriela Mistral, Chacabuco e Infante reutilizaban el sprite vertical sin rotación. Criterio: rotación de 90° sólo en ejes este-oeste.
6. Fachadas y tiendas heredadas invadían el corredor de la feria. Criterio: desplazar la hilera edificada al fondo, sin alterar sprites patrimoniales.
7. La cocina mostraba aglomeración visual. Causa: `Prop_PantryShelf` ocupaba exactamente la posición del molino y el carrito invadía el mostrador. Criterio: eliminar el duplicado decorativo, desplazar/reducir el carrito y conservar libres las filas `y = 2..4`.
8. Había parcelas iniciales dentro de la lectura visual del restaurante. Causa: la escena conservaba parcelas antiguas `CropPlot_3_*`. Criterio: todas las parcelas iniciales en la franja exterior `y = 17`.
9. El letrero `HUERTO` se superponía a una parcela. Criterio: mantener separación visual y de interacción respecto de los cultivos.
10. Radio Elqui podía parecer silenciosa. Causa: descarga completa antes de reproducir, salida sujeta a pausa global y ausencia de feedback cuando no había pista seleccionada. Criterio: audio 2D en streaming, audible con pausa, filtrar pistas no reproducibles y mostrar instrucciones/errores claros.
11. Los botones del teléfono tenían bajo contraste y tipografía pequeña. Criterio: mínimo 16–17 pt en controles musicales y contraste automático oscuro/claro según fondo.
12. Aparecían NPCs aislados e inmóviles junto a bancos, y podían duplicar visualmente al protagonista o al ayudante. Causa: `SitOnBench` utilizaba una animación de pie y el selector ambiental no reservaba identidades activas. Criterio: no generar una falsa pose sentada, excluir comerciantes y evitar las identidades actuales del jugador y ayudante.

## Alcance y protección

- No se modificó ningún PNG ni `.meta` gastronómico o patrimonial.
- La reparación actúa sobre scripts, datos de posición, componentes UI y la escena serializada.
- `02_Restaurant_Plaza.unity` se sincroniza desde la escena funcional después de validar.

## Validación requerida

- Compilación Unity sin errores.
- Validador `SceneSpatialInteractionRepairEditor`: siete puestos, dos hileras, botones vinculados, cultivos fuera de cocina/comedor y ausencia del prop duplicado.
- Pruebas canónicas de cocina/misiones, UI del teléfono y Radio Elqui.
