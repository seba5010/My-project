# LEGACY_IDS — IDs de receta inexistentes en código

- **Agente**: subq (SubQ Savant 1.4 Free vía OpenCode)
- **Fecha**: 2026-12-17
- **Estado**: `ENTREGADA_PARA_REVISION`
- **Origen**: `Reports/L4_12/AGY/VDC-L3-08.md` (pendiente de IDs legacy en `CustomRadioManager.cs:615` y `RestaurantIdentityEvaluator.cs:233`)
- **Alcance**: solo código. Sin escenas, arte, `.meta`, `.asset`, `SaveData.cs` ni operaciones de Git.

## 1. Método

1. `grep` de literales de receta (`"(rec|prep)_[A-Za-z0-9_]+"`) en todo `Assets/_Projet/Scripts` y de `rec_[a-z0-9_]+` en todo `Assets/_Projet/Resources` (carpeta por carpeta, incluyendo `.asset`, `.json` y `.md`).
2. Catálogo de referencia: los **119 `RecipeSO`** existentes en `Resources/Recipes` (archivo = `recipeID`, verificado en los casos tocados).
3. Clasificación de cada ID:
   - **Referencia real** (tabla de datos de gameplay, recompensa, misión o comerciante): debe resolver.
   - **Fixtures de prueba/QA** (`rec_test`, `rec_a`, `rec_caldo`, `rec_humita` en mocks de guardado, etc.): son IDs sintéticos deliberados de suites y runners; no se reemplazan (cambiarlos rompería sus pruebas) y se documentan aquí.
   - **Nombre de sprite** pasado a `FindSpriteByName` (p. ej. `rec_pan_amasado_dish`, `prep_roscas`): no es un ID de receta; no se toca.

## 2. Correcciones aplicadas

| Archivo:línea | Antes | Después | Motivo |
|---|---|---|---|
| `Scripts/Narrative/CustomRadioManager.cs:615` | `rec_lentejas_longaniza` | `rec_lentejas_con_longaniza` | Asset real existente (`Resources/Recipes/rec_lentejas_con_longaniza.asset`). |
| `Scripts/Narrative/CustomRadioManager.cs:615` | `rec_costillar_cerdo` | `rec_costillar_de_cerdo` | Asset real existente (`Resources/Recipes/rec_costillar_de_cerdo.asset`). |
| `Scripts/Restaurant/RestaurantIdentityEvaluator.cs:233` | `rec_lentejas_longaniza` | `rec_lentejas_con_longaniza` | Igual al caso anterior. |
| `Scripts/Restaurant/RestaurantIdentityEvaluator.cs:233` | `rec_costillar_cerdo` | `rec_costillar_de_cerdo` | Igual al caso anterior. |
| `Scripts/Restaurant/RestaurantIdentityEvaluator.cs:239` | `rec_papaya_dulce` | `rec_dulce_papaya_elqui` | Equivalente por nombre: el asset existente se llama "Dulce de papaya del Elqui". |
| `Scripts/Core/Editor/AssetDatabasePopulator.cs:1097` | `rec_salmon` (target de `quest_marina_salmon`) | `rec_salmon_grill` | Único plato de salmón del catálogo; el asset ya generado `Resources/Quests/quest_marina_salmon.asset` usa `rec_salmon_grill` (el generador estaba desincronizado). |

## 3. IDs inexistentes sin equivalente (NO modificados, según el brief)

| Archivo:línea | ID | Estado |
|---|---|---|
| `Scripts/Restaurant/RestaurantIdentityEvaluator.cs:235` | `rec_completo_clasico` | No existe. Completos reales: `rec_completo_italiano`, `rec_completo_dinamico`, `rec_completo_completo`; ninguno es un equivalente seguro de "clásico" (aparece solo en un fixture viejo, `ServiceRecoveryPresenterEditModeTests.cs:94`, y en logs UAT antiguos). Se deja para decisión de diseño. |
| `Scripts/Restaurant/RestaurantIdentityEvaluator.cs:235` | `rec_churrasco_clasico` | No existe; solo `rec_churrasco_italiano`. Sin equivalente seguro. |
| `Scripts/Restaurant/RestaurantIdentityEvaluator.cs:237` | `rec_chancho_piedra` | No existe ningún asset de "chancho a la piedra". Sin equivalente. |
| `Scripts/Restaurant/RestaurantIdentityEvaluator.cs:239` | `rec_chupe_locos` | No existe; `rec_chupe_de_jaiba` es otro marisco (jaiba, no locos). Sin equivalente. |
| `Scripts/Restaurant/RestaurantIdentityEvaluator.cs:239` | `rec_pisco_sour_elqui` | No existe como receta; no hay bebida equivalente en el catálogo. |
| `Scripts/Narrative/Chapters/Chapter24_RecetasCompleto.cs:141` | `rec_ensalada_flores_elqui` | No existe. Receta exclusiva del capítulo 24 pendiente de creación (arte/diseño). Sin equivalente. |
| `Scripts/Narrative/Chapters/Chapter24_RecetasCompleto.cs:144` | `rec_mote_huesillos_verano` | No existe (variante de verano). Sin equivalente. |
| `Scripts/Narrative/Chapters/Chapter24_RecetasCompleto.cs:147` | `rec_pastel_choclo_cosecha` | No existe (variante de cosecha). Sin equivalente. |
| `Scripts/Narrative/Chapters/Chapter24_RecetasCompleto.cs:150` | `rec_cazuela_pollo_invierno` | No existe (variante de invierno). Sin equivalente. |

