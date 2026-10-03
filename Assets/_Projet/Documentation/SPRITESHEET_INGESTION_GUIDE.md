# Guía de Ingesta, Calibración y Auditoría de Spritesheets de Personajes
## *Villa del Chef* — Protocolo Oficial de Animación 2D

> **Destinatarios**: Agentes de IA, Artistas Técnicos y Desarrolladores de *Villa del Chef*.  
> **Objetivo**: Garantizar que cualquier personaje nuevo o spritesheet que se incorpore al proyecto se procese con integridad anatómica estricta, sin cortes mutilados, sin pérdida de piernas/pies, y con proporciones homogéneas.

---

## 1. Contexto e Historia de Errores Reales Detectados

Durante la fase de integración de los 18 personajes de la carpeta `Assets/_Projet/Art/Characters/Friends/`, se descubrió que **las spritesheets de origen NO comparten una geometría matemática uniforme**, a pesar de estar concebidas conceptualmente como hojas de 4 columnas por 16 filas (64 fotogramas).

Intentar recortar las hojas con una fórmula matemática fija (`ancho / 4`, `alto / 16`) o con algoritmos de anclaje ciegos provocó los siguientes errores críticos documentados:

### Caso 1: Carlos — Hoja con Menos Filas Físicas (60 frames vs 64 frames)
- **Problema**: La imagen original de Carlos tiene una resolución física de $464 \times 2280$ píxeles, conteniendo únicamente **15 filas reales** (60 frames), no 16.
- **Error generado**: Forzar una división matemática de 16 filas (`2280 / 16 = 142.5` px) partió la fila 14 por la mitad (dejando a Carlos sin piernas) y generó una fila 15 vacía o con fragmentos fantasma.
- **Solución implementada**: Calibrar a 15 filas reales, descartar los fotogramas inexistentes 60–63, y flexibilizar el motor (`CharacterSO.HasCanonicalMovementSprites`) para admitir personajes válidos a partir de 32 frames (8 filas cardinales).

### Caso 2: Diego Serena — Columnas Desfasadas Verticalmente
- **Problema**: Entre las filas 13 y 14, la columna 1 (orientación izquierda/perfil) fue dibujada físicamente más abajo que las columnas 0, 2 y 3.
- **Error generado**: Una línea de corte horizontal recta que atravesaba la imagen cortaba la cabeza de la columna 1 en $Y=1475$, mientras que un corte más bajo en $Y=1482$ cortaba los pies de las demás columnas.
- **Solución implementada**: **Segmentación per-columna**. Primero se separan las 4 columnas verticales y luego se calcula el valle de corte horizontal independiente para cada columna ($Y=1482$ para columna 1, $Y=1475$ para las demás).

### Caso 3: Diego Vallenar — Valles de Separación Estrechos
- **Problema**: En las filas inferiores (filas 14 y 15), los zapatos del personaje rozaban el borde superior de la fila siguiente con apenas 1 o 2 píxeles de transparencia.
- **Error generado**: Un margen de corte impreciso rasuraba las suelas de los zapatos, dejando pies planos o truncados.
- **Solución implementada**: Análisis por histograma horizontal para encontrar el valle exacto con valor cero en el canal alfa ($Y=1871$ y $Y=2004$).

### Caso 4: Mario (Frames 32 al 43 y 56 al 59) — Animaciones de Medio Cuerpo (Cocina)
- **Problema**: El artista original dibujó las filas de cocina (`CookDown` 32–35, `CookUp` 36–39, `CookLeft` 40–43) y de transporte de bandeja (`CarryServe` 56–59) como **medio cuerpo terminado en la cintura**, concebidas para verse detrás de un mesón o mostrador de cocina.
- **Error generado**: Al aplicar el algoritmo de centrado estándar con anclaje al piso (`lowest_pixel = base_floor`), el algoritmo tomó el borde inferior de la cintura cortada y lo pegó contra el suelo. Como consecuencia:
  1. La cabeza de Mario cayó entre 12 y 16 píxeles más abajo de su altura natural.
  2. Mario apareció como un torso flotante o "sentado en el piso" sin piernas ni calzado (pareciendo mutilado o un muñón).
