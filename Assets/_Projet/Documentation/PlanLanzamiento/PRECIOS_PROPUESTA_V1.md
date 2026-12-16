# Propuesta de Precios V1 — Villa del Chef

**Documento:** `Assets/_Projet/Documentation/PlanLanzamiento/PRECIOS_PROPUESTA_V1.md`  
**Fecha:** 2026-12-16  
**Tarjeta:** D16 · Precios de platos e insumos alineados al mercado chileno  
**Estado:** Propuesta de solo lectura, pendiente de aprobación del dueño. No se modificó ningún `.asset`, `.cs`, escena, `.png` o `.meta`.

> **Aviso de ejecución:** El entorno de esta sesión no dispone de terminal/shell. Todos los cálculos se realizaron por inspección de assets y código y con aritmética asistida en memoria. No se ejecutó Unity, `dotnet build` ni pruebas EditMode/PlayMode. No se creó ningún archivo fuera de este informe y del anexo al final de `AI_SESSION_LOG.md`.

---

## 1. Resumen ejecutivo

- **Unidad monetaria:** 1 moneda = 10 CLP. Todos los precios de este documento están expresados en **monedas**; el equivalente en CLP se muestra en la tabla de platos.
- **Anclas del dueño (`PRECIOS_CLP_ANCLAS.md`):**
  - Completos: **120–150 monedas**.
  - Platos de fondo: **~500 monedas**.
  - Costo de insumos objetivo: **30–35 % del precio de venta**.
- **Resultado de la propuesta:**
  - Las **76 recetas visibles** (excluidas las 6 ocultas y las preparaciones `prep_`) quedan en una banda de costo de **30,0 % a 34,7 %**.
  - Los 3 completos ancla quedan en: Completo Italiano **140** (31,4 %), Completo Completo **140** (30,0 %), Completo Dinámico **150** (34,7 %).
  - El precio de venta propuesto se calcula como `redondear5(costo_insumos / 0,325)`, salvo los completos ancla fijados directamente en 140/140/150.
  - Se propone una nueva matriz de `buyPrice` por porción de ingrediente (solo valores numéricos; **ningún arte ni `.meta` se toca**, incluidos los Lotes 01–08 protegidos).
- **Impacto simulado (68 platos automáticos, modelo de `EconomySimulator`):**
  - El ingreso/hora de la curva V1 sube en promedio **×1,578** respecto de los precios actuales de los activos (×1,502 para todos los platos automáticos).
  - En la simulación oficial en runtime (base CLP ÷ 10), la propuesta queda **por debajo** de los ingresos actuales (×0,37 en L1 a ×0,56–0,65 en niveles altos), porque los precios CLP de runtime superan las anclas del dueño.
- **Advertencia crítica de runtime:** `ChileEconomyPrices.ApplyToLoadedResources()` se ejecuta con `[RuntimeInitializeOnLoadMethod(BeforeSceneLoad)]` y sobrescribe en memoria los `sellPrice`, `buyPrice`, `cost` y `costGold` con valores escala CLP. **Editar solo los assets no cambiaría el juego en ejecución** mientras ese override siga activo; se requiere decisión del dueño para actualizarlo o desactivarlo (ver sección 9).
- **Ajuste mínimo de costos/recompensas:** como el ingreso frente a los activos actuales sube ×1,58, se propone —opcional y sujeto a aprobación— escalar muebles, expansiones y contratación ×~1,58 (redondeado a 50) para conservar el ritmo de progresión (sección 8).

---

## 2. Alcance y fuentes

### 2.1 Recetas incluidas
- **76 recetas visibles** (`hiddenInV1: 0`, no `prep_`).
- **6 recetas ocultas excluidas** (`hiddenInV1: 1`): `rec_apple_pie`, `rec_burger`, `rec_cazuela`, `rec_hotdog`, `rec_mote_con_huesillos`, `rec_pastel_de_choclo`.
- **Subconjunto de economía automática (68 recetas)** usado en la simulación: además de las ocultas, excluye las de `discoveryMode != 0` (`rec_cabrito_al_jugo`, `rec_churrasca_queso_cabra`, `rec_dulce_papaya_elqui`, `rec_empanada_secreta_elqui`, `rec_pastel_choclo_abuela`) y las que exigen maestría (`rec_cazuela_vacuno`, `rec_dobladitas`, `rec_empanada_camaron_queso`).

### 2.2 Fuentes inspeccionadas
- `Assets/_Projet/Resources/Recipes/*.asset` (precios, niveles, `hiddenInV1`, `discoveryMode`, maestría, tiempos).
- `Assets/_Projet/Resources/Ingredients/*.asset` (`buyPrice`; `ing_sal_mar.asset` usa el campo legado `baseBuyPrice: 10`, asumido como 10 monedas).
- `Assets/_Projet/Resources/Furniture/*.asset` y `Expansions/*.asset`.
- `Assets/_Projet/Scripts/Core/Editor/RecipeBookV1Applier.cs` (6 recetas ocultas y curva V1 de 22 recetas).
- `Assets/_Projet/Scripts/Core/Editor/EconomySimulator.cs` (modelo de simulación).
- `Assets/_Projet/Scripts/Economy/ChileEconomyPrices.cs` (mapa CLP runtime).
- `Assets/_Projet/Documentation/PlanLanzamiento/PRECIOS_CLP_ANCLAS.md`, `ECONOMIA_SIMULACION_V1.md`, `RECETARIO_V1.md`, `PLAN_LANZAMIENTO_JUGABILIDAD_2026_12.md`.

### 2.3 Cálculo del costo de ingredientes
- Costo = suma de `(cantidad de la receta × buyPrice propuesto/actual de la porción)`.
- Los intermedios con precio 0 se costean siguiendo su receta `prep_` (máx. profundidad 4, igual que el simulador):
  - `ing_cabrito_guisado` ← `prep_guisar_cabrito`: `ing_cabrito_crudo` + `ing_cebolla_picada` + `ing_caldo` (26 s).
  - `ing_papaya_almibar` ← `prep_almibar_papaya`: `ing_papaya_entera` + `ing_azucar` + `ing_agua_potable` (45 s).
  - `ing_churrasca_dorada` ← `prep_dorar_churrasca` → `prep_amasar_churrasca`: `ing_flour` + `ing_agua_potable` + `ing_sal_mar` (32 s).
- Los costos "actuales" de la tabla se calcularon con los `buyPrice` actuales de los activos (con la salvedad de `ing_sal_mar = 10`), no con los precios CLP runtime.

---

## 3. Criterios de calibración y anclas

### 3.1 Anclas duras
1. **Completo Italiano = 140 monedas** (ancla central del rango 120–150). Costo propuesto 44 → **31,4 %**.
2. **Completo Completo = 140 monedas** (extremo inferior del rango). Costo 42 → **30,0 %**.
3. **Completo Dinámico = 150 monedas** (extremo superior). Costo 52 → **34,7 %**.
4. **Platos de fondo ancla ≈ 500 monedas:** se fijan por costo/0,325 y caen alrededor de 500 cuando la composición de la receta lo permite (cazuelas 510–525, carbonada 510, pastel de choclo 550, charquicán 435–475, porotos 410–420, humitas 405, pantrucas 340, lentejas 480).

