# REV_AVISOS_LECTURA — Revisión crítica de solo lectura: temporizadores de avisos flotantes en pausa

**Proyecto:** Villa del Chef (`D:\escritorio\juego creado\My project`)
**Alcance:** `02_Restaurant` — sistemas de avisos flotantes, toasts, notificaciones, burbujas narrativas, nivel y paciencia de cliente.
**Autor:** Antigravity (revisión de solo lectura)
**Estado:** Revisión completada — todos los temporizadores ya respetan la pausa (`PauseMenuUI.IsPaused` / `Time.timeScale ≈ 0`).
**Restricción cumplida:** Ningún archivo del repositorio fue modificado. Este informe solo documenta hallazgos.

---

## 1. Alcance y sistemas auditados

Se revisó en código fuente (solo lectura) el comportamiento de cada sistema de avisos cuando el juego está pausado (`PauseMenuUI.IsPaused == true` o `Time.timeScale <= 0.001f`):

| # | Sistema | Archivo | Qué controla |
|---|---------|---------|--------------|
| 1 | Banner de notificaciones HUD | `Assets/_Projet/Scripts/UI/HUDController.cs` | `NotifyPlayer` / `ShowNotification` / cola de notificaciones |
| 2 | Toasts de recompensa de misión | `Assets/_Projet/Scripts/UI/QuestHUDTrackerUI.cs` | `ShowRewardClaimedToast` / `ShowMilestoneToast` / `HideRewardToastAfterDelay` |
| 3 | Popups de mundo (monedas, XP, reputación) | `Assets/_Projet/Scripts/UI/FloatingTextManager.cs` + `FloatingText.cs` | `FloatingTextManager.Update` / `FloatingText.Update` |
| 4 | Burbujas narrativas de clientes | `Assets/_Projet/Scripts/UI/NarrativeBubbleUI.cs` | `DisplayMessage` (fade-in / duración / fade-out) |
| 5 | Aviso de subida de nivel | `Assets/_Projet/Scripts/UI/LevelUpModalUI.cs` | `LateUpdate` (cierre automático / clic fuera) |
| 6 | Burbuja de pedido + contador de paciencia | `Assets/_Projet/Scripts/Customers/CustomerController.cs` + `CustomerPatienceCountdownUI.cs` | `AdvancePatience(Time.deltaTime)` / barra de paciencia |
| 7 | Elaboración en estaciones | `Assets/_Projet/Scripts/Managers/CraftingManager.cs` | `CentralizedCraftingTickRoutine` (comentario H-05) |
| 8 | Fuente de pausa | `Assets/_Projet/Scripts/UI/PauseMenuUI.cs` | `Pause()` / `ReleasePause()` / `IsPaused` |
| 9 | Router de pila LIFO (Atrás/Escape) | `Assets/_Projet/Scripts/Input/EscapeRouter.cs` | Invoca `TogglePause()` sin tocar `timeScale` |
| 10 | Diálogo de introducción (bajo riesgo) | `Assets/_Projet/Scripts/UI/HelperIntroDialogUI.cs` | `Update` retorna temprano si `IsPaused` |

Documentos de referencia consultados:
- `Reports/L4_12/AGY/QA_AVISOS_FLOTANTES.md` (informe QA previo con criterios a–e).
- `Assets/_Projet/Scripts/Core/Editor/AvisosFlotantesEditModeTests.cs` (pruebas EditMode que ponen `Time.timeScale = 0f` en líneas 122 y 225).

---

## 2. Fuente única de pausa (confirmada)

`PauseMenuUI.cs` es el único lugar no-test del proyecto que escribe `Time.timeScale = 0f`:

- `PauseMenuUI.cs:23` — `public static bool IsPaused => instance != null && instance.isPaused;`
- `PauseMenuUI.cs:925-929` — `Pause()`: `isPaused = true; Time.timeScale = 0f;`
- `PauseMenuUI.cs:947-951` — `ReleasePause()`: `isPaused = false; Time.timeScale = 1f;`
- `PauseMenuUI.cs:965-968` — `Resume()` llama a `ReleasePause()`.
- `EscapeRouter.cs:234` y `EscapeRouter.cs:263` invocan `TogglePause()` (que llama a `Pause()` o `Resume()`); el router gestiona la pila LIFO y no manipula `Time.timeScale` directamente.

No hay otra asignación `Time.timeScale = 0` fuera de `PauseMenuUI.cs:929` (el resto son `AvisosFlotantesEditModeTests.cs` líneas 122 y 225, entorno de pruebas).

---

## 3. Hallazgos por sistema

