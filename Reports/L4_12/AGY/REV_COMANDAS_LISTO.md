# REV_COMANDAS_LISTO — Revisión del Flujo de Listo-Para-Servir

**Fecha:** 2026-12-24  
**Alcance:** `OrderBoardService.cs` frente a `QA_COCCION_FLUJO.md`  
**Archivo revisado:** `Assets/_Projet/Scripts/UI/OrderBoardService.cs` (687 líneas, leído íntegramente)  
**Referencia:** `Reports/L4_12/AGY/QA_COCCION_FLUJO.md` (67 líneas)  
**Restricción:** Solo lectura de código; solo escritura de este informe. No se modifica código.

---

## 1. Resumen Ejecutivo

Se verificaron seis hipótesis sobre el flujo de comandas listo-para-servir (`Ready`) en `OrderBoardService.cs`.

| Hipótesis | Veredicto | Severidad |
|-----------|-----------|-----------|
| H1: Dos clientes misma receta, un plato → solo uno Ready | **FALSO POSITIVO** (comportamiento intencional y correcto) | — |
| H2: Plato entregado, orden queda `Ready` en vez de `Servida` | **FALSO POSITIVO** (transición a `Delivered` existe; `Servida` no existe en el enum) | — |
| H3: Plato reservado por ayudante no considerado | **PARCIALMENTE ABORDADO / BRECHA** | Media |
| H4: Plato quemado tras estar ready (race) | **BUG DE RACE CONFIRMADO** | Alta |
| H5: Suscripciones no removidas en Shutdown (eventos dobles) | **FALSO POSITIVO** | — |
| H6: HashSet `_readyDishes` crece sin limpieza | **BUG DE MEMORIA CONFIRMADO (parcial)** | Media |

---

## 2. Detalle por Hallazgo

### H1 — Dos clientes, misma receta, un plato disponible → solo uno marcado `Ready`

**Veredicto:** FALSO POSITIVO (no es un bug; es comportamiento intencional y correcto)

**Archivo:línea:** `Assets/_Projet/Scripts/UI/OrderBoardService.cs:267`, `Assets/_Projet/Scripts/UI/OrderBoardService.cs:287`

**Evidencia:**
- `OnDishReadyHandler` (L256-294) usa `_readyDishes.Contains(dish)` (L267) para descartar un plato ya contabilizado, impidiendo que un mismo `DishInstance` marque dos comandas distintas.
- Cuando se encuentra una orden candidata, solo se marca **una** (`bestOrder`, L285-288) seleccionada por `CompareByUrgency` (L279).
- Un plato físico solo puede cumplir una orden; marcar dos comandas con un solo plato sería incorrecto.

**Corrección sugerida:** Ninguna. El comportamiento es correcto.

---

### H2 — Plato entregado pero la orden queda `Ready` en vez de `Servida`

**Veredicto:** FALSO POSITIVO respecto a "queda `Ready`"; DISCREPANCIA DE TERMINOLOGÍA respecto a "`Servida`"

**Archivo:línea:** `Assets/_Projet/Scripts/UI/OrderBoardService.cs:176-199`, `Assets/_Projet/Scripts/UI/OrderBoardService.cs:190`, `Assets/_Projet/Scripts/UI/OrderBoardService.cs:605-666`, `Assets/_Projet/Scripts/UI/OrderBoardService.cs:663`

**Evidencia:**
- `OnCustomerServedHandler` (L176-199) **sí** transiciona la orden de `Ready` a `OrderState.Delivered` (si `satisfied == true`, L190) o a `OrderState.Cancelled` (si `satisfied == false`, L190). No se queda en `Ready`.
- El enum `OrderState` (L605-666) declara solo: `Pending`, `Cooking`, `Ready`, `Delivered`, `Cancelled`. **No existe** `OrderState.Served` ni `OrderState.Servida`.
- `GetStateText` mapea `OrderState.Delivered` → `"Entregado"` (L663), no `"Servida"`.

**Interpretación:** La orden no se queda en `Ready`; pasa a `Delivered` ("Entregado"). Si el producto requiere un estado `Servida` semánticamente distinto de `Delivered`, falta agregarlo al enum y al mapeo de texto. De lo contrario, `Delivered` cumple la función de "entregado/servido".

**Corrección sugerida:** Si el diseño exige un estado `Servida` separado de `Delivered`, agregar `OrderState.Servida` al enum (L605), su caso en `GetStateText` (L656-667) y la transición correspondiente en `OnCustomerServedHandler` (L190). Si no, no se requiere cambio.

---

### H3 — Plato reservado por el ayudante (`DeliveryCounter`/`KitchenActor`) no considerado por la pizarra

**Veredicto:** PARCIALMENTE ABORDADO / BRECHA DE COBERTURA

**Archivo:línea:** `Assets/_Projet/Scripts/UI/OrderBoardService.cs:259`, `Assets/_Projet/Scripts/UI/OrderBoardService.cs:287`, `Assets/_Projet/Scripts/UI/OrderBoardService.cs:176-199`

**Severidad:** Media

