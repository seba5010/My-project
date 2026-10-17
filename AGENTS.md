# AGENTS.md — Villa del Chef

> **Contexto para Agentes de IA**: Este documento es la guía técnica oficial para cualquier agente (Antigravity, etc.) o desarrollador que trabaje en el repositorio **Villa del Chef**. Contiene la arquitectura del proyecto, la relación entre subsistemas, convenciones de código, flujos de trabajo en Unity y estado actual del desarrollo.

---

## 1. Resumen del Proyecto

- **Nombre**: Villa del Chef
- **Género**: Simulación de Gestión de Restaurante + Farming (Granja) + Construcción (Tycoon / Cozy 2D)
- **Estilo Visual**: Pixel Art 2D (PPU = 16, FilterMode = Point, No Compression)
- **Plataforma Objetivo**: Mobile (Android / iOS) y PC (Standalone)
- **Motor**: Unity 2022.3+ (o superior) con 2D Template
- **Repositorio**: `sebastian123431/villa-del-chef`

---

## 2. Reglas Críticas del Proyecto (IMPORTANTE)

1. **Git & LFS**:
   - **NO** usar Git LFS para imágenes (`.png`), audios (`.wav`, `.mp3`) ni assets estándar del proyecto.
   - La cuenta de GitHub tiene límite de cuota LFS alcanzado.
   - Todos los assets visuales son pixel art ligero (~6 MB en total), por lo que Git estándar los maneja perfectamente sin superar el límite de 100 MB por archivo.
2. **Estructura de Carpetas**:
   - Todo el código, assets y escenas de nuestro juego residen estrictamente dentro de **`Assets/_Projet/`**.
   - No crear scripts ni carpetas huérfanas en la raíz de `Assets/`.
   - La carpeta `Assets/_Drop/` es una zona de intercambio para nuevos packs de sprites descargados.
3. **Manejo de Pixel Art**:
   - Todo Sprite importado debe tener: `TextureType = Sprite (2D and UI)`, `SpriteMode = Single` o `Multiple`, `Pixels Per Unit = 16`, `Filter Mode = Point (no filter)`, `Compression = None`.
   - La herramienta automatizada `PixelArtAssetPostprocessor.cs` aplica esto automáticamente al importar.
4. **Ingesta y Calibración de Spritesheets de Personajes**:
   - **NUNCA** asumir geometría homogénea ni 64 frames fijos para todos los personajes. Consultar siempre `Assets/_Projet/Documentation/SPRITESHEET_INGESTION_GUIDE.md`.
   - Para animaciones de medio cuerpo (cocina, bandejas), **NUNCA** anclar la cintura al suelo; se debe realizar recomposición anatómica con las piernas de reposo manteniendo la altura erguida de la cabeza.
   - En hojas con columnas desalineadas (ej. Diego Serena), usar segmentación per-columna.
   - Generar e inspeccionar siempre la tira de QA visual (`Temp/QA_V2/{nombre}/qa_strip_{nombre}.png`) con línea guía roja en el piso antes de autorizar cualquier cambio.
   - **PROHIBIDO** hacer commit o push a Git sin revisión visual y autorización expresa del usuario.
5. **Prohibición Estricta de Modificaciones Visuales Masivas No Solicitadas (Regla de Oro de Arte)**:
   - **NUNCA** reemplazar, alterar o rediseñar masivamente sprites existentes (ingredientes base, platillos preparados, fases de cocción o elementos del mundo) por iniciativa propia ni mediante scripts automáticos en lote.
   - **ÚNICAMENTE** se pueden intervenir, rediseñar o mejorar sprites si el usuario lo solicita explícitamente o si envía una captura de pantalla (pantallazo) del asset específico pidiendo su mejora.
   - Si un asset ya cuenta con un pixel art original detallado, característico y funcional (por ejemplo, ingredientes como `ing_choclo`, `ing_palta`, `ing_vienesa`, `rec_humita`), está **terminantemente prohibido** sobreescribirlo con plantillas genéricas. Los assets no solicitados deben preservarse intactos.
