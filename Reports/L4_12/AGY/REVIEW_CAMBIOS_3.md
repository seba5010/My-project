(node:5540) [DEP0190] DeprecationWarning: Passing args to a child process with shell option true can lead to security vulnerabilities, as the arguments are not escaped, only concatenated.
(Use `node --trace-deprecation ...` to show where the warning was created)
[codex] Starting Codex task thread.
[codex] Thread ready (01a295de-e8b6-7903-91c7-e704e8f4a546).
[codex] Turn started (01a295de-ee20-7682-a3ad-d32f94229695).
[codex] Assistant message captured: Haré la revisión estática sin ejecutar Unity. Como pediste solo lectura y prohibiste modifica...
[codex] Running command: "C:\\WINDOWS\\System32\\WindowsPowerShell\\v1.0\\powershell.exe" -Command "Get-Content Report...
[codex] Command completed: "C:\\WINDOWS\\System32\\WindowsPowerShell\\v1.0\\powershell.exe" -Command "Get-Content Report... (exit 0)
[codex] Running command: "C:\\WINDOWS\\System32\\WindowsPowerShell\\v1.0\\powershell.exe" -Command "Get-Content -Encod...
[codex] Command completed: "C:\\WINDOWS\\System32\\WindowsPowerShell\\v1.0\\powershell.exe" -Command "Get-Content -Encod... (exit 0)
[codex] Running command: "C:\\WINDOWS\\System32\\WindowsPowerShell\\v1.0\\powershell.exe" -Command 'Set-Location Asset...
[codex] Command completed: "C:\\WINDOWS\\System32\\WindowsPowerShell\\v1.0\\powershell.exe" -Command 'Set-Location Asset... (exit 0)
[codex] Running command: "C:\\WINDOWS\\System32\\WindowsPowerShell\\v1.0\\powershell.exe" -Command 'Set-Location Asset...
[codex] Command completed: "C:\\WINDOWS\\System32\\WindowsPowerShell\\v1.0\\powershell.exe" -Command 'Set-Location Asset... (exit 0)
[codex] Running command: "C:\\WINDOWS\\System32\\WindowsPowerShell\\v1.0\\powershell.exe" -Command 'Set-Location Asset...
[codex] Command completed: "C:\\WINDOWS\\System32\\WindowsPowerShell\\v1.0\\powershell.exe" -Command 'Set-Location Asset... (exit 0)
[codex] Running command: "C:\\WINDOWS\\System32\\WindowsPowerShell\\v1.0\\powershell.exe" -Command 'Set-Location Asset...
[codex] Command completed: "C:\\WINDOWS\\System32\\WindowsPowerShell\\v1.0\\powershell.exe" -Command 'Set-Location Asset... (exit 0)
[codex] Running command: "C:\\WINDOWS\\System32\\WindowsPowerShell\\v1.0\\powershell.exe" -Command 'Set-Location Asset...
[codex] Command completed: "C:\\WINDOWS\\System32\\WindowsPowerShell\\v1.0\\powershell.exe" -Command 'Set-Location Asset... (exit 0)
[codex] Running command: "C:\\WINDOWS\\System32\\WindowsPowerShell\\v1.0\\powershell.exe" -Command "rg -n 'namespace |...
[codex] Command completed: "C:\\WINDOWS\\System32\\WindowsPowerShell\\v1.0\\powershell.exe" -Command "rg -n 'namespace |... (exit 0)
[codex] Running command: "C:\\WINDOWS\\System32\\WindowsPowerShell\\v1.0\\powershell.exe" -Command 'Set-Location Asset...
[codex] Command failed: "C:\\WINDOWS\\System32\\WindowsPowerShell\\v1.0\\powershell.exe" -Command 'Set-Location Asset... (exit 1)
[codex] Assistant message captured: # REVIEW_CAMBIOS_3.md **Proyecto:** Villa del Chef **Fecha:** 20/12/2026 **Método:** revisión...
[codex] Turn completion inferred after the main thread finished and subagent work drained.
# REVIEW_CAMBIOS_3.md

**Proyecto:** Villa del Chef  
**Fecha:** 20/12/2026  
**Método:** revisión estática, exclusivamente de lectura.

## 1. Resumen ejecutivo

| Cambio | Responsable | Resultado |
|---|---|---|
| Recetario y estaciones | subq | Sin bugs confirmados. Riesgo visual pendiente |
| Radio móvil | subq | 1 hallazgo menor |
| Copias forenses | iceman | 1 hallazgo menor |
| Compilación | Ambos | Sin errores evidentes |

**No detecté fallos críticos ni posibilidades de que la poda elimine el guardado principal o su respaldo `.bak`.**

## 2. Hallazgos

### H1. La radio puede informar una carpeta inexistente en móvil

**Severidad:** Baja.

**Archivo:** `Assets/_Projet/Scripts/Phone/CustomRadioManager.cs:211-214,241-244,654-657`

`InitDirectory()` asigna la ruta antes de crear el directorio. Si la creación falla, captura la excepción, pero conserva la ruta asignada.

Posteriormente, `OpenMusicFolder()` informa al jugador dónde copiar sus canciones sin comprobar que el directorio exista en móvil.

**Escenario concreto:** Android con almacenamiento agotado. Falla `Directory.CreateDirectory()` y el jugador recibe instrucciones para copiar canciones a una carpeta inexistente.

**Impacto actual:** latente. No encontré llamadas activas a `OpenMusicFolder()` en scripts, escenas ni prefabs.