Estado: **CONFIRMADO** = se verificó en código que el guarda contra pausa existe y es correcto.  
**DESCARTADO** = se verificó que no hay riesgo de aviso congelado/expirado indebido en pausa (no aplica o ya está protegido).

### 3.1 HUDController — banner de notificaciones

**Estado:** CONFIRMADO  
**Archivo:línea:** `Assets/_Projet/Scripts/UI/HUDController.cs:327-331`  
**Descripción:** `Update` computa `isPaused = PauseMenuUI.IsPaused || Time.timeScale <= 0.001f` y solo decrementa los temporizadores de las notificaciones en cola cuando `!isPaused`. Los avisos no expiran mientras el juego está pausado.  
**Propuesta mínima:** Ninguna — el guarda ya está implementado.

### 3.2 QuestHUDTrackerUI — toasts de recompensa de misión

**Estado:** CONFIRMADO  
**Archivo:línea:** `Assets/_Projet/Scripts/UI/QuestHUDTrackerUI.cs:673-681`  
**Descripción:** `HideRewardToastAfterDelay` protege el temporizador con `if (!PauseMenuUI.IsPaused && Time.timeScale > 0.001f)`. El toast no se oculta prematuramente durante la pausa.  
**Propuesta mínima:** Ninguna — el guarda ya está implementado.

### 3.3 NarrativeBubbleUI — burbujas narrativas (fade-in / duración / fade-out)

**Estado:** CONFIRMADO  
**Archivo:línea:** `Assets/_Projet/Scripts/UI/NarrativeBubbleUI.cs:303`, `:329`, `:352`  
**Descripción:** Los tres bucles `while` de `DisplayMessage` (fade-in, espera de duración, fade-out) guardan el avance con `if (!PauseMenuUI.IsPaused && Time.timeScale > 0.001f)` e incrementan el temporizador con `Time.unscaledDeltaTime` solo cuando no hay pausa. La burbuja no se desvanece ni expira mientras el juego está pausado.  
**Propuesta mínima:** Ninguna — los tres guards ya están implementados.

### 3.4 LevelUpModalUI — aviso de subida de nivel

**Estado:** CONFIRMADO  
**Archivo:línea:** `Assets/_Projet/Scripts/UI/LevelUpModalUI.cs:177-186`  
**Descripción:** `LateUpdate` guarda el auto-cierre por temporizador y el cierre por clic fuera con `!PauseMenuUI.IsPaused`; el modal no se cierra solo durante la pausa.  
**Propuesta mínima:** Ninguna — el guarda ya está implementado.

### 3.5 FloatingText / FloatingTextManager — popups de mundo (monedas, XP, reputación)

**Estado:** CONFIRMADO  
**Archivo:línea:** `Assets/_Projet/Scripts/UI/FloatingText.cs:73`; `Assets/_Projet/Scripts/UI/FloatingTextManager.cs:61`  
**Descripción:**
- `FloatingText.cs:73` — `Update()` retorna temprano con `if (PauseMenuUI.IsPaused || Time.timeScale <= 0.001f) return;`. El popup no avanza ni expira en pausa.
- `FloatingTextManager.cs:61` — `Update()` computa `isPaused = PauseMenuUI.IsPaused || Time.timeScale <= 0.001f`; al entrar en pausa llama `ClearAllActive()` (borra los avisos activos). Este borrado es comportamiento de diseño (los popups de mundo no deben persistir congelados en pantalla mientras el menú de pausa está abierto), no un defecto.  
**Propuesta mínima:** Ninguna — ambos guards ya están implementados; el `ClearAllActive()` en pausa es intencional por diseño.

### 3.6 CustomerController / CustomerPatienceCountdownUI — paciencia del cliente

**Estado:** CONFIRMADO  
**Archivo:línea:** `Assets/_Projet/Scripts/Customers/CustomerController.cs:1870` (llamada), `:2289-2312` (`AdvancePatience`); también `:372`, `:3298`  
**Descripción:** `WaitEatPayAndLeave` invoca `AdvancePatience(Time.deltaTime)` (línea 1870). Como `Time.deltaTime` está escalado por `Time.timeScale`, cuando `timeScale = 0` el delta es 0 y `currentPatience` no decrementa (línea 2292 `if (scaledDeltaTime > 0f)`). El contador de paciencia y su barra se congelan correctamente en pausa. `CustomerPatienceCountdownUI.cs` no tiene `Update` propio: solo refresca el texto visual (`Refresh()`) y no impulsa temporizador alguno, por tanto no puede expirar un aviso por su cuenta.  
**Propuesta mínima:** Ninguna — el comportamiento ya es correcto (paciencia congelada en pausa vía `Time.deltaTime`).

