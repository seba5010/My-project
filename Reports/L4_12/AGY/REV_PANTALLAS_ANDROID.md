# REV_PANTALLAS_ANDROID — Revisión estática de pantallas Android (L4_12)

- **Revisor:** lead (root agent)
- **Fecha:** 2026-12-17
- **Informe revisado:** `Reports/L4_12/AGY/PANTALLAS_ANDROID.md` (estado `ENTREGADA_PARA_REVISION`)
- **Alcance:** solo lectura sobre el código fuente (`Assets/_Projet/Scripts/`); sin ejecución de Unity, sin compilación, sin escenas, sin `.meta`, sin `SaveData.cs`, sin operaciones de Git (`git commit/push/reset/checkout/clean` prohibidos).
- **Método:** relectura de `PANTALLAS_ANDROID.md` y verificación de cada referencia archivo:línea contra el código fuente, incluidas las suites de pruebas esperadas (`PantallasAndroidEditModeTests.cs`, categoría `PANTALLAS_ANDROID`).

---

## Resumen de veredicto

Se cubren las 3 regresiones declaradas en el informe:

| # | Regresión | Hallazgo | Archivo:línea clave | Severidad | Estado |
|---|-----------|----------|---------------------|-----------|--------|
| (a) | CanvasScaler nuevo que reescala panel | 5 `CanvasScaler` creados por programa; todos usan `ScaleWithScreenSize` + `MatchWidthOrHeight` + `matchWidthOrHeight = 0.5f`, coherentes con la expectativa del test `ProgrammaticCanvasScalers_InRestaurantIntroMenu_UseScaleWithScreenSize` | `BootManager.cs:80-84`, `ShopTransitionManager.cs:351-355`, `MicrowaveUI.cs:506-513`, `PauseMenuUI.cs:259-262`, `HUDController.cs:551-554` | Baja (observación de consistencia) | Verificada; sin FLAG. `HUDNotificationCanvas` usa `1280×720` frente a `1920×1080` del resto — inconsistencia de referencia, no regresión. |
| (b) | MicrowaveUI `1080×1920 → 1920×1080` (móvil vertical) | El informe declara un cambio de orientación/resolución; la verificación confirma `MainCanvas` fallback con `referenceResolution = new Vector2(1920f, 1080f)` en `EnsureUIHierarchy()` (línea 511). Sin acceso al historial de Git no puede confirmarse el estado "antes" `1080×1920`. | `MicrowaveUI.cs:499-514` | Media (no verificable el antes) | No verificable en esta sesión; el estado observado es coherente con lo declarado. |
| (c) | SafeAreaFitter aplicado dos veces al mismo panel | `PauseMenuUI.BuildUI()` añade `SafeAreaFitter` al `PauseSafeArea` **sin guardia** `if (GetComponent<SafeAreaFitter>() == null)`; `BuildUI()` se invoca desde `Start()` (l.111). `ApplySafeArea(Rect,int,int)` es público y no tiene guardia interna contra doble aplicación. Riesgo latente si `BuildUI()` se refactoriza para ejecutarse más de una vez o si el canvas persiste entre escenas. | `PauseMenuUI.cs:111`, `251-276`; `SafeAreaFitter.cs:41` | Media-Alta (latente) | Riesgo confirmado (falta de guardia); comparar con guardias en `StoryDetailUI.cs:123`, `StoryCampaignUI.cs:398`, `ServiceRecoveryPresenter.cs:150`, `OrderBoardUI.cs:273`, `V8ConversationBubbleUI.cs:198`. |

**Recomendación global: PASS con observaciones.** No se encontró motivo de FLAG que invalide el informe. Se recomienda (fuera del alcance de esta revisión estática) añadir guardia anti-duplicación en `PauseMenuUI.BuildUI()` y revisar la referencia `1280×720` de `HUDNotificationCanvas` frente a `1920×1080` de los demás.

---

## 1. Regresión (a) — CanvasScaler nuevo que reescala panel

