# Dirección actual del proyecto Villa del Chef

**Fecha de corte:** 19 de octubre de 2026  
**Director técnico y de producción:** Codex  
**Objetivo:** llevar Villa del Chef a una versión 1.0 single player instalable, jugable de principio a fin y respaldada por evidencia reproducible.

## 1. Veredicto ejecutivo

Villa del Chef tiene una base funcional amplia, pero **todavía no está terminado ni listo para release**. El repositorio compila, contiene los sistemas principales y conserva evidencia útil de QA; sin embargo, el cierre depende todavía de integración del lote local actual, Play Mode sobre la versión exacta vigente, regresión de guardado, recorrido E2E, Android físico, aprobación visual y preparación editorial de release.

El estado honesto es **G0 aprobado parcialmente y G1 candidato**:

| Puerta | Definición | Estado al corte | Falta para cerrar |
|---|---|---|---|
| `G0` | Compilación e importación reproducibles | `STATIC_PASS_PARCIAL` | Unity Test Runner completo sobre el worktree actual, clon limpio y referencias verificadas |
| `G1` | Primer servicio completo con guardado y carga | `CANDIDATO_NO_CERTIFICADO` | Recorrido actual Boot → servicio → cierre → continuar, sin arnés sustituto |
| `G2` | Alpha integral del restaurante | `EN_DESARROLLO` | Cocina, grupos, helper, comercio, construcción y narrativa probados juntos |
| `G3` | Beta de la cuadra y campaña | `NO_ALCANZADO` | Cuadra aprobada, campaña cerrada, Android, rendimiento y sesión de 30–60 min |
| `G4` | Release 1.0 single player | `NO_ALCANZADO` | Cero C0/C1, build candidata, licencias, privacidad, créditos y aprobación del propietario |

Multijugador, Chef VS Chef y expansión de ciudad pertenecen al poslanzamiento y no bloquean `G4`.

## 2. Evidencia observada en esta auditoría

- Rama `main`, HEAD `58d56227ac244f4ab2927be1f7ced185b97910ab`.
- Worktree con 71 filas de estado: 22 archivos modificados y 49 entradas sin seguimiento. Este lote pertenece principalmente a narrativa, quests, diálogo y planificación autónoma del ayudante; no debe mezclarse con otras escrituras antes de su revisión.
- `dotnet build Assembly-CSharp.csproj --no-restore --nologo -v:q`: compilación correcta, 0 advertencias y 0 errores el 19/10/2026.
- Proyecto en Unity `6000.6.2f1`, con 185 archivos C# y 17 archivos de pruebas o validación.
- Escenas de build presentes: `00_Boot`, `01_MainMenu`, `02_Restaurant`, `03_Prologue`.
- Datos presentes: 108 recetas, 130 ingredientes, 48 recetas de crafting, 36 CharacterSO, 8 NPCSO, 32 quests, 71 muebles y 10 estaciones.
- Audio localizado: 1 pista musical y 11 SFX; requiere auditoría de cobertura antes de release.
- Configuración de release incompleta: `companyName: DefaultCompany`, `bundleVersion: 0.1.0`, código Android 1; `applicationIdentifier` solo declara Standalone `com.DefaultCompany.2D-URP` y Android/iOS están ausentes.
- No se localizaron implementaciones de `MiraclesManager`, calendario/eventos estacionales, `RecipeExportService`, `RealRecipeDataSO` ni `PhoneNotificationService`, pese a aparecer en documentos de diseño o roadmap.
- La evidencia reciente registra 20/20 pruebas EditMode de narrativa y compilación limpia, pero esta auditoría no reejecutó Unity Test Runner ni Play Mode.
- Siguen pendientes QA interactivo de narrativa, ayudante autónomo, carrito del teléfono, migración de guardado, cuadra real, Android físico y aprobación visual.

## 3. Fuentes de verdad

Ante contradicción se usa este orden:

1. Instrucción expresa y reciente del propietario.
2. `AGENTS.md` vigente y sus reglas de preservación.
3. Este documento, `BACKLOG_MAESTRO_ACTIVO.md` y `PROTOCOLO_DIRECCION_BITACORA.md`.
4. GDD actualizado, Documento Maestro y Plan Integral 2026.
5. Código, escenas y ScriptableObjects observados.
6. Evidencia de pruebas posterior al último cambio relevante.
7. Roadmaps y bitácoras históricas.

Una afirmación histórica de “100%” nunca supera una prueba reciente. El archivo `PlanIntegral2026/documentacion/06_BACKLOG_PRIORIZADO.md` queda como antecedente histórico, no como tablero vigente.

## 4. Prioridad de producción

1. **Integrar y revisar el lote local actual.** No ampliar sistemas mientras existan 71 cambios sin cierre coordinado.
2. **Certificar G1.** Ejecutar el primer servicio completo sobre el proyecto real, guardar, cerrar y continuar.
3. **Cerrar restaurante y plaza.** Helper, grupos, cocina, comercio, construcción y cuadra deben convivir sin sustitutos.
4. **Cerrar datos y campaña.** Consolidar recetas, eventos, Milagros, narrativa y teléfono según alcance 1.0 aprobado.
5. **Android y hardening.** Migraciones, rendimiento, pausa, touch, safe area y recuperación ante fallos.
6. **Beta y release.** Sesiones no asistidas, triage, licencias, privacidad, versión candidata y aprobación final.

## 5. Congelamientos inmediatos

Hasta completar `VDC-INT-QA-001`, ningún agente distinto del integrador asignado debe modificar:

- `DialogueManager.cs`, `PlayerController.cs`, `QuestManager.cs`, `SaveData.cs`, `QuestSO.cs`.
- `CharacterDialogueModifiers.cs`, `QuestUI.cs`, `VendorUI.cs`.
- `MerchantCharacterSOGenerator.cs`, `MerchantQuestArcGenerator.cs`, `MerchantNarrativeEditModeTests.cs`.
- `WorkerController.cs`, `WorkerProductionPlanner.cs`, quests y modifiers nuevos.
- `AmbientCharacterSystemTest.cs`.

La congelación no impide lectura o QA. Toda ampliación de scope se registra antes en `AI_SESSION_LOG.md`.

## 6. Reglas de dirección

- Un agente toma una sola tarjeta ejecutable a la vez.
- El agente registra reserva antes de escribir y entrega después de probar.
- Solo el director cambia estados en el backlog maestro por defecto. Un agente puede hacerlo si el director/propietario lo autoriza expresamente y la autorización queda registrada en `AI_SESSION_LOG.md`; la autorización no permite autoaceptar release 1.0.
- `IMPLEMENTADO` no equivale a `PROBADO`; `PLAYMODE_PASS` no equivale a `DEVICE_PASS`.
- Toda prueba debe corresponder al código posterior al último cambio relevante.
- Arte nuevo o corregido requiere comparación visual; no se aprueba por conteo de colores ni por compilación.
- No se reemplazan sprites originales no solicitados ni se ejecutan regeneraciones masivas.
- No se hace commit ni push sin revisión visual y autorización expresa del propietario.

## 7. Documentos operativos

- `BACKLOG_MAESTRO_ACTIVO.md`: cola única de trabajo y dependencias.
- `PROTOCOLO_DIRECCION_BITACORA.md`: toma, entrega, revisión, estados y plantillas.
- `TAREAS_INMEDIATAS_20261019.md`: dos encargos ya despachables.
- `AI_SESSION_LOG.md`: bitácora append-only de reservas, cambios, pruebas y bloqueos.
- `COORDINACION_ACTUAL.md`: resumen corto del turno y enlaces a la fuente activa.

## 8. Próxima decisión del director

La siguiente revisión comienza por `VDC-INT-QA-001`. Si el lote local actual pasa compilación runtime/editor, Unity EditMode completo, pruebas focales y revisión de diff, se libera la ejecución paralela de narrativa Play Mode, helper autónomo y carrito. Si falla, se corrige únicamente el criterio afectado antes de abrir nuevas funciones.
