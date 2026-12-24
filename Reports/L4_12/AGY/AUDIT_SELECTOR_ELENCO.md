# Auditoría de Solo Lectura — Selector de Elenco (Personajes / Friends)

**Proyecto:** Villa del Chef  
**Área:** `Assets/_Projet/Scripts/UI/` + `Resources/Characters/`  
**Tipo:** Auditoría de solo lectura (sin modificaciones de código)  
**Personajes en elenco:** 41 assets `.asset` en `Resources/Characters/` (alex, amaro, andrea, andres_arica, bastian, belial, benja_bacaba, bruno, conny, dafne, dana, diego_serena, diego_vallenar, duvan, elena, erin, jorge, juan, lucas, marina, mario, maty_hermano, mauricio, sofia, amelia, carlos, tomas, zack, reinaldo, camilo, seba, sebas, gabriel, jerry, luis, luis_oscar, nico, nikol, rafa, tori, millaray)  
**Normas de referencia:** R27 (contenedores con desplazamiento → `RectMask2D`; `Image.sprite = null → Image.enabled = false`), R28 (móvil/tipografía), §4.5 (1 protagonista, 1 ayudante, resto clientes; exclusión dinámica del player y helper activo), GDD §11.

---

## Resumen Ejecutivo

El selector de elenco se reparte entre tres pantallas principales con responsabilidades bien diferenciadas:

1. **PrologueController.cs** — selecciona al **protagonista (player)** mediante un carrusel prev/next lineal (no grilla).
2. **HelperIntroDialogUI.cs** — selecciona al **ayudante (helper)** mediante una grilla de tarjetas (`CharacterCardUI`).
3. **StaffMenuUI.cs** — gestiona el ayudante contratado (uniforme, relevo, despido) mediante su propia grilla con scroll.

Los restantes scripts tocan el elenco de forma colateral: ambiente del menú principal (`AmbientCharacterSpawner`/`AmbientCharacterActor`), teléfono (`PhoneUIController`), tienda interior (`ShopInteriorController`) y selección de cultivos (`CropSelectionUI`).

**Estado del cumplimiento R27:** cumplido en los previews de personaje (`enabled = sprite != null`) en PrologueController, HelperIntroDialogUI, StaffMenuUI y AmbientCharacterActor. **Incumplido/riesgoso** en la grilla de amigos de HelperIntroDialogUI (no usa ScrollRect ni RectMask2D) y en CropSelectionUI (`typeof(Mask)` en lugar de `RectMask2D`).

**Estado del cumplimiento §4.5:** cumplido en `HelperIntroDialogUI.GetEligibleHelperFriends()` (excluye player y helper activo, ordena por `characterID`) y reutilizado por `StaffMenuUI.LoadEligibleFriends()`.

---

## Riesgos Ordenados por Gravedad

### 🔴 CRÍTICO / ALTA

#### 1. Grilla de amigos sin contención de scroll (R27) — HelperIntroDialogUI.cs
**Archivo:línea:** `Assets/_Projet/Scripts/UI/HelperIntroDialogUI.cs` ~463-500 (`PopulateGrid()`), ~446-461 (`LoadAvailableFriends()`)

`PopulateGrid()` instancia las tarjetas de personajes directamente sobre `characterGridContainer` sin un `ScrollRect` ni un `RectMask2D` que contenga el contenido. Con 41 personajes en el elenco (aunque elegibles sean menos), en pantallas pequeñas (móvil 1080×1920) las tarjetas pueden desbordarse sobre encabezados, modales padres o salir del área visible. R27 exige `RectMask2D` en contenedores con desplazamiento para evitar que ítems desborden.

**Evidencia:** el fallback `CreateFallbackModal()` (~740-758) se crea dinámicamente y no está referenciado desde escena ni prefab, por lo que no hay garantía de contención en la instancia principal.

**Recomendación:** envolver `characterGridContainer` en un `ScrollRect` con `RectMask2D` (viewport + content), tal como ya hace correctamente `StaffMenuUI.CreateFallbackMenuUI()` (líneas 685-707).

---

#### 2. Índice fijo `allChars[0]` como fallback de jugador — ShopInteriorController.cs
**Archivo:línea:** `Assets/_Projet/Scripts/UI/../ShopInteriorController.cs` líneas 1016 y 1300 (`LoadAll<CharacterSO>("Characters")`), línea 1301 (`allChars[0]` como fallback jugador)

La tienda interior resuelve al jugador mediante el índice fijo `allChars[0]` del array devuelto por `Resources.LoadAll`. El orden de retorno de `LoadAll` no está garantizado y depende del orden de importación de los 41 assets `.asset`. Si el primer asset no es el personaje esperado como player, la tienda mostraría un protagonista incorrecto.

