# 00_ESTADO_INICIAL_REPOSITORIO.md

**Fecha de auditoría:** 19/10/2026  
**Auditor:** Director Técnico Senior (OpenCode)  
**Proyecto:** Villa del Chef  
**Repositorio oficial:** https://github.com/seba5010/My-project

---

## 1. Directorio raíz confirmado

- **Ruta física única:** `D:\escritorio\My project`
- **Junction en C:** `C:\Users\seba5\My project` → `D:\escritorio\My project` (reparse point, **mismo directorio físico**, no clon duplicado)
- **Workspace activo para esta auditoría:** `C:\Users\seba5\My project`

---

## 2. Estado Git

| Ítem | Valor |
|------|-------|
| Rama actual | `main` |
| HEAD | `739472496331be6a42044ddc3294b0fa9d6134ae` |
| Commit message | `feat: add 40 stories narrative content, character assets, and recipe catalog validator` |
| Fecha commit | 2026-10-19 03:58:28 -0300 |
| `origin/main` | `739472496331be6a42044ddc3294b0fa9d6134ae` (sincronizado: 0 behind, 0 ahead) |
| Rama `feature/gravitas-full-integration` | 1 commit por delante local (`main` → feature), 0 detrás de origin |
| Stash | Vacío |
| Archivos modificados (staged/unstaged) | 1: `Assets/_Projet/Documentation/DesignProposals/VDC-EXP-006/paquete_narrativo_expansion.md` |
| Archivos sin seguimiento (untracked) | 6 (evidencia Story40 + 2 CharacterSO nuevos: `lucas.asset`, `sofia.asset`) |

**Observación importante:** El commit `73947249` fue realizado y pusheado a `origin/main` **después** de que las bitácoras registraran "commit/push: NO AUTORIZADO / NO REALIZADO" en múltiples entradas (ej. `VDC-INT-QA-001`, `VDC-DIR-20261019-03..07`). El propietario aparentemente autorizó el push posterior a esas entradas. No se considera anomalía, pero se registra la discrepancia documento/realidad.

---

## 3. Procesos Unity activos

| Proceso | PID | Inicio | CPU |
|---------|-----|--------|-----|
| Unity Hub | 2876 | 18/10/2026 18:45:12 | 0.06 |
| Unity Hub | 12764 | 18/10/2026 18:45:13 | 12.14 |
| Unity Hub | 20396 | 18/10/2026 18:45:10 | 338.83 |
| Unity Hub | 23100 | 18/10/2026 18:45:13 | 1.23 |
| Unity Hub | 24920 | 18/10/2026 18:46:39 | 24.55 |
| Unity.Licensing.Client | 22084 | 18/10/2026 18:45:08 | 15.28 |

**No hay `Unity.exe` (Editor) corriendo** al corte de esta auditoría. El turno de Unity está libre.

---

## 4. Versión de Unity y Build Settings

- **Unity:** `6000.6.2f1` (revisión `770e33f6875c`)
- **Escenas en Build Settings (habilitadas y en orden):**
  1. `Assets/_Projet/Scenes/00_Boot.unity`
  2. `Assets/_Projet/Scenes/01_MainMenu.unity`
  3. `Assets/_Projet/Scenes/02_Restaurant.unity`
  4. `Assets/_Projet/Scenes/03_Prologue.unity`
- **Escenas adicionales (no en build, para QA/documentación):**
  - `04_Vicuna_Documentacion.unity`
  - `TestAssets.unity`
  - `TestVicunaQA.unity`
  - `TestVicunaCity.unity`
  - `VicunaTestScene.unity`

---

## 5. Estructura del proyecto (resumen)

| Directorio | Descripción |
|------------|-------------|
| `Assets/_Projet/` | **Raíz de todo el contenido del juego** (código, assets, escenas, SO, docs). Obligatorio por `AGENTS.md`. |
| `Assets/_Drop/` | Zona de intercambio para packs de sprites descargados (no versionado en LFS). |
| `Assets/_Drop_Archive/` | Archivos históricos de `_Drop`. |
| `.gravitas/` | Sesiones de trabajo de agentes (ignorado por `.gitignore`). |
| `.agents/` | Configuración de agentes (ignorado). |
| `Packages/` | 64 paquetes Unity (URP, 2D, Test Framework, Input System, Timeline, Visual Scripting, etc.) |
| `ProjectSettings/` | Configuración del proyecto. |