6. **Prohibición Estricta de Diseños Excesivamente Simples o Planos (Estándar de Calidad Pixel Art)**:
   - **DIRECTIVA EXPRESA DEL USUARIO**: El usuario ha estipulado taxativamente que **NO QUIERE DISEÑOS MUY SIMPLES**, planos, monocolor o de aspecto geométrico rudimentario tipo "placeholder".
   - Todo asset visual que se cree, mejore o intervenga (decoraciones urbanas, mobiliario, edificaciones, herramientas, estaciones o elementos del entorno) debe cumplir con un estándar premium de pixel art cozy:
     - **Volumen y Modelado 3D**: Sombras degradadas, medios tonos, luces y reflejos especulares direccionales coherentes (luz desde arriba a la izquierda).
     - **Paleta Rica**: Mínimo de 4 a 6 tonos bien calibrados por material (madera, hierro forjado, bronce/latón, tela, piedra, etc.).
     - **Micro-detalles y Texturas**: Inclusión de remaches, herrajes, biseles, vetas de madera, nervaduras, ranuras y rebordes que aporten profundidad tangible.
     - **Sombra de Contacto**: Todo objeto asentado en el suelo debe proyectar su sombra de oclusión ambiental/contacto para no flotar.
     - **Contratos Pixel Art**: PPU = 16, FilterMode = Point (no filter), Compression = None.
7. **Estándar Canónico de Pixel Art Culinario y Alimentos (Referencia 'Completo Italiano' - 64x64 Isométrico 3D)**:
   - **DIRECTIVA EXPRESA DEL USUARIO (MANDATORIA PARA TODA IMAGEN DE ALIMENTOS O MATERIALES)**:
     - El usuario ha ordenado explícitamente que **TODAS LAS IMÁGENES DE RECETAS, PLATOS, MATERIALES E INGREDIENTES** (presentes y futuras) deben tener **la misma calidad, densidad de píxeles, textura y diseño tridimensional que el Completo Italiano** (`Assets/_Projet/Art/Food/InUse/PreparedDishes/rec_completo_italiano.png`).
     - **Especificaciones Técnicas Obligatorias del Pipeline de Alimentos**:
       - **Resolución y Geometría**: Sprites finales de 64x64 píxeles en formato RGBA, renderizados con supersampling (canvas 256x256 reescalado con Lanczos de alta fidelidad).
       - **Perspectiva Isométrica 3/4**: Ángulo picado superior-frontal que exhiba volumen, profundidad y capas de ingredientes.
       - **Presentación Gastronómica Tradicional Chilena**:
         - *Platos de Olla, Guisos y Cazuelas*: Paila de greda chilena horneada con brillo vidriado y oclusión cóncava interior.
         - *Sándwiches, Completos y Frituras*: Canastilla plástica roja tradicional con papel mantequilla encerado a cuadros blancos y rojos.
         - *Cortes de Carne, Pescados y Tablas*: Tabla artesanal de madera noble (nogal/roble) con cantos biselados 3D y brillo perimetral.
         - *Postres y Cremas*: Cuencos cerámicos glaseados o vasos de cristal con refracción y reflejos luminosos.
       - **Paleta y Sombreado**: Mínimo de 5 a 8 tonos por material. Sombra de oclusión ambiental suave en la base (`draw_shadow`), medios tonos apetitosos y destellos especulares en jugos, mayonesa o vidriados.
       - **Micro-detalles Sensoriales**: Inclusión de vapor caliente ascendente (`draw_steam_wisps`), cintas de mayonesa en zigzag ondulado, queso fundido elástico con burbujas tostadas, granos de choclo, cilantro fresco picado y costras doradas.
       - **Contrato de Importación en Unity**: `TextureType = Sprite (2D and UI)`, `SpriteMode = Single`, `Pixels Per Unit = 16`, `Filter Mode = Point (no filter)`, `Compression = None`.
