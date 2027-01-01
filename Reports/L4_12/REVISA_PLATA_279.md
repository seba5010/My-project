# REVISA PLATA 279 — Revisión estática de dinero en Banco, Pool y Casino

## Alcance y método

- Revisión **únicamente estática, leyendo código**.
- **No se ejecutó Unity**, no se corrieron pruebas, no se abrió la consola y no se modificó ningún archivo del juego.
- Los casos descritos abajo son escenarios concretos derivados directamente del código leído; no son resultados de pruebas en ejecución.
- Se buscaron específicamente: cobros dobles o plata perdida al cerrar/cambiar de escena/desconectarse, saldo bajo la caja mínima de $10.000, topes incumplidos, ventanas que dejen al jugador bloqueado o corrutinas/eventos vivos, y contadores diarios mal reiniciados.

## Resumen

Se confirmaron **6 fallas reales** por lectura de código:

1. El estado global de Casino (`Casino/casino.json`) y Pool (`Pool/pool.json`) no pertenece a la partida: una partida nueva hereda topes agotados, taco comprado y cobros diarios; además los contadores diarios se reinician solo comparando el número de día global.
2. `PrestamoSucursal.PagarAtraso` y `PagarTodo` desde caja permiten bajar de la caja mínima de $10.000.
3. `PoolCuenta.IntentarPagarIngreso` y `PoolCuenta.ComprarTaco` permiten bajar de la caja mínima de $10.000.
4. Las apuestas de Pool multijugador y las apuestas VS ignoran la caja mínima; además las apuestas de Pool multijugador no consumen el tope diario de 4 apuestas.
5. `BancoAhorro.Guardar` desde caja permite bajar de la caja mínima de $10.000.
6. `CuentasDelMes.Pagar(false)` desde caja permite bajar de la caja mínima de $10.000.

---

## Falla 1 — Casino y Pool guardan contadores diarios, tacos y cobros en archivos globales fuera de la partida

### Archivos y líneas

- `Assets/_Projet/Scripts/Save/SaveManager.cs`
  - `StartNewGame()` en líneas 1500-1530: llama a `ResetSaveData()` y guarda la partida; no borra ni reinicia `Casino/casino.json`, `Pool/pool.json` ni las instancias estáticas `CasinoLimites.Actual` / `PoolRegistro.Actual`.
  - `ResetSaveData()` en líneas 1566-1594: solo borra `saveFilePath` y `saveFilePath + ".bak"`; luego `CreateDefaultSave()` (líneas 1532-1564) crea `SaveData` limpio sin tocar los JSON globales.
- `Assets/_Projet/Scripts/Casino/CasinoLimites.cs`
  - Ruta global: líneas 42-43 (`Application.persistentDataPath/Casino/casino.json`).
  - `Cargar()` en líneas 207-238: carga el archivo y conserva `dia`, `gastadoHoy`, `ganadoHoy` y `partidasPagadasHoy`; no llama a `SincronizarDia()`.
  - `SincronizarDia()` en líneas 89-100: reinicia `gastadoHoy`, `ganadoHoy` y `partidasPagadasHoy` únicamente cuando `_datos.dia != diaActual`.
- `Assets/_Projet/Scripts/Pool/PoolRegistro.cs`
  - Ruta global: líneas 44-45 (`Application.persistentDataPath/Pool/pool.json`).
  - `Cargar()` en líneas 110-152: restaura `ultimoDiaEntrada`, `ultimoDiaEquipo`, `tacoElegido`, `diaApuestasBot`, `apuestasBotHoy` y `tacosComprados` (líneas 132-144).
- `Assets/_Projet/Scripts/Pool/PoolCuenta.cs`
  - `CalcularCobroIngreso()` usa `ultimoDiaEntrada` y `ultimoDiaEquipo` contra el día actual para decidir si cobra entrada y arriendo (el bloque termina en la línea 139).
  - `TieneTacoPropio` / `TieneTaco` leen `tacosComprados` desde el registro global.

### Caso paso a paso

