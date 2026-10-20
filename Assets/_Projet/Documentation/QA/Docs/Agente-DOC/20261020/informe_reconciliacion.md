# Informe de reconciliación documental — VDC-DOC-001

- **Tarjeta:** `VDC-DOC-001` (P0, `POR_TOMAR` en `BACKLOG_MAESTRO_ACTIVO.md`).
- **Fecha de corte:** 2026-10-20, 00:36 (-03).
- **Baseline:** rama `main`, HEAD `b4a370d48c33704fe8ed43e35ea6f4b95a80e664` (`2026-10-20T00:17:13-03:00`).
- **Alcance:** reconciliar `ROADMAP.md`, `PROJECT_ALIGNMENT.md`, `KNOWN_ISSUES.md` y `MATRIZ_TRAZABILIDAD_GRAVITAS.md` con la evidencia verificable del corte, de forma aditiva y trazable.
- **Resultado:** addenda y notas puntuales aplicadas; historia preservada; sin cambios de código, escenas, prefabs, ScriptableObjects, arte ni configuración. **La tarjeta permanece `POR_TOMAR`** hasta revisión del director.
- **Veredicto:** el proyecto está `IMPLEMENTADO` de forma amplia y `PROBADO` en compilación + EditMode; sigue `NOT_RUN` en Play Mode E2E, Android físico y pruebas ambientales, y `PENDIENTE` en validación visual/patrimonial. **No se declara release ni juego terminado.**

---

## 1. Método

1. Se fijó el baseline con `git status --short` (árbol limpio al abrir la tarjeta) y `git log -1`.
2. Se leyó la evidencia primaria del 2026-10-20: reporte de build, resumen máquina, resultados EditMode, `Player.log`, capturas y bitácora de dirección.
3. Se contrastaron las afirmaciones de los cuatro documentos contra el árbol de `Assets/_Projet` (búsquedas de símbolos, conteo de assets y lectura de constantes).
4. Se insertó un addendum "Corte 2026-10-20" al inicio de cada documento (en `KNOWN_ISSUES.md`, antes del historial append-only) y notas puntuales bajo las afirmaciones más engañosas.
5. No se borró ni reescribió ninguna entrada histórica. No se modificaron estados del backlog.
6. Se verificó el resultado con `git diff --check` (exit 0), `git diff --numstat`, SHA-256 antes/después y auditoría de GUIDs de los `.meta` nuevos.

---

## 2. Evidencia primaria observada

| Hecho | Resultado | Fuente |
|---|---|---|
| Build Windows x64 | `Succeeded`; 0 errores; **7 warnings**; **426 archivos**; 841.267.346 bytes; 102.967 ms; Unity 6000.6.2f1; `Development + DetailedBuildReport` | `Logs/QA_Build_20261020/Build_Status_Final.json`; `Assets/_Projet/Documentation/QA/Build/Windows_20261020/build_summary.json` (`build_6e75931116e9`) |
| EditMode | **117/117 PASS**; 0 failed; 0 skipped; 0 inconclusive; 6,52 s; 15 fixtures | `Logs/QA_Build_20261020/EditMode_Status.json` |
| Escenas del build | `00_Boot`, `01_MainMenu`, `02_Restaurant`, `03_Prologue` | `build_summary.json` |
| Arranque real | `00_Boot` → `01_MainMenu` PASS; menú revelado tras clic; `Player.log` con **0** `Exception` | `build_summary.json` (`smokeTest`, `clickTest`); `Logs/QA_Build_20261020/Player.log` |
| Hallazgo P2 de UI | `StartPrompt` activo pero su texto no visible; el clic igual revela el menú | `build_summary.json` → `clickTest.finding` (ya registrado en el informe de build) |
| E2E completo | `PENDIENTE` / `NOT_RUN` | `build_summary.json` (`fullE2E`); `VDC-G1-001` |
| Android físico | `NOT_RUN` | `VDC-ANDROID-001` |
| 59 pruebas ambientales | `NOT_RUN` | `VDC-QA-AMBIENT-001` |
| GUIDs (nuevos) | 5 GUIDs únicos; 1 coincidencia cada uno (solo su propio `.meta`); 0 colisiones | Script de auditoría local (ver §6; el total de `.meta` cambia por trabajo concurrente) |

### 2.1 Warnings del build (7)

