# Revisión técnica: VS, Controles y Cuentas del Mes (`REVISA_VS`)

Lista ordenada de mayor a menor gravedad. Solo hallazgos verificados en lectura directa de los archivos indicados.

---

### 1. `Assets/_Projet/Scripts/Economy/CuentasDelMes.cs:230-231` — `CerrarDia()` usa `save.receipts[0].day` en vez de `save.currentDay` (se saltan cargos fijos y atrasos si no hubo boletas)

- **Qué pasa:** `CerrarDia()` calcula el día actual leyendo `save.receipts[0].day` (o `0` si `save.receipts` está vacío) y sale temprano con `if (dia <= bills.ultimoDia) return false;`.
- **Cómo se provoca:** Si el jugador abre y cierra el restaurante un día sin atender a ningún cliente (o en su primer día tras completar el tutorial cuando `save.receipts` aún está vacío), `dia` vale `0` o repite el día de la última boleta (`<= bills.ultimoDia`). No se anotan los cargos fijos diarios (`FijoRefrigeracion`, `FijoAgua`, `FijoGas`), no avanza `diasContados` hacia la boleta de 7 días y no corren `diasAtraso` ni el recargo.
- **Cambio mínimo propuesto:**
```csharp
// En CuentasDelMes.CerrarDia(), línea 230:
int dia = Mathf.Max(1, save.currentDay);
if (dia <= bills.ultimoDia) return false;
```

---

### 2. `Assets/_Projet/Scripts/UI/MobileTouchControlsUI.cs:370-374` (y `428`) — `SetOpacity` y `StartEditMode` muestran los controles táctiles aunque estén ocultos por mando/teclado o modo construcción

- **Qué pasa:** `EsconderSiNoHacenFalta()` marca `escondidos = true` y sale temprano cuando `hide == escondidos`. Si luego se llama a `SetOpacity(...)` (o `LoadPreferences()`), se asigna `alpha = currentOpacity` directamente sobre `joystickCanvasGroup` y `actionButtonCanvasGroup`, dejándolos visibles con `blocksRaycasts = false` y sin que `EsconderSiNoHacenFalta()` vuelva a ocultarlos hasta que cambie el estado `hide`.
- **Cómo se provoca:** En móvil usando mando o teclado (`!EntradaActual.EsPantalla`, por lo que `escondidos == true`) o en modo construcción, el jugador ajusta la opacidad del pad en opciones (o se llama `LoadPreferences()`). Los controles reaparecen visualmente en pantalla aunque no correspondan.
- **Cambio mínimo propuesto:**
```csharp
// En MobileTouchControlsUI.SetOpacity(float alpha, bool save = true), líneas 370-374:
public void SetOpacity(float alpha, bool save = true)
{
    currentOpacity = Mathf.Clamp(alpha, 0.20f, 1.0f);
    float targetAlpha = (escondidos && !isEditMode) ? 0f : currentOpacity;
    if (joystickCanvasGroup != null) joystickCanvasGroup.alpha = targetAlpha;
    if (actionButtonCanvasGroup != null) actionButtonCanvasGroup.alpha = targetAlpha;
```

---

### 3. `Assets/_Projet/Scripts/Economy/RestaurantPayments.cs:256-269` — `ParpadeaLaLuz()` deja un `Canvas` oscuro huérfano si `RestaurantPayments` se destruye o desactiva durante el parpadeo

