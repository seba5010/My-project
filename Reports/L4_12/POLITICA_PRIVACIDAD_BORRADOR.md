# Borrador de Política de Privacidad — Villa del Chef

> **Estado:** Borrador basado exclusivamente en la inspección del código fuente actual del proyecto Unity (`com.seba5010.villadelchef`).  
> **Nota para el titular:** Completa o reemplaza todos los campos marcados entre `[CORCHETES]` antes de publicar esta política en Google Play Console y en una URL pública. Revisa también la sección final de decisiones pendientes antes del lanzamiento.

---

## Versión en Español

### Política de Privacidad de Villa del Chef

**Última actualización:** `[FECHA DE PUBLICACIÓN, ej. DD/MM/AAAA]`

Esta Política de Privacidad describe cómo la aplicación móvil **Villa del Chef** (en adelante, "el Juego"), desarrollada por `[NOMBRE DEL RESPONSABLE / ESTUDIO, ej. Seba5010 / Nombre Legal]`, trata la información cuando utilizas el Juego en tu dispositivo Android o PC.

#### 1. Responsable y contacto
- **Responsable:** `[NOMBRE COMPLETO O RAZÓN SOCIAL DEL RESPONSABLE]`
- **País / Jurisdicción:** `[PAÍS / CIUDAD, ej. Chile]`
- **Correo de contacto para privacidad:** `[CORREO_DE_CONTACTO@DOMINIO.COM]`
- **Sitio web (opcional):** `[https://TU_SITIO_WEB_O_PAGINA_DE_PRIVACIDAD]`

#### 2. Resumen general
**Villa del Chef** funciona principalmente de manera **local y sin cuentas de usuario**. El Juego **no** requiere registro, **no** recopila datos personales identificables (como nombre real, correo electrónico, teléfono o ubicación precisa), **no** muestra publicidad de terceros y **no** integra SDKs de analítica o seguimiento comercial.

Las únicas conexiones a internet que realiza el Juego en su versión actual corresponden a funciones opcionales de **Radio Elqui** (búsqueda y reproducción de música libre/con licencia y, si el usuario lo activa manualmente, consulta de género musical).

#### 3. Datos almacenados localmente en tu dispositivo
El Juego guarda información únicamente en el almacenamiento interno privado de la aplicación en tu dispositivo (`Application.persistentDataPath` y `PlayerPrefs`), sin enviarla a servidores propios:
- **Progreso de la partida:** estado del restaurante, inventario, recetas, dinero del juego, misiones, configuraciones y respaldos locales (`villadelchef_save.json` y `.bak`).
- **Preferencias de interfaz y juego:** volumen de audio, tamaño de texto, progreso de tutoriales y estadísticas locales de los últimos 7 días.
- **Álbum dentro del juego:** capturas o postales generadas dentro de la partida (`AlbumPostals/`).
- **Biblioteca y ajustes de Radio Elqui:** listas de reproducción y pistas guardadas (`RadioElqui/musica_usuario.json`), preferencias de detección musical y caché local de géneros (`RadioElqui/musica_dispositivo.json`, indexada mediante un hash SHA-256 de título y artista), archivos de audio locales que tú importes manualmente (`RadioLocal/`), importaciones de listas TXT/CSV en PC (`RadioElqui/Importaciones/`) y archivos temporales de audio durante la reproducción (`temporaryCachePath`).

Puedes eliminar estos datos en cualquier momento borrando los datos de la aplicación desde los ajustes de tu dispositivo o desinstalando el Juego.

#### 4. Funciones con acceso a internet (Radio Elqui)
Si utilizas las funciones en línea de **Radio Elqui** dentro del teléfono del juego, el Juego realiza solicitudes HTTPS directamente desde tu dispositivo hacia los siguientes servicios externos de terceros:
- **Audius** (`api.audius.co` / `audius.co`), **ccMixter** (`ccmixter.org`) y **Openverse** (`api.openverse.org` / `openverse.org`): para buscar pistas musicales con licencia compatible y reproducir su flujo de audio. Solo se envía el texto de búsqueda que tú escribas o el identificador de la pista seleccionada.
- **iTunes Search** (`itunes.apple.com`): **únicamente** si activas de forma manual tanto **"Detectar música del equipo"** como **"Buscar género en internet"** (ambas opciones están **apagadas por defecto**). En ese caso, el Juego envía exclusivamente el **título** y el **artista** de la canción que estás escuchando para consultar su género musical y adaptar el ambiente del juego.

