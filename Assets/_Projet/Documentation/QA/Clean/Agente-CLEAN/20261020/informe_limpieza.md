# VDC-CLEAN-001 — Informe de clasificación de artefactos, QA durable y assets nuevos

**Tarjeta:** `VDC-CLEAN-001` (P0, backlog maestro) — cubre además el espíritu de `VDC-CLEAN-AUDIT-001-OC`.
**Agente:** subagente OpenCode, solo lectura del producto.
**Fecha:** 2026-10-20 (America/Santiago) / 2026-10-20T03:xxZ.
**Baseline:** rama `main`, HEAD `b4a370d48c33704fe8ed43e35ea6f4b95a80e664` (`2026-10-20 00:17:13 -0300`), `origin/main` al día.
**Alcance escrito:** únicamente `Assets/_Projet/Documentation/QA/Clean/Agente-CLEAN/20261020/` y los `.meta` de soporte de esa carpeta de evidencia.
**Commit/push/borrado:** no ejecutados.

---

## 1. Resultado ejecutivo

1. **La primera captura de `git status` fue limpia (0 entradas).** El worktree no estaba sucio al comenzar esta auditoría: el commit `b4a370d4` ya había incorporado **236 archivos** (`181 A`, `37 M`, `12 D`, `6 R`), incluidos todos los artefactos sospechosos conocidos (`CustomerController_snippet.txt`, `QA/`, `Assets/_Recovery/`, `Assets/Resources/BillingMode.json`, Build Profiles, `02_Restaurant.unity.bak`). Por tanto, la limpieza no consiste en borrar archivos sin seguimiento: requiere un **commit autorizado** que elimine o mueva archivos ya versionados, con historial como red de seguridad.
2. **Durante la auditoría aparecieron cambios concurrentes de otros agentes**, no del producto por nuestra parte: `VDC-BUILD-WIN64-001` (carpeta `Documentation/QA/Build/Windows_20261020/` y entradas en `AI_SESSION_LOG.md`), `VDC-DOC-001` (addenda en `ROADMAP.md`, `PROJECT_ALIGNMENT.md`, `KNOWN_ISSUES.md`, `MATRIZ_TRAZABILIDAD_GRAVITAS.md`) y `VDC-RELEASE-CONFIG-001-OC` (QA en `Documentation/QA/Release/`; además apareció un ajuste documental posterior en `DIRECCION_PROYECTO_ACTUAL.md` sobre `applicationIdentifier`, coherente con ese hallazgo y no realizado por esta auditoría). La captura final de **64 entradas** y el CSV explican cada una.
3. **Temporales dentro de `Assets`:** 10 detectados y clasificados — 1 backup de escena (`.bak`), 1 snippet de código y 8 logs de evidencia QA. No se encontraron `.tmp`, `.orig`, `.rej`, `~$`, `Thumbs.db`, `desktop.ini` ni volcados de crash dentro de `Assets`.
4. **`.meta`/GUID:** 0 GUID duplicados exactos, 0 GUID malformados, 0 `.meta` huérfanos y **0 `.meta` faltantes** sobre 10.878 `.meta` leídos. Los `.meta` de nuestra carpeta de evidencia fueron creados; los agentes concurrentes generaron los suyos antes del cierre.
5. **TestVicuna:** 8 artefactos dentro de `Assets` con ese nombre; **0 duplicados byte a byte**, pero **2 pares con el mismo nombre y contenido distinto** (`TestVicunaQA.cs` y `TestVicunaQA.unity`). Las dos escenas `TestVicunaQA.unity` referencian GUIDs de script inexistentes; no están en Build Settings.
6. **No se borró, movió ni renombró ningún archivo del proyecto. No se hizo `git add`, `commit`, `push`, `checkout`, `restore` ni `clean`. No se lanzó Unity ni un build.**

---

## 2. Método y reproducibilidad

Comandos de Git ejecutados desde la raíz:

```powershell
git status
git status --short --untracked-files=all
git status --porcelain=v1 --ignored=matching --untracked-files=all
git diff --stat
git diff --check
git diff --cached --stat
git show --name-status --format= HEAD
git ls-files
```

