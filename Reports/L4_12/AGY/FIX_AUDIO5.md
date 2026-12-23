# Villa del Chef · Revisión de audio 5

22 de diciembre de 2026 · Revisión de código contra `REV_AUDIO.md` y R29.

## Resultado

Se confirmaron cuatro defectos y una omisión defensiva. El tercer hallazgo describe un riesgo de reanudación cuya manifestación audible depende de Unity. La revisión se hizo sin ejecutar el motor.

| Hallazgo | Evidencia y corrección |
| --- | --- |
| 1. Música sobre Radio Elqui | `PauseMenuUI.ReleasePause` pedía reanudar la música antes de liberar la radio. Ahora libera primero la radio. En `AudioManager`, el inicio y la reanudación de música consultan `MusicBlocked`. La radio mantiene la prioridad durante la carga, la pista iniciada y la pausa manual, incluso si `isPlaying` devuelve falso. |
| 2. Volumen y silencio de Efectos | La fuente auxiliar solo copiaba el volumen al lanzar un sonido. `SyncPitchedSFX` copia volumen y mute al lanzar y al cambiar Efectos, incluido el valor cero. `LateUpdate` refleja también los cambios directos de mute durante el sonido. |
| 3. Regreso con menú abierto | La rama de regreso liberaba el listener y omitía la fuente con tono variable. El listener queda pausado mientras haya menú o suspensión. Las dos fuentes usan `PauseSFX` y `ResumeSFX`. En `Phone/CustomRadioManager` la primera pausa conserva la intención de reanudar y solo la última salida la consume. Funciona también al cerrar el menú antes de volver al primer plano. |
| 4. Estado residual | `AudioManager.OnDestroy` solo desvinculaba la instancia. Ahora el propietario limpia las dos banderas, el listener y la pausa externa de la radio. Destruir un duplicado conserva la pausa vigente. |
| 5. Tono del toque | `WorldObjectJuice.PlayPopSound` cambiaba y restauraba el tono de la fuente principal. Ahora usa `PlayTouchPop` y la sobrecarga de `PlaySFX` con tono. Conserva el volumen 0,45 y el rango 0,94–1,08. La búsqueda alternativa del clip en Editor quedó en `AudioManager.AutoResolveClips`. |

`Restaurant/DoorController.cs` se revisó y se dejó intacto. `OpenDoor` y `CloseDoor` ya delegaban en `PlayDoorOpen` y `PlayDoorClose` con tono variable. Ambos reciben los cambios del canal de Efectos. Se preservaron las fuentes y la persistencia de Radio Elqui, el guardado del juego y las fórmulas.

## Validación

Roslyn mediante `dotnet` y `csc.dll` del SDK 10.0.401. Se tomaron los archivos de respuesta de Bee de `1900b0aE.dag`, se incluyeron los scripts actuales aún ausentes de esas listas y se redirigieron los resultados a `Temp/Audio5/`. Editor compiló contra la referencia recién generada del ensamblado principal.

| Ensamblado | Fuentes | Errores | Advertencias |
| --- | ---: | ---: | ---: |
| Assembly-CSharp | 386 | 0 | 8 |
| Assembly-CSharp-Editor | 332 | 0 | 0 |

Las ocho advertencias corresponden a archivos fuera de la intervención. Los archivos de respuesta, DLL y registros de compilación quedaron en `Temp/Audio5/`.

`Assets/_Projet/Scripts/Core/Editor/AudioRevisionEditModeTests.cs` aporta nueve casos. Cubren pista activa y pausa manual, los dos órdenes de liberación de pausas, cancelación de descarga, destrucción del propietario frente a un duplicado, toque, apertura y cierre de puertas. Las pruebas usan estados y propiedades, un gestor de guardado de prueba y un clip silencioso en memoria. No necesitan avance de reproducción ni salida audible.

**Límite de validación.** Las pruebas se compilaron y quedaron sin ejecutar por la instrucción de no abrir Unity. Queda sin comprobar en dispositivo la mezcla audible y la continuidad temporal de las pistas.
