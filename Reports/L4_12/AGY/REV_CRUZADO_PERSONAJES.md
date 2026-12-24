# Revisión cruzada personajes (L4_12 / AGY)

- Fecha: 2026-12-23
- Alcance: auditoría **solo lectura** (sin ejecución Unity, sin edits de código/assets/escenas, sin git).
- Entregable único: este reporte.
- Baselines comparados: `Assets/_Projet/Resources/Characters/conny.asset`, `Assets/_Projet/Resources/Characters/mario.asset`.
- Objetivos auditados (8): `camilo, seba, sebas, gabriel, jerry, luis, luis_oscar, reinaldo`.

## 1) Comparación campo a campo vs `conny.asset` / `mario.asset`

Campos baseline (conny/mario, misma estructura): `characterID`, `displayName`, `selectableAsPlayer=1`, `selectableAsHelper=1`, `canAppearAsCustomer=1`, `normalPreview`==`portrait`, `blackChefPreview`, `whiteChefPreview`, `normalMovementSprites` (64), `enableChibiMoldFallback=0`, `usesCustomLayout=0`, `customActionSequences=[]`, `extractionProfile`, `normalAnimator/blackChefAnimator/whiteChefAnimator`, `description`, clips de voz null, defaults historia/merchant/relationship en 0/None/vacío, `dialogueModifiers` null.

| CharacterSO | ID / Nombre (file:line) | Flags/estructura vs baseline | Previews/controllers/profile | Diferencias sospechosas |
|---|---|---|---|---|
| `Assets/_Projet/Resources/Characters/camilo.asset` | `characterID: camilo` (15), `displayName: Camilo` (16) | Igual a baseline: `selectableAsHelper=1` (18), `canAppearAsCustomer=1` (19), `enableChibiMoldFallback=0` (89), `usesCustomLayout=0` (90), `customActionSequences=[]` (91), bloque `normalMovementSprites` presente (24) | 3 previews + `extractionProfile` + 3 animators presentes/no vacíos (20-22,92-95) | Solo contenido esperado: `description` distinta (96: "Amigo y comensal frecuente de la villa.") |
| `Assets/_Projet/Resources/Characters/seba.asset` | `characterID: seba` (15), `displayName: Seba` (16) | Igual a baseline en flags/layout (18-19,89-91 según layout) | Previews/profile/controllers presentes/no vacíos | Solo contenido esperado: `description` distinta (96) |
| `Assets/_Projet/Resources/Characters/sebas.asset` | `characterID: sebas` (15), `displayName: Sebas` (16) | Flags/layout iguales a baseline (`selectableAsHelper=1` 18, `canAppearAsCustomer=1` 19, `enableChibiMoldFallback=0` 90, `usesCustomLayout=0` 91, `customActionSequences=[]` 92) | 3 previews + `extractionProfile` + 3 animators presentes/no vacíos (20-22,93-96) | **Diferencia estructural menor:** campo extra `menuIdleSolePixels: {x: 6, y: 5}` (24), ausente en conny/mario y en los otros 7. `description` distinta (97). |
| `Assets/_Projet/Resources/Characters/gabriel.asset` | `characterID: gabriel` (15), `displayName: Gabriel` (16) | Igual a baseline | Previews/profile/controllers presentes/no vacíos | Solo contenido esperado: `description` distinta (96) |
| `Assets/_Projet/Resources/Characters/jerry.asset` | `characterID: jerry` (15), `displayName: Jerry` (16) | Igual a baseline | Previews/profile/controllers presentes/no vacíos | Solo contenido esperado: `description` distinta (96) |
| `Assets/_Projet/Resources/Characters/luis.asset` | `characterID: luis` (15), `displayName: Luis` (16) | Igual a baseline | Previews/profile/controllers presentes/no vacíos | Solo contenido esperado: `description` distinta (96) |
| `Assets/_Projet/Resources/Characters/luis_oscar.asset` | `characterID: luis_oscar` (15), `displayName: Luis Óscar` (16) | Igual a baseline (flags/layout en 18-19,89-92; bloque sprites en 24) | 3 previews + `extractionProfile` + 3 animators presentes/no vacíos (20-22,92-95) | Contenido esperado: acento en nombre visible (`Luis Óscar`, 16) y `description` distinta (96) |
| `Assets/_Projet/Resources/Characters/reinaldo.asset` | `characterID: reinaldo` (15), `displayName: Reinaldo` (16) | Igual a baseline | Previews/profile/controllers presentes/no vacíos | Solo contenido esperado: `description` distinta (96) |

