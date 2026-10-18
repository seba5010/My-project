# Delegación vigente de ciudad — Villa del Chef

Fecha: 18 de octubre de 2026. Responsable de este reparto: Codex, con auditoría y redacción del subagente `word_city_audit`. Coordinación general: [COORDINACION_ACTUAL.md](COORDINACION_ACTUAL.md). Registrar reservas, ejecución y resultados en [AI_SESSION_LOG.md](AI_SESSION_LOG.md).

## Alcance y evidencia disponible

El siguiente tramo consiste en una cuadra artística y jugable del restaurante frente a la Plaza Gabriela Mistral, conforme al Word original `Investigacion_Vicuna_Unificada_2026(3).docx`. No acredita la ciudad completa terminada.

- `Vicuna2026Complemento/Mapa/word-parity.json`: PASS de 45 coordenadas y niveles de evidencia. **Mapa de 45 POI no significa 45 fachadas terminadas, predios medidos ni puertas verificadas.**
- `Vicuna2026Complemento/Mapa/street-parity.json`: `PASS_NAMES_ONLY`, 14 ejes; no verifica anchos, pavimentos, puertas ni cambios físicos.
- `QA/PlazaRestaurante/Codex/CiudadWord/unity-result.json`: PASS de 24 comprobaciones, 45 referencias y 434 segmentos. La prueba aislada sustituyó el generador de peatones: no valida circulación ni servicio reales. La captura `word-map-camera.png` muestra cartografía documental, sin acreditar ciudad artística o funcionamiento de la lista UI.
- El Word sitúa Gabriela Mistral al norte, Arturo Prat al este, Chacabuco al sur y San Martín al oeste. Iglesia y artesanos comparten manzana norte; Torre Bauer está al poniente y el conjunto cultural al sur. Mapas para posiciones y fotografías para formas visibles. La implantación ficticia del restaurante no asigna al jugador una propiedad real.
- Revisión actual: [auditoría de candidatos del 18 de octubre de 2026](Vicuna2026Complemento/Arte/QA/AUDITORIA_CANDIDATOS_ACTUALES_20261018.md), con **FAIL visual limitado** para `cand_torre_bauer_almenada_v3.png` y `cand_memorial_rostro_mistral_v4.png`. Los SHA256 confirman duplicados torre v3 = v2 y memorial v4 = v3. Corregir proporciones y remate de la torre, y silueta baja/reclinada y legibilidad del rostro del memorial. La ficha patrimonial conserva su cuerpo histórico y ya incluye una advertencia inicial enlazada a esa auditoría: sus recomendaciones/versiones anteriores no acreditan los PNG actuales. CW-02 sigue POR TOMAR para las correcciones y comparativas coherentes; no se aprueban ni integran estos candidatos.

Las reservas técnicas siguientes son las que debe registrar el responsable al tomar cada tarea, después de comprobar la última bitácora. Este documento no atribuye ejecución o aceptación a las IA externas. Preservar las reservas UI vigentes; ninguna tarea necesita editar UI. Mantener `build45POIMap=false` hasta conciliar expresamente la capa añadida por terceros con la escena documental. No cerrar Unity ajeno, cambiar Build Settings, sustituir arte original sin revisión, hacer commit ni push.

## CW-01 — Fijar implantación de la cuadra

**Responsable:** NVIDIA / IA de programación y Unity. **Estado:** POR TOMAR. **Dependencias:** ninguna; leer la coordinación y comprobar reservas antes de iniciar. No reemplaza las incidencias de frames ya asignadas.

**Reserva al iniciar:**

- `Assets/_Projet/Scripts/Urban/VicunaCityWorldManager.cs`.
- `Assets/_Projet/Documentation/QA/PlazaRestaurante/NVIDIA/CuadraWord/implantacion.md`.
- Capturas nuevas y resultados propios dentro de `Assets/_Projet/Documentation/QA/PlazaRestaurante/NVIDIA/CuadraWord/CW-01/`.

Contrastar la implantación ilustrativa existente con el Word. Documentar el norte, el frente del restaurante, su acceso existente y la relación con la plaza antes de ajustar posiciones. Reservar por nombre cualquier otro archivo necesario antes de editarlo; no extender esta reserva a escenas o bootstrap.

**Aceptación verificable:**

