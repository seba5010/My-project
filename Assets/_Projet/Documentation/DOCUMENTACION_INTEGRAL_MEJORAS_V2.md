# DOCUMENTACIÓN INTEGRAL — MEJORAS V2 Y SISTEMAS DEL RESTAURANTE
## Villa del Chef — Actualización Canónica 2026

---

## 1. Resumen Ejecutivo de las Mejoras Implementadas

En esta fase de desarrollo se abordaron dos grandes bloques de requisitos funcionales, estéticos y arquitectónicos, garantizando paridad total con los estándares canónicos del proyecto:

1. **Mejora 1: Requisito Obligatorio de Pequeños Electrodomésticos sobre Mesas y Mesones**:
   - Integración de equipos de cocina pequeños (microondas, batidoras, jugueras, licuadoras, tostadoras y freidoras) situados sobre superficies de trabajo reales (`Worktops`), en lugar de flotar o colocarse directamente en el suelo como equipos grandes de pie.
   - Proporciones coherentes con el chef y ayudante, visuales multi-direccionales y preservación de colisionadores físicos en grilla 2D.
2. **Mejora 2: Teléfono de la Villa V2 (Fidelidad Maqueta Canónica `01_Vista_Interfaces_Telefono.png`)**:
   - Reconstrucción completa del sistema de smartphone dentro del juego, abarcando las 5 pantallas oficiales del diseño de arte:
     1. **Acceso Rápido HUD**: Placa de madera noble y latón con smartphone iluminado y contador reactivo de paquetes listos.
     2. **Inicio del Teléfono**: Marco de smartphone moderno con notch, barra de estado (WiFi, reloj 10:30, batería), cuadrícula 3x2 de apps con sombras y badge numérico, y banner panorámico de la casona elquina.
     3. **Tienda Online**: Barra de lukas/CLP, catálogo con pestañas de categorías (`Todos`, `Verduras`, `Carnes`, `Despensa`), selector de modo de entrega (Inmediata +25% vs Enviar como paquete al buzón +5 🪙) y botón verde de compra rápida.
     4. **Música**: Reproductor oscuro estilo Spotify con portada 'Café y Amigos', barra de progreso con tiempos (1:24 / 3:52), controles circulares (Shuffle, Anterior, Play/Pausa grande, Siguiente, Repetir), slider de volumen al 70%, tarjeta YouTube Music y tarjeta Radio Local (GTA Self Radio).
     5. **Chat Social**: Cabecera con avatar de Sofía 'En línea', hilo de conversación con burbujas de diálogo (blancas y verde salvia), barra de entrada de texto con botón de envío persistente en `SaveData`, y mini-perfil de comensal.
     - *Pantallas secundarias*: 'Mis Pedidos' (paquetes en camino y retiro de compras) y 'Mi Perfil' (tarjeta de reputación y saldo).
3. **Música Dual Sin Servidor Externo**:
   - **Opción 1: Control Remoto de Spotify** (Estilo PlayStation / Spotify Connect): Control de la aplicación oficial en segundo plano mediante URI y Android Intents, sin extraer audio ilegalmente ni violar Términos de Servicio.
   - **Opción 2: Radio Local GTA** (Self Radio Offline): Carga y reproducción de canciones `.mp3`, `.wav` y `.ogg` arrastradas por el usuario a la carpeta del sistema `RadioLocal`.
4. **Auditoría Técnica y Hardening de Bugs**:
   - Detección y solución de 7 errores de compilación por falta de `Active` en `ApplianceWorkstation.cs`.
   - Prevención de `NullReferenceException` con la propiedad segura `Shop => EnsureShop()`.
   - Prevención de toques fantasma con `CanvasGroup`.
   - Caching de transformaciones de colisionadores para evitar lag de PhysX 2D en cada frame.
   - Restauración obligatoria de la música ambiental del restaurante en el ciclo de vida `OnDestroy()`.

---

## 2. Mejora 1: Electrodomésticos sobre Superficies de Trabajo