- **Qué pasa:** `ParpadeaLaLuz()` crea un `GameObject("LuzTitila")` raíz (sin padre) y corre como corrutina en `RestaurantPayments`. Si `RestaurantPayments` es destruido o deshabilitado mientras dura el parpadeo (~0.5–1.6 s), Unity detiene la corrutina antes de alcanzar `Destroy(go)` en la línea 268.
- **Cómo se provoca:** Al abrir el restaurante con cuentas atrasadas (`CuentasDelMes.Atrasada == true`), `HandlePhase(Open)` inicia `ParpadeaLaLuz()`. Si en ese lapso la caja se destruye o desactiva en la misma escena (o cambia de estado), `"LuzTitila"` queda huérfano en la escena con un velo oscuro en pantalla (`sortingOrder = 20`).
- **Cambio mínimo propuesto:**
```csharp
// En RestaurantPayments.cs: guardar la instancia activa y limpiarla en OnDisable/OnDestroy
private GameObject flickerOverlay;

private void OnDisable()
{
    if (flickerOverlay != null) { Destroy(flickerOverlay); flickerOverlay = null; }
}

private System.Collections.IEnumerator ParpadeaLaLuz()
{
    if (flickerOverlay != null) Destroy(flickerOverlay);
    var go = new GameObject("LuzTitila", typeof(Canvas), typeof(UnityEngine.UI.Image));
    flickerOverlay = go;
    ...
    Destroy(go);
    if (flickerOverlay == go) flickerOverlay = null;
}
```
*(y llamar `OnDisable()` / limpiar `flickerOverlay` también en `OnDestroy()`).*

---

### 4. `Assets/_Projet/Scripts/UI/Multiplayer/MultiplayerLobbyUI.cs:189, 402-409` — El nombre propio del chef en el lobby no se actualiza al cargar otra partida

- **Qué pasa:** En `EnsureUIHierarchy()`, `nombreYo` es una variable local cuyo `.text` se asigna una sola vez con `MiNombre`. Al reabrir el lobby con `Show()`, `PintarChefs()` actualiza el sprite/personaje del save actual, pero nunca actualiza el texto del nombre propio.
- **Cómo se provoca:** Abrir el lobby en una partida (save A), cerrarlo, cargar otra partida con otro `playerName` (save B) y volver a abrir `MultiplayerLobbyUI.ShowLobby()` si el canvas modal persiste. El chef dibujado cambia al del save B, pero la cinta sigue mostrando el nombre del save A.
- **Cambio mínimo propuesto:**
```csharp
// Campo en MultiplayerLobbyUI:
private Text _nombreYoText;

// En EnsureUIHierarchy() (línea 187):
_puestoYo = Puesto("PuestoYo", -430f, new Color(0.62f, 0.20f, 0.14f), out _nombreYoText);
_nombreYoText.text = MiNombre;

// En PintarChefs() (línea 411):
if (_nombreYoText != null) _nombreYoText.text = MiNombre;
```

---

### 5. `Assets/_Projet/Scripts/UI/Multiplayer/MultiplayerLobbyUI.cs:471, 495, 505, 520, 563` — Acceso a `MultiplayerManager.Instance` sin guarda contra `null`

- **Qué pasa:** `CrearSalaWifi`, `CrearSalaOnline`, `OnJoinOnlineClicked`, `OnManualConnectClicked` y el botón `JoinBtn` en `RefreshHostsList` acceden a `MultiplayerManager.Instance` directamente sin comprobar `!= null` (a diferencia de `Start`, `OnDisconnectClicked` y `OpenViewForMode`).
- **Cómo se provoca:** Abrir el lobby en un contexto donde `MultiplayerManager.Instance` sea `null` (antes de inicializarse o tras destruirse) y pulsar Crear sala, Entrar, Conectar o Unirse: lanza `NullReferenceException`.
- **Cambio mínimo propuesto:**
```csharp
// Al inicio de CrearSalaWifi, CrearSalaOnline, OnJoinOnlineClicked, OnManualConnectClicked y en el lambda de JoinBtn:
if (MultiplayerManager.Instance == null)
{
    UpdateStatus("<color=#A32018>El servicio de red no está disponible.</color>");
    return;
}
```

---

### 6. `Assets/_Projet/Scripts/UI/Multiplayer/Junta3UI.Pelea.cs:50-51, 70-71` y `VsEscenas.cs:22, 50` — Franjas negras y fondo de cocina quedan cortos en pantallas 4:3 y 21:9

