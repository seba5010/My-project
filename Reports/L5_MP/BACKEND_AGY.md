# Informe de Backend — Villa del Chef (`BACKEND_AGY.md`)

> **Estado:** Todos los cambios están **pendientes de compilar y ejecutar pruebas** (en este modo no hay consola). No se tocó `db.sqlite3`, no se usó git, no se agregaron dependencias en `salas_rs/Cargo.toml`, no se implementaron `result` ni `final`, y no se modificó ninguna de las 63 pruebas existentes de Django.

---

## 1. Errores encontrados y corregidos en `salas_rs` y `matches`

### `villa_chef_api/salas_rs/src/salas.rs` y `lib.rs`

1. **Salas colgadas sin expiración ni limpieza** (`salas.rs:15-18,47,56-120,123-132,175-179,292-310`; `lib.rs:29-32`)
   - *Problema:* Una sala creada sin rival o una partida abandonada sin `disconnect` quedaba abierta indefinidamente en memoria, junto con las entradas de `jugadores`.
   - *Arreglo:* Se agregó `ultima_actividad` a `Sala`, constantes `TTL_ESPERA` (600 s), `TTL_INACTIVA` (1800 s) e `INTERVALO_LIMPIEZA` (30 s), y el método `Salas::limpiar(ahora)` (también expuesto en `Gestor.limpiar`). Se invoca automáticamente desde `recibir` cada 30 s o al alcanzar `max_salas`. Al expirar una sala sin rival se avisa `error(sin_sala)` al anfitrión; si tenía dos jugadores se envía `peer_left` a ambos. Las acciones `create`, `join`, `pkt` y `ping` renuevan `ultima_actividad`. En `recibir`, si `yo` reemplazó o cerró su propia sala vencida (`create`/`leave`/`pkt`), se omite el aviso duplicado hacia `yo`.
   - *Pruebas:* `sala_colgada_sin_rival_expira`, `sala_activa_sin_actividad_expira_y_avisa_a_ambos`, `actividad_mantiene_la_sala_viva` (`salas.rs:434-483`).

2. **Ráfagas de mensajes gigantes saltaban el límite de tasa y primera ventana corta si `ahora < 1.0`** (`salas.rs:50-54,134-155`)
   - *Problema:* El chequeo `texto.len() > MAX_BYTES` ocurría antes del conteo de 60 mensajes/s, permitiendo spam ilimitado de payloads > 70 KB. Además `Jugador` derivaba `Default`, dejando `segundo = 0.0` (si `ahora = 0.2`, la primera ventana se reiniciaba en `1.0`).
   - *Arreglo:* Se inicializa `Jugador.segundo` con `ahora` y se valida la tasa (`MAX_POR_SEGUNDO`) antes del tamaño (`MAX_BYTES`).
   - *Prueba:* `mensajes_gigantes_cuentan_para_el_limite_de_tasa` (`salas.rs:497-506`).

3. **Sin límite de salas abiertas** (`salas.rs:15,60,75-81,196-198`)
   - *Problema:* No había tope en `self.salas`, permitiendo crecimiento de memoria sin límite.
   - *Arreglo:* `MAX_SALAS = 5_000` (configurable en tests con `Salas::con_max_salas`). Al llenarse, `recibir` intenta `limpiar(ahora)` y `crear` responde `error(sala_llena)`.
   - *Prueba:* `limite_de_salas_y_recuperacion` (`salas.rs:485-495`).

4. **Códigos con guiones o espacios rechazados** (`salas.rs:223-228`)
   - *Problema:* `OnlineRelayTransport.NormalizarCodigo` quita espacios y guiones, pero `salas_rs` solo hacía `trim()`.
   - *Arreglo:* `unirse` elimina cualquier espacio en blanco y `-` antes de pasar a mayúsculas ASCII. También verifica expiración directa de la sala objetivo (`salas.rs:229-243`).
   - *Prueba:* `codigo_con_guion_y_espacios_funciona` (`salas.rs:508-515`).

### `villa_chef_api/matches/consumers.py`

