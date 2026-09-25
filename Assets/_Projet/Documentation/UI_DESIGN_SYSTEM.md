# TECHNICAL_DECISIONS.md — Villa del Chef

Registro permanente de decisiones arquitectónicas y técnicas tomadas en el proyecto. Ninguna decisión debe eliminarse; si queda obsoleta, marcar como OBSOLETA y referenciar la nueva decisión.

---

### DECISIÓN 001
- **Título**: No utilizar Git LFS para imágenes ni audios ligeros.
- **Problema**: GitHub tiene una cuota gratuita estricta de 1 GB de ancho de banda LFS por cuenta. Al intentar subir los PNGs y WAVs con LFS, el push fue rechazado por cuota excedida.
- **Decisión**: Desactivar reglas LFS para `*.png`, `*.wav`, `*.mp3`, etc. en `.gitattributes`. Todos los assets pixel art del juego pesan < 10 MB combinados y Git estándar maneja perfectamente binarios de ese tamaño.
- **Alternativas consideradas**:
  1. Comprar paquetes adicionales de datos LFS en GitHub.
  2. Alojar assets externamente.
  3. Desactivar LFS y usar Git nativo.
- **Elegida**: 3 (Desactivar LFS).
- **Estado**: ACTIVA.

---

### DECISIÓN 002
- **Título**: Desacoplamiento de subsistemas mediante eventos C# estáticos (`GameEvents.cs`).
- **Problema**: El restaurante combina economía, misiones, cocina, granja, clientes e interfaz. Si cada script tuviera referencias directas cruzadas a otros managers, se crearía espagueti y acoplamiento frágil.
- **Decisión**: Utilizar `GameEvents.cs` con eventos estáticos fuertemente tipados (`OnGoldChanged`, `OnDishPrepared`, `OnDishDelivered`, `OnCropHarvested`, etc.).
- **Alternativas consideradas**:
  1. Singletons referenciándose directamente entre sí.
  2. ScriptableObject GameEvents (Arquitectura Ryan Hipple).
  3. Eventos estáticos centralizados en C#.
- **Elegida**: 3 (Eventos estáticos centralizados por velocidad, simplicidad y cero overhead en garbage collection para móvil).
- **Estado**: ACTIVA.

---

### DECISIÓN 003
- **Título**: Interfaz unificada `IInteractable` para interacción táctil/ratón.
- **Problema**: `TouchInputManager.cs` utilizaba casts directos a `MerchantStall`, `CookingStation`, `CropPlot` y `DeliveryCounter`, requiriendo modificar el gestor de input cada vez que se agregaba un nuevo objeto interactivo.
- **Decisión**: Crear la interfaz `IInteractable` en `VillaDelChef.Interaction` con métodos claros (`Interact()`, `CanInteract()`, etc.). Cualquier entidad interactuable (NPC, puesto, estación, cultivo, mesa) implementará `IInteractable`.
- **Alternativas consideradas**:
  1. Mantener comprobaciones `GetComponentInParent<ClaseConcreta>()`.
  2. Interfaz unificada `IInteractable`.
  3. Sistema de mensajes por tags de Unity.
- **Elegida**: 2 (`IInteractable`).
- **Estado**: ACTIVA.

---

### DECISIÓN 004
- **Título**: Tiendas modulares con `NPCSO` y `VendorSO` en reemplazo de mercado universal estático.
- **Problema**: El mercado original cargaba todos los `IngredientSO` mediante `Resources.LoadAll`, sin stock individual, sin comerciantes con personalidad, ni control de reabastecimiento.
- **Decisión**: Cada comerciante en la villa tendrá su propio `NPCSO` y `VendorSO`, con catálogo individual, stock configurable, temporizadores de restock UTC y precios diferenciados.
- **Alternativas consideradas**:
  1. Tienda global única en el HUD.
  2. Listas fijas hardcodeadas en scripts.
  3. Datos orientados a ScriptableObjects (`NPCSO` + `VendorSO`) con `VendorUI` reutilizable.
- **Elegida**: 3 (`NPCSO` + `VendorSO`).
- **Estado**: ACTIVA.

---

### DECISIÓN 005
- **Título**: Sistema de Crafting intermedio desacoplado (`CraftingRecipeSO` + `CraftingStation`).
- **Problema**: En juegos clásicos tipo ChefVille, los ingredientes no solo se compran o cultivan, sino que se procesan (ej. trigo → harina → masa → pizza). Mezclar recetas de platos terminados con procesamiento de ingredientes dentro de `RecipeSO` crearía ambigüedad en los menús de cocina y en los pedidos de clientes.
- **Decisión**: Crear `CraftingRecipeSO` y `CraftingManager` separados de `RecipeSO`. Los clientes solo piden `RecipeSO` (platos terminados), mientras que las estaciones de procesamiento producen insumos intermedios (`CraftingRecipeSO`).
- **Alternativas consideradas**:
  1. Usar la misma clase `RecipeSO` para todo con una bandera `isCrafted`.
  2. Separar limpiamente `CraftingRecipeSO` y `CraftingStation`.
- **Elegida**: 2 (Separación limpia).
- **Estado**: ACTIVA.

---

### DECISIÓN 006
- **Título**: Arquitectura de Comerciantes Especializados, Restock Basado en Epoch UTC y Fallback Polimórfico en `MerchantStall`.
- **Problema**: El jugador necesita interactuar con NPCs específicos (agricultores, carniceros, panaderos, pescadores, carpinteros, ingenieros, decoradores). Al interactuar desde móviles o PC, el juego debe garantizar que el stock se conserve fielmente entre sesiones sin resetearse al cerrar la UI, que el reabastecimiento respete el paso del tiempo real (segundos UTC) y que cualquier puesto físico existente (`MerchantStall`) pueda redirigir suavemente tanto al nuevo `VendorUI` de un NPC asignado como al `MarketUI` tradicional si no hay ninguno.
- **Decisión**:
  1. `VendorController` calcula `nextRestockTimestampSeconds` como `DateTimeOffset.UtcNow.ToUnixTimeSeconds() + restockIntervalSeconds`.
  2. La estructura `VendorSaveData` serializa en `SaveData.json` los pares `itemID:currentStock` y el timestamp de restock, previniendo reseteos no deseados.
  3. `MerchantStall.cs` prioriza `associatedNPC.Interact()`, si no existe busca cualquier `NPCController` en escena con `VendorUI`, y como último recurso usa `MarketUI`.
  4. `ArtAssetGenerator.cs` genera procedimentalmente texturas de 16x24 (world sprites) y 32x32 (retratos con fondo medallón) para los 7 NPCs, garantizando coherencia de pixel art a 16 PPU sin dependencias de assets externos.
- **Alternativas consideradas**:
  1. Temporizadores basados en `Time.time` de Unity (se reiniciarían al cerrar el juego).
  2. Resetear el stock a tope cada vez que se abre la UI (rompe la economía y la gestión de recursos).
  3. Usar timestamp UTC persistente en `SaveData`.
- **Elegida**: 3 (Timestamp UTC persistente en `SaveData`).
- **Estado**: IMPLEMENTADA Y ACTIVA.

---

### DECISIÓN 007
- **Título**: Máquina de Estados de `CraftingStation`, Persistencia en `CraftingStationSaveEntry` y UI Reactiva.
- **Problema**: El procesamiento de insumos intermedios (ej. granos de trigo en molino para harina, harina en mesa para masa, tomates en marmita para salsa) requiere estaciones independientes que operen en segundo plano, muestren estados claros al jugador (espera, procesando con barra de progreso, listo para recolectar con indicador flotante), otorguen experiencia al recolectar y preserven el estado y tiempo restante exacto de cada estación al salir del juego.
- **Decisión**:
  1. Cada `CraftingStation` implementa `IInteractable` y una máquina de estados: `Idle`, `Crafting`, `ReadyToCollect`.
  2. Al completarse el tiempo de crafteo, la estación entra en `ReadyToCollect`, activa un indicador visual flotante (icono con rebote sutil) y un trigger de recolección táctil.
  3. Al recolectar, los productos van a `InventoryManager.AddIngredient()`, se otorgan puntos de experiencia (`ProgressionManager.AddXP()`), se disparan eventos de misiones `GameEvents.TriggerCraftCollected()`, y se limpian las partículas.
  4. La persistencia se realiza mediante `CraftingStationSaveEntry` en `SaveData.craftingStations`, guardando coordenadas de grilla `(gridX, gridY)`, el ID de la receta en curso, el tiempo restante en segundos y si está lista para recolección.
- **Alternativas consideradas**:
  1. Producción instantánea sin temporizador (anula la mecánica de gestión del tiempo).
  2. Procesamiento global en un manager sin representación en el mundo físico (rompe la inmersión del restaurante y la villa).
  3. Estaciones físicas en la grilla con estados, feedback visual, recolección interactiva y persistencia atómica.
- **Elegida**: 3 (Estaciones físicas reactivas con persistencia atómica).
- **Estado**: IMPLEMENTADA Y ACTIVA.

---

### DECISIÓN 008
- **Título**: Sistema de Expansiones de Terreno Modular (`ExpansionSO`), Marcadores Físicos `ExpansionSign` y Zonificación Integrada en `GridManager`.
- **Problema**: Para recrear el progreso satisfactorio de juegos como ChefVille, el jugador no debe tener acceso libre a todo el terreno desde el inicio. El terreno debe expandirse gradualmente por zonas (Terraza Exterior, Huerto Extendido, Taller de Crafting, Plaza del Mercado) al cumplir requisitos de nivel de restaurante y monedas de oro. Además, `BuildManager` no debe permitir colocar objetos fuera del terreno adquirido ni en zonas incompatibles (ej. mesas en huertos o cocinas en la terraza sin permiso).
- **Decisión**:
  1. Cada expansión es un ScriptableObject `ExpansionSO` con `expansionID`, `gridBounds` (`RectInt`), `targetZone` (`ZoneType`), nivel requerido, costo en oro, recompensa de XP y coordenadas de su letrero físico.
  2. `GridCell` incluye la propiedad `isUnlocked`. Al iniciar el juego, las celdas de las áreas de expansión permanecen bloqueadas (`isUnlocked = false`).
  3. `BuildManager.UpdateGhostPosition()` valida `isAreaUnlocked` antes de permitir la colocación de cualquier mueble.
  4. Los límites de expansión se señalan en el mundo con `ExpansionSign` (`IInteractable`). Al interactuar, abre un modal táctil `ExpansionUI` que evalúa los requisitos en tiempo real.
  5. Al comprar una expansión, `ExpansionManager.UnlockExpansion()` gasta las monedas, otorga XP, desbloquea las celdas en `GridManager.UnlockZoneArea()`, reproduce efectos audiovisuales, destruye suavemente el marcador y persiste el ID en `SaveData.unlockedExpansions`.
  6. Se añade `ZoneType.Terrace`, permitiendo que mesas y sillas se ubiquen en exteriores y los clientes las ocupen de forma transparente mediante el pathfinding A*.
- **Alternativas consideradas**:
  1. Desbloqueo pasivo en el menú de pausa sin representación en el mundo físico.
  2. Bloqueo de cámara rígido.
  3. Marcadores interactivos en el mundo (`ExpansionSign`) + validación de celdas en `GridManager` + modal táctil `ExpansionUI`.
- **Elegida**: 3 (Marcadores interactivos en el mundo con zonificación dinámica y persistencia atómica).
- **Estado**: IMPLEMENTADA Y ACTIVA.

---

