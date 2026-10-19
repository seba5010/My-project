# VDC-EXP-007-DEL — Paquete UX de expansión (rescate, resumen, pizarra, mise en place, cuaderno, mensaje, radio y postal)

**Fecha (UTC):** 2026-10-19 06:50 UTC
**Baseline:** `91d471121462fa263889e31c4a6cc24ad090fa3b`
**Tarjeta:** `VDC-EXP-007-DEL` — "Paquete UX de expansión" (spec en §4 de `DISTRIBUCION_EXPANSION_MECANICAS_2026_20261019.md`)
**Estado:** PROPUESTA DELEGADA (subagente OpenCode – dirección interina); revisión de dirección y aprobación del propietario PENDIENTES
**Autor:** subagente S3 (OpenCode). Una pasada, sin Unity, sin commit/push.
**Alcance:** diseño UX de ocho superficies en 16:9 y 20:9: (1) rescate de pedido, (2) resumen del turno + reseñas, (3) especial del turno (pizarra), (4) mise en place, (5) cuaderno, (6) mensaje/teléfono, (7) radio y (8) postal. Cada sección trae objetivo, flujo compacto, wireframe ASCII, notas de formato, contrato táctil/cierre y anti-patrones.
**Límites:** este documento NO toca escenas, prefabs, arte, C#, Resources, saves ni assets originales. Los wireframes son ASCII monocromo; no se crean binarios (ningún PNG). Toda pieza gráfica que una superficie requiera queda declarada `PENDIENTE_ARTE`. Los componentes candidatos provienen del documento fuente (son propuesta, no código verificado) y todo anclaje no verificado se marca `PENDIENTE_CONFIRMAR`.

---

## 0. Fuentes, anclajes verificados y contrato común

**Fuentes leídas:**
1. `Assets/_Drop/Villa_del_Chef_Expansion_Mecanicas_Historias_Usuario_2026.md` — mecánicas `MX-01..14`, historias `VC-E01..24`, QA y §5.3 (integración UX: no una pantalla por mecánica).
2. `Assets/_Projet/Documentation/DISTRIBUCION_EXPANSION_MECANICAS_2026_20261019.md` — §2 (reconciliación de mecánicas a tarjetas) y §4 (brechas `VDC-EXP-001..007`).
3. `Assets/_Projet/Documentation/ANALISIS_DISTRIBUCION_PEDIDOS_NARRATIVA_PACIENCIA_20261019.md` — §3 (`ADR-ORDER-05`: la pizarra es modal compacto del HUD, separada del dock del teléfono, cierre inmediato, sin pausar la simulación).

**Anclajes verificados en código (grep/lectura puntual, solo nombres):**
- HUD: `HUDController.cs`. Teléfono: `PhoneUIController.cs` (vistas `Inicio, Tienda, Producto, Paquetes, Musica, Chat, Perfil, Carta, CartaDetalle, Carrito, CarritoResultado`; `MusicTab.RadioLocal`; `ChatSubtab.Conversaciones/Amigos`; badge `phoneTabBadgeObj`; safe area propia en `ApplySafeArea()`).
- Paneles existentes reutilizables: `QuestUI.cs` (Misiones), `MarketUI.cs` (mercado), `InventoryUI.cs`, `CraftingUI.cs`, `PreservationUI.cs`, `CookStationUI.cs` (cocina), `StaffMenuUI.cs`, `BuildUI.cs`, `RecipeMasteryUI.cs`, `FrenzyUI.cs`, `TutorialUI.cs`, `VendorUI.cs`, `ExpansionUI.cs`.
- Safe area: `SafeAreaFitter.cs` y `SafeAreaController.cs`. Botones: `UIFontHelper.SetupButton(...)` y `JuicyButton`.

**Anclajes NO verificados (`PENDIENTE_CONFIRMAR`):** host exacto del panel de comandas del HUD (especificación hermana HU-001..018 pendiente); vista de reseñas dentro del teléfono (hoy no existe); pestaña "Historias/Libro" (hoy no existe en `QuestUI` ni `PhoneUIController`); pizarra del chef (no hay código; solo `ADR-ORDER-05` la define como modal compacto); álbum de postales; nombre del gestor `CustomRadioManager` (el teléfono solo expone la subtab `RadioLocal`).

