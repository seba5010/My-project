# Piezas Faltantes de Arte — PV4 (Plaza Gabriela Mistral Sección 11)

**Fecha:** 2026-12-16
**Destinatario:** Codex (Dirección de Arte)
**Origen:** Rediseño de Plaza Gabriela Mistral según `DISENO_PLAZA_V2.md` §11 y el boceto del dueño (`V2/boceto_dueno_redondelas.png`).

En cumplimiento de la regla de arte de PV4, **Antigravity no dibuja ni genera PNG**. Para cada pieza faltante se colocó en la escena un GameObject marcador vacío nombrado `TODO_ARTE_<pieza>` **sin `SpriteRenderer` ni sprite** (cero placeholders blancos, R27), en las coordenadas exactas donde deberá montarse la pieza final una vez aprobada.

---

## Lista de piezas requeridas (estándar premium, reglas 6–8, 16 PPU, Point, sin compresión, variantes R33 `_dawn` / `_sunset` / `_night`)

| # | Pieza / Prefijo de marcador en escena | Cantidad de marcadores | Ubicación / Uso según §11 | Especificación sugerida |
|---|---|---|---|---|
| 1 | `pileta_concava_mistral` (`TODO_ARTE_pileta_concava_mistral`) | 1 | Centro de la plaza `(49, 21)`, bajo el rostro pétreo protegido de Gabriela Mistral v5 (sin tocar su PNG/`.meta`) | Espejo de agua cóncavo circular (~8×8 casillas, `128×128 px` a 16 PPU, pivote `Center`) con borde de piedra labrada por los canteros de Vicuña, reflejos de agua calmos y oclusión interior. |
| 2 | `escultura_ceramica_*` (`TODO_ARTE_escultura_ceramica_1..8`) | 8 | Circuito interior a lo largo del anillo medio oval (`rx=11.5, ry=9.5`, sin bloquear el sendero) | Colección de 6 a 8 esculturas de cerámica/greda mistralianas sobre plinto de piedra (~`32×48 px` a 16 PPU, pivote `BottomCenter`), estilo Escuela de Canteros / Museo Gabriela Mistral. |
| 3 | `jardinera_monumental_*` (`TODO_ARTE_jardinera_monumental_1..4`) | 4 | Cruces de las diagonales con el anillo medio (`NE, NO, SE, SO`, desplazadas al borde del prado sin obstruir el paso) | Jardineras monumentales de piedra labrada y murales bajos de piedra/cerámica (~`48×32 px` a 16 PPU, pivote `BottomCenter`). |
| 4 | `cipres_*` (`TODO_ARTE_cipres_1..12`) | 12 | Perímetro del anillo exterior oval (`rx=19.0, ry=14.0`, lado exterior del paseo) | Cipreses columnares esbeltos (~`32×80 px` a 16 PPU, pivote `BottomCenter`), follaje denso 4× Lanczos con 1.500+ tonos (regla 8), que marcan la silueta del anillo exterior. |
| 5 | `farol_bajo_*` (`TODO_ARTE_farol_bajo_1..12`) | 12 | Borde del anillo exterior y del anillo medio (junto a los faroles existentes provisionales `street_lamp_vicuna`, para reemplazarlos luego) | Farol peatonal de baja altura del eje mistraliano (~`24×36 px` a 16 PPU, pivote `BottomCenter`, con variantes `_dawn`, `_sunset`, `_night`). |
| 6 | `bebedero_piedra_*` (`TODO_ARTE_bebedero_piedra_1..4`) | 4 | 1 por cuadrante junto al anillo medio/exterior (para reemplazar `bebedero.png` actual) | Bebedero de piedra labrada elquina (~`24×28 px` a 16 PPU, pivote `BottomCenter`). |
| 7 | `restaurant_facade_stage0..3` (`TODO_ARTE_restaurant_facade`) | 4 etapas (1 marcador en `05_Vicuna`) | Edificio `RestaurantFacade` en `(0, 0)` de `05_Vicuna.unity` (donde estaba el restaurante en la ciudad, R1 / R37). Usa temporalmente `facade_casona_colonial_vicuna`. | 4 sprites progresivos en `Assets/_Projet/Resources/Decorations/restaurant_facade_stage0.png` .. `restaurant_facade_stage3.png` (64×80 px / 4×5 tiles a 16 PPU, pivote `BottomCenter`, Point, sin compresión, variantes R33) mostrando la evolución del restaurante según expansiones compradas (etapa 0 humilde → etapa 3 casona gastronómica consolidada). |
| 8 | `quitasol_terraza` (`TODO_ARTE_quitasol_terraza_1..2`) | 2 marcadores en `02_Restaurant` | Terraza norte del patio interior (`(-5.5, 8.2)` y `(5.5, 8.2)` a ambos lados de `Entrance_DoubleDoors`, R1B). | Quitasol de lona crema/terracota estilo casona elquina (~`48×48 px` a 16 PPU, pivote `BottomCenter`, Point, sin compresión, variantes R33 `_dawn` / `_sunset` / `_night`) con mástil de madera y sombra de contacto suave. |

