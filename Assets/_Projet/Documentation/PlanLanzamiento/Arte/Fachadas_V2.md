# Fachadas V2 · 16 de diciembre de 2026

**Solo para revisión del dueño.** [Comparación a escala uniforme](Candidatos/Fachadas_V2/lamina_comparativa_escala_2x.png) · [Horarios y cierres](Candidatos/Fachadas_V2/horarios.png)

La comparación monta arco y puerta como referencia de materiales a igual escala de píxel. No es captura de Unity. Descartar para medidas la exportación inicial lamina_comparativa.png, comprimida verticalmente. Se conservan también prueba01 y revision02 como iteraciones. Tras revisarlas corregí la tilde de Bilbaína, reduje los reflejos sobre la mercadería y recuperé las flores del hotel.

## Referencia de 02_Restaurant

16 px por casilla. La fachada se arma por piezas. No se encontró una cubierta integral independiente. El alero del arco ocupa unos 7 px con tejas de paso 6 px. Contorno de 1 a 2 px en #14100E y #261610, teja #EE7A4A, maderas #6E4623, #915F32, #9A623A y #6C4026. Luz alta izquierda, herrajes dorados, vidrio azul con diagonales claras. El adobe y el estuco proceden de las propias fachadas. El muro superior usa tablas verticales, los laterales y el pie usan el borde de madera. La puerta lleva travesaño bajo y remate de latón. Se tomó una banda de 6 px para el basamento de tienda, sin imponerla a los edificios históricos.

El fotograma movimientos_rnchef_0 de PlayerAvatar_Chef mide 66 × 114 px. A escala local 0,168421 son 11,1 × 19,2 px. La puerta doble tiene 58 × 46 px visibles (2,4 alturas del chef), cada paño de vidrio ronda 16 px de alto. La tienda conserva entrada de 16 × 42 px (2,2 alturas) y vitrina de 26 × 31. En los hitos de dos niveles dentro de 80 px se conservan vanos menores. La puerta municipal mide 18 px de alto y no alcanza esa proporción. Se priorizó mantener el balcón y la huella.

|Objeto | Archivo en _Projet | GUID |
|---|---|---|
|Wall_Right, Wall_Bottom, Wall_Left | Art/Construction/border_restaurant_wall.png | e06ebdb3d19d4c0fb3755abfefd50b26 |
|Wall_Kitchen_Partition_Left, Wall_Kitchen_Partition_Right | Art/Construction/wall_kitchen_partition.png | f1321b0c54334e38b87182bd4c01a58e |
|Wall_Top_Right, Wall_Top_Left | Art/Construction/wall_wood_rustic.png | 0e78380064705766a748b5b1b60454ba |
|Door_Kitchen | Art/Construction/Doors/door_kitchen_closed.png | 2614ad046dcc48f2aeb0287031f2e77b |
|Puerta_Cerrada, Puerta_Cerrada, Puerta_Cerrada, Puerta_Cerrada, Puerta_Cerrada, Puerta_Cerrada, Puerta_Cerrada | Art/Construction/Doors/door_kitchen_rustic_closed.png | 98d78b5f8d6e4fb2adef79f6d9e578ed |
|Puerta_Abierta, Puerta_Abierta, Puerta_Abierta, Puerta_Abierta, Puerta_Abierta, Puerta_Abierta, Puerta_Abierta | Art/Construction/Doors/door_kitchen_rustic_open.png | 2f8068a95df74941b5bf72f2bfb5a596 |
|Entrance_Archway | Art/Environment/Decorations/arch_restaurant_entrance.png | 9df2403c4beb563b8ee25f8a29dc7ff6 |
|Entrance_DoubleDoors | Art/Environment/Decorations/door_restaurant_double.png | a5121fa5d3955f598322146c1733c95c |

## Inventario por SpriteRenderer y GUID

17 bases, 18 propuestas. La ruta indica el archivo efectivamente referenciado. VicunaCityWorldManager también contempla cargas desde Resources/Exterior y Resources/Decorations. El inventario cubre lo representado en escena, no los 45 puntos de investigación. Las dos interpretaciones de facade_comercio_vicuna_right se distinguen por sufijo.

