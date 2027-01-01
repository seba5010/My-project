# POOL_273 — Correcciones de red/reglas, cobro diario, tacos propios y ubicación de EXT-POOL

## Qué se hizo

1. **Mensajes de `PoolReglas` desde la perspectiva del observador (`SucesoPool`)**:
   - Se agregó `SucesoPool` y `ActorUltimoSuceso` en `PoolReglas.cs`.
   - Todo el armado de texto vive en un solo lugar (`PoolReglas.FormatearSuceso` / `FormatearEstado`), distinguiendo un jugador / red (`tú` vs nombre del rival) y dos en el mismo aparato (`Jugador 1` / `Jugador 2`).
   - En `PoolRed.EnviarEstadoFinal()` viajan `ultimoSuceso` y `actorSuceso` en `PoolEstadoPayload` sin enviar la frase (`mensajeEstado` vacío).
   - `PoolUI.cs` formatea el marcador y la pantalla final con `FormatearEstado` según `MiIndiceJugador` y `_modo`.

2. **Sincronización de `PoolEstado` y cola de tiros en `PoolRed.cs`**:
   - Si llega `PoolEstado` mientras las bolas siguen en movimiento, se guarda en `_estadoPendiente` sin cortar la animación y se aplica al terminar (`NotificarBolasDetenidas`), sin re-evaluar localmente.
   - Si llegan `PoolTiro` siguientes mientras tanto, se encolan en `_colaTirosPendientes` y se despachan en orden al finalizar el tiro anterior.
   - Si las bolas paran y `PoolEstado` no llega en 6 s (`TimeoutEstadoRemotoSegundos`), se usa el resultado propio (`EvaluarFinDeTiro`) y se continúa.

3. **Cobro diario de entrada y arriendo (`PoolCuenta.cs` + `PoolRegistro.cs` + `PoolUI.cs`)**:
   - Se eliminó la ficha de `$1.000` en `IniciarUnJugador()`.
   - Nueva clase pura `PoolCuenta.cs`: entrada `$1.500` por día (`SaveManager.Instance.CurrentSave.currentDay`) + arriendo de equipo `$5.000` por día (gratis si tiene taco propio). Un solo `EconomyManager.SpendCoins` por el total; sin partida cargada no cobra; si no alcanza la plata informa con claridad sin cobrar nada a medias.
   - Persistido en `pool.json` (`ultimoDiaEntrada`, `ultimoDiaEquipo`, `tacosComprados`, `tacoElegido`), manteniendo lectura retrocompatible con `pool.json` antiguos.
   - `PoolUI.cs` muestra el panel de pago al abrir cuando falta pagar algo del día, con botones `PAGAR` y `SALIR`.

4. **Tacos propios en Tienda El Cachivache (`TiendaTacosUI.cs`)**:
   - Nueva pantalla `Assets/_Projet/Scripts/UI/Pool/TiendaTacosUI.cs` con estilo `CasinoUICommon`, activada por `"tienda_tacos"` en `InteriorLocalInteraccion.EjecutarAccion` y bloqueando movimiento en `UIInputFocusGuard`.
   - Tres tacos (`Taco de Pino` `$25.000`, `Taco de Lenga` `$60.000`, `Taco del Maestro` `$150.000`) con aviso explícito de que juegan igual y ahorran el arriendo, confirmación antes de comprar y botón `ELEGIR` en los comprados.
   - `PoolApuntaPayload` incluye `tacoId` (respaldo `pool_taco` si falta) para ver el taco del rival en red.

5. **Local `EXT-POOL` en Vicuña (`PlazaCompositionBuilder.CiudadViva.cs` y `VicunaCity2026.cs`)**:
   - `EXT-POOL` (`Pool El Taco Chueco`, `comercio_servicios`, `Yungay casi San Martín`, semilla `(10.5, 102)`), con respaldo `casa_hoy_porton.png` si aún no está `facade_pool_taco_vicuna.png`.
   - Corregido `BlockPlan.Locate` para priorizar la primera calle nombrada en la dirección (`Yungay` antes que `casi San Martín`).
   - Puerta registrada en `PoiInteriorDoorSpecs` (`pool_taco`, `doorLocalX = 0.6f`, ancho `2.0f`).
   - Actualizado conteo de `47` a `49` en `GuiaCiudadEditModeTests.cs` y marcado `TODO_ARTE` condicional en `VicunaCity2026EditModeTests.cs`.

6. **QA y Pruebas (`QaTransporte.cs` y `PoolEditModeTests.cs`)**:
   - Agregados `PasoPool` y `PasoHotelViento` en `QaTransporte.cs` (`RESUMEN x de 12`), aislando `PoolRegistro` y restaurando monedas para no tocar ni gastar de la partida guardada real.
   - Agregadas pruebas `[Category("VDC_POOL")]` para pago diario, segundo ingreso gratis, día siguiente, taco propio, plata insuficiente, `pool.json` antiguo, compra única, perspectivas de `SucesoPool`, red (mitad del tiro, antes del tiro, timeout 6 s), ubicación y alcanzabilidad de `EXT-POOL`, y acción `"tienda_tacos"`.

## Pendientes / Verificación

- **Compilación y pruebas**: `NOT_RUN` (consola, Unity y git prohibidos en esta sesión).
- Agregar `EXT-POOL` a `city_map.json` y colocar `facade_pool_taco_vicuna.png` y los sprites `pool_taco_pino/lenga/maestro.png` cuando los entregue arte.
- Re-hornear `05_Vicuna.unity` (`BuildVicunaCity2026Batch()`) y ejecutar `PoolEditModeTests`, `GuiaCiudadEditModeTests`, `CiudadVivaEditModeTests`, `VicunaCity2026EditModeTests` y `-qaTransporte 1`.