5. **Carreras al enviar e inversión de orden (`peer_left` antes de `joined`)** (`consumers.py:23-61,76-94`)
   - *Problema:* `_repartir` hacía `await conexion.send(...)` directo sin cola ni candado por conexión; dos corrutinas podían solapar `send()` o entregar `peer_left` antes de `joined` si el anfitrión se desconectaba durante la entrada del rival.
   - *Arreglo:* Cada `MatchConsumer` tiene `_cola = deque()` y `_envio_lock = asyncio.Lock()`. `_repartir` encola todos los mensajes síncronamente antes del primer `await` y luego vacía cada cola bajo `_envio_lock`.
   - *Pruebas:* `test_anfitrion_se_va_mientras_otro_entra_mantiene_orden` y `test_envios_concurrentes_no_se_cruzan` (`matches/tests.py`).

6. **Envío a una conexión ya cerrada** (`consumers.py:50-61,80-104`)
   - *Problema:* Si `send()` lanzaba excepción por socket cerrado, la corrutina abortaba, dejaba la sala colgada y podía no notificar al rival.
   - *Arreglo:* `_vaciar_cola` comprueba que `_conexiones.get(self.channel_name) is self` antes de cada envío y captura `Exception` (sin capturar `CancelledError`). Al fallar, limpia la cola, quita la conexión de `_conexiones`, llama `_salas.salir(...)` para encolar `peer_left` al rival y cierra la conexión rota al final. `receive` y `disconnect` también validan identidad en `_conexiones`.
   - *Prueba:* `test_envio_a_conexion_ya_cerrada_limpia_sala_y_avisa_al_rival` (`matches/tests.py`).

7. **Sin límite de conexiones ni de cola de salida** (`consumers.py:14-16,36-42,73-75`)
   - *Problema:* Un cliente lento o un exceso de conexiones podía agotar la memoria del proceso.
   - *Arreglo:* `MAX_CONEXIONES = 10_000` (cierra con código `1013`) y `MAX_COLA = 128` (expulsa la conexión atascada, ejecuta `_salas.salir` y avisa al rival).
   - *Prueba:* `test_limite_de_conexiones_rechaza_con_1013` (`matches/tests.py`).

---

## 2. Estado de seguridad (H-01 a H-14)

Detalle completo actualizado en `villa_chef_api/AUDITORIA_SEGURIDAD.md`.

| ID | Severidad | Estado | Referencia actual |
|----|-----------|--------|-------------------|
| H-01 | Alta | **Resuelto** | `villa_chef_api/settings.py:31-35` (exige `DJANGO_SECRET_KEY` si `DEBUG=False`, salvo `manage.py test`) |
| H-02 | Alta | **Resuelto** | `villa_chef_api/settings.py:28` (`DEBUG=False` por defecto) |
| H-03 | Media | **Resuelto** | `villa_chef_api/settings.py:43` (`ALLOWED_HOSTS` desde `DJANGO_ALLOWED_HOSTS`) |
| H-04 | Media | **Resuelto** | `villa_chef_api/settings.py:69-77,194-197` (`corsheaders` activo; `CORS_ALLOW_ALL_ORIGINS` solo en `DEBUG` sin lista explícita) |
| H-05 | Alta | **Mitigado / Resuelto** | `accounts/views.py:18-30,82-96`, `accounts/models.py:13-14,26-27`, `saves/models.py:69-70` (`device_id` mínimo 16 / 6 en test, máx. 128, sin espacios/control, oculto en respuestas y `__str__`) |
| H-06 | Alta | **Resuelto** | `accounts/views.py:17,113-131` (exige `GOOGLE_CLIENT_IDS` fuera de `DEBUG` y valida `iss`) |
| H-07 | Alta | **Resuelto** | `accounts/views.py:144-166` (busca primero por `google_sub`; devuelve `409 cuenta_ya_vinculada` sin sobrescribir) |
| H-08 | Media | **Abierto (diferido)** | `villa_chef_api/settings.py:96-100` (rotación de refresh requiere soporte en el cliente móvil) |
| H-09 | Alta | **Resuelto** | `accounts/views.py:62-75`, `telemetry/views.py:21-33`, `salas_rs/src/salas.rs:13,134-149` |
| H-10 | Alta | **Mitigado** | `telemetry/views.py:26-33,110-115` (`AllowAny` por diseño con `TelemetryErrorsThrottle` y `TelemetryErrorsUserThrottle` de 30/min) |
| H-11 | Media | **Aceptado por diseño** | `remote_config/views.py:8-10` (solo flags públicos de arranque) |
| H-12 | Media | **Resuelto** | `saves/serializers.py:31` (`max_length=3_000_000`), `villa_chef_api/settings.py:40` (`DATA_UPLOAD_MAX_MEMORY_SIZE = 3 MB`) |
| H-13 | Media | **Abierto (diferido)** | `accounts/models.py:18-19,24-25` (unicidad global requiere migración; `GoogleAuthView` ya evita asociar `device_id` ajeno) |
| H-14 | Media | **Resuelto** | `villa_chef_api/settings.py:122-141` (Postgres por `DJANGO_DB_NAME`/`DJANGO_DB_HOST`, SQLite por defecto) |