### DECISIÓN 009
- **Título**: Sistema de Reputación Dinámico, Selección Estocástica Ponderada de Arquetipos de Clientes y Desbloqueo de Recetas por Misiones Narrativas.
- **Problema**: En simuladores de restaurante de calidad como ChefVille, los clientes no deben comportarse de forma homogénea ni estática. La reputación del restaurante debe impactar directamente en el ritmo de llegada y en el perfil de comensales que visitan la villa. Asimismo, las misiones principales encomendadas por los especialistas locales deben desbloquear recetas exclusivas y prestigio que impulsen la economía y la satisfacción general.
- **Decisión**:
  1. Se amplía `CustomerSO` integrando `reputationReward` (+1 a +15), `reputationPenalty` (-2 a -10), `bonusXP` y soporte para el arquetipo `CustomerArchetype.Gourmet`.
  2. `CustomerController` premia la reputación y otorga XP al entregar platos a tiempo, y aplica penalizaciones de reputación si el cliente se marcha enojado por sobrepasar la paciencia de espera.
  3. `CustomerManager` calcula dinámicamente el tiempo de spawn mediante un multiplicador de reputación (`repMultiplier = Mathf.Clamp(1f - (currentRep * 0.004f), 0.55f, 1.15f)`), atrayendo mayor afluencia de clientes a medida que la villa gana prestigio.
  4. La selección de clientes en `CustomerManager.SelectCustomerType()` emplea ruleta estocástica ponderada por reputación: los arquetipos exigentes y de alto rendimiento (Críticos Gastronómicos con paciencia estricta pero +15 de reputación, VIPs con generosas propinas, Gourmets y Turistas) solo aparecen o incrementan su probabilidad al alcanzar umbrales altos de reputación (>= 50 a 75).
  5. `QuestSO` añade `reputationReward` y `rewardRecipeID`. `QuestManager.CompleteQuest()` otorga reputación mediante `EconomyManager.ModifyReputation()` y desbloquea recetas culinarias específicas invocando `RecipeManager.UnlockRecipe()`.
- **Alternativas consideradas**:
  1. Reputación como número estético sin impacto en la simulación.
  2. Spawn aleatorio plano sin ponderación (los clientes VIP y críticos aparecen igual con 0 reputación, restando coherencia y progresión).
  3. Selección estocástica ponderada ligada a reputación + cadencia dinámica de clientes + recompensas de recetas en misiones narrativas.
- **Elegida**: 3 (Simulación viva reactiva a la reputación con progresión guiada por misiones).
- **Estado**: IMPLEMENTADA Y ACTIVA.

---

### DECISIÓN 010
- **Título**: Arquitectura de Optimización Móvil a 60 FPS: Object Pooling Centralizado (`ObjectPoolManager`), Sprite Atlases V2 e Input Híbrido Resiliente.
- **Problema**: En plataformas móviles (Android e iOS), el rendimiento puede degradarse severamente por dos motivos críticos:
  1. *GC Spikes (Micro-tirones)*: El ciclo continuo de `Instantiate` y `Destroy` de entidades frecuentes (clientes, textos flotantes de ganancia, partículas) genera fragmentación y activa el Garbage Collector durante el gameplay activo.
  2. *Exceso de Draw Calls*: Dibujar cientos de sprites individuales sin empaquetar ahoga la GPU móvil.
  3. *Incompatibilidad de Input*: Unity 6 permite configurar el Player con Input Clásico, New Input System o Ambos; usar directamente una sola API sin fallback arroja excepciones fatales si el proyecto o la plataforma altera la configuración.
- **Decisión**:
  1. Se crea la interfaz `IPoolable` y el singleton `ObjectPoolManager.cs`. Los clientes (`CustomerController`) y textos de feedback (`FloatingText`) implementan `IPoolable` (`OnSpawnFromPool`, `OnReturnToPool`), reciclando GameObjects en memoria sin llamadas a `Destroy`.
  2. Se crea `FloatingTextManager.cs` con precalentamiento (prewarm) de pool para indicadores numéricos dinámicos (+oro, +XP, +/- reputación, avisos de paciencia o recolección).
  3. Se diseñan y generan Sprite Atlases V2 nativos en `Assets/_Projet/Art/Atlases/` (`Atlas_Characters`, `Atlas_Environment`, `Atlas_Exterior`, `Atlas_Food`, `Atlas_Furniture`, `Atlas_UI`) que agrupan los sprites pixel art reduciendo drásticamente los draw calls móviles a menos de 10.
  4. Se dota a `TouchInputManager.cs` de compatibilidad híbrida: gestiona toques y gestos clásicos, y ante `InvalidOperationException` delega de forma transparente a `UnityEngine.InputSystem` (`Touchscreen.current` / `Mouse.current`).
- **Alternativas consideradas**:
  1. Mantener `Instantiate`/`Destroy` estándar (inviable para 60 FPS estables en móviles gama media/baja).
  2. Usar un solo gran atlas desorganizado (inconveniente para streaming y clasificación de assets).
  3. Object Pooling desacoplado + Sprite Atlases V2 estructurados por categorías + Manejador de Input Híbrido resiliente.
- **Elegida**: 3 (Arquitectura integral de alto rendimiento móvil con 0 GC allocations durante la simulación y draw calls consolidados).
- **Estado**: IMPLEMENTADA Y ACTIVA.

---

### DECISIÓN 011
- **Título**: Desacoplamiento de Desvinculación de Comensales vs. Limpieza de Mesa y Reserva Atómica de Camarero.
- **Problema**: Al terminar de comer, los clientes marcaban la mesa en `TableState.Dirty` y se retiraban. Sin embargo, cuando el GameObject del cliente retornaba al `ObjectPoolManager`, el callback `OnReturnToPool()` invocaba `assignedTable?.ClearTable()`, reseteando la mesa a `Available` de inmediato. Esto causaba una grave regresión en el ciclo de trabajo de los mozos/camareros. Además, en escenarios con múltiples camareros, varios podían competir por el mismo plato o la misma mesa sucia, y ante la falta de reservas recurrir a fallbacks no deterministas.
- **Decisión**:
  1. Se desacopla la desvinculación de referencias del comensal (`CustomerController.ReleaseTableReference()`) de la limpieza de la mesa (`Table.ClearTable()`).
  2. `Table.ClearTable()` solo limpia platos y comensales en mesas ocupadas normales, pero ignora y protege de forma estricta las mesas en estado `Dirty` o `Cleaning`.
  3. Se añade la propiedad `isCleaningReserved` en `Table` y `isReserved` en `DishInstance` para que los camareros reserven atómicamente la mesa sucia y el plato específico desde el momento en que inician su caminata, eliminando carreras entre trabajadores.
  4. Si un camarero no encuentra el plato específico asignado al llegar al mostrador, cancela la acción limpiamente a estado Idle sin recurrir a fallbacks aleatorios (`TakeNextDish`).
- **Alternativas consideradas**:
  1. No usar ObjectPool para comensales (inviable para rendimiento móvil a 60 FPS).
  2. Dejar que `OnReturnToPool()` limpie todo ciegamente (destruye el ciclo de mesas sucias).
  3. Desacoplamiento formal de métodos: el cliente desvincula su referencia sin tocar el estado físico del restaurante, el mozo limpia y finaliza el ciclo a `Available`.
- **Elegida**: 3 (Desacoplamiento formal con reservas atómicas).
- **Estado**: IMPLEMENTADA Y ACTIVA (Fase 6.1).

---

### DECISIÓN 012
- **Título**: Consolidación Data-Driven en RestaurantBootstrap, Puestos Físicos Modulares (`VendorBuilding`) y Crafting Offline con Timestamps UTC.
- **Problema**:
  1. `RestaurantBootstrap.cs` continuaba instanciando ScriptableObjects temporales procedurales y sobreescribiendo los catálogos reales de `RecipeManager`, `CustomerManager` y `FarmingManager`, anulando la base de datos real versionada en `Assets/_Projet/Resources/`.
  2. Los 7 especialistas comerciales de la villa (Elena, Bruno, Tomás, Marina, Amelia, Lucas, Sofía) no poseían locales físicos homogéneos en el mapa exterior.
  3. `CraftingStation` ejecutaba un `Update()` por frame y no procesaba el tiempo transcurrido con el juego cerrado (offline time).
- **Decisión**:
  1. Se añade la propiedad `useDevelopmentFallbackData = false` en `RestaurantBootstrap.cs`. En modo estándar, Bootstrap no sobrescribe ninguna base de datos, dejando que los managers carguen el catálogo completo desde `Resources/`.
  2. Se crea el componente modular `VendorBuilding.cs` (`IInteractable`) que configura puesto físico, sprite, colisionador, letrero flotante y vinculación al `NPCController` y `NPCSO` correspondiente para los 7 especialistas, colocados a lo largo del paseo comercial exterior.
  3. `CraftingStation` adopta timestamps UTC (`craftStartTimestampSeconds`, `craftFinishTimestampSeconds`) guardados en `SaveData`. `CraftingManager` centraliza el tick de actualización cada 0.5s y calcula el avance offline exacto al cargar el juego.
  4. `TouchInputManager.cs` elimina la captura de excepciones por frame en `Update()`, cacheando la disponibilidad del subsistema en `Awake()`.
- **Alternativas consideradas**:
  1. Crear scripts mono-comportamiento específicos para cada uno de los 7 especialistas (`BrunoController`, `MarinaController`, etc.) -> Rechazada por redundancia y deuda técnica.
  2. Mantener la generación procedural de ScriptableObjects en runtime -> Rechazada; el proyecto cuenta con bases de datos completas versionadas.
  3. Arquitectura modular (`VendorBuilding`), preservación estricta de Resources y temporizadores centralizados con UTC.
- **Elegida**: 3 (Arquitectura modular data-driven de alta fidelidad).
- **Estado**: IMPLEMENTADA Y ACTIVA (Fase 6.1).

---

### DECISIÓN 013
- **Título**: Bulevar del Mercado (`ZoneType.Market`) Público y Accesible Independiente de Expansiones.
- **Problema**: Las expansiones bloqueadas `exp_crops` y `exp_crafting` cubrían las filas `y: 16..23` en el norte del mapa. Como los puestos comerciales de los especialistas estaban en `y = 18`, los jugadores no podían acceder a los comerciantes públicos sin haber comprado antes expansiones caras.
- **Decisión**: Restringir la altura de `exp_crops` y `exp_crafting` a 3 filas (`height = 3`, `y: 16..18`). Declarar todas las filas `y >= 19` como `ZoneType.Market`, configuradas en `GridManager.InitializeGrid()` como públicas, transitables y desbloqueadas desde el frame 1. Reubicar los 7 puestos comerciales en `y = 20` (footprint 3x2) con acera peatonal despejada en `y = 19`.
- **Alternativas consideradas**:
  1. Obligar al jugador a desbloquear expansiones para poder comprar insumos básicos (rompe el bucle de juego temprano).
  2. Mover las tiendas dentro del restaurante comedor (rompe la estética y reduce espacio de mesas).
  3. Establecer un bulevar comercial público en el sector norte (`y >= 19`) manteniendo las expansiones a sus costados.
- **Elegida**: 3 (Bulevar público en `y >= 19`).
- **Estado**: IMPLEMENTADA Y ACTIVA (Fase 6.2).

---

### DECISIÓN 014
- **Título**: Desacoplamiento de Guardado Técnico vs Partida Jugada (`hasStartedGame` y `starterItemsGranted`).
- **Problema**: `BootManager` inicializa `SaveManager`, el cual crea un archivo `villadelchef_save.json` por defecto si no existe ninguno. Esto provocaba que `SaveManager.HasSaveFile()` retornara siempre `true`, haciendo que el botón "CONTINUAR" estuviera activo en la primera instalación. Además, comprobar `inventory.Count == 0` permitía al jugador reiniciar con inventario vacío y recibir el starter pack ilimitadamente.
- **Decisión**:
  1. Agregar `hasStartedGame = false` y `starterItemsGranted = false` a `SaveData.cs`.
  2. Implementar `SaveManager.CanContinueGame() => CurrentSave != null && CurrentSave.hasStartedGame`.
  3. El botón "CONTINUAR" en `MainMenuController` solo se habilita cuando `CanContinueGame()` es verdadero.
  4. Si el jugador pulsa "NUEVA PARTIDA" teniendo una partida previa en progreso, se muestra un modal de confirmación antes de resetear datos.
  5. El paquete de inicio se entrega una sola vez: `starterItemsGranted` pasa a `true` y se persiste.
  6. Migración retroactiva automática para partidas existentes que ya tuvieran progreso.
- **Alternativas consideradas**:
  1. No crear save en Boot y crearlo solo al jugar (puede causar NullReference en sistemas que consultan volumen o settings).
  2. Usar PlayerPrefs separado para la bandera (fragmenta la persistencia fuera del JSON).
  3. Banderas serializadas en `SaveData` con migración transparente.