**Recomendación:** resolver el player por `characterID` guardado en `SaveData.selectedPlayerCharacterID` en lugar de por índice fijo, con fallback explícito y log de error si no se encuentra.

---

### 🟠 MEDIA

#### 3. Carrusel prev/next lineal sin paginación — 41 personajes — PrologueController.cs
**Archivo:línea:** `Assets/_Projet/Scripts/UI/PrologueController.cs` líneas 819-825 (`OnPrevCharacter`), 827-833 (`OnNextCharacter`), 452-477 (`LoadAvailableCharacters`)

El selector del protagonista avanza uno a uno con wrap-around lineal sobre todos los personajes elegibles (`selectableAsPlayer && HasCompleteOutfit(Normal)`). Con hasta 41 candidatos, en móvil el jugador necesita muchas pulsaciones para llegar al final del carrusel. No hay paginación, salto por letra ni buscador.

**Evidencia:** `UpdateCharacterDisplay()` (líneas 835-856) cumple R27 (`enabled = preview != null`) y emite `Debug.LogError` si el preview es nulo, pero la navegación sigue siendo lineal.

**Recomendación:** agregar paginación o salto rápido para reducir la carga de interacción táctil en móvil (R28).

---

#### 4. Contactos y directorio de amigos hardcodeados — PhoneUIController.cs
**Archivo:línea:** `Assets/_Projet/Scripts/UI/PhoneUIController.cs` líneas 2827-2831 (contactos del chat: "Sofía", "Diego Serena", "Elena", "Lucas") y 2969-2976 (directorio de 8 amigos: Sofía, Diego Serena, Elena, Lucas, Bruno, Amelia, Marina, Tomás)

Los nombres de contacto se escriben literalmente en código y se resuelven por nombre de cadena (`GetContactAvatar(contact)`), sin vinculación dinámica a `Resources/Characters/`. Si se añade, renombra o elimina un personaje del elenco de 41, el teléfono no lo refleja automáticamente y puede mostrar avatares nulos o contactos inexistentes.

**Recomendación:** derivar el directorio y los contactos del teléfono de `Resources.LoadAll<CharacterSO>("Characters")` filtrando por elegibilidad, en lugar de listas hardcodeadas.

---

#### 5. `typeof(Mask)` en lugar de `RectMask2D` — CropSelectionUI.cs
**Archivo:línea:** `Assets/_Projet/Scripts/UI/CropSelectionUI.cs` línea 221

El scroll de selección de cultivos se crea con `typeof(Mask)` (componente `Mask` clásico) en lugar de `RectMask2D`. R27 especifica `RectMask2D` para contenedores con desplazamiento. `Mask` recorta usando la textura del `Image` asignado y puede comportarse de forma distinta en distintas resoluciones y no es la canónica de uGUI para UI.

**Recomendación:** reemplazar `typeof(Mask)` por `typeof(RectMask2D)` y configurar el `ScrollRect.viewport` adecuadamente.

---

### 🟡 BAJA / INFORMATIVO

#### 6. Fallback temporal de SO "alex" creado en runtime — PrologueController.cs
**Archivo:línea:** `Assets/_Projet/Scripts/UI/PrologueController.cs` línea 472

Si `LoadAvailableCharacters()` devuelve vacío, se crea un `CharacterSO` temporal llamado "alex" en tiempo de ejecución para no bloquear el prólogo. Esto oculta un problema de datos (elenco vacío) en lugar de reportarlo claramente.

**Recomendación:** mantener el fallback solo como salvaguarda de no bloqueo, pero registrar un `Debug.LogWarning` explícito y no crear assets en runtime salvo que sea estrictamente necesario.

---

#### 7. Exclusión estática por nombre "juan" — AmbientCharacterSpawner.cs
**Archivo:línea:** `Assets/_Projet/Scripts/UI/MainMenu/AmbientCharacterSpawner.cs` líneas 170-193, `LoadAll<CharacterSO>("Characters")` línea 173

El spawner de personajes ambientales del menú principal excluye únicamente a `juan` por nombre literal y requiere `AmbientCharacterActor.HasMenuFrames(ch)`. La exclusión por nombre es frágil si el personaje se renombra o si el criterio cambia (debería basarse en una bandera del `CharacterSO` o en el rol asignado).

**Recomendación:** reemplazar la exclusión por nombre por una propiedad de datos (p. ej. `selectableAsAmbient` o similar) en `CharacterSO`.

---

