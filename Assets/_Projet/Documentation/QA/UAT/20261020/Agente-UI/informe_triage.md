# Informe de triage — UAT UI / Input (Agente-UI)

- **Fecha:** 2026-10-20
- **Proyecto:** Villa del Chef (`D:\escritorio\My project`)
- **Alcance:** VDC-UAT-003, VDC-UAT-007, VDC-UAT-016, VDC-UAT-001, VDC-UAT-030, VDC-UAT-032
- **Modo:** investigación de solo lectura. No se modificó código, escenas, prefabs, ScriptableObjects, assets, `.meta`, backlog ni documentación existente.
- **Unity / build / tests:** `NOT_RUN`. No se ejecutó el editor, no se compiló y no se ejecutaron pruebas de Unity.
- **Única escritura realizada:** este informe.

> Este documento **no afirma que algún defecto esté corregido**. Los parches descritos son propuestas conceptuales y **no fueron aplicados**.

---

## 1. Tabla resumen

| UAT | Defecto | Estado | Evidencia principal | Runtime |
| :--- | :--- | :--- | :--- | :--- |
| **VDC-UAT-003** | Scroll sobre la UI hace zoom y el zoom se aplica dos veces | `REPRODUCIDO_ESTATICAMENTE` | `CameraController2D.cs:94,129-159`; `TouchInputManager.cs:187-192,375-380`; guardas de UI posteriores al zoom en `220-223` y `406-409` | `NOT_RUN` |
| **VDC-UAT-007** | No hay pausa, salida ni control de ventana en el restaurante | `REPRODUCIDO_ESTATICAMENTE` | Único `Application.Quit()` en `MainMenuController.cs:430`; sin pausa/Escape en gameplay; `ProjectSettings.asset:104,115-116` | `NOT_RUN` |
| **VDC-UAT-016** | El banner de frenesí permanece visible con el restaurante cerrado | `REPRODUCIDO_ESTATICAMENTE` | `FrenzyManager.cs:72-76` corta antes de `80-84`; `EndFrenzy()` en `131-139` no se alcanza; `FrenzyUI.cs:230-271` solo oculta por evento | `NOT_RUN` |
| **VDC-UAT-001** | El botón de cerrar la cocina aparece sin la “×” | `REQUIERE_UNITY` | `CookStationUI.cs:137-138` crea el botón y el `Text` “×”; `IMG-01` muestra el disco vacío; no hay cierre con Escape en `193-209` | `NOT_RUN` |
| **VDC-UAT-030** | La ventana del horno deja ver el piso a través del sprite | `REPRODUCIDO_ESTATICAMENTE` | `station_stove_pro.png`: 118/336 px de la ventana con alpha < 32; `station_stove_pro.png.meta`: PPU 16, point, sin compresión | `NOT_RUN` |
| **VDC-UAT-032** | El ghost de construcción se ve más pequeño que el mueble colocado | `REQUIERE_UNITY` | `BuildManager.cs:1025-1061` crea un `SpriteRenderer` crudo; `GridObject.cs:48-67` usa `KitchenFurniturePresentation.Ensure`; `KitchenFurniturePresentation.cs:60-71,89-141`; instancia de escena con escala `0.6` | `NOT_RUN` |

### Leyenda de estados

- `REPRODUCIDO_ESTATICAMENTE`: la ruta de código/assets que explica el defecto quedó confirmada por inspección estática. No implica ejecución ni reproducción visual en Unity.
- `REQUIERE_UNITY`: la evidencia estática es insuficiente para confirmar la causa principal; hace falta abrir la escena, ejecutar el juego y/o medir en runtime.
- `NOT_RUN`: prueba de runtime no ejecutada.

---

## 2. Método y limitaciones

1. Se contrastó la descripción del propietario (`Villa_del_Chef_Auditoria_Prueba_Humana_Correcciones_Confirmadas_v2.docx`) con el código y los assets del repositorio.
2. Se revisaron las capturas del propietario: `IMG-01` (botón de cierre vacío), `IMG-02` (teléfono/UI), `IMG-04` (horno mostrando el piso), `IMG-06` (banner de frenesí sobre “ABRIR”) e `IMG-07` (ghost pequeño en construcción).
3. Se inspeccionaron líneas concretas de scripts, la escena `02_Restaurant.unity`, `ProjectSettings.asset` y los `.meta` de los sprites implicados.
4. **No** se ejecutó Unity, **no** se abrió la escena en el editor, **no** se hicieron builds y **no** se ejecutaron tests. Por eso todas las pruebas de runtime quedan como `NOT_RUN`.
5. No se aplicó ningún parche. Los bloques de diff son ilustrativos y conceptuales.

---

## 3. VDC-UAT-003 — Scroll sobre la UI hace zoom / doble zoom

**Estado:** `REPRODUCIDO_ESTATICAMENTE`  
**Runtime:** `NOT_RUN`

### 3.1. Archivos y líneas