- **Qué pasa:** Con `CanvasScaler.ScaleMode.Expand` (`1920x1080`):
  - En **4:3** (alto lógico `1440`, `y: -720..+720`), las franjas `arriba`/`abajo` (`Junta3UI.Pelea.cs:50-51, 70-71`) tienen alto `200` y terminan en `±560` (borde exterior en `±660`), dejando `60` px de escena visibles por fuera de las franjas negras; y en `VsEscenas.cs:22`, `Cocina` (`2560x1216` en `y = -20`) cubre `-628..+588`, dejando franjas vacías arriba y abajo.
  - En **21:9** (ancho lógico `2560`), `VsEscenas.cs:50` mueve `Cocina` (`2560` px de ancho) hasta `±24` px en X, descubriendo el borde lateral.
- **Cómo se provoca:** Entrar a `ElegirModoVsUI`, `MultiplayerLobbyUI` o a la cinemática `RomperTableros()` en resolución 4:3 o 21:9.
- **Cambio mínimo propuesto:**
```csharp
// En VsEscenas.cs:22:
fondo._cocina = Junta3UI.Imagen("Cocina", raiz.transform, VsPiezas.Una("fondo_cocina"), new Color(0.62f, 0.56f, 0.58f), new Vector2(0f, -20f), new Vector2(2800f, 1500f)).rectTransform;

// En Junta3UI.Pelea.cs:50-51 y 70-71:
var arriba = Imagen("Franja", _raiz, null, Color.black, new Vector2(0f, 800f), new Vector2(5200f, 400f)).rectTransform;
var abajo = Imagen("Franja", _raiz, null, Color.black, new Vector2(0f, -800f), new Vector2(5200f, 400f)).rectTransform;
// y en Animar:
arriba.anchoredPosition = Vector2.up * Mathf.Lerp(800f, 660f, s);
abajo.anchoredPosition = Vector2.down * Mathf.Lerp(800f, 660f, s);
```

---

### 7. `Assets/_Projet/Scripts/UI/Multiplayer/ControlesPelea.cs:111` — El texto de combos del pad táctil queda flotando en pantallas 4:3

- **Qué pasa:** En `CrearPad()`, el pad y los botones de ataque se anclan al borde inferior (`(0, 0)` y `(1, 0)`), pero `CrearCombos(raiz, new Vector2(-40f, -506f), ...)` usa el ancla por defecto `(0.5, 0.5)`.
- **Cómo se provoca:** Jugar una pelea con controles táctiles en relación 4:3 (alto lógico `1440`, fondo en `-720`): la línea de combos queda en `y = -506` (`214` px sobre el borde inferior), desalineada del pad y los botones.
- **Cambio mínimo propuesto:**
```csharp
// En ControlesPelea.CrearPad (línea 111) y CrearCombos (línea 145):
var linea = Junta3UI.Texto("Combos", raiz, texto, 26, new Color(1f, 0.88f, 0.55f), lugar, new Vector2(1500f, 44f));
// Para el pad en CrearPad, anclar la línea al borde inferior (0.5, 0) con Y = 34f:
var combosPad = linea.rectTransform;
combosPad.anchorMin = combosPad.anchorMax = new Vector2(0.5f, 0f);
combosPad.anchoredPosition = new Vector2(-40f, 34f);
```

---

### 8. `Assets/_Projet/Scripts/UI/Multiplayer/VsEscenas.cs:102, 127-143` — `TableroDemo` queda con celdas `null` si se desactiva y reactiva durante el eliminado de fichas

- **Qué pasa:** `TableroDemo.Jugar()` asigna `_fichas[c.X, c.Y] = null` (línea 130) antes de `yield return Junta3UI.Animar(0.2f, ...)` (línea 133), y recién después destruye `fuera` y repone con `Caer()`. Si el objeto se desactiva en medio de ese `Animar`, Unity detiene la corrutina; al reactivarse (`OnEnable`), `Jugar()` reinicia con huecos `null` en `_fichas` y objetos `fuera` sin destruir.
- **Cómo se provoca:** Desactivar y volver a activar `TableroDemo` justo mientras se encogen las fichas coincidentes; en el siguiente ciclo produce `NullReferenceException` en la línea 117 (`_fichas[a.X, a.Y].rectTransform`).
- **Cambio mínimo propuesto:**
```csharp
// En TableroDemo (VsEscenas.cs): asegurar estado limpio en OnEnable/OnDisable:
private void OnEnable()
{
    SincronizarFichas();
    StartCoroutine(Jugar());
}

private void SincronizarFichas()
{
    for (int i = _mesa.childCount - 1; i >= 0; i--)
    {
        var child = _mesa.GetChild(i);
        if (child.name == "Ficha" || child.name == "Chispa") Destroy(child.gameObject);
    }
    for (int x = 0; x < Lado; x++)
        for (int y = 0; y < Lado; y++) _fichas[x, y] = Ficha(x, y, y);
}
```

