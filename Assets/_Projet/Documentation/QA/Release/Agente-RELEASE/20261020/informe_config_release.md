# Informe de configuración de release — VDC-RELEASE-CONFIG-001-OC

**Fecha:** 20/10/2026  
**Agente:** OpenCode (subagente de auditoría)  
**Tarjeta:** `VDC-RELEASE-CONFIG-001-OC` (estado de cola: `ENCOLADA`)  
**Modo:** auditoría de solo lectura. No se modificó ningún ajuste, código, escena, asset, paquete ni documento existente.  
**Repositorio:** `D:\escritorio\My project`  
**Rama / commit auditado:** `main` / `b4a370d4`  
**Unity:** `6000.6.2f1` (`770e33f6875c`)  
**Alcance:** configuración de Player/Build, escenas, perfiles, paquetes, warnings del build Windows x64 y riesgos de release. **No** se ejecutaron builds ni se abrió Unity.

> **Veredicto de esta auditoría:** el build Windows x64 actual existe y terminó `Succeeded` con 0 errores, pero es un **Development Build** con backend Mono, sin iconos, con identificadores de plantilla y sin configuración de firma Android. **No se declara release 1.0 listo.** Direction/propietario deben decidir y aprobar las correcciones. Android físico no fue compilado ni probado.

---

## 1. Resumen ejecutivo

| Hecho verificado | Evidencia |
|---|---|
| Build Windows x64 `Succeeded`, 0 errores, 7 warnings, 841.267.346 bytes | `Logs/QA_Build_20261020/Build_Status_Final.json:3-12` |
| `companyName` = `DefaultCompany` (valor de plantilla) | `ProjectSettings/ProjectSettings.asset:15` |
| `productName` = `Villa del Chef` | `ProjectSettings/ProjectSettings.asset:16` |
| `bundleVersion` = `0.1.0`; `AndroidBundleVersionCode` = `1` | `ProjectSettings/ProjectSettings.asset:152,181` |
| ID Standalone = `com.DefaultCompany.2D-URP` (derivado de plantilla) | `ProjectSettings/ProjectSettings.asset:173-174` |
| IDs Android e iOS **no definidos** en el archivo | `ProjectSettings/ProjectSettings.asset:173-174` |
| Sin iconos de aplicación; splash Unity por defecto | `ProjectSettings/ProjectSettings.asset:19-42,302-492` |
| Backend Standalone = Mono (sin override); Android = IL2CPP | `ProjectSettings/ProjectSettings.asset:786-787`; `Player.log:1` |
| API Compatibility = `.NET Standard 2.1` (enum `6`) | `ProjectSettings/ProjectSettings.asset:879` |
| Color space = Linear (enum `1`) | `ProjectSettings/ProjectSettings.asset:49` |
| URP = `Assets/Settings/UniversalRP.asset` por calidad; `m_CustomRenderPipeline` global = `0` | `ProjectSettings/QualitySettings.asset:51`; `ProjectSettings/GraphicsSettings.asset:49,70-71` |
| Input handling = `Both`; asset precargado = `InputSystem_Actions` | `ProjectSettings/ProjectSettings.asset:153-154,881` |
| 4 escenas habilitadas en orden `00_Boot → 01_MainMenu → 02_Restaurant → 03_Prologue` | `ProjectSettings/EditorBuildSettings.asset:7-19` |
| Development Build activo por script | `Assets/_Projet/Editor/BuildWindows.cs:63-70` |
| Build Profiles: 1 Windows (Development + AllowDebugging) y 1 iOS; **sin Android** | `Assets/Settings/Build Profiles/villa chef .exe.asset`; `iOS.asset` |
| `RuntimePipelineConfig` ausente; pipeline deshabilitado en Player | `Build_Status_Final.json:76044-76045,80409-80412` |
| Dependencia no soportada `System.Windows.Forms.dll` incluida | `Build_Status_Final.json:80365-80366,80433-80435` |

**Conclusión:** hay una base técnica compilable para Windows, pero la configuración actual es de **desarrollo/plantilla**, no de **release 1.0**. Las brechas bloqueantes son identidad/IDs, iconos, build de release (no Development, sin PDB, decisión Mono/IL2CPP y stripping) y, para Android, firma, ID, target SDK y prueba en dispositivo. Los 7 warnings están explicados; ninguno es error de compilación, pero `System.Windows.Forms` y el diccionario `metrics` requieren decisión antes de 1.0.

---

## 2. Fuentes y método

Archivos leídos:

- `AGENTS.md`
- `Assets/_Projet/Documentation/BACKLOG_MAESTRO_ACTIVO.md` (tarjetas `VDC-BUILD-002`, `VDC-ANDROID-001`, `VDC-RELEASE-001`; no se ejecutaron)
- `Assets/_Projet/Documentation/COLAS_NVIDIA_OPENCODE_20261019.md` (`VDC-RELEASE-CONFIG-001-OC`)
- `ProjectSettings/ProjectSettings.asset`
- `ProjectSettings/EditorBuildSettings.asset`
- `ProjectSettings/QualitySettings.asset`
- `ProjectSettings/GraphicsSettings.asset`
- `Packages/manifest.json`
- `Packages/packages-lock.json`
- `Assets/_Projet/Editor/BuildWindows.cs`
- `Logs/QA_Build_20261020/Build_Status_Final.json`
- Evidencia complementaria: `Logs/QA_Build_20261020/Player.log`, `Assets/Settings/Build Profiles/*.asset`, `Assets/Settings/UniversalRP.asset`, `Assets/Settings/Renderer2D.asset`, `ProjectSettings/ProjectVersion.txt`

Método: lectura directa de YAML/JSON, contraste con el build report y con el `Player.log`; sin ejecutar Unity, sin compilar, sin modificar `ProjectSettings` ni `Packages`.

