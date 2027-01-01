# Revisión de Errores en Scripts de Pool y Casino
*Fecha: 27 de diciembre de 2026*

## Lista de hallazgos (ordenados de más grave a menos grave)

---

### 1. TragamonedasUI.cs - Posibilidad de doble giro (double-spin)
**Archivo y línea:** `Assets/_Projet/Scripts/UI/Casino/TragamonedasUI.cs`, línea 425

**Qué hace el jugador:** Presiona el botón "Girar" o la tecla Espacio/Enter múltiples veces en rápida sucesión.

**Qué pasa mal:** El check `_frameGiro == Time.frameCount` (línea 425) solo previene el doble giro en el mismo frame exacto. En frames posteriores, `Time.frameCount` cambia y el check pasa, permitiendo otro giro. Adicionalmente, el flag `_girando` se pone `true` dentro de la coroutine al frame 470, pero la verificación en `Update` (línea 325-326) permite el giro antes de que `_girando` sea puesto `true`. Esto permite que dos clics en frames consecutivos inicien dos corrutinas de giro simultáneas, cobrando ambas apuestas.

**Arreglo propuesto:** Agregar un flag `bool _solicitandoGiro` que se ponga `true` antes de iniciar la coroutine y se ponga `false` al finalizarla, con un check `if (_solicitandoGiro) return;` al inicio de `AlTocarGirar`. O usar un temporizador de cooldown de 0.5s mínimo entre giros.

---

### 2. TragamonedasUI.cs - Cobro no atómico: SpendCoins antes que RegistrarApuesta
**Archivo y línea:** `Assets/_Projet/Scripts/UI/Casino/TragamonedasUI.cs`, líneas 443-449

**Qué hace el jugador:** Presiona Girar con suficiente saldo.

**Qué pasa mal:** El flujo es: (1) `EconomyManager.Instance.SpendCoins(apuesta)` (línea 443), (2) si OK, `CasinoLimites.Actual.RegistrarApuesta(apuesta)` (línea 449). Si `SpendCoins` falla por cualquier razón después de haber restado las monedas (o si hay una condición de carrera), las monedas se pierden pero el registro de apuesta no se hace, o viceversa. No hay bloqueo atómico entre el consumo de monedas y el registro de la apuesta diaria.

**Arreglo propuesto:** Realizar ambas operaciones dentro de un bloque transaccional o, alternativamente, verificar el saldo después de `SpendCoins` y revertir si el registro falla. O mejor: que `RegistrarApuesta` sea la única fuente de verdad y se derive el consumo de su resultado.

---

### 3. PoolRegistro.cs - Día actual puede ser -1, saltándose el cobro diario
**Archivo y línea:** `Assets/_Projet/Scripts/Pool/PoolRegistro.cs`, líneas 68-73 y 136

**Qué hace el jugador:** Inicia el juego sin una partida guardada cargada o con SaveManager nulo.

**Qué pasa mal:** `ObtenerDiaActual()` (línea 71) retorna `-1` cuando `SaveManager.Instance.CurrentSave` es nulo. Luego en `CalcularCobroIngreso()` (línea 136), si `dia < 0`, retorna `new DetalleCobroPool(false, 0, 0, ...)` indicando que no hay cobro diario debido. El método `IntentarPagarIngreso` (línea 166) entonces retorna `true` sin cobrar por la condición `!detalle.TienePartida`. Esto permite saltarse el pago de entrada $1.500 si no hay una partida guardada válida.

**Arreglo propuesto:** Hacer que `ObtenerDiaActual()` siempre retorne al menos `1` en lugar de `-1`, o agregar una validación en `IntentarPagarIngreso` que exija una partida cargada verdadera antes de permitir el cobro, no solo basarse en el día.

---

### 4. CasinoLimites.SincronizarDia - No respeta cambio de día en todas las rutas
**Archivo y línea:** `Assets/_Projet/Scripts/Casino/CasinoLimites.cs`, línea 89-100

**Qué hace el jugador:** Juega en máquinas tragamonedas, pichanga o junta y gana a lo largo de varios días.

**Qué pasa mal:** `SincronizarDia` (línea 92) solo resetea los contadores `_datos.dia`, `_datos.gastadoHoy`, `_datos.ganadoHoy`, `_datos.partidasPagadasHoy` cuando `_datos.dia != diaActual`. Si el sistema de día del juego (SaveManager) no actualiza el día correctamente o hay discrepancia entre el día del casino y el día del save, los límites diarios podrían no resetearse, acumulando gastos ilimitados o permitiendo saltarse el tope `$20.000` netos diarios.

**Arreglo propuesto:** Forzar el `SincronizarDia` al inicio de cada operación crítica de apuesta/premio, y agregar logging o assert si el día no cambia como se espera. Considerar usar `SaveManager.Instance.CurrentSave.currentDay` como fuente única de verdad para el día.

