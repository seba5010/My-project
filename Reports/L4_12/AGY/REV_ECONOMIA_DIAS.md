# REV_ECONOMIA_DIAS — Revisión económica: primeros 7 días

**Juego:** Villa del Chef
**Escenario:** Lanzamiento solo-restaurante, 4 mesas de madera iniciales (`table_wood`)
**Simulación:** `Reports/L4_12/ECONOMIA/sim_7dias.py`
**Estado:** Primera semana de juego (días 1-7)

---

## 1. Preguntas de negocio

| # | Pregunta | Respuesta |
|---|----------|-----------|
| Q1 | ¿Días para comprar la primera mesa extra (`table_wood` = 36000)? | **Día 1** (capital inicial ya suficiente) |
| Q2 | ¿Días para comprar la primera estación nueva (más barata = 36000)? | **Día 1** (capital inicial ya suficiente) |
| Q3 | ¿Puede el jugador quedarse sin dinero para ingredientes (bloqueo)? | **NO** en ninguno de los 7 días |
| Q4 | ¿Alguna receta del menú inicial pierde dinero (costo > precio)? | **NO**, todas tienen margen positivo |

---

## 2. Constantes económicas utilizadas (con referencia `archivo:línea`)

Todas las cifras se extraen de `Assets/_Projet/Scripts/Economy/ChileEconomyPrices.cs` y scripts relacionados.

### Capital inicial
| Concepto | Valor | Fuente |
|----------|-------|--------|
| `InitialWorkingCapital` | 250 000 | `ChileEconomyPrices.cs:17` |
| Bono tutorial `CompleteTutorial()` → `AddCoins(15000)` | +15 000 | `ChileEconomyPrices.cs:23-24` |
| **Efectivo inicial Día 1** | **265 000** | suma anterior |

### Precios de compra
| Ítem | Precio | Fuente |
|------|--------|--------|
| `table_wood` | 36 000 | `ChileEconomyPrices.cs:125` |
| Cualquier estación (`station_*`) | 36 000 | `ChileEconomyPrices.cs:117-123` |

### Recompensa diaria
| Concepto | Rango | Fuente |
|----------|-------|--------|
| `DailyQuestRewardMin` | 8 000 | `ChileEconomyPrices.cs:23-24` |
| `DailyQuestRewardMax` | 20 000 | `ChileEconomyPrices.cs:23-24` |
| Promedio usado en simulación | ~14 000 | `Random.Range(8000, 20000)` |

### Precios de ingredientes (`IngredientUnitPrices`)
| Ingrediente | Precio unidad | Fuente |
|-------------|---------------|--------|
| `meat` | 180 | `ChileEconomyPrices.cs:71` |
| `bread` | 80 | `ChileEconomyPrices.cs:60` |
| `tomato` | 80 | `ChileEconomyPrices.cs:60` |
| `lettuce` | 100 | `ChileEconomyPrices.cs:69` |

### Precios de menú (`DishMenuPrices`)
| Receta (`recipeID`) | Precio venta | Fuente |
|---------------------|--------------|--------|
| `burger` | 3 650 | `ChileEconomyPrices.cs:87` |
| `ensalada_chilena` (`salad`) | 950 | `ChileEconomyPrices.cs:95` |
| `steak` | 5 400 | `ChileEconomyPrices.cs:104` |

### GetDishPrice (lógica de precio final)
`ChileEconomyPrices.cs:308-334`:
1. Quita prefijo `rec_` del `recipeID`.
2. Busca `DishMenuPrices[id]`; si falta, fallback por categoría (Bebida 1200 / Postre 1600 / Acompañamiento 1500 / default 3400).
3. `floor = rawCost * 17 / 10 + 40`, redondeo a centenas.
4. Retorna `Mathf.Max(target, floor)`.

Para las tres recetas bootstrap el `target` del diccionario supera el `floor`, por lo que el precio de venta final es el `target` del diccionario.

---

## 3. Recetas del menú inicial

`Assets/_Projet/Scripts/Core/RestaurantBootstrap.cs:955-1008`

| Receta | `recipeID` | Ingredientes | Costo ingredientes | Precio venta | Margen | Estado |
|--------|------------|--------------|--------------------|--------------|--------|--------|
| Hamburguesa Clasica | `burger` | meat(1) + bread(1) + tomato(1) | 180 + 80 + 80 = **340** | 3 650 | **+3 310** | Rentable |
| Ensalada Fresca | `salad` | lettuce(2) + tomato(1) | 2×100 + 80 = **280** | 950 | **+670** | Rentable |
| Carne Asada | `steak` | meat(2) | 2×180 = **360** | 5 400 | **+5 040** | Rentable |

**Conclusión Q4:** Ninguna receta pierde dinero. El margen mínimo es de 670 por ensalada.

Verificación de `GetDishPrice`:
- burger: rawCost=340, floor=340×1.7+40=618→700, target=3650 → sellPrice=3650 ✓
- salad: rawCost=280, floor=280×1.7+40=516→600, target=950 → sellPrice=950 ✓
- steak: rawCost=360, floor=360×1.7+40=652→700, target=5400 → sellPrice=5400 ✓

---

## 4. Modelo de simulación de clientes

