(node:23112) [DEP0190] DeprecationWarning: Passing args to a child process with shell option true can lead to security vulnerabilities, as the arguments are not escaped, only concatenated.
(Use `node --trace-deprecation ...` to show where the warning was created)
[codex] Starting Codex task thread.
[codex] Thread ready (01a295b4-b5a8-71d2-ba27-8fbceb3a09bf).
[codex] Turn started (01a295b4-b90e-78f1-8490-3cdd5b18787d).
[codex] Assistant message captured: Voy a revisar la configuración, los scripts y los recursos sin abrir Unity ni ejecutar una bu...
[codex] Running command: "C:\\WINDOWS\\System32\\WindowsPowerShell\\v1.0\\powershell.exe" -Command "rg -in 'applicatio...
[codex] Command completed: "C:\\WINDOWS\\System32\\WindowsPowerShell\\v1.0\\powershell.exe" -Command "rg -in 'applicatio... (exit 0)
[codex] Running command: "C:\\WINDOWS\\System32\\WindowsPowerShell\\v1.0\\powershell.exe" -Command "rg -n 'scriptingBa...
[codex] Command failed: "C:\\WINDOWS\\System32\\WindowsPowerShell\\v1.0\\powershell.exe" -Command "rg -n 'scriptingBa... (exit 1)
[codex] Running command: "C:\\WINDOWS\\System32\\WindowsPowerShell\\v1.0\\powershell.exe" -Command "Get-Location rg --...
[codex] Command completed: "C:\\WINDOWS\\System32\\WindowsPowerShell\\v1.0\\powershell.exe" -Command "Get-Location rg --... (exit 0)
[codex] Running command: "C:\\WINDOWS\\System32\\WindowsPowerShell\\v1.0\\powershell.exe" -Command '$files=rg --files ...
[codex] Command completed: "C:\\WINDOWS\\System32\\WindowsPowerShell\\v1.0\\powershell.exe" -Command '$files=rg --files ... (exit 0)
[codex] Running command: "C:\\WINDOWS\\System32\\WindowsPowerShell\\v1.0\\powershell.exe" -Command '$s='"'Assets/_Proj...
[codex] Command completed: "C:\\WINDOWS\\System32\\WindowsPowerShell\\v1.0\\powershell.exe" -Command '$s='"'Assets/_Proj... (exit 0)
[codex] Running command: "C:\\WINDOWS\\System32\\WindowsPowerShell\\v1.0\\powershell.exe" -Command "rg -n 'false|true|...
[codex] Command completed: "C:\\WINDOWS\\System32\\WindowsPowerShell\\v1.0\\powershell.exe" -Command "rg -n 'false|true|... (exit 0)
[codex] Assistant message captured: Las siete escenas están habilitadas, incluida Vicuña. Voy a comprobar si el bloqueo también c...
[codex] Running command: "C:\\WINDOWS\\System32\\WindowsPowerShell\\v1.0\\powershell.exe" -Command "rg -n 'mode|Mode|L...
[codex] Command completed: "C:\\WINDOWS\\System32\\WindowsPowerShell\\v1.0\\powershell.exe" -Command "rg -n 'mode|Mode|L... (exit 0)
[codex] Running command: "C:\\WINDOWS\\System32\\WindowsPowerShell\\v1.0\\powershell.exe" -Command "rg -n -i 'override...
[codex] Command failed: "C:\\WINDOWS\\System32\\WindowsPowerShell\\v1.0\\powershell.exe" -Command "rg -n -i 'override... (exit 1)
[codex] Running command: "C:\\WINDOWS\\System32\\WindowsPowerShell\\v1.0\\powershell.exe" -Command "Get-Content Assets...
[codex] Command completed: "C:\\WINDOWS\\System32\\WindowsPowerShell\\v1.0\\powershell.exe" -Command "Get-Content Assets... (exit 0)
[codex] Assistant message captured: # Auditoría Android — Villa del Chef **Fecha:** 20 de diciembre de 2026 **Unity:** 6000.6.2f1...
[codex] Turn completion inferred after the main thread finished and subagent work drained.
# Auditoría Android — Villa del Chef

**Fecha:** 20 de diciembre de 2026  
**Unity:** 6000.6.2f1  
**Estado:** 🟠 Preparación incompleta para lanzamiento.

Realicé la auditoría estática de los 369 scripts fuera de Editor, configuración del proyecto, dependencias, escenas y recursos.

