# GUÍA QA — AYUDANTE COCINERO AUTÓNOMO (COCINA DESDE EL ALMACENAMIENTO)

**Código interno:** `VDC-COCINA-AYUDANTE-01`
**Fecha:** 19 de octubre de 2026
**Autor:** OpenCode (apoyo)
**Estado:** Implementado y compilado (`dotnet build` — 0 errores / 0 advertencias). Revisión estática pre-QA completada (19-oct): contratos congelados y cadenas de recetas verificados contra el código y el mobiliario reales de `02_Restaurant.unity`; sin cambios de código desde la entrega (hashes de bitácora vigentes). **Ejecución QA en Unity: pendiente (root).**
**Encargo del usuario:** *"que cuando llegue un cliente y pida comida y no esté lista que él la cocine en base a lo que esté en el almacenamiento… darle la habilidad de cocinar las cosas y usarlas"*.

---

## 1. Qué cambió

| Archivo | Cambio |
| :--- | :--- |
| `Assets/_Projet/Scripts/Workers/WorkerProductionPlanner.cs` | **NUEVO.** Planificador de producción autónoma: convierte un pedido bloqueado en **un paso físico por ciclo** (retirar del frío, convertir variante, elaborar en electrodoméstico, cocina intermedia, o elaborar el plato en electrodoméstico). |
| `Assets/_Projet/Scripts/Workers/WorkerController.cs` | P2 ya no exige espacio de mostrador para **elaboraciones** (van al inventario); nueva **P2b** (recoger resultados de electrodomésticos); nueva **P5** (abastecimiento autónomo, máx. 1 paso/segundo); `CollectWaitingRecipes()` extraído para reutilizar la detección de pedidos en espera. |

**Sin tocar (congelados/reservados):** `KitchenActor`, `CookingStation`, `ApplianceWorkstation`, `DeliveryCounter`, `Table`, `CustomerController`, `CustomerManager`. Solo se usó su API pública. Sin arte, escenas, prefabs ni partidas.

---

## 2. Prioridades actuales del ayudante contratado

1. **P1** Entregar plato listo del mostrador a la mesa que lo espera.
2. **P2** Recoger estación `DishReady` (platos → mostrador; elaboraciones `prep_*` → inventario).
3. **P2b** *(nueva)* Recoger resultados listos de electrodomésticos (elaboraciones → inventario; platos → mostrador).
4. **P3** Limpiar mesa sucia.
5. **P4** Cocinar el plato del comensal si hay estación libre y los ingredientes están en inventario.
6. **P5** *(nueva)* Si ningún pedido es cocinable todavía, resolver el bloqueo con lo que ya existe en el almacenamiento, en este orden: **(1)** retirar del refrigerador/congelador físico → **(2)** convertir variante en inventario (lavar/congelar/descongelar) → **(3)** elaborar en electrodoméstico (picar/moler/amasar/prensar…) → **(4)** cocinar preparación intermedia (asar/cocer/freír…). También elabora el plato en electrodoméstico si existe receta `PreparedDish` (bebidas, café, etc.).

**Guardas integradas:** un solo paso físico por ciclo (1 s); sin teletransportes (ruta A* validada antes de despachar); sin sobre-producción (no despacha si la salida ya se está produciendo o el plato ya existe/está en curso); respeta reservas (`TaskOwner`, `isReserved`); profundidad máxima 3 con control de ciclos; solo opera con ayudante contratado (el chef jugador conserva el control manual).

---

## 3. Preparación de la sesión QA