- **Elegida**: 3 (Banderas en `SaveData` con migración transparente).
- **Estado**: IMPLEMENTADA Y ACTIVA (Fase 6.2).

---

### DECISIÓN 015
- **Título**: Estrategia de New Input System con Evaluación Desacoplada de Liberación de Toque.
- **Problema**: En el New Input System de Unity, en el frame exacto en que un dedo se levanta de la pantalla, `touch.press.isPressed` es `false`, pero `touch.press.wasReleasedThisFrame` es `true`. Evaluar `isPressed` como condición externa impedía procesar el release, perdiendo taps y cancelaciones de arrastre.
- **Decisión**: Estructurar el New Input System en tres ramas independientes evaluadas secuencialmente: `wasPressedThisFrame` (inicio de gesto / pinch / hover), `isPressed` (arrastre continuo / pan / ghost preview) y `wasReleasedThisFrame` (finalización de gesto / tap / long press). Implementar además Pinch-to-Zoom y Long Press de forma nativa en New Input sin recurrir a excepciones.
- **Alternativas consideradas**:
  1. Regresar exclusivamente a Legacy Input (desaconsejado en Unity 6 y proyectos modernos).
  2. Mantener excepciones try/catch por frame (impacta rendimiento y ensucia perfiles de CPU).
  3. Flujo desacoplado en New Input System con sensibilidad de zoom y duraciones de tap/long press configurables.
- **Elegida**: 3 (Flujo desacoplado en New Input System).
- **Estado**: IMPLEMENTADA Y ACTIVA (Fase 6.2).

---

### DECISIÓN 016
- **Título**: Compatibilidad Polimórfica para Animaciones de NPCs (`NPCSO.animatorController`).
- **Problema**: El propietario está creando spritesheets y animaciones personalizadas en pixel art. El sistema de NPCs requería admitir animadores sin romper los NPCs existentes que solo disponen de sprites estáticos (`worldSprite` y `portrait`).
- **Decisión**: Agregar el campo opcional `public RuntimeAnimatorController animatorController;` a `NPCSO`. En `NPCController.UpdateVisuals()`, si existe un `animatorController`, se añade/asigna el componente `Animator` y se activa; si no existe, se mantiene el `SpriteRenderer` asignando `worldSprite` (o `portrait` como fallback).
- **Alternativas consideradas**:
  1. Forzar un AnimatorController para todos los NPCs (requeriría crear 7 controladores vacíos artificialmente).
  2. Mantener solo sprites estáticos sin soporte de Animator (bloquearía la incorporación del arte del usuario).
  3. Soporte opcional data-driven con fallback en cascada.
- **Elegida**: 3 (Soporte opcional data-driven con fallback en cascada).
- **Estado**: IMPLEMENTADA Y ACTIVA (Fase 6.2).

---

### DECISIÓN 017
- **Título**: Evaluación Perezosa (Lazy Evaluation) de Fallbacks Procedimentales en `RestaurantBootstrap`.
- **Problema**: `GetOrFallbackSprite(path, CreatePixelSprite(...))` generaba llamadas a `CreatePixelSprite` antes de invocar el método debido a la evaluación ansiosa de argumentos en C#, creando decenas de texturas temporales en RAM incluso cuando los assets reales existían.
- **Decisión**: Reemplazar la firma por `GetOrCreateFallbackSprite(string subpath, System.Func<Sprite> fallbackFactory)`. La lambda procedural solo se evalúa si el asset de disco no existe.
- **Alternativas consideradas**:
  1. Mantener las asignaciones anticipadas (desperdicio de memoria y GC en móviles).
  2. Cargar todo síncronamente sin fallbacks (fallaría en escenas vacías o tests sin assets).
  3. Evaluación perezosa mediante delegados `Func<Sprite>`.
- **Elegida**: 3 (Evaluación perezosa).
- **Estado**: IMPLEMENTADA Y ACTIVA (Fase 6.2).

---

### DECISIÓN 018
- **Título**: Entrega de Platos Atómica y Single-Sourced en `CustomerController.ReceiveDish`.
- **Problema**: `WorkerController` llamaba a `targetTable.PlaceDish(carryingDish)` y luego llamaba a `currentCustomer.ReceiveDish(carryingDish)` que volvía a llamar a `assignedTable.PlaceDish(dish)`, duplicando la colocación física y el parenting del plato, sin comprobar si el plato coincidía con el pedido real.
- **Decisión**: El trabajador entrega el plato al cliente mediante `currentCustomer.ReceiveDish(carryingDish)`. El cliente valida que `dish.recipeData.recipeID == orderedDish.recipeID`. Si coincide, el cliente es la única fuente que llama a `assignedTable.PlaceDish(dish)` y pasa a `Eating`. Si no coincide, el mozo recupera el plato y lo regresa al mostrador sin romper el estado del cliente.
- **Alternativas consideradas**:
  1. Que la mesa sea la que orqueste la colocación y notificación (acopla la mesa a la lógica de pedidos).
  2. Que el mozo llame a ambos métodos (causa el bug de doble invocación).
  3. Delegación al cliente con validación estricta y rollback seguro para el mozo.
- **Elegida**: 3 (Delegación al cliente con validación estricta).
- **Estado**: IMPLEMENTADA Y ACTIVA (Fase 6.2).

---

### DECISIÓN 019
- **Título**: Estrategia de Input System Híbrido: Transición Segura con Backend Dual (`activeInputHandler = Both`).
- **Problema**: Forzar New Input System al 100% como único módulo en Android/iOS puede ocasionar problemas con EventSystem, componentes UI heredados o gestos complejos. Sin embargo, depender exclusivamente del Legacy Input bloquea la modernización hacia el New Input System.
- **Decisión**: Se adopta la **ESTRATEGIA A — TRANSICIÓN SEGURA**:
  1. `ProjectSettings.asset` mantiene `activeInputHandler: 2` (Both).
  2. `TouchInputManager` detecta dinámicamente si Legacy Input está operativo (`isLegacyInputAvailable`). Si está disponible, procesa toques nativos y mouse con alta estabilidad para Canvas y EventSystem.
  3. La rama `#if ENABLE_INPUT_SYSTEM` procesa `Touchscreen.current` y `Mouse.current` con gestos completos (tap, drag, pinch, release y long press), lista como backend secundario resiliente sin riesgo de eventos duplicados.
- **Alternativas consideradas**:
  1. Migración destructiva obligatoria a New Input System (alto riesgo de regresiones en UI y toques móviles).
  2. Quedarse anclado en Legacy Input sin soporte para las nuevas APIs de Unity 6.
  3. Estrategia híbrida resiliente con Both en PlayerSettings y detección dinámica en tiempo de ejecución.
- **Elegida**: 3 (Estrategia híbrida resiliente con transición segura).
- **Estado**: IMPLEMENTADA Y ACTIVA (Fase 6.2).

---

### DECISIÓN 020
- **Título**: Centralización de Gating de Nivel en `VendorBuilding` y Bloqueo de Bypass en `NPCController`.
- **Problema**: Al implementar un GameObject hijo para el personaje con su propio `BoxCollider2D` y `NPCController`, los toques directos sobre el avatar del NPC se saltaban la verificación de nivel contenida en `VendorBuilding`, permitiendo compras en puestos comerciales bloqueados.
- **Decisión**: `VendorBuilding` es la única fuente de verdad sobre el estado de desbloqueo del puesto. `NPCController` obtiene `GetComponentInParent<VendorBuilding>()`. En `CanInteract` y en `Interact()`, delega directamente a las propiedades y métodos del edificio padre. Si el puesto está bloqueado, se muestra el feedback informativo de bloqueo y no se despliega la interfaz de compra.
- **Alternativas consideradas**:
  1. Duplicar la variable `unlockLevelRequirement` y la lógica de nivel en `NPCController` (violación del principio DRY y riesgo de desincronización).
  2. Eliminar el collider del NPC hijo (limitaría animaciones o feedback local sobre el personaje).
  3. Delegación jerárquica padre-hijo donde el hijo consulta al componente raíz.
- **Elegida**: 3 (Delegación jerárquica padre-hijo).
- **Estado**: IMPLEMENTADA Y ACTIVA (Fase 6.2).

---

### DECISIÓN 021
- **Título**: Blindaje de Objetos Estáticos contra Movimiento y Footprint Personalizado (`GridObject.playerMovable = false`).
- **Problema**: Los puestos de especialistas (`VendorBuilding`) usaban `GridObject` para ocupar celdas, pero al no poseer `FurnitureSO`, reportaban tamaño 1x1 en lugar de 3x2, y podían ser seleccionados por Long Press o arrastre en Build Mode como si fueran mesas o sillas, desregistrando celdas erróneas.
- **Decisión**: Se extiende `GridObject` con `playerMovable` (por defecto `true`), `overrideSizeX/Y` y el método `SetupStatic(pos, sizeX, sizeY, blocks)`. `BuildManager.StartMovingObject` y `TouchInputManager.HandleLongPress` verifican explícitamente `obj.playerMovable == true && obj.furnitureData != null`. Al destruir o desregistrar un puesto estático, se limpian las 6 celdas exactas sin dejar celdas fantasma.
- **Alternativas consideradas**:
  1. Crear una jerarquía de clases separada (`StaticGridObject`) que obligaría a reescribir `GridManager` y los arrays de ocupación.
  2. Ignorar el problema y confiar en que el jugador no mantenga presionado el puesto.
  3. Incorporar banderas `playerMovable` y overrides de tamaño directamente en `GridObject`.
- **Elegida**: 3 (Extensión modular de `GridObject`).
- **Estado**: IMPLEMENTADA Y ACTIVA (Fase 6.2).

---

### DECISIÓN 022
- **Título**: Máquina de Estados de Retorno Seguro de Platos para Mozos (`WorkerState.ReturningDish` y `WaitingCounterSpace`).
- **Problema**: Si un mozo no podía alcanzar una mesa o el comensal se marchaba, intentaba devolver el plato al mostrador. Si el mostrador de entrega estaba saturado, el mozo pasaba a `Idle` con el plato en mano, quedando congelado para siempre al no poder recibir nuevas tareas.
- **Decisión**: Se introducen los estados `WorkerState.ReturningDish` y `WorkerState.WaitingCounterSpace` junto a la corrutina `ReturnDishRoutine()`. El mozo retiene el plato de forma segura, acude al mostrador y si este está lleno, entra en espera activa y reintenta periódicamente. Cuando se libera un espacio, deposita el plato, limpia la reserva y regresa a su puesto inactivo.
- **Alternativas consideradas**:
  1. Destruir el plato si el mostrador está lleno (pérdida injusta de recursos e ingredientes para el jugador).
  2. Dejar al mozo en Idle bloqueado (bug crítico original).
  3. Espera activa no bloqueante con máquina de estados finita hasta disponibilidad de espacio.
- **Elegida**: 3 (Espera activa no bloqueante con estados explícitos).
- **Estado**: IMPLEMENTADA Y ACTIVA (Fase 6.2).

---

### DECISIÓN 023
- **Título**: Migración Centralizada de Datos de Guardado (SaveData v1 a v2) con Detección Multi-dimensional.
- **Problema**: Partidas antiguas guardadas con `saveVersion = 1` carecían de `hasStartedGame` y `starterItemsGranted`. Si solo se evaluaban nivel y monedas, un jugador con parcelas sembradas o crafteo avanzado podía ser detectado como partida nueva y perder su estado.
- **Decisión**: `SaveData.saveVersion` se eleva a `2`. Se implementa `MigrateSaveIfNeeded(SaveData data)` en `SaveManager.cs`. Se evalúan 14 campos representativos de progreso (nivel, experiencia, inventario, muebles colocados, parcelas de cultivo, misiones activas/completadas, tiendas visitadas, estaciones de crafteo, expansiones desbloqueadas, recetas aprendidas, tutorial, monedas y reputación). Si se detecta avance, se activan las banderas correspondientes y se guarda la versión migrada tanto en cargas primarias como en backups.
- **Alternativas consideradas**:
  1. Forzar wipe o reseteo de guardados al cambiar el esquema (inaceptable para usuarios en fase de pruebas).
  2. Verificación simplificada de solo 4 campos (riesgo de clasificar partidas válidas como inactivas).
  3. Método centralizado idempotente con comprobación exhaustiva de progreso.