**Contrato común de las 8 superficies (obligatorio en cada sección):**
- Un solo nivel de modal/panel por mecánica; nada de pantallas gigantes dedicadas (documento fuente §5.3).
- Safe area respetada: ningún control bajo notch/status bar ni sobre la barra de gestos; reutilizar `SafeAreaFitter`/`SafeAreaController` (y el patrón `ApplySafeArea()` del teléfono cuando la superficie viva en ese canvas).
- Zona táctil de 44–48 px de alto por botón (primario 48, secundario 44), separación >= 8 px; reutilizar `UIFontHelper.SetupButton`.
- Texto legible: cuerpo >= 16 px a escala de referencia 540x960; contraste sobre fondos madera/marfil ya existentes; sin texto de relleno.
- Cierre claro: "Cerrar"/"Cancelar"/"Omitir" siempre visible; sin gestos ocultos obligatorios.
- Sin reemplazo de arte original: este paquete no modifica ningún sprite; iconos/ilustraciones nuevas se declaran `PENDIENTE_ARTE`.
- Cuando aplique, la superficie se usa sin pausar la simulación (rescate, pizarra, cuaderno, teléfono); solo el cierre de turno es un momento de modal (y siempre omitible).

**Resumen de integración de superficies (según §5.3 del documento fuente):**

| # | Superficie | Mecánica / historia | Anclaje de integración | Tipo |
|---|---|---|---|---|
| 1 | Rescate de pedido | `MX-03` / `VC-E02` | Sobre el panel de comandas del HUD (host `PENDIENTE_CONFIRMAR`) | Modal compacto |
| 2 | Resumen + reseñas | `MX-10` / `VC-E03`, `VC-E18` | Modal al cierre del turno + reseñas en teléfono (`PENDIENTE_CONFIRMAR` superficie) | Modal breve |
| 3 | Especial del turno | `MX-04` / `VC-E07` | Modal del HUD dentro de cocina/carta, separado del dock del teléfono (`ADR-ORDER-05`) | Modal compacto |
| 4 | Mise en place | `MX-05` / `VC-E08` | Panel accesible antes de abrir, desde cocina/carta | Panel contextual |
| 5 | Cuaderno | `MX-06` / `VC-E13`, `VC-E14` | Pestaña "Historias/Libro" desde Misiones o Teléfono | Pestaña |
| 6 | Mensaje | `VC-E20` | Teléfono existente: vista `Chat` | Vista existente |
| 7 | Radio | `MX-12` / `VC-E21` | Teléfono: `Musica` -> subtab `Radio (Local)` | Subtab existente |
| 8 | Postal | `MX-14` / `VC-E24` | Álbum junto al cuaderno o teléfono (`PENDIENTE_CONFIRMAR`) | Galería/modal |

---

## 1. Rescate de pedido / comanda bloqueada (`MX-03`, `VC-E02`)

**Objetivo:** ante un pedido bloqueado (falta insumo o estación), el jugador ve la causa real y elige una salida legítima sin softlock, sin doble cobro y sin regalar stock (depende de `VC-E01`; tarjeta `VDC-EXP-001-NV`).

**Flujo compacto:**
1. La comanda señala el bloqueo con nombre y cantidad reales del faltante (insumo/estación/proveedor).
2. El jugador toca "Resolver" en el panel de comandas del HUD (host `PENDIENTE_CONFIRMAR`) y se abre un modal compacto; la simulación sigue corriendo.
3. El modal ofrece solo opciones legítimas: comprar a vecino, sustituto con receta autorizada, posponer, y avisar/cancelar únicamente si el ADR de rescate lo permite.
4. Al confirmar, el ticket se actualiza de forma transaccional: cambia solo el comensal señalado, libera reservas una vez y no restaura paciencia gratis.
5. El modal se cierra; el último ticket vigente es el único entregable y reabrir el modal no repite saldos, XP ni reputación.

**Wireframe ASCII:**