**Limitación importante:** el build report enumera **426** archivos en su arreglo `files`, no 390 como indicaba el brief de la tarjeta. La suma de `sizeBytes` de esas 426 entradas coincide exactamente con `totalSizeBytes` (841.267.346) y con el árbol actual de `Builds/Windows/VillaDelChef` (426 archivos). Se usa **426** por ser el valor verificable en el archivo; la diferencia con 390 se registra como observación de trazabilidad, no como bloqueo.

---

## 3. Artefacto Windows x64 auditado

| Campo | Valor exacto | Fuente |
|---|---|---|
| Resultado | `Succeeded` | `Build_Status_Final.json:4` |
| Plataforma | `StandaloneWindows64` | `Build_Status_Final.json:5` |
| Salida | `D:/escritorio/My project/Builds/Windows/VillaDelChef/VillaDelChef.exe` | `Build_Status_Final.json:6` |
| Tamaño total | `841267346` bytes (≈ 802,3 MiB; 841,3 MB) | `Build_Status_Final.json:7` |
| Duración | `102967` ms (≈ 1 min 43 s) | `Build_Status_Final.json:8` |
| Inicio / fin | `2026-10-20T03:14:53Z` / `2026-10-20T03:16:36Z` | `Build_Status_Final.json:9-10` |
| Warnings / errores | `7` / `0` | `Build_Status_Final.json:11-12` |
| Archivos | `426` entradas; 163 `.pdb`, 217 `.dll` | `Build_Status_Final.json` (arreglo `files`); árbol de `Builds/Windows/VillaDelChef` |
| Development Build | **Sí** (`BuildOptions.Development`) | `BuildWindows.cs:69`; perfil Windows `m_Development: 1` |
| Escenas | 4 habilitadas, orden Boot → MainMenu → Restaurant → Prologue | `EditorBuildSettings.asset:7-19`; `BuildWindows.cs:21-27` |
| Runtime observado | Mono; Direct3D 12 en la máquina de QA | `Player.log:1,14,27` |
| PDBs | 163 archivos, 15.246.696 bytes | árbol de build |
| Mayor peso | `resources.assets.resS` 451.172.704 B; `resources.assets` 125.273.164 B; `UnityPlayer.dll` 91.162.536 B; `nvngx_dlss.dll` 54.779.504 B | `Build_Status_Final.json` |

**Lectura:** el artefacto es válido para QA interno en Windows, no para distribución 1.0. Incluye símbolos de depuración, BCL completo de Mono, módulos y DLLs no esenciales (por ejemplo `nvngx_dlss.dll`, `Unity.Microsoft.GDK.Tools.dll`, `Unity.Pipeline.*`, `Unity.Purchasing.*`), y pesa 841 MB.

---

## 4. Configuración actual vs esperada

> Convención: **Actual** = valor literal del archivo o del reporte. **Esperado 1.0** = recomendación de release, no una imposición de esta auditoría. **NO_VERIFICABLE** = no hay evidencia suficiente para afirmar el valor efectivo.

### 4.1. Identidad, versión e identificadores

| Configuración | Actual (valor exacto y ruta) | Esperado para release 1.0 | Riesgo | Recomendación |
|---|---|---|---|---|
| `companyName` | `DefaultCompany` — `ProjectSettings/ProjectSettings.asset:15` | Nombre legal/estudio decidido por dirección | **Bloqueante**. Es valor de plantilla; además forma parte de `persistentDataPath` y de la ruta de PlayerPrefs. Cambiarlo después de publicar mueve/rompe saves existentes. | Definir el nombre definitivo **antes** de RC y congelarlo. Si ya hubiera saves de jugadores, planear migración o conservar la ruta anterior. |
| `productName` | `Villa del Chef` — `:16` | `Villa del Chef` (estable) | Bajo si se mantiene. También forma parte de `persistentDataPath`. | Congelar; no cambiar entre RC y 1.0. |
| `bundleVersion` | `0.1.0` — `:152` | `1.0.0` (o la versión aprobada) | Alto para release: la cadena de versión visible y el instalador dirán `0.1.0`. | Actualizar versión sólo con aprobación de dirección; alinear changelog, instalador y tienda. |
| `buildNumber` Standalone | `0` — `:175-180` | Número de build de CI o fecha | Bajo/medio: no hay trazabilidad de build en metadatos Windows. | Definir esquema de build number si se usa CI. |
| `buildNumber` iPhone | `0` — `:178` | Incremental para TestFlight/App Store | Alto para iOS. | Definir antes de cualquier build iOS. |
| `applicationIdentifier` Standalone | `com.DefaultCompany.2D-URP` — `:173-174` | Reverse-DNS único del estudio, p. ej. `cl.<estudio>.villadelchef` | **Bloqueante**. Es el ID de la plantilla Universal 2D; no identifica al producto y puede colisionar. | Definir ID canónico y aplicarlo en todas las plataformas. |
| `applicationIdentifier` Android | **Ausente** del mapa — `:173-174` | Mismo reverse-DNS único | **Bloqueante Android**. Unity derivará un ID por defecto al compilar; el valor efectivo no está versionado. | Declarar explícitamente el ID Android antes de generar AAB. |
| `applicationIdentifier` iPhone | **Ausente** del mapa — `:173-174` | Mismo reverse-DNS único | **Bloqueante iOS**. | Declarar explícitamente el ID iOS y el Team ID. |
| `overrideDefaultApplicationIdentifier` | `1` — `:180` | `1` si se definen IDs explícitos | Bajo/medio: permite que Unity use derivados si falta una plataforma. | Mantener `1` sólo después de declarar los tres IDs. |
| `AndroidBundleVersionCode` | `1` — `:181` | Entero monótono creciente; p. ej. `10000` para 1.0.0 | **Alto Android**: cada AAB subido a Play necesita un código mayor; `1` sólo sirve para la primera carga. | Definir política de versionCode y automatizarla con la versión. |
| `productGUID` | `e9393016f460fba47b7054dfa26a14ef` — `:7` | Sin cambio | Informativo. | No tocar. |
| `cloudProjectId` / `organizationId` | `57ac97a1-fcec-4e9c-98cb-9bd5d1ca5230` / `seba501090` — `:884,888` | IDs de Unity Cloud, no secretos | Bajo. Vinculan el proyecto a una cuenta/organización. | Confirmar que la cuenta es la correcta para release; no son credenciales. |
| `projectName` / plantilla | `My project`; `com.unity.template.universal-2d@7.0.0` — `:264,887` | Nombre de proyecto del estudio | Bajo (higiene). | Renombrar sólo si no rompe rutas; no es bloqueante. |

