# ARQUITECTURA TÉCNICA Y ORDEN DEL JUEGO — VILLA DEL CHEF

> **Documento Oficial de Arquitectura del Software, Pipeline de Datos y Flujo de Escenas**  
> **Repositorio**: `sebastian123431/villa-del-chef`  
> **Versión**: 1.0 (Octubre 2026)  
> **Motor**: Unity 2022.3+ / 6000.x (2D Top-Down / Isométrico 3/4)

---

## 1. Mapa y Pipeline de Assets Visuales (Imágenes)

Todo el arte gráfico reside estrictamente dentro de `Assets/_Projet/Art/`.  
**Contrato Canónico Obligatorio**:
- `TextureType = Sprite (2D and UI)`
- `SpriteMode = Single` o `Multiple`
- `Pixels Per Unit (PPU) = 16` (Calles, Muros, Suelos, Platos, NPCs Especialistas) o `32` (Mesas HD y Sillas)
- `Filter Mode = Point (no filter)`
- `Compression = None` (Sin compresión de artefactos)

### Estructura de Directorios Visuales:

```text
Assets/_Projet/Art/
├── Characters/
│   ├── Friends/            # 18 personajes sociales (spritesheets 4x16 de 64 frames: caminar, reposo, cocina)
│   └── Specialists/        # 7 NPCs comerciantes estilo Chibi (Diego Serena, Don Juan, Doña Rosa, etc.)
├── Construction/
│   ├── Floors/             # 7 tipos de baldosas y parquet modulares (A su pinta)
│   ├── Walls/              # 6 estilos de muros con molduras y zócalos
│   └── Doors/              # Puertas dobles de vaivén con animación abierta/cerrada
├── Environment/
│   ├── Decorations/        # Hitos de Vicuña: Torre Bauer (64x128), Schinus molle HD (64x96), faroles
│   └── Tiles/              # Adoquines de río, calzadas 2026, veredas podotáctiles universales
├── Food/
│   ├── Ingredients/        # Ingredientes crudos de mercado (azúcar, harina, palta, carne, choclo)
│   ├── Stages/             # Las 4 fases culinarias intermedias (picado, cocido, aliñado, horneado)
│   └── PreparedDishes/     # 20 recetas canónicas HD 64x64 isométrico 3D en vajilla tradicional chilena
├── Furniture/
│   ├── Kitchen/            # Estaciones de cocina multidireccionales (frente, espalda, perfil) PPU 16
│   └── Restaurant/         # Mesas HD 64x64 PPU 32, sillas PPU 32 con auto-facing inteligente
└── UI/
    ├── Icons/              # Iconografía culinaria, monedas, gemas y herramientas
    ├── Frames/             # Paneles vintage de madera noble, pergaminos y modales
    └── Buttons/            # Botoneras táctiles accesibles con Safe Area móvil
```

---

## 2. Mapa de Scripts y Dominios de Código (C#)

El código fuente se organiza bajo el namespace raíz `VillaDelChef` en 14 dominios funcionales desacoplados en `Assets/_Projet/Scripts/`:

