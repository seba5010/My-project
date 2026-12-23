# App `progress` — Villa del Chef Backend

Endpoints públicos (solo GET) del ranking y progreso de Villa del Chef.
No requieren autenticación. Nunca devuelven correos electrónicos; el alias
visible es `Chef-XXXX` (derivado del `id` de usuario).

## Modelo

`Progress` registra el progreso de un usuario (FK a `settings.AUTH_USER_MODEL`):
`level`, `xp`, `reputation`, `day`, `character_id`, `reached_at`.
Cada registro es una instantánea; el más reciente por usuario es el estado
actual usado en los tableros públicos.

## Endpoints (bajo `/api/v1/public/`)

### `GET /api/v1/public/leaderboard?board=level|reputation&period=week|all`

Top 100 + posición propia (`?user_id=...`).

- `board=level`: ordena por nivel máximo (y reputación como desempate).
- `board=reputation`: ordena por reputación del último evento.
- `period=week`: solo eventos de los últimos 7 días.
- `period=all`: todo el historial.

Respuesta:

```json
{
  "board": "level",
  "period": "all",
  "top": [
    {"position": 1, "alias": "Chef-0002", "user_id": 2, "level": 9, "xp": 900,
     "reputation": 90, "day": 12, "character_id": "zack", "reached_at": "..."}
  ],
  "own_position": null,
  "own": null
}
```

### `GET /api/v1/public/characters`

Ranking de personajes más elegidos (conteo y %).

```json
{
  "total_users": 3,
  "entries": [
    {"character_id": "alex", "count": 2, "percentage": 66.67},
    {"character_id": "zack", "count": 1, "percentage": 33.33}
  ]
}
```

### `GET /api/v1/public/summary`

Resumen global.

```json
{
  "total_players": 3,
  "max_level": 9,
  "max_day": 12,
  "top_character_id": "alex",
  "top_character_count": 2
}
```

## Administración

Registrado en el admin de Django (`progress.admin.ProgressAdmin`).

## Seed de demostración

```bash
python manage.py seed_demo
```

Crea 5 usuarios de demo y sus registros de progreso para poblar los endpoints
públicos. Úsalo solo en entornos de desarrollo.

## WebSocket (ranking en vivo)

`progress.consumers.RankingConsumer` expone `ws/ranking/`:

- Al conectar: envía el `summary` actual.
- Evento de grupo `ranking_update`: envía `{leaderboard, characters, summary}`.

Dispara la actualización vía señal `post_save` de `Progress` (`progress.signals`).

**Nota:** Django Channels no está activado en `settings.py` (no hay `channels` en
`INSTALLED_APPS` ni `ASGI_APPLICATION`), por lo que el consumer está escrito pero
no se puede servir con Daphne sin editar `settings.py`. Este ajuste queda pendiente
de excepción del núcleo del proyecto.

## Pruebas

```bash
python manage.py test progress
```

10 casos de prueba: leaderboard (orden, alias, posición propia, filtro semana,
techo de 100), personajes, resumen, ausencia de correos, JWT y anónimo.

## Notas sobre restricciones del proyecto

- No se editó `settings.py`, `villa_chef_api/urls.py` ni las apps `accounts`,
  `saves` ni `telemetry`.
- La FK de progreso apunta a `settings.AUTH_USER_MODEL` → `User` de Django.
- El registro de la app `web` y la activación de Channels requieren editar
  `settings.py` / `urls.py`, lo cual está pendiente de aclaración.
