# AUDIT_POOL_ELENCO — Auditoría de lectura del elenco social (Friends)

**Fecha:** 19 de diciembre de 2026  
**Alcance:** SOLO LECTURA (audit + report). No se modificó código ni tests.  
**Personajes auditados:** gabriel, jerry, luis, luis_oscar, reinaldo

---

## 1. Resumen ejecutivo

Los 5 personajes auditados (gabriel, jerry, luis, luis_oscar, reinaldo) están **presentes y completos** en el proyecto. Cada uno tiene su `.asset` en `Resources/Characters/`, las 3 carpetas de animador (Normal, ChefBlack, ChefWhite) en disco, y las carpetas de arte bajo `Art/Characters/Friends/` con sus sprites de calle y chef. No hay assets faltantes.

La carga en tiempo de ejecución es **dinámica** (`Resources.LoadAll<CharacterSO>("Characters")`): no existe una lista hardcodeada de IDs que excluya o incluya personajes en el pool de jugadores, ayudantes o comensales. Las pruebas EditMode hacen referencia a los 5 IDs y deberían pasar si los GUIDs de animator/sprite resuelven correctamente.

**Nota de corrección:** un hallazgo previo afirmaba que los `.asset` de estos 5 personajes estaban faltantes o incompletos. Esa afirmación es **incorrecta**: todos los 5 `.asset` existen y están completos (selectableAsPlayer=1, selectableAsHelper=1, canAppearAsCustomer=1, previews y animadores Normal/Black/White asignados, normalMovementSprites con GUIDs no nulos).

No se requieren cambios de código para estos 5 personajes.

---

## 2. Existencia de assets (verificado)

### 2.1 CharacterSO (.asset) en Resources/Characters

| Archivo | Estado | selectableAsPlayer | selectableAsHelper | canAppearAsCustomer |
|---------|--------|--------------------|--------------------|---------------------|
| `Assets/_Projet/Resources/Characters/gabriel.asset` | Existe, completo | 1 | 1 | 1 |
| `Assets/_Projet/Resources/Characters/jerry.asset` | Existe, completo | 1 | 1 | 1 |
| `Assets/_Projet/Resources/Characters/luis.asset` | Existe, completo | 1 | 1 | 1 |
| `Assets/_Projet/Resources/Characters/luis_oscar.asset` | Existe, completo | 1 | 1 | 1 |
| `Assets/_Projet/Resources/Characters/reinaldo.asset` | Existe, completo | 1 | 1 | 1 |

Cada `.asset` tiene ~107 líneas, previews y animadores Normal/ChefBlack/ChefWhite asignados, y `normalMovementSprites` poblado con GUIDs no nulos.

### 2.2 Controladores de animación (.controller) en disco

Todos los 5 personajes tienen los 3 controladores de animación bajo `Assets/_Projet/Art/Animations/Characters/{id}/`:

| Personaje | Normal | ChefBlack | ChefWhite |
|-----------|--------|-----------|-----------|
| gabriel | `gabriel_Normal_Controller.controller` | `gabriel_ChefBlack_Controller.controller` | `gabriel_ChefWhite_Controller.controller` |
| jerry | `jerry_Normal_Controller.controller` | `jerry_ChefBlack_Controller.controller` | `jerry_ChefWhite_Controller.controller` |
| luis | `luis_Normal_Controller.controller` | `luis_ChefBlack_Controller.controller` | `luis_ChefWhite_Controller.controller` |
| luis_oscar | `luis_oscar_Normal_Controller.controller` | `luis_oscar_ChefBlack_Controller.controller` | `luis_oscar_ChefWhite_Controller.controller` |
| reinaldo | `reinaldo_Normal_Controller.controller` | `reinaldo_ChefBlack_Controller.controller` | `reinaldo_ChefWhite_Controller.controller` |

Todos los GUIDs de animador referenciados en los `.asset` resuelven a archivos `.controller` existentes en disco.

### 2.3 Carpetas de arte

Existen bajo `Assets/_Projet/Art/Characters/Friends/{gabriel,jerry,luis,luis_oscar,reinaldo}/` con `_rnormal.png`, `_rnchef.png`, `_rbchef.png` y hojas `movimientos_*` + archivos `.meta`.

---

## 3. Carga y elegibilidad en tiempo de ejecución (dinámica, sin lista hardcodeada)

### 3.1 PrologueController — selección de jugador

**`Assets/_Projet/Scripts/UI/PrologueController.cs:455`** — `Resources.LoadAll<CharacterSO>("Characters")` carga todos los CharacterSO dinámicamente; no hay lista hardcodeada de IDs.

**`Assets/_Projet/Scripts/UI/PrologueController.cs:458`** — Filtro: `ch.selectableAsPlayer && ch.HasCompleteOutfit(CharacterOutfit.Normal)`. Todos los 5 personajes cumplen ambos requisitos.

**`Assets/_Projet/Scripts/UI/PrologueController.cs:469-476`** — Fallback solo cuando `availableCharacters.Count == 0`: hardcodea `"alex"` como personaje de respaldo temporal. Este fallback no afecta a los 5 personajes auditados (solo se activa si no hay ningún `.asset` en absoluto).

