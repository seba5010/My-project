# Villa del Chef — Backend Django + Rust

Backend de Villa del Chef (`villa_chef_api/`) con Django 5.2, DRF, SimpleJWT, Channels/Daphne y el módulo Rust `salas_rs` (PyO3) para las salas multijugador en tiempo real.

| App / módulo | Función | Rutas principales |
|--------------|---------|-------------------|
| `accounts` | Pase de invitado, Google OAuth y refresh JWT | `POST /api/v1/auth/guest`, `auth/google`, `auth/refresh`; `DELETE /api/v1/account` borra la cuenta |
| `remote_config` | Flags públicos de arranque | `GET /api/v1/config` |
| `contenido` | Escenarios y novedades publicados desde el panel ([guía](CONTENIDO.md)) | `GET /api/v1/contenido/manifiesto`, `/panel/contenido/` |
| `saves` | Guardado en la nube (hasta 2 MB, 5 revisiones) | `GET/PUT/POST /api/v1/save`, `save/meta`, `save/history` |
| `telemetry` | Eventos (JWT) y errores agrupados (público con límite) | `POST /api/v1/telemetry/events`, `telemetry/errors` |
| `progress` | Ranking público y WebSocket de ranking en vivo | `GET /api/v1/public/leaderboard`, `characters`, `summary`; `POST /api/v1/progress/level`; `ws/ranking/` |
| `matches` + `salas_rs` | Relay WebSocket de partidas (2 chefs por sala), resultados y ranking del VS | `ws/match/?token=ACCESS_JWT`; `GET /api/v1/public/vs-leaderboard?period=week\|all`, `GET /api/v1/matches/me` |
| `social` | Amigos por código, mensajes, bloqueos, reportes y llamadas por voz | `GET/PATCH /api/v1/social/me`, `friends`, `requests`, `blocks`, `messages`, `reports`, `ws/social/?token=ACCESS_JWT` |
| `stats` | Estadísticas acumuladas por jugador y actividad diaria (Chile) | `POST /api/v1/stats` (JWT, 12/min) |
| `panel` | Panel privado de administración y métricas en vivo (sin CDN) | `GET /panel/`, `/panel/entrar/`, `POST /panel/salir/`, `GET /panel/datos/`, `/panel/jugador/ID/` |
| `web` | Portada pública | `GET /` |

> **Importante:** Las salas y conexiones de `ws/match/` viven en la memoria de **un solo proceso** Python/Daphne. No escales a varios workers sin mover ese estado a un almacén compartido.

### Cómo se guarda un Chef VS Chef
1. Al terminar, cada equipo manda:
   `{"t":"result","mine":[...],"theirs":[...],"won":true|false,"draw":false,"mode":"completo"}`
   (`draw` es opcional, `false` por defecto; `mode` es opcional, `"completo"` por defecto, valores válidos: `"completo"`, `"conecta3"`, `"pelea"`).
2. Rust (`salas_rs`) valida que ambos manden lo mismo cruzado (`mine` de uno = `theirs` del otro, mismo `mode` y `draw`; si `draw=true`, `won` debe ser `false` en ambos; si `draw=false`, `won` debe ser distinto):
   - `completo`: exactamente 2 ventas por lado, mínimo 150 s. Empate (`draw=true`) solo si las rondas de tablero quedaron iguales (regla del 5 %).
   - `conecta3`: 2 o 3 ventas por lado de igual largo, mínimo 150 s. Gana quien tenga más rondas; si empatan en rondas y los totales difieren > 5 %, gana el mayor total; si difieren <= 5 %, puede ser `draw` o desempate.
   - `pelea`: exactamente 1 número por lado (asaltos ganados entre 0 y 2), mínimo 20 s. Puede ser `draw` o desempate solo si los asaltos son iguales.
3. Django lo guarda en `Match` (con `mode` y `fight`) y `MatchPlayer` (con `draw`). El mensaje final responde `{"t":"final","wins":n,"losses":n,"draws":n}` contando solo el modo `completo` (al igual que `vs-leaderboard`); `record_for` y `/api/v1/matches/me` cuentan todos los modos. Los empates no suman como derrotas. Si no coinciden, manda el error `resultado_distinto` y no guarda nada.

### Estadísticas de jugador (`POST /api/v1/stats`)
- Requiere JWT y tiene límite de 12 peticiones por minuto por usuario.
- El cliente envía `session_id` y los totales acumulados (`play_seconds`, `money_earned`, `money_spent`, `money_now`, `level`, `xp`, `day`, `customers_served`, `dishes_cooked`, `vs_cpu_wins`, `vs_cpu_losses`, `vs_cpu_draws`, `character_id`, `client_version`, `platform`).
- El servidor calcula la diferencia respecto al último reporte y la suma a `DailyActivity` del día actual en hora de Chile (`America/Santiago`), acotando el tiempo sumado al tiempo real transcurrido + 120 s (salvo en el primer reporte). Si el total baja, solo suma el nuevo total cuando cambia `session_id`.

### Panel de administrador (`/panel/`)
- Solo accesible en `/panel/` para usuarios activos con `is_superuser=True` o `is_staff=True` pertenecientes al grupo `Administradores`.
- Para crear el primer administrador desde `villa_chef_api/`:
  ```powershell
  python manage.py createsuperuser
  # o para habilitar a un usuario existente:
  python manage.py hacer_administrador NOMBRE_USUARIO
  ```
- Incluye inicio de sesión propio en `/panel/entrar/` (límite de 5 intentos fallidos cada 15 minutos por IP y usuario, 20 por IP y 30 por usuario), cierre por `POST /panel/salir/`, actualización automática cada 10 s vía `/panel/datos/` y ficha por jugador en `/panel/jugador/ID/`. Nunca muestra correos de jugadores.
- Con `PANEL_PROXIES_CONFIABLES=0` (por defecto) la IP se toma solo de `REMOTE_ADDR`; si es `N > 0`, se toma el valor número `N` contando desde la derecha de `X-Forwarded-For`.
- **Importante sobre caché:** si el caché configurado es `LocMemCache` (el valor por defecto en memoria de Django), con varios procesos cada worker lleva su propia cuenta de intentos por separado. Para compartir el límite entre varios procesos, configura un backend de caché compartido (por ejemplo, Redis).

Límites: si alguien se va antes de terminar, la partida no se guarda. Dos equipos modificados que se pongan de acuerdo todavía pueden inventar un resultado.

---

### Registro de errores de celulares y PC
- El juego compilado manda a `POST /api/v1/telemetry/errors` los errores, los cierres de golpe y los avisos de poca memoria. No corre en el editor.
- Panel: `/panel/errores/` (filtros, detalle, estado y nota, botón "Descargar para reparar"). El menú muestra cuántos hay nuevos.
- Un error "arreglado" que vuelve a llegar desde esa versión o una mayor pasa a "nuevo" y queda marcado "volvió".
- La huella del grupo ignora números, ids y direcciones.
- Por grupo se guardan las últimas 20 apariciones, a lo más 90 días. Se borran solas al entrar informes (una vez al día) o con `python manage.py limpiar_registros`.
- Al actualizar el servidor hay que correr `python manage.py migrate` (migración `telemetry/0002`).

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
| `MEDIA_ROOT` | `villa_chef_api/media` | Carpeta de las imágenes subidas desde el panel |
| `MEDIA_URL` | `/media/` | Dirección pública de esas imágenes (con `DEBUG=False` las sirve el servidor web) |
| `PANEL_PROXIES_CONFIABLES` | `0` | Proxies confiables delante del panel para `X-Forwarded-For` (`0` = solo `REMOTE_ADDR`) |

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
