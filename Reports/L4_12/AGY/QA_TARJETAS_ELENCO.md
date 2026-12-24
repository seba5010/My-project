# QA_TARJETAS_ELENCO — sprites de personaje en UIs (L4.12 / AGY)

**Alcance (solo lectura de código/assets + este informe):** revisión de qué sprite usa cada UI que muestra personajes, verificación de campos en los 13 `.asset` integrados y comprobación R27 (sin cuadro blanco si falta sprite).  
**No ejecuté Unity. No hice commit/push. No edité arte, escenas, `.asset` ni `SaveData`.**

## 1) UIs revisadas (campo leído y comportamiento ante sprite nulo)

| UI (archivo) | Uso | Campo(s) de `CharacterSO` que lee | Fallback / protección R27 |
|---|---|---|---|
| `Assets/_Projet/Scripts/UI/CharacterCardUI.cs` (`Bind`) | Tarjeta de ayudante / selección de amigos | `GetPreviewSprite(CharacterOutfit.Normal, allowCrossOutfitFallback: false)` → lee `normalPreview` (outfit Normal). Si es `null`, cae a `character.portrait`. | `previewImage.enabled = previewImage.sprite != null` y `preserveAspect=true` (no deja cuadro blanco; además loguea error si falta). |
| `Assets/_Projet/Scripts/UI/PrologueController.cs` (`UpdateCharacterDisplay`) | Carrusel de protagonista (selección de personaje) | `GetPreviewSprite(CharacterOutfit.Normal, allowCrossOutfitFallback: false)` → `normalPreview`. **Sin** fallback a `portrait`. | `characterPreviewImage.enabled = preview == null ? false : true` (R27 seguro: oculta imagen; pero no tiene fallback alterno). |
| `Assets/_Projet/Scripts/UI/PrologueController.cs` (`UpdateOutfitDisplay`) | Preview de uniforme negro/blanco en prólogo | `GetPreviewSprite(CharacterOutfit.ChefBlack/White, allowCrossOutfitFallback: false)` → `blackChefPreview` / `whiteChefPreview`. | `enabled` solo si hay sprite disponible (oculta si falta). Sin fallback cross-outfit (intencional). |
| `Assets/_Projet/Scripts/UI/StaffMenuUI.cs` (`RefreshOverviewDisplay`) | Panel Personal/Equipo: ayudante actual | `GetPreviewSprite(outfit actual, allowCrossOutfitFallback:false)` → `blackChefPreview` o `whiteChefPreview` según outfit guardado. Fallback visual: `normalPreview` → `portrait`. | `currentHelperPreview.enabled = currentHelperPreview.sprite != null`. |
| `Assets/_Projet/Scripts/UI/StaffMenuUI.cs` (`UpdateSelectionDisplay`) | Panel Personal/Equipo: preview de amigo seleccionado | `GetPreviewSprite(pendingSelectedOutfit, false)` → `blackChefPreview`/`whiteChefPreview`. Fallback visual: `normalPreview` → `portrait`. | `selectionPreviewImage.enabled = selectionPreviewImage.sprite != null`. |
| `Assets/_Projet/Scripts/UI/PhoneUIController.cs` (`ShowProfile`) | Perfil del jugador en teléfono | Lee `CharacterSO` del jugador: `blackChefPreview`/`whiteChefPreview`/`normalPreview` según `selectedChefOutfit`, luego `portrait`, luego `normalMovementSprites[0]`. Fallback extra: `V8IdentityResolver.GetPortrait(charId)` → `avatarChef`. | Se pinta con `ApplyIconSprite`, que hace `img.enabled=false; img.sprite=null` si el sprite es `null` (R27 seguro). |
| `Assets/_Projet/Scripts/UI/PhoneUIController.cs` (`GetContactAvatar` / chat contactos) | Contactos/chat social (lista de contactos y cabecera del chat) | **No lee campos de `CharacterSO` directamente.** Usa `V8IdentityResolver.GetPortrait(contact)` y luego `Resources.Load<Sprite>("UI/Phone/Avatars/<norm>" / "UI/Phone/avatar_<norm>")`; fallbacks a avatares NPC hardcodeados (`avatarSofia`, etc.) y finalmente `avatarSofia`. | `ApplyIconSprite` oculta si `null`. Siempre intenta devolver un avatar fallback. |
| `Assets/_Projet/Scripts/UI/PhoneUIController.cs` (`ShowMessages` → `PhoneMessageUI`) | Mensajes (contenedor en teléfono) | `PhoneUIController` solo monta `PhoneMessageUI`; no asigna sprites de personaje. Ver fila `PhoneMessageUI`. | N/A (delegado). |
| `Assets/_Projet/Scripts/UI/PhoneMessageUI.cs` | Retratos en lista/detalle de mensajes | **No lee campos de `CharacterSO` directamente.** Usa `V8IdentityResolver.GetPortrait(msg.senderFictionalName)`. | Si no hay retrato: `avImg.enabled = false` (lista) y `_detailRoleIconImg.enabled = false` (detalle), con comentario R27 explícito. No muestra cuadro blanco. |
| `Assets/_Projet/Scripts/UI/NPCConversationDialogueUI.cs` | Retrato de diálogo NPC/comerciante | Lee `NPCSO.portrait` y fallback `NPCSO.worldSprite` (no `CharacterSO`). Si falta, usa `V8IdentityResolver.GetPortrait(npcID/npcName)`. | `portraitImage.enabled = portraitImage.sprite != null` (R27 seguro). |
| `Assets/_Projet/Scripts/UI/HelperIntroDialogUI.cs` (`ApplySilhouetteVisual`) | Diálogo/invitación de primer ayudante (silueta) | `GetPreviewSprite(CharacterOutfit.Normal, allowCrossOutfitFallback:false)` → `normalPreview`; fallback a `character.portrait`. | `candidateSilhouetteImage.enabled = silhouetteSprite != null` (R27 seguro). |

