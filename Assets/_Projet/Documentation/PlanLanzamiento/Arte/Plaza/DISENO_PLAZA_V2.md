# Diseño de la Plaza Gabriela Mistral: versión 2 (Dirección: Claude)

**Fecha:** 2026-12-16
**Motivo:** el propietario juzgó que la V1 se ve "horrible": 182 de sus 269 elementos son baldosas de cemento repetidas, sin jerarquía ni vida. La V2 busca una plaza **amplia, verde, sombreada y reconocible como Vicuña**.

## 1. Esencia de Vicuña (qué debe sentir el jugador)

- Una **plaza de armas colonial** del valle de Elqui: mucho verde y sombra de **pimientos (*Schinus molle*)** y **palmeras** frente a fachadas de adobe blanco y ocre bajo un cielo seco.
- Un **corazón cultural**: el monumento del **rostro reclinado de Gabriela Mistral** (protegido, v5) y la **pileta**.
- Una **esquina monumental**: la **Torre Bauer** roja junto a la **Municipalidad** (protegida, v4).
- Un **paseo artesanal**: puestos de **greda, telar, papaya y pisco**.
- **Bancas a la sombra, faroles de hierro y buganvilias fucsias**.
- **Escenario cultural** en (42, 6), fijado por R24.

## 2. Reglas que no se tocan

- Huella del restaurante (R18), red vial y soleras (R14, R16, R25), límites del mundo (R23).
- Plaza **peatonal** sin asfalto (R24).
- Torre Bauer y memorial de Mistral: **no se mueven ni se modifican** (patrimonio).
- Ningún asset original se reemplaza. Lo nuevo entra como candidato y lo aprueba el dueño.

## 3. Trazado (cuadrante X 26..54, Y 2..28)

La plaza usa **toda la manzana**, con una vereda perimetral de 1 casilla. Se siente más grande porque **se quitan la cuadrícula de cemento y los objetos sueltos**: el espacio se lee como parque y no como estacionamiento.

| Zona | Ubicación | Contenido |
|---|---|---|
| **Vereda perimetral** | anillo de 1 casilla | Baldosa gris R14 con borde de andesita hacia el césped. |
| **Ejes en cruz** | N–S en X=40 y E–O en Y=15, 3 casillas de ancho | Sendero de **adoquín peatonal claro** (nuevo, no cemento) con bordes de andesita. |
| **Diagonales** | 4 senderos de 2 casillas desde las esquinas al centro | Maicillo o tierra compactada clara, típico de las plazas chilenas. Rompen la cuadrícula y le dan realismo. |
| **Centro** | círculo de unos 8×8 en (40, 15) | **Pileta** al centro, anillo de adoquín y 4 bancas mirando a la pileta. |
| **4 jardines** | cuadrantes entre ejes y diagonales | **Césped** con bordes; 2 o 3 **pimientos** por jardín en grupos irregulares, no en filas; 1 o 2 **palmeras** cerca de los ejes; **buganvilias** en las esquinas; sombra de copa bajo cada árbol. |
| **Memorial de Mistral** | jardín NO, mirando al eje E–O | Sobre un **pedestal de piedra con placa**, rodeado de flores y 2 bancas. |
| **Paseo artesanal** | borde sur, a lo largo de Y≈4..7, sin tapar el escenario | 4 a 6 puestos alineados: greda, telar, papaya, pisco, dulces y artesanía de cobre. Toldo de colores en fila. |
| **Escenario cultural** | (42, 6), fijo | Con explanada de adoquín delante y bancas en semicírculo. |
| **Faroles** | cada 5 o 6 casillas a lo largo de los ejes y del perímetro | Farol colonial (`street_lamp_vicuna`). |
| **Basureros y bebederos** | 1 por cuadrante, junto a las bancas | — |

**Densidad:** unos 30 árboles en total, alrededor de 60 % de césped, 25 % de senderos y 15 % de mobiliario.

## 4. Entorno inmediato (esquina de la Torre)

- **Torre Bauer**: fija, no se mueve.
- **Municipalidad**: queda **pegada a la Torre**, como en el Vicuña real, sin solaparse (al menos 4,5 de distancia entre centros, según el test).
- **Tienda "Plantas Sofía"**: se mueve hacia el **oeste**, al hueco libre entre "Equipo Amelia" y la Torre. Elección de Dirección, opción A.
- **Calle que termina en la Torre** (R25): se completa el cruce o se cierra con vereda y solera, para que ninguna calle termine en el aire.

## 5. Arte nuevo que necesita la V2 (Codex)

