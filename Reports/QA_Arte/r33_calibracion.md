# Calibración R33 — `r33_time_variants.py`

- **Fecha:** 2026-12-16
- **Herramienta evaluada:** `Assets/_Projet/Tools/Art/r33_time_variants.py`
- **Carpeta de salida temporal usada:** `Reports/QA_Arte/r33_tmp/` (ningún PNG del juego fue modificado ni sobrescrito)
- **Referencias comparadas:** 3 conjuntos existentes en `Assets/_Projet/Art/Exterior/Facades/`
  1. `facade_casa_cultura_vicuna.png` (`96×80`, 6200 px opacos, 218 px de vidrio detectados automáticamente)
  2. `facade_casona_colonial_blanca.png` (`96×80`, 6147 px opacos, 204 px de vidrio detectados automáticamente)
  3. `facade_comercio_vicuna_right_cruz_verde.png` (`96×144`, 12776 px opacos, 1538 px de vidrio detectados automáticamente)

---

## 1. Curvas calibradas por fase (R33 / R21)

Todas las transformaciones operan estrictamente sobre píxeles con `alpha > 0`, preservando dimensiones, silueta y canal alfa bit-idénticos (`alpha_eq = True` en 15/15 salidas):

- **`_dawn` (05:00–08:30):** `R' = 0.9495*R + 13.5` (+ realce suave este `+1.4 * x_norm * lum`), `G' = 0.8925*G + 13.9`, `B' = 0.8800*B + 28.5`.
- **`_sunset` (18:00–20:30):** `R' = 1.0470*R + 14.7`, `G' = 0.8304*G + 6.15`, `B' = 0.6621*B + 11.15`.
- **`_night_unlit` (20:30–05:00):** `R' = 0.3475*R + 8.35`, `G' = 0.4370*G + 10.65`, `B' = 0.6300*B + 28.10` (+ gradiente lunar superior `±3.0 B`, `±0.8 G`); vidrio en penumbra azulada suave (sin parches negros planos).
- **`_night_lit` (20:30–23:30):** base `_night_unlit` + píxeles de vidrio detectados (o provistos vía `--mask` / `<base>_mask_windows.png`) pintados en paleta cálida 2400K (`R: 206..248`, `G: 138..179`, `B: 61..91`) preservando variación interna y marcos.
- **`_closed` (R21 23:30–05:00):** penumbra nocturna moderada (`R' = 0.640*R + 7`, `G' = 0.655*G + 8`, `B' = 0.725*B + 14`) + vidrio tintado a postigo de madera colonial en penumbra (`R: 86..120`, `G: 56..80`, `B: 36..52`), sin bloques negros.

---

## 2. Diferencia media por canal contra referencias existentes (escala 0–255, píxeles opacos)

> **MAE** = error absoluto medio (`mean(|gen - ref|)`). **Bias** = diferencia media con signo (`mean(gen - ref)`).

### 2.1 `facade_casa_cultura_vicuna` (96×80)

| Variante | MAE R | MAE G | MAE B | Bias R | Bias G | Bias B | Alfa = Base / Ref |
| :--- | ---: | ---: | ---: | ---: | ---: | ---: | :---: |
| `_dawn` | 1.23 | 0.19 | 0.05 | +0.66 | -0.02 | -0.05 | `True / True` |
| `_sunset` | 0.34 | 0.30 | 0.50 | +0.10 | -0.17 | -0.36 | `True / True` |
| `_night_lit` | 4.84 | 3.19 | 2.30 | -4.03 | -2.41 | -0.15 | `True / True` |
| `_night_unlit` | 0.53 | 0.74 | 1.22 | +0.05 | -0.22 | -0.63 | `True / True` |
| `_closed` | — | — | — | — | — | — | `True / sin ref` |

### 2.2 `facade_casona_colonial_blanca` (96×80)

| Variante | MAE R | MAE G | MAE B | Bias R | Bias G | Bias B | Alfa = Base / Ref |
| :--- | ---: | ---: | ---: | ---: | ---: | ---: | :---: |
| `_dawn` | 1.08 | 0.18 | 0.06 | -0.14 | -0.03 | -0.06 | `True / True` |
| `_sunset` | 0.44 | 0.34 | 0.27 | -0.07 | -0.21 | -0.09 | `True / True` |
| `_night_lit` | 3.53 | 2.53 | 2.08 | -3.03 | -1.60 | +0.62 | `True / True` |
| `_night_unlit` | 0.53 | 0.87 | 1.31 | -0.05 | -0.05 | +0.22 | `True / True` |
| `_closed` | — | — | — | — | — | — | `True / sin ref` |

### 2.3 `facade_comercio_vicuna_right_cruz_verde` (96×144)

| Variante | MAE R | MAE G | MAE B | Bias R | Bias G | Bias B | Alfa = Base / Ref |
| :--- | ---: | ---: | ---: | ---: | ---: | ---: | :---: |
| `_dawn` | 1.11 | 0.30 | 0.07 | +0.12 | +0.19 | -0.07 | `True / True` |
| `_sunset` | 0.42 | 0.37 | 0.39 | -0.06 | +0.19 | -0.09 | `True / True` |
| `_night_lit` | 6.01 | 4.28 | 3.00 | -5.62 | -3.26 | +0.06 | `True / True` |
| `_night_unlit` | 0.62 | 0.85 | 1.12 | -0.27 | -0.34 | -0.39 | `True / True` |
| `_closed` | 44.88 | 34.49 | 20.50 | -41.79 | -32.34 | -14.02 | `True / True` |

---

## 3. Resumen global y notas de calibración

- **`_dawn`, `_sunset` y `_night_unlit`:** ajuste sub-píxel / ~1 nivel sobre 255 (`MAE <= 1.31` en los 3 canales y los 3 edificios), confirmando fidelidad casi exacta a la gradación R33 existente en `Art/Exterior/Facades`.
- **`_night_lit`:** `MAE` entre `2.08` y `6.01` (≤2.4% del rango 0–255). El sesgo leve negativo en `R/G` proviene de que la detección automática solo ilumina píxeles azul/cian de vidrio puro (conservando marcos y reflejos cálidos), mientras que las referencias artesanales también iluminan cortinas o reflejos internos de tono neutro. Si se requiere cobertura exacta de ventanales con interiores no azulados, basta proveer `<base>_mask_windows.png` o `--mask`.
- **`_closed`:** en `facade_comercio_vicuna_right_cruz_verde_closed.png`, la referencia histórica mantiene el muro en luz diurna y solo reemplaza el vidrio por postigos de madera diurnos, mientras que `r33_time_variants.py` implementa la fase R21 de madrugada (23:30–05:00, *"postigos de madera bajados en penumbra"*), oscureciendo la fachada en penumbra sin parches negros planos.
- **Invariantes verificados:** 15/15 archivos en `Reports/QA_Arte/r33_tmp/` conservan dimensiones exactas y canal alfa bit-idéntico al base.
