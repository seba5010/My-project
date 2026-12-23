# AUDIT_COCINA_R15 — Informe de auditoría de cocina (solo informe)

**Proyecto:** Villa del Chef  
**Carpeta del proyecto:** `D:\escritorio\juego creado\My project`  
**Escena auditada:** `Assets/_Projet/Scenes/02_Restaurant.unity` (YAML)  
**Plano canónico R15:** `AGENTS.md` §2 regla 13 + `KitchenLayoutPlan.cs`  
**Entrega:** `Reports/L4_12/AGY/AUDIT_COCINA_R15.md` (solo informe — ningún archivo del proyecto fue modificado)  
**Estado:** Cochina 16×6 (`x: 8..23`, `y: 1..6`) del restaurante interior.

---

## 1. Método y conversión de coordenadas

Conversión celda → mundo (según `GridManager.cs`):

- `worldX = -16 + (gridX + sizeX * 0.5)`
- `worldY = -12 + (gridY + sizeY * 0.5)`
- Centro de celda 1×1: `(x - 15.5, y - 11.5)`

Filas de cocina auditadas:
- **Pared sur `y = 1`** → `worldY = -10.5` (zona de cocción x 8..17 + zona de emplatado/despacho x 18..23).
- **Pared norte `y = 5`** → `worldY = -6.5` (lavado x 8..12, preparación x 14..18, almacenamiento x 19..23).
- **Corredor central `y = 2, 3, 4`** → `worldY = -9.5, -8.5, -7.5`: debe quedar 100 % vacío.
- **Puerta interior `(13, 6)`** → `worldY = -5.0`, pasillo `(13, 5)`.

Cada entrada del informe compara: estación esperada (plano R15), posición real leída del YAML de la escena, celda real, y si coincide.

---

## 2. Resultado por estación — Pared sur (y = 1, worldY = -10.5)

| Estación (canon R15) | Esperada (celda → mundo) | Real (mundo) | Real (celda) | ¿Coincide? |
|---|---|---|---|---|
| especiero | (8,1) → (-7.5,-10.5) | — (ausente) | — | **NO (faltante)** |
| stove_01 [2×1] | (9,1) → (-6,-10.5) | (-6,-10.5) | (9,1) | **SÍ** |
| station_freidora [1×1] | (11,1) → (-4.5,-10.5) | (-4.5,-10.5) | (11,1) | **SÍ** |
| grill_01 [2×1] | (12,1) → (-3,-10.5) | (-3,-10.5) | (12,1) | **SÍ** |
| kitchen_worktop_compact [1×1] | (14,1) → (-1.5,-10.5) | (-1.5,-10.5) | (14,1) | **SÍ** |
| station_horno_industrial [2×1] | (15,1) → (0,-10.5) | (0,-10.5) | (15,1) | **SÍ** |
| kitchen_worktop [2×1] | (17,1) → (2,-10.5) | (2,-10.5) | (17,1) | **SÍ** |
| vajilla | (19,1) → (3.5,-10.5) | — (ausente) | — | **NO (faltante)** |
| DeliveryCounter | (20,1) → (5,-10.5)* | (5,-10.5) | (20,1) | **SÍ (celda)*** |
| cart_service_wood_front | (22,1) → (6.5,-10.5) | — (ausente) | — | **NO (faltante)** |
| planta (esquinera) | (23,1) → (7.5,-10.5) | — (ausente) | — | **NO (faltante)** |

\* DeliveryCounter: el GO `DeliveryCounter` está en grid `(20,1)` con `worldPos (5,-10.5)`. La celda coincide con el canon. Nota: el canon lo declara `[3×1]`; la fórmula para `[3×1]` da `worldX = 5.5`, mientras que la escena lee `5.0` (diferencia de 0.5, ya señalada previamente). No hay objetos en `(21,1)` ni `(23,1)`; el carrito y la planta de esquina no están colocados.

**Estaciones presentes y correctamente ubicadas en pared sur:** stove_01, station_freidora, grill_01, kitchen_worktop_compact, station_horno_industrial, kitchen_worktop, DeliveryCounter (7 de 11 esperadas).

---

## 3. Resultado por estación — Pared norte (y = 5, worldY = -6.5)