- `Assets/_Projet/Scripts/Input/CameraController2D.cs`
  - `Update()`: líneas `85-105`; llamada a `HandleMouseWheelZoom()` en `94`.
  - `HandleMouseWheelZoom()`: líneas `129-159`.
  - Guarda de UI: líneas `131-134`; aplicación del zoom: `153-158`.
- `Assets/_Projet/Scripts/Input/TouchInputManager.cs`
  - Ruta New Input System para ratón: líneas `185-192`; el zoom se aplica en `187-192`.
  - Guarda de UI de esa ruta: líneas `220-223` (después del zoom).
  - Ruta legacy `HandleMouseInput()`: líneas `373-380`; el zoom se aplica en `375-380`.
  - Guarda de UI de esa ruta: líneas `406-409` (después del zoom).

### 3.2. Flujo observado

1. El jugador abre una UI con zona desplazable (por ejemplo, el teléfono o el carrusel de recetas).
2. Coloca el cursor sobre la UI y usa la rueda del ratón.
3. `CameraController2D` y `TouchInputManager` procesan la rueda en el mismo frame.
4. En `TouchInputManager` el zoom se ejecuta **antes** de comprobar `EventSystem.current.IsPointerOverGameObject()`.
5. Resultado esperado según el reporte: la cámara hace zoom sobre la UI y, además, el cambio se percibe duplicado.

### 3.3. Evidencia estática

- `CameraController2D.Update()` llama a `HandleMouseWheelZoom()` en cada frame (`CameraController2D.cs:94`).
- `HandleMouseWheelZoom()` sí tiene una guarda de UI, pero está al inicio (`131-134`) y el zoom se aplica después (`153-158`).
- `TouchInputManager` también lee la rueda y llama a `CameraController2D.Instance?.Zoom(...)`:
  - New Input System: `187-192`.
  - Legacy: `375-380`.
- En ambas rutas de `TouchInputManager`, la comprobación de UI ocurre **después** del zoom (`220-223` y `406-409`), por lo que la guarda no protege el zoom.
- Con el backend correspondiente activo, `CameraController2D` y `TouchInputManager` pueden aplicar zoom en el mismo frame: hay dos dueños del mismo input.

### 3.4. Causa probable

**Confirmado estáticamente:** el zoom por rueda tiene dos rutas independientes y, en `TouchInputManager`, la guarda de UI está mal ordenada. La UI no bloquea el zoom y el delta puede aplicarse dos veces.

**Hipótesis no confirmada:** además de la doble aplicación, `EventSystem.current.IsPointerOverGameObject()` puede devolver `false` según el tipo de pointer/backend o si la zona de la UI no tiene un raycast target continuo. Eso explicaría por qué la guarda de `CameraController2D` tampoco detiene el zoom en algunos casos. Requiere runtime.

### 3.5. Parche mínimo propuesto (NO aplicado)

1. Dejar un solo dueño del zoom por rueda: `CameraController2D.HandleMouseWheelZoom()`.
2. Eliminar los bloques de zoom por rueda de `TouchInputManager` (New Input System y legacy). El pinch táctil puede conservarse en `TouchInputManager`, pero no debe compartir la rueda.
3. Mantener la guarda de UI al inicio de `HandleMouseWheelZoom()` y, si existe un bloqueo explícito de modal, comprobarlo antes de leer el scroll.

```diff
  // CameraController2D.cs
  private void HandleMouseWheelZoom()
  {
      if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
          return;
+     // Si el proyecto tiene un bloqueo explícito de modal, comprobarlo aquí.
      ...
  }

  // TouchInputManager.cs
- Vector2 scroll = mouse.scroll.ReadValue();
- if (Mathf.Abs(scroll.y) > 0.01f) { ... CameraController2D.Instance?.Zoom(delta); }
...
- float scroll = Input.GetAxis("Mouse ScrollWheel");
- if (Mathf.Abs(scroll) > 0.01f) { CameraController2D.Instance?.Zoom(scroll * 15f); }
```

No se cambia el clamp de zoom ni la velocidad; solo se elimina la duplicación y se corrige el orden de la guarda.

### 3.6. Prueba mínima

1. Abrir el restaurante y anotar `Camera.main.orthographicSize` (o el `targetZoom` efectivo).
2. Abrir el teléfono o el panel de cocina y hacer scroll sobre una zona desplazable.
3. Verificar que `orthographicSize` no cambia y que la UI se desplaza.
4. Cerrar la UI y hacer un “notch” de rueda sobre el mundo.
5. Verificar que el zoom cambia una sola vez por notch.

**Criterio PASS:** scroll sobre UI = 0 cambio de cámara; scroll sobre mundo = 1 paso de zoom por notch, sin doble aplicación.  
**Resultado:** `NOT_RUN`.

---

## 4. VDC-UAT-007 — Sin pausa, salida ni control de ventana

**Estado:** `REPRODUCIDO_ESTATICAMENTE`  
**Runtime:** `NOT_RUN`

