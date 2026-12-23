# Villa del Chef · Plan de tres cambios pequeños

Propuesta sin aplicar, 22 de diciembre de 2026. Las líneas corresponden a los archivos actuales y se cuentan desde 1. Sustituir cada bloque «Antes» por «Después». Solo se hizo revisión estática. Unity y las pruebas quedan a cargo de Claude.

## A. Desplazamiento y recorte del catálogo de Construir

Hallazgo 6 de `FIX_UI_ICONOS2.md:13,36` y `AUDIT_UI_PLACEHOLDERS.md:60-68`. El generador en `Assets/_Projet/Scripts/Core/Editor/RestaurantSceneSetupEditor.cs:1260-1285` crea `CatalogContainer` directamente bajo `BuildPanel`. Sin un contenedor intermedio, `UIScrollHelper.cs:46-72` instalaría el recorte en el panel completo. Las pestañas llegan hasta el ancla Y 1,12 (`BuildUI.cs:127-135`) y las tarjetas podrían invadir los botones.

### `Assets/_Projet/Scripts/UI/BuildUI.cs:258-260`

Antes

```csharp
            if (itemsContainer == null) return;

            foreach (Transform child in itemsContainer)
```

Después

```csharp
            if (itemsContainer == null) return;

            if (itemsContainer is RectTransform content && content.parent != null)
            {
                if (panelRoot != null && content.parent == panelRoot.transform)
                {
                    var viewport = new GameObject("CatalogViewport", typeof(RectTransform),
                        typeof(Image), typeof(RectMask2D), typeof(ScrollRect))
                        .GetComponent<RectTransform>();
                    viewport.SetParent(content.parent, false);
                    viewport.SetSiblingIndex(content.GetSiblingIndex());
                    viewport.anchorMin = new Vector2(0f, 0.08f);
                    viewport.anchorMax = new Vector2(1f, 0.88f);
                    viewport.offsetMin = new Vector2(145f, 0f);
                    viewport.offsetMax = new Vector2(-145f, 0f);
                    viewport.GetComponent<Image>().color = Color.clear;
                    viewport.GetComponent<ScrollRect>().viewport = viewport;
                    content.SetParent(viewport, false);
                    content.sizeDelta = Vector2.zero;
                }

                if (content.TryGetComponent<GridLayoutGroup>(out var grid))
                    grid.constraint = GridLayoutGroup.Constraint.Flexible;
                UIScrollHelper.EnsureScrollRectSetup(content, isGrid: true, columns: 0);
                if (content.parent.TryGetComponent<ScrollRect>(out var scroll))
                    scroll.StopMovement();
                content.anchoredPosition = Vector2.zero;
            }

            foreach (Transform child in itemsContainer)
```

El nuevo padre se crea una vez. La limpieza sigue afectando solo a las tarjetas. El helper configura el ajuste de altura, el desplazamiento vertical y la recepción de gestos. El filtro vuelve arriba sin arrastrar la inercia anterior. El caso sin padre de la prueba de edición conserva las tarjetas como hijos directos.

**Decisión de diseño.** Reservar 145 px por lado (25 de margen + 110 de botón + 10 libres) y terminar bajo las pestañas deja 136 px de alto en el panel de 170. Cuatro columnas fijas requieren 565 px útiles (4 × 130 + 3 × 15). Propongo columnas flexibles para que las tarjetas sigan accesibles con menos ancho y se redistribuyan al redimensionar. Con `columns: 0`, el helper conserva esa configuración (`Assets/_Projet/Scripts/UI/UIScrollHelper.cs:31-42`). Verificar un ancho de panel de al menos 420 unidades de Canvas para que quepa una tarjeta completa.

## B. Nombres visibles de papaya y descripción del generador

### `Assets/_Projet/Scripts/Core/Editor/Lote05FoodCatalogSetup.cs:46`

Antes

```csharp
            MakeIngredient("ing_papaya_entera", "Papaya fresca del valle", IngredientCategory.Comprable, PreparationStage.EnteroCrudo, 32, 4, 900, fresh);
```

Después

```csharp
            MakeIngredient("ing_papaya_entera", "Papaya fresca", IngredientCategory.Comprable, PreparationStage.EnteroCrudo, 32, 4, 900, fresh);
```

### `Assets/_Projet/Resources/Ingredients/ing_papaya_entera.asset:16`

Antes

```yaml
  ingredientName: Papaya fresca del valle
```

Después

```yaml
  ingredientName: Papaya fresca
```

### `Assets/_Projet/Scripts/Core/Editor/Lote05FoodCatalogSetup.cs:81-82`

Antes

```csharp
            MakeRecipe("rec_dulce_papaya_elqui", "Dulce de papaya del Elqui", StationType.Cocina, RecipeCategory.Postre,
                5, 9, 180, 28, "Postre de papaya en almíbar y limón. Receta de experimentación por nivel.", null, 1,
```

Después

```csharp
            MakeRecipe("rec_dulce_papaya_elqui", "Dulce de Papaya", StationType.Cocina, RecipeCategory.Postre,
                5, 9, 180, 28, "Postre de papaya en almíbar con un toque de limón, dulce y fresco.", null, 1,
```

