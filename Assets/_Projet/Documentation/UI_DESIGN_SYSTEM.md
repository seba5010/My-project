# Villa del Chef — UI Design System (Fase 7.UI)

> **Guía Oficial de Identidad Visual, Living Main Menu y Estándares de Presentación de UI** para Villa del Chef. Obligatoria para Main Menu, Prólogo y todas las fases subsiguientes (Fases 7.1, 8, 9 y 10).

---

## 1. Filosofía Visual: "Una Villa Viva Detrás de la Interfaz"

* **El Mundo es el Protagonista**: La interfaz nunca debe ser una pantalla vacía con cajas flotantes opacas. Desde el primer instante en el menú de inicio y durante el prólogo, la Villa del Chef está presente en el fondo.
* **Estética Cozy y Campestre**: Sensación de calidez, tranquilidad y artesanía culinaria. Inspirada en materiales nobles (madera, pergamino, papel prensado, follaje natural).
* **Anti-Formulario**: Evitar el aspecto de app corporativa o menú técnico de Unity. Los botones y paneles deben asemejarse a carteles de madera, notas de recetas, pergaminos de pedidos o pizarras de mesón.
* **Integración Narrativa**: Los personajes del elenco social transitan por la villa de forma ambiental, dotando de vida al entorno antes de que el jugador pulse un solo botón.

---

## 2. Paleta de Colores Oficial (Design Tokens)

| Token | Nombre | Hex | Uso Principal |
| :--- | :--- | :--- | :--- |
| `ColorWoodDark` | Marrón Madera Ébano | `#321B0D` | Bordes exteriores, contornos de paneles y títulos principales |
| `ColorWoodBase` | Marrón Madera Rústica | `#5C381E` | Marcos de carteles, fondos de tarjetas y botones de madera |
| `ColorParchment` | Crema Pergamino | `#FBF2D8` | Fondos de texto, campos de entrada, pergaminos de recetas |
| `ColorParchmentDark` | Crema Sombra | `#DFCDA6` | Fondos secundarios, tarjetas inactivas, sombras interiores |
| `ColorAccentWarm` | Naranja Tostado | `#D97724` | Botones de acción principal (CTA), confirmación, progreso |
| `ColorSuccess` | Verde Hoja | `#4E8C3B` | Éxito, confirmación positiva, platos listos, niveles |
| `ColorWarning` | Amarillo Mostaza | `#D4A017` | Advertencias benignas, monedas de oro, estrellas |
| `ColorDanger` | Rojo Frambuesa | `#B83A2E` | Acciones destructivas, rechazo, salir, advertencias críticas |
| `ColorTextDark` | Café Tinta | `#2A160A` | Textos legibles sobre pergamino y fondos claros |
| `ColorTextLight` | Crema Suave | `#FFF8ED` | Textos legibles sobre botones de madera o fondos oscuros |
| `ColorOverlayDark` | Sombra Atmosférica | `#120904` | Overlays semitransparentes (alpha 0.35–0.50) para legibilidad |

---

## 3. Tipografía y Jerarquía Textual

* **Títulos Principales (H1)**: 28–36 pt, negrita, color `#321B0D` sobre claro o `#FFF8ED` con sombra tenue sobre oscuro.
* **Subtítulos y Secciones (H2)**: 20–24 pt, semi-bold, color `#5C381E`.
* **Cuerpo de Texto y Lore**: 14–18 pt, regular, color `#2A160A` (alto contraste, alta legibilidad).
* **Etiquetas y Botones**: 16–20 pt, bold/mayúsculas suaves, centrados con padding de seguridad.
* **Números y Economía**: 16–22 pt, monoespaciado o tabular cuando sea aplicable (+oro, tiempo de cocción).

---

## 4. Paneles y Ventanas

* **Prohibido**: Rectángulos sólidos planos de un solo color gris o azul.
* **Forma**: 9-sliced sprites con bordes texturizados, esquinas suavizadas o formato pergamino enrollado/cartel de madera.
* **Sombra Portante**: Sombra suave proyectada hacia abajo y derecha (`#000000` con alpha 0.25–0.35) para separar visualmente el panel de la Villa en el fondo.
* **Espaciado Interno**: Padding mínimo de 16 a 24 píxeles para evitar que el texto o iconos toquen los bordes del marco.

---

## 5. Botones y Elementos Interactivos