Todos los assets van como candidatos en `Candidatos/Plaza_V2/`, con estándar premium (reglas 6–8), supersampling 4× y sus variantes `_dawn`, `_sunset` y `_night` (R33):

1. **Tiles autoencajables de césped** (centro, bordes y esquinas).
2. **Adoquín peatonal claro** con borde de andesita.
3. **Maicillo** para las diagonales.
4. **Anillo de la pileta.**
5. **Pedestal con placa** para el memorial, sin tocar el rostro.
6. **Pimiento** en 2 o 3 variantes de tamaño y orientación, reutilizando el estándar del árbol aprobado.
7. **Puestos artesanales** de papaya, pisco, dulces y cobre, que faltan.
8. **Bebedero.**

## 6. Ejecución

1. **Codex:** el arte del §5 y el plano `PLANO_COMPOSICION_PLAZA_V2.csv`, con el mismo formato que V1, siguiendo este trazado. Agrega una maqueta PNG.
2. **Claude:** revisa la maqueta frente a este diseño y la aprueba o la corrige. Después la muestra al dueño.
3. **Antigravity:** `PlazaCompositionBuilder` lee V2, reemplaza la composición V1 en la escena y mueve la Municipalidad y la tienda Sofía según el §4. Hace las pruebas de regresión: posiciones clave, sin asfalto en la plaza y escenario en (42, 6).
4. **Claude:** capturas de antes y después a las 07, 13, 19 y 22 h para el dueño.

## 7. Corrección de Dirección (2026-12-16)

El memorial protegido ya está en la escena en **(42, 14)**, en el cruce de ejes. **No se mueve.**

- El **centro de la plaza es el memorial**: anillo de adoquín, cantero de flores, pedestal con placa y 4 bancas mirando al rostro.
- La **pileta** pasa al **jardín sureste**, en el centro de ese cuadrante, con su propio anillo y 2 bancas.
- Los ejes en cruz se alinean con el memorial: N–S en X=42 y E–O en Y=14.
- Esta corrección prevalece sobre lo que diga el §3 en conflicto.

## 8. Ampliación de la plaza (decisión del dueño, 2026-12-16)

El dueño encontró la plaza **muy comprimida** y pidió agrandarla. Esta sección reemplaza los límites anteriores (X 26..54, Y 2..28 = 28×26 casillas).

- **Nuevo cuadrante peatonal:** X 26..72, Y 2..40 (**46×38 casillas**, unas 2,4 veces el área anterior).
- **Lados que no se mueven:** el oeste (Calle San Martín) y el sur (Calle Chacabuco), porque ahí están el restaurante y su corredor.
- **Lados que se mueven:**
  - **Calle Arturo Prat** (este) pasa a X 73..77, con sus fachadas en X 78..88.
  - **Calle Gabriela Mistral** (norte) pasa a Y 41..45, con la Torre Bauer, la Municipalidad y el Teatro al norte (Y 46..58). Su tramo oeste (X −14.5..18) también sube a Y 41..45 y sigue cruzando San Martín (R25).
  - La franja que queda libre al oeste de San Martín (Y 27..40) se convierte en una **alameda**: vereda de cemento con una hilera de pimientos y bancas.
- **Límites del mundo:** X −14.5..90.5 y Y −22.5..60.5. Todo lo que quede dentro debe estar pavimentado (R25).
- **Pileta y memorial:** queda la versión de la maqueta. La **pileta va al centro**, en (49, 21), y los ejes en cruz pasan por X=49 y Y=21. El **memorial de Gabriela Mistral va al jardín noroeste**, mirando hacia la Torre Bauer. Solo cambia su posición en la escena; el PNG y su .meta están protegidos y no se tocan.
- **Escenario:** pasa al jardín sur, centrado en (49, 6), con sortingOrder 8 y BoxCollider2D. Reemplaza la coordenada (42, 6) de R24.
- **Densidad:** se mantiene la proporción de la maqueta, no la cantidad de objetos. Los elementos se reparten en el espacio nuevo: unos 45 árboles, 8 puestos de artesanía y un bebedero y un basurero por cuadrante. Se aplican además las correcciones de la revisión:
  - ningún farol queda bajo una copa ni sobre una banca;
  - el puesto Cobre queda separado de la buganvilia;
  - las copas de los árboles no se tocan.

## 9. Corrección del dueño sobre la maqueta grande (2026-12-16)

Esta sección reemplaza lo que dice la sección 8 sobre la pileta y el memorial.

