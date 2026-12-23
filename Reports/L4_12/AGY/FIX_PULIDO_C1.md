# FIX_PULIDO_C1.md — Pulido C: anuncio de receta repetida y volumen de Radio en pausa

- **Fecha:** 22-12-2026
- **Modo:** estático. **No se ejecutó Unity.** Sin Git (commit/push/reset/checkout/clean/stash/add), sin borrar archivos, sin instalar paquetes, sin tocar arte, escenas, `QuestSO` original, `SaveData.cs` ni fórmulas de precios/tiempos.
- **Base leída:** `AGENTS.md`, `Reports/L4_12/PENDIENTES_LANZAMIENTO.md` (sección C), `Reports/L4_12/AGY/AUDIT_PROGRESION.md` (H-05), `AUDIT_AUDIO_AJUSTES.md` (A3/A4), `FIX_AUDIO4.md`, `REV_AUDIO.md`, y el código citado.
- **Archivos editados (código):**
  - `Assets/_Projet/Scripts/UI/PhoneUIController.Missions.cs`
  - `Assets/_Projet/Scripts/UI/PhoneUIController.Apps.cs`
  - `Assets/_Projet/Scripts/UI/PauseMenuUI.cs`
- **Archivo escrito (documentación):** `Reports/L4_12/AGY/FIX_PULIDO_C1.md` (este informe).
- **No tocados** (ocupados por otros agentes): `CustomerController.cs`, `CustomerManager.cs`, `RestaurantBootstrap.cs`, `PreservationManager.cs`, `CookingStation.cs`, `QuestManager.cs`, `RecipeMasteryManager.cs`, `PrologueVisualController.cs` (solo se leyeron `QuestManager.cs` y `RecipeManager.cs` como evidencia). Tampoco se tocaron `CustomRadioManager.cs`, `SaveData.cs`, escenas ni tests.

---

## Tarea 1 · No anunciar como nueva una receta ya conocida al cobrar encargos

### Verificación previa (código real, no supuesto)

- `PhoneUIController.Missions.cs:821-840` es el único punto que invoca el resumen: el botón **Cobrar** llama a `QuestManager.CompleteQuest(quest)` y después a `ShowMissionRewardSummary(data, quest)`.
- `QuestManager.cs:1439-1443` desbloquea la receta dentro de `CompleteQuest` (`RecipeManager.Instance.UnlockRecipe(visibleReward.recipeID)`).
- Por eso, comprobar `IsRecipeUnlocked` **dentro** del resumen siempre daría `true` después del cobro: el estado debía capturarse **antes** de completar la misión.
- Causa confirmada en `AUDIT_PROGRESION.md` H-05: las recetas de los arcos `quest_*_01` ya se auto-desbloquean por nivel antes de poder aceptar el arco, así que el aviso era redundante y engañoso.

### Cambios aplicados

- `PhoneUIController.Missions.cs:445-457` — nuevo helper `IsRecipeRewardAlreadyUnlocked(QuestSO)`:
  - Resuelve la receta visible con `QuestManager.ResolveVisibleRecipeReward` (misma regla que el cobro, incluida la redirección de gemelas ocultas).
  - Consulta `RecipeManager.Instance.IsRecipeUnlocked(recipeID)` o, si no hay manager, la lista `SaveManager.Instance.CurrentSave.unlockedRecipes` del guardado (solo lectura).
- `PhoneUIController.Missions.cs:828-838` — en el botón Cobrar se captura `recipeAlreadyUnlocked` **antes** de `CompleteQuest` y se pasa al resumen.
- `PhoneUIController.Missions.cs:460` / `482-488` — `ShowMissionRewardSummary(..., bool recipeAlreadyUnlocked = false)`; la línea «Receta desbloqueada: …» solo se dibuja si la receta **no** estaba desbloqueada antes. El parámetro es opcional para conservar compatibilidad de llamadas (no hay llamadores en tests ni en otros archivos: grep de `ShowMissionRewardSummary` = 2 coincidencias, ambas en el mismo archivo).
- Se añadió una guarda `visibleReward != null` antes de leer `recipeName` (evita un `NullReferenceException` latente si una receta oculta no tiene gemela visible).

### Pruebas revisadas (grep en `Assets/_Projet/Scripts/Core/Editor/`)

- `PhoneMissionsTabEditModeTests.cs:228-271` pulsa Cobrar y solo exige que exista `QuestRewardSummary`; la misión de prueba no define `unlockedRecipeReward`, así que `IsRecipeRewardAlreadyUnlocked` retorna `false` de inmediato y el resumen sigue apareciendo igual.
- No existe ninguna aserción sobre el texto «Receta desbloqueada» ni sobre la firma del resumen. `Recetas2EditModeTests.cs:218-234` prueba `ResolveVisibleRecipeReward`, que no se modificó.

---

## Tarea 2 · Volumen de Radio Elqui en pausa y en Ajustes del teléfono

### Verificación previa

- La referencia `PauseMenuUI.cs:301-304` del informe de pendientes quedó **obsoleta**: en el archivo actual esas líneas son los botones de ajustes táctiles/pantalla completa. `PauseMenuUI` no tenía **ningún** control de audio (grep de `Volumen|Volume|Mute` = 0 coincidencias), tal como registra `AUDIT_AUDIO_AJUSTES.md` A3.
- `PhoneUIController.Apps.cs:540-549` solo tenía el deslizador «Música» (BGM del juego); el de la radio no existía (`AUDIT_AUDIO_AJUSTES.md` A4).
- La radio ya tiene volumen y persistencia propios: `CustomRadioManager.cs:48` (`VDC_RadioVolume`), `:58` (`Volume`), `:190` (lectura al arrancar) y `:692-703` (`SetVolume` aplica a la fuente y guarda en `PlayerPrefs`). No se usó `SaveData` (R29).

