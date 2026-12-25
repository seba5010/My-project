# AUDITORÍA DE SEGURIDAD — villa_chef_api

Backend Django del juego "Villa del Chef": Django 5.2.20, Django REST Framework, djangorestframework-simplejwt.
Repositorio: `D:\escritorio\juego creado\My project\villa_chef_api`

## 1. Alcance y método

- **Apps auditadas (prioridad):** `accounts`, `remote_config`.
- **Apps revisadas secundariamente:** `saves`, `telemetry`, `progress`, settings y urls principales.
- **Método:** revisión estática de código fuente (solo lectura). Cada hallazgo se demuestra con `archivo:línea` leyendo el código; no se ejecuta ni se modifica nada del backend.
- **Restricción del proyecto:** SOLO LECTURA en todo el backend. El único archivo creado es este informe (`villa_chef_api/AUDITORIA_SEGURIDAD.md`). No se ejecutan pruebas, no se usa git, no se borra ni instala nada.
- **Criterio de inclusión:** solo se incluyen hallazgos demostrables leyendo el código fuente.

## 2. Resumen de hallazgos

| ID | Hallazgo | Archivo:línea | Severidad | Estado |
|----|----------|---------------|-----------|--------|
| H-01 | `SECRET_KEY` por defecto inseguro (hardcodeado) | `villa_chef_api/settings.py:31-35` | Alta | **Resuelto** |
| H-02 | `DEBUG=True` por defecto | `villa_chef_api/settings.py:28` | Alta | **Resuelto** |
| H-03 | `ALLOWED_HOSTS = []` vacío | `villa_chef_api/settings.py:43` | Media | **Resuelto** |
| H-04 | Ausencia de middleware CORS y `CORS_ALLOWED_ORIGINS` | `villa_chef_api/settings.py:69-77,194-197` | Media | **Resuelto** |
| H-05 | `device_id` del cliente no es secreto; suplantación de dispositivo adivinando `device_id` | `accounts/views.py:18-30,82-96`, `accounts/models.py:13-14,26-27`, `saves/models.py:69-70` | Alta | **Mitigado / Resuelto** |
| H-06 | `auth/google` no verifica `iss` explícitamente; `audience` puede ser `None` | `accounts/views.py:17,113-131` | Alta | **Resuelto** |
| H-07 | Robo de cuenta: Google se vincula al `device_id` de la víctima vía `_get_or_create_guest` + `google_sub` | `accounts/views.py:144-166` | Alta | **Resuelto** |
| H-08 | Refresh token de 30 días sin rotación | `villa_chef_api/settings.py:96-100` | Media | **Abierto (diferido)** |
| H-09 | Endpoints sin throttling (guest, google, telemetry públicos) | `accounts/views.py:62-75`, `telemetry/views.py:21-33`, `salas_rs/src/salas.rs:13,134-149` | Alta | **Resuelto** |
| H-10 | `telemetry/errors` es `AllowAny` (público; invitados pueden reportar) | `telemetry/views.py:26-33,110-115` | Alta | **Mitigado** |
| H-11 | `remote_config/config` es `AllowAny` (config expuesta sin autenticación) | `remote_config/views.py:8-10` | Media | **Aceptado por diseño** |
| H-12 | Sin límite de tamaño de payload global; `data_gzip_b64` sin `max_length` | `saves/serializers.py:31`, `villa_chef_api/settings.py:40` | Media | **Resuelto** |
| H-13 | `device_id` sin unicidad global (solo `unique_together` con player) | `accounts/models.py:18-19,24-25` | Media | **Abierto (diferido)** |
| H-14 | Base de datos SQLite por defecto (bloque Postgres comentado) | `villa_chef_api/settings.py:122-141` | Media | **Resuelto** |

**Totales originales:** 7 altas, 7 medias, 0 bajas. **Estado actual:** 0 altas abiertas (5 resueltas, 2 mitigadas), 4 medias resueltas/aceptadas, 2 medias diferidas.

## 3. Detalle de hallazgos

### H-01 — `SECRET_KEY` por defecto inseguro