* **Dimensiones Móviles (Touch Target)**: Mínimo 48x48 píxeles lógicos en pantalla táctil (idealmente 56–64 px de altura en botones de acción).
* **Feedback Visual Reactivo**:
  * **Normal**: Escala 1.00, color base nítido.
  * **Hover / Seleccionado**: Escala suave a 1.03, brillo tenue o borde resaltado.
  * **Presionado (Pressed)**: Escala a 0.96–0.97, ligero desplazamiento vertical hacia abajo (+2 px).
  * **Deshabilitado**: Color atenuado (alpha 0.50 o escala de grises), sin reacción al clic.
* **Sonido de Clic**: Reutilización de `Assets/_Projet/Audio/SFX/button_click.wav` mediante `AudioManager`.

---

## 6. Microanimaciones y Transiciones

* **Apertura de Ventana/Modal**:
  * Escala inicial `0.96` con Alpha `0.0` → Escala final `1.00` con Alpha `1.0`.
  * Duración: `0.15` a `0.22` segundos. Curva suave (`EaseOutCubic` / `EaseOutQuad`).
* **Cierre de Ventana/Modal**:
  * Escala `1.00` → `0.96`, Alpha `1.0` → `0.0` en `0.12` a `0.15` segundos.
* **Transición Entre Escenas**:
  * `TransitionOverlay`: Fade a negro cálido (`#120904`) de `0.25` a `0.35` segundos para evitar cortes bruscos.
* **Pulso "Toca para Comenzar"**:
  * Alpha oscilando suavemente entre `0.45` y `1.00` en un ciclo de 1.8 segundos.

---

## 7. Fondo Inmersivo y Aspect Ratio

* **Asset de Escenario**: Ilustración oficial de la Villa del Chef (`villa_del_chef_background.png`).
* **Mantenimiento de Proporción**: Implementado con `AspectRatioFitter` en modo `EnvelopeParent` o `FitInParent` adaptado.
* **Sin Deformación**: Queda terminantemente prohibido estirar la textura (`Stretch`) que rompa el ratio original de los edificios o personajes ilustrados.
* **Compatibilidad Multi-Ratio**:
  * 16:9 (PC y móviles estándar)
  * 18:9, 19.5:9, 20:9 (smartphones modernos con pantalla panorámica y notch)
  * Ventana libre en PC / Standalone.

---

## 8. Mobile Safe Area

* **Componente `SafeAreaController.cs`**:
  * Monitorea `Screen.safeArea` en runtime.
  * Se aplica a los contenedores de botones interactivos, HUDs y modales.
  * Permite que el fondo de la Villa se expanda libremente a los bordes físicos (Full Screen), mientras mantiene los botones, textos y entradas lejos de notches, cámaras frontales (hole-punch) y barras de navegación inferiores.

---

## 9. Sistema de Personajes Ambientales (Ambient Character System)

* **Propósito**: Dar sensación de una villa habitada y activa mientras el usuario permanece en el menú principal.
* **Fuente Exclusiva**: Elenco de Friends (`CharacterSO`) en atuendo casual de calle (`rnormal` + `movimientos_rnormal`).
* **Rutas Predefinidas (`AmbientPath` / `AmbientWaypoint`)**:
  * Los personajes únicamente caminan sobre calzadas, caminos de tierra y plazas designadas.
  * Prohibido spawn aleatorio libre (`Random.Range` de pantalla) que los ubique sobre tejados, agua o botones.
* **Densidad Configurable**:
  * Mínimo: 3 actores.
  * Objetivo normal: 4–5 actores.
  * Máximo: 6–7 actores.
* **Exclusión Mutua**: Ningún personaje (`characterID`) puede estar duplicado simultáneamente en pantalla.
* **Microhistorias Visuales**:
  * Caminar entre waypoints → Pausa en Idle → Reflexión (Think) o Celebración (Celebrate) → Continuar recorrido.
* **Profundidad y Sorting**:
  * Personajes en la parte superior del camino (fondo): Escala reducida (`0.70–0.78`).
  * Personajes en la parte inferior del camino (primer plano): Escala estándar (`0.95–1.00`).
  * Sorting layer dinámico por coordenada Y para oclusión correcta.
* **Desacoplamiento Estricto con Gameplay**:
  * Los actores ambientales **NO** tienen relación alguna con `SaveData`, `CustomerManager`, `WorkerManager` ni alteran roles de comensales. Son 100% presentación visual.

---

## 10. Directrices DO & DON'T