1. En una partida que llega al día 1, el jugador pierde $20.000 en el casino (o completa las 3 partidas pagadas de Junta y Gana), paga la entrada diaria del Pool y compra un taco propio de $25.000.
2. Esos datos quedan guardados en `Casino/casino.json` y `Pool/pool.json`, fuera de `villadelchef_save.json`.
3. El jugador inicia una partida nueva desde el menú (`SaveManager.StartNewGame()`).
4. `ResetSaveData()` crea un `SaveData` nuevo con `currentDay = 1`, pero no limpia los archivos globales.
5. En Casino, `CasinoLimites.Cargar()` deja `dia = 1` y `gastadoHoy = 20000` / `partidasPagadasHoy = 3`. Al intentar apostar en el día 1 de la partida nueva, `SincronizarDia()` ve el mismo día (`1 == 1`) y no reinicia nada: el jugador aparece bloqueado por topes que consumió en otra partida.
6. En Pool, `PoolRegistro.Cargar()` conserva `tacosComprados` y `tacoElegido`, por lo que la partida nueva ya tiene taco propio sin pagarlo; además, si `ultimoDiaEntrada` quedó en `1`, `CalcularCobroIngreso()` no cobra la entrada del día 1 en la partida nueva.
7. En sentido inverso, si el archivo global quedó con día 1 y se carga una partida cuyo `currentDay` es 2, `SincronizarDia()` reinicia los contadores diarios solo por cambiar el número de día (líneas 92-98), sin distinguir si es la misma partida. Lo mismo aplica a Pool con `diaApuestasBot` en `PoolApuestaBot.SincronizarDia()`.

### Qué ocurre

Los topes diarios, el taco comprado y el pago de entrada se comportan como estado global del dispositivo y no como estado de la partida. Una partida nueva hereda bloqueos, taco gratis y cobros ya pagados; el reinicio diario depende solo de comparar el día global contra el día del `SaveData`, no de la identidad de la partida.

### Qué debería ocurrir

Cada partida (`SaveData`) debe tener sus propios contadores diarios, taco comprado y registro de cobro de Pool, o bien los archivos globales deben quedar aislados por partida y reiniciarse/recargarse al iniciar partida nueva, cargar partida o cambiar de partida. Los contadores diarios solo deben reiniciarse al avanzar realmente el día dentro de la misma partida, nunca por cargar un guardado de otro día.

### Arreglo mínimo

- Mover `gastadoHoy`, `ganadoHoy`, `partidasPagadasHoy`, `ultimoDiaEntrada`, `ultimoDiaEquipo`, `tacosComprados`, `tacoElegido`, `diaApuestasBot` y `apuestasBotHoy` a `SaveData` (o a un archivo por partida) y hacer que `CasinoLimites` / `PoolRegistro` lean y escriban esos campos de la partida activa.
- Como mínimo inmediato: en `SaveManager.StartNewGame()` / `ResetSaveData()`, borrar `Casino/casino.json` y `Pool/pool.json`, forzar la recarga de `CasinoLimites.Actual` y `PoolRegistro.Actual`, y en `LoadGame` restaurar los contadores desde el guardado en vez de reiniciarlos solo por diferencia de `currentDay`.

---

## Falla 2 — Pagos manuales de préstamo de sucursal desde caja bajan de la caja mínima

### Archivos y líneas

- `Assets/_Projet/Scripts/Economy/PrestamoSucursal.cs`
  - `CerrarDia()` sí respeta la caja mínima al cobrar automáticamente: líneas 287-289 (`(long)caja.Coins - monto >= TarjetaCtm.CajaIntocable`).
  - `PagarAtraso(int indice, bool conDebito = false)`: líneas 379-383. Cuando `conDebito == false`, llama a `caja.SpendCoins(total, CoinSpendSource.DevolucionPrestamo)` sin verificar `TarjetaCtm.CajaIntocable` (constante de $10.000 en `TarjetaCtm.cs`, línea 42).
  - `PagarTodo(int indice, bool conDebito = false)`: líneas 438-443. Mismo problema al pagar desde caja.
- `Assets/_Projet/Scripts/UI/EjecutivosBancoUI.cs`
  - Botones que exponen el pago desde caja: `USAR CAJA` (línea 262), `PAGAR ATRASO` (línea 264) y `PAGAR TODO` (línea 265).
  - Confirmación y llamada a `PrestamoSucursal.PagarAtraso` / `PagarTodo`: líneas 554-603.

### Caso paso a paso