**Campos vacíos/rotos en CharacterSO:** ninguno detectado en los 8 (sin previews/controllers/profile vacíos; sin `customActionSequences` no vacías inesperadas).

## 2) GUIDs referenciados por CharacterSO (existencia en `.meta`)

Verificación: cada GUID referenciado por los 8 CharacterSO (script, `normalPreview/portrait`, `blackChefPreview`, `whiteChefPreview`, hoja de movimiento/`normalMovementSprites` texture, `extractionProfile`, `normalAnimator`, `blackChefAnimator`, `whiteChefAnimator`) fue buscado en `*.meta` del proyecto.

Resultado: **8/8 referencias resueltas por personaje (todos los 8 personajes)**. Sin GUIDs rotos.

Rutas `.meta` resueltas (ejemplos representativos por personaje, todas existentes):
- `camilo`: previews/controller/profile/sheet en `Assets/_Projet/Generated/CharacterSprites/camilo/*.png.meta`, `Assets/_Projet/Art/Animations/Characters/camilo/*/*.controller.meta`, `Assets/_Projet/ScriptableObjects/CharacterExtraction/camilo.asset.meta`.
- `seba`: `Assets/_Projet/Generated/CharacterSprites/seba/*.png.meta`, `Assets/_Projet/Art/Animations/Characters/seba/*/*.controller.meta`, `Assets/_Projet/ScriptableObjects/CharacterExtraction/seba.asset.meta`.
- `sebas`: `Assets/_Projet/Generated/CharacterSprites/sebas/*.png.meta` (incl. `sebas_reconstructed.png.meta`), `Assets/_Projet/Art/Animations/Characters/sebas/*/*.controller.meta`, `Assets/_Projet/ScriptableObjects/CharacterExtraction/sebas.asset.meta`.
- `gabriel`: `Assets/_Projet/Generated/CharacterSprites/gabriel/*.png.meta`, `Assets/_Projet/Art/Animations/Characters/gabriel/*/*.controller.meta`, `Assets/_Projet/ScriptableObjects/CharacterExtraction/gabriel.asset.meta`.
- `jerry`: `Assets/_Projet/Generated/CharacterSprites/jerry/*.png.meta`, `Assets/_Projet/Art/Animations/Characters/jerry/*/*.controller.meta`, `Assets/_Projet/ScriptableObjects/CharacterExtraction/jerry.asset.meta`.
- `luis`: `Assets/_Projet/Generated/CharacterSprites/luis/*.png.meta`, `Assets/_Projet/Art/Animations/Characters/luis/*/*.controller.meta`, `Assets/_Projet/ScriptableObjects/CharacterExtraction/luis.asset.meta`.
- `luis_oscar`: `Assets/_Projet/Generated/CharacterSprites/luis_oscar/*.png.meta`, `Assets/_Projet/Art/Animations/Characters/luis_oscar/*/*.controller.meta`, `Assets/_Projet/ScriptableObjects/CharacterExtraction/luis_oscar.asset.meta`.
- `reinaldo`: `Assets/_Projet/Generated/CharacterSprites/reinaldo/*.png.meta`, `Assets/_Projet/Art/Animations/Characters/reinaldo/*/*.controller.meta`, `Assets/_Projet/ScriptableObjects/CharacterExtraction/reinaldo.asset.meta`.

## 3) `CharacterExtendedAnimations` (GUIDs + estructura)

