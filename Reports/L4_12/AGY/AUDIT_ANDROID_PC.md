# AUDIT_ANDROID_PC — Informe de Auditoría Build Android + PC

**Proyecto:** Villa del Chef  
**Repositorio:** `sebastian123431/villa-del-chef`  
**Ruta del reporte:** `Reports/L4_12/AGY/AUDIT_ANDROID_PC.md`  
**Rol de esta auditoría:** SOLO REPORTE. No se editó ningún archivo del proyecto. No se ejecutó Unity. No se usaron comandos de git.

---

## 1. Resumen Ejecutivo

Esta auditoría revisa la configuración de compilación para las plataformas **Android** y **PC (Standalone)** del proyecto Villa del Chef. Se verificaron `ProjectSettings.asset`, `EditorBuildSettings.asset`, `BuildAndroid.cs`, `BuildWindows.cs`, el archivo de plugin Java `RadioElquiFilePicker.java`, y se buscaron manifiestos Android, plantillas Gradle y declaraciones de permisos en el código fuente.

**Estado general:** El proyecto tiene una configuración de build funcional pero con varios ítems pendientes antes de poder generar un APK firmado listo para Google Play y un ejecutable PC listo para distribución. El punto más crítico es la **ausencia de configuración de firma (keystore/alias vacíos)**, que impide publicar en Google Play.

---

## 2. Información de Versión y Paquete

| Campo | Valor |
|---|---|
| `bundleVersion` | `1.0.0` |
| `AndroidBundleVersionCode` | `1` |
| `applicationIdentifier` (Android) | `com.seba5010.villadelchef` |
| `applicationIdentifier` (Standalone) | `com.seba5010.villadelchef` |

**Observación:** El nombre de paquete y la versión están definidos y consistentes entre Android y PC. El `versionCode` es 1, adecuado para un primer envío a Google Play (deberá incrementarse en cada actualización).

---

## 3. Escenas en Build y Orden

Todas las escenas listadas están **habilitadas** en `EditorBuildSettings.asset`:

| # | Escena | En alcance del lanzamiento v1.0 |
|---|---|---|
| 1 | `00_Boot.unity` | Sí |
| 2 | `01_MainMenu.unity` | Sí |
| 3 | `02_Restaurant.unity` | Sí |
| 4 | `03_Prologue.unity` | Sí |
| 5 | `02_Restaurant_Plaza.unity` | Sí |
| 6 | `04_ShopInterior.unity` | **NO** — excluida del alcance |
| 7 | `05_Vicuna.unity` | **NO** — excluida del alcance |

**Nota:** Las escenas `04_ShopInterior.unity` y `05_Vicuna.unity` aparecen en la lista de build de Unity pero están **excluidas del alcance del lanzamiento v1.0** (Solo Restaurante + Plaza). Esto está alineado con las pruebas `AndroidSoloRestauranteEditModeTests` y `UrbanReleaseScopeEditModeTests`, que verifican que el alcance v1.0 se limita a plaza y restaurante.

**Validadores que exigen escenas de ciudad:** Tanto `BuildAndroid.RequiredScenes` como `BuildWindows.RequiredScenes` incluyen `04_ShopInterior.unity`, que está fuera del alcance del lanzamiento. Esto representa una inconsistencia entre el validador de build y el alcance definido para v1.0.

---

## 4. Configuración Android

### 4.1. PlayerSettings (ProjectSettings.asset)

| Campo | Valor | Nota |
|---|---|---|
| `scriptingBackend` (Android) | `1` → **IL2CPP** | Confirmado en línea 788 de ProjectSettings.asset |
| `AndroidMinSdkVersion` | `26` | Android 8.0+ |
| `AndroidTargetSdkVersion` | `0` | Auto / no definido explícitamente |
| `AndroidTargetArchitectures` | `3` | ARM64 (obligatorio para Google Play) |
| `AndroidKeystoreName` | (vacío) | **No configurado** |
| `AndroidKeyaliasName` | (vacío) | **No configurado** |
| `androidUseCustomKeystore` | `0` | No se usa keystore personalizado |
| `defaultScreenOrientation` | `4` | Landscape |
| `allowedAutorotateToLandscapeRight` | `1` | Permitido |
| `allowedAutorotateToLandscapeLeft` | `1` | Permitido |
| `allowedAutorotateToPortrait` | `0` | No permitido |
| `defaultScreenWidth` | `1920` | — |
| `defaultScreenHeight` | `1080` | — |
| `fullscreenMode` | `1` | Pantalla completa |
| `resizableWindow` | `0` | No redimensionable |
| `ForceInternetPermission` | `0` | No forzado |
| `ForceSDCardPermission` | `0` | No forzado |
| `androidBuildApkPerCpuArchitecture` | `0` | No se genera APK por arquitectura |
| `AndroidValidateAppBundleSize` | `1` | Límite 150 MB |