```
+----------------------------------------------+
| HUD: oro 1250 | Dia 4 - Almuerzo | Comandas 3|
|----------------------------------------------|
| +------------------------------------------+ |
| | COMANDA BLOQUEADA - Mesa 3 - Comensal 2  | |
| | Falta: palta (0 en inventario)           | |
| | Estacion requerida: tabla de montaje     | |
| | Motivo: sin stock y vecino abierto       | |
| |------------------------------------------| |
| | [ Comprar a vecino ]   [ Sustituto ]     | |
| | [ Posponer ]           [ Avisar ]        | |
| |------------------------------------------| |
| | Confirmar cambia SOLO este comensal.     | |
| | [ Cancelar ]  (la comanda sigue vigente) | |
| +------------------------------------------+ |
| (mesas, clientes y temporizadores siguen     |
|  activos detras del modal: sin pausa)        |
+----------------------------------------------+
```

**Notas 16:9 vs 20:9:**
- 16:9 (p. ej. 1600x900): modal centrado; opciones en retícula 2x2; máximo dos columnas de texto.
- 20:9 (p. ej. 1080x2400 vertical): modal a ancho completo menos safe area; opciones en una columna de 48 px cada una; encabezado máximo 1 línea y motivo en 2 líneas; scroll interno si hay 4 opciones.
- Safe area: nunca bajo el notch superior ni sobre la barra de gestos inferior; si el modal vive en el canvas del teléfono, respetar su `ApplySafeArea()`.

**Táctil y cierre:**
- Botones de opción con alto 48 px (mínimo 44 px) y ancho >= 132 px; separación >= 8 px.
- "Confirmar" se habilita solo tras elegir una opción; "Cancelar" siempre visible y seguro (no cambia nada).
- Cerrar y reabrir no duplica reservas ni callbacks (QA de abrir/cerrar repetido).

**Qué NO hacer:**
- No convertir el rescate en una pantalla gigante dedicada por mecánica.
- No regalar ingredientes, no recargar paciencia gratis de forma repetida, no cobrar dos veces.
- No pausar la simulación ni dejar el modal sin salida si la tienda está cerrada o no hay sustituto (QA-E07).
- No rediseñar ni reemplazar sprites originales de alimentos o estaciones; cualquier ícono nuevo queda `PENDIENTE_ARTE`.

---

## 2. Resumen del turno + reseñas (`MX-10`, `VC-E03`, `VC-E18`)

**Objetivo:** al cierre, mostrar cifras derivadas de tickets finales y hasta 3 reseñas ficticias basadas en eventos reales, sin otorgar economía ni reputación adicional (tarjetas `VDC-ORD-015-OC` y `VDC-EXP-002-OC/NV`; `ShiftSummaryService` candidato).

**Flujo compacto:**
1. Al cerrar el turno, el servicio calcula entregados, abandonados y promedio desde tickets finales; con cero pedidos produce un resumen válido ("sin servicio").
2. Se abre un modal breve con las cifras y hasta 3 reseñas authored con anti-repetición.
3. "Ver todas" abre el detalle en scroll interno (nunca más de 3 por turno).
4. "Continuar" u "Omitir resumen" cierra el modal; reabrir desde el historial no recalcula ni duplica.
5. Las reseñas son solo lectura: no modifican oro, XP ni reputación.

**Wireframe ASCII:**

```
+----------------------------------------------+
| CIERRE DEL TURNO - Dia 4 - Once              |
|----------------------------------------------|
| Entregados: 12  Abandonados: 1  Prom: 3m10   |
|----------------------------------------------|
| RESENAS (max 3; derivadas de tickets reales) |
| +------------------------------------------+ |
| | "Salio al tiro; la mesa 2 espero un poco"| |
| | "Rico el pastel; falto reponer la mesa"  | |
| | "Vine por el especial y valio la pena"   | |
| +------------------------------------------+ |
|----------------------------------------------|
| [ Omitir resumen ]             [ Continuar ] |
+----------------------------------------------+
```

**Notas 16:9 vs 20:9:**
- 16:9: modal centrado; cifras en una fila; reseñas en 2 columnas.
- 20:9: una columna; cifras en dos filas cortas; reseñas con alto máximo 40 % de pantalla y scroll interno; texto de reseña que nunca se corta a mitad de línea.
- Safe area: idéntica a la superficie 1; el modal es omitible y no tapa controles persistentes (documento fuente §5.3).

