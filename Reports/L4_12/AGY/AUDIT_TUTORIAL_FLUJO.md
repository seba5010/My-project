# AUDITORÍA — FLUJO DEL TUTORIAL (Villa del Chef)

**Alcance:** escenas `02_Restaurant.unity` y `03_Prologue.unity`. Ciudad `05_Vicuna.unity` cerrada/bloqueada durante el tutorial.  
**Plataformas:** Android (táctil) y PC (teclado/gamepad). Paridad PC/táctil/gamepad obligatoria (R36).  
**Idioma:** español.  
**Límite:** máx. 10 hallazgos por gravedad (Crítica / Alta / Media / Baja).  
**Archivos de referencia leídos:** `TutorialManager.cs`, `PrologueController.cs`, `MainMenuController.cs`, `SaveManager.cs`, `SaveData.cs`, `SceneAvailability.cs`, `RestaurantBootstrap.cs`, `KitchenLayoutPlan.cs`, `GameEvents.cs`, `CityAccessConfig.cs`, `RestaurantOperatingManager.cs`, `TutorialUI.cs`, `ContextualTutorialManager.cs`, `TouchInputManager.cs`.

---

## Resumen ejecutivo

El tutorial transcurre íntegramente en `02_Restaurant.unity` (TutorialManager, TutorialUI y TouchInputManager están presentes en la escena). Los pasos son: 0 `HarvestFirstCrop`, 1 `CookFirstDish`, 2 `ServeCustomer`, 3 `ExplainMarketAndFarming`, 4 `ExplainQuestsAndFinish`, 5 `Completed`. El avance se dispara por eventos de juego (`GameEvents`) y por un botón `Next` de la UI.

Se identifican **dead ends reales**: el jugador puede entrar al restaurante tras el prólogo con el tutorial incompleto y, al quedar la ciudad cerrada (R37), no puede salir ni avanzar el paso 0 si el huerto/expansión no está disponible. También se puede saltar/completar el tutorial sin cumplir condiciones reales, obteniendo la recompensa de +15000 monedas y +25 XP.

---

## Crítica (máx. 10)

### C-1 — `NextStepFromButton()` avanza sin validar la condición real del paso
**Escenario:** El jugador pulsa repetidamente el botón "Siguiente" del panel de tutorial y avanza los 5 pasos sin cosechar, cocinar ni servir nada. El tutorial se marca como completo y se otorga la recompensa.  
**Archivo:línea:** `Assets/_Projet/Scripts/Managers/TutorialManager.cs:187-198`  
**Arreglo:** En `NextStepFromButton()` validar que el paso actual cumple su condición de avance (cosecha/plato servido/cliente pagado) antes de llamar a `AdvanceStep(currentStep + 1)`; si no se cumple, mostrar un aviso y no avanzar.

### C-2 — `SkipTutorial()` completa el tutorial y otorga recompensa sin cumplir ningún paso
**Escenario:** Un jugador nuevo pulsa "Saltar intro" en el prólogo o restaurante y recibe inmediatamente +15000 monedas, +25 XP, sube de nivel y se disparan misiones (`QuestManager.ReloadQuests`), saltándose toda la experiencia de onboarding.  
**Archivo:línea:** `Assets/_Projet/Scripts/Managers/TutorialManager.cs:200-203` y `:238-248`  
**Arreglo:** `SkipTutorial()` solo debe marcar `isTutorialActive = false` sin otorgar monedas/XP ni disparar `QuestManager.ReloadQuests`; la recompensa solo corresponde al completar los pasos reales vía `AdvanceStep`.

---

## Alta (máx. 10)

### A-1 — Dead end: entrar al restaurante con tutorial incompleto y ciudad cerrada
**Escenario:** Partida nueva → prólogo completado → `CompletePrologueAndEnterRestaurant()` transita a `02_Restaurant` con `hasStartedGame=true` y `restaurantOpen=false`. El tutorial está en paso 0 (`HarvestFirstCrop`). Como la ciudad `05_Vicuna` está bloqueada (R37) y el huerto/expansión no está disponible, el jugador no puede cosechar para avanzar el paso 0 ni salir por `Entrance_DoubleDoors` (bloqueado mientras el tutorial no esté completo). Queda atrapado en el restaurante.  
**Archivo:línea:** `Assets/_Projet/Scripts/UI/PrologueController.cs:999-1030`; regla de bloqueo en `RestaurantBootstrap.cs` / `RestaurantExitDoorTrigger` (R37)  
**Arreglo:** Permitir salir al prólogo o a un "modo seguro" cuando el tutorial no puede avanzar por falta de huerto; o desbloquear el paso 0 para completarse mediante compra por teléfono incluso sin ciudad (`HandlePhoneShopDelivered` debe funcionar sin depender de `CityAccessConfig`).