El uso de estos servicios externos está sujeto a las políticas de privacidad propias de cada proveedor (Audius, ccMixter, Openverse y Apple/iTunes). Al realizar peticiones HTTPS, dichos servidores reciben técnicamente la dirección IP y metadatos estándar de red de tu conexión.

Además, si pulsas el acceso externo a Spotify, el Juego simplemente abre la aplicación oficial de Spotify o `https://open.spotify.com/` en tu navegador, sin leer credenciales ni datos de cuenta.

#### 5. Permisos en Android
- **Acceso a Internet (`INTERNET`):** necesario únicamente para que Radio Elqui pueda buscar y reproducir música en línea (Audius, ccMixter, Openverse) y consultar géneros musicales en iTunes Search si activas esa opción. El resto del Juego funciona sin conexión.
- **Acceso a notificaciones / sesiones multimedia (`BIND_NOTIFICATION_LISTENER_SERVICE`, opcional):** solo se utiliza si activas manualmente **"Detectar música del equipo"** y otorgas el permiso en los ajustes de Android. El servicio (`RadioListener`) **no** lee ni almacena el contenido de tus mensajes o notificaciones generales; únicamente consulta el **título**, el **artista** y el estado de reproducción de la sesión de audio activa en el dispositivo (`MediaSessionManager`).
- **Selector de archivos de audio (al importar música local):** utiliza el selector nativo de documentos de Android (`ACTION_OPEN_DOCUMENT`), por lo que el Juego solo accede al archivo de audio específico que tú elijas y no solicita acceso amplio a todo el almacenamiento del dispositivo.

#### 6. Analítica, publicidad y compras
En la versión actual:
- **Analítica y rastreo:** el Juego **no** utiliza Google Analytics, Firebase Analytics, Adjust, AppsFlyer, Facebook SDK ni telemetría propia.
- **Publicidad:** el Juego **no** muestra anuncios ni integra redes publicitarias.
- **Cuentas y servidor:** el Juego **no** cuenta con inicio de sesión ni sincronización en la nube activa.

#### 7. Privacidad de menores
El Juego no recopila intencionadamente datos personales de menores ni de ningún usuario. Si eres padre, madre o tutor y crees que algún dato ha sido tratado de forma indebida a través de funciones externas, contáctanos en `[CORREO_DE_CONTACTO@DOMINIO.COM]`.

#### 8. Cambios en esta Política de Privacidad
Si en el futuro se incorporan nuevas funciones (por ejemplo, guardado en la nube, cuentas de usuario, multijugador en línea o analítica), esta Política de Privacidad se actualizará antes de publicar dichos cambios, indicando la nueva fecha de actualización.

---

## English Version

### Privacy Policy for Villa del Chef

**Last updated:** `[PUBLICATION DATE, e.g. YYYY-MM-DD]`

This Privacy Policy describes how the mobile and PC game **Villa del Chef** ("the Game"), developed by `[CONTROLLER / STUDIO NAME, e.g. Seba5010 / Legal Name]`, handles information when you use the Game on your device.

#### 1. Data Controller and Contact
- **Controller:** `[FULL NAME OR LEGAL ENTITY]`
- **Country / Jurisdiction:** `[COUNTRY / CITY, e.g. Chile]`
- **Privacy Contact Email:** `[CONTACT_EMAIL@DOMAIN.COM]`
- **Website (optional):** `[https://YOUR_WEBSITE_OR_PRIVACY_URL]`

#### 2. Overview
**Villa del Chef** operates primarily **locally on your device without user accounts**. The Game does **not** require registration, does **not** collect personally identifiable information (such as your real name, email address, phone number, or precise location), does **not** display third-party advertisements, and does **not** include commercial analytics or tracking SDKs.