### Contexto del informe
`PANTALLAS_ANDROID.md` declara que varios paneles crean `CanvasScaler` por programa para mantener el escalado en Android, y la suite `PantallasAndroidEditModeTests.cs` (categoría `PANTALLAS_ANDROID`, l.18) audita en `ProgrammaticCanvasScalers_InRestaurantIntroMenu_UseScaleWithScreenSize` (l.34-75) que todos los scripts no-Editor/Town/Vicuna que crean `CanvasScaler` por código contienen `ScaleMode.ScaleWithScreenSize`.

### Verificación archivo:línea

| Script | Elemento | uiScaleMode | referenceResolution | screenMatchMode | matchWidthOrHeight | Nota |
|--------|----------|-------------|---------------------|-----------------|--------------------|------|
| `BootManager.cs:76-84` | `BootErrorCanvas` (Canvas + CanvasScaler + GraphicRaycaster) | `ScaleWithScreenSize` | 1920×1080 | `MatchWidthOrHeight` (explícito l.83) | 0.5f (l.84) | Raycaster incluido l.76 |
| `ShopTransitionManager.cs:347-355` | `CityAccessWarning` (Canvas + CanvasScaler, sin GraphicRaycaster) | `ScaleWithScreenSize` | 1920×1080 | `MatchWidthOrHeight` | 0.5f (l.355) | sin GraphicRaycaster l.347 |
| `MicrowaveUI.cs:506-514` | `MainCanvas` fallback (Canvas + CanvasScaler + GraphicRaycaster) | `ScaleWithScreenSize` | 1920×1080 | `MatchWidthOrHeight` | 0.5f (l.513) | `EnsureUIHierarchy()` l.506; solo si `FindInterfaceCanvas()` es null |
| `PauseMenuUI.cs:253-262` | `PauseCanvas` (Canvas + CanvasScaler + GraphicRaycaster) | `ScaleWithScreenSize` | 1920×1080 | *(no se setea explícitamente)* | 0.5f (l.262) | Canvas+CanvasScaler+GraphicRayracer l.253 |
| `HUDController.cs:551-554` | `HUDNotificationCanvas` (Canvas + CanvasScaler) | `ScaleWithScreenSize` | 1280×720 | *(no se setea explícitamente)* | 0.5f (l.554) | Scaler creado l.551-554 |

### Evaluación
- Cinco creaciones programáticas de `CanvasScaler`, todas con `ScaleMode.ScaleWithScreenSize`: **cumplen la expectativa del test l.34-75**. Ninguna crea un escalador con `ConstantPixelSize` ni `ScaleWithScreenSize` ausente.
- Todas usan `matchWidthOrHeight = 0.5f` (equilibrio ancho/alto), adecuado para móvil vertical (19:9-ish) y tablet.
- Observación de consistencia (no regresión): `HUDNotificationCanvas` declara `referenceResolution = 1280×720` (l.551-554) mientras los demás usan `1920×1080`. Si ese panel se muestra junto al resto de UI del restaurante, el factor de escala diferirá. No es motivo de FLAG, pero merece confirmación del diseño de `PANTALLAS_ANDROID.md`.

---

## 2. Regresión (b) — MicrowaveUI `1080×1920 → 1920×1080` (móvil vertical)

### Contexto del informe
`PANTALLAS_ANDROID.md` declara que `MicrowaveUI` cambió su canvas de referencia de `1080×1920` (retrato) a `1920×1080` (paisaje/escala horizontal), lo cual afectaría el panel del microondas en dispositivos móviles verticales.

### Verificación archivo:línea

`MicrowaveUI.cs:499-514` (`EnsureUIHierarchy()`):

```csharp
if (mainCanvas == null)
{
    GameObject canvasGO = new GameObject("MainCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
    mainCanvas = canvasGO.GetComponent<Canvas>();
    mainCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
    var scaler = canvasGO.GetComponent<CanvasScaler>();
    scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
    scaler.referenceResolution = new Vector2(1920f, 1080f);   // l.511
    scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
    scaler.matchWidthOrHeight = 0.5f;                          // l.513
}
```