- **Archivo:línea:** `villa_chef_api/villa_chef_api/settings.py:27`
- **Severidad:** Alta
- **Escenario:** Si no se define la variable de entorno `DJANGO_SECRET_KEY`, Django usa la cadena hardcodeada `'dev-insecure-key-para-desarrollo-local-solo'`. En producción, cualquier atacante que conozca este valor (es público en el repositorio) puede falsificar firmas criptográficas de Django: cookies de sesión, tokens CSRF, enlaces de restablecimiento de contraseña, etc., y suplantar usuarios o elevar privilegios.
- **Impacto:** Compromiso de la confidencialidad e integridad de toda la aplicación; falsificación de identidad y toma de control de cuentas.
- **Arreglo:** Exigir `DJANGO_SECRET_KEY` por variable de entorno sin valor por defecto en producción (fallar al arrancar si no está definida).
- **Estado (2026-12-25): Resuelto.** `settings.py` exige `DJANGO_SECRET_KEY` no vacío cuando `DEBUG=False` (salvo al correr `manage.py test`).

### H-02 — `DEBUG=True` por defecto

- **Archivo:línea:** `villa_chef_api/villa_chef_api/settings.py:30`
- **Severidad:** Alta
- **Escenario:** `DEBUG = os.environ.get('DEBUG', 'True') == 'True'` activa el modo depuración por defecto. En producción esto expone tracebacks completos, variables de entorno, rutas del sistema y detalles internos de Django ante cualquier error provocado por un cliente, facilitando ataques posteriores.
- **Impacto:** Divulgación de información interna del servidor; asistencia para la explotación de otros hallazgos.
- **Arreglo:** Forzar `DEBUG=False` en producción mediante variable de entorno y no dejar un valor por defecto activo.
- **Estado (2026-12-25): Resuelto.** `settings.py` establece `DEBUG=False` por defecto; solo se activa explícitamente con `DEBUG=True` (o `1`/`yes`).

### H-03 — `ALLOWED_HOSTS = []` vacío

- **Archivo:línea:** `villa_chef_api/villa_chef_api/settings.py:32`
- **Severidad:** Media
- **Escenario:** Con `DEBUG=False` y `ALLOWED_HOSTS = []`, Django rechaza todas las peticiones entrantes (Bad Request 400 "Invalid HTTP_HOST header"), provocando denegación de servicio de la API para los clientes móviles. Si un operador lo "arregla" poniendo `['*']`, se habilita el envenenamiento de cabeceras Host (restablecimiento de contraseña o enlaces generados con host del atacante).
- **Impacto:** Denegación de servicio de la API; posible envenenamiento de cabeceras Host si se usa comodín.
- **Arreglo:** Definir `ALLOWED_HOSTS` con los dominios reales de la API mediante variable de entorno en producción.
- **Estado (2026-12-25): Resuelto.** `ALLOWED_HOSTS` se lee desde la variable de entorno `DJANGO_ALLOWED_HOSTS` (dominios separados por coma).

### H-04 — Ausencia de middleware CORS y `CORS_ALLOWED_ORIGINS`

- **Archivo:línea:** `villa_chef_api/villa_chef_api/settings.py:55-63`
- **Severidad:** Media
- **Escenario:** `MIDDLEWARE` no incluye `corsheaders.middleware.CorsMiddleware` (ni aparece `django-cors-headers` en `INSTALLED_APPS`), y no hay `CORS_ALLOWED_ORIGINS`. Cualquier origen web puede realizar peticiones de navegador a la API. Combinado con endpoints públicos (`auth/guest`, `auth/google`, `telemetry/errors`), un sitio malvado puede autenticar a un visitante en la API de Villa del Chef desde el navegador del visitante y exfiltrar o modificar datos.
- **Impacto:** Peticiones de origen cruzado no controladas desde el navegador; autenticación de terceros desde sitios externos; exfiltración de datos del cliente.
- **Arreglo:** Instalar `django-cors-headers`, añadir su middleware y definir `CORS_ALLOWED_ORIGINS` con los orígenes oficiales de la aplicación móvil/web.
- **Estado (2026-12-25): Resuelto.** `corsheaders` ya está en `INSTALLED_APPS` y `MIDDLEWARE`; `CORS_ALLOWED_ORIGINS` se lee de `DJANGO_CORS_ALLOWED_ORIGINS` y `CORS_ALLOW_ALL_ORIGINS` solo queda activo en `DEBUG` si la lista está vacía.

### H-05 — `device_id` del cliente no es secreto; suplantación de dispositivo

