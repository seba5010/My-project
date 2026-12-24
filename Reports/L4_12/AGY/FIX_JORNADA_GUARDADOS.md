# FIX_JORNADA_GUARDADOS

## Cambios

- OBS-1. En CustomerManager.HandleCustomerServed los servicios satisfactorios normales incrementan el contador, llaman a MarkDirty y solicitan RequestSaveSoon("cliente_atendido"). La solicitud reinicia el temporizador de 1,5 s y vuelve a marcar dirty de forma idempotente. Se conserva SaveGame inmediato al alcanzar el umbral de invitación pendiente y al corregir por primera vez la bandera de un ayudante ya contratado. Un cliente insatisfecho no modifica el contador.
- OBS-3. WorldClockManager.LoadClockFromSave restaura el reloj y el menú en memoria. Solo llama a SyncToSave si worldClockInitialized era falso. Esa sincronización establece la bandera y marca dirty.
- OBS-2. Se conserva RestaurantOperatingManager. Al pasar de Open a Closing se persiste restaurantOpen=false. Omitirlo arriesga reabrir la admisión tras una interrupción. Al pasar a Closed pueden haber cambiado los comensales y el estado del servicio. lastPersistFrame ya evita repetir el guardado en el mismo cuadro. No se comprobó equivalencia entre ambas instantáneas.
- OBS-4 queda intacta.

## Pausa y salida

Revisión estática de SaveManager y RuntimeLifecycle. OnApplicationPause(true) pasa por SaveOnBackground y OnApplicationQuit por FinishSession. Ambos llegan a SaveLifecycleSnapshot en juego normal. Para una partida iniciada fuera de carga, SaveOnce intenta SaveGame si hay cambios pendientes, incluso con otro guardado en el mismo cuadro. No espera el temporizador. Se mantienen las exclusiones de carga y modo batch. Un cierre forzado sin aviso del sistema o un fallo de escritura no garantizan persistencia.

## Verificación

La búsqueda con rg en Core/Editor/*Tests.cs incluyó AyudanteInvitacion, SmokeDia, P0QuestClaimAndClock y PrimerDiaCompleto. Ninguna expectativa requería cambios. La prueba de medianoche ya establece currentDay igual a gameDay.

JornadaGuardadosEditModeTests.cs añade cinco casos con SaveManager en memoria y el temporizador real de RequestSaveSoon. Cubren servicios con y sin ayudante, rechazo de servicios insatisfechos, corrección única de la invitación, medianoche inicializada y migración única del reloj antiguo. El mock intercepta SaveGame sin escribir archivos.

python Reports/Dispatch/precompila.py terminó con código 0. Assembly-CSharp, Assembly-CSharp-Editor, Jugador-PC y Jugador-Android dieron 0 errores cada uno. Las pruebas EditMode se compilaron y quedaron sin ejecutar por la instrucción de no abrir Unity.