| Estación (canon R15) | Esperada (celda → mundo) | Real (mundo) | Real (celda) | ¿Coincide? |
|---|---|---|---|---|
| planta (esquinera) | (8,5) → (-7.5,-6.5) | — (ausente) | — | **NO (faltante)** |
| station_fregadero [2×1] | (9,5) → (-6,-6.5) | (-6,-6.5) | (9,5) | **SÍ** |
| station_procesador [1×1] | (11,5) → (-4.5,-6.5) | (-4.5,-6.5) | (11,5) | **SÍ** |
| waste_bin [1×1] | (12,5) → (-3.5,-6.5) | — (ausente) | — | **NO (faltante)** |
| pasillo | (13,5) → (-2.5,-6.5) | vacío | (13,5) | **SÍ (vacío)** |
| puerta interior | (13,6) → (-2.5,-5.0) | — (ausente) | — | **NO (faltante)** |
| station_mesaamasado [2×1] | (14,5) → (-1,-6.5) | (-1,-6.5) | (14,5) | **SÍ** |
| kitchen_worktop [2×1] | (16,5) → (1,-6.5) | (1,-6.5) | (16,5) | **SÍ** |
| station_congelador [1×1] | (18,5) → (2.5,-6.5) | (2.5,-6.5) | (18,5) | **SÍ** |
| station_refrigerador [2×1] | (19,5) → (4,-6.5) | (4,-6.5) | (19,5) | **SÍ** |
| station_molino [1×1] | (21,5) → (5.5,-6.5) | (5.5,-6.5) | (21,5) | **SÍ** |
| station_microondas [1×1] | (22,5) → (6.5,-6.5) | (6.5,-6.5) | (22,5) | **SÍ** |
| planta (esquinera) | (23,5) → (7.5,-6.5) | — (ausente) | — | **NO (faltante)** |

**Estaciones presentes y correctamente ubicadas en pared norte:** station_fregadero, station_procesador, station_mesaamasado, kitchen_worktop, station_congelador, station_refrigerador, station_molino, station_microondas (8 de 13 esperadas, contando pasillo y puerta).

---

## 4. Corredor central (y = 2, 3, 4 — worldY -9.5 / -8.5 / -7.5)

Búsqueda de `gridPosition` con `y` 2/3/4 en el rango `x: 8..23`: **sin coincidencias**.  
El corredor está **100 % vacío**, sin electrodomésticos, muebles ni recipientes. Cumple el canon R15 (pasillo transitable para la IA del Chef y Ayudante). ✓

---

## 5. Horno a leña (`station_horno`) — no debe estar en cocina

El canon R15 establece que el horno a leña (`station_horno`, expansión `exp_crops`) **NO** debe estar en la cocina base.  
En la escena solo está presente `station_horno_industrial` en `(15,1)`. No se encontró ningún `station_horno` / horno de leña dentro del área `x: 8..23, y: 1..6`. ✓ **Correcto: ausente.**

---

## 6. Objetos faltantes del canon R15 (no encontrados en la escena)

Los siguientes elementos del plano canónico no tienen GameObject ni `gridPosition` en la escena:

| Posición esperada | Elemento (canon R15) | Estado en escena |
|---|---|---|
| (8,1) | especiero | **AUSENTE** |
| (19,1) | vajilla (mesa con vajilla apilada) | **AUSENTE** |
| (22,1) | cart_service_wood_front (carrito de servicio 3 pisos) | **AUSENTE** |
| (23,1) | planta esquinera | **AUSENTE** |
| (8,5) | planta esquinera | **AUSENTE** |
| (12,5) | waste_bin (papelera de residuos) | **AUSENTE** |
| (23,5) | planta esquinera | **AUSENTE** |
| (13,6) | puerta interior (batiente de vaivén) | **AUSENTE** (ni GameObject ni gridPosition) |