**No ejecuté Unity, builds ni comandos Git. No modifiqué archivos.**

La sesión tiene permisos exclusivamente de lectura, por lo que no pude guardar `Reports/L4_12/AGY/AUDITORIA_ANDROID.md`. Dejo el informe completo a continuación.

## 1. Resumen ejecutivo

| Área | Estado |
|---|---|
| Package name | ✅ Correcto |
| Min SDK | ✅ Configurado |
| Target SDK | 🟡 Automático |
| IL2CPP | ✅ Correcto |
| ARM64 | ✅ Habilitado |
| Orientación horizontal | ✅ Correcta |
| Iconos Android | 🔴 Sin asignar |
| Escenas de lanzamiento | 🔴 Requieren corrección |
| Bloqueo lógico de Vicuña | ✅ Implementado |
| Firma de publicación | 🔴 Sin configurar |
| Android App Bundle | 🔴 Desactivado |
| APIs de archivos | 🟡 Riesgos menores |
| Resources | 🟠 Rutas duplicadas |
| Dependencias | 🟡 Revisar paquetes innecesarios |

## 2. Problemas bloqueantes para publicación

### B01 — Escenas ajenas al lanzamiento habilitadas

**Archivo:** `ProjectSettings/EditorBuildSettings.asset:8-28`

| Escena | Actual | Recomendado |
|---|---|---|
| 00_Boot | Activa | Mantener |
| 01_MainMenu | Activa | Mantener |
| 02_Restaurant | Activa | Mantener |
| 03_Prologue | Activa | Mantener |
| 02_Restaurant_Plaza | Activa | Desactivar |
| 04_ShopInterior | Activa | Desactivar |
| 05_Vicuna | Activa | Desactivar |

El perfil Android hereda esta lista global.

**Referencia:** `Assets/Settings/Build Profiles/Android™.asset:23-24`

El bloqueo lógico de Vicuña está implementado correctamente en los puntos revisados.

- `Scripts/Core/CityAccessConfig.cs:40` — modo predeterminado `Bloqueada`.
- `Scripts/NPC/RestaurantExitDoorTrigger.cs:118` — valida el acceso antes de salir.
- `Scripts/Save/SaveManager.cs:1050-1055` — comprueba el acceso al restaurar partidas antiguas.

No existe el asset de configuración `Resources/Config/CityAccessConfig.asset`, por lo que se utilizan los valores predeterminados del código.

**Riesgo:** distribuir contenido bloqueado, aumentar el tamaño y permitir posibles accesos mediante rutas alternativas.

### B02 — Firma de publicación pendiente

**Archivo:** `ProjectSettings/ProjectSettings.asset:278-279,291`

```yaml
AndroidKeystoreName:
AndroidKeyaliasName:
androidUseCustomKeystore: 0
```

No está configurada una clave personalizada de publicación en el proyecto.

**Recomendación:** configurar la firma de lanzamiento mediante una clave de subida protegida o el sistema externo de firma correspondiente.

Esto no bloquea necesariamente una APK de pruebas.

### B03 — Android App Bundle desactivado

**Archivo:** `Assets/Settings/Build Profiles/Android™.asset:59`

```yaml
m_BuildAppBundle: 0
```

El perfil está preparado para generar APK.

**Recomendación:** habilitar AAB para el lanzamiento previsto en Google Play. Mantener APK para pruebas locales cuando corresponda.

### B04 — Iconos Android sin asignar

**Archivo:** `ProjectSettings/ProjectSettings.asset:303,402-493`

Los 18 espacios de texturas Android aparecen vacíos.

```yaml
m_BuildTargetIcons: []
m_Textures: []
```

**Recomendación:** asignar los iconos oficiales de Villa del Chef, incluyendo las variantes adaptativas y tradicionales.

Es un bloqueo de calidad para lanzamiento comercial, aunque Unity podría compilar utilizando iconos predeterminados.

## 3. Configuración técnica Android

**Archivo:** `ProjectSettings/ProjectSettings.asset`

| Propiedad | Valor | Línea |
|---|---|---:|
| Product Name | Villa del Chef | 16 |
| Package Name | `com.seba5010.villadelchef` | 174 |
| Version | 1.0.0 | 152 |
| Version Code | 1 | 182 |
| Minimum SDK | 26 | 183 |
| Target SDK | 0 — Automático | 184 |
| Arquitecturas | 3 — ARMv7 y ARM64 | 275 |
| Scripting Backend | 1 — IL2CPP | 787-788 |
| Orientación | Autorrotación | 11 |
| Retrato | Desactivado | 61-62 |
| Horizontal | Ambos sentidos | 63-64 |
| Pantalla completa | Activada | 72 |
| Active Input Handling | Both | 883 |

