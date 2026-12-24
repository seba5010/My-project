# REV_CRUZADO_GRILLA — Revisión cruzada del fix del grid de selección de ayudante

**Tarea:** REV_CRUZADO_GRILLA (solo lectura)  
**Ámbito:** `Assets/_Projet/` (único código válido) — solo lectura, sin parches, sin cambios de firma, sin git, sin Unity.  
**Estado:** Informe final. No se detectaron defectos que bloqueen. Todas las hipótesis se descartan o se confirman como comportamiento intencional del FIX.

---

## 1. Archivos revisados

| Archivo | Rol |
|---|---|
| `Reports/L4_12/AGY/FIX_GRILLA_AYUDANTE.md` | Referencia del FIX aplicado |
| `Assets/_Projet/Scripts/UI/HelperIntroDialogUI.cs` | Código bajo revisión (838 líneas) |
| `Assets/_Projet/Scripts/UI/HelperIntroDialogGridScrollTests.cs` | Nueva prueba de grid/scroll |
| `Assets/_Projet/Scripts/UI/FirstHelperEditModeTests.cs` | Pruebas existentes `PopulateGrid_*` (referencia) |

Líneas clave citadas de `HelperIntroDialogUI.cs`:
- `OpenSelectionPanel()` — **línea 357**
- `LoadAvailableFriends()` — **líneas 446–462** (`EnsureScrollableGrid()` en **460**, `PopulateGrid()` en **461**)
- `EnsureScrollableGrid()` — **líneas 464–539**
- `PopulateGrid()` — **líneas 541–578**
- `SetAsLastSibling()` — **línea 203** (`modalRoot`), **224** (`chooseHelperButton`), **229** (`notNowButton`)

---

## 2. Hipótesis y veredicto

### H1 — Reparentar el contenedor rompe layout/anclas
**Estado:** DESCARTADA (comportamiento intencional del FIX, no es un defecto).

Evidencia en `HelperIntroDialogUI.cs`:
- **Línea 507:** `contentRT.SetParent(viewportRTNew, false)` — el contenedor original (`characterGridContainer`) se repara bajo el nuevo viewport.
- **Líneas 495–501:** antes de reparentar, el viewport hereda los anclas, pivot, `anchoredPosition`, `sizeDelta`, escala y rotación del contenedor original. La huella de layout se conserva en el viewport, no se pierde.
- **Líneas 508–512:** el contenido queda top-aligned (`anchorMin/Max = 0,1`, pivot centro-arriba, `anchoredPosition = 0`, `sizeDelta.x = 0`) para que `GridLayoutGroup`+ `ContentSizeFitter` lo gestionen.
- **Líneas 516–523:** `GridLayoutGroup` (cellSize 100×130, spacing 8×8, padding 6, FixedColumnCount=3, UpperCenter) solo si falta.
- **Líneas 524–528:** `ContentSizeFitter` (horizontal Unconstrained, vertical PreferredSize) solo si falta.
- **Línea 532:** `scroll.content = contentRT` — el contenedor original sigue siendo el `content` del `ScrollRect`. No cambia la referencia de content.

Severidad: **Ninguna** (informativo). La reparentación es el mecanismo del FIX y preserva el `Transform` como content.

---

### H2 — ScrollRect se crea dos veces al reabrir el diálogo
**Estado:** DESCARTADA (falso positivo).

Evidencia:
- **Línea 472:** `contentRT.GetComponentInParent<ScrollRect>()` busca un `ScrollRect` ya presente.
- **Líneas 473–483:** si lo encuentra, solo asegura `RectMask2D` en el viewport (líneas 478–481) y hace `return` temprano (línea 482). **No crea un segundo `ScrollRect`.**
- Después de la primera apertura, `characterGridContainer` está bajo el viewport que ya tiene `ScrollRect` + `RectMask2D`, por lo que toda reapertura (`OpenSelectionPanel` → `LoadAvailableFriends` → `EnsureScrollableGrid`) toma el camino de retorno temprano.

Severidad: **N/A** (falso positivo, descartado).

---

### H3 — La máscara (RectMask2D) corta tarjetas
**Estado:** DESCARTADA como defecto (comportamiento esperado del scroll).

Evidencia:
- `RectMask2D` se añade al viewport en la **línea 490** y se asegura si falta en la **línea 480**.
- `RectMask2D` recorta lo que excede el rect del viewport, pero el `ContentSizeFitter` vertical `PreferredSize` (línea 528) hace que el contenido crezca según las tarjetas y se revele mediante scroll. Eso es el propósito de una grilla scrollable, no un corte erróneo.
- Cumple **R27** (contenedores con desplazamiento usan `RectMask2D`).

Severidad: **Ninguna** (funcional por diseño).

---

### H4 — Image del viewport con `raycastTarget=true` bloquea botones de confirmar/cerrar
**Estado:** DESCARTADA (falso positivo).

