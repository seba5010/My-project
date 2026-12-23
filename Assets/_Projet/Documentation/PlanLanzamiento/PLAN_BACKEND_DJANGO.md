# Plan de backend — Villa del Chef + Django

Fecha: 2026-12-17. El dueño construye el servidor en Django; los agentes programan el lado Unity contra el contrato de este documento.

## 1. Decisiones del dueño

| # | Tema | Decisión |
|---|---|---|
| 1 | Guardado | Local siempre + cuenta Google + nube propia (Django) |
| 2 | Registro de errores | Sí |
| 3 | Métricas | Sí, más historial de niveles por jugador, ranking y personaje más elegido |
| 4 | Compras de gemas | No por ahora |
| 5 | Multijugador | Sí, por internet, sobre el Django |

## 2. Punto de partida en el juego (verificado)

- Guardado: `Save/SaveManager.cs` escribe un JSON en `Application.persistentDataPath/villadelchef_save.json`. `SaveData.saveVersion = 12`. `CurrentSave`, `SaveData` y `MarkDirty` son `virtual` (R19), así que se puede envolver sin romper los mocks.
- Datos útiles ya guardados: `level`, `experience`, `reputation`, `coins`, `currentDay`, `playerName`, `selectedPlayerCharacterID`, `selectedChefOutfit`.
- Multijugador: existe uno P2P **solo de red local** (`Network/Transport/P2PNetworkServer.cs`, `P2PNetworkClient.cs`, `LanDiscoveryBeacon.cs`, con TCP y UDP) y los modos `ChefVsChefController`, `CoopKitchenFusionService` y `RecipeTradingController`. Chef VS Chef sigue bloqueado (R35).
- Paquetes: `com.unity.purchasing` instalado y sin usar. No hay SDK de backend.

## 3. Arquitectura

```
Unity (PC / Android / iOS)
  ├─ SaveManager ── JSON local (fuente primaria, funciona sin internet)
  ├─ BackendClient ── HTTPS + JSON ──► Django REST (DRF)
  │      cola offline en disco, reintentos con backoff
  ├─ TelemetryClient ── lotes de eventos y errores ──► Django
  └─ OnlineMatchClient ── WebSocket ──► Django Channels (lobby, partidas)
                                          │
                              PostgreSQL + Redis (Channels y rankings)
```

- **Identidad.** Inicio de sesión con Google. El cliente obtiene un *ID token* de Google (Google Play Games en Android, OAuth de escritorio en PC). Django lo verifica con `google-auth` y entrega JWT propios (`djangorestframework-simplejwt`, acceso de 15 min y refresh de 30 días). Sin login, el jugador entra como **invitado** con un `device_id` aleatorio. Más adelante puede vincular Google y conservar la partida.
- **"Nube de Google".** Proponemos que sea la cuenta Google como identidad, con la partida guardada en Django. Eso funciona igual en PC y en móvil. *Opcional, fase 4:* además, Saved Games de Google Play Games en Android como respaldo extra.
- **Todo** por HTTPS. Ningún secreto va en el repo ni en el build: la URL base va en un `BackendConfig` ScriptableObject, y los client IDs de Google son públicos.

## 4. Guardado en 3 capas

1. **Local.** Igual que hoy. Siempre se guarda primero aquí.
2. **Nube.** Tras cada `SaveGame()` exitoso, y como máximo cada 60 s, `BackendClient` sube el JSON completo comprimido con gzip. Sin red, queda en cola y se sube al volver.
3. **Al iniciar con sesión**, el cliente pide los metadatos de la partida en la nube y compara:
   - si la nube es más nueva y el local no tiene cambios sin subir, baja la de la nube;
   - si los dos cambiaron, muestra un selector ("Esta partida: Nivel 7, día 23 / En la nube: Nivel 9, día 30") y el jugador elige. Nunca se mezcla.
   - Para saber qué cambió se usan `revision` (entero que sube el servidor) y `client_updated_at`.
4. El servidor guarda las últimas **5 revisiones** de cada jugador, para poder restaurar.

## 5. API REST (v1)

Prefijo `/api/v1/`. JSON y `Authorization: Bearer <jwt>`.

| Método | Ruta | Uso |
|---|---|---|
| POST | `auth/guest` | `{device_id}` → JWT de invitado |
| POST | `auth/google` | `{id_token, device_id}` → JWT; vincula al invitado si existía |
| POST | `auth/refresh` | refresh → nuevo acceso |
| DELETE | `account` | borra la cuenta y todos sus datos (lo exigen Google Play y App Store) |
| GET | `save/meta` | `{revision, save_version, level, day, client_updated_at, size}` |
| GET | `save` | JSON completo de la última revisión |
| PUT | `save` | `{base_revision, save_version, level, day, client_updated_at, data_gzip_b64}`; `409` si `base_revision` no coincide |
| GET | `save/history` | últimas 5 revisiones (metadatos) |
| POST | `telemetry/events` | lote de hasta 100 eventos |
| POST | `telemetry/errors` | lote de hasta 20 errores |
| POST | `progress/level` | `{level, xp, reputation, day, character_id, reached_at}` |
| GET | `leaderboard/<board>?period=week\|all` | top 100 + posición propia |
| GET | `stats/characters` | ranking de personajes más elegidos |
| GET | `config` | flags remotos (por ejemplo `vs_mode_enabled`, mensaje de mantenimiento, versión mínima) |

