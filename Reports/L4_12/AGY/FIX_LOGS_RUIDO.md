# FIX_LOGS_RUIDO — Silenciado de logs de ruido en builds de producción

**Tarea:** FIX_LOGS_RUIDO (a partir de `AUDIT_LOGS_RUIDO.md`).
**Motor:** Unity 2022.3+, C#.
**Fecha:** 2026-12-22.
**Alcance:** Solo se editaron archivos `.cs` bajo `Assets/_Projet/Scripts/` listados en la tarea. No se ejecutó Unity, no se hicieron operaciones git, no se tocaron arte, escenas, `QuestSO`, `SaveData` ni fórmulas de precios/tiempos.
**Mecanismo:** Cada llamada de log se envolvió individualmente en `#if UNITY_EDITOR || DEVELOPMENT_BUILD ... #endif`, sin alterar la lógica circundante (los `return`, asignaciones de estado, guardados y mensajes al jugador permanecen intactos). En builds de producción las interpolaciones de string se eliminan por completo del IL.

---

## Cambiado (archivo:línea original → líneas actuales)

| # | Archivo | Línea original | Líneas actuales | Log | Justificación |
|---|---------|----------------|-----------------|-----|---------------|
| 1 | `Assets/_Projet/Scripts/Crafting/CraftingStation.cs` | 216 | 216-218 | `Debug.Log` inicio de elaboración | Se ejecuta en cada ciclo de cocina (alto). |
| 2 | `Assets/_Projet/Scripts/Crafting/CraftingStation.cs` | 235 | 237-239 | `Debug.Log` elaboración completada | Se ejecuta en cada ciclo de cocina (alto). |
| 3 | `Assets/_Projet/Scripts/Crafting/CraftingStation.cs` | 279 | 283-285 | `Debug.Log` recolección + XP | Se ejecuta en cada recolección (alto). |
| 4 | `Assets/_Projet/Scripts/Restaurant/ChefSpecialService.cs` | 150 | 150-152 | `LogWarning` receta no encontrada | Validación de flujo esperado al intentar seleccionar especial; no es un error real. |
| 5 | `Assets/_Projet/Scripts/Restaurant/ChefSpecialService.cs` | 157 | 159-161 | `LogWarning` receta no ordenable | Ídem; ocurre también desde `TryAdoptDefaultHighlight` en cada refresco. |
| 6 | `Assets/_Projet/Scripts/Restaurant/ChefSpecialService.cs` | 164 | 168-170 | `LogWarning` sin estación disponible | Ídem. |
| 7 | `Assets/_Projet/Scripts/Restaurant/ChefSpecialService.cs` | 171 | 177-179 | `LogWarning` ingredientes insuficientes | Ídem. |
| 8 | `Assets/_Projet/Scripts/Restaurant/ChefSpecialService.cs` | 181 | 189-191 | `Debug.Log` especial seleccionado | Una vez por selección/auto-selección del día. |
| 9 | `Assets/_Projet/Scripts/Customers/CustomerController.cs` | 1639 | 1639-1641 | `LogWarning` plato no ordenable | Flujo normal: la lógica busca una alternativa justo después; el aviso ya llega por UI. |
| 10 | `Assets/_Projet/Scripts/Restaurant/DeliveryCounter.cs` | 397 | 397-399 | `LogWarning` búfer de desborde | Flujo excepcional de desborde, no un error real. |
| 11 | `Assets/_Projet/Scripts/Workers/WorkerController.cs` | 142 | 142-144 | `Debug.Log` bloqueo de trabajador | Trazado de recálculo de ruta; la condición (`IsCritical()` o cambio de motivo) puede dispararse repetidamente durante el juego normal. |

### Verificación por hallazgo
- **CraftingStation.cs:216/235/279**: se comprobó que `StartCraftingImmediate`, `OnCraftFinished` y `CollectCraftedItemImmediate` son las rutas reales de cada elaboración/recolección (llamadas desde `TickCrafting` y `CollectCraftedItem`), no casos edge.
- **ChefSpecialService.cs:150-181**: `SelectSpecial` se invoca al elegir especial y también desde `TryAdoptDefaultHighlight` (refresco automático por franja horaria/apertura), por lo que los warnings podían repetirse en cada refresco fallido. Los `return false` y la asignación de `_state` se mantienen fuera del `#if`.
- **CustomerController.cs:1639**: verificado que tras el aviso se selecciona una receta alternativa y el flujo continúa; no es un error terminal.
- **DeliveryCounter.cs:397**: `ForceAddOverflowDish` solo entra en el búfer de desborde cuando el mostrador no tiene espacio normal.
- **WorkerController.cs:142**: `ReportBlockReason` se llama durante la IA de ruta del ayudante; el log estaba protegido por cambio de motivo, pero aun así es trazado de depuración en gameplay normal.

---

## Dejado sin cambios (verificado y documentado)

| Archivo:línea | Log | Motivo para no cambiarlo |
|---|---|---|
| `CustomerController.cs:1395` | `Debug.Log` cliente habitual | Una vez por cliente al configurarse; frecuencia baja. |
| `CustomerController.cs:1460` | `LogWarning` mesa inalcanzable | Error de navegación real (caso extremo); se conserva el diagnóstico. |
| `CustomerController.cs:2629, 2635, 2641, 2647` | `LogWarning` guardas de entrega | Prioridad baja; son guardas de flujo con `FloatingText` ya visible al jugador. Se conservan por seguridad diagnóstica. |
| `CustomerController.cs:2860` | `LogWarning` salida inalcanzable | Error de navegación real (caso extremo). |
| `CustomerController.cs:3099` | `LogWarning` STALLED | Muy baja frecuencia. Además, `hitNames` solo se usa en ese log: envolverlo aisladamente dejaría una variable asignada y sin usar (riesgo de warning-as-error). |
| `CustomerController.cs:3121` | `LogWarning` ruta física bloqueada | Error de pathfinding real (caso extremo). |
| `CustomerPartyController.cs:174, 183` | `Debug.Log` grupo sin mesa | Una vez por grupo con reintento a los 4 s; no es hot path continuo. |
| `WorkerController.cs:493, 1153, 1524, 1621` | `LogWarning` entrega/pathfinding | Casos extremos de recuperación de error; se conserva el diagnóstico. |
| `CustomerManager.cs:417` | `LogWarning` falta `RestaurantOperatingManager` | Fallo de configuración una vez al iniciar. |
| `HUDController.cs:465, 624, 644` | `Debug.Log` fallbacks de UI | Recuperos de UI marginales. |
| `PhoneUIController.cs:3867` | `Debug.Log` estado del teléfono | UI marginal, no hot path de restaurante. |
| `VillageMessageService.cs:270, 284` | `Debug.Log` mensajes del pueblo | Eventos narrativos esporádicos. |
| `ChefSpecialService.cs:113, 360` | `Debug.Log` hidratación/limpieza | Excluidos por el propio audit: carga única y cierre de turno. |

Los `LogWarning`/`LogError` de errores reales (validaciones de receta en `CraftingStation.cs:151-197`, fallos de guardado, pathfinding agotado, etc.) quedaron intactos.

---

## Pendientes / notas
- No se detectó ningún otro `Debug.Log` de alta frecuencia en los archivos de la tarea fuera de la tabla del audit.
- No fue necesario editar archivos adicionales a los autorizados.
- Sin ejecución de Unity en esta tarea: la verificación de compilación corresponde al paso posterior (`Claude`/CI).