- **Solución implementada**: **Recomposición Anatómica Pixel-Perfect**. 
  - Se mantuvieron las piernas y el calzado completos de las posturas cardinales base (`IdleDown` frame 0, `IdleUp` frame 8, `IdleLeft` frame 16).
  - Se fijó la posición de la cabeza a la altura estándar erguida de Mario ($Y_{head} = 11\text{ a }12$ px del borde superior del canvas).
  - Se superpuso el torso activo (sosteniendo el bol, cuchara o bandeja) sobre la cadera y piernas base, unificando la figura a una altura de $110\text{ a }112$ píxeles apoyada en la línea de piso ($Y=121$).

---

## 2. Los Dos Principios Fundamentales de Procesamiento

### Principio 1: Nunca Asumir Geometría Homogénea
Cada spritesheet nueva que ingrese al proyecto debe ser tratada como un archivo con particularidades propias:
- Diferentes resoluciones totales (ej: $416 \times 2080$, $464 \times 2280$, $448 \times 2160$, etc.).
- Diferentes márgenes transparentes laterales y superiores.
- Posible desalineación de columnas o número desigual de filas.

### Principio 2: Dualidad de Anclaje (Cuerpo Completo vs Medio Cuerpo)
- **Animaciones de Cuerpo Completo** (Caminar, Idle, Correr, etc.): Se anclan por la **línea de apoyo de los pies** en la línea base del canvas ($Y_{floor} = 121$ px en un canvas de $130$ px de alto).
- **Animaciones de Medio Cuerpo** (Interacción con mostradores, cocina, escritorios): **NUNCA** se apoyan por la base del recorte (cintura). Deben componerse anatómicamente con las extremidades inferiores de la postura base correspondiente, manteniendo la **línea de los ojos y la coronilla de la cabeza** alineada con la altura erguida del personaje.

---

## 3. Protocolo Paso a Paso para Incorporar un Nuevo Personaje

Cuando se incorpore un nuevo personaje a `Assets/_Projet/Art/Characters/Friends/{nombre}/`:

### Paso 1: Auditoría Dimensional y Conteo Real de Filas
1. Abrir la imagen `movimientos_rnormal.png` y leer dimensiones exactas (`ancho` y `alto`).
2. Generar el histograma vertical de opacidad (suma de canal alfa por cada fila $Y$):
   - Contar cuántos bloques de píxeles sólidos existen separados por valles de transparencia.
   - **Verificar**: ¿Son exactamente 16 filas? ¿O son 15 (como Carlos), 13 (como Alex), o 10 (como Andrés Arica)?
   - **Regla**: Nunca forzar 16 filas si el archivo no las tiene.

### Paso 2: Detección de Desalineación de Columnas
1. Dividir la imagen en sus 4 franjas verticales:
   - Columna 0: Frente / Down
   - Columna 1: Perfil Izquierdo / Left
   - Columna 2: Perfil Derecho / Right
   - Columna 3: Espalda / Up
2. Inspeccionar si los valles horizontales coinciden en las 4 columnas. Si una columna tiene los valles en diferente $Y$, aplicar **segmentación per-columna** antes del troceado.

### Paso 3: Identificación de Animaciones de Medio Cuerpo
Revisar visualmente los fotogramas de las filas 8 a 15:
- Si alguna fila muestra al personaje cortado en la cadera/cintura sosteniendo utensilios o bandejas:
  - **Acción requerida**: Ejecutar recomposición anatómica.
  - Extraer piernas y zapatos del frame 000 (frente), frame 008 (espalda) o frame 016 (perfil).
  - Superponer el torso manteniendo la altura de la cabeza alineada ($Y_{top} = Y_{idle\_top}$).
  - Verificar que la silueta final tenga pies apoyados en el suelo.

### Paso 4: Normalización y Centrado en Canvas Estándar
1. Definir el tamaño de celda normalizada según la complexión del personaje (ejemplo: $112 \times 130$ px, $116 \times 152$ px o $104 \times 126$ px).
2. Para cada fotograma:
   - Extraer la caja delimitadora (*bounding box*) de píxeles con $A > 0$.
   - Centrar horizontalmente: $X = \lfloor (W_{canvas} - W_{sprite}) / 2 \rfloor$.
   - Posicionar verticalmente: Pies apoyados en $Y = H_{canvas} - \text{MargenInferior}$ (habitualmente $H - 9$ px).
3. Guardar los fotogramas individuales en:  
   `Assets/_Projet/Generated/CharacterFramesV2/{nombre}/000.png` a `0XX.png`.