### 3.2 Método
- Se definió primero un vector de **precios por porción de ingrediente** en monedas coherente con el mercado chileno (por ejemplo: porción de vacuno asado 80, pollo cocido 65, salmón 70, camarón 85, jaiba 95, queso de cabra 45, pan 8, huevo 8, mayonesa 5, tomate picado 6, palta molida 10, harina 14, azúcar 8, leche 15, té 22, café 30).
- Luego se calculó el costo de cada receta con ese vector y se fijó `precio = redondear5(costo / 0,325)`.
- Se ajustaron los ingredientes de alto impacto (carnes, mariscos, legumbres, caldo, choclo pastelera, mezcla de chocolate, huevo cocido, masa amasada) hasta que **las 76 recetas** quedaran dentro de 30–35 % y los completos ancla respetaran 120–150.
- **Criterio de justificación por categoría:**
  - *Completos y sándwiches:* ancla 120–150 solo aplica a los completos clásicos; sándwiches de mayor porción (Chacarero 410, As Italiano 305, Barros Luco 370, Lomito 290, Churrasco Italiano 335) escalan por costo de proteína y pan.
  - *Platos de fondo / olla:* ancla ~500; los valores menores (pantrucas 340, humitas 405, porotos 410–420) reflejan recetas de menor costo proteico; los mayores (cabrito al jugo 660) son preparaciones premium.
  - *Mariscos:* mayor precio unitario (490–785) por costo real de mariscos; paila marina 785 y pulmay 710 como platos de mayor valor.
  - *Parrilla / Carne:* 275–630 según corte y guarnición; anticuchos 630 y asado parrillero 595 en el extremo alto.
  - *Empanadas:* 205–420; la de queso 205, las de pino/mariscos 350–375, camarón queso 420.
  - *Fritos / Sopaipillas:* 80–300; sopaipillas 80, calzones 125, papas fritas 135, milcao 300.
  - *Postres / Bebida / Once:* 25–285; bebidas y panes 25–130, postres 165–285; se corrigen a la baja casos cuyo precio actual superaba el valor de mercado (kuchen 205, leche asada 165, mote con huesillos 100, tostadas 25).
  - *Entradas / Acompañamiento:* ensalada chilena 95 y pebre 110, proporcionales a su costo de insumos.
- **Distribución de cambios en platos:** 62 suben, 12 bajan, 2 se mantienen (Completo Italiano y Completo Completo). Suma de precios actuales 14.085 → propuesta 24.275 monedas (×1,72 simple, sin ponderar por demanda).

---

## 4. Tabla de platos propuestos (76 recetas visibles)