**Tamaño:**
- Repositorio total: **~14,482 MB** (incluye Library, .gravitas, Temp, _Drop_Archive)
- `Assets/`: **~763 MB**

---

## 6. Paquetes y dependencias destacadas (Packages/manifest.json)

- `com.unity.render-pipelines.universal`: `17.6.0` (URP)
- `com.unity.2d.animation`: `16.0.1`
- `com.unity.2d.psdimporter`: `15.0.1` (PSD)
- `com.unity.2d.spriteshape`: `16.0.0`
- `com.unity.2d.tilemap.extras`: `9.0.1`
- `com.unity.inputsystem`: `1.20.0`
- `com.unity.test-framework`: `1.8.0`
- `com.unity.timeline`: `6.6.0`
- `com.unity.visualscripting`: `1.9.12`
- `com.unity.pipeline`: `0.7.0-exp.1` (experimental)

**Nota:** No hay paquetes de networking/multijugador (Netcode, Photon, etc.) — consistente con objetivo single-player 1.0.

---

## 7. Código C# (resumen cuantitativo)

| Carpeta | Archivos .cs | Líneas aprox. |
|---------|--------------|---------------|
| `Core` | 45 | 18,011 |
| `UI` | 47 | 14,614 |
| `Managers` | 14 | 3,482 |
| `Cooking` | 9 | 2,014 |
| `Urban` | 10 | 2,222 |
| `Building` | 8 | 1,854 |
| `Characters` | 3 | 856 |
| `Workers` | 2 | 971 |
| `Phone` | 6 | 1,139 |
| `NPC` | 3 | 710 |
| `Customers` | 2 | 1,229 |
| `Restaurant` | 4 | 1,060 |
| `ScriptableObjects` | 17 | 1,439 |
| `Save` | 2 | 730 |
| `Input` | 2 | 752 |
| `StoryEpisodes` | 1 | 176 |
| `Crafting` | 1 | 265 |
| `Farming` | 1 | 272 |
| `Economy` | 3 | 226 |
| `Environment` | 1 | 190 |
| `Inventory` | 1 | 136 |
| `Utilities` | 2 | 443 |
| `Preservation` | 2 | 55 |
| `Progression` | 1 | 64 |
| `Interaction` | 1 | 10 |
| `Validation` | 2 | 40 |
| **TOTAL** | **207** | **~54,089** |

---

## 8. ScriptableObjects / Datos en Resources (conteos verificados por directorio)

| Carpeta (Resources) | Assets (.asset) | Prefabs | PNGs |
|---------------------|-----------------|---------|------|
| `Ingredients` | **130** | 0 | 0 |
| `Recipes` | **108** | 0 | 0 |
| `CraftingRecipes` | **48** | 0 | 0 |
| `Furniture` | **71** | 0 | 7 |
| `Stations` | **10** | 0 | 0 |
| `Characters` | **36** | 0 | 1 |
| `Customers` | **7** | 0 | 0 |
| `Vendors` | **8** | 0 | 0 |
| `NPC` | **8** | 0 | 0 |
| `Quests` | **32** | 0 | 0 |
| `Crops` | **12** | 0 | 0 |
| `KitchenTools` | **15** | 0 | 0 |
| `Workers` | **1** | 0 | 0 |
| `Expansions` | **4** | 0 | 0 |
| `DialogueModifiers` | **7** | 0 | 0 |

**Observación:** Los conteos históricos citados en documentos (108 recetas, 130 ingredientes, 33 advertencias) **coinciden con el estado actual** para recetas e ingredientes. Las "33 advertencias" no se han reverificado en esta auditoría (pendiente Fase 2).

---

## 9. Documentación clave presente

