# AUDIT_CATCH_VACIOS — Auditoría de bloques `catch` vacíos

**Proyecto:** Villa del Chef (Unity) — `D:\escritorio\juego creado\My project`  
**Regla de oro:** SOLO reporte. NO se editó ningún archivo `.cs`. Este es el único entregable.  
**Ruta del reporte:** `Reports/L4_12/AGY/AUDIT_CATCH_VACIOS.md` (raíz del proyecto, fuera de `Assets/`).  
**Excluidos del alcance:** `Assets/_Projet/Scripts/Core/Editor/` y `SpotifyRemoteBridge.cs`.  
**No tocados:** `SaveData`, fórmulas de precios/tiempos, escenas, arte, QuestSO original, arte de teléfono, git commit/push.

---

## 1. Alcance y método

Se revisó el **cuerpo** de cada bloque `catch` de los scripts en ámbito (clientes, cocina, pedidos, guardado, tutorial, teléfono, UI, input, red) para distinguir:

1. **Verdaderos `catch { }` vacíos** (excepción tragada sin log ni acción): requieren sugerencia mínima.
2. **Capturas vacías de limpieza benigna** (borrar temporal, abortar web request, cerrar socket tras fallo ya logueado): se documentan, bajo riesgo.
3. **Capturas correctamente logueadas** (`Debug.LogError` / `Debug.LogWarning` / `Debug.LogException`): se descartan como hallazgo.

Priorización por riesgo: **guardado / pedidos / cocina > tutorial / teléfono > UI > red**.

---

## 2. Hallazgos verdaderos — `catch { }` vacíos (excepción oculta)

Ordenados por riesgo descendente.

| # | Archivo:línea | Contexto | Excepción oculta | Riesgo de atasque / impacto | Sugerencia mínima |
|---|---|---|---|---|---|
| 1 | `Assets/_Projet/Scripts/Characters/PlayerController.cs:239` | `animator.Rebind(); animator.Update(0f);` tras cambiar controlador de animación del jugador | `MissingReferenceException`, `NullReferenceException` si el Animator o su controller no es válido | El jugador queda sin animación de reposo proyectada (idle no se muestra) y no hay rastro en consola; muy difícil de depurar en build | `Debug.LogWarning("[PlayerController] Animator.Rebind/Update falló: " + ex.Message);` |
| 2 | `Assets/_Projet/Scripts/Characters/PlayerController.cs:406` | `Input.GetAxisRaw("Horizontal")` / `Input.GetAxisRaw("Vertical")` (input legacy de teclado) | `InvalidOperationException` cuando el backend de Input legacy no está disponible (Input System sin legacy) | El input de teclado se silencia: `h`/`v` se quedan en 0, el jugador no se mueve por teclado en PC sin ningún aviso | `Debug.LogWarning("[PlayerController] Input legacy no disponible: " + ex.Message);` |
| 3 | `Assets/_Projet/Scripts/Characters/CharacterAppearanceController.cs:70` | `animator.Rebind(); animator.Update(0f);` al aplicar atuendo de personaje (clientes, ayudante, NPCs) | `MissingReferenceException`, `NullReferenceException` si Animator/controller inválido | El personaje no proyecta el frame de reposo (idle) del traje; aparece sin animación válida y sin aviso en consola | `Debug.LogWarning("[CharacterAppearanceController] Rebind falló para " + character.characterID + ": " + ex.Message);` |
| 4 | `Assets/_Projet/Scripts/Input/CameraController2D.cs:248` | `Input.GetAxis("Mouse ScrollWheel")` (zoom de cámara con rueda, PC) | `InvalidOperationException` si legacy input no disponible | El zoom con rueda de ratón deja de funcionar en PC silenciosamente; el jugador no puede hacer zoom de cámara | `Debug.LogWarning("[CameraController2D] ScrollWheel input no disponible: " + ex.Message);` |
| 5 | `Assets/_Projet/Scripts/NPC/ShopInteriorController.cs:957` | `GameObject.FindWithTag("Player")` para reservar identidad del jugador en la tienda | Excepciones de búsqueda de tag (tag inválido o contexto sin escena cargada) | La identidad del jugador no se reserva al entrar a una tienda interior; posible incoherencia de identidad de shopper sin aviso | `Debug.LogWarning("[ShopInteriorController] No se encontró Player con tag: " + ex.Message);` |
| 6 | `Assets/_Projet/Scripts/NPC/ShopInteriorController.cs:1138` | `anim.Update(0f)` para actualizar orientación/animación del shopper ambiental | `MissingReferenceException` si el Animator del shopper se destruyó | El shopper ambiental queda estático sin actualizar su dirección de mirada, sin aviso | `Debug.LogWarning("[ShopInteriorController] anim.Update falló en shopper: " + ex.Message);` |
| 7 | `Assets/_Projet/Scripts/Phone/CustomRadioManager.cs:81` | Getter `PlaybackPosition` (`radioSource.timeSamples / frequency`) de la radio del teléfono | Cualquier excepción de acceso a `AudioSource`/`AudioClip` (clip nulo, source destruido) | La posición de reproducción de la radio se reporta como `0f` silenciosamente; la barra de progreso de la UI de Radio Elqui se queda quieta sin aviso | `Debug.LogWarning("[CustomRadioManager] PlaybackPosition falló: " + ex.Message);` |
| 8 | `Assets/_Projet/Scripts/Building/BuildManager.cs:706` | `catch { }` **anidado** dentro del `catch` de línea 691 (restauración de aparato de encimera tras fallo ya logueado): `item.Setup(...)`, `item.UpdateWorldPosition()` | Cualquier excepción de `Setup`/`UpdateWorldPosition` | Si fallan tras un fallo ya reportado, el mueble puede quedar en estado inconsistente (desactivado/desvinculado) sin un segundo aviso; estado huérfano posible | Registrar en el `catch` anidado un `Debug.LogWarning` adicional (o reintentar limpieza) para no perder la segunda falla |

