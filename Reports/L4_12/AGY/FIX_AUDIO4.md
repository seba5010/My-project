# FIX_AUDIO4.md — Cierre de audio L4_12 (F5 pitch; estado de F3, F4, F8, F11, F12)

- **Fecha:** 22-12-2026
- **Base leída:** `AGENTS.md`, `Reports/L4_12/AGY/AUDIT_AUDIO.md`, `Reports/L4_12/AGY/FIX_AUDIO.md`, `Reports/L4_12/AGY/FIX_AUDIO2.md`.
- **Modo:** estático. **No se ejecutó Unity.** Sin Git (commit/push/reset/checkout/clean/stash/add), sin borrar archivos, sin instalar paquetes, sin tocar escenas, arte, `QuestSO`, `SaveData.cs` ni fórmulas de precios/tiempos.
- **Archivos editados (código):**
  - `Assets/_Projet/Scripts/Managers/AudioManager.cs`
  - `Assets/_Projet/Scripts/Restaurant/DoorController.cs`
- **Archivo escrito (documentación):** `Reports/L4_12/AGY/FIX_AUDIO4.md` (este informe).
- **No tocados** (ocupados por otros agentes): `SaveData.cs`, `SaveManager.cs`, `DeliveryCounter.cs`, `KitchenActor.cs`, `WorkerController.cs`, `QuestManager.cs`, `CustomerController.cs`, `CustomerManager.cs`, `RestaurantBootstrap.cs`, `HUDController.cs`, `PauseMenuUI.cs`, `TutorialUI.cs`, `SafeAreaFitter.cs`.

---

## Verificación previa (estado real de cada hallazgo en el código, no se asumió nada)

| ID | Estado encontrado | Evidencia |
|---|---|---|
| F3 | **Parcialmente cerrado.** La persistencia y lectura del volumen de radio ya existen (hechas en `FIX_AUDIO2`). Sigue sin control en la UI de producción. | `Phone/CustomRadioManager.cs:49` (`RadioVolumePrefsKey`), `:187` (lectura `PlayerPrefs`), `:688-699` (`SetVolume` con guardado). Grep de `SetVolume(` en producción: sin llamadores (solo el test `Core/Editor/PhoneMusicTests.cs`). |
| F4 | **Cerrado** (ya sin suelo 0.05). | `Phone/CustomRadioManager.cs:582` → `radioSource.volume = radioVolume;`. Grep de `Mathf.Max(0.05f, radioVolume)`: 0 coincidencias. |
| F5 | **Abierto**: se había perdido la micro-variación de pitch de las puertas. | Antes: `DoorController.cs` llamaba a `PlayDoorOpen()/PlayDoorClose()` sin pitch; `AudioManager.PlaySFX` no tenía variante con pitch. |
| F8 | **Abierto por falta de assets.** El cableado por código ya existe, pero los 6 clips siguen sin archivo. | `AudioManager.cs:216-221` carga `SFX/dawn_chorus`, `day_start`, `noon_bells`, `sunset_call`, `night_fall`, `night_deep`; glob de esos 6 `.wav` en `Assets/_Projet/**`: **0 archivos**. |
| F11 | **Cerrado** por respaldo de código (sin tocar `03_Prologue.unity`). | `AudioManager.cs:225-234` completa `backgroundMusic` con `Resources.Load` + `AssetDatabase` (solo Editor). |
| F12 | **Cerrado** (en `SaveManager`, tarea previa). | `Save/SaveManager.cs:1205-1206` llama a `AudioManager.ExistingInstance?.SetMusicVolume/SetSFXVolume(currentSaveData.musicVolume/sfxVolume)` tras `ResetSaveData()`. |

**Uso de firmas en `Assets/_Projet/Scripts/Core/Editor/` (grep previo):**
- `PlaySFX`, `PlayDoorOpen`, `PlayDoorClose`, `PlayTouchPop`, `PauseSFX`, `ResumeSFX`: **0 referencias** en `Core/Editor`. Los cambios (solo parámetros opcionales/sobrecarga) no rompen ningún test.
- `AudioSource`: los tests crean `musicSource`/`sfxSource` con `AddComponent<AudioSource>()` (`AudioVolumePersistenceEditModeTests.cs:73-74`, `PhoneAppsV2EditModeTests.cs:200-201`, `OwnerDecisionsEditModeTests.cs:184,221`) y no afirman nada sobre el número de fuentes del GameObject, así que la fuente auxiliar añadida en tiempo de ejecución no afecta aserciones.

---

## Cambios aplicados (`archivo:línea` actual)

### F5 — Micro-variación de pitch recuperada, sin romper ninguna llamada

