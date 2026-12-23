# Auditoria de Recetas Pedible (Orderable)

**Proyecto:** Villa del Chef  
**Fecha:** 2026  
**Alcance:** 119 recetas `.asset` en `Assets/_Projet/Resources/Recipes/`  
**Archivo de reporte:** `Reports/L4_12/AGY/AUDIT_RECETAS_PEDIBLES.md` (único archivo de escritura)

---

## 1. Disponibilidad de Estaciones

| ID | Estación | Disponible |
|----|----------|------------|
| 0 | Cocina | ✓ |
| 1 | Parrilla | ✓ |
| 2 | Horno | ✓ |
| 3 | Freidora | ✓ |
| 4 | Cafetera | ✗ |
| 5 | MesaPreparacion | ✓ |
| 6 | Refrigerador | ✓ |
| 7 | MesaEntrega | ✓ |
| 8 | Fregadero | ✓ |
| 9 | Congelador | ✓ |
| 10 | Microondas | ✓ |
| 11 | HornoIndustrial | ✓ |
| 12 | Batidora | ✗ |
| 13 | Juguera | ✗ |
| 14 | Tostadora | ✗ |
| 15 | Hervidor | ✗ |

---

## 2. Reglas de Filtro (todas deben cumplirse)

1. `unlockLevel` entre 1 y 5 (inclusive)
2. `hiddenInV1 == false` o ausente
3. `outputIngredient == null` o ausente
4. Estación disponible (ver tabla anterior)
5. Todos los ingredientes compráveis (`buyPrice > 0`, no `Descompuesto`)

---

## 3. Reglas de Verificación por Candidato

- **Regla 3 (rentabilidad):** `sellPrice > sum(buyPrice × amount)` por ingrediente
- **Regla 4 (paciencia):** referencia = `cookTime + 18`; efectiva = `max(basePatience, cookTime + 18)`; ×0.6 si hay orden en curso; debe ser ≥ `cookTime`

**Tiers de paciencia (basePatience | multiplicador):**
- impatient 30|1 | normal 60|1 | generous 75|2 | gourmet 50|2 | tourist 65|3 | critic 45|4 | VIP 40|5

---

## 4. Candidatos que Pasan el Filtro (17 recetas)

Todas las 17 recetas cumplen con las reglas de filtro, Regla 3 y Regla 4.

| Receta | Estación | cookTime | sellPrice | unlockLevel | Costo ingredientes | Regla 3 | Regla 4 |
|--------|----------|----------|-----------|-------------|-------------------|---------|---------|
| rec_completo_completo | 1 Parrilla | 10 | 140 | 2 | bread(8) + vienesa_cocida(15) + tomato_picado(6) + cebolla_picada(19) + mayonesa(5) = 53 | 140 > 53 ✓ OK | ref=28, efectiva≥28≥10 ✓ OK |
| rec_churrasco_italiano | 1 Parrilla | 12 | 335 | 4 | bread(8) + vacuno_asado(80) + tomato_picado(6) + cebolla_picada(19) + mayonesa(5) = 128 | 335 > 128 ✓ OK | ref=30, efectiva≥30≥12 ✓ OK |
| rec_completo_dinamico | 1 Parrilla | 11 | 150 | 3 | bread(8) + vienesa_cocida(15) + tomato_picado(6) + cebolla_picada(19) + chucrut(8) + mayonesa(5) = 61 | 150 > 61 ✓ OK | ref=29, efectiva≥29≥11 ✓ OK |
| rec_empanada_queso | 3 Freidora | 10 | 205 | 5 | masa_amasada(35) + cheese(16) + cebolla_picada(19) = 70 | 205 > 70 ✓ OK | ref=28, efectiva≥28≥10 ✓ OK |
| rec_lomito_italiano | 1 Parrilla | 12 | 290 | 5 | bread(8) + cerdo_asado(65) + tomato_picado(6) + cebolla_picada(19) + mayonesa(5) = 103 | 290 > 103 ✓ OK | ref=30, efectiva≥30≥12 ✓ OK |
| rec_mote_huesillos | 0 Cocina | 11 | 100 | 5 | mote(12) + huesillo(20) = 32 | 100 > 32 ✓ OK | ref=29, efectiva≥29≥11 ✓ OK |
| rec_pollo_frito | 3 Freidora | 13 | 225 | 5 | pollo_frito(55) + papa_frita(18) = 73 | 225 > 73 ✓ OK | ref=31, efectiva≥31≥13 ✓ OK |
| rec_sopaipillas_pasadas | 0 Cocina | 12 | 115 | 3 | flour_con_polvo(14) + chancaca(12) + zapallo_lavado(12) = 38 | 115 > 38 ✓ OK | ref=30, efectiva≥30≥12 ✓ OK |
| rec_sushi | 0 Cocina | 15 | 340 | 1 | salmon(70) + arroz(22) + nori(18) = 110 | 340 > 110 ✓ OK | ref=33, efectiva≥33≥15 ✓ OK |
| rec_tacos | 1 Parrilla | 14 | 355 | 1 | tortilla(20) + vacuno_asado(80) + cheese(16) = 116 | 355 > 116 ✓ OK | ref=32, efectiva≥32≥14 ✓ OK |
| rec_chacarero | 1 Parrilla | 13 | 410 | 4 | bread(8) + vacuno_asado(80) + porotos(30) + tomato_picado(6) + aji_chileno(10) = 134 | 410 > 134 ✓ OK | ref=31, efectiva≥31≥13 ✓ OK |
| rec_lemon_pie | 2 Horno | 16 | 180 | 1 | dough(20) + fideos_ramen(30) + lemon(10) = 60 | 180 > 60 ✓ OK | ref=34, efectiva≥34≥16 ✓ OK |
| rec_fries | 3 Freidora | 8 | 135 | 1 | papa_frita(36) + ketchup(8) = 44 | 135 > 44 ✓ OK | ref=26, efectiva≥26≥8 ✓ OK |
| rec_steak | 1 Parrilla | 16 | 540 | 1 | vacuno_asado(160) + papa_asada(15) = 175 | 540 > 175 ✓ OK | ref=34, efectiva≥34≥16 ✓ OK |
| rec_pizza | 2 Horno | 20 | 220 | 1 | dough(20) + tomato_picado(20) + cheese(32) = 72 | 220 > 72 ✓ OK | ref=38, efectiva≥38≥20 ✓ OK |
| rec_waffle | 0 Cocina | 10 | 190 | 1 | dough(20) + flour_con_polvo(14) + zapallo_lavado(12) + leche(15) = 61 | 190 > 61 ✓ OK | ref=28, efectiva≥28≥10 ✓ OK |
| rec_ramen | 0 Cocina | 16 | 530 | 1 | caldo(65) + huevo_cocido(28) + fideos_ramen(30) + salmon(50) = 173 | 530 > 173 ✓ OK | ref=34, efectiva≥34≥16 ✓ OK |
| rec_queque_chocolate | 2 Horno | 20 | 130 | 1 | mezcla_chocolate(42) = 42 | 130 > 42 ✓ OK | ref=38, efectiva≥38≥20 ✓ OK |

