# Plaza Gabriela Mistral · Dirección de arte V1

**Villa del Chef / VDC-L6-01 / 15 de diciembre de 2026**  
Propuesta para revisión de Claude Code y aprobación visual del propietario. Alcance documental. La escena de referencia es `02_Restaurant.unity`, no la escena de pruebas con sufijo Plaza.

![Plano cenital de la plaza](maqueta_plaza_v1.png)

## Decisión de composición

Desde la entrada suroeste, la diagonal deja ver primero el agua entre las copas. Al llegar al cruce se descubre el rostro pétreo, con un atrio despejado para detenerse. La feria queda al oeste, el mote al este y la actividad cultural al sur. Conservar el silencio visual alrededor de la piedra incluso cuando estén abiertos los puestos.

Base documental en `Investigacion_Vicuna_Unificada_2026.docx`, §4, figura 6, referencia R05 y apartado del parque peatonal junto a la figura 12.1. Se toman la orientación de las cuatro calles, el recorrido bajo sombra, el paisaje de pimientos y palmeras, la piedra baja y el uso cultural temporal. El dibujo adapta esas relaciones a la grilla jugable. La pileta, los rubros de feria y las posiciones de cada especie son decisiones de diseño pendientes de aprobación, sin atribuirles ubicación histórica ni nombre comercial. Mantener los 45 hitos de R22 como referencia para cualquier trabajo exterior posterior.

**Conflicto que debe resolver L6-03.** El escenario guardado está en (42.27,20.22), orden 8. R24 y el encargo fijan (42,6). La propuesta requiere liberar antes esa posición de farol y pircas, conservar el GUID `cb3d8148638a480da9a7a1abceb1c836` y comprobar el BoxCollider2D de 5.4 × 2, desplazamiento (0,-0.8). Incorporar la pileta solo tras despejar el emplazamiento norte. El memorial v5 queda en (42,14), orden 9. La Torre Bauer v4 permanece fuera de cuadro en (19.22,24.83), orden 14. Ambas piezas, fuentes, copias, variantes, pivotes y metadatos quedan excluidos de toda edición y gradación. La lámina utiliza el sprite activo del memorial solo para lectura.

## Diagnóstico en cinco observaciones

1. **Suelo sin jerarquía.** Las capturas UAT del 21 de octubre, casos 13 y 09 a 1920×1080, muestran paños cálidos y una cruz de piedras con mucho contraste. Hoy 348 de los 350 renderizadores PlazaTile guardados usan el mismo cemento, incluso en los órdenes −5, −4 y −3. Cambiar de capa por sí solo no dibuja un recorrido. Las otras dos piezas de asfalto están en X=56, fuera del recinto solicitado.
2. **Densidad mal distribuida.** Cuatro bancas y cuatro pircas comparten (37,47) × (10,18), con macetas a una unidad. A la vez hay grandes paños sin transición. Mantener juntas banca y sombra, con la piedra limitada al borde del jardín.
3. **Vegetación y apoyo.** Hay seis pimientos y cuatro palmeras en la serie de plaza, con algunas anclas más allá de X=54. Falta un suelo verde que explique dónde arraigan. En la evidencia histórica `evidence_02_vicuna_plaza_matias_caches.png` las fachadas se leen aisladas. Dar continuidad a la vereda hasta el zócalo y sumar oclusión bajo los apoyos sin cubrir puertas. Revisar también Casona 1 y La Bilbaína, ambas guardadas en (56,37).
4. **Competencia entre focos.** Los pimientos de (38,14) y (46,14) y las pircas de (40,14) y (44,14) encajonan el memorial. La pileta existe como arte, pero el constructor principal no la coloca. Separar agua azul, piedra cálida y fondo verde en profundidad, con el contraste más alto en el agua y los detalles del rostro.
5. **Vida sin destinos fiables.** El generador de peatones admite pausas y asiento. La escena deja vacías las listas de plaza, retorno y bancas. El recorrido predeterminado cruza de (30,4) a (54,6) y el supuesto retorno termina en (40,0), lejos de la puerta. Las paradas deben corresponder a muebles y los recorridos deben evitar atravesar el escenario.

