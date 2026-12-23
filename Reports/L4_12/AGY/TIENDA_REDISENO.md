# Tienda Online · Rediseño de la tarjeta de producto

19 de diciembre de 2026 · Villa del Chef

[Maqueta de la tienda](tienda_maqueta.png) · [Captura de producto](../JUEGO_DUENO/captura_dueno_tienda_producto.png) · [Captura anterior](../JUEGO_DUENO/captura_dueno_tienda.png)

## Por qué desaparecía el fondo

El diagnóstico estático apunta al recorte de las nueve secciones del sprite. En ambas capturas se ven las etiquetas de los botones y el fondo de la tarjeta. También desaparecen las píldoras de categorías y Ver Carrito, que usan distribuciones diferentes. Los botones de navegación originales sí mostraban el sprite de tarjeta.

- En la versión recibida de `Assets/_Projet/Scripts/UI/PhoneUIController.cs:3524`, `CreateSmallPillButton` pasaba el sprite verde a `ApplySprite`. Hacían lo mismo las categorías en la línea 1936 y Ver Carrito en la 3497. La línea 3594 elegía `Image.Type.Sliced` al detectar borde. La línea 999 configuraba el Canvas a 100 PPU (ahora 1027).
- `Assets/_Projet/Resources/UI/Phone/ui_phone_pill_active_9slice.png.meta:51-52` declara 32 PPU y bordes de 16. El PNG de 64 × 64 tiene contenido opaco en x = 4…59, y = 12…51. El centro verde está intacto. La escala efectiva original era 32 / 100 = 0,32. Cada borde vertical pedía 50 unidades y cada margen transparente de 12 px equivalía a 37,5 unidades.
- En `Library/PackageCache/com.unity.ugui@0f30cee369f3/Runtime/UGUI/UI/Core/Image.cs:1162-1185`, uGUI obtiene el padding del sprite importado y lo divide por los PPU efectivos. En las líneas 1497–1524 ajusta los bordes al rectángulo, sin reducir en la misma proporción el padding. En 1212–1213 descarta cada sección con ancho o alto no positivo.
- Ejemplo con 36 de alto y el recorte observado en el PNG. Los bordes ajustados ocupan 18 + 18. El centro mide 0 y las dos franjas externas miden 18 − 37,5 = −19,5 cada una. Ninguna aporta geometría para Image, Outline o Shadow. El texto hijo genera su propia malla. El mismo cálculo falla para alturas de 34 a 46. La medición directa de `DataUtility.GetPadding` del sprite importado queda pendiente en ejecución, ya que no se abrió Unity.

## Cambios realizados

El único archivo de juego editado fue [PhoneUIController.cs](../../../Assets/_Projet/Scripts/UI/PhoneUIController.cs). Las referencias siguientes corresponden a la versión resultante.

- Líneas 3557–3611. `PaintSurface` crea una máscara blanca reutilizable en memoria, FullRect, RGBA32, 16 PPU, Point y sin mipmaps ni compresión. El radio se controla mediante el multiplicador del 9-slice y el centro se rellena. La textura llega a los cuatro lados y admite el tinte real de cada botón. El teléfono libera la máscara al destruirse.
- Líneas 1120, 2023, 3612 y 3634. Navegación, categorías, botones grandes y píldoras comparten el fondo y el contorno. Se conservan las medidas de los contenedores externos, incluida la grilla de categorías de 124 × 38. El mínimo de 44 se aplica a los controles de la tarjeta de producto.
- Líneas 1799–2022. Tarjeta de 400 × 252 unidades de Canvas, o 272 de alto con descuento. Cabecera de ancho útil mínimo de 250 para el nombre. Selección en esmeralda, cantidades con borde, controles circulares ámbar, cruz de Quitar y check de entrega dibujados sin depender de símbolos de fuente. Comprar muestra cantidad y total. El carrito tiene borde marrón y fondo crema. Se refuerza la letra de 15 pt o más porque la fuente variable Outfit-Bold arranca en el peso Thin.
- Línea 2044. Si falta el icono del producto, se consulta el ingrediente canónico por ID y se desactiva la imagen si tampoco existe allí. Se mantienen las máscaras del viewport.
- Líneas 817, 1117 y 1245. El toque exterior cierra la tienda con una capa tenue detrás del teléfono, desactivada inicialmente y fuera de la tienda abierta. La X queda al frente de la barra al crear y refrescar. Se mantiene la navegación con Escape. Los trazos e iconos decorativos no reciben raycasts.
- Se mantienen los límites de cantidad, los modos de entrega, el cálculo de precios, la comprobación de saldo, la compra inmediata y el servicio de carrito. Sin cambios en escenas, arte, metadatos o datos de juego.

## Verificación

Roslyn compiló `Assembly-CSharp` con el SDK 8.0.318 y las fuentes, referencias, símbolos y analizadores de `Library/Bee/artifacts/1900b0aE.dag/Assembly-CSharp.rsp`. Se dirigió la salida a una carpeta temporal independiente. Código de salida 0, cero errores y tres advertencias en otros archivos. Dos CS0618 en `RecipeDiscoveryWorldBootstrap.cs:173-174` y una UAC1015 en `SaveData_CharacterAffinity.cs:19`.

| Fila | Anchos | Separación | Alto | Total horizontal |
| --- | --- | --- | --- | --- |
| Cantidad | 44, 56, 56, 60, 44, 76 | 5 × 8 | 44 | 376 |
| Entrega | 170, 198 | 8 | 48 | 376 |
| Acciones | 216, 152 | 8 | 54 | 376 |

Las tres sumas coinciden con el ancho interior y dejan 10 unidades entre filas. Se midieron 144 nombres de ingredientes con Outfit a 15 pt equivalentes en la maqueta. El más ancho midió 230 unidades. Los tamaños físicos dependen de CanvasScaler y del ajuste del teléfono al dispositivo.

La maqueta a escala 2× usa la fuente y el icono del proyecto. Es una aproximación dibujada desde las medidas del código. No se ejecutó Unity. Queda por confirmar en el dispositivo la rasterización, el cambio de check entre ambas modalidades, los toques, el cierre exterior y la apariencia con escala de texto ampliada.
