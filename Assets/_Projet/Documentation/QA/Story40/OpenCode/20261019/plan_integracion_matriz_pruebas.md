# Plan de Integración Progresiva y Matriz de Pruebas

**Fecha**: 2026-10-19  
**Versión**: 1.0  
**Proyecto**: Villa del Chef  
**Ámbito**: Historias 001–040 (Fases 5–9 del Prompt Maestro)  
**Estado**: Planificación verificada contra estado actual del repositorio

---

## 1. Plan de Integración Progresiva (Bloques del Prompt Maestro Fase 6)

| Bloque | Historias | Objetivo | Dependencias | Criterio "Listo para Play Mode" |
|--------|-----------|----------|--------------|--------------------------------|
| Piloto 1 | 001–003 | Demostración jugable completa (pedido→diálogo→entrega→cobro→progreso) | Servicio Narrativo implementado, 3 recetas orderable, UI burbuja/pizarra | 3/3 Play Mode PASS |
| Bloque A | 004–010 | Clientes habituales, primeras relaciones, memoria ficticia | VDC-ATR-011/012/013, VDC-EXP-006-DEL aprobado | 7/7 Play Mode PASS |
| Bloque B | 011–020 | Comerciantes, ingredientes, cocina tradicional, huerto | VDC-EXP-003-OC/NV, VDC-ATR-019/020/021 | 10/10 Play Mode PASS |
| Bloque C | 021–030 | Encargos especiales, huerto, recuerdos, radio, postales | VDC-EXP-004/005/007-DEL, VDC-ATR-017/028 | 10/10 Play Mode PASS |
| Bloque D | 031–040 | Eventos, maestría, desafíos, consecuencias narrativas | RecipeMasteryManager, VDC-ATR-023, VDC-ATR-025 | 10/10 Play Mode PASS |

---

## 2. Matriz de Pruebas Obligatorias (Prompt Maestro Fase 9)

Para CADA historia (individual + regresión):

| Tipo | Casos | Herramienta | Evidencia |
|------|-------|-------------|-----------|
| **EditMode** | 40 IDs únicos, 40 recetas resuelven, estado persiste save/load, anti-duplicado reward | NUnit + dotnet build | XML + log |
| **Play Mode** | Cliente individual, pareja, grupo 3-4, 2 clientes misma receta, entrega correcta, paciencia agotada, ingrediente agotado, cocina ocupada, helper despedido mid-task, mostrador lleno, restaurante cerrado con clientes, save mid-order, resume story, scene change, story interrupted | Unity Test Runner + captura | Video + log + capturas 16:9/20:9 |
| **Visual** | Diálogos completos, retratos/imágenes correctas, temporizadores legibles, comandas legibles, sprites alineados, sin botones superpuestos | Game View + QA visual | Capturas reales |
| **Android** | Compilación APK, instalación, táctil, pausa/retorno, safe area, rendimiento/memoria, continuar partida | Device físico | APK + hash + log |

---

## 3. Secuencia de Turnos Unity (Protocolo Anti-Colisión)

| Turno | Agente | Tarea | Entregable |
|-------|--------|-------|------------|
| 1 | NVIDIA | `VDC-NV-REG-001` + `VDC-BUG-CUST-001-VISUAL` | QA visual cliente (3 Friends, 16:9/20:9) |
| 2 | OpenCode | EditMode `StoryRecipeCatalog40EditModeTests` + `SaveMigrationEditModeTests` | XML/log PASS |
| 3 | OpenCode | Play Mode Piloto 1 (001-003) con Servicio Narrativo stub | 3/3 PASS + capturas |
| 4 | NVIDIA | `VDC-ORD-004-NV` (comanda real) + `VDC-ORD-005-NV` (paciencia mm:ss) | QA visual |
| 5 | OpenCode | Play Mode Bloque A (004-010) | 7/7 PASS |
| 6 | NVIDIA | `VDC-ORD-006-NV` (pizarra) + `VDC-ORD-008-NV` (burbuja) | QA visual UI |
| 7 | OpenCode | Play Mode Bloque B (011-020) | 10/10 PASS |
| 8 | NVIDIA | `VDC-ATR-019` (comerciante) + `VDC-ATR-020/021` (huerto) | QA visual |
| 9 | OpenCode | Play Mode Bloque C (021-030) | 10/10 PASS |
| 10 | NVIDIA | `VDC-ATR-017` (radio) + `VDC-ATR-028` (postales) | QA visual |
| 11 | OpenCode | Play Mode Bloque D (031-040) | 10/10 PASS |
| 12 | NVIDIA | `VDC-ATR-023` (eventos) + `VDC-ATR-025` (maestría) | QA visual |
| 13 | OpenCode | Android Build + Device Test (todas las historias) | APK + hash + log device |

---

## 4. Criterios de Aceptación por Historia (Definition of Done)

`DOCUMENTADA` → `IMPORTADA` → `COMPILA` → `EDITMODE_PASS` → `PLAYMODE_PASS` → `VISUAL_APROBADA` → `DEVICE_PASS` → `ACEPTADA`.

**Regla estricta**: NO usar porcentajes. Cada historia debe pasar individualmente todos los criterios antes de avanzar a la siguiente.

---

## 5. Bloqueos Identificados y Mitigación

| Bloqueo | Impacto | Mitigación |
|---------|---------|------------|
| Falta implementación `StoryEpisodeService` (diseño listo V2) | Bloquea Piloto 1 y todos los bloques posteriores | Prioridad máxima: implementar stub funcional en Turno 2 |
| Falta integración `CustomerController.OrderAndEatRoutine` con servicio | Impide flujo pedido→entrega en Play Mode | Adaptar rutina para consumir `StoryEpisodeService.GetNextEpisode()` |
| Falta UI pizarra/burbuja (diseños VDC-ORD-006/008 listos) | Bloquea visualización de comandas y diálogos | Turno 4 (NVIDIA) debe entregar prefabs funcionales |
| Falta SaveData migración v7→v8 para `storyEpisodes` | Pérdida de progreso narrativo al actualizar | `SaveMigrationEditModeTests` en Turno 2 valida migración |
| Turno Unity: NVIDIA tiene prioridad actual | Secuencia de turnos condicionada a disponibilidad NVIDIA | OpenCode avanza en EditMode/PlayMode paralelos donde no requiera assets visuales nuevos |

---

## 6. Trazabilidad a Prompt Maestro

| Fase | Entregable | Referencia en este Plan |
|------|------------|-------------------------|
| Fase 5 | 40 historias documentadas + catálogo recetas | Sección 1 (Bloques) + Sección 2 (EditMode 40 IDs) |
| Fase 6 | Integración progresiva por bloques | Sección 1 (Tabla Bloques) + Sección 3 (Turnos) |
| Fase 7 | QA visual por historia | Sección 2 (Tipo Visual) + Sección 3 (Turnos NVIDIA) |
| Fase 8 | Android Build + Device Test | Sección 2 (Tipo Android) + Turno 13 |
| Fase 9 | Matriz de pruebas obligatorias | Sección 2 (Tabla completa) |

---

## 7. Métricas de Seguimiento

| Métrica | Objetivo | Frecuencia Medición |
|---------|----------|---------------------|
| Historias `ACEPTADA` / 40 | 40/40 | Diaria (fin de cada turno Play Mode) |
| EditMode PASS rate | 100% | Cada commit a `main` |
| PlayMode PASS rate por bloque | 100% | Fin de cada bloque |
| Visual QA aprobadas / 40 | 40/40 | Cada turno NVIDIA |
| Android Device PASS | 1/1 (build final) | Turno 13 |

---

**Fin del documento**