1. `Pipeline: No RuntimePipelineConfig asset found` (paquete experimental `com.unity.pipeline`; informativo).
2. `CS0219`: variable `interval` asignada y no usada.
3. `CS0618`: `FindObjectOfType<T>()` obsoleto.
4. `CS0414`: `ChefSpecialService._hydrated` asignado y no usado.
5. `CS0414`: `RegularCustomerService._hydrated` asignado y no usado.
6. `UAC1015`: `RestaurantIdentityEvaluator.metrics` (`Dictionary<string,float>`) sin `[SerializeField]`.
7. `System.Windows.Forms.dll` referenciado por código de usuario, no soportado en Windows Player.

Los warnings 6 y 7 se registraron como deuda con riesgo potencial; **no** se corrigieron en esta tarjeta (fuera de alcance y prohibido tocar código).

### 2.2 Límites de la evidencia

- El build es **Development**, no una candidata de release.
- El `.exe` conserva fecha `2026-10-19T23:55:20-03` y `UnityPlayer.dll` `23:55:22` por build incremental; los archivos de datos del Player se escribieron el 2026-10-20 a las 00:16:21. No es un fallo del build, pero impide usar el timestamp del `.exe` como prueba de la corrida.
- El primer build del día reportó **13 errores de deserialización** de assets y aun así `Succeeded`; se corrigieron 5 assets y el build final quedó en 0 errores. Se documentó como riesgo de proceso (`KI-2026-10-20-13`): revisar siempre `errors[]`, no solo `result`.
- Los 117 casos EditMode **no** incluyen las 59 pruebas ambientales. No se debe convertir "117/117" en "todo probado".
- No se ejecutó Play Mode E2E ni Android; no hay evidencia de touch, pausa, back, safe area ni guardado en dispositivo.

---

## 3. Documentos modificados

| Documento | Antes (SHA-256, working tree) | Después (SHA-256) | Líneas | Delta |
|---|---|---|---|---|
| `Assets/_Projet/Documentation/ROADMAP.md` | `6225AB3DD6DFE9F1A027052056DAFF768356AD5C0C6F479496B3DE11E72D93E0` | `6875DFE1FFB3C1DC27B54803070712444C77E39665104A93859EF238D2C372C2` | 332 → 393 | +61 / −0 |
| `Assets/_Projet/Documentation/PROJECT_ALIGNMENT.md` | `DA9A3F2AAD044580AB1717F84E10CE723EA0056DCFE018F8D54796971DD068A4` | `A86EEDD23FA1BC9B0D05934D5E7E45559962FEBB49CF1E1701ECFEE4E59C3DE4` | 100 → 147 | +47 / −0 |
| `Assets/_Projet/Documentation/KNOWN_ISSUES.md` | `74149234D32C84AB145B53BD7768F496FA42714EA7965169FC73382DD7B333A9` | `1307AAA6030881223D2BC71F038F769E72546F204E75A23C3CB832868F8D33D6` | 1.924 → 1.979 | +55 / −0 |
| `Assets/_Projet/Documentation/MATRIZ_TRAZABILIDAD_GRAVITAS.md` | `98804E755E4483104C0CC47A7F3C8AD88438D8819833118A3C45A7C2AEAB099A` | `5A7AD28555B5EA74B4466D086908572C2A57168FBD19B505A517B1DC637EEF98` | 174 → 226 | +52 / −0 |

> Los hashes "antes" son los del archivo de trabajo al abrir la tarjeta (CRLF en `ROADMAP`, `PROJECT_ALIGNMENT` y `MATRIZ`; mixto en `KNOWN_ISSUES`). Los blobs de `HEAD` de los tres primeros son LF; su SHA-256 difiere por terminación de línea, no por contenido. `KNOWN_ISSUES.md` se normalizó solo en las 55 líneas insertadas (CRLF→LF) para que `git diff --check` no las marcara como trailing whitespace; el resto del archivo conserva sus terminaciones originales.

### 3.1 `ROADMAP.md`

