# PLAN DE QA: CAJA BLANCA, NEGRA, PLAY MODE, ANDROID Y VISUAL
**Regla:** `PASS` exige ejecutar la prueba con la versión después del último cambio y conservar evidencia. El paquete suministra diseño de pruebas; **ninguna se ha ejecutado aquí**.

## 1. Pirámide práctica
**Datos/estático:** IDs únicos, references no nulas, ScriptableObjects, GUIDs, variantes visuales, argumentos, build settings, flags. **Unitarias:** economía transaccional, FSM, navegación, progresión, migración, cooldowns y eventos. **Integración:** UI→Manager→Save, mesero→mesa→cliente, vendedor→inventario→cocina. **PlayMode:** interacción física, colisiones, sorting, audio/UI. **Dispositivo:** Android landscape, multi-touch, pausa, RAM, FPS y guardado. **Aceptación del dueño:** fidelidad de cocina, personajes y perspectiva.

## 2. Matriz de pruebas de caja negra (escenarios reales)
| ID | Secuencia | Esperado | Prioridad |
|---|---|---|---|
| BN-001 | Instalación limpia → Continuar | Inactivo cuando no existe partida real | P0 |
| BN-002 | Nombre, Friend, uniforme incompleto | No permite traje incompleto ni personaje por defecto invisible | P0 |
| BN-003 | Empezar en restaurante nuevo | Muebles básicos y cocina funcional visibles | P0 |
| BN-004 | Abrir, 1 cliente toma mesa 2 | Se reserva mesa completa hasta salir | P0 |
| BN-005 | Grupo 4 a mesa 4 | 4 pedidos individuales, todos atienden y pagan | P0 |
| BN-006 | Cerrando con clientes | No entra otro; presentes terminan, pagan, limpian | P0 |
| BN-007 | Falta insumo → menú cocina | CTA informa falta y estación de procesamiento/tienda concreta | P0 |
| BN-008 | Tap doble en cocinar | Solo descuenta ingredientes una vez | P0 |
| BN-009 | Guardar durante cocción | Al restaurar permanece progreso sin reinicio o doble resultado | P0 |
| BN-010 | Mostrador lleno → plato listo | Plato permanece y recupera al liberarse espacio | P0 |
| BN-011 | Comprar sin fondos | No se alteran moneda, inventario, stock | P0 |
| BN-012 | Comprar con stock 1, doble tap | Una sola compra, stock termina en 0 | P0 |
| BN-013 | Mover estación encendida | Acción bloqueada con feedback o transferida sin pérdidas según diseño aprobado | P0 |
| BN-014 | Cliente sin ruta a mesa | Cancela reserva sin teleporte, explica y sale | P0 |
| BN-015 | Cambiar ayudante con mesa ocupada | No asigna identidad duplicada, reserva de pedido se libera | P0 |
| BN-016 | Limpiar mesa dirty | Vuelve a Available exactamente una vez | P0 |
| BN-017 | Próxima franja horaria | Sugerencia de menú cambia, receta desbloqueada sigue disponible | P1 |
| BN-018 | Frenesí y Milagro simultáneos | Bonos según política definida, no acumulación infinita | P1 |
| BN-019 | Cerrar app durante misión | Reabrir conserva hito y no duplica recompensa | P0 |
| BN-020 | Cambiar mueble y cancelar | Vuelve a misma posición/estado/sillas | P0 |
| BN-021 | Cliente desde exterior a entrada | Ninguna pared, señal, macetero o vendedor bloquea la ruta | P0 |
| BN-022 | Giro de silla/mueble cuatro posiciones | Se muestra frente/espalda/lateral sin patas arriba | P1 |
| BN-023 | Recoger receta con 5★ | Se conserva estrella al reiniciar y la recompensa no se duplica | P1 |
| BN-024 | 40° servicio exitoso | Sube 5★ si cumple umbral real; se acredita al pago | P1 |
| BN-025 | Ficha culinaria luego de 150 | Según DEC-005 aprobada: habilita premio distinto, no vuelve a contar 5★ | P2 |
| BN-026 | Android landscape: tap/drag/pinch | Gestos no pisan controles de UI ni drag de mueble | P0 |
| BN-027 | Notch y botones en 20:9 | No hay CTA fuera del safe area | P0 |
| BN-028 | Eventos 18 sept / Navidad | Decoración/demanda sin romper save ni fecha local | P2 |
| BN-029 | Audio en pausa y al reanudar | Bucle de audio no se duplica, estado coherente | P1 |
| BN-030 | Nuevo juego sobre partida existente | Confirmación antes de sobreescribir; cancel no modifica | P0 |

