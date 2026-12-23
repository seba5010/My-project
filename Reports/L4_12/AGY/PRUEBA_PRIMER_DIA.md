# PRUEBA_PRIMER_DIA — Reporte de Implementación

## Resumen
Se implementó la prueba de integración EditMode `PrimerDiaCompletoEditModeTests` en [`PrimerDiaCompletoEditModeTests.cs`](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Core/Editor/PrimerDiaCompletoEditModeTests.cs), reutilizando el patrón de aislamiento y armado de managers de [`ServicioCompletoEditModeTests.cs`](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Core/Editor/ServicioCompletoEditModeTests.cs).

## Cobertura de la prueba
El test `PrimerDiaCompleto_Nivel1_Capital250Mil_TresClientesMax2_ResumenChileno_GuardadoYDiaSiguiente` verifica de punta a punta:
1. **Estado inicial post-tutorial (Nivel 1, Día 1)**: capital inicial de `$250.000` (`ChileEconomyPrices.InitialWorkingCapital` = `250000`, `EconomyManager.FormattedCoins` = `"$250.000"`).
2. **Apertura del restaurante**: `RestaurantOperatingManager.OpenRestaurant()` abre el servicio con `DayStatsTracker` en cero y `DaySummaryUI` oculto.
3. **Límite de 2 clientes simultáneos (decisión del dueño en nivel 1)**: se admiten 2 clientes (`CustomerManager.CreateSingleCustomerInstance(false)`) sentados en 2 mesas iniciales; el intento de admitir un 3.er cliente mientras hay 2 activos es rechazado (`null`) manteniendo `ActiveCustomerCount == 2`.
4. **Servicio de 3 clientes con recetas de cocina inicial**:
   - Cliente 1 y Cliente 2 piden recetas desbloqueadas de nivel 1 de la cocina inicial (`rec_fries` en `StationType.Freidora` y `rec_completo_italiano` en `StationType.Parrilla`), se cocinan, se entregan vía `DeliveryCounter`, comen y pagan (incluyendo propina determinista por toma manual y aderezo).
   - Tras retirarse el Cliente 1, se admite al Cliente 3 sin superar 2 simultáneos; su paciencia expira (`AdvancePatience` / `currentPatience = 0f`) y abandona sin pagar ni consumir ingredientes.
   - Se verifica el descuento exacto del inventario solo por los 2 platos cocinados.
5. **Cierre del día y resumen en formato chileno**: `RestaurantOperatingManager.CloseRestaurant()` muestra `DaySummaryUI` con `Ingresos: $<es-CL>`, `Clientes atendidos: 2` y `Propinas: $<es-CL>` (`ChileanCurrency.Format`).
6. **Avance de tiempo, guardado y recarga al Día 2**: se avanza el reloj mediante `WorldClockManager.AdvanceGameMinute()` hasta el Día 2 (`GameEvents.OnNewDay`), se guarda en una ruta temporal aislada (`SaveManager.SetSaveFilePathForTests`), se limpia el estado en memoria y se recarga con `SaveManager.LoadOrCreateData()`, validando saldo final, stock de inventario restante, Día 2 y reinicio a cero de `DayStatsTracker` y contadores contables de `EconomyManager` al abrir el nuevo día.

## Archivos creados / modificados
- Creado: `Assets/_Projet/Scripts/Core/Editor/PrimerDiaCompletoEditModeTests.cs`
- Creado: `Reports/L4_12/AGY/PRUEBA_PRIMER_DIA.md`
- Sin cambios en código de juego, `SaveData`, fórmulas de economía, arte o escenas.

## Estado de ejecución
- No se ejecutó Unity (según instrucción explícita). Verificación estática de visibilidad de miembros (`public` vs `internal`/`private` vía reflexión), ausencia de `GetInstanceID` y limpieza completa en `TearDown` realizada mediante lectura directa del código fuente.
