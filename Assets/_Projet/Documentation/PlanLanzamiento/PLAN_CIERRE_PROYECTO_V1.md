# Plan de cierre del proyecto: Villa del Chef 1.0

**Fecha:** 2026-12-15
**Dirección:** Claude, con mando delegado por el propietario.
**Objetivo:** que el juego sea jugable, coherente y entretenido según el GDD, el Documento Maestro, la Auditoría v2 y la Investigación de Vicuña.

Este plan reemplaza el trabajo por tandas. Cada agente tiene una **cola completa** de tareas que ejecuta en serie, y las áreas de archivos de los agentes no se cruzan. Claude revisa cada entrega, compila, hace una pasada de Unity y acepta o rechaza cada tarea con sus motivos en `AI_SESSION_LOG.md`.

## 1. Ya hecho (aceptado)

| Área | Tarjetas |
|---|---|
| Misiones | L2-03 fuentes de progreso · L2-05 15 misiones de Historia (30 assets) + nivel de arcos · L2-06 tutorial → story_01 con Don Mateo |
| Milagros | L3-07 núcleo (4 milagros GDD, ciclo Activo/Fatiga/Recarga, hazañas, botón HUD, íconos) · L3-07b tope ×1,6 · L3-07f `QuestType.UseMiracle` · L3-07h solo con el restaurante abierto |
| Ayudante | L4-07 mensajes al jugador, sin globos |
| Mundo | L6-06 horario unificado `DayPhaseSchedule` · L6-06-DEV-B campos obsoletos · plano de la plaza + `PlazaCompositionBuilder` en escena · 8 interiores de tiendas · 226 variantes horarias |
| Narrativa | 23 perfiles con unas 330 frases cada uno, integrados (V8) |

## 2. En curso

| Agente | Tarjeta |
|---|---|
| Antigravity | L2-07 tracker de esquina + L2-08 celebración al cobrar |
| DeepSeek | L3-11 paciencia por franja horaria |
| Codex | L3-09 propuesta de recetario (`RECETARIO_V1.md`) |

## 3. Colas completas

### Antigravity: UI y gameplay (Gemini, esfuerzo medio)

| Orden | Tarjeta | Contenido |
|---|---|---|
| Q1 | L3-07d + L3-07e | Don Mateo enseña el primer milagro (esquina) y app Milagros en el teléfono para equipar |
| Q2 | L3-03 | Resumen del día al cerrar (panel inferior; usa `DayStatsTracker`) |
| Q3 | L3-01 | Encargos diarios (3 por día, racha, persistencia con migración). Reserva exclusiva de `SaveData.cs` |
| Q4 | L2-04 + L3-04 | `VendorUI`: "Disponible en nivel N" y descuentos por relación |
| Q5 | L4-11 | Primer ayudante: silueta, diálogo, aceptar o rechazar; bug de `HelperIntroDialogUI` |
| Q6 | L4-10 | Grilla visible al construir; no bloquear el corredor R15 |
| Q7 | L4-03 | Pasada móvil (R28, R32, tipografía) |
| Q8 | L1-02 | Test de primera sesión: tutorial → story_01 → cobro → nivel 2 |

### DeepSeek: tareas acotadas

| Orden | Tarjeta | Contenido |
|---|---|---|
| D6 | L3-03-DATA | `DayStatsTracker` (contadores del día) |
| D7 | L3-07i | Servicio Impecable acelera al ayudante; milagros bloqueados en modo VS |
| D8 | L4-09 | La mesa libre más pequeña que alcance; grupos de 5 a 8 |
| D9 | L3-02 | Simulador económico de Editor + `ECONOMIA_SIMULACION_V1.md` (solo propuesta) |

### Codex: auditorías y arte candidato (nunca reemplaza originales)

| Orden | Tarjeta |
|---|---|
| C1 | L3-09 recetario (en curso) |
| C2 | L3-06 auditoría de `CampaignContract` / `Chapter01..24` / `StoryEpisodes` frente a la Columna de misiones |
| C3 | L4-05 auditoría de frames de personajes (UAT-019/024/025/027) |
| C4 | L4-02 arte candidato del tracker, la celebración y el resumen del día |
| C5 | L5-03 legal: atribuciones, licencias y privacidad |

### Claude: dirección

1. Revisión, compilación y aceptación de cada entrega.
2. Una pasada de Unity por cada bloque de entregas. Meta: 0 fallos.
3. L4-12: suite en verde.
4. L6-07: capturas de la plaza y el restaurante a las 07, 13, 19 y 22 h.
5. Aplicar el recetario y el balance económico una vez aprobadas las propuestas (L3-09, L3-02 → L3-12).
6. L5-01: builds de Windows y APK cuando las colas estén cerradas.

## 4. Decisiones reservadas al propietario

- Dónde ubicar la Municipalidad, que se solapa con la Torre Bauer protegida. Se decide con una captura.
- Reemplazar las 60 variantes horarias existentes por las corregidas.
- Material de personalidad para alex, amaro, andres_arica, dafne, duvan y mauricio (L3-14).
- Autorización de commit y push.
- Prueba humana (L1-01) y beta (L5-04).

## 5. Después de 1.0

L3-05 hitos de reputación · L3-07c rangos de milagro · L3-07g té de cedrón · L3-08 menú por franja · L3-10 rescate de plato quemado · L3-13 granja estacional · L6-04/05 movilidad y misiones de plaza (parcialmente) · L4-04.
