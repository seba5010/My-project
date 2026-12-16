# Plaza Gabriela Mistral · V2 ampliada

16 de diciembre de 2026 · Propuesta para revisión según [diseño, §§8 y 9](DISENO_PLAZA_V2.md) · Revisión B

[Maqueta B](V2/maqueta_plaza_V2_grande_b.png) · [Plano CSV](PLANO_COMPOSICION_PLAZA_V2.csv) · [Lámina ampliada](V2/maqueta_plaza_V2_grande.png) · [Maqueta anterior](V2/maqueta_plaza_V2.png) · [Arte original](../Candidatos/Plaza_V2/QA_contacto.png)

![Plaza completa, norte arriba](V2/maqueta_plaza_V2_grande_b.png)

## Recorrido

La manzana crece de 28 × 26 a 46 × 38 casillas, entre X 26 y 72 e Y 2 y 40. Desde San Martín se entra por (26, 21). Los cuatro brazos de adoquín y las cuatro diagonales de maicillo llegan a la ronda peatonal en (49, 21). El paño circular de 14 casillas se coloca sobre la cruz y las diagonales. Sus juntas radiales y el borde de andesita quedan a ras de suelo. La jardinera baja rodea el pedestal y deja visible la placa. Las bancas 0 a 3 tienen vistas propias NO, NE, SO y SE orientadas hacia dentro.

- **Noroeste.** La pileta y su anillo de diámetro 8 ocupan (35, 26.2), entre las buganvilias. Las bancas 4 y 5 quedan al sur. Se ajustaron dos pimientos para liberar el borde norte.
- **Sur.** La explanada de 10 × 5 recibe el escenario en (49, 6) y tres bancas. Cuatro puestos por lado dejan libre el frente. Se repiten telar y greda. Cobre ocupa (64.25, 3.6), con greda entre su toldo y la buganvilia de (70.2, 7). Las diagonales llegan a la feria. El recorrido continúa por los espacios entre puestos y la vereda.
- **Jardines.** Hay 38 pimientos y dos palmeras dentro de la plaza. Se priorizó separar las copas y mantener los troncos fuera del maicillo. Cada cuadrante ofrece un bebedero y un basurero. Los 15 faroles se distribuyen por los bordes y paseos, con intervalos variables.
- **Alameda.** Otros cinco pimientos y cinco bancas alternan sobre cemento en X −14.5..18, Y 27..40. El conjunto suma 45 árboles con sombra propia.

## Calles y patrimonio

La maqueta B encuadra solo la plaza. La lámina ampliada anterior conserva la referencia de calles y alameda. El asfalto solo aparece como contexto exterior de la lámina anterior. San Martín conserva X 20..24 y Chacabuco Y −5..−1. Arturo Prat pasa a X 73..77 y Gabriela Mistral a Y 41..45, con cruce abierto hacia el oeste. Se descarta el cierre anterior ante la torre. La posición de referencia de la torre en (17, 46), con escala (1.35, 1.2), es una propuesta para liberar el cruce. La lámina omite las demás fachadas. La ubicación definitiva de Municipalidad, Teatro y tiendas corresponde al plano urbano.

## Integración del CSV

161 nombres únicos, nueve columnas originales y rutas relativas a Assets/_Projet. Las dos filas REF_ ubican objetos existentes y deben omitirse al instanciar. Quedan 159 filas de composición. No duplicar los hitos ni editar sus PNG o metadatos.

- Renderizar a 16 px por unidad, Point y sin compresión. Usar centro para suelo, sombras, jardinera y pileta, y centro inferior para el resto. Orden ascendente de sortingOrder y, en empate, de norte a sur.
- **Escala necesaria.** Los 24 árboles con sufijo _Joven y sus sombras usan 0.75 en ambos ejes visuales. Aplicar al hijo gráfico sin escalar la caja. Los demás árboles usan 1. El rostro v5 conserva su PNG de 96 × 64 y pivote inferior en (49, 21). Su tamaño visual CSV de 7.5 × 5 equivale a escala uniforme 1.25. El pedestal parte de (49, 19.8) y la jardinera se centra en (49, 20). La columna de tamaño indica el lienzo visual para none y la caja en unidades de mundo para box. El importador deberá interpretar el sufijo para reproducir las separaciones.
- Las cajas parten de Y hacia arriba, salvo la caja de la pileta centrada en (35, 25.2) y el escenario con BoxCollider2D de 5.4 × 2 centrado en (49, 5.2), orden 8 y GUID cb3d8148638a480da9a7a1abceb1c836.
- Se montaron seis paños nuevos en Candidatos/Plaza_V2 con las texturas existentes a densidad nativa. Vereda, jardín, diagonales, cruz, explanada y alameda tienen versiones de día, amanecer, atardecer y noche. El anillo se reutiliza intacto.

## Control de la revisión B

El primer montaje dejó al rostro pequeño frente al diámetro de 14 casillas. Al ampliar el gráfico un 25 % se distingue el perfil desde la vista general. Se ajustaron las palmeras, los faroles y las bancas para separar sus siluetas. La pileta ocupa un segundo círculo de menor tamaño en el noroeste. La feria conserva el peso visual del sur.

Se releyeron las 161 filas y sus rutas. Dentro de la plaza se comprobaron 92 cajas sin cruces y los píxeles con alfa mayor que cero a 16 PPU. Solo se superponen las capas del conjunto de jardinera, pedestal y rostro. La lámina diurna de 2944 × 2432 usa ampliación 4× por vecino más cercano. Los seis candidatos nuevos son diurnos. Quedan pendientes las variantes horarias, la colisión de la jardinera y las pruebas de paso en Unity. La escena permanece intacta.
