# Plan de diseño — Mesón de la caja (`cand_mesa_caja.png`)

## Contrato y objetivo
- **Lienzo**: `64x72 px`, RGBA transparente (`32 px = 1 casilla`, 2x1 casillas).
- **Mueble**: ancho `62 px` (`x=1..62`), alto `44 px` (`y=26..69`: contorno superior `y=26`, zócalo hasta `y=69` con sombra suave en `y=68..71`), igualado a los mesones de cocina.
- **Estilo**: vista frontal 3/4 superior, contorno violáceo `#2A1822`, luz arriba-izquierda, paleta cálida de `station_mesaamasado` (`referencias_x4.png`) y familia del comedor (`comedor_actual.png`).
- **Restricciones**: píxel a píxel sin suavizado ni Lanczos; Python 3 + Pillow; sin `numpy`; sin `while`; semilla fija `20261225`.

## Materiales y paletas (hex, >= 5 tonos por material)
- **Contorno / sombra**: `#2A1822` (contorno), `#3B1D1B` (sombra proyectada), `#22101A` (sombra suelo con alpha).
- **Madera cálida (8)**: `#FCE2AE`, `#F6CA86`, `#E8A662`, `#CC7E44`, `#A65C32`, `#7A3F24`, `#5C2E1E`, `#4E261A`.
- **Bronce / latón (6)**: `#FFF2B2`, `#E8B84E`, `#C48B2E`, `#8E5B1C`, `#5A3412`, `#3A200C`.
- **Vidrio (5)**: `#F2FDFF`, `#C4EBF5`, `#8AC4D6`, `#5A8FA6`, `#385E74`.
- **Monedas (5)**: `#FFF3A8`, `#F2C644`, `#D49624`, `#9E6418`, `#6E3E12`.
- **Greda / terracota (5)**: `#EA925E`, `#D67240`, `#B8542C`, `#8C381C`, `#5C2212`.
- **Follaje (5)**: `#A2DF74`, `#6EC04E`, `#469638`, `#2E6E2C`, `#1F4A22`.
- **Flor fucsia (5) + pistilo (2)**: `#FFA8D6`, `#FF5CAE`, `#DE2882`, `#A6165E`, `#6E0F44`; centro `#FFE26A`, `#E09A20`.

## Medidas en píxeles de cada pieza
- **Margen superior (objetos y caja)**: `y=0..25`.
- **Cubierta superior (`16 px` de fondo, `62 px` ancho)**: contorno `y=26` (`x=2..61`), madera `x=2..61, y=27..42` en 3 tablones de 4 px (`28..31`, `33..36`, `38..41`) con juntas (`y=32, 37`), vetas, nudos y bisel iluminado arriba-izquierda (`y=27, 42`).
- **Canto delantero**: `x=1..62, y=43..45` (3 px: luz `y=43`, sombra `y=44`, contorno `y=45`).
- **Frente cerrado unificado (`y=46..64`, `19 px`)**: `x=3..60`, con sombra bajo cubierta en `y=46..47`.
- **Pilastras laterales**: `x=4..8` y `x=55..59` (`y=47..64`), veta vertical y 4 escuadras de bronce con remaches (`y=47..50`, `y=61..64`).
- **Moldura superior**: `x=4..59, y=48..49` (brillo arriba `y=48`, línea de sombra `y=49`).
- **Nivel único frontal (`y=50..61`, `12 px`)**:
  - Cajones laterales izquierdo `x=9..20` y derecho `x=43..54` (`12x12 px`), bisel, 4 remaches esquineros y tirador de bronce esculpido `6x3 px` (`x=12..17` y `x=46..51`, `y=54..56`).
  - Montantes intermedios `x=21..22` y `x=41..42` con veta vertical y remaches de bronce (`y=51, 60`).
  - Panel central tallado `x=23..40` (`18x12 px`): marco oscuro + relieve tallado de flor de 5 pétalos y espigas simétricas (`x=24..39, y=51..60`).
- **Moldura inferior**: `x=4..59, y=62..64` (brillo `y=62`, sombra media `y=63`, receso `y=64`).
- **Zócalo de base**: `x=2..61, y=65..69` (`60x5 px`, base en filas `68..69`).
- **Sombra de contacto en suelo**: `x=1..62, y=68..71` (alpha decreciente `125 -> 85 -> 55 -> 45`).

## Sobre la cubierta
- **Zona libre izquierda y centro (`x=4..38`)**: despejada para `prop_caja_registradora.png` (en `qa_mesa_caja.png`, `base_y` sólida apoyada en `y=37`).
- **Frasco de propinas con monedas (derecha)**: `x=41..49, y=25..37` (base `y=37`, sin tapar canto `y=43..45`), vidrio semitransparente con reflejo y monedas doradas visibles; sombra `x=41..50, y=36..38`.
- **Maceterito de greda con flor fucsia (derecha)**: `x=51..60, y=16..36` (base `y=36`, sin tapar canto), maceta cónica con labio, hojas y flor de 5 pétalos + botón; sombra `x=52..60, y=35..37`.

## Orden de dibujo (capas)
1. Sombra de contacto en suelo (`y=68..71`).
2. Zócalo de base (`y=65..69`).
3. Frente cerrado y sombra bajo cubierta (`y=46..64`).
4. Molduras superior e inferior (`y=48..49`, `y=62..64`), cajones laterales con tirador de bronce (`x=9..20`, `x=43..54`), montantes y panel central tallado con flor/espiga (`x=23..40, y=50..61`).
5. Pilastras laterales y 4 escuadras/remaches de bronce (`y=47..64`).
6. Canto delantero de cubierta (`y=43..45`).
7. Cubierta de 3 tablones con vetas, nudos y bisel (`y=26..42`).
8. Sombras de apoyo sobre la cubierta.
9. Frasco de propinas de vidrio con monedas (`y=25..37`).
10. Maceterito de greda con follaje y flor fucsia (`y=16..36`).