Auditoría de `.meta`/GUID y generación del inventario:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass `
  -File "Assets\_Projet\Documentation\QA\Clean\Agente-CLEAN\20261020\audit_repo.ps1"
```

El script `audit_repo.ps1` es de solo lectura sobre el producto y escribe únicamente en esta carpeta. Reglas aplicadas:

- Unity ignora archivos/carpetas ocultas (`.nombre`), terminadas en `~` y llamadas `cvs`; esos casos no exigen `.meta`.
- Un `.meta` es huérfano si su asset esperado (ruta sin `.meta`) no existe.
- Un GUID es duplicado si aparece más de una vez con el mismo valor de 32 hex en la línea `guid:`.
- Los patrones temporales auditados son `.bak`, `.tmp`, `.orig`, `.rej`, `~$*`, `*snippet*`, `*.log`, `Thumbs.db`, `.DS_Store`, `desktop.ini`, `*.stackdump`, `*.pidb`, `*.userprefs`.

**Límites:** la auditoría es estática, no abre Unity ni ejecuta el Asset Database. No verifica referencias GUID de todo el proyecto (solo el clúster TestVicuna); no certifica que un asset se vea bien en pantalla. El worktree cambió durante la corrida por agentes concurrentes; las cifras son un corte y el CSV/JSON final es la fuente exacta.

---

## 3. `git status` explicado

### 3.1. Captura inicial (baseline)

```text
On branch main
Your branch is up to date with 'origin/main'.

nothing to commit, working tree clean
```

`git status --short`, `git diff --stat` y `git diff --check` devolvieron 0 líneas. La transcripción y la nota de no-reproducibilidad están en `git_status_baseline.txt`.

### 3.2. Captura final

La captura final contiene cinco bloques, todos clasificados fila por fila en `inventario_git_status.csv` (columna `origen = git status final`):

| Bloque | Entradas | Propietario / causa | Clasificación | Acción |
|---|---:|---|---|---|
| Documentación modificada | 6 | `VDC-DOC-001` (5 archivos: `AI_SESSION_LOG.md`, `KNOWN_ISSUES.md`, `MATRIZ_TRAZABILIDAD_GRAVITAS.md`, `PROJECT_ALIGNMENT.md`, `ROADMAP.md`) + ajuste posterior de `DIRECCION_PROYECTO_ACTUAL.md` coherente con `VDC-RELEASE-CONFIG-001-OC` | Documentación | Conservar; no es basura |
| QA de build Windows | 13 | `VDC-BUILD-WIN64-001`: informes, JSON, capturas, `Player.log` y `.meta` generados por Unity en `Documentation/QA/Build/Windows_20261020/` | QA durable | Conservar; decidir si `Player.log` se versiona con `-f` |
| Reconciliación documental | 7 | `VDC-DOC-001`: `QA/Docs/Agente-DOC/20261020/` (`evidencia.json`, `informe_reconciliacion.md` y metas) | QA durable | Conservar |
| Auditoría de release | 11 | `VDC-RELEASE-CONFIG-001-OC`: `QA/Release/Agente-RELEASE/20261020/` (informe, JSON, CSV y metas) | QA durable | Conservar |
| Evidencia de esta auditoría | 27 | `VDC-CLEAN-001`: 12 archivos (script, capturas Git, CSV, JSON, informe, propuesta, baseline, generador de metas) + 15 `.meta` | QA durable | Conservar |

**Total: 64 entradas** (6 `M` + 58 `??`).

> **Reproducción:** `git status --short` sin `--untracked-files=all` colapsa las carpetas nuevas y muestra 14 líneas (6 `M` + 8 rutas de carpeta/`.meta`), no 64. El corte de 64 usa `git status --short --untracked-files=all`, igual que `git_status_short.txt` y `verificacion_metas.json` (`git.statusShortLineas`). Son los mismos cinco grupos, sin archivos ocultos.

