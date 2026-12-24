# QA_PERSONAJES_RECURSOS — Auditoría de Elenco, Roles y Respaldos

**Fecha**: 2026-12-24  
**Alcance**: `CharacterSO` en `Assets/_Projet/Resources/Characters/` (41 fichas: 34 Friends + 7 Comerciantes) y carpetas en `Assets/_Projet/Art/Characters/Friends/` (34 carpetas).  
**Restricciones respetadas**: Sin ejecutar Unity, sin `git` mutante, sin tocar arte/sprites/`.meta`/controllers/escenas, sin modificar `SaveData.cs`, `SaveManager.cs` ni `QuestSO.cs`.

---

## 1. Resumen de Auditoría (Datos y Código)

- **Total de `CharacterSO` en `Resources/Characters`**: **41** (todos presentes y consistentes en `character_index.json`).
  - **34 Friends**: `alex`, `amaro`, `andrea`, `andres_arica`, `bastian`, `belial`, `benja_bacaba`, `camilo`, `carlos`, `conny`, `dafne`, `dana`, `diego_serena`, `diego_vallenar`, `duvan`, `erin`, `gabriel`, `jerry`, `jorge`, `juan`, `luis`, `luis_oscar`, `mario`, `maty_hermano`, `mauricio`, `millaray`, `nico`, `nikol`, `rafa`, `reinaldo`, `seba`, `sebas`, `tori`, `zack`.
    - **33 Friends** tienen `selectableAsPlayer=1`, `selectableAsHelper=1`, `canAppearAsCustomer=1` y cuentan con `normalAnimator`, `blackChefAnimator`, `whiteChefAnimator`, `normalPreview`, `blackChefPreview`, `whiteChefPreview` y `normalMovementSprites` (64/64).
    - **1 Friend (`zack`)** tiene `selectableAsPlayer=1`, `selectableAsHelper=0`, `canAppearAsCustomer=1` (intencional según `FirstHelperEditModeTests.InvalidHelper_ZackRemainsEligibleForNewAndRestoredOrders`), aunque sí posee los 3 animators y previews completos en disco.
    - **`juan`** tiene todos sus recursos completos y `selectableAsPlayer=1`, pero `PrologueController.LoadAvailableCharacters()` lo oculta en partidas nuevas (solo lo conserva si una partida guardada previa lo tiene bloqueado).
  - **7 Comerciantes (`isMerchant=1`)**: `amelia`, `bruno`, `elena`, `lucas`, `marina`, `sofia`, `tomas`.
    - Todos tienen `selectableAsPlayer=0`, `selectableAsHelper=0`, `canAppearAsCustomer=0`.
    - Cuentan con `normalAnimator`, `normalPreview` y `normalMovementSprites` (64/64), y **no** tienen `blackChefAnimator`, `whiteChefAnimator`, `blackChefPreview` ni `whiteChefPreview`.
- **Integridad de AnimatorControllers y Clips**:
  - Todos los `RuntimeAnimatorController` referenciados por los 41 `CharacterSO` existen en disco, contienen los 8 clips obligatorios (`Idle_Down`, `Idle_Left`, `Idle_Right`, `Idle_Up`, `Walk_Down`, `Walk_Left`, `Walk_Right`, `Walk_Up`) y `0` referencias GUID rotas dentro de `.controller` y `.anim` (`bad_anims: 0`).
- **Carga en Código**:
  - `CharacterCatalog.Load(id)` resuelve desde `Resources/Characters/{id}` con respaldo a `Resources.LoadAll<CharacterSO>("Characters")` y caché por `characterID` y `name`.
  - `PlayerController.ApplyDynamicCharacter` y `RestaurantBootstrap` cargan el `CharacterSO` guardado y, si falta, hacen fallback dinámico al primer ID de `CharacterFilter.Player` o `CharacterFilter.All`.
  - `WorkerManager.ReconcileHelper` usa `SaveData.ResolveHelper()` (que exige `selectableAsHelper` y al menos `ChefWhite` o `ChefBlack` completo) y `HelperIntroDialogUI.GetEligibleHelperFriends()` / `StaffMenuUI` filtran estrictamente por `selectableAsHelper` y `HasCompleteOutfit(ChefWhite || ChefBlack)`.
  - `CustomerManager.IsEligibleCustomerAppearance` y `CustomerController` exigen `canAppearAsCustomer`, `HasValidWalkAndIdle()` y `GetAnimator(CharacterOutfit.Normal, false) != null` (sin cruzar uniformes de chef).

---

## 2. Tabla de Faltantes / Restricciones Detectadas

*(No se modificó arte, sprites, `.meta` ni controllers; solo se reportan los recursos ausentes o deshabilitados por rol).*