### 4.2. Iconos y splash

| Configuración | Actual (valor exacto y ruta) | Esperado para release 1.0 | Riesgo | Recomendación |
|---|---|---|---|---|
| Icono por defecto (Standalone) | `m_BuildTargetIcons: []` — `:302` | Icono `.ico` multi-resolución y arte de marca | **Bloqueante para tienda/distribución**. Sin icono asignado, el ejecutable usa el icono por defecto de Unity. | Crear/asignar icono de aplicación y verificar el `.exe`. |
| Iconos Android | Slots presentes, todos `m_Textures: []` — `:401-492` | Set completo adaptativo (foreground/background, 432→36 px) | **Bloqueante para Play Store**. | Asignar set Android; validar máscara adaptativa. |
| Iconos iOS | Slots presentes, todos `m_Textures: []` — `:304-400` | Set completo iPhone/iPad/App Store (incl. 1024×1024) | **Bloqueante para App Store**. | Asignar set iOS; validar transparencia y tamaño. |
| Banner Android | `m_AndroidBanners` con `banner: {fileID: 0}` — `:291-294` | Banner de tienda si se usa | Medio. | Asignar o eliminar el banner si no se usa. |
| Splash screen | `m_ShowUnitySplashScreen: 1`; `m_ShowUnitySplashLogo: 1`; `m_SplashScreenLogos: []`; fondos `fileID: 0` — `:19-42,749-751` | Splash de marca (si la licencia/edición lo permite) o decisión explícita de mantener Unity | Medio (percepción de producto). | Decidir branding de splash; si se mantiene Unity, documentarlo como decisión. |
| Splash Android | `androidSplashScreen: {fileID: 0}` — `:276` | Splash/branding Android | Medio. | Asignar o documentar ausencia. |

### 4.3. Scripting, arquitecturas y build

| Configuración | Actual (valor exacto y ruta) | Esperado para release 1.0 | Riesgo | Recomendación |
|---|---|---|---|---|
| Scripting backend Standalone | Sin entrada en `scriptingBackend` — `:786-787`; build usa Mono (`Player.log:1`) | Decisión: Mono aceptado o IL2CPP para release | **Alto**: Mono es válido para Windows, pero no es el perfil típico de release endurecido; además el BCL completo infla el build. | Decidir Mono vs IL2CPP con dirección. Si se busca tamaño/seguridad, evaluar IL2CPP + stripping. |
| Scripting backend Android | `Android: 1` = IL2CPP — `:786-787` | IL2CPP | Correcto para Android. | Mantener. |
| API Compatibility | `apiCompatibilityLevel: 6`; sin overrides — `:802,879` | `.NET Standard 2.1` | Bajo. | Mantener; no volver a `.NET Framework` sin auditoría. |
| Arquitectura Windows | `platformArchitecture: {}` — `:785`; el script fuerza `StandaloneWindows64` — `BuildWindows.cs:67` | x64 | Bajo para el artefacto actual. | Mantener x64; documentar que no hay build x86. |
| Arquitectura Android | `AndroidTargetArchitectures: 2` = ARM64 — `:274` | ARM64 (cumple requisito Play de 64 bits) | Medio: excluye ARMv7; no hay APK x86 para emulador. | Mantener ARM64; probar en dispositivo ARM64 real. |
| Managed stripping | `managedStrippingLevel: {}` — `:792` | Nivel explícito para release (p. ej. Minimal/Medium con IL2CPP) | **Alto para tamaño**: sin override; en Mono suele quedar deshabilitado. El build contiene 217 DLL en total (220.976.536 B), incluido el BCL completo. | Definir nivel por plataforma y validar con tests; no aplicar a ciegas sobre reflección/serialización. |
| `allowUnsafeCode` | `0` — `:795` | `0` salvo necesidad justificada | Bajo (bueno). | Mantener. |
| `stripEngineCode` | `1` — `:187` | `1` con IL2CPP | Bajo: sólo tiene efecto real con IL2CPP. | Mantener; verificar con IL2CPP. |
| `useDeterministicCompilation` | `1` — `:796` | `1` | Bajo (bueno). | Mantener. |
| Development Build | `BuildOptions.Development` — `BuildWindows.cs:69`; perfil Windows `m_Development: 1` | **No** para release | **Bloqueante**: el artefacto actual incluye PDBs, logging de desarrollo y AllowDebugging en el perfil. | Crear ruta de build `Release` separada (sin `Development`) y verificar que no se cuelen PDBs. |
| `AllowDebugging` (perfil Windows) | `m_AllowDebugging: 1` — `Build Profiles/villa chef .exe.asset:40` | `0` en release | **Alto**: si Unity aplica el perfil, el player permite depuración. | Poner `0` en el perfil de release o no usar el perfil para el build final. |
| `ConnectProfiler` / DeepProfiling / CodeCoverage | `0` / `0` / `0` — mismo archivo `:37-39` | `0` | Bajo (correcto). | Mantener. |
| PDBs en build | 163 `.pdb` (15.246.696 B) | No distribuir | **Alto**: símbolos y rutas internas en el paquete. | Excluir PDB del artefacto de release. |
| Scripting defines Standalone | `SENTIS_ANALYTICS_ENABLED;APP_UI_EDITOR_ONLY` — `:782-783` | Sólo defines usados y documentados | Bajo/medio: `APP_UI_EDITOR_ONLY` en un player es sospechoso; no se encontró uso en `Assets/**/*.cs`. | Limpiar defines; verificar que ningún paquete los use. |

