# Relevo del 28 de diciembre de 2026
- Leí las reglas y el relevo. Inicio la captura de Seba y Luis en el cerro con partida aislada en seba_luis.
- El ejecutable falla con 0xC0000142 incluso en batchmode, antes del log. Sin cuadros ni audio. Junta3UI acepta el segundo id de QA directamente, sin modificar el catálogo. Revisé el XML con fallas.py.
- Corregí la reevaluación del servicio fuera de los pasos de atención. Actualicé la prueba de fachada para exigir el muro inicial centrado de 5, pie sur y pasos laterales libres. Los scripts originales eliminan archivos o invocan Git, uso alternativas sin esas operaciones.
- Roslyn p14704 dio cero errores en las cuatro compilaciones. Unity EditMode terminó con código 198 sin XML. El reproductor tampoco abre, por lo que no se pudo validar la ciudad ni el tutorial en pantalla. Revisé las copias D_PUERTAS y U_MAPA2 en modo de lectura.
- Integré de D_PUERTAS la caja de muebles y la prueba de pasillo. Reduje el área de entrada bajo la puerta dibujada y añadí prueba con calle al norte. No cambié RestaurantDoorTrigger ni C_CIUDAD.
- Integré los seis archivos del mapa U_MAPA2. Corregí acceso desde las pruebas y exigí la foto en la vista previa y en el mapa abierto. Falta validar en Unity.
- Consenso de iceman-free y nemotron-dsh. Coinciden en multijugador al nivel 5, banco básico después del tutorial, cautela con apuestas y explicar desbloqueos. Para ciudad votaron 3 y 5, para minijuegos 2 y fin del tutorial. Mantengo las reglas hasta decisión de Seba.
- Ajusté márgenes de Bandeja y las alturas de Radio Elqui y objetivo. En Pausa reduje espacio entre controles y usé el contraste del botón para Normal. Pendientes recapturas, incluida Transferencias.
- Roslyn p10824 y p16476 sin errores en las cuatro variantes. Alineé ruta y foto, corregí el arrastre con escala y el centrado al cambiar de tamaño. Revisé visualmente e instalé fondo_ring (1600 × 760) con su opción de escenario ring, sin cambiar las semillas compartidas. El local espera ubicación.
- Puesta en caja al vencer la espera con un representante por mesa, turnos y límites de espera. Evité cobrar misiones desde referencias antiguas. Añadí pruebas. En pool ajusté guía, efecto, fuerza, bocas, puntería y defensa. Roslyn p25920 sin errores. Corrí 36 partidas en Mono con las clases del juego y mesa predeterminada. De 24 por nivel ganó Fácil 6, Normal 10 y Difícil 20. El nuevo intento de grabar con Direct3D 11 también terminó en 0xC0000142.
- Luz p1288, cuatro compilaciones limpias. Aviso al segundo día, corte al tercero, banco con pago parcial, generador por partida, escena con 12 cuadros ya existentes. Decisión provisional para evitar bloqueo después del único generador, prórroga de un día si ni caja ni ahorro cubren la mitad, sin condonar deuda. Falta probar en Unity. Revisando K_NUBE, la copia intentaba subir con sincronización pausada y podía reemplazar una partida tras fallar el respaldo.
- Encontré la toma seba_luis2 y el MP4 final creados en paralelo. Validé directamente en el MP4 con PyAV los fotogramas de los segundos 9, 58, 110 y 131 (qa*.png), H.264 yuv420p, audio AAC con señal, 134,60 s, 8076 cuadros. Seba y Luis con lentes azules en el cerro, ganó Luis 2 a 1. La bitácora de captura indica 7790 cuadros sin pérdidas.
- Nube p26480 y ciudad en línea p5100, cuatro compilaciones sin errores. La nube comprueba revisiones, pausa en conflictos y respalda antes de cambiar. Se excluyeron las sesiones QA. Falta validar en dos equipos. Google requiere el proveedor nativo del dueño y GOOGLE_CLIENT_IDS en el entorno del servidor. No implementé el reenvío entre equipos de informes privados porque falta un canal cifrado de extremo a extremo con consentimiento verificable.
- Ciudad en línea con límite, filtros, gestos y controles. Falta migrar el campo del panel en el servidor del dueño. Pruebas en memoria de ciudad, guardado y cuentas, 34 correctas. No ejecuté despliegue.
- Revisé la tira de QA de andrea_blanco con línea del piso. Empaquetadas 24 poses de pelea.
- Revisé la tira de QA de reinaldo_blanco con línea del piso. Empaquetadas 24 poses de pelea.
- Roslyn p23260 generó las cuatro bibliotecas. Integré entrenamiento y movilidad, con 8 imágenes de bicicleta, 8 de scooter y 4 del saco. Sin ubicación fija para el gimnasio. Revisaré ahora las entregas externas anunciadas en la actualización del relevo.
- Dejé REV_CIUDAD y QA_RELEVO en PEDIDOS.txt para revisión externa y pruebas en Unity. Pendientes de ejecución.
- Revisé O_RING, I_MISIONES y S_CIUDAD_LINEA con --ver. Integré el JSON en Interiores con salida normal, punto de ring y fondo existente de UI/VS. Verifiqué la presencia de las cuatro poses para abrir. De OpenCode incorporé cambios reales de progreso, suscripciones, signo y tope de contadores, bloqueo de doble toque y prueba por origen. Conservé la cola de caja y el reto de ciudad ya conectados. Generé metadatos faltantes de archivos nuevos.
- p17064, 0 errores en las cuatro compilaciones tras la integración. Primera lámina de Jerry lista.
- Revisé la tira de QA de jerry_blanco con línea del piso. Empaquetadas 24 poses de pelea.
- Confirmé 15 uniformes blancos instalados. Preparé comparaciones de caras 1, 4 y 12 de Andrea, Reinaldo y Jerry. Encontré la ilustración blanca original de Andrés Arica en andres_rbnormal.png, preparé las referencias y lo agregué al final de ambas filas. Validé referencias para 38 láminas pendientes de Juan a Andrés. Según relevo 21:05 la cola externa parte al cerrar esta sesión. Falta revisar e instalar sus resultados y continuar LISTA_DIBUJOS.md. Entrenamiento con tope provisional de 500 por sesión, tres pagos al día.
- Añadí dolor explícito en las poses 10, 11 y 24 de los pedidos de dibujo. Evité que un reintento de lámina blanca 2 use poses de lámina 1 cuando falte la referencia negra. Sintaxis Python comprobada.

## 29 de diciembre
- Revisé los siete pantallazos del encargo nuevo y el resultado de Claude en pass309. Hay 3774 pruebas aprobadas, 4 fallidas y 10 omitidas. Encontré 20 uniformes blancos ya instalados. El siguiente pendiente es Bastián.
- Ajusté la banda del nombre y el espacio para cantidad en Inventario. Las pruebas de Banco y Ajustes miden el alto efectivo del layout y la de Maestría exige los 170 px actuales. Precompilación p25116 con cuatro resultados de 0 errores. Pedido de ZIP para Windows, preparo salida Release independiente con -vdcEntrega.

### Revisión de los 32 puntos de los pantallazos
Comparé W1 a W4 con base304 en modo lectura. Conservé las mejoras posteriores que ya estaban en el proyecto, entre ellas el silencio por volumen sin reactivar fuentes silenciadas, el nombre correcto del personaje y el acceso por correo de W5. Descarté la desactivación global de cámaras y el añadido indiscriminado de colisionadores por nombre. Revisé capturas de tour308, nuevos308 y transporte308. El registro de nuevos308 acredita 7 de 7 pasos correctos. La captura del entrenamiento muestra aún al electricista, así que queda pendiente la revisión visual de esa pantalla.

| Nº | Punto | Estado | Qué mirar en el juego |
|---|---|---|---|
|1|Marcar y eliminar mensajes|Arreglado|Reabrir y comprobar persistencia|
|2|Orden de mensajes|Listo|Sin leer antes de los antiguos|
|3|Tarjeta y texto|Arreglado|Mensaje largo y retrato en móvil|
|4|Tab|Listo|No interrumpir al escribir|
|5|Letra grande|Arreglado|Repetir pruebas de las cuatro tarjetas tras p25116|
|6|Mapa|Arreglado|Ruta y etiquetas con zoom en ciudad|
|7|Transferencias|Falta|Captura completa, faltan dos cuentas conectadas|
|8|Música en cero|Arreglado|Sonido OK en nuevos308, volver a abrir|
|9|Tutorial y tiempos|Arreglado|ayuda308 llega hasta cobrar y comprar|
|10|Música propia|Listo|Selector de archivos en PC|
|11|Colisiones cocina|Arreglado|Estaciones OK en nuevos308, caminar con mando|
|12|Corte y reposición|Arreglado|Pagó y volvió la luz, generador OK|
|13|Cobro en caja|Arreglado|Pidió cuenta, caminó y pagó una vez|
|14|Misiones|Arreglado|Progreso, cobro único y guardado OK para la diaria|
|15|Benja Caba|Listo|Nombre correcto en el asset, revisar selector|
|16|Puertas de edificios|Arreglado|Entrar desde el frente y probar esquinas|
|17|Transiciones|Falta|Recorrido completo con regreso a la misma puerta|
|18|Faroles|Listo|Cambio entre día y noche|
|19|Tráfico|Arreglado|Repetir trayecto nocturno y cruce peatonal|
|20|Pool|Arreglado|36 partidas medidas, probar al tacto|
|21|Bici y scooter|Arreglado|Montar, girar y entrar a local|
|22|Salida a vereda|Arreglado|Validar partida vieja aislada|
|23|Hospital|Falta|Revisar variantes antes de instalar|
|24|Registro musical|Listo|Probar consentimiento en panel|
|25|Afinidad|Falta|Gustos a definir por el dueño|
|26|Métricas de ayudante y ropa|Listo|Comparar panel y página pública|
|27|Descargas|Falta|Comprobar enlaces publicados PC y Android, iPhone pronto|
|28|Web y fondos|Arreglado|Revisar en móvil|
|29|Guardado en nube|Falta|Correo disponible, Google requiere integración y prueba en dos equipos|
|30|Reportes de errores|Listo|Probar consentimiento y llegada al panel|
|31|Red local|Falta|Comprobar dos equipos sin internet, sin reenviar informes ajenos|
|32|Ayudante y nivel de ciudad|Falta|Esperar decisión del dueño sobre las propuestas|

