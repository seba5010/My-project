# HISTORIAS_RESTAURANTE_DISENO — Diseño de la línea del restaurante y encargos telefónicos

**Proyecto:** Villa del Chef · **Área:** solo diseño (no se toca código, `.asset`, `.meta`, escenas, arte ni git)  
**Estado:** PROPUESTA_DE_DISEÑO — pendiente de aprobación del dueño  
**Agente:** dsh (rol diseño) · **Base:** `MISIONES_COLUMNA_V1.md`, `QuestSO.cs`, `CityAccessConfig.cs`, `TutorialManager.cs`, `VDC-L3-02.md`

---

## 0. Reglas de diseño (heredadas, no modificables)

1. Las misiones actuales que usan el mundo abierto/mapa **NO se reemplazan ni se reescriben**: se conservan intactas y se **bloquean** mientras la ciudad esté cerrada; al abrir la ciudad se reactivan las originales y el nuevo hilo del restaurante **no se pierde ni se duplica**.
2. Historias nuevas del restaurante: simples de jugar, trama rica (giros, personajes con motivaciones, consecuencias), vinculadas al restaurante.
3. Misiones nuevas de los 7 comerciantes: hechas **SOLO POR TELÉFONO**, IDs `quest_<comerciante>_01..03`.
4. Nombre del mentor configurable en `TutorialManager.cs:40` (`MentorName = "Don Mateo"`); usar marcador `{mentor}` en los textos.
5. **No inventar rasgos de personalidad** del elenco Friends: usarlos solo como clientes o ayudantes. Comerciantes y mentor sí pueden tener historia.
6. **No nombrar Vicuña ni el valle** en textos de misiones nuevas; decir "el pueblo".
7. Recompensas coherentes con `Reports/L4_12/AGY/VDC-L3-02.md` (Historia: $12.000–60.000).
8. Textos en español chileno natural.
9. Tipos de QuestSO y IDs de receta/ingrediente deben existir realmente (verificados en `Resources/Recipes/` y `Resources/Ingredients/`).

---

## 1. Línea de historia del restaurante para el lanzamiento

**~15 pasos en 5 capítulos, niveles 1 a 9.**  
Reemplaza como **hilo activo** a la Historia original (`story_*` 1–15) solo mientras la ciudad esté bloqueada. Los IDs propuestos son de diseño (`resto_01..resto_15`); ninguno se crea aquí.

Cada paso: título, texto corto (español chileno natural), objetivo jugable con tipo de QuestSO existente, receta/ingrediente existente, nivel, recompensa (oro / XP / reputación), prerrequisito.

### Capítulo 1 — El restaurante que heredaste (N1–N2)

| # | ID | Título | Texto corto | Objetivo (tipo → target) | N | Recompensa | Prerreq |
|---|----|--------|-------------|--------------------------|---|------------|---------|
| 1 | `resto_01` | Las puertas abiertas | "{mentor} me dejó el restaurante de la familia. Es hora de abrir y atender a los primeros 3 clientes del pueblo." | ServeCustomers (2) → — x3 | 1 | 12.000 / 60 / 5 | — |
| 2 | `resto_02` | El plato de la casa | "El cuaderno familiar trae la receta del completo italiano. Cocina 3 y deja que el pueblo la pruebe." | CookDishes (0) → `rec_completo_italiano` x3 | 1 | 14.000 / 70 / 5 | `resto_01` |
| 3 | `resto_03` | El primer encargo por teléfono | "{mentor} me pide que le encargue lechugas frescas a Elena por la app del teléfono, que la ciudad está cerrada." | StartMerchantMission (11) → `quest_elena_01` x1 | 1 | 15.000 / 70 / 5 | `resto_02` |

### Capítulo 2 — El mentor y el primer ayudante (N2–N3)

