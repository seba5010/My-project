# MENU_PERSONAJES2 | 17 de diciembre de 2026

## Diagnostico

En Reports/QA_Capturas/menu_dueno_2026-12-17.png se ve una cabeza cortada a la derecha del busto, otro corte a la izquierda y una caminante sobre el pedestal. El panel no aparece en esa captura. El borde superior del propio logo queda fuera del encuadre, un problema independiente del paseo.

- Revise 36 archivos Resources/Characters, 32 referencias iniciales por personaje. Los 1152 pares de GUID e internalID conducen a rectangulos correctos de 128 x 128 en las hojas normales reconstruidas. Ejemplos bajo Assets/_Projet/Generated/CharacterSprites, sofia/movimientos_rnormal_reconstructed.png.meta:1003 y elena/movimientos_rnormal_reconstructed.png.meta:991. Incluso con margen transparente arriba, la silueta termina en una linea horizontal dentro de la celda. La revision visual de los laterales 16..31 con guia de suelo en memoria muestra cabezas cortadas en Sofia, Elena, Marina y Mauricio, y pies cortados en Bruno. No se escribieron imagenes de QA por la restriccion de solo codigo.
- AmbientSpriteAnimator.cs:147,312 asigna el sprite resuelto directamente. 01_MainMenu.unity:1739-1763 contiene MidCharacters centrado de 100 x 100 sin mascara. Un RectTransform pequeno por si solo no recorta hijos. Antes, Image y celda eran cuadrados, por lo que preserveAspect desactivado tampoco explica los cortes. Cambiar el pivote no recupera pixeles ausentes.
- AmbientCharacterActor.cs:122,246-263 y AmbientCharacterSpawner.cs:137-153 (lineas actuales). Antes Awake anclaba abajo y el spawner volvia a centrar. La escala final dividia la altura objetivo variable de 85 a 135 por la altura de celda ya calibrada, cancelando la calibracion. Quedaban seis filas transparentes debajo de los pies. La tercera ruta atravesaba el centro a Y aproximada de -145, aunque los extremos quedaran fuera del obstaculo. El limite antiguo del pedestal terminaba en -100 y el de la fuente empezaba en X 480. El fondo cambia de escala con EnvelopeParent en MainMenuVisualController.cs:115-118 y con el paralaje en MainMenuJuiceController.cs:145-157.
- 01_MainMenu.unity:5257-5261 ya ordena fondo, ambiente e interfaz. El actor tambien cambiaba su indice por profundidad, compitiendo con la ordenacion del spawner. No hay evidencia de una mascara del titulo.

## Correccion

Rutas de codigo relativas a Assets/_Projet/Scripts/UI/MainMenu.

- AmbientCharacterActor.cs:202-227 y AmbientCharacterSpawner.cs:179 excluyen del menu las cinco hojas defectuosas hasta nueva ingesta. Se conserva el arte y el uso en otras escenas. El filtro por ID requiere revision cuando se reparen esas hojas.
- AmbientCharacterActor.cs:246-263 conserva la celda completa a escala unitaria, compensa seis pixeles y mantiene la proporcion. Se conserva la variacion natural de postura. BeginWalk en :298,321 usa el delta y las secuencias originales, izquierda 20..23 y derecha 28..31, sin reflejos.
- AmbientCharacterSpawner.cs:137-153,366-405 mantiene cuatro lineas de suelo sobre el pavimento izquierdo, delante del monumento y fuera de la fuente. El contenedor sigue el fondo. El logo esta integrado en la parte alta del fondo. Si un cuadro toca el panel activo o sale de la vista, se oculta el actor completo mientras sigue caminando. Puede haber menos personajes visibles en pantallas estrechas. Solo el spawner ordena por Y.

## Verificacion

Core/Editor/MainMenuAmbientDebugTests.cs:15-119,125-145 usa una escena de previsualizacion, valida segmentos, direccion inicial, secuencias completas, alfa, suelas, escala, mascaras, panel, borde y orden. La prueba de ancho superior detecta los cortes observados, no cualquier defecto anatomico. El diagnostico manual anterior AmbientCharacterSystemTest.cs:435-454 sigue esperando escalas variables y es incompatible con la escala uniforme solicitada.

Roslyn aislado de Unity 6000.6.2f1, runtime y editor con cero errores. Respuestas y logs en Temp/MenuPersonajes2, derivados de FirstSessionCheck con AmbientPath actual y MainMenuAmbientDebugTests incluido, sin analizadores ni QAGeometrico. git diff --check limpio en los tres scripts. No se ejecuto Unity, NUnit ni Play.