### 4.1. Archivos y líneas

- `Assets/_Projet/Scripts/UI/MainMenuController.cs:430` — único `Application.Quit()` encontrado.
- `Assets/_Projet/Scenes/02_Restaurant.unity` — no se encontró un panel de pausa, botón de salida ni toggle de ventana.
- `ProjectSettings/ProjectSettings.asset`
  - `defaultScreenWidth: 1920` / `defaultScreenHeight: 1080`: líneas `44-45`.
  - `resizableWindow: 0`: línea `104`.
  - `allowFullscreenSwitch: 1`: línea `115`.
  - `fullscreenMode: 1`: línea `116` (`FullScreenWindow`, sin borde).
- Búsqueda en scripts: no se encontró `Screen.fullScreenMode`, `Time.timeScale` de pausa ni manejo de `Escape` en el restaurante.

### 4.2. Flujo observado

1. El jugador entra al restaurante en PC.
2. Busca una forma de pausar, volver al menú, salir del juego o cambiar entre pantalla completa y ventana.
3. No existe un control visible ni un atajo documentado.
4. El juego se inicia en `FullScreenWindow` sin borde y con `resizableWindow: 0`; en PC la única salida práctica es Alt+F4 o el administrador de tareas.

### 4.3. Evidencia estática

- El único `Application.Quit()` está en `MainMenuController.cs:430`, es decir, en el menú principal, no en la escena de gameplay.
- No hay un `PauseMenu`/`PauseUI` en la escena `02_Restaurant.unity`.
- No hay una ruta de “Guardar y volver al menú” desde el restaurante.
- `ProjectSettings.asset` confirma `fullscreenMode: 1` y `resizableWindow: 0`: la ventana no es redimensionable y no tiene marco.
- No se encontró un toggle de `Screen.fullScreenMode`.

### 4.4. Causa probable

**Confirmado estáticamente:** el restaurante no implementa pausa, salida ni control de ventana. La configuración del proyecto agrava la experiencia en PC porque arranca en fullscreen sin borde y sin ventana redimensionable.

**Hipótesis no confirmada:** parte del reporte podría solaparse con el comportamiento del sistema operativo o con un build específico; la ausencia de controles en el código y la escena es independiente de eso. Requiere runtime para validar la sensación de “sin salida” en el build de PC.

### 4.5. Parche mínimo propuesto (NO aplicado)

Añadir un panel de pausa mínimo en `02_Restaurant` (o un prefab `PauseMenuUI`) con:

- Apertura/cierre con `Escape` y con un botón táctil visible.
- `Time.timeScale = 0` al abrir y `1` al reanudar.
- “Reanudar”.
- “Guardar y volver al menú”: guardar primero con `SaveManager`, restaurar `Time.timeScale = 1`, cargar `01_MainMenu`.
- “Salir”: guardar, restaurar `Time.timeScale`, `Application.Quit()` (con guarda `#if UNITY_EDITOR` para detener el play mode).
- “Pantalla completa / Ventana”: alternar `Screen.fullScreenMode` entre `FullScreenWindow` y `Windowed`; no hace falta cambiar `ProjectSettings`.

```diff
+ // PauseMenuUI.cs (nuevo, conceptual)
+ if (Input.GetKeyDown(KeyCode.Escape) || pauseButtonPressed)
+     Toggle();
+
+ void Toggle()
+ {
+     isOpen = !isOpen;
+     panel.SetActive(isOpen);
+     Time.timeScale = isOpen ? 0f : 1f;
+ }
+
+ void SaveAndExitToMenu()
+ {
+     SaveManager.Instance?.Save();
+     Time.timeScale = 1f;
+     SceneManager.LoadScene("01_MainMenu");
+ }
+
+ void QuitGame()
+ {
+     SaveManager.Instance?.Save();
+     Time.timeScale = 1f;
+     Application.Quit();
+ }
+
+ void ToggleFullscreen()
+ {
+     Screen.fullScreenMode = Screen.fullScreenMode == FullScreenMode.FullScreenWindow
+         ? FullScreenMode.Windowed
+         : FullScreenMode.FullScreenWindow;
+ }
```

El panel debe bloquear raycasts detrás y cerrar cualquier modal de cocina abierto antes de pausar. No se propone rediseñar el HUD.

### 4.6. Prueba mínima

1. En el editor y en un build de PC, entrar al restaurante.
2. Pulsar `Escape` y el botón táctil de pausa.
3. Verificar que el tiempo se detiene (clientes, cocina, timers) y que la UI queda bloqueada.
4. Probar “Reanudar”, “Guardar y volver al menú” y “Salir”.
5. Alternar ventana/pantalla completa en 1920x1080 y 1280x720.
6. Reabrir el juego y comprobar que el guardado previo se conserva.

**Criterio PASS:** todas las acciones son accesibles sin Alt+F4; la pausa congela el gameplay; el guardado se completa antes de salir; el toggle de ventana funciona y no deja la ventana sin marco.  
**Resultado:** `NOT_RUN`.