---

## Notas de integración

- El rostro de Gabriela Mistral v5 (`decor_monumento_mistral.png`) y la Torre Bauer v4 (`decor_torre_bauer.png`) permanecen **100 % intactos** (patrimonio protegido).
- Mientras Codex entrega `farol_bajo_*` y `bebedero_piedra_*`, la escena mantiene faroles `street_lamp_vicuna.png` y bebederos `bebedero.png` existentes sin solapes para que la plaza sea jugable e iluminable de inmediato, junto con los marcadores `TODO_ARTE_*` en sus ubicaciones destino.
- Cuando Codex entregue los PNG en `Candidatos/Plaza_V3/` (o `Candidatos/Plaza_V2/`), `PlazaCompositionBuilder` podrá sustituir cada `TODO_ARTE_<pieza>` por su sprite definitivo sin alterar el trazado de anillos y diagonales.

---

## Piezas faltantes de Ciudad Vicuña 2026 (R2 — `05_Vicuna.unity`, marcadores `TODO_ARTE_fachada_*` y `TODO_ARTE_cartel_calle_*`)

Para cada local/hito de la leyenda de 45 referencias y los hitos extra del dueño que aún no cuenta con fachada propia dedicada, `BuildVicunaCity2026Batch` coloca una **fachada colonial genérica sin letrero comercial** (nunca reutilizando el letrero de otro negocio) acompañada de un GameObject marcador vacío `TODO_ARTE_fachada_<slug>` sin `SpriteRenderer` ni `Collider2D`.

### Fachadas faltantes de la leyenda (45 puntos) y hitos extra del dueño

