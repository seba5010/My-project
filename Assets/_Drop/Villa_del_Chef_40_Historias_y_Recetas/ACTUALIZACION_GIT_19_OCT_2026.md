# Actualización del proyecto y módulo narrativo de 40 recetas

**Corte Git actualizado:** `main` `91d471121462fa263889e31c4a6cc24ad090fa3b` (19/10/2026). La primera redacción de las 40 historias utilizó `7325830111d509a66e5badfccd8fa135ececd8fe`. Los **40 RecipeSO seleccionados continúan presentes** en el catálogo de 77 recetas finales.

## Novedades comprobadas en el commit nuevo

- Llegaron `ANALISIS_DISTRIBUCION_PEDIDOS_NARRATIVA_PACIENCIA_20261019.md`, `BACKLOG_MAESTRO_ACTIVO.md`, `DIRECCION_PROYECTO_ACTUAL.md`, planes de delegación y las dos propuestas previas importadas en `Assets/_Drop/`.
- Se corrigió en `CustomerController.cs` la posición de la burbuja del pedido, los nombres del cliente y de la receta, y la prioridad del `finishedDishSprite` sobre el icono genérico. Tiene pruebas focales 2/2 y suite EditMode 22/22 aprobadas **según los informes de las IA**. Sigue pendiente revisión visual Play Mode.
- La auditoría de datos de OpenCode encontró **108 recetas (77 platos `rec_*` + 31 `prep_*`), 130 ingredientes y 33 advertencias, sin errores de datos bloqueantes**. El informe describe 14 imágenes que no alcanzan 64x64, cinco recetas ligadas a estaciones sin `StationSO` y algunos nombres de contenidos duplicados.
- Dirección exige aprobar los cambios por tarjetas, reservar archivos antes de editar y **no hacer commit/push sin aprobación y revisión visual**.

## Qué incluye la actualización del programa

En `IMPORTAR_EN_UNITY/Assets/_Projet/` agregamos un módulo **aditivo, no invasivo**:

1. `Scripts/StoryEpisodes/StoryRecipeCatalog40.cs`: clases de datos, carga de 40 historias JSON, búsqueda por receta y resolución del `RecipeSO` real, sin alterar `CustomerController`, `QuestManager`, `SaveData`, prefabs o escenas.
2. `Resources/Narrative/historias_40_datos.json`: los 40 episodios completos cargables por Unity `JsonUtility`.
3. `Scripts/Core/Editor/StoryRecipeCatalog40Validator.cs`: auditoría desde menú Unity de unicidad de 40 historias, resolución de 40 recetas y disponibilidad de sprites en RecipeSO.
4. `Scripts/Core/Editor/StoryRecipeCatalog40EditModeTests.cs`: dos pruebas para validar 40 entradas y que existan sus recetas, **todavía NO ejecutadas**.

Este módulo aporta un **catálogo consultable por código**, NO activa misiones jugables, ni añade temporizadores, ni concede recompensas. Su integración con `OnCustomerOrdered`, `OnCustomerServed`, el tablero de comandas y persistencia debe ejecutarse cuando se liberen `VDC-ORD` P0 y haya autorización de dirección. Importar en copia/rama de trabajo y probar antes de integrarlo al proyecto principal.

## Enlaces al backlog vigente

- Diseño conversacional/episodios: `VDC-ORD-006-DEL` y `VDC-EXP-006-DEL` (solo dossier)
- Sistema data-driven/selección narrativa: `VDC-ATR-002` y `VDC-ATR-011..013` tras decisión de dirección
- Tablero de pedidos y paciencia: `VDC-ORD-002..016` (no repetir)
- Revisión visual del pedido: `VDC-BUG-CUST-001-VISUAL` sin tocar los archivos reservados

## Observación artística

Se reutilizan **los sprites existentes asignados en RecipeSO**, por `recipe.finishedDishSprite` y, si no existe, `recipe.icon`. No se incluyen PNG porque están en el repositorio privado y el lector textual del conector no pudo extraer esos binarios. No regenerar arte que ya existe; usar el manifiesto `MANIFIESTO_ASSETS_RECETAS_40.json` como guía.