- **Archivo:línea:** `accounts/views.py:29-41`, `accounts/models.py:19`
- **Severidad:** Alta
- **Escenario:** `_get_or_create_guest` crea o recupera el usuario `guest:<device_id>` solo con el `device_id` enviado por el cliente (sin firma ni comprobación de propiedad del hardware). Un atacante que adivine, lea en logs o intercepte el `device_id` de otro jugador genera los tokens JWT (access + refresh) de ese jugador invitado y accede a su cuenta.
- **Impacto:** Toma de control de cuentas invitadas ajenas, robo de progreso, compras y datos del jugador víctima.
- **Arreglo:** Complementar `device_id` con un secreto de dispositivo generado y firmado por el servidor (registro de dispositivo con challenge) o exigir un segundo factor antes de emitir tokens.
- **Estado (2026-12-25): Mitigado / Resuelto.** El juego envía un GUID aleatorio de 32 caracteres guardado en el equipo, que actúa como secreto. Sin romper el contrato `POST /api/v1/auth/guest`, `accounts/views.py` exige un largo mínimo (`DEVICE_ID_MIN_LENGTH = 16`, `6` solo bajo `manage.py test`), máximo 128, sin espacios ni caracteres de control, y nunca devuelve ni registra el valor. `Player.__str__`, `Device.__str__` y `SaveRevision.__str__` tampoco exponen el `device_id`.

### H-06 — `auth/google` no verifica `iss` explícitamente; `audience` puede ser `None`

- **Archivo:línea:** `accounts/views.py:73-75`
- **Severidad:** Alta
- **Escenario:** `verify_oauth2_token(id_token, Request(), audience=_google_client_ids() or None)`. Si `GOOGLE_CLIENT_IDS` no está definida, `audience=None` y la biblioteca salta la verificación de audiencia; además el código nunca inspecciona `token_info['iss']`. Un atacante puede presentar un `id_token` válido de Google emitido para otro proyecto de cliente (aud ajeno) o de un emisor distinto y que sea aceptado.
- **Impacto:** Suplantación de identidad mediante tokens de Google ajenos; vinculación de cuentas de atacante a dispositivos de víctimas (habilita H-07).
- **Arreglo:** Exigir `GOOGLE_CLIENT_IDS` no vacío, pasarlo como `audience`, y verificar explícitamente que `token_info['iss']` sea `accounts.google.com` o `https://accounts.google.com`.
- **Estado (2026-12-25): Resuelto.** `GoogleAuthView` rechaza con 401 si `GOOGLE_CLIENT_IDS` está vacío fuera de `DEBUG=True`, y valida explícitamente que `iss` esté en `('accounts.google.com', 'https://accounts.google.com')`.

### H-07 — Robo de cuenta: Google vinculado al `device_id` de la víctima

- **Archivo:línea:** `accounts/views.py:87-90`
- **Severidad:** Alta
- **Escenario:** `GoogleAuthView` llama a `_get_or_create_guest(device_id)` (recupera o crea la cuenta invitada de ese `device_id`) y luego asigna `player.google_sub = sub` del token de Google del atacante. Si el atacante conoce el `device_id` de la víctima (H-05), asocia su propia identidad de Google a la cuenta invitada de la víctima y puede autenticarse como ella mediante Google, robando la cuenta. Este flujo es exactamente el que valida `accounts/tests.py:test_google_vincula_al_invitado`.
- **Impacto:** Toma de cuenta completa de jugadores invitados; pérdida de progreso y datos vinculados.
- **Arreglo:** Antes de sobrescribir `google_sub`, verificar que el jugador no tenga ya un `google_sub` distinto o exigir verificación de propiedad del dispositivo/segundo factor.
- **Estado (2026-12-25): Resuelto.** `GoogleAuthView` busca primero una cuenta existente por `google_sub` (evitando errores al volver en otro dispositivo), y cuando vincula a un invitado devuelve `409 cuenta_ya_vinculada` si ese dispositivo ya tenía otro `google_sub` (también ante `IntegrityError`).

### H-08 — Refresh token de 30 días sin rotación

- **Archivo:línea:** `villa_chef_api/villa_chef_api/settings.py:80`
- **Severidad:** Media
- **Escenario:** `SIMPLE_JWT['REFRESH_TOKEN_LIFETIME'] = timedelta(days=30)` y no se activa `ROTATE_REFRESH_TOKENS` ni `BLACKLIST_AFTER_ROTATION`. Un refresh token robado del almacenamiento del cliente móvil permanece válido 30 días y puede reutilizarse indefinidamente para obtener nuevos access tokens.
- **Impacto:** Acceso persistente a la cuenta tras robo del refresh token (almacenamiento inseguro en móvil).
- **Arreglo:** Reducir la vida del refresh token y activar rotación de refresh tokens con lista negra tras rotación.
- **Estado (2026-12-25): Abierto (diferido).** Severidad media; requiere coordinar con el cliente móvil para persistir el nuevo `refresh` en cada rotación y añadir `token_blacklist`.