### Recomendaciones

- **Target SDK:** verificar la versión efectiva instalada y los requisitos vigentes de Google Play antes de publicar. El valor automático no permite certificar el nivel final desde el repositorio.
- **ARMv7:** evaluar si se mantiene la compatibilidad de 32 bits.
- **Input Handling:** revisar la convivencia de los dos sistemas de entrada antes de cambiar esta configuración.

Existen referencias a ambos sistemas.

- `Scripts/Input/TouchInputManager.cs:60,98,367` — entrada tradicional.
- `Scripts/Characters/PlayerController.cs:263,310` — nuevo Input System.

## 4. Auditoría de APIs Android

**Alcance:** `Assets/_Projet/Scripts/`, excluyendo carpetas `Editor`.

| Patrón investigado | Resultado |
|---|---|
| `System.Diagnostics.Process` | ✅ Sin coincidencias detectadas |
| Rutas absolutas Windows | ✅ Sin coincidencias detectadas |
| `Application.dataPath` | ✅ Sin usos detectados |
| `Application.streamingAssetsPath` | ✅ Sin usos detectados |
| Diálogos exclusivos de escritorio sin protección | ✅ Sin casos confirmados |
| Escrituras en almacenamiento persistente | ✅ Implementadas |
| Archivos temporales | 🟡 Revisar |
| Apertura de carpetas mediante `file://` | 🟠 Riesgo Android |

### R01 — Apertura de carpetas mediante URL local

**Archivo:** `Assets/_Projet/Scripts/Phone/CustomRadioManager.cs:638-642`

```csharp
Application.OpenURL("file://" + musicDirectoryPath.Replace('\\', '/'));
```

La apertura directa de carpetas locales mediante `file://` puede fallar en Android.

**Recomendación:** restringir esta función a escritorio o utilizar el selector nativo Android. No encontré llamadas directas desde los scripts revisados, aunque podría existir una vinculación desde Unity.

### R02 — Guardado con respaldo temporal

**Archivo:** `Assets/_Projet/Scripts/Save/SaveManager.cs:117-127,956`

El sistema utiliza `Application.persistentDataPath` como ubicación principal y `Path.GetTempPath()` como alternativa.

**Riesgo:** si se activa la alternativa, una partida podría quedar en almacenamiento temporal.

**Recomendación:** registrar explícitamente el fallo de almacenamiento persistente y evitar depender de la carpeta temporal para partidas definitivas.

### R03 — Importación de música

La implementación diferencia Android y Windows mediante directivas de compilación.

**Archivo:** `Assets/_Projet/Scripts/Phone/MusicProviders/LocalMusicImportService.cs:36-47,132`

Existe un selector nativo Android.

**Archivo:** `Assets/_Projet/Plugins/Android/RadioElquiFilePicker.java:21-22,45,67-71`

Se observa almacenamiento dentro del directorio de la aplicación.

**Resultado:** favorable en revisión estática. Queda pendiente comprobar la integración Java y el retorno del selector en dispositivo.

### Usos correctos identificados

| Archivo relativo a `Assets/_Projet/Scripts/` | Línea | Uso |
|---|---:|---|
| `Phone/UnifiedMusicHub.cs` | 118 | Configuración persistente |
| `Phone/UnifiedMusicHub.cs` | 662 | Importaciones |
| `Phone/CustomRadioManager.cs` | 209 | Música local |
| `Phone/CustomRadioManager.cs` | 415 | Caché temporal |
| `Narrative/AlbumService.cs` | 425 | Postales |
| `Save/SaveManager.cs` | 126 | Partidas |

## 5. Tamaño de Resources

Medición física de archivos existentes bajo carpetas `Resources`, excluyendo `.meta`.

| Ubicación | Archivos | Tamaño |
|---|---:|---:|
| `Assets/_Projet/Resources` | 1.740 | 22,55 MiB |
| Respaldo Fachadas V1 | 106 | 648,31 KiB |
| Candidatos Variantes Horarias | 145 | 550,26 KiB |
| Respaldo Plaza V2 | 18 | 370,31 KiB |
| `_Drop` | 1 | 199,23 KiB |
| `VillaDelChef/UIEnhancement` | 19 | 38,99 KiB |
| `Assets/Resources` | 2 | 507 bytes |
| **Total** | **2.031** | **24,32 MiB** |