### `Assets/_Projet/Resources/Recipes/rec_dulce_papaya_elqui.asset:16`

Antes

```yaml
  recipeName: Dulce de Papaya del Elqui
```

Después

```yaml
  recipeName: Dulce de Papaya
```

Se conserva la descripción de la receta en la línea 44 y se copia al generador para evitar que reaparezca el texto de desarrollo. Mantener los IDs, `m_Name`, rutas, referencias y equivalencia de icono de la línea 156. Aplicar los dos cambios YAML directamente sin regenerar el lote.

**Fuera de los archivos solicitados.** `Assets/_Projet/Scripts/Progression/ReputationMilestones.cs:85` conserva «la receta Dulce de papaya del Elqui» en la recompensa de cinco estrellas. Ese aviso seguirá mostrando el nombre anterior. Para unificarlo en otra pasada, el literal correspondiente sería «la receta Dulce de Papaya».

## C. Siembra inicial silenciosa

### `Assets/_Projet/Scripts/Core/RestaurantBootstrap.cs:1954` · `SpawnCropPlot`

Antes

```csharp
                    plot.Plant(initialCrop);
```

Después

```csharp
                    plot.RestoreState(initialCrop, System.DateTimeOffset.UtcNow.ToUnixTimeSeconds());
```

Solo cambia la creación procedural de respaldo con tutorial completado. Para probarla hay que cubrir esa ruta, ya que las líneas 1229-1236 registran las entidades existentes y retornan antes de las llamadas a `SpawnCropPlot` de 1261-1263. La hora actual inicia el crecimiento sin fertilizante. Se conserva la fecha retroactiva del tutorial pendiente (línea 1950), la parcela sin cultivo y el registro posterior (1958-1959).

`Assets/_Projet/Scripts/Farming/CropPlot.cs:186-218` confirma que `RestoreState` actualiza el estado y la imagen sin sonido, animación de pulsación ni evento `OnCropPlanted`. Esto también evita guardar una siembra ficticia antes de registrar la parcela. Los suscriptores son `Save/SaveManager.cs:231` y `Managers/FarmingManager.cs:46,53` bajo `Assets/_Projet/Scripts/`. El registro sigue llamando a `RestorePlotFromSave` (`FarmingManager.cs:103-120`). La siembra manual mantiene `Plant` y su sonido.

## Pruebas y comprobaciones

Búsquedas con ripgrep desde la raíz del proyecto, reproducibles en PowerShell.

```powershell
rg -n -i 'BuildUI|PopulateCatalog|CatalogContainer|UIScrollHelper|RectMask2D' Assets/_Projet/Scripts/Core/Editor -g '*.cs'
rg -n -i 'papaya|ReputationMilestones' Assets/_Projet/Scripts/Core/Editor -g '*.cs'
rg -n -i 'CropPlot|initialCrop|SpawnCropPlot|OnCropPlanted|TriggerCropPlanted|Plant\(|RestoreState\(|touch_pop|PlayTouchFeedback' Assets/_Projet/Scripts/Core/Editor -g '*.cs'
```

| Área | Evidencia en `Assets/_Projet/Scripts/Core/Editor/` | Verificación pendiente tras aplicar |
|---|---|---|
| Construir | `BuildSystemEditModeTests.cs:238-250` comprueba etiquetas de al menos 14 pt en hijos directos. `HUDFixEditModeTests.cs:45-55` revisa fuentes. `AllInterfacesVerificationTest.cs:33-46` comprueba el catálogo. `StoryCampaignUIEditModeTests.cs:714-719` verifica la existencia del helper. | Abrir Todos, recorrer hasta la última fila con rueda y arrastre, cambiar de filtro y reabrir. Comprobar un solo viewport con máscara, primera fila visible, pestañas completas, ROTAR y LISTO pulsables, sin arrastre de cámara. Repetir con menos de 565 px útiles. |
| Papaya | `Lote05FoodCatalogTests.cs:13-42` comprueba descubrimiento a nivel 5, icono, requisitos y salidas por ID. `ReputationMilestonesEditModeTests.cs:272-280` comprueba otro aviso. No se encontraron aserciones con los nombres anteriores. | Revisar «Papaya fresca» en inventario y «Dulce de Papaya» en recetario. Contrastar la descripción con la línea 44 y conservar el ID con sufijo. |
| Huerto | `HarvestBridgeEditModeTests.cs:56-64` prueba la cosecha. `SceneSplitR1EditModeTests.cs:390-412` comprueba las seis parcelas y su ubicación. No se encontró una prueba directa de sonido o evento en `SpawnCropPlot`. | Sin estado previo de parcela, comprobar tutorial pendiente → madura, completado → creciendo, cultivo nulo → vacía. Verificar silencio y cero eventos de siembra al inicializar, restauración con partida guardada y un único sonido y evento al sembrar manualmente. |

La revisión estática no identifica expectativas que requieran edición. El recorte, los gestos y el audio siguen pendientes de validación en ejecución.
