# Informe de revisión — Transporte (bicicleta/scooter) vs Ciudad en línea

**Alcance:** solo lectura (sin edición). Proyecto Villa del Chef, Unity 2022.3+.  
**Archivos revisados:** `Assets/_Projet/Scripts/Urban/BicicletaCiudad.cs`, `CiudadEnLinea.cs`, `JugadorRemotoCiudad.cs`, `Characters/PlayerController.cs`, `Urban/CiudadSecciones.cs`, `Urban/TraficoCiudad.cs` (prompt), `Core/QaNuevos.cs` / `QaTransporte.cs`, `UI/UIInputFocusGuard.cs`, `Managers/TutorialNivel5.cs`.

---

## 1) Entrada / salida a locales montado

### BicicletaCiudad.cs

| Archivo | Línea | Hallazgo |
|---------|-------|----------|
| `Urban/BicicletaCiudad.cs` | 72 | `Alternar()` comprueba `puertas > 0` y `UIInputFocusGuard.BlocksWorldMovementAndCamera`, pero **no** comprueba si el jugador está dentro de un local (escena no ciudad). |
| `Urban/BicicletaCiudad.cs` | 89-91 | `OnTriggerEnter2D` llama a `Bajar()` cuando entra a un collider de puerta (`NPC.ShopDoorTrigger`, `NPC.RestaurantDoorTrigger`, `NPC.ShopDoorFrente`). **Aumenta `puertas`** y baja al jugador. |
| `Urban/BicicletaCiudad.cs` | 92 | `OnTriggerExit2D` decrementa `puertas` con `Mathf.Max(0,puertas-1)`. |
| `Urban/BicicletaCiudad.cs` | 93 | `OnDisable()` llama `Bajar()` y resetea `puertas = 0`. |
| `Urban/BicicletaCiudad.cs` | 112-113 | `LateUpdate`: si `!CiudadSecciones.EsEscenaCiudad(...)` y `Montado`, llama `Bajar()`. **Sale del vehículo automáticamente al cambiar de escena** (entrar a local). |
| `Urban/BicicletaCiudad.cs` | 114 | `disponible = calle && puertas == 0 && tipo != "" && !UIInputFocusGuard.BlocksWorldMovementAndCamera`. El botón se oculta dentro de locales. |

### PlayerController.cs

| Archivo | Línea | Hallazgo |
|---------|-------|----------|
| `Characters/PlayerController.cs` | 32-36 | Campo `vehiculo` tipo `URBAN.BicicletaCiudad`; en `OnCollisionEnter2D` si está montado frena `velocidadActual = 0`. |
| `Characters/PlayerController.cs` | 213-214 | `Start()` añade `BicicletaCiudad` al jugador solo si `enVicuna` (escena de ciudad). |

### TraficoCiudad.cs

| Archivo | Línea | Hallazgo |
|---------|-------|----------|
| `Urban/TraficoCiudad.cs` | 864 | Crea `TransportePromptPanel` (panel contextual inferior, no botón fijo de HUD). |

### Comentario / mejora
- Al entrar a un local, `OnTriggerEnter2D` baja al jugador y oculta el botón, pero **no hay persistencia del estado "montado" al volver**: al salir del local (`OnTriggerExit2D` / nueva escena) el vehículo no se restaura automáticamente; el jugador debe volver a montar. Es un comportamiento aceptable, pero carece de recordatorio visual de "estabas montado".
- `puertas` es un contador simple de triggers; si un trigger de salida se pierde (desincronía de collider), el contador puede quedar bloqueado y el botón nunca reaparecer dentro de la calle. Mejora: validar `puertas` contra `calle` o usar un booleano `dentroDeLocal`.

---

## 2) Velocidad y sincronización de red

### Velocidad local

| Archivo | Línea | Hallazgo |
|---------|-------|----------|
| `Urban/BicicletaCiudad.cs` | 21-22 | `Factor => Montado ? Multiplicador(tipo) : 1f`; `Multiplicador("bicicleta") = 1.7f`, `Multiplicador("scooter") = 2.3f`. |
| `Characters/PlayerController.cs` | 38-39 | `VelocidadParaEscena` devuelve `velocidadExterior` (7f) en ciudad, `moveSpeed` (4.2f) fuera. |
| `Characters/PlayerController.cs` | 554-556 | `MoveCharacter`: `velocidadActual` se mueve hacia `VelocidadParaEscena(...) * (vehiculo != null ? vehiculo.Factor : 1f)`. |
| `Characters/PlayerController.cs` | 560 | Luego aplica `ApplyMiracleMoveMultiplier` (milagro/fatiga ×0,85) sobre la velocidad ya multiplicada por el vehículo. |
| `Urban/BicicletaCiudad.cs` | 125-131 | Animación del vehículo en `LateUpdate`: según `jugador.FacingDirection`, `IsMoving`, `cuadros[]`, flipX, sortingLayer, posición y escala. |