---

### 9. `Assets/_Projet/Scripts/Input/EntradaActual.cs:16-17, 37-40` — Solo revisa `primaryTouch` en multitáctil y faltan resets estáticos sin Domain Reload

- **Qué pasa:** `Revisar()` solo evalúa `pantalla.primaryTouch.press.isPressed`, ignorando otros dedos activos en `pantalla.touches`. Además, `_ultima`, `_revisado` y `Fija` no tienen `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`.
- **Cómo se provoca:** En móvil multitáctil, soltar el dedo primario mientras se mantiene otro dedo en un botón (o reiniciar Play Mode en Editor con Domain Reload desactivado).
- **Cambio mínimo propuesto:**
```csharp
[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
private static void ResetStatics() { _ultima = null; _revisado = -1; Fija = null; }

// En Revisar():
var pantalla = Touchscreen.current;
if (pantalla != null)
{
    var touches = pantalla.touches;
    for (int i = 0; i < touches.Count; i++)
        if (touches[i].press.isPressed) return TipoEntrada.Pantalla;
}
```

---

### 10. `Assets/_Projet/Scripts/UI/Multiplayer/Junta3UI.cs:411-413, 854-858` — Asignación de `string` por cuadro en `Update()` y `EntreRondas()`

- **Qué pasa:** `Junta3UI.Update()` evalúa `$"{quedan / 60}:{quedan % 60:00}"` en **cada cuadro** aunque `quedan` no haya cambiado; lo mismo hace `EntreRondas()` en su `while` por frame.
- **Cómo se provoca:** Durante cualquier partida en teléfono, genera 60–120 asignaciones de `string` por segundo en el heap administrado.
- **Cambio mínimo propuesto:**
```csharp
// Campo en Junta3UI:
private int _ultimoSegundo = -1;

// En Update() (línea 411):
int quedan = Mathf.CeilToInt(_vs.RemainingTime);
if (quedan != _ultimoSegundo)
{
    _ultimoSegundo = quedan;
    _reloj.text = $"{quedan / 60}:{quedan % 60:00}";
}
```
*(y aplicar el mismo guardado de `ultimoSegundo` en `EntreRondas()`).*

---

### 11. `Assets/_Projet/Scripts/UI/Multiplayer/Junta3UI.Pelea.cs:254-256` — Acceso a `rota` sin comprobar `null` después de `Animar`

- **Qué pasa:** La línea 254 protege `if (rota != null)`, pero las líneas 255–256 acceden a `rota.rectTransform` y `rota.Soltar()` sin verificar `rota != null`.
- **Cómo se provoca:** Si `rota` fuera destruida durante los 0.32 s de vibración, lanzaría `MissingReferenceException` al finalizar `Animar`.
- **Cambio mínimo propuesto:**
```csharp
// En Junta3UI.Pelea.cs:255-256:
if (rota != null)
{
    rota.rectTransform.anchoredPosition = quieta;
    StartCoroutine(rota.Soltar());
}
```

---

## Archivos revisados sin fallas bloqueantes

- `Assets/_Projet/Scripts/UI/Multiplayer/ElegirModoVsUI.cs`: bien (usa `Time.unscaledDeltaTime`, bloquea raycasts con `FondoVs`, registra/desregistra `EscapeRouter`; el detalle de márgenes de `FondoVs` en 4:3/21:9 corresponde a `VsEscenas.cs`).
- `Assets/_Projet/Scripts/UI/Multiplayer/PantallaRota.cs`: bien (`_foto` se destruye en `OnDestroy`, `raycastTarget = false`, malla recortada al rectángulo del canvas).