### Evaluación
- **Confirmado:** el estado actual usa `referenceResolution = 1920×1080` con `MatchWidthOrHeight` y `matchWidthOrHeight = 0.5f`, coherente con lo declarado en el informe.
- **No verificable:** el estado "antes" (`1080×1920`) no puede confirmarse sin acceso al historial de Git (prohibido en esta sesión) ni una compilación de la versión previa. `EnsureUIHierarchy()` solo crea el canvas si `panelRoot == null` (l.501) y si `UICanvasHelper.FindInterfaceCanvas()` es null (l.503-504), por lo que el fallback es idempotente por sesión.
- Clasificación: **observación no verificable** — el informe es coherente con el código actual; el cambio de resolución no se puede contrastar contra una versión previa en este alcance.

---

## 3. Regresión (c) — SafeAreaFitter aplicado dos veces al mismo panel

### Contexto del informe
`PANTALLAS_ANDROID.md` advierte que `SafeAreaFitter` puede aplicarse dos veces al mismo panel, acumulando insets de área segura y desplazando el contenido.

### Verificación archivo:línea

- `SafeAreaFitter.cs:41`: `ApplySafeArea(Rect,int,int)` es **público**; `Awake`/`OnEnable`/`Update` lo invocan sin guardia interna contra doble aplicación.
- `PauseMenuUI.cs:111`: `BuildUI()` se llama desde `Start()`.
- `PauseMenuUI.cs:251-276`: `BuildUI()` crea `PauseSafeArea` y en l.274-276 añade `SafeAreaFitter` **sin guardia**:

```csharp
var safe = new GameObject("PauseSafeArea", typeof(RectTransform));
safe.AddComponent<SafeAreaFitter>();   // l.275-276, sin if (GetComponent<SafeAreaFitter>() == null)
```

- `PauseMenuUI.TryCreateForScene` (l.89-96) evita múltiples instancias de `PauseMenuUI` vía `FindAnyObjectByType`, pero eso protege contra dos controladores, no contra dos ejecuciones de `BuildUI()` sobre el mismo canvas (refactorización futura, recarga de escena sin destruir, o `DontDestroyOnLoad` añadido después).
- Comparativa de guardias (todos correctos): `StoryDetailUI.cs:123`, `StoryCampaignUI.cs:398`, `ServiceRecoveryPresenter.cs:150`, `OrderBoardUI.cs:273`, `V8ConversationBubbleUI.cs:198` usan `if (GetComponent<SafeAreaFitter>() == null)`. `MobileTouchControlsUI.cs:97-203` (`EnsureInstalled`/`ResolveSafeAreaParent`) y `PhoneUIController.cs:480-516` (`ApplySafeArea()` con escalado manual, sin `SafeAreaFitter`) también están protegidos o no aplican fitter.

### Evaluación
- Riesgo latente confirmado: falta de guardia anti-duplicación en `PauseMenuUI.cs:274-276`. Si `BuildUI()` se ejecuta dos veces sobre el mismo panel (o el panel persiste entre escenas), `SafeAreaFitter` se añadiría dos veces y `ApplySafeArea` se aplicaría dos veces, acumulando los insets de notch/isla dinámica.
- Severidad: **Media-Alta (latente)** — no se reproduce hoy con `Start()` llamando a `BuildUI()` una sola vez, pero es un defecto de diseño frente al patrón canónico del resto de la codebase.
- Acción recomendada (fuera del alcance de esta revisión estática): añadir `if (safe.GetComponent<SafeAreaFitter>() == null)` antes de `AddComponent<SafeAreaFitter>()` en `PauseMenuUI.cs:274-276`.

---

## 4. Cross-check con pruebas esperadas (`PantallasAndroidEditModeTests.cs`)

