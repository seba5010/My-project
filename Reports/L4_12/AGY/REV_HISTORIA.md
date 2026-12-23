# REV_HISTORIA — Villa del Chef

Informe de revisión narrativa y de historia para el proyecto *Villa del Chef*.
Entregable único: `Reports/L4_12/AGY/REV_HISTORIA.md`. No se toca Unity, git ni otros archivos.

---

## 1. Lo que ya se ve o se juega (prólogo + primeros capítulos del GDD)

### 1.1 Prólogo y arranque de partida

- **Fantasía inicial del jugador** (GDD sección 1.1): *«Junté lo suficiente para abrir mi propio restaurante. Empiezo con poco…»* — establece el tono humilde y progresivo desde el minuto cero.
- **Flujo del prólogo** (GDD secciones 2.2–2.3): un narrador de «voz» hace una pregunta, pide el nombre del jugador, permite seleccionar al protagonista (sin que cambie su aspecto) y asigna el uniforme negro/blanco (claves `rnormal`, `rnchef`, `rbchef`). Tras ello se abre **«Capítulo 1: Un lugar propio»**.
- **Tutorial y mentor**: `TutorialManager.cs` usa `MentorName = "Don Mateo"` (Don Mateo es el chef mentor que guía el arranque).
- **Escenario 1 / local inicial** (GDD secciones 2.3, 3): local pequeño, alejado, modesto y funcional; base construida; dos mesas, pocas sillas, estación básica, mostrador, almacenamiento y terreno exterior.
- **Mostrador como puente producción → servicio** (GDD sección 8): los platos se ven físicamente en el mostrador al pasar de cocina a comedor.
- **Patrón de misiones historia** (GDD sección 23): diálogo breve → objetivo visible → acción → reacción → recompensa → libertad.

### 1.2 Cadena de misiones historia (capítulos 1–5)

Se han leído todas las misiones del arco `historias_restaurante` (`quest_hist_01` a `quest_hist_20`, speaker «el mentor», sin prerequisitos) y la cadena principal `story_01_abrir` a `story_15_gran_cena`:

| Misión | Título | Capítulo | Requisito | Resumen |
|--------|--------|----------|-----------|---------|
| `story_01_abrir` | (abrir restaurante) | 1 | — | Inicio del local |
| `story_02_completo` | — | 1 | story_01 | Completos |
| `story_03_elena` | (Elena verdulería) | 1 | story_02 | Huerta tomates |
| `story_04_huerta` | — | 1 | story_03 | Tomates |
| `story_05_tomas` | (Tomás panadero) | 1 | story_04 | Pan |
| `story_06_reputacion` | — | 1 | story_05 | 15 clientes |
| `story_07_bruno` | (Bruno carnicería) | 1 | story_06 | Carne |
| `story_08_sofia` | (Sofia especias) | 1 | story_07 | Especias |
| `story_09_ampliar` | Abrir la terraza | 3 | story_08 | Terraza, nivel 5 |
| `story_10_lucas` | Ordenar el salón | 4 | story_09 | Nivel 5 |
| `story_11_maestria` | Mano de chef | 4 | story_10 | 5 estrellas maestría, nivel 6 |
| `story_12_marina` | Pescado fresco | 4 | story_11 | Pescadería, nivel 6 |
| `story_13_amelia` | Alianza con el Terral | 5 | story_12 | Hotel Terral, nivel 7 |
| `story_14_arcos` | Lazos de la villa | 5 | story_13 | Cierra 3 comerciantes, nivel 8 |
| `story_15_gran_cena` | La gran cena de Vicuña | 5 | story_14 | 40 clientes en una noche, nivel 9 |

Nota: el glob de `Assets/_Projet/Resources/Quests/story_*.asset` muestra solo 15 archivos (`story_01` a `story_15`); no existen `story_16` a `story_20`.

### 1.3 Personajes y diálogo (comerciantes)

Existen 7 archivos en `Resources/DialogueModifiers/`, uno por personaje comercial, cada uno con `pragmaticoLine`, `curiosoLine`, `acogedorLine` y saludos por nivel (3, 5, 8):

- `dialogue_mod_elena.asset` — verdulería (pesos: pragmático 0.3, curioso 0.5, acogedor 0.2).
- `dialogue_mod_bruno.asset` — carnicería (pragmático 0.6, acogedor 0.2).
- `dialogue_mod_tomas.asset` — panadería (acogedor 0.5, curioso 0.3).
- `dialogue_mod_marina.asset` — pescadería (pragmático 0.5, acogedor 0.2).
- `dialogue_mod_amelia.asset` — Hotel Terral (acogedor 0.5, curioso 0.2).
- `dialogue_mod_lucas.asset` — bazar/quesería (pragmático 0.5, curioso 0.3).
- `dialogue_mod_sofia.asset` — especias (curioso 0.6, pragmático 0.2).

