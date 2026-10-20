# VDC-CLEAN-001 — Propuesta de limpieza reversible (NO EJECUTADA)

**Estado:** propuesta. Ningún comando de este documento fue ejecutado.
**Base:** `main` @ `b4a370d4`, worktree limpio al inicio; artefactos ya versionados en ese commit.
**Regla:** primero copia/archivo, después eliminación autorizada; nunca al revés. Toda eliminación debe ser recuperable desde Git o desde el archivo local.

---

## 0. Principios

1. **No borrar sin revisión.** Los archivos del propietario (arte, escenas, saves, QA) se conservan hasta autorización expresa.
2. **Archivar antes de eliminar.** Copia a `_Drop_Archive/clean_20261020/` (ignorada por Git) o a una carpeta externa al repositorio, con la misma ruta relativa.
3. **Un lote = un commit.** Cada lote se revisa y se revierte por separado. No mezclar limpieza con trabajo de `VDC-DOC-001`, `VDC-BUILD-WIN64-001`, `VDC-RELEASE-CONFIG-001-OC` ni cambios de producto.
4. **Los `.meta` viajan con su asset.** Si se mueve un asset, se mueve su `.meta` en el mismo commit para preservar el GUID.
5. **No tocar código, escenas, prefabs ni ScriptableObjects** salvo la corrección mínima y separada del generador de `VicunaQAReport.txt` (tarjeta aparte).
6. **No usar Git LFS.** Los assets son ligeros y el proyecto tiene prohibido LFS.

---

## 1. Prerrequisitos (Lote 0 — coordinación)

Antes de mover un solo archivo:

- [ ] Autorización escrita del propietario/dirección para eliminar o mover cada grupo.
- [ ] `VDC-DOC-001`, `VDC-BUILD-WIN64-001` y `VDC-RELEASE-CONFIG-001-OC` terminaron y sus cambios están revisados/commiteados, o se aislaron en una rama.
- [ ] Unity cerrado por el responsable del turno, o al menos sin importación/compilación en curso; nadie más escribe en `Assets` durante el lote.
- [ ] Re-ejecutar `audit_repo.ps1` y confirmar: 0 `.meta` faltantes propios, 0 GUID duplicados, 0 huérfanos.
- [ ] Crear el archivo local `_Drop_Archive/clean_20261020/` (ignorado por `.gitignore`) y verificar que está fuera del Asset Database.
- [ ] Anotar el commit de partida (`b4a370d4`) y el hash de cada archivo antes de moverlo (`Get-FileHash`).

**Criterio de aborto:** si aparece un cambio externo durante el lote, detener y pedir reasignación (protocolo §7). No continuar “porque ya empezamos”.

---

## 2. Lote 1 — QA durable mal ubicado (bajo riesgo, conserva todo)

### 2.1. Mover `QA/` a `Documentation/QA/Story40/OpenCode/20261019/`

**Qué:** los 6 informes de `QA/Story40/OpenCode/20261019/` (65.969 bytes).

**Por qué:** `AGENTS.md` exige que el producto viva en `Assets/_Projet/`; la evidencia QA del proyecto ya está en `Assets/_Projet/Documentation/QA/`. La carpeta raíz `QA/` queda fuera de ese árbol y duplica la convención.

**Propuesta (no ejecutada):**

```powershell
# Verificar que no hay colisiones de nombre
Get-ChildItem "Assets\_Projet\Documentation\QA\Story40\OpenCode\20261019" -File |
  Where-Object Name -in (Get-ChildItem "QA\Story40\OpenCode\20261019" -File).Name

# Mover preservando historial (un solo commit)
git mv "QA/Story40/OpenCode/20261019/cuaderno_resenas_memoria.md" `
       "Assets/_Projet/Documentation/QA/Story40/OpenCode/20261019/"
# ... repetir para los 5 restantes
```

**Reversión:** `git revert <commit>` o `git checkout <commit>^ -- "QA/Story40/..."` y borrar la copia nueva.

**Riesgo:** bajo. No cambia GUIDs (son `.md`, sin dependencias). Verificar que ningún documento enlace la ruta `QA/...`; si hay enlaces, actualizarlos en el mismo commit.

**Alternativa:** dejar `QA/` y añadir un `QA/README.md` que declare que es evidencia histórica. Es aceptable, pero no cumple la convención de carpetas.

### 2.2. Decidir durabilidad de logs QA

**Qué:** 8 `.log` dentro de `Documentation/QA/` (incluido `Build/Windows_20261020/Player.log`), ignorados por `*.log`.

**Opciones, en orden de preferencia:**

1. Conservar los JSON/XML/MD como evidencia primaria y **no** versionar los `.log` (estado actual). Es lo más limpio, pero un clon nuevo no tendrá los logs.
2. Copiar el log a `.txt` (por ejemplo `Player.log.txt`) y versionarlo. Aumenta el repositorio; usar solo para logs pequeños y relevantes.
3. `git add -f` del `.log` con autorización. No recomendado para logs de cientos de KB.

**No hacer:** borrar los logs para “limpiar”. Son evidencia de QA y el `.gitignore` no los vuelve basura.

---

## 3. Lote 2 — Temporales accidentales (requiere autorización)

### 3.1. `CustomerController_snippet.txt`

**Acción:** archivar y `git rm` el `.txt` y su `.meta`.

```powershell
Copy-Item "Assets\_Projet\Scripts\Customers\CustomerController_snippet.txt" `
          "_Drop_Archive\clean_20261020\Assets\_Projet\Scripts\Customers\" -Force
Copy-Item "Assets\_Projet\Scripts\Customers\CustomerController_snippet.txt.meta" `
          "_Drop_Archive\clean_20261020\Assets\_Projet\Scripts\Customers\" -Force
