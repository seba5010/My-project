# REGISTRO DE DECISIONES, DEUDAS DOCUMENTALES Y CONFLICTOS
Fecha: 2026-10-16. Cada DEC debe tener propietario, decisión, alternativa rechazada, evidencia, impacto, fecha y test de aceptación. Ningún agente cierra una DEC sin confirmación humana cuando afecta intención visual o narrativa.

| ID | Tema / contradicción | Resolución de trabajo propuesta | Estado / prueba |
|---|---|---|---|
| DEC-001 | Una cuadra vs mundo abierto | Bloquear alcance inicial a restaurante + vecinos frente a plaza; mapa amplio fase futura | CONFIRMADO por investigación reciente. Inspección de escena y recorridos |
| DEC-002 | Vicuña colonial vs 2026 | Patrimonio histórico dentro de ciudad contemporánea, fotos y mapas prevalecen sobre procedurales | CONFIRMADO diseño, AGENTS obsoleto por corregir |
| DEC-003 | 2D cenital vs isometría 2.5D | Tile grid 2D lógico + cámara ortográfica + arte 3/4 y sorting por posición Y, calibración sin alterar assets masivos | CONFIRMADO objetivo; prototipo visual necesario |
| DEC-004 | Peso chileno vs oro/gemas | Mostrar pesos y lukas; quitar gemas/tickets/energía como mecánicas. `gold` interno puede migrarse gradualmente con compatibilidad | CONFIRMADO resultado; migración no autorizada aún |
| DEC-005 | Maestría 40 vs regalo a 150 | Mantener 5★ al cobrar 40 servicios; introducir «reto de legado» a 150 para ficha real, salvo nueva decisión | PROPUESTA, validación del propietario |
| DEC-006 | PPU 16 vs 32 vs 100 | Asset profile por familia + height world=1.20 sujeto a QA; prohibido normalización global automática | ABIERTO, aprobar tabla de activos |
| DEC-007 | Fallback molde chibi | Solo durante desarrollo de animaciones incompletas, nunca en build final sin aviso al jugador; preservar identidad original | PROPUESTA, QA por personaje |
| DEC-008 | Cuatro NPC locales vs siete comerciantes actuales | Conservar siete especialistas existentes; ubicar físicamente carnicería, condimentos y tiendas de apoyo según una cuadra viable | CONFIRMADO objetivo; diseño espacial pendiente |
| DEC-009 | Cocina estilo ChefVille | Inspiración en flujo, agrupación y legibilidad; UI original, no copiar imágenes ni diseño exacto protegido | CONFIRMADO diseño; validar prototipo contra capturas que aporte usuario |
| DEC-010 | Guardado de eventos vs tiempo real | Juego pausable y UTC solo para recursos offline previstos; no cobrar ni multiplicar eventos retroactivamente | PROPUESTA, definir balance |
| DEC-011 | Racha frenesí vs Milagros | Frenesí = evento global por operación; Milagro = habilidad personal con cooldown y fatiga. Resolver superposición en una tabla | ABIERTO, ver casos de prueba |
| DEC-012 | 19 Friends y personajes seleccionables | Identidades únicas. Protagonista y helper no aparecen como comensales; outfit rnormal solo Customers | CONFIRMADO |
| DEC-013 | 64 vs 96 vs sprites irregulares | Lectura por manifiesto de cada personaje; 4x16 canónico cuando existe; jamás recortar usando supuesto fijo para todos | CONFIRMADO |
| DEC-014 | Clima/estaciones y horario | La hora altera demanda, no bloquea recetas disponibles. Eventos estacionales coordinan tasa de llegada | CONFIRMADO GDD |
| DEC-015 | Multijugador | Posponer hasta núcleo single-player exportable, probado y versionado | CONFIRMADO por metodología base |
| DEC-016 | Diálogos chilenos y trasfondo complejo | Historia multicapa optativa, diálogos breves contextuales; no interrumpir repetidamente la cocina | CONFIRMADO tonalidad; narrativa nueva es PROPUESTA |
| DEC-017 | GDDs con capítulos repetidos | Mantener fuentes íntegras, generar suplemento con IDs únicos, no borrar apartados | PROPUESTA técnica |
| DEC-018 | AGENTS remoto obsoleto | Actualizar texto solo tras revisar ramas, no modificar remoto hasta autorización | PENDIENTE |
| DEC-019 | Árboles/recetas/artes | Estándar premium aprobado, preservación estricta del arte existente. PPU y escalados se calibran caso a caso | CONFIRMADO |
| DEC-020 | Git LFS / commits | No incorporar nuevos LFS a assets visuales; commits solo con autorización humana expresa | CONFIRMADO por AGENTS |

## Plantilla de ADR
`ADR-ID`, `Contexto`, `Evidencia que llevó a la decisión`, `Opciones`, `Elección propuesta`, `Efecto en jugabilidad`, `Efecto sobre código y migración`, `Cómo revertir`, `Owner que autoriza`, `Fecha`, `Prueba que cierra la discusión`.

## Definiciones sin cerrar que afectan el diseño
- Partida: ¿un único restaurante por save o ranuras múltiples? Evitar prometer varias ranuras sin implementación.
- Determinación de fatiga/recarga exacta de Milagros y sus interacciones con Frensí.
- Identidades e historias de NPC personales: no atribuir biografías reales a personas asociadas a sprites; cualquier biografía ficticia requiere aprobación.
- Escala de render exacta y dirección isométrica final (se prototipa con una mesa, avatar y horno).
- Lado exacto de la plaza donde está la fachada del restaurante; no inventar posición catastral.
- Condiciones y formato de desbloqueo de PDFs culinarios, localización y permisos del sistema Android.
- Duración de días y horarios por sesión, pausas de reloj y comportamiento al cerrar juego.
- Rutas, colas y animaciones hacia la puerta cuando se amplíe la cuadra.
