# Lista del dueño, prueba del 27 y 28 de diciembre de 2026
Copias en D:\vdc_ag\TAREA, encargos en Reports/Dispatch/oc, registros en Reports/L1_04/oc_TAREA.log. Se integra solo lo revisado por Claude.

| Pedido | Encargo | Quién |
|---|---|---|
| Mensajes: marcar leído, eliminar, orden, interfaz; Tab abre el teléfono | A_MENSAJES | DeepSeek |
| Música 0 % no respeta; letra e interfaz más grande; "Benja Caba" | B_PAUSA | Iceman |
| Autos por la vereda; salir del restaurante a la vereda; cambios de escena | C_CIUDAD | Flint |
| Entrar solo por la puerta; colliders de la cocina | D_PUERTAS | Flint |
| Tutorial con tiempos hasta entregar el plato | E_TUTORIAL | DeepSeek |
| Corte de luz si no paga y escena del electricista | F_LUZ + dibujo | DeepSeek, Codex |
| Transferir plata entre amigos | G_BANCO | Muse |
| Web más bonita, fondos de personajes, métricas de uniforme y ayudante, descargas PC/Android/iPhone | H_WEB | Iceman |
| Misiones con errores; clientes van a la caja o piden la cuenta | I_MISIONES | Flint |
| Pool más difícil; bicicleta y scooter | J_POOL + dibujo | Flint, Codex |
| Guardado en servidor y Google; datos por la misma red | K_NUBE | Hy4 |
| Elegir mi música, registro de música, afinidad musical | L_MUSICA | Iceman |
| Mapa más bonito; postes de luz | M_MAPA | DeepSeek |
| Precio y sueldo de ayudantes (propuesta) | N_AYUDANTE | Iceman |
| Gimnasio con ring y minijuego | O_RING + dibujo | Mimo, Codex |
| ¿Hace falta el nivel 5? votación | P_CONSENSO | todos |
| Puerta de la cocina, hospital | cola302_codex.sh | Codex |
| Prueba de carga del servidor | D:\vdc_carga | Claude: 60 jugadores y 20 salas, 0 errores |

## Pedidos del 28-12, 01:00
- Fondo del ring = polideportivo real (Carlos Munizaga Miranda): hecho en `Reports/Dispatch/arte/escenarios/gimnasio/`, falta instalar con el código del gimnasio. Faltan su fachada (plancha azul, ventanales de aluminio) y su interior.
- Chat del dueño con Codex sobre el servidor:
  - Openverse 401: hecho (pedía 35 por página; sin cuenta el máximo es 20).
  - Importar música en Windows: hecho (ruta en memoria propia); falta probar la ventana en el ejecutable.
  - Pase de invitado reutilizado 12 min: hecho.
  - Limpieza de salas en Rust cuando se llena: hecha; falta recompilar el paquete del servidor.
  - Centro de rendimiento en el panel: encargo Q_RENDIMIENTO.
  - Ciudad compartida con otros jugadores: encargo S_CIUDAD_LINEA.
  - PostgreSQL, Redis y dividir el candado de Rust: solo si las mediciones en el mini PC lo piden.
- Consenso de IA sobre qué es el juego hoy (restaurante + minijuegos + inversiones): `Reports/L4_12/consenso_proyecto/`.
- Codex solo personajes; los objetos cuando los termine.
