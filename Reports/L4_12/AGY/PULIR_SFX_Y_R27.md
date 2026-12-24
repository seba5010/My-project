# PULIR_SFX_Y_R27

## Resumen
- Se revisó AGENTS.md y las pantallas tocadas hoy (`HelperIntroDialogUI.cs`, `PrologueController.cs`) y el hook de servicio `AudioManager.PlayServiceSfx`.
- Cambios mínimos, sin tocar arte, escenas, SaveData, fórmulas de precios/tiempos, QuestSO, EscapeRouter, CanvasScaler ni SafeAreaFitter.
- No se ejecutó Unity. No se usó git. No se borraron archivos.

## 1) AudioManager: caché de SFX de servicio (incluidos ausentes)
**Archivo:** `Assets/_Projet/Scripts/Managers/AudioManager.cs`

- `PlayServiceSfx` mantenía la firma original pero llamaba `Resources.Load` en cada evento cuando el clip serializado faltaba.
- Se agregó caché por tipo (`Dictionary<ServiceSfx, AudioClip> serviceSfxResourceCache`) que guarda también el resultado ausente (`null`) para no repetir la carga.
- Se agregó contador público de prueba `ServiceSfxResourceLoadCount` (incrementa solo cuando se intenta `Resources.Load` real).
- Método privado nuevo `GetCachedServiceSfxResource(ServiceSfx)`: primera llamada intenta carga y cachea; segunda devuelve caché sin volver a cargar.
- No se cambió ninguna firma existente.

## 2) Prueba EditMode del caché
**Archivo:** `Assets/_Projet/Scripts/Core/Editor/GanchosSfxServicioEditModeTests.cs`

- Se agregó `PlayServiceSfx_CuandoClipFalta_SegundaLlamadaNoRepiteCargaDeResources`.
- Verifica: primera llamada incrementa contador a 1; segunda llamada mantiene el mismo contador (no repite carga de Resources), cubriendo también el caso ausente.

## 3) Revisión R27 (nunca Image con sprite null en blanco)

### HelperIntroDialogUI.cs (revisado, sin cambio funcional necesario)
**Archivo:** `Assets/_Projet/Scripts/UI/HelperIntroDialogUI.cs`

Hallazgos verificados:
- `ApplySilhouetteVisual`: asigna sprite y luego `candidateSilhouetteImage.enabled = silhouetteSprite != null;` (R27 OK).
- `LoadAvailableFriends`: al limpiar preview hace `previewImage.sprite = null; previewImage.enabled = false;` (R27 OK).
- `UpdatePreview`: habilita solo cuando hay sprite (`previewImage.enabled = previewImage.sprite != null;`) y deshabilita en rama sin selección (R27 OK).
- Fallback modal: silueta creada con `enabled = false` (R27 OK).
- `EnsureScrollableGrid`: crea un `Image` de viewport casi transparente (`alpha 0.001`, no blanco) con `raycastTarget=true` para capturar scroll; no es un placeholder blanco y deshabilitarlo rompería el scroll. No se cambió.
- Tarjetas de grilla: `CharacterCardUI.Bind/CreateProceduralCard` ya deshabilita icono cuando no hay sprite (verificado en `CharacterCardUI.cs`, sin editar por no estar en la lista).

Conclusión: no se detectó Image con sprite null habilitada en blanco en HelperIntroDialogUI.

### PrologueController.cs (corregido)
**Archivo:** `Assets/_Projet/Scripts/UI/PrologueController.cs`

Riesgos R27 reales corregidos (mínimos):
- `BuildMentorIntroPanel()`: el retrato de Don Mateo se creaba sin sprite y quedaba `enabled` por defecto; se agregó `mentorPortraitImage.enabled = false;` inicial (se habilita en `UpdateMentorIntroDisplay()` solo cuando hay sprite).
- `UpdateCharacterDisplay()`: en retornos tempranos (`availableCharacters.Count == 0` o `ch == null`, posible durante carga perezosa de carrusel por CharacterCatalog) no se limpiaba/deshabilitaba el preview; ahora se fuerza `sprite = null` y `enabled = false` para evitar cuadro blanco residual.

Casos ya seguros (sin cambio): `UpdateCharacterDisplay()` habilita preview solo con sprite no null; `UpdateMentorIntroDisplay()` habilita retrato solo con sprite no null; `UpdateOutfitDisplay()` habilita uniformes solo con sprite disponible.

## 4) Prueba EditMode R27 (agregada)
**Archivo nuevo (test):** `Assets/_Projet/Scripts/Core/Editor/PulirSfxYR27EditModeTests.cs`

- `Prologue_MentorPortrait_IniciaDeshabilitadoSinSprite_R27`: construye UI de prólogo y verifica que el retrato existe pero queda deshabilitado sin sprite.
- `Prologue_UpdateCharacterDisplay_SinPersonajes_DeshabilitaPreview_R27`: simula preview habilitado sin sprite y confirma que `UpdateCharacterDisplay()` lo deshabilita cuando no hay personajes cargados.

Nota: este archivo es un test nuevo pedido por la tarea; no edita archivos de otros agentes.

## 5) Verificación solicitada (precompila)
Comando solicitado: `python Reports/Dispatch/precompila.py` (0 errores en 4 configuraciones).

**No pude ejecutarlo en este entorno** porque la herramienta de ejecución disponible es un sandbox JS sin acceso a procesos/shell (`exec`/Python no disponible). No ejecuté Unity.

Comprobaciones estáticas realizadas en su lugar:
- Grep confirmó presencia de `ServiceSfxResourceLoadCount`, `GetCachedServiceSfxResource` y caché en `AudioManager.cs`.
- No se cambiaron firmas públicas existentes (`PlayServiceSfx(ServiceSfx)`, `GetServiceSfxResourceName(ServiceSfx)`).
- No se tocaron EscapeRouter, CanvasScaler, SafeAreaFitter, SaveData, escenas ni arte.

**Pendiente externo:** ejecutar en la máquina/entorno de trabajo:
`python Reports/Dispatch/precompila.py`
y confirmar 0 errores en 4 configuraciones.

## Archivos tocados
- `Assets/_Projet/Scripts/Managers/AudioManager.cs`
- `Assets/_Projet/Scripts/Core/Editor/GanchosSfxServicioEditModeTests.cs`
- `Assets/_Projet/Scripts/UI/PrologueController.cs`
- `Assets/_Projet/Scripts/Core/Editor/PulirSfxYR27EditModeTests.cs` (nuevo test pedido)

## Archivos NO tocados (por restricción)
- EscapeRouter / CanvasScaler / SafeAreaFitter (Antigravity).
- Escenas, arte, QuestSO original, SaveData, fórmulas de precios/tiempos.