Cada uno tiene `remembersCompletedMissions: 1`, así que recuerdan misiones completadas.

### 1.4 Diseño de diálogo y GDD ya definidos

- **Caja de diálogo** (GDD 36.1, líneas 1096–1104): retrato/mini-sprite del hablante, nombre arriba, voz misteriosa como «???» en el prólogo, 1–3 líneas por avance, indicador de continuar, blop de texto configurable, caja semitransparente/pixel-art que no tape la acción, botones de opción separados, ajuste de velocidad/texto instantáneo/omitir escritura.
- **Niveles de chilenidad** (GDD 36.2, líneas 1105–1125): formal/calmado (bajo), cotidiano (medio), muy cercano (medio-alto), humor seco (variable); *«no todos usan "po", "weón" o "cachái"»*.
- **Banco de diálogos apertura/cierre** (GDD 36.3, líneas 1127–1136) y **clientes solos y grupos** (GDD 36.4, líneas 1137–1142+).
- **Anexo B** (GDD líneas 716–731): microdiálogos de clientes y trabajadores con tono chileno («Pucha, está lleno», «Ya po, saquemos esto adelante»).
- **Comedor inicial** (decisión del dueño 2026-12-17, `Reports/Dispatch/DECISION_COMEDOR_2026-12-17.txt`): 4 mesas `table_wood` + `chair_wood`, estilo humilde; prevalece sobre la regla AGENTS general. Las mesas elegantes (`table_dining_white`, `table_round_wood`, `table_bistro_small`) se compran después (GDD Capítulo 60, R15).

---

## 2. Lo que falta o contradice la historia

Cada punto cita el documento y, cuando aplica, `archivo:línea` del juego.

### 2.1 Contradicción: conteo de mesas iniciales

- **GDD sección 2.3** describe el Escenario 1 con *«dos mesas, pocas sillas…»*
- **`Reports/Dispatch/DECISION_COMEDOR_2026-12-17.txt`** (completo, leído) establece *«comedor inicial = 4 mesas `table_wood` + `chair_wood`, humilde»* y añade *«prevalece sobre regla AGENTS»*.

La decisión del dueño prevalece, pero el GDD aún dice *«dos mesas»*; no está claro si el GDD se actualizó a 4 mesas o si el escenario del GDD quedó desfasado respecto a lo implementado/decidido.

### 2.2 Contradicción: terreno exterior del restaurante vs. R37 (interior cerrado, fondo negro)

- **GDD secciones 2.3 y 3** incluyen *«terreno exterior»* como parte del Escenario 1 / local inicial.
- **R37 (AGENTS.md)** establece que `02_Restaurant.unity` es *«solo interior rodeado de fondo negro»* y que *«sin patio exterior, sin parronales, sin maicillo, sin cercos, sin árboles exteriores, sin banca ni faroles exteriores»*.

El GDD contempla terreno exterior en el escenario 1, pero R37 lo prohíbe taxativamente dentro de `02_Restaurant.unity`. Es una contradicción entre diseño narrativo (GDD) y restricción estructural (R37).

### 2.3 Falta: no existe sistema de diálogo del prólogo ni del narrador

- **GDD 36.1 (línea 1098)**: la voz misteriosa del prólogo se muestra como **«???»**.
- **GDD secciones 2.2–2.3**: el prólogo usa un narrador de «voz» que pide nombre y selecciona protagonista.
- **Realidad del repositorio**: no existe `Resources/Dialogues/`; solo existen `Resources/DialogueModifiers/dialogue_mod_*.asset` (7 archivos: elena, bruno, tomas, marina, amelia, lucas, sofia), todos de personajes comerciales del nivel 3/5/8. **No hay archivo de diálogo para el narrador del prólogo, ni para la selección de nombre, ni para la voz «???»**.

El prólogo narrativo tiene diseño en el GDD pero no tiene contraparte de datos de diálogo en el juego.

### 2.4 Inconsistencia: speaker «el mentor» en todas las story, incluido el arranque