1. El jugador tiene un préstamo de sucursal con una cuota atrasada y elige `USAR CAJA` en la ventana del ejecutivo del banco.
2. La caja tiene $12.000 y el atraso (cuota + recargo) o el pago total es de $5.000.
3. Pulsa `PAGAR ATRASO` o `PAGAR TODO` y confirma.
4. `PagarAtraso(0, false)` (línea 382) o `PagarTodo(0, false)` (línea 441) llama a `SpendCoins(5000)`.
5. La caja queda en $7.000, por debajo de la caja mínima de $10.000.

### Qué ocurre

El pago manual desde caja se autoriza siempre que haya saldo suficiente para el monto, aunque deje la caja bajo $10.000. El cobro automático de cierre sí respeta el mínimo, pero el pago manual no.

### Qué debería ocurrir

Si el origen es caja, el pago debe rechazarse cuando `caja.Coins - total < 10.000` (o el sistema debe exigir débito/ahorro para completar el pago), manteniendo siempre al menos $10.000 en caja. El mensaje de error debe explicar que la caja mínima no se puede tocar.

### Arreglo mínimo

En `PrestamoSucursal.PagarAtraso` y `PrestamoSucursal.PagarTodo`, antes de `SpendCoins` en la rama `conDebito == false`, agregar:

```csharp
if (caja == null || (long)caja.Coins - total < TarjetaCtm.CajaIntocable) return false;
```

Opcionalmente, deshabilitar o avisar en `EjecutivosBancoUI` cuando la caja no alcance dejando el mínimo.

---

## Falla 3 — Cobros y compras de Pool (`PoolCuenta`) bajan de la caja mínima

### Archivos y líneas

- `Assets/_Projet/Scripts/Pool/PoolCuenta.cs`
  - `IntentarPagarIngreso(...)`: líneas 141-172. Valida solo `economy.Coins < detalle.Total` (líneas 154-158) y luego llama a `economy.SpendCoins(detalle.Total, CoinSpendSource.Otro)` en línea 160. No consulta `TarjetaCtm.CajaIntocable`.
  - `ComprarTaco(...)`: líneas 174-206. Valida solo `economy.Coins < info.Precio` (líneas 189-194) y llama a `economy.SpendCoins(info.Precio, CoinSpendSource.Otro)` en línea 196. Tampoco consulta `CajaIntocable`.
- `Assets/_Projet/Scripts/UI/Pool/PoolUI.cs`
  - `OnClickPagarIngreso()` (líneas 520-537) llama a `PoolCuenta.Actual.IntentarPagarIngreso(...)`.
  - La tienda de tacos (`TiendaTacosUI`) llama a `PoolCuenta.ComprarTaco(...)`.

### Caso paso a paso

**Cobro diario de entrada y arriendo:**

1. Es un día nuevo sin taco propio: `CalcularCobroIngreso()` devuelve entrada $1.500 + arriendo de equipo $5.000 = $6.500.
2. La caja tiene $12.000.
3. El jugador abre Pool y pulsa `PAGAR`.
4. `IntentarPagarIngreso` comprueba `12000 < 6500` (falso) y ejecuta `SpendCoins(6500)`.
5. La caja queda en $5.500, bajo la caja mínima de $10.000.

**Compra de taco propio:**

1. La caja tiene $30.000.
2. El jugador compra el Taco de Pino de $25.000 en la tienda de tacos.
3. `ComprarTaco` comprueba `30000 < 25000` (falso) y ejecuta `SpendCoins(25000)`.
4. La caja queda en $5.000, bajo la caja mínima de $10.000.

### Qué ocurre

Tanto el cobro diario de Pool como la compra de tacos pueden dejar la caja por debajo de $10.000, porque solo se valida que haya saldo nominal suficiente para el precio.

### Qué debería ocurrir

Ambos cobros deben rechazarse si `economy.Coins - monto < 10.000` (o exigir otra fuente de pago si el diseño lo permite), mostrando un mensaje claro y sin descontar nada.

### Arreglo mínimo

En `PoolCuenta.IntentarPagarIngreso`, antes de `SpendCoins`:

```csharp
if ((long)economy.Coins - detalle.Total < TarjetaCtm.CajaIntocable)
{
    mensajeError = $"Debes dejar al menos {ChileanCurrency.Format(TarjetaCtm.CajaIntocable)} en la caja.";
    return false;
}
```