- `AudioManager.cs:401-433` — nueva sobrecarga opcional:
  ```csharp
  public void PlaySFX(AudioClip clip, float volume, float pitch)
  ```
  Implementación:
  - `pitch ≈ 1` → delega en `PlaySFX(clip, volume)` original (conducta idéntica para todos los llamadores existentes).
  - Con pitch distinto crea, la primera vez, una `AudioSource` auxiliar (`pitchedSfxSource`, `:405`) en el mismo GameObject del `AudioManager`: `playOnAwake = false`, `loop = false`, `spatialBlend = 0`, `ignoreListenerPause = false` (así respeta `AudioListener.pause` del backgrounding F1).
  - Espeja el volumen del canal: `pitchedSfxSource.volume = sfxSource.volume` (el pitch no evade el ajuste de Efectos), recorta el pitch a `[0.5, 2]` y usa `PlayOneShot`.
  - Se usa una fuente aparte porque `PlayOneShot` no acepta pitch por llamada y cambiar el `pitch` del `sfxSource` principal alteraría también los efectos ya en reproducción.
- `AudioManager.cs:494-495` — las firmas de puerta ganan un parámetro opcional (compatible con todos los llamadores):
  ```csharp
  public void PlayDoorOpen(float volume = 0.9f, float pitch = 1f) => PlaySFX(doorOpenSFX, volume, pitch);
  public void PlayDoorClose(float volume = 0.8f, float pitch = 1f) => PlaySFX(doorCloseSFX, volume, pitch);
  ```
- `DoorController.cs:269` y `:287` — se pasa la variación que existía antes de F5:
  ```csharp
  ...ExistingInstance?.PlayDoorOpen(pitch: Random.Range(0.96f, 1.04f));
  ...ExistingInstance?.PlayDoorClose(pitch: Random.Range(0.96f, 1.04f));
  ```
- `AudioManager.cs:343-356` — `PauseSFX()`/`ResumeSFX()` pausan y reanudan también `pitchedSfxSource` (si existe), para que la pausa del menú (F2) siga cubriendo todos los SFX.

**Compatibilidad:** la sobrecarga de 3 argumentos no tiene valores por defecto propios (`pitch` es obligatorio en ella), por lo que las llamadas existentes de 1 o 2 argumentos siguen resolviendo a la firma original sin ambigüedad. El parámetro `pitch` de `PlayDoorOpen/PlayDoorClose` es opcional, así que cualquier llamada previa compila igual.

---

## Pendientes (documentados, no corregibles con los archivos permitidos)

1. **F8 — faltan los 6 clips ambientales:** `dawn_chorus.wav`, `day_start.wav`, `noon_bells.wav`, `sunset_call.wav`, `night_fall.wav`, `night_deep.wav` en `Assets/_Projet/Resources/SFX/`. El código ya los busca (`AudioManager.cs:216-221`); sin los archivos `PlayAmbientEvent` no suena. Crear audio queda fuera de esta tarea (autoría de audio/asset nuevo).
2. **F3 — control de volumen de Radio Elqui en la UI:** la persistencia existe, pero el deslizador «Música» del teléfono solo controla el BGM (`AudioManager.musicSource`). Enlazar un control de Radio Elqui a `CustomRadioManager.SetVolume` requiere tocar `PhoneUIController.Apps.cs`/`RadioUI.cs` (fuera del alcance indicado). R29 se respeta: no se tocó `SaveData.cs` ni `RadioElqui/musica_usuario.json`.
3. **F5 (borde):** si un test aislado abriera una puerta sin ningún `AudioManager` en escena, `ExistingInstance` es `null` y no suena (igual que antes de este cambio).
4. **F5 (pausa en segundo plano con menú abierto):** `pitchedSfxSource` queda cubierta por `AudioListener.pause` durante el backgrounding, pero no se re-pausa explícitamente en la rama `MenuPaused` de `ResumeAudioFromBackground`; un SFX de puerta que estuviera sonando exactamente en ese instante podría reanudarse. Caso límite, no corregido para mantener el cambio mínimo.

---

## Validación estática realizada

- Lectura posterior de las secciones editadas en `AudioManager.cs` y `DoorController.cs`.
- `DoorController.cs` no tiene `using System;`, por lo que `Random` resuelve a `UnityEngine.Random` (variación de tono, no aleatoriedad de sistema).
- Grep de `PlayDoorOpen`/`PlayDoorClose`: definiciones en `AudioManager.cs:494-495` y llamadas en `DoorController.cs:269,287` (más un comentario en `:42`); sin otros llamadores que cambien de conducta.
- Grep de `PlaySFX(...)` de 3 argumentos: solo la nueva variante y las expresiones de puerta.
- `Mathf.Max(0.05f, radioVolume)`: 0 coincidencias (F4 sigue cerrado).
- Glob de los 6 WAV ambientales: 0 archivos (F8 sigue abierto por assets).
- **No compilado ni ejecutado** (según instrucción: Unity lo corre el otro agente).