git rm "Assets/_Projet/Scripts/Customers/CustomerController_snippet.txt" `
       "Assets/_Projet/Scripts/Customers/CustomerController_snippet.txt.meta"
```

**Justificación:** es un fragmento obsoleto; el `CustomerController.cs` actual tiene más lógica (diálogos 60/30/10 y `RegularCustomerService`). No compila ni se referencia.

**Riesgo:** bajo. **Reversión:** `git revert` o `git checkout <commit>^ -- <ruta>`.

### 3.2. `02_Restaurant.unity.bak`

**Acción:** comparar, archivar y `git rm` el `.bak` y su `.meta`.

```powershell
# 1) Comparar (solo lectura)
git diff --no-index --stat "Assets/_Projet/Scenes/02_Restaurant.unity.bak" `
                           "Assets/_Projet/Scenes/02_Restaurant.unity"

# 2) Archivar
Copy-Item "Assets\_Projet\Scenes\02_Restaurant.unity.bak" `
          "_Drop_Archive\clean_20261020\Assets\_Projet\Scenes\" -Force
Copy-Item "Assets\_Projet\Scenes\02_Restaurant.unity.bak.meta" `
          "_Drop_Archive\clean_20261020\Assets\_Projet\Scenes\" -Force

# 3) Eliminar del control de versiones (después de autorización)
git rm "Assets/_Projet/Scenes/02_Restaurant.unity.bak" `
       "Assets/_Projet/Scenes/02_Restaurant.unity.bak.meta"
```

**Justificación:** es una versión anterior de la escena principal, no una copia idéntica (8.370/7.035 líneas de diferencia). No está referenciada por Build Settings.

**Riesgo:** medio. **No ejecutar** hasta que el propietario confirme que la escena actual `02_Restaurant.unity` es la versión buena y que no necesita comparar el `.bak` en el editor.

**Reversión:** `git revert` o `git checkout <commit>^ -- "Assets/_Projet/Scenes/02_Restaurant.unity.bak"` + su `.meta`.

### 3.3. `Assets/_Recovery/0.unity`

**Acción:** archivar la carpeta completa y `git rm`; no borrar antes de que el propietario abra la escena.

```powershell
Copy-Item "Assets\_Recovery" "_Drop_Archive\clean_20261020\Assets\" -Recurse -Force
git rm -r "Assets/_Recovery" "Assets/_Recovery.meta"
```

**Justificación:** escena de recuperación de crash (4 `GameObject`, `Main Camera`), sin referencias en Build Settings ni en otras escenas/assets.

**Riesgo:** medio-alto. Una recuperación puede contener trabajo sin guardar. **Requiere revisión del propietario**; si hay duda, conservar.

**Reversión:** `git revert` o `git checkout <commit>^ -- "Assets/_Recovery"`.

### 3.4. Scripts de validación en la raíz del repositorio

**Qué:** `TestVicunaValidation.cs` (375 B) y `RunVicunaValidation.cs` (864 B).

**Acción:** archivar fuera de `Assets` y `git rm`. No están compilados por Unity (están en la raíz, no bajo `Assets`).

**Justificación:** son una generación anterior del arnés; el proyecto ya tiene `Scripts/Validation/TestVicunaQA.cs` y `Validation/Editor/TestVicunaCity.cs`.

**Riesgo:** bajo. **Reversión:** `git revert`.

---

## 4. Lote 3 — Clúster TestVicuna (requiere decisión funcional)

No se propone borrado masivo. El clúster tiene tres problemas distintos:

1. **Dos `TestVicunaQA.cs`** con el mismo nombre y propósito, en namespaces distintos.
2. **Dos `TestVicunaQA.unity`** con el mismo nombre; ambas rotas por GUIDs de script inexistentes.
3. **Cuatro escenas de prueba** (`Scenes/TestVicunaQA`, `Scenes/Testing/TestVicunaQA`, `Scenes/TestVicunaCity`, `Scenes/VicunaTestScene`) y varios editores de setup.