**Táctil y cierre:**
- "Continuar" y "Omitir resumen" a 48 px de alto; ambos cierran el momento de cierre del turno de forma explícita.
- El resumen puede consultarse después (historial/teléfono) sin repetir la secuencia; abrir/cerrar no duplica callbacks (QA-E16).

**Qué NO hacer:**
- No bloquear el cierre del turno: el modal siempre debe poder omitirse.
- No inventar clientes ni reseñas de personas reales; no dividir por cero con cero pedidos (QA-E17).
- No usar la reseña como segunda penalización ni como recompensa económica (reputación intacta).
- No crear pantalla gigante de estadísticas ni reemplazar arte original (gráficos de estrellas/reseñas nuevos quedan `PENDIENTE_ARTE`).

---

## 3. Especial del turno — pizarra del chef (`MX-04`, `VC-E07`)

**Objetivo:** elegir 1 plato destacado del turno entre recetas desbloqueadas y producibles, mostrando inventario, faltantes y demanda prevista; la pizarra es un modal compacto del HUD, separada del dock del teléfono, con cierre inmediato y sin pausar (`ADR-ORDER-05`; tarjeta `VDC-ATR-019`).

**Flujo compacto:**
1. El jugador abre "Pizarra" desde un botón contextual en cocina/carta (host exacto `PENDIENTE_CONFIRMAR`); la simulación no se detiene.
2. La pizarra lista recetas elegibles con estado real: producible, stock, faltante y estación; las no producibles explican el motivo (QA-E08).
3. Selección + "Elegir" fija el destacado del turno; la demanda se ajusta de forma auditable.
4. "Quitar destacado" deshace la elección sin invalidar los destacados automáticos del reloj ni duplicar bonificación (QA-E09).
5. "Cerrar" devuelve el control de inmediato; la pizarra no crea una segunda economía ni otro manager de demanda.

**Wireframe ASCII:**

```
+----------------------------------------------+
| PIZARRA DEL CHEF - Turno: Once               |
|----------------------------------------------|
| Destacado propuesto: Cazuela de vacuno       |
| Producible ahora: SI (stock 6, olla libre)   |
| Demanda prevista: alta                       |
|----------------------------------------------|
| Recetas elegibles (scroll):                  |
|  ( ) Carbonada    - stock insuficiente       |
|  (x) Cazuela      - seleccionada             |
|  ( ) Humitas      - sin estacion compatible  |
|----------------------------------------------|
| [ Elegir destacado ]        [ Quitar ]       |
| [ Cerrar ]  (modal del HUD, no del telefono) |
+----------------------------------------------+
```

**Notas 16:9 vs 20:9:**
- 16:9: pizarra como panel lateral derecho o modal centrado; lista y detalle en 2 columnas.
- 20:9: modal a una columna; lista compacta a 3 filas visibles con scroll; la etiqueta de estado ocupa línea propia; sin tapar los controles de cocina en 540x960 (documento fuente §5.3).
- Safe area: modal del HUD, separado del dock del teléfono (`ADR-ORDER-05`); nada bajo notch ni gestos.

**Táctil y cierre:**
- "Elegir"/"Quitar" a 48 px; "Cerrar" a 44–48 px y siempre visible (cierre inmediato, sin gestos ocultos).
- Sin confirmaciones extra: elegir y quitar son reversibles hasta el cierre del turno.

**Qué NO hacer:**
- No pantalla completa dedicada ni integración en el dock del teléfono (`ADR-ORDER-05`).
- No exigir día real, ingreso diario ni penalizar por no abrir la pizarra.
- No duplicar la bonificación de los 1–3 destacados automáticos del reloj (`WorldClockManager`).
- No reemplazar arte original; si se requiere una pizarra nueva o iconos, declarar `PENDIENTE_ARTE`.

---

## 4. Mise en place (`MX-05`, `VC-E08`)

**Objetivo:** antes de abrir, sugerir insumos y lotes preelaborables reales según carta/franja; el botón "Planificar" asigna tareas (incluido el ayudante contratado), nunca "cocina todo mágicamente" (tarjeta `VDC-ATR-021`; `KitchenPrepPlanner` candidato).

