# BANCO_PLAZO_276 — Segundo piso del Banco Patito

## Archivos tocados
- `Assets/_Projet/Scripts/Save/SaveData_BancoSucursal.cs` (NUEVO): clase parcial `SaveData` con `TermDepositSaveEntry`, `termDeposits`, `branchLoans`, `branchLastDay` y `branchLoanLastDay`.
- `Assets/_Projet/Scripts/Economy/EstadisticasJugador.cs` (EDITADO): agregado `RegistrarIngreso(long monto)` para acreditar solo la ganancia de plazos fijos vencidos.
- `Assets/_Projet/Scripts/Economy/DepositoPlazo.cs` (NUEVO): lógica pura de Ahorro a Plazo (3/7/14 días al 4 %/10 %/21 %, mínimo $20.000 en múltiplos de $1.000, máx. 3 depósitos y tope $500.000, pago desde caja respetando `CajaIntocable` o desde ahorro sin mezclar, vencimiento al ahorro, `Romper`).
- `Assets/_Projet/Scripts/Economy/PrestamoSucursal.cs` (NUEVO): lógica pura de Préstamo para el local (desde nivel 5 tras tutorial, máx. 1, cupo $200.000 + $100.000/nivel hasta $1.000.000, mínimo $50.000 en múltiplos de $10.000, 7/14/28 cuotas al 4 %/8 %/15 %, bloqueo por CTM atrasada, cobro diario caja→ahorro sin mezclar, recargo 3 % con tope 20 % sin castigar cocina/tarjeta/reputación, `PagarAtraso`, `PagarTodo`).
- `Assets/_Projet/Scripts/Economy/RestaurantPayments.cs` (EDITADO): `HandlePhase` llama a `DepositoPlazo.CerrarDia()` y `PrestamoSucursal.CerrarDia()` con avisos cortos independientes.
- `Assets/_Projet/Scripts/Economy/Presupuesto.cs` (EDITADO): `CuotasProximos7Dias` suma también las cuotas y atrasos de `PrestamoSucursal`.
- `Assets/_Projet/Scripts/UI/PhoneUIController.Presupuesto.cs` (EDITADO): etiqueta de cuotas en "LO QUE VIENE" cuando hay préstamo de sucursal.
- `Assets/_Projet/Scripts/UI/DaySummaryUI.cs` (EDITADO): línea "Viene:" incluye cuotas de préstamos cuando hay préstamo de sucursal.
- `Assets/_Projet/Scripts/UI/PhoneUIController.Banco.cs` (EDITADO): bloque de solo lectura `BankSucursalP2` con estado del plazo fijo, cuota del préstamo local y la nota "Pasa al segundo piso del Banco Patito."
- `Assets/_Projet/Scripts/Urban/Interiores/InteriorLocalInteraccion.cs` (EDITADO): acción `"abrir_ejecutivos"` abre `EjecutivosBancoUI.Abrir()`.
- `Assets/_Projet/Scripts/UI/UIInputFocusGuard.cs` (EDITADO): `EjecutivosBancoUI.Abierta` incluida en `IsModalBlockingWorld`.
- `Assets/_Projet/Scripts/UI/EjecutivosBancoUI.cs` (NUEVO): ventana uGUI estilo `TiendaTacosUI` en azul y oro del banco, con pestañas `AHORRO A PLAZO` y `PRÉSTAMO`, tarjetas en pesos, selector de monto, confirmación explicando costo/condición, bloqueo de doble toque, navegación con teclado/mando y cierre por X, toque exterior, ESC y botón B.
- `Assets/_Projet/Scripts/Core/Editor/BancoSucursalEditModeTests.cs` (NUEVO): pruebas EditMode con `KitchenTestSaveManager`.

## Decisiones
- Se separaron `branchLastDay` (plazo fijo) y `branchLoanLastDay` (préstamo de sucursal) en `SaveData_BancoSucursal.cs` para que llamar a `DepositoPlazo.CerrarDia()` y `PrestamoSucursal.CerrarDia()` en el mismo cierre de día no se bloquee mutuamente, manteniendo la protección de un procesamiento por día en cada subsistema.
- Al abrir un plazo fijo desde caja se usa `caja.SpendCoins(monto)` sin `CoinSpendSource` (igual que `BancoAhorro.Guardar`) para no inflar `totalMoneySpent` por mover plata propia.
- Al vencer un plazo fijo, solo la ganancia se registra vía `EstadisticasJugador.RegistrarIngreso(ganancia)` para no contar el capital propio como ingreso nuevo.

## Pendiente
- Compilar en Unity y ejecutar la suite `BancoSucursalEditModeTests` (`[Category("VDC_BANCO_SUCURSAL")]`), `TarjetaCtmEditModeTests`, `BancoAhorroEditModeTests` y `PresupuestoEditModeTests` (consola y Unity prohibidos en esta sesión).
- Verificar en escena `04_ShopInterior` (`banco_patito_p2`) la interacción con los ejecutivos (`abrir_ejecutivos`).