## Lectura del código y del estado guardado

`Scripts/Urban/VicunaCityWorldManager.cs` · Awake, BuildOrRebuildCity, BuildCentralPlaza, BuildLandmarksAndFacades, BuildBotanicalLandscape, BuildStreetFurniture, SetupPedestrianLife y CityToWorld. En la escena, buildOnStart=0 y plazaOnly=0. La reconstrucción es condicional y omite contenido ya horneado. Con centro (42,14), tamaño 28×28 y unidad 1, **solo para las entradas del generador** sumar 2 a X y mantener Y. Las coordenadas del anexo y del plano ya están en unidades de escena.

| Sistema | Lectura del generador en coordenadas de escena | sortingOrder |
|---|---|---|
| Base y bulevar | floor_cement_vicuna, respaldo floor_vereda_vicuna. Base continua con exclusión del restaurante y franja este hasta X=18 | −60 / −55 |
| Plaza | floor_vereda_vicuna en X=27..57, Y=0..28 paso 2, borde de dos bandas e interior. road_cobblestone_elqui en X=37..47, Y=8..20 paso 2 y cruz X=42,44 con Y=0..28 y Y=14,16 con X=28..56 | −5 / −4 / −3 |
| Perímetro | floor_solera_vicuna en X=26,58 e Y=0,28. San Martín y Prat centradas en X=24,60. Mistral, Chacabuco e Infante en Y=31,−3,−18. road_asphalt_vicuna con alternativas, vereda de cemento y road_crosswalk_vicuna en X=24,60 e Y=27,35,1,−7,−14,−22 | solera −4, vía −6, vereda y cruce −5 |
| Hitos | memorialPlazaOverride (42,14), escenarioPlazaOverride (42,6), decor_carrito_feria_elqui (50,14), torreBauerOverride o decor_torre_bauer (18.5,30.5) | 9 / 8 / 7 / 14 |
| Piedra y flor | decor_pirca_elqui en {34,50}×{8,20}, {40,44}×14, {37,47}×{10,18}, {42,43}×{6,22}. decor_planter_bougainvillea en {36,48}×{10,18} a 0.8 | 4 / 5 |
| Ciudad completa | decor_arbol_pimiento en {33,51}×{6,22} y {38,46}×14, decor_palmera_patrimonial_vicuna en {30,54}×{3,25}. Faroles centrales en (42,22) y (42,6), bancas interiores en {37,47}×{10,18}, {31,53}×14 y {38,46}×{6,22} | 13 / 14 / 9 / 6 |

En plazaOnly se omiten las rutinas de fachadas, botánica y mobiliario. El modo completo intenta siete tiendas a X=17.5 desde Y=11 con paso −2.2. La tabla final registra las instancias encontradas y sus diferencias con el código. No regenerar la ciudad para aplicar el plano.

`PlazaGabrielaMistralManager.cs` ofrece una vía independiente basada en configuración. plazaFloorSprite local (0,0) a −5 y centralFountainSprite mundial (0,0) a 5. GetWorldPos usa directamente las coordenadas configuradas para statueSprite 10, street_lamp_vicuna 8, treeSprites[0] 12, benchSprite 4 y standSprite 6. No sumar esta vía al horneado. `StreetSanMartinManager.cs` y `StreetGabrielaMistralManager.cs` también dependen de streetConfig, con cobblestoneSprite local (0,0) a −6 y sidewalkSprite (0,1) a −5. Sus posiciones de grilla se convierten 1 a 1.

**Biblioteca revisada.** Art/Environment/Decorations contiene 25 PNG y 25 .meta. Además de los que aparecen en el anexo, reservar decor_pileta_mistral (96×64), decor_carrito_feria_elqui_closed y street_lamp_vicuna_lit para referencia o reutilización. Los archivos activos decor_monumento_mistral, decor_torre_bauer y decor_torre_bauer_night_lit siguen protegidos. No incorporar el camión, puertas, arco, farol genérico ni halos de la biblioteca al parque.

## Grilla propuesta y capas