| personaje | papel | recurso | estado |
|---|---|---|---|
| `amelia` | Jugador / Ayudante (`ChefBlack`) | `blackChefAnimator`, `blackChefPreview` | Faltante (`null`; `isMerchant=1`, `P=0,H=0,C=0`) |
| `amelia` | Jugador / Ayudante (`ChefWhite`) | `whiteChefAnimator`, `whiteChefPreview` | Faltante (`null`; `isMerchant=1`, `P=0,H=0,C=0`) |
| `bruno` | Jugador / Ayudante (`ChefBlack`) | `blackChefAnimator`, `blackChefPreview` | Faltante (`null`; `isMerchant=1`, `P=0,H=0,C=0`) |
| `bruno` | Jugador / Ayudante (`ChefWhite`) | `whiteChefAnimator`, `whiteChefPreview` | Faltante (`null`; `isMerchant=1`, `P=0,H=0,C=0`) |
| `elena` | Jugador / Ayudante (`ChefBlack`) | `blackChefAnimator`, `blackChefPreview` | Faltante (`null`; `isMerchant=1`, `P=0,H=0,C=0`) |
| `elena` | Jugador / Ayudante (`ChefWhite`) | `whiteChefAnimator`, `whiteChefPreview` | Faltante (`null`; `isMerchant=1`, `P=0,H=0,C=0`) |
| `lucas` | Jugador / Ayudante (`ChefBlack`) | `blackChefAnimator`, `blackChefPreview` | Faltante (`null`; `isMerchant=1`, `P=0,H=0,C=0`) |
| `lucas` | Jugador / Ayudante (`ChefWhite`) | `whiteChefAnimator`, `whiteChefPreview` | Faltante (`null`; `isMerchant=1`, `P=0,H=0,C=0`) |
| `marina` | Jugador / Ayudante (`ChefBlack`) | `blackChefAnimator`, `blackChefPreview` | Faltante (`null`; `isMerchant=1`, `P=0,H=0,C=0`) |
| `marina` | Jugador / Ayudante (`ChefWhite`) | `whiteChefAnimator`, `whiteChefPreview` | Faltante (`null`; `isMerchant=1`, `P=0,H=0,C=0`) |
| `sofia` | Jugador / Ayudante (`ChefBlack`) | `blackChefAnimator`, `blackChefPreview` | Faltante (`null`; `isMerchant=1`, `P=0,H=0,C=0`) |
| `sofia` | Jugador / Ayudante (`ChefWhite`) | `whiteChefAnimator`, `whiteChefPreview` | Faltante (`null`; `isMerchant=1`, `P=0,H=0,C=0`) |
| `tomas` | Jugador / Ayudante (`ChefBlack`) | `blackChefAnimator`, `blackChefPreview` | Faltante (`null`; `isMerchant=1`, `P=0,H=0,C=0`) |
| `tomas` | Jugador / Ayudante (`ChefWhite`) | `whiteChefAnimator`, `whiteChefPreview` | Faltante (`null`; `isMerchant=1`, `P=0,H=0,C=0`) |
| `zack` | Ayudante (`Helper`) | `selectableAsHelper` | Deshabilitado (`0`) en `zack.asset` (recursos de chef sí presentes) |

---

## 3. Bugs Reales Encontrados y Corregidos en Código

1. **`Assets/_Projet/Scripts/Characters/CharacterAppearanceController.cs` — Riesgo de personaje invisible si faltan animators y `GetIdleSprite` retorna `null`**:
   - En `ApplyCharacter`, si `runtimeController == null` y `character.GetIdleSprite(appliedOutfit)` devolvía `null` (por ejemplo, sin hoja reconstruida ni `normalMovementSprites`), `spriteRenderer.sprite` quedaba en `null`.
   - **Corrección**: Se agregó un respaldo final anti-invisibilidad que intenta `character.GetPreviewSprite(appliedOutfit, allowCrossOutfitFallback)` y, si sigue nulo con `allowCrossOutfitFallback == true`, recurre al primer frame `Idle/Down` de `ChibiMoldProvider`.

2. **`Assets/_Projet/Scripts/UI/PrologueController.cs` — El carrusel registraba el log `"Se omitio..."` pero no omitía personajes incompletos**:
   - `EnsureCarouselCharacterLoaded(int index)` logueaba un error si `!ch.HasCompleteOutfit(CharacterOutfit.Normal)`, pero igualmente guardaba `ch` en `availableCharacters[safeIndex]` y lo devolvía para mostrarse en el selector.
   - **Corrección**: Se añadió `PrologueController.IsCarouselCharacterComplete(CharacterSO)` (`character != null && character.selectableAsPlayer && character.HasCompleteOutfit(CharacterOutfit.Normal)`), `EnsureCarouselCharacterLoaded` ahora elimina de `availableCharacterIds`/`availableCharacters` cualquier entrada nula o incompleta y avanza al siguiente slot válido (preservando la carga perezosa), y `OnSelectCharacterClicked` verifica `IsCarouselCharacterComplete(selectedCharacter)` antes de avanzar al paso de confirmación.

---

## 4. Pruebas y Verificación

- **Pruebas creadas**: `Assets/_Projet/Scripts/Core/Editor/PersonajesRecursosEditModeTests.cs` (`[Category("QA_PERSONAJES_RECURSOS")]`):
  - `AllCast_HaveValidResourcesForEnabledRoles`
  - `CharactersWithoutChefOutfit_NeverAppearAsHelper_AndUseStreetClothesOnlyAsPlayer`
  - `MissingAnimators_FallbackPreventsInvisibleCharacterAndNullRef`
  - `Carousel_OmitsIncompleteCharacters`
  *(Nota: No se ejecutó Unity por restricción explícita; las pruebas quedaron compiladas y listas para el Test Runner).*
- **Compilación (`python Reports/Dispatch/precompila.py`)**:
  - `Assembly-CSharp`: **0 errores** (7 archivos nuevos)
  - `Assembly-CSharp-Editor`: **0 errores** (172 archivos nuevos)
  - `Jugador-PC`: **0 errores** (7 archivos nuevos)
  - `Jugador-Android`: **0 errores** (7 archivos nuevos)