### 4.2. BuildAndroid.cs (`Assets/_Projet/Editor/BuildAndroid.cs`)

| Campo | Valor |
|---|---|
| `buildAppBundle` | `false` → genera **APK, no AAB** |
| `androidBuildSystem` | `Gradle` |
| Arquitecturas | `ARMv7 | ARM64` |
| minSdk | 26 |
| targetSdk | Auto |
| `RequiredScenes` | Incluye `04_ShopInterior.unity` (fuera de alcance v1.0) |

### 4.3. Plugin Java Android

**Archivo:** `Assets/_Projet/Plugins/Android/RadioElquiFilePicker.java`

Este plugin implementa un seleccionador de archivos de audio para Radio Elqui usando el **Storage Access Framework (SAF)** de Android (`Intent.ACTION_OPEN_DOCUMENT`). Este enfoque **no requiere declaraciones de permiso en el manifiesto** porque el usuario otorga acceso por archivo mediante el selector del sistema. El plugin escribe en `getExternalFilesDir(null)` (directorio específico de la aplicación), que no requiere permisos de almacenamiento en Android 10+ (API 29+).

No se declararon permisos `READ_EXTERNAL_STORAGE` ni `WRITE_EXTERNAL_STORAGE` en el código fuente del proyecto.

---

## 5. Configuración PC / Standalone

### 5.1. BuildWindows.cs (`Assets/_Projet/Editor/BuildWindows.cs`)

| Campo | Valor |
|---|---|
| Executable generado | `VillaDelChef.exe` |
| Build target | `StandaloneWindows64` |
| `RequiredScenes` | Incluye `04_ShopInterior.unity` (fuera de alcance v1.0) |
| Concepto AAB | No aplica (exclusivo de Android) |

### 5.2. PlayerSettings Standalone (ProjectSettings.asset)

| Campo | Valor |
|---|---|
| Resolución por defecto | `1920 x 1080` |
| Modo de pantalla | `fullscreenMode: 1` (pantalla completa) |
| Ventana redimensionable | `resizableWindow: 0` (no) |
| Orientación | Landscape (autorotate solo izquierda/derecha) |

---

## 6. Análisis de Permisos Android

### 6.1. Desde PlayerSettings

- `ForceInternetPermission: 0` → Unity **no agrega** `android.permission.INTERNET` automáticamente.
- `ForceSDCardPermission: 0` → Unity **no agrega** `android.permission.WRITE_EXTERNAL_STORAGE` automáticamente.

### 6.2. Desde código fuente (grep en `Assets/_Projet`)

Búsqueda por `INTERNET|RECORD_AUDIO|WRITE_EXTERNAL_STORAGE|READ_EXTERNAL_STORAGE`: **sin coincidencias** en el código fuente C#.

### 6.3. Desde manifiesto Android

- No existe un `AndroidManifest.xml` custom en `Assets/`.
- No se encontraron plantillas Gradle custom (`gradleTemplate*`).
- Los manifiestos generados bajo `Library\Bee` no son fuente del proyecto y no se consideran.

### 6.4. Conclusión de permisos

**No hay permisos declarados** en el proyecto. El plugin `RadioElquiFilePicker.java` usa SAF (no requiere permisos) y escribe en directorio específico de la app (no requiere permisos en Android 10+).

**Requerimiento de revisión:** Si el juego requiere acceso a internet (por ejemplo, para Radio Elqui streaming, leaderboards, etc.) o acceso a almacenamiento externo, se deben agregar los permisos correspondientes en el `AndroidManifest.xml` o mediante PlayerSettings antes del build de release.

---

## 7. Iconos de Aplicación

### 7.1. Android

El bloque `m_BuildTarget: Android` de `ProjectSettings.asset` define **20 slots de icono** con los siguientes tamaños y tipos:

| Ancho x Alto | Tipo (Kind) | Textura asignada |
|---|---|---|
| 432 x 432 | 2 | `m_Textures: []` (vacío) |
| 324 x 324 | 2 | `m_Textures: []` (vacío) |
| 216 x 216 | 2 | `m_Textures: []` (vacío) |
| 162 x 162 | 2 | `m_Textures: []` (vacío) |
| 108 x 108 | 2 | `m_Textures: []` (vacío) |
| 81 x 81 | 2 | `m_Textures: []` (vacío) |
| 192 x 192 | 1 | `m_Textures: []` (vacío) |
| 144 x 144 | 1 | `m_Textures: []` (vacío) |
| 96 x 96 | 1 | `m_Textures: []` (vacío) |
| 72 x 72 | 1 | `m_Textures: []` (vacío) |
| 48 x 48 | 1 | `m_Textures: []` (vacío) |
| 36 x 36 | 1 | `m_Textures: []` (vacío) |
| 192 x 192 | 0 | `m_Textures: []` (vacío) |
| 144 x 144 | 0 | `m_Textures: []` (vacío) |
| 96 x 96 | 0 | `m_Textures: []` (vacío) |
| 72 x 72 | 0 | `m_Textures: []` (vacío) |
| 48 x 48 | 0 | `m_Textures: []` (vacío) |
| 36 x 36 | 0 | `m_Textures: []` (vacío) |