X=26..54, Y=2..28, norte arriba. Superficie continua de 28×26 unidades, sin asfalto ni pintura vial. En el plano 40 px representan una unidad. Las coordenadas de objetos indican centro inferior visual salvo indicación expresa. Convertir según pivote real al integrar. Los sprites se muestran a 2.5× respecto a 16 PPU. Las áreas verdes y los recuadros son símbolos cartográficos.

| Zona | Especificación para L6-03 |
|---|---|
| Jardines | Partir de [28,52]×[4,26]. Recortar los paseos, diagonales, explanada [38,46]×[5.5,24.5] y descansos que define la máscara del script. Resolver puntas pequeñas con borde continuo. Conservar un paseo exterior de 2 u. |
| Cruz | Eje E–O Y=12 y N–S X=37 de 3 u. El eje desplazado permite pasar sin cruzar el memorial. Retorno por X=47 de 2.5 u y por Y=24 de 2 u. Diagonales de 2.1 u desde (27,3) a (37,12), (53,3) a (47,12), (27,27) a (37,25) y (53,27) a (47,20). |
| Centro cívico | Pileta 6×4, pivote central (42,20), pie Y=18. Memorial y escenario de 6×4 con pivote inferior. Conservar aproximación al rostro desde (42,13) y público al sur del escenario en (42,3.5). |
| Sombra | Pimientos (29.3,7.4), (34.6,14), (29.4,14), (50,18.6), (51.5,8.6), (44.5,21.9). Palmeras (28.2,20), (51.8,20), (34.7,4.3), (49,4). Sombra moteada al SE sobre suelo y paseo. |
| Descanso | Bancas (32,15.5), (31.7,9.8), (49.7,10), (50,18), (33,24.4). Sentarse desde el frente con reserva individual. Dejar espacio para levantarse. |
| Iluminación | Faroles (28,10), (35,10), (38.7,9.8), (45.3,9.8), (52.5,10), (35.4,17.5), (48.5,23). Buganvilias (38.9,17.5), (45.2,17.5), (38,6), (46,6). |
| Feria | Dos huellas centradas en (30.5,22) y (33.7,22), mostradores al sur. Interacción en Y=20. Carro de mote en (50,15), compra en (50,14). El carro rayado del plano muestra la escala de referencia. Mantener las esperas fuera del cruce. |

Conservar cemento de base −60, bulevar −55 y el pavimento peatonal continuo. En la plaza usar cemento −5, césped −4, bordes y juntas −3, sombras −2. Evitar duplicar paños opacos. Mantener mobiliario 5–7, escenario 8, memorial y faroles 9, árboles 13–14. Probar oclusión por pie del personaje en troncos y faroles, sin modificar patrimonio. Fuera del perímetro respetar la red R16/R25, los cuatro WorldBounds y la exclusión completa R18 de X=−8.5..8.5, Y=−11.5..5. Ningún fondo sobre el restaurante.

## L6-02 · Arte nuevo por prioridad

| Prioridad | Candidato y tamaño final por pieza | Tratamiento | Fases |
|---|---|---|---|
| P0 | plaza_cesped 32×32, cuatro teselas conectables | Briznas en grupos irregulares, claros secos y verde olivo. Evitar repetición alineada | A |
| P0 | plaza_borde_andesita 32×32, rectos, interiores, exteriores, diagonales y remates | Piedra gris baja, bisel iluminado y junta oscura hacia el césped | A |
| P0 | plaza_sombra_copa 80×40 y plaza_contacto 48×16 | Luz filtrada por follaje y apoyo modular para bancos, puestos y zócalos. No duplicar sombras horneadas | A |
| P1 | plaza_feria_telar y plaza_feria_greda, 48×48 cada uno | Madera ensamblada, toldo tejido, letrero legible, textiles o cerámica. Arpillera atada al cerrar | B |
| P1 | plaza_carro_mote 48×48 | Ruedas con radios, latón, dispensador transparente ámbar y letrero MOTE CON HUESILLO. Cubierta de cierre independiente | B |
| P2 | plaza_agua_destello 96×64, cuatro cuadros | Reflejos discretos alineados con la pileta existente, sin pintar sobre su PNG | A |