> Las cifras exactas de la captura final están en `verificacion_metas.json` (`git.statusShortLineas`) y en el CSV. Si otro agente escribe después de este corte, el CSV debe regenerarse antes de aceptar la tarjeta.

**Ninguna entrada del `git status` final es un cambio de código, escena, prefab o ScriptableObject del juego.** Los seis archivos modificados son documentación; el resto son archivos nuevos de QA/evidencia.

### 3.3. Qué contiene realmente el commit `b4a370d4`

| Estado | Archivos | Lectura |
|---|---:|---|
| `A` | 181 | Alta masiva de scripts, escenas de prueba, documentación, QA, assets de Vicuña y archivos de ``_Drop``. |
| `M` | 37 | Ajustes de producto, settings URP, documentación y assets existentes. |
| `D` | 12 | 7 `CharacterSO` movidos a `Resources/Characters`, 4 archivos del paquete de 40 historias movidos a `_IMPORTAR_EN_UNITY` o al producto, 1 bloqueo de Office `~$...docx`. |
| `R` | 6 | Reorganización de `_Drop` y reutilización de dos `.meta` de scripts de staging para nuevos scripts QA. |

Los 7 `CharacterSO` borrados (`amelia`, `bruno`, `elena`, `lucas`, `marina`, `sofia`, `tomas`) existen ahora en `Assets/_Projet/Resources/Characters/` y el runtime los carga por ruta (`Resources.Load<CharacterSO>("Characters/...")`), no por GUID. El borrado es una **mudanza intencional**, no una pérdida, aunque los `.asset` antiguos no tenían `.meta` versionado (deuda previa).

Los 4 archivos borrados de `_Drop/.../IMPORTAR_EN_UNITY/` existen en el producto (`Scripts/Core/Editor/StoryRecipeCatalog40*.cs`, `Scripts/StoryEpisodes/StoryRecipeCatalog40.cs`) o fueron renombrados a `_IMPORTAR_EN_UNITY`. Es reempaquetado intencional.

---

## 4. Artefactos revisados en detalle

### 4.1. `Assets/_Projet/Scripts/Customers/CustomerController_snippet.txt`

- **Tamaño:** 1.529 bytes, 30 líneas; `.meta` presente; versionado en `b4a370d4`.
- **Contenido:** fragmento del bucle de paciencia de `CustomerController` (`PublishOrderEventOnce`, `AdvancePatience`, penalización de reputación).
- **Estado:** **obsoleto**. No coincide exactamente con `CustomerController.cs`: al bloque actual le preceden `dialogue60Shown/dialogue30Shown/dialogue10Shown` y, tras `GameEvents.TriggerCustomerServed`, existe el bloque de `RegularCustomerService` que el snippet no tiene.
- **Clasificación:** temporal accidental / fragmento de código.
- **Acción:** archivar o `git rm` **solo tras autorización**; el historial conserva el contenido. No es código compilado (extensión `.txt`), por lo que no afecta al build.

### 4.2. `QA/` (raíz del repositorio)

- **Contenido:** 6 informes Markdown, 65.969 bytes, del 2026-10-19: `cuaderno_resenas_memoria.md`, `implementacion_servicio_narrativo.md`, `integracion_40_episodios.md`, `integracion_customercontroller.md`, `mecanicas_complementarias.md`, `ui_pizarra_burbuja.md`.
- **Duplicados:** ninguno con ese nombre dentro de `Assets/_Projet/Documentation/`.
- **Clasificación:** **QA durable mal ubicado** (fuera de `Documentation/QA`), no basura.
- **Acción:** conservar; proponer `git mv` a `Assets/_Projet/Documentation/QA/Story40/OpenCode/20261019/` (donde ya vive la evidencia de Story40) o dejar con un `README.md` que explique su ubicación. No borrar.

### 4.3. `Assets/_Recovery/0.unity`

