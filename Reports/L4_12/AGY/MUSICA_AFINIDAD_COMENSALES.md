# Radio Elqui y afinidad de comensales

Referencias relativas a `Assets/_Projet/Scripts/` durante la revisión del 23 de diciembre de 2026.

## Recorrido previo

- `Phone/CustomRadioManager.cs` carga el audio. `Narrative/CustomRadioManager.cs` gestiona narrativa y titulares. El reproductor del teléfono usa el primero. `Phone/RadioElquiFederatedProviders.cs` valida medios y licencias. Se conservaron esos filtros.
- `UI/PhoneUIController.MusicUnified.cs:62,183-194` ya actualizaba título, artista y género. La biblioteca y la búsqueda creaban pistas locales por separado sin etiquetas. Audius traía género, ccMixter y Openverse mostraban etiquetas genéricas.
- `Save/CharacterAffinityService.cs:228-232` compara gustos entre personajes. La escucha individual usa `Economy/MusicTasteTipPolicy.cs:65` con prioridad CharacterSO, perfil V8, CustomerSO y arquetipo. Ya se acumulaban segundos por visita y se pagaba una propina en `Customers/CustomerController.cs:1945`.
- La reacción dependía de la interfaz secundaria, recorría los clientes activos, comparaba texto literal y recuperaba 15 % de paciencia al cambiar de pista. La normalización también permitía coincidencias entre dos etiquetas arbitrarias iguales.

## Cambios

- `Phone/MusicProviders/LocalTrackMetadata.cs:12,41,85,124,150` lee ID3v2.3/2.4 (TIT2, TPE1, TCON, códigos como (13)) y el segundo paquete Ogg Vorbis. Lee hasta 256 KiB. Si faltan datos usa el patrón `Artista - Título`, la carpeta o segmentos delimitados del nombre como `[Jazz]`. Si existe un género explícito desconocido prevalece Desconocido.
- `Phone/CustomRadioManager.cs:52,333,626` comprueba audibilidad, descubre un nivel de subcarpetas con género reconocido y mantiene la notificación de arranque real. `Phone/MusicProviders/LocalMusicProvider.cs:41,51` comparte la construcción de pistas con `Phone/UnifiedMusicHub.cs:474,549`. La búsqueda conserva el nombre de archivo y usa también los metadatos. Al reproducir se releen los archivos de colas anteriores.
- En `Phone/MusicProviders/`, `AudiusProvider.cs:115` usa genre, `CcMixterProvider.cs:116,182` usa upload_tags y `OpenverseProvider.cs:155` usa tags[].name. Se siguen aplicando las restricciones de R29. Referencias consultadas para [upload_tags](https://github.com/WordPress/openverse/issues/1770) y [códigos de género](https://raw.githubusercontent.com/quodlibet/mutagen/master/mutagen/_constants.py).
- `Economy/MusicTasteTipPolicy.cs:25,46,135,165,178` incorpora el multiplicador 0,95, la comprobación de audio, la lista cerrada de géneros y sinónimos. Hip hop conserva el identificador urbano de los perfiles existentes. El género desconocido no suma escucha.
- `Phone/UnifiedMusicHub.cs:91,221` incrementa un contador al arrancar el audio. `Customers/CustomerController.cs:362,429,462,1208,1277,1339,2165` usa la comprobación de escucha ya existente, con coincidencia en caché. Reacciona una vez por reproducción, también al sentarse tarde. Usa el texto flotante de personalidad y reduce el desgaste de paciencia un 5 % mientras escucha, incluso tras los ocho segundos. Reinicia el estado por visita. `UI/Music/InGameMusicJukeboxUI.cs:163` conserva el evento y deja de lanzar una segunda búsqueda de clientes.
- Sin persistencia adicional. El hub conserva su escritura en `Application.persistentDataPath/RadioElqui/musica_usuario.json` (`Phone/UnifiedMusicHub.cs:120,360`). Sin cambios en SaveData, precios, escenas ni arte.

## Verificación

Compilación independiente con Roslyn y referencias del proyecto, con salidas en `Temp/MusicaAfinidad`. Pasaron por invocación directa con .NET los 12 casos de `Core/Editor/MusicaAfinidadEditModeTests.cs:15,40,65,80,88` y seis casos puros de MusicTasteTipPolicyEditModeTests. No se inició Unity ni se probó la reproducción real.

1. Ejecutar ambas clases en EditMode. En el restaurante abrir Teléfono → Radio Elqui. Probar un MP3 con TCON (13), un Ogg con GENRE=Cueca y un WAV en `Application.persistentDataPath/RadioLocal/Jazz/`. Reescanear y buscar también por artista. Verificar pop, folclore y jazz junto al título y artista.
2. Probar Audius, ccMixter CC BY y Openverse CC0/CC BY con y sin etiquetas reconocibles. Verificar Desconocido cuando corresponda.
3. Con un comensal afín y otro sin afinidad, cerrar el teléfono y comprobar el texto flotante solo en el afín. Cambiar a otra pista del mismo género y sentar a otro afín durante su reproducción. Debe reaccionar una vez por pista y visita.
4. En espera de comida comparar desgaste bajo iguales condiciones. Con afinidad debe ser el 95 % del habitual. Silenciar, pausar, cargar otra pista o pasar a género desconocido detiene el beneficio y la acumulación. Reanudar no debe repetir la reacción ni restaurar paciencia.
5. En visitas distintas probar menos de 8 s y al menos 8 s acumulados. Con satisfacción superior al 50 % y escucha suficiente se conserva la propina musical del 5 %, máximo 1.500 CLP por comensal. Un cambio posterior de género conserva los segundos ya ganados.

## Pendientes y límites

- Preferencia opcional de llegadas en `Managers/CustomerManager.cs:763`, dentro de SelectCustomerType, antes de `weights.Add(w)` en la línea 812. Archivo reservado al otro agente.
- Validar en Unity el comportamiento visual, audio y respuestas en vivo de los proveedores. Las colas remotas antiguas sin etiquetas requieren volver a buscar la pista.
- WAV usa nombre y carpeta. No se interpretan RIFF INFO, ID3v2.2, frames comprimidos o cifrados ni etiquetas fuera del límite de lectura. No se analiza la señal de audio. Las bibliotecas muy grandes pueden requerir medir el coste del escaneo síncrono.