## 3. Caja blanca (assertions e invariantes)
- `WB-001`: `SaveManager` instanciado solo una vez después de Boot y regreso a escena.
- `WB-002`: `TransactionId` único, balance antes/después, stock no negativo, operaciones idempotentes.
- `WB-003`: transición de estación legal y consumo con commit; 2 taps → 1 plato.
- `WB-004`: `GroupId` y `CustomerId` correctos al asignar silla; clientes sin silla no entran en mesa.
- `WB-005`: `RecipeId` del plato coincide con `DinerOrderInfo`, pero además con cliente destinatario.
- `WB-006`: `Table` no pasa de Dirty a Available hasta terminar limpieza.
- `WB-007`: releasing worker libera `currentlyReservedDinerOrder` y referencias; no elimina plato.
- `WB-008`: `ObjectPool` limpia `CharacterAppearanceController` y referencias del grupo.
- `WB-009`: path start==end es llegada segura; destino obstruido produce alternativa o cancelación.
- `WB-010`: `SaveData` migra versiones antiguas con colección nula y sin perdida de IDs.
- `WB-011`: 5★ solo se actualiza desde pago confirmado y token único.
- `WB-012`: lock/outfit de personaje es estático dentro de la partida y no hay duplicados simultáneos.
- `WB-013`: `WorldClock` franja ordenada, no divide por cero ni salta eventos tras cambio de zona horaria.
- `WB-014`: `Frenzy` termina y revierte cada modificador exactamente una vez.
- `WB-015`: personajes 1.20 unidades efectivas según sprites importados, con tolerancia aprobada.
- `WB-016`: variantes front/back/side de muebles preservan `transform.rotation` físico al rotar lógico.
- `WB-017`: referencias de proveedores dentro de cuadrícula y vías transitables, sin bordes fuera de bounds.
- `WB-018`: narrativas y recompensas no repiten al restaurar mitad de capítulo.
- `WB-019`: cada receta tiene grafo de insumos acíclico y fuentes adquiribles.
- `WB-020`: ninguna dependencia operacional de `.agents` requiere red/internet para cocinar offline.

## 4. Test E2E Golden Path — «Primer servicio»
**Fixture:** save limpio, juego en español, un Friend elegible, cocina inicial, una receta sin compras, una receta con ingrediente faltante, un vendedor cercano, dos mesas. **Pasos:**
1. Instalar o borrar save de pruebas → Boot → menú.
2. Confirmar Continuar desactivado, Nueva Partida abre prólogo.
3. Nombre válido, personaje elegido, vestuario válido, confirmar.
4. Inspeccionar restaurante en su cuadra y abrir.
5. Un cliente solo ocupa mesa 2; pedir receta inicial.
6. Seleccionar estación correcta y receta desde panel diseñado, comprobar ingrediente, cocinar.
7. Esperar/recoger, poner en mostrador, helper o protagonista entregar al destinatario, cobrar.
8. Esperar suciedad, limpiar, recuperar mesa Available.
9. Un pedido adicional obliga a comprar ingrediente; ir a tienda, adquirir, volver.
10. Preparar y servir, comprobar oro y XP.
11. Cerrar con último cliente sentado, esperar pago; validar 0 nuevos spawns.
12. Guardar, cerrar app, volver mediante Continuar, verificar personaje, dinero, mobiliario, inventario, puertas, estrellas y capítulos.
**Aceptación:** 0 exceptions, 0 softlocks, 0 doble consumo, 0 dinero negativo, 0 referencia nula, screenshots legibles, video de recorrido y confirmación visual del propietario.