---

### 5. PoolUI.OnClickPagarIngreso - Flag _pagandoIngreso se reinicia demasiado pronto
**Archivo y línea:** `Assets/_Projet/Scripts/UI/Pool/PoolUI.cs`, líneas 516-532

**Qué hace el jugador:** Hace clic en "PAGAR" en el panel de ingreso diario del pool.

**Qué pasa mal:** El flag `_pagandoIngreso` se pone `true` (línea 519), se intenta el pago, y **inmediatamente** se pone `false` (línea 521) independientemente del resultado. Si el usuario hace doble-clic en un lapso menor a la resolución del frame o si `IntentarPagarIngreso` tarda en procesarse (llamadas de economy, guardado de archivo), el segundo clic podría pasar el check `if (_pagandoIngreso) return;` (línea 518) porque el flag ya fue reiniciado. Esto podría provocar que se cobre el ingreso doble.

**Arreglo propuesto:** Mover `_pagandoIngreso = false;` después de confirmar el resultado exitoso, o usar `return` temprano que asegure el reset solo después de la operación completa. Ejemplo: colocar el reset dentro del bloque `if (!ok)` y después del `MostrarMenuInicio()` en el bloque de éxito.

---

### 6. SuperPichangaUI.ResolverAlCerrarSiPendiente - Estados no se reinician completamente al cerrar
**Archivo y línea:** `Assets/_Projet/Scripts/UI/Casino/SuperPichangaUI.cs`, líneas 1048-1102

**Qué hace el jugador:** Cierra la pantalla de súper pichanga mientras hay una partida en curso o premio pendiente.

**Qué pasa mal:** El método `ResolverAlCerrarSiPendiente` intenta resolver el estado pendiente, pero no todos los flags se restablecen en todos los caminos de salida. Específicamente, `_partidaEnCurso` y `_apuestaCobrada` podrían quedar en estados inconsistentes si el cierre ocurre en momentos específicos (durante el anillo, con bola extra no cobrada). Esto hace que al reabrir la pantalla, la partida parezca aún "en curso" o los premios no seCrediten adecuadamente.

**Arreglo propuesto:** Asegurar que todas las ramas de salida del método establezcan `_partidaEnCurso = false`, `_apuestaCobrada = false`, `_premioAcreditado = true` y `_premioPendiente = 0`. Considerar extraer la lógica de "cobrar pending" a un método separado llamado tanto de `Cerrar` como de `OnApplicationPause/OnDisable`.

---

### 7. PoolRed - Turnos pueden congelarse en red si el estado remoto diverge
**Archivo y línea:** `Assets/_Projet/Scripts/Pool/PoolRed.cs`, líneas 53-54 y 91-94

**Qué hace el jugador:** Juega pool en modo multijugador (Wi-Fi o Internet).

**Qué pasa mal:** La propiedad `EsMiTurno` (línea 53-54) combina múltiples condiciones: `!RivalDesconectado && !_simulandoRemotoEnCurso && !_esperandoEstadoTrasParada && Reglas.Estado == EstadoPartidaPool.Jugando && Reglas.TurnoActual == MiIndiceJugador`. Si el estado remoto diverge (por ejemplo, el rival se desconecta y reconecta, o hay pérdida de paquetes), el turno podría quede permanentemente bloqueado: el tiempo del turno no cuenta mientras `_simulandoRemotoEnCurso` o `_esperandoEstadoTrasParada` estén activos, y no hay mecanismo claro de recuperación si el estado remoto se queda "atrapado" en un sub-estado.

**Arreglo propuesto:** Agregar un timeout de recuperación forzosa si `_esperandoEstadoTrasParada` excede un límite superior (ej. 120s), o transicionar a modo "partida local" si la conexión se pierde por completo. Verificar que `RivalDesconectado` se cancele correctamente al reconectar.

---

### 8. JuntaYGanaUI - _ocupado no se reinicia si la partida se cierra abruptamente
**Archivo y línea:** `Assets/_Projet/Scripts/UI/Casino/JuntaYGanaUI.cs`, línea 329 y 459

**Qué hace el jugador:** Juega una partida de Junta y Gana, luego cierra la pantalla.

**Qué pasa mal:** La variable `_ocupado` se pone `true` al iniciar el intercambio en la coroutine `Jugar` (línea 329) y se pone `false` al finalizar esa misma coroutine (línea 371). Sin embargo, si el usuario cierra la pantalla antes de que la coroutine termine (o si `FinalizarPartida` se llama pero no llega a restablecer `_ocupado` en todos los caminos), el flag podría quedar `true`. Luego al intentar abrir una nueva partida, `RefrescarUI` (línea 512-513) deshabilita el botón "JUGAR" porque `!_ocupado` es falso, bloqueando el inicio de una nueva partida.

