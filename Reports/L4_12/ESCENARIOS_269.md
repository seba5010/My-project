# ESCENARIOS_269 — Nuevos escenarios VS y textos del puente de Pelícana

## Archivos tocados

- `Assets/_Projet/Scripts/Network/Modes/EscenarioPelea.cs`: agregados `Casino = 4`, `Rio = 5`, `Terminal = 6` al enum `EscenarioVs`; `Elegir` cambiado de `h & 3u` a `h % 7u`; actualizados `Dibujo`, `Nombre` y `Parse` (incluyendo `rio`/`río` y `puente` para `EscenarioVs.Rio`).
- `Assets/_Projet/Scripts/Network/Protocol/NetworkPacket.cs`: subida la versión por defecto de `HandshakePayload.protocolVersion` de `1` a `2`.
- `Assets/_Projet/Scripts/Network/MultiplayerManager.cs`: actualizado `protocolVersion = 2` en `SendHandshake()`.
- `Assets/_Projet/Scripts/UI/Multiplayer/Junta3UI.Efectos.cs`: agregados tintes en `TintePublico` para `Casino` `(0.80, 0.68, 0.70)`, `Rio` `(0.86, 0.70, 0.66)` y `Terminal` `(0.66, 0.68, 0.80)`, y brillos de ambiente en `ArenaPelea.Escenario` (dorado suave para Casino, blanco azulado muy suave para Terminal, naranjo del atardecer para Rio), creados antes del público y los chefs.
- `Assets/_Projet/Scripts/Core/Editor/EscenarioPeleaEditModeTests.cs`: actualizadas las pruebas para 7 escenarios (`Elegir_RepartoParejoEn7000Semillas` y `Elegir_FuncionaConSemillasNegativas` con 7.000 semillas y rango 10 %–19 %, `Enum_NumerosViejosNoCambiaron`, `DibujoYNombres_CoincidenConContrato`, `SpritesDeEscenarios_CarganDeResourcesYMiden1600x760`, `Parse_AceptaValidos_YDevuelveNullEnTextoInvalido`).
- `Assets/_Projet/Scripts/Core/Editor/CieloCerroEditModeTests.cs`: ajustado `Elegir_NoCambioParaListaDeSemillas` al nuevo reparto `% 7u` (`Elegir(1) == Terminal`) y agregados `Casino`, `Rio` y `Terminal` a `OtrosEscenarios_NoCreanCielo`.
- `Assets/_Projet/Scripts/Urban/SalidasTerminal.cs`: actualizados los 7 textos de roles del terminal para mencionar el puente de Pelícana cortado y el destino a La Serena, conservando precios (`$3.500` bus y `$5.000` colectivo).
- `Assets/_Projet/Scripts/Core/Editor/TransporteCiudadEditModeTests.cs`: actualizadas las aserciones de `Terminal_Horario06a22_YTodosLosTextosExisten` a los textos nuevos.

## Nota sobre versión de protocolo (A2)

- `HandshakePayload` (`Assets/_Projet/Scripts/Network/Protocol/NetworkPacket.cs`) tenía `protocolVersion = 1` y `MultiplayerManager.SendHandshake()` enviaba `1`. Se subió a `2` en ambos lugares para reflejar el cambio de reparto de escenarios entre clientes.
- Nota: `MultiplayerManager.ProcessPacket` actualmente no valida ni rechaza diferencias en `protocolVersion` al recibir el handshake, y `OnlineRelayTransport.Mensaje.v` (`1`) corresponde al sobre del relay WebSocket.

## Textos nuevos completos (`SalidasTerminal.cs`)

- **Boletería (primera vez — `TextoBoleteraPrimera`)**:
  > Buenas. El bus sale a $3.500, pero no hay salidas: el río cortó el puente de Pelícana y no se puede llegar a La Serena.
- **Boletería (segunda vez — `TextoBoleteraSegunda`)**:
  > Todavía nada, el puente de Pelícana sigue cortado. Apenas habiliten la pasada a La Serena le vendo su pasaje al tiro.
- **Chofer de bus (`TextoChoferBus`)**:
  > Aquí estoy, con el bus parado. El río se llevó un pedazo del puente de Pelícana y no pasa nadie hacia La Serena.
- **Chofer de colectivo (`TextoChoferColectivo`)**:
  > El colectivo a La Serena sale a $5.000 por persona, pero con el puente de Pelícana roto no podemos llegar para allá.
- **Guardia (`TextoGuardia`)**:
  > El terminal está abierto, pero no hay viajes. El puente de Pelícana quedó cortado por la crecida del río y el camino a La Serena está cerrado.
- **Pasajera (`TextoPasajera`)**:
  > Llevo toda la mañana esperando. Dicen que van a demorar harto en arreglar el puente de Pelícana para poder ir a La Serena.
- **Pasajero (`TextoPasajero`)**:
  > Con el puente de Pelícana cortado no se llega a La Serena. Mejor me vuelvo caminando a la plaza y me tomo un cafecito.