| # | ID | Título | Texto corto | Objetivo (tipo → target) | N | Recompensa | Prerreq |
|---|----|--------|-------------|--------------------------|---|------------|---------|
| 4 | `resto_04` | Primeros cultivos | "{mentor} dice que un buen restaurante empieza por el huerto. Cosecha 4 tomates para las ensaladas." | HarvestCrops (1) → `crop_tomate` x4 | 2 | 18.000 / 80 / 6 | `resto_03` |
| 5 | `resto_05` | El primer ayudante | "Tomas necesita ayuda en su panadería por teléfono. Acepta su encargo y comienza a trabajar codo a codo." | StartMerchantMission (11) → `quest_tomas_01` x1 | 2 | 20.000 / 90 / 6 | `resto_04` |
| 6 | `resto_06` | Salón con reputación | "El pueblo empieza a hablar del restaurante. Atiende a 15 clientes y sube la reputación." | ServeCustomers (2) → — x15 | 3 | 25.000 / 100 / 7 | `resto_05` |

### Capítulo 3 — El crítico y el cuaderno familiar (N4–N5)

| # | ID | Título | Texto corto | Objetivo (tipo → target) | N | Recompensa | Prerreq |
|---|----|--------|-------------|--------------------------|---|------------|---------|
| 7 | `resto_07` | El crítico | "Sofia me advierte por teléfono que viene un crítico gastronómico disfrazado. Atiéndelo como a cualquier cliente del pueblo." | StartMerchantMission (11) → `quest_sofia_01` x1 | 4 | 28.000 / 110 / 7 | `resto_06` |
| 8 | `resto_08` | La receta perdida | "En el cuaderno familiar aparece una receta de asado que {mentor} no recordaba. Cocina 2 platos para recuperarla." | CookDishes (0) → `rec_asado_parrillero` x2 | 4 | 30.000 / 120 / 8 | `resto_07` |
| 9 | `resto_09` | La terraza del pueblo | "El restaurante crece: desbloquea la terraza interior para recibir a más comensales del pueblo." | UnlockExpansion (7) → `exp_terrace` x1 | 5 | 35.000 / 130 / 8 | `resto_08` |

### Capítulo 4 — Competencia y tormenta (N6–N7)

| # | ID | Título | Texto corto | Objetivo (tipo → target) | N | Recompensa | Prerreq |
|---|----|--------|-------------|--------------------------|---|------------|---------|
| 10 | `resto_10` | La competencia | "Lucas abre un local nuevo por teléfono y tira precios. El {mentor} pide que no baje la guardia y atienda su encargo igual." | StartMerchantMission (11) → `quest_lucas_01` x1 | 6 | 40.000 / 140 / 9 | `resto_09` |
| 11 | `resto_11` | Noche de lluvia | "Una tormenta llena el salón del pueblo: nadie quiere salir. Atiende a 30 clientes en una sola noche." | ServeCustomers (2) → — x30 | 7 | 45.000 / 150 / 9 | `resto_10` |
| 12 | `resto_12` | Maestría del chef | "{mentor} dice que un chef se mide por sus estrellas. Alcanza 5 estrellas de maestría totales." | ReachTotalMasteryStars (9) → — x5 | 7 | 48.000 / 160 / 9 | `resto_11` |

### Capítulo 5 — La celebración del pueblo (N8–N9)

| # | ID | Título | Texto corto | Objetivo (tipo → target) | N | Recompensa | Prerreq |
|---|----|--------|-------------|--------------------------|---|------------|---------|
| 13 | `resto_13` | El cuaderno se completa | "Amelia necesita muebles nuevos para el salón de celebraciones. Compra 1 mesa redonda por teléfono." | BuyFurniture (4) → `table_round` x1 | 8 | 52.000 / 170 / 9 | `resto_12` |
| 14 | `resto_14` | El plato de celebración | "El pueblo pide un gran plato para compartir. Cocina 2 pasteles de choclo para la celebración." | CookDishes (0) → `rec_pastel_choclo` x2 | 8 | 55.000 / 175 / 9 | `resto_13` |
| 15 | `resto_15` | La gran cena del pueblo | "La gran cena del pueblo se sirve desde el restaurante. Atiende a 40 clientes y cierra el capítulo." | ServeCustomers (2) → — x40 | 9 | 60.000 / 180 / 5 | `resto_14` |

