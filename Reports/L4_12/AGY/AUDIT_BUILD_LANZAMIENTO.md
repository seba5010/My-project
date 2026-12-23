# Auditoria de Build de Lanzamiento — "Villa del Chef"

**Alcance:** build de lanzamiento solo escenas `02_Restaurant` + `03_Prologue` (Android + PC Windows/Standalone).  
**Modo:** solo lectura (solo se genera este informe; no se edita código, assets, ProjectSettings ni se ejecuta Unity).  
**Origen de datos:** `ProjectSettings/ProjectSettings.asset` (902 L), `ProjectSettings/EditorBuildSettings.asset`, `ProjectSettings/QualitySettings.asset`, `Packages/manifest.json`, scripts bajo `Assets/_Projet/Scripts/`.

Reglas aplicadas: R27 (uGUI sin placeholders), R28 (controles táctiles ocultos en PC), R29 (Radio Elqui solo, no Spotify/YouTube), R30 (no `EditorApplication.Exit()` en runners), R37 (`05_Vicuna`, `04_ShopInterior`, `02_Restaurant_Plaza` NO en build de lanzamiento).

---

## Resumen ejecutivo

El proyecto compila y tiene identificadores de aplicación consistentes (`com.seba5010.villadelchef`, bundle `1.0.0`, versionCode 1, IL2CPP en Android), pero el build de lanzamiento tiene **bloqueadores de publicación** (targetSdk no definido, escenas de ciudad incluidas que R37 prohíbe, iconos faltantes) y varios hallazgos de medio impacto que deben resolverse antes de generar el APK y el ejecutable de Windows.

---

## Hallazgos (14 de 15 máx.)

### 1. Alta — Escenas de ciudad incluidas en el build aunque R37 las excluye del lanzamiento
`ProjectSettings/EditorBuildSettings.asset` incluye 7 escenas: `00_Boot`, `01_MainMenu`, `02_Restaurant`, `03_Prologue`, **`02_Restaurant_Plaza`**, **`04_ShopInterior`**, **`05_Vicuna`**. Las tres de ciudad violan R37 para el build de lanzamiento (solo `02_Restaurant` + `03_Prologue`).  
**DECISION DEL DUENO:** quitar `02_Restaurant_Plaza`, `04_ShopInterior` y `05_Vicuna` del build de lanzamiento (quedando `00_Boot`, `01_MainMenu`, `02_Restaurant`, `03_Prologue`) y confirmar si Boot/MainMenu se mantienen en este build.

### 2. Alta — `AndroidTargetSdkVersion` no configurado (bloquea Google Play)
`ProjectSettings/ProjectSettings.asset:184` → `AndroidTargetSdkVersion: 0`. Google Play exige targetSdk definido (>= 33 desde 2024); con 0 el build no se puede publicar.  
**DECISION DEL DUENO:** valor a fijar (sugerido 34).

### 3. Alta / DECISION DEL DUENO — Iconos Android no asignados
`ProjectSettings/ProjectSettings.asset:402-439`: todos los slots de icono adaptativo de Android (anchos 432…36, `m_Kind` 0 y 1) tienen `m_Textures: []`. No hay ícono de app asignado.  
**DECISION DEL DUENO:** asignar iconos de Android (adaptativo foreground/background) y definir la firma visual del juego.

### 4. Media / DECISION DEL DUENO — Iconos Standalone/Windows y Splash sin asignar
No se encontró ícono Standalone/Windows asignado en las secciones revisadas de `ProjectSettings/ProjectSettings.asset` (se verificaron iconos Android L402-439 y Splash L750-751).  
`ProjectSettings/ProjectSettings.asset:750-751` → `splashScreenBackgroundSourceLandscape/Portrait: {fileID: 0}` (sin asignar), `blurSplashScreenBackground: 1`.  
**DECISION DEL DUENO:** asignar ícono de Windows y arte de splash screen (nombre del juego, logo).

### 5. Media — `GetTargetGameplayScene()` puede retornar `"05_Vicuna"`, fuera del build de lanzamiento
`Assets/_Projet/Scripts/Save/SaveManager.cs:1169-1173`: `GetTargetGameplayScene()` puede devolver `"05_Vicuna"` si `CityAccessConfig.IsCityAccessible`, si no `"02_Restaurant"`. Dado que R37 excluye `05_Vicuna` del build de lanzamiento, una partida guardada con ciudad accesible intentaría cargar una escena ausente → fallo de carga. Usado también en `Assets/_Projet/Scripts/UI/MainMenuController.cs:273-275` (botón Continuar).

### 6. Media — Arquitectura ARM64 / `targetArchitectures` no confirmada
`ProjectSettings/ProjectSettings.asset:786` → `platformArchitecture: {}` vacío; `scriptingBackend: Android: 1` (IL2CPP) en L788. Google Play requiere ARM64 para Android; no se confirma que el build lo incluya.