- Todas las misiones `story_01_abrir` a `story_15_gran_cena` tienen `storySpeakerName: el mentor` (línea 25 de cada archivo; verificado en `story_09_ampliar.asset:25`, `story_10_lucas.asset:25`, `story_11_maestria.asset:25`, `story_12_marina.asset:25`, `story_13_amelia.asset:25`, `story_14_arcos.asset:25`, `story_15_gran_cena.asset:25`).
- **GDD sección 2.2**: el prólogo es narrado por una «voz», y el mentor (Don Mateo) aparece como guía posterior, no necesariamente desde la primera misión.
- `story_01_abrir.asset` (apertura del restaurante, misión 1) habla con «el mentor» en vez de con la voz narradora del prólogo. No queda claro si el mentor es el narrador del prólogo o un personaje distinto que aparece después.

### 2.5 Inconsistencia de tono chileno: uso de «po» / «no más»

- **GDD 36.2 (líneas 1105–1125)**: *«no todos usan "po", "weón" o "cachái"»* y define niveles de chilenidad por personaje.
- **`dialogue_mod_tomas.asset:24`** (acogedor): *«¡Pruebe no más!»*; **`dialogue_mod_sofia.asset:24`** (acogedor): *«¡Pruebe no más!»*.
- **GDD Anexo B (línea 731)**: *«Ya po, saquemos esto adelante.»* (trabajador).

Hay personajes que usan «no más» y «po» de forma recurrente (tomas, sofia, trabajadores del Anexo B) mientras el GDD dice que no todos deben usar estos modismos. No hay un mapeo claro qué personaje usa qué nivel de chilenidad en los `dialogue_mod_*.asset` reales.

### 2.6 Falta: misiones story_16 a story_20 inexistentes

- El checkpoint referencia el arco `quest_hist_01..20` (capítulos 1–5), pero el glob de `story_*.asset` solo devuelve 15 archivos (`story_01` a `story_15_gran_cena`).
- No existen `story_16_evento`, `story_17_eli`, `story_18_abuelo`, `story_19_reputacion`, `story_20_espinas` (intento de lectura fallido: `not found`).

Las story quedan inconclusas tras `story_15_gran_cena` (capítulo 5); no hay cierre narrativo definido en archivos.

### 2.7 Observación: mesas elegantes descritas en GDD 60.2 pero no iniciales

- **GDD Capítulo 60 (líneas 937–940)**: describe `table_dining_white` (2x2, mantel blanco, terciopelo burdeo, caoba), `table_round_wood` (caoba noble) y `table_bistro_small` (mármol Carrara, bronce, hierro forjado) con alto detalle visual.
- **R15 / DECISION_COMEDOR**: esas mesas elegantes *«se compran después en el catálogo conforme el restaurante progresa»*; el inicio es estrictamente `table_wood` + `chair_wood`.

No es una contradicción, pero el GDD 60.2 describe estas mesas con detalle de «lujo» que contrasta con el comedor humilde inicial; conviene dejar claro en el informe que pertenecen a progresión posterior, no al arranque.

---

## 3. Ideas concretas para que se vea más bonito/acogedor (ordenadas por impacto)

Todas las ideas respetan las reglas AGENTS (R15, R18, R37, R13/R21/R27, R6, R10, R21) y no requieren tocar Unity ni scripts: son propuestas de contenido y decoración para el informe.

### Alto impacto

**3.1 Objetos personales del protagonista en el comedor inicial (impacto: muy alto)**

Añadir al comedor humilde (4 mesas `table_wood` + `chair_wood`) pequeños objetos personales que cuenten la historia del protagonista sin romper R15 (mobiliario inicial humilde) ni R18 (pisos sortingOrder -30, nada de pavimento exterior dentro del restaurante):

- Un **cuaderno de recetas a mano** sobre una mesa o el mostrador (referencia a la fantasía inicial «Empiezo con poco…», GDD 1.1).
- Un **delantal colgado** en el mostrador o una **foto familiar** pequeña en la pared del comedor (objetos personales protagonista, solicitados en el entregable).
- Un **paño de cocina a rayas** sobre una de las mesas o el mostrador.

Estos objetos son decoración humilde y baratita; refuerzan la identidad del local sin añadir mesas elegantes ni pavimento exterior.

**3.2 Detalles de cocina chilena en paredes y mostrador (impacto: alto)**

Aprovechar el mostrador como puente producción→servicio (GDD 8) y las paredes del comedor para agregar identidad chilena:

- **Pizarra de menú** escrita a mano con platos del día (completo, cazuela, pastel de choclo) — ya mencionada en DECISION_COMEDOR como parte del comedor humilde.
- **Macetas pequeñas de albahaca y perejil** en alféizar o repisa de cocina (ingredientes visibles, vincula con `ing_choclo`, `ing_palta`, etc.).
- **Platos visibles físicamente en el mostrador** (GDD 8): mostrar platos preparados listos para servir, no solo vacíos.