|Identidad y objeto | Fuente y GUID | Candidato y lienzo | Diferencia observada |
|---|---|---|---|
|Teatro Municipal · Landmark_Teatro_Municipal | Art/Exterior/Facades/VicunaGeo2026/Candidatos/cand_facade_teatro_municipal_vicuna.png · 19d005bc68f64b3db8b6aac7547cffaa | cand_facade_teatro_municipal_vicuna · 96 × 80 | Accesos en sombra sin detalle. Se respetan pilastras y frontón. |
|Museo de Arte Sacro · Landmark_Museo_Arte_Sacro | Art/Exterior/Facades/VicunaGeo2026/Candidatos/cand_facade_museo_arte_sacro_vicuna.png · dc5c18960e5045a39fdaf87f3dd4441b | cand_facade_museo_arte_sacro_vicuna · 96 × 80 | Rejas oscuras y portada sin contraste. Se mantiene la cruz. |
|Municipalidad · Landmark_Municipalidad_Vicuna | Resources/Decorations/facade_municipalidad_vicuna.png · 3f4beedfc6f045539d2224727e80f89e | facade_municipalidad_vicuna · 96 × 80 | Huecos negros en planta baja y balcón oscuro. |
|Iglesia Inmaculada · Landmark_Iglesia_Inmaculada_Concepcion | Resources/Exterior/facade_iglesia_inmaculada_vicuna.png · 050afb0dbcc84d75adee0e716d1de1b2 | facade_iglesia_inmaculada_vicuna · 96 × 128 | Portón con poco contraste. Se conservan campanario, óculo y arco. |
|Hotel Terral & Spa · Hotel_Terral_and_Spa | Resources/Exterior/facade_hotel_terral_left.png · 38a9a7948bff46bea1591c223137e7d2 | facade_hotel_terral_left · 96 × 144 | Accesos opacos. Se retoma el acento floral. |
|La Bilbaína · Store_Heladeria_La_Bilbaina | Resources/Exterior/facade_comercio_vicuna_right.png · 5cf7f579ea3744228759d86ebdf6c055 | facade_comercio_vicuna_right_la_bilbaina · 96 × 144 | Mismo frente que la farmacia sin identificación. |
|Cruz Verde · Store_Farmacia_Cruz_Verde | Resources/Exterior/facade_comercio_vicuna_right.png · 5cf7f579ea3744228759d86ebdf6c055 | facade_comercio_vicuna_right_cruz_verde · 96 × 144 | Mismo frente que la heladería. Se distingue con cruz y rótulo verde. |
|Casa de la Cultura · Landmark_Casa_de_la_Cultura | Resources/Exterior/facade_casa_cultura_vicuna.png · ff133a79dd7a4855817943c3a6d58191 | facade_casa_cultura_vicuna · 96 × 80 | Acceso sin hojas definidas y vidrio gris. |
|Pueblito de Artesanos · Landmark_Pueblito_de_los_Artesanos | Resources/Exterior/facade_pueblito_artesanos_vicuna.png · 8dd097dba3c845cbbb9c402b146dacbd | facade_pueblito_artesanos_vicuna · 96 × 80 | Pasaje oscuro y texto diminuto. Se añaden luminarias interiores. |
|Casona blanca · Casona_Colonial_4, Casona_Colonial_2, Casona_Colonial_6 | Resources/Exterior/facade_casona_colonial_blanca.png · 1392b416af224bb1b9bad76a35be313c | facade_casona_colonial_blanca · 96 × 80 | Vanos superiores negros y puertas lisas. Se conserva el hueco transparente bajo tejas. |
|Casona colonial · Casona_Colonial_1, Casona_Colonial_5, Casona_Colonial_3 | Resources/Exterior/facade_casona_colonial_vicuna.png · 8e56c6d0989b449091acafc9b5a747e1 | facade_casona_colonial_vicuna · 96 × 80 | Puerta lisa y ventanas desaturadas. |
|Pescadería · Tienda_Pescaderia_Marina | Art/Exterior/Stores/store_pescaderia_lucas.png · 9ab1eefad13ca3888b2dc3c667204048 | store_pescaderia_lucas · 64 × 80 | Vitrina sin carpintería marcada. El objeto dice Marina y el archivo Lucas. Se rotula el rubro. |
|Carnicería Bruno · Tienda_Carniceria_Bruno | Art/Exterior/Stores/store_carniceria_bruno.png · 4a63772aab8279d6e9fe8a7f6380ca99 | store_carniceria_bruno · 64 × 80 | Escaparate sin marco profundo y rótulo desvaído. |
|Verdulería Elena · Tienda_Verduleria_Elena | Art/Exterior/Stores/store_verduleria_elena.png · 6e5532b59f103db9468fcbeb16d07a10 | store_verduleria_elena · 64 × 80 | Toldo reconocible pero puerta y zócalo planos. |
|Panadería Tomás · Tienda_Panaderia_Tomas | Art/Exterior/Stores/store_panaderia_tomas.png · 6735784ec7e86005a880551816499eab | store_panaderia_tomas · 64 × 80 | Falta relieve bajo teja y rotulación legible. |
|Especias · Tienda_Especias_Condimentos | Art/Exterior/Stores/store_especias_condimentos.png · 543622c6e5d1d0671ceae0773c625fbb | store_especias_condimentos · 64 × 80 | Estantes y puerta con escaso contraste. |
|Bazar Amelia · Tienda_Bazar_Amelia | Art/Exterior/Stores/store_bazar_amelia.png · 0700a20e9589c18781981717454a2779 | store_bazar_amelia · 64 × 80 | Vitrina pálida y franja sin lectura. |
|Quesería Sofía · Tienda_Queseria_Sofia | Art/Exterior/Stores/store_queseria_sofia.png · d3510539c52ec1ef6dad4f8a840879cc | store_queseria_sofia · 64 × 80 | Productos claros sobre vidrio claro. |