---

## 5. VDC-UAT-016 — El banner de frenesí persiste con el restaurante cerrado

**Estado:** `REPRODUCIDO_ESTATICAMENTE`  
**Runtime:** `NOT_RUN`

### 5.1. Archivos y líneas

- `Assets/_Projet/Scripts/Managers/FrenzyManager.cs`
  - `Update()`: líneas `72-95`.
  - Corte por restaurante cerrado: líneas `74-76`.
  - Decremento del timer: líneas `78-85`.
  - `EndFrenzy()`: líneas `131-139`.
- `Assets/_Projet/Scripts/UI/FrenzyUI.cs`
  - `Update()`: líneas `230-239` (solo actualiza la barra de progreso).
  - `HandleFrenzyModeChanged(bool, float)`: líneas `241-271`; el banner se oculta solo en la rama `isActive == false` (`255-270`).

### 5.2. Flujo observado

1. Se activa el modo frenesí.
2. El jugador cierra el restaurante mientras el frenesí sigue activo.
3. `FrenzyManager.Update()` detecta `!isOpen` y retorna antes de decrementar `frenzyTimer`.
4. El timer nunca llega a cero, por lo que `EndFrenzy()` nunca se llama.
5. `FrenzyUI` no oculta el banner porque solo reacciona al evento `FrenzyModeChanged(false, 0)`.
6. El banner permanece visible sobre la pantalla de restaurante cerrado (“ABRIR”), como en `IMG-06`.

### 5.3. Evidencia estática

- `FrenzyManager.cs:74-76`:
  - Se calcula `isOpen`.
  - `if (!isOpen) return;` ocurre **antes** de `if (isFrenzyActive) { frenzyTimer -= Time.deltaTime; ... }` (`78-85`).
- `EndFrenzy()` solo se invoca desde `Update()` cuando `frenzyTimer <= 0f` (`81-84`) y desde la API pública. No hay una llamada al cerrar el restaurante.
- `FrenzyUI.Update()` (`230-239`) no comprueba `IsFrenzyActive` ni el estado del restaurante; solo actualiza `progressBarFill`.
- `FrenzyUI.HandleFrenzyModeChanged(false, 0)` es la única ruta que hace `bannerRoot.SetActive(false)` y `centerAlertRoot.SetActive(false)` (`255-270`).

### 5.4. Causa probable

**Confirmado estáticamente:** el early return por restaurante cerrado congela el timer y bloquea la única transición normal a `EndFrenzy()`. La UI, al ser puramente event-driven, no tiene una reconciliación de estado y deja el banner visible.

**Hipótesis no confirmada:** si el restaurante se cierra justo cuando el timer está por vencer, el orden exacto de eventos podría variar; no cambia el hecho de que el timer queda congelado mientras `isOpen == false`. Requiere runtime para medir el caso exacto.

### 5.5. Parche mínimo propuesto (NO aplicado)

1. En `FrenzyManager.Update()`, cerrar el frenesí si el restaurante se cerró, antes del `return`:

```diff
  private void Update()
  {
      bool isOpen = RestaurantOperatingManager.Instance == null || RestaurantOperatingManager.Instance.IsOpen;
+     if (isFrenzyActive && !isOpen)
+     {
+         EndFrenzy();
+         return;
+     }
      if (!isOpen) return;
```

2. Añadir una reconciliación defensiva en `FrenzyUI.Update()` para que el banner no dependa solo del evento:

```diff
  private void Update()
  {
+     if (bannerRoot != null && bannerRoot.activeSelf && !FrenzyManager.IsFrenzyActive)
+     {
+         bannerRoot.SetActive(false);
+         if (centerAlertRoot != null) centerAlertRoot.SetActive(false);
+     }
      if (FrenzyManager.Instance != null && FrenzyManager.IsFrenzyActive)
      ...
  }
```

No se propone cambiar la duración, los multiplicadores ni la cinemática del frenesí.

### 5.6. Prueba mínima

1. Activar el frenesí (por servicio o por trigger de depuración).
2. Cerrar el restaurante mientras `IsFrenzyActive == true`.
3. Esperar más que la duración restante del frenesí.
4. Comprobar que `IsFrenzyActive == false`, que el banner desaparece y que no quedan multiplicadores activos.
5. Reabrir el restaurante y verificar que el próximo frenesí se dispara normalmente.

**Criterio PASS:** al cerrar el restaurante, el frenesí termina y el banner desaparece en el mismo frame o en el siguiente; al reabrir, no hay estado residual.  
**Resultado:** `NOT_RUN`.

---

## 6. VDC-UAT-001 — El botón de cerrar la cocina aparece sin la “×”

**Estado:** `REQUIERE_UNITY`  
**Runtime:** `NOT_RUN`

### 6.1. Archivos y líneas