8. **Prohibición Absoluta de Diseños Geométricos o Rudimentarios en Vegetación y Entorno (Precedente Taxativo del 'Árbol de Pimientos')**:
   - **DIRECTIVA EXPRESA, INFLEXIBLE Y TAXATIVA DEL USUARIO**: El usuario ha ordenado explícitamente: *"ese arbol de pimientos esta horrible porfavor dale ese nivel de detalle como se hizo con el completo y documenta porfavor que este tipo de imples en si no la aceptare porfavor"*.
   - **QUEDA ESTRICTAMENTE PROHIBIDO** crear, proponer o introducir árboles, arbustos, flores o cualquier elemento del entorno que consista en formas geométricas primitivas (círculos o elipses planas de color uniforme, troncos como palitos rectos, hojas tipo cerdas de cepillo o patrones simplistas de tipo 'placeholder'). **ESTE TIPO DE IMPLEMENTACIONES NO SERÁ ACEPTADO BAJO NINGUNA CIRCUNSTANCIA**.
   - **Estándar Botánico Patrimonial Exigido (Paridad Total con Completo Italiano)**:
     - **Resolución y Supersampling**: Mínimo 4x de resolución interna en canvas de dibujo (ej. 256x384 para árboles de 64x96 px) reescalado con filtro Lanczos de alta fidelidad.
     - **Riqueza Cromática**: Mínimo de 1.500 a 2.500 colores únicos degradados por asset vegetal (el nuevo `decor_arbol_pimiento.png` cuenta con 2.474 colores únicos).
     - **Volumen y Anatomía Real**:
       - *Tronco y Raíces*: Troncos añosos retorcidos con volumen cilíndrico 3D, corteza profundamente surcada con estrías oscuras, labios de luz en nudos leñosos y poderosas raíces que emergen y se aferran al suelo.
       - *Copa y Follaje Llorón*: Silueta asimétrica orgánica (nunca domos esféricos monótonos), masas foliares modeladas con luces direccionales (arriba a la izquierda) y sombras oclusivas inferiores, ramas leñosas visibles que abrazan los grupos de hojas, y guías péndulas lloronas en cascada con micro-hojas pinadas plumosas.
       - *Frutos y Flores*: Racimos orgánicos péndulos con bayas esféricas 3D (como la pimienta rosa del *Schinus molle* con sombra carmín, cuerpo coral y destellos especulares blancos).
       - *Sombra de Contacto*: Elipse suave de oclusión ambiental proyectada sobre el pavimento o césped.

---

## 3. Estructura de Directorios (`Assets/_Projet`)

```text
Assets/_Projet/
├── Art/
│   ├── Characters/         # Sprites de Jugador, Clientes, Trabajadores, NPCs
│   ├── Construction/       # Paredes, Suelos, Puertas, Ventanas
│   ├── Environment/        # Tilesets de terreno, césped, caminos
│   ├── Exterior/           # Vallas, huertos, cultivos
│   ├── Food/               # Ingredientes crudos y platos preparados
│   ├── Furniture/          # Mesas, Sillas, Mostradores, Estaciones de cocina
│   ├── UI/                 # Iconos, botones, paneles, fondos
│   └── _Unused_Library/    # Banco de iconos y assets listos para clasificar
├── Audio/
│   ├── Music/              # Música de fondo ambiental / cozy
│   └── SFX/                # Sonidos de monedas, cocción, level up, etc.
├── Prefabs/
│   ├── Characters/         # Prefabs de Clientes y Trabajadores con IA
│   ├── Construction/       # Prefabs de muros y suelos
│   ├── Crops/              # Prefabs de parcelas de cultivo
│   ├── Furniture/          # Prefabs de mesas, sillas, delivery counter
│   ├── Kitchen/            # Prefabs de estaciones de cocina (horno, parrilla, etc.)
│   └── UI/                 # Modales, HUDs, flotantes
├── Resources/              # ScriptableObjects cargables en tiempo de ejecución
│   ├── Crops/
│   ├── Furniture/
│   ├── Ingredients/
│   ├── Quests/
│   ├── Recipes/
│   └── Stations/
├── Scenes/
│   ├── 00_Boot.unity       # Inicializa managers persistentes y salta a MainMenu
│   ├── 01_MainMenu.unity   # Título, botón jugar, opciones
│   └── 02_Restaurant.unity # Escena principal del juego (Gameplay loop)
├── ScriptableObjects/      # Definiciones de datos (Data-Driven Architecture)
└── Scripts/                # Código fuente C#
    ├── Building/           # Sistema de cuadrícula (Grid) y modo construcción
    ├── Cooking/            # Lógica de estaciones de cocina y platos
    ├── Core/               # GameEvents, GameManager, Bootstrap, Boot
    │   └── Editor/         # Herramientas y generadores de Unity Editor
    ├── Customers/          # Máquina de estados de clientes
    ├── Economy/            # Monedas, gemas y mercado de compra/venta
    ├── Farming/            # Parcelas, siembra, crecimiento, cosecha
    ├── Input/              # Touch móvil, gestos de cámara (pinch/pan)
    ├── Inventory/          # Gestión de inventario e ítems
    ├── Managers/           # Audio, Misiones, Recetas, Tutorial, Trabajadores
    ├── Progression/        # Niveles del restaurante, experiencia y desbloqueos
    ├── Restaurant/         # Mesas, sillas y mostradores
    ├── Save/               # Sistema de persistencia en JSON
    ├── ScriptableObjects/  # Clases de definición SO (RecipeSO, CropSO, etc.)
    ├── UI/                 # Controladores de interfaz y Safe Area
    ├── Utilities/          # Pathfinding en grilla (A*)
    └── Workers/            # Controladores de IA de empleados
```