## Decisiones y controles

- R22. Según Investigacion_Vicuna_Unificada_2026.docx, La Bilbaína corresponde a Gabriela Mistral 383, Cruz Verde a Chacabuco 302, Terral Hotel & Spa a San Martín 387 y Casa de la Cultura a Chacabuco 334. La numeración queda en el inventario. No se inventaron placas para los demás. Los nombres de las siete tiendas siguen la escena y R21.
- Casona_Colonial_1 y Store_Heladeria_La_Bilbaina coinciden en posición local (56, 37). No asumir que todas las casonas están al sur. No se corrigieron coordenadas.
- R21. Tiendas de 64 × 80 px para 4 × 5, pivote inferior central y collider sólido de 4 × 5 con desplazamiento (0, 2,5) como objetivo de integración. No se modificaron ni probaron colisionadores. Importación futura a 16 PPU, Point, sin compresión.
- Pillow a 4× con reducción Lanczos sobre la base existente. Se preservó el alfa original, incluidas sombras y discontinuidades. Los cambios de día son propuestas independientes. R33 aplica gradación de color sin desplazar píxeles. Orden de horarios.png por fila igual al inventario, columnas día, dawn, sunset, night_lit, night_unlit, closed y closed_lit. Horas de corte 05:00, 08:30, 18:00 y 20:30. La diferencia entre noches se limita a máscaras de vidrios y luminarias.
- R9. Postigos con herrajes para las siete tiendas, los dos comercios y el acceso artesanal. Cada cierre tiene sus cuatro fases y un alias closed_lit. El hotel se considera alojamiento con acceso permanente. Los hitos cívicos y residencias usan noche sin luz para reposo.
- Se reabrieron los 150 PNG de estados y se comprobó igualdad de tamaño y alfa píxel por píxel con su base. Revisión visual fuera de Unity. No se editaron arte activo, escena, C#, CSV, maquetas ni patrimonio. Integración y respaldo en Arte/_Respaldo_Fachadas_V1 quedan pendientes de autorización.