| ID | Nombre | Categoría | Precio actual (monedas) | Costo ingredientes actual | Precio propuesto | Costo ingredientes propuesto | Equivalente CLP | % costo |
|---|---|---|---:|---:|---:|---:|---:|---:|
| rec_anticuchos | Anticuchos Parrilleros Criollos | Parrilla / Carne | 250 | 86 | 630 | 205 | 6.300 | 32,5 % |
| rec_arroz_con_leche | Arroz con Leche Cremoso | Postre / Bebida / Once | 150 | 40 | 185 | 60 | 1.850 | 32,4 % |
| rec_as_italiano | As Italiano | Completo / Sándwich | 160 | 68 | 305 | 99 | 3.050 | 32,5 % |
| rec_asado_parrillero | Asado Criollo a la Parrilla | Parrilla / Carne | 270 | 90 | 595 | 194 | 5.950 | 32,6 % |
| rec_ave_palta | Ave Palta | Completo / Sándwich | 150 | 48 | 195 | 63 | 1.950 | 32,3 % |
| rec_barros_jarpa | Barros Jarpa | Completo / Sándwich | 140 | 47 | 285 | 92 | 2.850 | 32,3 % |
| rec_barros_luco | Barros Luco | Completo / Sándwich | 165 | 50 | 370 | 120 | 3.700 | 32,4 % |
| rec_bebida_frutilla | Licuado de Frutilla | Postre / Bebida / Once | 90 | 28 | 130 | 43 | 1.300 | 33,1 % |
| rec_bebida_mandarina | Jugo de Mandarina | Postre / Bebida / Once | 90 | 12 | 75 | 24 | 750 | 32,0 % |
| rec_bebida_manzana | Jugo de Manzana | Postre / Bebida / Once | 90 | 12 | 75 | 24 | 750 | 32,0 % |
| rec_cabrito_al_jugo | Cabrito al jugo | Plato de fondo / Olla | 390 | 114 | 660 | 214 | 6.600 | 32,4 % |
| rec_cafe | Café de filtro | Postre / Bebida / Once | 30 | 8 | 105 | 34 | 1.050 | 32,4 % |
| rec_caldillo_de_congrio | Caldillo de Congrio | Marisco | 270 | 59 | 490 | 160 | 4.900 | 32,7 % |
| rec_calzones_rotos | Calzones Rotos Tradicionales | Frito / Sopaipilla | 155 | 28 | 125 | 40 | 1.250 | 32,0 % |
| rec_carbonada | Carbonada Casera | Plato de fondo / Olla | 210 | 52 | 510 | 166 | 5.100 | 32,5 % |
| rec_cazuela_pollo | Cazuela de Pollo de Campo | Plato de fondo / Olla | 220 | 58 | 510 | 166 | 5.100 | 32,5 % |
| rec_cazuela_vacuno | Cazuela de Vacuno | Plato de fondo / Olla | 240 | 63 | 525 | 171 | 5.250 | 32,6 % |
| rec_chacarero | Chacarero Tradicional | Completo / Sándwich | 180 | 62 | 410 | 134 | 4.100 | 32,7 % |
| rec_chapaleles | Chapaleles Chiloé | Frito / Sopaipilla | 160 | 28 | 195 | 64 | 1.950 | 32,8 % |
| rec_charquican | Charquicán Campesino | Plato de fondo / Olla | 200 | 53 | 435 | 141 | 4.350 | 32,4 % |
| rec_charquican_con_huevo | Charquicán con Huevo Frito | Plato de fondo / Olla | 220 | 61 | 475 | 155 | 4.750 | 32,6 % |
| rec_chupe_de_jaiba | Chupe de Jaiba Gratinado | Marisco | 310 | 86 | 705 | 229 | 7.050 | 32,5 % |
| rec_churrasca_queso_cabra | Churrasca con queso de cabra | Completo / Sándwich | 220 | 64 | 220 | 71 | 2.200 | 32,3 % |
| rec_churrasco_italiano | Churrasco Italiano | Completo / Sándwich | 175 | 69 | 335 | 109 | 3.350 | 32,5 % |
| rec_completo_completo | Completo Completo | Completo / Sándwich | 145 | 54 | 140 | 42 | 1.400 | 30,0 % |
| rec_completo_dinamico | Completo Dinámico | Completo / Sándwich | 155 | 68 | 150 | 52 | 1.500 | 34,7 % |
| rec_completo_italiano | Completo Italiano | Completo / Sándwich | 140 | 60 | 140 | 44 | 1.400 | 31,4 % |
| rec_costillar_de_cerdo | Costillar de Cerdo al Horno | Parrilla / Carne | 270 | 73 | 510 | 165 | 5.100 | 32,4 % |
| rec_curanto_en_olla | Curanto en Olla (Pulmay) | Marisco | 340 | 80 | 590 | 192 | 5.900 | 32,5 % |
| rec_dobladitas | Dobladitas Criollas | Postre / Bebida / Once | 75 | 24 | 90 | 29 | 900 | 32,2 % |
| rec_dulce_papaya_elqui | Dulce de papaya del Elqui | Postre / Bebida / Once | 180 | 45 | 285 | 92 | 2.850 | 32,3 % |
| rec_empanada_camaron_queso | Empanada Camarón Queso | Empanada | 220 | 50 | 420 | 136 | 4.200 | 32,4 % |
| rec_empanada_mariscos | Empanada de Mariscos | Empanada | 210 | 51 | 375 | 122 | 3.750 | 32,5 % |
| rec_empanada_pino | Empanada de Pino al Horno | Empanada | 190 | 52 | 350 | 113 | 3.500 | 32,3 % |
| rec_empanada_queso | Empanada de Queso Frita | Empanada | 150 | 32 | 205 | 67 | 2.050 | 32,7 % |
| rec_empanada_secreta_elqui | Empanada Secreta del Valle | Empanada | 235 | 52 | 350 | 113 | 3.500 | 32,3 % |
| rec_ensalada_chilena | Ensalada Chilena Fresca | Entrada / Acompañamiento | 90 | 26 | 95 | 31 | 950 | 32,6 % |
| rec_fries | Papas Fritas Crujientes | Frito / Sopaipilla | 80 | 34 | 135 | 44 | 1.350 | 32,6 % |
| rec_hallulla | Hallulla Tradicional | Postre / Bebida / Once | 65 | 22 | 90 | 29 | 900 | 32,2 % |
| rec_humitas | Humitas Chilenas con Albahaca | Plato de fondo / Olla | 210 | 48 | 405 | 132 | 4.050 | 32,6 % |
| rec_kuchen_de_manzana | Kuchen de Manzana Sureño | Postre / Bebida / Once | 230 | 43 | 205 | 67 | 2.050 | 32,7 % |
| rec_leche_asada | Leche Asada Casera | Postre / Bebida / Once | 180 | 40 | 165 | 54 | 1.650 | 32,7 % |
| rec_lemon_pie | Pie de Limón Merengado | Postre / Bebida / Once | 165 | 34 | 180 | 58 | 1.800 | 32,2 % |
| rec_lentejas_con_longaniza | Lentejas con Longaniza | Plato de fondo / Olla | 230 | 47 | 480 | 156 | 4.800 | 32,5 % |
| rec_lomito_italiano | Lomito Italiano | Completo / Sándwich | 175 | 67 | 290 | 94 | 2.900 | 32,4 % |
| rec_longaniza_con_papas | Longaniza con Papas y Pebre | Parrilla / Carne | 200 | 67 | 435 | 141 | 4.350 | 32,4 % |
| rec_machas_a_la_parmesana | Machas a la Parmesana | Marisco | 280 | 70 | 650 | 212 | 6.500 | 32,6 % |
| rec_milcao | Milcao Frito Chilote | Frito / Sopaipilla | 170 | 45 | 300 | 98 | 3.000 | 32,7 % |
| rec_mote_huesillos | Mote con Huesillos Helado | Postre / Bebida / Once | 160 | 14 | 100 | 32 | 1.000 | 32,0 % |
| rec_paila_marina | Paila Marina Tradicional | Marisco | 290 | 90 | 785 | 255 | 7.850 | 32,5 % |
| rec_pan_amasado | Pan Amasado Calentito | Postre / Bebida / Once | 70 | 24 | 90 | 29 | 900 | 32,2 % |
| rec_pantrucas | Pantrucas Criollas | Plato de fondo / Olla | 200 | 40 | 340 | 111 | 3.400 | 32,6 % |
| rec_pastel_choclo | Pastel de Choclo en Greda | Plato de fondo / Olla | 280 | 68 | 550 | 178 | 5.500 | 32,4 % |
| rec_pastel_choclo_abuela | Pastel de Choclo de la Abuela | Plato de fondo / Olla | 310 | 68 | 550 | 178 | 5.500 | 32,4 % |
| rec_pebre | Pebre Cuchareado | Entrada / Acompañamiento | 80 | 29 | 110 | 35 | 1.100 | 31,8 % |
| rec_pescado_frito | Pescado Frito con Papas Fritas | Marisco | 230 | 65 | 315 | 103 | 3.150 | 32,7 % |
| rec_pizza | Pizza Margarita | Plato de fondo / Olla | 190 | 42 | 220 | 72 | 2.200 | 32,7 % |
| rec_pollo_frito | Pollo Frito Crujiente | Frito / Sopaipilla | 210 | 35 | 225 | 73 | 2.250 | 32,4 % |
| rec_porotos_con_riendas | Porotos con Riendas | Plato de fondo / Olla | 240 | 52 | 410 | 134 | 4.100 | 32,7 % |
| rec_porotos_granados | Porotos Granados con Mazamorra | Plato de fondo / Olla | 250 | 43 | 420 | 136 | 4.200 | 32,4 % |
| rec_prietas_con_papas | Prietas con Papas Cocidas | Parrilla / Carne | 210 | 49 | 275 | 89 | 2.750 | 32,4 % |
| rec_pulmay | Pulmay Costero | Marisco | 330 | 81 | 710 | 230 | 7.100 | 32,4 % |
| rec_queque_chocolate | Queque de Chocolate | Postre / Bebida / Once | 90 | 14 | 130 | 42 | 1.300 | 32,3 % |
| rec_ramen | Ramen Tradicional | Plato de fondo / Olla | 185 | 64 | 530 | 173 | 5.300 | 32,6 % |
| rec_roscas | Roscas Dulces Tradicionales | Frito / Sopaipilla | 155 | 34 | 145 | 47 | 1.450 | 32,4 % |
| rec_salmon_grill | Salmón Grill con Papa Asada | Marisco | 255 | 48 | 340 | 110 | 3.400 | 32,4 % |
| rec_sopaipillas | Sopaipillas Tradicionales | Frito / Sopaipilla | 90 | 21 | 80 | 26 | 800 | 32,5 % |
| rec_sopaipillas_pasadas | Sopaipillas Pasadas | Frito / Sopaipilla | 130 | 31 | 115 | 38 | 1.150 | 33,0 % |
| rec_steak | Bife de Lomo Jugoso | Parrilla / Carne | 220 | 66 | 540 | 175 | 5.400 | 32,4 % |
| rec_strawberry_cake | Tarta de Frutillas Frescas | Postre / Bebida / Once | 240 | 58 | 285 | 93 | 2.850 | 32,6 % |
| rec_sushi | Rolls de Salmón | Marisco | 210 | 44 | 340 | 110 | 3.400 | 32,4 % |
| rec_tacos | Tacos con Carne y Queso | Parrilla / Carne | 160 | 48 | 355 | 116 | 3.550 | 32,7 % |
| rec_te | Infusión de té | Postre / Bebida / Once | 30 | 4 | 70 | 22 | 700 | 31,4 % |
| rec_tomatican | Tomaticán de Campo | Plato de fondo / Olla | 195 | 57 | 450 | 146 | 4.500 | 32,4 % |
| rec_tostadas | Tostadas | Postre / Bebida / Once | 30 | 6 | 25 | 8 | 250 | 32,0 % |
| rec_waffle | Waffles con Frutas | Postre / Bebida / Once | 125 | 40 | 190 | 61 | 1.900 | 32,1 % |

*Costos "actual" calculados con los `buyPrice` actuales de los activos (sal de mar = 10 por campo legado). CLP = monedas × 10.*

---

## 5. Propuesta de ajuste de `buyPrice` de ingredientes

**Naturaleza del cambio:** únicamente valores numéricos de `buyPrice` (precio de compra por porción). **No se modifica ningún `.png`, `.meta`, sprite ni arte asociado**. Los ingredientes pertenecientes a los Lotes 01–08 blindados se marcan en la columna "Lote protegido"; en ellos solo se propone el cambio numérico de precio, quedando su arte patrimonial intacto.

Los ingredientes de los Lotes 01–08 no listados aquí (por ejemplo, `ing_chimichurri`, `ing_mostaza`, `ing_chimichurri_frasco`, `ing_aceite_oliva`, `ing_aji_polvo`, `ing_merken`, `ing_oregano`, `ing_pimienta`, `ing_sal`, `ing_salsa_tomate`, `ing_cebolla`, `ing_choclo`, `ing_palta`, `ing_tomate`, `ing_vienesa`, `ing_blueberry`, `ing_cherry`, etc.) **no se usan en las 76 recetas visibles y se mantienen sin cambio**.