Errores con forma `{error: code, detail}`; `429` si se excede el límite de uso.

## 6. Modelos Django sugeridos

```python
class Player(models.Model):          # 1:1 con User
    public_id = UUIDField(unique=True)
    display_name = CharField(max_length=24)   # filtrado de groserías
    google_sub = CharField(null=True, unique=True)
    created_at, last_seen_at

class Device(models.Model):          player FK, device_id, platform, app_version
class SaveSlot(models.Model):        player FK, revision, save_version, level, day,
                                     client_updated_at, data (BinaryField gzip), created_at
class LevelEvent(models.Model):      player FK, level, xp, reputation, day, character_id, reached_at
class LeaderboardEntry(models.Model): player FK, board, period_key, score, updated_at
class TelemetryEvent(models.Model):  player FK null, name, props JSONField, app_version, platform, ts
class ErrorReport(models.Model):     player FK null, fingerprint, message, stack, scene,
                                     app_version, platform, count, first_seen, last_seen
class CharacterPick(models.Model):   player FK, character_id, outfit, picked_at
class Match(models.Model):           mode, status, created_at, ended_at, winner FK null
class MatchPlayer(models.Model):     match FK, player FK, character_id, score, result
```

## 7. Registro de errores

- Unity: `Application.logMessageReceivedThreaded` captura `Exception` y `Error`. Se agrupan por *fingerprint* (hash del tipo + las primeras 3 líneas del stack), se anota la escena y la versión, y se envían en lote cada 2 min o al pausar.
- Límite: 50 reportes por sesión. Nunca se mandan el contenido del save, el nombre del jugador ni rutas del disco (se limpian `C:\Users\...` y `persistentDataPath`).
- Django: un panel de admin con los errores ordenados por `count`. Más adelante, opcional: Sentry.

## 8. Métricas, historial, ranking y personaje más elegido

**Eventos (pocos y útiles):** `session_start`, `session_end` (duración), `tutorial_step`, `tutorial_complete`, `level_up`, `recipe_discovered`, `recipe_star_up`, `dish_served`, `customer_left_angry`, `quest_completed`, `expansion_unlocked`, `character_picked`, `affinity_stage_up`.

**Historial de niveles:** en cada `level_up` se envía `progress/level`. Django guarda la línea de tiempo de cada jugador (nivel, día de juego, fecha real, personaje).

**Rankings (`board`):**
- `level`: nivel más XP;
- `reputation`;
- `weekly_sales`: ventas de la semana (lunes a domingo, `period_key = 2026-W51`);
- `mastery_stars`: total de estrellas;
- más adelante, `vs_wins`.

**Antitrampas básico en el servidor:**
- se rechaza una subida de XP o ventas imposible para el tiempo jugado (tope por minuto) y una regresión de `revision`;
- los récords sospechosos se marcan, no se publican.

**Personaje más elegido:** se cuenta un `CharacterPick` cada vez que el jugador elige o cambia protagonista (`selectedPlayerCharacterID`) y ayudante. `stats/characters` devuelve el top con porcentaje. Interpretamos "más descargado" como **más elegido por los jugadores**; si significa otra cosa, se ajusta.

## 9. Multijugador por internet

Hoy el multijugador es solo de red local con TCP/UDP. Para internet:

- **Django Channels + Redis**, WebSocket en `wss://<host>/ws/match/`.
- **Flujo:**
  1. `lobby.create` o `lobby.join` con un código de 6 letras;
  2. `match.ready`;
  3. el servidor manda `match.start` con semilla y reglas;
  4. los clientes envían cada 0,5 s acciones resumidas (`order_served`, `sale`, `score`);
  5. el servidor suma los puntajes (es la autoridad del puntaje de "el que venda más gana");
  6. `match.end` con el ganador.
- **Reutilizar** `Network/Protocol/NetworkPacket.cs` como formato de mensaje, para que el modo LAN y el online compartan lógica. Se agrega un `OnlineRelayTransport` junto a los transportes P2P actuales.
- **El modo sigue bloqueado (R35)** hasta certificar el juego base. Se habilita con el flag remoto `vs_mode_enabled`.
- **Fases:**
  - primero un lobby por código entre amigos;
  - después emparejamiento automático;
  - Coop y Recipe Trading al final.

## 9 bis. Idea del dueño (2026-12-17): Vicuña como mundo abierto compartido

**Idea:** en PC y en teléfono, los jugadores aparecen juntos en la ciudad (`05_Vicuna`), se ven caminar y tienen chat.

**Cuándo:** después de terminar la ciudad (hoy está bloqueada con "Próximamente") y después del Chef VS Chef online. Reutiliza el mismo servidor Channels.