- `Assets/_Projet/Scripts/UI/CookStationUI.cs`
  - `BuildHeader()`: líneas `130-139`.
  - Botón: `137` (`CircleButton` “CloseRecipeBook”, posición `1018,33`, tamaño `62x62`, callback `Close`).
  - Texto “×”: `138` (`CloseX`, `31,30,50,50`, tamaño `42`, color `(0.4,0.41,0.34)`).
  - `Close()`: línea `192`.
  - `Update()`: líneas `193-209`; no hay manejo de `Escape`.
- `Assets/_Projet/Scripts/UI/KitchenReferenceLayout.cs` — construcción de `CircleButton`, `Text` y `Shape`.
- `Assets/_Projet/Scripts/UI/KitchenReferenceGraphic.cs` — glifos vectoriales disponibles.
- `Assets/_Projet/Scripts/UI/UIFontHelper.cs` — asignación de fuente.
- Captura del propietario: `IMG-01` (disco crema vacío en la esquina superior derecha).

### 6.2. Flujo observado

1. El jugador interactúa con una estación de cocina.
2. Se abre el panel de cocina.
3. En la esquina superior derecha se ve el botón circular, pero sin la “×”.
4. El botón sigue siendo clickeable y cierra el panel, pero visualmente parece vacío.
5. No hay una tecla `Escape` que cierre el panel.

### 6.3. Evidencia estática

- El botón se crea en `CookStationUI.cs:137` con `K.CircleButton(...)` y el callback `Close`.
- El texto se crea en `138` con `K.Text(closeButton.transform, "CloseX", 31, 30, 50, 50, "×", 42, new Color(0.4f, 0.41f, 0.34f), false)`.
- El color del texto es oscuro sobre un disco `(0.62, 0.63, 0.56)`: el contraste es bajo, pero no nulo.
- La fuente `Fredoka-Bold.ttf` contiene el glifo U+00D7 (verificado en la investigación), por lo que la cobertura de fuente no es la causa obvia.
- `CookStationUI.Update()` (`193-209`) no comprueba `Escape`; el cierre por código solo ocurre por el botón o por el cambio de estado de la estación (`196`).

### 6.4. Causa probable

**Hipótesis principal:** el glifo “×” no se está renderizando o queda oculto por la jerarquía/orden de dibujo del botón. No se puede confirmar estáticamente si el problema es:

1. el `Text` no recibe la fuente correcta en runtime;
2. el `Text` queda detrás de la imagen del `CircleButton` o de un `Mask`/`CanvasRenderer`;
3. el rect `31,30,50,50` y el tamaño `42` colocan el glifo fuera del área visible o con clipping;
4. el color de bajo contraste lo hace imperceptible en la captura;
5. el glifo se sustituye por un carácter faltante en la fuente efectiva del `Text`.

**Confirmado estáticamente (independiente de la causa visual):** no existe cierre con `Escape` en `CookStationUI`.

### 6.5. Parche mínimo propuesto (NO aplicado)

1. Sustituir el glifo de fuente por una “X” vectorial de dos barras rotadas ±45°, dibujada con `KitchenReferenceGraphic`/`Shape`, o por un `Text` “X” con fuente explícita y color de alto contraste.
2. Asegurar que el texto/glifo esté por encima del disco (último hijo, `raycastTarget = false`) y que el botón conserve su `raycastTarget`.
3. Añadir cierre con `Escape` en `CookStationUI.Update()` usando el mismo backend de entrada del proyecto (`Input.GetKeyDown(KeyCode.Escape)` o `Keyboard.current.escapeKey`).

```diff
- K.Text(closeButton.transform,"CloseX",31,30,50,50,"×",42,new Color(0.4f,0.41f,0.34f),false);
+ // Dos barras vectoriales de alto contraste, o "X" con fuente explícita.
+ // Mantener el botón como raycast target y el glifo como último hijo.

  private void Update()
  {
+     if (view != null && view.activeSelf && EscapePressed())
+     {
+         Close();
+         return;
+     }
      if(targetStation==null&&targetAppliance==null||view==null||!view.activeSelf)return;
```

No se propone rediseñar el panel ni cambiar la paleta general; solo el control de cierre.

### 6.6. Prueba mínima

1. Abrir el panel de cocina en 1920x1080 y en una resolución móvil 2340x1080 con safe area.
2. Verificar que la “×” es visible y legible al 100% y al 150% de escala de UI.
3. Hacer clic/toque en el botón y comprobar que cierra.
4. Pulsar `Escape` y comprobar que cierra.
5. Verificar que el botón no se superpone con el título de la estación ni con el carrusel.

**Criterio PASS:** la “×” se ve en todas las resoluciones probadas; el botón cierra; `Escape` cierra; no hay regresiones de layout.  
**Resultado:** `NOT_RUN`.

---

## 7. VDC-UAT-030 — La ventana del horno deja ver el piso

**Estado:** `REPRODUCIDO_ESTATICAMENTE`  
**Runtime:** `NOT_RUN`

### 7.1. Archivos y líneas

