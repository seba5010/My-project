# 02 — Matriz y Grafo de Dependencias: Villa del Chef 1.0

**Fecha**: 24 de Octubre de 2026  
**Línea Base HEAD**: `8e5dd7ff46d29bca17b0143a8b6cd72ecfc3a7f3`  

---

## 1. Grafo de Comunicación entre Servicios

```mermaid
graph TD
    %% Core & Bootstrap
    Boot[00_Boot / BootManager] --> MainMenu[01_MainMenu]
    MainMenu --> Restaurant[02_Restaurant / RestaurantBootstrap]
    Restaurant --> GM[GameManager]
    Restaurant --> GE[GameEvents]
    Restaurant --> SM[SaveManager]

    %% Time & Environment
    WCM[WorldClockManager] --> DayNight[DayNightVisualController]
    WCM --> Stalls[Comerciantes / Stalls]
    WCM --> Phone[PhoneUIController]
    WCM --> CustMgr[CustomerManager]

    %% Service Loop
    CustMgr --> Cust[CustomerController]
    Cust --> Table[Table / Chair]
    Table --> OrderBoard[OrderBoardService]
    OrderBoard --> Kitchen[CookingStation / ApplianceWorkstation]
    Kitchen --> Inv[InventoryManager]
    Kitchen --> RecMgr[RecipeManager]
    Kitchen --> Counter[DeliveryCounter]
    Counter --> Cust
    Cust --> Eco[EconomyManager]
    Cust --> Prog[ProgressionManager]

    %% Persistence
    SM --> SaveData[SaveData / SaveData_Serialization]
    SaveData --> IDProf[RestaurantIdentityEvaluator]
    SaveData --> Inv
    SaveData --> Eco
    SaveData --> WCM
    SaveData --> Quests[QuestManager]

    %% Miracles Integration
    Miracles[MiracleManager] -.->|cookspeed| Kitchen
    Miracles -.->|gold| Eco
    Miracles -.->|xp| Prog
    Miracles -.->|ingredientcost| PhoneShop[PhoneShopService]
```

---

## 2. Autoridades Únicas por Dominio

| Dominio | Autoridad Única | Responsabilidad Primaria | Consumidores / Dependientes |
| :--- | :--- | :--- | :--- |
| **Tiempo de Juego** | `WorldClockManager` | Hora, minutos, días, estaciones y velocidad de reloj. | Iluminación, Comercios, Teléfono, Misiones, Clientes. |
| **Economía (Dinero)** | `EconomyManager` | Fondos (`coins`), transacciones atómicas, validación de saldos. | Compras del Teléfono, Mercado, Propinas, Construcción. |
| **Stock de Despensa** | `InventoryManager` | Conteo de ingredientes, deducciones y adiciones. | Cocina, Cosecha, Teléfono, Mercado, Almacén Frío. |
| **Persistencia en Disco** | `SaveManager` | Escritura atómica JSON, backups `.bak`, migración de esquema. | Todos los sistemas con estado persistente. |
| **Recetas y Maestría** | `RecipeManager` & `RecipeMasteryManager` | Definición de recetas, tiempos, estrellas de maestría. | Estaciones de cocina, Libro de recetas, Menú de clientes. |
| **Identidad Restaurante**| `RestaurantIdentityEvaluator` | Evaluación de estilo gastronómico al cierre de turno. | SaveData, Título narrativo, decoraciones desbloqueables. |
| **Milagros del Chef** | `MiracleManager` | Duración, recargas y multiplicadores activos. | Estaciones, Finanzas, Progresión, Tienda del teléfono. |

---

## 3. Puntos de Contacto Críticos y Mitigación de Acoplamiento

1. **Desacoplamiento vía `GameEvents.cs`**:
   - `OnGoldChanged(int newGold)`: Notifica al HUD y al teléfono sin acoplar `EconomyManager` con las clases de UI.
   - `OnDishPrepared(DishInstance dish)`: Notifica la finalización de preparación a `DeliveryCounter` y trabajadores.
   - `OnCustomerServed(CustomerController customer)`: Emite estadísticas hacia `RestaurantIdentityEvaluator` y `ProgressionManager`.
2. **Ciclo de Cierre de Turno**:
   - `RestaurantOperatingManager.OnOperatingPhaseChanged`: Transiciona de `Open` a `Closing`.
   - Dispara evaluación en `RestaurantIdentityEvaluator` una sola vez por jornada.
   - Solicita guardado atómico en `SaveManager.MarkDirty()`.
3. **Desambiguación de Servicios Homónimos**:
   - `VillaDelChef.Phone.CustomRadioManager`: Reproductor de pistas locales MP3/WAV para el teléfono.
   - `VillaDelChef.Narrative.CustomRadioManager`: Servicio narrativo de titulares informativos de Radio Elqui.
