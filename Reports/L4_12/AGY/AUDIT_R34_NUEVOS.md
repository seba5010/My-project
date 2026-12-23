# AUDIT_R34_NUEVOS · 23 de diciembre de 2026

Revisé el diff de C# contra HEAD, los archivos sin seguimiento y los puntos de alta y baja en Scripts. El árbol compartido incluye trabajo acumulado, por lo que usé el conjunto de cambios disponible sin atribuir fechas individuales a cada línea. Incluí emisores existentes con suscriptores nuevos.

## Servicio completo

En ServicioCompletoEditModeTests los gestores se crean inactivos antes de Bind. Se conserva la referencia anterior antes de cualquier activación y se aísla también CustomerManager. El mostrador se activa después de enlazarlo. El cliente se configura inactivo y al activarlo se comprueba CustomerSessionId, que asigna Awake. Solo si falta se ejecutan manualmente Awake y OnEnable. Así se evita la doble alta en WorkerManager.OnWorkersChanged. Close llama a OnDisable, retira ambos contadores de GameEvents, quita la estación y restaura referencias y Random.state.

## Auditoría de eventos

Reutilicé las cuatro sobrecargas de GameEvents.SafeInvokeAction dentro del ensamblado de ejecución. El despachador recorre GetInvocationList, omite destinos Unity destruidos y captura excepciones por delegado.

| Canal | Resultado y ciclo de vida |
| --- | --- |
| UIFontHelper.OnTextScaleChanged | Corregida la invocación. AlbumUI se desuscribe en OnDisable, NarrativeBubbleUI en OnDestroy y el teléfono en DisconnectMusicHub desde ambos. |
| InGameMusicJukeboxUI.OnTrackSwitched | Corregida la invocación. Sin consumidores directos encontrados. El widget se desconecta del hub en OnDestroy. |
| DeviceNowPlayingService.Changed | Evento de instancia. Las cinco rutas pasan por NotifyChanged. El teléfono retira RefreshDeviceSong al desconectar y antes de volver a enlazar. |
| UnifiedMusicHub, CustomRadioManager y LocalMusicImportService | Eventos de instancia con despacho protegido. El hub revierte altas de radio e importación. |
| GameEvents | Compras, entregas, paquetes y OnDishAccepted ya usaban despacho seguro. TutorialManager y ChapterEventBridge retiran sus altas al destruirse. Sin altas directas encontradas para compra y retiro de paquete. |
| EconomyManager.OnCoinsSpent | Recorrido y captura individual existentes. Sin suscriptores directos de ejecución encontrados. |
| ChapterGameEvents y Core.ChapterEvents | El primero ya aísla cada llamada. Corregí los tres disparadores del segundo para que también se aíslen los oyentes detrás del puente de GameEvents. |
| RecipeExperimentService, ShiftSummaryService y PrologueController | Corregidos OnExperimentResolved, OnSummaryReady y OnStepChanged. Las bajas corresponden a QuestManager, DaySummaryUI y PrologueVisualController. |
| OrderBoardService | La caché de OnOrdersChanged se reconstruye con GetInvocationList al cambiar el delegado. Ambos eventos aíslan cada oyente. |
| EscapeRouter, Table y CustomerManager | Sin emisores multicast estáticos nuevos. Table mantiene un registro de instancias y un manejador estático de sceneUnloaded con baja previa al alta al reiniciar el registro. CustomerManager retira OnCustomerLeft y OnCustomerServed en OnDestroy. |

Los proveedores Func de pruebas son puntos de sustitución con retorno individual. No se tratan como buses de notificación. El cotejo estático de altas y bajas no simula el orden de escenas.

## Verificación

AuditR34NuevosEditModeTests incluye cuatro casos para escala, pista, entrega y dispositivo. Cada caso instala un destino destruido, un oyente que lanza y un contador posterior. Restaura el delegado anterior en finally. El host del dispositivo permanece inactivo.

Resultado de python Reports/Dispatch/precompila.py

    Assembly-CSharp: 0 errores
    Assembly-CSharp-Editor: 0 errores
    Jugador-PC: 0 errores
    Jugador-Android: 0 errores

No ejecuté Unity ni las pruebas EditMode. Queda pendiente su resultado en el pase del editor.
