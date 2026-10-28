# Integración de menús externos — estado

Fecha: 2026-10-28  
Paquete: `VillaChef_Menus_Externos_Descarga.zip`  
Ámbito: interfaces externas al teléfono

## Etapa 1 — HUD, comandas y cocina

Estado: implementada; pendiente de cierre visual final en todas las relaciones de aspecto.

- Se importaron los 383 PNG modulares en `Assets/_Projet/Art/UI/MenusExternos/`.
- Se conservaron dentro de `Assets/_Drop` el ZIP original y su contenido de intercambio.
- Los sprites usan `Sprite/Single`, PPU 16, `Point`, sin compresión, sin mipmaps y `Clamp`.
- Los recursos con sufijo `_9slice` reciben bordes por familia mediante `VillaChefExteriorUIImporter`.
- `ExteriorUITheme` centraliza HUD, comandas, botones, cocina, experimentación e iconos sin copiar recursos a `Resources`.
- El HUD usa paneles, barras y botones del paquete; el dock móvil conserva solo `CONSTRUIR`, `INVENTARIO` y `MISIONES`.
- La pizarra de comandas usa panel, tarjetas por estado y barra de paciencia del paquete.
- Cocina y experimentación usan ventanas, tarjetas, slots, encabezados de estación y estados de botón del paquete.
- Se mantuvieron los listeners y servicios originales; el tema solo cambia presentación y estados visuales.
- Se reemplazaron textos claros del bloque intervenido por tinta oscura `#32261D`.
- Cocina mantiene composición de escritorio y una vista vertical con `ScrollRect` y `RectMask2D`.
- Experimentación ajusta `CanvasScaler.matchWidthOrHeight` según orientación y aplica `SafeAreaFitter`.
- No se modificó `PhoneUIController`, sus aplicaciones ni `Assets/_Projet/Art/UI/Phone`.

## Recursos integrados en esta etapa

- `03_Ventanas_Paneles_9Slice`: HUD, ventana de cocina, ventana de experimentación, panel de ingredientes y tarjeta de receta.
- `04_HUD_Comandas`: barras superiores, lista de comandas, tarjetas de estado y paciencia.
- `02_Botones_9Slice`: madera, acción, éxito, peligro y pergamino con estados normal/hover/presionado/deshabilitado.
- `05_Cocina_Experimentos`: slots de ingredientes y encabezados por estación.
- `08_Iconos_Acciones`: monedas, reloj, construir, inventario, misiones, experimentar y cerrar.

## Próximas etapas

1. Construcción y tiendas externas.
2. Comerciantes e inventario externo.
3. Diálogos y tutoriales.
4. Menú principal y pantallas de sistema externas.
5. Barrido final de navegación Windows/Android y revisión visual humana.

Las siguientes etapas deben reutilizar `ExteriorUITheme`, conservar los sistemas existentes y evitar cualquier dependencia visual con las aplicaciones del teléfono.