**Notas de diseño:**
- Los IDs de receta/ingrediente citados existen en `Resources/Recipes/` y `Resources/Ingredients/` (`rec_completo_italiano`, `rec_asado_parrillero`, `rec_pastel_choclo`, `table_round`, `crop_tomate`, `exp_terrace`).
- Los pasos con `StartMerchantMission` se resuelven por la app Misiones del teléfono (canal `T`; `PhoneUIController.Missions.cs:501-507`), no con presencia en la ciudad.
- Los niveles son monótonos (1→9) y las recompensas de historia caen dentro del rango $12.000–60.000 de `VDC-L3-02.md:52`.

---

## 2. Pedidos por teléfono de los 7 comerciantes

**2 o 3 misiones nuevas por comerciante**, IDs `quest_<comerciante>_01..03` (los 21 arcos existentes), resueltas **SOLO POR TELÉFONO** mientras la ciudad esté bloqueada. Cada comerciante conserva su rubro real y recibe una pequeña historia personal (sin inventar rasgos de Friends).

### Elena — Verdulería (vegetales, ensaladas)

| ID | Título | Texto corto | Tipo → objetivo | N | Prerreq | Recompensa | Historia personal |
|----|--------|-------------|-----------------|---|---------|------------|-------------------|
| `quest_elena_01` | La caja justa | "Elena necesita 3 lechugas frescas para las ensaladas del pueblo. Cómpralas por teléfono y entrégalas." | CollectIngredients (5) → `ing_lettuce` x3 | 1 | `story_03_elena` | 3.000 / 40 / 3 | Elena regenta la verdulería y cuida los productos de temporada. |
| `quest_elena_02` | Ensalada para el comedor | "Elena quiere que prepares 2 ensaladas chilenas con sus lechugas. Cocínalas y sirve." | CookDishes (0) → `rec_ensalada_chilena` x2 | 2 | `quest_elena_01` | 5.000 / 55 / 4 | Su lechuga es la base del comedor; valora la calidad por encima del precio. |
| `quest_elena_03` | La cosecha de Elena | "Elena celebra que su huerto rindió más de lo esperado. Sirve a 6 clientes con ensalada." | ServeCustomers (2) → — x6 | 3 | `quest_elena_02` | 8.000 / 70 / 5 | Quiere que el restaurante use solo lo fresco de su puesto. |

### Tomas — Panadería (panes y masas)

| ID | Título | Texto corto | Tipo → objetivo | N | Prerreq | Recompensa | Historia personal |
|----|--------|-------------|-----------------|---|---------|------------|-------------------|
| `quest_tomas_01` | Pan recién horneado | "Tomas necesita 3 panes amasados para el desayuno del pueblo. Compra o cocina por teléfono." | CookDishes (0) → `rec_pan_amasado` x3 | 2 | `story_05_tomas` | 3.200 / 45 / 3 | Tomas es el panadero del bulevar; su pan abre las mañanas del pueblo. |
| `quest_tomas_02` | Hallulla para la mesa | "Tomas pide que hornees 2 hallullas y las sirvas en el comedor." | CookDishes (0) → `rec_hallulla` x2 | 3 | `quest_tomas_01` | 5.500 / 60 / 4 | Su horno funciona desde antes que el restaurante; aprecia que se use su pan. |
| `quest_tomas_03` | El gran banquete de pan | "Sirve a 8 clientes con pan de Tomas en la mesa durante una sola jornada." | ServeCustomers (2) → — x8 | 4 | `quest_tomas_02` | 9.000 / 80 / 5 | Suele llevar pan caliente al restaurante como gesto de vecindad. |

### Bruno — Carnicería (carnes y asados)