- **Elegida**: 3 (Método centralizado idempotente con comprobación exhaustiva).
- **Estado**: IMPLEMENTADA Y ACTIVA (Fase 6.2).

---

### DECISIÓN 024
- **Título**: Desacoplamiento de Ciclo de Vida de Mesas Sucias y Reserva Atómica de Platos en Mostrador.
- **Problema**:
  1. Al reciclar comensales mediante `ObjectPoolManager.Instance.Despawn()`, si `CustomerController` invocaba `ClearTable()`, la mesa sucia (`Dirty`) se reiniciaba inmediatamente a `TableState.Available`, cancelando la necesidad de limpieza por parte del camarero y rompiendo el bucle de simulación de restaurante.
  2. Si dos mozos consultaban tareas simultáneamente en `DeliveryCounter`, `TakeNextDish()` extraía el primer plato sin comprobar si `isReserved == true`, provocando que un trabajador tomara el plato que ya estaba reservado para otra mesa.
- **Decisión**:
  1. En `CustomerController.OnReturnToPool()`, se ejecuta exclusivamente `ReleaseTableReference()`. La mesa retiene su estado `TableState.Dirty` y solo el trabajador que ejecute la rutina de limpieza con `FinishCleaning()` puede restaurarla a `Available`. `Table.ClearTable()` cuenta además con guardas de seguridad que impiden restablecer `Available` si la mesa requiere aseo.
  2. En `DeliveryCounter.TakeNextDish()`, se añade validación estricta descartando platos con `isReserved == true`, garantizando exclusión mutua entre trabajadores.
  3. Los muebles se materializan como assets ScriptableObject físicos en `Assets/_Projet/Resources/Furniture/`, y `BuildUI` se alimenta dinámicamente mediante `Resources.LoadAll<FurnitureSO>("Furniture")`, eliminando dependencias de instancias volátiles creadas en memoria.
- **Alternativas consideradas**:
  1. Mantener la limpieza automática de mesa al despawnear comensal (anula el rol de los mozos y el ciclo de servicio).
  2. Recorrer todas las mesas en cada frame con comparaciones dinámicas (costoso en CPU móvil).
  3. Desacoplamiento estricto entre pooling de clientes y ciclo de vida de la mesa con exclusión mutua de platos.
- **Elegida**: 3 (Desacoplamiento estricto con exclusión mutua y persistencia data-driven).
- **Estado**: IMPLEMENTADA Y ACTIVA (Fase 6.1/6.2).

---

### DECISIÓN 025
- **Título**: Elenco Social Dinámico y Prohibición de Fallback Cruzado a Uniformes de Chef en Clientes.
- **Problema**: Los Friends representan personajes con personalidad que pueden ser seleccionados como Jugador, contratados como Ayudantes o visitar el restaurante como Comensales. Si se permitía que `CustomerController` vistiera atuendos de chef por fallback cuando faltara `normalPreview`, los comensales aparecían vestidos de chefs dentro del comedor, arruinando la narrativa y el aspecto visual.
- **Decisión**:
  1. Un único `CharacterSO` por personaje Friend (en `Assets/_Projet/Art/Characters/Friends/`).
  2. Los roles se definen dinámicamente en runtime: 1 Player, 1 Helper, y el resto Customers.
  3. `CustomerSO` define únicamente el arquetipo de comportamiento (paciencia, propina, bonus XP, etc.).
  4. Los Comensales usan estrictamente `rnormal` + `movimientos_rnormal` con `allowCrossOutfitFallback: false`. Si falta, se registra un `Debug.LogError` y jamás se recurre a atuendos de cocina.
- **Alternativas consideradas**:
  1. Crear ScriptableObjects triplicados (`dafne_player.asset`, `dafne_helper.asset`, `dafne_customer.asset`). Descartada por redundancia masiva y desincronización de identidad.
  2. Permitir fallback a chef si no hay ropa normal. Descartada por violar la regla de vestuario.
  3. Separación data-driven con `CharacterSO` (identidad visual) y asignación estricta de `CharacterOutfit.Normal` sin fallback cruzado.
- **Elegida**: 3 (Separación data-driven con asignación estricta y sin fallback cruzado).
- **Estado**: IMPLEMENTADA Y ACTIVA (Fase 7).

---

### DECISIÓN 026
- **Título**: Persistencia Incremental de Hitos del Prólogo y Restaurante Inicialmente Cerrado.
- **Problema**:
  1. Si el jugador cerraba el juego a mitad del prólogo (después de escribir su nombre o elegir a su protagonista), debía empezar desde cero al volver a abrir.
  2. Al entrar al restaurante, este iniciaba abierto (`restaurantOpen = true`), impidiendo que el jugador inspeccionara el establecimiento o gestionara sus recursos con calma antes de recibir comensales.
- **Decisión**:
  1. `PrologueController` guarda incrementalmente cada hito en `SaveData` (`playerName`, `selectedPlayerCharacterID`, `selectedChefOutfit`, `prologueStep`). Al reiniciar, `Start()` reanuda directamente en el paso pendiente.
  2. Al completar el prólogo, se asigna `restaurantOpen = false`. El restaurante inicia cerrado y el jugador debe pulsar el botón de apertura conscientemente cuando esté listo.
  3. `CustomerManager.SpawnLoop()` adopta comprobación defensiva: no genera clientes si `RestaurantOperatingManager.Instance == null` o si `IsOpen == false`.
- **Alternativas consideradas**:
  1. Guardar todo únicamente al presionar el último botón del prólogo (riesgo de frustración y abandono si la app se suspende).
  2. Abrir el restaurante inmediatamente (abruma al jugador novato con clientes antes de entender la cocina).
  3. Persistencia incremental con arranque cerrado y apertura voluntaria.
- **Elegida**: 3 (Persistencia incremental con arranque cerrado).
- **Estado**: IMPLEMENTADA Y ACTIVA (Fase 7).

---

### DECISIÓN 027
- **Título**: Selección Interactiva de Ayudante, Menú de Personal (`StaffMenuUI`) y Rotación Dinámica con Exclusión en Pool de Clientes.
- **Problema**:
  1. La invitación del primer ayudante (`HelperIntroDialogUI`) auto-seleccionaba al primer amigo sin grid interactivo.
  2. Si el jugador posponía con "Ahora no", no existía interfaz dentro del juego para seleccionar o cambiar de ayudante más tarde.
  3. Al cambiar de ayudante, debía garantizarse que el nuevo ayudante fuera excluido de inmediato de los comensales y que el ex-ayudante reingresara al pool sin duplicaciones ni necesidad de reiniciar la escena.
- **Decisión**:
  1. En `HelperIntroDialogUI`, instanciar tarjetas interactivas reales en `characterGridContainer`. Deshabilitar amigos que estén visitando el restaurante como comensales en ese momento.
  2. Exigir selección activa del jugador antes de habilitar el botón "Confirmar" y permitir elegir entre uniforme `ChefBlack` y `ChefWhite`.
  3. Crear `StaffMenuUI` con acceso permanente desde el HUD mediante el botón "PERSONAL" (`HUDController.cs`). Permite ver al ayudante activo, alternar uniforme, despedirlo o relevarlo.
  4. La consulta del pool de clientes en `CustomerManager.SelectEligibleFriendAppearance()` se reevalúa en cada spawn leyendo `selectedPlayerCharacterID` y `selectedHelperCharacterID` de forma dinámica.
- **Alternativas consideradas**:
  1. Asignar un ayudante fijo no intercambiable. Descartada por limitar la experiencia social del elenco.
  2. Permitir que el mismo amigo sea ayudante y cliente a la vez. Descartada terminantemente por coherencia del mundo.
  3. Selector interactivo con fallback y gestión centralizada en `StaffMenuUI`.
- **Elegida**: 3 (Selector interactivo con gestión permanente en StaffMenuUI).
- **Estado**: IMPLEMENTADA Y ACTIVA (Fase 7.0.1).

---

### DECISIÓN 028
- **Título**: Locomoción Direccional 2D en 64 Frames, Supresión Definitiva de Teletransporte en Pathfinding y Limpieza Integral de Object Pool.
- **Problema**:
  1. Las spritesheets 4x16 contienen 16 filas con 64 frames en total. El pipeline previo solo exportaba acciones Down, dejando sin uso las filas de Up, Left, Right y acciones de cocina, pensamiento, recogida, servicio y celebración. Además, el Animator no recordaba la última dirección, volviendo siempre a `Idle_Down`.
  2. Si una mesa era inalcanzable por obstáculos o puertas bloqueadas, `CustomerController` finalizaba la caminata pero el ciclo forzaba `transform.position = assignedChair.GetSitPosition()`, sentando mágicamente al cliente.
  3. Al devolver comensales al pool, podían retener sprites o runtime animators de identidades previas.
- **Decisión**:
  1. `CharacterPipelineEditor.cs` genera los 16 clips dedicados por vestuario e instala BlendTrees `SimpleDirectional2D` para Idle, Walk y Cook. Los controladores de comensales y trabajadores alimentan `MoveX` y `MoveY` y retienen el último vector direccional cuando `Speed == 0`.
  2. `CustomerController.WalkToRoutine()` reporta `reachedChair`. Si no es alcanzable, libera la silla y reserva de mesa de inmediato, no teletransporta y despawnea al comensal tras caminar hacia la salida.
  3. `CustomerController.OnReturnToPool()` y `CharacterAppearanceController.ResetAppearance()` limpian todos los parámetros, triggers y dejan `spriteRenderer.sprite = null` y `runtimeAnimatorController = null`.
- **Alternativas consideradas**:
  1. Continuar con teletransporte de emergencia (desaconsejado: causa fallos visuales graves en gameplay).
  2. Crear solo clips Down (desperdicia el 75% del arte pixel art creado por el usuario).
  3. Pipeline completo de 16 filas con blend trees direccionales, cancelación segura de comensales y limpieza estricta de pool.
- **Elegida**: 3 (Pipeline completo de 16 filas, cancelación segura de comensales y limpieza estricta de pool).
- **Estado**: IMPLEMENTADA Y ACTIVA (Fase 7.0.1).

---

### DECISIÓN 029
- **Título**: Liberación Atómica de Reserva de Mesa (`CancelCustomerReservation`) y Protección Inviolable de Mesas Sucias / Limpieza.
- **Problema**:
  1. Si un comensal no lograba llegar a la silla por obstáculos de navegación, `ReleaseTableReference()` anulaba la referencia `assignedTable = null`, provocando que el posterior `ClearTable()` no se ejecutara y la mesa quedara perpetuamente reservada (`tableState = TableState.Reserved`).
  2. Si se llamaba a limpieza indiscriminadamente al salir, existía el riesgo de mutar mesas que ya estaban en `Dirty` o `Cleaning` hacia `Available` de forma prematura.
- **Decisión**:
  1. Crear `Table.CancelCustomerReservation(CustomerController customer)`. Esta función verifica si la mesa está `Dirty`, `Cleaning` o tiene `needsCleaning = true`, y en tales casos solo desasocia la referencia al cliente sin alterar el estado sucio.
  2. Si la mesa estaba en `Reserved` o `Available`, resetea `currentCustomer = null`, `isReserved = false`, `tableState = TableState.Available`, `currentOrder = null`, y desocupa todas las sillas de la mesa.
  3. En `CustomerController.cs`, ante cualquier fallo en alcanzar la silla o retiro prematuro, se retienen referencias en variables locales (`failedTable`, `failedChair`), se ejecuta `CancelCustomerReservation` atómicamente y luego se anulan las variables de instancia.
- **Alternativas consideradas**:
  1. Forzar `ClearTable()` sin condiciones (destruye el ciclo de Dirty / Cleaning de los camareros).
  2. Teletransportar al cliente a la mesa (rompe la inmersión visual y genera superposición de entidades).
  3. Método atómico de cancelación de reserva con guardia estricta para estados sucios.
- **Elegida**: 3 (Método atómico de cancelación de reserva con guardia defensiva).
- **Estado**: IMPLEMENTADA Y ACTIVA (Fase 7.0.2).

---

