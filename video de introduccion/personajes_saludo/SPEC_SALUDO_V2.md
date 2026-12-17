# SPEC — Saludo v2 (rehacer el brazo que saluda) — Villa del Chef

El dueño rechazó la v1: TODOS los personajes tienen el brazo del saludo mal hecho.

## Defectos de la v1 que NO se pueden repetir
- La manga del brazo levantado es una mancha plana sin pliegues, sin costuras ni textura de la tela original (polerón, chaqueta de cuero, encaje, mezclilla).
- Cortes dentados y triángulos sueltos ("V" negras/blancas) dentro de la manga y en el hombro.
- El brazo parece pegado: no nace del hombro, hay escalones o huecos entre hombro y torso (en Mauricio la manga flota separada del cuerpo).
- Mano chica, plana y con otro sombreado; contorno distinto al resto del dibujo.
- Sombreado y luz que no coinciden con el resto del personaje (luz arriba-izquierda).
- Caras deformadas por sonrisas pintadas o por recortes que cruzan mejilla, pelo o capucha.

## Qué hay que entregar por personaje
Carpeta de salida: `video de introduccion/personajes_saludo_v2/NOMBRE/`
- `saludo_01.png` … `saludo_05.png`, RGBA, fondo 100 % transparente, MISMO tamaño en píxeles que la referencia.
  - 01: pose original de la referencia (sin cambios, solo sin fondo ni sombra de piso).
  - 02: brazo a media subida (codo doblado, mano a la altura del pecho, palma hacia cámara).
  - 03: mano arriba a la altura de la cabeza, palma abierta hacia cámara, dedos separados.
  - 04: misma pose que 03 con la mano inclinada ~15° hacia afuera.
  - 05: misma pose que 03 con la mano inclinada ~15° hacia adentro.
  - Loop de saludo: 03-04-03-05.
- `qa_saludo_NOMBRE.png`: los 5 cuadros lado a lado sobre gris claro con línea roja en el piso.
- `saludo_NOMBRE.gif`: 01-02-03-04-03-05-03-04 a 8 fps.

## Reglas de calidad (obligatorias)
1. Referencia: retrato de ropa normal en `Assets/_Projet/Art/Characters/Friends/CARPETA/` (archivo `*_rnormal.png` que no empiece con `movimientos_`; si no hay, `frente.png`). NUNCA las hojas chibi.
2. Cabeza, cara, pelo, expresión, torso, piernas, zapatillas y accesorios: IDÉNTICOS píxel a píxel a la referencia. Solo cambia el brazo que saluda (y el hombro de ese lado si hace falta).
3. El brazo levantado debe tener el MISMO nivel de detalle que el resto: misma tela, pliegues, costuras, puños, contorno oscuro de 1 píxel lógico, 4-6 tonos por material, luz arriba-izquierda.
4. Si la referencia tiene la mano ocupada (teléfono, vaso, mano en la cara o el bolsillo): saluda con la OTRA mano, la que esté libre o colgando, para no tener que reconstruir la cara ni el objeto. El objeto se queda donde está.
5. Mismo tamaño de píxel lógico que la referencia (la referencia es pixel art escalado: respeta su grilla, sin antialias ni desenfoque).
6. Pies fijos: misma línea de piso en todos los cuadros.
7. Logos y estampados de la ropa se mantienen tal cual (decisión del dueño).
8. Antes de entregar, mira tu propia tira QA ampliada: si un brazo se ve pegado, plano o deforme, rehazlo.

## Método recomendado
Usa tu capacidad de generación/edición de imágenes con la referencia como imagen de entrada ("mismo personaje, misma pose, solo levanta el brazo X saludando") y luego compón: toma de la imagen generada SOLO el brazo y el hombro, alinéalo a la grilla de la referencia y pega sobre la referencia, que se mantiene intacta en todo lo demás. Si no tienes generación de imágenes, dibuja el brazo con Python/Pillow reutilizando la textura de la manga del otro brazo del mismo personaje.

## Prohibido
Modificar o crear archivos dentro de `Assets/`. Tocar `personajes_saludo/` (v1). Commit, push, reset, checkout, clean o borrar archivos.