### 2.1. Clasificación Data-Driven (`KitchenModuleRules.cs`)
En [`KitchenFurniturePresentation.cs`](file:///d:/escritorio/My%20project/Assets/_Projet/Scripts/Building/KitchenFurniturePresentation.cs), se añadió la clase de reglas:
- **`IsCountertop(FurnitureSO f)`**: Detecta automáticamente si el mueble corresponde a un electrodoméstico de sobremesa (`batidora`, `juguera`, `licuadora`, `microondas`, `tostadora`, `tostador`, o estaciones con tipo de elaboración específico).
- **`IsTall(FurnitureSO f)`**: Identifica equipos verticales de pie (`refrigerador`, `congelador`).
- **`Dimensions(FurnitureSO f)`**: Modela la huella en casillas de grilla (1x1, 2x1, 3x1 para mesa de entrega).

### 2.2. Presentación Visual Compuesta (`KitchenFurniturePresentation.cs`)
- Cuando un equipo es clasificado como de sobremesa (`IsCountertop == true`), el script instancia y gestiona dinámicamente dos capas visuales:
  1. **`Worktop`**: Módulo base de mesón de preparación (reutilizando `station_mesaamasado` con sprites direccionales front/back/side coherentes).
  2. **`KitchenVisual`**: El electrodoméstico en sí, escalado en un factor proporcional (~66%–90% del tamaño de celda) y situado a una altura vertical anclada en el borde superior del mesón (`topOffset`).
- **Optimización de Rendimiento**: Se implementó una comprobación por caché (`lastSprite`, `lastRot`, `lastCell`). `Refresh()` solo aplica cambios geométricos si la rotación, el sprite o el tamaño de la grilla cambian, eliminando la modificación innecesaria de `BoxCollider2D.size` cada frame.

### 2.3. Lógica Unificada y Persistencia (`ApplianceWorkstation.cs`)
- Cada estación de sobremesa cuenta con el componente [`ApplianceWorkstation.cs`](file:///d:/escritorio/My%20project/Assets/_Projet/Scripts/Cooking/ApplianceWorkstation.cs), que actúa como fachada unificada hacia la interfaz de cocina [`CookStationUI.cs`](file:///d:/escritorio/My%20project/Assets/_Projet/Scripts/UI/CookStationUI.cs).
- **Persistencia en Partida**: Los trabajos en curso de licuado, tostado o cocción se guardan en `SaveData.applianceJobs`, registrando coordenadas, segundos restantes, tipo de receta e ingredientes.

---

## 3. Mejora 2: Teléfono de la Villa V2

### 3.1. Arquitectura de Componentes
El teléfono opera mediante cuatro componentes desacoplados e instanciados dinámicamente en tiempo de ejecución:

| Componente | Ruta del Archivo | Responsabilidad Principal |
| :--- | :--- | :--- |
| **`PhoneUIController.cs`** | `Assets/_Projet/Scripts/UI/` | Construcción de las 5 pantallas canónicas, animaciones de apertura/cierre, Safe Area móvil y listeners de botones. |
| **`PhoneShopService.cs`** | `Assets/_Projet/Scripts/Phone/` | Catálogo de ingredientes, cálculo de recargos (inmediato vs paquete), cobro en CLP/lukas y buzón de pedidos. |
| **`SpotifyRemoteBridge.cs`** | `Assets/_Projet/Scripts/Phone/` | Control remoto de la app oficial de Spotify (`spotify:`, Android Intents) y preparación de credenciales API. |
| **`CustomRadioManager.cs`** | `Assets/_Projet/Scripts/Phone/` | Escaneo local de canciones `.mp3`/`.wav`/`.ogg`, carga asíncrona por UnityWebRequest y coordinación con AudioManager. |

### 3.2. Catálogo de Assets Visuales Pixel Art Creados
Para satisfacer la directiva de diseño gráfico y de videojuegos de alta calidad, se crearon e integraron **22 assets visuales pixel art dedicados** en `Assets/_Projet/Resources/UI/Phone/`:

1. **`phone_chassis_frame.png`** (384x768 px): Carcasa de smartphone con bisel redondeado, notch de cámara superior y sensor acústico.
2. **`phone_hud_tab.png`** (128x48 px): Placa de madera noble con herrajes de bronce y smartphone brillante para acceso rápido.
3. **`phone_home_banner.png`** (360x180 px): Ilustración panorámica cozy del Valle del Elqui y la casona del chef bajo cielo crepuscular.
4. **`phone_album_cafe.png`** (128x128 px): Portada de álbum "Café y Amigos" con taza de capuchino humeante, espuma de arte latte y granos tostados.
5. **`icon_spotify.png`** (64x64 px): Icono oficial estilizado de Spotify con sus tres ondas de transmisión.
6. **`icon_youtube.png`** (64x64 px): Icono de YouTube Music con botón de reproducción central.
7. **`icon_retro_radio.png`** (64x64 px): Radio analógica vintage con antena telescópica, perillas de sintonización y rejilla de madera.
8. **Iconos de Apps en Cuadrícula 3D**:
   - `icon_app_shop.png` (Carro de compras esmeralda cargado de provisiones).
   - `icon_app_parcels.png` (Caja de encomienda de cartón con cinta adhesiva y etiqueta postal).
   - `icon_app_music.png` (Auriculares de vinilo color ámbar con notas musicales).
   - `icon_app_chat.png` (Burbujas de mensajería con corazón cálido).
   - `icon_app_profile.png` (Gorro de chef bordado con tenedor y cuchara dorados).
9. **Avatares de Personajes del Elqui**:
   - `avatar_sofia.png` (Sofía con gorro de lana violeta y flor autóctona).
   - `avatar_marco.png` (Marco, el comensal gourmet de traje y corbatín).
   - `avatar_elena.png` (Elena, agricultora local con sombrero de paja).
   - `avatar_lucas.png` (Lucas, carpintero de camisa leñadora y lápiz en la oreja).
   - `avatar_chef.png` (El protagonista con su uniforme y delantal de alta cocina).
10. **Rebanados 9-Slice para UI Reutilizable**:
    - `ui_phone_card_9slice.png` (Tarjetas con relieve y sombra suave).
    - `ui_phone_pill_active_9slice.png` (Pestañas y botones en verde esmeralda cálido).
    - `ui_phone_pill_inactive_9slice.png` (Pestañas en reposo color crema neutro).
    - `ui_chat_bubble_in_9slice.png` (Burbuja de mensaje entrante en blanco marfil con pico direccional izquierdo).
    - `ui_chat_bubble_out_9slice.png` (Burbuja de mensaje saliente en verde salvia con pico direccional derecho).

### 3.3. Cadena de Frío y Conexión con el Microondas (Descongelamiento)
- **Mecánica de Jugabilidad Central**:
  - Para dar un propósito jugable relevante y cotidiano al **Microondas** (`MicrowaveStation` / `MicrowaveUI`), las compras de alimentos frescos y carnes realizadas a través de la Tienda Online del teléfono llegan bajo **Cadena de Frío (Ultracongelados)**.
  - Al comprar carnes (vacuno, cerdo, pollo) o vegetales frescos perecibles (tomate, choclo, palta, cebolla, papa, lechuga, zapallo), el sistema de entrega (`PhoneShopService.GetFrozenDeliveryVariant`) ingresa al inventario la variante congelada (`ing_vacuno_congelado`, `ing_tomate_congelado`, etc.).
  - Las recetas culinarias tradicionales requieren los ingredientes frescos o descongelados; por tanto, los bloques congelados no pueden cocinarse directamente hasta pasar por el proceso térmico.
- **Flujo en el Microondas**:
  1. El jugador interactúa con la estación de microondas en la cocina.
  2. La pestaña **⚡ Descongelar** escanea dinámicamente el inventario y lista todos los ingredientes ultracongelados con tarjeta y botón de acción directa.
  3. Al pulsar **⚡ Descongelar Rápido (1.4s)**, el microondas ejecuta su ciclo digital, emite su sonido característico y transforma el bloque congelado en el ingrediente fresco listo para cocinar.
- **Señalamiento Visual en la UI**:
  - En la **Tienda Online**: Los productos con envío en frío exhiben una insignia azul `❄️` y la leyenda `❄️ Cadena de frío: Llega congelado`.
  - En **Mis Pedidos**: Los paquetes en camino o listos indican `❄️ Microondas listo`.
  - El botón de compra y los mensajes de entrega recuerdan al jugador descongelar el insumo en el microondas.

---

## 4. Sistema de Música: Spotify Remote y Radio Local

### 4.1. Opción 1: Spotify Remote Control
- **Fundamento Legal y Técnico**: Las políticas de Spotify prohíben estrictamente descifrar o rutear el flujo de audio digital sin procesar hacia motores como Unity sin una licencia especial para plataformas. Por ello, los videojuegos comerciales para consolas (PS5, Xbox) y móviles utilizan el enfoque de **Control Remoto**.
- **Comportamiento en Villa del Chef**:
  - Al pulsar 'Abrir App de Spotify' o los controles de reproducción, el juego envía órdenes a través del protocolo nativo `spotify:` o los Intents de Android (`com.spotify.music`).
  - La música suena a través del cliente oficial de Spotify en segundo plano con calidad de audio nativa, sin consumir memoria RAM del juego.
  - El puente [`SpotifyRemoteBridge.cs`](file:///d:/escritorio/My%20project/Assets/_Projet/Scripts/Phone/SpotifyRemoteBridge.cs) contiene los métodos `ConfigureApiCredentials(clientId, redirectUri)` listos para cuando se registre una aplicación oficial en el Spotify Developer Portal.

### 4.2. Opción 2: Radio Local GTA (Self Radio)
- **Modo Offline Autónomo**: No requiere conexión a internet, servidores ni APIs de terceros.
- **Directorio de Música**:
  - Ubicación: `Application.persistentDataPath/RadioLocal/` (creado automáticamente al iniciar).
  - Al crearse por primera vez, genera un archivo `LEEME_COMO_AGREGAR_MUSICA.txt` con instrucciones claras en español.
- **Formatos Compatibles**: `.mp3`, `.wav`, `.ogg`.
- **Carga Dinámica**: Utiliza `UnityWebRequestMultimedia.GetAudioClip` con protocolo `file://`, asignando el clip al `AudioSource` dedicado del smartphone.
- **Coordinación con el Restaurante**:
  - Al iniciar la radio, pausa automáticamente la pista ambiental en [`AudioManager.cs`](file:///d:/escritorio/My%20project/Assets/_Projet/Scripts/Managers/AudioManager.cs).
  - Al pausar, detener la radio o salir de la escena, reanuda la música ambiental sin interrupciones.

---

## 5. Auditoría de Bugs y Correcciones de Estabilidad

Durante el proceso de verificación técnica, se detectaron y neutralizaron los siguientes problemas:

| Fallo / Bug | Archivo Afectado | Causa Raíz | Solución Aplicada |
| :--- | :--- | :--- | :--- |
| **Error CS0103 en Compilación** | [`ApplianceWorkstation.cs`](file:///d:/escritorio/My%20project/Assets/_Projet/Scripts/Cooking/ApplianceWorkstation.cs) | Faltaba la lista estática `Active` para registrar los mesones activos. | Declarada `public static readonly List<ApplianceWorkstation> Active` con hooks en `OnEnable`/`OnDisable`. |
| **`NullReferenceException` en Tienda y Chat** | [`PhoneUIController.cs`](file:///d:/escritorio/My%20project/Assets/_Projet/Scripts/UI/PhoneUIController.cs) | Acceso directo a `shop` sin garantizar inicialización previa. | Creada propiedad segura `Shop => EnsureShop()` con null-checks y fallbacks de listas vacías. |
| **Fallo al Detectar Canvas UI** | [`PhoneUIController.cs`](file:///d:/escritorio/My%20project/Assets/_Projet/Scripts/UI/PhoneUIController.cs) | Búsqueda estricta de `ScreenSpaceOverlay`. | Ampliado a `!c.name.Contains("World") && c.renderMode != RenderMode.WorldSpace`. |
| **Bloqueo Fantasma de Clics en Pantalla** | [`PhoneUIController.cs`](file:///d:/escritorio/My%20project/Assets/_Projet/Scripts/UI/PhoneUIController.cs) | El panel del teléfono cerrado interceptaba toques hacia los clientes o mesas. | Añadido `CanvasGroup` que apaga `blocksRaycasts` e `interactable` cuando está cerrado. |
| **Ensuciamiento de PhysX 2D en cada Frame** | [`KitchenFurniturePresentation.cs`](file:///d:/escritorio/My%20project/Assets/_Projet/Scripts/Building/KitchenFurniturePresentation.cs) | `BoxCollider2D.size` se reasignaba cada frame en `LateUpdate()`. | Añadido caché de estado (`lastSprite`, `lastRot`, `lastCell`) que aborta el recálculo si no hay cambios. |
| **BGM del Restaurante Silenciado Permanentemente** | [`CustomRadioManager.cs`](file:///d:/escritorio/My%20project/Assets/_Projet/Scripts/Phone/CustomRadioManager.cs) | Al cambiar de escena con la radio activa, el BGM permanecía pausado. | Añadida llamada garantizada a `ResumeGameBGM()` y aborto de web requests en `OnDestroy()`. |

---

## 6. Verificación y Pruebas en Unity Editor

### 6.1. Compilación de la Solución C#
- `Assembly-CSharp.csproj`: **0 Errores, 0 Advertencias**.
- `Assembly-CSharp-Editor.csproj`: **0 Errores, 0 Advertencias**.

### 6.2. Pruebas Automatizadas Integradas
1. **Tests de Tienda y Precios**: [`PhoneShopTests.cs`](file:///d:/escritorio/My%20project/Assets/_Projet/Scripts/Core/Editor/PhoneShopTests.cs) (Verifica recargo del 25% en entrega directa, tarifa plana de 5 monedas en paquetes, rechazo de cantidades inválidas y plazos UTC).
2. **Tests de Música**: [`PhoneMusicTests.cs`](file:///d:/escritorio/My%20project/Assets/_Projet/Scripts/Core/Editor/PhoneMusicTests.cs) (Verifica inicialización limpia de la radio y configuración de credenciales de Spotify).
3. **Suite Completa de Interfaces**: [`AllInterfacesVerificationTest.cs`](file:///d:/escritorio/My%20project/Assets/_Projet/Scripts/Core/Editor/AllInterfacesVerificationTest.cs) (Verifica `BuildUI`, `InventoryUI`, `QuestUI`, `MarketUI`, `VendorUI`, `CookStationUI`, `CraftingUI`, `ExpansionUI`, `CharacterAppearanceController` y `PhoneUIController`).

### 6.3. Cómo Probar Manualmente en Unity
1. Abrir la escena principal `Assets/_Projet/Scenes/02_Restaurant.unity`.
2. Presionar el botón **Play**.
3. **Abrir el Teléfono**:
   - Presionar la tecla **`P`** en el teclado, o hacer clic en el botón de madera con el smartphone luminoso en la esquina inferior derecha (`TELÉFONO`).
4. **Navegar por las Aplicaciones**:
   - Tocar **Tienda**: Explorar las pestañas `Todos`, `Verduras`, `Carnes`, `Despensa`. Seleccionar un producto y elegir entre entrega inmediata o paquete.
   - Tocar **Música**: Alternar entre las pestañas `Spotify`, `YouTube Music` y `Radio local`. En Radio Local, pulsar el botón "📂 Abrir Carpeta" para depositar canciones de prueba.
   - Tocar **Chat**: Ver los mensajes entrantes de Sofía y enviar mensajes nuevos mediante el campo de texto inferior.
   - Tocar **‹** en la barra superior o presionar **Escape** para regresar a la pantalla de inicio o cerrar el teléfono.
5. **Verificar Electrodomésticos en la Cocina**:
   - Abrir el panel de construcción (`Construir`) o interactuar con un microondas, batidora o juguera existente en la cocina: notar cómo se asientan firmemente sobre un mesón de trabajo de madera en lugar de apoyarse en el piso.

---

## 7. Estado del Backlog y Trazabilidad

- **Backlog de Tareas de Construcción (`04_BACKLOG_HITOS_TAREAS.csv`)**: 132 tareas cerradas y verificadas (100%).
- **Matriz de Botones (`03_MATRIZ_COMPLETA_BOTONES.csv`)**: Todos los botones del teléfono cuentan con feedback visual, audio y acciones asignadas.
- **Casos de Prueba de QA (`05_QA_CASOS_DE_PRUEBA.csv`)**: Sincronizados y en estado PASSED.