### Distribución principal

| Categoría | Tamaño aproximado |
|---|---:|
| UI | 8,22 MiB |
| NarrativeV8 | 5,31 MiB |
| Decorations | 3,37 MiB |
| Exterior | 1,31 MiB |
| SFX | 859 KiB |
| Characters | 561 KiB |
| MiracleQuest | 552 KiB |

### R04 — 198 rutas duplicadas en Resources

**Prioridad alta.**

Se detectaron 198 grupos de archivos con la misma ruta relativa dentro de distintas carpetas `Resources`.

Ejemplo comprobado:

- `Assets/_Projet/Resources/Decorations/decor_palmera_patrimonial_vicuna_sunset.png.meta:2`
- `Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/VariantesHorarias/Resources/Decorations/decor_palmera_patrimonial_vicuna_sunset.png.meta:2`

Ambos tienen GUID diferentes.

**Riesgo:** conflictos de carga, contenido redundante y posibles problemas durante el empaquetado.

**Recomendación:** revisar las carpetas de respaldo y candidatos antes de compilar. Conservar íntegros los originales y los assets protegidos por las reglas del proyecto.

La medición corresponde a archivos fuente. No representa el tamaño final de APK, AAB ni la memoria consumida en ejecución.

## 6. Packages/manifest.json

Se comprobó la correspondencia de las versiones directas con `Packages/packages-lock.json`, sin discrepancias detectadas.

### Dependencias principales

| Paquete | Versión | Línea |
|---|---|---:|
| Input System | 1.20.0 | 14 |
| Purchasing | 5.4.4 | 19 |
| URP | 17.6.0 | 20 |
| Timeline | 6.6.0 | 23 |
| uGUI | 2.6.0 | 24 |
| Visual Scripting | 1.9.12 | 25 |
| Android JNI | 1.0.0 | 29 |

### R05 — Dependencias que conviene revisar

**Archivo:** `Packages/manifest.json`

| Línea | Paquete | Motivo |
|---:|---|---|
| 11 | collab-proxy | Herramientas de colaboración |
| 15 | learn.iet-framework | Tutoriales del editor |
| 16 | microsoft.gdk | Plataforma Microsoft |
| 17 | microsoft.gdk.tools | Herramientas Microsoft |
| 18 | pipeline | Versión experimental |
| 21 | services.cloud-build | Servicios de compilación |
| 25 | visualscripting | Verificar utilización |

No se confirmó ninguna incompatibilidad bloqueante únicamente por su presencia. Conviene comprobar sus dependencias antes de retirar paquetes.

## 7. Orden recomendado de corrección

| Prioridad | Acción |
|---|---|
| 🔴 P0 | Ajustar las escenas al lanzamiento exclusivo del restaurante |
| 🔴 P0 | Resolver las rutas duplicadas de Resources |
| 🔴 P0 | Configurar firma de publicación |
| 🔴 P0 | Habilitar AAB para Google Play |
| 🔴 P0 | Asignar iconos oficiales Android |
| 🟠 P1 | Verificar Target SDK efectivo |
| 🟠 P1 | Revisar ambos sistemas de entrada |
| 🟠 P1 | Proteger la apertura de carpetas locales |
| 🟡 P2 | Revisar dependencias innecesarias |
| 🟡 P2 | Reforzar alternativas de guardado temporal |

## 8. Dictamen final

**Villa del Chef tiene una base técnica favorable para Android**, con IL2CPP, ARM64, orientación horizontal, almacenamiento persistente y bloqueo lógico de Vicuña.

Todavía no recomiendo autorizar su publicación comercial. Los puntos principales pendientes son la lista de escenas, las duplicaciones en Resources y la configuración de distribución.

No se confirmó ningún error fatal de compilación mediante la inspección estática. La compilación efectiva, compatibilidad del SDK instalado, rendimiento y funcionamiento en dispositivo permanecen sin verificar por el alcance solicitado.

**Integridad del proyecto:** cero archivos modificados, cero ejecuciones de Unity, cero builds y cero operaciones Git. El informe permanece en esta respuesta debido a la restricción de escritura del entorno.