### En raíz del proyecto:
- `AGENTS.md` (guía técnica oficial, 24 KB)
- `README.md` (3 KB)
- `Villa_del_Chef_GDD.docx` (128 KB)
- `Villa_del_Chef_GDD_Actualizado.docx` (130 KB)
- `Villa_del_Chef_Documento_Maestro_Diseno_Metodologia_v1.docx` (111 KB)
- `Investigacion_Vicuna_Unificada_2026.docx` (8.7 MB)
- `Investigacion_Ciudad_de_Vicuna.docx` / `*_Actualizada.docx` (125 KB c/u)
- `Character_Narrative_Vitacora.md` (36 KB)
- `AI_SESSION_LOG.md` (527 KB, **249 entradas `###`**, bitácora append-only principal)
- `ROADMAP.md`, `KNOWN_ISSUES.md`, `PROJECT_ALIGNMENT.md`, `TECHNICAL_DECISIONS.md`
- `DIRECCION_PROYECTO_ACTUAL.md` (dirección vigente al 19/10/2026)
- `COORDINACION_ACTUAL.md`, `BACKLOG_MAESTRO_ACTIVO.md`, `TAREAS_INMEDIATAS_20261019.md`
- `CARTERA_HISTORIA_MECANICAS_20261019.md` (30 tarjetas `VDC-ATR-001..030`)
- `ANALISIS_DISTRIBUCION_PEDIDOS_NARRATIVA_PACIENCIA_20261019.md` (16 tarjetas `VDC-ORD-001..016`)
- `DISTRIBUCION_EXPANSION_MECANICAS_2026_20261019.md` (7 brechas `VDC-EXP-001..007`)

### En `Assets/_Projet/Documentation/`:
- `PlanIntegral2026/documentacion/06_BACKLOG_PRIORIZADO.md` (antecedente histórico)
- `QA/` — informes de múltiples agentes (NVIDIA, OpenCode, Codex, Antigravity, Gravitas)
- `DesignProposals/VDC-ORD-006/`, `VDC-EXP-006/`, `VDC-ORD-008/` (propuestas de comandas/expansión)
- `Vicuna2026Complemento/` (arte, mapa, QA patrimonial)
- `TelefonoDeLaVilla/` (auditoría M4-M8)
- `AI_SESSION_LOG_UPDATE.md` (apéndice)

---

## 10. Configuración de Player Settings (clave para release Android)

| Clave | Valor | Riesgo |
|-------|-------|--------|
| `companyName` | `DefaultCompany` | **ALTO** — debe cambiarse antes de release |
| `productName` | `Villa del Chef` | OK |
| `bundleVersion` | `0.1.0` | **MEDIO** — versión 1.0 requiere `1.0.0` |
| `applicationIdentifier` (Android) | *(vacío)* | **CRÍTICO** — obligatorio para Google Play |
| `AndroidBundleVersionCode` | `1` | OK para primera build |
| `AndroidMinSdkVersion` | `26` (Android 8.0) | OK |
| `AndroidTargetSdkVersion` | `0` (no seteado) | **ALTO** — debe ser 34+ |
| `scriptingBackend` (Android) | *(vacío, default Mono)* | **MEDIO** — IL2CPP recomendado |
| `androidTargetArchitectures` | `2` (ARM64) | OK |
| `defaultScreenOrientation` | `4` (Landscape Left) | OK para restaurante |
| `activeInputHandler` | `2` (Input System) | OK |

**Keystore / firma:** No configurada en `ProjectSettings.asset`.

---

## 11. Evidencia de pruebas reciente

### EditMode (Unity Test Runner) — Ejecutado 19/10/2026 02:28 local
- **Archivo:** `Temp/editmode_full_codex_20261019.xml` + `.log`
- **Resultado:** **22/22 PASS** (0 failed, 0 skipped)
- **Duración:** 0.79 s
- **Suites ejecutadas:** Solo 3 clases con atributos `[Test]` reales NUnit:
  - `CustomerOrderBubbleTests` (2 tests)
  - `MerchantNarrativeEditModeTests` (10 tests)
  - `PhoneMusicTests` (2 tests)
  - `PhoneShopTests` (8 tests)
  - `SaveMigrationEditModeTests` (11 tests) — **existente pero NO ejecutado en esta corrida**
  - `StoryRecipeCatalog40EditModeTests` (2 tests)
- **Total de casos `[Test]` en el proyecto:** **177** (repartidos en 12 archivos de test)
- **Cobertura real de la corrida:** **22 / 177 = 12.4%** — las demás clases "test" son validadores manuales vía `[MenuItem]` (ej. `AllInterfacesVerificationTest`, `SocialCastIntegrationTest`, `PrologueIntegrationTest`, `PlayerAndCameraControlsTest`, `AmbientCharacterSystemTest`), no tests NUnit.