**Flujo compacto:**
1. El panel "Mise en place" es accesible antes de abrir desde cocina/carta (host `PENDIENTE_CONFIRMAR`).
2. Muestra predicción (franja/carta), insumos con tienes/faltan/origen, y lotes sugeridos con estación y tiempo reales.
3. El jugador marca lotes y pulsa "Planificar": se crean tareas en estaciones libres; con ayudante activo se asignan rutas válidas, sin teletransporte.
4. "Solo ver" consulta sin efectos; "Cerrar" sale sin tocar stock ni colas.
5. La predicción es sugerencia, no garantía de demanda; cantidades y costos provienen del inventario real y respetan capacidad de mesas y mostrador.

**Wireframe ASCII:**

```
+----------------------------------------------+
| MISE EN PLACE - Previo a apertura (08:00)    |
|----------------------------------------------|
| Prevision: 8 comensales (franja almuerzo)    |
| Plato probable: Pastel de choclo (x3)        |
|----------------------------------------------|
| Insumo         Tienes  Faltan   Origen       |
| choclo              4       3   huerto       |
| carne               2       1   vecino       |
|----------------------------------------------|
| Lotes sugeridos (sugerencia, no garantia):   |
|  ( ) Base de pastel x2   horno libre  25s    |
|  (x) Salsa base x1       olla ocupada        |
|----------------------------------------------|
| [ Planificar ]   [ Solo ver ]     [ Cerrar ] |
+----------------------------------------------+
```

**Notas 16:9 vs 20:9:**
- 16:9: tabla de insumos con columnas completas y lotes a la derecha (dos bloques).
- 20:9: tabla reducida (insumo/tienes/falta) con origen en línea breve; lotes en lista vertical; el panel puede comportarse como hoja inferior de hasta 70 % de alto con scroll.
- Safe area: si es hoja inferior, dejar libre la franja de gestos; texto de filas >= 16 px.

**Táctil y cierre:**
- Filas de selección con zona táctil >= 44 px; "Planificar" a 48 px (primario); "Solo ver" y "Cerrar" a 44 px.
- Salir con selección marcada pide confirmación breve y clara ("descartar selección"); cerrar nunca planifica por accidente.

**Qué NO hacer:**
- No "cocinar todo" con un clic; no crear producción sin estación, tiempo o stock.
- No bloquear la apertura si el jugador ignora el panel (QA-E19: cocina y progreso base siguen disponibles).
- No pantalla gigante ni manager duplicado de planificación; no reemplazar arte original (piezas nuevas `PENDIENTE_ARTE`).

---

## 5. Cuaderno sin portada (`MX-06`, `VC-E13`, `VC-E14`)

**Objetivo:** coleccionar páginas ganadas por acciones reales, con recuerdos ficticios etiquetados y notas culinarias separadas de hechos documentados; flags idempotentes, cinco páginas iniciales (tarjeta `VDC-ATR-011`; `VillageNotebookService` candidato).

**Flujo compacto:**
1. Un evento real (primera compra a Elena, primera receta regional preparada/pagada, cierre de turno comunitario) habilita una página con flag único; una notificación local breve avisa sin insistir.
2. El jugador abre la pestaña "Historias/Libro" desde Misiones (`QuestUI`) o Teléfono (anclaje `PENDIENTE_CONFIRMAR`), sin nuevo botón permanente si ya hay acceso a misiones.
3. Navega páginas 1..5; cada página muestra recuerdo ficción ("FICCION"), ilustración o placeholder, y nota culinaria con fuente interna.
4. Reabrir no duplica recompensa (QA-E14); guardar/cargar conserva el desbloqueo (QA-E03).
5. Omitir el cuaderno jamás bloquea cocina, quests ni progreso base (QA-E19); no sustituye los 21 quests existentes.

**Wireframe ASCII:**

```
+----------------------------------------------+
| CUADERNO SIN PORTADA - Pagina 2 de 5         |
|----------------------------------------------|
| [1][2][3][4][5]  (pestanas de pagina)        |
|----------------------------------------------|
| FICCION (etiquetado; no es cita historica)   |
| "Se encendio el horno y la cuadra despertó  |
|  con olor a pan."                            |
|----------------------------------------------|
| Nota de cocina: la masa reposa 10 minutos.   |
| Fuente: registro de partida (ficticio).      |
|----------------------------------------------|
| [ Anterior ]  [ Siguiente ]        [ Cerrar ]|
+----------------------------------------------+
```

