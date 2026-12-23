# ¿Qué falta para lanzar Villa del Chef en Android (y PC)?

**Alcance del lanzamiento:** Solo Restaurante (`00_Boot`, `01_MainMenu`, `03_Prologue`, `02_Restaurant`) en Android y PC.  
**Tipo de documento:** Solo informe (no se modificó ningún archivo del juego, ni se ejecutó Unity, ni se tocó Git).  
**Fecha de revisión:** 22 de diciembre de 2026.

---

## 1. Lo que ya está listo

Estas partes de la configuración actual ya cumplen con lo necesario para armar el juego en Android y PC:

- **Identificador único de la app:** Ya está configurado como `com.seba5010.villadelchef` tanto para Android como para PC.
- **Nombre del juego y empresa:** Aparece como **Villa del Chef** (empresa: `Seba5010`).
- **Versión inicial:** Está en versión visible `1.0.0` y número interno de Android (`versionCode`) en `1`, correcto para un primer lanzamiento.
- **Motor y compatibilidad básica de Android:**
  - Usa **IL2CPP** y sistema **Gradle**, que es lo que exige Google Play.
  - Incluye arquitectura de **64 bits (ARM64)** junto con ARMv7 (obligatorio para Google Play).
  - Funciona desde **Android 8.0 (API 26)** en adelante.
  - Tiene activada la revisión automática para que el paquete no supere el límite de **150 MB** de Google Play.
- **Categoría y orientación base:** Está marcado como **Juego** en Android y configurado en **pantalla horizontal** (izquierda y derecha).
- **Selector de archivos de Radio Elqui sin permisos invasivos:** El selector de música local (`RadioElquiFilePicker.java`) usa el selector nativo de Android, por lo que **no pide permiso para leer toda la memoria del teléfono**.
- **Ciudad bloqueada por defecto en el juego:** La configuración de acceso a la ciudad (`CityAccessConfig`) arranca bloqueada por defecto con el mensaje *"La ciudad abre pronto. ¡Sigue haciendo crecer tu restaurante!"*.
- **Scripts de compilación listos con interruptores:** Ya existen `BuildAndroid.cs`, `BuildWindows.cs` y `BuildSwitches.cs` (que define `LaunchScope`) preparados para compilar tanto en modo completo como en modo **Solo Restaurante** (`-scope SoloRestaurante`), generar `.aab` (`-aab`), fijar el nivel de Android (`-targetSdk`) y leer la firma desde variables seguras sin guardar contraseñas en el código.
- **Configuración base de PC (Windows 64 bits):** Genera `VillaDelChef.exe` a `1920x1080` en pantalla completa y ventana fija.

---

## 2. Decisiones que solo tú (el dueño) puedes tomar

Aquí tienes cada decisión pendiente, tus opciones y qué te recomiendo para lanzar sin problemas:

### 1) Formato para Android: ¿APK o AAB?
- **Estado actual:** Genera **APK** (`DefaultAab = false` en `BuildSwitches.cs`).
- **Opciones:**
  - **AAB (Android App Bundle):** El formato moderno que pide Google Play.
  - **APK:** El archivo instalable clásico para instalar directo en un celular sin pasar por la tienda.
- **Recomendación:** Usa **AAB para subir a Google Play** (puedes activarlo pasando `-aab` al compilar o cambiando `DefaultAab = true` en `BuildSwitches.cs`), y deja el **APK** solo para tus pruebas directas en tu celular.

### 2) Firma de la app (Keystore)
- **Estado actual:** **Vacío** (sin archivo `.keystore` ni alias configurados en Unity).
- **Opciones:**
  - **Crear un keystore nuevo de lanzamiento** (un archivo llave con dos contraseñas y un alias) y guardarlo en un lugar seguro fuera del repositorio (por ejemplo, en una carpeta privada con respaldo en la nube).
  - **No configurarlo:** Solo sirve para probar en tu teléfono en modo desarrollo; Google Play no deja subir nada sin firma.
- **Recomendación:** **Crea tu keystore propio cuanto antes** y guárdalo con respaldo seguro (si lo pierdes en el futuro, Google Play no te dejará actualizar la app). Al compilar, pásalo mediante las 4 variables de entorno (`VDC_KEYSTORE_PATH`, `VDC_KEYSTORE_ALIAS`, `VDC_KEYSTORE_PASSWORD`, `VDC_KEY_PASSWORD`) para que tus contraseñas nunca queden escritas en el proyecto.