### A-2 — `HandlePhoneShopDelivered()` falla silenciosamente si `InventoryManager` no está listo
**Escenario:** Paso 0 con huerto bloqueado (`cropsExpansionUnlocked == false`). El jugador compra por teléfono, llega la entrega, pero `InventoryManager.Instance` es null o el ítem aún no se registró en el inventario. `HandlePhoneShopDelivered()` retorna sin avanzar y no informa al jugador.  
**Archivo:línea:** `Assets/_Projet/Scripts/Managers/TutorialManager.cs:119-124`  
**Arreglo:** Si `InventoryManager` es null o el ítem no está aún, registrar un intento pendiente y reintentar en el siguiente `Start()`/`Update()`, y mostrar un mensaje de "entrega en camino, espera a retirarla en Paquetes".

### A-3 — `AdvanceStep()` acepta saltos de paso no secuenciales
**Escenario:** Un evento de juego (por ejemplo `OnCustomerServed`) se dispara cuando `currentStep` es `CookFirstDish` y se llama a `AdvanceStep(ServeCustomer)`, saltando la validación de que se haya cocinado realmente. `nextStep <= currentStep` solo protege contra retroceso, no contra saltos adelante.  
**Archivo:línea:** `Assets/_Projet/Scripts/Managers/TutorialManager.cs:170-185`  
**Arreglo:** En `AdvanceStep()` exigir `nextStep == currentStep + 1` (o `nextStep == TutorialStep.Completed` desde el paso 4); rechazar cualquier otro valor con `Debug.LogWarning` y no avanzar.

---

## Media (máx. 10)

### M-1 — `GetMessageForStep(ServeCustomer)` accede a `RestaurantOperatingManager.Instance` sin garantizar que exista en el momento del mensaje
**Escenario:** Al mostrar el mensaje del paso 2, si `RestaurantOperatingManager` aún no se ha inicializado (`null`), se omite el aviso de "toca CERRADO para abrir" y el jugador puede no saber cómo abrir el restaurante para servir.  
**Archivo:línea:** `Assets/_Projet/Scripts/Managers/TutorialManager.cs:223-226`  
**Arreglo:** Mantener la comprobación null existente y, cuando `restaurant == null`, añadir el texto de apertura por defecto (`"Si está cerrado, toca CERRADO para abrir. "`) para no dejar al jugador sin instrucción.

### M-2 — `GetMessageForStep(ExplainMarketAndFarming)` depende de `CityAccessConfig` que por defecto está bloqueado
**Escenario:** Paso 3. Con `CityAccessConfig.mode == Bloqueada` (valor por defecto, sin asset en Resources), el mensaje dice "Usa la tienda del teléfono para reponer ingredientes" en lugar de "puestos de la villa". Es informativo, pero confunde al jugador que busca puestos inexistentes en una ciudad cerrada.  
**Archivo:línea:** `Assets/_Projet/Scripts/Managers/TutorialManager.cs:227-230`; `Assets/_Projet/Scripts/Core/CityAccessConfig.cs:40`  
**Arreglo:** Añadir una nota al mensaje cuando la ciudad está bloqueada: `"(La ciudad está cerrada; usa la tienda del teléfono)"`.

### M-3 — `Start()` de `TutorialManager` depende de `SaveManager.Instance` y puede no sincronizar PlayerPrefs a tiempo
**Escenario:** Si `TutorialManager.Start()` se ejecuta antes de que `SaveManager` tenga `CurrentSave` asignado, `save` es null y el bloque `if (save != null)` no se ejecuta; solo se revisa PlayerPrefs en el `else if` (línea 88). En ciertos ordenes de inicialización de escena, el tutorial puede reactivarse tras haberse completado.  
**Archivo:línea:** `Assets/_Projet/Scripts/Managers/TutorialManager.cs:70-97`  
**Arreglo:** Mover la lectura de PlayerPrefs fuera del `if (save != null)` para que se evalúe siempre, y forzar `PlayerPrefs.Save()` tras sincronizar el estado inicial.