Pruebas nuevas de seguridad:
- `SecurityHardeningTests` en `villa_chef_api/accounts/tests.py` (5 tests: `device_id` corto/oculto, `GOOGLE_CLIENT_IDS` vacío con `DEBUG=False`, `iss` inválido, no sobrescribe cuenta ya vinculada, reingreso desde nuevo dispositivo).
- `test_authenticated_errors_returns_429_after_rate_limit` en `villa_chef_api/telemetry/tests.py`.

---

## 3. Archivos creados y modificados

**Creados**
- `villa_chef_api/requirements.txt`
- `villa_chef_api/Dockerfile` (dos etapas: builder Rust/maturin + runtime Python 3.12-slim con Daphne en un solo proceso y usuario `app`)
- `villa_chef_api/.dockerignore`
- `Reports/L5_MP/BACKEND_AGY.md`

**Modificados**
- `villa_chef_api/salas_rs/src/salas.rs`
- `villa_chef_api/salas_rs/src/lib.rs`
- `villa_chef_api/matches/consumers.py`
- `villa_chef_api/matches/tests.py`
- `villa_chef_api/villa_chef_api/settings.py`
- `villa_chef_api/accounts/views.py`
- `villa_chef_api/accounts/models.py`
- `villa_chef_api/accounts/tests.py`
- `villa_chef_api/saves/models.py`
- `villa_chef_api/saves/serializers.py`
- `villa_chef_api/telemetry/views.py`
- `villa_chef_api/telemetry/tests.py`
- `villa_chef_api/AUDITORIA_SEGURIDAD.md`
- `villa_chef_api/README_BACKEND.md`

---

## 4. Qué tiene que comprobar el director

Todo queda **pendiente de compilar**. Comandos sugeridos desde `villa_chef_api/`:

1. **Pruebas unitarias de Rust** (`cargo test`, ahora 12 tests):
   ```powershell
   cd salas_rs
   cargo test
   ```
2. **Recompilar módulo Python con maturin**:
   ```powershell
   maturin develop
   cd ..
   ```
3. **Suite completa de Django** (63 tests existentes + 10 nuevos = 73 tests esperados):
   ```powershell
   .\.venv\Scripts\python.exe manage.py test
   ```
   Verificar también `check` con `DEBUG=False` y sin `DJANGO_SECRET_KEY` (debe fallar) y con `DJANGO_SECRET_KEY` temporal (debe pasar).
4. **Construcción de la imagen Docker**:
   ```powershell
   docker build -t villa-chef-api .
   ```
5. **Nota menor para seguimiento:** `TelemetryEventsThrottle` y `TelemetryErrorsUserThrottle` heredan `scope = 'user'` de `UserRateThrottle`, por lo que comparten la clave de caché en DRF (sigue la convención actual del repo y no afecta las pruebas). Si se desea separar sus contadores en producción, basta añadir un `scope` distinto en cada clase.