### 4.4. Render, calidad y APIs gráficas

| Configuración | Actual (valor exacto y ruta) | Esperado para release 1.0 | Riesgo | Recomendación |
|---|---|---|---|---|
| Color space | `m_ActiveColorSpace: 1` = Linear — `:49` | Linear, si el arte fue validado en Linear | Bajo/medio: en pixel art, Linear puede alterar percepción de color si no se revisó. | Confirmar en capturas de build; no cambiar sin QA visual. |
| Graphics APIs | `m_BuildTargetGraphicsAPIs: []` — `:497` | Lista explícita para Windows (D3D11/D3D12) y Android (Vulkan/GLES) | Medio: selección automática; sólo se observó D3D12 en la máquina de QA. | Definir orden de APIs por plataforma y probar fallback D3D11 en GPU antigua. |
| API observada en runtime | Direct3D 12, NVIDIA RTX 3050 Ti — `Player.log:17-27` | Al menos D3D11 y D3D12 probados | Medio: no hay evidencia de D3D11 ni de GPU integrada. | Añadir matriz de GPU al QA de release. |
| URP asset | `Assets/Settings/UniversalRP.asset` (guid `681886c5eb7344803b6206f758bf0b1c`) asignado en los 6 niveles de calidad — `QualitySettings.asset:51,104,157,210,263,316` | Un URP asset canónico, asignado y versionado | Bajo/medio: asignación repetida en 6 niveles; fácil desincronizar. | Consolidar o validar por script que todos los niveles apunten al asset correcto. |
| URP global | `m_CustomRenderPipeline: {fileID: 0}` — `GraphicsSettings.asset:49`; global settings URP guid `93b439a3...` — `:70-71` | URP activo por calidad + global settings | Bajo: el pipeline efectivo viene de QualitySettings, no del global. | Documentar que el global null es intencional. |
| Renderer 2D | `Assets/Settings/Renderer2D.asset` (guid `424799608f7334c24bf367e4bbfa7f9a`) — `UniversalRP.asset:16-18` | Renderer 2D correcto | Bajo. | Mantener. |
| URP settings | HDR `1`; MSAA `1`; RenderScale `1`; shadow distance `50`; main shadow `2048`; additional lights `4`; SRP Batcher `1`; dynamic batching `0`; GPU Resident Drawer `0` — `UniversalRP.asset` | Ajustado a 2D pixel art y gama baja | Medio: HDR + sombras 2048 pueden ser excesivos para móvil/gama baja. | Perfilar; considerar calidad móvil separada. |
| Calidad actual (Editor) | `m_CurrentQuality: 5` = `Ultra` — `QualitySettings.asset:7` | Nivel de release decidido y probado | **Medio/alto**: el build Standalone usa por defecto `Ultra` (`:338`). | Definir calidad por plataforma; probar gama baja/media. |
| Niveles de calidad | 6: Very Low, Low, Medium, High, Very High, Ultra — `QualitySettings.asset:8-326` | Set reducido y probado | Medio: 6 niveles sin evidencia de QA por nivel. | Auditar cada nivel o reducirlos. |
| Calidad por plataforma | Standalone `5`; Android `2`; iPhone `2`; WebGL `3` — `:328-343` | Standalone/Android/iOS decididos | Medio: Android/iPhone usan Medium, no hay prueba en dispositivo. | Validar en hardware real. |
| Resolución Windows | `1920×1080`; `fullscreenMode: 1`; `resizableWindow: 0`; `defaultIsNativeResolution: 1` — `:44-45,88,104,116` | Resolución/ventana decididas | Bajo/medio: fullscreen window sin resize; en monitores no 16:9 puede escalar. | Probar 16:9, 16:10 y 21:9. |
| VSync | Ultra `vSyncCount: 1`; Very Low/Low `0` — `QualitySettings.asset` | Consistente con target FPS 60 | Bajo. | Mantener y verificar en QA. |

### 4.5. Input, assets precargados y paquetes

| Configuración | Actual (valor exacto y ruta) | Esperado para release 1.0 | Riesgo | Recomendación |
|---|---|---|---|---|
| Input handling | `activeInputHandler: 2` = Both — `:881` | Both, mientras exista código legacy | Bajo/medio: se usa `Input.*` legacy en 46 lugares y también Input System; Both es coherente. | Mantener hasta migrar todo; no cambiar a “New only” sin auditoría. |
| Asset precargado | 1: `Assets/Settings/InputSystem_Actions.inputactions` (guid `2bcd2660ca9b64942af0de543d8d7100`) — `:153-154`; `EditorBuildSettings.asset:22` | Sólo assets necesarios | Bajo. | Mantener; revisar si el preload es imprescindible. |
| `com.unity.pipeline` | `0.7.0-exp.1` — `Packages/manifest.json:18`; sin `RuntimePipelineConfig` | Paquete estable y configurado, o retirado | Medio: paquete **experimental**; warning de pipeline deshabilitado en Player. No hay referencias en C#/escenas. | Retirar si no se usa, o crear el asset de configuración y documentar su función. |
| `com.unity.microsoft.gdk` / `.tools` | `1.7.0` / `1.7.0` — `manifest.json:16-17`; `Unity.Microsoft.GDK.Tools.dll` incluido en Player | Sólo si se necesita GDK/Xbox | Medio: paquete de plataforma Microsoft; no hay uso en `Assets`; suma DLLs al build. | Evaluar retiro para release PC/mobile. |
| `com.unity.services.cloud-build` | `2.1.0` — `manifest.json:21` | Sólo si se usa CI de Unity | Bajo/medio. | Confirmar uso; si no, retirar. |
| `com.unity.purchasing` | `5.4.4` — `manifest.json:19`; `Unity.Purchasing.*` incluido | Sólo si hay IAP real | Medio: no hay referencias en C#/escenas; suma DLLs y permisos potenciales. | Retirar si 1.0 es single-player sin IAP. |
| `com.unity.visualscripting` | `1.9.12` — `manifest.json:25`; DLLs incluidas | Sólo si se usa | Bajo/medio: no hay referencias; puede añadir peso. | Evaluar retiro. |
| `com.unity.learn.iet-framework` | `6.0.7` — `manifest.json:15` | Herramienta editorial, no runtime | Bajo: no debería afectar Player, pero conviene separar. | Mantener sólo si se usa en Editor. |
| Dependencias totales | 60 directas en manifest; 82 en lock | Mínimo necesario | Medio: superficie y mantenimiento. | Auditoría de dependencias antes de RC. |

