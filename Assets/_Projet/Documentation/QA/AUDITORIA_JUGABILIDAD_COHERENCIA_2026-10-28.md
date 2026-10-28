# Auditoría de jugabilidad y coherencia — Villa del Chef
Fecha: 2026-10-28 · Base auditada: main @ `60f4e301083311715fc018cc1299e0cf8cce5ccf`

> Alcance: inspección estática del código y datos versionados, más lectura de pruebas almacenadas.
> No se ejecutó Unity, PlayMode, APK Android, compilación Windows ni pruebas físicas. 
> Los resultados EditMode archivados (394/394 del 2026-10-23) **no** validan este commit.

## Bucle de jugabilidad recomendado (fuente de verdad)
1. Nueva partida → prólogo → avatar, uniforme e identidad → restaurante **cerrado**.
2. Tutorial: cosecha disponible → cocina una receta accesible → toma/recibe una comanda → sirve → cliente **paga**.
3. Cobro acredita CLP, XP, reputación y maestría; registra exactamente un servicio. Mesa queda sucia hasta limpieza, se libera para otro cliente.
4. El jugador compra o cultiva insumos, prepara mise en place, conoce métodos por estación, mejora equipamiento, contrata ayuda y amplía el local.
5. Misiones y capítulos explican **para qué** sirven los sistemas; recompensas se reclaman una vez. Eventos, NPC y comercio respetan horario.
6. Guardar/salir/reabrir conserva inventario, equipo, posiciones, recetas, progreso y campaña, sin revivir clientes duplicados.
7. El teléfono complementa la experiencia; las acciones centrales de atención y cocina deben estar disponibles fuera del teléfono.

## Cambios propuestos en esta rama (necesitan ejecución de pruebas en Unity)
| ID | Severidad | Estado en rama | Causa y corrección |
|---|---|---|---|
| G01 | P0 | Modificado | `TutorialManager` prioriza `SaveData.tutorialCompleted` y `tutorialStep` por encima de un PlayerPrefs global: no se hereda el tutorial completado de una partida anterior. |
| G02 | P0 | Modificado | `SaveManager.StartNewGame` reinicia la clave de tutorial y las 5 claves de tutorial contextual, sin tocar las preferencias no relacionadas. |
| G03 | P1 | Modificado | La fase `ServeCustomer` del tutorial avanza solo con `OnCustomerServed(..., true)`, tras servicio exitoso y pago, no al mero `OnDishDelivered`. |
| G04 | P1 | Modificado | `TutorialManager` y `FarmingManager` desuscriben sus eventos estáticos al destruirse; evita suscriptores de escenas viejas. |
| G05 | P1 | Modificado | `ExpansionManager.UnlockExpansion` exige `SpendCoins == true` antes de conceder expansión, XP o eventos. |
| G06 | P1 | Añadido (sin ejecutar) | EditMode `JugabilidadCoherenceEditModeTests`: reinicio de preferencias y criterio de servicio pagado. |

## Hallazgos que requieren corrección posterior
| ID | Prioridad | Hallazgo | Evidencia concreta | Acción segura recomendada |
|---|---|---|---|---|
| G07 | P0 | Progreso de objetivos de `CampaignContract` no muestra ruta de persistencia completa. | `CampaignContractManager.Start` rehidrata `campaignState` pero no `ObjectiveContract.current`; `OnStoryCompleted` muta `ScriptableObject`. Los capítulos auxiliares tienen otros contadores de guardado. | Definir fuente única, serializar `chapterId/objectiveId/current` por partida, restaurar antes de habilitar episodios, migrar saves y probar cierre/reapertura y partida nueva. No sobreescribir objetivos existentes con cero sin migración. |
| G08 | P0 para balance CLP | Valores ficticios frente a formato monetario chileno. | Save inicial `coins=200`; tomate `buyPrice=6`, huevo `5`, vacuno `18`; completo italiano `sellPrice=140`, cocina `cost=150`. | Rebalancear **todas** las fuentes de precios y cantidades juntas: ingredientes, recetas, muebles, ayudantes, tienda, misiones, cultivos, expansiones y saldo inicial. No modificar solo el multiplicador visual. Validar precios actuales externos antes de fijar valores exactos. |
| G09 | P1 | Tutorial pide cosechar antes de un cultivo listo. | `RestaurantBootstrap.SpawnCropPlot` usa `Plant(initialCrop)`; frutilla tarda 60 s y tomate 75 s. | Poner 1 cosecha lista para la primera partida o explicar temporizador, con señal visual y ruta al huerto. Verificar ambos tipos de escena: prehorneada y bootstrap. |
| G10 | P1 | Tomar comandas es opcional por un auto-confirmado poco visible. | `CustomerController` espera 25 s, luego `ConfirmOrderTaken(null)`. | Mostrar indicador `Tomar pedido`, dar recompensa a la interacción manual y reservar auto-confirmado para accesibilidad/rescate anti-bloqueo. |
| G11 | P1 | Separación entre la campaña CH01-CH12 y componentes CH13-CH24 puede confundir la progresión. | `ChaptersInitializer` instancia 24 componentes, mientras el contrato principal tiene 12 capítulos. | Presentar los 12 capítulos como historia; etiquetar los 13-24 como sistemas/logros paralelos, y no como episodios consecutivos de historia. |
| G12 | P1 | Experiencia táctil depende de escena y Canvas. | `MobileTouchControlsUI.EnsureInstalled` se llama en `HUDController.Start`, `PlayerController.SetTouchInput` recibe dirección. | QA física Android: safe area, joystick inf. izquierda, botón de acción, bloqueo cuando abre modal, arrastre de cámara, retorno de escena y orientación. |
| G13 | P1 | Coherencia de UI fuera del teléfono sin prueba visual reciente. | Existe HUD y múltiples UI de producción automontadas, con fuentes/fondos distintos. | Un solo sistema de paneles, botón de cerrar, scroll interno, prioridad de modales, tipografía oscura contrastada y tamaños mínimos táctiles; comprobar en 16:9, 19.5:9 y pantalla pequeña. |
| G14 | P1 | Uso del ciclo día/noche y disponibilidad comercial. | `WorldClockManager` usa 20 minutos reales por día, segmentos comida y multiplicadores de demanda. | Test del restaurante cerrado/abierto con vendedor nocturno, compras pendientes, stock y guardado a medianoche. |
| G15 | P2 | Funciones de segundo plano de música con proveedor legado. | `RestaurantBootstrap.EnsurePhoneUI` aún agrega `SpotifyRemoteBridge`; documentación del teléfono también menciona YouTube/Spotify. | Definir proveedores realmente permitidos y activos; eliminar controles no utilizables del flujo de usuario sin alterar formatos de save. |
| G16 | P1 | Pruebas archivadas anteriores al commit auditado. | XML 394/394 de 2026-10-23; `main` revisada es 2026-10-28. | Ejecutar EditMode completo + PlayMode + Windows/Android y versionar resultados del HEAD exacto. |

