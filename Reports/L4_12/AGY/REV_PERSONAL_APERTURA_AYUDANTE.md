# REV_PERSONAL_APERTURA_AYUDANTE

Revisión cruzada del 24 de diciembre de 2026. Los dictámenes se basan en código, datos serializados y compilación. Por instrucción del dueño no se ejecutó Unity, ni EditMode ni PlayMode.

## Alcance del diff

Contrasté QA_PANEL_PERSONAL, QA_APERTURA_DIA y QA_CONTRATAR_AYUDANTE con git diff de StaffMenuUI, PhoneUIController, WorldClockManager, SaveManager, WorkerManager y HelperIntroDialogUI. También revisé el diff de RestaurantOperatingManager y CustomerManager. El watchdog TickClosing y el guardado diferido por cliente (RequestSaveSoon con cliente_atendido y TickSaveSoon) son trabajo previo de Codex. Quedaron intactos. Separé también los cambios de respaldos, audio, navegación de mensajes, catálogo y scroll de selección.

## Hallazgos

| Riesgo | Dictamen | Evidencia |
|---|---|---|
| Teléfono deshabilitado mientras está abierto | **Confirmado y corregido** | PhoneUIController.OnDisable ocultaba la sombra pero dejaba opened y el registro de Atrás. Instance incluye objetos inactivos. Esto bloqueaba PERSONAL y la prioridad de pausa incluso sin teléfono visible. En la línea 305 se llama a ForceClosePhone si estaba abierto. Es la única modificación de producción de esta revisión. |
| PERSONAL bloqueado tras cierre normal | **Descartado** | TogglePhone al cerrar y ForceClosePhone limpian opened y el registro. PhoneUIController.Apps fuerza el cierre antes de abrir PERSONAL. TogglePhone y OpenToView cierran PERSONAL al abrir el teléfono. |
| Fondo que intercepta clics o textos recortados en PERSONAL | **Descartado por inspección** | Close desactiva raíz y fondo, también desde OnDisable. El estado dispone de 310 × 72 con ajuste de líneas y desbordamiento vertical. Nombre y botones tienen ajuste de fuente. Falta verificación visual a distintas escalas. |
| ESC deja de abrir pausa con paneles cerrados | **Descartado** | Salvo el caso corregido, UIInputFocusGuard deja de bloquear al ocultar PERSONAL y cerrar el teléfono. PauseMenuUI consulta TryConsume con prioridad Pause. El consumo del cierre solo dura ese frame. La pila HandleBackPress no es el mecanismo que consulta PauseMenuUI. |
| Reloj detenido en 02_Restaurant o tras cerrar teléfono | **Descartado** | ShouldTickClock excluye 00_Boot, 01_MainMenu y 03_Prologue. En restaurante Update acumula deltaTime con velocidad positiva, sin pausa y con timeScale positivo. El teléfono no cambia esos controles. |
| Hora heredada al crear o cargar partida | **Descartado** | CreateDefaultSave recarga el reloj existente antes de guardar. Start y OnLoadGame sincronizan desde CurrentSave, reinician el acumulador y respetan medianoche inicializada. |
| Doble llamada de liberación | **Confirmado** | TickClosing libera antes de solicitar o forzar salidas. El evento Closed vuelve a recorrer los trabajadores. |
| Doble devolución o liberación de la misma reserva | **Descartado** | WorkerController.ReleaseReservations invalida la tarea antes de detenerla y borra las referencias a plato, pedido y mesa. Una segunda pasada no conserva la reserva anterior. Omitir la limpieza final dejaría sin cubrir reservas nuevas. |
| Uniformes válidos rechazados | **Descartado** | CharacterSO empareja rnchef con ChefBlack y rbchef con ChefWhite. Los 33 assets de Resources/Characters con selectableAsHelper activo tienen referencias no nulas de preview y animator para ambos colores. |
| Rechazo por mayúsculas o tildes | **Descartado** | OrdinalIgnoreCase excluye el ID del jugador incluso con diferencias de caja. Conserva los acentos. Los IDs reales sofia y tomas no tienen tilde, están deshabilitados como ayudantes y carecen de ambos uniformes. Las pruebas usan copias en memoria de Alex con IDs acentuados. |
| ShowIfAvailable impide la primera invitación | **Descartado** | 02_Restaurant fija el umbral en 3. HandleCustomerServed no marca la introducción antes de invitar si no hay contratado. Con indicadores limpios se abre la instancia oculta o se crea el modal. Si ya está visible, la segunda llamada conserva la selección. |

## Verificación

RevPersonalAperturaEditModeTests.cs contiene ocho casos con SaveManager en memoria, sin invocar Awake ni Start. Cubren cierre y desactivación del teléfono, prioridad de pausa, fondo de PERSONAL, medianoche y avance, reasignación del plato, ambos uniformes con IDs acentuados e invitación repetida. Simulan las transiciones sin cargar la escena de restaurante.

python Reports/Dispatch/precompila.py terminó con código 0. Assembly-CSharp, Assembly-CSharp-Editor, Jugador-PC y Jugador-Android dieron 0 errores cada uno. El error histórico de QuarantineInvalidBackup ya no se reproduce. git diff --check sobre PhoneUIController.cs no detectó errores de espacios.