**R33 y §9.6.** A corresponde a cuatro versiones por pieza. Amanecer 05:00–08:30 `_dawn` lavanda y oro pálido, base 08:30–18:00, tarde 18:00–20:30 `_sunset` ámbar, noche 20:30–05:00 `_night` índigo. Mantener el cemento neutro. B conserva las tres primeras y separa el cierre físico del color. Sobre la misma versión cerrada aplicar `_night_lit` de 20:30 a 23:30 con luz interior de 2400 K y `_night_unlit` hasta las 05:00. Solo gradación entre fases de un mismo estado, sin alterar geometría, alfa ni detalle. Sin parches negros. Evitar doble tinte con luz global.

Todos los candidatos a 16 PPU, RGBA, Point, sin compresión, producción interna ≥4× y reducción Lanczos. Luz superior izquierda, 4–6 tonos como mínimo por material y microtextura. Para vegetación exigir riqueza botánica de la regla 8 y verificar recuento cromático por conjunto continuo. Aprobar candidatos antes de sincronizar Art y Resources. Reutilizar pileta, bancas, faroles, pimientos, palmeras y macetas. No se solicita redibujar ninguno.

## Movilidad y comprobación

- **Llegada.** Desde Entrance_DoubleDoors (0,4.75) salir al norte hasta Y=6.5 y avanzar al este por fuera del restaurante. Buscar el paso libre hacia la acera oeste de San Martín por el bulevar, bajar hasta Y=1, cruzar por (24,1) y entrar por (27,2). Inspeccionar la continuidad entre tiendas, solera X=18 y vereda antes de fijar nodos. Alternativa norte por (24,27). No abrir un paso a través de una fachada.
- **Paseos.** Enviar paseantes por (27,3) → (37,12) → (37,24) → (47,24) → (47,12) → (27,12) → (27,3). Ramal de feria desde (37,20) y de compra desde (47,14). Para retorno usar los mismos cruces hasta la puerta y probar el atajo de L6-04. Las líneas punteadas son itinerarios sugeridos, pendientes de navegación real.
- **Población.** VicunaPedestrianSpawner usa hasta 10 activos cada 4 s en ciudad, 6 cada 2 s en plazaOnly. Marcha base 1.6 ± 0.3 u/s. En escena hay probabilidad de asiento 0.3, pausa 0.15 durante 1.5–4 s y asiento de 8 s. Probar primero con esos valores. Sustituir listas vacías por nodos vinculados a las bancas, alternar feria matinal, sombra al mediodía y público vespertino. Evitar colas en los ejes.
- **Pruebas pendientes.** Colisionar solo contra bases sólidas, nunca copas ni sombras. Asegurar al menos 2 u libres en rutas secundarias, comprobar esquinas con dos peatones y jugador y validar que el escenario no corte el paseo sur. Medir ida y regreso a cada destino con joystick y teclado, registrar tiempo máximo y exigir cero atascos. Comprobar suelo continuo, límites, lectura y oclusión a 07:00, 13:00, 19:00 y 22:00 en 1920×1080 y 2400×1080, más cierre a las 02:00. Revisión visual del propietario en L6-07.

## Reproducción y anexo de escena

Con Python 3.10+ y Pillow ejecutar `python tools/maqueta.py` desde esta carpeta. El script lee imágenes locales y genera únicamente `maqueta_plaza_v1.png`. No requiere Unity.

Inventario de SpriteRenderer serializados del entorno por familia, leído de GameObject, Transform y GUID de sprite. Coordenadas locales de anclas, sin inferir visibilidad ni extensión del collider. Cada bloque X × Y combina ambos conjuntos. El separador · distingue bloques, / indica paso inclusivo y * agrupa sufijos numéricos. Las cantidades cuentan instancias, incluidas coincidencias. El nombre del sprite omite .png.

| Objeto | Sprite | sortingOrder | Cantidad | X × Y |
|---|---|---:|---:|---|

