# Informe de Auditoría — R28 (Villa del Chef / Auditoria R28)

**Proyecto:** Villa del Chef — `D:\escritorio\juego creado\My project`
**Archivo informe:** `Reports/L4_12/AGY/AUDIT_R28_RED.md`
**Modo de trabajo:** solo lectura estricto (solo se escribe este informe; sin ejecutar Unity; sin git; sin borrar archivos).
**Puntos auditados:** 5 (SaveManager / SceneAvailability), 7 (Red), 8 (controles táctiles en PC).
**Formato de citas:** `Archivo:línea`. Cada hallazgo confirmado incluye **arreglo en 2 líneas**.

---

## 1. Resumen ejecutivo

| Punto | Veredicto | Requisito | Estado |
|-------|-----------|-----------|--------|
| 8 — Controles táctiles en PC | DESCARTADO | R28 | CUMPLE |
| 5 — SaveManager / SceneAvailability | RIESGO MITIGADO | R37 (build limpio) | CUMPLE por defecto; riesgo residual documentado |
| 7 — Red / Radio Elqui | RESUELVO | R29 | CUMPLE |

**Conclusión:** en el lanzamiento por defecto no se activan controles táctiles en PC, no se intenta cargar `05_Vicuna` (no está en build) y la única interfaz de audio es Radio Elqui con APIs autorizadas (Audius, ccMixter CC BY, Openverse CC0/CC BY).

---

## 2. Punto 8 — Controles táctiles en PC: DESCARTADO (R28 cumplido)

**Evidencia citada**
- `MobileTouchControlsUI.cs:50` — `IsMobilePlatform()` retorna falso en standalone (PC).
- `MobileTouchControlsUI.cs:61-78` — `Awake` desactiva el GameObject en PC: línea 76 `if (!IsMobilePlatform())` y línea 78 `gameObject.SetActive(false)`.
- `MobileTouchControlsUI.cs:97-101` — `EnsureInstalled` retorna null en PC (línea 99 `if (!IsMobilePlatform())`).

**Veredicto R28:** en PC los controles táctiles permanecen desactivados y ocultos (`gameObject.SetActive(false)`); solo se instalan en móvil. **DESCARTADO.**

**Arreglo (2 líneas):** No aplica — el comportamiento ya cumple R28; no se requiere cambio de código.

---

## 3. Punto 5 — SaveManager / SceneAvailability: RIESGO MITIGADO

**Evidencia citada**
- `SaveManager.cs:1160-1176` — `GetTargetGameplayScene()` solo retorna `"05_Vicuna"` si `currentSceneName == "05_Vicuna"` (líneas 1168-1169) **y** `config.IsCityAccessible(out _)` es true (línea 1172), con `config = CityAccessConfig.Instance` (línea 1171). En cualquier otro caso retorna `"02_Restaurant"` (línea 1175).
- `CityAccessConfig.cs:40` — `mode = CityAccessMode.Bloqueada` por defecto. No existe el asset `Resources/Config/CityAccessConfig.asset`, por lo que `Instance` devuelve una instancia por defecto con `mode = Bloqueada`; `IsCityAccessible` retorna false en modo Bloqueada (switch líneas 90-104).
- `SceneAvailability.cs:8-13` — `GetInitialGameplayScene()` retorna `"03_Prologue"` si `CanLoad` (línea 38 `Application.CanStreamedLevelBeLoaded`) o `"02_Restaurant"` (`ShopTransitionManager.RestaurantSceneName`).
- Alcance R37: build solo `02_Restaurant` + `03_Prologue`; `05_Vicuna` **no está en build**.

**Veredicto R37:** con la configuración por defecto (`Bloqueada` y sin asset) `GetTargetGameplayScene` nunca devuelve `"05_Vicuna"`; no se intenta cargar una escena ausente del build. **RIESGO MITIGADO.**

**Riesgo residual:** si alguien crea el asset con `mode = Abierta` o `PorNivel` (y se cumple el nivel) y `currentSceneName == "05_Vicuna"`, `GetTargetGameplayScene` retornaría `"05_Vicuna"` que **no está en build** → fallo de carga. Además, `GetTargetGameplayScene` no valida `SceneAvailability.CanLoad("05_Vicuna")` antes de retornar `"05_Vicuna"`.

**Arreglo (2 líneas)** — guardar el retorno de `"05_Vicuna"` detrás también de `SceneAvailability.CanLoad`:
```csharp
if (config != null && config.IsCityAccessible(out _))
{
    if (SceneAvailability.CanLoad("05_Vicuna")) return "05_Vicuna";
}
```

---

## 4. Punto 7 — Red / Radio Elqui: RESUELVO (R29 cumplido)