**Notas 16:9 vs 20:9:**
- 16:9: dos columnas (índice de páginas / página abierta).
- 20:9: una columna; pestañas de página como fila superior; texto con scroll y ancho de lectura <= 60 caracteres.
- Safe area: cabecera fuera del notch; botonera fuera de la franja de gestos.

**Táctil y cierre:**
- "Anterior"/"Siguiente"/"Cerrar" a 44–48 px; pestañas [1..5] con zona táctil >= 44 px.
- Sin barra de acciones oculta; la página nunca queda a medio scroll al reabrir.

**Qué NO hacer:**
- No afirmar que es documento histórico real ni atribuir citas/recetas inventadas a Gabriela Mistral o personas reales.
- No pantalla dedicada obligatoria ni bloqueo de progreso si el jugador no la lee.
- No reemplazar arte original; ilustraciones nuevas del cuaderno quedan `PENDIENTE_ARTE`.

---

## 6. Mensaje / teléfono (`VC-E20`)

**Objetivo:** recibir mensajes ficticios del barrio, en cola local, que abran encargos reales; sin fingir conexión, sin notificaciones persistentes falsas y sin duplicar recompensas (tarjeta `VDC-PHONE-002`; `VillageMessageService` candidato).

**Flujo compacto:**
1. Un flag real (quest/hito) encola un mensaje authored; se muestra una sola notificación local acotada (badge del teléfono, `phoneTabBadgeObj` verificado) y desactivable en opciones.
2. El jugador abre Teléfono -> `Chat` (`ChatSubtab.Conversaciones`) y lee el mensaje.
3. "Ver misión" abre la quest real (`QuestManager`); "Marcar leído" limpia el badge y evita repetir la notificación (QA-E16: abrir 20 veces no duplica callbacks).
4. Si el jugador ignora el mensaje, la bandeja no insiste ni bloquea nada; todo funciona offline (QA-E19, QA-E21).
5. Los mensajes son ficción declarada: nunca simulan envío a usuarios reales ni acceso a mensajería de terceros.

**Wireframe ASCII:**

```
+----------------------------------------------+
| TELEFONO - Chat - [Conversaciones] [Amigos]  |
|----------------------------------------------|
| +------------------------------------------+ |
| | Elena (Panaderia)                        | |
| | "Te dejo un encargo para manana."        | |
| | [ Ver mision ]     [ Marcar leido ]      | |
| +------------------------------------------+ |
| (aviso local una vez; el badge desaparece    |
|  al marcar leido; bandeja sin insistencias)  |
|----------------------------------------------|
| [ Cerrar telefono ]                          |
+----------------------------------------------+
```

**Notas 16:9 vs 20:9:**
- 16:9: lista y detalle lado a lado dentro del teléfono.
- 20:9: dos niveles máximo (lista -> detalle) o burbujas apiladas; texto largo con scroll, nunca cortado; el teléfono ya usa su propia safe area (`ApplySafeArea()`).
- Safe area: respetar notch; el badge se ancla al tab del teléfono sin invadir controles del HUD.

**Táctil y cierre:**
- Filas de conversación >= 44 px de alto; "Ver misión"/"Marcar leído" a 44–48 px; "Cerrar teléfono" a 48 px, visible sin gestos.
- Abrir/cerrar repetido no añade listeners ni callbacks duplicados.

**Qué NO hacer:**
- No notificaciones persistentes falsas ni reintentos agresivos; no duplicar recompensas del encargo.
- No añadir una app nueva si `Chat` ya existe (evitar inflar el dock y los botones permanentes).
- No simular chats con personas reales; no reemplazar arte original (iconos nuevos `PENDIENTE_ARTE`).

---

## 7. Radio de la Villa (`MX-12`, `VC-E21`)