### 7. Media — `ForceInternetPermission: 0` pero paquetes de red presentes
`ProjectSettings/ProjectSettings.asset:191` → `ForceInternetPermission: 0`. No hay `AndroidManifest.xml` propio en `Assets/Plugins/Android` (glob vacío; los de `Library/Bee/...` son generados por Unity). Sin embargo, `Packages/manifest.json` incluye `com.unity.purchasing`, `com.unity.unityanalytics` y módulos `com.unity.modules.unitywebrequest*`, y el código usa `Resources.Load` masivo y `UnityWebRequest` (ruta Audius/Openverse/ccMixter).  
**Acción:** verificar si el build usa realmente internet y si el manifiesto generado necesita `INTERNET` para Android (radio, compras, analytics).

### 8. Media / DECISION DEL DUENO — Puente de Spotify presente (R29 prohíbe Spotify/YouTube)
`Assets/_Projet/Scripts/Phone/SpotifyRemoteBridge.cs` existe con código activo para lanzar/controlar la app oficial de Spotify y abrir su web. R29 permite únicamente Radio Elqui (Audius, ccMixter, Openverse, biblioteca local). Referencias bajo `#if VDC_ENABLE_STREAMING_BRIDGES` en `Assets/_Projet/Scripts/Core/Editor/AllInterfacesVerificationTest.cs:198-215` y `Assets/_Projet/Scripts/Core/Editor/RestaurantSceneSetupEditor.cs:418-419`.  
**DECISION DEL DUENO:** eliminar `SpotifyRemoteBridge.cs` o confirmar que nunca se compila ni se activa en el build de lanzamiento.

### 9. Media (pendiente de confirmación total) — R28: controles táctiles ocultos en PC
`Assets/_Projet/Scripts/UI/MobileTouchControlsUI.cs:54-78` oculta los controles bajo `UNITY_STANDALONE*` y `L78` hace `gameObject.SetActive(false)`, pero `L115` y `L223` reactivan `Instance.gameObject`. Hay que confirmar que ningún camino de inicialización deja el joystick visible en Windows.

### 10. Baja — `vSyncCount: 0` en todos los niveles de calidad
`Assets/ProjectSettings/QualitySettings.asset:32, 85, ...` (vSyncCount: 0 en Very Low, Low, Medium, …). El tope de FPS lo controla código (`BootManager.cs:29` → 60; `MainMenuController.cs:144-161` → 30/60). Observación sin impacto de publicación.

### 11. Baja/Media — Uso extensivo de `Resources.Load` (tamaño y carga del build)
`Assets/_Projet/Scripts/Building/BuildManager.cs:1363-1609` (y otros scripts) cargan estaciones, mobiliario y sprites vía `Resources.Load`/`Resources.LoadAll`. Revisar que todo lo referenciado quede incluido en el build y evaluar impacto en tamaño de APK/EXE y tiempos de carga.

### 12. Media — R30: runners de tests invocan `EditorApplication.Exit()` directamente
Varios runners del Editor llaman a `EditorApplication.Exit()` en lugar de delegar al lanzador raíz (solo `PhoneAppsCaptureRunner.cs:847` está documentado como lanzador raíz permitido por R30). Ejemplos: `CustomerOrderBubbleVisualQA.cs:108/120`, `KitchenAnimationReviewQA.cs:38/58`, `RestaurantPlayModeBatch.cs:131`, `GameDataValidatorEditor.cs:304`, `DayNightVisualQARunner.cs:60/328`, `RealE2EKitchenFlowPlayModeRunner.cs:95/107/111`, `RealHundredServicesPlayModeRunner.cs:91/103/107`.  
**DECISION DEL DUENO:** quitar salidas directas de los runners no-raíz y centralizar la terminación en el Master Launcher/CI Dispatcher.

### 13. Baja / DECISION DEL DUENO — Orientación de pantalla por defecto
`ProjectSettings/ProjectSettings.asset:211-213` → `defaultScreenOrientation: 4` (AutoRotation) con `useOSAutorotation: 1`. Para un restaurante con cocina 16x6 puede convendría bloquear Landscape.  
**DECISION DEL DUENO:** definir orientación fija (sugerido Landscape) o mantener AutoRotation.

### 14. Baja — `qualitySettingsNames` vacío y `apiCompatibilityLevel: 6`
`ProjectSettings/ProjectSettings.asset:888` → `qualitySettingsNames: []` (niveles de calidad sin nombres serializados en PlayerSettings) y `L881` → `apiCompatibilityLevel: 6` (.NET Standard 2.0). Revisar consistencia de niveles de calidad y compatibilidad de API para el build de lanzamiento.

---

## No se incluye (por política de seguridad)

No se informa ni se imprime `ps4Passcode` (`ProjectSettings/ProjectSettings.asset:714`) ni ninguna clave, keystore o contraseña del proyecto.

---

## Recomendación de orden de trabajo

1. Quitar escenas de ciudad del build (R37) — Punto 1.
2. Fijar `AndroidTargetSdkVersion` — Punto 2.
3. Asignar iconos Android y Standalone/Windows + splash — Puntos 3 y 4 (DECISION DEL DUENO).
4. Revisar `GetTargetGameplayScene()` vs `05_Vicuna` fuera de build — Punto 5.
5. Confirmar ARM64 y permiso INTERNET — Puntos 6 y 7.
6. Resolver puente Spotify (R29) y runners `EditorApplication.Exit` (R30) — Puntos 8 y 12 (DECISION DEL DUENO).
7. Confirmar ocultado de controles táctiles en PC (R28) — Punto 9.
