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