1. Captura cenital actual de Unity con norte y cuatro bordes identificados; captura del frente y acceso real del restaurante. Guardar `cenital-norte.png` y `frente-acceso.png`, indicando escena, versión de Unity, fecha y modo de captura.
2. `implantacion.md` explica la transformación uniforme de coordenadas y escala usada para el entorno. Distingue coordenadas documentales, decisiones artísticas y aspectos sin evidencia. No cambia escalas de personajes o mobiliario por extrapolación del mapa.
3. Iglesia/artesanos norte, torre poniente y cultura sur conservan la relación del Word. Restaurante y proveedores resuelven una cuadra de juego; no se inventan parcelas o puertas para los 45 POI ni se coloca cocina dentro de la plaza.
4. Entrada existente preservada, `build45POIMap=false` y ausencia de colisionadores derivados únicamente de POI documentales. Aportar inspección actual de componentes/valores; un conteo de objetos no acredita paso libre.

**Entrega y liberación:** publicar informe breve y rutas en bitácora; liberar `VicunaCityWorldManager.cs` para CW-03 al concluir o registrar el bloqueo concreto. Las capturas de esta tarea prueban implantación; el servicio se valida en CW-03.

## CW-02 — Revisar los candidatos patrimoniales actuales

**Responsable:** Antigravity / IA de arte. **Estado:** POR TOMAR. **Dependencias:** puede empezar en paralelo con CW-01. La revisión del conjunto en escena necesita después las capturas de CW-03.

**Reserva al iniciar:**

- `Assets/_Projet/Art/Environment/VicunaGeo2026/Candidatos/cand_torre_bauer_almenada_v3.png` y su `.meta`.
- `Assets/_Projet/Art/Environment/VicunaGeo2026/Candidatos/cand_memorial_rostro_mistral_v4.png` y su `.meta`.
- `Assets/_Projet/Documentation/Vicuna2026Complemento/Arte/FICHA_COMPARATIVA_PATRIMONIAL_PLAZA.md`.
- Evidencia nueva bajo `Assets/_Projet/Documentation/Vicuna2026Complemento/Arte/QA/CW-02/`.

Inspeccionar primero esos candidatos y las fotos del Word. Conservar originales y variantes previas. Si hace falta corregir una imagen, crear una nueva versión con nombre explícito y reservar su PNG/meta antes de escribir; no sobrescribir los candidatos anteriores. No modificar código, escenas ni otros assets.

**Aceptación verificable:**

1. Comparativas `torre-v3-vs-referencia.png` y `memorial-v4-vs-referencia.png` con procedencia y versión visibles; descripción de coincidencias y diferencias reales en `revision-patrimonial.md` dentro de CW-02. Las fotos no se presentan como tomadas en 2026 si su fecha de captura es desconocida.
2. Memorial reconocible como rostro pétreo bajo y reclinado, orientado hacia el cielo, integrado en masa de piedra. Sin panel vertical, pedestal de busto ni fuente azul genérica. El agua no se presupone.
3. Torre contrastada especialmente en silueta y remate almenado con la fotografía elegida. No resolver discrepancias de remate atribuyendo fidelidad sin evidencia; identificar qué detalle sigue pendiente.
4. Escala propuesta, pivote de contacto e importación de entorno documentados; Sprite, Point, sin compresión y PPU conforme al contrato del asset. La calidad se evalúa por forma, volumen, textura y comparación visual; el conteo de colores no sustituye esa revisión.
5. Ficha actualizada con la versión efectivamente revisada y un estado explícito: REVISADO_PARA_INTEGRACION o EN_CORRECCION. Aportar candidatos y comparativas a revisión coordinada de Codex antes de sustituir arte en escena. La aprobación visual pendiente del usuario se mantiene identificada.

**Entrega:** registrar rutas y diferencias en bitácora. Antigravity no integra el arte ni afirma que la ciudad está terminada. CW-03 consume únicamente variantes revisadas para integración.

## CW-03 — Integrar y probar una cuadra jugable

**Responsable:** NVIDIA / IA de programación y Unity; Antigravity revisa las capturas finales. **Estado:** PENDIENTE_DEPENDENCIAS. **Dependencias:** CW-01 entregada y reserva liberada; CW-02 revisada para integración. Resolver previamente cualquier defecto de frames que impida el recorrido real.

**Reserva al iniciar:**

- `Assets/_Projet/Scripts/Urban/VicunaCityWorldManager.cs`, de forma secuencial después de CW-01.
- Nueva escena de prueba `Assets/_Projet/Scenes/QA_Vicuna_CuadraWord.unity` y su `.meta`, si aún no existe; si existe, comprobar responsable y reservarla expresamente antes de usarla.
- Evidencia propia en `Assets/_Projet/Documentation/QA/PlazaRestaurante/NVIDIA/CuadraWord/CW-03/`.
- Antigravity: únicamente su revisión `Assets/_Projet/Documentation/Vicuna2026Complemento/Arte/QA/CW-03/revision-conjunto.md` y comparativas propias, sin escribir C# o escena.