1. Partida con restaurante operativo (mesas + sillas, mostrador, comensales activos).
2. **Contratar al ayudante** por el diálogo de contratación (`HelperIntroDialogUI`). Sin ayudante contratado no existe recorrido.
3. Mobiliario verificado en `02_Restaurant.unity` (auditoría 19-oct): **Parrilla**, **Cocina**, **Horno**, **Horno Industrial**, **Freidora**, **Microondas**, **Fregadero** (con componente `WashStation`), **Refrigerador**, **Congelador**, **Procesador**, **MesaAmasado** y **Molino**. No colocados: Cafetera, Hervidor, Batidora, Juguera, Tostadora, PrensaLáctea y MarmitaDulce (los pedidos que dependan de ellos quedan bloqueados por contenido — p. ej. `rec_te`; no es defecto del planificador).
4. Stock de trabajo: `ing_meat` (o `ing_carne_vacuno`), `ing_potato`, `ing_bread`, `ing_vienesa`, `ing_palta`, `ing_tomate`, `ing_egg`, `ing_lemon` y, para E4, `ing_zapallo` + `ing_flour_con_polvo`, según escenario.
5. Tener a la vista la despensa (UI) para verificar consumos exactos.

---

## 4. Escenarios de prueba

### E1 — Cocina directa (regresión de P4)
**Preparación:** pedido cocinable con ingredientes completos en inventario.
**Esperado:** el ayudante cocina en estación libre, P2 lleva el plato al mostrador y P1 lo entrega a la mesa. Consumo exacto de insumos.
**FAIL si:** no cocina habiendo estación libre e insumos, o el plato no llega a la mesa.

### E2 — Cadena de cocina intermedia: `rec_steak` (OBLIGATORIO)
**Preparación:** inventario **solo** con `ing_meat` + `ing_potato` (crudos). Sin `ing_vacuno_asado` ni `ing_papa_asada`. Un comensal pide `rec_steak`.
**Esperado:**
1. P4 no puede cocinar el plato (faltan procesados): no lo intenta ni consume nada.
2. P5 cocina `prep_asar_ing_potato` o `prep_asar_ing_meat` en la Parrilla (camina y avanza el preparado físico).
3. P2 recoge la elaboración → **inventario** (`+ing_papa_asada` o `+ing_vacuno_asado`), sin exigir espacio en mostrador.
4. En ciclos siguientes produce la segunda `prep_*`; luego P4 cocina `rec_steak`, P2 → mostrador, P1 → mesa.
**FAIL si:** cocina `rec_steak` sin los procesados; los procesados no van al inventario; se queda idle con Parrilla libre e insumos presentes; se duplican consumos.

### E3 — Retiro del almacenamiento en frío (OBLIGATORIO)
**Preparación:** el ingrediente que falta está **solo dentro del refrigerador/congelador** (fuera del inventario).
**Esperado:** P5 camina a la unidad fría, ejecuta el retiro (mismo contrato que la UI) y continúa la cadena hasta servir.
**FAIL si:** retira sin caminar (teletransporte), o no lo retira aunque exista stock en frío.

### E4 — Conversión de variante: `rec_sopaipillas` (lavado en Fregadero)
**Preparación:** inventario con `ing_zapallo` (crudo) y `ing_flour_con_polvo`; **sin** `ing_zapallo_lavado` en inventario ni en frío. Fregadero colocado (tiene `WashStation`). Un comensal pide `rec_sopaipillas`.
**Esperado:** P5 detecta que falta `ing_zapallo_lavado`: (1) no hay stock en frío → (2) despacha el **lavado** en el Fregadero (camina → preparado físico → resultado `DishReady`), P2b lo recoge al inventario (`+ing_zapallo_lavado`) y luego P4 cocina `rec_sopaipillas` en la Freidora y se sirve.
**FAIL si:** queda idle teniendo el Fregadero y el zapallo crudo en inventario; o el lavado queda colgado sin recogerse.
**Nota de datos (verificado 19-oct):** `ing_zapallo_lavado` **no tiene receta productora** — sus únicas fuentes son el almacenamiento en frío o la conversión de lavado; por eso este escenario ejercita la conversión de forma determinista. (`craft_lavar_tomate`/`craft_lavar_palta` y `craft_preparar_ing_*_lavado` existen en el Procesador/Fregadero, pero ningún plato consume `ing_tomate_lavado`/`ing_palta_lavada` directamente: no sirven para forzar este paso.)