- `Assets/_Projet/Art/Furniture/Kitchen/Stations/station_stove_pro.png` — sprite del horno/cocina mostrado en `IMG-04`.
- `Assets/_Projet/Art/Furniture/Kitchen/Stations/station_stove_pro.png.meta`
  - `spriteMode: 1` (Single), `spritePixelsToUnits: 16` (`51`).
  - `filterMode: 0` (Point), `textureCompression: 0` (None), `alphaIsTransparency: 1` (`37,77,55`).
- `Assets/_Projet/Scenes/02_Restaurant.unity` — instancia `Station_Horno a la Piedra`, escala local `0.6` (`2579`), `stationData` en `2605`.

### 7.2. Flujo observado

1. El jugador coloca el horno sobre el piso de damero/azulejo.
2. La ventana del horno no muestra un interior oscuro; se ve el piso a través de ella.
3. El efecto se nota especialmente con el damero azul/blanco de la cocina (`IMG-04`).

### 7.3. Evidencia estática

- El sprite es de `64x64`, PPU 16, Point, sin compresión. El contrato de importación es correcto; el problema no es de filtrado.
- Región analizada de la ventana del horno: `x=20..47`, `y=36..47` (`336` píxeles).
  - `8` píxeles con alpha `0`.
  - `110` píxeles adicionales con alpha `< 32`.
  - En total, `118/336` (~35%) con alpha `< 32`.
  - `66` píxeles entre alpha `64` y `127`.
  - Solo `152/336` (~45%) con alpha `>= 128`.
- Es decir, la ventana es mayoritariamente translúcida o casi transparente; el piso se ve por debajo.
- El orden de renderizado (`sortingOrder`) no es la causa principal: aunque el horno esté delante, sus píxeles de ventana no son opacos.

### 7.4. Causa probable

**Confirmado estáticamente:** la ventana del horno tiene alpha muy bajo en la mayor parte de su superficie. El sprite no pinta un interior opaco y deja pasar el fondo. No es un problema de PPU, filtro, compresión ni de sorting.

**No confirmado:** el aspecto exacto en el build (color del piso, intensidad del brillo, si el marco tapa parte de la ventana) requiere una captura en Unity. `IMG-04` es evidencia del propietario, no una ejecución de este agente.

### 7.5. Parche mínimo propuesto (NO aplicado)

Intervención puntual y localizada, sin rediseñar el horno:

- **Opción A (recomendada):** rellenar el alpha de la región interior de la ventana (`x=20..47`, `y=36..47`) conservando los RGB actuales; mantener el marco, las llamas, los reflejos y el food si existe. El interior debe quedar opaco o casi opaco.
- **Opción B:** añadir un backing oscuro opaco detrás de la ventana (nuevo `SpriteRenderer` hijo o capa), sin tocar el sprite principal. Útil si se quieren conservar reflejos translúcidos.

```text
# Operación conceptual sobre station_stove_pro.png (64x64):
# 1. Seleccionar solo la región de la ventana: x=20..47, y=36..47.
# 2. Conservar RGB; elevar alpha a 255 en el interior.
# 3. No tocar el marco, las llamas, los reflejos exteriores ni el resto del sprite.
# 4. Exportar RGBA, PPU 16, Point, sin compresión.
```

No se propone cambiar la silueta, la paleta general ni el tamaño del horno. Tampoco se propone un reemplazo masivo de sprites.

### 7.6. Prueba mínima

1. Colocar el horno sobre el damero azul/blanco.
2. Abrir la estación y hacer zoom sobre la ventana.
3. Comparar contra `IMG-04`.
4. Verificar que no se ve el piso a través de la ventana y que el marco/llamas siguen intactos.
5. Revisar el histograma de alpha de la región: el interior debe tener alpha alto; los reflejos pueden quedar por encima.

**Criterio PASS:** no se distinguen los azulejos del piso a través de la ventana; el marco, las llamas y el brillo se conservan; el sprite sigue en 64x64, PPU 16, Point, sin compresión.  
**Resultado:** `NOT_RUN`.

---

## 8. VDC-UAT-032 — El ghost de construcción se ve más pequeño que el mueble colocado

**Estado:** `REQUIERE_UNITY`  
**Runtime:** `NOT_RUN`

### 8.1. Archivos y líneas

- `Assets/_Projet/Scripts/Building/BuildManager.cs`
  - `CreateOrUpdateGhost()`: líneas `1025-1038`.
  - `UpdateGhostVisuals()`: líneas `1040-1061`.
  - `CreateFunctionalFurniture()`: líneas `463-480`; instancia el prefab o crea un `SpriteRenderer` con `shopIcon`.
  - Colocación: `TryPlaceObject()` alrededor de `307-344`, con `gridObj.Setup(...)` en `327`.
- `Assets/_Projet/Scripts/Building/GridObject.cs`
  - `Setup()`: líneas `48-67`; `ApplyRotationVisuals`, `UpdateWorldPosition`, `RegisterWithGrid` y `KitchenFurniturePresentation.Ensure(this)` en `66`.