### Cambios aplicados

- `PauseMenuUI.cs:305-309` — dentro del modal de pausa, dos filas compactas de audio: **«Música»** y **«Radio»**, cada una con etiqueta de porcentaje y deslizador (fuente 16, R28).
- `PauseMenuUI.cs:677-706` — `CreateVolumeRow(...)`: etiqueta + deslizador, con etiqueta de mínimo 140 px y actualización del porcentaje al arrastrar.
- `PauseMenuUI.cs:708-765` — `CreateVolumeSlider(...)`: pista/carril/asa construidos por código (mismo patrón visual que el slider del teléfono), `raycastTarget` desactivado en las imágenes decorativas.
- `PauseMenuUI.cs:767-784` y `:811` — `SyncVolumeControls()` refresca ambos deslizadores con el volumen vigente al abrir la pausa (también si cambió desde el teléfono).
- `PhoneUIController.Apps.cs:551-558` — nuevo deslizador **«Radio»** justo debajo del de Música en la app Ajustes; la tarjeta de audio sube de 196 a 272 px para que las 7 filas (encabezado + 3 etiquetas + 3 sliders) quepan con su padding.
- `PhoneUIController.Apps.cs:28` y `:694-718`:
  - `RadioVolumePrefsKey = "VDC_RadioVolume"` (misma clave que la radio).
  - `GetSavedRadioVolume()`: prefiere `CustomRadioManager.Instance.Volume`; sin radio viva cae a `PlayerPrefs`.
  - `SetRadioVolumeSetting(float)`: con radio viva delega en `CustomRadioManager.SetVolume` (que aplica y persiste); sin radio, guarda en `PlayerPrefs` solo en ejecución real (misma guarda que `SetVolume`, para no contaminar los tests EditMode).
- Se evitó la ambigüedad de nombres: `VillaDelChef.Narrative` también define un `CustomRadioManager`, por lo que en `PhoneUIController.Apps.cs` se referencia `VillaDelChef.Phone.CustomRadioManager` con nombre completo en lugar de añadir el `using` del espacio de nombres.
- Presupuesto de altura del modal de pausa: contenido útil = 392 px; 4 botones (208) + 2 filas (88) + 5 separaciones (70) = 366 px. No se agrandó el modal.

### Pruebas revisadas (grep en `Assets/_Projet/Scripts/Core/Editor/`)

- `AudioRevisionEditModeTests.cs:40-145`: añade `PauseMenuUI` en EditMode y llama por reflexión a `Pause/ReleasePause` **sin** `Start()`/`BuildUI()`; los campos nuevos quedan `null` y `SyncVolumeControls()` no hace nada. No se alteró ninguna firma existente.
- `OwnerDecisionsEditModeTests.cs:176-238`: igual, `Pause/Resume` sin `BuildUI`; solo verifica pausa de pista y conservación de volúmenes de `SaveData` (no se escriben desde el menú al abrir/cerrar).
- `UiCocinaHudFixEditModeTests.cs:149-158`: invoca `BuildUI` y solo comprueba la reserva del botón PAUSA; los helpers nuevos son null-safe en EditMode (`SaveManager`, `AudioManager` y `CustomRadioManager` pueden no existir).
- `PhoneAppsV2EditModeTests.cs:196-239`: sigue encontrando `MusicVolumeSlider` y `SfxVolumeSlider`; añadir `RadioVolumeSlider` no cambia esas aserciones.
- `PhoneLauncherHomeEditModeTests.cs:180-181` y `PhoneAppsCaptureRunner.cs`: solo verifican el encabezado AJUSTES y capturas; sin conteos de hijos.
- `AudioVolumePersistenceEditModeTests.cs:169-197`: usa los métodos estáticos de música/efectos, que quedaron intactos.

---

## Observaciones no corregidas (fuera de alcance o preexistentes)

1. **`CodexPlayModeUat.cs:461-475` espera `PauseModal` de 580×540** y el modal ya medía 580×560 antes de esta tarea. No se tocó el tamaño; la discrepancia es previa y no la introduce este cambio.
2. **Clave `VDC_RadioVolume` duplicada**: `CustomRadioManager.cs:48` la declara privada y `PhoneUIController.Apps.cs:28` la replica para el fallback sin radio. Lo ideal sería exponer una única constante pública desde `CustomRadioManager`, pero ese archivo no estaba en la lista editable de esta tarea.
3. **Sin encabezado «AUDIO» en el modal de pausa** para no exceder el alto disponible del contenido (392 px); las filas «Música» y «Radio» son autoexplicativas.
4. **No se añadió botón de silencio** (mute) por cambio mínimo; el deslizador permite bajar a 0.
5. **No compilado ni ejecutado** (según instrucción: Unity lo corre el otro agente).

---

## Validación estática realizada

- `ShowMissionRewardSummary`: 2 coincidencias, definición y llamada, ambas en `PhoneUIController.Missions.cs`; ningún test lo usa por reflexión.
- `GetSavedRadioVolume` / `SetRadioVolumeSetting` / `RadioVolumePrefsKey`: solo definiciones en `PhoneUIController.Apps.cs` y llamadas en `PauseMenuUI.cs`; sin duplicados en otras parciales.
- `CreateVolumeRow` / `IsRecipeRewardAlreadyUnlocked`: sin colisiones de nombre en el proyecto.
- `CustomRadioManager.Volume` y `SetVolume` son públicos; no se modificó `CustomRadioManager.cs` ni `SaveData.cs`.
- Lectura posterior de todas las secciones editadas para verificar llaves, tipos y que ningún parámetro `out` se capture dentro de un lambda (se usa una variable local).
- **No compilado ni ejecutado** en Unity.