### DECISIÓN 030
- **Título**: Componente Reutilizable `CharacterCardUI`, Seguridad de Contratación sin Preselección y Cero Duplicación de Identidad Social.
- **Problema**:
  1. La preselección automática en `StaffMenuUI` (`pendingSelectedFriend = availableFriends[0]`) permitía confirmar la contratación de un comensal que estuviera activo dentro del restaurante.
  2. Si un amigo disponible era seleccionado y antes de pulsar Confirmar aparecía como cliente, ocurría una condición de carrera que permitía tener a la misma persona como ayudante y comensal.
  3. Las tarjetas en `HelperIntroDialogUI` ignoraban el data-binding si se utilizaba un prefab externo.
  4. Si todos los amigos elegibles ya estaban comiendo en el restaurante, `CustomerManager` recurría a la lista completa y duplicaba visualmente amigos en mesas distintas.
- **Decisión**:
  1. Crear `CharacterCardUI.cs` con método `Bind(character, isUnavailable, onSelected)` que controla imagen, nombre, etiqueta ("En restaurante"), interactabilidad y callbacks de manera uniforme tanto en prefabs como en instanciación por código.
  2. En `StaffMenuUI.LoadEligibleFriends()`, inicializar `pendingSelectedFriend = null` y deshabilitar el botón de confirmar hasta una selección explícita sobre una tarjeta habilitada.
  3. En `OnConfirmSelectionClicked()`, volver a validar en tiempo real `!CustomerManager.Instance.IsFriendCurrentlyCustomer()` para abortar si el amigo ingresó como cliente durante la navegación en el menú.
  4. Si `notInRestaurant.Count == 0`, `CustomerManager.SelectEligibleFriendAppearance()` retorna estrictamente `null`. El sistema utiliza el sprite/comportamiento legacy de `CustomerSO` y nunca clona la identidad de ningún amigo.
- **Alternativas consideradas**:
  1. Mantener auto-preselección y arriesgar duplicación de personajes en el restaurante.
  2. Bloquear totalmente la generación de clientes si el roster está lleno (podría vaciar el restaurante si el jugador no amplía el elenco).
  3. Requerir selección explícita, doble validación en tiempo real y fallback procedural a clientes legacy sin duplicar Friends.
- **Elegida**: 3 (Selección explícita, doble validación y cero duplicación social).
- **Estado**: IMPLEMENTADA Y ACTIVA (Fase 7.0.2).

---

### DECISIÓN 031
- **Título**: Idempotencia Absoluta en Pipelines de Animación con Destrucción Preventiva de Sub-Assets BlendTree.
- **Problema**:
  En Unity Editor, `AnimatorController.CreateBlendTreeInController()` crea sub-assets de tipo `BlendTree` en el archivo `.controller`. Al reconstruir el controlador borrando estados con `RemoveState()`, los sub-assets de BlendTree antiguos quedaban embebidos en el asset, acumulando objetos huérfanos con cada ejecución del pipeline y generando fuga de sub-assets.
- **Decisión**:
  En `CharacterPipelineEditor.BuildOutfitAnimator()`, antes de crear los 3 BlendTrees direccionales (`Idle_Tree`, `Walk_Tree`, `Cook_Tree`), se cargan todos los sub-assets del `.controller` mediante `AssetDatabase.LoadAllAssetsAtPath()` y se destruyen explícitamente aquellos de tipo `BlendTree` con `Object.DestroyImmediate(sub, true)`. Esto garantiza que el tamaño y contenido de los `.controller` sea 100% idéntico e invariable entre múltiples ejecuciones sucesivas.
- **Alternativas consideradas**:
  1. Borrar y recrear el `.controller` entero en cada ejecución (cambia el GUID del asset en `.meta`, rompiendo referencias en escenas y prefabs).
  2. Ignorar los sub-assets viejos (causa archivos `.controller` inflados y posible corrupción interna).
  3. Destruir selectivamente los sub-assets de BlendTree antes de reconstruir la máquina de estados.
- **Elegida**: 3 (Destrucción selectiva de sub-assets BlendTree garantizando preservación de GUID).
- **Estado**: IMPLEMENTADA Y ACTIVA (Fase 7.0.2).

---

### DECISIÓN 032
- **Título**: Validación Estricta de Outfits del Protagonista en Prólogo y Auto-Binding Canónico en Tarjetas de Personajes (`CharacterCardUI`).
- **Problema**:
  1. En `PrologueController.cs`, `UpdateOutfitDisplay()` mostraba los previews sin `allowCrossOutfitFallback: false` y no deshabilitaba los botones de trajes incompletos (e.g. `ChefWhite` en Andrés Arica, cuyo preview no existe).
  2. `OnOutfitChosen()` no verificaba `selectedCharacter.HasCompleteOutfit(outfit)`, permitiendo guardar trajes con assets faltantes.
  3. Si un prefab externo asignado a `characterCardPrefab` carecía de referencias asignadas en el Inspector, `Bind()` podía provocar excepciones de referencia nula o tarjetas mal vinculadas.
  4. En `OnEnterRestaurant()`, si la partida tenía `playerCharacterLocked == true` pero por un fallo de carga `selectedCharacter == null`, el código realizaba un fallback silencioso a "alex", mutando la identidad del protagonista previamente confirmada.
- **Decisión**:
  1. En `PrologueController.UpdateOutfitDisplay()`, calcular disponibilidad con `HasCompleteOutfit(outfit)` para `ChefBlack` y `ChefWhite`, deshabilitar botones según corresponda y usar `allowCrossOutfitFallback: false` en los previews (nunca mostrar un uniforme opuesto como fallback en la pantalla de selección).
  2. En `OnOutfitChosen()`, doble guarda que rechaza con `LogError` y aborta el guardado si el personaje o traje no es completo.
  3. En `CharacterCardUI`, implementar `HasValidReferences`, `TryAutoBindReferences()` con convención canónica de nombres de hijos ("Icon", "Name", "Status", "Button"), `Bind()` defensivo con retorno booleano `IsConfigured`, y método estático `CreateProceduralCard()` como fallback garantizado si el prefab externo falla.
  4. En `OnEnterRestaurant()`, si la partida tiene personaje bloqueado y `selectedCharacter == null`, abortar el ingreso al restaurante con error de datos, impidiendo mutar la identidad del protagonista a "alex".
- **Alternativas consideradas**:
  1. Asignar automáticamente un sprite temporal genérico a trajes incompletos (oculta deuda de arte y genera inconsistencias visuales).
  2. Permitir cross-outfit fallback en el prólogo (confunde al jugador mostrando ropa de un color distinto al seleccionado).
  3. Deshabilitar atuendos incompletos con validación estricta, auto-binding canónico defensivo y fallback procedural garantizado.
- **Elegida**: 3 (Deshabilitar atuendos incompletos y auto-binding canónico defensivo).
- **Estado**: IMPLEMENTADA Y ACTIVA (Fase 7.0.3).

---

### DECISIÓN 033
- **Título**: Resolución Determinista del Paso de Reanudación del Prólogo (`ResolveResumeStep`), Selección Explícita de Atuendo y Eliminación de Fallback Silencioso en Entrada al Restaurante (`CanEnterRestaurant`).
- **Problema**:
  1. Si un guardado reanudaba en `prologueStep = 5` con un uniforme que ya no estaba completo para el personaje actual, `Start()` reasignaba internamente `selectedOutfit` a una alternativa pero conservaba el paso 5. Al pulsar "Entrar al Restaurante", la alternativa se escribía en `SaveData.selectedChefOutfit` sin que el jugador la hubiese elegido explícitamente en la interfaz del Paso 4.
  2. En `OnEnterRestaurant()`, si `selectedCharacter == null`, existía la línea `selectedPlayerCharacterID = selectedCharacter != null ? selectedCharacter.characterID : "alex"`, lo cual permitía sobreescribir silenciosamente la identidad del protagonista por "alex" ante fallos de carga o desincronizaciones de guardado.
- **Decisión**:
  1. Implementar la función estática pura `PrologueController.ResolveResumeStep(SaveData save, CharacterSO selectedChar)`. Si `save.prologueStep == 5` pero el atuendo guardado no está completo para el personaje actual (`!selectedChar.HasCompleteOutfit(save.selectedChefOutfit)`), la función retorna estrictamente el Paso 4, forzando al jugador a reanudar en la pantalla de selección de uniforme sin alterar el archivo de guardado automáticamente.
  2. Implementar la función estática pura `PrologueController.CanEnterRestaurant(SaveData save, CharacterSO selectedChar, CharacterOutfit outfit, out string reason)` que valida de forma no destructiva:
     - `selectedChar != null` (rechazo categórico de nulos sin fallback a "alex").
     - Que si la partida está bloqueada (`playerCharacterLocked == true`), el ID del personaje seleccionado coincida estrictamente con `save.selectedPlayerCharacterID`.
     - Que el atuendo seleccionado esté 100% completo (`selectedChar.HasCompleteOutfit(outfit)`).
  3. En `OnEnterRestaurant()`, verificar `CanEnterRestaurant()` antes de persistir o cambiar de escena. Si no es válido, se emite `LogError` y se cancela la operación de forma segura. Se elimina definitivamente cualquier fallback silencioso hacia "alex".
  4. La variable de estado `outfitConfirmedThisSession` garantiza que solo pulsaciones de botón voluntarias en la sesión (o reanudaciones válidas en Paso 5) se consideren selecciones de atuendo confirmadas.
- **Alternativas consideradas**:
  1. Auto-asignar y guardar el uniforme alternativo en `Start()` sin interacción del usuario (riesgo de guardar atuendos no deseados por el jugador).
  2. Mantener el fallback a "alex" para evitar errores si `selectedCharacter` es nulo (riesgo crítico de corrupción de identidad de partidas guardadas).
  3. Resolver deterministamente el paso forzando el retorno al Paso 4 si el atuendo es inválido, exigir confirmación por UI y validar de forma estricta el ingreso al restaurante.
- **Elegida**: 3 (Resolución determinista, selección explícita y validación estricta de entrada sin fallback a Alex).
- **Estado**: IMPLEMENTADA Y ACTIVA (Fase 7.0.4).

---

### DECISIÓN 034
- **Título**: Identidad Visual, Living Main Menu, Ambient Character System y UI Design System Reutilizable (Fase 7.UI).
- **Problema**:
  1. La interfaz gráfica previa de Main Menu y Prólogo resultaba excesivamente técnica, rectangular y plana, sin transmitir la identidad acogedora ("cozy") de una villa campestre.
  2. El menú de inicio carecía de vida ambiental previa a la interacción.
  3. No existía un sistema estandarizado de tokens de diseño, Safe Area para pantallas con notch/islas dinámicas ni reglas de componentes para garantizar que las Fases 7.1, 8, 9 y 10 compartan la misma identidad visual.
- **Decisión**:
  1. **Separación de Lógica y Presentación**: Crear `MainMenuVisualController.cs` para gestionar animaciones, transiciones de paneles, fondo inmersivo y el prompt "Toca para comenzar", manteniendo intacta la lógica operativa de `MainMenuController.cs`.
  2. **Aislamiento Total de Gameplay para Actores Ambientales**: El sistema `AmbientCharacterSpawner` y sus componentes `AmbientCharacterActor` son estrictamente decorativos. No acceden ni mutan `SaveData`, `CustomerManager`, `WorkerManager` ni roles de personajes.
  3. **Rutas Peatonales y Waypoints vs Coordenadas Aleatorias**: Prohibir `Random.Range` para posicionar personajes en pantalla. Emplear `AmbientPath` y `AmbientWaypoint` sobre calzadas y plazas de la ilustración para evitar que aparezcan sobre tejados, agua o botones interactivos.
  4. **Vestuario Casual Exclusivo (`rnormal`)**: Los actores ambientales usan exclusivamente ropa normal casual (`rnormal` y `movimientos_rnormal`). Quedan vetados los uniformes de chef (`rnchef`, `rbchef`) en la ambientación del menú.
  5. **Object Pooling Liviano**: Reutilizar instancias de `AmbientCharacterActor` mediante un pool dedicado para garantizar 60 FPS estables sin recolección de basura (GC) en dispositivos móviles.
  6. **Protección Safe Area Obligatoria**: Implementar `SafeAreaController.cs` para aislar los paneles interactivos de bordes curvos, notches y barras de navegación en iOS y Android, permitiendo que el fondo de la Villa cubra la pantalla completa (`AspectRatioFitter`).
  7. **Design System Reutilizable**: Documentar en `UI_DESIGN_SYSTEM.md` la paleta cálida (Madera, Crema, Pergamino, Verde, Naranja tostado), métricas táctiles (mínimo 48 px), tiempos de microanimación (0.15–0.25s) y directrices DO/DON'T como estándar obligatorio para Fases 7.1 a 10.
  8. **Cero Generación de Arte por IA en Runtime o Código**: Preservar estrictamente los assets originales y la ilustración oficial sin generación artificial ni sobrescritura de PNGs de Friends.