Estos IDs nunca coinciden con un `RecipeSO` cargado, por lo que hoy esas entradas son inertes (no rompen nada), pero tampoco suman a las métricas de identidad ni desbloquean recetas. La decisión de crearlos o retirarlos es de diseño/arte.

## 4. Fixtures de prueba y QA (documentados, no reemplazados)

- Suites EditMode con IDs sintéticos deliberados: `rec_test`, `rec_other`, `rec_a`..`rec_d`, `rec_caldo`, `rec_prueba`, `rec_now`, `rec_hidden`, `rec_exp`, `rec_visible_test`, `rec_cooking_transaction`, `rec_order_a/b`, `rec_priority_*`, etc. Se usan para crear `RecipeSO` en memoria o mocks, no para cargar assets.
- `Scripts/Core/Editor/GameplayEvidenceCaptureRunner.cs:110,121` (runner de evidencias, mock de guardado): `rec_humita` (el asset real cercano es `rec_humitas`) y `rec_arrollado_huaso` (sin asset). Al ser datos de un mock de QA no se tocaron.

## 5. Resources

Se revisaron las 37 subcarpetas de `Assets/_Projet/Resources` más `Recipes`: **todas las referencias a IDs de receta encontradas resuelven** contra los 119 `RecipeSO` existentes (Quests: 17 referencias; RecipeBook: 5; RecipeDiscovery: 4; `Narrative/historias_40_datos.json`: recetas existentes). No aparece `rec_lentejas_longaniza` ni `rec_costillar_cerdo` en `Resources`.

## 6. Prueba EditMode

Archivo nuevo: `Assets/_Projet/Scripts/Core/Editor/RecipeIdReferencesEditModeTests.cs` (registrado en `Assembly-CSharp-Editor.csproj`).

- `RecipeIdsInAuditedFiles_ResolveInResources_OrAreDocumented`: recorre `CustomRadioManager.cs` y `RestaurantIdentityEvaluator.cs`, extrae cada literal `"rec_*"`/`"prep_*"` y exige que exista en `Resources/Recipes` o esté en la lista documentada de no resueltos.
- `KnownUnresolvedIds_AreStillMissing`: si algún ID documentado como inexistente obtiene asset, falla para obligar a limpiar la lista y este informe.
- `LegacyRecipeIds_DoNotAppearAnywhereInScripts`: recorre todos los `.cs` de `Scripts` y falla si reaparece `rec_lentejas_longaniza` o `rec_costillar_cerdo` (excluye el propio archivo de prueba).

Resultado: **`NOT_RUN`** en esta sesión (el brief prohíbe ejecutar Unity).

## 7. Supuestos

- "ID de receta" = literal completo `rec_*`/`prep_*` que puede resolverse con `Resources.Load<RecipeSO>("Recipes/"+id)`; los nombres de sprite y prefijos dinámicos no cuentan.
- `LEGACY_IDS` no existe como tarjeta en `PLAN_LANZAMIENTO_JUGABILIDAD_2026_12.md`: la tarea llega por brief, con origen en el pendiente de `VDC-L3-08`.
- Los IDs sintéticos de suites y runners de QA no son referencias de catálogo y no se reemplazan.
- `rec_papaya_dulce` sí tiene equivalente claro por nombre; los demás no.

## 8. Pendientes

- Compilar y correr la suite EditMode (Claude/dirección).
- Decidir si se crean los 9 assets de receta faltantes (§3) o se retiran de sus tablas.
- `rec_salmon_grill` en el generador de misiones: regenerar/validar `quest_marina_salmon.asset` si se vuelve a correr el populator.