- **El rostro de Gabriela Mistral va al centro de la plaza**, en (49, 21). Solo cambia su posición en la escena. El PNG y su .meta están protegidos y no se tocan.
- **Círculo central más grande:** una explanada circular de adoquín de unas 12–14 casillas de diámetro rodea el memorial.
  - Tiene anillo de borde de andesita, jardinera circular baja con flores alrededor del pedestal y bancas en el perímetro del círculo, mirando al memorial.
  - Los 4 ejes en cruz y las 4 diagonales desembocan en ese círculo.
- **La pileta sale del centro** y se va al jardín noroeste, al lugar que ocupaba el memorial, con su propio anillo pequeño.

## 10. Refactor de edificios congruentes con el restaurante (dueño, 2026-12-16)

El dueño pide **rehacer los edificios del entorno**: las fachadas de las 4 calles de la plaza, las tiendas del bulevar norte y las casonas del sur. Deben ser **congruentes con el restaurante**, es decir, con su misma familia visual.

**Qué se iguala con el restaurante:**
- escala por casilla;
- grosor de los contornos;
- dirección de la luz (desde arriba a la izquierda);
- paleta de adobe, estuco, madera y teja;
- altura de zócalos y aleros;
- proporción de puertas y ventanas respecto del personaje.

**Qué se mantiene de cada edificio:**
- su identidad real (R22): nombre, rubro y numeración;
- su huella y su colisionador (R21: 4×5 en tiendas);
- las 4 variantes horarias, que solo cambian de color (R33): mañana, día, tarde y noche con luz o sin luz;
- las variantes de cierre (R9).

**Lo que no se toca:**
- **la Torre Bauer v4 y el memorial de Mistral**, que son patrimonio inmutable;
- **el restaurante**, que es la referencia.

**Proceso:**
1. Codex hace el inventario y la propuesta en candidatos con una lámina comparativa junto al restaurante.
2. El dueño aprueba.
3. Recién entonces se integra, respaldando los originales en `Arte/_Respaldo_Fachadas_V1`. No se borra ni se sobrescribe nada sin aprobación.

## 11. Rediseño basado en el boceto del dueño y en fuentes reales (2026-12-16)

Esta sección manda sobre las anteriores en todo lo que se contradiga. El boceto del dueño está en `V2/boceto_dueno_redondelas.png`.

**Fuentes:**
- turismoelqui.cl, Plaza de Vicuña Gabriela Mistral.
- caminoagabrielamistral.cl, Plaza Gabriela Mistral de Vicuña.
- Blog del Museo Gabriela Mistral (remodelación inaugurada en 1971 por la Escuela de Canteros de la Universidad de Chile).
- Reseñas de visitantes en Tripadvisor.
- Nota de 2008 sobre el Paseo Mistraliano.

**Hechos reales que se aplican:**
1. **El centro es el rostro de Gabriela tallado en piedra, dentro de una gran pileta cóncava.** El rostro mira hacia arriba desde el agua. No hay una pileta aparte. Por eso:
   - el memorial, con su PNG protegido sin tocar, queda al centro sobre un espejo de agua cóncavo de borde de piedra (pieza nueva: `pileta_concava_mistral`);
   - **la pileta del jardín noroeste se elimina.**
2. **Hay una colección de esculturas de cerámica que forman un circuito interior.** Van 6 a 8 esculturas de cerámica a lo largo del anillo interior.
3. **Jardineras monumentales, núcleos ornamentales y murales de enlace**, obra de los canteros. Van jardineras de piedra labrada en los cruces de las diagonales con los anillos y murales bajos de piedra o cerámica.
4. **Árboles:** pimientos y **cipreses**. Se agregan cipreses columnares que marcan el anillo exterior.
5. **Escenario monumental al aire libre**, que ya existe en el sur.
6. **Mobiliario del eje mistraliano:** faroles de baja altura, bebederos de piedra, bancas con respaldo y basureros.
   - Los faroles altos actuales se reemplazan por faroles bajos (piezas nuevas `farol_bajo_*` y `bebedero_piedra`).
   - Las calles perimetrales usan los mismos faroles.

**Trazado según el boceto del dueño:**
- **Dos diagonales** de esquina a esquina.
- **Centro:** el rostro en la pileta cóncava, dentro de un círculo pequeño.
- **Anillo medio**, un paseo oval que cruza las diagonales, con las esculturas de cerámica.
- **Anillo exterior**, un paseo oval que casi toca los bordes, marcado con cipreses y con faroles bajos al lado del paseo.
- Entre los anillos, prados con pimientos.
- **Sin ejes rectos en cruz**, porque el boceto no los tiene. Al escenario se llega por el anillo exterior.

**Límites que no cambian:** el cuadrante (X 26..72, Y 2..40), el escenario en (49, 6) y los 8 puestos de artesanía al sur.