|Arbol_Calle_Elqui | decor_arbol_pimiento | 12 | 12 | 36,48 × -1,31 · 25,59 × 4..28 / 8 |
|Arbol_Pimiento_Elqui | decor_arbol_pimiento | 13 | 6 | 38,46 × 14 · 52.55 × 21.02 · 54.31 × 26.3 · 33 × 6,22 |
|ArturoPrat_Curb_East | floor_solera_vicuna | -4 | 21 | 62 × -5..35 / 2 |
|ArturoPrat_Curb_West | floor_solera_vicuna | -4 | 21 | 58 × -5..35 / 2 |
|ArturoPrat_Road | road_asphalt | -6 | 44 | 59,61 × -6..36 / 2 |
|ArturoPrat_Road_South | road_asphalt | -6 | 8 | 58 × -22..-8 / 2 |
|ArturoPrat_Sidewalk_East | floor_cement_vicuna | -5 | 22 | 63.5 × -6..36 / 2 |
|ArturoPrat_Sidewalk_East_South | floor_cement_vicuna | -5 | 8 | 63.5 × -22..-8 / 2 |
|ArturoPrat_Sidewalk_West | floor_cement_vicuna | -5 | 22 | 57 × -6..36 / 2 |
|ArturoPrat_Sidewalk_West_South | floor_cement_vicuna | -5 | 8 | 55 × -22..-8 / 2 |
|Banca_Colonial_Vicuna | decor_banca_vicuna | 6 | 18 | 37,47 × 10,18 · 38,46 × 6,22 · 34,50 × 0.5,29.5 · 26.5,57.5 × 8,20 · 31,53 × 14 |
|Bollard_ArturoPrat | street_bollards_vicuna | 5 | 10 | 57.8 × -4..32 / 4 |
|Bollard_Chacabuco_Sur | street_bollards_vicuna | 5 | 10 | 24..60 / 4 × -3.8 |
|Bollard_GabrielaMistral_Norte | street_bollards_vicuna | 5 | 10 | 24..60 / 4 × 29.8 |
|Bollard_SanMartin | street_bollards_vicuna | 5 | 10 | 26.8 × -4..32 / 4 |
|Casona_Colonial_1 | facade_casona_colonial_vicuna | 11 | 1 | 56 × 37 |
|Casona_Colonial_2 | facade_casona_colonial_blanca | 11 | 1 | 63.5 × 24 |
|Casona_Colonial_3 | facade_casona_colonial_vicuna | 11 | 1 | 63.5 × 14 |
|Casona_Colonial_4 | facade_casona_colonial_blanca | 11 | 1 | 63.5 × 4 |
|Casona_Colonial_5 | facade_casona_colonial_vicuna | 11 | 1 | 50 × -7.5 |
|Casona_Colonial_6 | facade_casona_colonial_blanca | 11 | 1 | 34.65 × -7.5 |
|Chacabuco_Road | road_asphalt | -6 | 46 | 22..66 / 2 × -4,-2 |
|Chacabuco_Sidewalk_North | floor_cement_vicuna | -5 | 23 | 22..66 / 2 × 0 |
|Chacabuco_Sidewalk_South | floor_cement_vicuna | -5 | 23 | 22..66 / 2 × -7.5 |
|City_TrashBin | city_trash_bin | 6 | 12 | 40 × 0.5,29.5 · 36 × 6,22 · 48 × 0.5,6,22,29.5 · 26.5,57.5 × 10,26 |
|Crosswalk | road_crosswalk_vicuna | -5 | 4 | 24,60 × 1,27 |
|Decor_Escenario_Plaza_Mistral | cand_decor_escenario_plaza_mistral | 8 | 1 | 42.27 × 20.22 |
|GabrielaMistral_Road | road_asphalt | -6 | 46 | 22..66 / 2 × 30,32 |
|GabrielaMistral_Road_West_\* | road_asphalt | -50 | 17 | -14..18 / 2 × 31 |
|GabrielaMistral_Sidewalk_North | floor_cement_vicuna | -5 | 23 | 22..66 / 2 × 36 |
|GabrielaMistral_Sidewalk_South | floor_cement_vicuna | -5 | 23 | 22..66 / 2 × 28 |
|GabrielaMistral_Solera_N_West_\* | floor_solera_vicuna | -45 | 17 | -14..18 / 2 × 33.5 |
|GabrielaMistral_Solera_S_West_\* | floor_solera_vicuna | -45 | 17 | -14..18 / 2 × 28.5 |
|GabrielaMistral_Vereda_N_West_\* | floor_cement_vicuna | -55 | 17 | -14..18 / 2 × 35 |
|GabrielaMistral_Vereda_S_West_\* | floor_cement_vicuna | -55 | 17 | -14..18 / 2 × 27 |
|Hotel_Terral_and_Spa | facade_hotel_terral_left | 12 | 1 | 18.39 × 8.16 |
|Infante_Road_Asphalt | road_asphalt | -6 | 29 | 18..74 / 2 × -18 |
|Infante_Road_West_\* | road_asphalt_vicuna | -50 | 17 | -14..18 / 2 × -18 |
|Infante_Sidewalk_North | floor_cement_vicuna | -5 | 29 | 18..74 / 2 × -15 |
|Infante_Sidewalk_South | floor_cement_vicuna | -5 | 29 | 18..74 / 2 × -21 |
|Infante_Solera_N_West_\* | floor_solera_vicuna | -45 | 17 | -14..18 / 2 × -15.5 |
|Infante_Solera_S_West_\* | floor_solera_vicuna | -45 | 17 | -14..18 / 2 × -20.5 |
|Infante_Vereda_N_West_\* | floor_cement_vicuna | -55 | 17 | -14..18 / 2 × -14 |
|Infante_Vereda_S_West_\* | floor_cement_vicuna | -55 | 17 | -14..18 / 2 × -22 |
|Landmark_Casa_de_la_Cultura | facade_casa_cultura_vicuna | 12 | 1 | 40 × -7.5 |
|Landmark_Iglesia_Inmaculada_Concepcion | facade_iglesia_inmaculada_vicuna | 15 | 1 | 30.46 × 37 |
|Landmark_Municipalidad_Vicuna | facade_municipalidad_vicuna | 12 | 1 | 18.17 × 21.76 |
|Landmark_Museo_Arte_Sacro | cand_facade_museo_arte_sacro_vicuna | 13 | 1 | 36 × 37 |
|Landmark_Pueblito_de_los_Artesanos | facade_pueblito_artesanos_vicuna | 13 | 1 | 46 × 37 |
|Landmark_Teatro_Municipal | cand_facade_teatro_municipal_vicuna | 13 | 1 | 18.42 × 13.23 |
|Landmark_Torre_Bauer | cand_torre_bauer_almenada_v4 | 14 | 1 | 19.22 × 24.83 |
|Maceta_Bougainvillea_Plaza | decor_planter_bougainvillea | 5 | 4 | 36,48 × 10,18 |
|ManzanaSur_Patio_Empedrado | floor_cement_vicuna | -6 | 30 | 26..54 / 2 × -14,-12 |
|ManzanaSur_Vereda_Casonas | floor_cement_vicuna | -5 | 30 | 26..54 / 2 × -10,-8 |
|MarketExpansion_Boundary_Solera | floor_solera_vicuna | -4 | 10 | 18 × -12..6 / 2 |
|MarketExpansion_Ground_Cement | floor_cement_vicuna | -55 | 50 | 9..17 / 2 × -12..6 / 2 |
|Memorial_Plaza_Reviewed_Override | cand_memorial_rostro_mistral_v5 | 9 | 1 | 42 × 14 |
|Palmera_Patrimonial_Vicuna | decor_palmera_patrimonial_vicuna | 14 | 4 | 54.36 × 11.48 · 54 × 3 · 30 × 3,25 |
|Pirca_Elqui | decor_pirca_elqui | 4 | 12 | 34,50 × 8,20 · 40,44 × 14 · 37,47 × 10,18 · 42,43 × 6 |
|Planter_Bougainvillea | decor_planter_bougainvillea | 5 | 20 | 26.5,57.5 × 10,18,26 · 32,52 × 0.5,10,18,29.5 · 36,48 × 3,25 · 28,56 × 14 |
|PlazaTile_Borde | floor_cement_vicuna | -5 | 108 | 27,29,55,57 × 0..28 / 2 · 31..53 / 2 × 0,2,26,28 |
|PlazaTile_Central | floor_cement_vicuna | -4 | 42 | 37..47 / 2 × 8..20 / 2 |
|PlazaTile_EjeEO | floor_cement_vicuna | -3 | 14 | 28..54 / 2 × 14 |
|PlazaTile_EjeEO | road_asphalt_vicuna | -3 | 1 | 56 × 14 |
|PlazaTile_EjeEO_2 | floor_cement_vicuna | -3 | 14 | 28..54 / 2 × 16 |
|PlazaTile_EjeEO_2 | road_asphalt_vicuna | -3 | 1 | 56 × 16 |
|PlazaTile_EjeNS | floor_cement_vicuna | -3 | 15 | 42 × 0..28 / 2 |
|PlazaTile_EjeNS_2 | floor_cement_vicuna | -3 | 15 | 44 × 0..28 / 2 |
|PlazaTile_Interior | floor_cement_vicuna | -5 | 140 | 37..47 / 2 × 2,4,6,22,24,26 · 29,31,33,35,49,51,53,55 × 2..26 / 2 |
|Plaza_Curb_East | floor_solera_vicuna | -4 | 14 | 58 × 1..27 / 2 |
|Plaza_Curb_West | floor_solera_vicuna | -4 | 14 | 26 × 1..27 / 2 |
|SanMartin_Curb_East | floor_solera_vicuna | -4 | 21 | 26 × -5..35 / 2 |
|SanMartin_Curb_West | floor_solera_vicuna | -4 | 21 | 22 × -5..35 / 2 |
|SanMartin_Road | road_asphalt | -6 | 44 | 23,25 × -6..36 / 2 |
|SanMartin_Road_South | road_asphalt | -6 | 8 | 22 × -22..-8 / 2 |
|SanMartin_Sidewalk_East | floor_cement_vicuna | -5 | 22 | 27 × -6..36 / 2 |
|SanMartin_Sidewalk_East_South | floor_cement_vicuna | -5 | 8 | 25 × -22..-8 / 2 |
|SanMartin_Sidewalk_West | floor_cement_vicuna | -5 | 22 | 18 × -6..36 / 2 |
|SanMartin_Sidewalk_West_South | floor_cement_vicuna | -5 | 8 | 18 × -22..-8 / 2 |
|Store_Farmacia_Cruz_Verde | facade_comercio_vicuna_right | 12 | 1 | 29.14 × -5.95 |
|Store_Heladeria_La_Bilbaina | facade_comercio_vicuna_right | 12 | 1 | 56 × 37 |
|Store_store_carniceria_bruno | store_carniceria_bruno | 10 | 1 | 17.5 × 11 |
|Store_store_especias_condimentos | store_especias_condimentos | 10 | 1 | 17.5 × 8.8 |
|Store_store_panaderia_tomas | store_panaderia_tomas | 10 | 1 | 17.5 × 6.6 |
|Store_store_pescaderia_lucas | store_pescaderia_lucas | 10 | 1 | 17.5 × 2.2 |
|Store_store_verduleria_elena | store_verduleria_elena | 10 | 1 | 17.5 × 4.4 |
|StreetLamp_Vicuna | street_lamp_vicuna | 9 | 33 | 26.5,57.5 × -2..30 / 4 · 37,47 × 1,27 · 32..56 / 8 × 0.5,29.5 · 39.93 × 26.76 · 42 × 6 |
|StreetSign_Vicuna | street_sign_vicuna | 7 | 10 | 40,48 × 0.5,29.5 · 26.5,57.5 × 0.5,14.5,29.5 |
|Street_Cart_Feria_Artesanal | decor_carrito_feria_elqui | 7 | 1 | 50 × 14 |
|Urban_Base_Cement_\* | floor_cement_vicuna | -60 | 1413 | -14,-12,-10,10,12,14,16,18,20,22,24,26,28,30,32,34,36,38,40,42,44,46,48,50,52,54,56,58,60,62,64,66,68,70,72,74 × -22..42 / 2 · -8..8 / 2 × -22,-20,-18,-16,-14,-12,6,8,10,12,14,16,18,20,22,24,26,28,30,32,34,36,38,40,42 |
|Urban_Base_Cement_South | floor_cement_vicuna | -60 | 75 | 20..76 / 4 × -22..-6 / 4 |

