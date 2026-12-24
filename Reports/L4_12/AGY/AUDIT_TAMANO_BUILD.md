# AUDIT_TAMANO_BUILD — Informe de auditoría de tamaño de build

**Proyecto:** Villa del Chef  
**Directorio de trabajo:** `D:\escritorio\juego creado\My project`  
**Modo de trabajo:** Solo lectura (ningún archivo del juego modificado, borrado, movido ni instalado)  
**Fecha:** checkpoint de entrega  
**Estado:** Entregable completo

---

## 1. Resumen ejecutivo

Se auditó el peso de los recursos contenidos en carpetas `Resources` bajo `Assets` para identificar candidatos que inflan el build y que no son cargados por código en las escenas del build (`00_Boot`, `01_MainMenu`, `02_Restaurant`, `03_Prologue`, `02_Restaurant_Plaza`, `04_ShopInterior`, `05_Vicuna`).

- **Carpetas `Resources` detectadas bajo `Assets`:** 5
- **Tamaño total acumulado (Resources):** ~27,16 MB (28.479.956 bytes)
- **Carpeta principal (carga real del build):** `Assets/_Projet/Resources` — 3.592 archivos, ~26,65 MB
- **Top 40 archivos más pesados:** ~8,9 MB concentrados en imágenes coleccionables Lote 03, perfiles narrativos JSON y SFX.
- **Archivos del Top 40 sin uso detectado en código (`Resources.Load` / `Resources.LoadAll`):** 9 (los 8 coleccionables `l03_*` + `collar_original_detallado_transparente.png`).

---

## 2. Alcance y reglas aplicadas

- Auditoría de **solo lectura**: no se modificó, borró, movió ni instaló nada.
- No se ejecutó Unity.
- No se tocó arte, escenas ni `QuestSO` original.
- No se cambió `SaveData` ni fórmulas de precios/tiempos.
- No se hicieron operaciones de git (commit/push/reset/checkout/clean/stash/add).
- Las escenas fuente de verdad para el build se leen de `ProjectSettings/EditorBuildSettings.asset`.
- Los patrones de búsqueda de carga por nombre son `Resources.Load` / `Resources.LoadAll` con rutas tipo `Resources/...` bajo `Assets/_Projet/Scripts/`.

---

## 3. Inventario de carpetas `Resources` bajo `Assets`

| Carpeta | Archivos | Tamaño (MB) | Observación |
|---|---:|---:|---|
| `Assets/_Projet/Resources` | 3.592 | 26,649 | Carpeta canónica del juego. Carga real en build. |
| `Assets/VillaDelChef/UIEnhancement/Resources` | 44 | 0,073 | Fondos, iconos, paneles y temas de UI (pequeños, pocos KB cada uno). |
| `Assets/Resources` | 2 | 0,000 | Vacío/casi vacío (2 archivos, 187 bytes). |
| `Assets/_Drop/Villa_del_Chef_V8_extracted/.../04_UNITY/Assets/_Projet/Resources` | — | — | Copia extraída de respaldo antiguo (no parte del build activo). |
| `Assets/_Projet/Documentation/PlanLanzamiento/Arte/_Respaldo_PlazaV2_variantes_agy/Resources` | — | — | Respaldo de arte viejo (no parte del build activo). |

**Total acumulado:** ~27,16 MB.

> Nota: solo la carpeta `Assets/_Projet/Resources` es relevante para el build del juego. Las demás son respaldos, extracciones o UIEnhancement marginal.

---

## 4. Top 40 archivos más pesados en `Resources` (tamaño y uso)