| Dominio / Carpeta | Clases Representativas | Responsabilidad Arquitectónica |
| :--- | :--- | :--- |
| **`Core/`** | `Bootstrap`, `GameEvents`, `BootManager`, `GameManager` | Inicialización resiliente, eventos estáticos globales y arranque. |
| **`Building/`** | `GridManager`, `BuildManager`, `GridObject`, `ExpansionSign` | Matriz 2D de cuadrícula, validación de ocupación y colocación de muebles. |
| **`Cooking/`** | `CookingStation`, `MicrowaveStation`, `DishInstance`, `FoodMotionAnimator` | Simulación física de cocción, fuego vivo, audio térmico y vapor. |
| **`Customers/`** | `CustomerController`, `CustomerManager`, `CustomerVisualResolver` | Máquina de estados de clientes: llegada, reserva, pedido, consumo y propina. |
| **`Workers/`** | `WorkerController`, `WorkerManager` | IA de empleados: transporte de platos desde el mostrador hacia las mesas. |
| **`Economy/`** | `EconomyManager`, `MarketUI`, `FrenzyManager` | Economía criolla en Pesos y Lukas, mercado y hora punta (*Rush Hour*). |
| **`Farming/`** | `CropPlot`, `FarmingManager` | Parcelas agrícolas, crecimiento temporal por timestamp UTC y cosecha. |
| **`Inventory/`** | `InventoryManager`, `ItemSlot` | Catálogo de ítems en memoria, validación de recetas y operaciones atómicas. |
| **`Progression/`**| `ProgressionManager`, `RecipeMasteryManager` | Niveles 1-50, curva de XP, maestría de 1★ a 5★ y regalos reales. |
| **`Restaurant/`** | `Table`, `Chair`, `DeliveryCounter`, `DoorController` | Gestión de salón, capacidad de comensales, auto-facing y puertas vaivén. |
| **`Input/`** | `TouchInputManager`, `CameraController2D` | Entrada táctil móvil, pinch-to-zoom, paneo suave y feedback táctil. |
| **`Save/`** | `SaveManager`, `SaveData` | Persistencia en JSON local, migración de esquemas v1–v5 y autosave. |
| **`UI/`** | `HUDController`, `CookStationUI`, `RecipeBookUI`, `SafeAreaFitter` | Interfaz gráfica de usuario, modales, alertas y ajuste a notches. |
| **`Utilities/`** | `WorldObjectJuice`, `GridAStarPathfinding` | "Juice" táctil (squash & stretch, vibración) y pathfinding A*. |

---

## 3. Capa DTO (Data Transfer Objects / Modelos Serializables)

Ubicados en `SaveData.cs`, son estructuras de datos puras `[Serializable]` sin lógica de comportamiento, diseñadas para transporte de datos, serialización JSON y paso de estado:

1. **`SaveData` (Contenedor Raíz)**:
   - `saveVersion`: Entero de versión de esquema (actualmente v5).
   - `gold`, `gems`: Monedas en Pesos y Lukas.
   - `restaurantLevel`, `restaurantXP`: Progresión del jugador.
   - `placedFurniture`: Lista de `PlacedFurnitureData`.
   - `activeCookingStations`: Lista de `CookingStationSaveEntry`.
   - `cropPlots`: Lista de `CropPlotData`.
   - `inventoryItems`: Lista de `InventoryItemEntry`.
   - `recipeMastery`: Lista de `RecipeMasteryEntry`.
   - `activeQuests`: Lista de `QuestSaveData`.
2. **`CookingStationSaveEntry`**:
   - `stationID`, `gridX`, `gridY`, `currentRecipeID`.
   - `currentTimer`, `totalTimer`, `isCooking`, `isReadyToCollect`.
   - `startTimestampSeconds`, `finishTimestampSeconds` (inmunidad a recargas mediante tiempo UTC absoluto).
3. **`CropPlotData`**:
   - `plotIndex`, `gridX`, `gridY`, `cropID`.
   - `plantTimestampSeconds`, `isPlanted`, `isFertilized`.
4. **`PlacedFurnitureData`**:
   - `furnitureID`, `gridX`, `gridY`, `rotationDegrees`, `isDirty`, `instanceID`.
5. **`ReadyDishSaveEntry`**:
   - `recipeID`, `appliedDressingID`, `dressingTipBonus`, `heatLevel`, `slotIndex`.
6. **`RecipeMasteryEntry`**:
   - `recipeID`, `successfulServings`, `preparationCount`, `masteryStars`.

---

## 4. Capa DAO y Repositorios Data-Driven

Separación estricta entre **Datos de Diseño Inmutables** y **Acceso en Tiempo de Ejecución**:

```mermaid
graph TD
    JSON[(villadelchef_save.json)] <-->|Lectura / Escritura| SaveManager[SaveManager DAO]
    SaveManager <--> DTO[SaveData DTOs]
    
    subgraph Repositorios_ScriptableObjects [Base de Datos Estática Resources/]
        R_SO[RecipeSO]
        C_SO[CropSO]
        S_SO[StationSO]
        F_SO[FurnitureSO]
        I_SO[IngredientSO]
    end
    
    subgraph Managers_Runtime [Controladores DAO en Memoria]
        RecipeManager --> R_SO
        FarmingManager --> C_SO
        InventoryManager --> I_SO
        RecipeMasteryManager --> R_SO
    end
    
    SaveManager --> Managers_Runtime
```