4. Ensamblar la spritesheet normalizada en:  
   `Assets/_Projet/Generated/CharacterSprites/{nombre}/movimientos_rnormal_normalized.png`.

### Paso 5: Generación de Tira de QA Visual Obligatoria
1. Generar automáticamente una imagen de tira de prueba en:  
   `Temp/QA_V2/{nombre}/qa_strip_{nombre}.png`.
2. Dibujar una **línea guía roja horizontal de 1 píxel** exactamente en la línea de suelo ($Y = 121$).
3. **Inspección visual humana obligatoria**:
   - [ ] ¿Todos los zapatos rozan o pisan la línea roja sin estar suspendidos en el aire?
   - [ ] ¿Ninguna suela de zapato está cortada o truncada por el borde inferior?
   - [ ] ¿La cabeza se mantiene a una altura coherente durante las distintas animaciones (sin saltos bruscos de 15 px hacia abajo)?
   - [ ] ¿No existen frames mutilados o torsos flotantes sin piernas?

### Paso 6: Configuración del ScriptableObject (`CharacterSO`)
1. Abrir o crear el asset `Assets/_Projet/Resources/Characters/{nombre}.asset`.
2. Asignar los sprites procesados a la lista `normalMovementSprites`.
3. Comprobar que `normalMovementSprites.Length >= 32`.
4. El sistema `AmbientCharacterActor.cs` y el motor de gameplay mapearán automáticamente las orientaciones:
   - Filas 0–1: Caminar Frente (Frames 0–7)
   - Filas 2–3: Caminar Espalda (Frames 8–15)
   - Filas 4–5: Caminar Izquierda (Frames 16–23)
   - Filas 6–7: Caminar Derecha (Frames 24–31)
   - Filas subsiguientes: Acciones especializadas (cocinar, servir, limpiar, etc.)

---

## 4. Matriz de Parámetros Calibrados por Personaje

A modo de referencia rápida, esta es la configuración geométrica de los 18 personajes actuales:

| Personaje | Filas Reales | Total Frames | Canvas Normalizado | Notas Especiales |
| :--- | :---: | :---: | :---: | :--- |
| **alec** | 16 | 64 | $112 \times 130$ | Altura estándar. 4x16 simétrico. |
| **alex** | 13 | 52 | $112 \times 130$ | Hoja corta (13 filas). Frames 52–63 no existen. |
| **andres_arica**| 10 | 40 | $112 \times 130$ | Hoja compacta (10 filas). Frames 40–63 no existen. |
| **andres_stgo** | 16 | 64 | $112 \times 130$ | Completo estándar. |
| **carlos** | **15** | **60** | $116 \times 152$ | **15 filas reales**. Si se forzaba fila 16 se cortaba en 2 la fila 14. |
| **dafne** | 16 | 64 | $112 \times 130$ | Completo estándar. |
| **diego_serena**| 16 | 64 | $104 \times 126$ | **Corte per-columna**. Columna 1 desfasada en $Y=1482$ vs $Y=1475$. |
| **diego_vallenar**| 16 | 64 | $112 \times 158$ | Valles estrechos en filas 14 y 15 ($Y=1871, 2004$). |
| **felipe** | 16 | 64 | $112 \times 130$ | Completo estándar. |
| **fernanda** | 16 | 64 | $112 \times 130$ | Completo estándar. |
| **isidora** | 16 | 64 | $112 \times 130$ | Completo estándar. |
| **matias** | 16 | 64 | $112 \times 130$ | Completo estándar. |
| **mario** | 16 | 64 | $112 \times 130$ | **Recomposición anatómica** en filas cocina (32–43) y bandeja (56–59). |
| **rodrigo** | 16 | 64 | $112 \times 130$ | Completo estándar. |
| **sebastian** | 16 | 64 | $112 \times 130$ | Completo estándar. |
| **shary** | 16 | 64 | $112 \times 130$ | Completo estándar. |
| **vicente** | 16 | 64 | $112 \times 130$ | Completo estándar. |
| **victoria** | 16 | 64 | $112 \times 130$ | Completo estándar. |

---

## 5. Checklist Rápido de Validación Pre-Despliegue

Antes de aprobar cualquier personaje o autorizar un commit:

