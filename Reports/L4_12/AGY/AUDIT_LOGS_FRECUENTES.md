# AUDIT_LOGS_INGLES — Informe de Debug.Log / LogWarning / LogError frecuentes

**Proyecto:** Villa del Chef
**Ruta auditada:** `Assets/_Projet/Scripts/**/*.cs` (772 archivos .cs)
**Resultado del grep:** 1886 líneas / 1397 coincidencias `Debug.(Log|LogWarning|LogError)(`
**Entregable:** solo informe (no se modificó código)
**Directorio raíz del proyecto:** `D:\escritorio\juego creado\My project`

## Criterios de clasificación

| Riesgo | Significado |
|--------|-------------|
| **Alto** | Se ejecuta por frame / por tick (Update, corrutina de bucle sin espera larga, clock tick frecuente). |
| **Medio** | Se ejecuta por cliente / por plato / por entrega / por cliente de red — recurrente pero no cada frame. |
| **Bajo** | Se ejecuta una vez (inicialización, operación aislada, caso límite raro) o está protegido por bandera de "una sola vez". |

Solo se incluyen coincidencias **no descartadas** y **no situadas detrás de `#if UNITY_EDITOR` / `#if DEVELOPMENT_BUILD`** ni de bandera de depuración.

## Tabla de hallazgos

| archivo:línea | frecuencia | riesgo | arreglo sugerido (una línea) |
|---|---|---|---|
| `VendorScheduleController.cs:328` | Medio — por vendedor, bucle `while` cada 5 s, hasta 3 reintentos de ruta | Medio | Reemplazar el `Debug.Log` por un contador/estado interno o guardarlo detrás de una bandera de depuración. |
| `VendorScheduleController.cs:232` | Medio — por entrega fallida al llegar a casa (sin guardia de "una vez") | Medio | Encapsular tras bandera de depuración o registrar solo la primera vez por incidente. |
| `VendorScheduleController.cs:305` | Medio — por entrega fallida al llegar al puesto (sin guardia de "una vez") | Medio | Idem anterior. |
| `WorkerController.cs:1189` | Medio — por cliente no disponible / pedido inválido en la corrutina de entrega | Medio | Mover detrás de `#if UNITY_EDITOR` o limitar a una vez por incidente. |
| `WorkerController.cs:1586` | Medio — por fallo de pathfinding (ruta no transitable) en `WalkToRoutine` | Medio | Idem anterior. |
| `P2PNetworkServer.cs:154` | Medio — por cliente, buffer overflow dentro del `while` de `ClientReadLoopAsync` | Medio | Reemplazar por un evento de error manejado sin `Debug.Log` en cada overflow. |
| `WorkerController.cs:520` | Bajo — `DeliveryCounter.Instance` nulo, caso límite raro (una vez por trabajador) | Bajo | Verificar inicialización de `DeliveryCounter`; opcional detrás de depuración. |
| `WorkerController.cs:1683` | Bajo — ruta bloqueada permanente tras 4 reintentos de `WalkToRoutine` (0.3 s cada uno) | Bajo | Dejar como está o mover detrás de bandera de depuración. |
| `VendorScheduleController.cs:189` | Bajo — una vez, protegido por `missingHomeLogged` (falta ruta casona/puesto) | Bajo | Ya está protegido; revisar que la bandera no se reinicie indebidamente. |
| `VendorScheduleController.cs:211` | Bajo — una vez, protegido por `missingHomeLogged` (ruta de regreso fuera de cuadrícula) | Bajo | Idem anterior. |
| `VendorScheduleController.cs:280` | Bajo — una vez, protegido por `missingHomeLogged` (ruta residencial fuera de cuadrícula) | Bajo | Idem anterior. |
| `VendorScheduleController.cs:364` | Bajo — límite de reintentos agotado, una vez por ciclo de recuperación | Bajo | Dejar como está o detrás de depuración. |
| `VendorScheduleController.cs:383` | Bajo/medio — sin ruta válida peatonal en `WalkTo`, por fallo de pathfinding | Bajo | Revisar `GridPathfinding`; opcional detrás de depuración. |
| `WorldClockManager.cs:163` | Bajo — una vez por transición de franja horaria (raro) | Bajo | Dejar como está o detrás de depuración. |
| `CraftingStation.cs:151-191` | Bajo — validación de recetas, una vez por intento de craft | Bajo | Son validaciones de entrada; opcional detrás de depuración. |
| `BuildManager.cs:múltiple` (232, 271, 594, 699, 716, 899, 926, 937, 1337, 1410, 1714, 1756, 2050, 2103, 2241, 2267, 2338) | Bajo — operaciones / inicialización únicas, una a una | Bajo | Disparos de un solo uso; sin acción requerida. |
| `MultiplayerManager.cs:154` | Bajo — una vez por sesión P2P anfitriona | Bajo | Sin acción. |
| `P2PNetworkServer.cs:190` | Bajo/medio — error leyendo cliente, camino de excepción por cliente | Bajo | Ya es camino de excepción; sin acción requerida. |
| `P2PNetworkClient.cs:múltiple` (92, 111, 121, 172, 207, 236) | Bajo — errores de conectar / leer / enviar / buffer overflow, excepcionales | Bajo | Ya son caminos de excepción; sin acción requerida. |