**Evidencia:**
- `OnDishReadyHandler` valida `!dish.isReserved` (L259) **en el momento** en que se dispara `OnDishReady`. Si el plato ya está reservado por el ayudante cuando se cocina, la pizarra lo saltea y no marca ninguna orden como `Ready`. Eso es correcto.
- **Brecha:** Si un plato ya está marcado `Ready` (agregado a `_readyDishes` en L287, orden en `OrderState.Ready` en L288) y **después** es reservado por el ayudante (`dish.isReserved = true` desde `DeliveryCounter`/`KitchenActor`), no existe handler ni lógica que revierta la orden a `Pending` ni que remueva el plato de `_readyDishes`. La orden queda colgada en `Ready` con un plato que ya no está disponible para el cliente.
- `OnCustomerServedHandler` (L176-199) no verifica `isReserved` ni interactúa con `_readyDishes`.

**Corrección sugerida:** Agregar un handler (o extender `OnDishReadyHandler` / un nuevo evento de reserva) que, al detectar `dish.isReserved == true` en un plato ya presente en `_readyDishes`, remueva el plato del conjunto y revierta la orden asociada a `OrderState.Pending`. Alternativamente, validar `!dish.isReserved` en el momento de servir (`OnCustomerServedHandler`) y rechazar la entrega si el plato fue reservado por otro actor.

---

### H4 — Plato quemado después de estar `Ready` (condición de carrera)

**Veredicto:** BUG DE RACE CONFIRMADO

**Archivo:línea:** `Assets/_Projet/Scripts/UI/OrderBoardService.cs:296-326`, `Assets/_Projet/Scripts/UI/OrderBoardService.cs:308`, `Assets/_Projet/Scripts/UI/OrderBoardService.cs:310-314`, `Assets/_Projet/Scripts/UI/OrderBoardService.cs:319`, `Assets/_Projet/Scripts/UI/OrderBoardService.cs:322`

**Severidad:** Alta

**Evidencia:**
- `OnDishBurntHandler` (L296-326) revierte `Ready → Pending` solo si el plato quemado está en `_readyDishes` (L308: `if (!_readyDishes.Remove(burntDish)) return;`). Eso cubre el caso común.
- **Bug 1 — Orden equivocada revertida:** El bucle (L310-323) busca la **primera** orden `Ready` con `recipeID` coincidente (L313-314) y le aplica `break` tras la primera coincidencia (L322). No verifica que la orden revertida sea la asociada a `burntDish`. Si hay varias órdenes `Ready` de la misma receta, se revierte una arbitraria, no necesariamente la del plato quemado.
- **Bug 2 — Plato no sincronizado:** Solo se remueve `burntDish` de `_readyDishes` (L308). La orden revertida puede tener asociado un plato diferente (no quemado) que sigue en `_readyDishes`, quedando el set inconsistente con el estado de las órdenes.
- **Bug 3 — Plato nunca registrado:** Si `burntDish` nunca entró a `_readyDishes` (porque no hubo orden candidata cuando se marcó listo), el handler retorna temprano en L308 sin revertir nada, dejando órdenes huérfanas.

**Corrección sugerida:**
1. Asociar cada orden `Ready` con el `DishInstance` específico que la habilitó (ej. un diccionario `Dictionary<string/DishInstance, ActiveOrderInfo>` o almacenar el `recipeID` + referencia al plato en `ActiveOrderInfo`).
2. En `OnDishBurntHandler`, revertir **únicamente** la orden vinculada a `burntDish`, no la primera con `recipeID` coincidente.
3. Remover de `_readyDishes` el plato asociado a la orden revertida (no solo `burntDish` si son distintos).
4. Si `burntDish` no está en `_readyDishes` pero existe una orden `Ready` vinculada a ese plato, revertirla igualmente (no retornar temprano solo por falta de membresía en el set).

---

### H5 — Suscripciones no removidas en `Shutdown` (eventos dobles al recargar escena)

**Veredicto:** FALSO POSITIVO

**Archivo:línea:** `Assets/_Projet/Scripts/UI/OrderBoardService.cs:62-66`, `Assets/_Projet/Scripts/UI/OrderBoardService.cs:88-93`, `Assets/_Projet/Scripts/UI/OrderBoardService.cs:49-53`, `Assets/_Projet/Scripts/UI/OrderBoardService.cs:55-56`

**Evidencia:**
- `Initialize()` suscribe a los 6 eventos (L62-67) y establece `subscribed = true` (L68). Está protegido contra doble suscripción por la guardia `if (Instance != this || subscribed) return;` (L61).
- `Shutdown()` desuscribe de **todos** los eventos, incluido `SceneManager.sceneLoaded` (L88-93), limpia `_readyDishes` (L94) y establece `subscribed = false` (L95). Está protegido contra doble desuscripción por `if (!subscribed) return;` (L87).
- `OnDestroy()` llama `Shutdown()` (L49-52). `OnDisable()` llama `Shutdown()` (L55-56).
- El patrón singleton con `DontDestroyOnLoad` (L60) persiste entre escenas, pero las suscripciones se gestionan correctamente mediante `subscribed` y el balance `Initialize`/`Shutdown`.