The only internet connections made by the current version of the Game are for optional **Radio Elqui** features (searching and streaming licensed/open music and, only if manually enabled by the user, looking up a song's music genre).

#### 3. Data Stored Locally on Your Device
The Game stores data solely in the application's private local storage on your device (`Application.persistentDataPath` and `PlayerPrefs`), without uploading it to any developer server:
- **Game progress:** restaurant state, inventory, recipes, in-game currency, quests, settings, and local backups (`villadelchef_save.json` and `.bak`).
- **UI and gameplay preferences:** audio volume, text scale, tutorial progress, and local 7-day summary statistics.
- **In-game photo album:** screenshots/postcards captured inside the Game (`AlbumPostals/`).
- **Radio Elqui library and settings:** user playlists and saved tracks (`RadioElqui/musica_usuario.json`), music detection preferences and local genre cache (`RadioElqui/musica_dispositivo.json`, keyed by a SHA-256 hash of title and artist), local audio files you manually import (`RadioLocal/`), manual TXT/CSV playlist imports on PC (`RadioElqui/Importaciones/`), and temporary audio buffers during streaming (`temporaryCachePath`).

You can delete this data at any time by clearing the app's storage in your device settings or uninstalling the Game.

#### 4. Internet-Connected Features (Radio Elqui)
If you use the online features of **Radio Elqui** in the in-game phone, the Game makes HTTPS requests directly from your device to the following third-party services:
- **Audius** (`api.audius.co` / `audius.co`), **ccMixter** (`ccmixter.org`), and **Openverse** (`api.openverse.org` / `openverse.org`): to search for and stream compatible licensed audio tracks. Only the search query you enter or the selected track ID is sent.
- **iTunes Search** (`itunes.apple.com`): **only** if you manually enable both **"Detectar música del equipo"** (Detect device music) and **"Buscar género en internet"** (Search genre online), both of which are **disabled by default**. When both are enabled, the Game sends only the **title** and **artist** of the currently playing song to look up its musical genre.

Use of these external services is subject to each provider's respective privacy policy (Audius, ccMixter, Openverse, and Apple/iTunes). As with any standard HTTPS request, those external servers technically receive your IP address and standard network request metadata.

If you tap the external Spotify shortcut, the Game only opens the official Spotify app or `https://open.spotify.com/` in your browser; it does not access Spotify credentials or account data.

#### 5. Android Permissions
- **Internet Access (`INTERNET`):** required only so Radio Elqui can search and stream online music (Audius, ccMixter, Openverse) and look up song genres via iTunes Search if you enable that option. The rest of the Game works offline.
- **Notification / Media Session Access (`BIND_NOTIFICATION_LISTENER_SERVICE`, optional):** used only if you manually enable **"Detectar música del equipo"** and grant access in Android system settings. The service (`RadioListener`) does **not** read or store the content of your messages or general notifications; it only reads the **title**, **artist**, and playback state of the active media session (`MediaSessionManager`).
- **Audio File Picker (local music import):** uses Android's native document picker (`ACTION_OPEN_DOCUMENT`), granting access only to the specific audio file you select without requesting broad device storage permissions.

#### 6. Analytics, Advertising, and Purchases
In the current version:
- **Analytics and tracking:** the Game does **not** use Google Analytics, Firebase Analytics, Adjust, AppsFlyer, Facebook SDK, or custom telemetry.
- **Advertising:** the Game does **not** display ads or integrate ad networks.
- **Accounts and backend servers:** the Game does **not** have user login or active cloud sync.

#### 7. Children's Privacy
The Game does not knowingly collect personal data from children or any user. If you are a parent or guardian and believe information was handled inappropriately through external features, please contact us at `[CONTACT_EMAIL@DOMAIN.COM]`.

#### 8. Changes to This Privacy Policy
If future updates introduce new features (such as cloud saves, user accounts, online multiplayer, or analytics), this Privacy Policy will be updated before those changes are released, along with an updated effective date.

---

## Verificación en el Código Fuente (Solo Lectura)

A continuación se detalla exactamente lo verificado en el código y configuración del proyecto:

1. **Identificador y metadatos de la app (`ProjectSettings/ProjectSettings.asset`)**
   - `ProjectSettings/ProjectSettings.asset:15-16`: `companyName: Seba5010`, `productName: Villa del Chef`.
   - `ProjectSettings/ProjectSettings.asset:174`: `Android: com.seba5010.villadelchef`.
   - `ProjectSettings/ProjectSettings.asset:191-192`: `ForceInternetPermission: 0`, `ForceSDCardPermission: 0`.

2. **Guardado local en el dispositivo (`SaveManager` y almacenamiento en `persistentDataPath`)**
   - `Assets/_Projet/Scripts/Save/SaveManager.cs:74`: `SAVE_FILE_NAME = "villadelchef_save.json"`.
   - `Assets/_Projet/Scripts/Save/SaveManager.cs:129-138`: resuelve la ruta de guardado en `Application.persistentDataPath`.
   - `Assets/_Projet/Scripts/Save/SaveManager.cs:531-570, 944-946`: respaldo local `.bak` en el mismo directorio; no hay `UnityWebRequest.Post` ni `HttpClient` en `SaveManager.cs` (validado también por `Assets/_Projet/Scripts/Core/Editor/LegalManifestAndAttributionEditModeTests.cs:70-79`).
   - `Assets/_Projet/Scripts/Managers/AudioManager.cs:282-310`, `DayStatsTracker.cs:124-204`, `ContextualTutorialManager.cs:55-91`, `RecipeMenuOrdering.cs:13-22`, `TutorialUI.cs:164, 585`, `UIFontHelper.cs:43-59`: preferencias y estado local en `PlayerPrefs`.
   - `Assets/_Projet/Scripts/Narrative/AlbumService.cs:425-434`: capturas locales en `Path.Combine(Application.persistentDataPath, "AlbumPostals")`.

3. **Radio Elqui: archivos locales y proveedores en línea**
   - `Assets/_Projet/Scripts/Phone/UnifiedMusicHub.cs:120`: guarda biblioteca/listas en `Path.Combine(Application.persistentDataPath, "RadioElqui", "musica_usuario.json")`.
   - `Assets/_Projet/Scripts/Phone/UnifiedMusicHub.cs:711, 719`: lectura de TXT/CSV en `Path.Combine(Application.persistentDataPath, "RadioElqui", "Importaciones")`.
   - `Assets/_Projet/Scripts/Phone/CustomRadioManager.cs:287`: carpeta local de música en `Path.Combine(Application.persistentDataPath, "RadioLocal")`.
   - `Assets/_Projet/Scripts/Phone/MusicProviders/LocalMusicImportService.cs:47` y `Assets/_Projet/Plugins/Android/RadioElquiFilePicker.java:40-44, 65-70`: importación de audio local vía `Intent.ACTION_OPEN_DOCUMENT` hacia `RadioLocal`.
   - `Assets/_Projet/Scripts/Phone/CustomRadioManager.cs:480, 500-548`: descarga temporal de stream remoto en `Application.temporaryCachePath` durante la reproducción.
   - `Assets/_Projet/Scripts/Phone/MusicProviders/AudiusProvider.cs:60-62` y `CustomRadioManager.cs:480`: consultas `UnityWebRequest.Get` a `https://api.audius.co/v1/tracks/search` y `/stream`.
   - `Assets/_Projet/Scripts/Phone/MusicProviders/CcMixterProvider.cs:51-53`: consultas `UnityWebRequest.Get` a `https://ccmixter.org/api/query`.
   - `Assets/_Projet/Scripts/Phone/MusicProviders/OpenverseProvider.cs:49-51`: consultas `UnityWebRequest.Get` a `https://api.openverse.org/v1/audio/`.
   - `Assets/_Projet/Scripts/Phone/SpotifyRemoteBridge.cs:60-85`: abre la app de Spotify o `https://open.spotify.com/` vía `Application.OpenURL`.

4. **Detección de música del equipo y búsqueda opcional en iTunes Search**
   - `Assets/_Projet/Scripts/Phone/DeviceNowPlayingService.cs:16-17`: `detect` y `lookup` en `DeviceMusicSettings` son `bool` apagados por defecto (`false`).
   - `Assets/_Projet/Scripts/Phone/DeviceNowPlayingService.cs:19-24, 117`: guarda preferencias y caché de géneros por hash SHA-256 en `Path.Combine(Application.persistentDataPath, "RadioElqui", "musica_dispositivo.json")`.
   - `Assets/_Projet/Scripts/Phone/DeviceNowPlayingService.cs:31-35, 242-254`: si `detect && lookup` están activos, envía título y artista mediante `UnityWebRequest.Get` a `https://itunes.apple.com/search?term=...&entity=song&limit=1`.
   - `Assets/_Projet/Scripts/UI/PhoneUIController.MusicUnified.cs:243-263`: interruptores de UI para *"Detectar música del equipo"* y *"Buscar género en internet"*, con el aviso visible *"La búsqueda envía título y artista a iTunes."*
   - `Assets/_Projet/Plugins/Android/RadioElquiMedia.androidlib/AndroidManifest.xml:3-9`: declara `RadioListener` con `android:permission="android.permission.BIND_NOTIFICATION_LISTENER_SERVICE"`.
   - `Assets/_Projet/Plugins/Android/RadioElquiMedia.androidlib/src/main/java/cl/villadelchef/radio/RadioListener.java:17-56`: comentario explícito `No notification callbacks. Android uses this component to authorize session access.` y lectura exclusiva de `METADATA_KEY_TITLE`, `METADATA_KEY_ARTIST` y `PlaybackState` desde `MediaSessionManager`.

5. **Ausencia de analítica, publicidad, IAP activo y servidor en el cliente Unity**
   - Búsqueda en `Assets/_Projet/Scripts` y `Assets/_Projet/Plugins`: **0 coincidencias** activas de `UnityEngine.Analytics`, `FirebaseAnalytics`, `Adjust`, `AppsFlyer`, `Advertisement` / `UnityAds`, `AdMob`, `UnityEngine.Purchasing`, `BackendClient`, `TelemetryClient` o llamadas HTTP a Django (`villa_chef_api`).
   - `Assets/_Projet/Scripts/Core/Editor/LegalManifestAndAttributionEditModeTests.cs:40-63`: test automatizado que prohíbe SDKs de telemetría/tracking en `Assets/_Projet/Scripts`.
   - `Packages/manifest.json:25, 52`: figuran `com.unity.purchasing` y `com.unity.modules.unityanalytics` como dependencias/módulos del proyecto, aunque ningún script de `Assets/_Projet/Scripts` los utiliza.

---

## Decisiones Pendientes del Dueño (Antes de Publicar)

1. **Datos legales obligatorios para completar los `[CORCHETES]`:**
   - Nombre completo o razón social del responsable.
   - Correo electrónico de contacto para soporte/privacidad.
   - URL pública donde se alojará esta política (obligatorio en Google Play Console).
   - Fecha de publicación definitiva.
2. **Backend Django futuro (`PLAN_BACKEND_DJANGO.md` / `villa_chef_api/`):**
   - Actualmente **no** hay conexión al backend Django desde Unity, por lo que esta política refleja el estado real actual (sin cuentas, sin nube y sin telemetría).
   - **Importante:** antes de activar en un build público el inicio de sesión con Google, `device_id` de invitado, guardado en la nube, `TelemetryClient` (eventos/errores), tablas de clasificación o multijugador por WebSocket, debes actualizar esta Política de Privacidad **y** el formulario de **Seguridad de los datos (Data Safety)** en Google Play Console.
3. **Dependencias no usadas en `Packages/manifest.json`:**
   - Decidir si en el build final de lanzamiento se mantienen o se retiran `com.unity.purchasing` y `com.unity.modules.unityanalytics` (hoy no tienen uso en C#, pero si en el futuro se activan compras integradas o analítica, habrá que declararlo).
4. **Cuestionario "Seguridad de los datos" (Data Safety) en Google Play Console:**
   - Con el código actual, si Radio Elqui en línea / iTunes Search permanecen en el build, declara que no se recopilan datos personales para servidores propios, y verifica si Google Play requiere declarar las consultas de búsqueda de usuario o metadatos de canción enviados a APIs externas (Audius, ccMixter, Openverse, iTunes Search) bajo transmisión cifrada HTTPS.