**`Assets/_Projet/Scripts/UI/PrologueController.cs:438-443`** — `HasCompleteChefOutfit`: verdadero si `HasCompleteOutfit(ChefBlack)` o `HasCompleteOutfit(ChefWhite)`. Todos los 5 tienen ambos uniformes completos.

**`Assets/_Projet/Scripts/UI/PrologueController.cs:445-450`** — `UsesStreetClothesOnly`: `HasCompleteOutfit(Normal) && !HasCompleteChefOutfit(character)`. Como todos los 5 tienen uniforme de chef, devuelven `false` (usan uniforme de chef, no solo ropa de calle).

**`Assets/_Projet/Scripts/ScriptableObjects/CharacterSO.cs:729-730`** — `HasCompleteOutfit(outfit)` = `AnimatorFor(outfit) != null && PreviewFor(outfit) != null`. Verificado para todos los 5 personajes en los 3 atuendos.

### 3.2 CustomerManager — pool de comensales (diner pool)

**`Assets/_Projet/Scripts/Managers/CustomerManager.cs:95-98`** — `Start()` carga `availableFriends = Resources.LoadAll<CharacterSO>("Characters")`. Carga dinámica, sin lista hardcodeada.

**`Assets/_Projet/Scripts/Managers/CustomerManager.cs:517-532`** — `GetExcludedDinerIdentities(save)`: construye un `HashSet` dinámico a partir de `save.selectedPlayerCharacterID`, `save.ResolveHelper()`, y sus `characterID`/`name`. **No está hardcodeado.** Los 5 personajes solo quedan excluidos si son el jugador activo o el ayudante activo.

**`Assets/_Projet/Scripts/Managers/CustomerManager.cs:539-546`** — `IsEligibleCustomerAppearance`: filtra por `canAppearAsCustomer`, `HasValidWalkAndIdle()`, y `GetAnimator(CharacterOutfit.Normal, false) != null`. Todos los 5 cumplen.

**`Assets/_Projet/Scripts/Managers/CustomerManager.cs:548-570`** — `GetEligibleFriends()`: recarga todos si `availableFriends` está vacío, filtra por elegibilidad + exclusiones + comensales actuales. Dinámico, sin lista hardcodeada.

---

## 4. Listas hardcodeadas de IDs en pruebas EditMode

### 4.1 StreetClothesPlayerSelectionTests.cs

**`Assets/_Projet/Scripts/Core/Editor/StreetClothesPlayerSelectionTests.cs:12-19`** — `FriendIds[]` con 32 IDs, incluidos gabriel (línea 16), jerry (línea 16), luis (línea 17), luis_oscar (línea 17). reinaldo **no está** en este array.

**`Assets/_Projet/Scripts/Core/Editor/StreetClothesPlayerSelectionTests.cs:24`** — `Assert.That(FriendIds, Is.SubsetOf(registeredIds))` donde `registeredIds = CharacterExtendedAnimationImporter.CharacterIds`. reinaldo no está en `FriendIds`, así que no se valida contra `registeredIds` aquí, pero sí está en `CharacterIds` (ver 4.3).

**`Assets/_Projet/Scripts/Core/Editor/StreetClothesPlayerSelectionTests.cs:26-32`** — Itera **todos** los `registeredIds`, carga cada uno vía `Resources.Load`, y afirma que es non-null, `selectableAsPlayer` y `HasCompleteOutfit(Normal)`. Esto fallaría si cualquier ID en `CharacterIds` careciera de `.asset` o estuviera incompleto. Verificado: los 5 personajes tienen `.asset` completo y `HasCompleteOutfit(Normal) = true`.

**`Assets/_Projet/Scripts/Core/Editor/StreetClothesPlayerSelectionTests.cs:74-85`** — `TestCase` para `CharacterWithChefOutfit_KeepsStandardConfirmation`: incluye gabriel (77), jerry (78), luis (79), luis_oscar (80), reinaldo (85).

**`Assets/_Projet/Scripts/Core/Editor/StreetClothesPlayerSelectionTests.cs:88-90`** — Carga cada `characterId` y afirma `HasCompleteChefOutfit(character) == true`. Todos los 5 tienen ambos uniformes de chef, por lo que estas aserciones pasan.

### 4.2 FichasChefEditModeTests.cs

**`Assets/_Projet/Scripts/Core/Editor/FichasChefEditModeTests.cs:22-28`** — `TestCase` para `FriendsWithUniforms_HaveBothPortraitsAndAllSocialRoles`: incluye gabriel (25), jerry (26), luis (27), luis_oscar (28). **reinaldo no está incluido** en este test.

**`Assets/_Projet/Scripts/Core/Editor/FichasChefEditModeTests.cs:31-41`** — Para cada ID: carga el `.asset`, afirma non-null, `selectableAsPlayer && selectableAsHelper && canAppearAsCustomer`, `UsesStreetClothesOnly == false`, `HasCompleteOutfit(ChefBlack) == true`, `HasCompleteOutfit(ChefWhite) == true`, y verifica rutas de previews chef. Verificado: todos los 4 personajes incluidos pasan estas verificaciones.

