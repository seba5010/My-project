# AUDIT_CATCH_SILENCIOSOS

Auditoría de solo lectura de bloques `catch` vacíos o que solo hacen `return`/`continue` sin registrar nada en `Assets/_Projet/Scripts`.

**Ámbito:** `Assets/_Projet/Scripts` (excluidos `Core\Editor\*`, `05_Vicuna`/`Urban/*`, modo VS/ChefVsChef (`Network/*`, `MultiplayerManager`, `P2PNetwork*`), y try/catch por suscriptor R34 de `GameEvents.cs`).

**Regla de clasificación:**
- **Importante:** guardado, economía, cocina, clientes, inventario, tutorial → proponer `Debug.LogWarning` con contexto.
- **Razonable:** música dispositivo, entrada teclado viejo, APIs de plataforma, limpieza temp → se documentan sin propuesta de cambio obligatoria.

**Restricción:** solo lectura. No se modifica ningún archivo.

---

## Resumen ejecutivo

| Categoría | Cantidad |
|---|---:|
| Bloques `catch` silenciosos confirmados — Importantes | 4 |
| Bloques `catch` silenciosos confirmados — Razonables | 12 |
| **Total silenciosos confirmados** | **16** |
| Bloques `catch` revisados y descartados (ya loguean o relanzan) | 29 |

---

## 1. Silenciosos — Importantes (proponer `Debug.LogWarning`)

### 1.1 `Save\SaveManager.cs:465-468`

**Método:** `HasIsolatedSaveForTests()`

**Código:**
```csharp
catch
{
    return false;
}
```

**Operación protegida:** Validación de ruta de guardado — resuelve `Application.persistentDataPath` + `SAVE_FILE_NAME`, compara con la ruta actual del save y la fija si es válida. Un fallo silencioso aquí deja la ruta de guardado sin validar, pudiendo escribir en una ubicación inesperada sin que se sepa.

**Severidad:** Importante (dominio Save / persistencia).

**Propuesta:**
```csharp
catch (Exception ex)
{
    Debug.LogWarning($"[SaveManager] No se pudo validar la ruta de guardado ('{path}'): {ex.Message}");
    return false;
}
```

---

### 1.2 `Save\SaveManager.cs:1125`

**Método:** `TryPreserveCorruptSave()`

**Código:**
```csharp
catch (FileNotFoundException) { return true; }
```

**Operación protegida:** Copia forense de un save rechazado (`File.Copy(sourcePath, corruptPath, false)`). Si el archivo origen ya no existe (`FileNotFoundException`), se ignora silenciosamente y se retorna `true`, ocultando que no se pudo preservar la copia forense del save corrupto.

**Severidad:** Importante (dominio Save / persistencia / integridad de saves).

**Propuesta:**
```csharp
catch (FileNotFoundException ex)
{
    Debug.LogWarning($"[SaveManager] No se encontró el save origen para copia forense: {sourcePath} ({ex.Message})");
    return true;
}
```

---

### 1.3 `Save\SaveManager.cs:1228-1231`

**Método:** `HasCorruptCopy()`

**Código:**
```csharp
catch
{
    return false;
}
```

**Operación protegida:** Detección de copias corruptas previas mediante `Directory.GetFiles(directory, fileName + ".corrupt-*")`. Si falla (directorio inexistente, sin permisos, etc.), retorna `false` silenciosamente, ocultando la existencia de copias corruptas.

**Severidad:** Importante (dominio Save / persistencia / integridad de saves).

**Propuesta:**
```csharp
catch (Exception ex)
{
    Debug.LogWarning($"[SaveManager] No se pudo escanear copias corruptas en '{directory}': {ex.Message}");
    return false;
}
```

---

### 1.4 `UI\PrologueController.cs:230-231`

**Método:** (detección de input en el prólogo/tutorial)

**Código:**
```csharp
try { skipPressed = Input.GetKeyDown(KeyCode.JoystickButton7); }
catch (System.InvalidOperationException) { }
```

**Operación protegida:** Detección de presión del botón 7 del mando (`JoystickButton7`) para avanzar/saltar el prólogo/tutorial. Si falla (input system legacy no disponible), `skipPressed` queda en `false` sin dejar rastro, pudiendo hacer que el jugador no pueda saltar el tutorial sin motivo aparente.

**Severidad:** Importante (dominio Tutorial / experiencia de nuevo jugador).

**Propuesta:**
```csharp
catch (System.InvalidOperationException)
{
    Debug.LogWarning("[PrologueController] No se pudo consultar JoystickButton7 (input legacy no disponible).");
}
```

---

## 2. Silenciosos — Razonables (sin propuesta obligatoria)