---

## 3. Capturas vacías de limpieza benigna (no requieren cambio)

Se verificó que el fallo ya se reporta en un bloque `catch` exterior o que la operación es solo limpieza de recursos tras error.

| Archivo:línea | Qué hace | Por qué es benigno |
|---|---|---|
| `Assets/_Projet/Scripts/Save/SaveManager.cs:124` | Creación de directorio de guardado en batch mode (test de aislamiento) | Operación de setup, sin dato de usuario en riesgo |
| `Assets/_Projet/Scripts/Save/SaveManager.cs:1261`, `:1272` | Borrado de archivo temporal tras fallo de guardado | El fallo de guardado ya se loguea en `:1269–1271` (`Debug.LogError`) |
| `Assets/_Projet/Scripts/Narrative/CustomRadioManager.cs:202`, `:697` | Aborto de web request (cleanup) | Limpieza de red tras error; la web request no es ruta crítica de guardado/pedidos |
| `Assets/_Projet/Scripts/Network/Transport/LanDiscoveryBeacon.cs:129`, `:165`, `:166`, `:169` | `Close()`/`Dispose()`/`Cancel()` de sockets UDP en `catch { }` | Cierre de recursos de descubrimiento LAN; fallo ya controlado en el flujo superior |
| `Assets/_Projet/Scripts/Network/Transport/P2PNetworkServer.cs:74`, `:75`, `:78`, `:99`, `:204`, `:205`, `:206`, `:207` | `Cancel()`/`Dispose()`/`Stop()`/`Close()` de servidor y sesiones en `catch { }` | Limpieza de sockets/TcpClient tras error de red; la sesión se cierra (`CloseSession`) |

---

## 4. Capturas correctamente logueadas (descartadas — sin hallazgo)

| Archivo | Líneas | Patrón |
|---|---|---|
| `SaveManager.cs` | 173–176, 558–562, 586–590, 630–632, 650–652, 805–807, 822–824, 851–853, 1269–1271 | `Debug.LogError` / `Debug.LogWarning` |
| `QuestManager.cs` | 1480–1483, 1595–1597, 1614–1616, 1629–1636 | `Debug.LogException(ex)` (isolado por suscriptor en `GetInvocationList`) |
| `CustomRadioManager.cs` | 101, 214–215, 224–225, 314–315, 351–352 | `Debug.LogWarning` |
| `UnifiedMusicHub.cs` | 294–296, 311–313, 325–328, 369–378, 743–745, 795–796 | Todo logueado o con info de usuario |
| `BuildManager.cs` | 584–587, 689–706 (catch exterior) | `Debug.LogWarning` (el interior es el hallazgo #8) |
| `ShopTransitionManager.cs` | 390, 423, 450, 477 | `IsTransitioning = false; Debug.LogError; return false` |
| `CookStationUI.cs` | 203–206 | `Debug.LogError` |
| `OrderBoardService.cs` | 493–494, 514–515 | `Debug.LogWarning` |
| `GameEvents.cs` | 25, 233, 241 | `Debug.LogWarning("[GameEvents] Excepcion aislada en suscriptor de ...")` — patrón canónico R34 |
| `WorkerManager.cs` | 163–165 | `Debug.LogWarning("[WorkerManager] Excepcion aislada en OnWorkersChanged: ...")` |
| `PersonalityDatabase.cs` | 102–104 | `Debug.LogWarning("[PersonalityDatabase] JSON inválido en ...: " + ex.Message); continue;` |
| `StoryEpisodeLoader.cs` | 100–104 | `Debug.LogError` con `errorMessage` y `return false` |
| `TouchInputManager.cs` | 69 | `catch (System.InvalidOperationException) { isLegacyInputAvailable = false; }` — no está vacío, asigna bandera |
| `P2PNetworkServer.cs` | 61, 119, 123, 127, 178, 182, 186 | Capturas tipificadas con `Debug.LogError` |
| `P2PNetworkClient.cs` | 114, 119, 139–144, 195, 199, 203, 234 | Capturas tipificadas con log o limpieza de red |

**Red (prioridad menor):** `P2PNetworkServer.cs:233` y `:260` usan `catch` desnudo que llama a `CloseSession(session, notify: true)` — vacíos pero con acción de cierre de sesión; se dejan como observación menor, sin prioridad frente a guardado/jugador.

---

## 5. Resumen de verdaderos hallazgos (8)

1. `PlayerController.cs:239` — animator.Rebind/Update del jugador (vacío)
2. `PlayerController.cs:406` — input legacy de teclado del jugador (vacío)
3. `CharacterAppearanceController.cs:70` — animator.Rebind/Update de personajes (vacío)
4. `CameraController2D.cs:248` — ScrollWheel de cámara PC (vacío)
5. `ShopInteriorController.cs:957` — FindWithTag "Player" en tienda (vacío)
6. `ShopInteriorController.cs:1138` — anim.Update de shopper (vacío)
7. `Phone/CustomRadioManager.cs:81` — PlaybackPosition de radio (vacío, retorna 0f)
8. `BuildManager.cs:706` — restauración de aparato de encimera, catch anidado (vacío)

**Sugerencia genérica mínima para los vacíos de animación/input/cámara (1, 2, 3, 4):** añadir `Debug.LogWarning("[<Clase>] <contexto>: " + ex.Message);` dentro del `catch`. Para (5) y (6), mismo patrón. Para (7), loguear antes de retornar `0f`. Para (8), loguear en el catch anidado para no silenciar la segunda falla.

---

**Fin del reporte. No se modificó ningún archivo `.cs`.**