| ID ingrediente | Nombre | `buyPrice` actual | `buyPrice` propuesto | Lote protegido (solo precio numérico) |
|---|---|---:|---:|---|
| ing_agua_potable | Agua potable | 2 | 4 | — |
| ing_agua_hervida | Agua hervida | 0 | 0 | — |
| ing_aji_chileno | Ají chileno | 12 | 10 | Lote 02 |
| ing_albahaca | Albahaca | 5 | 10 | — |
| ing_apple | Manzana roja | 6 | 12 | Lote 05 |
| ing_arroz | Arroz | 10 | 22 | — |
| ing_azucar | Azúcar | 6 | 8 | — |
| ing_banana | Plátano | 6 | 12 | Lote 05 |
| ing_bacon | Tocino | 12 | 18 | — |
| ing_bread | Pan de molde | 6 | 8 | — |
| ing_cabrito_crudo | Cabrito crudo | 86 | 135 | — |
| ing_cabrito_guisado | Cabrito guisado (intermedio) | 0 | 0 | — |
| ing_cafe_molido | Café molido | 6 | 30 | — |
| ing_caldo | Caldo | 14 | 50 | — |
| ing_camaron | Camarón | 26 | 85 | — |
| ing_cebolla_asada | Cebolla asada | 10 | 10 | Lote 07 |
| ing_cebolla_frita | Cebolla frita | 11 | 22 | Lote 07 |
| ing_cebolla_picada | Cebolla picada | 8 | 19 | Lote 03 |
| ing_cerdo_asado | Cerdo asado | 26 | 65 | — |
| ing_cerdo_cocido | Cerdo cocido | 25 | 52 | — |
| ing_cerdo_frito | Cerdo frito | 27 | 48 | — |
| ing_chancaca | Chancaca | 10 | 12 | — |
| ing_cheese | Queso | 8 | 16 | — |
| ing_choclo_cocido | Choclo cocido | 11 | 30 | Lote 07 |
| ing_choclo_pastelera | Choclo pastelera | 16 | 50 | — |
| ing_chucrut | Chucrut | 8 | 8 | — |
| ing_churrasca_dorada | Churrasca dorada (intermedio) | 0 | 0 | — |
| ing_congrio | Congrio | 28 | 85 | — |
| ing_dough | Masa | 14 | 20 | — |
| ing_egg | Huevo | 5 | 8 | — |
| ing_fideos_ramen | Fideos ramen | 16 | 30 | — |
| ing_flour | Harina | 10 | 14 | — |
| ing_flour_con_polvo | Harina con polvo de hornear | 12 | 14 | Lote 01 |
| ing_huesillo | Huesillo | 8 | 20 | Lote 02 |
| ing_huevo_cocido | Huevo cocido | 8 | 28 | — |
| ing_huevo_frito | Huevo frito | 8 | 14 | Lote 03 |
| ing_jaiba | Jaiba | 30 | 95 | — |
| ing_ketchup | Kétchup | 10 | 8 | — |
| ing_leche | Leche | 12 | 15 | — |
| ing_lemon | Limón | 5 | 10 | Lote 05 |
| ing_lentejas | Lentejas | 8 | 60 | — |
| ing_lettuce | Lechuga | 8 | 10 | — |
| ing_longaniza | Longaniza | 22 | 50 | — |
| ing_machas | Machas | 27 | 90 | — |
| ing_mariscos | Mariscos | 24 | 65 | — |
| ing_masa_amasada | Masa amasada | 16 | 35 | Lote 03 |
| ing_mayonesa | Mayonesa | 12 | 5 | Lote 04 |
| ing_mezcla_chocolate | Mezcla de chocolate | 14 | 42 | — |
| ing_mote | Mote | 6 | 12 | Lote 02 |
| ing_nori | Alga nori | 12 | 18 | — |
| ing_orange | Naranja / mandarina | 6 | 12 | Lote 05 |
| ing_palta_molida | Palta molida | 14 | 10 | Lote 03 |
| ing_papaya_almibar | Papaya en almíbar (intermedio) | 0 | 0 | — |
| ing_papaya_entera | Papaya entera | 32 | 70 | — |
| ing_papa_asada | Papa asada | 10 | 15 | Lote 08 |
| ing_papa_cocida | Papa cocida | 9 | 25 | Lote 08 |
| ing_papa_frita | Papa frita | 12 | 18 | Lote 08 |
| ing_pebre | Pebre | 14 | 16 | — |
| ing_pescado_frito | Pescado frito | 29 | 65 | — |
| ing_pino_carne | Pino de carne | 28 | 50 | — |
| ing_pollo_cocido | Pollo cocido | 21 | 65 | — |
| ing_pollo_desmenuzado | Pollo desmenuzado | 16 | 40 | Lote 03 |
| ing_pollo_frito | Pollo frito | 23 | 55 | — |
| ing_porotos | Porotos | 7 | 30 | Lote 02 |
| ing_prieta | Prieta | 20 | 32 | — |
| ing_queso_cabra | Queso de cabra | 42 | 45 | — |
| ing_sal_mar | Sal de mar (campo legado) | 10 | 8 | — |
| ing_salmon | Salmón | 22 | 70 | — |
| ing_salmon_asado | Salmón asado | 30 | 85 | — |
| ing_salmon_cocido | Salmón cocido | 28 | 75 | — |
| ing_salsa_tartara | Salsa tártara | 15 | 14 | — |
| ing_sauce | Salsa | 12 | 20 | — |
| ing_strawberry | Frutilla | 8 | 14 | Lote 05 |
| ing_te_seco | Té seco | 4 | 22 | — |
| ing_tomate_picado | Tomate picado | 9 | 6 | Lote 03 |
| ing_tortilla | Tortilla | 12 | 20 | — |
| ing_vacuno_asado | Vacuno asado | 28 | 80 | Lote 03 |
| ing_vacuno_cocido | Vacuno cocido | 26 | 70 | — |
| ing_vacuno_frito | Vacuno frito | 27 | 70 | — |
| ing_vacuno_picado | Vacuno picado | 20 | 85 | — |
| ing_vienesa_cocida | Vienesa cocida | 19 | 15 | — |
| ing_zapallo | Zapallo | 7 | 24 | Lote 06 |
| ing_zapallo_lavado | Zapallo lavado | 9 | 12 | — |
| ing_zanahoria | Zanahoria | 6 | 10 | — |

**Notas sobre la matriz de ingredientes:**
- `ing_sal_mar.asset` no tiene campo `buyPrice` sino `baseBuyPrice: 10` (legado); se asumió 10 como valor actual y se propone 8.
- Ajustes al alza de mayor magnitud (para cuadrar el 30–35 % con las anclas): `ing_lentejas` 8→60, `ing_caldo` 14→50, `ing_choclo_pastelera` 16→50, `ing_mezcla_chocolate` 14→42, `ing_huevo_cocido` 8→28, `ing_te_seco` 4→22, `ing_porotos` 7→30, `ing_vacuno_asado` 28→80, `ing_vacuno_picado` 20→85, `ing_pollo_cocido` 21→65, `ing_papaya_entera` 32→70, `ing_masa_amasada` 16→35.
- Ajustes a la baja: `ing_mayonesa` 12→5, `ing_tomate_picado` 9→6, `ing_palta_molida` 14→10, `ing_vienesa_cocida` 19→15, `ing_ketchup` 10→8, `ing_salsa_tartara` 15→14, `ing_aji_chileno` 12→10, `ing_sal_mar` 10→8.
- Intermedios (`ing_cabrito_guisado`, `ing_papaya_almibar`, `ing_churrasca_dorada`) permanecen en 0 porque su costo se deriva de sus recetas `prep_`.

