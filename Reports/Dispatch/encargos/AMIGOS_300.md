# Encargo 300: amigos dentro del multijugador
Pedido del dueno: "para el multijugador implementa anadir amigos, eliminar, bloquear, desbloquear".
Ya existe en el telefono > AMIGOS: agregar por codigo, dejar de seguir, bloquear, BLOQUEADOS con DESBLOQUEAR, chat, llamadas, reportar (villa_chef_api/social, SOCIAL.md, UI/PhoneUIController.Amigos.cs, Network social, QaSocial.cs). No lo rehagas: hazlo facil de encontrar y llevalo al multijugador.

## Servidor (social y matches, en Python; NO toques salas_rs)
1. Tabla Encuentro: al quedar dos personas con cuenta en la misma sala por internet (matches/consumers.py), se guarda una fila por pareja con ultima fecha y modo (se actualiza, no se acumula; se borra a los 30 dias).
2. GET social/recent: ultimas 20 personas con quienes jugo (perfil publico, sin correo ni ids privados; sin los bloqueados en ningun sentido; campo relacion: ninguna, pendiente_enviada, pendiente_recibida, amigos).
3. POST social/requests acepta tambien {"user_id"} solo si hay Encuentro. POST blocks y reports aceptan ademas a alguien con Encuentro. Respuesta a quien esta bloqueado: igual que si no existiera.
4. Bloqueados no comparten sala: al entrar, si hay bloqueo en cualquier sentido con quien ya esta, se responde el mismo error de sala inexistente. Tambien si se bloquea a mitad: termina la sala como desconexion normal (la apuesta se devuelve: usa el camino que ya existe para fallo de conexion; revisa que nadie pueda usar el bloqueo para no pagar una apuesta que va perdiendo: si la partida con apuesta ya partio, el bloqueo se aplica al terminar).
5. Invitar a jugar: WS social {"t":"invite","to":user_id,"room":codigo,"mode":modo} solo entre amigos conectados, maximo 6 por minuto; al otro le llega {"t":"invite","user_id","name","character_id","room","mode"}; vence a los 60 s.
Migraciones aditivas (makemigrations con villa_chef_api/.venv; NO migrate sobre db.sqlite3). Pruebas en social/tests.py y matches/tests.py (`./.venv/Scripts/python.exe manage.py test social matches` desde villa_chef_api, PYTHONIOENCODING=utf-8, sin --parallel). Actualiza SOCIAL.md.

## Juego
1. Sala del multijugador (MultiplayerLobbyUI): boton AMIGOS que abre un panel con tres pestanas: AMIGOS (conectados primero, INVITAR si hay sala creada por internet, ELIMINAR, BLOQUEAR), RECIENTES (AGREGAR, BLOQUEAR) y BLOQUEADOS (DESBLOQUEAR). Arriba, tu codigo con COPIAR y el campo para agregar por codigo. Solicitudes recibidas con ACEPTAR / RECHAZAR.
2. Al terminar un VS, cooperativo o pool por internet: junto al resultado, botones AGREGAR AMIGO y BLOQUEAR para el rival (si ya son amigos, dice "Ya son amigos"). Sin tapar el resultado ni la revancha.
3. Invitacion recibida: usa AvisoSocialUI (tarjeta con UNIRME / AHORA NO). No aparece encima de una pelea o partida en curso: se guarda hasta terminar o vencer. UNIRME abre la sala con ese codigo.
4. En telefono > AMIGOS: que se vean claros ELIMINAR AMIGO, BLOQUEAR y la entrada a BLOQUEADOS con su cantidad; agrega la seccion RECIENTES. "Dejar de seguir" pasa a llamarse "ELIMINAR AMIGO".
5. Eliminar y bloquear piden confirmacion clara dentro del juego ("Lo pueden volver a agregar despues" / "No podra escribirte, llamarte ni entrar a tus salas").
6. Sin servidor o con Wi-Fi local: el panel explica "Necesitas conexion con el servidor" y REINTENTAR; nada se queda en "Cargando" mas de 8 s (usa EsperaServidor). El bloqueo tambien vale para cerrar chat y llamadas abiertas.
7. Botones tactiles grandes, letra minima 16, area segura, atras/ESC (UIInputFocusGuard.TomarAtras), marcos de madera con sprites existentes. Respeta el nivel 5 (MultijugadorAcceso).
8. Amplia QaSocial para recorrer: agregar desde recientes, invitar, eliminar, bloquear, sala rechazada, desbloquear.
Otros agentes trabajan a la vez: MEMORIA_298 (caches de personajes, Junta3Chef, VsPiezas, MusicaVs) y ERRORES_299 (telemetry, panel, Network/Registro, Ajustes del telefono): no toques esos archivos; en los compartidos haz cambios chicos y puntuales.
Informe: Reports/L4_12/AMIGOS_300.md