En `PoolCuenta.ComprarTaco`, antes de `SpendCoins`:

```csharp
if ((long)economy.Coins - info.Precio < TarjetaCtm.CajaIntocable)
{
    mensajeError = $"Debes dejar al menos {ChileanCurrency.Format(TarjetaCtm.CajaIntocable)} en la caja.";
    return false;
}
```

---

## Falla 4 — Apuestas de Pool multijugador y VS ignoran la caja mínima; Pool multijugador no consume el tope diario de 4 apuestas

### Archivos y líneas

- `Assets/_Projet/Scripts/UI/Pool/PoolUI.cs`
  - `IntentarPartirDesdeAcuerdo()` (anfitrión): líneas 1107-1132. En líneas 1113-1117 valida solo `saldo < monto || !_bolsa.Poner(monto)`; no verifica `CajaIntocable` ni el tope diario de Pool.
  - `AlRecibirPaquetePool(...)` (invitado, al recibir `PoolParte`): líneas 1157-1222. En líneas 1198-1202 valida solo `saldo < p.monto || !_bolsa.Poner(p.monto)`; tampoco verifica `CajaIntocable` ni registra apuesta diaria.
  - Solo `IniciarUnJugador()` (líneas 797-821) usa `PoolApuestaBot.Actual.PuedeApostar(...)` (línea 804) y `RegistrarPartidaApostada()` (línea 816).
- `Assets/_Projet/Scripts/Pool/PoolApuestaBot.cs`
  - Tope diario y caja mínima implementados en `PuedeApostar(...)`: líneas 53-95 (`MaxApuestasPorDia = 4`, `saldoActual - monto < TarjetaCtm.CajaIntocable` en línea 87).
  - `RegistrarPartidaApostada()`: líneas 97-102.
- `Assets/_Projet/Scripts/Pool/PoolRegistro.cs`
  - El único contador diario de apuestas de Pool es `apuestasBotHoy` (`PoolArchivoDatos`, líneas 24-25), asociado a partidas contra bot.
- `Assets/_Projet/Scripts/Network/Modes/ApuestaVs.cs`
  - `TopeDe(int monedas)`: línea 25; solo calcula `20 %` de las monedas, sin restar la caja mínima de $10.000.
  - `BolsaApuesta.Poner(int monto)`: líneas 69-76; solo llama a `EconomyManager.Instance.SpendCoins(monto)` (línea 72).
- `Assets/_Projet/Scripts/UI/Multiplayer/ApuestaUI.cs` y `Assets/_Projet/Scripts/UI/Multiplayer/Junta3UI.Apuesta.cs`
  - Usan `ApuestaVs` y `BolsaApuesta` para acordar y descontar la apuesta del VS; no hay validación adicional de caja mínima en esos archivos.

### Caso paso a paso

**Caja mínima en VS o Pool multijugador:**

1. La caja tiene $12.000.
2. En un VS (o en Pool multijugador), `ApuestaVs.TopeDe(12000)` devuelve $2.400 (20 % de $12.000).
3. El jugador acuerda apostar $2.400; `BolsaApuesta.Poner(2400)` o `PoolUI` llama a `SpendCoins(2400)`.
4. La caja queda en $9.600, por debajo de la caja mínima de $10.000.
5. En Pool multijugador ocurre el mismo resultado porque `PoolUI` solo valida `saldo < monto` antes de `_bolsa.Poner(monto)` y `_bolsa.Poner` no revisa `CajaIntocable`.

**Tope diario de 4 apuestas de Pool:**

1. El jugador ya jugó 4 partidas apostadas contra el bot en el día; `PoolRegistro.Datos.apuestasBotHoy == 4`.
2. Abre Pool multijugador (Wi-Fi/internet) y acuerda una apuesta de $2.000 con otro jugador.
3. `PoolUI.IntentarPartirDesdeAcuerdo` / `AlRecibirPaquetePool` no llama a `PoolApuestaBot.PuedeApostar` ni a `RegistrarPartidaApostada`; solo valida saldo y ejecuta `_bolsa.Poner`.
4. La partida apostada se inicia sin consumir ni consultar el tope diario, permitiendo apuestas de Pool ilimitadas en multijugador aunque el tope de 4 ya esté agotado contra el bot.

### Qué ocurre