Archivos revisados:
- `Assets/_Projet/Resources/CharacterExtendedAnimations/camilo.asset`
- `Assets/_Projet/Resources/CharacterExtendedAnimations/seba.asset`
- `Assets/_Projet/Resources/CharacterExtendedAnimations/sebas.asset`
- `Assets/_Projet/Resources/CharacterExtendedAnimations/gabriel.asset`
- `Assets/_Projet/Resources/CharacterExtendedAnimations/jerry.asset`
- `Assets/_Projet/Resources/CharacterExtendedAnimations/luis.asset`
- `Assets/_Projet/Resources/CharacterExtendedAnimations/luis_oscar.asset`
- `Assets/_Projet/Resources/CharacterExtendedAnimations/reinaldo.asset`

Resultado: los 8 contienen `characterID`/`characterName` coherente, `sourceSheet` GUID + 64 frames + 16 clips = **17 referencias GUID por asset**, y **17/17 resueltas** en `.meta` para cada uno (todas bajo `Assets/_Projet/Generated/CharacterSprites/{id}/Extended/` y sus `.anim.meta`).

**GUIDs rotos en ExtendedAnimations:** ninguno.

## 4) Controllers (`.controller`) y referencias a `.anim`

Controllers presentes por personaje (3/3): `Normal/{id}_Normal_Controller.controller`, `ChefBlack/{id}_ChefBlack_Controller.controller`, `ChefWhite/{id}_ChefWhite_Controller.controller` bajo `Assets/_Projet/Art/Animations/Characters/{id}/`.

Verificación de motions:
- Se extrajeron referencias `m_Motion` (`fileID: 7400000`) de los 3 controllers por personaje.
- Total por personaje: **51 referencias de motion**, **48 GUIDs únicos** (hay duplicados intencionales de `Carry_Serve` en los 3 outfits, consistente en los 8).
- Se compararon contra los GUIDs de `*.anim.meta` existentes en la carpeta del personaje (48 `.anim.meta` por personaje = 16 clips × 3 outfits).

| Personaje | Motion refs | GUIDs únicos | `.anim.meta` encontrados | GUID motion faltante en `.anim.meta` | `.anim.meta` sin referencia |
|---|---:|---:|---:|---|---|
| camilo | 51 | 48 | 48 | ninguno | ninguno |
| seba | 51 | 48 | 48 | ninguno | ninguno |
| sebas | 51 | 48 | 48 | ninguno | ninguno |
| gabriel | 51 | 48 | 48 | ninguno | ninguno |
| jerry | 51 | 48 | 48 | ninguno | ninguno |
| luis | 51 | 48 | 48 | ninguno | ninguno |
| luis_oscar | 51 | 48 | 48 | ninguno | ninguno |
| reinaldo | 51 | 48 | 48 | ninguno | ninguno |

**GUIDs rotos en controllers:** ninguno detectado (sin referencias `m_Motion` a GUID inexistente; sin `guid: 0000000000000000` observado en la extracción).

## 5) Hallazgos / pendientes

- **Hallazgos (diferencias reales, no bloqueantes):**
  - `Assets/_Projet/Resources/Characters/sebas.asset:24` añade `menuIdleSolePixels: {x: 6, y: 5}` (campo no presente en baseline ni en los otros 7). Validar en Unity si es intencional para alineación de menú.
  - `Assets/_Projet/Resources/Characters/luis_oscar.asset:16` usa acento en nombre visible (`Luis Óscar`); coherente con identidad, solo confirmar que UI/fuentes lo renderizan bien.
  - Descripciones (`description`) varían por personaje (contenido esperado; no es inconsistencia técnica).
- **Sin hallazgos:** ningún GUID roto, ningún campo vacío crítico (preview/controller/profile/sheet), ninguna referencia `.anim` faltante en controllers, ningún asset extended-animation incompleto.
- **Pendiente (no ejecutado por alcance read-only):** abrir Unity para validar carga runtime/animator en escena (no se corrieron tests ni Play Mode). No se requieren otros cambios de archivos para esta auditoría.