## Matriz obligatoria de prueba manual y automatizada
| Flujo | Resultado esperado |
|---|---|
| Nueva partida luego de completar un tutorial previo | El tutorial inicia en cosecha y aparecen ayudas contextuales cuando corresponde. |
| Prologo: reanudar en cada paso | Se preserva avatar, nombre y uniforme permitido; no se pierde identidad. |
| Inicio móvil sin teclado ni mouse | Se mueve, interactúa, abre/cierra estación y puede servir. |
| Abrir/cerrar restaurante con clientes dentro | Se bloquean nuevas entradas; los clientes existentes terminan o abandonan. |
| Cliente individual y grupo de 2–4 | Cada persona obtiene su pedido, plato y pago; no hay comensal huérfano. |
| Comanda tomada a mano / automática | Ambas llegan a cocina; la manual es evidente y útil. |
| Agotar paciencia y recuperar plato | Cliente deja mesa, multa reputación una vez y plato recuperable según regla. |
| 100 pagos y 100 salidas | Ningún pago duplicado ni mesa ocupada permanentemente. |
| Misiones con reclamo repetido | Solo una recompensa; no hay misión aparentemente finalizada sin recibir cobro. |
| Compra con saldo insuficiente | No cambia saldo, inventario ni zona desbloqueada. |
| Compra exitosa + cierre de aplicación | Persisten débito, entrega y desbloqueo exactamente una vez. |
| Receta bloqueada o sin estación | No entra a pedidos hasta que pueda producirse o exista plato válido preparado. |
| Estación ocupada / quemada / sin insumos | Feedback explica próximo paso, permite recuperar control sin softlock. |
| Cultivos primer día / tras reapertura | Crecimiento real y cosecha coherentes; sin cosecha o stock duplicado. |
| Noche y transición de día | Comercios, NPC, reloj, ambiente y restaurante respetan reglas. |
| Terminar CH01, cerrar y reabrir | CH02 desbloqueado y progreso de historia restaurado. |
| Nueva partida tras alcanzar CH10 | No hereda objetivos ni episodios de la partida previa. |
| Guardar desde menú, en estación y con pedidos | Inventario, recetas, muebles, cultivos y pedidos quedan coherentes. |
| Varios diálogos simultáneos | Las conversaciones no bloquean acciones críticas ni intercambian perfiles. |
| Android: notch / 720p / gestos / modales | Toques, controles y textos accesibles; nunca texto claro sobre fondo claro. |

## Orden de cierre 1.0 sugerido
1. Ejecutar los tests añadidos y el conjunto EditMode completo contra esta rama; arreglar **cualquier** error de compilación.
2. Certificar manualmente el bucle de primeros 30 minutos en Android: onboarding → cliente pagado → recompensas → segunda compra.
3. Corregir/migrar persistencia del contrato de campaña (G07) y agregar PlayMode de completar/restaurar objetivos.
4. Unificar economía CLP y agregar simulación de 100 servicios, 10 jornadas y 5 escenarios sin dinero.
5. Revisar y corregir interfaz exterior al teléfono y control táctil; comprobar todos los estados de modal.
6. Certificar Build Windows fuera de Unity, APK Android en hardware, y reabrir una partida de versión anterior.

**Criterio de salida:** sin errores de compilación, sin softlocks ni saldos negativos, sin progreso heredado de partida nueva, sin recompensas duplicadas, guardado idempotente, acciones centrales accesibles en móvil y tests reproducibles en el commit que se libere.