- **Tamaño:** 5.794 bytes; creado/modificado 2026-10-19 22:20; `.meta` presente; versionado.
- **Contenido:** escena de recuperación de Unity con 4 `GameObject` y una `Main Camera`; no tiene referencias desde Build Settings, escenas ni assets.
- **Clasificación:** recuperación / temporal accidental de crash.
- **Acción:** **no borrar todavía**. Mover a un archivo fuera de `Assets` (por ejemplo `_Drop_Archive/clean_20261020/Recovery/`) tras confirmar el propietario que no hay trabajo sin guardar. Riesgo medio: una recuperación puede contener una escena que el usuario quería conservar.

### 4.4. `Assets/Resources/BillingMode.json`

- **Contenido:** `{"androidStore":"GooglePlay"}` (29 bytes); `.meta` presente; versionado.
- **Origen:** archivo de configuración de Unity IAP (Google Play), no un asset de gameplay.
- **Clasificación:** configuración generada por paquete.
- **Acción:** **conservar**. No es temporal ni debe borrarse; si se decide no versionarlo, hacerlo con una tarjeta de release y verificar el comportamiento de IAP.

### 4.5. `Assets/Settings/Build Profiles/`

- **Contenido:** `iOS.asset` (1.668 B), `villa chef .exe.asset` (2.424 B) y sus `.meta`.
- **Validación:** YAML de `UnityEditor.Build.Profile.BuildProfile`; `villa chef .exe` apunta a `m_BuildTarget: 19`, `m_Subtarget: 2` (Standalone Windows 64); `iOS` es perfil iOS. No hay referencias rotas en `ProjectSettings`.
- **Clasificación:** configuración de build de Unity 6, legítima.
- **Acción:** **conservar**. Único punto de higiene: renombrar el perfil `villa chef .exe` a `Windows64` desde la UI de Unity (evita espacios y la extensión `.exe` en el nombre del asset). No es un temporal.

### 4.6. `Assets/_Projet/Scenes/02_Restaurant.unity.bak`

- **Tamaño:** 719.799 bytes; fecha 2026-10-17; `.meta` presente; versionado.
- **Comparación:** la escena actual `02_Restaurant.unity` pesa 730.265 bytes; `git diff --no-index --numstat` reporta 8.370 líneas añadidas y 7.035 eliminadas entre el `.bak` y la escena actual. Es una versión anterior, no una copia idéntica.
- **Clasificación:** backup generado.
- **Acción:** **no borrar sin revisión**. Archivar fuera de `Assets` después de que el propietario confirme que la escena actual es la buena; el `.bak` no está referenciado por Build Settings. Riesgo medio: contiene una versión previa de la escena principal.

### 4.7. Clúster TestVicuna

Archivos del clúster dentro de `Assets`: 8 coinciden con el patrón `TestVicuna`/`VicunaValidation`; la tabla incluye además 3 piezas relacionadas del mismo arnés (`RunVicunaQA.cs`, `SetupVicunaTestScene.cs`, `VicunaTestScene.unity`).

| Archivo | Bytes | GUID | Rol |
|---|---:|---|---|
| `_Projet/TestVicunaQA.cs` | 360 | `2d29406c273c8224980deb2bda1d702e` | MonoBehaviour global; ejecuta el validador en `Awake`. |
| `_Projet/Scripts/Validation/TestVicunaQA.cs` | 482 | `848cfd9d17103a847832f392e31a7e4a` | Misma función, pero en namespace `VillaDelChef.Validation`. |
| `_Projet/Scripts/Validation/TestVicunaQARunner.cs` | 619 | `3b40135651820924a89c0d3fecba2d86` | Runner/editor de la validación. |
| `_Projet/Validation/Editor/TestVicunaCity.cs` | 2.457 | `0382d439fc559594bb1a17b4d9606991` | Validador de ciudad movido a `Editor/` en `71a777cb`. |
| `_Projet/Editor/TestVicunaCitySetup.cs` | 1.462 | `8060a45f2701145458d619809a75b1fc` | Setup de escena de prueba. |
| `_Projet/Editor/RunVicunaQA.cs` | 498 | `b8ba7cfbb75b9864da8f370486d39581` | Menú de ejecución QA. |
| `_Projet/Editor/SetupVicunaTestScene.cs` | 1.447 | `36fc5bc081ce73a419121cadf28cb6b0` | Creador de escena de prueba. |
| `_Projet/Scenes/TestVicunaQA.unity` | 5.160 | `f02533bd32140a34d9219ed55207354d` | Escena de prueba. |
| `_Projet/Scenes/Testing/TestVicunaQA.unity` | 1.867 | `e62d0779094f6c94c8cc027ab6fdb9d8` | Segunda escena con el mismo nombre. |
| `_Projet/Scenes/TestVicunaCity.unity` | 3.486 | `2f7f8f2db64c06646ae8f29e2f832790` | Escena de ciudad de prueba. |
| `_Projet/Scenes/VicunaTestScene.unity` | 4.068 | `d6c630cc898671044bd1110e41096037` | Tercera escena de prueba. |
| `TestVicunaValidation.cs` (raíz) | 375 | — | Script fuera de `Assets`; Unity no lo compila. |
| `RunVicunaValidation.cs` (raíz) | 864 | — | Menú de editor fuera de `Assets`; no compila. |