- **Alternativas consideradas**:
  1. Rediseñar la UI directamente dentro de cada script de gameplay sin desacoplar presentación ni estandarizar tokens (genera inconsistencia y deuda técnica).
  2. Usar coordenadas aleatorias libres para personajes en el menú (alto riesgo visual de glitches y personajes flotando sobre elementos inadecuados).
  3. Crear un sistema de diseño estandarizado con separación modular de presentación, rutas predefinidas, pooling ambiental, Safe Area y persistencia aislada.
- **Estado**: IMPLEMENTADA Y ACTIVA (Fase 7.UI).

---

### DECISIÓN 035
- **Título**: Rediseño Visual del Prólogo (`03_Prologue.unity`), Continuidad Visual de la Villa, Overlay Atmosférico y Desacoplamiento de Presentación (`PrologueVisualController.cs`).
- **Problema**:
  1. La escena del prólogo (`03_Prologue.unity`) empleaba paneles rectangulares azulados y un fondo plano que desconectaba al jugador de la experiencia inmersiva iniciada en el Living Main Menu.
  2. Al pasar de `01_MainMenu` a `03_Prologue`, se perdía la continuidad escénica con la plaza y entorno de la Villa.
  3. Los cambios de paso no disponían de animaciones suaves de revelación visual, y las transiciones hacia el restaurante carecían de un fundido gradual que previniera saltos abruptos.
- **Decisión**:
  1. **Continuidad Visual Persistente**: Utilizar la misma ilustración oficial de la Villa (`villa_del_chef_main_menu_background.png`) como fondo inmersivo en `03_Prologue.unity` mediante `AspectRatioFitter` configurado en `AspectMode.EnvelopeParent` (estrategia Cover).
  2. **Overlay Atmosférico Equilibrado**: Incorporar un `AtmosphericOverlay` con `ColorOverlayDark` (`#120904`, alpha 0.42) que oscurece sutilmente la escena para permitir la lectura impecable de los paneles y tipografías sin ocultar la Villa de fondo.
  3. **Desacoplamiento Estricto de Lógica y Presentación**: `PrologueController.cs` se mantiene como la única fuente de verdad funcional (nombre, selección de personaje, validación estricta de vestuario, `ResolveResumeStep` y `CanEnterRestaurant`), mientras que `PrologueVisualController.cs` gestiona exclusivamente el fondo, el overlay atmosférico, las microanimaciones de apertura (`AnimatePanelOpen`: alpha 0->1, scale 0.96->1 en 0.20s) y el fundido suave de salida (`TransitionToScene`).
  4. **Comunicación por Eventos Minimal**: `PrologueController` expone el evento estático `OnStepChanged(int step)`, permitiendo que `PrologueVisualController` reaccione animando el panel activo sin acoplamientos rígidos ni interferencia con tests unitarios.
  5. **Estética Coherente con UIDesignTheme**: Todos los paneles adoptan fondos de pergamino cálido (`ColorParchment`), títulos en madera oscura (`ColorTextDark`), botones con alturas táctiles mínimas de 48 px y colores semánticos (`ColorAccentWarm` para avanzar, `ColorSuccess` para confirmar y entrar, `ColorDanger` para volver).
- **Alternativas consideradas**:
  1. Modificar directamente `PrologueController.cs` para inyectar lógica de corrutinas de animación y colores (acoplamiento nocivo que pondría en riesgo las 9 pruebas de integración).
  2. Dejar el prólogo con fondo negro genérico (ruptura visual inaceptable tras el Living Main Menu).
  3. Crear un controlador visual dedicado (`PrologueVisualController`), con fondo persistente de la Villa, overlay atmosférico y evento desacoplado.
- **Elegida**: 3 (Controlador visual dedicado con fondo continuo de la Villa y desacoplamiento por eventos).
- **Estado**: IMPLEMENTADA Y ACTIVA (Fase 7.UI.D).

---

### DECISIÓN 036
- **Título**: Pipeline Canónico de Spritesheets 4x16, Normalización Geométrica de Orden Visual y Animación por Software en UI Image (`AmbientSpriteAnimator.cs`).
- **Problema**:
  1. Los actores del Living Main Menu (`AmbientCharacterActor`) mostraban el preview estático frontal (`normalPreview`) en lugar de reproducir la animación real de caminata y microacciones de sus spritesheets `movimientos_rnormal.png`.
  2. Las spritesheets de personajes fueron concebidas bajo la especificación canónica: 1 PNG, 4 columnas x 16 filas = 64 frames (4 frames por fila), fondo transparente, orden visual descendente de arriba hacia abajo (Fila 0 = Idle Down, Fila 1 = Walk Down ... Fila 15 = Celebrate). Sin embargo, las coordenadas internas de textura en Unity sitúan el origen (0,0) en la esquina inferior izquierda. Por tanto, leer los frames sin normalización explícita invierte verticalmente la totalidad de las animaciones.
  3. Ni `AssetDatabase.LoadAllAssetsAtPath()` ni el orden interno de nombres numéricos garantizan el ordenamiento visual exacto.
  4. Los componentes `Animator` nativos de Unity están diseñados para animar `SpriteRenderer.sprite`, mientras que los actores del Living Main Menu habitan dentro de un `Canvas` y renderizan sobre `UnityEngine.UI.Image.sprite`.
- **Decisión**:
  1. **Normalización Geométrica de Orden Canónico (`CharacterAnimationUtility.GetCanonicalSprites`)**:
     Se implementa una función pura que ordena cualquier conjunto de sub-sprites importados basándose estrictamente en su geometría real:
     - 1º: Y DESCENDENTE (la primera fila visual está arriba en la imagen).
     - 2º: X ASCENDENTE (de izquierda a derecha en cada fila).
     - Resultado garantizado: `canonical[0]` es la celda superior izquierda (IdleDown frame 0) y `canonical[63]` es la celda inferior derecha (Celebrate frame 3).
  2. **Validación Dimensional Estricta en Pipeline**:
     - Antes de procesar un spritesheet, se valida `textureWidth % 4 == 0` y `textureHeight % 16 == 0`.
     - Si no se cumple, se prohíbe el corte aproximado o fraccionario, emitiendo warning descriptivo y manteniendo el asset sin mutaciones.
     - Si el asset ya cuenta con 64 sub-sprites y geometría correcta, se preserva el archivo `.meta` sin regeneración innecesaria.
  3. **Mapeo Canónico de Estados y Filas Oficiales**:
     - Row 0 (frames 0..3): Idle Down (frente/rostro).
     - Row 1 (frames 4..7): Walk Down.
     - Row 2 (frames 8..11): Idle Up (espalda).
     - Row 3 (frames 12..15): Walk Up.
     - Row 4 (frames 16..19): Idle Left (perfil izquierdo).
     - Row 5 (frames 20..23): Walk Left.
     - Row 6 (frames 24..27): Idle Right (perfil derecho).
     - Row 7 (frames 28..31): Walk Right.
     - Rows 8..11 (frames 32..47): Cook Down, Cook Up, Cook Left, Cook Right.
     - Row 12 (frames 48..51): Think.
     - Row 13 (frames 52..55): Pickup.
     - Row 14 (frames 56..59): Carry / Serve.
     - Row 15 (frames 60..63): Celebrate.
  4. **Persistencia en CharacterSO**:
     - Campo serializado `Sprite[] normalMovementSprites = new Sprite[64]` y método `GetMovementFrames(AmbientAnimationState)` que entrega los 4 sprites correspondientes al estado.
  5. **Animador Liviano por Software (`AmbientSpriteAnimator.cs`)**:
     - Componente desacoplado que actualiza directamente `Image.sprite` utilizando `Time.deltaTime` sin allocations por frame.
     - Frecuencias de cuadro estandarizadas: Idle (4 FPS), Walk (8 FPS), Think (5 FPS), Celebrate (8 FPS).
  6. **Memoria Direccional y Desplazamiento Sincronizado**:
     - Al caminar, `delta = endPos - startPos` determina la orientación cardinal (mostrando perfil derecho para WalkRight, perfil izquierdo para WalkLeft, espalda para WalkUp y frente para WalkDown).
     - Se elimina cualquier inversión artificial de escala (`localScale.x = -1`) dado que la spritesheet posee filas independientes para Left y Right.
     - Al frenar en waypoints o pausas, el personaje retiene su última orientación (WalkLeft -> IdleLeft; WalkRight -> IdleRight), evitando revertir siempre a IdleDown.
  7. **Tratamiento Canónico de Casos Ambiguos**:
     - `juan` (`movimientos.png`) se preserva como AMBIGUOUS sin asignación forzada a normalMovementSprites, recurriendo defensivamente al fallback de `normalPreview` con emisión de warning único.
- **Elegida**: Especificación canónica 4x16 completa, normalización geométrica Y desc / X asc, animador liviano en Image y memoria direccional.
- **Estado**: IMPLEMENTADA Y ACTIVA (Fase 7.UI.C.1).

---

### DECISIÓN 037
- **Título**: Calibración Visual Crítica, Bounding Box Estable y Exclusión Estricta de Fallback Estático en Actores Ambientales del Main Menu.
- **Problema**:
  1. En el Living Main Menu, los personajes ambientales aparecían visualmente como miniaturas o puntos imperceptibles (~19-27 px de altura en pantallas 1080p), rompiendo la presentación estética y haciendo ininteligible la animación frame a frame.
  2. La causa raíz fue la conjunción de un contenedor genérico arbitrario (`72x72 px`) con `preserveAspect = true` aplicado sobre celdas de aspecto ancho (ej. 256x96 px o 181x136 px), lo que colapsaba la altura efectiva a una fracción mínima, sumado a un factor de profundidad excesivo.
  3. Existía el riesgo de vibración, cambio de altura y saltos de pivote si el `RectTransform` cambiaba de tamaño entre frames o llamaba a `SetNativeSize()` durante la reproducción.
  4. Los personajes ambiguos o sin 64 frames (como `juan`) recurrían a un fallback de `normalPreview` estático mientras se desplazaban, lo cual contradecía el objetivo visual de un pueblo con personajes vivientes animados.
- **Decisión**:
  1. **Altura Lógica Calibrada en Canvas (`nearVisualHeight` y `farVisualHeight`)**:
     - Se define una altura visual objetivo en píxeles: `nearVisualHeight = 125 px` (~110–140 px) para el primer plano y `farVisualHeight = 85 px` (~75–95 px) para el fondo de la plaza.
     - Clamps duros de seguridad: `minVisualHeight = 75 px`, `maxVisualHeight = 140 px`. Ningún actor puede convertirse en un punto microscópico bajo ninguna circunstancia.
  2. **Bounding Box Estable y Sin Vibración**:
     - Al inicializar el actor, se lee la relación de aspecto del primer frame canónico (`aspect = cellW / cellH`).
     - El tamaño del contenedor (`rectTransform.sizeDelta`) y del `Image` hijo se calcula una única vez: `baseHeight = nearVisualHeight` y `baseWidth = baseHeight * aspect`.
     - El pivot se ancla permanentemente en la base inferior centrada `(0.5, 0)` para que los pies no salten.
     - Prohibición absoluta de llamar a `SetNativeSize()` durante la animación o en Update.
  3. **Escala por Profundidad Y Proporcional**:
     - Las rutas transitan entre `nearY = -450f` (primer plano) y `farY = -120f` (fondo de la plaza).
     - La escala uniforme `rectTransform.localScale = (depthScale, depthScale, 1f)` varía suavemente entre 1.0f (125 px) y 0.68f (85 px), garantizando legibilidad total.
  4. **Eliminación Total del Fallback a Preview en Main Menu**:
     - En `AmbientCharacterSpawner`, `LoadAvailableFriends()` y `GetAvailableCandidates()` solo admiten `CharacterSO` con `HasCanonicalMovementSprites == true` (18 Friends verificados).
     - Personajes ambiguos o incompletos (`juan`) son formalmente excluidos del pool ambiental del Main Menu con registro de advertencia única.
     - En `AmbientCharacterActor.Initialize()`, cualquier intento de inicializar con un personaje no canónico aborta y devuelve el actor al pool, prohibiendo la exhibición de imágenes estáticas en rutas de caminata.
  5. **Telemetría de Depuración en Pantalla**:
     - Opción `debugAmbientCharacters` en `AmbientCharacterSpawner.cs` que despliega un panel GUI con IDs activos, estado de animación, dirección cardinal, altura visual calculada y factor de escala.