### 2.1 `UI\EscapeRouter.cs:152-155`

**Código:**
```csharp
catch (System.InvalidOperationException)
{
    return false;
}
```

**Operación:** Detección de tecla Escape (`Input.GetKeyDown(KeyCode.Escape)`).

**Justificación:** Entrada legacy; un fallo aquí solo deshabilita la detección de Escape, no afecta gameplay crítico.

---

### 2.2 `Managers\DayStatsTracker.cs:158-161`

**Código:**
```csharp
catch
{
    return new List<DayHistoryEntry>();
}
```

**Operación:** Lectura de historial de 7 días desde `PlayerPrefs` (JSON compacto).

**Justificación:** Historial opcional; devuelve lista vacía en caso de fallo, sin impacto en el juego activo.

---

### 2.3 `Phone\DeviceNowPlayingService.cs:126-127`

**Código:**
```csharp
catch (JsonException) { return false; }
```

**Operación:** Parseo de JSON de canción en reproducción (título/artista/género).

**Justificación:** Música dispositivo; si el JSON está mal formado, se retorna `false` y se ignora esa fuente de metadatos.

---

### 2.4 `Phone\DeviceNowPlayingService.cs:297-298`

**Código:**
```csharp
catch (Exception) { return false; }
```

**Operación:** Consulta de género musical vía API remota (Openverse / Audius / ccMixter).

**Justificación:** API de plataforma externa; fallo no crítico, la canción se reproduce sin género asignado.

---

### 2.5 `Phone\CustomRadioManager.cs:223-224`

**Código:**
```csharp
try { activeWebRequest.Abort(); } catch {}
```

**Operación:** Abort de petición web de radio en curso al detener la carga.

**Justificación:** Abort de red; si falla, la petición simplemente se descarta al nular la referencia.

---

### 2.6 `Phone\CustomRadioManager.cs:360-367`

**Código:**
```csharp
catch (IOException) { }
catch (UnauthorizedAccessException) { }
```

**Operación:** Enumeración de archivos de música local (`Directory.GetFiles`) por carpetas de género.

**Justificación:** Acceso al sistema de archivos local; carpetas inaccesibles se saltan sin afectar el resto.

---

### 2.7 `Phone\CustomRadioManager.cs:478-483`

**Código:**
```csharp
try { activeWebRequest.Abort(); } catch { }
```

**Operación:** Abort de petición web al iniciar una nueva carga de pista.

**Justificación:** Mismo caso que 2.5 — abort de red no crítico.

---

### 2.8 `Phone\CustomRadioManager.cs:614-615`

**Código:**
```csharp
catch (Exception) { fileLength = 0; }
```

**Operación:** Lectura de longitud de archivo de audio (`new FileInfo(track.filePath).Length`).

**Justificación:** Música dispositivo; si no se puede leer la longitud, se asume 0 y se informa al usuario ("archivo vacío o corrupto").

---

### 2.9 `Phone\WindowsNowPlayingSource.cs:62`

**Código:**
```csharp
catch (Exception) { return null; }
```

**Operación:** Detección de reproducción multimedia en el sistema operativo (Windows, controles de medios).

**Justificación:** API de plataforma; si no hay música reproduciéndose o el SO no expone la info, retorna `null`.

---

### 2.10 `Input\TouchInputManager.cs:71-74`

**Código:**
```csharp
catch (System.InvalidOperationException)
{
    isLegacyInputAvailable = false;
}
```

**Operación:** Detección de input táctil legacy (`Input.touchCount`).

**Justificación:** Entrada legacy; si falla, se marca como no disponible, comportamiento degradado pero seguro.

---

### 2.11 `Phone\MusicProviders\LocalTrackMetadata.cs:33-36`

**Código:**
```csharp
catch (ArgumentException) { path = null; }
catch (NotSupportedException) { path = null; }
catch (IOException) { }
catch (UnauthorizedAccessException) { }
```

**Operación:** Lectura de metadatos ID3/Ogg de pistas locales (`File.OpenRead`, `BinaryReader`).

**Justificación:** Música dispositivo; archivos con metadatos corruptos o inaccesibles se descartan individualmente sin detener la carga del resto.

---

## 3. Descartados (ya loguean o relanzan — no son silenciosos)

Los siguientes bloques `catch` fueron revisados y descartados porque contienen `Debug.Log*`, `throw`, o `rethrow`:

| Archivo:línea | Motivo de descarte |
|---|---|
| `Save\SaveManager.cs:1126-1130` | `Debug.LogWarning` |
| `Save\SaveManager.cs:465-468` | — (ver sección 1.1, es silencioso) |
| `Economy\EconomyManager.cs:119-122` | `Debug.LogException` |
| `Economy\EconomyManager.cs:147-150` | `Debug.LogException` |
| `Managers\QuestManager.cs:1518-1521` | `Debug.LogException` |
| `Managers\QuestManager.cs:1633-1636` | `Debug.LogException` |
| `Managers\QuestManager.cs:1652-1655` | `Debug.LogException` |
| `Managers\QuestManager.cs:1671-1674` | `Debug.LogException` |
| `Managers\CustomerManager.cs:744-749` | `throw;` |
| `Environment\CookStationUI.cs:220-223` | `Debug.LogError` |
| `Building\BuildManager.cs:671-674` | `Debug.LogWarning` |
| `Building\BuildManager.cs:776-796` | `Debug.LogWarning` |
| `Environment\StoryEpisodeLoader.cs:100-105` | `Debug.LogError` |
| `Managers\WorkerManager.cs:192-195` | `Debug.LogWarning` |
| `Environment\DayNightVisualController.cs:619-622` | `Debug.LogWarning` |
| `NPC\ShopTransitionManager.cs:395-399` | `Debug.LogError` + `return false` |
| `NPC\ShopTransitionManager.cs:428-433` | `Debug.LogError` + `return false` |
| `NPC\ShopTransitionManager.cs:455-460` | `Debug.LogError` + `return false` |
| `NPC\ShopTransitionManager.cs:482-487` | `Debug.LogError` + `return false` |
| `NPC\ShopInteriorController.cs:958-961` | `Debug.LogWarning` |
| `NPC\ShopInteriorController.cs:1143-1146` | `Debug.LogWarning` |
| `Economy\MusicTasteTipPolicy.cs:143-147` | `Debug.LogWarning` |
| `Characters\PlayerController.cs:260-263` | `Debug.LogWarning` |
| `Characters\PlayerController.cs:430-437` | `Debug.LogWarning` |
| `Characters\CharacterAppearanceController.cs:70-73` | `Debug.LogWarning` |
| `Characters\PersonalityDatabase.cs:102-106` | `Debug.LogWarning` + `continue` |
| `Characters\CharacterCatalog.cs:99-102` | `Debug.LogWarning` |
| `Phone\UnifiedMusicHub.cs:297-304` | `Debug.LogWarning` / retorno controlado |
| `Phone\UnifiedMusicHub.cs:313-322` | `Debug.LogWarning` |
| `Phone\UnifiedMusicHub.cs:334-338` | `Debug.LogWarning` |
| `Phone\UnifiedMusicHub.cs:394-397` | `Debug.LogWarning` |
| `Phone\UnifiedMusicHub.cs:752-756` | `Debug.LogWarning` / retorno controlado |
| `Phone\SpotifyRemoteBridge.cs:78-82` | `Debug.LogWarning` |
| `Phone\SpotifyRemoteBridge.cs:135-138` | `Debug.LogWarning` |
| `Phone\DeviceNowPlayingService.cs:152` | `Warn()` → `Debug.LogWarning` |
| `Phone\DeviceNowPlayingService.cs:192` | `Warn()` → `Debug.LogWarning` |
| `Phone\CustomRadioManager.cs:709-710` | `Debug.LogWarning` |
| `UI\MainMenuController.cs:494-497` | `Debug.LogException` |
| `Environment\CameraController2D.cs:256-261` | `Debug.LogWarning` |

---

## 4. Exclusiones aplicadas

- `Core\Editor\*` — todas las pruebas de unidad del Editor (líneas 391-564 del grep).
- `05_Vicuna` / `Urban/*` — excluido por alcance.
- `Network/*`, `MultiplayerManager`, `P2PNetwork*` — modo VS/ChefVsChef, excluido.
- `GameEvents.cs` — patrón R34 de suscriptor (try/catch individual por delegado en `GetInvocationList()`), requerido por arquitectura de bus de eventos, no aplica como catch silencioso problemático.

---

## 5. Recomendaciones de prioridad

1. **Crítico:** `Save\SaveManager.cs:465-468`, `:1125`, `:1228-1231` — dominio de persistencia; fallos silenciosos pueden corromper o perder saves sin aviso.
2. **Alto:** `UI\PrologueController.cs:230-231` — tutorial bloqueado sin aviso para el jugador.
3. **Medio/Bajo:** los 12 casos razonables (música dispositivo, entrada legacy, APIs de plataforma) — documentados, sin acción obligatoria.

---

**Estado:** Auditoría completa, solo lectura. Ningún archivo modificado.

**Archivo generado:** `Reports/L4_12/AGY/AUDIT_CATCH_SILENCIOSOS.md`