**Observación:** El factor de velocidad del vehículo se aplica en `PlayerController.MoveCharacter` (línea 555) multiplicando la velocidad base de escena. No hay límite de velocidad máxima explícito para el vehículo; un scooter (×2.3) sobre `velocidadExterior` (7f) da 16.1 units/s, más el milagro puede acelerar más. Es consistente pero sin tope.

### Sincronización de red (CiudadEnLinea)

| Archivo | Línea | Hallazgo |
|---------|-------|----------|
| `Urban/CiudadEnLinea.cs` | 40-44 | `Datos` serializable: `numero, nombre, personaje, ropa, gesto, x, y, direccion, caminando`. **No incluye vehículo ni montado.** |
| `Urban/CiudadEnLinea.cs` | 56-88 | `Update` envía cada 0.21 s un `Mensaje` con `t = "entrar"` o `"mover"`, posición, sección, personaje, ropa, dirección, `caminando`. **No envía si va en bici/scooter.** |
| `Urban/CiudadEnLinea.cs` | 90-125 | `Conectar()` abre WebSocket a `/ws/ciudad/` con bearer token, recibe lotes, `Recibir(lote)`. |
| `Urban/CiudadEnLinea.cs` | 127-139 | `Enviar()` marca `ocupado = true` durante el send; si falla llama `Desconectar()`. |
| `Urban/CiudadEnLinea.cs` | 141-182 | `Recibir(Lote)` crea `JugadorRemotoCiudad` por jugador remoto (máx 24), llama `Recibir(d)`. No hay creación/reuso de vehículo remoto. |
| `Urban/JugadorRemotoCiudad.cs` | 39-53 | `Recibir(CiudadEnLinea.Datos d)` interpola posición (`Suavizar`), anima idle/walk según `d.caminando`, no tiene referencia a `BicicletaCiudad`. |
| `Urban/JugadorRemotoCiudad.cs` | 55-69 | `LateUpdate` interpola posición con `Time.unscaledDeltaTime`, anima sprites, posiciona botón en pantalla. |

### Comentario / mejora
- **Falta sincronización de transporte:** `Datos` y `Mensaje` no llevan campo `vehiculo` / `montado`. Los jugadores remotos siempre se animan como `caminando`/`idle` a pie, aunque el local vaya montado. Mejora: añadir `bool montado; string vehiculoId` a `Datos` y a `Mensaje`, y que `JugadorRemotoCiudad` dibuje el sprite del vehículo cuando `montado == true`.
- La posición del remoto se interpola suavemente (Suavizar, λ=14). El local no envía velocidad ni aceleración, solo posición; el remoto la reconstruye. Esto es adecuado para movimiento peatonal, pero si el local va en scooter a 16.1 units/s, el remoto puede verse "deslizándose" sin animación de vehículo.

---

## 3) Desconexión y limpieza de estado

| Archivo | Línea | Hallazgo |
|---------|-------|----------|
| `Urban/CiudadEnLinea.cs` | 236 | `OnDisable() => Desconectar();`. |
| `Urban/CiudadEnLinea.cs` | 237-251 | `Desconectar()`: desubscribe `OnOnlineRoomCreated`, cancela/dispose `ciclo`, dispose `socket`, `ocupado = false`, reprograma reconexión con backoff (`espera*2` tope 60), cierra tarjetas, desactiva todos los `remotos` (`gameObject.SetActive(false)`). |
| `Urban/CiudadEnLinea.cs` | 63 | En `Update`, si fallan las condiciones de ciudad/red, llama `Desconectar()` y retorna. |
| `Urban/BicicletaCiudad.cs` | 93 | `OnDisable()` del vehículo llama `Bajar()` y resetea `puertas = 0`. |
| `Urban/CiudadEnLinea.cs` | 247 | `proximo = Time.unscaledTime + espera;` después de desconectar. |

### Comentario / mejora
- Al desconectar, `Desconectar()` **desactiva los remotos pero no los destruye** (`SetActive(false)`), manteniendo los `JugadorRemotoCiudad` en la lista `remotos`. Al reconectar se reusan por índice (`i == remotos.Count`). Es aceptable, pero si el jugador cambia de escena y vuelve, los remotos siguen desactivados hasta el siguiente lote válido.
- `Desconectar()` no notifica a `JugadorRemotoCiudad` individualmente más allá de desactivar el GameObject; no hay callback de "desconexión de remoto X".
- No hay limpieza explícita del `elegido` (jugador remoto seleccionado) ni de `retado` al desconectar; `elegido` persiste como `Datos` del último remoto elegido.

---