- [ ] **1. Verificación Visual de Tira QA**: Inspeccionar `qa_strip_{nombre}.png`. ¿Todos los pies tocan la línea roja?
- [ ] **2. Integridad de Cabeza**: En animaciones de cocina o servicio, ¿la cabeza está al mismo nivel que en reposo?
- [ ] **3. Sin Mutilaciones**: ¿No hay ninguna franja horizontal cortada en rodillas, muslos o cintura?
- [ ] **4. Conteo de Frames**: ¿El número de frames asignado en `CharacterSO` coincide exactamente con los fotogramas físicamente generados?
- [ ] **5. Regla Git**: Nunca realizar `git commit` ni `git push` sin autorización explícita del usuario tras su revisión visual directa.

---

## 6. Guía Específica para Spritesheets Generadas por IA (Sesgos Conocidos y Corrección)

Al generar spritesheets de 64 frames (4 columnas × 16 filas) mediante modelos de difusión de IA (DALL-E, Midjourney, Stable Diffusion, FLUX), se han identificado dos sesgos recurrentes que el equipo debe auditar:

### Sesgo 1: Fusión de Filas de Acciones Especiales (15 Filas en vez de 16)
- **Manifestación**: La IA tiende a fusionar la Fila 13 (`Think`, pensar) con la Fila 14 (`Pickup`, agacharse y levantar caja), entregando 1 frame pensativo y 3 frames de recogida en la misma fila.
- **Consecuencia**: La imagen resultante contiene 60 frames (15 filas) en vez del estándar canónico de 64 frames (16 filas).
- **Corrección**: Especificar en el prompt que la Fila 13 debe contener 4 frames completos de pie pensando sin cajas, y la Fila 14 debe contener la secuencia completa de recogida de caja de 4 frames.

### Sesgo 2: Sesgo de Perfil Izquierdo (Falta de Orientación Derecha)
- **Manifestación**: En las vistas laterales (Filas 7 y 8 de locomoción, y Fila 12 de cocina), la IA suele repetir la pose mirando hacia la izquierda en lugar de voltear la cabeza, torso y calzado hacia la derecha.
- **Frames Afectados**:
  - **Frames 24 al 27 (Fila 7)**: `Idle Right` dibujado mirando a la izquierda en lugar de mirar hacia el este/derecha.
  - **Frames 28 al 31 (Fila 8)**: `Walk Right` dibujado caminando a la izquierda en lugar de avanzar a la derecha.
  - **Frames 44 al 47 (Fila 12)**: `Cook Right` dibujado cocinando hacia la izquierda.
- **Alternativas de Solución**:
  1. *Regeneración por Prompt*: Exigir que las filas 7, 8 y 12 miren estrictamente hacia el borde derecho de la pantalla ("perfil derecho / mirando al este").
  2. *Reflejo de Píxeles en Pipeline (Flip X)*: Si el diseño del personaje es simétrico, el importador de Unity puede duplicar e invertir horizontalmente los píxeles de las filas 5, 6 y 11 para poblar las filas 7, 8 y 12 con perfecta fidelidad pixel art.

---

## 7. Plantilla Universal de Movimientos (Maniquí Base 16x4 / "Mono Gris")

Para resolver de manera definitiva las inconsistencias de escala, saltos de altura y desalineación entre personajes diseñados por diferentes fuentes o IAs, se ha estandarizado la **Plantilla Universal de Movimientos**:

- **Ubicación en el Proyecto**:
  - Transparente para Unity/Edición: `Assets/_Projet/Art/Characters/Plantilla/plantilla_movimientos_16x4.png`
  - Fuente Original: `Assets/_Projet/Art/Characters/Plantilla/plantilla_movimientos_16x4_raw.png`
  - Guía de Uso: `Assets/_Projet/Art/Characters/Plantilla/README.md`
- **Estructura Técnica**:
  - **16 filas verticales exactas** x **4 columnas horizontales** = **64 fotogramas**.
  - Relación de aspecto alargada (1:4), 4 columnas perfectamente alineadas en el eje X ($X \approx 48, 118, 188, 261$).
- **Propósito de Diseño**:
  - Actúa como "mono gris" (dummy neutro) sin ropa, cabello ni accesorios que desvíen la atención del modelo de difusión o del animador.
  - Permite a herramientas como ControlNet, Pixellover, img2img o dibujantes calcar la ropa, cabello y expresiones directamente sobre la silueta base, garantizando que el nuevo personaje conserve el 100% de la anatomía, paso de caminata, altura de cabeza y posición de las manos para interactuar con sillas, mostradores y hornos del restaurante.