---

## 6. Simulación económica antes / después

### 6.1 Modelo (réplica de `EconomySimulator.cs`)
- Llegadas: un cliente cada **13 s** (promedio de 10–16 s de `CustomerManager`, sin reputación, frenesí ni reloj).
- Ciclo de cocina: `cookTime` promedio + preparaciones intermedias (+20 s de manejo por paso) + **20 s** de servicio; eficiencia del jugador **60 %**.
- Margen = precio del plato − costo de insumos; sin propinas, sueldos ni mermas.
- Ingreso/hora = margen medio × platos/hora (mín. entre llegadas y capacidad de cocina × 0,6).
- Subconjunto simulado: **68 platos automáticos**; curva V1 = 22 recetas de `RecipeBookV1Applier.UnlockLevels`.
- Capital inicial: **25.000 monedas** (250.000 CLP ÷ 10).
- Expansiones (costos runtime ÷ 10): `exp_crops` 28.000 (L2), `exp_terrace` 49.000 (L2), `exp_kitchen` 65.000 (L2), `exp_crafting` 35.000 (L4), `exp_market` 89.000 (L5).
- **Ingreso diario** = ingreso/hora × 8 horas de servicio (supuesto de conversión; el simulador original reporta por hora y minutos).

### 6.2 Dos líneas base para transparencia
1. **Base "Activos (monedas)"** — hojas de recetas/ingredientes/muebles/expansiones tomadas en monedas según los activos actuales (coherente con "el Completo Italiano está a 140 monedas"). Es la base contra la que se mide la propuesta en la tabla siguiente.
2. **Base "Runtime oficial CLP ÷ 10"** — `ECONOMIA_SIMULACION_V1.md`: los precios CLP que `ChileEconomyPrices` aplica en runtime (completo 3.300 CLP = 330 monedas; cazuela 7.500 CLP = 750 monedas) divididos por 10. Frente a esta base, la propuesta es **inferior**: ×0,37 en L1, ×0,42 en L2, ×0,43 en L5, ×0,65 en L10, ×0,58 en L15 y ×0,56 en L20 (curva V1). Es decir, la propuesta **no acelera** la progresión respecto de la economía runtime actual, sino que la reduce al acercar los precios a las anclas chilenas del dueño.

### 6.3 Tabla por nivel (base Activos en monedas; 68 platos automáticos)

| Nivel | Ingreso/h V1 actual → propuesto | Ratio V1 | Ingreso/h Todos actual → propuesto | Ratio Todos | Primera exp. (min desde 0) actual → propuesto | Primera exp. (min con capital) actual → propuesto |
|---:|---:|---:|---:|---:|---:|---:|
| 1 | 4.664 → 5.425 | ×1,16 | 5.932 → 8.735 | ×1,47 | 360 → 310 | 39 → 33 |
| 2 | 4.527 → 5.560 | ×1,23 | 5.909 → 8.804 | ×1,49 | 371 → 302 | 40 → 32 |
| 3 | 4.683 → 5.287 | ×1,13 | 6.021 → 8.682 | ×1,44 | 359 → 318 | 38 → 34 |
| 4 | 5.306 → 7.491 | ×1,41 | 6.227 → 9.475 | ×1,52 | 317 → 224 | 34 → 24 |
| 5 | 6.046 → 7.073 | ×1,17 | 6.642 → 9.399 | ×1,41 | 278 → 238 | 30 → 25 |
| 6 | 6.408 → 8.179 | ×1,28 | 6.804 → 9.410 | ×1,38 | 262 → 205 | 28 → 22 |
| 7 | 6.835 → 9.846 | ×1,44 | 7.044 → 10.075 | ×1,43 | 246 → 171 | 26 → 18 |
| 8 | 7.147 → 11.064 | ×1,55 | 7.148 → 10.554 | ×1,48 | 235 → 152 | 25 → 16 |
| 9 | 7.628 → 11.584 | ×1,52 | 7.549 → 11.135 | ×1,48 | 220 → 145 | 24 → 16 |
| 10 | 7.823 → 12.031 | ×1,54 | 7.715 → 11.426 | ×1,48 | 215 → 140 | 23 → 15 |
| 11 | 8.014 → 13.211 | ×1,65 | 7.776 → 11.757 | ×1,51 | 210 → 127 | 22 → 14 |
| 12 | 8.095 → 13.590 | ×1,68 | 7.924 → 11.836 | ×1,49 | 208 → 124 | 22 → 13 |
| 13 | 8.378 → 13.959 | ×1,67 | 7.999 → 11.964 | ×1,50 | 201 → 120 | 21 → 13 |
| 14 | 8.681 → 14.822 | ×1,71 | 8.086 → 12.228 | ×1,51 | 194 → 113 | 21 → 12 |
| 15 | 9.025 → 15.237 | ×1,69 | 8.288 → 12.646 | ×1,53 | 186 → 110 | 20 → 12 |
| 16 | 9.184 → 15.554 | ×1,69 | 8.347 → 12.787 | ×1,53 | 183 → 108 | 20 → 12 |
| 17 | 9.362 → 16.177 | ×1,73 | 8.417 → 13.026 | ×1,55 | 179 → 104 | 19 → 11 |
| 18 | 9.424 → 16.565 | ×1,76 | 8.452 → 13.201 | ×1,56 | 178 → 101 | 19 → 11 |
| 19 | 9.499 → 17.227 | ×1,81 | 8.494 → 13.477 | ×1,59 | 177 → 98 | 19 → 10 |
| 20 | 9.583 → 17.345 | ×1,81 | 8.539 → 13.579 | ×1,59 | 175 → 97 | 19 → 10 |

- **Promedios L1–L20:** ratio V1 **×1,578**; ratio Todos **×1,502**.
- **Margen medio por plato (V1):** L1 63→74; L2 60→74; L5 82→95; L10 117→179; L20 155→280 monedas.
- **Platos/hora:** sin cambio (dependen de tiempos de cocción): 73,6 en L1 descendiendo a 62,0 en niveles altos.
- **Ingreso diario (8 h de servicio, V1):**
  - L1: 37.312 → 43.400 monedas/día.
  - L10: 62.584 → 96.248 monedas/día.
  - L20: 76.664 → 138.760 monedas/día.
  - Todos: L1 47.456 → 69.880; L10 61.720 → 91.408; L20 68.312 → 108.632 monedas/día.

### 6.4 Días para comprar muebles, expansiones y contrataciones (ingreso diario 8 h, V1)