### ✅ DO
* Mantener la Villa visible como fondo permanente en MainMenu y Prólogo.
* Emplear colores cálidos, rústicos y materiales orgánicos (madera, pergamino, hojas).
* Garantizar que cualquier texto sea legible con alto contraste sobre su contenedor.
* Usar microanimaciones cortas y fluidas para el feedback interactivo.
* Respetar las zonas seguras (`Screen.safeArea`) en dispositivos móviles.
* Usar Object Pooling para los personajes ambientales para mantener 60 FPS estables.
* Reutilizar este Design System en todas las pantallas futuras (Fases 7.1, 8, 9 y 10).

### ❌ DON'T
* NO usar paneles rectangulares grises o azules de apariencia genérica.
* NO tapar los elementos emblemáticos de la ilustración (logo central, restaurante) con interfaces gigantes.
* NO permitir que personajes caminen sobre el agua, techos o tapando botones del menú.
* NO permitir que dos actores ambientales tengan el mismo personaje simultáneamente.
* NO modificar los PNG originales de los personajes de Friends.
* NO romper la lógica matemática ni los validadores de datos del juego para adaptar la UI.

---

## 11. Estándares Visuales del Prólogo (Fase 7.UI.D)

* **Continuidad Escénica**:
  * Emplear la misma ilustración oficial (`villa_del_chef_main_menu_background.png`) como fondo inmersivo continuo entre MainMenu y Prólogo.
* **Atmospheric Overlay**:
  * Color base: `UIDesignTheme.ColorOverlayDark` (`#120904`).
  * Alpha calibrado: `0.38 – 0.46` (valor óptimo por defecto: `0.42`).
  * `raycastTarget = false` para no interferir con clicks/toques.
  * Permite oscurecer lo suficiente para garantizar legibilidad óptima de tipografías sin ocultar la Villa.
* **Geometría y Dimensiones de Paneles**:
  * Los paneles no cubren el 100% de la pantalla: se presentan como carteles/pergaminos flotantes centrados.
  * Ancho estándar de paneles:
    - `Step1_NameInputPanel`: 540–580 px × 360–390 px.
    - `Step2_CharacterSelectPanel`: 760–800 px × 560–600 px.
    - `Step3_ConfirmPanel`: 560–600 px × 400–440 px.
    - `Step4_OutfitPanel`: 820–860 px × 560–600 px.
    - `Step5_WelcomeStoryPanel`: 680–720 px × 460–500 px.
  * Ancho máximo responsivo: 85% del ancho de pantalla.
* **Previsualización de Personaje (Preview Size)**:
  * Personaje protagonista destacado: área de 200×200 px a 240×240 px con `preserveAspect = true`.
  * En atuendo casual de calle (`rnormal`).
* **Tarjetas de Uniforme (Outfit Cards)**:
  * Dos tarjetas abiertas lado a lado (`Card_ChefBlack` y `Card_ChefWhite`) con separación horizontal de 24–32 px.
  * Cada tarjeta contiene preview de uniforme, nombre y botón de selección.
* **Jerarquía Tipográfica**:
  * Título de panel / H1: 24–28 px bold, `ColorTextDark` sobre pergamino o `ColorTextLight` sobre madera.
  * Subtítulos / H2: 18–20 px, `ColorAccentWarm` o `ColorWoodDark`.
  * Texto narrativo / Cuerpo: 16–18 px, `ColorTextDark` (alto contraste).
  * Etiquetas de botones: 16–18 px bold, `ColorTextLight`.
* **Tiempos de Transición**:
  * Apertura de panel (`AnimatePanelOpen`): Alpha `0 → 1`, Escala `0.96 → 1.00`, duración `0.20s`.
  * Cierre / Desvanecimiento: Alpha `1 → 0`, duración `0.15s`.
  * Transición de escena (`TransitionOverlay`): Fundido a negro en `0.25s`.
* **Comportamiento Responsivo**:
  * `CanvasScaler`: 1920×1080 con `Match Width Or Height = 0.5`.
  * `SafeAreaController` protegiendo los controles interactivos contra notches e islas dinámicas.
  * Background y Overlay en modo pantalla completa sin distorsión (`AspectRatioFitter` en `EnvelopeParent`).

---

## 12. Estándares del Pipeline Canónico de Spritesheets 4x16 y Animación Ambiental (Fase 7.UI.C.1)

* **Especificación Canónica Oficial**:
  * 1 sola imagen PNG por spritesheet de movimiento.
  * Cuadrícula canónica: 4 columnas × 16 filas = 64 frames (4 frames por fila).
  * Fondo estrictamente transparente.
  * Orden visual descendente (arriba hacia abajo).