- `Assets/_Projet/Scripts/Building/KitchenFurniturePresentation.cs`
  - `Ensure()`: líneas `60-65`.
  - `EnsurePreview()`: líneas `66-71`.
  - `Refresh()`: líneas `89-131`.
  - `Fit()`: líneas `133-141`; divide por `transform.lossyScale` (`137-138`).
- `Assets/_Projet/Scenes/02_Restaurant.unity`
  - `Station_Horno a la Piedra`: `m_LocalScale: 0.6` (`2579`).
  - `Station_Cocina a Gas`: escala `1.0` (instancia distinta).
- Captura del propietario: `IMG-07` (objeto tipo microondas muy pequeño en modo construcción).

### 8.2. Flujo observado

1. El jugador entra al modo construcción y selecciona un mueble/electrodoméstico.
2. Aparece el ghost de previsualización.
3. El ghost se ve más pequeño (o con otra proporción) que el mueble ya colocado en la escena.
4. Al confirmar la colocación, el objeto cambia de tamaño/apariencia.

### 8.3. Evidencia estática

- El ghost se crea como un `GameObject` nuevo con un `SpriteRenderer` crudo (`BuildManager.cs:1034-1036`), sin prefab y sin escala explícita.
- El objeto colocado se crea desde `data.prefab` si existe (`CreateFunctionalFurniture`, `470-473`) o desde un `SpriteRenderer` con `shopIcon` si no hay prefab (`476-479`).
- `GridObject.Setup()` llama a `KitchenFurniturePresentation.Ensure(this)` (`66`), que crea un `KitchenVisual` hijo y lo ajusta con `Fit()` (`89-141`).
- El ghost también llama a `KitchenFurniturePresentation.EnsurePreview(...)` en `UpdateGhostVisuals()` (`1060`), pero solo si `KitchenModuleRules.IsKitchen(furniture) && furniture.useKitchenModules` (`68`). Para muebles que no cumplen esa condición, el ghost queda como `SpriteRenderer` crudo a escala 1.
- `Fit()` compensa la escala del padre dividiendo por `transform.lossyScale` (`137-138`). Por eso, para módulos de cocina, un objeto colocado a escala `0.6` y un ghost a escala `1.0` **pueden** terminar con el mismo tamaño visual; el mismatch exacto depende de si ambos pasan por el mismo pipeline.
- La escena contiene instancias con escalas distintas (`0.6` para el horno, `1.0` para la cocina a gas), lo que confirma que la escala no está normalizada en los objetos colocados.
- El ghost usa `GetDirectionalSprite(...)` o `shopIcon` (`1046-1058`); el colocado puede usar el sprite del prefab o `shopIcon`. Si el prefab y el `shopIcon` tienen resoluciones/proporciones distintas, el ghost y el colocado no coinciden.

### 8.4. Causa probable

**Hipótesis principal:** ghost y objeto colocado usan dos pipelines visuales distintos. El ghost es un `SpriteRenderer` suelto; el colocado es un prefab/`GridObject` con `KitchenFurniturePresentation`, collider y escala de escena. La igualación de tamaño solo ocurre en el subconjunto de muebles que pasan por `Fit()`; fuera de ese subconjunto, el ghost no hereda la escala ni el sprite efectivo del prefab.

**Hipótesis secundarias:**

1. El `shopIcon` de respaldo tiene otra resolución/proporción que el sprite frontal del prefab.
2. La instancia de escena tiene una escala manual (`0.6`) que el ghost no replica.
3. `EnsurePreview` se llama después de fijar el sprite, pero el `Refresh()` del ghost puede usar un contexto `mounted` distinto al del objeto colocado (`gridObject == null` vs `SurfaceHost != null`).
4. El ghost no tiene `GridObject`, por lo que `KitchenFurniturePresentation.Refresh()` toma la rama de preview (`previewRotation`, `mounted = top`) y no la rama de objeto colocado.

No se puede determinar cuál de estas domina sin ejecutar Unity y comparar bounds en runtime. Por eso el estado es `REQUIERE_UNITY`.

### 8.5. Parche mínimo propuesto (NO aplicado)

Unificar el camino visual:

- **Opción A (mínima):** hacer que el ghost use el mismo `prefab` que el objeto colocado, con colliders y behaviours desactivados, y aplicarle el mismo `KitchenFurniturePresentation`/`Fit` que al objeto definitivo.
- **Opción B (si no hay prefab):** extraer el cálculo de `Fit()` a una función compartida y aplicar exactamente el mismo `width`, `height`, `bottom` y `lossyScale` al ghost y al colocado.
- Normalizar la escala de las instancias de escena o documentar que la escala debe ser `1.0`; no dejar que el `Fit` compense escalas arbitrarias.
- Evitar el fallback silencioso a `shopIcon` cuando el sprite direccional no esté disponible; usar el mismo sprite que el objeto colocado.