- Las apuestas de VS y Pool multijugador pueden dejar la caja bajo $10.000, porque el límite del 20 % se calcula sobre toda la caja y `BolsaApuesta.Poner` no protege la caja mínima.
- El tope de 4 apuestas de Pool por día solo se aplica al modo `IniciarUnJugador` (bot). Las apuestas de Pool multijugador no se validan ni se registran en el contador diario.

### Qué debería ocurrir

- Ninguna apuesta (VS, Pool bot o Pool multijugador) debe poder dejar la caja bajo $10.000. El tope del 20 % debe calcularse sobre la plata disponible por encima de la caja mínima, o validarse explícitamente `saldo - monto >= 10.000` antes de descontar.
- Las 4 apuestas diarias de Pool deben contarse para todas las modalidades apostadas de Pool, no solo para las partidas contra el bot.

### Arreglo mínimo

- En `ApuestaVs.TopeDe(int monedas)`: calcular el tope sobre la plata disponible que deja intacta la caja mínima, por ejemplo `Math.Max(0, monedas - TarjetaCtm.CajaIntocable) * 0.20f`, y/o agregar en `BolsaApuesta.Poner` la validación `EconomyManager.Instance.Coins - monto >= TarjetaCtm.CajaIntocable` antes de `SpendCoins`.
- En `PoolUI.IntentarPartirDesdeAcuerdo` y `PoolUI.AlRecibirPaquetePool`: validar `saldo - monto >= TarjetaCtm.CajaIntocable` antes de `_bolsa.Poner(monto)`.
- Centralizar el control de apuestas de Pool en un método que aplique `PoolApuestaBot.PuedeApostar`-equivalente (tope diario de 4 y caja mínima) y registre la apuesta para **todos** los modos apostados de Pool (bot y multijugador), o bien renombrar/ampliar el contador de `apuestasBotHoy` a un contador general de apuestas de Pool si el diseño exige el límite en todas las modalidades.

---

## Falla 5 — Depósitos al ahorro desde caja (`BancoAhorro.Guardar`) bajan de la caja mínima

### Archivos y líneas

- `Assets/_Projet/Scripts/Economy/BancoAhorro.cs`
  - `Guardar(int monto)`: líneas 22-30. La condición de la línea 26 solo valida `monto > 0`, no desbordar `bankSavings` y que `caja.SpendCoins(monto)` devuelva `true`; no verifica `TarjetaCtm.CajaIntocable`.
- `Assets/_Projet/Scripts/UI/PhoneUIController.Banco.cs`
  - `MoveSavings(bool deposit)`: líneas 211-229; cuando `deposit == true` llama directamente a `BancoAhorro.Guardar(amount)` en línea 219 y muestra el resultado.

### Caso paso a paso

1. El jugador tiene $25.000 en la caja (por encima de la caja mínima).
2. Desde el teléfono, en la pantalla de ahorro del Banco Patito, escribe $20.000 y confirma depositar.
3. `MoveSavings(true)` llama a `BancoAhorro.Guardar(20000)`.
4. `Guardar` comprueba que el monto es positivo y que no desborda el ahorro, y ejecuta `caja.SpendCoins(20000)`.
5. La caja queda en $5.000, por debajo de la caja mínima de $10.000.

### Qué ocurre

El depósito desde caja puede consumir parte de la caja mínima intocable y dejar al jugador con menos de $10.000 en caja.

### Qué debería ocurrir

El depósito debe rechazarse si `caja.Coins - monto < 10.000`, informando al jugador que debe dejar la caja mínima en el restaurante, sin mover dinero al ahorro.

### Arreglo mínimo

En `BancoAhorro.Guardar(int monto)`, antes de `SpendCoins`:

```csharp
if ((long)caja.Coins - monto < TarjetaCtm.CajaIntocable) return false;
```

Y en `PhoneUIController.Banco.MoveSavings`, distinguir el fallo por caja mínima con un mensaje acorde (por ejemplo: "Debes dejar al menos $10.000 en la caja.").

---

## Falla 6 — Pago de cuentas de luz, agua y gas desde caja (`CuentasDelMes.Pagar(false)`) baja de la caja mínima

### Archivos y líneas