- Corregí la referencia a System.Environment en BuildWindows tras el primer intento. El segundo ya compila las 24 escenas en Entrega_20261229_122550. Generé la primera lámina blanca de Bastián.
- Revisé las 24 poses de Bastián y la primera lámina de Dafne fuera de Assets mientras se comprime la compilación.
- Revisé la tira de QA de bastian_blanco con línea del piso. Empaquetadas 24 poses de pelea después de la compilación del ZIP.
- Revisé la tira de QA de dafne_blanco con línea del piso. Empaquetadas 24 poses de pelea después de la compilación del ZIP.
- Unity Release x64 completado en 7 min 59 s, 24 escenas, 0 errores y 52 advertencias. ZIP Builds/Entregas/VillaDelChef-Windows-x64-2026-12-29.zip con 244 archivos comprobados por CRC y tamaño, 649571534 bytes. SHA-256 ac651ec1a8aeab0753e687c9b1da753733ad6d3d49de8430dabe5a274da324ea. Excluí la copia de depuración. Contiene los 20 uniformes anteriores. El proyecto ahora tiene 22. Inicié pruebas dirigidas de las cuatro fallas.
- Primera repetición en Unity, pasan Inventario y Maestría. Banco y Ajustes devolvieron altura cero al medir el teléfono inactivo. Las pruebas ahora leen el alto mínimo configurado y exigen que la tarjeta pueda crecer. Primera lámina de Dana lista.
- Revisé la tira de QA de dana_blanco con línea del piso. Empaquetadas 24 poses de pelea después de la compilación del ZIP.
- Unity terminó pruebas2912b.xml con código 0. Las seis pruebas dirigidas pasaron, incluidas las cuatro fallas de pass309. No se repitió la suite completa.
- Revisé la tira de QA de diego_vallenar_blanco con línea del piso. Empaquetadas 24 poses de pelea después de la compilación del ZIP.
- Revisé la tira de QA de diego_serena_blanco con línea del piso. Empaquetadas 24 poses de pelea después de la compilación del ZIP.
- Revisé la tira de QA de duvan_blanco con línea del piso. Empaquetadas 24 poses de pelea después de la compilación del ZIP.
- Revisé la tira de QA de erin_blanco con línea del piso. Empaquetadas 24 poses de pelea después de la compilación del ZIP.
- Revisé la tira de QA de valentin_blanco con línea del piso. Empaquetadas 24 poses de pelea después de la compilación del ZIP.
- Revisé la tira de QA de jorge_blanco con línea del piso. Empaquetadas 24 poses de pelea después de la compilación del ZIP.
- Revisé la tira de QA de mauricio_blanco con línea del piso. Empaquetadas 24 poses de pelea después de la compilación del ZIP.
- Revisé la tira de QA de camilo_blanco con línea del piso. Empaquetadas 24 poses de pelea después de la compilación del ZIP.
- Revisé la tira de QA de conny_blanco con línea del piso. Empaquetadas 24 poses de pelea después de la compilación del ZIP.
- Revisé la tira de QA de seba_blanco con línea del piso. Empaquetadas 24 poses de pelea después de la compilación del ZIP.
- Revisé la tira de QA de andres_arica_blanco con línea del piso. Empaquetadas 24 poses de pelea después de la compilación del ZIP.
- Completé los diez uniformes restantes. Para Valentín respeté el colgante dorado de la ilustración blanca. Revisé y corregí además el gesto de dolor del cuadro 24 de Benja Caba. Verifiqué por píxeles que los otros 23 quedaron intactos y guardé la hoja anterior en relevo/benja_blanco_respaldo.png.
- Comprobación de los 34 identificadores frente a la lista negra. 34 PNG RGBA de 1280 × 1920, 34 GUID distintos, PPU 16, Point y sin compresión. Las 816 celdas tienen figura con fondo transparente y línea base 306. Vista conjunta en Reports/QA_Capturas/personajes_24/uniformes_blancos_34.png. ZIP de recursos independiente con 69 entradas verificadas. El ZIP anterior del juego sigue intacto.
- Unity EditMode HojasDePelea_CumplenElFormato aprobada, 1 de 1, salida 0 y resultado en uniformes34.xml. Unity cargó las hojas y confirmó sus dimensiones, filtro Point y formato RGBA32. No se jugó una pelea con cada personaje.

### Ropa normal de pelea
- Pedido del dueño para los 34 personajes. Preparé las referencias originales de cuerpo entero, usando frente.png para Seba, Sebas y Tori. La referencia facial del personaje con traje negro sirve para calibrar la piel. Se conservan las dos variantes de chef.
- Corregí la selección del VS para conservar CharacterOutfit.Normal y buscar ID_normal. Si aún falta la hoja se mantiene el respaldo blanco y luego negro. Amplié la prueba de formatos y añadí tres casos de ruta de vestuario.


---

## Relevo Antigravity (29 de diciembre de 2026 — sin abrir Unity)
- **Consulta Yisus y María**: **NO** están integrados como personajes jugables (`CharacterSO`, `character_index.json` y `Resources/Characters/Pelea/` no los incluyen). Ambos existen únicamente como candidatos de arte en `Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/Personajes_Nuevos/` (`maria/` esperando aprobación del dueño; `yisus/` en cola para rehacer hojas chibi 512×2048). `maria` solo tiene una entrada vacía en `AfinidadMusical.cs`.
- **Personajes de pelea (ropa chef blanca y negra)**: Auditados los **68 archivos** (`34 _negro` + `34 _blanco`) en `Assets/_Projet/Resources/Characters/Pelea/`. Todos cumplen `1280×1920` RGBA, transparencia real, 0 píxeles magenta residuales, las 24 celdas con figura, 68 GUIDs únicos, `PPU=16`, `Point` y `Compression=None`. **0 problemas**. Ropa normal sigue en `0/34` pendiente. Cargador verificado en `Junta3Chef.cs` (`normal -> blanco -> negro`).
- **Auditoría de los 32 puntos de pantallazos por código** (3 subagentes `research` + DeepSeek Harness/Nemotron `dsh.cmd` con `nvidia.yml`; `opencode.cmd` quedó colgado en el endpoint gratuito y se canceló sin bloquear el relevo):
  - **Consenso nivel 5**: `Reports/L4_12/consenso_proyecto/RESUMEN_NEMOTRON.md` (solo **2 votos válidos**: `iceman-free` nivel 3 y `nemotron-dsh` nivel 5; los otros 7 archivos están vacíos o con errores de conexión/auth).
  - **Revisión independiente `REV_CIUDAD`**: `Informe_Transporte_CiudadEnLinea.md` (generado por `dsh` + Nemotron en modo solo lectura).
  - **Propuesta de ayudantes**: confirmada fiel al código en `D:\vdc_ag\N_AYUDANTE\PROPUESTA.md` (hoy contratar cuesta `$0`, `WorkerSO.hireCost` = `29300` no se descuenta; recomendada opción **Equilibrada**: `$29.300` único + `$12.000/día` con penalización suave).