| ID | Título | Texto corto | Tipo → objetivo | N | Prerreq | Recompensa | Historia personal |
|----|--------|-------------|-----------------|---|---------|------------|-------------------|
| `quest_bruno_01` | Carne para el asado | "Bruno necesita 3 cortes de carne para el asado familiar. Consíguelos por teléfono." | CollectIngredients (5) → `ing_carne_vacuno` x3 | 3 | `story_07_bruno` | 3.500 / 50 / 3 | Bruno es el carnicero del pueblo y conoce cada corte de memoria. |
| `quest_bruno_02` | Asado a la parrillera | "Bruno quiere que prepares 2 asados parrilleros con su carne y los sirvas." | CookDishes (0) → `rec_asado_parrillero` x2 | 4 | `quest_bruno_01` | 6.000 / 65 / 4 | Valora que se respete el punto de cocción; es orgulloso de su carne. |
| `quest_bruno_03` | La parrilla del pueblo | "Sirve a 10 clientes con platos de carne de Bruno en una noche." | ServeCustomers (2) → — x10 | 5 | `quest_bruno_02` | 10.000 / 85 / 5 | Quiere que el restaurante sea conocido por su asado de pueblo. |

### Sofia — Quesería (quesos y lácteos)

| ID | Título | Texto corto | Tipo → objetivo | N | Prerreq | Recompensa | Historia personal |
|----|--------|-------------|-----------------|---|---------|------------|-------------------|
| `quest_sofia_01` | Queso fresco para el comedor | "Sofia necesita 3 piezas de queso para las empanadas del pueblo. Consíguelas por teléfono." | CollectIngredients (5) → `ing_cheese` x3 | 4 | `story_08_sofia` | 3.800 / 55 / 3 | Sofia lleva la quesería y cura sus quesos con tiempo y paciencia. |
| `quest_sofia_02` | Empanada de queso al horno | "Sofia pide que cocines 2 empanadas de queso y las sirvas calientes." | CookDishes (0) → `rec_empanada_queso` x2 | 5 | `quest_sofia_01` | 6.500 / 70 / 4 | Sus empanadas de queso son el postre informal del barrio. |
| `quest_sofia_03` | Leche asada para cerrar | "Sirve a 6 clientes con leche asada de Sofia para cerrar el turno." | CookDishes (0) → `rec_leche_asada` x6 | 6 | `quest_sofia_02` | 11.000 / 90 / 5 | Le gusta cerrar el día con un postre dulce compartido. |

### Lucas — Pescadería (pescado del mar)

| ID | Título | Texto corto | Tipo → objetivo | N | Prerreq | Recompensa | Historia personal |
|----|--------|-------------|-----------------|---|---------|------------|-------------------|
| `quest_lucas_01` | Pescado fresco del día | "Lucas necesita 2 salmones para el comedor. Consíguelos por teléfono antes de que cierren." | CollectIngredients (5) → `ing_salmon` x2 | 5 | `story_10_lucas` | 4.000 / 60 / 3 | Lucas trae el pescado del puerto y lo vende en el puesto del bulevar. |
| `quest_lucas_02` | Pescado frito al plato | "Lucas quiere que prepares 2 pescados fritos y los sirvas con guarnición." | CookDishes (0) → `rec_pescado_frito` x2 | 6 | `quest_lucas_01` | 7.000 / 75 / 4 | Su pescado frito es la referencia del pueblo los viernes. |
| `quest_lucas_03` | Noche de mar en el salón | "Sirve a 8 clientes con pescado de Lucas durante una noche completa." | ServeCustomers (2) → — x8 | 7 | `quest_lucas_02` | 12.000 / 95 / 5 | Cree que el restaurante y su pescadería se necesitan el uno al otro. |

### Marina — Mariscos y costera (caldos y mar)

| ID | Título | Texto corto | Tipo → objetivo | N | Prerreq | Recompensa | Historia personal |
|----|--------|-------------|-----------------|---|---------|------------|-------------------|
| `quest_marina_01` | Dos maneras correctas | "Marina necesita 2 salmones para su caldo. Compra los ingredientes por teléfono." | CollectIngredients (5) → `ing_salmon` x2 | 6 | `story_12_marina` | 4.200 / 65 / 3 | Marina conoce el mar como la palma de su mano y no acepta pescado de segunda. |
| `quest_marina_02` | Preparar antes de prender | "Marina pide que elabores 1 salsa tartara y la tengas lista para el servicio." | CraftItems (6) → `craft_salsa_tartara` x1 | 6 | `quest_marina_01` | 7.500 / 80 / 4 | Prefiere que todo esté listo antes de empezar a cocinar. |
| `quest_marina_03` | La versión del barrio | "Marina quiere que cocines 2 pescados fritos para una mesa especial del barrio." | CookDishes (0) → `rec_pescado_frito` x2 | 7 | `quest_marina_02` | 13.000 / 100 / 5 | Tiene una receta de caldillo que guarda para los días de tormenta. |