## 5. Regresión focal por cambios
| Cambios en | Repetir como mínimo |
|---|---|
| Cocina / RecipeSO | BN-007..010, WB-003, WB-019, Golden Path pasos 6–8 |
| Table / Worker / Customer | BN-004..006, BN-014..016, WB-004..008 |
| Grid / Scene / Build | BN-003, BN-013, BN-020..022, WB-009, WB-016..017 |
| Save | BN-001, BN-009, BN-019, BN-023, BN-030, WB-001, WB-010, WB-018 |
| Maestría / XP | BN-023..025, WB-011, pruebas de economía |
| Arte / PPU / Animator | QA visual de actor/celda, BN-021, BN-022, WB-012, WB-015 |
| UI móvil | BN-002, BN-007, BN-026..027, Golden Path completo en device |

## 6. QA visual obligatorio y guía de capturas
- `VIS-01` Personaje de frente, espalda, izquierda, derecha, andando y cocinando: no frame cortado, no deslizamiento ni torso sin piernas, misma identidad.
- `VIS-02` 4 mesas y estufa/horn/parrilla/microondas/sink en la cuadrícula: no gigantes, paredes sin huecos, puertas visibles.
- `VIS-03` Muebles rotados: perspectiva 3/4, sombreados con volumen y sombras en contacto; no mesa dada vuelta.
- `VIS-04` Cocina UI lado a lado contra capturas aportadas por propietario: mismo flujo esperado, look original y propio, ingredientes con cantidad clara; faltantes no escondidos.
- `VIS-05` Comida: sprite reconocible en 64x64 cuando corresponda, 3 estados físicos documentados, iconos no sustituidos por círculos genéricos.
- `VIS-06` Paisaje de Vicuña contemporánea: vereda, plaza como contexto, puestos en cuadra y calle sin inventar enrasados arquitectónicos.
- `VIS-07` Menú/prólogo: actores ambientales no atraviesan fuente/escenarios, z-sort y escala de profundidad progresiva.
- `VIS-08` HUD Android: 16:9, 18:9, 19.5:9, 20:9, safe area, textos 125% y screenshots landscape.
- `VIS-09` Animaciones de cocina/servicio/carry: herramientas/platos no flotan, pies no desaparecen, pose consistente.
- `VIS-10` Frescura visual: objetos existentes no desaparecen al cambiar receta, hora o guardar.
Cada ficha tiene `APPROVED/REJECTED/PENDING`, fecha, screenshot ID, versión y comentario del propietario.

## 7. Matriz de dispositivos sugerida (no ejecutada)
PC Editor Unity PlayMode (baseline); Android gama baja 4GB RAM, 720p/60Hz; Android gama media 6–8GB y display 20:9; Android con notch + back button/suspensión; opcional iOS según acceso futuro. Métricas por build: FPS p50 y p5, CPU frame, memoria usada y pico, draw calls, GC alloc/frame, load secs, crash, tamaño APK, tiempo de guardado; presupuestos se negocian tras perf baseline, no inventar promesas de 60 FPS constante.

## 8. Artefacto de ejecución QA
Guarda `reports/{SHA}/{CASE_ID}.md` con comando, versión Unity, OS, dispositivo, pasos, esperado, real, timestamps, screenshots y `VERDICT`. Los fallos deben reproducirse al menos 2 veces antes de considerarse corregidos si son intermitentes, y deben anotarse también los no reproducidos. Un bug no desaparece de backlog si no hay un test de regresión.

## 9. Criterio para publicar
Bloqueantes: crash, corrupción save, imposibilidad iniciar, pedido sin resolver, doble cargo/pago, cliente encerrado, contenido inconcluso de campaña, UI principal sin interacción. Graves: proveedor inaccesible, fallos recurrentes de navegabilidad, sprites de protagonista incorrectos. Medios: errores visuales puntuales o textos, si el propietario los acepta expresamente; jamás ocultarlos en bitácora. Queda bloqueado lanzamiento si faltan pruebas mínimas de dispositivo y permiso de assets.
