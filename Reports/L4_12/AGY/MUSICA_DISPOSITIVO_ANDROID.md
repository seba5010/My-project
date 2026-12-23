# Música del dispositivo en Android · 23 de diciembre de 2026

## Diseño y archivos bajo Assets/_Projet

- Plugins/Android/RadioElquiMedia.androidlib contiene AndroidManifest.xml y src/main/java/cl/villadelchef/radio/RadioListener.java. El importador habilita solo Android. El servicio está protegido por BIND_NOTIFICATION_LISTENER_SERVICE y no implementa callbacks de notificaciones. Los métodos estáticos comprueban el componente autorizado mediante NotificationManager desde API 27 y la lista de componentes habilitados en API 26. Sin acceso, read devuelve null antes de consultar sesiones.
- Scripts/Phone/AndroidNowPlayingSource.cs limita JNI al jugador Android. El sondeo síncrono usa la corrutina existente cada cinco segundos. El helper llama a getActiveSessions con el componente propio y toma la primera sesión PLAYING con título válido. Devuelve JSON con título, artista opcional y estado. No controla ni captura audio.
- Scripts/Phone/DeviceNowPlayingService.cs selecciona la fuente. UnifiedMusicHub ya usa Supported para instalar el servicio. La radio conserva prioridad. Mientras está ocupada solo se comprueba el permiso si la detección está activa. La revocación retira la pista en el siguiente sondeo.
- Scripts/UI/PhoneUIController.MusicUnified.cs muestra la explicación y el botón de ajustes al activar la detección sin acceso. Solo pulsar ese botón abre ACTION_NOTIFICATION_LISTENER_SETTINGS. Desactivar la detección detiene las consultas. El permiso del sistema se revoca desde Android.
- Se conservan la afinidad, la consulta opcional a iTunes y la caché del servicio PC. R29 2b menciona musica_usuario.json, pero la implementación compartida guarda preferencias y géneros por huella en RadioElqui/musica_dispositivo.json. No se migraron datos.
- Scripts/Core/Editor/MusicaDispositivoAndroidEditModeTests.cs prueba selección y ausencia de acceso en Editor. MusicaDispositivoEditModeTests.cs incluye Android entre las plataformas compatibles.

## Verificación externa

javac con android.jar API 36 y Java 8 compiló RadioListener. Roslyn compiló el código de juego con símbolos de Editor Windows y las dos suites en un ensamblado separado. Pasaron 23 casos NUnit por invocación directa en .NET 10, incluidos seis nuevos. Hubo una advertencia CS1701 de netstandard para Newtonsoft.Json.

Los jugadores Windows y Android presentan CS0103 en Scripts/Urban/VicunaGeoCityMapManager.cs línea 225. GetRoadKindColor está dentro de UNITY_EDITOR y se llama fuera. Ambas compilaciones Roslyn pasaron usando una copia temporal en obj/DeviceMusicAndroid que dejaba ese método fuera del condicional. El original permanece intacto. No se ejecutaron Unity ni Gradle. Quedan pendientes la importación, la fusión del manifiesto, el enlace JNI y la prueba física.

## Prueba en teléfono

1. Con una build Android y preferencias nuevas, iniciar y abrir Teléfono → Radio Elqui. Verificar ambas opciones apagadas y que no se abren ajustes.
2. Activar Detectar música del equipo. Confirmar el aviso, pulsar Abrir ajustes de acceso y volver sin concederlo. No debe aparecer ninguna pista ni consulta de género. Reiniciar y comprobar que los ajustes no se abren solos.
3. Conceder acceso a Villa del Chef desde el botón. Reproducir música en una app con sesión multimedia y volver al juego. Esperar un ciclo de sondeo. Verificar título, artista, cambio de pista, pausa y reanudación. Confirmar que desaparece el aviso incluso sin canción.
4. Activar Buscar género en internet y verificar consulta, caché y afinidad con una canción conocida. Apagar la búsqueda y confirmar que se ignora el género. Probar prioridad al reproducir Radio Elqui.
5. Revocar el acceso desde Android y volver. Verificar que desaparece la pista y vuelve el aviso. Apagar la detección y comprobar que desaparecen aviso y botón.

## Riesgos

El acceso a notificaciones es amplio. Revisar la justificación, divulgación de privacidad y posible revisión de Google Play antes de publicar. La app no procesa el contenido de notificaciones. Con búsqueda activa se comparten título y artista con iTunes. Algunas capas de Android restringen los ajustes o el acceso y algunas apps omiten metadatos. Un fallo JNI puede parecer falta de permiso. Medir latencia del sondeo en teléfonos lentos. Si se habilita minificación, comprobar que se conservan el nombre de la clase y sus métodos estáticos.