- **Elegida**: Altura lógica controlada (125 px / 85 px), Bounding Box fijo con pivot inferior (0.5, 0), exclusión estricta de preview en menú y suite de 16 pruebas automatizadas.
- **Estado**: IMPLEMENTADA Y ACTIVA (Fase 7.UI.C.1 - Calibración Visual).

---

### DECISIÓN 038
- **Título**: Normalización Derivada No Destructiva de Spritesheets y Corrección de Integridad de Frames (Fase 7.UI.C.1B).
- **Problema**:
  1. En pruebas visuales reales de `01_MainMenu`, los personajes cambiaban fotogramas pero se observaban cuerpos fragmentados, cabezas o torsos desalineados y partes de extremidades cortadas.
  2. La causa raíz fue la desalineación entre el tamaño físico de los PNG originales y los slices en los archivos `.meta`:
     - Muchas hojas poseen dimensiones no divisibles exactamente por 4x16 (ej. Amaro `724x2172` donde la altura de celda es `135.75 px`). Al utilizar un slicing rígido previo (basado en `683x2048` con celdas de `128 px`), el error se acumulaba progresivamente hasta desplazar la grilla en 124 px en las filas inferiores, cortando a los personajes por la mitad.
     - Hojas como Alex (`1024x1536`) y Andrés Arica tenían a los personajes dibujados agrupados hacia el centro (`x=191..839`), de modo que una partición uniforme naive en 4 columnas (`1024 / 4 = 256 px`) cortaba directamente el cuerpo del personaje en `x=256`.
  3. No se podía sobrescribir destructivamente el arte original en `Assets/_Projet/Art/Characters/Friends/` ni modificar los PNGs fuente del propietario.
  4. La condición `normalMovementSprites.Length == 64` no garantizaba por sí sola la integridad anatómica del cuerpo dentro de cada frame.
- **Decisión**:
  1. **Principio de No Destrucción (READ-ONLY Source)**:
     - Los archivos PNG originales en `Assets/_Projet/Art/Characters/Friends/**/movimientos_rnormal.png` y sus `.meta` permanecen estrictamente de solo lectura (0 modificaciones, 0 reemplazos).
  2. **Pipeline de Normalización Derivada en `Generated/`**:
     - Las hojas procesadas se guardan en `Assets/_Projet/Generated/CharacterSprites/{friend}/movimientos_rnormal_normalized.png`.
     - Sus dimensiones derivadas son estrictamente múltiplos exactos de 4 columnas y 16 filas (`W % 4 == 0`, `H % 16 == 0`), garantizando divisiones enteras exactas para el grid de sub-sprites.
  3. **Extracción por Proporción Acumulada y Detección de Gutters**:
     - En el PNG fuente, cada celda se analiza con proporciones acumuladas para no perder píxeles fraccionarios.
     - Se detectan los gutters transparentes inter-personajes para evitar el corte por clustering.
     - Se calcula el tamaño máximo de celda necesaria (`norm_cell_w`, `norm_cell_h`) sin aplicar ningún tipo de reescalado o remuestreo destructivo (0 bilinear, 0 bicubic, 0 distorsión).
  4. **Colocación Bottom-Center con Padding Transparente**:
     - Cada sprite original se copia pixel a pixel en una celda transparente derivada alineado a la base inferior centrada (`x = (norm_w - src_w)//2`, `y = norm_h - src_h`).
     - Las diferencias de 1 px por redondeo se compensan mediante padding transparente puro sin deformar el arte.
  5. **Importador Unity y Configuración de Textura**:
     - `TextureType = Sprite (2D and UI)`, `SpriteMode = Multiple`, `FilterMode = Point (no filter)`, `Compression = None`, `MipMaps = False`, `AlphaIsTransparency = True`.
     - Sub-sprites cortados con grilla regular exacta (64 sprites por hoja) y pivot Bottom-Center `(0.5, 0.0)`.
  6. **Actualización de CharacterSO**:
     - Los 18 `CharacterSO` de Friends elegibles en `Resources/Characters/` se actualizan para referenciar los 64 sprites derivados en `Generated/CharacterSprites/`.
     - `juan` permanece como ambiguo sin hoja generada ni asignación.
  7. **Herramienta de Auditoría y Verificación**:
     - `CharacterFrameAuditWindow.cs` (`Tools > Villa del Chef > Characters > Audit Normal Movement Frames`) permite previsualizar visualmente los 64 frames organizados por filas de animación y generar Contact Sheets de QA.
     - Pruebas automatizadas en `AmbientCharacterSystemTest.cs` ampliadas a 23 tests (Tests 17 a 23 validan geometría, divisibilidad, conteo de 64 sprites, pivot inferior y vínculos en CharacterSO).
- **Elegida**: Normalización no destructiva en carpeta `Generated/` sin remuestreo de píxeles, proporción acumulada + gutters, grid regular exacto y ventana de auditoría visual.
- **Estado**: IMPLEMENTADA Y ACTIVA (Fase 7.UI.C.1B).

---

### DECISIÓN 039
- **Título**: Calibración Per-Character, Auditoría Celda a Celda 2D, Separación ActorRoot/VisualRoot y Manejo de Geometrías Heterogéneas (Fase 7.UI.C.1D).
- **Problema**:
  1. **Evidencia del Propietario**: Tras validación interactiva, el propietario confirmó mediante capturas y videos que frames de ciertos personajes aparecían desmembrados (ej. zapatos en la parte superior del frame, torso/cabeza en la parte inferior, y vacío en el centro).
  2. **Causa Raíz Descubierta en Auditoría Profunda**:
     - Las spritesheets fuente **no son físicamente homogéneas** ni todas poseen 16 filas de 4 columnas.
     - **Alex (`1024x1536`)**: Físicamente posee **13 filas reales** de ~115 px por personaje ($13 \times 116 \approx 1508\text{ px}$). Forzar 16 filas a $96\text{ px}$ por corte hacía que el primer corte cayera en $Y=100$ (en mitad de las piernas), mutilando los pies y metiéndolos arriba en la fila 1.
     - **Andrés Arica (`1024x1536`)**: Físicamente posee **10 filas reales** de ~137 px por personaje ($10 \times 137 = 1370\text{ px}$). Forzar 16 filas mutilaba severamente la anatomía.
     - **Amaro y grupo `724x2172`**: Tienen 16 filas reales, pero en celdas como la fila 0 los pies terminan en $Y=139$ y la cabeza de la fila 1 empieza en $Y=141$. Un corte horizontal rígido a $Y=136$ (división $2172/16$) rebanaba 4 px de zapatos en la fila 0 y los montaba sobre la cabeza de la fila 1.
     - **Diego Serena (`941x1672`)**: Posee resolución no estándar con 16 filas de alturas variables (entre 89 y 110 px).
  3. **Prohibición de Sobrescribir Fuentes**: Prohibido alterar los PNG originales de `Assets/_Projet/Art/Characters/Friends/`.
- **Decisión**:
  1. **Pipeline de Calibración Per-Friend (`CharacterSpriteExtractionProfile`)**:
     - Se prohíbe cualquier configuración global compartida. Cada Friend posee su propio perfil ScriptableObject persistente en `Assets/_Projet/Generated/CharacterProfiles/{friend}_sprite_profile.asset`.
     - Guarda: `characterID`, `sourceWidth`, `sourceHeight`, `frameCount`, `frameRects[64]`, `frameContentBounds[64]`, `frameOffsets[64]`, `globalVisualOffset`, `bodyReferenceHeight`, `bodyReferenceWidth`, `baselineY`, `visualScaleCorrection`, `validationStatus`.
  2. **Extracción y Validación 2D de Cuerpo Humano Completo**:
     - Cada celda se aísla encontrando los valles de separación exactos entre pies y cabezas.
     - Se extrae el bounding box cerrado del cuerpo humano completo (cabeza, pelo, gorra, torso, brazos, piernas, zapatos, accesorios) con margen de seguridad (padding de 6-8 px).
     - Se implementa verificación automatizada de integridad: se valida que ningún frame posea vacíos en el centro del cuerpo (`min middle pixels > 5`) ni toque indebidamente los bordes.
     - **Resultado Matemático**: 1,114 frames extraídos en las 18 carpetas de `Assets/_Projet/Generated/CharacterFramesV2/` con **0 errores de corte (0 cuerpos cortados)**.
  3. **Respeto a las Filas y Frames Reales**:
     - Amaro, Andrea, Bastian, Belial, Benja Bacaba, Carlos, Conny, Dafne, Dana, Diego Serena, Diego Vallenar, Duvan, Erin, Jorge, Mario y Maty Hermano: 16 filas (64 frames).
     - Alex: 13 filas físicas (52 frames limpios).
     - Andrés Arica: 10 filas físicas (40 frames limpios).
     - Juan: Excluido estrictamente del pool ambiental por carecer de `movimientos_rnormal.png`.
  4. **Separación Arquitectónica Lógica vs Visual**:
     ```text
     AmbientCharacterActor
     ├── ActorRoot (RectTransform: posición de suelo de los pies, pivot (0.5, 0), escala de profundidad)
     └── VisualRoot (RectTransform: localPosition = profile.globalVisualOffset, sizeDelta = visualSize)
         └── CharacterImage (Image: sprite actual)
     ```
     - La ruta de caminata mueve única y exclusivamente `ActorRoot`.
     - Cambiar frames del 0 al 63 o modificar `visualOffset` **jamás altera la posición de `ActorRoot`**.
  5. **Calibración de Escala en Runtime por `ReferenceBodyPixelHeight`**:
     - En lugar de usar `sprite.rect.height` (que incluye márgenes transparentes), `AmbientCharacterActor` escala según la altura corporal real: `scale = targetBodyHeight / profile.bodyReferenceHeight`.
     - Esto homogeneiza visualmente a todos los amigos a ~120-125 px en primer plano y ~80-90 px al fondo de la plaza, sin importar si su PNG fuente es de 1024x1536 o 724x2172.
  6. **Eliminación de Frames Dañados**:
     - Todos los frames fragmentados o erróneos generados en iteraciones previas fueron borrados completamente de disco antes de la regeneración limpia.
  7. **Ventana de Auditoría `CharacterFrameAuditWindow` V2**:
     - Inspección de frame individual con métricas anatómicas y override manual persistente.
     - Modo "Animation Row" para visualizar los 4 frames de una fila simultáneamente y corroborar la estabilidad de los pies.
     - Catálogo Contact Sheet completo.
- **Elegida**: Perfil independiente por personaje, extracción 2D anatómica contorneada, respeto a filas reales, separación ActorRoot/VisualRoot y suite ampliada a 32 pruebas automatizadas.
- **Estado**: IMPLEMENTADA Y ACTIVA (Fase 7.UI.C.1D).


---

### DECISIÓN 040: Calibración Quirúrgica por Píxel para Carlos (15 Filas), Diego Serena (Corte Asimétrico), Diego Vallenar y Mario
- **Fecha**: 2026-09-24
- **Contexto**:
  Tras la validación visual del propietario donde 14 amigos resultaron visualmente perfectos, se reportaron mutilaciones de pies y piernas en Carlos, Diego Serena, Diego Vallenar y Mario.