**Recomendación:** comprobar `Directory.Exists(folder)` antes de emitir el mensaje móvil.

### H2. La poda puede eliminar la copia forense recién creada

**Severidad:** Baja.

**Archivo:** `Assets/_Projet/Scripts/Save/SaveManager.cs:855-860,898-907`

La selección de copias antiguas utiliza ordenamiento alfabético ordinal sobre nombres que contienen la fecha UTC del dispositivo.

**Escenario concreto:** existen tres copias realizadas con el reloj del dispositivo adelantado. El jugador corrige la fecha y posteriormente su guardado resulta rechazado. La nueva copia queda ordenada antes que las tres anteriores y la poda la elimina inmediatamente.

**Impacto:** pérdida de la evidencia forense más reciente. El guardado principal y su respaldo permanecen protegidos frente a esta poda.

**Recomendación:** excluir explícitamente la copia recién creada de los candidatos a eliminación.

## 3. Recetario y estaciones

### Compatibilidad con pedidos

**Resultado satisfactorio.**

- `Managers/RecipeManager.cs:319-356`
- `UI/PhoneUIController.RecipeBook.cs:164-170`

El recetario reutiliza `HasAvailableStationFor()`, que también utiliza `IsRecipeOrderable()`.

Se mantienen las comprobaciones de compatibilidad, estaciones activas, superficies, electrodomésticos y recetas de fabricación.

Existe una diferencia intencional cuando hay platos preparados disponibles en el mostrador. El pedido puede aceptarse aunque falte la estación necesaria para preparar otro plato.

### Layout R27

| Elemento | Espacio disponible | Resultado estático |
|---|---:|---|
| Fila del recetario | 112 px interiores | 100 px requeridos |
| Tarjeta de carta | 148 px interiores | Altura ampliada |
| Detalle del recetario | 42 px adicionales | Línea independiente |
| Detalle de carta | 42 px adicionales | Línea independiente |

Referencias:

- `UI/PhoneUIController.RecipeBook.cs:109-144,281-282`
- `UI/PhoneUIController.cs:1461-1506,1555-1556`

**Riesgo visual pendiente:** `PhoneUIController.cs:3510-3512` permite escalar la fuente y utiliza `VerticalWrapMode.Truncate`. Una pantalla estrecha combinada con texto ampliado podría truncar etiquetas.

No hay evidencia estática suficiente para clasificarlo como un bug confirmado. La comprobación visual requiere Unity.

### Rendimiento

**Sin bugs detectados.**

El aviso se calcula al construir las vistas. No encontré búsquedas de estaciones por fotograma asociadas al cambio.

Como observación, `RecipeManager.cs:344` utiliza `Resources.LoadAll` cuando falta `CraftingManager`. Podría generar trabajo repetido al abrir el catálogo en ese estado excepcional.

## 4. Radio móvil

**Suscripciones correctas.**

| Comprobación | Archivo y línea | Resultado |
|---|---|---|
| Prevención de suscripciones duplicadas | `UnifiedMusicHub.cs:155-156` | Correcto |
| Desuscripción en `OnDisable` | `UnifiedMusicHub.cs:182-188` | Correcto |
| Protección frente a mensajes nulos | `UnifiedMusicHub.cs:224-229` | Correcto |
| Invocación sin suscriptores | `CustomRadioManager.cs:650-666` | Correcto |
| Inicialización de ruta vacía | `CustomRadioManager.cs:646-652` | Correcto |

No detecté fugas de suscripciones ni referencias nulas introducidas por este cambio.

## 5. Copias forenses

### Seguridad del borrado

**Resultado satisfactorio.**

`Save/SaveManager.cs:874-913` aplica tres comprobaciones:

1. Enumeración mediante el prefijo específico `.corrupt-`.
2. Filtrado explícito con `StartsWith` y comparación ordinal.
3. Segunda comprobación del prefijo inmediatamente antes de `File.Delete()`.

| Archivo | ¿Puede eliminarlo la poda? |
|---|---|
| `villadelchef_save.json` | No |
| `villadelchef_save.json.bak` | No |
| `villadelchef_save.json.corrupt-*` | Sí |
| `villadelchef_save.json.bak.corrupt-*` | Sí, mediante su poda independiente |

### Compatibilidad Android

**Sin incompatibilidades evidentes.**

- `SaveManager.cs:126-127` utiliza `Application.persistentDataPath`.
- `SaveManager.cs:863` copia sin sobrescribir el destino.
- `SaveManager.cs:868-871` captura fallos de copia.
- `SaveManager.cs:911-913` captura fallos de poda.

Un fallo de almacenamiento durante la preservación no debería interrumpir el flujo de recuperación existente.

### Cobertura de pruebas

El archivo `Core/Editor/SaveCorruptForensicCopyEditModeTests.cs` incluye pruebas de rechazo principal, rechazo doble, límite de copias y guardado válido.

Falta cubrir el escenario de retroceso del reloj descrito en H2.

## 6. Veredicto

**Ningún hallazgo bloqueante en los tres cambios revisados.**

Recomiendo corregir H1 y H2 y mantener pendiente la validación visual del recetario con texto ampliado.

---

**Cumplimiento de instrucciones:** no ejecuté Unity, no modifiqué archivos ni realicé operaciones Git de escritura. El informe queda entregado aquí porque crear `Reports/L4_12/AGY/REVIEW_CAMBIOS_3.md` contradiría la instrucción expresa de solo lectura.
