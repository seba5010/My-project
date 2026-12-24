# FIX_PASS124_LISTENERS

## Causa raíz

La traza de la pasada 124 sitúa el null en el recorrido final de Items, después de pulsar Almacén y Todos. BuildUI.PopulateCatalog añade el Button a la raíz de cada tarjeta en la misma llamada. Almacén vacío crea un hijo directo AlmacenVacioMsg sin botón.

En EditMode, DestroyImmediate dentro del foreach desplaza los hijos restantes y el enumerador se salta elementos. Esto deja tarjetas antiguas entre refrescos. Si al volver a Todos sobrevive el aviso, la prueba lo trata como tarjeta y pasa null a Single. La identidad del hijo se infiere del código porque la traza no registró su nombre.

## Cambios

BuildUI.cs recorre los hijos de último a primero. En juego conserva Destroy diferido. No se modificaron precios ni fórmulas.

ListenersUiEditModeTests.cs comprueba el recuento estable durante cuatro refrescos, el aviso como único hijo del almacén vacío y su desaparición al volver a Todos. Exige recuperar el total inicial y encontrar en cada raíz un Button con una sola llamada. Si falta el componente, informa del nombre del hijo.

## Verificación

python Reports/Dispatch/precompila.py terminó con código 0. Assembly-CSharp, Assembly-CSharp-Editor, Jugador-PC y Jugador-Android compilaron con 0 errores cada uno.

No se ejecutó Unity. Queda pendiente confirmar el resultado de EditMode en la próxima pasada.