**Nota de lectura de código:** `GetPreviewSprite` (en `CharacterSO`) es la vía usada por las UIs de selección/ayudante; para outfit Normal resuelve el preview normal (y el proyecto mantiene `portrait` alineado al normal en estos personajes). No modifiqué `CharacterSO` ni código de runtime; solo verifiqué usos.

## 2) Verificación de los 13 `.asset` solicitados

Ruta: `Assets/_Projet/Resources/Characters/<id>.asset`

Campos comprobados por impacto real en estas UIs: `normalPreview`, `blackChefPreview`, `whiteChefPreview`, `portrait`.  
Comprobación realizada:
- Los 4 campos **no están vacíos** (`fileID != 0`, GUID presente) en los 13 assets (búsqueda de patrón `fileID: 0` sobre la carpeta: sin coincidencias).
- Cada GUID referenciado por esos campos **existe** en un `.meta` real bajo `Assets/_Projet/Art/Characters/Friends/<id>/` (verificado por GUID).

| Personaje (`characterID`) | normalPreview | blackChefPreview | whiteChefPreview | portrait | GUIDs existen | Estado |
|---|---|---|---|---|---|---|
| camilo | `5683c4a0e62d9810bbb1b3cf9dd4ca9f` (`camilo_rnormal.png`) | `9194d69da35a4f77a456389bb83e7639` (`camilo_rnchef.png`) | `7a9a6f17489d4675ad85ddb1b1cdfe86` (`camilo_rbchef.png`) | = normalPreview | Sí | OK |
| seba | `5fceb43eadf473c04c3fddaa70641549` (`seba/frente.png`) | `014ff2ecf32c49f7950115d9737ec534` (`seba_rnchef.png`) | `a4a45e46f9a345aa927c8acb9c854a44` (`seba_rbchef.png`) | = normalPreview | Sí | OK |
| sebas | `7ce7df569fbf294d0cdc876956ca8a11` (`sebas/frente.png`) | `7f6898e9b79240cd92c7270a74ee2d13` (`sebas_rnchef.png`) | `26aea4df32e74cefaf38061c970eb326` (`sebas_rbchef.png`) | = normalPreview | Sí | OK |
| gabriel | `701a7cb5edda4a6ab3ed18aa6751d4f8` (`gabriel_rnormal.png`) | `b4489d3276f6420cab7256aab6a85937` (`gabriel_rnchef.png`) | `effb80ec23c046c8b514df788cf3dc70` (`gabriel_rbchef.png`) | = normalPreview | Sí | OK |
| jerry | `e4b21e42e8fe438e9d90858a929d38b6` (`jerry_rnormal.png`) | `ea084fec38274bccb8ea5a3e1f6d32c0` (`jerry_rnchef.png`) | `ecf603c4ca23432a9766847d899571d8` (`jerry_rbchef.png`) | = normalPreview | Sí | OK |
| luis | `0a07ea6ce4e94c05aa8424d7310f602d` (`luis_rnormal.png`) | `f41a365bd35c499ba09c5c604fcf58be` (`luis_rnchef.png`) | `823c051068014006bb02f2cb23c0079b` (`luis_rbchef.png`) | = normalPreview | Sí | OK |
| luis_oscar | `b8d58028b6a540a8b9fc3d401739c4bc` (`luis_oscar_rnormal.png`) | `ffba1fb29a7c427aa1938630e9a7edbe` (`luis_oscar_rnchef.png`) | `5df9007782464d4c9aa503c5ed138fef` (`luis_oscar_rbchef.png`) | = normalPreview | Sí | OK |
| reinaldo | `25e71103e2664234a5f96642ecf5f53b` (`reinaldo_rnormal.png`) | `0a904cda3f2d4378b3bc9ca5f203746c` (`reinaldo_rnchef.png`) | `f6abed4c4377433384d8e5d626cc09d8` (`reinaldo_rbchef.png`) | = normalPreview | Sí | OK |
| nico | `313dac1c8a486bec1e9fabad7d4987b0` (`nico_rnormal.png`) | `facd367d7a58f9795603a3039efabb41` (`nico_rnchef.png`) | `95aa988fd7e657838c5f686f292fa71f` (`nico_rbchef.png`) | = normalPreview | Sí | OK |
| nikol | `757f051cc356395988381f00005b9847` (`nikol_rnormal.png`) | `81f7fcc9cb3afcce0c0e0bc7bf926ba7` (`nikol_rnchef.png`) | `a2ba223ada19f760fb277733f8ed9cda` (`nikol_rbchef.png`) | = normalPreview | Sí | OK |
| rafa | `e9aeaba4a3c96ce4f40754b7ad5fdd43` (`rafa_rnormal.png`) | `f358c738f1f6daae609a061bd65cb16e` (`rafa_rnchef.png`) | `2599a478a912180a1d4fa6a5f3032775` (`rafa_rbchef.png`) | = normalPreview | Sí | OK |
| tori | `4143598fa7d319048e2c55df8271b4c0` (`tori/frente.png`) | `cf269acc526c4df0a0652fa6ca5942a9` (`tori_rnchef.png`) | `54c6e3a95dc7cdfc807245754aae4384` (`tori_rbchef.png`) | = normalPreview | Sí | OK |
| millaray | `3e79c50d55a1defbd6764e5ab44b481d` (`millaray_rnormal.png`) | `b55fc1421a380ede6ab1112ac124c012` (`millaray_rnchef.png`) | `0a78851eca5c3aac24ddb78ebdd373d4` (`millaray_rbchef.png`) | = normalPreview | Sí | OK |