**Diseño propuesto:**
- **Instancias ("plazas") de 20 a 30 jugadores** cada una. Al entrar, el servidor te asigna la menos llena o la de tus amigos. Así no se satura el servidor ni el teléfono.
- **Sincronización liviana:** cada jugador envía posición y dirección 5 a 10 veces por segundo. Los demás interpolan el movimiento y reproducen la animación de caminar que ya existe, sin frames nuevos. Solo se envía a quienes están cerca (*interest management* por zonas de la cuadrícula).
- **Lo que se ve de los demás:** personaje elegido, atuendo, nombre visible y nivel. El restaurante de cada uno sigue siendo privado; la fachada podría mostrar su etapa.
- **Chat:**
  - chat de proximidad y chat de la plaza;
  - burbujas sobre la cabeza, reutilizando las de los clientes;
  - emotes rápidos con las acciones existentes (saludar, sentarse, comer).
- **Seguridad (obligatoria antes de abrirlo):**
  - filtro de groserías en el servidor;
  - límite de mensajes por segundo;
  - botones Reportar y Bloquear;
  - opción "solo chat con amigos" o chat apagado;
  - registro de reportes en el admin de Django;
  - edad mínima y moderación según las reglas de Google Play y App Store para chat entre usuarios.
- **Extras posibles más adelante:** invitar a un amigo a comer a tu restaurante, comerciar recetas (`RecipeTradingController`) y eventos de feria en la plaza.
- **Servidor:**
  - consumer `ws/world/<instancia>/` con mensajes `world.join`, `world.move`, `world.chat`, `world.emote`, `world.leave`;
  - posiciones solo en memoria o Redis, nunca en la base de datos;
  - el servidor valida velocidad máxima y límites del mapa (R23), para que nadie se teletransporte.

## 10. Lado Unity (para los agentes)

| Archivo nuevo | Qué hace |
|---|---|
| `Scripts/Backend/BackendConfig.cs` (SO en `Resources/Backend/`) | URL base, timeouts, flags de entorno dev o prod |
| `Scripts/Backend/BackendClient.cs` | `UnityWebRequest`, JWT, refresh automático, cola offline en `persistentDataPath/Backend/queue.json` |
| `Scripts/Backend/AuthService.cs` | invitado, Google y vincular |
| `Scripts/Backend/CloudSaveSync.cs` | envuelve `SaveManager` sin cambiar `SaveData`; resolución de conflictos y UI de selección |
| `Scripts/Backend/TelemetryClient.cs` | eventos y errores en lote |
| `Scripts/Backend/LeaderboardService.cs` | consulta de rankings y app "Ranking" en el teléfono |
| `Scripts/Network/Transport/OnlineRelayTransport.cs` | WebSocket hacia Channels (fase 5) |

Reglas:
- Todo es null-safe y no bloquea el juego. Si no hay red o falla el servidor, el juego sigue 100% local.
- Los tests EditMode usan un servidor falso en memoria.
- No se toca el formato de `villadelchef_save.json`.
- Cumple R34 (eventos resilientes) y R30 (tests sin `EditorApplication.Exit()`).

## 11. Privacidad y tiendas

- Hay que actualizar la política de privacidad (`REVISION_LEGAL_L5_03.md`): datos de cuenta Google (solo `sub` y correo opcional), partida, métricas y errores.
- Botón **"Borrar mi cuenta"** en Opciones, que llama a `DELETE account` (obligatorio en Google Play).
- En el ranking se muestra solo el `display_name` elegido, nunca el correo.
- Llenar el formulario de *Data safety* de Google Play.

## 12. Orden de trabajo

| Fase | Django (dueño) | Unity (agentes) |
|---|---|---|
| 0 | Proyecto, Postgres, HTTPS, `auth/guest` y `auth/google`, `config` | `BackendConfig`, `BackendClient`, `AuthService` (invitado) con servidor falso |
| 1 | `save` y `save/meta` con revisiones | `CloudSaveSync` y selector de conflicto |
| 2 | `telemetry/*` y admin de errores | `TelemetryClient` |
| 3 | `progress/level`, `leaderboard`, `stats/characters` | Historial, app Ranking en el teléfono, registro de personaje elegido |
| 4 | Google Sign-In real (client IDs) | Login Google en PC y Android; opcional Play Games Saved Games |
| 5 | Channels, lobby y partidas | `OnlineRelayTransport`, Chef VS Chef online (bloqueado hasta R35) |
| 6 | Mundo abierto compartido en Vicuña (sección 9 bis) | Jugadores remotos, chat y moderación (tras terminar la ciudad) |

## 13. Lo que necesitamos del dueño

1. URL del Django (dev y prod) y dónde se va a alojar.
2. Confirmar JWT con simplejwt (o el esquema que prefieras).
3. Crear en Google Cloud Console los OAuth client IDs (Android con el SHA-1 de la firma, y escritorio).
4. Confirmar si "personaje más descargado" significa "más elegido por los jugadores".
