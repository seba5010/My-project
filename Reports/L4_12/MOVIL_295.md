# Encargo 295: arreglos del celular

Compilación: precompila.py con 4 veces "0 errores". Nada se probó en Unity ni en el celular; las pruebas EditMode quedaron escritas pero no ejecutadas.

| Punto | Estado | Qué cambió |
|---|---|---|
| 1 Consola roja | Hecho, sin comprobar | Core/ConsolaDesarrollo.cs (nuevo). |
| 2 Capturas Android | Hecho, sin comprobar | Core/QaCaptura.cs (nuevo); Qa*.cs y Narrative/AlbumService.cs lo usan. |
| 3 Servidor caído | Hecho, sin comprobar | Network/Transport/EsperaServidor.cs (nuevo): 30 s, 1, 2, 5, 10 min compartidos. SocialClient, EstadisticasClient, ContenidoRemoto y OnlineRelayTransport lo respetan. Amigos, bloqueados y chat: 8 s, aviso y REINTENTAR; se cortó el bucle que repetía la carga sin fin. |
| 4 Menú 20:9 | Hecho, sin ver en pantalla | El fondo se ancla arriba, el panel se ajusta a sus botones y crece hasta 1,35, la cinta y "Toca para comenzar" suben y agrandan letra. Los personajes del fondo siguen al dibujo. |
| 5 SIN PEDIDOS | Parcial, sin comprobar | Se descuenta el margen del área segura a la derecha. En una pantalla sin muesca queda donde estaba (sobre el borde negro del edificio). |
| 6 Vendedores | Hecho | NPC/VendorScheduleController.cs: sin avisos. |
| 7 Coletos | Hecho | Botones, menú y tutorial nivel 5. El dibujo Vehiculos/letrero_colectivos no se tocó (no se revisó su texto). |
| 8 Pruebas caídas | Hecho, sin ejecutar | Faltaban parámetros en CieloCerro y VsJunta3; la de arena ahora usa nivel 5. |
| 9 | Sin cambios | |

Novedades y ranking no tienen pantalla de "Cargando": Novedades lee lo guardado (se agregó aviso y REINTENTAR cuando no hay nada y el servidor falló); no existe pantalla de ranking.

Pruebas nuevas: Core/Editor/MovilArreglos295EditModeTests.cs y un caso en SocialEditModeTests.cs.