**Duplicados exactos:** 0. Los hashes SHA-256 de los 8 archivos escaneados (patrón `TestVicuna`/`VicunaValidation`) son todos distintos.

**Duplicados funcionales / mismo nombre:**

- `TestVicunaQA.cs` aparece dos veces (360 vs 482 bytes, GUIDs distintos). Hacen lo mismo con distinto namespace; el de `Scripts/Validation` es el que está dentro del ensamblado de validación.
- `TestVicunaQA.unity` aparece dos veces (5.160 vs 1.867 bytes, GUIDs distintos). La copia de `Scenes/Testing/` es mínima y tiene `m_Script: {fileID: 0}`.
- Las escenas `TestVicunaQA.unity` referencian GUIDs de script **inexistentes**: `64d7b0b5e5e3b4b4ea8f6f3e8e5c5d5e` y `f3f4e4f2d4c1b4b4ea8f6f3e8e5c5d5e` no están en ningún `.meta` del proyecto. Son escenas rotas (scripts perdidos), aunque **no están en `EditorBuildSettings`**.
- `TestVicunaValidation.cs` y `RunVicunaValidation.cs` están en la raíz del repositorio, fuera de `Assets`; no se compilan y son una generación anterior del mismo arnés.

**Clasificación:** QA durable temporal / arnés de validación de Vicuña.
**Acción:** **no borrar automáticamente**. Propuesta: elegir un único arnés (preferentemente `Scripts/Validation/TestVicunaQA.cs` + `TestVicunaCity.cs` en `Editor/`), reparar o archivar las escenas rotas, y mover los dos scripts de raíz a un archivo fuera del proyecto. Requiere revisión del propietario porque las escenas pueden contener trabajo de QA no reproducible.

### 4.8. Borrados y renombres de `_Drop` en HEAD

- 4 borrados: `StoryRecipeCatalog40EditModeTests.cs`, su `.meta`, `StoryRecipeCatalog40Validator.cs` y `StoryRecipeCatalog40.cs`, todos bajo `_Drop/Villa_del_Chef_40_Historias_y_Recetas/IMPORTAR_EN_UNITY/`.
- 6 renombres: el paquete pasó de `IMPORTAR_EN_UNITY` a `_IMPORTAR_EN_UNITY` (4 rutas, incluidos `.meta`) y dos `.meta` de staging se reutilizaron para `CustomerOrderBubbleVisualQA.cs.meta` y `WorkerAutonomyRuntimeQA.cs.meta`.
- **Estado:** los tres `.cs` del catálogo existen en el producto; el renombre del paquete es intencional. La reutilización de `.meta` no genera GUID duplicado (los originales ya no existen en HEAD), pero conviene revisar que ninguna escena antigua apunte a esos GUIDs con la clase equivocada. No hay referencias en escenas/prefabs del producto a los scripts de staging.
- **Clasificación:** borrado intencional / reempaquetado.
- **Acción:** conservar la decisión; documentar en el commit de limpieza. No restaurar.

### 4.9. Otros hallazgos fuera del foco principal