Evidencia:
- **Líneas 503–505:** `viewportBg.raycastTarget = true;` (color negro alfa 0.001). El `Image` solo cubre el área del viewport (la grilla).
- Los botones `confirmHelperBtn`, `cancelSelectionBtn`, `chooseHelperButton` y `notNowButton` son campos serializados independientes, **hijos fuera del viewport/grilla**, no instanciados dentro de `characterGridContainer`. El `Image` del viewport no los cubre visualmente.
- En uGUI, un `Image` padre con `raycastTarget=true` **no bloquea** raycasts a botones hijos interactivos (cada `Graphic` se testa de forma independiente y gana el más superior). Las tarjetas con `Button` siguen recibiendo clics.

Severidad: **N/A** (falso positivo, descartado). No hay evidencia de bloqueo a confirmar/cerrar.

---

### H5 — FirstHelperEditModeTests deja de ser válida
**Estado:** DESCARTADA (la prueba sigue válida).

Evidencia:
- `FirstHelperEditModeTests.PopulateGrid_*` (líneas ~485–558) asigna `characterGridContainer` por reflexión a `gridContainer.transform`, llama `OpenSelectionPanel()` → `LoadAvailableFriends()` → `EnsureScrollableGrid()` → `PopulateGrid()`, y luego lee `gridContainer.transform.childCount` / `GetChild(i)`.
- Tras `EnsureScrollableGrid`, `gridContainer` **sigue siendo el mismo `Transform`** y sigue siendo el **padre directo de las tarjetas instanciadas** (líneas 560, 570 y 575 instancian sobre `characterGridContainer` = `gridContainer`). Por tanto `childCount > 0` y que cada hijo tenga `CharacterCardUI` + `IsConfigured` se mantienen.
- `EnsureScrollableGrid` no altera `availableFriends` ni el flujo de instanciación; solo añade viewport + `GridLayoutGroup` + `ContentSizeFitter` + `ScrollRect`.

Severidad: **N/A** (falso positivo, descartado). `FirstHelperEditModeTests` sigue siendo válida tras el FIX.

---

### H6 — Falta `SetAsLastSibling()` en botón de cierre (regla 4.6.1)
**Estado:** DESCARTADA como incumplimiento crítico; observación menor opcional.

Evidencia (`HelperIntroDialogUI.cs`):
- **Línea 203:** `modalRoot.transform.SetAsLastSibling()` (al abrir el modal).
- **Línea 224:** `chooseHelperButton.transform.SetAsLastSibling()`.
- **Línea 229:** `notNowButton.transform.SetAsLastSibling()` — `notNowButton` es el botón de cierre/rechazo del modal invitado; **cumple** la regla 4.6.1.
- `cancelSelectionBtn` (declarada en la **línea 45**, hooked en la **129**) **no** invoca `SetAsLastSibling`, pero es un botón de "volver/cancelar selección" (vuelve al `invitePanel`), no el botón de cierre `✕` del modal, y no está en un camino de refresco dinámico de contenido (`PopulateGrid`).

Severidad: **Ninguna confirmada.** El cierre principal (`notNowButton`, línea 229) y `modalRoot`/`chooseHelperButton` (203, 224) cumplen 4.6.1. Se anota opcionalmente que `cancelSelectionBtn` no llama `SetAsLastSibling`, pero no es un `✕` de cierre ni se refresca dinámicamente.

---

## 3. Observaciones adicionales (no son defectos)

- `LoadAvailableFriends` (líneas 446–462) ejecuta `EnsureScrollableGrid()` (460) y `PopulateGrid()` (461) en cada `OpenSelectionPanel()`. El guard de `EnsureScrollableGrid` (líneas 472–483) evita duplicar `ScrollRect` ni `RectMask2D` en reaperturas.
- `GetEligibleHelperFriends()` (línea 267) es estático y consulta `Resources/Characters`; no depende de `CustomerManager`. En `PopulateGrid` (línea 555) `CustomerManager.Instance` se consulta con comprobación de null (`!= null`), por lo que es seguro en EditMode.
- `PopulateGrid` limpia hijos con `Destroy`/`DestroyImmediate` (líneas 546–551) y re-instancia tarjetas sobre `characterGridContainer` (560, 570, 575), compatible con PlayMode y EditMode.

---

## 4. Conclusión

El FIX aplicado en `HelperIntroDialogUI.cs` es **correcto y consistente** con las reglas del proyecto:
- **R27:** contenedor con scroll usa `RectMask2D` (líneas 480, 490). ✅
- **4.6.1:** el botón de cierre principal (`notNowButton`) llama `SetAsLastSibling()` (línea 229); `modalRoot` y `chooseHelperButton` también (203, 224). ✅
- **R28:** fondo del viewport es `Image` con color mínimo; `RectMask2D` contiene el scroll. ✅
- `GridLayoutGroup` + `ContentSizeFitter` vertical `PreferredSize` se preservan/añaden (líneas 516–528). ✅

**No se identificaron defectos que bloqueen.** Todas las seis hipótesis se resuelven sin hallazgo de bug (cuatro falsos positivos descartados, dos confirmadas como comportamiento intencional del FIX).  
**Acción:** ninguna. Se trata de un informe de solo lectura; no se aplica parche ni se modifican firmas.
