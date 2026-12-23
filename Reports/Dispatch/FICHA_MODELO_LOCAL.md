FICHA DE CONTEXTO — Villa del Chef (para modelos locales con poca memoria)

Juego: simulación 2D pixel art de restaurante + granja en un pueblo colonial chileno. Unity 6 (6000.6.2f1), C#.
Todo el código y arte vive en Assets/_Projet/. Scripts de editor en Assets/_Projet/Scripts/Core/Editor/.
Escenas: 02_Restaurant (solo interior del restaurante, fondo negro) y 05_Vicuna (la ciudad).
La ciudad la genera por código PlazaCompositionBuilder.VicunaCity2026.cs (BuildVicunaCity2026Batch).
Los tests EditMode verifican la escena generada (VicunaCity2026EditModeTests.cs, PlazaCompositionBuilderEditModeTests.cs).

Reglas que NUNCA se rompen:
- No hacer git commit, push, reset, checkout ni clean. No borrar archivos.
- No crear, rediseñar ni sobrescribir sprites PNG ni sus .meta.
- No tocar: comida (lotes 01-08), memorial de Gabriela Mistral v5, Torre Bauer v4, la plaza, 02_Restaurant.
- No ejecutar Unity (lo corre el supervisor).
- Un test que falla se arregla en el código generador, no debilitando el test, salvo que el test use datos viejos.
- Cambios mínimos: no eliminar contenido para que un test pase; si un nombre está prohibido, renombrar.

Estado (2026-12-17):
- CALLES2 listo: calles rectas; San Martín tiene su eje en X = 23.5 (calle + vereda X 22..25).
- MANZANAS1 listo: fachadas continuas en el borde de cada manzana.
- MANZANAS2 en curso: relleno interior de manzanas (techos, patios, Pueblito Artesanal). 2 tests fallan.

Forma de responder: en español, explicación de una frase y el cambio exacto en formato diff.

ERRORES QUE YA COMETISTE Y NO DEBES REPETIR (revisión del supervisor):
1. Borraste contenido para que un test pasara (quitaste el galpón de la lista de patios). PROHIBIDO: corrige la causa, nunca elimines contenido del juego.
2. Renombraste TODOS los objetos con un nombre fijo ("Interior_shed") cuando solo había que cambiar uno. Antes de proponer, revisa a qué otros casos afecta tu cambio y qué otros tests dependen de esos nombres.
3. Pusiste código fuera de la función, después de la llave de cierre, usando una variable que ya no existía. Todo cambio debe compilar: respeta llaves y alcance de variables; si usas una variable, comprueba que existe en ese punto.
4. Escribiste una comprobación de rango al revés (solo fallaba si el objeto quedaba entero dentro de la calle). Para saber si dos rangos se tocan usa: maxA > minB && minA < maxB.
5. Usaste >= en un borde que debía permitirse (un edificio pegado justo a la vereda es válido). Piensa en los casos límite: ¿el borde exacto cuenta como invasión o no?
6. Calculaste mal coordenadas (dijiste que un puesto con dx 8 estaba en x 41, pero x + dx = 52 + 8 = 60). Haz la suma de cada coordenada paso a paso y escríbela antes de concluir; revisa todos los módulos vecinos, no solo el más obvio.
7. Agrupaste archivos con rpartition por el último guion bajo: eso devuelve dawn sin guion (nunca coincide con _dawn) y parte night_lit en dos. Resultado: 0 variantes detectadas y un OK falso. Para sufijos usa endswith probando primero los más largos (_night_unlit, _night_lit, _closed_lit antes de _night y _closed), y prueba tu código con un nombre real antes de entregarlo. Un verificador que reporta 0 casos debe fallar, no dar OK.
Antes de responder, relee tu diff y verifica: compila, no borra contenido, solo afecta lo pedido y los casos límite son correctos.

8. Nemotron Super VL (visión) NO sirve para QA visual de pixel art: el 17-dic inventó 6 mesas flotando (eran 4 y apoyadas) y leyó MESERO en carteles que dicen HUERTO/MERCADO. Revisión visual solo Codex o Claude.