| # Leyenda | Nombre del local / hito | Dirección / Sector | Marcador en escena |
|---|---|---|---|
| 08 | Museo Gabriela Mistral | Gabriela Mistral 759 | `TODO_ARTE_fachada_vic_008_*` |
| 09 | Museo Entomológico | Chacabuco 334 · junto a Casa de la Cultura | `TODO_ARTE_fachada_vic_009_*` |
| 10 | Heladería La Bilbaína | Gabriela Mistral 383 | `TODO_ARTE_fachada_vic_010_*` |
| 11 | Restaurante Halley | Gabriela Mistral 404 | `TODO_ARTE_fachada_vic_011_*` |
| 12 | Café Zamora | Gabriela Mistral, frente a la plaza | `TODO_ARTE_fachada_vic_012_*` |
| 13 | Club Social de Elqui | Gabriela Mistral | `TODO_ARTE_fachada_vic_013_*` |
| 14 | Panadería Hornos del Valle | Gabriela Mistral | `TODO_ARTE_fachada_vic_014_*` |
| 15 | Fuente de Soda El Cobre | Gabriela Mistral 507 | `TODO_ARTE_fachada_vic_015_*` |
| 16 | Restaurante Tupananchis | Gabriela Mistral 529 | `TODO_ARTE_fachada_vic_016_*` |
| 17 | Cafetería Antuan | Gabriela Mistral | `TODO_ARTE_fachada_vic_017_*` |
| 18 | Farmacias del Dr. Simi | Gabriela Mistral 514 | `TODO_ARTE_fachada_vic_018_*` |
| 20 | Supermercado Unimarc | Chacabuco 302 | `TODO_ARTE_fachada_vic_020_*` |
| 21 | BancoEstado | Chacabuco 384 | `TODO_ARTE_fachada_vic_021_*` |
| 22 | Bata | Arturo Prat, junto a Chacabuco | `TODO_ARTE_fachada_vic_022_*` |
| 23 | SuperBodega aCuenta | Arturo Prat / Yungay | `TODO_ARTE_fachada_vic_023_*` |
| 25 | Hotel Halley | Gabriela Mistral 542 | `TODO_ARTE_fachada_vic_025_*` |
| 26 | Solar Madariaga Hotel | Gabriela Mistral 683 | `TODO_ARTE_fachada_vic_026_*` |
| 27 | Hostel Michel | Gabriela Mistral 573 | `TODO_ARTE_fachada_vic_027_*` |
| 28 | Aloe Restorán | Gabriela Mistral 697 | `TODO_ARTE_fachada_vic_028_*` |
| 29 | Hostal Bayti | Gabriela Mistral 718 | `TODO_ARTE_fachada_vic_029_*` |
| 30 | Correos de Chile | Gabriela Mistral 270 | `TODO_ARTE_fachada_vic_030_*` |
| 31 | Cuerpo de Bomberos | San Martín | `TODO_ARTE_fachada_vic_031_*` |
| 32 | Terminal de Buses | Arturo Prat / O'Higgins | `TODO_ARTE_fachada_vic_032_*` |
| 33 | Registro Civil | San Martín 275 | `TODO_ARTE_fachada_vic_033_*` |
| 34 | Plaza Población Gabriela Mistral | Sector Pedro Contreras / Carrera Pinto | `TODO_ARTE_fachada_vic_034_*` |
| 35 | Óptica Valle del Elqui | Gabriela Mistral | `TODO_ARTE_fachada_vic_035_*` |
| 36 | Restaurante La Torre | Gabriela Mistral / San Martín | `TODO_ARTE_fachada_vic_036_*` |
| 37 | Antawara Hostel | Freire 384 | `TODO_ARTE_fachada_vic_037_*` |
| 38 | Antawara Bar de Pisco | Gabriela Mistral / Freire | `TODO_ARTE_fachada_vic_038_*` |
| 39 | Hostal Donde Rita | Condell 443 | `TODO_ARTE_fachada_vic_039_*` |
| 40 | Liceo Carlos R. Mondaca Cortés | Gabriela Mistral 617 | `TODO_ARTE_fachada_vic_040_*` |
| 41 | Colegio Antonio Varas | Baquedano 392 | `TODO_ARTE_fachada_vic_041_*` |
| 42 | Colegio Domingo Santa María | Baquedano 493 | `TODO_ARTE_fachada_vic_042_*` |
| 43 | Elki Magic | San Martín 472 | `TODO_ARTE_fachada_vic_043_*` |
| 44 | Escuela de Lenguaje San Guillermo | Baquedano 488 | `TODO_ARTE_fachada_vic_044_*` |
| 45 | Carnicería Corralero Elquino | Sector Freire / Sargento Aldea | `TODO_ARTE_fachada_vic_045_*` |
| EXT-01 | Hospital San Juan de Dios de Vicuña | Arturo Prat / San Juan de Dios | `TODO_ARTE_fachada_ext_01_*` |
| EXT-02 | Rancho Elquino | Sector norte / ex-Línea Férrea | `TODO_ARTE_fachada_ext_02_*` |
| EXT-03 | Ferretería Aldea | Av. Sargento Aldea / Maipú | `TODO_ARTE_fachada_ext_03_*` |
| EXT-04 | Panadería Toscana Vicuña | Sector poniente / Maipú | `TODO_ARTE_fachada_ext_04_*` |
| EXT-05 | Oficina Observatorio del Pangue | San Martín frente a la plaza | `TODO_ARTE_fachada_ext_05_*` |
| EXT-06 | COPEC | Av. Sargento Aldea / Av. Las Delicias | `TODO_ARTE_fachada_ext_06_*` |
| EXT-07 | Restaurante La Picá | Av. Las Delicias / Arturo Prat | `TODO_ARTE_fachada_ext_07_*` |
| EXT-08 | Restorante Charito | Av. Las Delicias / Infante | `TODO_ARTE_fachada_ext_08_*` |

