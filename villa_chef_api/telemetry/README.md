# Telemetría — Villa del Chef (API v1)

App Django que recibe lotes de eventos y errores del cliente Unity. Todas las
rutas se incluyen en el proyecto bajo el prefijo `/api/v1/`.

## Endpoints

| Método | Ruta | Autenticación | Límite | Descripción |
|---|---|---|---|---|
| POST | `/api/v1/telemetry/events` | Requerida (`Authorization: Bearer <jwt>`) | hasta **100** eventos por lote | Guarda eventos de juego (sesiones, tutorial, nivel, recetas, etc.). |
| POST | `/api/v1/telemetry/errors` | **No requerida** (invitados pueden reportar) | hasta **20** errores por lote | Agrupa errores repetidos y acumula un contador. |

Las mismas rutas con barra final (`.../events/`, `.../errors/`) también son
válidas, para evitar redirecciones en peticiones POST.

### Cuerpo de la petición

Se aceptan dos formas equivalentes: un objeto con la clave del lote, o una
lista suelta.

```json
{
  "events": [
    {
      "name": "session_start",
      "ts": "2026-12-21T10:30:00Z",
      "props": { "level": 3, "day": 12 },
      "session_id": "abc-123",
      "client_version": "1.4.0",
      "platform": "android"
    }
  ]
}
```

```json
{
  "errors": [
    {
      "message": "NullReferenceException en Cocina",
      "stack": "NullReferenceException...\n  en ChefController.Cook()\n  en KitchenStation.Update()",
      "scene": "02_Restaurant",
      "client_version": "1.4.0",
      "platform": "android",
      "device_model": "Pixel 7",
      "ts": "2026-12-21T10:30:00Z"
    }
  ]
}
```

Campos:

- **Eventos**: `name` y `ts` y `session_id` obligatorios; `props` (JSON, por
  defecto `{}`), `client_version` y `platform` opcionales.
- **Errores**: `message` y `ts` obligatorios; `stack`, `scene`,
  `client_version`, `platform` y `device_model` opcionales (cadena vacía por
  defecto). `ts` sin zona horaria se normaliza al huso configurado.
- Los timestamps se envían en ISO 8601.

### Respuestas

- Éxito (201): `{"accepted": 100}` para eventos;
  `{"accepted": 20, "groups": 3}` para errores (`groups` = cantidad de errores
  únicos tras agrupar).
- Error (400), siempre con la forma canónica `{"error": code, "detail": ...}`:
  - `batch_too_large`: el lote supera el máximo (100 eventos / 20 errores).
  - `invalid_payload`: falta la clave del lote o no es una lista.
  - `validation_error`: algún elemento del lote no cumple el contrato; `detail`
    contiene los errores por campo e índice.
- Sin autenticación en `events`: 401. En `errors`, un token Bearer inválido
  también se rechaza con 401; si no se envía token, se acepta como invitado.

## Agrupación de errores

Cada error se identifica con un `fingerprint` SHA-256 calculado a partir del
mensaje normalizado (espacios colapsados, máximo 2000 caracteres) y de las
**3 primeras líneas no vacías** del stack. Los errores con la misma huella se
agrupan en una sola fila `ErrorReport`:

- `count`: número de reportes acumulados (se incrementa en cada lote).
- `first_seen` / `last_seen`: primera y última vez que el servidor lo vio.
- `ts`: timestamp del último reporte recibido del cliente.
- `message`, `stack`, `scene`, `client_version`, `platform`, `device_model`:
  datos del último reporte del grupo.
- `user`: se vincula al usuario autenticado cuando el cliente envía JWT; los
  reportes de invitados quedan con `user = NULL`.

## Administración

En `/admin/`:

- **Error reports**: listado ordenado por `count` descendente, filtros por
  plataforma, versión de cliente, escena y modelo de dispositivo; búsqueda por
  mensaje, stack, huella, escena, dispositivo y versión; jerarquía de fechas por
  `last_seen`.
- **Telemetry events**: listado por fecha, filtros por nombre/plataforma/versión
  y búsqueda por nombre de evento e identifier de sesión.

## Pruebas y verificación

La suite `telemetry/tests.py` usa `django.test.TestCase`, crea un usuario de
`django.contrib.auth` y autentica con un access token de
`rest_framework_simplejwt`. Cubre autenticación, lotes en el límite, rechazo
por exceder el límite, errores de validación, agrupación con contador,
asociación de usuario, payloads sueltos y el admin de errores.

### Corrección aplicada a la suite (`test_anonymous_batch_of_20_is_accepted`)

El test enviaba 20 errores con el mismo mensaje por un error de tecleo:
`message='Fallo {}".format(i)'` dejaba la llamada `.format(i)` **dentro** de la
cadena, así que los 20 mensajes eran idénticos. Como el backend agrupa por
huella (`message` + 3 primeras líneas del stack), los 20 errores caían en un
solo grupo y `groups` daba `1` en lugar de `20` (`1 != 20`).

Se corrigió la línea a `message='Fallo {}'.format(i)` para que cada error tenga
un mensaje distinto y, por tanto, una huella distinta. Ahora el test verifica
correctamente que un lote anónimo de 20 errores únicos produce `accepted = 20`,
`groups = 20` y 20 filas `ErrorReport`. **El agrupamiento por huella en
`views.py` / `models.py` no se modificó**: sigue siendo el comportamiento
pedido (errores repetidos se agrupan en una sola fila con `count` acumulado).

La migración inicial `migrations/0001_initial.py` está incluida. Desde
`villa_chef_api/` y con el entorno virtual del proyecto:

```powershell
& '.\.venv\Scripts\python.exe' manage.py makemigrations telemetry
& '.\.venv\Scripts\python.exe' manage.py migrate
& '.\.venv\Scripts\python.exe' manage.py check
& '.\.venv\Scripts\python.exe' manage.py test telemetry
```
