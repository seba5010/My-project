# Áreas táctiles del teléfono

Revisión del 23 de diciembre de 2026 sobre PhoneUIController y sus partes.

| Hallazgo de AUDIT_BOTONES_TACTILES | Verificación y cambio |
| --- | --- |
| 14 y 11 | PhoneIcon3D de 40 × 40 y BadgeContainer de 26 × 26 son hijos de PhoneTab. El icono, la insignia y su texto ya tenían raycastTarget desactivado. Se conservan sus dimensiones. |
| FP-6 a FP-9 | TabLabel, muesca, aviso y barra de estado son informativos. Sus imágenes y textos decorativos dejan pasar los toques. |
| FP-10 a FP-12 | StockBadge, FrozenBadge e icono de producto dejan el toque a la tarjeta. ApplyShopIcon desactiva el raycast del icono. |

PhoneTab mide 215 × 62. A escala mínima de 0,7 su altura baja a 43,4. EnsureTouchHeight amplía el raycast vertical hasta 44 unidades del lienzo y recalcula el margen al cambiar el área segura. También cubre la pestaña de mapa. La resolución física depende de CanvasScaler.

Se ampliaron los márgenes táctiles del acceso a Misiones, categorías de tienda, botones pequeños compartidos por carrito, paquetes, chat y recetario, vestuario, ajustes, mapa, milagros, multijugador y filtros de misiones. Las categorías de 38 usan 3 por lado dentro del espacio de 6 entre filas. LevelBadge deja pasar los toques. Los botones de acción generales tienen altura mínima de 44. La ficha de paquete usa 128 de alto y controla la altura de sus hijos para alojar título, estado y acciones.

QaTelLanzadorEditModeTests comprueba la superficie del botón padre, los gráficos hijos incluidos los inactivos y la altura táctil de Misiones. No se encontraron aserciones que exigieran cambiar el tamaño visual del icono o contador.

Se compiló el código del juego y la prueba con Roslyn y referencias locales de Unity 6. No se ejecutaron Unity, EditMode ni una comprobación visual en dispositivo.
