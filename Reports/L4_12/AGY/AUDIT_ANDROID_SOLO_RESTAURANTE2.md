# AUDITORÍA ANDROID SOLO RESTAURANTE 2 — Cargas de escena 03/04/05 y APIs de Android

**Proyecto:** Villa del Chef
**Fecha:** 22 de diciembre de 2026
**Ámbito:** `Assets/_Projet/Scripts` (código de ejecución, sin carpeta `Editor`) + escenas 00/01/02.
**Build objetivo confirmada por el dueño:** SOLO restaurante, Android y PC, con `00_Boot`, `01_MainMenu` y `02_Restaurant`.
**Método:** inspección estática de texto (búsqueda + lectura de líneas). **No se ejecutó Unity, no se hicieron builds, no se usó Git y no se modificó ningún archivo del proyecto.** Este informe es el único archivo escrito.

> No se repiten aquí los hallazgos ya documentados en `Reports/L4_12/AGY/AUDITORIA_ANDROID.md` y `AUDIT_ANDROID_P1.md` (firma, AAB, iconos, Resources duplicados, mezcla de Input System, `Path.GetTempPath`). Este informe se limita a lo nuevo: cargas de escena 03/04/05 en una build de 3 escenas y APIs de Android.

---

## 1. Resumen ejecutivo

| # | Severidad | Ubicación | Problema |
|---|---|---|---|
| F1 | 🔴 P0 | `MainMenuController.cs:358-362` | "Jugar" / "Confirmar" siempre carga `03_Prologue`, que no existe en la build de 3 escenas. El botón no hace nada: no se puede iniciar partida nueva. |
| F2 | 🟠 P1 | `SaveManager.cs:1160-1165` | "Continuar" devuelve `03_Prologue` si la partida no tiene `prologueCompleted`. En la build de 3 escenas no carga nada. |
| F3 | 🟡 P2 (condicional) | `SaveManager.cs:1168-1173` | Si se abre la ciudad (`CityAccessConfig` en `PorNivel`/`Abierta`), un save antiguo con `currentSceneName = 05_Vicuna` intenta cargar 05: no-op. Hoy no se activa porque no existe el asset de configuración. |
| F4 | 🟡 P2 (condicional) | `ShopTransitionManager.cs:368-390` | `ExitRestaurantToVicuna` escribe `currentSceneName = 05_Vicuna` y PlayerPrefs **antes** de cargar la escena. Si 05 no está en la build, la carga falla pero el estado queda contaminado. Hoy la puerta lo bloquea por `CityAccessConfig`. |
| F5 | 🟢 P3 (latente) | `ShopTransitionManager.cs:300-333` | `EnterShop` carga `04_ShopInterior` sin comprobar la build. Hoy no es alcanzable desde `02_Restaurant`, pero si se alcanzara no abriría nada (excepción capturada). |
| F6 | 🟡 P2 (condicional) | `ShopTransitionManager.cs:280-298` + `RestaurantBootstrap.cs:757-782` | Un retorno pendiente en PlayerPrefs de otra escena (`VDC_ShopHasReturn`) se aplica en `02_Restaurant` sin validar la escena: el jugador puede aparecer fuera del restaurante, en zona negra. |

**No se encontró ningún `LoadScene` por índice numérico en todo `Assets`.** Todas las cargas son por nombre.

**No se verificó ningún caso de pantalla negra:** cuando la escena no está en la build, Unity lanza `ArgumentException` antes de descargar la escena actual; la escena existente permanece cargada. El resultado real es botón sin respuesta, excepción capturada o estado de guardado inconsistente.

---

## 2. Contexto verificado