| Ruta | Hallazgo | Clasificación | Acción |
|---|---|---|---|
| `Assets/esenario/` | 3 PNG panorámicos (1.448×1.086 ×2, 2.864×1.086; ~9,7 MB), PPU 100/32, FilterMode Bilinear (1), compresión activada. Carpeta en la raíz de `Assets`, fuera de `_Projet`, e incumple el contrato pixel art (PPU 16, Point, None). | Arte nuevo mal ubicado | **Requiere revisión del propietario**; proponer mover a `_Projet/Art/Environment/Panoramas/` o archivar como referencia. No borrar. |
| `Assets/VicunaQAReport.txt` | Reporte QA generado por `VicuñaCityQAValidator.cs:254` en `Application.dataPath` (raíz de `Assets`). Se regenera al ejecutar el validador. | QA generado en raíz de Assets | No borrar solo: primero mover la salida del generador a `persistentDataPath` o a `Documentation/QA/.../Temp`; luego archivar el archivo actual. |
| `Assets/Resources/` (raíz) | Solo `BillingMode.json`; no es la carpeta `_Projet/Resources`. | Configuración de paquete | Conservar. |
| `Assets/Settings/Build Profiles/` | Perfiles legítimos; nombre con espacios. | Configuración de build | Conservar; renombrar desde Unity. |
| Raíz del repo (`*.log`, `*.cs`, `test_*.png`, `.tmp`, `creado/`, etc.) | Decenas de logs y documentos de sesiones anteriores; la mayoría ya está ignorada por `*.log`. `TestVicunaValidation.cs` y `RunVicunaValidation.cs` no compilan. | Temporal/documentación de sesión | Fuera del alcance de `Assets`; proponer archivo externo. No tocar en esta tarjeta. |

---

## 5. Estado de `.meta` y GUIDs

Cifras del corte (fuente exacta: `verificacion_metas.json`):

| Métrica | Valor |
|---|---:|
| Archivos de contenido en `Assets` | 10.291 |
| Carpetas en `Assets` | 587 |
| `.meta` leídos | 10.878 |
| `.meta` faltantes | 0 al cierre (faltantes transitorios durante la corrida, todos resueltos) |
| `.meta` huérfanos | 0 |
| GUID duplicados exactos | 0 grupos / 0 `.meta` |
| GUID malformados | 0 |

### 5.1. `.meta` faltantes de esta evidencia (corregidos)

Se crearon los `.meta` de:

- `Assets/_Projet/Documentation/QA/Clean/` (carpeta padre, preexistente).
- `Assets/_Projet/Documentation/QA/Clean/Agente-CLEAN/`.
- `Assets/_Projet/Documentation/QA/Clean/Agente-CLEAN/20261020/`.
- `audit_repo.ps1`, `generar_metas_evidencia.ps1`, `git_status_baseline.txt`, `git_status_short.txt`, `git_status_ignored.txt`, `git_diff_stat.txt`, `git_diff_check.txt`, `git_diff_cached_stat.txt`, `inventario_git_status.csv`, `verificacion_metas.json`, `informe_limpieza.md`, `propuesta_limpieza.md`.

Los GUID se generaron nuevos y se verificó que no colisionaran con los 10.850 existentes en ese momento. El detalle está en `verificacion_metas.json` y en el listado de metas creados.

### 5.2. `.meta` faltantes ajenos (lista exacta)

Durante la corrida se observaron faltantes transitorios en `Documentation/QA/Docs/Agente-DOC/20261020/` (carpetas y `evidencia.json`), todos del agente `VDC-DOC-001`. Antes del corte final ese agente/Unity generó los `.meta`; la última pasada de `audit_repo.ps1` devolvió **0 faltantes**. No se creó ningún `.meta` ajeno.

Si se repite la auditoría con otro agente escribiendo en paralelo, la lista puede volver a aparecer de forma transitoria. En ese caso, el propietario del scope debe generarlos, no el agente de limpieza.

### 5.3. Nota sobre `.meta` y archivos ya versionados