* **Mapeo de Filas y Estados**:
  * Fila 0 (Frames 0..3): Idle Down (frente/rostro visible).
  * Fila 1 (Frames 4..7): Walk Down.
  * Fila 2 (Frames 8..11): Idle Up (espalda visible).
  * Fila 3 (Frames 12..15): Walk Up.
  * Fila 4 (Frames 16..19): Idle Left (perfil izquierdo).
  * Fila 5 (Frames 20..23): Walk Left.
  * Fila 6 (Frames 24..27): Idle Right (perfil derecho).
  * Fila 7 (Frames 28..31): Walk Right.
  * Filas 8..11 (Frames 32..47): Cook Down, Cook Up, Cook Left, Cook Right.
  * Fila 12 (Frames 48..51): Think (pausas y microhistorias reflexivas).
  * Fila 13 (Frames 52..55): Pickup.
  * Fila 14 (Frames 56..59): Carry / Serve.
  * Fila 15 (Frames 60..63): Celebrate (microhistorias de alegría).
* **Normalización Geométrica de Orden (`CharacterAnimationUtility.cs`)**:
  * Origen en Unity: inferior-izquierdo.
  * Algoritmo de orden canónico: 1º Y Descendente (filas superiores primero), 2º X Ascendente (izquierda a derecha).
* **Pivots**:
  * Bottom Center (`x = 0.5, y = 0.0`) idéntico en las 64 celdas para evitar saltos en los pies.
* **Frecuencias de Cuadro (FPS)**:
  * Idle: 4 FPS (bucle continuo).
  * Walk: 8 FPS (bucle continuo).
  * Think: 5 FPS (bucle durante pausa).
  * Celebrate: 8 FPS (1 ciclo completo, retorno a Idle).
* **Animación en UI Image (`AmbientSpriteAnimator.cs`)**:
  * Renderizado directo sobre `UnityEngine.UI.Image.sprite` utilizando `Time.deltaTime`.
  * Sin dependencias de componentes Animator de SpriteRenderer.
  * 0 allocations en Update.
* **Memoria Direccional y Orientación**:
  * Detección por vector de desplazamiento: derecha (`delta.x > 0`), izquierda (`delta.x < 0`), arriba (`delta.y > 0`), abajo (`delta.y < 0`).
  * Sin flip horizontal artificial (`localScale.x = -1`), preservando las filas nativas independientes de Left y Right.
  * Al frenar, retiene la última orientación cardinal (`WalkRight` -> `IdleRight`, `WalkLeft` -> `IdleLeft`, `WalkUp` -> `IdleUp`, `WalkDown` -> `IdleDown`).

---

## 13. Calibración de Escala Visual y Bounding Box de Actores UI (Fase 7.UI.C.1)

* **Altura Lógica Calibrada en Canvas**:
  * Primer Plano (`nearVisualHeight`): 125 px (rango objetivo: 110–140 px).
  * Fondo de Plaza (`farVisualHeight`): 85 px (rango objetivo: 75–95 px).
  * Clamps Duros de Seguridad: `minVisualHeight = 75 px`, `maxVisualHeight = 140 px`. Garantiza que ningún personaje se convierta en punto o mancha imperceptible.
* **Bounding Box Estable y Sin Vibración**:
  * Contenedor con `RectTransform` fijo con pivot inferior centrado `(0.5, 0)` para que los pies permanezcan firmes en los adoquines.
  * Ancho calculado una sola vez según la relación de aspecto de la celda canónica (`baseWidth = baseHeight * aspect`).
  * Prohibición absoluta de llamar a `SetNativeSize()` durante la reproducción de animaciones; previene saltos verticales y fluctuaciones de tamaño.
* **Escala por Profundidad Y**:
  * Interpolación suave entre `nearY = -450f` y `farY = -120f` con factor de escala `depthScale = targetHeight / nearVisualHeight` (variación uniforme entre 0.68f y 1.00f).
* **Exclusión Estricta de Fallback Estático**:
  * Únicamente personajes con los 64 frames canónicos de `movimientos_rnormal` (`HasCanonicalMovementSprites == true`) pueden spawnearse en el Living Main Menu.
  * Personajes ambiguos (como `juan`) son omitidos del pool ambiental con advertencia única en consola; prohibido mostrar previews estáticos simulando caminar.

