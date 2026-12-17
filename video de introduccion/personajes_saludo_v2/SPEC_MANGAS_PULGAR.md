# Corrección de saludos v2: pulgar y manga (pedido del dueño)

El dueño vio "dedos y brazos que saludan al revés en vez de tapar la manga de la polera".
Claude revisó los 29 personajes ampliados. Hay dos errores. Solo se corrigen los cuadros
`saludo_02.png` a `saludo_05.png` de los personajes listados; `saludo_01.png` no se toca.

## Error 1: pulgar al revés

En el saludo la mano muestra la PALMA al espectador (se ven las líneas de la palma).
Con la palma al frente, **el pulgar queda del lado del cuerpo** (hacia la cabeza o el torso).
Codex usó una misma mano base para todos y quedó con el pulgar hacia afuera en los
personajes que saludan con la mano que está al lado derecho de la imagen.

- Mano levantada al lado DERECHO de la imagen: el pulgar debe quedar a la IZQUIERDA de la mano (hacia el cuerpo).
- Mano levantada al lado IZQUIERDO de la imagen: el pulgar debe quedar a la DERECHA de la mano (hacia el cuerpo).

Ayuda: `espejar_mano.py` (copia en esta carpeta, `_herramientas/espejar_mano.py`) espeja solo la
mano alrededor del centro de la muñeca. Sirve para los cuadros 3, 4 y 5. En el cuadro 2 la mano
pasa por delante del cuerpo y el script la rompe: ese cuadro hay que corregirlo a mano.
Después de espejar, limpiar los píxeles sueltos y revisar que la muñeca siga pegada al puño de la manga.

## Error 2: la manga no sube con el brazo

En poleras de manga corta, la manga se quedó colgando hacia abajo como en el cuadro 1
y el brazo sale por el borde inferior de la manga, doblado hacia arriba. Eso es anatómicamente
imposible y se ve al revés.

Correcto: al levantar el brazo, **la manga corta gira junto con el brazo**. La manga cubre
el hombro y la parte alta del brazo (hasta medio bíceps) y su abertura queda perpendicular
al brazo, apuntando hacia arriba hacia el codo. Desde la abertura sale la piel del brazo.
La manga mantiene la tela, el color, el sombreado y los detalles de la polera de la referencia.
No debe quedar ningún trozo de la manga vieja colgando hacia abajo, ni hueco en el torso donde estaba el brazo.

## Reglas que siguen vigentes (SPEC_SALUDO_V2.md)

- Cabeza, cara, peinado, cuerpo, piernas, accesorios y logos idénticos a la referencia.
- Mano del mismo tamaño que la otra mano del personaje, con dedos, nudillos y pulgar visibles; sin aspecto de guante ni borde blanco.
- Respetar la grilla de píxeles, pies fijos, fondo transparente (RGB de los píxeles transparentes = 225).
- Bucle 03-04-03-05. Rehacer `qa_saludo_NOMBRE.png` y `saludo_NOMBRE.gif`.
- Antes de entregar: revisar cada cuadro ampliado al 200 % y corregir lo torcido.

## Reparto

| Agente | Personajes | Qué corregir |
|---|---|---|
| Antigravity | juan, mario, rafa, carlos, nico, millaray | manga que sube con el brazo + pulgar hacia el cuerpo (juan, mario, rafa tienen el pulgar al revés) |
| Codex | benja_bacaba, dafne, diego_serena, diego_vallenar, maty_hermano, nikol, tori | pulgar hacia el cuerpo; maty_hermano además la manga corta que sube con el brazo |

Respaldo previo: `_respaldo_antes_mangas/`. Informe: `INFORME_MANGAS_AGY.md` o `INFORME_MANGAS_CODEX.md`.
