# Herramienta R33 de Variantes Horarias (`r33_time_variants.py`)

Genera las 5 variantes horarias canónicas (reglas **R33** y **R21** de `AGENTS.md`) a partir de un PNG base de fachada mediante **gradación cromática pura** (Pillow + NumPy), sin alterar jamás la geometría, las dimensiones ni el canal alfa.

---

## Variantes generadas

Dado `<base>.png`, la herramienta produce:

| Sufijo | Horario (R33 / R21) | Descripción de gradación |
| :--- | :--- | :--- |
| `_dawn.png` | 05:00 – 08:30 | Atmósfera fresca matutina; sombras con levante lavanda/azulino y realce suave melocotón/oro desde el este. |
| `_sunset.png` | 18:00 – 20:30 | Puesta de sol dorada del Elqui; tonos cálidos ámbar, terracota y ocre. |
| `_night_lit.png` | 20:30 – 23:30 | Tinte nocturno índigo/pizarra con reflejo lunar superior + ventanas iluminadas con luz cálida **2400K** conservando marcos. |
| `_night_unlit.png` | 20:30 – 05:00 | Mismo tinte nocturno lunar + ventanas en penumbra azulada (sin parches negros planos). |
| `_closed.png` | 23:30 – 05:00 | Penumbra de madrugada con postigos de madera colonial sobre el vidrio, conservando marcos, geometría y alfa. |

---

## Requisitos

- Python 3.10+
- `Pillow` (`PIL`)
- `numpy`
- `pytest` (para ejecutar la suite de pruebas)

---

## Uso CLI

```powershell
python Assets/_Projet/Tools/Art/r33_time_variants.py --in <ruta_base.png> [opciones]
```

### Flags disponibles

- `--in PATH` *(obligatorio)*: PNG base diurno de la fachada.
- `--out-dir DIR`: carpeta de salida (por defecto la misma carpeta que `--in`).
- `--mask PATH`: máscara PNG opcional de ventanas. Si no se indica, el script busca automáticamente `<base>_mask_windows.png` junto al archivo `--in`; si tampoco existe, detecta automáticamente píxeles de vidrio azul/cian claro.
- `--dry-run`: simula la ejecución, valida protecciones y reporta los archivos que se generarían sin escribir en disco.
- `--also-resources`: copia además las 5 variantes a `Assets/_Projet/Resources/Decorations` (aplicando las mismas reglas de no sobrescritura y protección patrimonial).
- `--resources-dir DIR`: override opcional de la carpeta destino de `--also-resources` (útil en QA/tests).
- `--overwrite`: permite sobrescribir archivos existentes **no protegidos**. Por defecto el script se niega a sobrescribir cualquier archivo existente (código de salida `3`).

### Ejemplos

1. **Simulación segura (`--dry-run`) hacia una carpeta de QA:**
   ```powershell
   python Assets/_Projet/Tools/Art/r33_time_variants.py `
     --in Assets/_Projet/Art/Exterior/Facades/facade_casa_cultura_vicuna.png `
     --out-dir Reports/QA_Arte/r33_tmp `
     --dry-run
   ```

2. **Generación con máscara explícita de ventanas y sincronización a `Resources/Decorations`:**
   ```powershell
   python Assets/_Projet/Tools/Art/r33_time_variants.py `
     --in Assets/_Projet/Art/Exterior/Facades/facade_ejemplo.png `
     --mask Assets/_Projet/Art/Exterior/Facades/facade_ejemplo_mask_windows.png `
     --also-resources
   ```

---

## Convención de máscara de ventanas (`<base>_mask_windows.png`)

- Debe tener exactamente las mismas dimensiones `(W, H)` que `<base>.png`.
- Píxeles opacos luminosos (`alpha > 127` y luminancia `> 127`) marcan el vidrio a iluminar en `_night_lit` / oscurecer en `_night_unlit` / cubrir con tono de postigo en `_closed`.
- Píxeles oscuros o transparentes preservan marcos, travesaños y muros intactos.

---

## Protecciones patrimoniales (siempre activas)

La herramienta **SIEMPRE se niega** (código de salida `2`, `ProtectedAssetError`), **incluso si se pasa `--overwrite`**, ante cualquier ruta de entrada o salida que coincida con:

1. **Memorial de Gabriela Mistral v5** (`decor_monumento_mistral`, `cand_memorial_rostro_mistral*`, `memorial_mistral`).
2. **Torre Bauer v4** (`decor_torre_bauer`, `cand_torre_bauer*`, `torre_bauer`).
3. **Lotes de comida 01–08** (los 72 stems blindados listados en `AGENTS.md` Regla 7).

---

## Tests y calibración

- **Tests automáticos:**
  ```powershell
  pytest -v Assets/_Projet/Tools/Art/test_r33_time_variants.py
  ```
- **Reporte de calibración:** ver `Reports/QA_Arte/r33_calibracion.md` (comparación contra 3 conjuntos existentes de `Assets/_Projet/Art/Exterior/Facades/` usando salida temporal en `Reports/QA_Arte/r33_tmp/`).