- Addendum al inicio: evidencia del corte, reglas de lectura de `[x]`/`[COMPLETO Y VERIFICADO]`/porcentajes, tabla de afirmaciones obsoletas, pendientes reales y veredicto.
- Correcciones puntuales:
  - FASE 6.2: el E2E sigue pendiente; runtime solo parcial.
  - FASE 7: "98–99%" sin métrica reproducible.
  - FASE 8: Milagros (`MiraclesManager`) no existe.
  - FASE 8.1: `saveVersion` vigente 11, no 5.
  - FASE 9: reloj/franjas implementados; calendario y eventos estacionales **no**.
  - FASE 10: multijugador es poslanzamiento (`DESCARTADA_DE_1_0`).

### 3.2 `PROJECT_ALIGNMENT.md`

- Addendum al inicio con evidencia, correcciones a filas y estados de lectura.
- Correcciones: Friends (19 no certificado), parties (`IMPLEMENTADO`, no `DESIGN FUTURE`), catálogo (108, no 50/12), dominio de recetas (`IMPLEMENTADO`), reloj (`IMPLEMENTADO`), Milagros/calendario/multijugador (correctamente no implementados o poslanzamiento), totales de calidad históricos y "0 advertencias" acotado a `dotnet build`.
- Nota bajo la tabla de sistemas y bajo el encabezado del resumen de calidad.

### 3.3 `KNOWN_ISSUES.md`

- Addendum al inicio (antes del historial append-only) con:
  - evidencia vigente;
  - registro `KI-2026-10-20-01` a `KI-2026-10-20-15` (warnings, Milagros, estaciones, E2E, Android, QA ambiental, ciudad/plaza, UI, build/release, deriva documental, Friends);
  - frases históricas que no deben citarse como estado actual;
  - lista de lo no re-verificado.
- No se editó ninguna entrada histórica.

### 3.4 `MATRIZ_TRAZABILIDAD_GRAVITAS.md`

- Addendum al inicio: baseline histórico vs vigente, evidencia, correcciones A01–A20 / C36–C60 / T26–T33, regla de lectura y pendientes.
- Notas puntuales: C56–C58 (Frenesí sí, Milagros no), sección 5 (117/117 solo EditMode), cierre T26–T33 (versión 11; los "59" no son las pruebas ambientales; GUID no re-auditado).

---

## 4. Contradicciones detectadas y disposición

| # | Afirmación documental | Estado verificado 2026-10-20 | Documento(s) | Disposición |
|---|---|---|---|---|
| 1 | `MiraclesManager.cs` implementado y "Verificado" | 0 coincidencias en código/assets (`*.cs`, `*.asset`, `*.prefab`, `*.unity`); no existe el archivo | ROADMAP FASE 8; MATRIZ C56–C58 | `NO IMPLEMENTADO`; `VDC-MIRACLES-001` (`POR_TOMAR`) |
| 2 | FASE 9 "COMPLETO Y VERIFICADO" con eventos estacionales | `WorldClockManager` y 7 franjas existen; no hay calendario, feriados ni eventos | ROADMAP FASE 9 | Separar reloj (implementado) de calendario/eventos (`VDC-SEASONS-001`) |
| 3 | `saveVersion = 5` / `CURRENT_SAVE_VERSION = 4` | `SaveManager.CURRENT_SAVE_VERSION = 11`; `SaveData.saveVersion = 8` por defecto | ROADMAP 7.2/8.1; MATRIZ C59–C60/T26–T27 | Versión vigente 11; 4/5 históricos |
| 4 | Catálogo de 50 recetas (y "12 base") | **108 `RecipeSO`** en `Resources/Recipes` | ROADMAP FASE 8; PROJECT_ALIGNMENT; MATRIZ §3 | 50/12 históricos; catálogo vigente 108 |
| 5 | Parties, dominio y reloj como `[DESIGN FUTURE]` | `CustomerPartyController`, `RecipeMasteryManager` y `WorldClockManager` existen; 10 pruebas de grupo en los 117 | PROJECT_ALIGNMENT | `IMPLEMENTADO`; Play visual en `VDC-ORD-016` |
| 6 | "19 Friends" | 29 carpetas en `Art/Characters/Friends`; 36 `CharacterSO`; elegibilidad no certificada | ROADMAP FASE 7; PROJECT_ALIGNMENT | No fijar 19; lo certifica `VDC-QA-AMBIENT-001` |
| 7 | "0 advertencias" | Build Unity: 7 warnings, uno con riesgo runtime y otro de serialización | PROJECT_ALIGNMENT; KNOWN_ISSUES | Acotar a `dotnet build`; deuda registrada |
| 8 | `Succeeded` implica build sano | El primer build tuvo 13 errores de deserialización con `Succeeded` | KNOWN_ISSUES | `KI-2026-10-20-13`: revisar `errors[]` |
| 9 | "100%" / "82/88" / "53/59" / "61/61" como estado actual | Snapshots de suites históricas; la suite vigente es 117/117 EditMode y las 59 ambientales no se ejecutaron | ROADMAP; PROJECT_ALIGNMENT; MATRIZ §5 | No usar como estado actual |
| 10 | Baseline `cd2cf893` / `feature/gravitas-full-integration` | Repositorio en `main`, HEAD `b4a370d4` | MATRIZ encabezado | Baseline histórico; no certifica el árbol actual |
| 11 | T33 "integridad total" de GUIDs | No re-auditado en este corte; última referencia 10.784 GUID únicos / 0 duplicados (2026-10-19) | MATRIZ T33 | `NOT_RUN` para el árbol actual |
| 12 | Android / E2E como pendientes genéricos | Siguen `NOT_RUN`; no hay APK ni recorrido completo | Todos | Mantener `NOT_RUN`; no inferir PASS |

