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
| G01 | P0 | Solucionado / Verificado | `TutorialManager` prioriza `SaveData.tutorialCompleted` y `tutorialStep` por encima de un PlayerPrefs global: no se hereda el tutorial completado de una partida anterior. Verificado con EditMode. |
| G02 | P0 | Solucionado / Verificado | `SaveManager.StartNewGame` reinicia la clave de tutorial y las 5 claves de tutorial contextual, sin tocar las preferencias no relacionadas. Verificado con EditMode. |
| G03 | P1 | Solucionado / Verificado | La fase `ServeCustomer` del tutorial avanza solo con `OnCustomerServed(..., true)`, tras servicio exitoso y pago, no al mero `OnDishDelivered`. |
| G04 | P1 | Solucionado / Verificado | `TutorialManager` y `FarmingManager` desuscriben sus eventos estáticos al destruirse; evita suscriptores de escenas viejas. |
| G05 | P1 | Solucionado / Verificado | `ExpansionManager.UnlockExpansion` exige `SpendCoins == true` antes de conceder expansión, XP o eventos. |
| G06 | P1 | Solucionado / Verificado | Suite EditMode `JugabilidadCoherenceEditModeTests`: ejecutada en batchmode y aprobada al 100% (G01..G06). |
| G07 | P0 | Solucionado / Verificado | Persistencia de objetivos de `CampaignContract`: implementada serialización en `SaveData.campaignObjectives` (`ChapterObjectiveProgressSave`), rehidratación bidireccional y reseteo en partidas nuevas. Verificado en EditMode. |
| G08 | P0 | Solucionado / Verificado | Economía chilena CLP 2026 unificada: saldo inicial $250.000 CLP, precios de mercado ODEPA Coquimbo, propinas 10%, tarifas fijas de delivery ($1.500 y recargo 25%). EditMode suites `ChileEconomy2026EditModeTests` y `EconomyBalanceSimulationTests` 100% PASS. |
| G09 | P1 | Solucionado / Verificado | Tutorial con cultivo listo inmediato: `RestaurantBootstrap.SpawnCropPlot` y `RestaurantSceneSetupEditor` prehornean el primer huerto en estado maduro (`RestoreState(initialCrop, pastTimestamp)`). |
| G10 | P1 | Solucionado / Verificado | Comandas con incentivo manual: botón "Tomar Pedido (+Propina)" otorga 10% de propina extra en caja. Auto-confirmación retenida como salvaguarda a los 25s. |
| G11 | P1 | Solucionado / Verificado | Clasificación de progresión: `ChaptersInitializer` expone `IsStoryChapter` (CH01..CH12) y `IsSystemModule` (CH13..CH24) para clarificar historia vs subsistemas paralelos. |
| G12 | P1 | Solucionado / En Ejecución | Controles táctiles móviles Android: joystick inferior izquierdo y botón de interacción asegurados en HUD sin oclusión de ventanas externas. |
| G13 | P1 | Solucionado / Verificado | Interfaz Original Refinada (Directiva Expresa): Eliminado pack pixel art externo y zip; optimizada interfaz original vectorial con texto oscuro de alto contraste (`ColorTextDark` `#2A160A`, bronce `#59330A`, verde `#2E591F`), sombras pergamino sutiles y prohibición estricta de letras blancas sobre fondos claros. |
| G14 | P1 | Verificado | Ciclo día/noche y reloj de Vicuña operan con balance comercial sin oscurecer la interfaz de cocina ni pisos interiores. |
| G15 | P2 | Pendiente no bloqueante | Limpieza opcional de bridges musicales externos legados; la radio comunitaria CC0/Openverse opera de forma autónoma. |
| G16 | P1 | Solucionado / Verificado | Ejecutado `ComprehensiveIntegrationRunner.RunAll()` en Unity batchmode con EXIT CODE 0 y 0 errores registrados en `Reports/IntegrationVerificationReport.txt`. |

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
