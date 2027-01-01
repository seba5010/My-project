# Arte de minijuegos 291: pool El Taco Chueco (2026-12-27)

Parte A (sala) y mesa de pool de la parte D. Nada está instalado: el juego sigue con el arte anterior.

- Hoja: `Reports/QA_Capturas/minijuegos_v2/ANTES_Y_DESPUES_POOL.png`
- Generadores: `Reports/Dispatch/arte/minijuegos_v2/pool/` (`motor.py`, `sala_piezas.py`, `sala_fondo.py`, `ventana.py`, `arma.py`, `hoja.py`)
- Dibujos: `Reports/Dispatch/arte/minijuegos_v2/pool/salida/Interiores/` y `salida/UI_Pool/`

## Sala: reemplazan a `Assets/_Projet/Resources/Interiores/` con el mismo nombre

| Archivo | Cambio |
|---|---|
| `pool_taco_fondo.png` | Piso de tablas con nudos y clavos en vez de cemento, alfombra tejida bajo cada mesa, luz cálida, tablero moldurado, ménsulas curvas. Taquera, tele, pizarra y afiches rehechos. Nuevos: neón, diana, mueble bajo, tacos en su tarro y basurero, todos contra el muro. |
| `pool_taco_mesa1.png` a `mesa4.png` | Moldura redonda, cantoneras de bronce, troneras con red, faldón tallado, patas torneadas, bolas con sombra y lámpara de dos pantallas. |
| `pool_taco_banca.png` | Sofá capitoné con brazos enrollados, tres cojines hundidos, tachas y patas torneadas. |
| `pool_taco_taburete1.png`, `taburete2.png` | Asiento de cuero con respaldo bajo, aro de bronce y patas abiertas. |
| `pool_taco_meson.png` | Barra curva con puertas talladas, columnas, riel y emblema de la ocho; tizas, frasco, vasos, caja y papas encima. |
| `pool_taco_nevera.png` | Copete iluminado, puerta de vidrio, botellas y latas distintas. |
| `pool_taco_mata.png` | La misma planta, con macetero de cerámica pintada. |

## Ventana de juego: reemplazan a `Assets/_Projet/Resources/UI/Pool/` con el mismo nombre

| Archivo | Cambio |
|---|---|
| `pool_mesa.png` | Marco con moldura y raíz de nogal, filete de bronce, rombos de nácar, cantoneras labradas, red en las troneras y paño sin cuadrícula. |
| `pool_marco.png` | Cornisa moldurada, placas de nombre con marco y bolas con aro. |
| `pool_fondo.png` | Tablas y borde de alfombra alrededor de la mesa. |
| `pool_taco.png`, `_pino`, `_lenga`, `_maestro` | Volumen, anillos y rombos con filo. |
| `pool_tiza.png` | Cubo con hueco gastado y etiqueta. |

No se tocaron `pool_bolas.png`, `pool_sombra.png` ni los `.json`.

## Comprobado

- Los 19 archivos tienen el mismo tamaño de lienzo que los instalados; los generadores se detienen si no calza.
- La sala se armó con el `pool_taco.json` instalado y se revisó a 3x, con el barman detrás del mesón.
- La mesa de la ventana se dibuja con las medidas de `pool_mesa.json`, que solo se lee.
- No se probó dentro del juego ni se abrió Unity.

## Débil o por decidir

- Los tacos y la tiza cambian poco: en 9 y 14 píxeles de alto no cabe más detalle.
- La lámpara va dentro del dibujo de cada mesa y tapa parte de la baranda de arriba. El cable va en el fondo, así que un personaje que pase por detrás lo cubre.
- El piso pasó de cemento a tabla. Si el dueño prefiere cemento, hay que rehacer solo el fondo.
- La tele ya no muestra jugadores, para cumplir la norma de no dibujar personas por código. El texto del punto "tele" sigue hablando del partido y calza.
- Las bolas sobre las mesas de la sala cambiaron de posición (las viejas se montaban con el taco). Las de la ventana no.
- `pool_taco.png` (taco) y `pool_taco_*.png` (sala) se parecen de nombre: por eso van en carpetas separadas.