| Ítem | Costo actual (monedas) | Días L1 actual → propuesto | Días L5 actual → propuesto | Días L10 actual → propuesto | Días L20 actual → propuesto |
|---|---:|---:|---:|---:|---:|
| exp_crops | 28.000 | 0,8 → 0,6 | 0,6 → 0,5 | 0,4 → 0,3 | 0,4 → 0,2 |
| exp_crafting | 35.000 | 0,9 → 0,8 | 0,7 → 0,6 | 0,6 → 0,4 | 0,5 → 0,3 |
| exp_terrace | 49.000 | 1,3 → 1,1 | 1,0 → 0,9 | 0,8 → 0,5 | 0,6 → 0,4 |
| exp_kitchen | 65.000 | 1,7 → 1,5 | 1,3 → 1,1 | 1,0 → 0,7 | 0,8 → 0,5 |
| exp_market | 89.000 | 2,4 → 2,1 | 1,8 → 1,6 | 1,4 → 0,9 | 1,2 → 0,6 |
| table_wood | 7.900 | 0,2 → 0,2 | 0,2 → 0,1 | 0,1 → 0,1 | 0,1 → 0,1 |
| chair_wood | 2.900 | 0,1 → 0,1 | 0,1 → 0,1 | 0,0 → 0,0 | 0,0 → 0,0 |
| counter_delivery | 12.500 | 0,3 → 0,3 | 0,3 → 0,2 | 0,2 → 0,1 | 0,2 → 0,1 |
| grill_01 | 31.000 | 0,8 → 0,7 | 0,6 → 0,5 | 0,5 → 0,3 | 0,4 → 0,2 |
| stove_01 | 48.000 | 1,3 → 1,1 | 1,0 → 0,8 | 0,8 → 0,5 | 0,6 → 0,3 |
| station_horno | 49.000 | 1,3 → 1,1 | 1,0 → 0,9 | 0,8 → 0,5 | 0,6 → 0,4 |
| station_horno_industrial | 160.000 | 4,3 → 3,7 | 3,3 → 2,8 | 2,6 → 1,7 | 2,1 → 1,2 |
| ayudante (contratación) | 4.500 | 0,1 → 0,1 | 0,1 → 0,1 | 0,1 → 0,0 | 0,1 → 0,0 |

Los costos de muebles/expansiones/contratación provienen del mapa runtime de `ChileEconomyPrices` convertido a monedas (÷10); los `cost` de los `.asset` de muebles y `costGold` de expansiones están desactualizados (por ejemplo, `exp_crops` figura con 350 en el asset frente a 280.000 CLP = 28.000 monedas en runtime) y **no** se usaron como base.

---

## 7. Ajuste mínimo de costos y recompensas (opcional, sujeto a aprobación)

Como el ingreso frente a los activos actuales sube en promedio ×1,58 (curva V1), para **mantener el mismo tiempo de progresión** se propone escalar de forma uniforme los costos de muebles (78 activos), expansiones y contratación de personal por **×1,58**, redondeando a múltiplos de 50 monedas. Esta es una propuesta mínima; no cambia recompensas de misiones, propinas ni salarios.

| Concepto | Costo actual (monedas) | Costo propuesto (×~1,58) |
|---|---:|---:|
| `exp_crops` | 28.000 | 44.200 |
| `exp_crafting` | 35.000 | 55.250 |
| `exp_terrace` | 49.000 | 77.300 |
| `exp_kitchen` | 65.000 | 102.550 |
| `exp_market` | 89.000 | 140.450 |
| `table_wood` | 7.900 | 12.450 |
| `chair_wood` | 2.900 | 4.600 |
| `counter_delivery` | 12.500 | 19.750 |
| `grill_01` | 31.000 | 48.900 |
| `stove_01` | 48.000 | 75.750 |
| `station_horno` | 49.000 | 77.300 |
| `station_horno_industrial` | 160.000 | 252.500 |
| Contratación de ayudante | 4.500 | 7.100 |

- **Alternativa recomendada si se conserva la economía runtime actual:** no escalar costos, porque la propuesta ya queda por debajo del ingreso runtime CLP (sección 6.2). El escalamiento ×1,58 solo tiene sentido si se adopta la base "activos en monedas" y se desactiva/actualiza el override CLP.
- **Verificación pendiente:** cualquier escalamiento de costos debe validarse con el dueño y volver a correr `EconomySimulator` en Unity sobre los valores definitivos.

---

## 8. Propuesta de implementación futura (no ejecutada)

1. Aprobar este documento y el vector de `buyPrice`, `sellPrice` y, si corresponde, el escalamiento de costos.
2. Decidir el destino de `ChileEconomyPrices`:
   - **Opción A (recomendada para las anclas del dueño):** actualizar o desactivar el override runtime para que el juego use los valores de los activos en monedas (140 monedas por Completo Italiano), o regenerar el mapa CLP con los valores aprobados ×10.
   - **Opción B:** mantener el runtime actual y aplicar la propuesta solo como referencia de diseño.
3. Sincronizar los `.asset` de recetas/ingredientes y ejecutar las suites de regresión económica y de recetario en Unity.
4. Ningún `.png`, `.meta`, escena o script fue tocado en esta tarjeta.

---

## 9. Advertencia técnica: override CLP en runtime

`Assets/_Projet/Scripts/Economy/ChileEconomyPrices.cs` contiene `ApplyToLoadedResources()` decorado con `[RuntimeInitializeOnLoadMethod(BeforeSceneLoad)]`, que sobrescribe en memoria:

- `sellPrice` de todos los platos con valores CLP (por ejemplo, Completo Italiano 3.300 CLP = 330 monedas; Cazuela de Vacuno 7.500 CLP = 750 monedas), muy por encima de las anclas del dueño (140 monedas y ~500 monedas).
- `buyPrice` de los ingredientes con la tabla de porciones CLP.
- `cost` de los 78 muebles y `costGold` de las 5 expansiones (por ejemplo, `exp_crops` 280.000 CLP = 28.000 monedas).

Por lo tanto, **cambiar solo los archivos `.asset` no tendría efecto en el juego en ejecución** mientras `ApplyToLoadedResources()` siga activo. Cualquier aprobación de esta propuesta debe ir acompañada de una decisión del dueño sobre ese override (actualizarlo a los nuevos valores ×10 o desactivarlo para trabajar en monedas). Este informe no modifica ese script por la prohibición absoluta de tocar código de juego.

---

## 10. Supuestos, limitaciones y pendientes

### Supuestos
- 1 moneda = 10 CLP.
- `ing_sal_mar` actual = 10 monedas (campo legado `baseBuyPrice: 10`).
- Día de servicio = 8 horas para convertir ingreso/hora a ingreso diario; el simulador original reporta por hora y minutos.
- Los costos actuales de platos corresponden a los `buyPrice` de los activos, no a los CLP runtime.
- Los costos de muebles/expansiones usados en "días para comprar" son los del mapa runtime de `ChileEconomyPrices` divididos por 10.
- Los precios propuestos son por porción y no incluyen impuestos, mermas, sueldos ni propinas.

### Limitaciones
- Sin terminal/shell no se ejecutó Unity, `dotnet build`, `EconomySimulator.RunBatch` ni pruebas automatizadas. Todos los cálculos son reproducibles a mano a partir de los assets citados.
- No se inspeccionaron visualmente los assets de arte porque esta tarjeta no los modifica.

### Pendientes para el dueño
1. Aprobar o ajustar el vector de precios de platos y el vector de `buyPrice` de ingredientes.
2. Decidir si se actualiza/desactiva `ChileEconomyPrices.ApplyToLoadedResources()` o si se mantiene la economía runtime actual.
3. Decidir si se aplica el escalamiento ×1,58 de muebles/expansiones/contratación.
4. En una tarjeta posterior con acceso a Unity, aplicar los cambios numéricos, correr la simulación oficial y las pruebas de regresión.

---

## Aplicado — D17 (2026-12-16)

> Esta sección registra la aplicación efectiva de la propuesta (tarjeta D17). Las secciones 1–10 anteriores conservan el contenido histórico de la propuesta D16. Se modificaron únicamente campos numéricos de `.asset` y el código económico indicado; **no se tocaron `.png`, `.meta`, escenas ni arte**. El override runtime `ChileEconomyPrices.ApplyToLoadedResources()` sigue activo y ahora coincide con los valores CLP aprobados. Verificación de compilación/tests: **NOT_RUN** (sesión sin terminal/shell; solo inspección estática).

### A.1 Precios finales de platos (82 recetas `rec_*`)