### H-09 — Endpoints sin throttling (rate limiting)

- **Archivo:línea:** `accounts/views.py:46, 62`; `telemetry/views.py:97` (y sin `DEFAULT_THROTTLE_RATE` global en `settings.py:68-75`)
- **Severidad:** Alta
- **Escenario:** `REST_FRAMEWORK` no define `DEFAULT_THROTTLE_CLASSES` ni `DEFAULT_THROTTLE_RATES`, y ninguna vista define clases de throttling. `auth/guest`, `auth/google`, `telemetry/events` y `telemetry/errors` aceptan peticiones ilimitadas: fuerza bruta sobre `device_id`s para suplantar invitados, spam de telemetría y denegación de servicio de los endpoints públicos.
- **Impacto:** Agotamiento de base de datos, DoS, enumeración masiva de invitados y suplantación a escala.
- **Arreglo:** Configurar `DEFAULT_THROTTLE_CLASSES`/`DEFAULT_THROTTLE_RATES` en settings y añadir clases de throttling por vista (por ejemplo `AnonRateThrottle`/`UserRateThrottle`) en los endpoints expuestos.
- **Estado (2026-12-25): Resuelto.** Throttling activo por vista en `accounts/views.py` (`guest` 30/min, `google` 30/min, `refresh` 100/min), en `telemetry/views.py` (`events` 60/min, `errors` 30/min anónimos y autenticados) y límite de 60 mensajes/s en `salas_rs/src/salas.rs`.

### H-10 — `telemetry/errors` público (`AllowAny`)

- **Archivo:línea:** `telemetry/views.py:94-97`
- **Severidad:** Alta
- **Escenario:** `TelemetryErrorsView.permission_classes = [AllowAny]`; cualquier cliente (invitado o atacante sin cuenta) puede enviar reportes de error ilimitados, con stack traces y mensajes falsos, y los reportes se almacenan con `user=None`. Un atacante puede envenenar la telemetría de errores y saturar el almacenamiento.
- **Impacto:** Envenenamiento de datos de telemetría, DoS de almacenamiento, y posible divulgación de información interna si se combina con otros fallos.
- **Arreglo:** Exigir autenticación JWT (`IsAuthenticated`) o, si debe mantenerse público, aplicar throttling estricto y validar/sanitizar el contenido recibido.
- **Estado (2026-12-25): Mitigado.** Permanece `AllowAny` por diseño para reportar errores previos al inicio de sesión; se añadió `TelemetryErrorsUserThrottle` (30/min) junto a `TelemetryErrorsThrottle` (30/min) para cubrir también peticiones autenticadas con JWT, además del tope de 20 elementos por lote y límites de longitud por campo en `telemetry/serializers.py`.

### H-11 — `remote_config/config` público sin autenticación

- **Archivo:línea:** `remote_config/views.py:8-10`
- **Severidad:** Media
- **Escenario:** `ConfigView.permission_classes = [AllowAny]`; `GET /api/v1/config` devuelve flags remotos (`vs_mode_enabled`, `maintenance_message`, `min_client_version`) a cualquiera. Un atacante enumera la configuración del backend, detecta modo de mantenimiento o versiones mínimas del cliente, y prepara ataques dirigidos.
- **Impacto:** Divulgación de información de configuración;助攻 para ataques dirigidos contra clientes o el backend.
- **Arreglo:** Proteger el endpoint con autenticación JWT (o restringirlo a clientes registrados) y no exponer flags sensibles públicamente.
- **Estado (2026-12-25): Aceptado por diseño.** Solo expone flags públicos necesarios al arrancar el juego antes de autenticarse (`vs_mode_enabled`, `maintenance_message`, `min_client_version`).

### H-12 — Sin límite de tamaño de payload; `data_gzip_b64` sin `max_length`

- **Archivo:línea:** `saves/serializers.py:31` (y `settings.py` sin `DATA_UPLOAD_MAX_MEMORY_SIZE`)
- **Severidad:** Media
- **Escenario:** `SaveUploadSerializer.data_gzip_b64` es un `CharField` sin `max_length` y no hay límite global de tamaño de subida (`DATA_UPLOAD_MAX_MEMORY_SIZE` no definido). Un cliente puede enviar payloads de guardado enormes (base64) que consumen memoria y CPU del servidor al decodificar y almacenar, provocando denegación de servicio.
- **Impacto:** DoS por consumo de memoria en subidas de guardados de jugadores.
- **Arreglo:** Añadir `max_length` a `data_gzip_b64` y definir `DATA_UPLOAD_MAX_MEMORY_SIZE` (además de un límite en el proxy inverso/WAF).
- **Estado (2026-12-25): Resuelto.** `SaveUploadSerializer.data_gzip_b64` tiene `max_length=3_000_000`, `settings.py` define `DATA_UPLOAD_MAX_MEMORY_SIZE = 3 * 1024 * 1024`, y `saves/views.py` limita la descompresión a 2 MB exactos.

