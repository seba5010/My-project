# 01 — Inventario de Sistemas: Villa del Chef 1.0

**Fecha**: 24 de Octubre de 2026  
**Línea Base HEAD**: `8e5dd7ff46d29bca17b0143a8b6cd72ecfc3a7f3`  

---

## 1. Arquitectura y Núcleo (Core)
- **`RestaurantBootstrap.cs`**: Orquestador principal de inicialización en escena `02_Restaurant`. Instancia managers persistentes si faltan, conecta UI con servicios y valida referencias.
- **`GameManager.cs`**: Singleton persistente de control de estado global del juego (pausa, flujo entre escenas, control de ciclo de vida).
- **`BootManager.cs`**: Controlador de arranque en escena `00_Boot`. Carga inicial de recursos y redirección a `01_MainMenu`.
- **`GameEvents.cs`**: Bus de eventos estáticos C# desacoplado para finanzas (`OnGoldChanged`), cocina (`OnDishPrepared`), clientes (`OnCustomerServed`), progresión (`OnLevelUp`), etc.
- **`ObjectPoolManager.cs`**: Sistema de pooling de objetos para comensales, textos flotantes y partículas.

## 2. Persistencia y Guardado (Save System)
- **`SaveManager.cs`**: Autoridad atómica de guardado y carga en disco (`SaveData.json`). Maneja rotación de backups (`.bak`), migración de versiones (v1 a v15) y salvaguarda transaccional.
- **`SaveData.cs`**: Estructura de datos canónica serializable con estado completo de progreso, inventario, muebles, misiones y reloj.
- **`SaveData_Serialization.cs`**: Implementación de `ISerializationCallbackReceiver` para la serialización de diccionarios en JSON compatible con Unity (`merchantRelationships`, `storyEpisodes`, `regularCustomers`, etc.).
- **`RestaurantIdentityEvaluator.cs`**: Evaluador de identidad y memoria del restaurante al cierre de turno. Registra `IdentityProfile` con métricas y estilo culinario dominante.

## 3. Cocina y Producción Culinaria (Cooking System)
- **`CookingStation.cs`**: Controlador de estaciones de cocción (cocinas, hornos, parrillas, freidoras). Maneja tiempos, estados de cocción, riesgo de quemado y recolección.
- **`ApplianceWorkstation.cs`**: Estaciones de procesamiento secundario y electrodomésticos (microondas, licuadora, molino).
- **`DishInstance.cs`**: Representación en memoria de un plato en preparación o servido, con temperatura, aderezos y calidad.
- **`CookingRules.cs`**: Reglas de combinación de ingredientes y transiciones culinarias.
- **`RecipeManager.cs`**: Catálogo central de recetas cargadas desde `Resources/Recipes`.
- **`RecipeMasteryManager.cs`**: Sistema de maestría de recetas (1 a 3 estrellas) con bonificaciones de preparación.
- **`DeliveryCounter.cs`**: Mostrador de despacho y entrega de platos terminados hacia el comedor.

## 4. Servicio de Restaurante y Clientes (Restaurant & Service)
- **`CustomerManager.cs`**: Generador y controlador de ritmo de comensales. Controla límites simultáneos, entrada y salida.
- **`CustomerController.cs`**: Máquina de estados de clientes individuales (Llegada → Sentarse → Pedir → Esperar → Comer → Pagar → Salir).
- **`CustomerPartyController.cs`**: Manejo de grupos y familias de comensales en mesas compartidas.
- **`Table.cs` & `Chair.cs`**: Lógica de ocupación, comensales sentados, comandas activas y estado de mesa.
- **`OrderBoardService.cs` & `TableOrderNotesUI.cs`**: Servicio y visualización de comandas activas, paciencia y estado de entrega.
- **`WorkerController.cs` & `WorkerProductionPlanner.cs`**: IA de trabajadores y ayudantes de cocina para apoyo en preparación y servicio.

## 5. Economía, Inventario y Transacciones (Economy System)
- **`EconomyManager.cs`**: Gestión de fondos en pesos chilenos (`coins`), balance de ingresos y cobros seguros.
- **`InventoryManager.cs`**: Control de stock de ingredientes crudos y procesados en despensa y almacén frío.
- **`PhoneShopService.cs` & `PhoneCartService.cs`**: Comercio digital en el smartphone con carrito multilínea y modalidades de entrega directa o buzón.
- **`MarketUI.cs`**: Interfaz de compra presencial en puestos de comerciantes de la villa.
- **`QuestManager.cs`**: Asignación, seguimiento y cobro transaccional único de recompensas de misiones.

## 6. Tiempo, Mundo e Iluminación (World & Lighting)
- **`WorldClockManager.cs`**: Reloj maestro unificado (minutos de juego, horas, días y estaciones). Controla la apertura/cierre de comercios y sincronización horaria.
- **`DayNightVisualController.cs` & `NightVariantController.cs`**: Ciclo ambiental 2D que transforma cielo y fondos sin opacar la interfaz ni las estaciones de cocina.
- **`StreetLampController.cs` & `WindowLightController.cs`**: Alumbrado público y luces de ventanas residenciales/comerciales sincronizadas por horario.

## 7. Construcción y Mobiliario (Building System)
- **`BuildManager.cs`**: Modo construcción y colocación de mobiliario con validación de ocupación.
- **`GridManager.cs` & `GridObject.cs`**: Cuadrícula espacial y colisiones de casillas.
- **`KitchenLayoutPlan.cs`**: Plano canónico de distribución de cocina 16x6 delimitado por zonas funcionales.

## 8. Smartphone y Aplicaciones (Phone System)
- **`PhoneUIController.cs`**: Controlador principal de la interfaz del teléfono inteligente contemporáneo.
- **Módulos de App**: `Missions`, `RecipeBook`, `BookMockup`, `Shop`, `Messages`, `Radio`.
- **`VillaDelChef.Phone.CustomRadioManager`**: Reproductor de pistas musicales locales offline.

## 9. Narrativa y Campaña (Story System)
- **`CampaignContract.cs` & `ChaptersInitializer.cs`**: Definición de la campaña canónica aprobada para la versión 1.0.
- **`StoryEpisodeService.cs` & `StoryProgressTracker.cs`**: Servicio de episodios narrativos y persistencia de eventos históricos de Vicuña.
- **`NarrativeBubbleUI.cs` & `StoryCampaignUI.cs`**: Presentación de diálogos contextuales y seguimiento de historia.

## 10. Progresión y Milagros (Progression System)
- **`ProgressionManager.cs`**: Sistema de nivel del restaurante, experiencia acumulada y desbloqueos.
- **`SeasonManager.cs`**: Estaciones del año en el Valle del Elqui y variaciones de temporada.
- **`MiracleManager.cs`**: Sistema de Milagros del Chef con puntos de milagro, recargas y multiplicadores.

## 11. Agricultura y Comercios (Farming & Merchants)
- **`FarmingManager.cs` & `CropPlot.cs`**: Parcelas de cultivo de huerta, crecimiento de hortalizas y cosecha hacia inventario.
- **`VendorController.cs`, `VendorBuilding.cs`, `MerchantStall.cs`**: Puestos de mercado y tiendas tradicionales de Vicuña con stock dinámico.

## 12. Audio y Ambientación (Audio System)
- **`AudioManager.cs`**: Mezclador y reproductor de música ambiente cozy y efectos sonoros gastronómicos sin dependencias externas bloqueantes.
