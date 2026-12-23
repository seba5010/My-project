# FIX_FICHAS_IDLE — Diagnóstico y Corrección de `CharacterSO.GetIdleSprite`

- **Fecha**: 2026-12-22
- **Agente**: Antigravity (Gemini Hydrogen Medium)
- **Falla origen**: Pasada 83 de Unity (`FichasChefEditModeTests.MissingPreviewUsesOwnReconstructedIdleEvenInStrictMode`, 4 casos: `camilo ChefBlack rnchef`, `seba ChefWhite rbchef`, `alex ChefBlack rnchef`, `alex ChefWhite rbchef`).
- **Mensaje**: `el sprite recuperado es null (Expected True But was False)` en `FichasChefEditModeTests.AssertIdle` (línea 44).

---

## 1. Evidencia de Investigación en Assets

Se verificaron los 4 casos en sus `.asset`, `.controller`, `.anim` y `.png.meta` correspondientes:

| Personaje | Outfit | Animador en `CharacterSO` (GUID) | `Idle_Down.anim` (GUID) | Primer keyframe (`time: 0`) | Hoja reconstruida (`.png.meta`) | Nombre de sprite resuelto |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| `camilo` | `ChefBlack` (`rnchef`) | `camilo_ChefBlack_Controller.controller` (`6f9dc252035329d48a4fa06a0851c685`) | `33a194110d571af419dc2d1596374549` (`m_Name: Idle_Down`) | `fileID: 2823290622376834213`, `guid: 788de1687ba3719409fde4dab7ccdd11` | `Assets/_Projet/Generated/CharacterSprites/camilo/movimientos_rnchef_reconstructed.png` | `movimientos_rnchef_reconstructed_00` |
| `seba` | `ChefWhite` (`rbchef`) | `seba_ChefWhite_Controller.controller` (`ab75034abf3dc194a96e32f9cef0550e`) | `83cb252e29e9535409bf0b5012e4dce4` (`m_Name: Idle_Down`) | `fileID: 1738759832176682133`, `guid: 3f6a37ff8a703e048aab25ba5d2014b0` | `Assets/_Projet/Generated/CharacterSprites/seba/movimientos_rbchef_reconstructed.png` | `movimientos_rbchef_reconstructed_00` |
| `alex` | `ChefBlack` (`rnchef`) | `alex_ChefBlack_Controller.controller` (`09e8f70b798b4954699719dbe68ebb9c`) | `1e1336db46de00448a29b33127fd9dc2` (`m_Name: Idle_Down`) | `fileID: 2823290622376834213`, `guid: 5538322777afef24bb38b69caa120a55` | `Assets/_Projet/Generated/CharacterSprites/alex/movimientos_rnchef_reconstructed.png` | `movimientos_rnchef_reconstructed_00` |
| `alex` | `ChefWhite` (`rbchef`) | `alex_ChefWhite_Controller.controller` (`2a1e50095dfa6284fbb837235194a65c`) | `491f31eb6b89b0f4da4a37386288d2b9` (`m_Name: Idle_Down`) | `fileID: 1738759832176682133`, `guid: 7c0b37009ad7c234796e2d1018996546` | `Assets/_Projet/Generated/CharacterSprites/alex/movimientos_rbchef_reconstructed.png` | `movimientos_rbchef_reconstructed_00` |

### Conclusión sobre los assets y el test
- Todos los `.controller` referencian correctamente su `Idle_Down.anim`.
- Todos los `Idle_Down.anim` tienen `m_Name: Idle_Down` y su primer keyframe en `time: 0` apunta exactamente al sub-sprite `movimientos_rnchef_reconstructed_00` o `movimientos_rbchef_reconstructed_00` de su propia hoja.
- El test `FichasChefEditModeTests.MissingPreviewUsesOwnReconstructedIdleEvenInStrictMode` no asume nada falso; sus expectativas son consistentes con los assets. No requirió modificación.

---

## 2. Causa Raíz

En `Assets/_Projet/Scripts/ScriptableObjects/CharacterSO.cs`, `GetIdleSprite(CharacterOutfit outfit)` intentaba recuperar el frame de reposo en EditMode creando un `GameObject` temporal (`HideFlags.HideAndDontSave`) con únicamente un `SpriteRenderer` (`enabled = false`, sin `Animator` ni `AnimationMode`) y llamando a `clip.SampleAnimation(sample, 0f)`.

En Unity EditMode, muestrear un `AnimationClip` no-legacy (`m_Legacy: 0`) con `SampleAnimation` sobre un `GameObject` sin `Animator` (y con `SpriteRenderer` deshabilitado) no aplica la curva `PPtrCurve` (`m_Sprite`), dejando `renderer.sprite == null`, por lo que `GetIdleSprite` devolvía `null`.

*(Nota: `WorldAppearanceDoesNotKeepStreetClothesWhenChefPreviewIsMissing` sí pasaba porque `CharacterAppearanceController.ApplyCharacter` añade un `Animator`, asigna `runtimeAnimatorController` y ejecuta `animator.Rebind(); animator.Update(0f);`, evaluando el frame antes de recurrir a `GetIdleSprite`.)*

---

## 3. Corrección Aplicada

Archivo editado: `Assets/_Projet/Scripts/ScriptableObjects/CharacterSO.cs`

1. **Extracción directa de curva en Editor (`#if UNITY_EDITOR`)**:
   - Se añadió `ExtractIdleSpriteFromClip(AnimationClip clip, string sheetPrefix)` que lee `AnimationUtility.GetObjectReferenceCurveBindings(clip)` buscando el binding de `SpriteRenderer` / `"m_Sprite"` y extrae con `AnimationUtility.GetObjectReferenceCurve(clip, binding)` el primer `Sprite` cuyo nombre comience con `movimientos_rnchef_reconstructed_` o `movimientos_rbchef_reconstructed_`.
   - Se preserva `clip.SampleAnimation(sample, 0f)` en `#else` (compilaciones de jugador / runtime).
2. **Soporte robusto de `AnimatorOverrideController`**:
   - Se extrajo `EnumerateIdleDownClips(RuntimeAnimatorController controller)` que, en caso de `AnimatorOverrideController`, consulta `GetOverrides(...)` y acepta clips cuya clave base o reemplazo tenga nombre `"Idle_Down"`.
3. **Preservación de comportamiento existente**:
   - `PreviewFor(outfit)` sigue devolviendo directamente `blackChefPreview` / `whiteChefPreview` / `normalPreview` cuando no son `null`.
   - No se modificó ninguna firma pública ni los archivos `.anim`, `.png`, escenas ni `QuestSO.cs`.

---

## 4. Verificación

- **Unity EditMode / PlayMode**: `NOT_RUN` (prohibición explícita de ejecutar Unity en esta sesión).
- **Pendiente**: Ejecutar `FichasChefEditModeTests` en Unity EditMode Test Runner para confirmar los 4 casos de `MissingPreviewUsesOwnReconstructedIdleEvenInStrictMode`.