**Nota sobre Regla 4:** En el peor caso (paciente `impatient` basePatience=30, `cookTime`=20, orden en curso ×0.6): efectiva = max(30, 38) × 0.6 = 22.8 ≥ 20 ✓. Todas las combinaciones cumplen.

---

## 5. Recetas Excluidas del Filtro

### 5.1 unlockLevel > 5 (21 recetas)
chupe_de_jaiba (17), costillar_de_cerdo (20), empanada_camaron_queso (13), empanada_mariscos (12), empanada_secreta_elqui (8), humitas (10), kuchen_de_manzana (12), lentejas_con_longaniza (10), machas_a_la_parmesana (14), milcao (11), paila_marina (19), pantrucas (9), pastel_choclo (16), pastel_choclo_abuela (10), pastel_de_choclo (10), prietas_con_papas (10), porotos_con_riendas (9), porotos_granados (9), roscas (6), salmon_grill (9), tomican (8)

### 5.2 hiddenInV1 == 1 (3 recetas)
- hotdog (unlockLevel 1) — `Assets/_Projet/Resources/Recipes/rec_hotdog.asset`
- mote_con_huesillos (unlockLevel 5) — `Assets/_Projet/Resources/Recipes/rec_mote_con_huesillos.asset`
- pastel_de_choclo (unlockLevel 10) — ya excluido por unlockLevel > 5

### 5.3 Estación no disponible (6 recetas)
- bebida_frutilla (est. 13 Juguera ✗) — `Assets/_Projet/Resources/Recipes/rec_bebida_frutilla.asset`
- bebida_manzana (est. 13 Juguera ✗) — `Assets/_Projet/Resources/Recipes/rec_bebida_manzana.asset`
- bebida_mandarina (est. 13 Juguera ✗) — `Assets/_Projet/Resources/Recipes/rec_bebida_mandarina.asset`
- cafe (est. 4 Cafetera ✗) — `Assets/_Projet/Resources/Recipes/rec_cafe.asset`
- te (est. 15 Hervidor ✗) — `Assets/_Projet/Resources/Recipes/rec_te.asset`
- tostadas (est. 14 Tostadora ✗) — `Assets/_Projet/Resources/Recipes/rec_tostadas.asset`

### 5.4 Ingrediente no comprável (1 receta)
- `rec_dulce_papaya_elqui`: `papaya_almibar` (GUID d5865df5) `buyPrice: 0` — `Assets/_Projet/Resources/Recipes/rec_dulce_papaya_elqui.asset`

---

## 6. Hallazgos por Severidad

### Crítico (1)

**F1 — Ingrediente con buyPrice 0 bloquea receta vendible**
`rec_dulce_papaya_elqui` (sellPrice 285) usa `papaya_almibar` con `buyPrice: 0` → no comprável, excluída del filtro pese a pasar unlockLevel y estación. Archivo: `Assets/_Projet/Resources/Recipes/rec_dulce_papaya_elqui.asset`. Impacto: receta listada como pedible pero imposible de abastecer.

### Alto (0)

### Medio (0)

### Bajo (0)

### Informativo (0)

---

## 7. Resumen Ejecutivo

- **Total de recetas analizadas:** 119
- **Recetas que pasan filtro:** 17
- **Regla 3 (rentabilidad):** 17/17 ✓ OK
- **Regla 4 (paciencia):** 17/17 ✓ OK
- **Hallazgos críticos:** 1 (`rec_dulce_papaya_elqui` — ingrediente no comprável)
- **Recomendación:** Asignar `buyPrice > 0` a `papaya_almibar` o excluir `rec_dulce_papaya_elqui` del catálogo de recetas pedibles.