**Conclusión:** Todos los slots de icono para Android están **vacíos** (no hay textura asignada en ninguno). El build generará un icono por defecto de Unity, lo cual no es aceptable para un release en Google Play.

### 7.2. PC

Los slots de icono para Standalone (líneas ~306-399 de ProjectSettings.asset) también están vacíos (`m_Textures: []`).

---

## 8. Firma de Aplicación (Signing)

| Campo | Valor | Estado |
|---|---|---|
| `AndroidKeystoreName` | (vacío) | **No configurado** |
| `AndroidKeyaliasName` | (vacío) | **No configurado** |
| `androidUseCustomKeystore` | `0` | No se usa keystore custom |

**Crítico:** No hay keystore ni alias configurados. Sin firma, el APK no puede publicarse en Google Play (Google Play requiere APKs firmados con un certificado de release). El dueño del proyecto debe:

1. Generar un keystore de release (`.keystore` o `.jks`).
2. Configurar `AndroidKeystoreName` y `AndroidKeyaliasName` en PlayerSettings.
3. O usar `androidUseCustomKeystore: 1` con rutas personalizadas.

Este es un **ítem que requiere decisión del dueño** (ruta del keystore, contraseñas, alias, política de custodia de claves).

---

## 9. Readiness para Google Play

| Requerimiento | Estado | Notas |
|---|---|---|
| `bundleVersion` / `versionCode` | ✅ | 1.0.0 / 1 |
| `applicationIdentifier` único | ✅ | `com.seba5010.villadelchef` |
| Target SDK definido | ⚠️ | `0` = Auto (Google Play recomienda un nivel explícito reciente) |
| Arquitectura ARM64 | ✅ | `AndroidTargetArchitectures: 3` |
| Firmado con keystore de release | ❌ | Keystore y alias vacíos — **bloqueante** |
| AAB (Android App Bundle) | ❌ | `buildAppBundle = false` → genera APK (Google Play prefiere AAB) |
| Iconos asignados | ❌ | Todos los slots vacíos |
| Permisos declarados | ⚠️ | Ninguno declarado; revisar si se necesitan |
| Tamaño de app <= 150 MB | ✅ | `AndroidValidateAppBundleSize: 1` |
| minSdk >= 26 | ✅ | minSdk 26 |

**Ítems bloqueantes para Google Play:** Firma (keystore/alias), iconos, posible AAB vs APK.

---

## 10. Readiness para Ejecutable PC

| Requerimiento | Estado | Notas |
|---|---|---|
| Executable `VillaDelChef.exe` | ✅ | Configurado en BuildWindows.cs |
| Resolución 1920x1080 | ✅ | defaultScreenWidth/Height |
| Pantalla completa | ✅ | fullscreenMode: 1 |
| Ventana no redimensionable | ✅ | resizableWindow: 0 |
| Icono de aplicación | ❌ | Slots vacíos en PlayerSettings Standalone |

---

## 11. Ítems que Requieren Decisión del Dueño

1. **Firma de Android:** Elegir y configurar keystore, alias, contraseñas. Decidir si usar `androidUseCustomKeystore`.
2. **Formato de build Android:** Decidir si cambiar `buildAppBundle` a `true` para generar AAB (recomendado por Google Play) o mantener APK.
3. **Target SDK:** Definir `AndroidTargetSdkVersion` explícitamente (actualmente `0` = Auto).
4. **Iconos:** Asignar texturas de icono para todos los slots de Android y Standalone.
5. **Permisos Android:** Determinar si se necesitan `INTERNET`, `RECORD_AUDIO`, `WRITE_EXTERNAL_STORAGE`, `READ_EXTERNAL_STORAGE` y agregarlos al manifiesto.
6. **Escenas fuera de alcance:** `BuildAndroid.RequiredScenes` y `BuildWindows.RequiredScenes` incluyen `04_ShopInterior.unity` (excluido de v1.0). Decidir si ajustar los validadores o si la escena pasará al alcance.

---

## 12. Conclusión

La configuración de build de Villa del Chef está operativa para Android (IL2CPP, Gradle, ARM64, minSdk 26) y PC (StandaloneWindows64, 1920x1080, pantalla completa, no redimensionable). Sin embargo, para un release público se requieren: configuración de firma de Android, asignación de iconos, definición explícita del Target SDK, revisión de permisos, y una decisión sobre AAB vs APK. Ningún archivo del proyecto fue modificado durante esta auditoría.

---

**Fin del informe** — SOLO REPORTE. Sin modificaciones al proyecto.