```diff
  private void CreateOrUpdateGhost()
  {
-     ghostPreviewInstance = new GameObject("GhostPreview");
-     SpriteRenderer sr = ghostPreviewInstance.AddComponent<SpriteRenderer>();
-     sr.sortingOrder = 100;
+     ghostPreviewInstance = selectedFurniture.prefab != null
+         ? Instantiate(selectedFurniture.prefab)
+         : new GameObject("GhostPreview");
+     // Desactivar colliders, navegación y behaviours de gameplay.
+     // Aplicar material/tinte de fantasma y sorting order de preview.
      UpdateGhostVisuals();
  }
```

```diff
  // KitchenFurniturePresentation: usar el mismo Fit para preview y colocado.
- Fit(visual, (mounted?1:width)*cell*(top?0.72f:0.9f), ...);
+ Fit(visual, PresentationWidth(data, rotation, mounted, top, cell), ...);
```

No se propone cambiar el sistema de grilla ni el tamaño lógico de los muebles; solo la representación visual del ghost.

### 8.6. Prueba mínima

1. Colocar un horno/microondas y anotar el `Bounds` world del `SpriteRenderer` visible.
2. Entrar en modo construcción y seleccionar el mismo mueble, misma rotación.
3. Comparar el `Bounds` world del ghost contra el del objeto colocado.
4. Repetir con un mueble que no use `useKitchenModules` y con otro que sí.
5. Colocar el ghost y verificar que no hay “salto” de tamaño/posición.

**Criterio PASS:** el ghost y el objeto colocado tienen el mismo ancho/alto visual (tolerancia de 1–2 px al mismo zoom) en las cuatro rotaciones; al colocar no hay cambio de escala ni desplazamiento.  
**Resultado:** `NOT_RUN`.

---

## 9. Observaciones transversales

1. **Entrada duplicada:** VDC-UAT-003 y VDC-UAT-032 comparten un patrón de “dos caminos para la misma responsabilidad” (zoom y representación visual). Conviene centralizar el dueño de cada una.
2. **UI event-driven sin reconciliación:** VDC-UAT-016 muestra que la UI depende solo del evento; un estado que se congela por un early return deja la UI desincronizada. Añadir una comprobación defensiva de estado es barato.
3. **Escala no normalizada:** las instancias de escena con `0.6` y `1.0` son una fuente de deuda visual. No se propone un cambio masivo de escenas en este triage; solo documentar y alinear el pipeline de preview.
4. **Accesibilidad de cierre:** VDC-UAT-001 y VDC-UAT-007 coinciden en la ausencia de `Escape` como ruta de cierre. Es una mejora pequeña y de bajo riesgo para PC.
5. **Sin verificación runtime:** ninguna de las pruebas descritas se ejecutó. Los estados `REPRODUCIDO_ESTATICAMENTE` no equivalen a “corregido” ni a “validado en build”.

---

## 10. Veredicto final

- **VDC-UAT-003:** `REPRODUCIDO_ESTATICAMENTE`. La doble ruta de zoom y la guarda de UI posterior al zoom están confirmadas en código. Falta validar en Unity el comportamiento exacto del `EventSystem` sobre la UI del teléfono. Runtime: `NOT_RUN`.
- **VDC-UAT-007:** `REPRODUCIDO_ESTATICAMENTE`. No existe pausa, salida ni control de ventana en el restaurante; el único `Application.Quit()` está en el menú principal. Runtime: `NOT_RUN`.
- **VDC-UAT-016:** `REPRODUCIDO_ESTATICAMENTE`. El early return por restaurante cerrado congela el timer y `FrenzyUI` no reconcilia el estado. Runtime: `NOT_RUN`.
- **VDC-UAT-001:** `REQUIERE_UNITY`. El botón y el `Text` “×” existen en código, pero la causa de que no se vea el glifo no se puede confirmar estáticamente. La ausencia de cierre con `Escape` sí está confirmada. Runtime: `NOT_RUN`.
- **VDC-UAT-030:** `REPRODUCIDO_ESTATICAMENTE`. La ventana del horno es mayoritariamente translúcida (118/336 px con alpha < 32), lo que explica que se vea el piso. Runtime: `NOT_RUN`.
- **VDC-UAT-032:** `REQUIERE_UNITY`. Hay dos pipelines visuales distintos y escalas no normalizadas; la diferencia exacta ghost/colocado debe medirse en ejecución. Runtime: `NOT_RUN`.

**Conclusión:** cuatro hallazgos quedan reproducidos estáticamente (003, 007, 016, 030) y dos requieren verificación en Unity (001, 032). **No se aplicó ningún parche y no se declara ningún defecto como corregido.** La única escritura de esta investigación es este informe.

---

## 11. Ruta del informe

`Assets/_Projet/Documentation/QA/UAT/20261020/Agente-UI/informe_triage.md`

Ruta absoluta:

`D:\escritorio\My project\Assets\_Projet\Documentation\QA\UAT\20261020\Agente-UI\informe_triage.md`