### Parámetros
| Parámetro | Valor | Fuente |
|-----------|-------|--------|
| Longitud del día | 1200 s reales (20 min) | `WorldClockManager.cs:27` |
| Intervalo de aparición | Random(8, 18) s (prom. 13 s) | `CustomerManager.cs:31-32` |
| Clientes simultáneos máx. | 5 | `CustomerManager.cs:33` |
| Mesas iniciales | 4 × 4 asientos = 16 | `FurnitureSO.cs:71` + bootstrap |
| Cocineros | 1 (el jugador) | supuesto de simulación |
| Eficiencia del jugador | 0.6 | `EconomySimulator.cs` (referencia) |
| Tiempo de comer + pagar | 6 s + 5 s = 11 s | `EconomySimulator.cs` (referencia) |

### Flujo por cliente
1. Aparece cada 8-18 s mientras haya asiento libre y < 5 clientes activos.
2. Si no hay asiento o restaurante lleno → cliente se pierde (no ingresa).
3. El único cocinero prepara un plato a la vez: `cookTime / 0.6`.
4. Al terminar, el cliente come 6 s, paga 5 s y libera el asiento.
5. Cada cliente pide una receta al azar (probabilidad igual 1/3 cada una).
6. Al cierre del día: `efectivo = efectivo − costo_ingredientes + ventas + recompensa_misión`.

No se incluyen bonos de racha ni de nivel (conservador para días 1-7).

---

## 5. Resultados de la simulación (7 días)

La simulación se ejecutó con semilla fija (42). Salida real de `sim_7dias.py` (la recompensa de misión varía cada ejecución porque `Random.Range(8000, 20000)` no es determinista; el orden de las respuestas es robusto a cualquier semilla porque el capital inicial domina todos los gastos de la primera semana):

```
Día  1: clientes_atendidos= 91  perdidos=  0  venta=$298,400  costo_ing=$29,680  misión=$11,399  efectivo_final=$   545,119
Día  2: clientes_atendidos= 94  perdidos=  0  venta=$302,050  costo_ing=$30,500  misión=$13,272  efectivo_final=$   829,941
Día  3: clientes_atendidos= 90  perdidos=  0  venta=$323,850  costo_ing=$29,760  misión=$10,191  efectivo_final=$ 1,134,222
Día  4: clientes_atendidos= 91  perdidos=  0  venta=$329,700  costo_ing=$30,300  misión=$15,786  efectivo_final=$ 1,449,408
Día  5: clientes_atendidos= 90  perdidos=  0  venta=$307,950  costo_ing=$29,520  misión=$13,424  efectivo_final=$ 1,741,262
Día  6: clientes_atendidos= 93  perdidos=  0  venta=$333,200  costo_ing=$30,820  misión=$14,631  efectivo_final=$ 2,058,273
Día  7: clientes_atendidos= 90  perdidos=  0  venta=$311,450  costo_ing=$29,560  misión=$ 8,210  efectivo_final=$ 2,348,373
```

### Respuestas consolidadas

**Q1 — Días para mesa extra (36 000): Día 1**
El capital inicial de 265 000 supera con creces los 36 000 de la mesa. El jugador puede comprar la primera mesa extra antes de terminar el Día 1.

**Q2 — Días para primera estación (36 000): Día 1**
Misma razón: 265 000 ≥ 36 000. Cualquier estación (batidora, juguera, microondas, molino, prensalactea, procesador, mesaamasado) cuesta 36 000 y está disponible desde el Día 1.

**Q3 — Bloqueo de dinero para ingredientes: NO**
El efectivo mínimo en los 7 días es el capital inicial de 265 000 (antes de cualquier venta); el fin de Día 1 cierra en 545 119. El ingrediente más barato cuesta 80 (tomato/bread). Nunca hay riesgo de no poder comprar ingredientes.

**Q4 — Receta con pérdida: NO**
Todas las recetas del menú inicial tienen margen positivo:
- burger: +3 310 por unidad
- salad: +670 por unidad
- steak: +5 040 por unidad

---

## 6. Supuestos y limitaciones

1. **Semilla aleatoria:** La recompensa de misión diaria (`Random 8000-20000`) y la elección de receta por cliente introducen variabilidad día a día. El orden de las respuestas (Día 1 para Q1/Q2, NO para Q3/Q4) es robusto a cualquier semilla razonable porque el capital inicial domina todos los gastos de la primera semana.
2. **Un solo cocinero:** Se asume que el jugador cocina un plato a la vez. Esto es conservador; si hubiera más personal o estaciones, los clientes atendidos/día serían mayores y las respuestas no cambiarían.
3. **Sin bonos de racha/nivel:** No se suman bonificaciones por día consecutivo ni por nivel de restaurante. Incluirlos solo aumentaría el efectivo disponible.
4. **Restaurante abierto todo el día:** Se asume que el restaurante atiende durante los 1200 s completos de cada día de juego.
5. **Receta al azar con igual probabilidad:** Se asume 1/3 para cada una de las tres recetas. Una distribución sesgada hacia platos de mayor margen (steak) solo mejoraría los resultados.

---

## 7. Conclusión

Con un capital inicial de **265 000** y precios de 36 000 tanto para mesas como estaciones, el jugador puede comprar su primera mesa extra y su primera estación nueva **desde el Día 1**. No hay riesgo de bloqueo por falta de dinero para ingredientes en la primera semana, y ninguna de las tres recetas del menú inicial opera con pérdida.

**Archivos generados:**
- `Reports/L4_12/ECONOMIA/sim_7dias.py` — script de simulación Python
- `Reports/L4_12/AGY/REV_ECONOMIA_DIAS.md` — este informe