- El precio runtime en CLP es el valor aprobado de la propuesta (monedas ×10). El `sellPrice` serializado en cada `.asset` queda en **monedas = CLP ÷ 10**.
- Las 6 recetas ocultas (`rec_apple_pie`, `rec_burger`, `rec_cazuela`, `rec_hotdog`, `rec_mote_con_huesillos`, `rec_pastel_de_choclo`) se calcularon con `round5(costo_insumos / 0,325)` y se marcan como **(oculta)**.
- `rec_completo_italiano` y `rec_churrasca_queso_cabra` ya tenían el valor propuesto en su `.asset`; las otras 80 recetas se actualizaron.

| ID | CLP runtime | Asset (monedas) | ID | CLP runtime | Asset (monedas) |
|---|---:|---:|---|---:|---:|
| `rec_anticuchos` | 6.300 | 630 | `rec_hallulla` | 900 | 90 |
| `rec_apple_pie` (oculta) | 1.700 | 170 | `rec_hotdog` (oculta) | 1.500 | 150 |
| `rec_arroz_con_leche` | 1.850 | 185 | `rec_humitas` | 4.050 | 405 |
| `rec_as_italiano` | 3.050 | 305 | `rec_kuchen_de_manzana` | 2.050 | 205 |
| `rec_asado_parrillero` | 5.950 | 595 | `rec_leche_asada` | 1.650 | 165 |
| `rec_ave_palta` | 1.950 | 195 | `rec_lemon_pie` | 1.800 | 180 |
| `rec_barros_jarpa` | 2.850 | 285 | `rec_lentejas_con_longaniza` | 4.800 | 480 |
| `rec_barros_luco` | 3.700 | 370 | `rec_lomito_italiano` | 2.900 | 290 |
| `rec_bebida_frutilla` | 1.300 | 130 | `rec_longaniza_con_papas` | 4.350 | 435 |
| `rec_bebida_mandarina` | 750 | 75 | `rec_machas_a_la_parmesana` | 6.500 | 650 |
| `rec_bebida_manzana` | 750 | 75 | `rec_milcao` | 3.000 | 300 |
| `rec_burger` (oculta) | 3.650 | 365 | `rec_mote_con_huesillos` (oculta) | 1.000 | 100 |
| `rec_cabrito_al_jugo` | 6.600 | 660 | `rec_mote_huesillos` | 1.000 | 100 |
| `rec_cafe` | 1.050 | 105 | `rec_paila_marina` | 7.850 | 785 |
| `rec_caldillo_de_congrio` | 4.900 | 490 | `rec_pan_amasado` | 900 | 90 |
| `rec_calzones_rotos` | 1.250 | 125 | `rec_pantrucas` | 3.400 | 340 |
| `rec_carbonada` | 5.100 | 510 | `rec_pastel_choclo` | 5.500 | 550 |
| `rec_cazuela` (oculta) | 5.250 | 525 | `rec_pastel_choclo_abuela` | 5.500 | 550 |
| `rec_cazuela_pollo` | 5.100 | 510 | `rec_pastel_de_choclo` (oculta) | 5.500 | 550 |
| `rec_cazuela_vacuno` | 5.250 | 525 | `rec_pebre` | 1.100 | 110 |
| `rec_chacarero` | 4.100 | 410 | `rec_pescado_frito` | 3.150 | 315 |
| `rec_chapaleles` | 1.950 | 195 | `rec_pizza` | 2.200 | 220 |
| `rec_charquican` | 4.350 | 435 | `rec_pollo_frito` | 2.250 | 225 |
| `rec_charquican_con_huevo` | 4.750 | 475 | `rec_porotos_con_riendas` | 4.100 | 410 |
| `rec_chupe_de_jaiba` | 7.050 | 705 | `rec_porotos_granados` | 4.200 | 420 |
| `rec_churrasca_queso_cabra` | 2.200 | 220 | `rec_prietas_con_papas` | 2.750 | 275 |
| `rec_churrasco_italiano` | 3.350 | 335 | `rec_pulmay` | 7.100 | 710 |
| `rec_completo_completo` | 1.400 | 140 | `rec_queque_chocolate` | 1.300 | 130 |
| `rec_completo_dinamico` | 1.500 | 150 | `rec_ramen` | 5.300 | 530 |
| `rec_completo_italiano` | 1.400 | 140 | `rec_roscas` | 1.450 | 145 |
| `rec_costillar_de_cerdo` | 5.100 | 510 | `rec_salmon_grill` | 3.400 | 340 |
| `rec_curanto_en_olla` | 5.900 | 590 | `rec_sopaipillas` | 800 | 80 |
| `rec_dobladitas` | 900 | 90 | `rec_sopaipillas_pasadas` | 1.150 | 115 |
| `rec_dulce_papaya_elqui` | 2.850 | 285 | `rec_steak` | 5.400 | 540 |
| `rec_empanada_camaron_queso` | 4.200 | 420 | `rec_strawberry_cake` | 2.850 | 285 |
| `rec_empanada_mariscos` | 3.750 | 375 | `rec_sushi` | 3.400 | 340 |
| `rec_empanada_pino` | 3.500 | 350 | `rec_tacos` | 3.550 | 355 |
| `rec_empanada_queso` | 2.050 | 205 | `rec_te` | 700 | 70 |
| `rec_empanada_secreta_elqui` | 3.500 | 350 | `rec_tomatican` | 4.500 | 450 |
| `rec_ensalada_chilena` | 950 | 95 | `rec_tostadas` | 250 | 25 |
| `rec_fries` | 1.350 | 135 | `rec_waffle` | 1.900 | 190 |

### A.2 Ingredientes

- La matriz de la sección 5 se mantiene como fuente de verdad: sus valores en monedas son el `buyPrice` del `.asset` y el runtime CLP es **×10**. Se actualizaron **77** assets de ingredientes de la matriz (`buyPrice` y `sellPrice = floor(buyPrice/3)`, con `sellPrice <= buyPrice - 1`).
- **Campo legado `ing_sal_mar`:** `baseBuyPrice` 10 → **8**, `baseSellPrice` 5 → **2** (runtime 80 CLP).
- **Ingredientes comprables fuera de la matriz** (sin recetas visibles): su asset se mantuvo intacto y el mapa runtime usa `buyPrice` del asset ×10 (p. ej. `ing_aji_color` `baseBuyPrice 20` → 200 CLP; `ing_comino_molido` `18` → 180 CLP; `ing_oregano_elqui` `15` → 150 CLP; `ing_blueberry` `buyPrice 7` → 70 CLP).
- **Intermedios de precio 0** (`ing_cabrito_guisado`, `ing_papaya_almibar`, `ing_churrasca_dorada`, `ing_agua_hervida`): permanecen en 0 y fuera del mapa; se costean por su receta de preparación.

### A.3 Muebles, expansiones y contratación

- **Muebles (78 assets):** cada `FurnitureSO.cost` quedó en **monedas = runtime CLP ÷ 10** y `sellPrice = cost / 2`. El mapa runtime `FurniturePrices` contiene 52 IDs explícitos; los 26 IDs restantes usan los fallbacks por prefijo/categoría. La recalibración buscó preservar el ritmo de progresión: `nuevo runtime CLP = redondear_centena(old runtime CLP × factor(nivel de desbloqueo))`.
- Factores aplicados por nivel de desbloqueo:

| Nivel | Factor | Nivel | Factor | Nivel | Factor | Nivel | Factor |
|---:|---:|---:|---:|---:|---:|---:|---:|
| 1 | 0,6507856 | 6 | 0,6338747 | 11 | 0,618646 | 16 | 0,4701367 |
| 2 | 0,7328375 | 7 | 0,6055875 | 12 | 0,594865 | 17 | 0,4613082 |
| 3 | 0,7318501 | 8 | 0,5869237 | 13 | 0,5347337 | 18 | 0,4400433 |
| 4 | 0,6295444 | 9 | 0,6065035 | 14 | 0,5093561 | 19 | 0,443356 |
| 5 | 0,6198272 | 10 | 0,617879 | 15 | 0,4729498 | 20 | 0,4227675 |

- Ejemplos de muebles (runtime CLP antes → después / asset monedas): `chair_wood` 29.000 → **18.900** (1.890); `table_wood` 79.000 → **51.400** (5.140); `counter_delivery` 125.000 → **81.300** (8.130); `crop_plot` 45.000 → **29.300** (2.930); `station_batidora` 80.000 → **52.100** (5.210); `grill_01` 310.000 → **201.700** (20.170); `stove_01` 480.000 → **312.400** (31.240); `station_horno` 490.000 → **318.900** (31.890); `station_horno_stone` → **533.600** (53.360); `station_horno_industrial` 1.600.000 → **1.171.000** (117.100); `station_refrigerador` → **357.900** (35.790); `station_congelador` → **315.100** (31.510); `table_dining_white` → **87.100** (8.710). Todos los costos y mitades de venta quedan en los `.asset` de `Resources/Furniture/`.
- Fallbacks de muebles (runtime CLP): `decor_tuliluffy*` 18.200; `plant_*` 11.700; `floor_*` 11.700; `wall_*` 15.600; categorías por defecto: Cocina 117.000, Silla 22.800, Mesa 51.400, MesaEntrega 81.300, Sembradero 29.300, Decoracion 16.300, default 26.000.

| Expansión | Runtime CLP antes | Runtime CLP aplicado | Asset `costGold` (monedas) |
|---|---:|---:|---:|
| `exp_crops` | 280.000 | **300.000** (fijado por el dueño) | 30.000 |
| `exp_terrace` | 490.000 | **359.100** | 35.910 |
| `exp_kitchen` | 650.000 | **476.300** | 47.630 |
| `exp_crafting` | 350.000 | **220.300** | 22.030 |
| `exp_market` | 890.000 | **551.600** | 55.160 |

- **Contratación:** `worker_tomas.hireCost` 100 → **2.930 monedas** en asset; runtime `WorkerSO.hireCost = 29.300 CLP` (escalado L1 sobre 45.000 CLP). No es sueldo diario.

### A.4 Reglas de código ajustadas

- `ChileEconomyPrices.cs`: mapas `IngredientUnitPrices` (131 IDs), `DishMenuPrices` (82 IDs), `FurniturePrices` (52 IDs + fallbacks), `ExpansionPrices` (5 IDs) y `hireCost = 29300`; fallbacks de categoría de plato: Bebida 1.200, Postre 1.600, Acompañamiento 1.500, default 3.400 CLP.
- `GetDishPrice`: piso de margen `RoundTo100(rawCost * 17 / 10 + 400)` → `RoundTo100(rawCost * 17 / 10 + 40)`; réplica exacta actualizada en `EconomySimulator.cs` (línea 147).

### A.5 Simulación antes / después por nivel (runtime CLP)

- **Antes:** `ECONOMIA_SIMULACION_V1.md` (runtime CLP anterior, 68 platos automáticos, curva V1 de 22, llegada 13 s, eficiencia 60 %, sin propinas/sueldos/mermas).
- **Después:** equivalente CLP de la columna propuesta de la tabla 6.3 (precios y costos de insumos aprobados ×10), es decir la economía runtime aplicada.
- **No ejecutado en Unity** (sin terminal); valores "después" derivados aritméticamente de la simulación de la propuesta. El nuevo ingreso/h es menor porque la economía runtime anterior estaba muy por encima de las anclas del dueño.

| Nivel | Ingreso/h V1 antes (CLP) | Ingreso/h V1 después (CLP) | Ratio V1 | Ingreso/h todos antes (CLP) | Ingreso/h todos después (CLP) | Ratio todos |
|---:|---:|---:|---:|---:|---:|---:|
| 1 | 145.309 | 54.250 | ×0,373 | 249.267 | 87.350 | ×0,350 |
| 2 | 131.290 | 55.600 | ×0,423 | 242.111 | 88.040 | ×0,364 |
| 3 | 128.996 | 52.870 | ×0,410 | 233.434 | 86.820 | ×0,372 |
| 4 | 162.812 | 74.910 | ×0,460 | 241.301 | 94.750 | ×0,393 |
| 5 | 162.953 | 70.730 | ×0,434 | 241.309 | 93.990 | ×0,390 |
| 6 | 155.809 | 81.790 | ×0,525 | 232.777 | 94.100 | ×0,404 |
| 7 | 172.721 | 98.460 | ×0,570 | 241.081 | 100.750 | ×0,418 |
| 8 | 183.774 | 110.640 | ×0,602 | 241.875 | 105.540 | ×0,436 |
| 9 | 185.822 | 115.840 | ×0,623 | 250.117 | 111.350 | ×0,445 |
| 10 | 186.286 | 120.310 | ×0,646 | 251.614 | 114.260 | ×0,454 |
| 11 | 190.296 | 132.110 | ×0,694 | 249.248 | 117.570 | ×0,472 |
| 12 | 198.900 | 135.900 | ×0,683 | 245.122 | 118.360 | ×0,483 |
| 13 | 221.411 | 139.590 | ×0,630 | 249.888 | 119.640 | ×0,479 |
| 14 | 236.948 | 148.220 | ×0,626 | 253.516 | 122.280 | ×0,482 |
| 15 | 262.221 | 152.370 | ×0,581 | 264.935 | 126.460 | ×0,477 |
| 16 | 264.847 | 155.540 | ×0,587 | 265.642 | 127.870 | ×0,481 |
| 17 | 273.280 | 161.770 | ×0,592 | 268.174 | 130.260 | ×0,486 |
| 18 | 289.703 | 165.650 | ×0,572 | 273.413 | 132.010 | ×0,483 |
| 19 | 292.178 | 172.270 | ×0,590 | 274.511 | 134.770 | ×0,491 |
| 20 | 308.032 | 173.450 | ×0,563 | 280.154 | 135.790 | ×0,485 |

- **Primera expansión (`exp_crops`, fijada en 300.000 CLP):** en el modelo, el tiempo teórico pasa de 128 min (desde 0) / 14 min (con capital inicial) a **324 min / 54 min**; el resto de expansiones, muebles y contratación se recalibró con los factores de nivel para preservar el ritmo previo.

### A.6 Supuestos, pruebas y pendientes

- **Supuestos:** 1 moneda = 10 CLP; piso de margen `+40` CLP; recetas ocultas calculadas por costo/0,325; ingredientes fuera de la matriz sin cambios en asset y mapa = asset×10; `ing_sal_mar` editado en campos legados; factor L1 aplicado a contratación; todos los `.asset` de recetas/ingredientes/muebles/expansiones/worker quedan coherentes con el runtime (monedas = CLP/10).
- **Pruebas actualizadas:** `ChileEconomy2026EditModeTests.cs` (asserts de huevo, hamburguesa, horno/silla y nuevos tests de anclas de platos, matriz de ingredientes y coherencia de recursos aplicados) y `UatP0RegressionTests.cs` (costos de muebles starter/profesionales/industriales).
- **Verificación:** `NOT_RUN` para `dotnet build` y suites Unity EditMode/PlayMode; sin terminal/shell en la sesión. Se verificó estáticamente la coherencia de assets y mapas. Sin `git commit` ni `git push`. Pendiente ejecutar compilación, pruebas y simulación oficial en Unity con acceso a terminal/editor.