El commit `b4a370d4` incorporó 236 archivos con sus `.meta`, pero los 7 `CharacterSO` de `ScriptableObjects/Characters/` se versionaron **sin** `.meta` antes de su mudanza. Eso no deja GUIDs huérfanos hoy (los recursos nuevos tienen meta y se cargan por ruta), pero es una deuda de proceso: todo asset debe entrar con su `.meta` en el mismo commit.

---

## 6. Temporales detectados dentro de `Assets` (10/10 clasificados)

| Ruta | Tipo | Bytes | ¿Versionado? | Acción propuesta |
|---|---|---:|---|---|
| `Assets/_Projet/Scenes/02_Restaurant.unity.bak` | backup `.bak` | 719.799 | Sí | Archivar tras diff y autorización. |
| `Assets/_Projet/Scripts/Customers/CustomerController_snippet.txt` | snippet | 1.529 | Sí | `git rm` tras autorización; es obsoleto. |
| `Assets/_Projet/Documentation/QA/Build/Windows_20261020/Player.log` | log QA | 22.251 | No (`*.log`) | Conservar local; decidir versionado con `-f` o copiar resumen. |
| `Assets/_Projet/Documentation/QA/Integracion/Agente1/20261019/compilacion_editor.log` | log QA | 107 | No (`*.log`) | Igual: evidencia útil pero no durable en Git. |
| `.../compilacion_runtime.log` | log QA | 107 | No | Igual. |
| `.../unity_editmode_full.log` | log QA | 315.239 | No | Igual. |
| `.../PlazaRestaurante/.../ui-isolated-run-unity.log` (2 corridas) | log QA | 168.483 / 158.674 | No | Igual. |
| `.../Story40/OpenCode/20261019/editmode_save.log` | log QA | 431.173 | No | Igual. |
| `.../Story40/OpenCode/20261019/editmode_story40.log` | log QA | 65.827 | No | Igual. |

**No se encontraron** dentro de `Assets`: `.tmp`, `.orig`, `.rej`, bloqueos `~$`, `Thumbs.db`, `desktop.ini`, `*.stackdump`, `*.pidb` ni `*.userprefs`.

**Observación de durabilidad:** `.gitignore` ignora `*.log`. Los logs de QA dentro de `Documentation/QA/` existen solo en este clon; un `git clean -fdx` o un clon nuevo los pierde. No son “basura”, pero tampoco son evidencia durable. Decisión recomendada: conservar los XML/JSON/MD como evidencia primaria y, si se necesita el log, copiarlo a `.txt` o forzar su alta con autorización (`git add -f`), nunca borrarlo sin revisar.

---

## 7. Riesgos y cosas que NO se deben hacer

1. **No ejecutar el plan sin autorización.** Los archivos ya están en `HEAD`; un borrado produce un commit de eliminación. La red de seguridad es el historial, no la papelera.
2. **No borrar `_Recovery/0.unity` a ciegas.** Puede contener una escena recuperada tras un crash; primero confirmar con el propietario.
3. **No borrar `VicunaQAReport.txt` sin corregir el generador.** `VicuñaCityQAValidator.cs` lo recrea en `Assets/` en cada corrida.
4. **No borrar `02_Restaurant.unity.bak` sin comparar.** Es una versión anterior de la escena principal, no una copia idéntica.
5. **No tratar los logs QA como basura.** Son evidencia de pruebas; el problema es que `*.log` los excluye de Git.
6. **No tocar `Assets/esenario/`.** Es arte del propietario, aunque esté mal ubicado y no cumpla el contrato pixel art; requiere decisión visual.
7. **No hacer un commit global.** El worktree contiene trabajo concurrente de `VDC-DOC-001`, `VDC-BUILD-WIN64-001` y `VDC-RELEASE-CONFIG-001-OC`; el commit de limpieza debe ser selectivo y posterior a la revisión de esos agentes.
8. **No reutilizar `.meta` de scripts eliminados** en scripts nuevos (caso de los dos `.meta` de `_Drop` en HEAD). Aunque no hay duplicado actual, un GUID antiguo puede seguir referenciado por una escena y resolver a la clase equivocada.

