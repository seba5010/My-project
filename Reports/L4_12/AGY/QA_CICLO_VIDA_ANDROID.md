# QA_CICLO_VIDA_ANDROID · Villa del Chef

Revisión estática de Assets/_Projet/Scripts para 02_Restaurant y 03_Prologue en Android y PC. Las rutas siguientes parten de esa carpeta.

## Correcciones

| Archivo y línea | Antes | Después |
|---|---|---|
| Save/SaveManager.cs:369,394,419,425 y Core/RuntimeLifecycle.cs:6,30 | El intervalo de 1,5 s podía repetir el guardado ante eventos separados o suprimir una segunda interrupción rápida. Quit guardaba por separado. | Foco y pausa delimitan una interrupción. El primer éxito cubre los siguientes eventos y el cierre, salvo cambios marcados. Un fallo permite reintento. Al recuperar ambos estados se admite otra interrupción. |
| UI/PauseMenuUI.cs:974 y Save/SaveManager.cs:413,1235,1283 | Guardar y salir escribía antes de Quit y este volvía a escribir. | La salida explícita comparte el control de guardado. También se reconoce un guardado exitoso del mismo frame. |
| Save/SaveManager.cs:350,364,516 y UI/PrologueController.cs:1054 | Los eventos podían capturar un estado parcial durante la hidratación o transición. | Se omiten autoguardado y guardado de ciclo durante lectura, entrada desde el prólogo, transición de tienda o restauración de clientes. Se conserva el guardado explícito previo a la transición. Si se omite un evento, se espera al siguiente evento válido. |
| Managers/AudioManager.cs:176,182,191,216 | La primera señal de regreso podía reactivar audio mientras seguía la otra causa de suspensión. | En móvil se espera a recuperar foco y salir de pausa. En PC se conserva el tratamiento de Alt+Tab. El menú sigue teniendo prioridad. |
| UI/EscapeRouter.cs:86 y UI/StoryCampaignUI.cs:92 | Si pausa procesaba Atrás primero, podía adelantarse a Misiones, Campaña o Construcción. | Se comprueba también la visibilidad de esos paneles antes de consumir Atrás. Se preserva el consumo único por frame. |

## Comportamiento conservado

- Managers/WorldClockManager.cs:99, Customers/CustomerController.cs:1772, Cooking/CookingStation.cs:210,240 y Cooking/ApplianceWorkstation.cs:75 avanzan con Time.deltaTime. Save/SaveManager.cs:385 descarta la marca al volver. No se suma el intervalo del sistema al reanudar la misma sesión. Farming/CropPlot.cs:218,350 conserva el crecimiento por UTC. La restauración tras muerte del proceso es un flujo distinto.
- Managers/MiracleManager.cs:122,477 copia datos al modelo en memoria. Core/RuntimeLifecycle.cs:59 registra el cierre global. Ninguno añade otra escritura del archivo desde ese evento.
- Phone/CustomRadioManager.cs:256,266,484,494,655 mantiene separadas las pausas de menú y aplicación, detiene la carga anterior al cambiar de pista y espera si sigue suspendida. UI/PauseMenuUI.cs:880,902 coordina el silencio. Save/SaveManager.cs:341 inicia un solo bucle de autoguardado. No se encontraron arranques de corrutinas en los callbacks de retorno.
- UI/PauseMenuUI.cs:180,191,207,979 gestiona pausa y ajustes. Salir requiere la acción explícita. UI/PrologueController.cs:209 conserva el atajo de omitir la introducción.

## Verificación

Core/Editor/QaCicloVidaAndroidEditModeTests.cs:11,38,55 contiene cuatro casos NUnit con delegados en memoria, sin crear SaveManager ni acceder a archivos de partida. Compilados, sin ejecutar el runner de Unity. Una comprobación aislada en PowerShell pasó en ambos órdenes de foco y pausa, incluyendo carga, duplicado, retorno parcial y nueva pausa. Para el compilador antiguo de PowerShell se expandió el getter de Suspended únicamente en memoria.

python Reports/Dispatch/precompila.py terminó con 0 errores en Assembly-CSharp, Assembly-CSharp-Editor, Jugador-PC y Jugador-Android.

Pendiente en dispositivo y PC por la restricción de no ejecutar Unity. Minimizar, recibir llamada y bloquear pantalla con plato cocinándose y cliente esperando. Comparar tiempo restante al volver, comprobar una escritura por interrupción sin cambios, repetir con Radio Elqui y menú pausado, comprobar Atrás con cada panel y repetir varios ciclos para detectar audio o temporizadores duplicados. No se validó el comportamiento de hardware ni la entrega de eventos por el sistema operativo.
