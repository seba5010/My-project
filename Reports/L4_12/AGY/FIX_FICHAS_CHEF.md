# Fix fichas chef (selector prólogo)

**Fecha:** 2026-12-22  
**Alcance (únicos archivos editados):**
- `Assets/_Projet/Resources/Characters/camilo.asset`
- `Assets/_Projet/Resources/Characters/seba.asset`
- `Assets/_Projet/Resources/Characters/sebas.asset`
- `Assets/_Projet/Resources/Characters/tori.asset`
- Este reporte.

**No tocado (por instrucción):** `CharacterSO.cs`, `PrologueController.cs`, PNGs, `.meta`, escenas, SaveData, fórmulas.

## Hallazgo verificado (código + assets)

Fuente del hallazgo: `Reports/L4_12/AGY/REVISION_FRAMES_COCINA.md` → "Fichas seleccionables".

- `CharacterSO.HasCompleteOutfit` (`Assets/_Projet/Scripts/ScriptableObjects/CharacterSO.cs` L607-L620) considera completo un uniforme chef solo si **preview != null y animator != null**.
- `CharacterSO.GetPreviewSprite` (`L566-L580`) solo devuelve preview del traje pedido (con fallback cruzado opcional; el selector usa fallback desactivado para Normal).
- `PrologueController.UpdateCharacterDisplay` (`L764-L785`) muestra preview **Normal** sin fallback (`GetPreviewSprite(CharacterOutfit.Normal, allowCrossOutfitFallback: false)`). Por eso los 4 personajes sí se ven en el paso 2 (selección) porque su `normalPreview` existe.
- `PrologueController.UpdateOutfitDisplay` / `UsesStreetClothesOnly` / `HasCompleteChefOutfit` (`L765-L824`, `L374-L389`, `L868-L915`, `L932-L966`): 
  - **camilo/seba/sebas**: `normalPreview` + ambos `*ChefAnimator` presentes, pero `blackChefPreview` y `whiteChefPreview` = null → `HasCompleteChefOutfit` = false → `UsesStreetClothesOnly` = true. Al confirmar personaje el prólogo salta la elección de uniforme y fuerza `CharacterOutfit.Normal` ("ropa de calle", paso 5). `SkipIntro` también cae a Normal. **Impacto real:** no se puede elegir uniforme chef aunque los animadores chef existen.
  - **tori**: `whiteChefPreview` presente + ambos animators presentes, pero `blackChefPreview` = null → blanco completo, negro incompleto; `UsesStreetClothesOnly` = false. En paso 4 el botón negro queda no interactivo/oculto y solo el blanco está disponible. **Impacto real:** no se puede elegir chef negro.

No es falso positivo: verificado en los `.asset` antes del cambio.

## Sprite adecuado existente usado (sin crear/editar PNG ni .meta)

Se usó la **celda de reposo de frente** (índice 0, `*_reconstructed_0`, fila 0 col 0 = Idle Down / frente) de la hoja ya importada como Sprite Multiple del mismo personaje y uniforme, según sugerencia del hallazgo. No se usaron sprites de otro personaje ni se inventaron referencias.

| Personaje | Uniforme | Hoja origen (Sprite Multiple existente) | GUID textura (.meta) | fileID sprite `_0` |
|---|---|---|---|---|
| camilo | Chef Negro (rnchef) | `Assets/_Projet/Generated/CharacterSprites/camilo/movimientos_rnchef_reconstructed.png` | `788de1687ba3719409fde4dab7ccdd11` | `5217634670185682067` |
| camilo | Chef Blanco (rbchef) | `Assets/_Projet/Generated/CharacterSprites/camilo/movimientos_rbchef_reconstructed.png` | `49703bbb536735646bdf554f0ec3eebe` | `1883819793918107746` |
| seba | Chef Negro (rnchef) | `Assets/_Projet/Generated/CharacterSprites/seba/movimientos_rnchef_reconstructed.png` | `cbbddaa813902ce4982bf7d38c521125` | `5217634670185682067` |
| seba | Chef Blanco (rbchef) | `Assets/_Projet/Generated/CharacterSprites/seba/movimientos_rbchef_reconstructed.png` | `3f6a37ff8a703e048aab25ba5d2014b0` | `1883819793918107746` |
| sebas | Chef Negro (rnchef) | `Assets/_Projet/Generated/CharacterSprites/sebas/movimientos_rnchef_reconstructed.png` | `0cb1fa0577e46164e9cb99a7df90dfc5` | `5217634670185682067` |
| sebas | Chef Blanco (rbchef) | `Assets/_Projet/Generated/CharacterSprites/sebas/movimientos_rbchef_reconstructed.png` | `55e9d14dbf0a96f4999f75b73651fb7e` | `1883819793918107746` |
| tori | Chef Negro (rnchef) | `Assets/_Projet/Generated/CharacterSprites/tori/movimientos_rnchef_reconstructed.png` | `1b0e5ffbd1fafe24d8f2cfc8e70ab6a8` | `5217634670185682067` |