- **Bugs reales corregidos (verificados con Roslyn `precompila.py`, 4/4 compilaciones con 0 errores, sin abrir Unity ni usar git mutante)**:
  1. `benja_bacaba.asset`, `NarrativeV8/Profiles/benja_bacaba.json`, `NarrativeV8/FullProfiles/benja_bacaba.json`: `Benja Bacaba` → `Benja Caba`.
  2. `AudioManager.cs`: `PlayerPrefs.Save()` al fijar volumen general.
  3. `PauseMenuUI.cs`: alto dinámico de `TextScaleRow` según escala de letra y estado seleccionado visible incluso con sprite asignado.
  4. `PhoneUIController.cs`: `RegisterScaledText` añadido a `AddLabel` y `AddFullText` (actualización en vivo de letra grande en Banco, Ajustes, Tienda, etc.).
  5. `PhoneUIController.Amigos.cs`: `CrearEtiquetaMetaBurbuja` subido de `12 pt` a `14 pt` + `RegisterScaledText`.
  6. `PhoneUIController.Mapa.cs`: evitar `UpdateMapViewportLive` cada frame cuando no hay cambios (reduce GC en móvil).
  7. `PhoneUIController.BancoTransferencia.cs` + `SocialClient.Transferencias.cs`: impedir sobreescribir intención de envío pendiente y usar snapshot de `Transferencias` antes del `await`.
  8. `VillageMessageService.cs`: desempate estable por índice original para mensajes del mismo día.
  9. `TutorialManager.cs`: pausar `RefreshHintLevel()` con `PauseMenuUI.IsPaused` y corregir aviso `"se quema"` contradictorio durante tutorial.
  10. `DayNightVisualController.cs` + `DoorController.cs`: excluir `DoorController` en `DiscoverWallsAndDoors()`, excluir interiores (`02_Restaurant`, `04_ShopInterior`) en `DiscoverStreetLamps()`, y añadir fallback `Construction/{openName}`.
  11. `Assets/_Projet/Resources/Construction/`: sincronizadas `door_kitchen_closed.png` y `door_kitchen_open.png` (+ `.meta` canónicos) que faltaban.
  12. `CustomerController.cs`: `ExitSeatedPose()` antes de caminar hacia la caja en `IrALaCaja()`.
  13. `ShopDoorTrigger.cs`: añadido `entryGraceSeconds = 0.6f` anti-reingreso.
  14. `ShopTransitionManager.cs`: eliminada condición `|| SceneAvailability.CanLoad(destination)` en `ConsumePendingSpawnPosition` y sanitización `ResolverSpawnCiudadSeguro(ReturnPosition)` al volver a ciudad.
  15. `CiudadSeccionLoader.cs`: `evitarCalzada: true` al reubicar jugador tras cargar sección.
  16. `BicicletaCiudad.cs`: `HashSet<Collider2D>` en vez de `int puertas` (limpieza automática de nulos/inactivos) y guardas `!ViajeCiudad.ViajeEnCurso && !ShopTransitionManager.IsTransitioning`.
  17. `CloudSaveClient.cs` + `CloudSaveLogic.cs`: soporte para errores anidados `{'error': {'code': '...', 'detail': '...'}}` de `accounts/views.py`.
  18. `villa_chef_api/ciudad/reglas.py` + `ciudad/tests.py`: tope de velocidad subido de `16` a `20 u/s` para no recortar al scooter (`16.1 u/s`).
- **Hospital de Vicuña (`EXT-01`) y arte geométrico**:
  - Auditoría de PNGs de bajos colores: `tuliluffy_misterio.png` es silueta intencional y los props chicos (`street_lamp`, `city_trash_bin`, `sign_stall_wood`, `door_restaurant_double`) son pixel art detallado.
  - Procesado e instalado `facade_hospital_vicuna.png` (`192×128` RGBA) + 5 variantes horarias (`_dawn`, `_sunset`, `_night`, `_night_lit`, `_night_unlit`) desde `Reports/Dispatch/arte/pedidos_302/hospital_dia.png` en `Art/Exterior/Facades/` y `Resources/Exterior/` con `.meta` únicos (`PPU=16`, `Point`, `None`, `alphaIsTransparency=1`). Conectado a `"EXT-01"` en `PlazaCompositionBuilder.VicunaCity2026.cs`.
- **Servidor Django (`villa_chef_api/`) — Tema Moderno Dark-Slate / Clean Slate + `/browser`**:
  - Aplicadas **6 migraciones pendientes** en BD local (incluida `stats.0002_playerstats_helper_outfit` que causaba HTTP 500 en `/api/v1/public/characters`).
  - Añadida ruta `/favicon.ico` → `/static/panel/favicon.svg` (elimina 404).
  - Limpiado `zack_rnormal.png` (banda gris inferior + motas) y agregados **14 retratos faltantes** con fondo transparente desde `ref_limpia/` (+ `maria_rnormal.png` para evitar 404 cuando aparece en stats de prueba).
  - Rediseñados a **tema moderno** pedido por el dueño: `index.html` y `personajes.html` en **Dark-Slate / Midnight Glass** (navbar pill flotante, hero glass, Bento KPIs, podio oro/plata/bronce `1º → 2º → 3º` en móvil, tarjetas `220px` parejas, barra uniforme `0%` vacía, fondo `#0B1020` fijo a pantalla completa, cero librerías externas); `base.html`, `entrar.html` y `panel.css?v=3` en **Modern Clean Slate** (`#0F172A`, `#F1F5F9`, tarjetas blancas, logo `52×52px`).
  - Lighthouse: **100/100/100/100** en `/` y `/personajes/`; `/panel/entrar/` 100/100/80/100. **0 errores de consola y 0 peticiones 404/500**.
- **Pendiente de autorización o decisión del dueño**:
  1. Autorizar pruebas dentro de **Unity** y recorridos en el juego (transferencias con 2 cuentas, transiciones completas, pool al tacto, guardado Google en 2 equipos y LAN sin internet).
  2. Precio/sueldo del ayudante (`PROPUESTA.md`), nivel de apertura de ciudad (3 vs 5 según votos `iceman-free` y `nemotron-dsh`), y gustos musicales reales por personaje (`AfinidadMusical.cs`).
  3. Aprobar a **María** y rehacer hojas chibi de **Yisus**, **Luis** y **Nikol**.
  4. Revisar y aprobar `learning_proposal.md` (`/learn`) para persistir `.agents/skills/villa-del-chef-release-qa/SKILL.md`.

