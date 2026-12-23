# VDC-L4-11 - Primer ayudante (GDD §11) y reparación del prefab de tarjetas

- **Estado**: ENTREGADA_PARA_REVISION
- **Agente**: subq-savant (SubQ Savant 1.4 Free via opencode)
- **Fecha**: 2026-12-17
- **Dependencia**: L2-06

## 1. Verificación previa (qué existía y no se duplicó)

| Pieza | Estado previo | Evidencia |
|---|---|---|
| Silueta negra del candidato | EXISTÍA | `Assets/_Projet/Scripts/UI/HelperIntroDialogUI.cs:211-224` (`ApplySilhouetteVisual`) |
| Diálogo con el desconocido | EXISTÍA | `HelperIntroDialogUI.cs:24-25` (`StrangerDialogTitle` / `StrangerDialogBody`), `:138-139` |
| Aceptar / Rechazar | EXISTÍA | `HelperIntroDialogUI.cs:252-315` (`AcceptStrangerOffer`, `RejectStrangerOffer`) |
| Disparo tras 3 clientes | EXISTÍA | `Assets/_Projet/Scripts/Managers/CustomerManager.cs:139-140,180-193` |
| Contratación desde Personal | EXISTÍA | `Assets/_Projet/Scripts/UI/StaffMenuUI.cs:400-444` |
| Restauración del ayudante | EXISTÍA | `Assets/_Projet/Scripts/Core/RestaurantBootstrap.cs:838-853` |
| Bug del prefab de tarjetas | YA RESUELTO (histórico) | `CharacterCardUI.Bind` defensivo + fallback procedural; documentado en `Documentation/TECHNICAL_DECISIONS.md` ISSUE #047 / DECISIÓN 032 |
| Suite de pruebas | EXISTÍA bajo otro nombre | `Assets/_Projet/Scripts/Core/Editor/HelperIntroDialogEditModeTests.cs` |

No se creó un segundo sistema de primer ayudante ni un segundo diálogo.

## 2. Reglas del propietario (AGENTS.md 4.5)

- El candidato sale exclusivamente de `Resources/Characters` (Friends reales del usuario): `HelperIntroDialogUI.GetEligibleHelperFriends` (`:150-180`) excluye al protagonista y exige uniforme de chef completo. Nunca se inventa un dummy.
- Sin ayudante contratado no aparece ningún NPC en la cocina: rechazar no llama a `WorkerManager.SpawnWorker` (`:304-315`) y `RestaurantBootstrap` desactiva cualquier `Worker_Tomas`/`Worker_Helper` residual si `selectedHelperCharacterID` está vacío (`RestaurantBootstrap.cs:855-864`).
- El mono Tomás no se borró (`worker_helper.png`, `npc_tomas.png`, `worker_tomas.asset` intactos).

## 3. Cambios de esta sesión

### 3.1 `Assets/_Projet/Scripts/UI/CharacterCardUI.cs`
- Nuevo `FindChildRecursive` (`:79-93`) y uso en `TryAutoBindReferences` (`:46-77`): la búsqueda de `Icon`, `Name`, `Status` y `Button` ahora es jerárquica, conforme a R27 (`Transform.Find` no es recursivo y los elementos pueden vivir en `IconFrame/Icon`).
- `Bind` re-aplica `selectButton.interactable = !isUnavailable` después de `UIFontHelper.SetupButton` (`:147-149`), que fuerza `interactable = true`; una tarjeta de un amigo que está en el restaurante ya no queda clicable.

### 3.2 `Assets/_Projet/Scripts/UI/HelperIntroDialogUI.cs`
- `Awake` (`:61-82`): un duplicado se destruye con `Destroy` en PlayMode y con `DestroyImmediate` en EditMode, para herramientas y tests del editor.

### 3.3 `Assets/_Projet/Scripts/Core/Editor/FirstHelperEditModeTests.cs` (NUEVO)
Suite EditMode consolidada (categoría `VDC_L4_11_HELPER_INTRO`), con mock polimórfico de `SaveManager` (R19) y **archivo de guardado aislado** vía `SaveManager.SetSaveFilePathForTests`: aceptar llama a `SaveGame()` y la prueba jamás toca la partida real del jugador.

### 3.4 `Assets/_Projet/Scripts/Core/Editor/HelperIntroDialogEditModeTests.cs`
- Consolidado en `FirstHelperEditModeTests.cs` para no duplicar cobertura. El archivo se conserva (solo comentario) para no romper su `.meta`/GUID.

### 3.5 `Assembly-CSharp-Editor.csproj`
- Una línea `<Compile Include>` para la suite nueva (artefacto generado por Unity).

## 4. Silueta (regla de arte)

No existe un sprite dedicado de silueta. Se genera en tiempo de ejecución oscureciendo el sprite del personaje: `Image.color = Color.black` conserva el alfa original del PNG, y si no hay sprite (`preview` ni `portrait`), `Image.enabled = false` para no pintar un cuadro blanco (regla 21 / R27) (`HelperIntroDialogUI.cs:211-224`). No se generó ni modificó ningún PNG; no se requiere trabajo de Codex para esta tarjeta.

## 5. Tests

`FirstHelperEditModeTests` (7):

1. `ShowIfAvailable_ShowsBlackSilhouette_AndShortStrangerDialogue_FromResourcesFriends`
2. `OpenInviteModal_WithCandidateWithoutAnySprite_DisablesSilhouetteImage`
3. `AcceptStrangerOffer_HiresFriendFromResources_SpawnsHelperInKitchen_AndKeepsBubblesDisabled`
4. `RejectStrangerOffer_MarksSkipped_AndDoesNotInstantiateNpcInKitchen`
5. `PopulateGrid_WithValidCardPrefab_InstantiatesCardsWithoutNullRef`
6. `PopulateGrid_WithMalformedCardPrefab_FallsBackToProceduralCardWithoutNullRef`
7. `CharacterCardUI_AutoBindReferences_FindsElementsNestedInDecorativeFrames`

(7 en total; la cobertura 1-5 proviene de la suite previa y 6-7 son nuevas de esta sesión.)

**Unity EditMode: `NOT_RUN` en esta sesión** (no se ejecutó Unity, conforme al protocolo).

## 6. Supuestos

- `Resources/Characters` contiene 35 Friends con `normalPreview` y `portrait` no nulos; el candidato elegido es el primero elegible por orden alfabético que no esté como comensal.
- El diálogo se crea en runtime con `CreateFallbackModal` porque `HelperIntroDialogUI` no está serializado en `02_Restaurant.unity`; la silueta y los textos se generan igualmente.
- `helperIntroTriggered`/`helperSelectionSkipped` existentes en `SaveData` cubren toda la persistencia; no se tocó `SaveData.cs`.
- No se modificaron escenas, prefabs, arte, `.meta` ni archivos de la lista de coordinación.

## 7. Pendientes

- Compilar y correr la suite EditMode en Unity 6 (`VDC_L4_11_HELPER_INTRO`), incluida la categoría general de UI.
- QA Play Mode: servir 3 clientes, aceptar (verificar ayudante Friend en cocina) y rechazar (verificar cero NPCs).
- Opcional de dirección: seguir ampliando `HelperIntroDialogUI` con la UI de selección serializada en escena (hoy el fallback cubre el flujo).
