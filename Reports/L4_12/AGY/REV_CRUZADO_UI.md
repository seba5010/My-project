# REV_CRUZADO_UI — Villa del Chef, 23 de diciembre de 2026

Revisión estática de git diff y código actual según AGENTS.md §4.6.1 y R28. Informes consultados en AGY — QA_MENU_OPCIONES, FIX_PASS101_A, FIX_BOTONES_TACTILES y QA_CIERRE_DIA. No ejecuté Unity. Las medidas son unidades locales de RectTransform antes del escalado.

## Correcciones

- ExpansionUI registra el panel abierto para EscapeRouter. Antes, si PauseMenuUI actualizaba primero, podía consumir ESC sobre la expansión. Al cerrar se libera la referencia y el router mantiene consumido ese frame.
- KitchenEquipmentView ahora recibe ESC/Atrás en la hoja creada en ejecución. El router reserva la entrada mientras está visible. Tanto la X como Atrás desactivan la hoja antes de destruirla. La X sigue última y hay 7 unidades entre el título y su borde.
- PauseMenuUI comprueba la visibilidad efectiva de la cocina. CropSelectionUI y DaySummaryUI también comprueban activeInHierarchy. Con activeSelf un hijo de un Canvas desactivado podía seguir bloqueando la pausa.
- MainMenuController usa TryConsume en vez de leer directamente la pulsación. Respeta una entrada ya consumida y conserva el orden de cierre y la salida móvil.
- CraftingUI desplaza el temporizador 15 unidades a la izquierda. En una tarjeta de 520, el tiempo terminaba en 435 y Elaborar empezaba en 425,5. Ahora quedan 5,5 de separación y se mantienen los 85 × 48 del botón.

## Otras verificaciones

- CropSelectionUI deja 4 unidades entre coste y Sembrar. DaySummaryUI desactiva el fondo de cierre y vuelve a subir la X al refrescar. En CraftingUI y ExpansionUI los cambios de contenido revisados no añaden hermanos sobre la X. OrderBoardInitializer mantiene la X en la cabecera y OrderBoardUI la vuelve a subir al poblar. La columna de Ver mesa usa layout vertical. Falta comprobar el ajuste de las métricas reales de la fuente en dispositivo.
- PauseMenuUI llama a SetMenuPaused, MenuPaused y PauseMusic/PauseSFX. ReleasePause invierte las banderas y llama a ResumeMusic/ResumeSFX. La radio conserva su pausa independiente de segundo plano. No detecté una regresión de audio por lectura del flujo. No hubo escucha ni prueba física en Android.

## Hallazgos en archivos reservados

Usé AUDIT_CARGAS_RUNTIME.md para excluir estos tres archivos. Al terminar apareció FIX_CARGAS_RUNTIME.md y confirmé la intervención en CookStationUI y la revisión sin cambios de KitchenStationView. Mantuve la exclusión de los archivos de la auditoría solicitada por el dueño.

- CookStationUI, composición de escritorio. El área Chef cubre Y 559–607 y coincide con CookDuration en Y 559–569 y X 522,5–580. Ambas áreas de actor invaden ActorSelection desde Y 598,5 hasta 607. La franja de recetas empieza en 615 y puede cubrir el extremo inferior del texto. Las áreas no se cruzan entre ellas ni alcanzan Comenzar.
- KitchenStationView, plato listo o estropeado. Las áreas Chef y Ayudante empiezan en Y 166,5 y ActiveStepLabel termina en 183. TaskState se oculta en esos estados. En ambos archivos los textos de KitchenReferenceLayout no reciben raycasts, pero un toque sobre la parte coincidente puede seleccionar un actor. No comprobé oclusión de glifos en pantalla.
- AlbumUI se abre después de cerrar el teléfono. Show sube la X y los detalles y confirmaciones se muestran como modales separados. No encontré manejo propio de ESC ni registro del álbum en la lista de modales de UIInputFocusGuard. Hay riesgo de abrir pausa sobre el álbum. Conviene probar primero detalle, luego álbum y finalmente pausa.

## Validación

RevCruzadoUiEditModeTests.cs añade cuatro casos para prioridad de expansión y consumo por frame, hoja de cocina y X, cultivos bajo padre oculto y separación de tiempo y Elaborar. Se construye el estado explícitamente. La tarjeta privada se crea por reflexión. Las pruebas compilaron y no se ejecutaron.

Resultado de python Reports/Dispatch/precompila.py

    Assembly-CSharp: 0 errores
    Assembly-CSharp-Editor: 0 errores
    Jugador-PC: 0 errores
    Jugador-Android: 0 errores