### 4.3 CharacterExtendedAnimationImporter.cs

**`Assets/_Projet/Scripts/Core/Editor/CharacterExtendedAnimationImporter.cs:19-28`** — `CharacterIds[]` lista de importación que incluye todos los 5 IDs (gabriel línea 23, jerry línea 23, luis línea 24, luis_oscar línea 24, reinaldo línea 26). Es seguro en tiempo de ejecución; solo afecta al importador si falta la hoja Extended.

---

## 5. Impacto y evaluación

| Área | Hallazgo | Impacto para gabriel/jerry/luis/luis_oscar/reinaldo |
|------|----------|-----------------------------------------------------|
| `.asset` en Resources/Characters | Todos existen y están completos | Ningún impacto negativo |
| Animator controllers (Normal/Black/White) | Los 15 archivos `.controller` existen en disco | Ningún impacto negativo; GUIDs resuelven |
| Arte (sprites de calle y chef) | Carpetas y PNGs existen para los 5 | Ningún impacto negativo |
| Carga de jugador (PrologueController) | `Resources.LoadAll` dinámico; filtra por `selectableAsPlayer && HasCompleteOutfit(Normal)` | Todos elegibles como jugador |
| Carga de ayudante | Mismo filtro dinámico | Todos elegibles como ayudante |
| Pool de comensales (CustomerManager) | `Resources.LoadAll` dinámico; exclusiones desde save data | Todos elegibles como comensales salvo que sean jugador o ayudante activo |
| Pruebas EditMode | Referencian los 5 IDs; deberían pasar | Ningún impacto negativo |

**Conclusión:** Los 5 personajes están integrados correctamente en el elenco social dinámico. No hay lista hardcodeada de IDs que los excluya. No hay assets faltantes. No se requieren cambios de código para estos personajes.

---

## 6. Corrección de hallazgo previo

Un hallazgo previo afirmó que los `.asset` de gabriel, jerry, luis, luis_oscar y reinaldo estaban faltantes o incompletos en `Assets/_Projet/Resources/Characters/`. Esa afirmación es **falsa**. Verificado directamente en disco:

- `gabriel.asset`, `jerry.asset`, `luis.asset`, `luis_oscar.asset`, `reinaldo.asset` — todos presentes, ~107 líneas cada uno, con todos los campos requeridos poblados.

---

## 7. Cambios recomendados

**Para estos 5 personajes:** Ningún cambio de código o test es estrictamente requerido. Todos están completos y correctamente integrados.

**Para futuros personajes nuevos:** Al agregar un nuevo CharacterSO a `Resources/Characters/`, revisar y actualizar si corresponde:

- `Assets/_Projet/Scripts/Core/Editor/CharacterExtendedAnimationImporter.cs:19-28` — `CharacterIds[]` (si el nuevo personaje necesita hojas Extended)
- `Assets/_Projet/Scripts/Core/Editor/StreetClothesPlayerSelectionTests.cs:12-19` — `FriendIds[]` (si debe cubrirse por `AllFriends_AreSelectableAsPlayer`)
- `Assets/_Projet/Scripts/Core/Editor/StreetClothesPlayerSelectionTests.cs:74-85` — `TestCase` de `CharacterWithChefOutfit_KeepsStandardConfirmation` (si tiene uniforme de chef)
- `Assets/_Projet/Scripts/Core/Editor/FichasChefEditModeTests.cs:22-28` — `TestCase` de `FriendsWithUniforms_HaveBothPortraitsAndAllSocialRoles` (si tiene ambos uniformes de chef)

---

## 8. Referencias críticas

- `Assets/_Projet/Scripts/UI/PrologueController.cs:438-450` — `HasCompleteChefOutfit`, `UsesStreetClothesOnly`
- `Assets/_Projet/Scripts/UI/PrologueController.cs:452-477` — `LoadAvailableCharacters` (carga dinámica + fallback "alex")
- `Assets/_Projet/Scripts/ScriptableObjects/CharacterSO.cs:729-730` — `HasCompleteOutfit`
- `Assets/_Projet/Scripts/Managers/CustomerManager.cs:95-98` — carga de `availableFriends`
- `Assets/_Projet/Scripts/Managers/CustomerManager.cs:517-532` — `GetExcludedDinerIdentities` (dinámico)
- `Assets/_Projet/Scripts/Managers/CustomerManager.cs:539-546` — `IsEligibleCustomerAppearance`
- `Assets/_Projet/Scripts/Managers/CustomerManager.cs:548-570` — `GetEligibleFriends`
- `Assets/_Projet/Scripts/Core/Editor/StreetClothesPlayerSelectionTests.cs:12-32, 74-95`
- `Assets/_Projet/Scripts/Core/Editor/FichasChefEditModeTests.cs:22-41`
- `Assets/_Projet/Scripts/Core/Editor/CharacterExtendedAnimationImporter.cs:19-28`
- `Assets/_Projet/Resources/Characters/{gabriel,jerry,luis,luis_oscar,reinaldo}.asset` (todos existen, completos)

---

**Estado del informe:** Completo. SOLO LECTURA — sin modificaciones de código ni tests.