Respeta R15 (no se añaden mesas elegantes) y R18 (pisos intactos, nada de exterior dentro del restaurante).

**3.3 Iluminación cálida de contacto detrás del mobiliario de cocina (impacto: alto)**

Aplicar resplandor ambiental estrictamente **detrás** de estaciones y muebles (`sortingOrder = stationRenderer.sortingOrder - 1`), proyectando calidez suave sobre azulejos y piso, sin opacar nunca el mueble ni la comida en cocción.

Respeta **R10** (prohibición taxativa de halos/luces frontales que opaquen objetos de cocina) y **R6** (mínimo 4–6 tonos por material, sombra de contacto, volumen).

### Medio impacto

**3.4 Retrato del mentor Don Mateo en la caja de diálogo del prólogo (impacto: medio)**

Implementar el retrato circular del mentor con marco de madera colonial (72×72 px, PPU 16) ya especificado en **R21 (AGENTS.md)** para el avatar del Chef Mentor Don Mateo. Durante el prólogo, la voz «???» (GDD 36.1 línea 1098) podría mostrarse con este retrato una vez se revela el nombre del mentor.

No rompe R21 (es el avatar canónico del mentor, no un placeholder geométrico) ni R27 (no placeholders blancos).

**3.5 Microdetalles en las 4 mesas iniciales (impacto: medio)**

Sin comprar mesas nuevas, decorar las 4 mesas `table_wood` + `chair_wood` existentes con elementos humildes:

- Una **flor sencilla** en frasco de vidrio pequeño sobre cada mesa.
- **Servilleta de tela** doblada o **menú escrito a mano** sobre el mantel (si lo hubiera) o sobre la mesa.
- **Sillas `chair_wood` orientadas automáticamente** hacia el centro de la mesa (`Chair.UpdateChairFacing`, ya en AGENTS.md 4.7).

Respeta R15 (mobiliario inicial humilde, no se reemplazan las mesas).

**3.6 Sonido de texto/blip configurable por personaje (impacto: medio)**

Ya previsto en **GDD 36.1 (línea 1101)**: *«Sonido de texto/blip configurable por personaje o grupo de voz»*. Asignar un blip distinto a cada comerciante (elena, bruno, tomas, marina, amelia, lucas, sofia) para reforzar su personalidad sin añadir texto.

No rompe ninguna regla AGENTS; es refuerzo auditivo de los `dialogue_mod_*.asset` ya existentes.

### Bajo impacto

**3.7 Bordes biselados y textura madera/pergamino en paneles de diálogo (impacto: bajo)**

Aplicar el estético ya definido en **GDD 36.1 (líneas 1102–1104)** y en el UI Design System (Doc Maestro Fase 7.UI): paneles con cortes biselados, madera y pergamino, sombras suaves; rechazo a cajas rectangulares genéricas.

Consistente con R27 (sin placeholders blancos) y R13/R21 (sin modales centrales intrusivos; los diálogos no deben tapar la acción importante).

**3.8 Sombra de contacto bajo cada mueble y estación (impacto: bajo)**

Asegurar que todo objeto asentado en el suelo proyecte su sombra de oclusión/contacto para no flotar (**R6**, estándar de calidad pixel art). Aplicar a mesas `table_wood`, sillas `chair_wood`, estaciones de cocina y mostradores.

No rompe R18 (pisos en sortingOrder -30, las sombras van sobre el piso sin alterarlo).

---

### Resumen de orden por impacto

| Prioridad | Idea | Reglas AGENTS respetadas |
|-----------|------|--------------------------|
| 1 (muy alto) | Objetos personales del protagonista en comedor | R15, R18 |
| 2 (alto) | Detalles cocina chilena: pizarra, macetas, platos en mostrador | R15, R18 |
| 3 (alto) | Iluminación cálida detrás del mobiliario (sin halos frontales) | R6, R10 |
| 4 (medio) | Retrato Don Mateo en diálogo del prólogo | R21, R27 |
| 5 (medio) | Microdetalles en las 4 mesas iniciales | R15 |
| 6 (medio) | Blip de texto por personaje | — (refuerzo de dialogue_mod_*.asset) |
| 7 (bajo) | Paneles biselados madera/pergamino | R13, R21, R27 |
| 8 (bajo) | Sombra de contacto bajo muebles y estaciones | R6, R18 |

---

**Fin del informe.** Solo se entrega `Reports/L4_12/AGY/REV_HISTORIA.md`; no se toca Unity, git ni otros archivos.
