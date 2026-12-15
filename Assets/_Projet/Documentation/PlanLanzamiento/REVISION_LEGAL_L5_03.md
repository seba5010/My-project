# VDC-L5-03 · Licencias y privacidad · 15 de diciembre de 2026

Revisión documental y estática de Assets/_Projet frente a Documentation/LEGAL_MANIFEST_AND_ATTRIBUTIONS.md §§2–4 y AGENTS.md R29. No constituye certificación jurídica. Antes de distribuir, documentar procedencia de audio y packs, empaquetar avisos tipográficos y comprobar tráfico de la compilación final. El manifiesto describe una experiencia offline y atribuye la obra al titular. Eso no acredita cada licencia ni cubre las consultas web opcionales.

## Inventario de audio y fuentes

Rutas relativas y primeros 16 dígitos SHA-256 para reconocer copias. Se incluyen originales declarados y material de procedencia incierta. Hay 11 efectos en Audio/SFX y 11 en Resources/SFX. Para cada archivo conservar autor, enlace original, fecha, licencia exacta y comprobante de adquisición o creación. La etiqueta royalty-free no identifica una licencia concreta. Solicitar contrato de la música de fondo con alcance por plataforma, territorio y plazo.

|Archivo|SHA-256 parcial|Estado|
|---|---|---|
|Art/UI/Fonts/Fredoka-Bold.ttf|2ba02e68b152868a|Conocida por familia, OFL 1.1. Aviso incrustado|
|Art/UI/Fonts/Outfit-Bold.ttf|fc7287273e669297|Conocida por familia, OFL 1.1. Aviso incrustado|
|Audio/Music/cozy_restaurant_bgm.wav|f186e29891e00d17|Exclusiva declarada, respaldo pendiente|
|Audio/SFX/button_click.wav|cba09fd3bb7df285|Desconocida. Declaración CC0 / royalty-free por nombre|
|Audio/SFX/coin_clink.wav|6ce881cfb1eb8512|Desconocida. Declaración CC0 / royalty-free por nombre|
|Audio/SFX/cooking_sizzle.wav|b269da58dec40d85|Desconocida. Declaración CC0 / royalty-free por nombre|
|Audio/SFX/crop_harvest.wav|ec784d7993f005ca|Desconocida. Declaración CC0 / royalty-free por nombre|
|Audio/SFX/dish_ready.wav|1c06407774bc11ee|Desconocida. Declaración CC0 / royalty-free por nombre|
|Audio/SFX/door_close.wav|4822ed3f0e720700|Desconocida. Declaración CC0 / royalty-free por nombre|
|Audio/SFX/door_open.wav|eca6d6c1ef93c649|Desconocida. Declaración CC0 / royalty-free por nombre|
|Audio/SFX/level_up.wav|6f2ddbfdf3890c0d|Desconocida. Declaración CC0 / royalty-free por nombre|
|Audio/SFX/microwave_hum.wav|672a418af579c69e|Desconocida. Declaración CC0 / royalty-free por nombre|
|Audio/SFX/oven_flame.wav|1b68aa313fc0ac39|Desconocida. Declaración CC0 / royalty-free por nombre|
|Audio/SFX/touch_pop.wav|c6528a3bc68c0531|Desconocida. Declaración CC0 / royalty-free por nombre|
|Resources/Fonts/Fredoka-Bold.ttf|2ba02e68b152868a|Conocida por familia, OFL 1.1. Aviso incrustado|
|Resources/Fonts/Outfit-Bold.ttf|fc7287273e669297|Conocida por familia, OFL 1.1. Aviso incrustado|
|Resources/SFX/button_click.wav|cba09fd3bb7df285|Desconocida. Declaración CC0 / royalty-free por nombre|
|Resources/SFX/coin_clink.wav|6ce881cfb1eb8512|Desconocida. Declaración CC0 / royalty-free por nombre|
|Resources/SFX/cooking_sizzle.wav|b269da58dec40d85|Desconocida. Declaración CC0 / royalty-free por nombre|
|Resources/SFX/crop_harvest.wav|ec784d7993f005ca|Desconocida. Declaración CC0 / royalty-free por nombre|
|Resources/SFX/dish_ready.wav|1c06407774bc11ee|Desconocida. Declaración CC0 / royalty-free por nombre|
|Resources/SFX/door_close.wav|4822ed3f0e720700|Desconocida. Declaración CC0 / royalty-free por nombre|
|Resources/SFX/door_open.wav|eca6d6c1ef93c649|Desconocida. Declaración CC0 / royalty-free por nombre|
|Resources/SFX/level_up.wav|6f2ddbfdf3890c0d|Desconocida. Declaración CC0 / royalty-free por nombre|
|Resources/SFX/microwave_hum.wav|672a418af579c69e|Desconocida. Declaración CC0 / royalty-free por nombre|
|Resources/SFX/oven_flame.wav|1b68aa313fc0ac39|Desconocida. Declaración CC0 / royalty-free por nombre|
|Resources/SFX/touch_pop.wav|c6528a3bc68c0531|Desconocida. Declaración CC0 / royalty-free por nombre|

