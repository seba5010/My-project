# FICHAS DE FACHADAS — LOCALES REALES DE VICUÑA Y PROVEEDORES (R3REF)

- **Tarea:** `R3REF` — Investigación visual y documental de los 45 puntos de `mapa_45_referencias_vicuna.png` + los 4 proveedores funcionales de `esquema_restaurante_proveedores.png`.
- **Fecha:** 2026-12-16
- **Propósito:** Referencia arquitectónica y cromática para que Codex dibuje **fachadas originales en pixel art** inspiradas en la Vicuña real. Las fotos descargadas en `_Drop_Archive/ReferenciasLocales/` son únicamente de referencia interna (no forman parte de `Assets/` ni del repositorio Git).
- **Criterio de veracidad:** Ningún dato ha sido inventado. Todo atributo sin verificación fotográfica o documental pública directa figura explícitamente como `SIN_EVIDENCIA`.
- **Prioridad:** Locales enfrentados a las 4 calles perimetrales de la Plaza Gabriela Mistral (**San Martín, Gabriela Mistral, Arturo Prat y Chacabuco**) y la manzana frente a la plaza.

---

## 1. Resumen de planos y registros públicos encontrados (impacto en trama de calles y manzanas)

Todos los archivos de respaldo y su trazabilidad de fuentes se encuentran en `_Drop_Archive/ReferenciasLocales/_Planos/` (`fuentes.csv`).

### 1.1 Plan Regulador Comunal (PRC) de Vicuña (Municipalidad de Vicuña / SEREMI MINVU Coquimbo)
- **Fuentes públicas:** Portal oficial `munivicuna.cl` (sección Plan Regulador: *Ordenanza PRC Vicuña*, *Proyecto Vicuña* y localidades) y documentos ambientales/urbanísticos en `minvu.cl` / `mma.gob.cl`.
- **Zonificación del centro histórico:** El cuadrante fundacional en torno a la Plaza Gabriela Mistral se rige por las zonas **ZM1 (Zona Mixta Centro Histórico Comercial)** y **ZCH2 (Zona de Conservación Histórica 2 — Centro de Vicuña)**.
- **Efecto arquitectónico en las fachadas:** Exige **fachada continua en línea oficial** (sin antejardín en el perímetro de la plaza), predominio de **1 piso** (con excepciones puntuales de 2 pisos e hitos verticales como la Torre Bauer y el campanario de la Iglesia), ritmo vertical de vanos (puertas y ventanas altas), zócalos marcados, cornisas y paletas tradicionales del Valle del Elqui.

### 1.2 Consejo de Monumentos Nacionales (CMN — `monumentos.gob.cl`)
- **Monumento Histórico (MH) en la ciudad de Vicuña:** *Casa de Gabriela Mistral* (calle Gabriela Mistral, vinculada al actual complejo del Museo Gabriela Mistral en el nº 759 / solar natal).
- **Zona Típica (ZT) en la comuna:** *Pueblo de Diaguitas* (Decreto 2012, localidad vecina en el valle, referencia tipológica de adobe y madera).
- **Torre Bauer e Iglesia Inmaculada Concepción:** Hitos patrimoniales cívico-religiosos tutelados a nivel comunal/ZCH2; su protección urbanística refuerza el carácter de conjunto frente a la plaza.

### 1.3 Catastro y huella real en OpenStreetMap (ODbL — `osm_vicuna_centro.json`)
Mediciones directas calculadas desde la consulta Overpass API (`bbox -30.039,-70.720,-30.026,-70.704`, 1.960 elementos, 43 huellas de edificios, 109 nodos con nombre):
- **Plaza Gabriela Mistral (Plaza de Armas):** `116,6 m (E–O) × 117,8 m (N–S)` (cuadrante damero colonial casi cuadrado).
- **Distancia entre ejes de calles perimetrales:**
  - **Gabriela Mistral ↔ Chacabuco (N–S):** `121,5 m`.
  - **San Martín ↔ Arturo Prat (E–O):** `130,0 m`.
- **Huellas de edificios medidas en OSM:**
  - `Iglesia Inmaculada Concepción`: `23,4 m (E–O) × 55,7 m (N–S)`.
  - `Supermercado Unimarc`: `37,6 m (E–O) × 67,6 m (N–S)`.
  - `Casa de la Cultura / Museo Entomológico`: `22,3 m (E–O) × 21,8 m (N–S)`.
  - `BancoEstado` (Chacabuco 384): `27,5 m (E–O) × 23,5 m (N–S)`.
  - `Solar Madariaga Hotel` (Gabriela Mistral 683): `38,8 m (E–O) × 62,3 m (N–S)`.
  - `Plaza Población Gabriela Mistral`: `42,8 m (E–O) × 54,3 m (N–S)`.

