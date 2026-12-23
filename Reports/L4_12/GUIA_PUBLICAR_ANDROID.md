# Guía para publicar Villa del Chef en Android (Google Play)

Esta guía está pensada para ti, como dueño del proyecto, sin tecnicismos innecesarios. Resume las decisiones que debes tomar antes de compilar, cómo crear tu llave de firma, cómo generar y probar el archivo del juego en tu teléfono y qué necesitas preparar para la ficha de Google Play.

---

## 1. Decisiones que tienes que tomar antes de publicar

Antes de sacar la versión final para Android, revisa estas 7 decisiones:

| Tema | Qué hay hoy en el proyecto | Qué debes decidir | Recomendación |
| :--- | :--- | :--- | :--- |
| **Formato: AAB o APK** | Por defecto el script genera **APK**. | Usar **APK** solo para instalar directo en tu teléfono, o **AAB** (formato obligatorio de Google Play). | **APK para tus pruebas rápidas por cable** y **AAB para subir a Google Play**. |
| **Clave de firma (Keystore)** | **Vacía** (sin llave configurada). | Crear una llave de firma propia y guardarla fuera del proyecto. | **Créala ahora mismo** antes de tu primer build de lanzamiento y hazle copia de seguridad. |
| **Icono del juego** | **Vacío** (saldría el cubo genérico de Unity). | Encargar o asignar el icono oficial de *Villa del Chef* (1024x1024 px e icono adaptativo Android). | **No publiques sin icono definitivo**; Google Play y los jugadores esperan el icono oficial. |
| **Permiso de Internet (Radio)** | **Desactivado** (`ForceInternetPermission: 0`), pero Radio Elqui intenta conectarse a internet (`api.audius.co` y búsqueda de género). | Activar Internet para que funcione la radio online, o dejar la v1.0 100% offline. | **Decide si la radio online va en la v1.0.** Si va, activa el permiso de Internet y pruébalo; si no, deshabilita lo online para simplificar la privacidad. |
| **Acceso a notificaciones (Detectar música)** | Implementado con un servicio de Android que lee **título y artista** de la canción que suena en otra app (no lee mensajes ni controla el audio). | Mantener esta función en la v1.0 o dejarla fuera/desactivada para evitar trabas en revisión. | **Ojo:** es un permiso amplio y **Google Play puede pedirte justificarlo** o rechazarlo si no queda claro por qué un juego lo usa. Si decides dejarlo, explica muy bien para qué sirve; si quieres publicar sin fricción, evalúa desactivarlo para la v1.0. |
| **Nombre del paquete** | Configurado como `com.seba5010.villadelchef` (nombre visible: *Villa del Chef*). | Confirmar si este identificador es el definitivo. | **Confírmalo antes de subir por primera vez:** una vez publicado en Google Play, `com.seba5010.villadelchef` **no se puede cambiar nunca**. |
| **Versión** | Versión visible `1.0.0` y número interno `1`. | Mantener `1.0.0` (interno `1`) para el estreno, o usar `0.9.0` si harás prueba cerrada primero. | **Dejar `1.0.0` y número `1`.** Recuerda que cada actualización futura en Play deberá subir el número interno (`2`, `3`, `4`...). |

> **Dos detalles extra a tener en cuenta antes de compilar:**
> - **Versión objetivo de Android (`Target API`):** Hoy está en *Auto (`0`)*. Conviene fijar el número que exija Google Play (por ejemplo **34** o **35**) para evitar rechazos.
> - **Escenas incluidas:** Para el lanzamiento *Solo Restaurante*, asegúrate de compilar únicamente con las 4 escenas del restaurante (`00_Boot`, `01_MainMenu`, `03_Prologue`, `02_Restaurant`) para que el juego pese menos y no incluya zonas de ciudad incompletas.

---

## 2. Paso a paso en Unity: crear la clave de firma (Keystore) y guardarla segura

> ⚠️ **ADVERTENCIA MUY IMPORTANTE:**
> Si pierdes el archivo `.keystore` o olvidas sus contraseñas, **no podrás volver a actualizar *Villa del Chef* en Google Play nunca más**. Tendrías que subir el juego como una aplicación completamente nueva y perderías tus usuarios y reseñas.

Sigue estos pasos en Unity cuando vayas a crear tu llave:

