# Villa del Chef — Backend Django + Rust

Backend de Villa del Chef (`villa_chef_api/`) con Django 5.2, DRF, SimpleJWT, Channels/Daphne y el módulo Rust `salas_rs` (PyO3) para las salas multijugador en tiempo real.

| App / módulo | Función | Rutas principales |
|--------------|---------|-------------------|
| `accounts` | Pase de invitado, Google OAuth y refresh JWT | `POST /api/v1/auth/guest`, `auth/google`, `auth/refresh`; `DELETE /api/v1/account` borra la cuenta |
| `remote_config` | Flags públicos de arranque | `GET /api/v1/config` |
| `saves` | Guardado en la nube (hasta 2 MB, 5 revisiones) | `GET/PUT/POST /api/v1/save`, `save/meta`, `save/history` |
| `telemetry` | Eventos (JWT) y errores agrupados (público con límite) | `POST /api/v1/telemetry/events`, `telemetry/errors` |
| `progress` | Ranking público y WebSocket de ranking en vivo | `GET /api/v1/public/leaderboard`, `characters`, `summary`; `POST /api/v1/progress/level`; `ws/ranking/` |
| `matches` + `salas_rs` | Relay WebSocket de partidas (2 chefs por sala), resultados y ranking del VS | `ws/match/?token=ACCESS_JWT`; `GET /api/v1/public/vs-leaderboard?period=week\|all`, `GET /api/v1/matches/me` |
| `social` | Amigos por código, mensajes, bloqueos, reportes y llamadas por voz | `GET/PATCH /api/v1/social/me`, `friends`, `requests`, `blocks`, `messages`, `reports`, `ws/social/?token=ACCESS_JWT` |
| `web` | Portada pública | `GET /` |

> **Importante:** Las salas y conexiones de `ws/match/` viven en la memoria de **un solo proceso** Python/Daphne. No escales a varios workers sin mover ese estado a un almacén compartido.

### Cómo se guarda un Chef VS Chef
1. Al terminar, cada equipo manda `{"t":"result","mine":ventas,"theirs":ventas_del_rival,"won":true|false}`.
2. Rust lo acepta solo si los dos dicen lo mismo, si pasaron 150 s desde que entró el segundo chef y si gana quien ganó más rondas. `mine` y `theirs` traen las ventas de las 2 rondas de tablero. Una ronda con 5 % o menos de diferencia no la gana nadie. Si quedan iguales puede ganar cualquiera: hubo pelea.
3. Django lo guarda y responde a cada uno `{"t":"final","wins":n,"losses":n}`. Si no coinciden, manda el error `resultado_distinto` y no guarda nada.

Límites: si alguien se va antes de terminar, la partida no se guarda. Dos equipos modificados que se pongan de acuerdo todavía pueden inventar un resultado.

---

## 1. Iniciarlo en Windows (PowerShell)

Desde `villa_chef_api/`:

```powershell
# 1. Activar entorno virtual
.\.venv\Scripts\Activate.ps1

# 2. Compilar e instalar el módulo Rust salas_rs dentro del venv
cd salas_rs
maturin develop
cd ..

# 3. Variables para desarrollo local (DEBUG viene en False por defecto)
$env:DEBUG = "True"

# 4. Aplicar migraciones y levantar el servidor (HTTP + WebSocket con Daphne)
python manage.py migrate
python manage.py runserver
```

El servidor escucha en `http://127.0.0.1:8000/`.

---

## 2. Correr las dos clases de pruebas

### Pruebas de Rust (`salas_rs`)
```powershell
cd salas_rs
cargo test
```

### Pruebas de Django (`accounts`, `remote_config`, `saves`, `telemetry`, `progress`, `web`, `matches`)
Con el `.venv` activo (y `salas_rs` ya compilado con `maturin develop`):
```powershell
.\.venv\Scripts\python.exe manage.py test
```

---

## 3. Variables de entorno

| Variable | Por defecto | Uso |
|----------|-------------|-----|
| `DJANGO_SECRET_KEY` | *(obligatoria si `DEBUG=False`)* | Clave de firma de Django y JWT |
| `DEBUG` | `False` | `True` solo en desarrollo local |
| `DJANGO_ALLOWED_HOSTS` | `""` | Dominios permitidos separados por coma |
| `DJANGO_CORS_ALLOWED_ORIGINS` | `""` | Orígenes CORS permitidos separados por coma (en `DEBUG` sin valor se permiten todos) |
| `GOOGLE_CLIENT_IDS` | `""` | Client IDs de Google OAuth separados por coma (obligatorio fuera de `DEBUG`) |
| `DJANGO_DB_NAME` | *(sin definir)* | Si se define (o `DJANGO_DB_HOST`), usa PostgreSQL; si no, SQLite (`db.sqlite3`) |
| `DJANGO_DB_HOST` | `localhost` | Host de PostgreSQL |
| `DJANGO_DB_PORT` | `5432` | Puerto de PostgreSQL |
| `DJANGO_DB_USER` | `villa_chef` | Usuario de PostgreSQL |
| `DJANGO_DB_PASSWORD` | `""` | Contraseña de PostgreSQL |
| `DJANGO_DB_ENGINE` | `django.db.backends.postgresql` | Motor de base de datos cuando se usa Postgres |

---

## 4. Publicarlo con Docker

El `Dockerfile` usa dos etapas: primero compila `salas_rs` con `maturin`, luego arma una imagen Python mínima que ejecuta **Daphne con un solo proceso** y un usuario sin privilegios (`app`).

```powershell
# Construir imagen (desde villa_chef_api/)
docker build -t villa-chef-api .

# Ejecutar migraciones en producción (usando Postgres por variables de entorno)
docker run --rm `
  -e DJANGO_SECRET_KEY="CAMBIAR_POR_CLAVE_LARGA" `
  -e DJANGO_ALLOWED_HOSTS="api.ejemplo.com" `
  -e DJANGO_DB_NAME="villa_chef" `
  -e DJANGO_DB_HOST="db.ejemplo.com" `
  -e DJANGO_DB_USER="villa_chef" `
  -e DJANGO_DB_PASSWORD="CAMBIAR_POR_CLAVE_BD" `
  villa-chef-api python manage.py migrate

# Levantar el servidor en el puerto 8000 (un solo proceso)
docker run -d --name villa-chef-api -p 8000:8000 `
  -e DJANGO_SECRET_KEY="CAMBIAR_POR_CLAVE_LARGA" `
  -e DJANGO_ALLOWED_HOSTS="api.ejemplo.com" `
  -e DJANGO_CORS_ALLOWED_ORIGINS="https://ejemplo.com" `
  -e GOOGLE_CLIENT_IDS="TU_CLIENT_ID.apps.googleusercontent.com" `
  -e DJANGO_DB_NAME="villa_chef" `
  -e DJANGO_DB_HOST="db.ejemplo.com" `
  -e DJANGO_DB_USER="villa_chef" `
  -e DJANGO_DB_PASSWORD="CAMBIAR_POR_CLAVE_BD" `
  villa-chef-api
```

Si no defines `DJANGO_DB_NAME` ni `DJANGO_DB_HOST`, usará SQLite dentro del contenedor (útil solo para pruebas rápidas, no para producción).

---

## 5. Estado de seguridad

Revisa [AUDITORIA_SEGURIDAD.md](AUDITORIA_SEGURIDAD.md) para el detalle y estado de cada hallazgo (H-01 a H-14).