Las familias [Fredoka](https://raw.githubusercontent.com/google/fonts/main/ofl/fredoka/OFL.txt) y [Outfit](https://raw.githubusercontent.com/google/fonts/main/ofl/outfit/OFL.txt) publican SIL OFL 1.1. Incluir los avisos de copyright y licencia con las copias distribuidas. Verificar versión y posibles modificaciones de los binarios locales.

## Arte de terceros o procedencia por confirmar

|Ruta bajo Art|Estado y acción|
|---|---|
|Furniture/Library_RoguelikeIndoors|Conocida. License.txt identifica Roguelike Indoor pack de Kenney Vleugels, [CC0](https://creativecommons.org/publicdomain/zero/1.0/). Crédito voluntario Kenney. Alcance limitado al pack.|
|Kitchen/BasicPack|Desconocida. Identificar proveedor, versión, recibo y permiso de distribución integrada.|
|Food/Library_FoodPack|Desconocida. Rastrear derivados en Food/InUse. La aprobación estética de lotes no acredita derechos.|
|_Unused_Library/Food_Library, Fruits_Library e Icons_Library|Desconocida. Verificar dependencias de compilación incluso si la carpeta dice que están sin uso.|

Las carpetas sugieren procedencia. No se atribuyen autores por semejanza visual. Para personajes, fachadas, marcas y demás arte declarado propio, conservar fuentes y permisos de colaboradores. Falta contrastar el inventario con el contenido efectivo del paquete.

## Radio Elqui

Scripts/Phone/MusicProviders, CustomRadioManager, RadioElquiFederatedProviders y UnifiedMusicHub muestran las siguientes rutas. No se efectuaron consultas con datos del jugador.

- Audius usa api.audius.co/v1/tracks/search y tracks/{id}/stream. Revisar [condiciones técnicas del proveedor](https://docs.audius.org/) y autorización comercial antes de habilitarlo. No inferir permiso de redistribución de un resultado reproducible.
- ccMixter usa ccmixter.org/api/query con lic=by. Openverse usa api.openverse.org/v1/audio con license=cc0,by y validación IsAllowedOpenLicense. Confirmar en la fuente la licencia y versión de cada pista. Rechazar resultados incompatibles o ambiguos. Mostrar autor, título, origen, licencia enlazada y modificaciones según corresponda a la versión, por ejemplo [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Probar créditos tanto en reproducción como en cola.
- R29 admite MP3, WAV y OGG personales. Mantener Radio Elqui como única interfaz, sin Spotify, YouTube Music, contraseñas, tokens del jugador ni extracción protegida. El importador emplea Unquote para título y artista. Probar comillas internas.
- Biblioteca, cola e historial deben quedar en RadioElqui/musica_usuario.json bajo persistentDataPath. UnifiedMusicHub escribe temporal y usa Move o Replace. La alternativa File.Copy con sobrescritura no garantiza atomicidad. Simular interrupción y recuperación. Comprobar que las rutas personales no salgan en consultas o diagnósticos.

## Borrador de política de privacidad

**Responsable**. Villa del Chef es ofrecido por [nombre legal, domicilio y correo]. Vigencia desde [fecha]. Puedes escribirnos para consultar el tratamiento de tus datos o solicitar acceso, corrección o eliminación.

**En tu dispositivo**. Guardamos el avance y las preferencias para reanudar el juego. Radio Elqui conserva por separado tu biblioteca, cola e historial y puede guardar rutas de archivos personales para volver a reproducirlos. Estos datos locales permanecen hasta que se eliminen o se borren los datos de la aplicación. Borrar los datos puede eliminar también la partida. Las copias del sistema operativo pueden conservarse por separado.

**Al usar música en línea**. Las búsquedas pueden enviar el texto consultado a Audius, ccMixter y Openverse. Al reproducir una pista, el proveedor o el servidor que aloja el audio puede recibir el identificador solicitado, tu dirección IP y datos técnicos de conexión. Estos servicios aplican sus propias políticas de conservación y pueden operar desde otros países. Evita incluir datos personales en las búsquedas. Puedes prescindir de las funciones en línea y usar música local. Radio Elqui no requiere que entregues contraseñas de servicios musicales.

## Antes de publicar el aviso

Completar identidad y contacto, enlaces y plazos de terceros, bases jurídicas y derechos por mercado. Verificar permisos, SDK, telemetría, tráfico al iniciar sin abrir la radio, eliminación, menores y declaraciones de tienda. No reproducir garantías generales de cumplimiento del manifiesto hasta completar esas pruebas.
