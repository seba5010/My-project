# Auditoría CharacterSO nuevos (L4_12 / AGY)

**Alcance (solo lectura, sin cambios):** `Assets/_Projet/Resources/Characters/{camilo,seba,sebas,gabriel,jerry,luis,luis_oscar,reinaldo,nico,nikol,rafa,tori,millaray}.asset`  
**Referencias comparadas:** `Assets/_Projet/Resources/Characters/mario.asset`, `Assets/_Projet/Resources/Characters/conny.asset`  
**Definición de campos:** `Assets/_Projet/Scripts/ScriptableObjects/CharacterSO.cs` (GUID script `7a8b9c0d1e2f3a4b5c6d7e8f9a0b1c2d`, verificado en `Assets/_Projet/Scripts/ScriptableObjects/CharacterSO.cs.meta:2`).

## Método
- Lectura completa de los 13 assets objetivo y de las 2 referencias.
- Verificación de campos usados por el juego: `characterID`, `displayName`, `selectableAsPlayer/Helper/Customer`, `normalPreview`, `blackChefPreview`, `whiteChefPreview`, `portrait`, `normalMovementSprites` (64), `normalAnimator`, `blackChefAnimator`, `whiteChefAnimator`, `extractionProfile`.
- Conteo de entradas de `normalMovementSprites` (`^  - {fileID:`) = 64 en cada asset auditado (mismo patrón que mario/conny).
- Búsqueda de referencias nulas en campos (`{fileID: 0}`): solo aparecen en cabecera Unity y en campos opcionales `selectionVoiceClip` / `celebrateVoiceClip` / `dialogueModifiers` (igual que mario/conny). No hay entradas nulas en previews, retrato, animators, extractionProfile ni sprites de movimiento.
- Verificación de existencia de GUID referenciados en algún `.meta` del proyecto (script, previews rnormal/rnchef/rbchef, spritesheet `movimientos_rnormal_reconstructed`, `extractionProfile`, y 3 animator controllers por personaje). Todas las GUIDs consultadas resolvieron a un `.meta` existente.

## Tabla por personaje

| Personaje (asset) | characterID / displayName | selectableAsHelper | Previews N/B/W | Portrait | Movement sprites (64) | Animators N/B/W | Extraction profile | GUIDs referenciados (.meta) | Estado |
|---|---|---|---|---|---|---|---|---|---|
| `camilo.asset` | `camilo` / `Camilo` (L15-L16) | `1` (L18) | OK (L20-L22) | OK (L23) | 64, sin nulos (L24-L88) | OK (L93-L95) | OK (L92) | Todos existen | OK |
| `seba.asset` | `seba` / `Seba` (L15-L16) | `1` (L18) | OK (L20-L22) | OK (L23) | 64, sin nulos (L24-L88) | OK (L93-L95) | OK (L92) | Todos existen | OK |
| `sebas.asset` | `sebas` / `Sebas` (L15-L16) | `1` (L18) | OK (L20-L22) | OK (L23) | 64, sin nulos (L25-L89) | OK (L94-L96) | OK (L93) | Todos existen | OK |
| `gabriel.asset` | `gabriel` / `Gabriel` (L15-L16) | `1` (L18) | OK (L20-L22) | OK (L23) | 64, sin nulos (L24-L88) | OK (L93-L95) | OK (L92) | Todos existen | OK |
| `jerry.asset` | `jerry` / `Jerry` (L15-L16) | `1` (L18) | OK (L20-L22) | OK (L23) | 64, sin nulos (L24-L88) | OK (L93-L95) | OK (L92) | Todos existen | OK |
| `luis.asset` | `luis` / `Luis` (L15-L16) | `1` (L18) | OK (L20-L22) | OK (L23) | 64, sin nulos (L24-L88) | OK (L93-L95) | OK (L92) | Todos existen | OK |
| `luis_oscar.asset` | `luis_oscar` / `Luis Óscar` (L15-L16) | `1` (L18) | OK (L20-L22) | OK (L23) | 64, sin nulos (L24-L88) | OK (L93-L95) | OK (L92) | Todos existen | OK |
| `reinaldo.asset` | `reinaldo` / `Reinaldo` (L15-L16) | `1` (L18) | OK (L20-L22) | OK (L23) | 64, sin nulos (L24-L88) | OK (L93-L95) | OK (L92) | Todos existen | OK |
| `nico.asset` | `nico` / `Nico` (L15-L16) | `1` (L18) | OK (L20-L22) | OK (L23) | 64, sin nulos (L25-L89) | OK (L94-L96) | OK (L93) | Todos existen | OK |
| `nikol.asset` | `nikol` / `Nikol` (L15-L16) | `1` (L18) | OK (L20-L22) | OK (L23) | 64, sin nulos (L25-L89) | OK (L94-L96) | OK (L93) | Todos existen | OK |
| `rafa.asset` | `rafa` / `Rafa` (L15-L16) | `1` (L18) | OK (L20-L22) | OK (L23) | 64, sin nulos (L24-L88) | OK (L93-L95) | OK (L92) | Todos existen | OK |
| `tori.asset` | `tori` / `Tori` (L15-L16) | `1` (L18) | OK (L20-L22) | OK (L23) | 64, sin nulos (L25-L89) | OK (L94-L96) | OK (L93) | Todos existen | OK |
| `millaray.asset` | `millaray` / `Millaray` (L15-L16) | `1` (L18) | OK (L20-L22) | OK (L23) | 64, sin nulos (L24-L88) | OK (L93-L95) | OK (L92) | Todos existen | OK |

