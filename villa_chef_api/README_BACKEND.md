# Villa del Chef — Backend Django (README_BACKEND.md)

Proyecto: `D:\escritorio\juego creado\My project\villa_chef_api`

Backend Django 5.2 con Django REST Framework y `djangorestframework-simplejwt`.
Sirve la API `api/v1/` consumida por el cliente móvil (Unity/Android/iOS) de Villa del Chef.

---

## 1. Levantar el servidor local

Desde la carpeta del proyecto Django (`villa_chef_api/`), con el entorno virtual activado:

```powershell
# Windows (PowerShell)
.\.venv\Scripts\Activate.ps1
python manage.py runserver
```

Sin activar el venv (invocando el intérprete directamente):

```powershell
.\.venv\Scripts\python.exe manage.py runserver
```

El servidor queda escuchando en `http://127.0.0.1:8000/`.

### Comandos útiles

| Comando | Qué hace |
|---------|----------|
| `python manage.py check` | Verifica que la configuración está bien (0 problemas esperados) |
| `python manage.py makemigrations accounts remote_config` | Genera migraciones al crear modelos nuevos |
| `python manage.py migrate` | Aplica migraciones a la base de datos (SQLite por defecto: `db.sqlite3`) |
| `python manage.py test` | Ejecuta todos los tests de todas las apps |
| `python manage.py test accounts remote_config` | Ejecuta solo los tests de estas dos apps |
| `python manage.py createsuperuser` | Crea un superusuario para entrar al admin de Django (`/admin`) |

---

## 2. Variables de entorno

Se leen desde `os.environ` (no se usa `.env` automático; cárgalas tú antes de correr el servidor o agrégalas al entorno de despliegue).

| Variable | Valor por defecto | Descripción |
|----------|-------------------|-------------|
| `DJANGO_SECRET_KEY` | *(obligatorio en producción)* | Clave secreta de Django |
| `DEBUG` | `True` | Modo depuración |
| `GOOGLE_CLIENT_IDS` | `""` | Lista separada por comas de Client IDs de Google OAuth (Android/Web/iOS). Si está vacía, `audience=None` al verificar el `id_token` |
| `DATABASE_URL` | *(no usada)* | Postgres está comentado en `settings.py`; se usa SQLite por defecto |

Ejemplo en PowerShell:

```powershell
$env:DJANGO_SECRET_KEY = "tu-clave-secreta-aqui"
$env:DEBUG = "True"
$env:GOOGLE_CLIENT_IDS = "TU_CLIENT_ID.apps.googleusercontent.com"
.\.venv\Scripts\python.exe manage.py runserver
```

---

## 3. Endpoints implementados (Paso 2)

Todas las rutas están bajo `api/v1/` (ver `villa_chef_api/urls.py`).

### `POST /api/v1/auth/guest`

Autenticación de invitado anónima vinculada a un dispositivo. Crea (o reutiliza) el usuario `guest:<device_id>`, su `Player` y el registro `Device`, y devuelve tokens JWT.

**Request**
```json
{ "device_id": "abc123-def456" }
```

**Respuesta (200)**
```json
{ "access": "<access_token>", "refresh": "<refresh_token>" }
```

**Respuesta (400)** cuando falta `device_id`:
```json
{ "error": { "code": "device_id_requerido", "detail": "Falta device_id" } }
```

### `POST /api/v1/auth/google`

Verifica un `id_token` de Google OAuth, vincula `google_sub` al invitado del mismo `device_id` y devuelve tokens.

**Request**
```json
{ "id_token": "<google_id_token>", "device_id": "abc123-def456" }
```

**Respuesta (200)** igual que guest: `{ access, refresh }`.

**Respuestas de error**
- 400 `{ "error": { "code": "campos_requeridos", ... } }` si faltan `id_token` o `device_id`.
- 401 `{ "error": { "code": "id_token_invalido", ... } }` si el token no se verifica o no tiene `sub`.

### `POST /api/v1/auth/refresh`

Refresca el access token usando el refresh token (vista `TokenRefreshView` de simplejwt).

**Request**
```json
{ "refresh": "<refresh_token>" }
```

**Respuesta (200)**
```json
{ "access": "<nuevo_access_token>" }
```

### `GET /api/v1/config`

Configuración remota (singleton). **Sin autenticación** (`AllowAny`): la lee el cliente al arrancar para saber si mostrar el modo VS, mensaje de mantenimiento y versión mínima del cliente.

**Respuesta (200)**
```json
{
  "vs_mode_enabled": false,
  "maintenance_message": "",
  "min_client_version": "0.1.0"
}
```

La fila se fuerza a `pk=1` (`RemoteConfig.load()` usa `get_or_create`), por lo que siempre existe una sola fila y `RemoteConfig.objects.count()` es siempre 1.

---

## 4. Modelos implementados

### `accounts` (`accounts/models.py`)
- **Player**: 1:1 con `User`; `google_sub`, `display_name`, `created_at`, `last_seen_at`.
- **Device**: FK a `Player`; `device_id`, `platform`, `app_version`, `last_seen_at`; `unique_together(player, device_id)`.

### `remote_config` (`remote_config/models.py`)
- **RemoteConfig**: singleton (`pk=1` forzado en `save`, `load()` con `get_or_create`); `vs_mode_enabled`, `maintenance_message`, `min_client_version`, `updated_at`.

Ambos modelos están registrados en el admin (`accounts/admin.py`, `remote_config/admin.py`).

---

## 5. Pruebas automatizadas

`accounts/tests.py` y `remote_config/tests.py` usan `django.test.TestCase` y cubren:

- **accounts**: creación/reutilización de invitado, `device_id` faltante (400), Google con vinculación al invitado, `id_token` faltante (400) e inválido (401), refresh token válido.
- **remote_config**: valores por defecto de `GET /config`, comportamiento singleton (una sola fila), valores modificados en BD.

Ejecutar:

```powershell
.\.venv\Scripts\python.exe manage.py test accounts remote_config
```

Resultado esperado: `OK` (10 tests). Para correr toda la suite:

```powershell
.\.venv\Scripts\python.exe manage.py test
```

---

## 6. Admin de Django

Crear superusuario para entrar en `http://127.0.0.1:8000/admin`:

```powershell
.\.venv\Scripts\python.exe manage.py createsuperuser
```

Desde el admin se gestionan `Player`, `Device` y `RemoteConfig`.

---

## 7. Estructura de apps

| App | Estado | URLs |
|-----|--------|------|
| `accounts` | Implementado | `auth/guest`, `auth/google`, `auth/refresh` |
| `remote_config` | Implementado | `config` (GET) |
| `saves` | Pendiente (urls vacías) | — |
| `telemetry` | Pendiente (urls vacías) | — |
| `progress` | Pendiente (urls vacías) | — |

Todas incluidas bajo `path('api/v1/', include(...))` en `villa_chef_api/urls.py`.

---

## 8. Base de datos

Por defecto SQLite (`db.sqlite3` en la raíz del proyecto Django). Hay una configuración de Postgres comentada en `settings.py` activable con variables de entorno (`DATABASE_URL` o variables individuales `DB_*`) si se requiere en producción.