### PlayMode / Android
- **No hay evidencia de ejecución PlayMode reciente** en el proyecto principal.
- **No hay APK/AAB compilado** en el repositorio.
- **Dispositivo físico Android:** No conectado / no probado (`NOT_RUN`).

---

## 12. Hallazgos de Fase 0 (protección del proyecto)

| # | Hallazgo | Severidad | Acción |
|---|----------|-----------|--------|
| F0-01 | Junction `C:\Users\seba5\My project` → `D:\escritorio\My project`: **un solo proyecto físico**. No hay clon duplicado. | INFO | Usar `C:\Users\seba5\My project` como ruta canónica. |
| F0-02 | Commit `73947249` pusheado a `origin/main` **después** de entradas de bitácora que decían "NO AUTORIZADO". Propietario autorizó implícitamente. | INFO | Registrar discrepancia; no bloquea. |
| F0-03 | 7 archivos en worktree sin commitear (1 modificado + 6 untracked). Corresponden a lote narrativo Story40 (2 CharacterSO + evidencia). | INFO | No tocar sin autorización. |
| F0-04 | `companyName = DefaultCompany`, `applicationIdentifier` vacío, `targetSdkVersion` no seteado — **bloqueadores para release Android**. | **C1** | Documentar en roadmap G3/G4. |
| F0-05 | Solo 12.4% de tests NUnit ejecutados en la última corrida EditMode. `SaveMigrationEditModeTests` (11 casos) existe pero no corrió. | **C2** | Requerir corrida completa en G0. |
| F0-06 | No hay `Unity.exe` corriendo; turno libre. `.gravitas/` y `.agents/` en `.gitignore` — correcto. | INFO | Proceder con auditoría. |
| F0-07 | Archivos declarados en bitácora (`CrossAgentValidator.cs`, `DependencyReporter.cs`, `LessonsLearnedReporter.cs`, `FinalizationReporter.cs`, `SceneQAValidator.cs`) **no existen** en el filesystem. Entradas `VDC-CODEX-P3-C03..C10` reportan entregas que no se materializaron. | **C1** (evidencia fantasma) | Auditar en Fase 3; marcar como `SIN_EVIDENCIA`. |

---

## 13. Próximos pasos inmediatos (según `DIRECCION_PROYECTO_ACTUAL.md`)

1. **Integrar y revisar lote local actual** (71 cambios en worktree previo, ahora 7) — no ampliar sistemas.
2. **Certificar G1** — recorrido Boot → servicio → cierre → continuar sin arnés sustituto.
3. **Cerrar restaurante y plaza** — helper, grupos, cocina, comercio, construcción, cuadra conviviendo.
4. **Cerrar datos y campaña** — consolidar recetas, eventos, Milagros, narrativa, teléfono.
5. **Android y hardening** — migraciones, rendimiento, pausa, touch, safe area.
6. **Beta y release** — sesiones no asistidas, triage, licencias, privacidad, versión candidata.

---

## 14. Archivos hash de referencia (para detectar cambios durante auditoría)

| Archivo | SHA256 (primeros 16 chars) | Tamaño |
|---------|---------------------------|--------|
| `SaveManager.cs` | `7ADD85DDC5CB2A4B` | 23,700 |
| `SaveData.cs` | `5011003BAD98135E` | 10,027 |
| `GameEvents.cs` | `F198BCC348A4D67C` | 9,643 |
| `VendorController.cs` | `C17900B15F7354E0` | 15,282 |
| `CustomerController.cs` | `052CF07DE312CCAA` | 50,673 |
| `WorkerController.cs` | `100741E2FDF3FDF8` | 30,809 |
| `WorkerProductionPlanner.cs` | `C08D75BA0CE58617` | 19,896 |
| `SaveMigrationEditModeTests.cs` | `E234174DD164632F` | 25,730 |
| `CustomerOrderBubbleTests.cs` | `97D43A037252C20A` | 4,286 |

---

**Fin del entregable 00.**  
Siguiente: **Fase 1 — Lectura de todos los documentos** → `01_MATRIZ_WORD_CODIGO.md`.