## Detalle de GUIDs verificados (resumen)

- **Script CharacterSO** (`7a8b9c0d1e2f3a4b5c6d7e8f9a0b1c2d`): presente en `Assets/_Projet/Scripts/ScriptableObjects/CharacterSO.cs.meta`.
- **Previews/retrato por personaje** (rnormal/rnchef/rbchef, y retrato = rnormal): GUIDs presentes en `.meta` bajo `Assets/_Projet/Art/Characters/Friends/<id>/` (`frente.png.meta` para seba/sebas/tori; `<id>_rnormal.png.meta` para el resto).
- **Spritesheet de movimiento** (`movimientos_rnormal_reconstructed.png`): GUID presente en `Assets/_Projet/Generated/CharacterSprites/<id>/movimientos_rnormal_reconstructed.png.meta` para los 13.
- **Extraction profile**: GUID presente en `Assets/_Projet/Generated/CharacterProfiles/<id>_sprite_profile.asset.meta` para los 13.
- **Animator controllers (Normal/ChefBlack/ChefWhite)**: GUIDs presentes en `Assets/_Projet/Art/Animations/Characters/<id>/*/<id>_*_Controller.controller.meta` para los 13.

## Problemas reales encontrados

**Ninguno.** No se detectaron campos vacíos/nulos usados por el juego, ni GUIDs referenciados faltantes en `.meta`, en los 13 CharacterSO auditados.

## Observaciones (no defectos)
- `sebas.asset`, `nico.asset`, `nikol.asset`, `tori.asset` serializan `menuIdleSolePixels` explícitamente (L24) con valores personalizados; el resto usa el valor por defecto del código (`6,6`) y no lo serializa. Ambos casos son válidos según `CharacterSO.cs`.
- `selectionVoiceClip`, `celebrateVoiceClip` y `dialogueModifiers` están en `{fileID: 0}` en los 13 auditados, igual que en `mario.asset` y `conny.asset`; son campos opcionales/no requeridos para selección/movimiento/preview.
- Comparación estructural con referencias: los 13 coinciden con el patrón de `mario.asset`/`conny.asset` en campos críticos (identidad, flags, 3 previews + retrato, 64 sprites de movimiento, 3 animators, extractionProfile).