| # | Ruta relativa desde `Assets/` | Tamaño | ¿Cargado por código? | Uso detectado | Escena de referencia |
|---|---|---:|---:|---|---|
| 1 | `_Projet/Resources/UI/Phone/RecipeBook/Collectibles/l03_pergamino_antiguo.png` | 1,261 MB | ❌ No | Solo aparece como string en `RecipeBookCollectiblesSetup.cs` (Editor, `#if UNITY_EDITOR`, ajuste de import settings). Sin `Resources.Load` en runtime. | Ninguna (candidato Lote 03) |
| 2 | `_Projet/Resources/UI/Phone/RecipeBook/Collectibles/l03_sello_secreto.png` | 1,034 MB | ❌ No | Idem anterior. | Ninguna |
| 3 | `_Projet/Resources/UI/Phone/RecipeBook/Collectibles/l03_medalla_descubrimiento.png` | 0,897 MB | ❌ No | Idem anterior. | Ninguna |
| 4 | `_Projet/Resources/UI/Phone/RecipeBook/Collectibles/l03_nota_pista.png` | 0,886 MB | ❌ No | Idem anterior. | Ninguna |
| 5 | `_Projet/Resources/UI/Phone/RecipeBook/Collectibles/l03_fragmento_1.png` | 0,819 MB | ❌ No | Idem anterior. | Ninguna |
| 6 | `_Projet/Resources/UI/Phone/RecipeBook/Collectibles/l03_hoja_receta.png` | 0,763 MB | ❌ No | Idem anterior. | Ninguna |
| 7 | `_Projet/Resources/UI/Phone/RecipeBook/Collectibles/l03_fragmento_2.png` | 0,696 MB | ❌ No | Idem anterior. | Ninguna |
| 8 | `_Projet/Resources/UI/Phone/RecipeBook/Collectibles/l03_panel_progreso_fragmentos.png` | 0,511 MB | ❌ No | Idem anterior. | Ninguna |
| 9 | `_Projet/Resources/MiracleQuest/Sprites/Collar/collar_original_detallado_transparente.png` | 0,497 MB | ❌ No | **Ninguna referencia** en código bajo `Assets/_Projet/Scripts`. | Ninguna |
| 10 | `_Projet/Resources/Characters/Plantilla/plantilla_movimientos_16x4.png` | 0,308 MB | ✅ Sí | `ChibiMoldProvider.cs` línea 45: `Resources.LoadAll<Sprite>(ResourcesPath)`. | Todas (molde chibi global) |
| 11 | `_Projet/Resources/SFX/oven_flame.wav` | 0,210 MB | ✅ Sí | `AudioManager.cs` línea 321: `Resources.Load<AudioClip>("SFX/oven_flame")`. | `02_Restaurant` (cocina) |
| 12 | `_Projet/Resources/Narrative/historias_40_datos.json` | 0,195 MB | ✅ Sí | `StoryEpisodeLoader.cs`, `StoryRecipeCatalog40.cs`, `StoryEpisodeService.cs` (`Narrative/historias_40_datos`). | `02_Restaurant`, `03_Prologue` |
| 13–34 | `_Projet/Resources/NarrativeV8/FullProfiles/*.json` (22 perfiles) | 0,17–0,195 MB c/u | ✅ Sí | `V8LegacyDialogueBank.cs` línea 151: `Resources.Load<TextAsset>("NarrativeV8/FullProfiles/" + characterId)`. | `05_Vicuna` / Narrativa V8 |
| 35 | `_Projet/Resources/SFX/cooking_sizzle.wav` | 0,168 MB | ✅ Sí | `AudioManager.cs` línea 308. | `02_Restaurant` |
| 36 | `_Projet/Resources/SFX/microwave_hum.wav` | 0,168 MB | ✅ Sí | `AudioManager.cs` línea 320. | `02_Restaurant` |
| 37 | `_Projet/Resources/UI/Phone/RecipeBook/recipe_open_book.png` | 0,168 MB | ✅ Sí | `PhoneUIController.RecipeBook.cs` línea 42. | `01_MainMenu` / UI teléfono |
| 38 | `_Projet/Resources/Fonts/Fredoka-Bold.ttf` | 0,152 MB | ✅ Sí | `UIFontHelper.cs` línea 149: `Resources.Load<Font>("Fonts/Fredoka-Bold")`. | Todas (UI) |
| 39 | `_Projet/Resources/Urban/Vicuna2026/city_map.json` | 0,114 MB | ✅ Sí | `VicunaGeoCityMapManager.cs`, `PhoneUIController.Mapa.cs`, `VicunaDocumentationMap.cs` (`Urban/Vicuna2026/city_map`). | `05_Vicuna` |

### Hallazgos clave del Top 40

1. **8 archivos `l03_*` (coleccionables del Recetario Lote 03)** suman **~6,77 MB** y están referenciados únicamente como literales de string en `RecipeBookCollectiblesSetup.cs`, un script de **Editor** (`#if UNITY_EDITOR`) que solo ajusta configuración de importación (`AssetImporter`). No existe `Resources.Load` ni `Resources.LoadAll` para ninguna de estas rutas en código de runtime. Son candidatos a **no usados en build**, aunque su peso se paga al estar dentro de `Resources/`.

2. **`collar_original_detallado_transparente.png`** (0,497 MB, MiracleQuest) no tiene **ninguna referencia** en código bajo `Assets/_Projet/Scripts`. Candidato claro a no usado.

3. El resto del Top 40 (plantilla chibi, SFX de cocina, JSON narrativo, perfiles V8, fonte Fredoka, mapa de Vicuña, libro abierto) **sí están cargados por código** y son parte activa del build.

---

## 5. Escenas incluidas en el build (`EditorBuildSettings.asset`)

Fuente de verdad: `ProjectSettings/EditorBuildSettings.asset` (7 escenas, todas `enabled: 1`):