---

## 4. Arquitectura y Patrones de Software

### 4.1. Desacoplamiento por Eventos (`GameEvents.cs`)
En lugar de acoplar referencias directas entre scripts, los sistemas emiten y escuchan eventos estáticos de C#:
- `OnGoldChanged(int newGold)`, `OnGemsChanged(int newGems)`
- `OnDishPrepared(DishInstance dish)`, `OnDishDelivered(DishInstance dish)`
- `OnCropHarvested(CropSO crop, int amount)`
- `OnCustomerServed(CustomerController customer)`
- `OnLevelUp(int newLevel)`
- `OnQuestCompleted(QuestSO quest)`

### 4.2. Inicialización y Bootstrap (`RestaurantBootstrap.cs`)
Si una escena de gameplay se ejecuta sola en el editor sin pasar por `00_Boot`:
- `RestaurantBootstrap.cs` detecta los managers faltantes (`SaveManager`, `GridManager`, `BuildManager`, `EconomyManager`, `FarmingManager`, `CustomerManager`, `WorkerManager`, `RecipeManager`, `InventoryManager`, etc.) y los instancia dinámicamente con configuración MVP funcional por defecto.

### 4.3. Persistencia de Datos (`SaveManager.cs` y `SaveData.cs`)
- Almacenamiento local mediante serialización JSON en:
  `Application.persistentDataPath/villadelchef_save.json`
- Guarda: oro, gemas, nivel, XP, inventario de ingredientes y platos, estado de parcelas (tipo de cultivo, tiempo restante), objetos colocados en la grilla y misiones completadas.
- Soporta guardado automático periódico y guardado en `OnApplicationPause`/`OnApplicationQuit`.

### 4.4. Entrada y Soporte Móvil (`TouchInputManager.cs` y `CameraController2D.cs`)
- Diseñado para pantallas táctiles móviles con soporte retroactivo para ratón en PC.
- Arrastre con un dedo/clic para paneo de cámara.
- Gesto de pellizco (Pinch-to-zoom) con dos dedos o rueda del ratón para zoom orthographic con límites suaves.
- `SafeAreaFitter.cs` ajusta los Canvas a notches e islas dinámicas en dispositivos iOS y Android.

### 4.5. Elenco Social Dinámico (Friends)
- Todos los personajes de `Assets/_Projet/Art/Characters/Friends/` forman el elenco social dinámico del juego.
- En cada partida:
  - 1 Friend es elegido como **Protagonista (Player)** (Uniforme de chef negro o blanco).
  - 1 Friend es contratado como **Ayudante (Helper/Worker)** (Uniforme de chef negro o blanco).
  - **Todos los Friends restantes** forman el pool principal de **Clientes** que visitan el restaurante como comensales con ropa normal casual (`rnormal` + `movimientos_rnormal`).
- **Regla Canónica del Ayudante y Prohibición de Dummies en Restaurante (DIRECTIVA EXPRESA)**:
  - El ayudante del restaurante **DEBE ser siempre uno de los personajes creados por el usuario** (`Assets/_Projet/Art/Characters/Friends/` / `Resources/Characters/`), nunca un dummy o NPC procedimental inventado por el sistema.
  - Si el jugador no ha contratado un ayudante aún, **NO se debe instanciar ningún NPC dentro de la cocina**.
  - **Preservación del 'Mono' / Tomas**: El sprite y asset del mono (`worker_helper.png`, `npc_tomas.png`, `worker_tomas.asset`) **NO se debe borrar**; queda reservado en el repositorio para un uso futuro (ej. evento, NPC de la villa o tienda externa).
- **Regla de Exclusión Dinámica**: El Player y el Helper activo están excluidos del pool de clientes. Si el helper cambia, el helper anterior vuelve a ser cliente elegible y el nuevo pasa a ser helper.
- **Separación de Responsabilidades**: `CharacterSO` define la apariencia e identidad visual. `CustomerSO` define el comportamiento de juego (arquetipo, paciencia, propina, reputación, XP).