**Corrección sugerida:** Ninguna. El ciclo de suscripciones está correctamente balanceado.

---

### H6 — `HashSet<DishInstance> _readyDishes` crece sin limpieza durante un turno largo (fuga de memoria)

**Veredicto:** BUG DE MEMORIA CONFIRMADO (parcial)

**Archivo:línea:** `Assets/_Projet/Scripts/UI/OrderBoardService.cs:287`, `Assets/_Projet/Scripts/UI/OrderBoardService.cs:176-199`, `Assets/_Projet/Scripts/UI/OrderBoardService.cs:94`, `Assets/_Projet/Scripts/UI/OrderBoardService.cs:120`, `Assets/_Projet/Scripts/UI/OrderBoardService.cs:147`

**Severidad:** Media

**Evidencia:**
- Los platos se agregan a `_readyDishes` únicamente en `OnDishReadyHandler` (L287: `_readyDishes.Add(dish)`).
- `_readyDishes` se limpia solo en tres puntos: `Shutdown()` (L94), `ClearAllOrders()` (L120) y `PurgeStaleOrders()` remueve referencias nulas (L147: `_readyDishes.RemoveWhere(d => d == null)`).
- **Nunca se remueve un plato de `_readyDishes` cuando su orden se entrega.** `OnCustomerServedHandler` (L176-199) transiciona la orden a `Delivered`/`Cancelled` pero **no toca `_readyDishes`**. El `DishInstance` permanece en el set aunque la orden ya esté finalizada.
- Durante un turno largo dentro de la misma escena, `_readyDishes` crece monótonamente con cada plato listo servido, sin cota superior, hasta un cambio de escena, `ClearAllOrders` o una purga que elimine referencias nulas. `PurgeStaleOrders` solo remueve `d == null` (objetos destruidos por Unity), no platos válidos ya servidos.

**Corrección sugerida:** En `OnCustomerServedHandler`, al transicionar una orden a `Delivered` o `Cancelled`, remover el `DishInstance` asociado de `_readyDishes` (requiere vincular orden → plato, como se sugiere en H4). Alternativamente, invocar `_readyDishes.RemoveWhere(d => /* d ya fue servido */)` periódicamente o al finalizar cada orden. Al menos, asegurar que `PurgeStaleOrders` también descarte platos cuyas órdenes ya no estén en `_activeOrders`.

---

## 3. Hallazgos Falsos Positivos (Resumen Explicito)

| Hipótesis | Por qué es falso positivo | Archivo:línea de referencia |
|-----------|---------------------------|------------------------------|
| H1 | Un plato solo cumple una orden; el dedupe por `_readyDishes` y la selección de una sola orden por urgencia son correctos. | `OrderBoardService.cs:267`, `OrderBoardService.cs:287` |
| H2 | `OnCustomerServedHandler` transiciona a `Delivered` (no se queda en `Ready`). `Servida` no existe en el enum; `Delivered` = "Entregado". | `OrderBoardService.cs:190`, `OrderBoardService.cs:605-666`, `OrderBoardService.cs:663` |
| H5 | `Initialize`/`Shutdown` están balanceados; la guardia `subscribed` evita doble suscripción; `OnDestroy`/`OnDisable` llaman `Shutdown`. | `OrderBoardService.cs:61-68`, `OrderBoardService.cs:85-96`, `OrderBoardService.cs:49-56` |

---

## 4. Correlación con `QA_COCCION_FLUJO.md`

El documento de referencia (`Reports/L4_12/AGY/QA_COCCION_FLUJO.md`) ya documenta la corrección previa que agregó las suscripciones a `OnDishReady`/`OnDishBurnt` (L18-21) y el `HashSet _readyDishes` (L19). La revisión actual confirma que esas correcciones están presentes en el código (`OrderBoardService.cs:65-66`, `OrderBoardService.cs:91-92`, `OrderBoardService.cs:256-294`, `OrderBoardService.cs:296-326`). Los hallazgos restantes (H3 brecha, H4 race, H6 fuga) son nuevos problemas detectados al revisar la implementación final contra el flujo esperado.

---

## 5. Recomendaciones Priorizadas

| Prioridad | Hallazgo | Archivo:línea | Acción |
|-----------|----------|---------------|--------|
| Alta | H4 — Race en `OnDishBurntHandler` revierte orden equivocada | `OrderBoardService.cs:310-322` | Vincular orden → plato específico; revertir solo la orden del plato quemado |
| Media | H6 — `_readyDishes` no se limpia al entregar órdenes | `OrderBoardService.cs:176-199` | Remover plato de `_readyDishes` cuando la orden pasa a `Delivered`/`Cancelled` |
| Media | H3 — Plato reservado por ayudante después de `Ready` no reverta orden | `OrderBoardService.cs:259`, `OrderBoardService.cs:287` | Handler de cambio de `isReserved` sobre platos en `_readyDishes` |
| Baja | H2 — Falta estado `Servida` si el diseño lo requiere distinto de `Delivered` | `OrderBoardService.cs:605-666`, `OrderBoardService.cs:190` | Agregar `OrderState.Servida` al enum y mapeo de texto (opcional, según diseño) |

---