- **Lista de escenas actual:** `ProjectSettings/EditorBuildSettings.asset:8-28` tiene habilitadas 7 escenas (00, 01, 02, 03, 02_Plaza, 04, 05). El perfil Android hereda la lista global (`Assets/Settings/Build Profiles/Android™.asset:24`, `m_Scenes: []`). El fallo de F1/F2 solo aparece cuando la build se recorta a las 3 escenas confirmadas; por eso el Editor no lo muestra.
- **Ciudad bloqueada por defecto:** `CityAccessConfig.cs:40` (`mode = CityAccessMode.Bloqueada`) y **no existe** ningún `CityAccessConfig.asset` en el proyecto (búsqueda global sin resultados), así que se usa el valor por defecto.
- **Escena 02_Restaurant:** `buildMVPLayoutOnStart: 1` (`02_Restaurant.unity:14562`) y `respectAuthoredWorldLayout: 1` (`02_Restaurant.unity:14564`). El bootstrap se ejecuta y los puestos comerciales no se generan por código.
- **Sin referencias serializadas a 04/05 dentro de 02_Restaurant:** no hay `VendorBuilding` ni `ShopDoorTrigger` serializados (GUIDs buscados en la escena: sin coincidencias) ni cadenas `05_Vicuna`/`04_ShopInterior`/`03_Prologue` en la escena.

---

## 3. Mapa de cargas de escena en runtime (sin código de Editor)

| Origen | Escena destino | ¿Está en la build de 3? | Qué ocurre |
|---|---|---|---|
| `BootManager.cs:35` (`00_Boot`, `nextSceneName: 01_MainMenu` en `00_Boot.unity:151`) | `01_MainMenu` | Sí | Carga normal. |
| `MainMenuController.cs:360,362` → `:383` | `03_Prologue` | **No** | `CanLoadScene` (`:365-370`) usa `Application.CanStreamedLevelBeLoaded` → false → `Debug.LogError` + `return`. El botón queda sin respuesta; no se crea partida. **F1.** |
| `MainMenuController.cs:272-276` → `:383` (Continuar) | `03_Prologue` / `05_Vicuna` / `02_Restaurant` | No / No / Sí | Los dos primeros casos quedan sin respuesta; `02_Restaurant` carga bien. **F2/F3.** |
| `PauseMenuUI.cs:704` ("Salir al menú") | `01_MainMenu` | Sí | Carga normal. |
| `RestaurantExitDoorTrigger.cs:133` → `ShopTransitionManager.cs:381` | `05_Vicuna` | No | Hoy no se ejecuta: la puerta valida tutorial y `CityAccessConfig` (`RestaurantExitDoorTrigger.cs:76-91,118`). Si se abriera la ciudad: `ArgumentException` capturada en `ShopTransitionManager.cs:384-389`, retorno `false`, pero el save/PlayerPrefs ya quedaron marcados como 05. **F4.** |
| `VendorBuilding.cs:150` / `ShopDoorTrigger.cs:107` → `ShopTransitionManager.cs:324` | `04_ShopInterior` | No | No alcanzable desde 02: no hay `VendorBuilding` serializado y el spawn por código se omite con `respectAuthoredWorldLayout = 1` (`RestaurantBootstrap.cs:2173-2179`). Si se alcanzara: `ArgumentException` capturada en `:327-332`, sin abrir tienda. **F5.** |
| `ShopInteriorController.cs:1429,1620` → `ShopTransitionManager.cs:354` | `05_Vicuna` / `02_Restaurant` | No / Sí | Solo se ejecuta desde `04_ShopInterior`, que no está en la build. |
| `RestaurantDoorTrigger.cs:60` → `ShopTransitionManager.cs:408` | `02_Restaurant` | Sí | Carga normal; solo existe en 05, que no está en la build. |
| `PrologueController.cs:573` / `PrologueVisualController.cs:138` | `restaurantSceneName` (02) | Sí | Solo se ejecuta desde `03_Prologue`, que no está en la build. |
| `CodexPlayModeUat.cs:244`, `DayNightVisualQARunner.cs:149`, `P0PlayModeRuntimeUat.cs:212`, `Protocol26Uat.cs:314`, `RealE2EKitchenFlowPlayModeRunner.cs:185`, `RealHundredServicesPlayModeRunner.cs:170`, `VillaChefAuditMcpBridge.cs:247,432` | 02 / variable | — | Código de Editor; no se incluye en la build del jugador. |

---

## 4. Hallazgos

### F1 — 🔴 P0 — "Jugar" no hace nada en la build de 3 escenas