- **Decisión Técnica**:
  1. **Aceptar la heterogeneidad de Carlos**: Carlos no posee 16 filas sino 15 filas reales (60 frames). Se elimina el frame amputado forzado y se genera una spritesheet normalizada de 15 filas ($464 	imes 2280$ px).
  2. **Corte Asimétrico por Columna en Diego Serena**: En la transición de la fila 13 a 14, la columna 1 extiende sus zapatos hasta $Y=1481$, mientras que las otras columnas terminan en $Y=1475$. Se corta individualmente por celda para no cercenar los zapatos de la fila 13 ni la cabeza de la fila 14.
  3. **Ampliación de Ventana de Valles en Diego Vallenar y Mario**: Se identifican los intervalos de 0 píxeles alfa sólido ($>128$) a lo largo de toda la altura para ubicar los cortes exactamente en los espacios vacíos inter-filas, erradicando cualquier corte sobre zapatos o cabello.
  4. **Flexibilización de `HasCanonicalMovementSprites`**: Se actualiza la comprobación a `>= 32` frames (8 filas de locomoción en 4 direcciones cardinales) en lugar de exigir estrictamente 64, habilitando el soporte nativo de Carlos (60 frames), Alex (52 frames) y Andrés Arica (40 frames).
- **Consecuencias**:
  - Los 18 personajes amigos ahora poseen frames 100% íntegros de pies a cabeza sin extremidades amputadas ni flotantes.
  - La compilación en C# mantiene 0 errores y 0 advertencias.
  - Se mantiene la prohibición estricta de push a Git hasta la confirmación visual del propietario.

- **Addendum DECISIÓN 040**: Refabricación de Frames 32 a 43 y 56 a 59 de Mario:
  - En lugar de forzar un torso de medio cuerpo contra el suelo, se fusiona anatómicamente con las piernas correspondientes a la orientación cardinal. La altura corporal de Mario pasa de 98 px amputados a 110-111 px íntegros y proporcionados en todos sus estados de animación.
  - Para todo personaje futuro, remitirse a `Assets/_Projet/Documentation/SPRITESHEET_INGESTION_GUIDE.md` donde se establece la metodología obligatoria de anclaje dual (cuerpo completo vs medio cuerpo) y segmentación per-columna.

---

### DECISIÓN 041: Unificación Jerárquica de `Image` en `VisualRoot` y Erradicación de Cajas Blancas UI
- **Fecha**: 2026-09-24
- **Contexto**:
  Al ejecutarse el Main Menu en PlayMode, los personajes animados aparecían con una caja blanca rectangular opaca como tarjeta de fondo. La causa fue la creación concurrente de dos componentes `Image`: uno dentro de `VisualRoot` en `Awake()`, y otro directamente en `AmbientActor` dentro de `CreateNewActor()`. Al quedar el primero huérfano sin sprite, Unity UGUI renderizaba un quad blanco detrás del personaje.
- **Decisión Técnica**:
  1. **Autoridad Única de Jerarquía**: `AmbientCharacterSpawner.CreateNewActor()` delega totalmente la gestión visual a `AmbientCharacterActor`, eliminando la creación duplicada de `CharacterImage`.
  2. **Invisibilidad Defensiva ante Sprite Nulo**: `AmbientCharacterActor` y `AmbientSpriteAnimator` establecen `image.enabled = (image.sprite != null);`. Si un actor no tiene sprite asignado, el componente `Image` permanece deshabilitado, imposibilitando físicamente que Unity pinte un cuadro blanco.
  3. **Auto-Purga de Huérfanos**: `EnsureVisualHierarchy()` destruye automáticamente cualquier otro `Image` que no sea el asignado oficialmente a `characterImage`.
- **Consecuencias**:
  - Los personajes caminan transparentes y limpios sobre el arte de fondo de la plaza de la villa, sin artefactos blancos.
  - Cero dependencias adicionales ni impacto en rendimiento (60 FPS móviles intactos).

---

### DECISIÓN 042: Sistema Semántico de Animación de Personajes y Política Estricta Walk / Idle Only en Living Main Menu (Fase 7.UI.C.1E)
- **Fecha**: 2026-09-25
- **Contexto**:
  En el Living Main Menu (`01_MainMenu`), los peatones ambientales ejecutaban gestos esporádicos o aleatorios (como pensar, celebrar o simular acciones de cocina) sin justificación contextual, rompiendo la sensación de una plaza viva y tranquila donde los transeúntes simplemente caminan o reposan. Además, existía acoplamiento a índices numéricos de frames (ej. 28..31) en controladores de UI/gameplay.
- **Decisión Técnica**:
  1. **Contrato Semántico Universal (`CharacterAnimationResolver`)**:
     - Centralización absoluta de la resolución de animaciones a partir de `CharacterAction` (`Idle, Walk, Cook, Think, Pickup, CarryServe, Celebrate`) y `CharacterDirection` (`Down, Up, Left, Right`).
     - Mapeo estricto e invariable según el contrato canónico de 64 frames:
       - 0–3: Idle Down, 4–7: Walk Down, 8–11: Idle Up, 12–15: Walk Up
       - 16–19: Idle Left, 20–23: Walk Left, 24–27: Idle Right, 28–31: Walk Right
       - 32–35: Cook Down, 36–39: Cook Up, 40–43: Cook Left, 44–47: Cook Right
       - 48–51: Think, 52–55: Pickup, 56–59: CarryServe, 60–63: Celebrate
     - Prohibición estricta de números mágicos de frames en controladores de gameplay o UI.
  2. **Política Estricta para Main Menu (`AmbientAnimationPolicy.WalkIdleOnly`)**:
     - En `01_MainMenu`, los actores ambientales ÚNICAMENTE pueden ejecutar `Walk` e `Idle`.
     - Prohibición explícita de `Think`, `Celebrate`, `Cook`, `Pickup`, `CarryServe` y microacciones aleatorias. Estas animaciones quedan disponibles en el resolver para el Restaurante y Comensales futuros, pero son filtradas por la whitelist en el menú principal.
     - Erradicación total de `Random.value`/`Random.Range` para decidir acciones visuales. El azar sólo se utiliza para selección de personaje, ruta, pequeña variación de velocidad y tiempos de espera naturales.
  3. **Ciclo Determinista de Locomoción y Reposo**:
     - Ciclo oficial: `SPAWN -> WALK -> WAYPOINT -> IDLE (WAIT) -> WALK -> ... -> EXIT -> POOL`.
     - Orientación derivada matemáticamente del vector de movimiento del segmento actual (`delta.x`, `delta.y`).
     - Al llegar a un waypoint o detenerse, se retiene la última orientación cardinal (`WalkRight` -> `IdleRight`, etc.) durante una pausa configurable de reposo (`idlePauseMin = 0.5s`, `idlePauseMax = 1.5s`).
  4. **Continuidad de Animación sin Reset Artificial**:
     - `AmbientSpriteAnimator.Play()` verifica si el estado solicitado es idéntico al actual; de ser así, preserva el avance de frames y el timer acumulado, garantizando transiciones suaves e ininterrumpidas entre waypoints consecutivos alineados.
  5. **Safety Assert en Editor**:
     - `#if UNITY_EDITOR`: Si un actor ambiental en modo `WalkIdleOnly` recibe una solicitud de acción prohibida, emite `Debug.LogError` descriptivo y la sustituye defensivamente por `Idle`.
  6. **Reset Profundo en Object Pool**:
     - `DeactivateAndReset()` resetea acción a `Idle`, dirección a `Down`, timers, animador y rutas previas para garantizar que ningún actor reaparezca con residuos de animaciones especiales.
- **Consecuencias**:
  - El Main Menu proyecta una atmósfera serena, orgánica y pulida de plaza pública.
  - El gameplay posterior del restaurante queda completamente desacoplado y listo para aprovechar el catálogo semántico de animaciones.
  - Suite de pruebas de ambientación ampliada de 32 a 43 pruebas automatizadas (43/43 PASSED).


---

### DECISIÓN 043: Integridad de Locomoción Continua y Tipología Transit vs Stop Waypoints (Fase 7.UI.C.1F)
- **Fecha**: 2026-09-25
- **Contexto**:
  La revisión de video del propietario evidenció que los peatones del Main Menu caminaban "a impulsos", deteniéndose en seco en cada giro o punto técnico, alternando espuriamente entre Walk e Idle, y reiniciando la zancada de las piernas al frame inicial en cada segmento, creando una sensación de deslizamiento o paso entrecortado.
- **Decisión Técnica**:
  1. **Tipología Explícita de Waypoint (`AmbientWaypointType`)**:
     - `Transit`: Modifica la dirección o curvatura del camino sin detener al actor, sin cambiar a Idle, sin reiniciar frame ni timer de animación y sin alterar velocidad.
     - `Stop`: Detención intencional (`shouldPause = true`). El actor pasa a reposo (`Idle`), espera la duración configurada (`pauseDuration`) y reanuda la marcha.
  2. **Continuidad de Cadencia de Zancada (`AmbientSpriteAnimator.cs`)**:
     - Al doblar en un Transit Waypoint, el animador preserva la fase de las piernas (`currentFrameIndex % 4`) y el temporizador fraccionario, produciendo el ciclo humano natural: Abre -> Cierra -> Abre (paso contrario) -> Cierra -> Repite.
  3. **Auditoría de 18 Friends**:
     - Se certificó que los 18 Friends poseen 4 sprites válidos y distintos en las 4 direcciones cardinales (0 ciclos estáticos A-A-A-A).
  4. **Contrato Canónico Estricto de 64 Frames (Sección 52)**:
     - `CharacterSO.HasCanonicalMovementSprites` exige exactamente 64 frames no nulos. Hojas de 32 frames son formalmente rechazadas como canónicas. Diseños celulares heterogéneos (Alex y Andrés Arica) son validados por `IsAmbientEligible`.
  5. **Cinemática Uniforme**:
     - La velocidad de marcha (46–50 unidades de Canvas/s con factor 0.95x–1.05x) se asigna una sola vez al spawn y permanece constante en todos los segmentos de la ruta.

---

### DECISIÓN 044: Coreografía Peatonal, Rutas Curadas, Zonas de Exclusión y Perspectiva de Profundidad (Fase 7.UI.C.2)
- **Fecha**: 2026-09-25
- **Contexto**:
  En `01_MainMenu`, los peatones atravesaban visualmente el pilón de agua y monumento de la fuente central de la plaza, así como kioscos laterales de fondo. Asimismo, no se apreciaba variación continua de escala al caminar entre planos de profundidad.
- **Decisión Técnica**:
  1. **Zonas Prohibidas (`AmbientObstacleZone`)**:
     - Estructura geométrica con pruebas de intersección segmento-rectángulo y contención de puntos.
     - Zonas delimitadas:
       - Fuente Central y Escultura: `Rect(-340, -425, 680, 435)`.
       - Kiosco Cocina Chilena: `Rect(-960, -240, 410, 480)`.
       - Puesto de Mercado: `Rect(550, -240, 410, 460)`.
  2. **4 Rutas Curadas Deterministas**:
     - `Front_Promenade_LtoR`, `Front_Promenade_RtoL`, `Cocina_Chilena_To_Plaza`, `Market_To_Plaza`.
     - Todas las rutas bordean los obstáculos sólidos con 0 intersecciones matemáticas certificadas.
  3. **Escala Continua y Monotónica de Profundidad**:
     - Escala calculada en cada frame en función de la coordenada Y:
       - `nearVisualHeight = 125 px` en `nearY = -450`
       - `farVisualHeight = 85 px` en `farY = -120`
       - Near/Far ratio = 0.68.
     - Garantía estricta de monotonía: ningún personaje crece al alejarse hacia el fondo.
  4. **Y-Sorting en Tiempo Real**:
     - `AmbientCharacterSpawner.LateUpdate()` actualiza la jerarquía de hermanos (`SetSiblingIndex`) según coordenada Y descendente: los personajes más cercanos en primer plano siempre se dibujan delante de los del fondo.
  5. **Herramienta del Editor de Auditoría de Rutas**:
     - Menú `Tools > Villa del Chef > Main Menu > Audit Ambient Routes` para verificación automatizada en cualquier momento del desarrollo.