---

## 5. Pendientes y elementos no verificados

| Elemento | Estado | Razón / evidencia |
|---|---|---|
| `VDC-G1-001` — E2E real | `BLOQUEADA` / `NOT_RUN` | No se ejecutó Boot → prólogo → servicio → guardado → carga en Play Mode |
| `VDC-ANDROID-001` — dispositivo físico | `BLOQUEADA` / `NOT_RUN` | Solo build Windows x64; sin APK instalada |
| `VDC-QA-AMBIENT-001` — 59 pruebas ambientales | `POR_TOMAR` / `NOT_RUN` | No forman parte de los 117 EditMode; sin revisión Belial/Friends |
| `VDC-CITY-001` | `POR_TOMAR` | Cuadra sin certificación visual |
| `VDC-CITY-002` | `BLOQUEADA` | Plaza sin certificación visual |
| `VDC-ART-CW02-001` | `POR_TOMAR` | Torre Bauer / memorial sin aprobación |
| `VDC-UI-001` | `POR_TOMAR` | Sin snapshots 16:9 / 20:9 ni safe area/contraste |
| `VDC-MIRACLES-001` | `POR_TOMAR` | Sistema inexistente |
| `VDC-SEASONS-001` | `POR_TOMAR` | Calendario/eventos inexistentes |
| `VDC-BUILD-002` | `POR_TOMAR` | `companyName: DefaultCompany`, `bundleVersion: 0.1.0`, `AndroidBundleVersionCode: 1`, identificadores incompletos |
| `VDC-PERF-001` | `POR_TOMAR` / `NOT_RUN` | Sin perfilado en gama baja/media |
| `VDC-SAVE-002` | `POR_TOMAR` / `NOT_RUN` | Sin pruebas adversariales de guardado |
| `VDC-LEGAL-001` | `POR_TOMAR` / `NOT_RUN` | Sin manifiesto de licencias/atribuciones |
| Aprobación visual del propietario | `PENDIENTE` | Requiere capturas y revisión humana; no se sustituye por compilación |

---

## 6. Verificación realizada

| Chequeo | Comando | Resultado |
|---|---|---|
| Espacios en blanco | `git diff --check` | **Exit 0** (solo warning externo de `AI_SESSION_LOG.md`, no relacionado) |
| Delta de documentos | `git diff --numstat` | 4 documentos de la tarjeta: +215 / −0 (61 + 47 + 55 + 52); `AI_SESSION_LOG.md` queda fuera por ser cambio externo |
| Estado del árbol | `git status --short` | 4 documentos modificados + 1 archivo externo + carpetas externas (ver §7) |
| Colisiones de GUID | Búsqueda de los 5 GUIDs en los `.meta` de `Assets/` | 1 coincidencia por GUID (autorreferente), 0 colisiones; 10.878 `.meta` al último chequeo (incluye artefactos concurrentes) |
| Codificación | Lectura UTF-8 de los cuatro documentos | Sin BOM; contenido legible |
| Integridad de contenido | `git diff` revisado hunk por hunk | Solo inserciones; 0 borrados |