### 4.1. Decisión recomendada

- **Canónico:** `Assets/_Projet/Scripts/Validation/TestVicunaQA.cs` (namespace `VillaDelChef.Validation`) + `Assets/_Projet/Validation/Editor/TestVicunaCity.cs` (validador en `Editor/`, movido en `71a777cb`).
- **Archivar:** `Assets/_Projet/TestVicunaQA.cs` (duplicado global), las dos escenas `TestVicunaQA.unity` rotas, `Scenes/Testing/TestVicunaQA.unity` y `Scenes/VicunaTestScene.unity` si no se usan.
- **Conservar:** `Scripts/Validation/TestVicunaQARunner.cs`, `Editor/RunVicunaQA.cs` y `Editor/SetupVicunaTestScene.cs` solo si el equipo los usa; si no, archivar.
- **Reparar antes de usar:** las escenas referencian `64d7b0b5e5e3b4b4ea8f6f3e8e5c5d5e` y `f3f4e4f2d4c1b4b4ea8f6f3e8e5c5d5e`, que no existen. Hay que reasignar el script correcto (`2d29406c...` o `848cfd9d...`) o retirar el componente.

**No hacer:** borrar `VicuñaCityQAValidator.cs` ni el validador `TestVicunaCity.cs`; son el núcleo de la validación, no duplicados.

### 4.2. Secuencia segura

```powershell
# 1) Inventario y hashes
Get-ChildItem "Assets\_Projet" -Recurse -File |
  Where-Object Name -match 'TestVicuna|VicunaValidation' |
  Get-FileHash -Algorithm SHA256

# 2) Copiar todo el clúster al archivo local
Copy-Item "Assets\_Projet\TestVicunaQA.cs" "_Drop_Archive\clean_20261020\..." -Force
# ... repetir por archivo

# 3) Recién después, git rm de las rutas aprobadas una por una
```

**Riesgo:** medio. Las escenas pueden contener evidencia visual de QA no reproducible; por eso se archivan, no se borran.

---

## 5. Lote 4 — Estructura de assets (requiere al propietario)

### 5.1. `Assets/esenario/` (panorámicas)

**Hallazgo:** 3 PNG de 1.448×1.086 y 2.864×1.086, ~9,7 MB, PPU 100/32, Bilinear y compresión activa. Están en la raíz de `Assets`, fuera de `_Projet`, y no cumplen el contrato pixel art (PPU 16, Point, None).

**Propuesta:** **no borrar**. Elegir una de estas dos:

1. **Mover** a `Assets/_Projet/Art/Environment/Panoramas/` con `git mv` (preserva GUIDs) y usarlas como referencia/arte de fondo, no como sprite de gameplay.
2. **Archivar** fuera de `Assets` si son bocetos descartados.

No reimportar ni cambiar PPU/FilterMode sin autorización visual del propietario: la regla de oro de arte prohíbe modificaciones masivas no solicitadas.

### 5.2. `Assets/VicunaQAReport.txt`

**Hallazgo:** lo genera `VicuñaCityQAValidator.cs:254` en `Application.dataPath` (raíz de `Assets`). Borrarlo solo hace que reaparezca en la próxima corrida.

**Propuesta (tarjeta aparte, cambio de producto):**

```csharp
// Antes
string reportPath = System.IO.Path.Combine(Application.dataPath, "VicunaQAReport.txt");
// Después (ejemplo)
string reportPath = System.IO.Path.Combine(Application.persistentDataPath, "QA", "VicunaQAReport.txt");
```

Luego archivar el `Assets/VicunaQAReport.txt` actual con `git rm`. **No** hacerlo en la misma tarjeta de limpieza: modifica C# y requiere compilación/prueba.

### 5.3. `Assets/Resources/BillingMode.json`

**Acción:** conservar. Es configuración de Unity IAP, no un temporal. Si se decide no versionar, hacerlo en una tarjeta de release con prueba de compra.

### 5.4. `Assets/Settings/Build Profiles/`

**Acción:** conservar ambos perfiles. Renombrar `villa chef .exe` a `Windows64` desde la ventana Build Profiles de Unity (no renombrar el `.asset` a mano, para no romper referencias internas). No es limpieza urgente.

---

## 6. Lote 5 — Higiene de `.gitignore` y `.meta`

### 6.1. Patrones propuestos (después de eliminar, no antes)

```gitignore
# Artefactos de sesión dentro de Assets
/Assets/_Recovery/
/Assets/**/*.bak
/Assets/**/*.bak.meta
/Assets/**/*.tmp
/Assets/**/*snippet*
/Assets/VicunaQAReport.txt
```