Verificación de existencia: cada `.meta` leído confirma `guid` y mapeo `second: movimientos_*_reconstructed_0` con el `fileID` indicado (sub-sprite importado). No se modificó ningún `.meta`.

## Antes / Después (campos exactos)

### `camilo.asset`
- **Antes:**
  - `blackChefPreview: {fileID: 0}`
  - `whiteChefPreview: {fileID: 0}`
- **Después:**
  - `blackChefPreview: {fileID: 5217634670185682067, guid: 788de1687ba3719409fde4dab7ccdd11, type: 3}`
  - `whiteChefPreview: {fileID: 1883819793918107746, guid: 49703bbb536735646bdf554f0ec3eebe, type: 3}`

### `seba.asset`
- **Antes:**
  - `blackChefPreview: {fileID: 0}`
  - `whiteChefPreview: {fileID: 0}`
- **Después:**
  - `blackChefPreview: {fileID: 5217634670185682067, guid: cbbddaa813902ce4982bf7d38c521125, type: 3}`
  - `whiteChefPreview: {fileID: 1883819793918107746, guid: 3f6a37ff8a703e048aab25ba5d2014b0, type: 3}`

### `sebas.asset`
- **Antes:**
  - `blackChefPreview: {fileID: 0}`
  - `whiteChefPreview: {fileID: 0}`
- **Después:**
  - `blackChefPreview: {fileID: 5217634670185682067, guid: 0cb1fa0577e46164e9cb99a7df90dfc5, type: 3}`
  - `whiteChefPreview: {fileID: 1883819793918107746, guid: 55e9d14dbf0a96f4999f75b73651fb7e, type: 3}`

### `tori.asset`
- **Antes:**
  - `blackChefPreview: {fileID: 0}`
  - `whiteChefPreview: {fileID: 21300000, guid: 54c6e3a95dc7cdfc807245754aae4384, type: 3}` (sin cambio)
- **Después:**
  - `blackChefPreview: {fileID: 5217634670185682067, guid: 1b0e5ffbd1fafe24d8f2cfc8e70ab6a8, type: 3}`
  - `whiteChefPreview: {fileID: 21300000, guid: 54c6e3a95dc7cdfc807245754aae4384, type: 3}` (conservado)

## Efecto esperado en selector de prólogo (por código, sin ejecutar Unity)

- **Paso 2 (selector, preview rnormal):** sin cambio visual/funcional para los 4; ya mostraban `normalPreview` correctamente.
- **camilo / seba / sebas:** dejan de ser "solo ropa de calle" (`HasCompleteChefOutfit` pasa a true para negro y blanco, pues los animators ya existían). El flujo pasará al paso 4 de elección de uniforme y ambos botones (negro/blanco) quedarán disponibles con preview visible.
- **tori:** el uniforme negro pasa a completo; en paso 4 el botón negro quedará disponible junto al blanco (que ya lo estaba).

## Notas / límites

- No se ejecutó Unity (por instrucción). Validación estática: referencias existen en metas y campos coinciden con el formato YAML de Unity.
- No se cambió `CharacterSO.cs` ni `PrologueController.cs`. El comportamiento se corrige por datos (referencias de preview faltantes), que es la causa raíz verificada.
- No había preview standalone alternativo evaluado como necesario; se usó la celda de reposo frontal de la hoja reconstruida del mismo personaje/uniforme (existente), que cumple el criterio del encargo.
- El reporte menciona también a Andrés Arica (preview blanco nombrado `andres_rbnormal.png`); no estaba en la lista de archivos autorizados para editar, por lo que **no se tocó** y queda fuera de este fix.