**Arreglo propuesto:** Asegurar que `FinalizarPartida` y el destructor/limpieza de la UI siempre restablezcan `_ocupado = false`. Agregar un `ResetEstado()` público que se llame al abrir la UI y que garantice todos los flags estén en estado limpio.

---

### 9. TragamonedasUI - Botones interactables no se desactivan durante el giro
**Archivo y línea:** `Assets/_Projet/Scripts/UI/Casino/TragamonedasUI.cs`, líneas 844-849

**Qué hace el jugador:** Intenta cambiar el monto de apuesta (+/-) o ver premios mientras el giros está en animación.

**Qué pasa mal:** El método `SetControlesInteractivos(bool activos)` (línea 844-849) desactiva los botones +/- y el botón de premios durante el giro, pero esto se llama solo al terminar la coroutine `_corrutinaGiro` (línea 555: `RefrescarBarraSuperior(); SetControlesInteractivos(true);`). Durante la corrutina, si el usuario presiona los botones +/-, el método `CambiarApuesta` (línea 390-395) retorna temprano si `_girando` es true (línea 392), pero el check no impide que el usuario vea el contador de apuesta cambiar visualmente o que se modifique el índice de apuesta en la interfaz antes de la validación final. Adicionalmente, el botón "Girar" podría presionarse de nuevo mientras la corrutina corre, ya que el check `_frameGiro == Time.frameCount` no previene esto completamente (ver hallazgo #1).

**Arreglo propuesto:** Desactivar inmediatamente los botones de apuesta al iniciar el giro (antes de iniciar la corrutina), y reactivarlos solo después de que la corrutina termine y se restablezcan todos los flags.

---

### 10. PoolUI - Textos de nombre de jugador no se actualizan dinámicamente
**Archivo y línea:** `Assets/_Projet/Scripts/UI/Pool/PoolUI.cs`, líneas 342-354 y 780-784

**Qué hace el jugador:** Selecciona un rival y comienza una partida.

**Qué pasa mal:** En `ConstruirMarcoSuperior` (líneas 342-354), los textos `_txtNombreJ0` y `_txtNombreJ1` se inicializan fijo como "Tú" y "Rival" respectivamente. Aunque `RefrescarMenuInicio` actualiza `_txtRivalMenu` (posición del menú, línea 710) con `_nombreRivalActual`, los textos principales de la mesa (_txtNombreJ0/_txtNombreJ1) **nunca se actualizan** durante el juego. Siempre mostrarán "Tú" y "Rival" independientemente del nombre real del personaje seleccionado o del save file. Esto rompe la inmersión y puede confundir al jugador sobre quién está jugando.

**Arreglo propuesto:** Agregar un método `ActualizarNombresJugadores()` que establezca `_txtNombreJ0.text = SaveManager.Instance.CurrentSave.playerName ?? "Tú"` y `_txtNombreJ1.text = _nombreRivalActual`, y llamar a este método desde `IniciarUnJugador`, `AlEntrarRival` y `RefrescarMenuInicio`.

---

### 11. PoolApuestaBot - Límite de 4 apuestas por día no se sincroniza al cambiar de modo
**Archivo y línea:** `Assets/_Projet/Scripts/Pool/PoolApuestaBot.cs`, líneas 25-40 y 80-81

**Qué hace el jugador:** Juega contra el bot en modo Un Jugador, saliendo y reingresando al modo pool.

**Qué pasa mal:** `SincronizarDia` (línea 25-40) solo resetea `diaApuestasBot` y `apuestasBotHoy` cuando `d.diaApuestasBot != dia`. Si el usuario cambia de modo (ej. de Un Jugador a Multijugador y vuelta), el contador de apuestas del bot podría no resetearse correctamente si el día del save coincide con el día anterior. Además, `PartidasHoy` (línea 42-46) llama a `SincronizarDia` pero retorna `_registro.Datos.apuestasBotHoy` sin asegurar que la sincronización se aplicó completamente antes de leer.

**Arreglo propuesto:** Llamar a `SincronizarDia` al inicio de cualquier método que lea `apuestasBotHoy`, y no solo en `PartidasHoy`. Considerar usar `SaveManager.Instance.CurrentSave.currentDay` como validador adicional.

---

### 12. ApuestaVs.BolsaApuesta.Cerrar - No devuelve la apuesta en todos los casos
**Archivo y línea:** `Assets/_Projet/Scripts/Network/Modes/ApuestaVs.cs`, líneas 79-90

**Qué hace el jugador:** Cierra una apuesta VS (Versus) después de la partida.

**Qué pasa mal:** El método `Cerrar` (línea 79) retorna `false` si `Cerrada` ya es `true` (línea 81), impidiendo el cierre doble. Sin embargo, si la partida termina y `Cerrar` no se llama (por ejemplo, si el usuario sale de la pantalla de VS sin cerrar la apuesta primero), el monto apostado queda "bloqueado": `Cerrada` permanece `false` y la plata no se devuelve ni se registra como movimiento. No hay un mecanismo de "limpieza automática" al destruir el objeto VS.

**Arreglo propuesto:** Agregar un `OnDestroy` o `OnDisable` en el controller VS que llame a `BolsaApuesta.Cerrar(FinApuesta.Devuelta, "")` para asegurar que la apuesta se devuelva si el usuario cierra la pantalla prematuramente. Alternativamente, hacer que `Cerrada` sea un property que, al ponerse `true`, ejecute automáticamente el settle/deferred income.

---

### 13. SuperPichangaUI - _premioAcreditado no se resetea en todos los caminos
**Archivo y línea:** `Assets/_Projet/Scripts/UI/Casino/SuperPichangaUI.cs`, líneas 80-81 y 1038-1045

**Qué hace el jugador:** Juega súper pichanga, gana premios, cierra la pantalla.

**Qué pasa mal:** La variable `_premioAcreditado` (línea 81) se pone `true` inicialmente y se pone `false` cuando hay un premio pendiente por acreditar. El método `AcreditarPremioPendiente` (línea 1038-1045) retorna temprano si `_premioAcreditado` ya es `true`. Sin embargo, no todos los caminos de cierre establecen `_premioAcreditado = true` antes de reiniciar. Específicamente, `ResolverAlCerrarSiPendiente` (línea 1048) y `OnDisable` (línea 1114-1117) llaman a `AcreditarPremioPendiente`, pero si la secuencia de cierre es anómala, `_premioAcreditado` podría permanecer `false`, impidiendo que futuros premios pendientes sean acreditados automáticamente.

**Arreglo propuesto:** Asegurar que `_premioAcreditado = true` se establézca al inicio de cualquier método de cierre/reseteo, y no solo dentro de `AcreditarPremioPendiente`. Agregar `_premioAcreditado = true;` al inicio de `Cerrar()`, `ResolverAlCerrarSiPendiente()` y `OnDisable()`.

---

### 14. CasinoLimites.MargenPerdidaDisponible - Cálculo puede ser negativo
**Archivo y línea:** `Assets/_Projet/Scripts/Casino/CasinoLimites.cs`, línea 103-107

**Qué hace el jugador:** Intenta apostar cuando ya ha tenido pérdidas significativas hoy.

**Qué pasa mal:** `MargenPerdidaDisponible` (línea 103-107) calcula `Math.Max(0, MaxPerdidaNetaDiaria - perdidaActual)`. Si `_datos.gastadoHoy` es mayor que `_datos.ganadoHoy + MaxPerdidaNetaDiaria`, el resultado sería negativo, pero `Math.Max(0, ...)` lo tapa a 0. Sin embargo, el método `PuedeApostar` (línea 110-141) usa este margen para decidir si permite la apuesta. Si hay un error en el cálculo previo de `_datos.gastadoHoy` o `_datos.ganadoHoy` (ej. por redondeo o acumulación incorrecta), el margen podría ser incorrectamente alto, permitiendo apuestas que exceden el tope diario `$20.000` netos.

**Arreglo propuesto:** Agregar validación explícita y logging si `perdidaActual > MaxPerdidaNetaDiaria`, y considerar usar tipos `long` para el cálculo intermedio para evitar desbordamiento en sesiones de juego prolongadas.

---

### 15. PoolRegistro.RegistrarResultado - Race condition en conteo multiplataforma
**Archivo y línea:** `Assets/_Projet/Scripts/Pool/PoolRegistro.cs`, líneas 86-108

**Qué hace el jugador:** Termina una partida de pool contra el bot y se registra el resultado.

**Qué pasa mal:** El método `RegistrarResultado` (línea 86) modifica `_datos.rivales` y llama a `Guardar()`. Si el juego tiene múltiples instancias o hilos (aunque Unity es mayormente single-thread, el sistema de ahorro podría tener async), podrían ocurrir race conditions donde dos llamadas simultáneas lean el mismo estado, incrementen `jugadas` y `ganadas` independently, y sobrescriban el archivo de guardado perdiendo uno de los incrementos. Aunque Unity típicamente ejecuta scripts en un solo hilo, el uso de `SaveManager.Instance` async o coroutines podría exponer este riesgo.

**Arreglo propuesto:** Usar un bloqueo ligero o `lock` estático alrededor de la modificación de `_datos.rivales` y `Guardar()`, o asegurar que las llamadas a `RegistrarResultado` sean secuenciales mediante un flag `registrandoResultado`.

---