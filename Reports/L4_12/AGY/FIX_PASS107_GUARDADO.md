# FIX_PASS107_GUARDADO

Leí los mensajes y trazas de `Reports/L4_12/pass107/editmode.xml` con Python ElementTree. Las líneas corresponden a la pasada 107. La última columna describe el resultado esperado tras el cambio. No ejecuté Unity ni repetí EditMode.

| Prueba y línea | Antes y causa | Después |
|---|---|---|
| SaveManager_FailedBackgroundSave_AllowsRetryOnQuit, 125 y 276 | La reflexión sobre la subclase omitía OnApplicationPause privado. Crear la partida también consumía un intento y dejaba un archivo. | El helper busca en las bases y la prueba inicia los datos en memoria. El primer intento falla sin archivo y el cierre reintenta con 777 monedas. |
| SaveManager_PauseTwiceWithChangesBetween_PersistsBoth, 97 | Producción confundía la escritura inicial de 250000 con la pausa del mismo fotograma. | Se compara el contenido y se esperan 100 y luego 250 monedas. |
| SaveManager_SaveBeforeQuit_PreventsDuplicateWriteOnFinishSession, 155 y 276 | La reflexión omitía FinishSession privado y el contador incluía la creación inicial. | Con datos iniciales en memoria, SaveBeforeQuit y FinishSession deben sumar una escritura. |
| FinishSession_PcPathSaves, 205 | El cierre de PC conservaba 250000 por la misma deduplicación. | Se espera 654 en la ruta temporal. |
| FocusLost_PersistsStartedGame, 82 | La pérdida de foco conservaba 250000 al cambiar directamente CurrentSave. | Se espera 4321 sin exigir MarkDirty. |
| PauseStarted_PersistsStartedGame, 131 | La pausa conservaba 250000 por el mismo motivo. | Se espera 555 en disco. |
| SalirDelJuego_GuardaAntes, 345 | La prueba simulaba una partida sin iniciar y batchmode inhibía el guardado. | Inicia la partida, permite el guardado temporal durante QuitGame, restaura la bandera y verifica el campo coins igual a 999. |
| ReservedDish_CannotBeTakenByAnotherActor, 106 | La prueba marcaba el plato reservado sin asociarlo al actor. Ambos recibían null. | Asigna servingReservedDish al dueño y mantiene los controles de rechazo al tercero. |
| DaySummaryUI_NarrowWidth_ElevatesPanelAboveBottomControls, 316 | El padre medía 1662,7688 en vez de 800. El montaje dependía del lienzo del editor. La causa exacta requiere Unity. | La prueba fija el modo de pantalla, anclas y un Canvas anidado en el área de 800 × 1200. Conserva las exigencias de ancho 800 y elevación mínima 110. |

## Alcance y comprobación

En producción, `SaveManager.cs` conserva el JSON de la última escritura exitosa. `RuntimeLifecycle.cs` consulta la coincidencia solo al detectar un posible duplicado y descarta la confirmación anterior antes de reintentar. Esto mantiene una copia del JSON en memoria y añade una serialización por posible duplicado. Los cambios externos a CurrentSave aún requieren MarkDirty para forzar la sincronización.

Actualicé las pruebas de RevGuardadoCodex, QaMenuOpciones, DeliveryCounterServingSafety y FixPantallasNuevas. Añadí FocusPauseQuit_OnlyRewritesAfterDirectChange para comprobar una escritura al perder foco y pausar, y otra al salir tras cambiar el saldo. Las pruebas de guardado usan rutas temporales por caso. SaveManagerLifecycleEditModeTests conserva sus aserciones originales.

`python Reports/Dispatch/precompila.py` terminó con código 0 y cero errores en Assembly-CSharp, Assembly-CSharp-Editor, Jugador-PC y Jugador-Android.
