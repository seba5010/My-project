# LIMPIEZA1 · 2026-12-17

Rutas relativas a Assets/_Projet/Scripts. Líneas posteriores al cambio.

## Menú

- Core/Editor/AmbientCharacterSystemTest.cs:308-312,381-386,413-420. La Image en la raíz hacía que el ajuste de anclas de la imagen modificara el propio actor. Se usa la jerarquía del actor, se solicita Idle hacia abajo y se comprueba el tamaño efectivo de la imagen estirada. Se mantienen las comprobaciones de pivote, estabilidad y sprite.
- Core/Editor/AmbientCharacterSystemTest.cs:431-470. La reflexión sobre un método retirado no ejecutaba nada. Se inicializan rutas a cuatro alturas desde una escala deliberadamente incorrecta y se exige escala uno en las tres transformaciones, celda de 128 × 128 y altura visual de 128. Alex sirve de control positivo. La prueba falla si falta o se admite alguna hoja de Bruno, Elena, Marina, Mauricio o Sofía. Revisar esa lista cuando se reparen.

## Cocina

- Restaurant/KitchenPropDailyState.cs:25-28. Consultar el día podía crear un SaveManager. Se consulta la instancia existente después del reloj, con respaldo en día 1.
- Restaurant/KitchenPropFunctionsInstaller.cs:121-125. La búsqueda global podía instalar en un homónimo de otra escena aditiva. Se limita a la activa, incluidos inactivos.
- Restaurant/PlantWateringFunction.cs:65-83,97. Se rechazan días e identificadores inválidos, se comprueban progresión, texto y audio con la igualdad de Unity y se evita anunciar XP si falta progresión. El riego sigue registrado en ese caso. Sin efectos de presentación en EditMode ni corrutina en componentes inactivos.
- Restaurant/SpiceShelfFunction.cs:44-48 y Restaurant/WasteBinFunction.cs:39-42. Se validan texto y audio con != null. En WasteBinFunction.cs:78-83 la búsqueda parcial de descomp podía eliminar objetos sanos. Se exige estado Descompuesto o coincidencia normalizada con el ID canónico.
- Restaurant/ServiceCartFunction.cs:55-69,86-108,165-169. La ventana usa tiempo de juego escalado para evitar acumular retrasos entre esperas. Se impide recrear marcas tras detenerla. Al destruir solo DishInstance se recupera la marca por su clave aunque Unity considere nulo el componente.
- Core/Editor/CocinaFuncionesEditModeTests.cs:28-69,398-404. Se preservan y restauran instancias previas y se aísla SaveManager para impedir que su getter recupere la partida abierta. Casos de regresión en :167,233-234,336,356-365 para día cero, descarte, ventana cerrada y destrucción del componente.

## Verificación

Roslyn aislado de Unity 6000.6.2f1, respuestas derivadas de Temp/MenuPersonajes2 sin analizadores ni QAGeometrico. Runtime y editor terminaron con código 0, con advertencias externas. Un fallo transitorio en CustomerController.cs:613-614 desapareció al repetir sin intervenir ese archivo. Respuestas y registros en Temp/Limpieza1. Los ocho archivos se publicaron completos, sin cambiar firmas compartidas, y se cotejaron por SHA-256 con las fuentes compiladas. Sin ?. ni ?? en los seis scripts. No se ejecutaron Unity, NUnit ni el diagnóstico manual.
