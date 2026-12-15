# Plaza Gabriela Mistral · VDC-L6-03-ART

[Plano de 269 filas](PLANO_COMPOSICION_PLAZA_V1.csv) · [Dirección aprobada](../../Plaza/DIRECCION_ARTE_PLAZA_V1.md) · [Candidatos](../Candidatos/Plaza/README.md)

![Plaza a escala con los corredores peatonales verdes y seis destinos numerados](maqueta_plaza_v2.png)

## Lectura del plano

Desde San Martín, el paseo de Y=12 permite ver el rostro de piedra antes de elegir entre la feria al oeste, el agua al norte y el mote al este. El escenario vuelve al sur. La franja de público queda frente al escenario, entre el paseo sur y la tarima. El atrio del memorial queda libre de puestos y pircas.

El piso se compone de 182 paños contiguos de cemento gris de 2 × 2 a orden −5. Los nombres EjeNS, EjeEO y Central identifican paños completos por su centro. El verde de la lámina delimita el paso exacto sobre ese piso y se superpone incluso a las copas para facilitar la lectura. No forma parte del pavimento. Los cuatro jardines combinan césped a −4 y perfiles curvos de andesita a −3. El suroeste tiene un entrante para el descanso. Las sombras van a −2.

## Recorridos en unidades mundo

| Tramo verde | X | Y | Ancho |
|---|---|---|---|
| San Martín a Arturo Prat | 26–54 | 10.5–13.5 | 3 |
| Chacabuco a Gabriela Mistral | 35.5–38.5 | 2–28 | 3 |
| Retorno este | 45.75–48 | 2–28 | 2.25 |
| Enlace norte | 35.5–48 | 23–25 | 2 |
| Acceso a feria | 26–38.5 | 18.5–20.5 | 2 |
| Anillo sur y norte | 26–54 | 2–4 y 26–28 | 2 |
| Anillo oeste y este | 26–28 y 52–54 | 2–28 | 2 |

El jugador que llega desde el restaurante entra por (27,3), sigue hasta (37,3) y sube a (37,12). Desde allí puede ir al este hasta (42,12) y acercarse al memorial. Se sustituyen las diagonales orientativas de V1 por el anillo continuo para conservar el ancho en las esquinas. El retorno se estrecha de 2.5 a 2.25 u para dejar los jardines al este de X=48.

Los NPC pueden circular por (37,12) → (37,24) → (47,24) → (47,12) → (37,12). Para la feria, salir por (37,19.5) y avanzar al oeste antes de girar hacia el mostrador. Para el escenario, bajar por X=47 y girar en Y=3. Reservar cada banca por separado y liberar su frente al levantarse. Evitar esperas en las intersecciones. Las salidas llegan al límite de las veredas de cada calle. El cruce vial exterior queda fuera del plano.

## Paradas propuestas para L6-05

| Nº | Interacción | Posición del jugador |
|---|---|---|
| 1 | Reunirse junto al agua desde el retorno este | (44.5,18.5) |
| 2 | Escuchar un recuerdo de Gabriela frente al rostro | (42,13) |
| 3 | Asistir a la función tras entregar la artesanía | (42,3.5) |
| 4 | Recoger el tejido para la función | (30.5,21) |
| 5 | Entregar la pieza de greda | (33.7,21) |
| 6 | Retirar el mote por el frente del carro | (50,14.5) |

## Convenciones y verificación

- Coordenadas mundiales sin sumar el desplazamiento del generador. Norte arriba, 16 PPU, ampliación ×3 por vecino más cercano, grilla de 48 px por unidad. Rutas relativas a Assets/_Projet. De los 104 candidatos se seleccionaron las bases diurnas necesarias. La hoja de contacto y las variantes horarias no son instancias adicionales.
- El suelo, las sombras, los módulos de jardín y la pileta usan centro. El resto usa centro inferior visual. Los sufijos R0, R90, R180 y R270 indican grados horarios alrededor del centro, iguales en césped y borde. Convertir los apoyos visuales según el pivote al integrar.
- Con collider none, size_x y size_y indican el lienzo en unidades. Con box indican la huella física mundial. Salvo excepciones, la caja sube desde Y y se centra en X. La pileta usa centro (x,y−1). El escenario conserva caja 5.4 × 2 con centro (42,5.2), desplazamiento (0,−0.8) y orden 8. Su GUID es cb3d8148638a480da9a7a1abceb1c836.
- Las filas REF son de consulta exclusiva. El memorial v5 sigue en (42,14), orden 9, sin collider propio. Se reservó todo su lienzo. La Torre Bauer v4 sigue en (19.22,24.83), orden 14, escala (1.35,1.2), caja con desplazamiento local (0,−1.5). Es la única referencia externa y se excluye del render y del recuento interior.
- Al releer el CSV se comprobaron los 182 centros de suelo, los límites de cada lienzo y caja interior y las intersecciones rectangulares con los nueve tramos. **27 cajas interiores, cero invasiones de pasillo**. Tampoco invaden el paso los módulos de jardín ni la reserva del memorial. Los 268 registros interiores caben en [26,54] × [2,28], sin asfalto, huecos ni veredas añadidas fuera.
- La comprobación es geométrica. La escena sigue con el escenario en (42.27,20.22). Al integrar habrá que despejar el farol y las pircas del sur, trasladar el escenario a **(42,6)** y probar navegación, oclusión y enlaces exteriores en Unity. El plano presupone que los objetos antiguos de la plaza no se superponen a la propuesta.
