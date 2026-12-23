# FIX_CLIENTES_CACHE — Corrección de la caché de presentación del comensal y reinicio de restauración

**Fecha:** 2026-12-22
**Origen:** `Reports/L4_12/AGY/REV_CLIENTES_REND.md`
**Estado de ejecución:** Unity **NO** ejecutado en esta sesión (sin compilación ni tests en runtime). Verificación estática sobre el código actual.
**Restricciones respetadas:** sin operaciones Git, sin tocar arte/escenas/QuestSO/SaveData/fórmulas de precios o tiempos, sin instalar paquetes, sin borrar archivos. `PhoneUIController.Mapa.cs` no fue tocado.

## Archivos modificados

| Archivo | Cambio |
|---|---|
| `Assets/_Projet/Scripts/Customers/CustomerController.cs` | Clave de caché del layout de burbuja (1.1, 1.2), reinicio de cachés en pool (1.3, 2.1), restauración de barra tras diálogo (1.4), invalidación de profundidad al sentarse (2.1). |
| `Assets/_Projet/Scripts/Managers/CustomerManager.cs` | Liberación explícita de `IsRestoringWaitingDiners` al detener `restoreRoutine` (3.1). |
| `Assets/_Projet/Scripts/Core/Editor/ClientesCacheFixEditModeTests.cs` | Prueba EditMode nueva (6 casos). |

## Hallazgos corregidos

| # | Hallazgo | Veredicto tras verificar | Corrección |
|---|---|---|---|
| 1.1 | Activar la barra de paciencia no reposiciona la burbuja | **Real.** El ancla usa `GetBubbleBottomOffset()`, que descarta renderers inactivos, pero el estado activo de la barra no estaba en la clave. Ocurre en `RefreshOrderBubblePresentation()` seguido de `patienceBar.SetActive(true)` (flujo normal y restauración de partida). | Se agregó `_lastBubbleLayoutPatienceBarActive` a la clave y a la escritura de caché. El siguiente `Update()` relayouta al activarse/desactivarse la barra. |
| 1.2 | Texto "¡Tomar Pedido!" sin layout | **Parcialmente falso positivo en su escenario exacto:** `RefreshOrderBubblePresentation()` llama primero a `EnsureOrderBubbleVisual()`, que al final ya ejecuta `UpdateOrderBubbleText()` + `UpdateOrderBubbleLayout(0f)` en el orden correcto; por eso el texto de `WaitingForOrderTaking` sí queda posicionado hoy. **Pero la invariante de caché sí estaba incompleta**: el layout depende de `recipeNameVisibleInBubble` y del texto, y ambos cambian después del layout en otros caminos (cambio de ícono dentro de `Refresh`, diálogo narrativo, pool). | Se agregaron `_lastBubbleLayoutRecipeVisible` y `_lastBubbleLayoutRecipeText` a la clave y a la escritura de caché. Es endurecimiento seguro: no altera el comportamiento visible actual, solo fuerza el relayout cuando el texto/visibilidad cambian sin `Refresh`. |
| 1.3 (matiz) | `_lastPatience*` no se reinicia en el pool | **Real (matiz).** Confirmado: `OnSpawnFromPool()` no los reiniciaba. | Se reinician `_lastPatienceBarRatio`, `_lastPatienceColorRatio` y `_lastPatienceCountdownSecond` en `OnSpawnFromPool()`. |
| 1.4 | La barra de paciencia no vuelve tras el diálogo narrativo | **Real (pre-existente).** `ShowNarrativeDialogue` oculta la barra y solo restaura textos. | Al terminar el diálogo, si `currentState == WaitingForFood`, se reactiva `patienceBar`. En otros estados se conserva el comportamiento anterior. |
| 2.1 | `_cachedDepthSortingOrder` sobrevive al sentado y al pool | **Real.** Confirmado: solo se reiniciaban `_lastSortingState`/`_lastSortingPosY`. | `_cachedDepthSortingOrder = int.MinValue` en `UpdateSeatedSortingOrder()` y en `OnSpawnFromPool()`. |
| 3.1 | `HandleOperatingStateChanged` detiene `restoreRoutine` sin limpiar el flag | **Real.** `StopCoroutine` no garantiza ejecutar el `finally` del iterador. | Tras detener la rutina se asigna `IsRestoringWaitingDiners = false` (fuera del `if`, para cubrir también un flag huérfano), de modo que `Update()` puede relanzar la restauración si `!restoredDiners`. |

## No modificado (fuera de alcance o no solicitado)

- **3.3** (`ReevaluateOperatingState()` tras los `yield break` de `RestoreWaitingDiners`): sigue pendiente; no estaba en la lista de correcciones.
- Observaciones 4.3 de `HelperIntroDialogUI` y fragilidad general de `AyudanteInvitacionEditModeTests`: pendientes, sin cambios.
- No se alteró `EnsureNavigationPhysics`: los pies del comensal siguen con `isTrigger = false`.
- No se tocaron firmas públicas usadas por pruebas (`UpdateSeatedSortingOrder`, `OnSpawnFromPool`, `RefreshOrderBubblePresentation`, `HandleOperatingStateChanged` sigue privada).

## Pruebas EditMode añadidas

`Assets/_Projet/Scripts/Core/Editor/ClientesCacheFixEditModeTests.cs` (categoría `L4_12_CLIENTES_CACHE`). Acceso a miembros privados solo por reflexión; no se usan `Assert.AreEqual`/`AreNotEqual` entre `Transform`.

1. `OrderBubble_RelayoutsWhenPatienceBarActivatesAfterLayout` — activa la barra después del layout y exige que el ancla de la burbuja suba.
2. `OrderBubble_RelayoutsWhenRecipeTextBecomesVisibleWithoutRefresh` — cambia la visibilidad del texto sin `Refresh` y exige relayout (posición y escala) en el siguiente `Update`.
3. `SeatedSorting_InvalidatesCachedDepthOrder_AndPoolResetsIt` — cachea profundidad caminando, se sienta, verifica el orden de silla sur, al salir recupera el orden de profundidad y el pool invalida la caché.
4. `PoolSpawn_ResetsPatiencePresentationCache` — tras un `Update` con paciencia activa, `OnSpawnFromPool()` deja `_lastPatience*` en sus valores por defecto.
5. `NarrativeDialogue_RestoresPatienceBarWhileWaitingForFood` — con duración 0 la rutina termina en un `MoveNext` y la barra queda activa si sigue `WaitingForFood`.
6. `CustomerManager_OpeningRestaurant_ClearsRestoringFlag` — con una restauración en curso, `HandleOperatingStateChanged(true)` deja el flag en `false` y `restoreRoutine` en `null`.

## Riesgos y notas

- La prueba del `CustomerManager` arranca una corrutina real en EditMode (`StartCoroutine`), igual que el precedente de `GuardadoServicio2EditModeTests` al invocar `ResumeWaiting`; no depende de que la corrutina avance.
- La prueba de la barra de paciencia usa un umbral de 0.02 u locales (la diferencia real del ancla es mayor); el bobbing entre dos llamadas del mismo frame es despreciable.
- Pendiente de ejecución por Claude/Unity: compilar el ensamblado de pruebas EditMode y correr `ClientesCacheFixEditModeTests`, `CustomerOrderBubbleTests`, `OrderPresentationEditModeTests`, `AyudanteInvitacionEditModeTests` y `FinDeDiaFix2EditModeTests` como regresión.