- **`SaveManager.cs` (DAO de Persistencia)**:
  - `SaveGame()`: Vuelca el estado de memoria al archivo JSON en `Application.persistentDataPath/villadelchef_save.json`.
  - `LoadGame()`: Deserializa el JSON, evalúa `saveVersion`, aplica migraciones históricas (v1 a v5) y restaura el mundo.
  - `MarkDirty()`: Solicita un guardado retardado (debounce) para no saturar I/O en teléfonos móviles.
- **`RecipeManager.cs` + `RecipeSO` (Repositorio de Recetas)**:
  - Carga los ScriptableObjects inmutables desde `Resources/Recipes/`.
  - Expone métodos de consulta: `GetRecipe(id)`, `GetAllRecipes()`, `GetUnlockedRecipes()`.
- **`InventoryManager.cs` + `IngredientSO` (DAO de Despensa)**:
  - Mantiene un diccionario de cantidades `itemID -> amount`.
  - Métodos transaccionales: `HasIngredients(list)`, `ConsumeIngredients(list)`, `AddItem(id, qty)`.

---

## 5. Ciclo de Vida y Orden de Ejecución del Juego

### 5.1. Secuencia de Arranque de Escenas:

1. **`00_Boot.unity` (Bootstrap)**:
   - Punto de entrada canónico del ejecutable (`playModeStartScene`).
   - `BootManager` instancia la jerarquía de managers persistentes (`DontDestroyOnLoad`).
   - Verifica existencia del archivo de guardado JSON.
   - Si el jugador no ha completado el tutorial introductorio, salta a `03_Prologue.unity`.
   - Si el jugador es recurrente, salta a `01_MainMenu.unity`.
2. **`01_MainMenu.unity` (Pantalla de Título y Selección)**:
   - Carga el panorama vivo de Vicuña, inicia los actores ambientales y el audio cozy.
   - Al hacer clic en "Jugar", carga la escena principal de simulación `02_Restaurant.unity`.
3. **`02_Restaurant.unity` (Bucle de Simulación de Gameplay)**:
   - `GridManager` inicializa la cuadrícula 2D y dibuja los suelos y paredes.
   - `SaveManager` restaura muebles colocados, estaciones cocinando y cultivos creciendo.
   - `CustomerManager` comienza el spawn periódico de clientes.
   - `WorkerManager` activa la IA de los ayudantes contratados.

### 5.2. El Gameplay Loop Principal:

```text
[HUERTO AGRÍCOLA]                [ESTACIÓN DE COCINA]               [MOSTRADOR DE ENTREGA]
Siembra en CropPlot  --->  Cosecha a Despensa  --->  Cocción en Horno/Microondas  --->  Emplatado en DeliveryCounter
                                                                                                  │
                                                                                                  ▼
[PROGRESIÓN Y MEJORA]              [SALÓN COMEDOR]                  [AYUDANTE / WORKER]
Reinversión en Muebles  <---  Cliente Paga y Propina  <---  Cliente Come en Mesa  <---  Transporte de Plato a la Mesa
```

---

## 6. Generación y Horneado de Escenas en Unity

En la barra de menú superior de Unity Editor:
**`Tools > Villa del Chef > Setup ALL Scenes (Boot, Menu, Restaurant, Prologue)`**

Este comando automatizado:
1. Genera los ScriptableObjects faltantes en `Assets/_Projet/Resources/`.
2. Configura los sprites a `FilterMode = Point` y `Compression = None`.
3. Reconstruye las 4 escenas (`00_Boot`, `01_MainMenu`, `02_Restaurant`, `03_Prologue`).
4. Instancia la infraestructura vial de Vicuña 2026, la Torre Bauer y los Pimientos Centenarios *Schinus molle* HD.
5. Registra las 4 escenas en orden en `EditorBuildSettings.scenes`.
6. Configura `00_Boot.unity` como escena de inicio obligatoria.
