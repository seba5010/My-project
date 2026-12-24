# REV_CRUZADA_CODEX · Villa del Chef · 2026-12-24

Revisión estática de producción y pruebas EditMode. Las rutas de código son relativas a `Assets/_Projet/Scripts`. Contrasté los informes con la versión presente en el espacio de trabajo. Para la pasada 128 usé `FIX_PASS128_AGY.md`, que trata el guardado. No existe el nombre literal `FIX_PASS128.md`. El otro informe de esa pasada es de mesas.

## 1. QA_SEGUNDO_PLANO y FIX_PASS128_AGY

- **Descartado el doble guardado de una instantánea sin cambios.** En `Save/SaveManager.cs`, pausa y foco convergen en `SaveLifecycleSnapshot`. Se exige una partida iniciada. `Core/RuntimeLifecycle.cs` bloquea la carga en curso y deduplica cuando el estado sigue limpio y coincide el JSON. Un intento fallido deja disponible el reintento. La versión actual usa `CurrentSave` y en EditMode exige aislamiento incluso en `FinishSession`, una diferencia respecto del informe 128.
- **Descartado el borrado previo del destino en la publicación.** Guardado y migración escriben y releen el temporal. El respaldo se prepara en `.bak.tmp` y tanto este como el principal pasan por `CommitTempSave`. Para destino ausente usa `File.Move`. Para destino existente usa `File.Replace`. En Android fuera del editor captura `NotSupportedException` e `IOException` y prueba `libc.rename` en el mismo directorio. Si falla, propaga el error con errno. La rotación del respaldo es de mejor esfuerzo y se omite al recuperar desde él.
- **Límite de verificación.** La publicación atómica no garantiza persistencia ante pérdida de energía. No hay sincronización explícita del directorio. No se probó el enlace nativo ni se inyectaron fallos de almacenamiento. Sin defecto confirmado en el reemplazo ni cambios a SaveManager.

## 2. QA_BOTON_ATRAS y QA_GAMEPAD

- **Confirmado y corregido, doble cierre con pausa.** B ejecutaba Resume sin consumir el frame. El teléfono podía procesar la misma B después. En el orden inverso, inventario o comandas podían consumir antes que la pausa porque Panel tenía prioridad superior. `UI/PauseMenuUI.cs` consume antes de cerrar ajustes, edición o pausa y respeta un consumo previo. `UI/EscapeRouter.cs` bloquea las demás prioridades mientras la pausa está encima.
- **Confirmado y corregido, B fuera del enrutador.** `HelperIntroDialogUI` y `NPCConversationDialogueUI` usaban una disyunción directa con B que eludía el consumo. Ahora pasan Escape y B por TryConsume. El álbum solo detectaba Escape. `AlbumUI.Update` ahora también ofrece B a HandleBack, que cierra primero el detalle. **Descartado** que quede el teléfono abierto debajo en la apertura normal del álbum. `PhoneUIController.Apps.OpenAlbumUIFromPhone` llama antes a ForceClosePhone.
- **Confirmado y corregido, foco de texto.** El guardia de foco solo detectaba Escape. Con B, PhoneUIController podía navegar antes de que HUDController soltara el foco. En otros paneles el HUD soltaba el foco sin consumir. `UIInputFocusGuard` reconoce ambas entradas y el HUD deja que TryConsume procese el foco antes de cerrar.
- **Confirmado y corregido, construcción.** El HUD ejecutaba SetBuildMode(false) directamente con B aun con un mueble en mano. Reutiliza ProcessEscapeInBuildMode, que cancela la selección o traslado antes de salir.
- **Descartada salida accidental desde el restaurante por Atrás.** ProcessEscapeAndBack no llama a Quit. B en el mundo no abre pausa. En `MainMenuController.HandleBackPressed`, error, opciones, créditos y confirmación retornan antes de la salida. **Se conserva la salida explícitamente programada con una pulsación en la raíz del menú móvil**, sin confirmación adicional. Es independiente de los cierres de panel y de la pausa.

## 3. QA_AVISOS_FLOTANTES

- **Confirmado y corregido en QuestHUDTrackerUI.** OnDisable detenía la corrutina y vaciaba la cola dejando el aviso visible. Al reactivar, el siguiente aviso se encolaba sin temporizador que lo retirara. Ahora HideRewardToast también oculta el grupo.
- **Confirmado y corregido en NarrativeBubbleUI.** CreatePooledBubble desactiva la raíz y el TextMesh está en un hijo. DisplayMessage buscaba solo hijos activos antes de reactivar la raíz. La búsqueda incluye inactivos para actualizar texto y tamaño antes de mostrar la burbuja.
- **Descartados desbordamiento y caducidad durante pausa en las rutas revisadas.** HUD y misiones limitan a 8 pendientes cada uno, narrativa a 12. Descartan el pendiente más antiguo al alcanzar el límite. Los temporizadores comprueban pausa y escala temporal. ClearAll detiene las corrutinas narrativas, recicla las activas y reinicia la cola al cargar escena.

## 4. QA_ARRANQUE_ESCENAS

**Descartada persistencia de los estados señalados en el retorno normal al menú.** ServiceRecoveryPresenter oculta el panel, desactiva raycasts y suelta cliente, receta y opciones actuales. ContextualTutorialManager vacía banners y claves. WorkerSupplyMonitor detiene la rutina, oculta el overlay y limpia avisos y espera. OrderBoardService vacía pedidos y platos preparados. PauseMenuUI limpia pila, foco y enlace de estadísticas, libera pausa y restaura la escala antes de cargar. WorldClockManager excluye menú, arranque y prólogo del avance y reinicia pausa y acumulador en ReloadFromSave.

## 5. FIX_PASS140

- **Descartada reasignación prematura.** Table.MarkDirty libera las reservas y el cliente, pero Dirty y needsCleaning siguen bloqueando una nueva reserva.
- **Descartada reserva directa huérfana en estaciones activas.** WorkerController.ReleaseReservations recorre en reversa las estaciones del actor incluso sin tarea activa. CookingStation.ReleaseTask comprueba propietario y protege el compromiso de ingredientes en curso. Preparing vuelve a Idle y Cleaning vuelve a Burnt. No se cancela la cocción ya iniciada de otro actor.

## 6. QA_RECETAS_ALCANZABLES

**Descartada reconversión de ing_meat durante la entrega.** El ingrediente es comprable y de nivel 1. Su GUID aparece en cinco recetas de Resources/Recipes, las tres preparaciones de asar, cocer y freír y las elaboraciones de caldo y pino. GetFrozenDeliveryVariant consulta FreshDeliveryIngredientIDs antes de frozenVariant. ExecuteOrder y ExecuteCheckoutCart usan ese resultado para la entrega directa o por paquete. La equivalencia con ing_carne_vacuno en NotifyDeliveredIngredients es local a las notificaciones. Sin cambios en datos, fórmulas ni precios.

## Verificación

Se ampliaron GamepadEditModeTests y AvisosFlotantesEditModeTests para cubrir exclusividad de la pausa, consumo de B, reactivación del aviso de misión y escritura del texto de una burbuja inactiva.

`python Reports/Dispatch/precompila.py` terminó con código 0 tras los cambios finales.

| Destino | Errores |
| --- | ---: |
| Assembly-CSharp | 0 |
| Assembly-CSharp-Editor | 0 |
| Jugador-PC | 0 |
| Jugador-Android | 0 |

No se ejecutaron Unity, NUnit ni pruebas en dispositivo. La precompilación verifica compilación, sin validar ejecución ni orden real de los Update.