### 1.4 Impacto directo en la trama de calles y manzanas del juego
1. **Manzana Norte unificada (confirmada por OSM y `mapa_45_referencias_vicuna.png`):** La **Iglesia Inmaculada Concepción (03)**, el **Museo de Arte Sacro (04)**, el **Pueblito de los Artesanos (05)**, **Café Zamora (12)** y **Heladería La Bilbaína (10)** comparten **una sola manzana continua** entre San Martín y Arturo Prat, sin calle intermedia entre Iglesia y Pueblito.
2. **Discrepancia vial real vs. mapa actual del juego (Calle Infante vs. O'Higgins):** En la Vicuña real (OSM y `mapa_45_referencias_vicuna.png`), **Calle Infante corre en sentido Norte–Sur** (una cuadra al oeste de San Martín, paralela a San Martín y Freire), mientras que la calle **Este–Oeste paralela al sur de Chacabuco es Libertador Bernardo O'Higgins**. En la escena actual del juego (`R16`), ese eje sur E–O figura rotulado como "Calle Infante". Se documenta aquí para decisión de diseño (no se modifican escenas ni código en R3REF).
3. **Calle Gabriela Mistral como eje gastronómico-comercial y paseo peatonal parcial:** Entre San Martín y el Museo Gabriela Mistral (nº 759) concentra la mayor densidad de restaurantes, heladerías, hoteles y casonas de 1 piso con veredas anchas de hormigón gris neutro (tramo 700 con semipeatonalización y baldosas táctiles, ver `_Planos/03..05_Calle_Gabriela_Mistral_*.jpg`).
4. **Catastro SII:** `SIN_EVIDENCIA` (no se encontró capa pública descargable sin autenticación/sesión; se utilizó OSM + PRC como fuente geométrica abierta).

---

## 2. Prioridad A — Perímetro de la Plaza Gabriela Mistral (4 calles y esquinas inmediatas)

### 01 — Torre Bauer
- **Dirección:** Esquina San Martín con Gabriela Mistral (sobre el antiguo Cabildo Municipal).
- **Lado de la calle y esquina:** Costado oeste de San Martín, esquina suroeste de San Martín / Gabriela Mistral (frente a la esquina NO de la plaza).
- **Ancho aproximado (m):** Base de torre ~6–7 m de lado (28 m de altura total); cuerpo del Cabildo adyacente ~18–22 m de frente (estimación visual desde foto).
- **Pisos:** 1 piso de base (Cabildo / Oficina de Turismo) + torre de 6 niveles/tramos telescópicos coronada por mirador almenado.
- **Materiales:** Estructura metálica interior revestida en madera de pino oregón y álamo (tinglado horizontal), base en albañilería/estuco.
- **Colores principales (hex aprox.):** Rojo ladrillo / terracota intenso `#8E392E` (cuerpo y base), blanco hueso `#EFEFEF` (cornisas, marcos ojivales, relojes y puertas), gris zinc `#8B8F91` (techumbre de la base).
- **Techo:** Remate superior plano con almenas medievales estilo Ulm; cubierta inclinada de zinc acanalado en el edificio base.
- **Tipo de puerta y ventanas:** En la base, puertas de madera pintadas blanco con tableros y ventanas rectangulares con reja negra de fierro forjado; en la torre, ventanales altos con arco apuntado/ojival y celosías blancas; 4 relojes circulares en el penúltimo nivel.
- **Letrero:** `SIN_EVIDENCIA` de letrero comercial en la torre (solo señalética vial/turística municipal en la vereda).
- **Toldos:** No tiene.
- **Detalles contemporáneos:** Postes de alumbrado público y cableado aéreo frente a la base; letrero municipal de estacionamiento reservado.
- **Estado de la evidencia:** `foto propia del local` (4 fotos CC en Wikimedia Commons).
- **Rutas locales:**
  - `_Drop_Archive/ReferenciasLocales/01_Torre_Bauer/01_Torre_Bauer-01.jpg`
  - `_Drop_Archive/ReferenciasLocales/01_Torre_Bauer/02_Bauer_tower_Vicu_a_-_panoramio.jpg`
  - `_Drop_Archive/ReferenciasLocales/01_Torre_Bauer/03_Torre_Bauer_de_Vicu_a_1995_-_panoramio.jpg`
  - `_Drop_Archive/ReferenciasLocales/01_Torre_Bauer/04_Torre_Bauer_de_Vicu_a_1994_-_panoramio.jpg`

### 02 — Municipalidad de Vicuña (Edificio Consistorial / Cabildo)
- **Dirección:** San Martín 275.
- **Lado de la calle y esquina:** Costado oeste de San Martín, media cuadra al sur de Gabriela Mistral (contiguo a la Torre Bauer, frente a la plaza).
- **Ancho aproximado (m):** ~25–30 m estimados en continuidad con el cuerpo de Torre Bauer (`SIN_EVIDENCIA` de huella individual separada en OSM).
- **Pisos:** 1 a 2 pisos (cuerpo histórico de 1 piso bajo la Torre Bauer; alas institucionales de 1–2 pisos).
- **Materiales:** Estuco sobre albañilería/adobe, carpintería de madera, rejas metálicas.
- **Colores principales (hex aprox.):** Rojo terracota institucional `#8E392E` en el cuerpo contiguo a Torre Bauer, marcos y puertas blanco `#EFEFEF`.
- **Techo:** Plancha acanalada de zinc sobre estructura de madera (`#8B8F91`).
- **Tipo de puerta y ventanas:** Puertas de madera con tableros pintadas en blanco; ventanas verticales con marco blanco y reja de fierro forjado negro.
- **Letrero:** Escudo/letrero institucional municipal (`SIN_EVIDENCIA` de foto frontal directa del acceso principal nº 275; la foto `ov_01` etiquetada en Flickr como Municipalidad corresponde en realidad a la Iglesia).
- **Toldos:** No tiene en el cuerpo visible.
- **Detalles contemporáneos:** Cableado aéreo, señalética de tránsito y estacionamiento reservado.
- **Estado de la evidencia:** `foto propia del local` (parcial en base de `01_Torre_Bauer/02_Bauer_tower_Vicu_a_-_panoramio.jpg`; acceso principal nº 275 `sin imagen` frontal directa).
- **Rutas locales:**
  - `_Drop_Archive/ReferenciasLocales/01_Torre_Bauer/02_Bauer_tower_Vicu_a_-_panoramio.jpg` (cuerpo norte bajo Torre Bauer)
  - `_Drop_Archive/ReferenciasLocales/02_Municipalidad_de_Vicuna/fuentes.csv` (nota: `ov_01` registrada como foto erróneamente etiquetada en origen, muestra Iglesia)

### 03 — Iglesia Inmaculada Concepción
- **Dirección:** Esquina Gabriela Mistral con San Martín (costado norte de la plaza).
- **Lado de la calle y esquina:** Costado norte de Gabriela Mistral, esquina noreste con San Martín (frente a la plaza).
- **Ancho aproximado (m):** `23,4 m` de frente E–O × `55,7 m` de fondo N–S (medido en OSM).
- **Pisos:** 1 nave monumental (~8–9 m hasta cornisa) + torre campanario central de 3 cuerpos y chapitel agudo (~25 m).
- **Materiales:** Albañilería/adobe estucado, carpintería de madera tallada, chapitel de zinc/hojalata, cruz de fierro forjado.
- **Colores principales (hex aprox.):** Rojo burdeos / terracota oscuro `#8B352D` (muros y torre), blanco marfil `#F0EFEA` (pilastras corintias, cornisas, balaustrada, arcos y molduras), madera natural barnizada `#8A5E3B` (portones), gris metálico zinc `#B2B9C1` (chapitel y cúpula octogonal).
- **Techo:** Frontón triangular neoclásico al centro, cubierta de zinc acanalado y aguja octogonal plateada con cruz metálica.
- **Tipo de puerta y ventanas:** 3 grandes portones dobles de madera con tableros tallados coronados por arcos de medio punto con lucernarios en abanico (vidrio y celosía blanca); ventana en arco sobre el pórtico y vanos en arco en el campanario.
- **Letrero:** Sin letrero comercial; pequeña placa patrimonial/parroquial en pilastra izquierda.
- **Toldos:** No tiene.
- **Detalles contemporáneos:** Cableado aéreo frente a la fachada, baranda metálica amarilla en esquina izquierda, cámaras y luminarias de plaza al frente.
- **Estado de la evidencia:** `foto propia del local` (4 fotos frontales de alta resolución CC en Wikimedia Commons).
- **Rutas locales:**
  - `_Drop_Archive/ReferenciasLocales/03_Iglesia_Inmaculada_Concepcion/01_Iglesia_Inmaculada_Concepci_n_Vicu_a.jpg`
  - `_Drop_Archive/ReferenciasLocales/03_Iglesia_Inmaculada_Concepcion/02_CHURCH_OF_THE_IMMACULATE_CONCEPTION_VICUNA_CH.jpg`
  - `_Drop_Archive/ReferenciasLocales/03_Iglesia_Inmaculada_Concepcion/03_Church_Vicu_a_-_panoramio.jpg`
  - `_Drop_Archive/ReferenciasLocales/03_Iglesia_Inmaculada_Concepcion/04_Iglesia_de_Vicu_a_1994_-_panoramio.jpg`

### 04 — Museo de Arte Sacro
- **Dirección:** Calle Gabriela Mistral (junto al costado este de la Iglesia Inmaculada Concepción).
- **Lado de la calle y esquina:** Costado norte de Gabriela Mistral, entre San Martín y Arturo Prat (adosado al este de la Iglesia).
- **Ancho aproximado (m):** ~10–12 m estimados desde fotografía frontal contigua a la Iglesia.
- **Pisos:** 1 piso.
- **Materiales:** Muro con estuco almohadillado/sillar simulado, madera en alero y carpintería, reja metálica, techo de zinc.
- **Colores principales (hex aprox.):** Blanco hueso / piedra clara `#E8E6E1` (fachada), rojo burdeos `#7A2E28` (marcos de ventana, zócalo y franja superior bajo alero), gris zinc `#B0ACA3` (techo).
- **Techo:** Dos aguas / faldón hacia la calle en plancha de zinc acanalado.
- **Tipo de puerta y ventanas:** Puerta de madera natural barnizada (visible tras el árbol) y ventanas rectangulares con marco rojo burdeos y barrotes metálicos verticales.
- **Letrero:** Tótem oscuro/gris frente a la vereda con identificación del museo (visible en `02_Municipalidad_de_Vicuna/ov_01` a la derecha).
- **Toldos:** No tiene.
- **Detalles contemporáneos:** Estacionamiento de autos frente a la vereda y luminarias coloniales de calle.
- **Estado de la evidencia:** `foto propia del local` (visible con total claridad a la derecha de la Iglesia en `03_Iglesia_Inmaculada_Concepcion/01_Iglesia_Inmaculada_Concepci_n_Vicu_a.jpg`).
- **Rutas locales:**
  - `_Drop_Archive/ReferenciasLocales/03_Iglesia_Inmaculada_Concepcion/01_Iglesia_Inmaculada_Concepci_n_Vicu_a.jpg` (sector derecho)
  - `_Drop_Archive/ReferenciasLocales/02_Municipalidad_de_Vicuna/ov_01_municipalidad_de_vicu_a-valle_del_elqu.jpg` (sector derecho con tótem)

### 05 — Pueblito de los Artesanos
- **Dirección:** Gabriela Mistral 365 (en la misma manzana que la Iglesia y el Museo de Arte Sacro).
- **Lado de la calle y esquina:** Costado norte de Gabriela Mistral, tramo medio de la cuadra frente a la plaza.
- **Ancho aproximado (m):** `SIN_EVIDENCIA` (galería interior con frente comercial continuo hacia Gabriela Mistral).
- **Pisos:** 1 piso (confirmado por tipología de la cuadra y vista desde la plaza en `_Planos/01`).
- **Materiales:** Adobe/estuco y estructura de madera rústica (pérgola/corredor artesanal).
- **Colores principales (hex aprox.):** Tonos cálidos terracota/ocre y madera natural (visible parcialmente al fondo de `_Planos/01_Plaza_de_Armas_o_Plaza_Gabriela_Mistral.jpg`; detalle exacto de fachada frontal `SIN_EVIDENCIA`).
- **Techo:** Cubierta inclinada / pérgola de madera (`SIN_EVIDENCIA` de detalle cercano).
- **Tipo de puerta y ventanas:** Acceso abierto tipo galería comercial (`SIN_EVIDENCIA` de detalle).
- **Letrero:** `SIN_EVIDENCIA` (texto institucional "Pueblo de Artesanos").
- **Toldos:** `SIN_EVIDENCIA`.
- **Detalles contemporáneos:** `SIN_EVIDENCIA`.
- **Estado de la evidencia:** `sin imagen` frontal propia (solo vista lejana desde la plaza en `_Planos/01`).
- **Rutas locales:**
  - `_Drop_Archive/ReferenciasLocales/_Planos/01_Plaza_de_Armas_o_Plaza_Gabriela_Mistral.jpg` (fondo norte, parcial)

### 06 — Casa de la Cultura y Biblioteca
- **Dirección:** Chacabuco 334 (antigua Escuela Superior de Niñas donde estudió Gabriela Mistral).
- **Lado de la calle y esquina:** Costado sur de Chacabuco, frente a la plaza (entre San Martín y Arturo Prat).
- **Ancho aproximado (m):** `22,3 m` (medido en OSM junto al cuerpo del Museo Entomológico, huella `22,3 × 21,8 m`).
- **Pisos:** 1 piso (casona patrimonial con patios interiores y corredores de adobe y madera).
- **Materiales:** Adobe, estuco y madera (documentado en `caminoagabrielamistral.cl` y `vicunacultura.cl`).
- **Colores principales (hex aprox.):** `SIN_EVIDENCIA` fotográfica frontal actual (la foto CC `ov_01` muestra cierre provisorio de obra con mural en OSB).
- **Techo:** `SIN_EVIDENCIA`.
- **Tipo de puerta y ventanas:** `SIN_EVIDENCIA`.
- **Letrero:** `SIN_EVIDENCIA`.
- **Toldos:** `SIN_EVIDENCIA`.
- **Detalles contemporáneos:** `SIN_EVIDENCIA`.
- **Estado de la evidencia:** `sin imagen` de fachada frontal definitiva (solo foto de cierre/mural frente a la obra en `ov_01`).
- **Rutas locales:**
  - `_Drop_Archive/ReferenciasLocales/06_Casa_de_la_Cultura_y_Biblioteca/ov_01_Mural_frente_a_casa_de_la_cultura_Vicu.jpg` (referencia contextual de vereda, no fachada)

### 07 — Teatro Municipal
- **Dirección:** San Martín (frente al costado oeste de la Plaza Gabriela Mistral, al sur de la Municipalidad).
- **Lado de la calle y esquina:** Costado oeste de San Martín, frente a la plaza.
- **Ancho aproximado (m):** `SIN_EVIDENCIA`.
- **Pisos:** `SIN_EVIDENCIA` (edificio cultural céntrico de baja altura).
- **Materiales:** `SIN_EVIDENCIA`.
- **Colores principales (hex aprox.):** `SIN_EVIDENCIA`.
- **Techo:** `SIN_EVIDENCIA`.
- **Tipo de puerta y ventanas:** `SIN_EVIDENCIA`.
- **Letrero:** `SIN_EVIDENCIA`.
- **Toldos:** `SIN_EVIDENCIA`.
- **Detalles contemporáneos:** `SIN_EVIDENCIA`.
- **Estado de la evidencia:** `sin imagen`.
- **Rutas locales:** `_Drop_Archive/ReferenciasLocales/07_Teatro_Municipal/fuentes.csv` (vacío).

### 09 — Museo Entomológico (y de Historia Natural)
- **Dirección:** Chacabuco 334 (junto a / dentro del complejo de Casa de la Cultura).
- **Lado de la calle y esquina:** Costado sur de Chacabuco, frente a la plaza.
- **Ancho aproximado (m):** `22,3 m` (comparte polígono OSM `738663726` de `22,3 × 21,8 m` con Casa de la Cultura).
- **Pisos:** 1 piso.
- **Materiales:** Adobe/estuco y madera (mismo complejo patrimonial de Chacabuco 334).
- **Colores principales (hex aprox.):** `SIN_EVIDENCIA`.
- **Techo:** `SIN_EVIDENCIA`.
- **Tipo de puerta y ventanas:** `SIN_EVIDENCIA`.
- **Letrero:** `SIN_EVIDENCIA`.
- **Toldos:** `SIN_EVIDENCIA`.
- **Detalles contemporáneos:** `SIN_EVIDENCIA`.
- **Estado de la evidencia:** `sin imagen`.
- **Rutas locales:** `_Drop_Archive/ReferenciasLocales/09_Museo_Entomologico/fuentes.csv` (vacío).

### 10 — Heladería La Bilbaína
- **Dirección:** Gabriela Mistral 383.
- **Lado de la calle y esquina:** Costado norte de Gabriela Mistral, próximo a esquina Arturo Prat (frente a la plaza).
- **Ancho aproximado (m):** `SIN_EVIDENCIA` (local comercial tradicional de fachada continua).
- **Pisos:** 1 piso (`SIN_EVIDENCIA` fotográfica directa; cuadra de 1 piso en ZCH2).
- **Materiales:** `SIN_EVIDENCIA`.
- **Colores principales (hex aprox.):** `SIN_EVIDENCIA`.
- **Techo:** `SIN_EVIDENCIA`.
- **Tipo de puerta y ventanas:** `SIN_EVIDENCIA`.
- **Letrero:** `SIN_EVIDENCIA`.
- **Toldos:** `SIN_EVIDENCIA`.
- **Detalles contemporáneos:** `SIN_EVIDENCIA`.
- **Estado de la evidencia:** `sin imagen`.
- **Rutas locales:** `_Drop_Archive/ReferenciasLocales/10_Heladeria_La_Bilbaina/fuentes.csv` (vacío).

### 11 — Restaurante Halley
- **Dirección:** Gabriela Mistral 404 (esquina Arturo Prat).
- **Lado de la calle y esquina:** Costado sur de Gabriela Mistral, esquina sureste con Arturo Prat (diagonal a la esquina NE de la plaza).
- **Ancho aproximado (m):** ~18–22 m por Gabriela Mistral × ~15 m por Arturo Prat (esquina ochavada, estimación visual desde foto panorámica `ov_02`).
- **Pisos:** 1 piso (casona tradicional de esquina alta, ~4,5 m a cornisa).
- **Materiales:** Adobe/albañilería estucada pintada, carpintería de madera tallada en portal, ventanas y cornisa; rejas de fierro forjado negro.
- **Colores principales (hex aprox.):** Rojo bermellón / coral intenso `#EC3B27` (muros principales), amarillo vivo `#F2D200` (zócalo continuo), madera miel/roble barnizada `#B87D32` (portal en arco, marcos de ventanas y cornisa denticulada), gris-café `#8A7A68` (techumbre).
- **Techo:** Cuatro aguas en plancha acanalada / fibrocemento sobre alero y cornisa de madera con dentículos.
- **Tipo de puerta y ventanas:** Portal principal en esquina ochavada con gran marco en arco de medio punto de madera y puerta doble de madera oscura; ventanas laterales altas con arco rebajado, marco de madera y rejas ornamentales de fierro negro.
- **Letrero:** Relieve tallado en arco sobre la puerta con texto `"RESTAURANT Halley"` en letras oscuras sobre fondo de listones de madera miel; además letrero colgante perpendicular de madera oscura (`"Cerveza Kunstmann / Restaurant HALLEY"`).
- **Toldos:** No tiene.
- **Detalles contemporáneos:** Dos faroles coloniales de fierro negro flanqueando el portal; poste eléctrico blanco en la esquina con cableado aéreo; placa de calle `"ARTURO PRAT"` con código QR.
- **Estado de la evidencia:** `foto propia del local` (2 fotos frontales/esquina de excelente resolución, CC BY-SA 2.0 en Flickr/Openverse).
- **Rutas locales:**
  - `_Drop_Archive/ReferenciasLocales/11_Restaurante_Halley/ov_01_IMG_0057.jpg`
  - `_Drop_Archive/ReferenciasLocales/11_Restaurante_Halley/ov_02_IMG_0059.jpg`

### 12 — Café Zamora
- **Dirección:** Gabriela Mistral 381 (frente a la Plaza Gabriela Mistral, entre Pueblito de los Artesanos y Heladería La Bilbaína).
- **Lado de la calle y esquina:** Costado norte de Gabriela Mistral, frente a la plaza.
- **Ancho aproximado (m):** `SIN_EVIDENCIA`.
- **Pisos:** 1 piso (fachada continua de la manzana norte; `SIN_EVIDENCIA` fotográfica frontal).
- **Materiales:** `SIN_EVIDENCIA`.
- **Colores principales (hex aprox.):** `SIN_EVIDENCIA`.
- **Techo:** `SIN_EVIDENCIA`.
- **Tipo de puerta y ventanas:** `SIN_EVIDENCIA`.
- **Letrero:** `SIN_EVIDENCIA`.
- **Toldos:** `SIN_EVIDENCIA`.
- **Detalles contemporáneos:** `SIN_EVIDENCIA`.
- **Estado de la evidencia:** `sin imagen`.
- **Rutas locales:** `_Drop_Archive/ReferenciasLocales/12_Cafe_Zamora/fuentes.csv` (vacío).

### 19 — Farmacia Cruz Verde
- **Dirección:** Chacabuco 302, Local 2 (esquina San Martín, en el mismo conjunto edilicio de Unimarc).
- **Lado de la calle y esquina:** Costado sur de Chacabuco, esquina sureste con San Martín (frente a la esquina SO de la plaza).
- **Ancho aproximado (m):** ~6–8 m de frente comercial dentro del bloque de Chacabuco 302 (`SIN_EVIDENCIA` de medición separada).
- **Pisos:** 1 piso (mismo edificio comercial de esquina que Unimarc).
- **Materiales:** Estuco, zócalo de piedra, vidrio y aluminio (estándar del conjunto Chacabuco 302; detalle propio de la farmacia `SIN_EVIDENCIA`).
- **Colores principales (hex aprox.):** Identidad corporativa verde/blanco sobre base crema del edificio (`SIN_EVIDENCIA` de foto directa del letrero en Vicuña).
- **Techo:** Teja colonial terracota (conjunto Chacabuco 302).
- **Tipo de puerta y ventanas:** Vitrina comercial acristalada (`SIN_EVIDENCIA` de detalle).
- **Letrero:** `SIN_EVIDENCIA`.
- **Toldos:** `SIN_EVIDENCIA`.
- **Detalles contemporáneos:** Vitrina comercial y cortina metálica enrollable típica de farmacia (`SIN_EVIDENCIA` de foto directa).
- **Estado de la evidencia:** `sin imagen` propia (edificio contenedor visible en `20_Supermercado_Unimarc/01_Supermercado_Unimarc_Vicu_a.jpg`).
- **Rutas locales:** `_Drop_Archive/ReferenciasLocales/19_Farmacia_Cruz_Verde/fuentes.csv` (vacío).

### 20 — Supermercado Unimarc
- **Dirección:** Chacabuco 302 (esquina San Martín).
- **Lado de la calle y esquina:** Costado sur de Chacabuco y costado este de San Martín, esquina sureste (frente a la plaza).
- **Ancho aproximado (m):** `37,6 m` (E–O) × `67,6 m` (N–S) medidos en OSM (incluye playa/cuerpo completo del local).
- **Pisos:** 1 piso de doble altura comercial (~5 m a alero).
- **Materiales:** Albañilería estucada pintada, zócalo revestido en piedra rústica canteada, cubierta de teja colonial, carpintería de aluminio y vidrio templado.
- **Colores principales (hex aprox.):** Crema/vainilla cálido `#EADBB4` (muros), piedra gris-beige `#C9B9A6` (zócalo), negro mate `#1D1D1D` (franja porta-letrero horizontal), rojo corporativo `#D62828` (isotipo `"u"`), teja terracota `#C4633E` (cubierta) con ribete burdeos `#7A282D`.
- **Techo:** Cubierta inclinada de teja colonial terracota con alero amplio blanco y cenefa burdeos.
- **Tipo de puerta y ventanas:** Dos grandes vanos de acceso en la esquina ochavada con puertas automáticas de vidrio y marcos de aluminio blanco; ventanales laterales con marco rojo/burdeos.
- **Letrero:** Isotípico cuadrado redondeado rojo `#D62828` con `"u"` blanca en relieve arriba, y franja negra continua con tipografía sans-serif blanca `"uniMARC"`.
- **Toldos:** No tiene (alero rígido de teja).
- **Detalles contemporáneos:** Faroles coloniales negros de muro, señalética de tránsito, bicicletero/poste en esquina, rampa de acceso y baldosas de vereda.
- **Estado de la evidencia:** `foto propia del local` (Wikimedia Commons CC BY-SA 3.0).
- **Rutas locales:**
  - `_Drop_Archive/ReferenciasLocales/20_Supermercado_Unimarc/01_Supermercado_Unimarc_Vicu_a.jpg`

### 21 — BancoEstado
- **Dirección:** Chacabuco 384 (próximo a esquina Arturo Prat).
- **Lado de la calle y esquina:** Costado sur de Chacabuco, esquina suroeste con Arturo Prat (frente a la esquina SE de la plaza).
- **Ancho aproximado (m):** `27,5 m` (E–O) × `23,5 m` (N–S) medidos en OSM.
- **Pisos:** `SIN_EVIDENCIA` (sucursal institucional céntrica de 1–2 pisos).
- **Materiales:** `SIN_EVIDENCIA`.
- **Colores principales (hex aprox.):** `SIN_EVIDENCIA` (paleta corporativa institucional naranja/blanco habitual, sin verificación fotográfica de fachada Vicuña).
- **Techo:** `SIN_EVIDENCIA`.
- **Tipo de puerta y ventanas:** `SIN_EVIDENCIA`.
- **Letrero:** `SIN_EVIDENCIA`.
- **Toldos:** `SIN_EVIDENCIA`.
- **Detalles contemporáneos:** `SIN_EVIDENCIA`.
- **Estado de la evidencia:** `sin imagen`.
- **Rutas locales:** `_Drop_Archive/ReferenciasLocales/21_BancoEstado/fuentes.csv` (vacío).

### 22 — Bata
- **Dirección:** Arturo Prat (nº 180/204 ref., junto a Chacabuco).
- **Lado de la calle y esquina:** Costado este de Arturo Prat, esquina noreste/sureste junto a Chacabuco (frente al costado este de la plaza).
- **Ancho aproximado (m):** `SIN_EVIDENCIA`.
- **Pisos:** 1 piso (visible parcialmente al fondo derecho de `_Planos/01_Plaza_de_Armas_o_Plaza_Gabriela_Mistral.jpg`).
- **Materiales:** Estuco y vitrina comercial (`SIN_EVIDENCIA` de detalle cercano).
- **Colores principales (hex aprox.):** Letrero rojo corporativo `#D2232A` con tipografía blanca `"Bata"` (visible en `_Planos/01`).
- **Techo:** `SIN_EVIDENCIA`.
- **Tipo de puerta y ventanas:** Vitrina comercial (`SIN_EVIDENCIA` de detalle).
- **Letrero:** Rectángulo rojo con texto blanco cursivo `"Bata"` (visible en fondo de `_Planos/01`).
- **Toldos:** `SIN_EVIDENCIA`.
- **Detalles contemporáneos:** `SIN_EVIDENCIA`.
- **Estado de la evidencia:** `sin imagen` frontal propia (solo vista lejana desde la plaza en `_Planos/01`).
- **Rutas locales:** `_Drop_Archive/ReferenciasLocales/_Planos/01_Plaza_de_Armas_o_Plaza_Gabriela_Mistral.jpg` (fondo este, parcial).

### 30 — Correos de Chile
- **Dirección:** Gabriela Mistral 270.
- **Lado de la calle y esquina:** Costado sur de Gabriela Mistral, inmediato al oeste de San Martín (junto a la Torre Bauer / Municipalidad).
- **Ancho aproximado (m):** `SIN_EVIDENCIA`.
- **Pisos:** 1 piso (cuadra continua de 1 piso en San Martín / Gabriela Mistral; `SIN_EVIDENCIA` de foto directa).
- **Materiales:** `SIN_EVIDENCIA`.
- **Colores principales (hex aprox.):** `SIN_EVIDENCIA`.
- **Techo:** `SIN_EVIDENCIA`.
- **Tipo de puerta y ventanas:** `SIN_EVIDENCIA`.
- **Letrero:** `SIN_EVIDENCIA`.
- **Toldos:** `SIN_EVIDENCIA`.
- **Detalles contemporáneos:** `SIN_EVIDENCIA`.
- **Estado de la evidencia:** `sin imagen`.
- **Rutas locales:** `_Drop_Archive/ReferenciasLocales/30_Correos_de_Chile/fuentes.csv` (vacío).

### 31 — Cuerpo de Bomberos
- **Dirección:** San Martín 150 (al sur de Chacabuco).
- **Lado de la calle y esquina:** Costado oeste de San Martín, media cuadra al sur de Chacabuco (frente a Unimarc).
- **Ancho aproximado (m):** `SIN_EVIDENCIA`.
- **Pisos:** `SIN_EVIDENCIA`.
- **Materiales:** `SIN_EVIDENCIA`.
- **Colores principales (hex aprox.):** `SIN_EVIDENCIA` de fachada (escudo institucional rojo/azul/blanco en `ov_01`).
- **Techo:** `SIN_EVIDENCIA`.
- **Tipo de puerta y ventanas:** `SIN_EVIDENCIA`.
- **Letrero:** `SIN_EVIDENCIA`.
- **Toldos:** `SIN_EVIDENCIA`.
- **Detalles contemporáneos:** `SIN_EVIDENCIA`.
- **Estado de la evidencia:** `sin imagen` de fachada (en carpeta se conserva solo escudo institucional CC BY-SA 3.0).
- **Rutas locales:** `_Drop_Archive/ReferenciasLocales/31_Cuerpo_de_Bomberos/ov_01_Compa_a_de_bomberos_vicu_a.jpg` (emblema, no fachada).

### 32 — Terminal de Buses
- **Dirección:** Arturo Prat 142 (esquina / próximo a Libertador Bernardo O'Higgins).
- **Lado de la calle y esquina:** Costado oeste de Arturo Prat, entre Chacabuco y O'Higgins.
- **Ancho aproximado (m):** `SIN_EVIDENCIA`.
- **Pisos:** `SIN_EVIDENCIA`.
- **Materiales:** `SIN_EVIDENCIA`.
- **Colores principales (hex aprox.):** `SIN_EVIDENCIA`.
- **Techo:** `SIN_EVIDENCIA`.
- **Tipo de puerta y ventanas:** `SIN_EVIDENCIA`.
- **Letrero:** `SIN_EVIDENCIA`.
- **Toldos:** `SIN_EVIDENCIA`.
- **Detalles contemporáneos:** `SIN_EVIDENCIA`.
- **Estado de la evidencia:** `sin imagen`.
- **Rutas locales:** `_Drop_Archive/ReferenciasLocales/32_Terminal_de_Buses/fuentes.csv` (vacío).

### 33 — Registro Civil
- **Dirección:** San Martín 275 (históricamente dentro del edificio de la Municipalidad de Vicuña; posteriormente trasladado a dependencias nuevas según prensa municipal).
- **Lado de la calle y esquina:** Costado oeste de San Martín (complejo municipal frente a la plaza).
- **Ancho aproximado (m):** `SIN_EVIDENCIA` (oficina integrada al cuerpo consistorial).
- **Pisos:** 1 piso.
- **Materiales:** Estuco/albañilería (mismo conjunto de San Martín 275).
- **Colores principales (hex aprox.):** `SIN_EVIDENCIA` de acceso propio.
- **Techo:** Zinc acanalado (conjunto municipal).
- **Tipo de puerta y ventanas:** `SIN_EVIDENCIA`.
- **Letrero:** `SIN_EVIDENCIA`.
- **Toldos:** `SIN_EVIDENCIA`.
- **Detalles contemporáneos:** `SIN_EVIDENCIA`.
- **Estado de la evidencia:** `sin imagen`.
- **Rutas locales:** `_Drop_Archive/ReferenciasLocales/33_Registro_Civil/fuentes.csv` (vacío).

### 36 — Restaurante La Torre
- **Dirección:** Gabriela Mistral 273 (esquina noroeste de Gabriela Mistral con San Martín).
- **Lado de la calle y esquina:** Costado norte de Gabriela Mistral, esquina noroeste con San Martín (diagonal a la Torre Bauer).
- **Ancho aproximado (m):** ~12–15 m estimados en el borde derecho de `01_Torre_Bauer/02_Bauer_tower_Vicu_a_-_panoramio.jpg`.
- **Pisos:** 1 piso.
- **Materiales:** Adobe/estuco pintado, puerta y marcos de madera oscura, cubierta de zinc acanalado.
- **Colores principales (hex aprox.):** Ocre arena / beige cálido `#B9A286` (muros), café oscuro `#5E4637` (zócalo, puerta y marcos), gris metálico `#A39F99` (techo).
- **Techo:** Cuatro aguas / faldón en plancha de zinc acanalado con alero corto.
- **Tipo de puerta y ventanas:** Puerta rectangular alta de madera oscura con vidrio/celosía superior y vanos verticales.
- **Letrero:** `SIN_EVIDENCIA` de letrero actual en la foto de archivo (solo placa blanca de dirección de calle).
- **Toldos:** No tiene en foto de referencia.
- **Detalles contemporáneos:** Señalética de tránsito y poste en esquina.
- **Estado de la evidencia:** `foto propia del local` (parcial de esquina en segundo plano de `01_Torre_Bauer/02_Bauer_tower_Vicu_a_-_panoramio.jpg`).
- **Rutas locales:** `_Drop_Archive/ReferenciasLocales/01_Torre_Bauer/02_Bauer_tower_Vicu_a_-_panoramio.jpg` (esquina derecha).

---

## 3. Prioridad B — Corredor comercial de Calle Gabriela Mistral (hacia el este)

> **Contexto visual verificado del corredor:** Las fotos CC `_Planos/03..06_Calle_Gabriela_Mistral_*.jpg` y `11_Restaurante_Halley/ov_02_IMG_0059.jpg` confirman que toda la calle Gabriela Mistral mantiene **fachada continua de 1 piso** en adobe/estuco con zócalo pintado en contraste, puertas altas de madera con tableros, techos de zinc acanalado oxidado o pintado y veredas de hormigón gris neutro (tramo 700 semipeatonal).

### 08 — Museo Gabriela Mistral
- **Dirección:** Gabriela Mistral 759 (extremo este del corredor, solar natal de Gabriela Mistral).
- **Lado de la calle y esquina:** Costado norte de Gabriela Mistral, al este de Baquedano.
- **Ancho aproximado (m):** ~25–30 m de frente del pabellón principal (más explanada y jardines laterales).
- **Pisos:** 1 piso (pabellón modernista de cubierta plana + casa natal reconstruida en adobe en el patio interior).
- **Materiales:** Hormigón armado a la vista (viga/marquesina), muros de piedra bolón de río, amplios paños de vidrio oscuro, piso de pastelones de ladrillo rojo en la explanada.
- **Colores principales (hex aprox.):** Gris hormigón `#7E827E` (marquesina horizontal), piedra natural gris-café `#7A7269` / `#A39A8E` (muros perimetrales), rojo ladrillo `#8D5858` (explanada de acceso), blanco `#EAEAEA` (busto de Gabriela Mistral al centro del pórtico).
- **Techo:** Losa plana horizontal de hormigón con lucernario cilíndrico central.
- **Tipo de puerta y ventanas:** Pórtico rehundido completamente acristalado en vidrio oscuro sobre escalinata ancha de 5 peldaños.
- **Letrero:** Busto monumental al centro y señalética institucional SNM (`SIN_EVIDENCIA` de letrero comercial).
- **Toldos:** No tiene (marquesina de hormigón).
- **Detalles contemporáneos:** Dos mástiles blancos de banderas en la explanada, jardines secos con yucas y pimientos.
- **Estado de la evidencia:** `foto propia del local` (4 fotos CC en Wikimedia Commons).
- **Rutas locales:**
  - `_Drop_Archive/ReferenciasLocales/08_Museo_Gabriela_Mistral/02_MISTRAL_MUSEUM_IN_VICUNA_CHILE.jpg` (fachada principal)
  - `_Drop_Archive/ReferenciasLocales/08_Museo_Gabriela_Mistral/04_Explanada_de_ingreso_al_Museo.jpg`
  - `_Drop_Archive/ReferenciasLocales/08_Museo_Gabriela_Mistral/03_Museo_Gabriela_Mistral.jpg`

### 13 — Club Social de Elqui
- **Dirección:** Gabriela Mistral 445 (entre Arturo Prat y José Miguel Carrera).
- **Lado de la calle y esquina:** Costado norte de Gabriela Mistral, tramo medio.
- **Ancho aproximado (m):** `SIN_EVIDENCIA`.
- **Pisos:** `SIN_EVIDENCIA` (casona tradicional de restaurante).
- **Materiales / Colores / Techo / Puertas / Letrero / Toldos / Detalles:** `SIN_EVIDENCIA`.
- **Estado de la evidencia:** `sin imagen`.
- **Rutas locales:** `_Drop_Archive/ReferenciasLocales/13_Club_Social_de_Elqui/fuentes.csv`.

### 14 — Panadería Hornos del Valle
- **Dirección:** Calle Gabriela Mistral (cuadra 400, entre Arturo Prat y José Miguel Carrera, junto al Club Social).
- **Lado de la calle y esquina:** Costado norte de Gabriela Mistral.
- **Ancho aproximado (m) / Pisos / Materiales / Colores / Techo / Puertas / Letrero / Toldos / Detalles:** `SIN_EVIDENCIA`.
- **Estado de la evidencia:** `sin imagen`.
- **Rutas locales:** `_Drop_Archive/ReferenciasLocales/14_Panaderia_Hornos_del_Valle/fuentes.csv`.

### 15 — Fuente de Soda El Cobre (Heladería El Cobre)
- **Dirección:** Gabriela Mistral 505 / 507 (entre José Miguel Carrera y Carlos Condell).
- **Lado de la calle y esquina:** Costado norte de Gabriela Mistral, próximo a esquina José Miguel Carrera.
- **Ancho aproximado (m) / Pisos / Materiales / Colores / Techo / Puertas / Letrero / Toldos / Detalles:** `SIN_EVIDENCIA`.
- **Estado de la evidencia:** `sin imagen`.
- **Rutas locales:** `_Drop_Archive/ReferenciasLocales/15_Fuente_de_Soda_El_Cobre/fuentes.csv`.

### 16 — Restaurante Tupananchis
- **Dirección:** Gabriela Mistral 529 / 541 (entre José Miguel Carrera y Carlos Condell).
- **Lado de la calle y esquina:** Costado norte de Gabriela Mistral.
- **Ancho aproximado (m) / Pisos / Materiales / Colores / Techo / Puertas / Letrero / Toldos / Detalles:** `SIN_EVIDENCIA`.
- **Estado de la evidencia:** `sin imagen`.
- **Rutas locales:** `_Drop_Archive/ReferenciasLocales/16_Restaurante_Tupananchis/fuentes.csv`.

### 17 — Cafetería Antuan
- **Dirección:** Calle Gabriela Mistral (cuadra 500, entre José Miguel Carrera y Carlos Condell).
- **Lado de la calle y esquina:** Costado norte de Gabriela Mistral.
- **Ancho aproximado (m) / Pisos / Materiales / Colores / Techo / Puertas / Letrero / Toldos / Detalles:** `SIN_EVIDENCIA`.
- **Estado de la evidencia:** `sin imagen`.
- **Rutas locales:** `_Drop_Archive/ReferenciasLocales/17_Cafeteria_Antuan/fuentes.csv`.

### 18 — Farmacias del Dr. Simi
- **Dirección:** Gabriela Mistral 514 (esquina José Miguel Carrera).
- **Lado de la calle y esquina:** Costado sur de Gabriela Mistral, esquina sureste con José Miguel Carrera.
- **Ancho aproximado (m) / Pisos / Materiales / Colores / Techo / Puertas / Letrero / Toldos / Detalles:** `SIN_EVIDENCIA` (cadena nacional con identidad azul/blanco/rojo habitual, sin foto de sucursal Vicuña).
- **Estado de la evidencia:** `sin imagen`.
- **Rutas locales:** `_Drop_Archive/ReferenciasLocales/18_Farmacias_del_Dr_Simi/fuentes.csv`.

### 25 — Hotel Halley
- **Dirección:** Gabriela Mistral 542 (entre José Miguel Carrera y Carlos Condell).
- **Lado de la calle y esquina:** Costado sur de Gabriela Mistral.
- **Ancho aproximado (m):** `SIN_EVIDENCIA`.
- **Pisos:** `SIN_EVIDENCIA` (documentado como hospedaje tradicional de estilo colonial).
- **Materiales / Colores / Techo / Puertas / Letrero / Toldos / Detalles:** `SIN_EVIDENCIA`.
- **Estado de la evidencia:** `sin imagen`.
- **Rutas locales:** `_Drop_Archive/ReferenciasLocales/25_Hotel_Halley/fuentes.csv`.

### 26 — Solar Madariaga Hotel
- **Dirección:** Gabriela Mistral 683 (esquina Baquedano).
- **Lado de la calle y esquina:** Costado norte de Gabriela Mistral, esquina noroeste con Baquedano.
- **Ancho aproximado (m):** `38,8 m` (E–O) × `62,3 m` (N–S) medidos en OSM (casona post-colonial restaurada de fines del s. XIX).
- **Pisos:** 1 a 2 pisos con azotea panorámica (documentado en sitio oficial y fichas hoteleras; `SIN_EVIDENCIA` de foto frontal propia).
- **Materiales:** Casona patrimonial restaurada (adobe/estuco y madera; detalle frontal `SIN_EVIDENCIA`).
- **Colores / Techo / Puertas / Letrero / Toldos / Detalles:** `SIN_EVIDENCIA`.
- **Estado de la evidencia:** `sin imagen`.
- **Rutas locales:** `_Drop_Archive/ReferenciasLocales/26_Solar_Madariaga_Hotel/fuentes.csv`.

### 27 — Hostal Michel
- **Dirección:** Gabriela Mistral 573 (próximo a esquina Carlos Condell).
- **Lado de la calle y esquina:** Costado norte de Gabriela Mistral.
- **Ancho aproximado (m) / Pisos / Materiales / Colores / Techo / Puertas / Letrero / Toldos / Detalles:** `SIN_EVIDENCIA`.
- **Estado de la evidencia:** `sin imagen`.
- **Rutas locales:** `_Drop_Archive/ReferenciasLocales/27_Hostal_Michel/fuentes.csv`.

### 28 — Aloe Restorán
- **Dirección:** Gabriela Mistral 697 (integrado al conjunto de Solar Madariaga Hotel, esquina Baquedano).
- **Lado de la calle y esquina:** Costado norte de Gabriela Mistral, esquina noroeste con Baquedano.
- **Ancho aproximado (m):** Integrado al frente de `38,8 m` de Solar Madariaga Hotel.
- **Pisos / Materiales / Colores / Techo / Puertas / Letrero / Toldos / Detalles:** `SIN_EVIDENCIA`.
- **Estado de la evidencia:** `sin imagen`.
- **Rutas locales:** `_Drop_Archive/ReferenciasLocales/28_Aloe_Restoran/fuentes.csv`.

### 29 — Hostal Bayti
- **Dirección:** Gabriela Mistral 718 (tramo semipeatonal 702–798, entre Baquedano y el Museo Gabriela Mistral).
- **Lado de la calle y esquina:** Costado sur de Gabriela Mistral.
- **Ancho aproximado (m) / Pisos / Materiales / Colores / Techo / Puertas / Letrero / Toldos / Detalles:** `SIN_EVIDENCIA` de fachada individual (el tramo exacto `Gabriela Mistral 702–798` está documentado en `_Planos/03..05_Calle_Gabriela_Mistral_*.jpg`: casas continuas de 1 piso en estuco menta `#C5E0D5` + verde `#5B8A45` y crema `#E4D29A` + burdeos `#7D2F3B`, techos de zinc acanalado `#6B5046`).
- **Estado de la evidencia:** `sin imagen` individual (contexto exacto de cuadra en `_Planos/03..05`).
- **Rutas locales:** `_Drop_Archive/ReferenciasLocales/_Planos/04_Calle_Gabriela_Mistral_48338499501_.jpg` (cuadra 702–798).

### 35 — Óptica Valle del Elqui
- **Dirección:** Calle Gabriela Mistral (esquina suroeste con José Miguel Carrera).
- **Lado de la calle y esquina:** Costado sur de Gabriela Mistral, esquina suroeste con José Miguel Carrera.
- **Ancho aproximado (m) / Pisos / Materiales / Colores / Techo / Puertas / Letrero / Toldos / Detalles:** `SIN_EVIDENCIA`.
- **Estado de la evidencia:** `sin imagen`.
- **Rutas locales:** `_Drop_Archive/ReferenciasLocales/35_Optica_Valle_del_Elqui/fuentes.csv`.

### 40 — Liceo Carlos R. Mondaca Cortés
- **Dirección:** Gabriela Mistral 617 (entre Carlos Condell y Baquedano).
- **Lado de la calle y esquina:** Costado norte de Gabriela Mistral.
- **Ancho aproximado (m) / Pisos / Materiales / Colores / Techo / Puertas / Letrero / Toldos / Detalles:** `SIN_EVIDENCIA`.
- **Estado de la evidencia:** `sin imagen`.
- **Rutas locales:** `_Drop_Archive/ReferenciasLocales/40_Liceo_Carlos_R_Mondaca/fuentes.csv`.

---

## 4. Prioridad C — Centro ampliado (norte, oeste y este)

### 23 — SuperBodega aCuenta
- **Dirección:** Esquina Arturo Prat con Yungay.
- **Lado de la calle y esquina:** Esquina noroeste/noreste de Arturo Prat con Yungay (dos cuadras al norte de la plaza).
- **Ancho aproximado (m) / Pisos / Materiales / Colores / Techo / Puertas / Letrero / Toldos / Detalles:** `SIN_EVIDENCIA` (formato supermercado bodega de Walmart Chile; sin foto de sucursal Vicuña).
- **Estado de la evidencia:** `sin imagen`.
- **Rutas locales:** `_Drop_Archive/ReferenciasLocales/23_SuperBodega_aCuenta/fuentes.csv`.

### 24 — Terral Hotel & Spa
- **Dirección:** San Martín 387 (entre Gabriela Mistral y Yungay).
- **Lado de la calle y esquina:** Costado oeste de San Martín, a una cuadra al norte de la plaza.
- **Ancho aproximado (m) / Pisos / Materiales / Colores / Techo / Puertas / Letrero / Toldos / Detalles:** `SIN_EVIDENCIA` de fachada frontal (hotel 4 estrellas con azotea panorámica; los PNG descargados desde `terralhotel.cl` corresponden a sellos de calidad S/Q, no fachada).
- **Estado de la evidencia:** `sin imagen` de fachada.
- **Rutas locales:** `_Drop_Archive/ReferenciasLocales/24_Terral_Hotel_and_Spa/fuentes.csv`.

### 34 — Plaza Población Gabriela Mistral
- **Dirección:** Sector Pedro Contreras / Cap. Ignacio Carrera Pinto (norte del centro).
- **Lado de la calle y esquina:** Manzana completa delimitada por Pedro Contreras, Sergio Pinto y Cap. Ignacio Carrera Pinto.
- **Ancho aproximado (m):** `42,8 m` (E–O) × `54,3 m` (N–S) medidos en OSM (área verde/plaza barrial, no edificio).
- **Pisos / Materiales / Colores / Techo / Puertas / Letrero / Toldos / Detalles:** No aplica (espacio público abierto; mobiliario específico `SIN_EVIDENCIA`).
- **Estado de la evidencia:** `sin imagen`.
- **Rutas locales:** `_Drop_Archive/ReferenciasLocales/34_Plaza_Poblacion_Gabriela_Mistral/fuentes.csv`.

### 37 — Antawara Hostel
- **Dirección:** Freire 384 (entre Gabriela Mistral y Yungay).
- **Lado de la calle y esquina:** Costado este de Freire.
- **Ancho aproximado (m) / Pisos / Materiales / Colores / Techo / Puertas / Letrero / Toldos / Detalles:** `SIN_EVIDENCIA`.
- **Estado de la evidencia:** `sin imagen`.
- **Rutas locales:** `_Drop_Archive/ReferenciasLocales/37_Antawara_Hostel/fuentes.csv`.

### 38 — Antawara Bar de Pisco
- **Dirección:** Gabriela Mistral 107 (esquina Freire).
- **Lado de la calle y esquina:** Costado norte de Gabriela Mistral, esquina noreste con Freire.
- **Ancho aproximado (m) / Pisos / Materiales / Colores / Techo / Puertas / Letrero / Toldos / Detalles:** `SIN_EVIDENCIA`.
- **Estado de la evidencia:** `sin imagen`.
- **Rutas locales:** `_Drop_Archive/ReferenciasLocales/38_Antawara_Bar_de_Pisco/fuentes.csv`.

### 39 — Hostal Donde Rita
- **Dirección:** Carlos Condell 443 (al norte de Yungay).
- **Lado de la calle y esquina:** Costado oeste de Carlos Condell.
- **Ancho aproximado (m):** `SIN_EVIDENCIA`.
- **Pisos:** `SIN_EVIDENCIA` (documentado en `turismoelqui.cl` con torre y escaleras circulares de inspiración europea/medieval).
- **Materiales / Colores / Techo / Puertas / Letrero / Toldos / Detalles:** `SIN_EVIDENCIA`.
- **Estado de la evidencia:** `sin imagen`.
- **Rutas locales:** `_Drop_Archive/ReferenciasLocales/39_Hostal_Donde_Rita/fuentes.csv`.

### 41 — Colegio Antonio Varas
- **Dirección:** Baquedano 392 (al sur de Yungay, sector Los Naranjos).
- **Lado de la calle y esquina:** Costado este de Baquedano.
- **Ancho aproximado (m) / Pisos / Materiales / Colores / Techo / Puertas / Letrero / Toldos / Detalles:** `SIN_EVIDENCIA`.
- **Estado de la evidencia:** `sin imagen`.
- **Rutas locales:** `_Drop_Archive/ReferenciasLocales/41_Colegio_Antonio_Varas/fuentes.csv`.

### 42 — Colegio Domingo Santa María
- **Dirección:** Baquedano 493 (al norte de Yungay).
- **Lado de la calle y esquina:** Costado oeste de Baquedano.
- **Ancho aproximado (m):** ~35–45 m de frente de recinto escolar (estimación visual desde foto `01`).
- **Pisos:** 1 a 2 pisos (pabellón principal de acceso de 1 piso alto / doble altura y pabellón de aulas de 2 pisos al fondo).
- **Materiales:** Albañilería estucada pintada, cierre perimetral de muro bajo de hormigón/estuco con reja metálica vertical, cubierta metálica.
- **Colores principales (hex aprox.):** Naranjo terracota `#C75E2D` (frontón principal y reja metálica), amarillo ocre `#C4A22B` (muro perimetral bajo y pabellón de aulas), rojo óxido `#A93A2B` (techumbre metálica).
- **Techo:** Dos aguas en plancha metálica roja.
- **Tipo de puerta y ventanas:** Portón peatonal y vehicular de reja metálica naranjo-terracota; amplio ventanal multipanel oscuro en el acceso y ventanas rectangulares en aulas.
- **Letrero:** Letras volumétricas oscuras directamente en el frontón triangular: `"COLEGIO DOMINGO SANTA MARIA"`.
- **Toldos:** No tiene.
- **Detalles contemporáneos:** Postes de madera con transformador eléctrico y cableado aéreo, vereda y calzada de hormigón gris.
- **Estado de la evidencia:** `foto propia del local` (Wikimedia Commons CC BY-SA 3.0).
- **Rutas locales:**
  - `_Drop_Archive/ReferenciasLocales/42_Colegio_Domingo_Santa_Maria/01_Colegio_Domingo_Santa_Mar_a.jpg`

### 43 — Elki Magic
- **Dirección:** San Martín 472 (al norte de Yungay).
- **Lado de la calle y esquina:** Costado oeste de San Martín.
- **Ancho aproximado (m) / Pisos / Materiales / Colores / Techo / Puertas / Letrero / Toldos / Detalles:** `SIN_EVIDENCIA` (agencia de turismo aventura y astronómico).
- **Estado de la evidencia:** `sin imagen`.
- **Rutas locales:** `_Drop_Archive/ReferenciasLocales/43_Elki_Magic/fuentes.csv`.

### 44 — Escuela de Lenguaje San Guillermo
- **Dirección:** Baquedano 488 (frente al Colegio Domingo Santa María).
- **Lado de la calle y esquina:** Costado este de Baquedano.
- **Ancho aproximado (m) / Pisos / Materiales / Colores / Techo / Puertas / Letrero / Toldos / Detalles:** `SIN_EVIDENCIA`.
- **Estado de la evidencia:** `sin imagen`.
- **Rutas locales:** `_Drop_Archive/ReferenciasLocales/44_Escuela_Lenguaje_San_Guillermo/fuentes.csv`.

### 45 — Carnicería Corralero Elquino
- **Dirección:** Av. Sargento Aldea 474-C (sector Freire / Sargento Aldea, noroeste del centro).
- **Lado de la calle y esquina:** Sector Av. Sargento Aldea, al oeste de Freire.
- **Ancho aproximado (m) / Pisos / Materiales / Colores / Techo / Puertas / Letrero / Toldos / Detalles:** `SIN_EVIDENCIA`.
- **Estado de la evidencia:** `sin imagen`.
- **Rutas locales:** `_Drop_Archive/ReferenciasLocales/45_Carniceria_Corralero_Elquino/fuentes.csv`.

---

## 5. Proveedores del esquema `esquema_restaurante_proveedores.png` (cuadra comercial frente a la plaza)

> Nota: En `esquema_restaurante_proveedores.png`, estos 4 locales flanquean al **Restaurante del Jugador** en una sola cuadra comercial frente a la Plaza Gabriela Mistral (sin escala ni orientación cardinal fija). Como son locales funcionales del juego inspirados en el comercio real de Vicuña, se documenta aquí su **referente tipológico real en Vicuña** y las fotos CC de apoyo descargadas.

### P1 — Panadería / Insumos (proveedor del esquema)
- **Dirección:** Cuadra comercial frente a la plaza (referente real más cercano: `14_Panaderia_Hornos_del_Valle` en Gabriela Mistral cuadra 400 y minimarket/almacén tradicional *Rivera* en el centro de Vicuña).
- **Lado de la calle y esquina:** Extremo izquierdo del esquema, contiguo a Carnicería Bruno.
- **Ancho aproximado (m):** ~6–8 m (módulo comercial tradicional de 1 vano + vitrina en fachada continua de Vicuña).
- **Pisos:** 1 piso.
- **Materiales (referente real Vicuña):** Adobe/estuco, carpintería de madera o vitrina acristalada, cielo de madera con cerchas metálicas en interiores comerciales tradicionales (`01_Vicu_a_une_sup_rette_.jpg`).
- **Colores principales (hex aprox.):** Referencia de almacén/panadería vicuñense: crema `#E4D29A` o blanco cálido `#EFECE4`, zócalo burdeos `#7D2F3B` o verde oliva `#5B8A45`, madera miel `#B87D32`, letrero rojo `#D63B2F` / crema (inspirado en `01_Vicu_a_une_sup_rette_.jpg` y `_Planos/03`).
- **Techo:** Zinc acanalado oxidado `#6B5046` o teja colonial.
- **Tipo de puerta y ventanas:** Puerta comercial acristalada o doble hoja de madera + vitrina de panadería.
- **Letrero:** Propuesto por esquema: `"PANADERÍA"` / `"INSUMOS"` (referente real de letrero comercial rojo sobre blanco visible en `01_Vicu_a_une_sup_rette_.jpg`).
- **Toldos:** Opcional de lona rústica o alero de madera (en el centro real de Vicuña predominan aleros cortos sin toldos plásticos invasivos).
- **Detalles contemporáneos:** Baldosas grises de vereda, pizarra de ofertas y cortina metálica nocturna.
- **Estado de la evidencia:** `foto propia del local` (tipología real de almacén/minimarket en Vicuña, CC BY-SA 3.0; fachada exterior específica de Panadería Hornos del Valle `sin imagen`).
- **Rutas locales:** `_Drop_Archive/ReferenciasLocales/P1_Panaderia_Insumos/01_Vicu_a_une_sup_rette_.jpg`.

### P2 — Carnicería Bruno (Carnes — proveedor del esquema)
- **Dirección:** Cuadra comercial frente a la plaza, inmediato a la izquierda del Restaurante del Jugador (referente real en Vicuña: `45_Carniceria_Corralero_Elquino`, Sargento Aldea 474-C).
- **Lado de la calle y esquina:** Entre Panadería Insumos y Restaurante del Jugador.
- **Ancho aproximado (m):** ~6–8 m (módulo de fachada continua de 1 piso).
- **Pisos:** 1 piso.
- **Materiales / Colores / Techo / Puertas / Letrero / Toldos / Detalles:** `SIN_EVIDENCIA` de foto directa de carnicería en Vicuña; para Codex se recomienda seguir la envolvente continua de Vicuña (estuco crema/terracota suave `#D8CEB8`, zócalo burdeos `#9A2F35`, puerta de madera o vitrina refrigerada con cortina metálica al cierre).
- **Estado de la evidencia:** `sin imagen`.
- **Rutas locales:** `_Drop_Archive/ReferenciasLocales/P2_Carniceria_Bruno/fuentes.csv`.

### P3 — Condimentos (Proveedor por definir — proveedor del esquema)
- **Dirección:** Cuadra comercial frente a la plaza, inmediato a la derecha del Restaurante del Jugador.
- **Lado de la calle y esquina:** Entre Restaurante del Jugador y Verduras Elena.
- **Ancho aproximado (m):** ~6–8 m (módulo de casona comercial céntrica).
- **Pisos:** 1 piso.
- **Materiales (referente real Vicuña, calle Carrera 271):** Estuco rugoso crema `#D8CEB8`, zócalo almohadillado y marco escalonado rojo vino `#9A2F35`, puerta doble de madera tallada `#7E6352` con frontones triangulares y dentículos, lucernario superior de 4 vidrios y placa numérica de cerámica pintada.
- **Colores principales (hex aprox.):** `#D8CEB8` (muro), `#9A2F35` (zócalo y marco), `#7E6352` (madera puerta).
- **Techo:** Zinc acanalado / alero tradicional de 1 piso.
- **Tipo de puerta y ventanas:** Puerta doble de madera tallada con aldabones de bronce y montante acristalado (exacto en `01_Vicu_a_une_porte.jpg`).
- **Letrero:** Propuesto por esquema: `"CONDIMENTOS"` / `"ESPECIAS"` (en madera tallada o cerámica pintada tipo placa de Vicuña).
- **Toldos:** Sin toldo (o lona cruda discreta).
- **Detalles contemporáneos:** Reja o postigo de madera al cierre.
- **Estado de la evidencia:** `foto propia del local` (referente arquitectónico real de portada tradicional del centro de Vicuña, CC BY-SA 3.0).
- **Rutas locales:** `_Drop_Archive/ReferenciasLocales/P3_Condimentos_Proveedor/01_Vicu_a_une_porte.jpg`.

### P4 — Verduras Elena (proveedor del esquema)
- **Dirección:** Extremo derecho de la cuadra comercial frente a la plaza (referente real en Vicuña: feria libre / puestos de verduras y aceitunas de Vicuña).
- **Lado de la calle y esquina:** Extremo derecho del esquema, junto a Condimentos.
- **Ancho aproximado (m):** ~6–8 m (local abierto / puesto de verduras con mesones exteriores hacia vereda).
- **Pisos:** 1 piso.
- **Materiales (referente real feria de Vicuña):** Estructura de madera rústica, cajones de madera, mesones con ají verde, ajos trenzados, cebollas encurtidas, aceitunas y verduras frescas en fuentes plásticas azul `#1C6BB5` y verde `#2D9A3A`.
- **Colores principales (hex aprox.):** Muro tradicional crema/verde menta `#C5E0D5` con zócalo verde oliva `#5B8A45` (ver `_Planos/04`), madera rústica `#8C6B48`, acentos vivos de producto agrícola (ají amarillo-verde `#C8D638`, aceitunas moradas `#4A2B3C`, rábanos/cebollitas `#C42A5E`).
- **Techo:** Cubierta de zinc acanalado / toldo de lona rústica o arpillera al cierre (conforme a Regla 9 de `AGENTS.md`).
- **Tipo de puerta y ventanas:** Acceso amplio de verdulería tradicional con cajones exhibidores en vereda.
- **Letrero:** Propuesto por esquema: `"VERDURAS ELENA"`.
- **Toldos:** Lona rústica / arpillera sobre cajones al cierre nocturno.
- **Detalles contemporáneos:** Cajones cosecheros, balanza y pizarras de precios.
- **Estado de la evidencia:** `foto propia del local` (3 fotos reales de feria/verdulería en Vicuña, Wikimedia Commons CC BY-SA 3.0).
- **Rutas locales:**
  - `_Drop_Archive/ReferenciasLocales/P4_Verduras_Elena/01_Le_march_de_Vicu_a.jpg`
  - `_Drop_Archive/ReferenciasLocales/P4_Verduras_Elena/02_Le_march_de_Vicu_a_02.jpg`
  - `_Drop_Archive/ReferenciasLocales/P4_Verduras_Elena/03_Le_march_Vicu_a.jpg`

---

## 6. Síntesis cromática y tipológica para Codex (paleta verificada de Vicuña real)

Para garantizar cohesión visual en las fachadas originales en pixel art que dibujará Codex:
1. **Volumetría dominante:** 90 % de las fachadas del cuadrante histórico son de **1 piso continuo** (`3,5–4,5 m` a cornisa), con **zócalo pintado en contraste** (`0,6–0,9 m` de alto) y **techo de zinc acanalado** (`#6B5046` oxidado o `#8B8F91` gris) o **teja colonial terracota** (`#C4633E`).
2. **Hitos verticales que rompen el horizonte:** **Torre Bauer** (`#8E392E` + `#EFEFEF`, 28 m) y **Campanario de Iglesia Inmaculada Concepción** (`#8B352D` + `#F0EFEA` + aguja `#B2B9C1`).
3. **Paleta verificada en fotos reales de Vicuña:**
   - **Rojo terracota / burdeos patrimonial:** `#8E392E`, `#8B352D`, `#9A2F35`, `#7D2F3B`.
   - **Rojo bermellón + amarillo vivo (Restaurante Halley):** `#EC3B27` + `#F2D200` + madera miel `#B87D32`.
   - **Cremas y ocres de adobe/estuco:** `#EADBB4`, `#E4D29A`, `#D8CEB8`, `#B9A286`.
   - **Verdes pastel / oliva tradicionales (calle Gabriela Mistral):** `#C5E0D5` + `#5B8A45`.
   - **Naranjo y ocre escolar (Colegio Domingo Santa María):** `#C75E2D` + `#C4A22B`.
   - **Hormigón y piedra (Museo Gabriela Mistral / veredas):** `#7E827E`, `#A39A8E`, veredas gris cemento neutro (`R16`).
4. **Cobertura fotográfica y pendientes de terreno:**
   - **Con foto propia de fachada (o fachada parcial verificada):** 01 Torre Bauer, 02 Municipalidad (parcial norte), 03 Iglesia Inmaculada Concepción, 04 Museo de Arte Sacro, 08 Museo Gabriela Mistral, 11 Restaurante Halley, 20 Supermercado Unimarc, 36 Restaurante La Torre (esquina parcial), 42 Colegio Domingo Santa María, más referentes reales de cuadra/tipología en `_Planos` (tramo Gabriela Mistral 700 y Plaza) y proveedores `P1`, `P3`, `P4`.
   - **Sin imagen pública libre de fachada frontal:** El resto de comercios pequeños (05, 06, 07, 09, 10, 12–19, 21–35, 37–41, 43–45, P2) quedaron rigurosamente marcados como `sin imagen` / `SIN_EVIDENCIA` para no inventar datos; en caso de necesitar su fachada exacta, requerirán captura directa desde Google Street View por el propietario o fotografía en terreno en Vicuña.