### 4.6. Escenas, Build Profiles y automatización

| Configuración | Actual (valor exacto y ruta) | Esperado para release 1.0 | Riesgo | Recomendación |
|---|---|---|---|---|
| Escenas habilitadas | 4: `00_Boot`, `01_MainMenu`, `02_Restaurant`, `03_Prologue` — `EditorBuildSettings.asset:7-19` | Las 4, con Boot en índice 0 | Bajo (correcto). | Mantener; validar que no se añadan escenas de test. |
| Orden | Boot(0) → MainMenu(1) → Restaurant(2) → Prologue(3) | Boot primero; el resto por nombre | Bajo: `BootManager` carga `01_MainMenu` por nombre; `MainMenuController` carga `03_Prologue` por nombre. | Documentar que el orden no es la única dependencia; los nombres están hardcodeados. |
| Build script | `BuildWindows.cs`: exige las 4 escenas, `StandaloneWindows64`, `BuildOptions.Development`, salida `Builds/Windows/VillaDelChef/VillaDelChef.exe` — `:18-70` | Script de release separado, sin Development | **Alto**: el único entry point versionado produce Development. | Añadir/parametrizar build Release; no reutilizar el mismo método para RC. |
| Build Profiles | Windows: `Assets/Settings/Build Profiles/villa chef .exe.asset` (`m_BuildTarget: 19`, `m_Subtarget: 2`, `m_Development: 1`, `m_AllowDebugging: 1`); iOS: `iOS.asset` (`m_BuildTarget: 9`, `m_Development: 0`, `m_iOSXcodeBuildConfig: 1`) | Perfiles Release por plataforma; Android incluido | **Medio/alto**: el script no referencia Build Profiles; hay dos fuentes de verdad. No hay perfil Android. | Definir un flujo único (script o perfil) y un perfil Release por plataforma. |
| Override de escenas en perfiles | `m_OverrideGlobalSceneList: 0`; `m_Scenes: []` en ambos | Usar lista global | Bajo. | Mantener. |
| `RuntimePipelineConfig` | No existe asset; warning “No RuntimePipelineConfig asset found” | Asset creado o paquete retirado | Medio: pipeline deshabilitado en Player. | Decidir uso; si no se usa, retirar `com.unity.pipeline`. |
| `m_configObjects` | `com.unity.dt.app-ui` guid `1b1c20d82303e4b5781c3ef50ac1449f` — `EditorBuildSettings.asset:21`; paquete no está en manifest/lock y no se encontró el `.meta` | Sólo config objects de paquetes instalados | Bajo: referencia huérfana. | Limpiar la entrada o instalar el paquete si se necesita. |

### 4.7. Android (no probado)

| Configuración | Actual (valor exacto y ruta) | Esperado para release 1.0 / Android físico | Riesgo | Recomendación |
|---|---|---|---|---|
| ID Android | Ausente — `:173-174` | Reverse-DNS único | **Bloqueante Android**. | Declarar antes de compilar. |
| `AndroidBundleVersionCode` | `1` — `:181` | Creciente; ≥ 1 por cada subida | **Alto Android**. | Automatizar con versión. |
| `AndroidMinSdkVersion` | `26` (Android 8.0) — `:182` | Decidido según mercado/dispositivos | Medio: excluye Android 7 y anteriores. | Confirmar cobertura objetivo. |
| `AndroidTargetSdkVersion` | `0` = automático — `:183` | API objetivo exigida por Google Play en la fecha de publicación | **Alto Android / NO_VERIFICABLE**: depende del SDK instalado al compilar. | Fijar target SDK explícito y verificar requisito vigente de Play. |
| Arquitecturas | `2` = ARM64 — `:274` | ARM64 | Correcto para Play 64-bit. | Probar en dispositivo ARM64. |
| Keystore / alias | `AndroidKeystoreName` vacío; `AndroidKeyaliasName` vacío — `:277-278`; `androidUseCustomKeystore: 0` — `:290` | Keystore de release + alias, custodiado fuera del repo | **Bloqueante Android**: sin firma de release no se puede publicar/actualizar. | Crear keystore de release, guardar credenciales en secreto/CI, nunca en Git. |
| Minify release/debug | `0` / `0` — `:296-297` | Decidido (R8/ProGuard) | Medio: más tamaño y menos ofuscación. | Evaluar minify con IL2CPP y pruebas. |
| Manifest / permisos | `useCustomMainManifest: 0` — `:266`; `ForceInternetPermission: 0`; `ForceSDCardPermission: 0` — `:190-191` | Manifest mínimo, sólo permisos necesarios | **NO_VERIFICABLE**: no hay APK/AAB para inspeccionar el manifest fusionado; paquetes pueden añadir permisos. | Generar AAB de preflight e inspeccionar permisos efectivos. |
| Validación AAB | `AndroidValidateAppBundleSize: 1`; `AndroidAppBundleSizeToValidate: 150` MB — `:298-299` | AAB ≤ límite de Play (y ≤ 150 MB configurado) | **Alto Android**: el build Windows pesa 841 MB; no hay evidencia de tamaño Android. | Medir AAB; reducir recursos/compresión si excede. |
| Orientación | `defaultScreenOrientation: 4`; portrait/upside-down `0`; landscape right/left `1` — `:11,61-65` | Landscape si es el diseño aprobado | Medio: Android queda landscape-only; verificar UI/safe area. | Probar 16:9 y 20:9 en dispositivo. |
| `androidRenderOutsideSafeArea` | `1` — `:73` | `1` con `SafeAreaFitter` | Medio: requiere UI safe-area correcta. | Probar notch/isla. |
| `androidPredictiveBackSupport` | `0` — `:86` | Decidido | Bajo. | Evaluar gesto back en Android 13+. |
| `AndroidBuildApkPerCpuArchitecture` | `0` — `:281` | `0` para AAB único | Bajo. | Mantener. |
| `AndroidIsGame` / categoría | `1` / `3` — `:283-285` | Juego | Bajo (correcto). | Mantener. |
| APK/AAB existente | **Ninguno** en el repo | Build Android reproducible + dispositivo | **Bloqueante Android**: no se puede afirmar nada de runtime Android. | Ejecutar `VDC-ANDROID-001`/preflight en tarjeta autorizada. |