| Escena | GUID | Habilitada |
|---|---|---:|
| `Assets/_Projet/Scenes/00_Boot.unity` | 5b01ffa4d3f89b2499d5ae414815eb8a | Sí |
| `Assets/_Projet/Scenes/01_MainMenu.unity` | c93a5bd3738489845acf5de33c155c34 | Sí |
| `Assets/_Projet/Scenes/02_Restaurant.unity` | 7e8863eefe74a86489418a66fb7b3b6e | Sí |
| `Assets/_Projet/Scenes/03_Prologue.unity` | 9afc514fb5f371e418dbf3219e955a15 | Sí |
| `Assets/_Projet/Scenes/02_Restaurant_Plaza.unity` | f165e67f5fc78ef4aa68a3038dafbd51 | Sí |
| `Assets/_Projet/Scenes/04_ShopInterior.unity` | 6c5b4a392817263544abcdef04010203 | Sí |
| `Assets/_Projet/Scenes/05_Vicuna.unity` | e3ee01ee059ff714583675b2391fab86 | Sí |

Nota: el análisis de "uso en escena" se hizo sobre estas escenas canónicas. `05_Vicuna` consume `city_map.json` y los perfiles narrativos V8; `02_Restaurant` consume los SFX y el molde chibi; `01_MainMenu` consume la fonte y UI del teléfono.

---

## 6. Conclusiones y recomendaciones

### Archivos del Top 40 marcados como **posiblemente no usados** (candidatos a revisión antes de cualquier acción)

| Ruta | Tamaño | Motivo |
|---|---:|---|
| `UI/Phone/RecipeBook/Collectibles/l03_pergamino_antiguo.png` | 1,261 MB | Solo string en Editor (`RecipeBookCollectiblesSetup.cs`). Sin `Resources.Load` runtime. |
| `UI/Phone/RecipeBook/Collectibles/l03_sello_secreto.png` | 1,034 MB | Idem. |
| `UI/Phone/RecipeBook/Collectibles/l03_medalla_descubrimiento.png` | 0,897 MB | Idem. |
| `UI/Phone/RecipeBook/Collectibles/l03_nota_pista.png` | 0,886 MB | Idem. |
| `UI/Phone/RecipeBook/Collectibles/l03_fragmento_1.png` | 0,819 MB | Idem. |
| `UI/Phone/RecipeBook/Collectibles/l03_hoja_receta.png` | 0,763 MB | Idem. |
| `UI/Phone/RecipeBook/Collectibles/l03_fragmento_2.png` | 0,696 MB | Idem. |
| `UI/Phone/RecipeBook/Collectibles/l03_panel_progreso_fragmentos.png` | 0,511 MB | Idem. |
| `MiracleQuest/Sprites/Collar/collar_original_detallado_transparente.png` | 0,497 MB | Sin referencia alguna en código. |

**Ahorro potencial estimado si se confirman como no usados:** ~6,77 MB (solo los 8 `l03_*`) o ~7,27 MB incluyendo el collar.

### Recomendaciones (pendientes de decisión del dueño; no se ejecuta en esta auditoría de solo lectura)

1. **Verificar carga dinámica por concatenación:** los 8 archivos `l03_*` podrían cargarse con rutas construidas en runtime que el grep de literal no detectó. Revisar si algún script arma `"UI/Phone/RecipeBook/Collectibles/" + id` dinámicamente antes de marcar como no usados.
2. **Mover fuera de `Resources/`** (no borrar) los que se confirmen como no usados, preservando el arte viejo como indica la regla del dueño. Moverlos fuera de `Resources` evita que Unity los incluya en el build sin eliminar el archivo del repositorio.
3. **Revisar `collar_original_detallado_transparente.png`** (MiracleQuest): sin uso detectado; candidato a mover fuera de `Resources` o eliminar si el dueño lo autoriza.
4. **Mantener intactos** los archivos del Top 40 que sí están cargados (plantilla chibi, SFX, JSON narrativo, perfiles V8, Fredoka, city_map, recipe_open_book).

---

## 7. Metodología de verificación

- Listado de carpetas `Resources`: `Get-ChildItem -Recurse -Directory -Filter "Resources"` bajo `Assets`.
- Tamaños: suma de `Length` de todos los archivos bajo cada carpeta.
- Top 40: orden descendente por `Length`, limitado a 40.
- Uso por código: `grep -r "Resources.Load\|Resources.LoadAll"` sobre `Assets/_Projet/Scripts` (`*.cs`), 1.181 coincidencias totales.
- Uso por nombre de archivo: greps dirigidos por cada nombre distintivo del Top 40 (`l03_`, `collar_original_detallado`, `plantilla_movimientos_16x4`, `oven_flame|cooking_sizzle|microwave_hum`, `historias_40_datos`, `FullProfiles/`, `recipe_open_book`, `Fredoka`, `city_map`).
- Escenas de build: lectura directa de `ProjectSettings/EditorBuildSettings.asset`.

---

**Fin del informe.** El archivo se encuentra en `Reports/L4_12/AGY/AUDIT_TAMANO_BUILD.md` (entregable obligatorio cumplido). Ningún archivo del proyecto de juego fue modificado durante esta auditoría.