1. Abre **Edit > Project Settings...** en el menú superior de Unity.
2. En la columna izquierda haz clic en **Player**, y luego selecciona la pestaña de **Android** (el ícono del robot).
3. Baja hasta la sección **Publishing Settings** y ábrela.
4. Marca la casilla **Custom Keystore** y haz clic en el botón **Keystore Manager...**.
5. En la ventana que se abre, haz clic en **Keystore... > Create New > Anywhere...**.
6. **Guarda el archivo `.keystore` FUERA de la carpeta del proyecto** (por ejemplo, en una carpeta privada en tu PC como `Documentos/Llaves_VillaDelChef/`). **Nunca** lo guardes dentro de `Assets/` ni lo subas a GitHub.
7. Escribe una **contraseña** segura para el keystore y confírmala.
8. En la parte de **New Key** (la llave interna):
   - En **Alias**, escribe un nombre corto sin espacios (por ejemplo: `villadelchef`).
   - Escribe una **contraseña** para ese alias (puede ser la misma u otra, pero anótala).
   - En **Validity (years)** deja al menos `25` o `50` años.
   - Rellena al menos un dato de identificación (por ejemplo, tu nombre o `Seba5010` en *First and Last Name* o *Organization*).
9. Haz clic en **Add Key** y luego confirma que quieres usar este keystore para el proyecto.
10. **Haz respaldo inmediato:** guarda una copia del archivo `.keystore` y de tus contraseñas (y el nombre del *Alias*) en al menos dos lugares seguros (por ejemplo, tu nube privada/gestor de contraseñas y un pendrive).
11. *(Nota de seguridad)*: No dejes contraseñas escritas en archivos de texto dentro del proyecto. Si compilas con los scripts del proyecto, las contraseñas se pasan mediante variables de entorno seguras al momento de compilar.

---

## 3. Paso a paso para generar el AAB y probarlo en tu teléfono

### A. Primero: generar un APK para probar rápido en tu teléfono
El **APK** sirve para instalar el juego directo en tu celular por cable y probar que todo funcione antes de subir nada a la tienda.

1. En Unity, abre **File > Build Settings...**.
2. Selecciona **Android** en la lista de plataformas. Si no está activa, pulsa **Switch Platform**.
3. Asegúrate de que la casilla **Build App Bundle (Google Play)** esté **desmarcada**.
4. Verifica que en la lista de escenas estén marcadas solo las del lanzamiento (o usa el flujo de compilación del proyecto con modo *Solo Restaurante*).
5. Pulsa **Build** y guarda el archivo `VillaDelChef.apk` en una carpeta fácil de encontrar (por ejemplo, en tu Escritorio).
6. Pasa ese `.apk` a tu teléfono (por cable USB o Google Drive), tócalo para abrirlo y acepta el permiso de Android para instalar aplicaciones de ese origen.

### B. Segundo: generar el AAB oficial para Google Play
1. En **File > Build Settings... > Android**, marca la casilla **Build App Bundle (Google Play)**.
2. Entra a **Player Settings > Android > Publishing Settings** y verifica que tu **Keystore** y **Alias** estén activos con sus contraseñas cargadas.
3. En **Other Settings**, verifica que **Target API Level** tenga el nivel exigido por Google Play (por ejemplo API 34 o 35, no lo dejes al azar si tu PC tiene un SDK viejo).
4. Vuelve a **Build Settings** y pulsa **Build** para generar el archivo `.aab`.

### C. Cómo probar el AAB en tu teléfono
Un archivo `.aab` **no** se puede instalar tocándolo directo en el celular como un `.apk`. Para probar exactamente lo que recibirán los jugadores:

1. Entra a **Google Play Console** (con tu cuenta de desarrollador).
2. Ve a **Pruebas > Prueba interna (Internal Testing)**, crea una versión nueva y sube el archivo `.aab`.
3. Añade tu propio correo de Google a la lista de *testers*.
4. Abre el enlace de prueba desde tu teléfono: se abrirá Google Play y te dejará descargar e instalar *Villa del Chef* igual que un jugador real.

*(Si alguien técnico quiere probar el `.aab` directo por cable sin subirlo a Play Console, se usa la herramienta oficial `bundletool` de Google para convertir el `.aab` en un paquete `.apks` e instalarlo en el celular).*

---

## 4. Lista de cosas a probar en el teléfono antes de subirlo a producción

Instala el juego en un teléfono Android real y marca cada punto:

- [ ] **Icono y nombre:** En el menú de apps del teléfono aparece el nombre **Villa del Chef** y el icono correcto (no el cubo de Unity).
- [ ] **Inicio y Tutorial / Prólogo:** El juego abre sin cerrarse, carga `00_Boot`, pasa al menú principal (`01_MainMenu`), inicia el prólogo (`03_Prologue`) y entra al restaurante (`02_Restaurant`).
- [ ] **Cocina completa:** Puedes mover ingredientes, usar las estaciones (cocina, parrilla, fregadero, mesa de amasado, entrega de platos), cocinar recetas y entregarlas sin que la interfaz tape la comida ni los botones fallen.
- [ ] **Joystick y controles táctiles:** El personaje responde suave al joystick en pantalla horizontal, no se queda atascado en muebles o paredes y los botones del teléfono/HUD no se superponen.
- [ ] **Botón "Atrás" del teléfono:** Al tocar el botón o gesto *Atrás* de Android en menús o jugando, no cierra el juego de golpe sin avisar ni deja ventanas bloqueadas.
- [ ] **Guardado al cerrar la app:** Juega un rato (gana monedas, avanza una misión o mueve algo), cierra la app por completo (deslízala para cerrarla desde apps recientes), vuelve a abrirla y verifica que tu progreso siga intacto.
- [ ] **Que nada intente abrir la ciudad:** Si el lanzamiento es *Solo Restaurante*, comprueba que al tocar puertas o avisos hacia la ciudad no se congele ni se cierre el juego.
- [ ] **Radio Elqui (Internet y detección de música):**
  - Abre **Teléfono > Radio Elqui** y comprueba que al principio **Detectar música del equipo** y **Buscar género en internet** estén **apagadas** y no abran ajustes solas.
  - Si incluiste radio online: prueba que cargue y suene usando Wi-Fi o datos móviles (esto confirma que el permiso de Internet funciona).
  - Si incluiste **Detectar música del equipo**:
    1. Actívala: debe mostrar un aviso explicando para qué sirve y un botón para abrir los ajustes.
    2. Pulsa el botón de ajustes y **vuelve sin darle permiso**: no debe mostrar ninguna canción ni volver a abrir ajustes solo.
    3. Ahora **sí concede el permiso** a *Villa del Chef* en los ajustes de Android. Pon música en otra app (ej. Spotify o YouTube Music), vuelve al juego y espera unos 5 segundos: debe mostrar el título y artista, actualizarse si cambias o pausas la canción, y darle prioridad a Radio Elqui si la enciendes.
    4. Quita el permiso desde los ajustes de Android y vuelve al juego: la canción debe desaparecer y volver el aviso.

---

## 5. Qué hace falta para la ficha de Google Play

Cuando vayas a crear la ficha de *Villa del Chef* en **Google Play Console**, ten preparado lo siguiente:

1. **Gráficos y capturas de pantalla:**
   - **Icono de la tienda:** 512 x 512 px (PNG).
   - **Gráfico de funciones (banner principal):** 1024 x 500 px (PNG o JPG).
   - **Capturas de pantalla del juego (en horizontal):** mínimo 2 (recomendado 4 a 8) mostrando el restaurante, la cocina, las recetas y el teléfono del juego.
2. **Textos de la ficha:**
   - **Nombre de la app:** *Villa del Chef*.
   - **Descripción corta** (máximo 80 caracteres) y **descripción completa** (hasta 4000 caracteres) explicando de qué trata el juego.
   - **Correo electrónico de contacto** para soporte a jugadores.
3. **Clasificación y público:**
   - Completar el cuestionario de **Clasificación de contenido** (IARC) en Play Console.
   - Elegir categoría (**Juego > Simulación**) y público objetivo.
4. **Política de privacidad (enlace web público) y Seguridad de datos (*Data Safety*):**
   - Google Play exige una URL pública con tu **Política de Privacidad**.
   - **Importante por las funciones de música e internet:**
     - **Detección de música del dispositivo:** tu política de privacidad y el formulario de *Seguridad de datos* deben explicar claramente que, si el jugador activa esta función opcional, la app lee únicamente el **título y el artista** de la música que está sonando en otra aplicación mediante el acceso a notificaciones, y **no** lee mensajes, correos ni el contenido de otras notificaciones, ni controla la reproducción.
     - **Búsqueda de género en internet:** si está disponible, indicar que al activarla se envía el **título y artista** de la canción a un servicio externo (**iTunes**) para consultar el género musical.
     - **Radio Elqui online:** si va activa con permiso de Internet, indicar que la app se conecta a internet (por ejemplo a `api.audius.co`) para reproducir o buscar música.
   - **Justificación ante Google Play:** Si mantienes el permiso de acceso a notificaciones (`BIND_NOTIFICATION_LISTENER_SERVICE`) en la versión publicada, ten preparado un texto corto (y si te lo piden, un video corto de demostración) explicando a los revisores de Google Play que el permiso es **opcional** y se usa exclusivamente para mostrar en la radio del juego qué canción escucha el usuario y adaptar la ambientación, sin leer notificaciones personales.
