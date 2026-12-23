# Villa del Chef · Recursos y precios narrativos

Auditoría estática del 20 de diciembre de 2026. Sin ejecutar Unity ni generar un build. Los pesos son bytes de archivos fuente en disco. El tamaño empaquetado y las cargas efectivas en ejecución quedan sin medir.

## A. Inventario completo bajo Assets

La búsqueda recursiva con `Get-ChildItem Assets -Directory -Recurse -Force -Filter Resources` encontró cinco carpetas. Se separan los archivos de contenido de los metadatos internos. El archivo hermano `Resources.meta` queda fuera del peso.

| Carpeta | Contenido | Bytes de contenido | Archivos .meta internos |
|---|---:|---:|---:|
| `Assets/Resources` | 1 | 29 | 1 |
| `Assets/VillaDelChef/UIEnhancement/Resources` | 19 | 39 925 | 25 |
| `Assets/_Drop/Villa_del_Chef_V8_extracted/Villa_del_Chef_V8_Conversaciones_Vivas/04_UNITY/Assets/_Projet/Resources` | 0 | 0 | 2 |
| `Assets/_Projet/Resources` | 1 740 | 23 647 033 | 1 830 |
| `Assets/_Projet/Documentation/PlanLanzamiento/Arte/_Respaldo_PlazaV2_variantes_agy/Resources` | 18 | 379 201 | 18 |

**Cero colisiones** entre las 1 778 claves. Se comparó la ruta relativa a cada raíz Resources sin extensión, con separadores normalizados e ignorando mayúsculas. Para las cuatro raíces adicionales se buscaron los GUID de archivos y carpetas, incluida cada raíz, como texto hexadecimal en 24 escenas, 11 prefabs y 712 archivos .asset de Assets.

### Respaldo de Plaza V2

Los 18 PNG son variantes dawn, sunset y night de las bancas mistral NE, NO, SE y SO, la jardinera y la ronda. Con los 18 .meta suman 36 archivos y 458 665 bytes. **Sin referencias por GUID ni cargas identificadas en C#**. Los PNG están directamente en la raíz. Las búsquedas dinámicas de `Environment/NightVariantController.cs:52-66` y `Environment/DayNightVisualController.cs:281-295` anteponen subcarpetas como Construction, Decorations o Exterior. Esas rutas no resuelven estas claves. No se encontró una carga global con ruta vacía. La ubicación en Resources permite su inclusión aunque no haya consumidores identificados.

### Conversaciones V8 en _Drop

Solo existen los metadatos de NarrativeV8 y Profiles, **2 archivos y 344 bytes**. No hay perfiles que empaquetar desde esta copia, claves que puedan colisionar ni referencias a sus GUID. El código sí solicita `NarrativeV8/Profiles/<id>` en `Narrative/V8/V8ConversationBank.cs:216` y `Economy/MusicTasteTipPolicy.cs:81`. Los 23 JSON disponibles están en `Assets/_Projet/Resources/NarrativeV8/Profiles`. El ejemplo de _Drop en `04_UNITY/V8ConversationBank.cs:187` usa la misma ruta lógica.

### Otras dos raíces externas

- **Assets/Resources** contiene BillingMode.json. Unity Purchasing lo carga como TextAsset en `Runtime/Purchasing/Stores/Helpers/SelectedAndroidStoreHelper.cs:8,32` del paquete com.unity.purchasing. Sin referencias por GUID en los archivos examinados.
- **UIEnhancement** contiene 14 PNG y 5 temas. `Assets/VillaDelChef/UIEnhancement/Scripts/StationThemeLookup.cs:11,49,51` carga temas, fondos e iconos. `UI/VendorUI.cs:114,1025,1126` carga elementos de panel. Los cinco Theme_*.asset referencian por GUID sus respectivos fondos e iconos, diez vínculos internos en total. Sin coincidencias en escenas ni prefabs.

## B. Precio narrativo y cobro

**El juego deserializa sell_price_in_game, pero ningún código C# examinado consulta su valor para calcular el cobro.** Al cruzar las 40 historias de `Narrative/historias_40_datos.json` por recipe_id con `Resources/Recipes/<recipe_id>.asset`, 39 precios difieren. Solo coincide `rec_completo_italiano` con 140.

Las rutas de scripts siguientes son relativas a `Assets/_Projet/Scripts`. La búsqueda en Assets y Packages encontró solo dos menciones del identificador en C#, ambas declaraciones.

| Campo declarado | Deserialización con JsonUtility.FromJson |
|---|---|
| `StoryEpisodes/StoryEpisodeDefinitions.cs:124` | `Core/StoryEpisodeLoader.cs:51` y `StoryEpisodes/StoryEpisodeService.cs:139` |
| `StoryEpisodes/StoryRecipeCatalog40.cs:41` | `StoryEpisodes/StoryRecipeCatalog40.cs:108` |

El catálogo obtiene la receta por recipe_id en `StoryEpisodes/StoryRecipeCatalog40.cs:165`. Antes de la primera escena, `Economy/ChileEconomyPrices.cs:407-408` llama a ApplyToLoadedResources. En la línea 347 asigna GetDishPrice(recipe) a sellPrice para recetas sin outputIngredient. Por eso el precio en memoria puede diferir del valor guardado en el .asset.

En `Customers/CustomerController.cs:1580-1599` el pago base sale de orderedDish.sellPrice, con 15 si falta el plato. La propina se calcula aparte. Las 39 discrepancias del JSON no alteran ese pago ni la propina.