#### 8. Resolución de helper dependiente del nombre de archivo — PhoneUIController.Apps.cs
**Archivo:línea:** `Assets/_Projet/Scripts/UI/PhoneUIController.Apps.cs` líneas 270-308, `Resources.Load<CharacterSO>("Characters/" + trimmed)` línea 292, fallback `LoadAll` líneas 295-306

El teléfono resuelve al ayudante activo cargando `"Characters/" + trimmed` donde `trimmed` proviene de `SaveData.selectedHelperCharacterID`. Si el nombre del archivo `.asset` no coincide exactamente con el `characterID` guardado, el fallback recorre los 41 assets por `characterID`/`name`, lo cual funciona pero añade una dependencia implícita entre el nombre de archivo y el identificador lógico.

**Recomendación:** usar siempre el camino del fallback (búsqueda por `characterID` sobre `LoadAll`) como camino principal, eliminando la dependencia del nombre de archivo.

---

## Cumplimiento de Normas por Archivo

| Archivo | R27 (mascara/scroll + enabled) | R28 (móvil/tipografía) | §4.5 (exclusión player/helper) | Comentario |
|---|---|---|---|---|
| `PrologueController.cs` | ✅ `UpdateCharacterDisplay` 835-856 | ⚠️ carrusel lineal sin paginación | N/A (selector player) | Fallback SO "alex" en línea 472 |
| `HelperIntroDialogUI.cs` | ✅ `UpdatePreview` 518-556 | — | ✅ `GetEligibleHelperFriends` 267-297 | Grilla sin ScrollRect/RectMask2D (~463-500) |
| `CharacterCardUI.cs` | — | — | — | Reutilizable; `CreateProceduralCard` en runtime |
| `StaffMenuUI.cs` | ✅ previews `enabled = sprite != null` | ✅ `UIFontHelper.ScaleFontSize` | ✅ reusa `GetEligibleHelperFriends` | Fallback bien hecho: ScrollRect + RectMask2D + GridLayoutGroup (685-707) |
| `AmbientCharacterSpawner.cs` | — | — | — | Exclusión estática "juan" |
| `AmbientCharacterActor.cs` | ✅ líneas 398-399 | — | — | — |
| `MainMenuVisualController.cs` | — | — | — | Solo fondos/transiciones, sin elenco |
| `PhoneUIController.Apps.cs` | — | — | — | Resolución helper por path + fallback |
| `PhoneUIController.cs` | — | — | — | Contactos hardcodeados (2827-2831, 2969-2976) |
| `ShopInteriorController.cs` | — | — | — | Índice fijo `allChars[0]` línea 1301 |
| `CropSelectionUI.cs` | ❌ `typeof(Mask)` línea 221 | — | — | Debería ser `RectMask2D` |

---

## Conclusión

La arquitectura de selección de elenco está bien separada (protagonista vs. ayudante vs. personal contratado) y respeta la regla canónica §4.5 de exclusión dinámica del player y helper activo. El cumplimiento de R27 en los previews de imagen es correcto en todos los archivos revisados.

Los dos hallazgos de mayor gravedad son: (1) la grilla de amigos de `HelperIntroDialogUI` sin contención de scroll (`RectMask2D`), y (2) el índice fijo `allChars[0]` como jugador en `ShopInteriorController`. Ambos son de corrección sencilla y no afectan lógica de guardado ni fórmulas de precios/tiempos, por lo que están dentro del alcance de una corrección posterior si el cliente lo solicita.

Los contactos hardcodeados del teléfono y el `typeof(Mask)` de `CropSelectionUI` son hallazgos de prioridad media que conviene documentar como pendientes.

---

## Archivos de referencia (no modificados)

- `Assets/_Projet/Scripts/UI/PrologueController.cs`
- `Assets/_Projet/Scripts/UI/HelperIntroDialogUI.cs`
- `Assets/_Projet/Scripts/UI/CharacterCardUI.cs`
- `Assets/_Projet/Scripts/UI/StaffMenuUI.cs`
- `Assets/_Projet/Scripts/UI/MainMenu/AmbientCharacterSpawner.cs`
- `Assets/_Projet/Scripts/UI/MainMenu/AmbientCharacterActor.cs`
- `Assets/_Projet/Scripts/UI/MainMenuVisualController.cs`
- `Assets/_Projet/Scripts/UI/PhoneUIController.cs`
- `Assets/_Projet/Scripts/UI/PhoneUIController.Apps.cs`
- `Assets/_Projet/Scripts/UI/ShopInteriorController.cs`
- `Assets/_Projet/Scripts/UI/CropSelectionUI.cs`
- `Resources/Characters/` (41 `.asset`)
