# 05 — Integración de Sistemas de Gameplay
**Proyecto**: Villa del Chef 1.0 (Windows PC)  
**Fecha**: 24 de Octubre de 2026  
**Área**: Gameplay, Culinaria, Restaurante y Economía  

---

## 1. Cadena de Servicio Integral del Restaurante

La arquitectura de atención al cliente y despacho culinario sigue un ciclo de vida desacoplado y estrictamente transaccional:

```mermaid
sequenceDiagram
    autonumber
    actor Cliente as Comensal (CustomerController)
    participant Mesa as Mesa & Sillas (Table / Chair)
    participant Pizarra as Comandas (OrderBoardService)
    participant Chef as Chef / Ayudante (KitchenActor)
    participant Estacion as Estacion Cocina (CookingStation)
    participant Meson as Despacho (DeliveryCounter)
    participant Eco as Economia (EconomyManager)

    Cliente->>Mesa: Entra, asigna mesa libre y toma asiento
    Cliente->>Pizarra: Decide pedido según recetas desbloqueadas y genera comanda
    Chef->>Estacion: Toma comanda, consume ingredientes de despensa e inicia coccion
    Estacion->>Estacion: Progresa temporizador con FrenzyManager y MiracleManager
    Estacion->>Meson: Transfiere plato terminado (DishInstance) al DeliveryCounter
    Chef->>Mesa: Entrega plato a la mesa del comensal
    Cliente->>Cliente: Consume plato dentro del tiempo de paciencia
    Cliente->>Eco: Paga valor del plato + propina por satisfacción + bonos de maestría
    Cliente->>Mesa: Se retira y libera la mesa para nuevos grupos
```

---

## 2. Puntos Clave de Integración Verificados

### 2.1. Cocina Físicamente Despachada (Sin Teletransportación)
- **Principio**: La cocina nunca ejecuta cocciones automáticas a distancia. `CookingStation.StartCooking(recipe)` valida existencia y disponibilidad de un `KitchenActor` (Chef o Ayudante).
- **Validación de Capacidad**: Antes de consumir inventario, `CanCook` valida:
  1. Estación en reposo (`StationState.Idle`).
  2. Herramientas de cocina requeridas (`requiredToolIDs`).
  3. Receta desbloqueada en `RecipeManager`.
  4. Ingredientes suficientes en `InventoryManager`.
- **Protección contra Quemado**: Si `canSpoilOnStation` está activo y el plato supera el `GraceSeconds`, entra a `BurnDish()`, a menos que el milagro de rescate esté activo (`MiracleManager.CanReviveBurnedDish()`).

### 2.2. Sistema de Comensales y Asignación de Mesas
- **Grupos y Asientos Únicos**: `CustomerPartyController` y `CustomerController` asignan comensales asegurando que dos clientes jamás compartan el mismo `Chair`.
- **Paciencia y Reacciones**: La paciencia decae proporcionalmente; si se agota, el comensal abandona el local de forma coherente y la mesa se libera limpiamente sin dejar comandas huérfanas en `OrderBoardService`.
- **Bonos de Maestría**: El pago final contempla el multiplicador de monedas de maestría (`RecipeMasteryManager.GetCoinBonusMultiplier`), propinas por satisfacción (`GetTipBonusMultiplier`) y reputación adicional (`GetBonusReputation`).

### 2.3. Multiplicadores de Milagros y Modo Frenesí
- **Frenzy Mode (`FrenzyManager`)**:
  - `CookingSpeedMultiplier`: Acelera las estaciones durante rachas de servicio impecable.
  - `GoldMultiplier`: Duplica o triplica el valor cobrado a los clientes.
- **Miracle System (`MiracleManager`)**:
  - Multiplicador `cookspeed`: Acelera la preparación física del plato.
  - Multiplicador `gold`: Potencia el ingreso neto del restaurante.
  - Multiplicador `xp`: Bonifica el progreso de nivel en `ProgressionManager`.
  - Multiplicador `reputation`: Aumenta la reputación de la villa.
  - Reducción `ingredientcost`: Descuenta el costo unitario en compras de la tienda del smartphone.

---

## 3. Estado de Pruebas Unitarias de Integración
- Cobertura completa en suites:
  - `EconomyBalanceSimulationTests.cs`
  - `CustomerServiceLifecycleEditModeTests.cs`
  - `KitchenEquipmentIntegrationTests.cs`
  - `MiracleIntegrationEditModeTests.cs`
- Estado de integración: **COMPLETO_VERIFICADO**.