## 3) Hallazgos R27 / casos reales

- **No encontré casos reales** de campo vacío (`fileID: 0`) ni GUID faltante para los 4 campos revisados en los 13 `.asset`.
- **No encontré código de UI de personaje que deje un cuadro blanco por sprite nulo** en las UIs pedidas: todas deshabilitan el `Image` cuando no hay sprite (`enabled = false`) o usan `ApplyIconSprite` (que también deshabilita en null).
- **Observación (no bug para estos 13):** `PrologueController.UpdateCharacterDisplay` usa solo `normalPreview` (sin fallback a `portrait`) para el carrusel; aun así oculta la imagen si es null. `CharacterCardUI`/`StaffMenuUI`/`HelperIntroDialogUI` sí tienen fallback `portrait`.
- **Observación de alcance:** `PhoneUIController` contactos/chat y `PhoneMessageUI` resuelven avatares por `V8IdentityResolver`/`Resources.Load` (no por campos de `CharacterSO`); por eso no aplica la misma verificación de campos del `.asset` de personaje, pero sí cumplen R27 al ocultar cuando falta retrato.

## 4) Cambios de código / pruebas

- **Cambios de código:** ninguno (no hubo caso real que requiriera corrección).
- **Pruebas EditMode agregadas:** ninguna (la instrucción pedía agregarlas solo si se cambiaba código).
- **Archivos tocados por esta tarea:** solo este informe.

## 5) Limitación

- No se ejecutó Unity/Test Runner (indicado por la tarea). La comprobación de GUID se hizo por presencia del `.meta`/GUID en `Assets/_Projet/Art/...`; la carga final en Unity la debe confirmar la corrida que hará Claude.