### 4.8. iOS (no probado)

| Configuración | Actual (valor exacto y ruta) | Esperado para release 1.0 | Riesgo | Recomendación |
|---|---|---|---|---|
| ID iOS | Ausente — `:173-174` | Reverse-DNS único | **Bloqueante iOS**. | Declarar. |
| `iOSTargetOSVersionString` | `15.0` — `:200` | Decidido según mercado | Medio. | Confirmar cobertura. |
| Team ID / firma | `appleDeveloperTeamID` vacío; `appleEnableAutomaticSigning: 0` — `:251,258` | Team ID + firma configurada | **Bloqueante iOS**. | Configurar signing y perfiles. |
| Iconos iOS | Slots vacíos — `:304-400` | Set completo | **Bloqueante iOS**. | Asignar. |
| Build iOS | No hay build/Xcode project; perfil `iOS.asset` existe pero no hay evidencia de compilación | Build en Mac + dispositivo/TestFlight | **NO_VERIFICABLE**. | No afirmar soporte iOS hasta compilar y probar. |

### 4.9. Secretos y cadena de suministro

| Configuración | Actual (valor exacto y ruta) | Esperado para release 1.0 | Riesgo | Recomendación |
|---|---|---|---|---|
| Keystore / certificados | No se encontraron `.keystore`, `.jks`, `.p12`, `.pfx`, `.pem`, `.key`, `.cer` fuera de `Library/Temp/obj` | Custodia fuera del repo | **Alto (ausencia)**: no hay firma Android/iOS. | Crear y custodiar; no commitear. |
| Secretos en `ProjectSettings` | Sin coincidencias de `Password`, `secret`, `token`, `apiKey` | Sin secretos | Bajo (correcto). | Mantener. |
| `.gitignore` | No contiene patrones para `*.keystore`, `*.jks`, `*.p12`, `*.pfx`, `keystore.properties` | Ignorar material de firma | Medio: si se crea un keystore, podría commitearse por error. | Añadir reglas antes de crear el keystore (fuera de esta auditoría). |
| Servicios Unity | `UnityConnectSettings`: Analytics/Purchasing/Ads deshabilitados; `CrashReporting` deshabilitado — `ProjectSettings/UnityConnectSettings.asset:18-42` | Sin servicios no aprobados | Bajo. | Confirmar decisión de privacidad/telemetría. |
| Evidencia de build | `Builds/` y `Logs/` están en `.gitignore` | Evidencia durable o artefacto publicado | Medio: el reporte y el `.exe` no están versionados. | Publicar hashes/artefacto en almacenamiento de release, no en Git. |
| LFS | No se detectaron archivos LFS; el repo usa Git estándar | Sin LFS | Bajo (cumple AGENTS.md). | Mantener. |

---

## 5. Riesgos de release solicitados

### 5.1. Identificadores por defecto

- `companyName = DefaultCompany` y `applicationIdentifier.Standalone = com.DefaultCompany.2D-URP` son valores de plantilla. No identifican al estudio ni al producto.
- Android e iOS **no tienen ID declarado**. Unity derivará uno al compilar; el valor efectivo no está versionado y podría no ser válido para tienda.
- Cambiar `companyName`/`productName` después de publicar cambia `Application.persistentDataPath` (`...\AppData\LocalLow\<company>\<product>\villadelchef_save.json`) y la ruta de PlayerPrefs. **Definir la identidad antes de RC.**
- En Android/iOS, `Application.persistentDataPath` también depende del identificador de la aplicación; cambiar el bundle ID después de publicar mueve el save. Fijar el ID antes de la primera prueba con jugadores.

### 5.2. Versión

- `bundleVersion = 0.1.0`; `AndroidBundleVersionCode = 1`; `buildNumber` Standalone/iPhone = `0`.
- No hay changelog ni versión de release en el artefacto. `0.1.0` es coherente con prototipo, no con 1.0.
- Para Android, el `versionCode` debe incrementarse en cada subida; `1` sólo permite una.

### 5.3. Iconos y splash

