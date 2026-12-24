# REV_TACTIL_AUDIO

Revisión estática de FIX_TACTIL.md y QA_AUDIO_PAUSA.md mediante git diff de los seis scripts solicitados, lectura de los consumidores y comprobación de referencias en las dos escenas. Los veredictos se refieren a regresiones de estos cambios. No se ejecutó Unity.

| Punto | Veredicto | Evidencia |
|---|---|---|
| Interacción en tutorial sin panel | Descartado | HandleTap y TryInteractWithNearby consultan las mismas condiciones de UIInputFocusGuard. Ninguna depende de la etapa del tutorial. Un campo de texto activo, un modal o el frame de cierre de cocina sí bloquean intencionalmente. |
| Teléfono cerrado y phoneTab visible | Descartado | BlocksWorldInput devuelve opened. La pestaña no activa el bloqueo global. Un gesto iniciado sobre la UI sigue reservado a la UI. |
| Joystick y acciones al recuperar foco | Descartado | PlayerController y MobileTouchControlsUI limpian la dirección táctil solo al perder foco o entrar en pausa. No modifican teclado ni mando. Se mantiene la ocultación en PC. |
| Ratón tras interrupción | Bug confirmado y corregido | ResetInputOnFocusLoss quitaba mouseStartedOnUI, isDragging y mousePressConsumed. Una suelta posterior sobre el mundo podía llegar a HandleTap sin nueva pulsación, incluso tras arrastrar desde UI. Se conserva el consumo hasta el siguiente botón izquierdo abajo. Ambos sistemas de entrada lo liberan al comenzar un clic nuevo. |
| Rueda siempre bloqueada en PC | Descartado | Update llama a HandleMouseWheelZoom. IsCameraInputBlocked refleja la guardia común y no depende de la plataforma. Se respeta el puntero sobre UI. |
| Desarme y destrucción de fuentes activas | Bug confirmado y corregido | Se comparaba cada referencia solo con su campo homólogo. Si musicSource del duplicado era sfxSource del activo, se detenía y perdía el clip. CanCleanSource contrasta los tres campos también en la limpieza de pitchedSfxSource. Si el objeto duplicado contiene una fuente activa, se destruye solo el componente duplicado. Es un caso de referencias compartidas, sin evidencia de ese cruce en las dos escenas revisadas. |
| Música de 03_Prologue a 02_Restaurant | Descartado | Ambas escenas serializan la pista 395270520828db64796c9df053a306b0. El prólogo crea sus fuentes en Awake y el restaurante referencia 440776251 y 440776250 locales. El duplicado conserva la pista coincidente del gestor persistente. |
| PauseGameBGM de la radio | Descartado | ExistingInstance permite pausar la música existente sin crear un gestor. ResumeGameBGM conserva la condición pausedBgmByRadio y espera el fin de ambas pausas. |
| SFX de servicio después de reanudar | Descartado | PlaybackPaused combina MenuPaused y backgroundSuspended. PauseMenuUI libera MenuPaused antes de ResumeSFX. El regreso de la aplicación libera backgroundSuspended. PlayServiceSfx vuelve a resolver nuevos eventos cuando ambas causas cesan. |

## Verificación

RevTactilAudioEditModeTests.cs añade seis casos para foco y pausa, guardias con pestaña visible, ambas fases de limpieza con referencias cruzadas y reactivación de búsquedas de SFX. Utilizan KitchenTestSaveManager como mock y EditModeStaticScope. No invocan Awake ni Start ni requieren salida de audio. Comprueban estado y referencias, sin medir reproducción audible, eventos físicos de rueda o carga real de escenas.

python Reports/Dispatch/precompila.py terminó con código 0. Assembly-CSharp, Assembly-CSharp-Editor, Jugador-PC y Jugador-Android dieron 0 errores cada uno. git diff --check sin errores en los dos scripts modificados. Pruebas EditMode compiladas, pendientes de ejecución por la prohibición de abrir Unity.

Se mantuvieron R28, R32, R36 y R29. Sin cambios en SpotifyRemoteBridge.cs, arte, escenas, SaveData.cs ni fórmulas.