---

## 8. Cumplimiento de aceptación

| Criterio | Resultado | Evidencia |
|---|---|---|
| `git status` totalmente explicado | **PASS** — baseline 0; captura final agrupada por propietario y fila por fila en CSV | `git_status_baseline.txt`, `git_status_short.txt`, `inventario_git_status.csv` |
| 0 GUID faltantes/duplicados o lista exacta | **PASS** — 0 faltantes, 0 duplicados, 0 malformados, 0 huérfanos al corte final | `verificacion_metas.json` |
| 0 temporales accidentales sin identificar | **PASS** — 10/10 clasificados | §6, `verificacion_metas.json` |
| Ninguna eliminación ejecutada | **PASS** — no se borró/movió/renombró nada | Este informe; no hay comandos destructivos en la sesión |
| Sin commit/push | **PASS** — no se ejecutó `git add`, `commit`, `push`, `checkout`, `restore` ni `clean` | Estado de Git y bitácora de la sesión |

---

## 9. Índice de evidencia

| Archivo | Contenido |
|---|---|
| `audit_repo.ps1` | Script reproducible de auditoría (solo lectura del producto). |
| `generar_metas_evidencia.ps1` | Generador reproducible de los `.meta` de esta carpeta de evidencia. |
| `git_status_baseline.txt` | Transcripción de la captura inicial limpia y nota de concurrencia. |
| `git_status_short.txt` | `git status --short` final. |
| `git_status_ignored.txt` | `git status --ignored=matching` final. |
| `git_diff_stat.txt` | `git diff --stat` final. |
| `git_diff_check.txt` | `git diff --check` final: solo la advertencia LF/CRLF de `AI_SESSION_LOG.md`; sin errores de whitespace. |
| `git_diff_cached_stat.txt` | `git diff --cached --stat` final (vacío). |
| `inventario_git_status.csv` | Inventario fila por fila: ruta, origen, estado, clasificación, acción, riesgo y notas. |
| `verificacion_metas.json` | Conteos, faltantes, huérfanos, GUID duplicados, temporales y clúster TestVicuna. |
| `propuesta_limpieza.md` | Plan reversible por lotes, con comandos propuestos y criterios de reversión. |
| `informe_limpieza.md` | Este informe. |

---

## 10. Verificación de cierre

El **2026-10-20T03:59Z** se reejecutó `audit_repo.ps1` sobre el corte definitivo y se comparó contra la captura guardada. Entre la primera captura y este cierre apareció un ajuste concurrente en `DIRECCION_PROYECTO_ACTUAL.md` (ya incorporado al CSV y a la tabla §3.2):

- `git status --short --untracked-files=all`: **64 entradas**, idénticas al listado de `verificacion_metas.json`.
- `HEAD`: `b4a370d4`; rama `main`; `0/0` frente a `origin/main`.
- `Assets`: 10.291 archivos, 587 carpetas, 10.878 `.meta`; **0 faltantes, 0 huérfanos, 0 GUID duplicados, 0 malformados**.
- Temporales: **10**; clúster TestVicuna: **8** archivos, **0** duplicados exactos; CSV: **343** filas.
- `git diff`: 246 inserciones y 1 borrado en 6 documentos; `git diff --check`: solo las dos advertencias LF/CRLF ya documentadas.
- Sin cambios de código, escenas, prefabs o ScriptableObjects; sin borrados, movimientos, renombrados, stage, commit ni push.

> **Nota post-auditoría (dirección, 2026-10-20):** después del corte 03:59Z se añadieron `KI-2026-10-20-16` y las entradas de `VDC-DOC-001`/`VDC-CLEAN-001` en `AI_SESSION_LOG.md`; `git status` sigue en **64 entradas** y no hay cambios de producto. El `git diff` actual es **262 inserciones / 1 borrado** en 6 documentos. El snapshot de este informe sigue siendo válido para las 64 rutas, los 10.878 `.meta` y los 10 temporales.

**Fin del informe.**