## 4) Bloqueo si está en UI / tutorial

### UIInputFocusGuard

| Archivo | Línea | Hallazgo |
|---------|-------|----------|
| `UI/UIInputFocusGuard.cs` | 98-101 | `BlocksWorldMovementAndCamera` es true si hay texto enfocado, cocina bloqueando, teléfono bloqueando, modal bloqueando, `ViajeCiudad.ViajeEnCurso` o transición de interior en curso. |

### BicicletaCiudad.cs (bloqueo del montar/bajar)

| Archivo | Línea | Hallazgo |
|---------|-------|----------|
| `Urban/BicicletaCiudad.cs` | 72 | `Alternar()` retorna si `UIInputFocusGuard.BlocksWorldMovementAndCamera` — no se puede montar/bajar con UI/teléfono abierto. |
| `Urban/BicicletaCiudad.cs` | 114 | `disponible` (botón visible) es false si `UIInputFocusGuard.BlocksWorldMovementAndCamera`. |
| `Urban/BicicletaCiudad.cs` | 116-121 | Teclado `B` / gamepad leftStickButton solo cuando `disponible`. |
| `Urban/BicicletaCiudad.cs` | 83 | Comentario: "El botón se esconde bajo techo y con menús abiertos". |

### PlayerController.cs (bloqueo de movimiento)

| Archivo | Línea | Hallazgo |
|---------|-------|----------|
| `Characters/PlayerController.cs` | 408 | `if (UIInputFocusGuard.BlocksWorldMovementAndCamera)` dentro del movimiento (bloquea entrada). |
| `Characters/PlayerController.cs` | 618 | `if (UIInputFocusGuard.BlocksWorldMovementAndCamera) return;` (otro punto de bloqueo de movimiento). |

### Tutorial

| Archivo | Línea | Hallazgo |
|---------|-------|----------|
| `Managers/TutorialNivel5.cs` | 27 | `PasoTransporte = 3` — el transporte es el paso 3 del tutorial de nivel 5. |
| `Urban/MultijugadorAcceso.cs` (referenciado) | — | `MensajeTutorial = "Termina el tutorial del comienzo"`; `CiudadEnLinea.Update` comprueba `MultijugadorAcceso.Permitido(out _)` (línea 60). |
| `Urban/CiudadEnLinea.cs` | 59-60 | `Update` no conecta si `!MultijugadorAcceso.Permitido(out _)` — ciudad en línea bloqueada mientras el tutorial no termine. |

### Comentario / mejora
- El bloqueo por UI está bien cubierto: `Alternar()`, la visibilidad del botón y el input `B` respetan `UIInputFocusGuard.BlocksWorldMovementAndCamera`.
- El movimiento del jugador (`PlayerController`) también respeta el guard (líneas 408, 618), por lo que montar no desbloquea el movimiento mientras hay menú abierto.
- El transporte y la ciudad en línea están bloqueados durante el tutorial (`TutorialManager.IsTutorialInProgress` / `MultijugadorAcceso.Permitido`). Mejora: dejar constancia de aviso al usuario cuando intente montar durante tutorial (actualmente el botón simplemente no aparece).

---

## Resumen de bugs y mejoras sugeridas

1. **Persistencia de montado al entrar/salir de locales:** al entrar a un local se baja al jugador, pero al salir no se restaura "montado". Mejora: recordar si iba montado y volver a subir al salir (o al menos mostrar aviso).
2. **Contador `puertas` frágil:** contador simple de triggers de puerta; si un `OnTriggerExit2D` se pierde, el contador se atasca y el botón de montar no reaparece. Mejora: validar `puertas == 0` cuando `calle == true` o usar booleano `dentroDeLocal`.
3. **Falta sincronización de vehículo en red:** `Datos`/`Mensaje` no llevan `montado` ni `vehiculoId`; los remotos nunca se ven en bici/scooter. Mejora: añadir campos y renderizar vehículo en `JugadorRemotoCiudad`.
4. **Sin tope de velocidad del vehículo:** scooter ×2.3 sobre `velocidadExterior` puede llegar a ~16 units/s (más milagro), sin límite máximo. Mejora: limitar velocidad punta del vehículo.
5. **Limpieza parcial al desconectar:** `Desconectar()` desactiva remotos pero no los destruye ni limpia `elegido`/`retado`. Mejora: limpiar selección y retos pendientes al desconectar.
6. **Sin aviso explícito de bloqueo por tutorial/UI:** al intentar montar durante tutorial o con menú abierto, el botón solo se oculta sin mensaje. Mejora: mostrar notificación breve ("Transporte bloqueado durante el tutorial" / "Cierra los menús para montar").

---

**Nota:** Esta revisión fue de solo lectura; no se modificó ningún archivo del proyecto.