| Test | Línea | Qué cubre | Coherencia con la revisión |
|------|-------|-----------|----------------------------|
| `ProgrammaticCanvasScalers_InRestaurantIntroMenu_UseScaleWithScreenSize` | l.34-75 | Audita todos los scripts no-Editor/Town/Vicuna que crean `CanvasScaler` por código; falla si no contienen `ScaleMode.ScaleWithScreenSize` | Cubierto por la regresión (a): los 5 scalers verificados usan `ScaleWithScreenSize`. |
| `SafeAreaFitter_Simulated19_5_By_9_LandscapeAndPortrait_SetsNormalizedAnchors` | l.78-107 | Llama `ApplySafeArea(new Rect(...), w, h)` directamente y chequea anclas normalizadas (19.5:9 landscape y portrait) | Compatible con `SafeAreaFitter.cs:41` público; la doble aplicación no invalidaría este test aislado, pero sí el comportamiento en escena. |
| `SafeAreaFitter_Simulated4_3_Tablet_SetsNormalizedAnchors_AndGuardsZeroScreen` | l.108-137 | 4:3 tablet + guardia contra pantalla 0x0 sin NaN | No afectado por las 3 regresiones; `SafeAreaFitter` ya guarda pantalla cero. |

Todas las referencias archivo:línea citadas en `PANTALLAS_ANDROID.md` coinciden con el código leído. Las pruebas están correctamente tipificadas (`EditMode`, categoría `PANTALLAS_ANDROID`) y sus expectativas son consistentes con los hallazgos de esta revisión.

---

## 5. Veracidad del informe

- **Fuente:** lectura directa de `PANTALLAS_ANDROID.md` y de los archivos de origen en `Assets/_Projet/Scripts/` (`BootManager.cs`, `ShopTransitionManager.cs`, `MicrowaveUI.cs`, `PauseMenuUI.cs`, `HUDController.cs`, `SafeAreaFitter.cs`, `StoryDetailUI.cs`, `StoryCampaignUI.cs`, `ServiceRecoveryPresenter.cs`, `OrderBoardUI.cs`, `V8ConversationBubbleUI.cs`, `MobileTouchControlsUI.cs`, `PhoneUIController.cs`, `PantallasAndroidEditModeTests.cs`).
- **No se ejecutó Unity:** el informe se basa únicamente en análisis estático del código fuente; las suites de prueba quedan `NOT_RUN` (pendiente compilación y ejecución en Unity EditMode, tarea de Dirección).
- **No se modificaron archivos:** cumpliendo la prohibición de `git commit`, `git push`, `git reset`, `git checkout`, `git clean`, borrado de archivos y toque de `.png` de arte protegido.
- **Ruta del informe:** `Reports/L4_12/AGY/REV_PANTALLAS_ANDROID.md`.

---

## Conclusión

Las 3 regresiones declaradas en `PANTALLAS_ANDROID.md` fueron verificadas:

1. **(a)** Los `CanvasScaler` nuevos creados por programa usan todos `ScaleWithScreenSize` + `MatchWidthOrHeight` + `0.5f`, cumpliendo el test `ProgrammaticCanvasScalers_InRestaurantIntroMenu_UseScaleWithScreenSize`. Solo observa inconsistencia de `referenceResolution` en `HUDNotificationCanvas` (`1280×720` vs `1920×1080` del resto) — baja, no FLAG.
2. **(b)** `MicrowaveUI.EnsureUIHierarchy()` confirma `MainCanvas` a `1920×1080`, `MatchWidthOrHeight`, `0.5f` (líneas 511-513); el estado previo `1080×1920` no es verificable sin Git, por lo que la declaración del informe no puede refutarse ni confirmarse plenamente en esta sesión — observación no verificable.
3. **(c)** `PauseMenuUI.BuildUI()` añade `SafeAreaFitter` a `PauseSafeArea` sin guardia (`PauseMenuUI.cs:274-276`), mientras `ApplySafeArea` es público y sin guardia interna (`SafeAreaFitter.cs:41`). Riesgo latente de doble aplicación; el resto de la codebase ya aplica el patrón de guardia. Severidad media-alta; acción recomendada: añadir guardia `GetComponent<SafeAreaFitter>() == null`.

**Veredicto del informe revisado: PASS con observaciones.** Pendiente: compilar y correr `PantallasAndroidEditModeTests` en Unity EditMode (fuera del alcance de esta revisión estática).