**Archivo:línea:** `Assets/_Projet/Scripts/UI/MainMenuController.cs:358-362` (guarda en `:360`, comprobación en `:365-370`).

```csharp
private void StartNewGameAndLoad()
{
    if (sceneTransitionRunning || !CanLoadScene("03_Prologue")) return;
    if (VillaDelChef.Save.SaveManager.Instance is var saveManagerRef && saveManagerRef != null) saveManagerRef.StartNewGame();
    RequestScene("03_Prologue");
}
```

**Qué ocurre:** en la build con solo `00_Boot`, `01_MainMenu` y `02_Restaurant`, `Application.CanStreamedLevelBeLoaded("03_Prologue")` devuelve `false`. Se registra un `Debug.LogError` y se retorna antes de `StartNewGame()`. El jugador pulsa "Jugar" (o confirma la nueva partida) y **no pasa nada**: ni excepción visible, ni pantalla negra, ni partida. En una instalación nueva, con "Continuar" deshabilitado, el juego queda inutilizable desde el menú. En el Editor no se reproduce porque `03_Prologue` sí está en `EditorBuildSettings`.

**Arreglo mínimo (2 líneas cambiadas):**

```diff
-            if (sceneTransitionRunning || !CanLoadScene("03_Prologue")) return;
+            if (sceneTransitionRunning || !CanLoadScene(restaurantSceneName)) return;
             if (VillaDelChef.Save.SaveManager.Instance is var saveManagerRef && saveManagerRef != null) saveManagerRef.StartNewGame();
-            RequestScene("03_Prologue");
+            RequestScene(restaurantSceneName);
```

> Alternativa si en el futuro se quiere conservar el prólogo: `string firstScene = Application.CanStreamedLevelBeLoaded("03_Prologue") ? "03_Prologue" : restaurantSceneName;` y usar `firstScene` en ambas líneas. Si se decide incluir `03_Prologue` en la build, F1 y F2 desaparecen sin tocar código.

---

### F2 — 🟠 P1 — "Continuar" intenta cargar `03_Prologue`

**Archivo:línea:** `Assets/_Projet/Scripts/Save/SaveManager.cs:1160-1165`.

```csharp
public string GetTargetGameplayScene()
{
    if (currentSaveData == null || !currentSaveData.hasStartedGame || !currentSaveData.prologueCompleted)
    {
        return "03_Prologue";
    }
```

**Qué ocurre:** una partida guardada con `prologueCompleted = false` (por ejemplo, guardada durante el prólogo en una versión anterior con 03 incluida) hace que "Continuar" pida `03_Prologue`. `MainMenuController.OnContinueClicked` (`:268-277`) llama a `RequestScene`, que con la escena ausente hace `LogError` y retorna: el botón no responde. `prologueCompleted` solo se consume en `SaveManager`/`SaveData` (búsqueda global), por lo que redirigir no rompe otros sistemas.

**Arreglo mínimo (2 líneas):**

```diff
+            string firstScene = Application.CanStreamedLevelBeLoaded("03_Prologue") ? "03_Prologue" : "02_Restaurant";
             if (currentSaveData == null || !currentSaveData.hasStartedGame || !currentSaveData.prologueCompleted)
-            {
-                return "03_Prologue";
-            }
+                return firstScene;
```

---

### F3 — 🟡 P2 condicional — "Continuar" hacia `05_Vicuna` si la ciudad se abre

**Archivo:línea:** `Assets/_Projet/Scripts/Save/SaveManager.cs:1168-1173`.

```csharp
if (!string.IsNullOrEmpty(currentSaveData.currentSceneName) &&
    string.Equals(currentSaveData.currentSceneName, "05_Vicuna", StringComparison.OrdinalIgnoreCase))
{
    var config = VillaDelChef.Core.CityAccessConfig.Instance;
    if (config != null && config.IsCityAccessible(out _)) return "05_Vicuna";
}
```