### E5 — Elaboración en electrodoméstico (procesados: picar/moler/mezclar)
**Preparación:** receta que requiera procesados (p. ej. `ing_tomate_picado`, `ing_palta_molida`, `ing_mayonesa`) con los crudos en inventario y el electrodoméstico correspondiente en escena.
**Esperado:** P5 usa el electrodoméstico (camina → prepara → resultado `DishReady`), P2b lo recoge al inventario, y la cadena continúa.
**FAIL si:** el electrodoméstico queda con resultado colgado sin dueño (P2b debe recogerlo) o no se usa teniendo ruta válida.

### E6 — Cadena larga: `rec_completo_italiano`
**Preparación:** inventario: `ing_bread`, `ing_vienesa`, `ing_palta`, `ing_tomate`, `ing_egg`, `ing_lemon`. Estaciones presentes: **Cocina** (vienesa → `ing_vienesa_cocida`), **Procesador** (`ing_tomate_picado`, `ing_palta_molida`, `ing_mayonesa`) y **Parrilla** (armado/cocción final) — todas verificadas en escena el 19-oct.
**Esperado:** el ayudante produce paso a paso (cocer vienesa, moler palta, picar tomate, elaborar mayonesa), cocina y sirve el completo. Cada elaboración aparece la cantidad mínima necesaria.
**FAIL si:** se duplican elaboraciones sin necesidad o el pedido se bloquea teniendo rutas disponibles.

### E7 — Bloqueo real sin recursos (OBLIGATORIO)
**Preparación:** pedido con un ingrediente imposible de obtener (sin stock, sin frío, sin cadena base).
**Esperado:** el ayudante queda idle sin gastos ni excepciones; el cliente se retira con la penalización normal de paciencia.
**FAIL si:** errores en consola, gastos fantasma o bucles de despacho.

### E8 — Regresión general (OBLIGATORIO)
- P1/P2/P3 funcionan igual que antes (entrega, recogida, limpieza).
- Cocinado manual del jugador sin interferencias (reservas correctas).
- Ayudante despedido: `ReleaseReservations` deja todo consistente (sin platos colgados).
- Sin teletransportes: revisar 2–3 caminatas completas.
- El modo construcción cancela tareas correctamente (comportamiento heredado de `KitchenActor`).

---

## 5. Evidencia a registrar

- Capturas por escenario (inventario antes/después, ayudante trabajando, plato servido).
- Consola sin excepciones (`PASS` textual).
- `git status` con solo los archivos esperados; hashes de los archivos intervenidos.
- Registrar resultados en `AI_SESSION_LOG.md` (entrada nueva, append-only).

## 6. Criterios PASS

- E1, E2, E3, E7 y E8 obligatorios; E4–E6 deseables según mobiliario presente en la escena.
- 0 excepciones en consola.
- Consumos de inventario exactos (sin pérdida ni duplicación).

## 7. Límites conocidos (documentados)

- Cadenas de más de 3 niveles no se planifican en una pasada (se resuelven igual paso a paso; el límite evita recursión patológica).
- Recalentado de platos guardados / platos fríos: fuera de alcance (fase futura).
- Si la escena no tiene la estación/electrodoméstico requerido (p. ej. Hervidor), el pedido queda bloqueado por contenido — no es defecto del planificador.
- Recetas bloqueadas por nivel no se cocinan (respetan `IsRecipeUnlocked`).
- El planificador corre como máximo una vez por segundo y solo con ayudante contratado.

## 8. Trazabilidad

- Bitácora: `Assets/_Projet/Documentation/AI_SESSION_LOG.md` — entradas `VDC-COCINA-AYUDANTE-01` (reserva + entrega).
- Sin cambios en economía, arte, escenas ni partidas. Sin commits por parte de este agente.