### Amelia — Bazar y especias (muebles y dulces)

| ID | Título | Texto corto | Tipo → objetivo | N | Prerreq | Recompensa | Historia personal |
|----|--------|-------------|-----------------|---|---------|------------|-------------------|
| `quest_amelia_01` | Listo el espacio | "Amelia necesita 1 mesa redonda para ampliar el salón. Compra el mueble por teléfono." | BuyFurniture (4) → `table_round` x1 | 7 | `story_13_amelia` | 4.500 / 70 / 3 | Amelia decora los espacios y cree que el entorno invita a quedarse. |
| `quest_amelia_02` | Se acabó el ingrediente | "Amelia pide que cocines 1 cazuela de pollo para una visita inesperada." | CookDishes (0) → `rec_cazuela_pollo` x1 | 8 | `quest_amelia_01` | 8.000 / 90 / 4 | Siempre tiene un ingrediente de repuesto para salvar el servicio. |
| `quest_amelia_03` | Que quede tiempo para conversar | "Sirve a 5 clientes y deja que el salón se llene de charla y risas." | ServeCustomers (2) → — x5 | 8 | `quest_amelia_02` | 14.000 / 110 / 5 | Para Amelia, el restaurante es también un lugar de encuentro del pueblo. |

**Notas de la sección 2:**
- Todos los IDs de receta/ingrediente/mueble citados existen (`ing_lettuce`, `ing_carne_vacuno`, `ing_cheese`, `ing_salmon`, `rec_ensalada_chilena`, `rec_pan_amasado`, `rec_hallulla`, `rec_asado_parrillero`, `rec_empanada_queso`, `rec_leche_asada`, `rec_pescado_frito`, `rec_cazuela_pollo`, `craft_salsa_tartara`, `table_round`).
- Niveles monótonos dentro de cada arco (01 < 02 < 03) y acordes con `MISIONES_COLUMNA_V1.md`.
- Los encargos se aceptan y entregan por la app Misiones del teléfono (canal `T`); no requieren entrar a la ciudad.

---

## 3. Regla de activación (ciudad bloqueada vs. abierta)

| Estado de la ciudad | Qué se ofrece | Qué queda bloqueado | Qué pasa al cambiar de estado |
|---------------------|---------------|---------------------|-------------------------------|
| **Bloqueada** (`CityAccessConfig.mode = Bloqueada`, `CityAccessConfig.cs:40`, default sin asset en `Resources/Config/CityAccessConfig`) | El **nuevo hilo del restaurante** (`resto_01..resto_15`) como hilo activo único, y los **encargos telefónicos de los 7 comerciantes** (`quest_*_01..03`) por la app Misiones del teléfono. | Las **15 misiones de Historia originales** (`story_01..story_15`) quedan bloqueadas como hilo activo; no se ofrecen ni avanzan. | — |
| **Abierta** (`PorNivel` al nivel requerido o `Abierta`) | Se **reactivan las 15 misiones originales** (`story_01..story_15`) con sus prerrequisitos y recompensas originales. El nuevo hilo del restaurante **no se pierde ni se duplica**: permanece disponible como historia alternativa/completada, no se reinicia ni se ofrece dos veces. | Los encargos telefónicos siguen disponibles (no se eliminan). | — |

**Mecánica propuesta (solo diseño):**
- Un booleano `historiaRestauranteActiva` selecciona qué hilo aparece como "Próximo objetivo" en el tracker (`QuestHUDTrackerUI`, esquina superior derecha, sin modales centrales — `AGENTS.md` regla 12).
- Mientras `CityAccessConfig.IsCityAccessAllowed` devuelva `false`, el hilo original `story_*` se excluye de la oferta activa y se sustituye por `resto_01` (y sucesivos).
- Al volver `true`, se restaura el hilo `story_*` desde donde estaba (o desde el inicio si no se empezó) y el hilo `resto_*` se marca como completado/alternativo, sin duplicar pasos ni recompensas ya entregadas.

