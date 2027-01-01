# POOL_274 — Apuestas en Pool El Taco Chueco

## Qué se cambió

- **`Assets/_Projet/Scripts/Pool/PoolRegistro.cs`**: agregados `diaApuestasBot` y `apuestasBotHoy` a `PoolArchivoDatos` con lectura retrocompatible para `pool.json` antiguos.
- **`Assets/_Projet/Scripts/Pool/PoolApuestaBot.cs` (NUEVO)**: clase pura con las reglas de apuesta contra el bot (`Sin apuesta`, `$1.000`, `$2.000`, `$5.000`; máx. 4 partidas/día; solo `Normal` o `Difícil`; caja mínima `TarjetaCtm.CajaIntocable`; requiere partida cargada) y mensajes claros de rechazo.
- **`Assets/_Projet/Scripts/Network/Protocol/NetworkPacket.cs`**: agregados `PoolApuesta = 20` y `PoolParte = 21` al final de `NetworkPacketType`, más `PoolPartePayload`.
- **`Assets/_Projet/Scripts/Network/MultiplayerManager.cs`**: agregado `OnPoolRemoteLeftConMotivo` (`Action<bool>`) manteniendo intacto `OnPoolRemoteLeft`, y despacho de `PoolApuesta` y `PoolParte`.
- **`Assets/_Projet/Scripts/UI/Pool/PoolUI.cs`**:
  - Fila de apuesta en el panel de inicio (reacomodado para `1280x720` y `1600x720`) y nota `"Se apuesta solo con la plata del juego."`.
  - Cobro al iniciar (`BolsaApuesta.Poner`), cierre único en `VerificarFinPartida`, guardado al poner y cerrar, confirmación al salir con la 8 en juego (`"Si te vas ahora pierdes los $X que apostaste"`), y `"Otra partida"` validando si aún se puede apostar.
  - Panel de acuerdo en red reutilizando `ApuestaVs` (`-10.000`, `-1.000`, campo numérico, `+1.000`, `+10.000`, tope 20 %, estado de ambos, `ACEPTAR` y `SALIR`), validación `Vale(monto)`, protección contra `PoolParte` repetido o falta de plata, revancha volviendo al acuerdo con tope nuevo y saque del perdedor, y `POZO $X` en el marco superior.
- **`Assets/_Projet/Scripts/Core/QaTransporte.cs`**: agregada captura `pool_apuesta` con `$2.000` elegidos antes de empezar en `PasoPool`.
- **`Assets/_Projet/Scripts/Core/Editor/PoolEditModeTests.cs`**: agregadas 7 pruebas en `[Category("VDC_POOL")]` cubriendo reglas de bot, red, desconexión, revancha, práctica y dos en aparato.

## Cómo se distingue salirse de una caída

Se reutiliza exactamente el mismo mecanismo del VS en `MultiplayerManager`:
- **Se salió a propósito (`seSalio = true`)**: cuando el servidor online dispara `online.RivalSalio` o cuando llega un paquete `NetworkPacketType.Disconnect` (también enviado al confirmar `IRME` en `PoolUI`). El jugador que queda gana el pozo (`FinApuesta.Ganada`) y el panel de desconexión muestra `"Ganaste el pozo de $X porque tu rival se fue"`.
- **Se cortó la conexión (`seSalio = false`)**: cuando se corta la sesión P2P/TCP (`HandleServerClientDisconnected`, `DisconnectSession`). La apuesta se devuelve (`FinApuesta.Devuelta`) y el panel de desconexión muestra `"Se cortó la conexión: recuperas tus $X"`.

## Qué falta probar

- Compilar en Unity y ejecutar `PoolEditModeTests` (`[Category("VDC_POOL")]`) y `ApuestaVsEditModeTests`.
- Probar `-qaTransporte 1` para revisar la captura `pool_apuesta` y verificar visualmente `PanelInicioPool` y `PanelAcuerdoPool` en `1280x720` y `1600x720`.
- Probar una partida multijugador real (Wi-Fi e internet) verificando acuerdo, `PoolParte`, abandono intencional, corte de conexión y revancha con tope actualizado.