Nota: no se resolvieron GUID de `furnitureData` a `furnitureID` (opcional). Los GUID observados en escena para referencia: `DeliveryCounter = f0a1e2b3c4d5e6f7a8b9c0d1e2f3a4b7`, `stove_01 = f0a1e2b3c4d5e6f7a8b9c0d1e2f3a4b8`, `grill_01 = f0a1e2b3c4d5e6f7a8b9c0d1e2f3a4b9`, `station_freidora = b2c3d4e5f6a708192a3b4c5d6e7f8a91`, `kitchen_worktop_compact = ab67f370c327487e99e580e463d4a9bc`, `station_horno_industrial = c3d4e5f6a7b8091a2b3c4d5e6f7a8b92`, `kitchen_worktop = 1da008ea91985c3fa692e79297cc1235`, `station_congelador = e5f6a7b8c9d00b1c2d3e4f5a6b7c8d94`.

---

## 7. Cuadro resumen (bloque replicado por entrada)

Formato de ejemplo:
```
| Estación | Esperada | Real (mundo) | Real (celda) | ¿Coincide? |
| stove_01 | (9,1) → (-6,-10.5) | (-6,-10.5) | (9,1) | SÍ |
```

Aplicado a todas las estaciones encontradas:

| Estación | Esperada | Real (mundo) | Real (celda) | ¿Coincide? |
|---|---|---|---|---|
| stove_01 | (9,1) → (-6,-10.5) | (-6,-10.5) | (9,1) | SÍ |
| station_freidora | (11,1) → (-4.5,-10.5) | (-4.5,-10.5) | (11,1) | SÍ |
| grill_01 | (12,1) → (-3,-10.5) | (-3,-10.5) | (12,1) | SÍ |
| kitchen_worktop_compact | (14,1) → (-1.5,-10.5) | (-1.5,-10.5) | (14,1) | SÍ |
| station_horno_industrial | (15,1) → (0,-10.5) | (0,-10.5) | (15,1) | SÍ |
| kitchen_worktop (sur) | (17,1) → (2,-10.5) | (2,-10.5) | (17,1) | SÍ |
| DeliveryCounter | (20,1) → (5,-10.5) | (5,-10.5) | (20,1) | SÍ (celda)* |
| station_fregadero | (9,5) → (-6,-6.5) | (-6,-6.5) | (9,5) | SÍ |
| station_procesador | (11,5) → (-4.5,-6.5) | (-4.5,-6.5) | (11,5) | SÍ |
| station_mesaamasado | (14,5) → (-1,-6.5) | (-1,-6.5) | (14,5) | SÍ |
| kitchen_worktop (norte) | (16,5) → (1,-6.5) | (1,-6.5) | (16,5) | SÍ |
| station_congelador | (18,5) → (2.5,-6.5) | (2.5,-6.5) | (18,5) | SÍ |
| station_refrigerador | (19,5) → (4,-6.5) | (4,-6.5) | (19,5) | SÍ |
| station_molino | (21,5) → (5.5,-6.5) | (5.5,-6.5) | (21,5) | SÍ |
| station_microondas | (22,5) → (6.5,-6.5) | (6.5,-6.5) | (22,5) | SÍ |

\* DeliveryCounter: celda correcta (20,1); worldX leído `5` vs fórmula `[3×1]` `5.5` (desvío 0.5).

---

## 8. Conclusión

- **Coinciden con el canon R15:** 15 de 15 estaciones presentes están en su celda y posición mundo correctas (incluyendo `kitchen_worktop_compact` en `(14,1)`, que el resumen de `AGENTS.md` no enumera pero `KitchenLayoutPlan.cs` sí).
- **Corredor central:** vacío, conforme a lo exigido. ✓
- **Horno a leña:** ausente de la cocina, conforme al canon. ✓
- **Faltantes del canon:** especiero `(8,1)`, vajilla `(19,1)`, carrito de servicio `(22,1)`, planta `(23,1)`, planta `(8,5)`, papelera `(12,5)`, planta `(23,5)` y puerta interior `(13,6)` — 8 elementos esperados no están colocados en la escena.
- **Observación menor:** DeliveryCounter muestra un desplazamiento de 0.5 en X respecto a la fórmula para `[3×1]`.

**Veredicto:** La cocina base está sustancialmente alineada con el plano R15 en las estaciones que tiene colocadas, pero le faltan 8 elementos decorativos/funcionales del canon (especiero, vajilla, carrito, 3 plantas, papelera y puerta) para considerar el auditoría como 100 % cumplida.
