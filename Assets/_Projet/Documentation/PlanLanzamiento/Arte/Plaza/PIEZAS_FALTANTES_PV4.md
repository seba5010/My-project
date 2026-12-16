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