**Qué ocurre:** hoy no existe `CityAccessConfig.asset`, el modo es `Bloqueada` (`CityAccessConfig.cs:40`) y se retorna `02_Restaurant` (`:1175`), así que un save antiguo de la ciudad es seguro. Pero el propio sistema está diseñado para abrir la ciudad creando el asset en `PorNivel`/`Abierta`: en ese momento un save con `currentSceneName = 05_Vicuna` haría que "Continuar" pida 05, ausente en la build de 3 escenas → `CanLoadScene` false → botón sin respuesta. No hay excepción porque el menú valida antes de cargar.

**Arreglo mínimo (2 líneas):**

```diff
-                if (config != null && config.IsCityAccessible(out _)) return "05_Vicuna";
+                if (config != null && config.IsCityAccessible(out _) &&
+                    Application.CanStreamedLevelBeLoaded("05_Vicuna")) return "05_Vicuna";
```

---

### F4 — 🟡 P2 condicional — `ExitRestaurantToVicuna` contamina el save antes de fallar

**Archivo:línea:** `Assets/_Projet/Scripts/NPC/ShopTransitionManager.cs:368-390` (escritura en `:376` → `PrepareTransitionToCity` `:254-262` → `SyncCurrentSceneToSave` `:175-191` y `RecordExteriorPosition` `:197-217`; carga en `:381`; captura en `:384-389`).

**Qué ocurre:** con la ciudad abierta (`CityAccessConfig` en `PorNivel`/`Abierta`), la salida por `Entrance_DoubleDoors` llama a `ExitRestaurantToVicuna`. Antes de intentar `SceneManager.LoadScene("05_Vicuna")` se escribe:
- `SaveData.currentSceneName = "05_Vicuna"` (`:261` → `:189-190`),
- posición exterior en PlayerPrefs y en `SaveData` (`:260` → `:197-217`),
- `ReturnSceneName`/`ReturnPosition`/`HasReturnPosition`.

Si 05 no está en la build, `LoadScene` lanza `ArgumentException`, el `catch` (`:384-389`) solo pone `IsTransitioning = false` y registra el error: **no revierte nada**. El jugador sigue en el restaurante pero el save dice que está en Vicuña. Con la ciudad bloqueada esto no se ejecuta (la puerta muestra el aviso), por eso es condicional.

**Arreglo mínimo (1 línea, corta antes de escribir estado):**

```diff
             if (IsTransitioning) return false;
+            if (!Application.CanStreamedLevelBeLoaded(CitySceneName)) { Debug.LogWarning("[ShopTransitionManager] 05_Vicuna no está en esta build."); return false; }
             if (string.Equals(SceneManager.GetActiveScene().name, CitySceneName, StringComparison.OrdinalIgnoreCase))
```

---

### F5 — 🟢 P3 latente — `EnterShop` carga `04_ShopInterior` sin comprobar la build

**Archivo:línea:** `Assets/_Projet/Scripts/NPC/ShopTransitionManager.cs:300-333` (carga en `:324`, captura en `:327-332`).

**Qué ocurre:** hoy **no es alcanzable** desde `02_Restaurant`: no hay `VendorBuilding`/`ShopDoorTrigger` serializados en la escena y `SpawnSpecialistVendorBuildings` retorna sin generar nada por `respectAuthoredWorldLayout = 1` (`RestaurantBootstrap.cs:2173-2179`, `02_Restaurant.unity:14564`). Si en el futuro se añade un puesto o se desactiva esa bandera, tocar el vendedor llamaría `EnterShop` → `LoadScene("04_ShopInterior")` → `ArgumentException` capturada → log de error y tienda que no abre. No crashea, pero la interacción queda muerta.

**Arreglo mínimo (1 línea):**

```diff
             if (IsTransitioning) return false;
+            if (!Application.CanStreamedLevelBeLoaded(ShopInteriorSceneName)) { Debug.LogWarning("[ShopTransitionManager] 04_ShopInterior no está en esta build."); return false; }
             string activeName = SceneManager.GetActiveScene().name;
```

---

### F6 — 🟡 P2 condicional — Retorno pendiente de otra escena teletransporta al jugador fuera del restaurante