- No hay icono asignado en ninguna plataforma; el `.exe` y las tiendas usarán el icono por defecto de Unity.
- El splash es el de Unity, sin logo propio ni fondos. Es una decisión de marca pendiente, no un error técnico.

### 5.4. Permisos Android

- No hay `AndroidManifest.xml` personalizado (`useCustomMainManifest: 0`), y `ForceInternetPermission`/`ForceSDCardPermission` están en `0`.
- El manifest fusionado real **no es verificable** sin generar un APK/AAB. Paquetes como Purchasing/Services pueden añadir permisos. Hay que inspeccionar el manifest final antes de publicar.

### 5.5. Secretos y claves

- No se encontraron secretos, tokens ni certificados en el repo. Es un punto positivo.
- **No hay keystore Android** ni firma iOS. Sin eso no hay release móvil. Además, `.gitignore` no protege material de firma; añadir reglas antes de crear el keystore.

### 5.6. Dependencias no soportadas

- `System.Windows.Forms.dll` (2.883.072 B) se incluye en `VillaDelChef_Data/Managed` y el build emite: *“assembly is referenced by user code, but is not supported on current platform”*. No se encontró una referencia directa en `Assets/**/*.cs`; el origen exacto es **NO_VERIFICABLE** sin análisis de dependencias. Para Windows Mono el build terminó, pero para Android IL2CPP es un riesgo alto.
- `com.unity.pipeline 0.7.0-exp.1` es experimental y no tiene `RuntimePipelineConfig`; el pipeline queda deshabilitado en Player.
- `com.unity.microsoft.gdk`, `com.unity.services.cloud-build`, `com.unity.purchasing` y `com.unity.visualscripting` no tienen referencias en C#/escenas de `Assets`; son candidatos a retiro para reducir superficie y tamaño. Verificar antes de retirar.

### 5.7. Warnings de código

Los 7 warnings están clasificados en `build_warnings.md`. Ninguno impide el build Windows actual. Los que requieren decisión antes de 1.0 son:

- `UAC1015` del diccionario `metrics`: el campo no se serializa con el backend de Unity y, además, `SaveManager` usa `JsonUtility`, que no serializa `Dictionary`. Puede perderse el detalle de métricas de identidad al guardar/cargar; la identidad se recalcula si `metrics` queda vacío, pero el dato persistido no es completo.
- `System.Windows.Forms`: dependencia no soportada; resolver o aceptar formalmente antes de release/Android.
- `CS0414 _hydrated` (x2): campos asignados y nunca leídos; indican lógica de hidratación incompleta o código muerto.
- `CS0219`, `CS0618`, `RuntimePipelineConfig`: higiene/deuda técnica, no bloqueantes.

---

## 6. Separación de estados

| Dimensión | Windows x64 build actual | Release 1.0 (objetivo) | Android físico |
|---|---|---|---|
| Estado | **Construido y `Succeeded`** | **No listo**; brechas bloqueantes | **No construido ni probado** |
| Artefacto | `Builds/Windows/VillaDelChef/VillaDelChef.exe` (841.267.346 B) | Candidato firmado/versionado, sin PDB | APK/AAB + dispositivo |
| Build type | Development (`BuildOptions.Development`) | Release (sin Development) | Release/preflight |
| Backend | Mono | Mono aceptado o IL2CPP (decisión) | IL2CPP |
| IDs | `com.DefaultCompany.2D-URP` | Reverse-DNS definitivo en todas las plataformas | ID Android definitivo |
| Iconos | Ninguno | Set completo | Set Android |
| Firma | N/A | N/A (PC) | Keystore release + alias |
| QA | Build + `Player.log` en una máquina | QA beta PC + móvil + save migrado | `VDC-ANDROID-001` |
| Evidencia | `Logs/QA_Build_20261020/` | `VDC-RC-001` / `VDC-OWNER-001` | Dispositivo real, hash, touch/pinch/back/safe area |

**No se afirma:** que Android compile, que Android funcione, que iOS compile, que el artefacto actual sea un release candidate, ni que 1.0 esté aprobado.

---

## 7. Bloqueos y orden recomendado

### Bloqueantes de release 1.0 (a decidir/cerrar por dirección)

1. **Identidad**: `companyName` definitivo y IDs reverse-DNS para Standalone, Android e iOS.
2. **Iconos**: sets Windows/Android/iOS y splash decidido.
3. **Build de release**: ruta sin `BuildOptions.Development`, sin PDB, con perfil Release y decisión Mono/IL2CPP + stripping.
4. **Android**: keystore/alias, target SDK explícito, manifest/permisos verificados, AAB dentro de límite y prueba en dispositivo.
5. **Versión**: `1.0.0` (o la aprobada), `versionCode` monótono y changelog.
6. **Evidencia de release**: build desde clon limpio, hash, QA beta PC+móvil, aprobación del propietario.

### Orden recomendado (no ejecutado)

1. Dirección decide nombre legal, IDs, versión y alcance móvil.
2. Arte/UI entrega iconos y splash; se asignan y se revisan en build.
3. Build engineer crea ruta Release (sin Development/PDB), define backend/stripping y valida tamaño.
4. Se resuelve o acepta `System.Windows.Forms`; se corrige UAC1015/`metrics` y los warnings de código.
5. Android: keystore, target SDK, manifest, AAB, dispositivo físico.
6. Se ejecuta `VDC-BUILD-002` desde clon limpio y se publica evidencia/hash.
7. Se ejecuta `VDC-QA-BETA-001`; luego `VDC-RC-001`, `VDC-OWNER-001` y `VDC-RELEASE-001`.

**Estados del backlog:** no se modificaron. `VDC-G1-001`, `VDC-ANDROID-001` y `VDC-RELEASE-001` siguen `BLOQUEADA` según `BACKLOG_MAESTRO_ACTIVO.md`; `VDC-BUILD-002` sigue `POR_TOMAR`. Esta auditoría aporta evidencia, no cierra tarjetas.