### Actualización Hospital San Juan de Dios de Vicuña (`EXT-01`) — Fiel al edificio real
- Reemplazada la fachada genérica anterior (2 pisos con franjas azules/cruz/toldo rojo, conservada sin borrar en `Reports/Dispatch/arte/pedidos_302/hospital_dia.png`) por una versión **100% fiel al Hospital San Juan de Dios de Vicuña real (`Arturo Prat 490`, `-30.0293675, -70.7119517`)** relevada en Google Maps / Street View (ficha privada en `_Drop_Archive/ReferenciasLocales/78_Hospital_San_Juan_de_Dios/FICHA.md` y `fuentes.csv`).
- Dibujada con el motor oficial de fachadas del proyecto (`Reports/Dispatch/arte/fachadas/hospital.py`, `barrio.py`) a **`208×106` RGBA (2.466 colores únicos)** con **6 variantes horarias** (`base`, `_dawn`, `_sunset`, `_night`, `_night_lit`, `_night_unlit`), ya que `image-generator` reportó `RESOURCE_EXHAUSTED` (429).
- Rasgos reales replicados: **1 solo piso**, estuco crema/blanco hueso sin franjas ni cruz gigante, techo a dos aguas ondulado crema con **tapacán burdeo oscuro**, **2 ductos de ventilación cilíndricos**, bajadas de lluvia blancas, **marquesina horizontal plegada en zigzag** sobre columnas negras con luces fluorescentes, doble puerta de vidrio/aluminio y rampa con barandas negras, **letrero de 2 tablones de madera (`HOSPITAL / SAN JUAN`)**, **2 mástiles blancos**, rincón en "L" con **estatua de San Juan de Dios**, mural bajo, bicicleteros azules, **reja metálica negra solo en el ala noreste**, palmera joven, banca de concreto y palmera alta tras el techo.
- Instaladas las 6 variantes en `Assets/_Projet/Art/Exterior/Facades/` y `Assets/_Projet/Resources/Exterior/` preservando intactos los `.meta` existentes (`PPU=16`, `Point`, `None`, `alphaIsTransparency=1`). Conectado a `"EXT-01"` en `PlazaCompositionBuilder.VicunaCity2026.cs`. Sin abrir Unity ni mutar Git.
- Generada y revisada la primera lámina de Sebas con ropa normal, 12 poses con mochila y audífonos.
- Revisé la tira de QA de sebas_normal con línea del piso. Empaquetadas 24 poses de pelea con ropa normal.
- Revisé la tira de QA de mario_normal con línea del piso. Empaquetadas 24 poses de pelea con ropa normal.
- Revisé la tira de QA de alex_normal con línea del piso. Empaquetadas 24 poses de pelea con ropa normal.
- Unity aprobó 4 de 4 pruebas de formato y vestuario con Sebas y Mario instalados. Resultado en normales02.xml. Alex se integró después de cerrar Unity.
- Revisé la tira de QA de maty_hermano_normal con línea del piso. Empaquetadas 24 poses de pelea con ropa normal.
- Revisé la tira de QA de belial_normal con línea del piso. Empaquetadas 24 poses de pelea con ropa normal.
- Revisé la tira de QA de carlos_normal con línea del piso. Empaquetadas 24 poses de pelea con ropa normal.
- Pausa solicitada por el dueño después de Carlos. Ropa normal integrada para Sebas, Mario, Alex, Maty Hermano, Belial y Carlos (6 de 34, 144 poses). Siguiente pendiente Rafa. No se actualizó el ZIP del juego.
- Generada la lámina rafa_normal_1 con ropa de calle.
- Generada la lámina rafa_normal_2 con ropa de calle.
- Revisé la tira de QA de rafa_normal con línea del piso. Empaquetadas 24 poses de pelea con ropa normal.
- Generada la lámina tori_normal_1 con ropa de calle.
- Generada la lámina tori_normal_2 con ropa de calle.
- Revisé la tira de QA de tori_normal con línea del piso. Empaquetadas 24 poses de pelea con ropa normal.
- Generada la lámina zack_normal_1 con ropa de calle.
- Generada la lámina zack_normal_2 con ropa de calle.
- Generada la lámina zack_normal_2 con ropa de calle.
- Zack, segunda lámina rehecha y verificada para que se distingan los dos puños en la pose 21.
- Revisé la tira de QA de zack_normal con línea del piso. Empaquetadas 24 poses de pelea con ropa normal.
- Generada la lámina benja_bacaba_normal_1 con ropa de calle.
- Generada la lámina benja_bacaba_normal_2 con ropa de calle.
- Revisé la tira de QA de benja_bacaba_normal con línea del piso. Empaquetadas 24 poses de pelea con ropa normal.
- Generada la lámina millaray_normal_1 con ropa de calle.
- Generada la lámina millaray_normal_2 con ropa de calle.
- Revisé la tira de QA de millaray_normal con línea del piso. Empaquetadas 24 poses de pelea con ropa normal.
- Generada la lámina nico_normal_1 con ropa de calle.
- Generada la lámina nico_normal_2 con ropa de calle.
- Revisé la tira de QA de nico_normal con línea del piso. Empaquetadas 24 poses de pelea con ropa normal.
- Generada la lámina andrea_normal_1 con ropa de calle.
- Generada la lámina andrea_normal_1 con ropa de calle.
- Generada la lámina andrea_normal_2 con ropa de calle.
- Revisé la tira de QA de andrea_normal con línea del piso. Empaquetadas 24 poses de pelea con ropa normal.
- Generada la lámina reinaldo_normal_1 con ropa de calle.
- Generada la lámina reinaldo_normal_2 con ropa de calle.
- Generada la lámina reinaldo_normal_2 con ropa de calle.
- Andrea integrada tras corregir tatuaje repetido. Reinaldo tiene 24 poses generadas, pero en el tercer intento el reloj cambia de muñeca en 21 y 24. Pendiente de revisión fuera de Assets. Sigo con Jerry.
- Generada la lámina jerry_normal_1 con ropa de calle.
- Generada la lámina jerry_normal_2 con ropa de calle.
- Revisé la tira de QA de jerry_normal con línea del piso. Empaquetadas 24 poses de pelea con ropa normal.
- Generada la lámina juan_normal_1 con ropa de calle.
- Generada la lámina juan_normal_2 con ropa de calle.
- Revisé la tira de QA de juan_normal con línea del piso. Empaquetadas 24 poses de pelea con ropa normal.
- Generada la lámina luis_oscar_normal_1 con ropa de calle.
- Generada la lámina luis_oscar_normal_2 con ropa de calle.
- Revisé la tira de QA de luis_oscar_normal con línea del piso. Empaquetadas 24 poses de pelea con ropa normal.
- Generada la lámina gabriel_normal_1 con ropa de calle.
- Generada la lámina gabriel_normal_2 con ropa de calle.
- Revisé la tira de QA de gabriel_normal con línea del piso. Empaquetadas 24 poses de pelea con ropa normal.
- Generada la lámina luis_normal_1 con ropa de calle.
- Generada la lámina luis_normal_2 con ropa de calle.
- Revisé la tira de QA de luis_normal con línea del piso. Empaquetadas 24 poses de pelea con ropa normal.
- Generada la lámina amaro_normal_1 con ropa de calle.
- Generada la lámina amaro_normal_1 con ropa de calle.
- Nueva revisión de amaro_normal_1 por detalles de accesorios o tatuajes.
- Generada la lámina amaro_normal_2 con ropa de calle.
- Revisé la tira de QA de amaro_normal con línea del piso. Empaquetadas 24 poses de pelea con ropa normal.
- Generada la lámina bastian_normal_1 con ropa de calle.
- Generada la lámina bastian_normal_2 con ropa de calle.
- Revisé la tira de QA de bastian_normal con línea del piso. Empaquetadas 24 poses de pelea con ropa normal.
- Generada la lámina dafne_normal_1 con ropa de calle.
- Generada la lámina dafne_normal_2 con ropa de calle.
- Revisé la tira de QA de dafne_normal con línea del piso. Empaquetadas 24 poses de pelea con ropa normal.
- Generada la lámina dana_normal_1 con ropa de calle.
- Generada la lámina dana_normal_2 con ropa de calle.
- Revisé la tira de QA de dana_normal con línea del piso. Empaquetadas 24 poses de pelea con ropa normal.
- Generada la lámina diego_vallenar_normal_1 con ropa de calle.
- Generada la lámina diego_vallenar_normal_2 con ropa de calle.
- Revisé la tira de QA de diego_vallenar_normal con línea del piso. Empaquetadas 24 poses de pelea con ropa normal.
- Generada la lámina diego_serena_normal_1 con ropa de calle.
- Generada la lámina diego_serena_normal_2 con ropa de calle.
- Revisé la tira de QA de diego_serena_normal con línea del piso. Empaquetadas 24 poses de pelea con ropa normal.
- Generada la lámina duvan_normal_1 con ropa de calle.
- Generada la lámina duvan_normal_2 con ropa de calle.
- Revisé la tira de QA de duvan_normal con línea del piso. Empaquetadas 24 poses de pelea con ropa normal.
- Generada la lámina erin_normal_1 con ropa de calle.
- Generada la lámina erin_normal_2 con ropa de calle.
- Revisé la tira de QA de erin_normal con línea del piso. Empaquetadas 24 poses de pelea con ropa normal.
- Generada la lámina valentin_normal_1 con ropa de calle.
- Generada la lámina valentin_normal_2 con ropa de calle.
- Revisé la tira de QA de valentin_normal con línea del piso. Empaquetadas 24 poses de pelea con ropa normal.
- Generada la lámina jorge_normal_1 con ropa de calle.
- Generada la lámina jorge_normal_2 con ropa de calle.
- Revisé la tira de QA de jorge_normal con línea del piso. Empaquetadas 24 poses de pelea con ropa normal.
- Generada la lámina mauricio_normal_1 con ropa de calle.
- Generada la lámina mauricio_normal_2 con ropa de calle.
- Revisé la tira de QA de mauricio_normal con línea del piso. Empaquetadas 24 poses de pelea con ropa normal.
- Generada la lámina camilo_normal_1 con ropa de calle.
- Generada la lámina camilo_normal_2 con ropa de calle.
- Revisé la tira de QA de camilo_normal con línea del piso. Empaquetadas 24 poses de pelea con ropa normal.
- Generada la lámina conny_normal_1 con ropa de calle.
- Generada la lámina conny_normal_2 con ropa de calle.
- Revisé la tira de QA de conny_normal con línea del piso. Empaquetadas 24 poses de pelea con ropa normal.
- Generada la lámina seba_normal_1 con ropa de calle.
- Generada la lámina seba_normal_2 con ropa de calle.
- Revisé la tira de QA de seba_normal con línea del piso. Empaquetadas 24 poses de pelea con ropa normal.
- Generada la lámina andres_arica_normal_1 con ropa de calle.
- Generada la lámina andres_arica_normal_2 con ropa de calle.
- Revisé la tira de QA de andres_arica_normal con línea del piso. Empaquetadas 24 poses de pelea con ropa normal.
- Verificadas 816 poses de pelea normal de 34 personajes, incluidas las de Reinaldo en revisión. Revisada la vista general Reports/QA_Capturas/personajes_24/ropa_normal_34_qa33.png.
- Unity aprobó 4 de 4 pruebas de HojasDePelea con 33 normales integrados (normales33.xml).
- Creado y verificado Builds/Entregas/VillaDelChef-ropa-normal-33-y-Reinaldo-en-revision.zip con 68 entradas. Reinaldo se conserva en En_revision por el reloj en cuadros 21 y 24 tras tres intentos. ZIP Windows anterior sin cambios.
- luis1. Frente y espalda en ropa normal. En la última fila se repite la pierna adelantada, pendiente de corregir.
- luis1b. Revisado segundo intento. Ya alterna los pies de espaldas.
- luis2. Perfiles de Luis, revisar alternancia en las zancadas.
- luis2b. Revisadas zancadas laterales corregidas. El dueño recuerda usar la calidad propia de movimiento, con referencias de Mario y Conny.
- luis3. Cocina en cuatro direcciones. Desde aquí la referencia principal para todas las hojas de movimiento es Belial por indicación del dueño.
- Comparé 48 cuadros de Luis con la hoja de movimiento de Belial, con los pies en el píxel 121. Luis tiene un paso lateral más amplio.
- luis4. Últimas cuatro filas de Luis generadas según Belial.
- Luis normal 64/64 en Reports/Dispatch/relevo/chibi/luis_normal_64.png. Revisada tira con línea roja y comparación luis_original_belial_luis.png. Candidato fuera de Assets, aún sin probar en juego. Pendientes chef negro y blanco de Luis y las tres variantes de Nikol y Yisus.
- luis_negro_1. Generada tanda de reposo y caminata con referencia de Belial.
- luis_negro_1b. Segunda revisión de las poses.
- luis_negro_2. Generada tanda de cocina y acciones con referencia de Belial.
- luis_negro terminado en chibi/luis_negro_64.png. Revisada comparación con original y Belial, 64 cuadros con línea de suelo y fondo transparente.
- luis_blanco_1. Generada versión con uniforme blanco según su ilustración y Belial.
- luis_blanco_2. Generada versión con uniforme blanco según su ilustración y Belial.
- luis_blanco terminado en chibi/luis_blanco_64.png. Revisada comparación con original y Belial, 64 cuadros con línea de suelo y fondo transparente.
- nikol_normal_1. Generada tanda de reposo y caminata con referencia de Belial.
- nikol_normal_2. Generada tanda de cocina y acciones con referencia de Belial.
- nikol_normal_2b. Segunda revisión de las poses.
- nikol_normal terminado en chibi/nikol_normal_64.png. Revisada comparación con original y Belial, 64 cuadros con línea de suelo y fondo transparente.
- nikol_negro_1. Generada tanda de reposo y caminata con referencia de Belial.
- nikol_negro_2. Generada tanda de cocina y acciones con referencia de Belial.
- nikol_negro terminado en chibi/nikol_negro_64.png. Revisada comparación con original y Belial, 64 cuadros con línea de suelo y fondo transparente.
- nikol_blanco_1. Generada versión con uniforme blanco según su ilustración y Belial.
- nikol_blanco_1b. Segunda revisión de las poses.
- nikol_blanco_1c. Segunda revisión de las poses.
- nikol_blanco_2. Generada versión con uniforme blanco según su ilustración y Belial.
- nikol_blanco terminado en chibi/nikol_blanco_64.png. Revisada comparación con original y Belial, 64 cuadros con línea de suelo y fondo transparente.
- Nikol blanco conserva un leve ribete rojizo en algunas vistas frontales tras tres intentos. Seleccionada versión 1b por nitidez.
- yisus_normal_1. Generada tanda de reposo y caminata con referencia de Belial.
- yisus_normal_2. Generada tanda de cocina y acciones con referencia de Belial.
- yisus_normal terminado en chibi/yisus_normal_64.png. Revisada comparación con original y Belial, 64 cuadros con línea de suelo y fondo transparente.
- yisus_negro_1. Generado uniforme oscuro de Yisus con botones dorados.
- yisus_negro_2. Generado uniforme oscuro de Yisus con botones dorados.
- yisus_negro terminado en chibi/yisus_negro_64.png. Revisada comparación con original y Belial, 64 cuadros con línea de suelo y fondo transparente.
- yisus_blanco_1. Generada versión con uniforme blanco según su ilustración y Belial.
- yisus_blanco_2. Generada versión con uniforme blanco según su ilustración y Belial.
- yisus_blanco terminado en chibi/yisus_blanco_64.png. Revisada comparación con original y Belial, 64 cuadros con línea de suelo y fondo transparente.
- Terminadas las ocho hojas pendientes. Verificadas las nueve de Luis, Nikol y Yisus, 576 cuadros RGBA contenidos en celdas de 128 x 128 con base en y=121. Revisada vista_movimientos.png. ZIP Builds/Entregas/VillaDelChef-Movimientos-Luis-Nikol-Yisus.zip verificado con 19 archivos, nueve hojas, nueve comparaciones y una vista. Sin sustituciones en Assets ni prueba de juego.
- Iniciada auditoría global en auditoria_movimiento/antes.csv. 154 hojas reconstruidas, 103 de pelea y 32 intermedias. Las dos tiras especiales de Camilo usan seis pasos. Revisando discrepancias visuales antes de aplicar cambios.
- diego_serena1 generado para corregir movimientos. Se conserva el original.
- diego_serena2 generado para corregir movimientos. Se conserva el original.
- Diego Serena blanco. Revisados los 64 cuadros corregidos frente a los anteriores con línea de suelo.
- erin1 generado para corregir movimientos. Se conserva el original.
- erin2 generado para corregir movimientos. Se conserva el original.
- erin2b generado para corregir movimientos. Se conserva el original.
- Erin blanco. Comparados los 64 cuadros. Recuperados los lentes en celebración y estabilizada la bandeja.
- mario1 generado para corregir movimientos. Se conserva el original.
- mario2 generado para corregir movimientos. Se conserva el original.
- Mario blanco revisado con la guía roja. Corregidos los bloques del uniforme, pantalones blancos y cocina con piernas completas.
- maty_hermano1 generado para corregir movimientos. Se conserva el original.
- maty_hermano2 generado para corregir movimientos. Se conserva el original.
- Maty Hermano blanco revisado, eliminados bloques en torso y brazos. Preparadas cuatro hojas blancas completas para validación.
- benja_paso generado para corregir movimientos. Se conserva el original.
- benja_paso_b generado para corregir movimientos. Se conserva el original.
- benja_cocina generado para corregir movimientos. Se conserva el original.
- Benja Bacaba. Revisadas caminata hacia arriba y recogida en tres vestuarios, y cocina blanca en cuatro direcciones. Hay variación leve de mechones y brillo entre filas.
- zack_lados generado para corregir movimientos. Se conserva el original.
- zack_perfil generado para corregir movimientos. Se conserva el original.
- zack_frente generado para corregir movimientos. Se conserva el original.
- Zack. Revisadas 48 poses de cocina frontal, lateral y recoger en los tres vestuarios. Se ven piernas y calzado, perfiles opuestos.
- juan_pensar generado para corregir movimientos. Se conserva el original.
- juan_chibi generado para corregir movimientos. Se conserva el original.
- juan_final generado para corregir movimientos. Se conserva el original.
- Juan. Elegida la tercera versión de la fila 13 tras comparar proporción de cabeza y gafas contra las tres hojas originales.
- mauricio_caja generado para corregir movimientos. Se conserva el original.
- Mauricio. Verificada la fila de recoger en los tres trajes con línea roja. Ya no hay recortes ni restos de pelo bajo los pies.
- Inspección con línea roja de 289 ajustes de suelo o residuos de alfa, más comparaciones de Luis y Nikol. Se preservan los saltos y las listas de selección. Yisus se mantiene como candidato.
- Primer lote instalado con Unity cerrado. 46 PNG de movimiento y 3 hojas candidatas de Yisus. Respaldo de PNG y .meta en auditoria_movimiento/respaldo y huellas en cambios01.csv. Iniciadas pruebas EditMode.
- Unity aprobó las 43 pruebas EditMode de unidad01.xml. Verificados los 49 PNG con sus .meta. Segundo lote instalado para retirar residuos de filas vecinas de 58 cuadros de Andrea, Bruno, Duván, Lucas y Tori tras revisar residuos.png.
- benja_dolor generado para corregir la hoja, conservando el original.
- Benja negro de pelea. Corregida la expresión de dolor del cuadro 24 con altura y base originales. Respaldo y qa_strip_dolor_24.png conservados. Los otros 23 cuadros son idénticos píxel a píxel.
- elena_rnormal_fix generado para corregir la hoja, conservando el original.
- Elena. Revisados 16 cuadros reparados, vuelve a verse el cabello sobre las gafas.
- lucas_rnormal_fix generado para corregir la hoja, conservando el original.
- Lucas. Verificadas cuatro filas con el pelo completo y sin restos bajo los zapatos.
- mauricio_rnormal_fix generado para corregir la hoja, conservando el original.
- Mauricio normal. Inspeccionados 16 cuadros de cocina lateral, pensamiento y bandeja. Se corrigieron los cortes y los restos bajo los zapatos.
- andres_cocina generado para corregir la hoja, conservando el original.
- Tercer lote instalado en Elena, Lucas y Mauricio. Andrés Arica blanco revisado en las cuatro filas de cocina. Se eliminaron dobles cuerpos y se recuperó la orientación.
- andres_paso generado para corregir la hoja, conservando el original.
- andres_paso_b generado para corregir la hoja, conservando el original.
- Andrés Arica blanco. Verificadas ocho filas reparadas, incluida caminata, pensar y recoger.
- diego_serena_rnormal_fix generado para corregir la hoja, conservando el original.
- Diego Serena normal. Corregida la silueta del pelo al servir, cuatro cuadros comprobados.
- bruno_rnormal_fix generado para corregir la hoja, conservando el original.
- bruno_ojos generado para corregir la hoja, conservando el original.
- Bruno. Verificada celebración con cabello completo y ambos ojos corregidos.
- sofia_rnormal_fix generado para corregir la hoja, conservando el original.
- Sofía. Revisada fila de caminata de espaldas, pelo completo sobre la corona de flores.
- jorge_rbchef_fix generado para corregir la hoja, conservando el original.
- Jorge blanco. Pelo completo al cocinar, doce cuadros revisados.
- juan_negro1 generado para corregir la hoja, conservando el original.
- juan_negro2 generado para corregir la hoja, conservando el original.
- juan_lentes generado para corregir la hoja, conservando el original.
- Lote 04 instalado. Juan negro verificado con guía de suelo, incluidos los lentes en ambos perfiles de cocina. Se conservan cuatro filas sin cambios adicionales.
- mario_negro1 generado para corregir la hoja, conservando el original.
- mario_negro2 generado para corregir la hoja, conservando el original.
- mario_negro3 generado para corregir la hoja, conservando el original.
- Mario negro. Revisada la cocina con ambos zapatos visibles, recogida de caja, servicio, reflexión, caminata frontal y de espaldas y celebración.
- maty_hermano_negro1 generado para corregir la hoja, conservando el original.
- maty_hermano_negro2 generado para corregir la hoja, conservando el original.
- Maty Hermano revisado con línea de suelo y lentes. Lote 05 aplicado a Juan, Mario y Maty Hermano en negro. Se guardaron originales y metadatos.
- Revisión final de 12.292 cuadros sin celdas vacías ni contactos con el borde. De 581 avisos de suelo quedan 280, todos en saltos. Comparativa guardada en auditoria_movimiento/comparativa.png.
- Cierre de auditoría. Unity EditMode 43/43, salida 0. Verificados 59 PNG y sus .meta intactos frente al respaldo de metadatos. 55 hojas de movimiento, una de pelea y tres candidatas de Yisus. Informe y manifiesto en auditoria_movimiento. ZIP verificado con 129 entradas en Builds/Entregas/VillaDelChef-Auditoria-personajes.zip. Pendiente observar en partida el paso frontal de Mario y Maty Hermano. Reinaldo normal de pelea sigue fuera.
- Reconstrucción integral pedida por Seba. Se identificaron 21 hojas de movimiento con redibujos parciales de 13 personajes. Guías y control de 64 cuadros preparados en auditoria_movimiento/integrales.
- integrales/mario_rnchef1 generado para corregir la hoja, conservando el original.
- mario rnchef reconstruida completa. Revisados los 64 cuadros con guía roja, instalada con copia previa.
- integrales/maty_hermano_rnchef1 generado para corregir la hoja, conservando el original.
- maty_hermano rnchef reconstruida completa. Revisados los 64 cuadros con guía roja, instalada con copia previa.
- integrales/juan_rnchef1 generado para corregir la hoja, conservando el original.
- juan rnchef reconstruida completa. Revisados los 64 cuadros con guía roja, instalada con copia previa.
- integrales/juan_rbchef1 generado para corregir la hoja, conservando el original.
- juan rbchef reconstruida completa. Revisados los 64 cuadros con guía roja, instalada con copia previa.
- integrales/juan_rnormal1 generado para corregir la hoja, conservando el original.
- juan rnormal reconstruida completa. Revisados los 64 cuadros con guía roja, instalada con copia previa.
- integrales/benja_bacaba_rnchef1 generado para corregir la hoja, conservando el original.
- integrales/benja_bacaba_rnchef2 generado para corregir la hoja, conservando el original.
- benja_bacaba rnchef reconstruida completa. Revisados los 64 cuadros con guía roja, instalada con copia previa.
- integrales/benja_bacaba_rbchef1 generado para corregir la hoja, conservando el original.
- benja_bacaba rbchef reconstruida completa. Revisados los 64 cuadros con guía roja, instalada con copia previa.
- integrales/benja_bacaba_rnormal1 generado para corregir la hoja, conservando el original.
- benja_bacaba rnormal reconstruida completa. Revisados los 64 cuadros con guía roja, instalada con copia previa.
- integrales/pelea0 generado para corregir la hoja, conservando el original.
- integrales/pelea1 generado para corregir la hoja, conservando el original.
- Benja Bacaba. Tres hojas completas de movimiento comparadas. Reconstruidas e instaladas también las 24 poses de pelea en negro, con alturas de combate y expresión de dolor.
- integrales/zack_rnchef1 generado para corregir la hoja, conservando el original.
- zack rnchef reconstruida completa. Revisados los 64 cuadros con guía roja, instalada con copia previa.
- integrales/zack_rbchef1 generado para corregir la hoja, conservando el original.
- zack rbchef reconstruida completa. Revisados los 64 cuadros con guía roja, instalada con copia previa.
- integrales/zack_rnormal1 generado para corregir la hoja, conservando el original.
- zack rnormal reconstruida completa. Revisados los 64 cuadros con guía roja, instalada con copia previa.
- integrales/mauricio_rnchef1 generado para corregir la hoja, conservando el original.
- integrales/mauricio_rnchef2 generado para corregir la hoja, conservando el original.
- mauricio rnchef reconstruida completa. Revisados los 64 cuadros con guía roja, instalada con copia previa.
- integrales/mauricio_rbchef1 generado para corregir la hoja, conservando el original.
- mauricio rbchef reconstruida completa. Revisados los 64 cuadros con guía roja, instalada con copia previa.
- integrales/mauricio_rnormal1 generado para corregir la hoja, conservando el original.
- integrales/mauricio_rnormal2 generado para corregir la hoja, conservando el original.
- mauricio rnormal reconstruida completa. Revisados los 64 cuadros con guía roja, instalada con copia previa.
- integrales/andres_arica_rbchef1 generado para corregir la hoja, conservando el original.
- andres_arica rbchef reconstruida completa. Revisados los 64 cuadros con guía roja, instalada con copia previa.
- integrales/jorge_rbchef1 generado para corregir la hoja, conservando el original.
- integrales/jorge_rbchef2 generado para corregir la hoja, conservando el original.
- jorge rbchef reconstruida completa. Revisados los 64 cuadros con guía roja, instalada con copia previa.
- integrales/bruno_rnormal1 generado para corregir la hoja, conservando el original.
- integrales/bruno_rnormal2 generado para corregir la hoja, conservando el original.
- bruno rnormal reconstruida completa. Revisados los 64 cuadros con guía roja, instalada con copia previa.
- integrales/elena_rnormal1 generado para corregir la hoja, conservando el original.
- elena rnormal reconstruida completa. Revisados los 64 cuadros con guía roja, instalada con copia previa.
- integrales/lucas_rnormal1 generado para corregir la hoja, conservando el original.
- integrales/lucas_rnormal2 generado para corregir la hoja, conservando el original.
- lucas rnormal reconstruida completa. Revisados los 64 cuadros con guía roja, instalada con copia previa.
- integrales/sofia_rnormal1 generado para corregir la hoja, conservando el original.
- sofia rnormal reconstruida completa. Revisados los 64 cuadros con guía roja, instalada con copia previa.
- Confirmadas 64 referencias activas por hoja de Bruno, Lucas, Elena y Sofía. Sofía segmentada por columna con margen adicional para no cortar las botas.
- integrales/diego_serena_rnormal1 generado para corregir la hoja, conservando el original.
- diego_serena rnormal reconstruida completa. Revisados los 64 cuadros con guía roja, instalada con copia previa.
- integrales/mario_rnchef2 generado para corregir la hoja, conservando el original.
- mario rnchef con paso lateral mejorado. Revisados los 64 cuadros con guía roja, instalada con copia previa.
- integrales/maty_hermano_rnchef2 generado para corregir la hoja, conservando el original.
- maty_hermano rnchef con paso lateral mejorado. Revisados los 64 cuadros con guía roja, instalada con copia previa.
- integrales/juan_rnchef2 generado para corregir la hoja, conservando el original.
- juan rnchef con paso lateral mejorado. Revisados los 64 cuadros con guía roja, instalada con copia previa.
- integrales/juan_rbchef2 generado para corregir la hoja, conservando el original.
- juan rbchef con paso lateral mejorado. Revisados los 64 cuadros con guía roja, instalada con copia previa.
- Control de las hojas instaladas con lectura directa de Assets. Auditoría de 12.292 cuadros sin celdas vacías ni contacto con bordes. Unity EditMode 43/43 y salida 0. Comparador local creado en integrales/Comparar.html.
- Cierre de reconstrucción integral. 13 personajes, 21 hojas de movimiento y 1 de pelea, 1.368 cuadros. Verificados los 22 PNG instalados, sus metadatos y el ZIP Builds/Entregas/VillaDelChef-Personajes-Reconstruidos.zip con 71 archivos. Probados los índices de todas las acciones del comparador con Node. No se ejecutó una partida con cada personaje.
- Yisus. Confirmado que conserva tres ilustraciones y cuatro hojas en Candidatos/Personajes_Nuevos/yisus, sin ficha jugable. El dueño pide bloqueo explícito sin retirar el arte.
- Yisus agregado a TemporarilyDisabledCharacters. Se añadieron pruebas del bloqueo y de conservación de las siete imágenes candidatas.
- Bloqueo de Yisus verificado en Unity EditMode. Pasaron 55 de 55 pruebas, incluidas las siete imágenes conservadas. Sin referencias directas desde escenas, fichas, prefabs ni animaciones. Resultado en auditoria_movimiento/unidadYisus.xml.
- 31 de diciembre de 2026. Por orden expresa del usuario, Yisus queda bloqueado en el juego y se conserva como candidato con sus siete PNG. Decisión documentada en LISTA_DIBUJOS.md. Se prepara la entrega por nombre de los 42 personajes con ficha y Yisus.
- Entrega verificada en Builds/Entregas/Personajes. 43 subcarpetas por nombre y 392 PNG idénticos a sus fuentes, con 138 ilustraciones, 151 hojas de movimiento y 103 de pelea. Índice en Indice.csv y orden del usuario en Yisus/BLOQUEADO.txt. Ningún cambio de disponibilidad.
- Comparación visual sin modificar los personajes. Se contrastaron 43 vistas normales, 36 de cada uniforme y 34 guardias de pelea. Cambios visibles de nitidez y proporción entre atuendos en Alex, Conny, Erin, Jorge y Belial. Muestras en auditoria_movimiento/comparacion_estilos.
- Comparación por diseño. Muestras de reposo, caminata y cocina en 115 hojas de 43 personajes. Se priorizaron 6 con errores de dibujo o dirección y 9 con diferencias de estilo. Comparación en auditoria_movimiento/comparacion_estilos/Revision_15.png. No se modificaron los sprites.
- Inicio de reparación de los 15 personajes indicados por Seba. Se identificaron las 45 hojas canónicas y sus ilustraciones. Guías en auditoria_movimiento/revision15.
- diego_vallenar_rbchef1 generada para revisión de las 64 poses.
- diego_vallenar_rbchef1 verificada con guía de suelo e instalada con respaldo y metadatos intactos.
- diego_vallenar_rnchef1 generada para revisión de las 64 poses.
- diego_vallenar_rnchef1 verificada con guía de suelo e instalada con respaldo y metadatos intactos.
- diego_vallenar_rnormal1 generada para revisión de las 64 poses.
- diego_vallenar_rnormal1 verificada con guía de suelo e instalada con respaldo y metadatos intactos.
- dafne_rbchef1 generada para revisión de las 64 poses.
- dafne_rbchef1 verificada con guía de suelo e instalada con respaldo y metadatos intactos.
- dafne_rnchef1 generada para revisión de las 64 poses.
- dafne_rnormal1 generada para revisión de las 64 poses.
- dafne_rnchef1 verificada con guía de suelo e instalada con respaldo y metadatos intactos.
- dafne_rnormal1 verificada con guía de suelo e instalada con respaldo y metadatos intactos.
- bastian_rbchef1 generada para revisión de las 64 poses.
- bastian_rbchef1 verificada con guía de suelo e instalada con respaldo y metadatos intactos.
- bastian_rnchef1 generada para revisión de las 64 poses.
- bastian_rnormal1 generada para revisión de las 64 poses.
- bastian_rnchef1 verificada con guía de suelo e instalada con respaldo y metadatos intactos.
- bastian_rnormal1 verificada con guía de suelo e instalada con respaldo y metadatos intactos.
- seba_rbchef1 generada para revisión de las 64 poses.
- seba_rbchef1 verificada con guía de suelo e instalada con respaldo y metadatos intactos.
- seba_rnormal1 generada para revisión de las 64 poses.
- seba_rnchef1 generada para revisión de las 64 poses.
- seba_rnchef1 verificada con guía de suelo e instalada con respaldo y metadatos intactos.
- seba_rnormal1 verificada con guía de suelo e instalada con respaldo y metadatos intactos.
- carlos_rbchef1 generada para revisión de las 64 poses.
- carlos_rbchef1 verificada con guía de suelo e instalada con respaldo y metadatos intactos.
- carlos_rnchef1 generada para revisión de las 64 poses.
- carlos_rnormal1 generada para revisión de las 64 poses.
- carlos_rnchef1 verificada con guía de suelo e instalada con respaldo y metadatos intactos.
- carlos_rnormal1 verificada con guía de suelo e instalada con respaldo y metadatos intactos.
- maty_hermano_rbchef1 generada para revisión de las 64 poses.
- maty_hermano_rbchef1 verificada con guía de suelo e instalada con respaldo y metadatos intactos.
- maty_hermano_rnormal1 generada para revisión de las 64 poses.
- maty_hermano_rnchef1 generada para revisión de las 64 poses.
- maty_hermano_rnchef1 verificada con guía de suelo e instalada con respaldo y metadatos intactos.
- maty_hermano_rnormal1 verificada con guía de suelo e instalada con respaldo y metadatos intactos.
- alex_rbchef1 generada para revisión de las 64 poses.
- alex_rbchef1 verificada con guía de suelo e instalada con respaldo y metadatos intactos.
- alex_rnormal1 generada para revisión de las 64 poses.
- alex_rnchef1 generada para revisión de las 64 poses.
- alex_rnchef1 verificada con guía de suelo e instalada con respaldo y metadatos intactos.
- alex_rnormal1 verificada con guía de suelo e instalada con respaldo y metadatos intactos.
- conny_rbchef1 generada para revisión de las 64 poses.
- conny_rbchef1 verificada con guía de suelo e instalada con respaldo y metadatos intactos.
- conny_rnchef1 generada para revisión de las 64 poses.
- conny_rnormal1 generada para revisión de las 64 poses.
- conny_rnchef1 verificada con guía de suelo e instalada con respaldo y metadatos intactos.
- conny_rnormal1 verificada con guía de suelo e instalada con respaldo y metadatos intactos.
- dana_rbchef1 generada para revisión de las 64 poses.
- dana_rbchef1 verificada con guía de suelo e instalada con respaldo y metadatos intactos.
- dana_rnormal1 generada para revisión de las 64 poses.
- dana_rnchef1 generada para revisión de las 64 poses.
- dana_rnchef1 verificada con guía de suelo e instalada con respaldo y metadatos intactos.
- dana_rnormal1 verificada con guía de suelo e instalada con respaldo y metadatos intactos.
- belial_rbchef1 generada para revisión de las 64 poses.
- belial_rbchef1 verificada con guía de suelo e instalada con respaldo y metadatos intactos.
- belial_rnchef1 generada para revisión de las 64 poses.
- belial_rnormal1 generada para revisión de las 64 poses.
- belial_rnchef1 verificada con guía de suelo e instalada con respaldo y metadatos intactos.
- belial_rnormal1 verificada con guía de suelo e instalada con respaldo y metadatos intactos.
- jorge_rbchef1 generada para revisión de las 64 poses.
- jorge_rbchef1 verificada con guía de suelo e instalada con respaldo y metadatos intactos.
- jorge_rnchef1 generada para revisión de las 64 poses.
- jorge_rnormal1 generada para revisión de las 64 poses.
- jorge_rnchef1 verificada con guía de suelo e instalada con respaldo y metadatos intactos.
- jorge_rnormal1 verificada con guía de suelo e instalada con respaldo y metadatos intactos.
- amaro_rbchef1 generada para revisión de las 64 poses.
- amaro_rbchef1 verificada con guía de suelo e instalada con respaldo y metadatos intactos.
- amaro_rnormal1 generada para revisión de las 64 poses.
- amaro_rnchef1 generada para revisión de las 64 poses.
- amaro_rnormal2 generada para revisión de las 64 poses.
- amaro_rnchef1 verificada con guía de suelo e instalada con respaldo y metadatos intactos.
- amaro_rnormal2 verificada con guía de suelo e instalada con respaldo y metadatos intactos.
- tori_rbchef1 generada para revisión de las 64 poses.
- tori_rbchef1 verificada con guía de suelo e instalada con respaldo y metadatos intactos.
- tori_rnchef1 generada para revisión de las 64 poses.
- tori_rnormal1 generada para revisión de las 64 poses.
- tori_rnchef1 verificada con guía de suelo e instalada con respaldo y metadatos intactos.
- tori_rnormal1 verificada con guía de suelo e instalada con respaldo y metadatos intactos.
- erin_rbchef1 generada para revisión de las 64 poses.
- erin_rbchef1 verificada con guía de suelo e instalada con respaldo y metadatos intactos.
- erin_rnchef1 generada para revisión de las 64 poses.
- erin_rnormal1 generada para revisión de las 64 poses.
- erin_rnchef1 verificada con guía de suelo e instalada con respaldo y metadatos intactos.
- erin_rnormal1 verificada con guía de suelo e instalada con respaldo y metadatos intactos.
- mario_rbchef1 generada para revisión de las 64 poses.
- mario_rbchef1 verificada con guía de suelo e instalada con respaldo y metadatos intactos.
- mario_rnormal1 generada para revisión de las 64 poses.
- mario_rnchef1 generada para revisión de las 64 poses.
- mario_rnchef1 verificada con guía de suelo e instalada con respaldo y metadatos intactos.
- mario_rnormal1 verificada con guía de suelo e instalada con respaldo y metadatos intactos.
- 45 hojas de movimiento instaladas y verificadas, 2880 cuadros. Se usó la segunda versión deportiva de Amaro por el tatuaje. Auditoría sin alertas en las 45. Tras reintentar la copia de Alex, se verificaron los 392 PNG de la entrega y sus hashes. Índice anterior respaldado.
- Cierre de los 15 personajes. Unity EditMode 55 de 55 aprobadas en revision15/unidad15.xml. Tras la importación se comprobaron de nuevo 45 hojas y metadatos y los 392 PNG de entrega. Builds/Entregas/Comparar-15.html y VillaDelChef-15-personajes-corregidos.zip verificado con 135 entradas. Sin prueba manual en partida. Pelea, extendidas y bloqueo de Yisus sin cambios.
- Revisión de identidad. Confirmé los hashes de las 45 hojas instaladas y comparé 315 vistas con las 45 ilustraciones originales de Friends. Paneles rasgos0 a rasgos4 en auditoria_movimiento/revision15. Sin cambios en Assets.
- Contraste orientativo de tonos de piel en las vistas frontales de los tres trajes y revisión visual de cabello, ojos y accesorios. Informe Builds/Entregas/Rasgos-15.html. Priorizar Jorge, Dana, Dafne, Alex y Erin. Revisar también Tori y Conny. El color exacto del iris no se pudo confirmar. Sin modificar personajes.
- Ajuste de rasgos jorge_rnormal1 generado y comparado con la hoja instalada.
- Ajuste de rasgos jorge_rnchef1 generado y comparado con la hoja instalada.
- Ajuste de rasgos jorge_rbchef1 generado y comparado con la hoja instalada.
- jorge instalado con los tres conjuntos revisados, respaldo, guía de suelo y metadatos verificados.
- Ajuste de rasgos dana_rnormal1 generado y comparado con la hoja instalada.
- Ajuste de rasgos dana_rbchef1 generado y comparado con la hoja instalada.
- Ajuste de rasgos dana_rnchef1 generado y comparado con la hoja instalada.
- dana instalado con los tres conjuntos revisados, respaldo, guía de suelo y metadatos verificados.
- Ajuste de rasgos dafne_rnormal1 generado y comparado con la hoja instalada.
- Ajuste de rasgos dafne_rbchef1 generado y comparado con la hoja instalada.
- Ajuste de rasgos dafne_rnchef1 generado y comparado con la hoja instalada.
- Ajuste de rasgos dafne_rnchef2 generado y comparado con la hoja instalada.
- dafne instalado con los tres conjuntos revisados, respaldo, guía de suelo y metadatos verificados.
- Ajuste de rasgos alex_rnormal1 generado y comparado con la hoja instalada.
- Ajuste de rasgos alex_rbchef1 generado y comparado con la hoja instalada.
- Ajuste de rasgos alex_rnchef1 generado y comparado con la hoja instalada.
- Ajuste de rasgos alex_rnchef2 generado y comparado con la hoja instalada.
- alex instalado con los tres conjuntos revisados, respaldo, guía de suelo y metadatos verificados.
- Ajuste de rasgos erin_rnormal1 generado y comparado con la hoja instalada.
- Ajuste de rasgos erin_rbchef1 generado y comparado con la hoja instalada.
- Erin, uniformes negro y blanco generados y revisados. Se repite negro por restos del estampado en dos poses.
- Ajuste de rasgos erin_rnchef2 generado y comparado con la hoja instalada.
- Ajuste de rasgos erin_rnchef3 generado y comparado con la hoja instalada.
- erin instalado con los tres conjuntos revisados, respaldo, guía de suelo y metadatos verificados.
- Ajuste de rasgos tori_rnormal1 generado y comparado con la hoja instalada.
- Ajuste de rasgos tori_rbchef1 generado y comparado con la hoja instalada.
- Ajuste de rasgos tori_rnchef1 generado y comparado con la hoja instalada.
- Ajuste de rasgos tori_rbchef2 generado y comparado con la hoja instalada.
- Ajuste de rasgos tori_rnchef2 generado y comparado con la hoja instalada.
- tori instalado con los tres conjuntos revisados, respaldo, guía de suelo y metadatos verificados.
- Ajuste de rasgos conny_rnormal1 generado y comparado con la hoja instalada.
- Ajuste de rasgos conny_rbchef1 generado y comparado con la hoja instalada.
- Ajuste de rasgos conny_rnchef1 generado y comparado con la hoja instalada.
- conny instalado con los tres conjuntos revisados, respaldo, guía de suelo y metadatos verificados.
- Verificados 1344 cuadros con margen y apoyo correcto. Se actualizaron 21 hojas, se respaldó el índice y se validaron las 392 copias. Entrega Comparar-rasgos-7.html con retratos y VillaDelChef-Ajustes-7.zip con 63 entradas.
- Unity EditMode aprobó 55/55 pruebas, ajuste7/unidad.xml. Tras importar, 392 PNG coinciden, 21 metadatos intactos. El muestreo frontal aproximado acercó la piel al retrato en los seis personajes con esa observación. En Conny se ajustó el pelo. Los lentes de Dana siguen grandes y el iris exacto no se distingue. Sin prueba en partida.
- Nueva auditoría visual de 42 personajes del catálogo y Yisus bloqueado. Las 392 copias coinciden con el proyecto. Se incluyen también siete hojas alternativas de NPC fuera del índice.
- Cruce confirmado. Amelia y Elena intercambian diseños entre retratos y movimientos. Para los siete comerciantes los 64 cuadros del catálogo y las animaciones apuntan a la hoja indexada. Las alternativas no tienen referencias en esos archivos.
- Revisión visual de los 43 personajes terminada. Separé dos identidades cruzadas, once diferencias visibles, veintinueve diseños reconocibles y un candidato bloqueado. Revisé por separado los pasos de Camilo y las alternativas de los siete vecinos.
- Entregué Builds/Entregas/Auditoria-fidelidad-43.html con búsqueda y filtros. Verifiqué los 43 nombres y las 86 comparativas incrustadas. Auditoría por muestreo sin ejecutar la partida ni modificar los recursos del juego.
- Inicio de corrección de los 13 casos. Guardé en correccion13/antes las 22 hojas previstas, sus metadatos y el índice. Generé la primera versión de Sebas con pantalones cortos.
- Inspeccionadas las tiras de Amelia, Elena, Lucas, Andrés Arica, ambos Diegos, Mario, Jerry, Gabriel y Sebas. Se conservó la elevación original de los saltos. En Amaro detecté cuadros de espalda con tatuaje inconsistente y generé una corrección puntual.
- Instaladas 22 hojas de 13 personajes, incluidas las vistas de espalda corregidas de Amaro. Validados los márgenes y el apoyo o altura de 1368 cuadros. Se actualizaron las copias de Personajes y el índice. Coinciden los 392 PNG y siguen intactos los 22 .meta. Las dos hojas alternativas de Amelia y Elena sin uso se conservan como estaban.
- Unity 6000.6.2f1 aprobó 40/40 pruebas EditMode de personajes. Tras la importación comprobé los 22 archivos instalados y sus metadatos y las 392 copias con el índice. Revisé las 22 comparaciones de Builds/Entregas/Comparar-correcciones-13.html y comprobé la integridad de VillaDelChef-Correcciones-13.zip, 45 entradas. Sin prueba en partida ni compilación del ejecutable. Yisus sigue bloqueado.
- Añadí 00 - Ver todos.html a Builds/Entregas/Personajes. Galería de 43 personajes con búsqueda, filtros por ropa y pelea, acceso a sus subcarpetas y aviso de bloqueo de Yisus. Verifiqué los 478 enlaces y los 392 PNG contra el proyecto.
- Confirmé las 22 hojas corregidas en el proyecto y sus referencias en fichas, clips y carga de pelea. El último paquete de Windows encontrado es del 29 de diciembre, anterior a las correcciones del 31.
- Hospital EXT-01. Confirmé que la sección S02 y 05_Vicuna muestran casa_hoy_porton y variantes residenciales. Revisé la ficha local 78, la carpeta de fachadas y el paradero al norte de la manzana.
- Respaldé escenas, código, trama y arte previo en hospital_vicuna/antes. Incorporé el frontis de la ficha 78 y sus seis fases en Art y Resources. Preparé dos sprites de apoyo para los pabellones y Urgencias. El acceso oeste es interpretativo porque las referencias lo muestran parcialmente tapado.
- Añadí reserva del predio norte, instalación del conjunto en S02 y 05_Vicuna, dos destinos para la guía y pruebas de acceso. La primera ejecución se detuvo antes de guardar por un componente ausente en Urgencias. Corregí su creación con TryGetComponent y repetí la ejecución.
- Unity guardó la sección jugable S02 y la escena fuente 05_Vicuna. Revisé las capturas de la manzana, Prat y San Martín. Detecté que la palmera tapaba el juego infantil y ajusté su escala y posición, además de las colisiones y vegetación del recinto.
- A petición del dueño usé el nombre Hospital San Juan de Dios de Vicuña completo en el letrero, ambos destinos de la guía y el paradero. Urgencias se ubica en el sector San Martín con Independencia según Elqui Global y la ficha 78. Queda aclarar si el dueño identifica un cruce de calle adicional. La sección S02 aprobó la prueba inicial. En la escena fuente la prueba midió el sector apagado y se corrigió para cargarlo antes de medir.