---

## Baja (máx. 10)

### B-1 — Paridad PC/táctil/gamepad: clic de ratón sobre UI no siempre se filtra para interacción en el mundo
**Escenario:** En PC, `HandleMouseInput()` comprueba `pointerOverUI` solo para el pan de cámara (línea 512), pero un clic sobre un botón de UI puede traspasar y disparar `HandleTap()` en el mundo del restaurante.  
**Archivo:línea:** `Assets/_Projet/Scripts/Input/TouchInputManager.cs:508-519`  
**Arreglo:** En `HandleMouseInput()`, si `pointerOverUI` es true, retornar sin procesar taps de mundo (igual que hace `ProcessSingleTouch` con `isOverUI`).

### B-2 — `CompleteTutorial()` otorga recompensa aunque los managers de economía/progresión sean null
**Escenario:** Si `EconomyManager.Instance` o `ProgressionManager.Instance` son null al completar, las monedas y XP se pierden silenciosamente sin aviso al jugador.  
**Archivo:línea:** `Assets/_Projet/Scripts/Managers/TutorialManager.cs:238-248`  
**Arreglo:** Registrar `Debug.LogWarning` cuando `eco` o `prog` sean null y aplazar la recompensa hasta que estén disponibles, o persistirla como "recompensa pendiente" en el save.

### B-3 — `StartNewGame()` no resetea `tutorialStep`/`tutorialCompleted` explícitamente en `SaveData`
**Escenario:** Al crear una partida nueva, `CreateDefaultSave()` no inicializa `tutorialStep` ni `tutorialCompleted`; dependen del valor por defecto del struct (0/false). Funciona, pero es frágil si `SaveData` cambia sus defaults en el futuro.  
**Archivo:línea:** `Assets/_Projet/Scripts/Save/SaveManager.cs:1226-1254` y `:1195-1224`  
**Arreglo:** Asignar explícitamente `currentSaveData.tutorialStep = 0` y `currentSaveData.tutorialCompleted = false` en `CreateDefaultSave()`.

---

## Checklist por paso de tutorial (verificación de diseño)

| Paso | Instrucción clara UI | Táctil / Teclado / Gamepad | No depende ciudad | No depende aparatos ausentes en KitchenLayoutPlan | No requiere dinero insuficiente | Guardar y salir a mitad permite retomar |
|------|---------------------|---------------------------|-------------------|--------------------------------------------------|----------------------------------|------------------------------------------|
| 0 HarvestFirstCrop | ✅ (mensaje según huerto) | ✅ (tapar planta / teléfono) | ⚠️ si ciudad cerrada y sin teléfono | ✅ (stove/huerto en plan o teléfono) | ✅ (teléfono puede tener costo) | ✅ (`SaveProgress` en cada avance) |
| 1 CookFirstDish | ✅ | ✅ (tocar cocina) | ✅ | ✅ (`stove_01` está en `StarterFurnitureIDs`) | ✅ | ✅ |
| 2 ServeCustomer | ✅ | ✅ (tomar pedido, servir, cobrar) | ✅ | ✅ (mesas en comedor) | ✅ | ✅ |
| 3 ExplainMarketAndFarming | ✅ (varía según ciudad) | N/A (informativo) | ⚠️ mensaje confuso si ciudad cerrada | N/A | N/A | ✅ |
| 4 ExplainQuestsAndFinish | ✅ | ✅ | ✅ | N/A | N/A | ✅ |

---

## Conclusión

Los hallazgos más críticos son **C-1** y **C-2** (salto de pasos y recompensa sin cumplir tutorial) y **A-1** (dead end de ciudad cerrada + tutorial incompleto). Se recomienda corregir estos tres antes del lanzamiento, seguidos de **A-2** y **A-3** para evitar avance silencioso y saltos de secuencia. Los hallazgos Media y Baja son de ajuste de mensajes y robustez de inicialización.

**Archivo de destino del informe (solo creación, sin sobrescribir nada más):**  
`Reports/L4_12/AGY/AUDIT_TUTORIAL_FLUJO.md`

---