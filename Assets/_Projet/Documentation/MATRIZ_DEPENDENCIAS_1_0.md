# MATRIZ DE DEPENDENCIAS — VILLA DEL CHEF 1.0

Este documento detalla el grafo de dependencias entre subsistemas, flujos de eventos y orden de inicialización para garantizar una arquitectura limpia y sin acoplamientos circulares.

---

## 1. Grafo de Dependencias entre Subsistemas

```mermaid
graph TD
    SaveManager[SaveManager] --> SaveData[SaveData]
    Bootstrap[RestaurantBootstrap] --> SaveManager
    Bootstrap --> WorldClock[WorldClockManager]
    Bootstrap --> Economy[EconomyManager]
    Bootstrap --> Inventory[InventoryManager]
    Bootstrap --> RecipeMgr[RecipeManager]
    Bootstrap --> CustomerMgr[CustomerManager]
    Bootstrap --> BuildMgr[BuildManager]

    WorldClock --> DayNight[DayNightVisualController]
    WorldClock --> PhoneShop[PhoneShopService]
    WorldClock --> NPCSystem[NPCController / Vendors]

    CustomerMgr --> TableSystem[Table / TableNumberingService]
    CustomerMgr --> Kitchen[CookingManager / Stations]

    Kitchen --> Inventory
    Kitchen --> RecipeMgr
    Kitchen --> Economy

    PhoneUI[PhoneUIController] --> PhoneShop
    PhoneUI --> WorldClock
    PhoneUI --> RecipeMgr

    HUD[HUDController] --> Economy
    HUD --> WorldClock
    HUD --> QuestMgr[QuestManager]
    HUD --> PhoneUI
```

---

## 2. Orden de Inicialización del Runtime (`00_Boot` y `RestaurantBootstrap`)

1. **Fase 0 — Core Singletons y Guardado**:
   - `SaveManager`: Carga de `villadelchef_save.json`, migración de esquema si procede y normalización de colecciones.
   - `WorldClockManager`: Inicialización del minutero global (0 a 1439) y día de calendario.
2. **Fase 1 — Economía y Catálogo**:
   - `EconomyManager`: Sincronización de saldos de monedas y reputación.
   - `InventoryManager`: Carga de stock de despensa, ingredientes crudos y procesados.
   - `RecipeManager`: Desbloqueo de recetas conocidas y maestría culinaria.
3. **Fase 2 — Grilla y Espacio Físico**:
   - `GridManager`: Inicialización de celdas transitables, muros y áreas de trabajo.
   - `BuildManager` / `TableNumberingService`: Colocación de muebles guardados y asignación de identificadores de mesa (`Mesa #1`, `Mesa #2`, etc.).
4. **Fase 3 — Ciclo del Servicio y Clientes**:
   - `CookingManager`: Restablecimiento de temporizadores de estaciones activas.
   - `WorkerManager`: Asignación del helper seleccionado (si existe contrato).
   - `CustomerManager`: Apertura de puertas y cálculo de tasas de aparición según reputación.
5. **Fase 4 — Interfaces y Presentación (UI)**:
   - `HUDController`: Vinculación a eventos de monedas, reloj y órdenes activas.
   - `PhoneUIController`: Vinculación a catálogo de pedidos y chat vecinal.
   - `DayNightVisualController`: Aplicación del tinte ambiental e iluminación cálida de interiores y faroles.

---

## 3. Matriz de Eventos Estáticos (`GameEvents.cs`)

| Evento | Emisor Principal | Receptores Clave |
| :--- | :--- | :--- |
| `OnGoldChanged(int newGold)` | `EconomyManager` | `HUDController`, `PhoneUIController`, `VendorUI`, `SaveManager` |
| `OnDishPrepared(DishInstance dish)` | `CookingStation` | `WorkerController`, `DeliveryCounter`, `OrderBoard`, `QuestManager` |
| `OnDishDelivered(DishInstance dish)` | `CustomerController` / `WorkerController` | `CustomerController`, `EconomyManager`, `QuestManager` |
| `OnCustomerServed(CustomerController customer)` | `CustomerController` | `ProgressionManager`, `SaveManager`, `QuestManager` |
| `OnGameTimeChanged(int minutes, int day)` | `WorldClockManager` | `DayNightVisualController`, `PhoneUIController`, `TimedLightProp`, `VendorBuilding` |
| `OnOrderPlaced(CustomerController customer, RecipeSO recipe)` | `TableNumberingService` | `TableOrderNotesUI`, `OrderBoardInitializer`, `WorkerController` |