---

## 8. Warnings del build (resumen)

| # | Warning | Archivo/línea | Clasificación | ¿Bloquea? |
|---:|---|---|---|---|
| 1 | `Pipeline: No RuntimePipelineConfig asset found...` | `Build_Status_Final.json:76044-76045` | Paquete/config experimental | No para el build actual; decisión de retiro/config |
| 2 | `CS0219` variable `interval` | `MiseEnPlacePlanner.cs(249,34)` | Compilador / código muerto | No |
| 3 | `CS0618` `FindObjectOfType<T>()` obsoleto | `OrderBoardInitializer.cs(24,33)` | Compilador / API obsoleta | No |
| 4 | `CS0414` `ChefSpecialService._hydrated` | `ChefSpecialService.cs(43,22)` | Compilador / campo muerto | No |
| 5 | `CS0414` `RegularCustomerService._hydrated` | `RegularCustomerService.cs(96,22)` | Compilador / campo muerto | No |
| 6 | `UAC1015` diccionario `metrics` sin `[SerializeField]` | `RestaurantIdentityEvaluator.cs(34,42)` | Analyzer de serialización | No para compilar; corregir antes de 1.0 por persistencia |
| 7 | `System.Windows.Forms.dll` no soportado | `Build_Status_Final.json:80365-80366` | Plataforma / dependencia | No para Windows actual; alto riesgo Android/release |

Detalle completo en `build_warnings.md`.

---

## 9. Evidencia y verificaciones

- Configuración: `ProjectSettings/ProjectSettings.asset`, `EditorBuildSettings.asset`, `QualitySettings.asset`, `GraphicsSettings.asset`.
- Paquetes: `Packages/manifest.json`, `Packages/packages-lock.json`.
- Build: `Assets/_Projet/Editor/BuildWindows.cs`.
- Perfiles: `Assets/Settings/Build Profiles/villa chef .exe.asset`, `Assets/Settings/Build Profiles/iOS.asset`.
- Render: `Assets/Settings/UniversalRP.asset`, `Assets/Settings/Renderer2D.asset`.
- Reporte: `Logs/QA_Build_20261020/Build_Status_Final.json`.
- Runtime: `Logs/QA_Build_20261020/Player.log`.
- Artefacto: `Builds/Windows/VillaDelChef/`.

**Comprobación de no modificación:** `git diff -- ProjectSettings Packages` no produjo salida (sin cambios). No se ejecutó Unity ni ningún build. Los únicos archivos nuevos de esta tarea son los de esta carpeta.

**Nota de concurrencia:** durante la auditoría, el worktree ya contenía cambios de otras sesiones/agentes en `AI_SESSION_LOG.md`, `KNOWN_ISSUES.md`, `MATRIZ_TRAZABILIDAD_GRAVITAS.md`, `PROJECT_ALIGNMENT.md` y `ROADMAP.md`, además de carpetas `QA/Build/`, `QA/Clean/` y `QA/Docs/`. Esta tarea **no** los creó ni los modificó; se preservaron intactos y no se revirtieron.

---

## 10. NO_VERIFICABLE (razones)

| Valor | Razón |
|---|---|
| ID efectivo Android/iOS | No están declarados; Unity los deriva al compilar. No hay build Android/iOS. |
| Permisos Android efectivos | No hay APK/AAB ni manifest fusionado. |
| Target SDK Android efectivo | `AndroidTargetSdkVersion: 0` = automático; depende del SDK instalado. |
| Nivel de stripping efectivo | `managedStrippingLevel: {}` sin override; depende del backend y de defaults de Unity. |
| API gráfica en otras máquinas | `m_BuildTargetGraphicsAPIs: []` = automático; sólo se observó D3D12 en la máquina de QA. |
| Icono por defecto exacto | `m_BuildTargetIcons: []`; se infiere icono Unity, no se extrajo del `.exe`. |
| Origen exacto de `System.Windows.Forms` | No hay referencia directa en `Assets/**/*.cs`; el grafo de dependencias del player no se analizó exhaustivamente. |
| Tamaño AAB Android | No hay build Android; el límite configurado es 150 MB. |
| Build iOS / firma | No hay Mac/Xcode ni build; sólo existe el perfil `iOS.asset`. |
| Build desde clon limpio | El build actual se hizo en el worktree; no hay evidencia de clon limpio. |
| Uso de Build Profiles en batchmode | El script no referencia perfiles; no se verificó si Unity aplica el perfil activo al usar `BuildPlayerOptions`. |
| Aceptación de tienda (Play/App Store) | No hay publicación ni revisión; no se afirma cumplimiento. |

---

## 11. Confirmación final

- **Esta tarea no** modificó `ProjectSettings`, `Packages`, código, escenas, assets, `AI_SESSION_LOG.md`, backlog ni otros documentos. Los cambios de otras sesiones detectados en el worktree se preservaron intactos.
- **No** se ejecutaron builds ni Unity.
- **No** se hizo `git add`, `git commit`, `git push`, `git checkout`, `git restore` ni borrado de archivos.
- **No** se usa Git LFS.
- **No** se declara release 1.0 listo; la decisión queda en dirección/propietario.

---

## 12. Nota de revisión de dirección (2026-10-20)

La corrida final auditada fue ejecutada por el comando `build` del Unity Pipeline local con `options: ["Development","DetailedBuildReport"]`, no por `BuildWindows.BuildFromMenu()` ni `BuildFromBatch()`. La conclusión de que el artefacto es **Development** se mantiene; el script versionado también produce Development y sigue siendo la ruta reproducible. El conteo de **426** archivos fue verificado en el árbol y en el reporte; reemplaza el valor 390 del brief original.