**Archivo:línea:** `Assets/_Projet/Scripts/NPC/ShopTransitionManager.cs:280-298` (consumo) y `Assets/_Projet/Scripts/Core/RestaurantBootstrap.cs:757-782` (aplicación y corrección de límites).

**Qué ocurre:** `ConsumePendingSpawnPosition` prioriza `HasReturnPosition` (`:282-287`) sin comparar `ReturnSceneName` con `activeSceneName`. `HasReturnPosition` y `ReturnPosition` se leen de PlayerPrefs persistentes (`:113-120,135-137`), que en una instalación actualizada desde una build con 04/05 pueden conservar `VDC_ShopHasReturn = 1` con coordenadas de la ciudad o de una tienda (típicamente y entre −1,25 y 23). Al abrir `02_Restaurant`, `RestaurantBootstrap` aplica esas coordenadas (`:763-768`). La corrección posterior (`:777`) solo actúa si `y < -11`, `y > 28` o `y` está cerca de −6,2; las coordenadas de ciudad no caen en esos rangos, así que el jugador queda fuera del recinto interior, en la zona negra. No crashea, pero puede quedar bloqueado por muros hasta abrir el menú/teléfono.

**Arreglo mínimo (2-3 líneas en `ConsumePendingSpawnPosition`):**

```diff
-            if (HasReturnPosition)
-            {
-                spawnPos = ReturnPosition;
-                HasReturnPosition = false;
-                return true;
-            }
+            if (HasReturnPosition && string.Equals(ReturnSceneName, activeSceneName, StringComparison.OrdinalIgnoreCase))
+            {
+                spawnPos = ReturnPosition; HasReturnPosition = false; return true;
+            }
+            if (HasReturnPosition) HasReturnPosition = false; // descarta retorno de otra escena
```

---

## 5. Android: permisos y APIs revisadas

| Tema | Ubicación | Resultado verificado |
|---|---|---|
| `persistentDataPath` | `SaveManager.cs:126`; `CustomRadioManager.cs:233,438`; `UnifiedMusicHub.cs:118,672`; `LocalMusicImportService.cs:47`; `AlbumService.cs:425` | Ruta privada de la app, válida en Android. Sin permiso de almacenamiento externo. **Sin hallazgo.** |
| Radio Elqui con archivos locales | `LocalMusicImportService.cs:34-53` (SAF nativo en Android); `Plugins/Android/RadioElquiFilePicker.java:74` (`contentResolver.openInputStream`) | En Android el selector copia el archivo al directorio de la app; errores capturados (`:42`). No requiere permiso de almacenamiento. **Sin hallazgo nuevo** (integración Java en dispositivo queda pendiente, ya señalada en la auditoría previa). |
| `Application.OpenURL("file://…")` | `CustomRadioManager.cs:669-692` | **Mitigado en el código actual:** `Application.isMobilePlatform` (`:679-683`) muestra la ruta como texto y no llama a `OpenURL`; la llamada de `:687` queda solo para escritorio. El P1 previo (línea 642 en su momento) ya no aplica tal cual. |
| `Application.OpenURL` de Spotify | `SpotifyRemoteBridge.cs:56-86` | En Android usa `PackageManager` para abrir la app; el fallback `spotify:`/`https` está dentro de `try/catch` (`:58-82`). Sin fallo verificado. |
| `Application.OpenURL` de créditos musicales | `PhoneUIController.MusicUnified.cs:567-585` | Solo acepta `https` y hosts de la allowlist. Sin hallazgo. |
| `System.Diagnostics` | `Protocol26Uat.cs:251` (Editor) | Único uso en todo `Assets/_Projet/Scripts`; está en carpeta Editor y no entra al player. **Sin hallazgo.** |
| `Screen.SetResolution` / `Screen.fullScreenMode` | `MainMenuController.cs:225-226`; `PauseMenuUI.cs:709-716` | En Android no tienen efecto (la app móvil es fullscreen), pero no lanzan excepción: es un botón no-op, no un fallo bloqueante. Se puede ocultar con `Application.isMobilePlatform` si se desea pulir. |

