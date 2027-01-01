# DESBLOQUEO 288: ciudad y multijugador al nivel 5

Compila con `precompila.py` (0 errores en las 4). **No se abrió Unity: no corrí ninguna prueba ni vi las pantallas.**

## Código (rutas en Assets/_Projet/Scripts)

| Archivo (líneas) | Cambio |
|---|---|
| Core/CityAccessConfig.cs (30, 40) | Defecto PorNivel, nivel 5, mensaje nuevo |
| Core/MultijugadorAcceso.cs (nuevo) | Nivel 5 y tutorial terminado; `PermitidoConPrueba` para QA |
| Network/Modes/ChefVsChefController.cs (~49) | `IsVsModeUnlocked` por nivel o prueba QA; `VsLockedReason` nuevo |
| Network/MultiplayerManager.cs (148-260) | HostSession, JoinSession, HostOnline y entrada por código rechazan bajo nivel 5 (el pool queda fuera: vive en la ciudad) |
| UI/Multiplayer/MultiplayerLobbyUI.cs (77, 514-766) | Muestra el motivo y no crea, busca ni entra; "VS (NIVEL 5)"; PROBAR VS oculto con nivel; `Visible` |
| UI/PhoneUIController.Multijugador.cs | Tarjeta única bajo nivel 5; sin textos de prueba ni Próximamente |
| UI/PhoneUIController.cs (300-340) | Al subir de nivel actualiza la pestaña del mapa y las vistas Mapa, Misiones y Multijugador |
| Managers/TutorialManager.cs (~91) | `IsAwaitingAcknowledge` también cuenta los carteles nuevos (pausa reloj, paciencia y llegadas) |
| Managers/TutorialNivel5.cs (nuevo) | Aviso, ciudad (5 pasos) y multijugador (5 pasos) |
| UI/TutorialNivel5UI.cs (nuevo) | Mismo aspecto de TutorialUI, lienzo 940 |
| Save/SaveData_TutorialNivel5.cs (nuevo) | 3 bool |

La puerta, las misiones (`QuestManager`), construir, recetas y tiendas ya consultaban el acceso en el momento o escuchaban `OnLevelUp`.

## Pruebas (Core/Editor)

- Nueva `DesbloqueoNivel5EditModeTests.cs`: nivel 4, nivel 5, tutorial sin terminar, subida en vivo, una vez por partida, avance por SIGUIENTE. Incluye el ayudante `NivelDePrueba`.
- AlcanceLanzamiento, CoopKitchenFusionAndVsMode, PolishedWorldMultiplayerMap, VsBloqueo, QaLanzamientoSinCiudad: pasan a "4 cerrado, 5 abierto". VsBloqueo suma salas rechazadas y handshake a nivel 5.
- LanzSoloRestaurante, RevMisionesRestaurante, MisionesRecompensas, QuestClaimFlow: fijan `Bloqueada` a mano, porque dependían del defecto y usan niveles de 5 o más.
- HistoriasCocina: solo comentarios. FirstSessionSoloRestaurantePlayModeRunner: ya no exige el modo Bloqueada.

## Sin probar y dudas

1. Posición y tamaño de los carteles, atajos de teclado y mando, y la detección de caminar, guía y entrar a un local.
2. Otras pruebas con nivel 5 o más que no fijan la configuración ahora ven la ciudad abierta; solo una corrida lo confirma.
3. No existe un sistema de invitaciones en el código: se entra por código o Wi-Fi. Quien no tiene nivel queda rechazado en su propio equipo y la sala sigue libre.
4. Ajustes y Pausa no tienen dónde repetir tutoriales; no agregué uno.
5. El botón ACTIVAR PRUEBA VS usa `CanPlaytestVs`, que además del editor y desarrollo incluye el ejecutable lanzado con `-probar-vs`.
6. El aviso espera un local sin clientes ni cocciones: con el local muy lleno sale recién al cerrar.
7. Al abrirse la ciudad, las pistas de recetas pasan a pedir misión, amistad y horario, y las hojas 2 y 3 dejan de esconderse en el comedor (comportamiento que ya tenía la ciudad abierta).
8. AGENTS.md (R35) todavía dice que el VS está bloqueado; no lo edité.