**Advertencia:** agregar un patrón a `.gitignore` **no** elimina un archivo ya versionado. Primero se archiva y se `git rm`; después se agrega el patrón. Si se agrega antes, el archivo sigue en `HEAD` y el ignore es engañoso.

No agregar `*.log` de nuevo (ya está). No ignorar `_Drop` ni `Documentation/QA`.

### 6.2. Checklist de `.meta` para el commit de limpieza

- [ ] Todo asset nuevo/movido tiene su `.meta` en el mismo commit.
- [ ] `audit_repo.ps1` reporta 0 `.meta` faltantes en `Assets` (excluyendo carpetas de otros agentes en curso).
- [ ] 0 GUID duplicados.
- [ ] 0 `.meta` huérfanos.
- [ ] Unity refresh sin errores de importación.
- [ ] Las escenas movidas conservan su GUID (verificar en el `.meta`, no en el nombre).

---

## 7. Orden de ejecución recomendado y reversibilidad

| Lote | Acción | Riesgo | Reversión | Autorización |
|---|---|---|---|---|
| 0 | Coordinar, archivar, re-auditar | — | N/A | Dirección |
| 1 | Mover `QA/` a `Documentation/QA/Story40/...` | Bajo | `git revert` | Propietario/dirección |
| 1 | Decidir logs QA | Bajo | N/A | Dirección |
| 2 | `git rm` snippet | Bajo | `git revert` | Propietario |
| 2 | `git rm` `.bak` | Medio | `git revert` | Propietario + diff |
| 2 | `git rm` `_Recovery` | Medio-alto | `git revert` / archivo local | Propietario |
| 2 | `git rm` scripts raíz | Bajo | `git revert` | Propietario |
| 3 | Archivar/consolidar TestVicuna | Medio | `git revert` + archivo | Propietario/QA |
| 4 | Mover `esenario` | Medio | `git mv` inverso / `git revert` | Propietario (arte) |
| 4 | Corregir generador `VicunaQAReport` | Medio | `git revert` + test | Tarjeta C# aparte |
| 5 | `.gitignore` + metas | Bajo | `git revert` | Dirección |

**Nunca en el mismo commit:** limpieza + cambios de gameplay + documents de otros agentes.

---

## 8. Lista explícita de “no tocar”

- `Assets/_Projet/Scripts/**` (salvo la corrección separada del generador de reporte).
- `Assets/_Projet/Scenes/00_Boot.unity`, `01_MainMenu.unity`, `02_Restaurant.unity`, `03_Prologue.unity` y sus `.meta`.
- `Assets/_Projet/Resources/**` (ScriptableObjects y datos de gameplay).
- `Assets/_Projet/Art/**` (incluido `Assets/esenario/` hasta decisión del propietario).
- `Assets/_Projet/Prefabs/**`, `Assets/_Projet/Audio/**`.
- `ProjectSettings/**`, `Packages/**`, `UserSettings/**`.
- `Assets/_Projet/Documentation/AI_SESSION_LOG.md`, backlog, `COORDINACION_ACTUAL.md`, `PROTOCOLO_DIRECCION_BITACORA.md`.
- `Builds/**` (ya ignorado; no tocar).
- `Assets/_Drop/**` (zona de intercambio; no promover assets sin revisión).
- Cualquier archivo de otro agente mientras su tarjeta esté activa.

---

## 9. Verificación posterior al commit de limpieza

```powershell
git status --short
powershell -NoProfile -ExecutionPolicy Bypass `
  -File "Assets\_Projet\Documentation\QA\Clean\Agente-CLEAN\20261020\audit_repo.ps1"
```

Criterios:

- `git status` sin entradas inesperadas.
- `metaFaltantes = 0`, `metaHuerfanos = 0`, `guidsDuplicadosGrupos = 0`.
- `temporales` solo con logs QA justificados.
- `git diff --check` sin errores de whitespace en los archivos del lote.
- Unity importa sin errores; las escenas principales siguen en Build Settings.
- El commit se revierte con `git revert <hash>` sin conflictos.

---

## 10. Resumen de la propuesta

**Conservar:** todo el producto, `BillingMode.json`, Build Profiles, `_Projet/Resources`, `_Projet/Art`, `VicuñaCityQAValidator`, los XML/JSON/MD de QA y los logs mientras se decida su versionado.

**Mover a archivo/estructura:** `QA/` a `Documentation/QA/Story40/OpenCode/20261019/`; `esenario/` a `_Projet/Art/Environment/Panoramas/` (o archivo externo); logs QA según decisión.

**Archivar y eliminar solo tras autorización:** snippet, `.bak`, `_Recovery`, scripts de validación de raíz y el clúster TestVicuna redundante.

**No tocar:** escenas principales, código de gameplay, ScriptableObjects, `ProjectSettings`, `Packages`, backlog y bitácora.

**Estado de esta tarjeta:** propuesta entregada; **cero eliminaciones ejecutadas**.