---

## 14. Pipeline de Normalización Derivada No Destructiva (Fase 7.UI.C.1B)

* **Principio de No Destrucción (READ-ONLY Source)**:
  * Las spritesheets fuente del propietario en `Assets/_Projet/Art/Characters/Friends/**/*.png` y sus `.meta` son estrictamente intocables (0 modificaciones).
* **Directorio de Assets Generados de Runtime**:
  * Ruta: `Assets/_Projet/Generated/CharacterSprites/{friend}/movimientos_rnormal_normalized.png`.
* **Divisibilidad Geométrica Entera**:
  * Dimensiones derivadas siempre exactamente divisibles por 4 columnas y 16 filas (`normalizedWidth % 4 == 0`, `normalizedHeight % 16 == 0`).
  * Evita acumulación de desfasajes fraccionarios que cortaban cuerpos en PNGs no divisibles (ej. 724x2172 = 135.75 px/fila).
* **Extracción Inteligente por Proporción Acumulada y Gutters**:
  * Se analizan límites celulares con proporción acumulada `RoundToInt(k * Size / N)`.
  * Se detectan gutters transparentes para evitar cortes por agrupamiento central (clustering).
  * 0 remuestreo o interpolación de píxeles (0 bilinear, 0 bicubic).
* **Alineación Bottom-Center con Padding Transparente**:
  * Cada sub-sprite se sitúa en la base inferior centrada de la celda normalizada (`pivot = 0.5, 0.0`), con padding transparente rellenando las diferencias de 1 px.
* **Importador de Textura Unity**:
  * Texture Type: `Sprite (2D and UI)`.
  * Sprite Mode: `Multiple`.
  * Filter Mode: `Point (no filter)`.
  * Compression: `None`.
  * MipMaps: `Off`.
  * Alpha is Transparency: `True`.
  * Pivot: `Bottom Center (0.5, 0.0)`.
* **Auditoría Visual de Frames**:
  * Ventana en Editor: `Tools > Villa del Chef > Characters > Audit Normal Movement Frames`. Permite previsualizar visualmente los 64 frames organizados por filas de animación y generar Contact Sheets de QA.

---

## 15. Calibración Per-Character & Separación Lógica/Visual (Fase 7.UI.C.1D)

* **Principio de Geometría Heterogénea**:
  * Se prohíbe imponer una configuración de corte global uniforme a todos los personajes. Cada Friend tiene proporciones, resoluciones y conteo de filas físicas propios.
* **Perfil Persistente por Personaje (`CharacterSpriteExtractionProfile`)**:
  * Ubicación: `Assets/_Projet/Generated/CharacterProfiles/{friend}_sprite_profile.asset`.
  * Define de manera soberana cómo extraer, alinear, normalizar y visualizar los frames de ese amigo.
* **Separación Obligatoria entre Posición Lógica y Posición Visual**:
  ```text
  AmbientCharacterActor
  │
  ├── ActorRoot (RectTransform)
  │     Posición lógica del NPC sobre el suelo (anchoredPosition = path position)
  │     pivot = (0.5, 0.0) [Bottom Center / Pies]
  │     localScale = Factor de profundidad según coordenada Y
  │
  └── VisualRoot (RectTransform)
        localPosition = profile.globalVisualOffset (ajuste visual individual)
        sizeDelta = visualSize
        └── CharacterImage (Image)
              sprite = frame animado actual
  ```
  * **Regla de Oro**: La ruta de navegación mueve exclusivamente `ActorRoot`. Cambiar frames del 0 al 63 o modificar `visualOffset` **jamás altera la posición de `ActorRoot`**.
* **Escala Corporal Basada en `ReferenceBodyPixelHeight`**:
  * `AmbientCharacterActor` escala según la estatura anatómica real del personaje (`targetBodyHeight / profile.bodyReferenceHeight`), no ciegamente por la altura del canvas del sprite.
  * Homogeneiza la altura aparente a ~120-125 px en primer plano y ~80-90 px al fondo de la plaza entre todos los personajes.
* **Extracción Celular 2D Contorneada**:
  * Detección de valles de corte exactos entre pies y cabezas contiguas.
  * Extracción del cuerpo humano completo (cabeza, torso, extremidades, accesorios) con margen transparente de 8 px.
  * Respeto estricto a las filas reales: Alex (13 filas, 52 frames), Andrés Arica (10 filas, 40 frames), restantes 16 amigos (16 filas, 64 frames).