**Objetivo:** titulares ficticios de una frase, apoyados solo en flags reales de la partida, reproducibles desde el teléfono sin streaming ni emisora real; opcional y sin interrumpir controles (tarjeta `VDC-EXP-005-OC/NV`; `CustomRadioManager` candidato, nombre `PENDIENTE_CONFIRMAR`).

**Flujo compacto:**
1. Eventos confirmados (servicio, quest, especial) generan titulares authored con anti-repetición; nada se inventa sin flag.
2. El jugador abre Teléfono -> `Musica` -> subtab `Radio (Local)` (existente en código: `MusicTab.RadioLocal`).
3. Lee o escucha titulares etiquetados como radio ficticia del juego; play/pausa es manual y opcional.
4. Sin internet o sin sesión de música el contenido sigue disponible (offline-first, QA-E21); la reproducción nunca bloquea el gameplay (VC-E21).
5. Cambiar de pestaña o cerrar el teléfono detiene o pausa limpio, sin estados colgados ni emisoras fantasma.

**Wireframe ASCII:**

```
+----------------------------------------------+
| TELEFONO - Musica - [Radio (Local)]          |
|----------------------------------------------|
| CABINA FICTICIA (offline; sin emisora real)  |
| +------------------------------------------+ |
| | TITULARES (1 frase; flags reales)        | |
| | - "El restaurante presento su receta de  | |
| |    horno numero uno."                    | |
| | - "Elena despacha un encargo del barrio."| |
| +------------------------------------------+ |
| [ < ]   [ reproducir/pausar ]   [ > ]        |
| Volumen [------o-----]  (pistas licenciadas  |
| de Assets/Audio; auditoria PENDIENTE)        |
|----------------------------------------------|
| [ Cerrar telefono ]                          |
+----------------------------------------------+
```

**Notas 16:9 vs 20:9:**
- 16:9: tarjeta de cabina ancha con lista de titulares al lado.
- 20:9: reproductor compacto (carátula ~96 px) arriba y titulares con scroll; slider de volumen con tirador >= 44 px o botones +/- de 44 px.
- Safe area: la subtab vive dentro del teléfono; reutilizar su layout y no tapar el botón de cerrar.

**Táctil y cierre:**
- Play/pausa a 48 px; anterior/siguiente a 44 px; "Cerrar teléfono" 48 px siempre visible.
- Sin autoplay forzado; el audio se detiene al cerrar o al desactivar notificaciones/radio en opciones.

**Qué NO hacer:**
- No simular una emisora real de Vicuña ni depender de Spotify/YouTube o de red (QA-E21).
- No audio sin licencia (auditoría de audio y legal pendiente); no interrumpir controles ni el servicio.
- No reemplazar arte original; carátulas o iconos nuevos quedan `PENDIENTE_ARTE`.

---

## 8. Postal del primer local (`MX-14`, `VC-E24`)

**Objetivo:** celebrar hitos visuales con una comparación "antes/después" basada en el layout guardado; la captura de foto es opcional y su ausencia o desactivación no rompe nada (tarjeta `VDC-ATR-011`).

**Flujo compacto:**
1. Un hito (primera mesa, primer ayudante, expansión, 5 estrellas) genera una postal con datos de layout (representación liviana primero).
2. Aviso local breve y descartable; nunca bloquea el turno ni exige abrir el teléfono.
3. El jugador abre la postal (álbum junto al cuaderno o teléfono; anclaje `PENDIENTE_CONFIRMAR`) y ve ANTES/HOY con pie de foto.
4. "Guardar en álbum" conserva la entrada en save (datos, no imágenes gigantes); la foto real en Android solo con permiso explícito (QA pendiente).
5. Omitir la postal deja el restaurante íntegro; mover muebles no corrompe postales ya guardadas.

**Wireframe ASCII:**

```
+----------------------------------------------+
| POSTAL - Hito: primer ayudante contratado    |
|----------------------------------------------|
| +-------------------+  +-------------------+ |
| | ANTES (dia 1)     |  | HOY (dia 12)      | |
| | 2 mesas, cocina   |  | 4 mesas, barra,   | |
| | minima            |  | huerto activo     | |
| | (layout guardado) |  | (layout actual)   | |
| +-------------------+  +-------------------+ |
| Pie: "Mismo local, otra vida."               |
|----------------------------------------------|
| [ Guardar en album ]               [ Cerrar ]|
| (foto real Android: permiso opcional,        |
|  PENDIENTE_CONFIRMAR almacenamiento)         |
+----------------------------------------------+
```