### 4.6. Capacidad de Mesas y Comensales (Mecánica de Dimensiones y Sillas)
El tamaño físico de una mesa en la cuadrícula (`GridManager`) dicta estrictamente la **capacidad máxima de comensales** (`Capacity` / `maxDinersCapacity`) y la cantidad de sillas adyacentes vinculables:
- **Mesa Bistró Pequeña (1x1)**: Capacidad para **1 a 2 comensales**. Diseñada para clientes individuales o parejas en citas rápidas. Admite hasta 2 sillas en lados opuestos o adyacentes.
- **Mesa Estándar de Comedor / Redonda / Terraza (2x2)**: Capacidad para **hasta 4 comensales**. Superficie de 64x64 px (2x2 casillas de grilla). Permite colocar y enlazar automáticamente hasta 4 sillas alrededor de su perímetro (Norte, Sur, Este, Oeste).
- **Mesa Larga / Banquete Familiar (3x2 o 4x2)**: Capacidad para **6 a 8 comensales**. Diseñada para grupos comensales numerosos (`CustomerPartyController`) que asisten juntos al restaurante.
- **Lógica de Vinculación Automática (`AutoDetectAdjacentChairs` / `AutoDetectAdjacentTable`)**: Al colocar o mover una mesa o silla en el modo construcción (`BuildManager`) o al inicializar la escena (`Table.Start`), el sistema escanea el perímetro exterior contiguo en la grilla y asocia las sillas automáticamente a la mesa más cercana hasta agotar su capacidad física. Si la mesa se retira o destruye, las sillas se desvinculan limpiamente.

---

### 4.7. Mobiliario y Estaciones de Cocina Multidireccionales
- **Desacoplamiento Estricto de Rotación 2D**:
  - **NUNCA** rotar GameObjects de mobiliario o estaciones en el eje Z (`Quaternion.Euler(0, 0, Z)`) para orientarlos en el restaurante. En perspectiva top-down / isométrica 3/4, una rotación de 180° pone los muebles de cabeza (patas arriba) y hace flotar las sombras de suelo.
  - La rotación lógica en grilla (`GridObject.rotation = 0, 90, 180, 270`) debe comunicarse mediante `GridObject.ApplyRotationVisuals(rotation)`, manteniendo siempre `transform.rotation = Quaternion.identity` e intercambiando el sprite activo en el `SpriteRenderer` (`spriteFront`, `spriteBack`, `spriteSideRight`) con `sr.flipX = true` para orientaciones hacia el oeste (270°).
- **Convención Canónica de Nombres y Estándar de Sprites**:
  - Todo mueble o estación debe contar con 3 variantes de sprite:
    - `[nombre].png` (Frente / 0° / Sur)
    - `[nombre]_back.png` (Espalda / 180° / Norte)
  - PPU Estricto: Sillas, Mesas, Estaciones de Cocina, Muebles y Mostradores: `PPU = 32` (escala uniforme 1.0 idéntica para mobiliario de comedor y cocina). NPCs: `PPU = 100`.
- **Auto-Facing Inteligente de Sillas (`Chair.UpdateChairFacing`)**:
  - Las sillas adyacentes a una mesa detectan automáticamente la posición del centro de la mesa y adoptan la orientación cardinal correspondiente (la silla al sur se orienta de espaldas a la cámara mirando hacia la mesa; las sillas laterales se orientan de perfil; la silla al norte mira de frente hacia el sur).
- **Extensión de Nuevos Muebles**: Al crear cualquier nuevo ScriptableObject derivado de `FurnitureSO` o `StationSO`, es obligatorio enlazar sus sprites frontales, traseros y laterales en el Inspector o vía código antes de instanciarlos en escena.

---

### 4.8. Ambientación Territorial y Urbanismo Patrimonial de Vicuña (Valle de Elqui, IV Región)
- **Marco Territorial y Casona Gastronómica del Jugador**:
  - El restaurante del jugador está situado en el casco histórico de **Vicuña** (Valle del Elqui, IV Región de Coquimbo), frente al paseo peatonal de la **Plaza de Armas (Plaza Gabriela Mistral)**, delimitada por las calles San Martín y Gabriela Mistral.
  - Se prohíbe el uso de asfalto moderno genérico o mobiliario urbano estadounidense. El entorno debe respetar la identidad colonial y rural elquina:
    - **Calzada de Adoquines de Río (`road_cobblestone_elqui.png`, PPU 16)**: Piedra volcánica y andesita con juntas de tierra y textura mineral.
    - **Paseo Peatonal y Vereda Colonial (`floor_vereda_vicuna.png`, PPU 16)**: Baldosas cerámicas de terracota/arenisca con biseles y solera de piedra.
    - **Torre Bauer Monumental (`decor_torre_bauer.png`, 64x128 px, PPU 16)**: Hito iconográfico de madera de pino oregón rojo bermellón, molduras blancas y reloj alemán de cuatro esferas, emplazado en la perspectiva norte de la calle contigua.
    - **Faroles Coloniales Elquinos (`street_lamp_vicuna.png`, 32x64 px, PPU 16)**: Faroles de hierro forjado negro con linterna hexagonal y luz cálida dorada a lo largo del paseo peatonal.
    - **Pircas y Vegetación del Elqui (`decor_pirca_elqui.png`, `decor_planter_bougainvillea.png`)**: Muros de piedra seca tradicional elquina y jardineras de greda con buganvilias fucsias exuberantes.
