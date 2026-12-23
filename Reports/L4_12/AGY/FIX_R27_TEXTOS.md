# R27 · Nombres de inventario, mercado y construcción

22 de diciembre de 2026

Se corrigieron los hallazgos 3, 5 y 8 de `AUDIT_UI_PLACEHOLDERS.md` pendientes en `FIX_UI_ICONOS.md`. El ancho de la celda también cambia porque Unity vuelve a imponerlo al reconstruir la cuadrícula.

| Vista | Tamaño de celda | Distribución |
| --- | --- | --- |
| `InventoryUI.cs` | 280 × 184 | Dos columnas en los 684 px de la vista original. El nombre queda bajo el icono, sobre la cantidad y el botón Colocar. |
| `MarketUI.cs` | 280 × 200 | Dos columnas en 738 px. Stock en 260 × 24 a partir de 14 pt. El título queda por encima de las pestañas. |
| `BuildUI.cs` | 280 × 130 | Tarjeta programática con el nombre entre el icono y el precio, nivel o cantidad. Conserva el espacio de los controles laterales y la barra de categorías. |

`ProductCardLayout.cs` configura la cuadrícula flexible según el ancho disponible y conserva el desplazamiento vertical con `RectMask2D`. Cada tarjeta reserva 260 × 48 unidades de Canvas para el nombre sobre una banda clara. Usa `Color(0.20f, 0.12f, 0.08f)`, salto de línea por palabras y Best Fit desde el tamaño escalado por las preferencias hasta un mínimo de 14 pt. La tarjeta requiere al menos 280 unidades de ancho útil.

Se mantuvieron la búsqueda de iconos, las acciones y la jerarquía de los textos. En inventario se conserva la llamada de estilo base que comprueba `HUDFixEditModeTests` y se aplica el contraste definitivo en el diseño compartido. Ninguno de los tres hallazgos corresponde a una pantalla de misiones, recetario independiente o relación de NPC. Esas vistas no se modificaron.

## Verificación

- Roslyn C# 9 con las referencias de los proyectos Unity y los dos archivos nuevos incluidos explícitamente. `Assembly-CSharp` compiló con 0 errores y 54 advertencias. `Assembly-CSharp-Editor` compiló con 0 errores y 0 advertencias. Ninguna advertencia señaló los archivos modificados. Respuestas y registros locales en `Temp/check_r27/`.
- Se comprobaron las 16 condiciones de cadenas de `HUDFixEditModeTests` para inventario y construcción. Se conservaron `NameText` y `PriceText` para `BuildSystemEditModeTests`.
- Medición auxiliar con Pillow y `Resources/Fonts/Fredoka-Bold.ttf` a tamaño 14, agrupando palabras hasta 260 px. De 391 campos leídos en archivos de datos (144 ingredientes, 80 muebles y 167 recetas), 384 ocuparon una línea y 7 ocuparon dos. Es una estimación independiente del renderizado de Unity.
- Se agregaron tres pruebas en `Assets/_Projet/Scripts/Core/Editor/ProductCardLayoutEditModeTests.cs`. Cubren el ancho efectivo tras reconstruir la cuadrícula, salto de línea, mínimo de 14 pt, color, máscara, separación del icono y contador o precio, ancho del stock y cambio de dos columnas a una en inventario.

Unity quedó cerrado por instrucción del usuario. Claude tiene pendiente ejecutar EditMode y revisar en juego el desplazamiento, los nombres largos y la escala de texto grande en móvil y PC.