Probar en una copia o sesión controlada, preservando escenas principales, partidas y editor ajeno. Integrar sólo los candidatos concretos revisados, manteniendo la transformación acordada y el contrato de contacto con el suelo. No añadir los 45 POI como edificios jugables ni activar la capa geográfica opcional para fabricar una ciudad completa.

**Aceptación verificable:**

1. Capturas actuales `cuadra-integrada-cenital.png` y `cuadra-integrada-juego.png` muestran la relación restaurante/plaza, contacto con el suelo, escala y orden de dibujo de los candidatos integrados. Antigravity informa defectos concretos por asset; no aprueba mediante conteos.
2. Play real completa plaza → puerta → mesa → pedido → servicio → salida con los sistemas del juego y Friends reales. Sin spawner sustituto, dummies o retratos usados como frames. Registrar secuencia, personaje, escena y estado en `recorrido.md`; conservar captura por etapa y, si es posible, vídeo corto.
3. Entrada libre, cliente sin atasco, mesa/pedido/plato coherentes y salida completada. Conservar consola en `console.log` y resultados por criterio en `resultado.json`; cualquier error o paso no ejecutado queda identificado. Compilar o navegar la cámara no acredita el servicio.
4. Reconstruir dos veces no duplica capas ni pierde objetos ajenos; limpiar y reconstruir no deja colisiones antiguas. Registrar resultados después de los cambios finales, junto con hashes o lista exacta de archivos probados.
5. `build45POIMap=false`; escenas principales, Build Settings, arte original y partidas reales preservados. Si surge necesidad de cambiar un archivo adicional, documentar y reservar ese archivo antes; no modificar las UI reservadas.

**Entrega y cierre:** NVIDIA publica recorrido y resultados; Antigravity publica revisión visual del conjunto; Codex contrasta evidencias y pendientes. Un fallo devuelve sólo el criterio afectado. El cierre de esta cuadra no certifica guardado general, rendimiento móvil físico, otras calles ni 45 fachadas.

## Formato obligatorio de reporte en bitácora

Añadir entradas a `AI_SESSION_LOG.md` sin sobrescribir texto ajeno, una al tomar la tarea y otra al entregar o bloquear:

```text
### VIC26-CW-0X | RESPONSABLE | ESTADO | FECHA
Reserva: rutas exactas; confirmar que no colisionan con otra reserva vigente.
Cambio: qué se implementó o revisó; versiones de código/arte usadas.
Prueba: comando o escena, Unity, modo Edit/Play, pasos y fecha.
Resultado: PASS/FAIL/PENDIENTE por criterio; límites y errores observados.
Evidencia: rutas persistentes de PNG/JSON/log/comparativas y hashes cuando proceda.
Siguiente: dependencia o bloqueo concreto; archivos liberados o reserva que continúa.
```

Separar IMPLEMENTADO, PROBADO y PENDIENTE_VISUAL. No atribuirse pruebas de otra IA ni presentar un PASS anterior como verificación de cambios nuevos. No cerrar procesos Unity ajenos; detener sólo un PID propio verificado cuando sea necesario. Sin commit ni push.

## Prompts listos para copiar

**Para NVIDIA:**

> Lee AGENTS.md, COORDINACION_ACTUAL.md, las últimas entradas de AI_SESSION_LOG.md y DELEGACION_CIUDAD_ACTUAL.md. Toma CW-01, comprueba y registra las reservas exactas antes de editar. Fija en Unity la implantación de una cuadra con el restaurante frente a la plaza según el Word y entrega las capturas/aceptación indicadas. Después toma CW-03 sólo al liberar CW-01 y recibir los candidatos revisados de CW-02; prueba plaza→puerta→mesa→pedido→servicio→salida con Friends y sistemas reales. Mantén build45POIMap=false, respeta reservas UI, preserva escenas/partidas/arte y no cierres Unity ajeno. Reporta cambios, resultados, rutas y bloqueo en bitácora. No commit/push ni declarar ciudad completa.

**Para Antigravity:**

> Lee AGENTS.md, COORDINACION_ACTUAL.md, las últimas entradas de AI_SESSION_LOG.md y DELEGACION_CIUDAD_ACTUAL.md. Toma CW-02 y registra tus reservas de arte/documentación. Inspecciona primero torre v3 y memorial v4 existentes frente a las fotos del Word; no presupongas que están aprobados. El memorial es un rostro pétreo bajo y reclinado, sin panel, busto o fuente genérica. Entrega comparativas con procedencia, defectos y versión revisada; corrige sólo candidatos autorizados en nuevas versiones, preservando originales. Actualiza la ficha y solicita revisión coordinada antes de integrar; después revisa las capturas de CW-03. Sin C#, escenas, cambios masivos, Unity ajeno ni commit/push. Reporta evidencia y pendientes en bitácora.
