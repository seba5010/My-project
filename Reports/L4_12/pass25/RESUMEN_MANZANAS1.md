# MANZANAS1 — Vicuña, pasada 25 · 2026-12-17

## Generación

En `PlazaCompositionBuilder.VicunaCity2026.cs`, el plan de manzanas consume las celdas finales de CALLES2. Conserva el asfalto, añade el paseo de cemento de Chacabuco hasta Y = −6 y reserva la plaza, el entorno de la torre, el terminal, los paraderos, los senderos y el agua. Busca los bordes exteriores de la vereda en cuatro direcciones. Reserva primero las tiendas y los hitos, luego encaja módulos consecutivos por posición y comprueba su huella completa. Elimina del bake la casona suelta heredada `Casona_Colonial_1`.

El casco abarca X de −100 a 205 e Y de −95 a 168. Fuera del casco el hash selecciona candidatos dispersos. Un recorrido por componentes conexas de suelo entre vías identifica patios cerrados, descarta la región exterior y conserva el suelo existente. Cada plantación necesita 10×10 celdas libres. El plan mantiene el paso al terminal desde Arturo Prat.

`VicunaChunkCuller.cs` activa una de cuatro capas de fachadas según el reloj. Los tilemaps agrupan el dibujo y los sectores de 32×32 gestionan las cajas físicas. `VendorBuilding.cs` conserva el sólido 4×5 y sitúa el acceso y el regreso al lado de calle cuando el generador asigna una dirección urbana. Los demás vendedores mantienen el comportamiento anterior.

## Arte reutilizado

- En Art/Exterior/Facades se usan las casonas `facade_casona_colonial_vicuna` y `facade_casona_colonial_blanca`.
- En Art/Environment/SectoresV1 se usan `relleno_fachada_colonial_balcon`, `_porton`, `_reja`, `_zaguan` y `patio_parron`. El pimiento es `Resources/Decorations/decor_arbol_pimiento`.
- Se conservan las fachadas dedicadas de Municipalidad, Iglesia, Museo de Arte Sacro, Pueblito, Casa de la Cultura, Teatro, Cruz Verde y Hotel Terral. Los otros POI mantienen su identidad lógica y marcadores TODO_ARTE con fachadas sin letrero. El candidato de La Bilbaína en Documentation tiene PPU 100 y queda fuera del catálogo de juego.
- Se reutilizan las siete tiendas existentes y las cuatro etapas 160×128 del restaurante. La raíz y la puerta del restaurante de la ciudad conservan su posición. El frente de 10×8 queda entre Y = −14 y −6 con las antiguas alas desactivadas.

## Ubicaciones previstas

- Chacabuco, frente norte de la manzana sur hasta Y = −6. De oeste a este quedan Cruz Verde, Unimarc, Casa de la Cultura, Museo Entomológico, Panadería Tomás, Carnicería Bruno, restaurante, Condimentos, Verdulería Elena, BancoEstado y Pescadería Marina. Los centros X de las cinco tiendas son 45, 49, 64, 69 y 81.
- San Martín, borde oriental de la manzana oeste en X = 22. Quesería Sofía y Bazar Amelia pasan a raíces (20,12) y (20,18). Se alinean también Teatro y Municipalidad. Terral se proyecta más al norte.
- Gabriela Mistral, borde de vereda Y = 57. Iglesia, Museo de Arte Sacro, Pueblito, Café Zamora y Heladería La Bilbaína. El Cobre se proyecta al este. El resto de la leyenda usa la dirección, el eje compartido de CALLES2 y la proximidad a la referencia OSM. En cruces o direcciones incompletas la selección es aproximada.

## Verificación y riesgos

- Compilación externa con el compilador Roslyn del SDK .NET 10.0.401 y referencias locales de Bee. Assembly-CSharp y Assembly-CSharp-Editor terminaron con código 0. Los productos temporales quedaron en Temp/Manzanas1. Sin ejecutar Unity, generadores de Unity ni pruebas EditMode.
- Una simulación independiente con las celdas serializadas de CALLES2 y el JSON local estimó unas 1.560 fachadas de relleno, 29 manzanas con patio y 116 plantaciones. Ninguna huella simulada de relleno invadió asfalto o vereda. Son estimaciones previas al bake.
- Se añadió `Manzanas1_FachadasSolidasFueraDeCalzadaYVereda` en `VicunaCity2026EditModeTests.cs`. Comprueba ocupación, dibujo, patios y continuidad frente al restaurante. Se actualizaron los destinos BFS y se precalcularon las celdas bloqueadas con el mismo radio.
- Los dibujos son alzados frontales. La orientación se representa por el borde de contacto, el acceso y el espejo horizontal de módulos sin texto. No hay vistas traseras ni laterales completas de cada casa. Revisar la escala vertical de los remates de 3 a 6 tiles, los pasos irregulares próximos a (−81,−85) y (−90,102), los accesos de proveedores y las variantes horarias.
- Pendiente para Claude en la sesión licenciada del dueño. Hornear 05_Vicuna con BuildVicunaCity2026Batch, ejecutar EditMode, comparar 09 y 11, comprobar paraderos y revisar la transición de las capas día/noche. No se editó ninguna escena, PNG ni .meta durante esta pasada.

## Verificación de Claude — 2026-12-17
- Bake `BuildVicunaCity2026Batch` EXIT 0 (sesión del dueño). Capturas 09 y 11 revisadas: casco de ~30 manzanas con fachadas continuas y patios; tiendas reales en su calle.
- 1 fallo inicial: test antiguo `RestaurantScene_PV3_...` usaba la franja pre-CALLES2 de San Martín (X 18..26) sobre el pivote del Hotel Terral. Corregido para medir los bordes reales del sprite contra X 22..25 (eje 23.5). El hotel (X 16..22) queda pegado a la vereda.
- EditMode final: 1006 total, 1003 pass, 0 fail, 3 skip.
- Pendiente: periferia irregular aún dispersa; manzanas irregulares del norte sin relleno.