**Nota de permisos:** el proyecto no tiene un `AndroidManifest.xml` propio (búsqueda global sin resultados). `ForceInternetPermission: 0` (Auto) en `ProjectSettings.asset:191`. Radio Elqui transmite por `UnityWebRequest` (`CustomRadioManager.cs:523`, `AudiusProvider.cs:60-68`, `CcMixterProvider.cs:51-56`), por lo que la build necesita el permiso `INTERNET`. No es verificable desde el repositorio si el manifiesto fusionado lo incluye: hay que comprobarlo al hacer la build.

---

## 6. Verificado sin hallazgo

- **Teléfono (Mapa):** `PhoneUIController.Mapa.cs:522-548` solo enfoca la cámara en un `VendorBuilding` (`CameraController2D.FocusOn`). No carga escenas. Si no hay vendedor, no hace nada.
- **Teléfono (Misiones):** `PhoneUIController.Missions.cs:515-518` consulta `CityAccessConfig`; no hay ningún `LoadScene` en la app de misiones.
- **Misiones:** las diarias que dependen de la ciudad se filtran cuando está bloqueada (`QuestManager.cs:1636-1653`). No hay cargas de escena desde `QuestManager`.
- **Salida por `Entrance_DoubleDoors`:** gated por `RestaurantExitDoorTrigger.cs:84,118` + `CityAccessConfig.cs:40` y sin asset de configuración. Con la ciudad bloqueada muestra el aviso y no intenta cargar 05.
- **Save antiguo con `currentSceneName = 05_Vicuna`:** con la ciudad bloqueada, `SaveManager.cs:1168-1175` devuelve `02_Restaurant`; al cargar 02, `ShopTransitionManager.cs:159-170` resincroniza el save a `02_Restaurant`.
- **Menú de pausa:** el atajo "Volver al restaurante" solo se crea en `05_Vicuna` (`PauseMenuUI.cs:27-28,36,197`); en `02_Restaurant` no existe. "Salir al menú" carga `01_MainMenu`, incluida (`:704`).
- **Sin `LoadScene` por índice:** búsqueda de `LoadScene(0..n)`, `sceneBuildIndex` y `GetSceneByBuildIndex` en `Assets` sin coincidencias.
- **Sin referencias de escena 04/05 en 02_Restaurant:** búsqueda de GUIDs de `VendorBuilding`/`ShopDoorTrigger` y de las cadenas `05_Vicuna`/`04_ShopInterior`/`03_Prologue` en la escena, sin coincidencias.

---

## 7. Pendiente de verificación en build/dispositivo

No se puede certificar sin ejecutar Unity o una build Android:

1. Que el manifiesto fusionado incluya `INTERNET` para Radio Elqui (`ForceInternetPermission = 0`).
2. La integración real del selector Java `RadioElquiFilePicker` en dispositivo.
3. El comportamiento efectivo de `Application.OpenURL` (Spotify/navegador) en un Android sin esas apps.
4. Que los `Screen.SetResolution`/`fullScreenMode` móviles sean no-op (documentado por Unity, no comprobado en dispositivo).

---

## 8. Dictamen

**La build de lanzamiento de 3 escenas no se puede jugar desde una instalación nueva tal como está el código hoy.** F1 es bloqueante (P0): el botón "Jugar" no inicia nada porque `03_Prologue` no está en la build. F2 deja "Continuar" sin respuesta para partidas con el prólogo incompleto. F3, F4 y F6 son condicionales pero baratas de blindar con una comprobación de `Application.CanStreamedLevelBeLoaded` y una validación de escena en el retorno pendiente. F5 es latente y no alcanzable en la build actual.

No se encontraron fallos nuevos de APIs de Android en `persistentDataPath`, Radio Elqui local, `System.Diagnostics` ni `Application.OpenURL`: el único riesgo relevante que queda fuera del repositorio es el permiso `INTERNET` del manifiesto generado.

**Integridad:** solo lectura del proyecto; único archivo escrito: `Reports/L4_12/AGY/AUDIT_ANDROID_SOLO_RESTAURANTE2.md`.