## Riesgo Alto

**Ninguno.** No se encontró ningún `Debug.Log` dentro de un `Update` / frame loop o tick de reloj sin guardia. El gate de 0.4 s de `WorkerController.Update()` no envuelve logs sin proteger, y `WorldClockManager.Update()` avanza el minuto de juego sin logs en cada frame.

## Descartados (detrás de `#if` / bandera de depuración — no se incluyen en la tabla principal)

| archivo:línea | motivo del descarte |
|---|---|
| `WorkerController.cs:146` | Dentro de `#if UNITY_EDITOR \|\| DEVELOPMENT_BUILD` (línea 145). |
| `CraftingStation.cs:216 / 237 / 283` | Detrás de `#if UNITY_EDITOR \|\| DEVELOPMENT_BUILD`. |
| `BuildManager.cs:1553` | `#if UNITY_EDITOR` solo contiene fallback `AssetDatabase` (sin `Debug` dentro). |

## Conclusión y recomendación

Los únicos candidatos **frecuentes** (riesgo Medio) fuera de `#if` son:

1. `VendorScheduleController.cs:328` — reintento de ruta cada 5 s en bucle (el más fuerte).
2. `VendorScheduleController.cs:232` y `:305` — fallos de entrega al llegar a casa / al puesto.
3. `WorkerController.cs:1189` y `:1586` — cliente no disponible / pedido inválido y ruta no transitable en entrega y pathfinding.
4. `P2PNetworkServer.cs:154` — buffer overflow por cliente en el loop de lectura.

**Recomendación:** envolver estos `Debug` detrás de una bandera de depuración (o `UnityEngine.Debug.Log` condicional por build de desarrollo) y, en su lugar, exponer el estado mediante un contador interno o evento que la UI de diagnóstico pueda consultar solo en builds de desarrollo. No se modificó ningún archivo de código; este informe es solo de auditoría.

## Alcance verificado

- Se revisaron las 1886 líneas del grep (`Debug.(Log\|LogWarning\|LogError)\(`).
- Se descartaron todos los logs dentro de `#if UNITY_EDITOR` / `#if DEVELOPMENT_BUILD` o detrás de bandera de depuración.
- Los archivos con Debugs potencialmente frecuentes fuera de `#if` son: `VendorScheduleController.cs`, `WorkerController.cs`, `P2PNetworkServer.cs`, `P2PNetworkClient.cs`, `WorldClockManager.cs`.
- No se ejecutó Unity. No se modificó código. No se usaron git commit/push/reset/checkout/clean/stash/add. No se borraron archivos.