No se ejecutó Unity, no se compiló, no se abrió el editor y no se tocó ningún asset de juego.

---

## 7. Cambios externos concurrentes (no atribuibles a esta tarjeta)

Al cerrar el corte, el árbol contiene cambios que **no** forman parte de VDC-DOC-001 y que no fueron tocados:

| Ruta | Estado | Nota |
|---|---|---|
| `Assets/_Projet/Documentation/AI_SESSION_LOG.md` | `M` (+22 líneas al último chequeo) | Entrada de bitácora de otra sesión/agente; no se editó ni se revirtió; el delta puede seguir cambiando |
| `Assets/_Projet/Documentation/QA/Build.meta` | `??` | Generado por la sesión de build |
| `Assets/_Projet/Documentation/QA/Build/` | `??` | Evidencia del build Windows 2026-10-20 |
| `Assets/_Projet/Documentation/QA/Clean.meta` | `??` | Generado por la sesión de limpieza |
| `Assets/_Projet/Documentation/QA/Clean/` | `??` | Evidencia de limpieza |
| `Assets/_Projet/Documentation/QA/Release.meta` | `??` | Generado por la sesión de release |
| `Assets/_Projet/Documentation/QA/Release/` | `??` | Evidencia de release |

El árbol cambió mientras se cerraba este informe (otra sesión está trabajando en paralelo). La tabla es una foto del último `git status`; **ninguno de estos cambios fue tocado por VDC-DOC-001**.

Estos cambios aparecieron después de abrir la tarjeta (el árbol estaba limpio al inicio). Se documentan para que el director no los confunda con el alcance de esta reconciliación. **No se hizo `git add`, `commit`, `push`, `checkout` ni `restore`.**

---

## 8. Entregables y GUIDs

| Ruta | GUID | Tipo |
|---|---|---|
| `Assets/_Projet/Documentation/QA/Docs/` | `894df8a0533e424f9dc8a0e4cd308853` | Carpeta |
| `Assets/_Projet/Documentation/QA/Docs/Agente-DOC/` | `6c9ba3fd040f489b901912076bdf4fa7` | Carpeta |
| `Assets/_Projet/Documentation/QA/Docs/Agente-DOC/20261020/` | `820da6e244aa4ca59079ef73634e85d4` | Carpeta |
| `.../20261020/informe_reconciliacion.md` | `5d7699fa14c2465ba305169ee759680c` | Documento |
| `.../20261020/evidencia.json` | `63f0efdf9daa43b3b766f61006f51892` | Evidencia máquina |

Los cinco `.meta` usan `fileFormatVersion: 2`, GUID de 32 hex y el importador correspondiente (`DefaultImporter` para carpetas, `TextScriptImporter` para los archivos).

---

## 9. Conclusión y handoff

La documentación ya no afirma que Milagros, estaciones o el catálogo de 50 recetas estén completos, ni presenta los totales históricos como estado vigente. Las cuatro fuentes distinguen explícitamente:

- **Implementado:** sistemas presentes en el árbol (incluidos parties, dominio y reloj).
- **Probado:** build Windows + 117/117 EditMode + arranque al menú.
- **No ejecutado:** Play Mode E2E, Android físico, 59 ambientales, rendimiento, guardado adversarial, licencias.
- **Pendiente visual:** UI, cuadra/plaza, torre/memorial y aprobación del propietario.

**Siguiente paso sugerido:** revisión del director sobre este informe y los addenda; si se aprueba, mover `VDC-DOC-001` a `ACEPTADA_TECNICA`. La tarjeta **no** se autoaprobó y el repositorio **no** se declara listo para release.

> **Nota de dirección (2026-10-20, post-reconciliación):** se corrigieron las frases “worktree limpio” a “worktree con evidencia de build/QA sin commitear” en los cuatro addenda; se actualizó `applicationIdentifier` en `KNOWN_ISSUES` y `DIRECCION_PROYECTO_ACTUAL` para reflejar Standalone `com.DefaultCompany.2D-URP` y Android/iOS ausentes; se añadió `KI-2026-10-20-16` (prompt de `01_MainMenu` no visible, P2) y se actualizó la fila de GUID de la matriz con `10.878` `.meta` / 0 duplicados de `VDC-CLEAN-001`. Son ediciones de dirección; no cambian las conclusiones del informe.