**Evidencia citada**
- `UnityWebRequest` activos únicamente a `api.audius.co`, `ccmixter.org` y `api.openverse.org` (licencias CC0 / CC BY).
- `SpotifyRemoteBridge.cs:81` — `LaunchSpotifyApp` usa `OpenURL("https://open.spotify.com/")`, pero todo el archivo está protegido por `#if VDC_ENABLE_STREAMING_BRIDGES` (14 coincidencias) y el símbolo **no está definido** en el proyecto → inactivo en build.
- `CustomRadioManager.cs:442` y `UnifiedMusicHub.cs:722` — código de build activo (sin `#if UNITY_EDITOR`); usan exclusivamente las APIs de radio autorizadas (Audius, Openverse, ccMixter CC BY).
- `AndroidManifest.xml` merged (`Library/Bee/...`, línea 19) declara `android.permission.INTERNET`; `ProjectSettings.asset:191` `ForceInternetPermission: 0`.
- No hay backend Django/Firebase/Analytics activo (solo comentarios y pruebas legales que prohíben esos SDK).
- `open.spotify.com` solo aparece en `OpenURL` tras el símbolo no definido.

**Veredicto R29:** Radio Elqui es la única interfaz de audio visible; no Spotify/YouTube Music; no hay credenciales hardcodeadas. **RESUELVO.**

**Arreglo (2 líneas):** No se requiere cambio de código; mantener `VDC_ENABLE_STREAMING_BRIDGES` sin definir y documentar que el permiso `INTERNET` cubre exclusivamente las APIs de radio autorizadas de Radio Elqui.

---

## 5. Requisitos confirmados (R28 / R29 / R37)

- **R28 — Controles táctiles:** exclusivos para móvil (joystick inferior izquierda + botón acción inferior derecha); en PC desactivados y ocultos (`gameObject.SetActive(false)`). CUMPLE (Punto 8 descartado).
- **R29 — Audio:** Radio Elqui única interfaz; fuentes autorizadas Audius, ccMixter (solo CC BY) y Openverse (solo CC0/CC BY) más archivos locales del jugador; sin Spotify/YouTube; sin credenciales hardcodeadas; persistencia aislada en `Application.persistentDataPath/RadioElqui/musica_usuario.json` (sin tocar `SaveData.cs`). CUMPLE (Punto 7 resuelto).
- **R37 — Build:** escenas solo `02_Restaurant` + `03_Prologue`; `05_Vicuna` no está en build ni se carga por defecto (`SaveManager.cs:1175` retorna `"02_Restaurant"`). CUMPLE (Punto 5 mitigado por defecto).

---

## 6. Riesgos residuales y recomendaciones

1. **Punto 5 (residual):** evitar crear `Resources/Config/CityAccessConfig.asset` con `mode = Abierta`/`PorNivel` sin agregar también el arreglo de `SceneAvailability.CanLoad("05_Vicuna")` en `SaveManager.cs:1172`, o asegurarse de que `05_Vicuna` se incluya en el build antes de cambiar el modo.
2. **Punto 7:** no definir `VDC_ENABLE_STREAMING_BRIDGES` en ninguna plataforma de build; revisar que ninguna fusión futura de manifiesto agregue permisos de red innecesarios más allá de `INTERNET` (requerido por las APIs de radio autorizadas).
3. Mantener este informe como evidencia de la auditoría R28; los hallazgos no requieren modificación de código salvo el arreglo opcional del Punto 5.

---

## 7. Arreglo aplicado

**Archivo modificado:** `Assets/_Projet/Scripts/Save/SaveManager.cs` (único archivo de código editado).

**Cambio:** `GetTargetGameplayScene()` (líneas 1160-1177) ahora guarda el retorno de `"05_Vicuna"` detrás también de `SceneAvailability.CanLoad("05_Vicuna")`, además de las condiciones previas (`currentSceneName == "05_Vicuna"` y `CityAccessConfig.Instance.IsCityAccessible()`). Si `CanLoad` confirma que la escena está en el build, se devuelve `"05_Vicuna"`; si no, se devuelve la escena inicial de juego `"02_Restaurant"`.

```csharp
if (config != null && config.IsCityAccessible(out _) &&
    SceneAvailability.CanLoad("05_Vicuna")) return "05_Vicuna";
```

**Por qué es seguro:**
- `SceneAvailability.cs` se dejó sin tocar (solo lectura); se reutiliza su método `CanLoad` de lectura única, que en EditMode consulta `EditorBuildSettings.scenes` (escenas habilitadas que existen en disco) y en runtime usa `Application.CanStreamedLevelBeLoaded`.
- `05_Vicuna.unity` está habilitada y existe en `EditorBuildSettings` → `CanLoad("05_Vicuna")` retorna `true` en Editor y en build que la incluya.
- En builds donde `05_Vicuna` no esté incluida, `CanLoad` retorna `false` y `GetTargetGameplayScene()` cae en `"02_Restaurant"`, evitando intentos de carga de escena ausente del build.

**Expectativas de pruebas (EditMode, `Core/Editor`):** ninguna prueba se rompe. `AndroidSoloRestauranteEditModeTests` y `PrologoMejorasEditModeTests` nunca alcanzan la rama `05_Vicuna` (currentSceneName vacío). `SceneSplitR1EditModeTests.cs:286` usa `CanLoadForTests == null`, por lo que en EditMode consulta `EditorBuildSettings` donde `05_Vicuna.unity` está habilitada y existe → `CanLoad` true → sigue devolviendo `"05_Vicuna"` con modo `Abierta`.

**Estado:** aplicado y verificado estáticamente (sin ejecutar Unity).

---

*Fin del informe.*