- **Walkability y Colisiones**: Todos los elementos decorativos urbanos deben preservar el corredor libre hacia el portal de doble puerta (`Entrance_DoubleDoors`) para garantizar el flujo sin obstáculos de comensales y empleados.

## 5. Herramientas del Editor (Menú Superior en Unity)

Dentro de la barra de menú de Unity, bajo **`Tools > Villa del Chef/`**:

1. **`Setup ALL Scenes (Boot, Menu, Restaurant)`**:
   - Genera automáticamente los assets pixel art procedimentales.
   - Configura los ScriptableObjects en `Assets/_Projet/Resources`.
   - Construye y configura las escenas con toda la jerarquía de cámaras, canvas y managers.
2. **`Import & Organize Assets from _Drop`**:
   - Descomprime archivos `.zip` en `Assets/_Drop/` y clasifica imágenes en las carpetas de arte adecuadas según palabras clave.
3. **`Populate ScriptableObjects Database`**:
   - Crea o actualiza todos los ScriptableObjects (recetas, ingredientes, cultivos, muebles, etc.) con balance de precios y tiempos.

---

## 6. Estado Actual de Implementación

| Sistema | Estado | Detalles |
| :--- | :--- | :--- |
| **Núcleo & Escenas** | ✅ Completo | 3 escenas operativas (`00_Boot`, `01_MainMenu`, `02_Restaurant`). |
| **Economía & Monedas** | ✅ Completo | Monedas de oro, gemas, mercado de compras y venta (`EconomyManager`, `MarketUI`). |
| **Cocina (Cooking)** | ✅ Completo | Estaciones de cocina configurables, temporizadores, verificación de ingredientes, output de platos (`CookingStation`, `DishInstance`, `CookStationUI`). |
| **Granja (Farming)** | ✅ Completo | Siembra, etapas visuales de maduración, recolección al inventario (`CropPlot`, `FarmingManager`). |
| **Clientes (Customers)** | ✅ Completo | Spawn periódico, búsqueda de mesa/silla libre, pedido, consumo, propina y retirada (`CustomerController`, `CustomerManager`). |
| **Trabajadores (Workers)** | ✅ Completo | Empleados contratables que transportan platos y asisten en tareas (`WorkerController`, `WorkerManager`). |
| **Construcción & Grid** | ✅ Completo | Cuadrícula 2D, colocación de muebles, validación de ocupación (`GridManager`, `BuildManager`, `BuildUI`). |
| **Progresión & Misiones**| ✅ Completo | Niveles 1-50, curva de XP, misiones principales y secundarias (`ProgressionManager`, `QuestManager`, `QuestUI`). |
| **Tutorial Onboarding** | ✅ Completo | Pasos guiados interactivos para nuevos jugadores (`TutorialManager`, `TutorialUI`). |
| **Guardado (Save/Load)** | ✅ Completo | Guardado y carga robusta en JSON con fallback de datos (`SaveManager`, `SaveData`). |

---

## 7. Próximos Pasos Recomendados para Futuros Agentes

1. **Expansión de Arte y Animaciones**:
   - Reemplazar sprites generados procedimentalmente con hojas de sprites animadas en `Assets/_Projet/Art/Animations/`.
2. **Audio & Música**:
   - Añadir más pistas de audio ambientales y efectos de sonido en `Assets/_Projet/Audio/`.
3. **Mini-juegos de Cocina**:
   - Implementar QTEs (Quick Time Events) táctiles opcionales al cocinar para obtener platos con calidad "Estrella Dorada".
4. **Optimización Móvil**:
   - Probar build en Android (APK) y verificar rendimiento a 60 FPS con Sprite Atlases (`.spriteatlasv2`).