**Notas 16:9 vs 20:9:**
- 16:9: ANTES/HOY en dos tarjetas lado a lado.
- 20:9: tarjetas apiladas (ANTES arriba) o comparador deslizante con riel alternativo por botones; pie de foto máximo 2 líneas.
- Safe area: si la postal se muestra en modal, cabecera bajo notch y botones sobre la franja de gestos.

**Táctil y cierre:**
- "Guardar en álbum" a 48 px; "Cerrar" a 44–48 px; el comparador admite arrastre Y botones (accesibilidad, sin depender de gesto fino).
- Cerrar no descarta la postal generada; guardar no crea archivos enormes ni subidas.

**Qué NO hacer:**
- No generar archivos gigantes ni depender de nube; no compartir ni capturar pantalla sin consentimiento.
- No bloquear el juego si el permiso de foto se rechaza o si no hay captura.
- No reemplazar arte original; ilustraciones o marcos de postal quedan `PENDIENTE_ARTE`.

---

## 9. Cumplimiento de criterios de aceptación (`VDC-EXP-007-DEL`)

Criterios literales de §4 (spec de la tarjeta) y su ubicación en este documento:

| Criterio literal | Dónde se cumple | Evidencia |
|---|---|---|
| Flujo compacto | "Flujo compacto" en secciones 1–8 | 4–5 pasos por superficie, un solo modal/panel por mecánica, sin navegación anidada mayor a dos niveles |
| Safe area | "Notas 16:9 vs 20:9" en secciones 1–8 y contrato común (§0) | Ningún control bajo notch/status bar ni sobre la franja de gestos; reutiliza `SafeAreaFitter`, `SafeAreaController` y el patrón `ApplySafeArea()` del teléfono |
| Botones 44–48 px | "Táctil y cierre" en secciones 1–8 y contrato común (§0) | Alto táctil 48 px primario y 44 px secundario (nunca menor), separación >= 8 px, reuso de `UIFontHelper.SetupButton` |
| Texto legible | Contrato común (§0) y notas por superficie | Cuerpo >= 16 px a escala 540x960, contraste sobre fondos existentes, ancho de lectura <= 60 caracteres, sin texto de relleno |
| Cierre claro | "Táctil y cierre" en secciones 1–8 | "Cerrar"/"Cancelar"/"Omitir" siempre visible en cada superficie; pizarra con cierre inmediato (`ADR-ORDER-05`); resumen omitible |
| Sin pantalla gigante por mecánica | Tabla "Resumen de integración" (§0) y contrato común | Las 8 superficies son modal compacto, panel contextual, pestaña o vista existente del teléfono; ninguna exige escena ni pantalla nueva completa (§5.3 del documento fuente) |
| Sin reemplazo de arte original | Límites (encabezado), contrato común (§0) y "Qué NO hacer" en secciones 1–8 | No se modifica ningún sprite/scene/prefab; piezas nuevas declaradas `PENDIENTE_ARTE`; este entregable no contiene binarios |

**Pendientes declarados:**
- `PENDIENTE_CONFIRMAR`: host del panel de comandas (HU-001..018); superficie de reseñas en el teléfono; pestaña Historias/Libro; modal de pizarra (sin código hoy); álbum de postales; nombre `CustomRadioManager`; valores finos de CanvasScaler/tamaños en unidades de UI.
- `PENDIENTE_ARTE`: cualquier mockup gráfico de las 8 superficies y los iconos/ilustraciones nuevas (cuaderno, postal, carátulas de radio, pizarra); no se generan binarios en esta carpeta.
- Dependencias de terceros ya señaladas por las tarjetas: `ADR` de rescate, `VDC-ORD-015-OC` (resumen), auditoría de audio/legal (radio), permiso/almacenamiento Android (postal).

**Nota final:** esta propuesta no toca escenas, prefabs, arte, C#, Resources ni saves; queda a revisión de dirección y aprobación del propietario antes de cualquier integración en Unity.