### 3) Versión objetivo de Android (`targetSdk`)
- **Estado actual:** Está en **Auto (`0`)** tanto en `ProjectSettings.asset` como en `BuildSwitches.cs`.
- **Opciones:**
  - **Fijar un número explícito** (por ejemplo, `35` que corresponde a Android 15, o `34`/`35` según lo que exija Google Play Console al momento de subir).
  - **Dejarlo en Auto (`0`):** Unity usa el SDK más alto que encuentre instalado en tu PC.
- **Recomendación:** **Fija un número explícito** (por ejemplo, `-targetSdk 35` o cambiando `DefaultTargetSdk = 35` en `BuildSwitches.cs`, verificando primero qué SDK tienes instalado en Unity). Así evitas sorpresas si compilas en otra máquina con un SDK viejo.

### 4) Orientación de la pantalla
- **Estado actual:** **Horizontal fijo (Landscape)** — permite girar entre horizontal izquierda y horizontal derecha, y bloquea vertical.
- **Opciones:**
  - **Mantener Horizontal:** Ideal para ver la cocina completa, las mesas y los botones sin apretar todo.
  - **Cambiar a Vertical o Libre:** Requeriría rediseñar menús y cocina.
- **Recomendación:** **Mantener Horizontal** tal como está hoy.

### 5) Icono de la aplicación (Android y PC)
- **Estado actual:** **Todos los espacios de icono están vacíos** (20 tamaños en Android y los de PC). Si compilas hoy, saldrá el cubo por defecto de Unity.
- **Opciones:**
  - **Pedir al diseñador/Codex** un icono oficial de *Villa del Chef* (en alta resolución, por ejemplo 1024x1024 px, y versiones adaptativas para Android) y asignarlo en Unity (`PlayerSettings`).
  - **Usar un sprite provisional** del juego solo para pruebas internas.
- **Recomendación:** **Encargar el icono definitivo antes de publicar.** Google Play y Windows rechazan o penalizan visualmente apps con el icono genérico de Unity. *(Nota: por regla de proyecto, el arte lo genera Codex cuando lo autorices).*

### 6) Nombre visible de la app
- **Estado actual:** `Villa del Chef` (empresa `Seba5010`, identificador `com.seba5010.villadelchef`).
- **Opciones:**
  - **Dejar `Villa del Chef`** tal cual.
  - **Cambiarlo** antes de publicar por primera vez (el nombre visible se puede cambiar después en la tienda, pero el identificador `com.seba5010.villadelchef` **no** se puede cambiar nunca una vez publicado).
- **Recomendación:** **Confirmar si `Villa del Chef` y `com.seba5010.villadelchef` son los nombres definitivos** antes de subir la primera versión a Google Play.

### 7) Versión y número de versión
- **Estado actual:** Versión visible `1.0.0`, número interno `1`.
- **Opciones:**
  - **Dejar `1.0.0` y `1`** para el lanzamiento público inicial.
  - **Usar `0.9.0` o `1.0.0-beta`** si primero harás una prueba cerrada en Google Play.
- **Recomendación:** Dejar **`1.0.0` y número `1`** para el lanzamiento. Solo recuerda que **cada nueva subida** a Google Play (aunque sea una corrección pequeña) debe subir el número interno (`2`, `3`, `4`...).

### 8) Permisos de Android: ¿cuáles pide y sobra alguno?
- **Estado actual:** El proyecto **no declara ningún permiso especial**.
  - **Micrófono (`RECORD_AUDIO`):** **NO se pide** ni se usa en ningún lado. No sobra nada aquí.
  - **Ubicación (`ACCESS_FINE_LOCATION` / `ACCESS_COARSE_LOCATION`):** **NO se pide** ni se usa en ningún lado. No sobra nada aquí.
  - **Almacenamiento externo:** **NO se pide**, porque Radio Elqui usa el selector nativo seguro de Android.
  - **Internet (`INTERNET`):** En `ProjectSettings` está desactivado (`ForceInternetPermission: 0`), pero el código de **Radio Elqui** (`CustomRadioManager.cs` y `UnifiedMusicHub.cs`) sí intenta conectarse a internet (`api.audius.co` y búsquedas de música online).
- **Opciones:**
  - **Opción A (Si quieres música online en Radio Elqui):** Activar el permiso de **Internet** (`ForceInternetPermission`) y declararlo en tu ficha de privacidad de Google Play.
  - **Opción B (Si el lanzamiento 1.0 será 100% offline):** Deshabilitar o ocultar las funciones online de Radio Elqui y dejar la app sin permiso de Internet.