- `Assets/_Projet/Scripts/Economy/CuentasDelMes.cs`
  - `Pagar(bool conDebito = false)`: líneas 307-332. En la rama `conDebito == false` (líneas 318-323) llama a `caja.SpendCoins(monto, CoinSpendSource.Otro)` en línea 321 sin comprobar `TarjetaCtm.CajaIntocable`.
- `Assets/_Projet/Scripts/UI/PhoneUIController.Banco.cs`
  - Botón `PAGAR CON CAJA`: línea 274, conectado a `PayUtilityBills(false)`.
  - `PayUtilityBills(bool conDebito)`: líneas 278-293; llama a `CuentasDelMes.Pagar(conDebito)`.

### Caso paso a paso

1. Hay una boleta de luz, agua y gas pendiente por un total de $10.000.
2. La caja tiene $15.000.
3. El jugador abre el banco en el teléfono y pulsa `PAGAR CON CAJA`.
4. `PayUtilityBills(false)` llama a `CuentasDelMes.Pagar(false)`; `Pagar` valida `save != null` y `monto > 0`, y ejecuta `SpendCoins(10000)` en línea 321.
5. La caja queda en $5.000, por debajo de la caja mínima de $10.000.

### Qué ocurre

El pago desde caja de la boleta completa se autoriza con solo tener saldo suficiente para el total, aunque deje la caja bajo $10.000.

### Qué debería ocurrir

El pago desde caja debe rechazarse si `caja.Coins - monto < 10.000`, indicando que no se puede tocar la caja mínima y ofreciendo pagar con débito si hay ahorro suficiente. La boleta debe permanecer pendiente sin descontar dinero.

### Arreglo mínimo

En `CuentasDelMes.Pagar`, en la rama `conDebito == false`, antes de `SpendCoins`:

```csharp
if (caja == null || (long)caja.Coins - monto < TarjetaCtm.CajaIntocable) return false;
```

Y en `PhoneUIController.Banco.PayUtilityBills`, mostrar un mensaje específico cuando el fallo sea por caja mínima (actualmente dice genéricamente "No te alcanza la plata en la caja para pagar las cuentas.").

---

## Revisado sin falla concreta confirmada

Durante la lectura estática no se encontró un caso concreto reproducible en los siguientes puntos, por lo que **no se reportan como fallas**:

- Límite de pérdida diaria del casino de $20.000 y límite de 3 partidas pagadas de Junta y Gana: `CasinoLimites.PuedeApostar` (líneas 110-141) valida `perdidaProyectada > MaxPerdidaNetaDiaria` y `partidasPagadasHoy >= MaxPartidasPagadasPorDia`, además de `saldoActual - monto < CajaIntocable`. El problema es de persistencia/aislamiento (Falla 1), no de la validación en sí.
- Depósitos a plazo: `DepositoPlazo.PuedeAbrir` valida `MaxDepositos = 3`, tope total de $500.000 y `CajaIntocable` antes de abrir.
- Préstamo de sucursal: `PrestamoSucursal` limita a 1 préstamo activo y su recargo automático está acotado al 20 % del capital (`TopeRecargoTasa = 0.20f` y `AgregarRecargoConLimite`). La falla confirmada es solo el pago manual desde caja (Falla 2).
- Cierres de `TragamonedasUI`, `JuntaYGanaUI` y `SuperPichangaUI`: se leyeron sus rutas de cierre, pago pendiente e idempotencia (`CobrarTodo`, `AcreditarPremioPendiente`, `_yaPagado`, `ResolverAlCerrarSiPendiente`, `PagarPremioSinDuplicar`) y no se confirmó un caso concreto de cobro doble o plata perdida al cerrar la ventana.
- Guardado al cerrar aplicación: `SaveManager` escribe en `OnApplicationPause`, `OnApplicationFocus` y `OnApplicationQuit` mediante `SaveLifecycleSnapshot`/`SaveGame`, con autosave y debounce. No se confirmó por lectura estática una pérdida determinista de una apuesta ya descontada al cerrar la app.
- La Tarjeta CTM tiene su propio tope de recargo del 30 % documentado en el código y en sus pruebas, distinto del préstamo de sucursal; no se reporta como incumplimiento del tope del 20 % del préstamo local.

---

**Nota final:** este informe es exclusivamente un análisis estático de código. No se ejecutó el juego, no se ejecutaron pruebas automatizadas y no se modificó ningún archivo distinto de este informe.
