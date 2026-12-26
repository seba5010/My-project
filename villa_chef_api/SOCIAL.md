# Amigos, mensajes y llamadas: contrato entre el servidor y el juego

Pedido del dueño (2026-12-25): perfiles de amigos, solicitudes de amistad, mensajes, llamadas en línea, bloquear, dejar de seguir y notificaciones. Necesita el servidor publicado, así que llega al público junto con el juego por internet.

## Reglas
- Solo se hablan y llaman quienes ya son amigos. La amistad es mutua: "dejar de seguir" la quita de los dos lados. El juego del otro recibe `removed` y lo saca de la lista sin mostrar un aviso.
- Se agrega con un **código de amigo** de 8 signos (alfabeto `23456789ABCDEFGHJKMNPQRSTUVWXYZ`). No hay buscador de nombres, correos ni lista de desconocidos.
- Bloquear quita la amistad, borra solicitudes pendientes, corta la llamada y rechaza todo lo que venga después. A quien fue bloqueado se le responde igual que si el código no existiera.
- Solo se puede bloquear o reportar a alguien con quien hubo amistad, solicitud o mensajes. Así nadie averigua nombres probando números.
- Reportar es obligatorio para Google Play y App Store. Los reportes se revisan en el admin de Django.
- El audio de las llamadas solo se reenvía: nunca se guarda ni se registra.
- Borrar la cuenta borra perfil, amistades, mensajes, bloqueos y reportes hechos.
- Nunca se entregan correo, usuario interno ni `device_id`.

## HTTP, bajo `/api/v1/social/` y con JWT
Errores: `{"error": "codigo", "detail": "texto para mostrar"}`.

| Método y ruta | Cuerpo | Respuesta |
|---|---|---|
| GET `me` | | perfil propio + `code`, `accept_requests` |
| PATCH `me` | `name`, `character_id`, `accept_requests` (todos opcionales) | igual que GET |
| GET `friends` | | `{"friends":[perfil], "incoming":[solicitud], "outgoing":[solicitud]}` |
| POST `requests` | `{"code"}` | 201 solicitud; si la otra persona ya había enviado una, quedan amigos y responde `{"friend": perfil}` |
| POST `requests/<id>/accept` | | `{"friend": perfil}` |
| DELETE `requests/<id>` | | 204. Quien la recibió la rechaza, quien la envió la cancela |
| DELETE `friends/<user_id>` | | 204 |
| GET `blocks` | | `{"blocks":[{"user_id","name"}]}` |
| POST `blocks` | `{"user_id"}` | 204 |
| DELETE `blocks/<user_id>` | | 204 |
| GET `messages/<user_id>?before=<id>` | | `{"messages":[mensaje], "more": bool}`, 50 por página, del más nuevo al más viejo |
| POST `messages/<user_id>` | `{"text","client_id"}` | 201 mensaje. Repetir el mismo `client_id` devuelve el mismo mensaje |
| POST `messages/<user_id>/read` | `{"up_to": id}` | 204 |
| POST `reports` | `{"user_id","reason","message_id"?,"text"?}` | 201. `reason`: `spam`, `insultos`, `acoso`, `nombre`, `otro` |

- **perfil:** `{"user_id","name","character_id","level","wins","losses","online","unread","last_message"}`. `level` sale del último `Progress` (1 si no hay); `wins` y `losses` de `matches.models.record_for`; `last_message` es un mensaje o `null`.
- **solicitud:** `{"id","user_id","name","character_id","created_at"}`, con los datos de la otra persona.
- **mensaje:** `{"id","from","to","text","created_at","read","client_id"}`.

Límites: nombre de 1 a 24 signos; mensaje de 1 a 500; 200 amigos; 50 solicitudes enviadas pendientes; 20 solicitudes por hora; 30 mensajes por minuto; 10 reportes por hora; 6 llamadas por minuto; 10 mensajes por segundo en el WebSocket.

## WebSocket `ws/social/?token=ACCESS_JWT`
Mismo cierre que las partidas: 4401 sin pase, 1013 servidor lleno. Una persona puede tener varias conexiones.

**Del servidor:**
- `{"t":"hello","unread":n,"requests":n}`
- `{"t":"message","message":mensaje,"name":"..."}` y `{"t":"read","user_id":id,"up_to":id}`
- `{"t":"request","request":solicitud}`, `{"t":"accepted","friend":perfil}`, `{"t":"removed","user_id":id}`
- `{"t":"presence","user_id":id,"online":bool}`, solo a amigos
- `{"t":"call.incoming","call":"id","user_id","name","character_id"}`, `{"t":"call.ringing","call"}`, `{"t":"call.accepted","call"}`, `{"t":"call.ended","call","reason"}` con `reason`: `rechazada`, `sin_respuesta`, `ocupado`, `no_conectado`, `colgada`, `desconexion`, `limite`
- `{"t":"pong"}` y `{"t":"error","err","detail"}`

**Del juego:** `{"t":"ping"}`, `{"t":"call.start","to":user_id}`, `{"t":"call.accept","call"}`, `{"t":"call.decline","call"}`, `{"t":"call.end","call"}`.

**Audio:** tramas binarias. Durante una llamada aceptada, cada trama se reenvía tal cual a la otra persona. Máximo 2048 bytes por trama y 60 por segundo; lo que sobra se descarta. Fuera de una llamada se ignoran. Formato entre los juegos: mono, 16 kHz, mu-law de 8 bits, 20 a 40 ms por trama.

Una llamada suena 30 s y dura 60 min como máximo. Con varias conexiones suenan todas; la que acepta se queda con la llamada y las demás reciben `call.ended`.