- **Recomendación:** **Decidir si Radio Elqui online va en la v1.0 o no.** Si va, activa el permiso de Internet (es normal y Google Play no lo rechaza, pero debes probarlo). Si no va, mejor mantener la app offline para simplificar la ficha de privacidad de Google Play.

### 9) Escenas incluidas en el build "Solo Restaurante"
- **Estado actual:**
  - En la lista de Unity (`EditorBuildSettings.asset`) están **las 7 escenas activadas** (incluidas `02_Restaurant_Plaza`, `04_ShopInterior` y `05_Vicuna`).
  - Además, en `BuildSwitches.cs`, la configuración por defecto sigue siendo **`Completo`** (`DefaultScope = LaunchScope.Completo`), que mete las 7 escenas y exige las de ciudad.
- **Opciones:**
  - **Cambiar `DefaultScope` a `LaunchScope.SoloRestaurante`** en `BuildSwitches.cs` (o compilar siempre pasando `-scope SoloRestaurante`), para que el paquete final incluya **únicamente**: `00_Boot`, `01_MainMenu`, `03_Prologue` y `02_Restaurant`.
  - **Dejarlo como está:** Incluiría escenas de ciudad que no forman parte del lanzamiento y haría el archivo más pesado sin motivo.
- **Recomendación:** **Empaquetar solo las 4 escenas del restaurante (`SoloRestaurante`)** para reducir peso, evitar errores y cumplir el alcance del lanzamiento. Antes de compilar, verificar en una prueba real que ninguna puerta, botón o misión intente cargar `05_Vicuna`, `04_ShopInterior` o `02_Restaurant_Plaza` (si alguna lo intenta, fallará porque no estarán dentro del juego).

---

## 3. Riesgos que harían fallar el build o rechazar la app en Google Play

1. **Sin firma (Keystore vacío) — BLOQUEANTE PARA GOOGLE PLAY:**
   - Si intentas subir un build sin firmar (o firmado con llave de depuración de Unity), **Google Play lo rechaza de inmediato**.
2. **Subir APK en lugar de AAB — BLOQUEANTE PARA GOOGLE PLAY:**
   - Para apps nuevas, **Google Play exige `.aab`**, no `.apk`. Hoy por defecto `BuildAndroid` genera `.apk` si no se le pasa `-aab`.
3. **Target SDK en "Auto" (`0`) — RIESGO DE RECHAZO EN GOOGLE PLAY:**
   - Google Play exige cada año un nivel mínimo reciente de `targetSdk` (por ejemplo API 34 o 35). Si está en `0` (Auto) y la PC donde se compila tiene un SDK viejo instalado, **Google Play rechazará el paquete**.
4. **Iconos vacíos — RECHAZO O MALA PRESENTACIÓN:**
   - Hoy no hay ningún icono asignado en Android ni en Windows. La app saldrá con el icono por defecto de Unity, lo cual puede causar rechazo en revisión de tienda o mala imagen.
5. **Compilar sin `-scope SoloRestaurante` — RIESGO DE PESO Y CONTENIDO NO DESEADO:**
   - Como `DefaultScope` es `Completo` y las 7 escenas están marcadas en `EditorBuildSettings.asset`, si alguien pulsa el botón normal de compilar en Unity sin argumentos, **se meterán las escenas de ciudad y tienda** en el juego.
6. **Crashes si algo llama a escenas excluidas en modo Solo Restaurante:**
   - Si en `02_Restaurant` queda algún botón, puerta, cartel o misión que llame a `05_Vicuna`, `04_ShopInterior` o `02_Restaurant_Plaza` cuando esas escenas no están en el paquete, **el juego se trabará o fallará** al intentar cambiar de escena.
7. **Radio Elqui online sin permiso de Internet:**
   - Si `ForceInternetPermission` sigue en `0` y el juego intenta descargar música desde `api.audius.co` en Android, **la descarga fallará silenciosamente o dará error de red** (a menos que algún paquete de Unity lo agregue solo, cosa que no está garantizada sin probarlo).
8. **Falta de compilación y prueba real en Android:**
   - Los scripts nuevos de switches fueron validados sin abrir Unity, pero **aún no se ha ejecutado una compilación real de Android ni probado el `.aab` en un celular físico**. Un SDK faltante en el PC de compilación o un problema de Gradle recién aparecerán cuando se haga el primer build real.