### 3.7 CraftingManager — elaboración en estaciones

**Estado:** CONFIRMADO  
**Archivo:línea:** `Assets/_Projet/Scripts/Managers/CraftingManager.cs:79-81`  
**Descripción:** `CentralizedCraftingTickRoutine` salta la iteración con `if (Time.timeScale <= 0f) continue;` (comentario H-05). La elaboración no avanza mientras el juego está pausado y se reanuda al restaurar `timeScale`.  
**Propuesta mínima:** Ninguna — el guarda ya está implementado.

### 3.8 HelperIntroDialogUI — diálogo de introducción (bajo riesgo)

**Estado:** DESCARTADO (como riesgo de aviso congelado)  
**Archivo:línea:** `Assets/_Projet/Scripts/UI/HelperIntroDialogUI.cs:91`  
**Descripción:** `Update` retorna temprano si `PauseMenuUI.IsPaused`; el componente no asigna `Time.timeScale = 0` ni maneja temporizadores de avisos flotantes. Riesgo bajo, ya protegido contra avance en pausa.  
**Propuesta mínima:** Ninguna.

### 3.9 EscapeRouter — pila LIFO de Atrás/Escape

**Estado:** DESCARTADO (como origen de pausa indebida)  
**Archivo:línea:** `Assets/_Projet/Scripts/Input/EscapeRouter.cs:234`, `:263`  
**Descripción:** Gestiona la pila de modales y chequea modales abiertos antes de permitir pausa (`HandleBackPress`). Invoca `PauseMenuUI.TogglePause()` pero no manipula `Time.timeScale` directamente. No hay riesgo de pausa oculta.  
**Propuesta mínima:** Ninguna.

### 3.10 NarrativeBubbleUI — limpieza al cambiar de escena

**Estado:** CONFIRMADO (diseño intencional, no bug)  
**Archivo:línea:** `Assets/_Projet/Scripts/UI/NarrativeBubbleUI.cs:86-89`  
**Descripción:** `HandleSceneLoaded` (suscripto a `SceneManager.sceneLoaded`) llama `ClearAll()`. Las burbujas se limpian al cambiar de escena por diseño (evita huérfanos entre escenas), no por defecto de pausa.  
**Propuesta mínima:** Ninguna.

---

## 4. Verificación de "ningún timeScale = 0 oculto"

Se buscó `Time.timeScale = 0` en todo `Assets/_Projet/Scripts`:

- Único uso no-test: `PauseMenuUI.cs:929` (`Pause()`).
- Usos en pruebas: `AvisosFlotantesEditModeTests.cs` líneas 122 y 225 (entorno EditMode, fuera de alcance de runtime).

Conclusión: no existe un segundo camino que congele el tiempo fuera del menú de pausa oficial.

---

## 5. Conclusión

La revisión crítica de solo lectura confirma que **todos los temporizadores de avisos flotantes ya se congelan cuando `PauseMenuUI.IsPaused` o `Time.timeScale ≈ 0`**:

| Sistema | Guarda en pausa | Estado |
|---------|----------------|--------|
| HUDController (notificaciones) | `HUDController.cs:327-331` | CONFIRMADO |
| QuestHUDTrackerUI (toasts) | `QuestHUDTrackerUI.cs:673-681` | CONFIRMADO |
| NarrativeBubbleUI (burbujas) | `NarrativeBubbleUI.cs:303,329,352` | CONFIRMADO |
| LevelUpModalUI (nivel) | `LevelUpModalUI.cs:177-186` | CONFIRMADO |
| FloatingText / FloatingTextManager (popups mundo) | `FloatingText.cs:73`; `FloatingTextManager.cs:61` | CONFIRMADO |
| CustomerController (paciencia) | `CustomerController.cs:1870,2289-2312` (vía `Time.deltaTime`) | CONFIRMADO |
| CraftingManager (elaboración) | `CraftingManager.cs:79-81` | CONFIRMADO |
| Fuente de pausa | `PauseMenuUI.cs:925-929` (`timeScale = 0f` único no-test) | CONFIRMADO |

No se detectaron falsos positivos ni bugs pendientes en los sistemas auditados. No se requiere aplicar ninguna modificación de código; el informe queda como constancia de la revisión de solo lectura.

---

**Archivo de informe:** `Reports/L4_12/AGY/REV_AVISOS_LECTURA.md`  
**Referencia QA:** `Reports/L4_12/AGY/QA_AVISOS_FLOTANTES.md`  
**Pruebas de referencia:** `Assets/_Projet/Scripts/Core/Editor/AvisosFlotantesEditModeTests.cs`