---

## 4. Misiones actuales que dependen del mapa y deben bloquearse (evidencia archivo:línea)

Según `MISIONES_COLUMNA_V1.md:15`, **ninguna de las 59 misiones exige físicamente la escena `05_Vicuna`**. Sin embargo, varias **nombran una ubicación física de la ciudad** en su texto y, con la ciudad bloqueada, no pueden cumplirse como están escritas. Estas son las que deben reescribirse (o bloquearse como hilo activo) antes de que el jugador pueda acceder al mapa:

| Misión | Problema | Evidencia |
|--------|----------|-----------|
| `story_03_elena` | El texto y el `hintText` nombran "la Verdulería del **bulevar norte**" (ubicación física de la ciudad). | `Resources/Quests/story_03_elena.asset:17` (description y hintText) |
| `story_15_gran_cena` | El título nombra "**Vicuña**". | `Resources/Quests/story_15_gran_cena.asset:16` (title) |
| Las 7 entradas de Historia que mencionan al comerciante o su negocio en `hintText` | Envían al jugador a un puesto físico de la ciudad mientras está cerrado. | `MISIONES_COLUMNA_V1.md:237` (`story_03`, `story_05`, `story_07`, `story_08`, `story_10`, `story_12`, `story_13`) |

**Misiones que funcionan con ciudad bloqueada (no se bloquean, solo usan canal teléfono):**
- Las **28 misiones con canal `T`** (7 entradas de Historia + 21 encargos de arco) se ofrecen y aceptan por la app Misiones del teléfono (`PhoneUIController.Missions.cs:501-507,519,528,538-539,587-598`; `QuestManager.AcceptArcQuest` `QuestManager.cs:527-550`). Ninguna está marcada con `X` (`MISIONES_COLUMNA_V1.md:235`).

**Regla de bloqueo del hilo original:**
- Mientras la ciudad esté bloqueada, las **15 misiones de Historia originales** (`story_01..story_15`) se bloquean como hilo activo y son sustituidas por el hilo del restaurante (`resto_01..resto_15`).
- Al abrir la ciudad, se reactivan las originales y el hilo del restaurante **no se pierde ni se duplica**.

---

## 5. Verificación de IDs citados (solo lectura)

- QuestSO tipos: `QuestSO.cs:5-25` (CookDishes 0, HarvestCrops 1, ServeCustomers 2, EarnCoins 3, BuyFurniture 4, CollectIngredients 5, CraftItems 6, UnlockExpansion 7, MasterRecipe 8, ReachTotalMasteryStars 9, StartMerchantMission 11, ReachRecipeStars 10).
- Recetas existentes verificadas en `Resources/Recipes/`: `rec_completo_italiano`, `rec_asado_parrillero`, `rec_pastel_choclo`, `rec_ensalada_chilena`, `rec_pan_amasado`, `rec_hallulla`, `rec_empanada_queso`, `rec_leche_asada`, `rec_pescado_frito`, `rec_cazuela_pollo`, `rec_burger`, `rec_pizza`, `rec_fries`.
- Ingredientes existentes verificados: `ing_lettuce`, `ing_carne_vacuno`, `ing_cheese`, `ing_salmon`, `crop_tomate`.
- Muebles/expansiones existentes: `table_round`, `exp_terrace`, `exp_crops`.
- Nombre del mentor: `TutorialManager.cs:40` `MentorName = "Don Mateo"` (marcador `{mentor}`).
- Ciudad bloqueada por defecto: `CityAccessConfig.cs:40` (`mode = CityAccessMode.Bloqueada`), sin asset en `Resources/Config/CityAccessConfig.asset` (`CityAccessConfig.cs:23,55-75`).
- Escala de recompensas historia: `VDC-L3-02.md:52` ($12.000–60.000).