### Carteles de nombre de calle (`TODO_ARTE_cartel_calle_<calle>`)
- 21 marcadores `TODO_ARTE_cartel_calle_*` colocados junto a los postes `street_sign_vicuna.png` en las arterias principales: *Sargento Aldea, Freire, Infante, San Martín, Arturo Prat, José Miguel Carrera, Condell, Baquedano, Riquelme, Yungay, Gabriela Mistral, Chacabuco, O'Higgins, Alameda Las Delicias, Maipú, Los Guindos, Néstor Iribarren, Hierro Viejo, Callejón Las Purísimas, San Isidro, Cerro de La Virgen*.

## 10. Paraderos de Micro / Colectivo y Mirador Cerro de La Virgen (R2B)

- 5 marcadores vacíos `TODO_ARTE_paradero_*` (sin `SpriteRenderer` ni `Collider2D`, R27) sobre el componente `FastTravelStop` en `Paraderos_Micro_Vicuna`:
  - `TODO_ARTE_paradero_restaurante` (Calle Chacabuco frente a la plaza, `51, -5`)
  - `TODO_ARTE_paradero_plaza` (Plaza Gabriela Mistral, `25, 53`)
  - `TODO_ARTE_paradero_terminal` (Terminal de Buses de Vicuña)
  - `TODO_ARTE_paradero_hospital` (Hospital San Juan de Dios de Vicuña)
  - `TODO_ARTE_paradero_mirador` (Mirador Cerro de La Virgen, acceso NE)
- 1 marcador vacío `TODO_ARTE_mirador_cerro_la_virgen` en la cumbre del Cerro de La Virgen (junto al sendero peatonal OSM `steps`/`path`).
- Arte sugerido para Codex: refugio peatonal / letrero de paradero de micro/colectivo típico del Valle de Elqui (techo liviano de madera/zinc, poste azul/amarillo de locomoción colectiva, PPU 16, Point, sin compresión, variantes horarias R33).

## 11. Habitaciones Interiores de Expansión en `02_Restaurant` (R1C — 2026-12-16)

Tras la aclaración R1C del propietario (`02_Restaurant` es solo el interior del edificio rodeado de fondo negro sólido, y las 4 expansiones son habitaciones pegadas a los muros), se colocan 4 marcadores vacíos `TODO_ARTE_*` (sin `SpriteRenderer` ni `Collider2D`, R27) dentro de `Restaurant_Expansion_Rooms`:

| Marcador en escena | Habitación | Arte sugerido para Codex (PPU 16, Point, sin compresión) |
|---|---|---|
| `TODO_ARTE_tragaluz_huerto` | `Room_Huerto` (`exp_crops`, patio de luz interior techado oeste) | Marco/vigas de tragaluz interior con haz de luz natural cálida sobre el patio de cultivo interior |
| `TODO_ARTE_galeria_terraza_arco` | `Room_Terraza` (`exp_terrace`, galería norte con baldosa de greda) | Arcos coloniales de galería interior elquina / ventanales interiores con luz de valle |
| `TODO_ARTE_sala_taller_mesones` | `Room_Taller` (`exp_crafting`, sala este-norte) | Mesones artesanales de molienda/carpintería gastronómica y estantes de herramientas |
| `TODO_ARTE_sala_mercado_estanterias` | `Room_Mercado` (`exp_market`, sala este-sur) | Estanterías y vitrinas interiores de despensa/mercado local para venta de productos |