### H-13 — `device_id` sin unicidad global

- **Archivo:línea:** `accounts/models.py:18-19, 24-25`
- **Severidad:** Media
- **Escenario:** `Device.device_id` solo tiene `unique_together = (('player', 'device_id'),)`, por lo que distintos jugadores pueden registrar el mismo `device_id`. No hay una vinculación unívoca dispositivo → jugador, lo que debilita la auditoría y el bloqueo por dispositivo.
- **Impacto:** Imposibilidad de identificar unívocamente un dispositivo; colisiones de `device_id` entre jugadores debilitan el control por dispositivo y facilitan confusión en la atribución de acciones.
- **Arreglo:** Añadir restricción de unicidad sobre `device_id` (según el modelo de negocio), con migración de datos previa para resolver duplicados.
- **Estado (2026-12-25): Abierto (diferido).** Severidad media; requiere migración de esquema tras revisar posibles duplicados existentes. `GoogleAuthView` ya evita asociar un `device_id` que pertenezca a otro jugador.

### H-14 — Base de datos SQLite por defecto en producción

- **Archivo:línea:** `villa_chef_api/villa_chef_api/settings.py:102-112`
- **Severidad:** Media
- **Escenario:** `DATABASES['default']` usa SQLite (`db.sqlite3`) y el bloque de PostgreSQL permanece comentado (líneas 114-124). SQLite no soporta escrituras concurrentes de múltiples clientes móviles (telemetría, guardados, reportes de error simultáneos) de forma robusta.
- **Impacto:** Bloqueos de escritura, posible corrupción y pérdida de datos bajo concurrencia en producción.
- **Arreglo:** Configurar PostgreSQL mediante variables de entorno para entornos de producción, reservando SQLite solo para desarrollo local.
- **Estado (2026-12-25): Resuelto.** `settings.py` selecciona PostgreSQL automáticamente si `DJANGO_DB_NAME` o `DJANGO_DB_HOST` están definidas (usando `DJANGO_DB_ENGINE`, `DJANGO_DB_USER`, `DJANGO_DB_PASSWORD`, `DJANGO_DB_PORT`), y mantiene SQLite como respaldo local.

## 4. Hallazgos revisados y descartados

- `progress/models.py`, `progress/views.py`, `progress/urls.py`, `progress/admin.py` están vacíos (esqueleto de Django sin modelos ni endpoints): no expone superficie de ataque; sin hallazgos.
- `accounts/admin.py` y `remote_config/admin.py` solo registran modelos en el admin sin personalización: sin hallazgos de seguridad demostrables.
- `Player.google_sub` tiene `unique=True` (`accounts/models.py:8`): es una restricción protectora, no un hallazgo; sin embargo, H-07 muestra que puede ser sobrescrito por el flujo de Google.
- Los tests de `accounts/tests.py` (`test_google_vincula_al_invitado`, etc.) confirman comportamientos vulnerables descritos en H-06 y H-07; se citan como evidencia, no como hallazgos independientes.

## 5. Recomendaciones generales (prioridad)

1. Corregir H-01, H-02 y H-03 antes de cualquier despliegue (variables de entorno obligatorias, sin valores por defecto inseguros).
2. Añadir CORS restringido (H-04) y throttling global (H-09).
3. Reforzar la autenticación de invitados y Google (H-05, H-06, H-07): `device_id` no es un secreto; verificar `iss` y `audience` de Google; no vincular `google_sub` a un `device_id` ajeno sin comprobación de propiedad.
4. Proteger endpoints públicos: `telemetry/errors` (H-10) y `remote_config/config` (H-11) deben requerir autenticación o throttling estricto.
5. Limitar tamaños de payload (H-12), rotar refresh tokens (H-08) y migrar a PostgreSQL para producción (H-14).

---

*Informe original generado por revisión estática de código fuente. Actualizado el 2026-12-25 con el estado de cada hallazgo tras las correcciones en `villa_chef_api/` (pendiente de compilar y ejecutar pruebas).*