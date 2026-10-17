# Guía del Sistema de Música y Radio — Villa del Chef

> **Contexto**: Documentación técnica y de usuario para el sistema de música del teléfono en **Villa del Chef**. Explica el funcionamiento de la **Opción 1 (Spotify Control Remoto estilo PlayStation)** y la **Opción 2 (Radio Personalizada estilo GTA Self Radio sin servidores)**, además de la música ambiental oficial de la casona.

---

## 1. Resumen de Arquitectura

En los juegos de consola (como PlayStation 5 o Xbox) y títulos de mundo abierto (como la saga Grand Theft Auto), **los juegos nunca descargan ni desencriptan streams protegidos de Spotify por su cuenta**. En su lugar, utilizan dos arquitecturas contrastadas y eficientes:

1. **Mando a distancia del Sistema Operativo (Spotify Connect / App Remote)**: El juego envía órdenes a la app oficial de Spotify que se ejecuta en segundo plano.
2. **Estación de Radio de Usuario (GTA Self Radio)**: El juego escanea y reproduce archivos de música locales (`.mp3`, `.wav`, `.ogg`) almacenados en el dispositivo del jugador, **sin depender de servidores de streaming ni conexión a internet**.

En **Villa del Chef**, ambas modalidades están implementadas y preparadas dentro de la aplicación de **Música del Teléfono** ([`PhoneUIController.cs`](file:///d:/escritorio/My%20project/Assets/_Projet/Scripts/UI/PhoneUIController.cs)), complementando la música ambiental del juego.

---

## 2. Las 3 Modalidades del Teléfono

Al entrar a la app de **MÚSICA** en el teléfono de la villa, el jugador cuenta con 3 pestañas:

```text
[ CASONA BGM (OFICIAL) ]  |  [ RADIO PERSONALIZADA (GTA) ]  |  [ SPOTIFY REMOTO (CONNECT) ]
```

---

### Modalidad A: Música de la Casona (Oficial)
- **Gestor**: [`AudioManager.cs`](file:///d:/escritorio/My%20project/Assets/_Projet/Scripts/Managers/AudioManager.cs)
- **Propósito**: Controlar la banda sonora original y ambiental de Villa del Chef (música tradicional y relajante del Valle del Elqui).
- **Controles**:
  - Pausar / Reanudar la música ambiental.
  - Abrir enlaces oficiales externos (YouTube Music / Spotify Web).
- **Coordinación Inteligente**: Si el jugador activa la Radio Personalizada, la música de la casona se pausa de inmediato para evitar cacofonías o ruidos dobles; al detener la radio, la música ambiental se restaura automáticamente.

---

### Modalidad B: Radio Personalizada estilo GTA (Self Radio Local)
- **Gestor**: [`CustomRadioManager.cs`](file:///d:/escritorio/My%20project/Assets/_Projet/Scripts/Phone/CustomRadioManager.cs)
- **Propósito**: Permitir que el jugador escuche sus propias canciones favoritas dentro del restaurante **sin necesidad de ningún servidor externo de música**.
- **Cómo Funciona**:
  1. El gestor crea y monitorea automáticamente una carpeta local en el almacenamiento del usuario:
     `Application.persistentDataPath + "/RadioLocal"`
     *(En Windows, típicamente en `%USERPROFILE%\AppData\LocalLow\DefaultCompany\My project\RadioLocal`)*.
  2. En el teléfono del juego, el jugador presiona el botón:
     **`📂 ABRIR CARPETA DE MÚSICA`**
     Esto abre de inmediato la carpeta en el Explorador de Windows o gestor de archivos para arrastrar canciones.
  3. Formatos soportados:
     - **`.mp3`** (Audio MPEG)
     - **`.wav`** (Audio Waveform sin compresión)
     - **`.ogg`** (Audio Ogg Vorbis de alta compresión)
  4. El jugador presiona **`🔄 REESCANEAR CARPETA DE MÚSICA`**.
  5. El sistema detecta todos los archivos, los lista en pantalla y permite:
     - Reproducir cualquier canción haciendo clic sobre su título (`▶ [SONANDO]`).
     - Botón `PLAY / PAUSAR RADIO LOCAL`.
     - Botón `SIGUIENTE CANCIÓN ▶▶` y `◀◀ CANCIÓN ANTERIOR`.
     - Avance automático: al terminar una canción, la radio pasa automáticamente a la siguiente pista.
     - Botón `DETENER RADIO Y RESTAURAR CASONA`.

---

### Modalidad C: Spotify Control Remoto (Estilo PlayStation / Connect)
- **Gestor**: [`SpotifyRemoteBridge.cs`](file:///d:/escritorio/My%20project/Assets/_Projet/Scripts/Phone/SpotifyRemoteBridge.cs)
- **Propósito**: Integrar Spotify de forma 100% legal y acorde a sus Términos de Servicio, actuando como un mando a distancia mientras el jugador tiene Spotify abierto en segundo plano en su PC o teléfono Android.
- **Cómo Funciona**:
  1. El jugador toca el botón **`ABRIR APP SPOTIFY (SEGUNDO PLANO)`**.
     - En Windows / PC: Invoca el protocolo nativo `spotify:` para iniciar la app de escritorio (o abre la versión web oficial si no está instalada).
     - En Android: Invoca el intent oficial de la aplicación de Spotify (`com.spotify.music`).
  2. Una vez que la música suena de fondo, el jugador puede controlar la reproducción directamente desde la interfaz del teléfono en Villa del Chef con los botones:
     - `CONTROL: PLAY / PAUSAR EN SPOTIFY`
     - `CONTROL: SIGUIENTE CANCIÓN ▶▶`
     - `CONTROL: CANCIÓN ANTERIOR ◀◀`
- **Configuración de API para Desarrolladores (Para cuando desees conectar el SDK oficial)**:
  - `SpotifyRemoteBridge.cs` cuenta con las entradas listas:
    ```csharp
    bridge.ConfigureApiCredentials(string clientId, string redirectUri);
    ```
  - Cuando quieras activar el SDK oficial de Spotify:
    1. Ingresa a [Spotify Developer Dashboard](https://developer.spotify.com/dashboard).
    2. Crea una aplicación (ej. *Villa del Chef*).
    3. Copia tu `Client ID` y agrega el URI de redirección (`villadelchef://spotify-callback`).
    4. Configura el `Client ID` en `SpotifyRemoteBridge`.

---

## 3. Resumen de Archivos y Pruebas

| Archivo | Ubicación | Responsabilidad |
| :--- | :--- | :--- |
| **`CustomRadioManager.cs`** | `Assets/_Projet/Scripts/Phone/` | Escaneo dinámico, carga asíncrona vía `UnityWebRequestMultimedia`, cola y reproducción de audio local. |
| **`SpotifyRemoteBridge.cs`** | `Assets/_Projet/Scripts/Phone/` | Mando a distancia para la app oficial de Spotify, intents Android y preparación de credenciales API. |
| **`PhoneUIController.cs`** | `Assets/_Projet/Scripts/UI/` | Interfaz gráfica interactiva de 3 pestañas para la música en el teléfono. |
| **`PhoneMusicTests.cs`** | `Assets/_Projet/Scripts/Core/Editor/` | Pruebas de unidad automatizadas en Unity Editor (NUnit). |

---

## 4. Estado de Compilación

- `Assembly-CSharp.dll`: **0 errores, 0 advertencias**.
- `Assembly-CSharp-Editor.dll`: **0 errores, 0 advertencias**.
- Compatible con PC (Standalone) y Mobile (Android/iOS).
