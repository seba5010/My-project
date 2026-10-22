# MATRIZ DE REQUISITOS GDD — VILLA DEL CHEF 1.0

Este documento mapea los pilares de diseño del GDD oficial con los subsistemas implementados en el repositorio, su autoridad técnica, estado de cobertura y pruebas asociadas.

---

## Matriz de Cobertura por Área

| # | Área del Sistema | Requisito GDD | Autoridad / Scripts Principales | Estado | Cobertura de Pruebas |
|---|---|---|---|---|---|
| **01** | **Integración General & Boot** | Inicialización limpia desde Boot, carga fluida y desacople por eventos | `RestaurantBootstrap.cs`, `GameEvents.cs`, `GameManager.cs` | **Completo (G0)** | Pruebas de arranque y eventos en EditMode |
| **02** | **Compilación & Dependencias** | 0 errores de compilación, sin DLLs externas incompatibles con Android | `Assembly-CSharp.csproj`, `PlayerSettings` | **Completo (G0)** | `dotnet build` limpio, 0 warnings |
| **03** | **Cocina y Recetas** | Preparación por etapas, estaciones funcionales (horno, parrilla, cafetera, mesón) | `CookingManager.cs`, `CookingStation.cs`, `CookStationUI.cs` | **Completo (G1)** | `CookingStationTests.cs`, `KitchenUIAddonEditModeTests.cs` |
| **04** | **Estados de Alimentos** | Transformaciones culinarias coherentes (entero → lavado → picado → cocinado) | `FoodIngredientDatabase.cs`, `IngredientSO.cs`, `FoodPreparationPipeline.cs` | **Completo (G1)** | `FoodPreservationTests.cs`, tests de estados |
| **05** | **Clientes y Pedidos** | Comensales con llegada, asignación de mesa, comanda, servicio, consumo y cobro | `CustomerController.cs`, `CustomerManager.cs`, `TableNumberingService.cs` | **Completo (G1)** | `TableOrderTakingEditModeTests.cs`, `CustomerPartyTests.cs` |
| **06** | **Paciencia y Servicio** | Paciencia compatible con tiempo de cocina, propinas contextuales en pesos | `CustomerSO.cs`, `CustomerController.cs`, `TableOrderNotesUI.cs` | **Completo (G1)** | Pruebas de tolerancia y comanda |
| **07** | **Guardado y Persistencia** | Persistencia integral JSON de inventario, layout, monedas, quests, relaciones | `SaveManager.cs`, `SaveData.cs` | **G0 Fix (P0)** | `SaveManagerTests.cs` + nueva prueba de diccionarios |
| **08** | **Tiempo y Calendario** | Ciclo de 24 horas sincronizado con minutos del juego, eventos y turnos | `WorldClockManager.cs`, `DayNightVisualController.cs` | **Completo (G2)** | `WorldClockManagerTests.cs`, `DayNightCycleTests.cs` |
| **09** | **Iluminación 2D URP** | Luces ambientales, ventanas nocturnas cálidas, chimeneas, faroles de calle | `TimedLightProp.cs`, `WindowLightController.cs`, `URP 2D Lights` | **Completo (G2)** | `LightingWindowTests.cs`, `DayNightVisualQARunner.cs` |
| **10** | **NPCs y Navegación** | Comerciantes locales, rutinas de feria, diálogo y salida coherente | `NPCController.cs`, `VendorBuilding.cs`, `GridPathfinder.cs` | **Completo (G2)** | `NPCInteractionTests.cs`, `QuestAndDialogueEditModeTests.cs` |
| **11** | **Sprites y Animaciones** | Pixel Art PPU 16, Point Filter, 4 direcciones, alineación de pies, QA visual | `CharacterVisualController.cs`, `PixelArtAssetPostprocessor.cs` | **Completo (G2)** | Tiras de QA visual `qa_strip_*` |
| **12** | **Narrativa de Vicuña** | Capítulos de historia de Vicuña (CH01-CH24), diálogos con tono local sobrio | `CampaignManager.cs`, `StoryEpisodeService.cs`, `NPCConversationDialogueUI.cs`| **Completo (G2)** | `NarrativeDialogueTests.cs`, `StoryEpisodeTests.cs` |
| **13** | **Misiones y Encargos** | Sistema de arcos de comerciantes, misiones secundarias, recompensas claras | `QuestManager.cs`, `QuestSO.cs`, `QuestHUDTrackerUI.cs` | **Completo (G2)** | `QuestAndDialogueEditModeTests.cs` |
| **14** | **Libro de Recetas** | Catálogo físico y digital unificado, progreso de maestría culinaria | `RecipeBookUI.cs`, `RecipeManager.cs`, `RecipeSO.cs` | **Completo (G2)** | `RecipeMasteryTests.cs` |
| **15** | **Teléfono Inteligente** | Reloj sincronizado, Tienda con carrito multilínea, Chat vecinal, Radio | `PhoneUIController.cs`, `PhoneShopService.cs`, `RadioLocalService.cs` | **Completo (G2)** | `PhoneShopAndHUDRefinementEditModeTests.cs` |
| **16** | **Economía & Balance** | Precios en pesos chilenos, margen de ganancia sostenible, sin dinero infinito | `EconomyManager.cs`, `CurrencyType.cs`, `VendorUI.cs` | **Completo (G1)** | `EconomyManagerTests.cs` |
| **17** | **Construcción y Muebles** | Modo grilla 2.5D, colocación, rotación, almacenamiento y venta de mobiliario | `BuildManager.cs`, `GridManager.cs`, `FurnitureSO.cs` | **Completo (G2)** | `GridManagerTests.cs`, `MueblesAlmacenarVenderTests.cs` |

---

## Estado General de Cobertura
- 16 de 17 áreas se encuentran implementadas y validadas con suites automáticas.
- El área 07 (`Guardado y Persistencia`) cuenta con funcionalidad activa pero requiere la corrección de serialización de diccionarios en `SaveData.cs` para garantizar el cierre definitivo de G0.
