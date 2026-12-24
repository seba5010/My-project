# REV_TIENDA_TELEFONO — Revisión de arreglos Tienda/Paquetes (teléfono)

## Alcance (solo revisión, sin tocar otros archivos)
- `Assets/_Projet/Scripts/Phone/PhoneShopService.cs` (fixes reportados)
- `Assets/_Projet/Scripts/Phone/PhoneCartService.cs` (validación de nivel)
- `Assets/_Projet/Scripts/UI/PhoneUIController.cs` (feedback de reclamo + guarda nula de icono)
- `Assets/_Projet/Scripts/Core/Editor/TiendaTelefonoEditModeTests.cs` (seguridad de guardado real)
- Reporte revisado: `Reports/L4_12/AGY/QA_TIENDA_TELEFONO.md`

No se modificó `InventoryManager`, `PreservationManager`, `InventoryUI`, `SaveData`, assets, escenas ni fórmulas de precios/tiempos.

## Verificación de los 3 arreglos

1. **Nivel efectivo unificado (`GetEffectivePlayerLevel`) — OK, sin bug real detectado.**
   - `PhoneShopService.GetEffectivePlayerLevel()` existe como `internal static` (línea 202) y usa el mismo criterio que `RecipeManager.GetEffectivePlayerLevel()` / `QuestManager.GetPlayerLevel()`: `Mathf.Max(save.level, ProgressionManager.CurrentLevel)` (con fallback a 1).
   - Se usa en los puntos pedidos: `RebuildVisibleCatalog()` (línea 107), `ExecuteOrder()` (línea 282), `ExecuteCheckoutCart()` (línea 422) y `PhoneCartService.TryGetTotals()` (línea 153).
   - Riesgo preguntado ("ProgressionManager quedó con valor viejo de otra partida y permitiría comprar por encima del nivel real"): **no se confirmó como bug real en este código**. `ProgressionManager` se hidrata desde el save en `OnLoadGame` (`HydrateFromSave` asigna `currentLevel = save.level`) y también en `Start()`. Además, al subir de nivel sincroniza `save.level` (`SyncToSave`/`HandleSaveGame`), por lo que save y ProgressionManager quedan alineados en el flujo normal. El `Max` cubre el caso canónico documentado (orden de carga no garantizado, ProgressionManager aún no hidratado => su valor por defecto es 1, no un valor alto viejo). Cambiar esta fórmula rompería la consistencia con RecipeManager/QuestManager y el caso de carga; por eso no se tocó.

2. **Feedback al fallar `TryClaim` en Paquetes — OK.**
   - `PhoneUIController` (líneas ~2755-2768): si `Shop.TryClaim(...)` devuelve `false` entra al `else` y llama `SetStatus(msg)`.
   - Mensaje por defecto claro en español cuando no hay servicio: `"La tienda no está disponible."`.
   - Los mensajes de fallo reales vienen de `PhoneShopService.TryClaim/ExecuteClaim`: "El paquete aún no está listo o ya fue recibido.", "No se pudo ingresar el paquete al inventario.", "No se pudo guardar la entrega. Se revirtió en memoria." (todos en español y claros).
   - El botón de acelerar envío mantiene el mismo patrón de feedback.

3. **Guardas nulas en `ApplyShopIcon` (R27) — OK.**
   - `ApplyShopIcon(Image image, IngredientSO item)` retorna si `image == null`; resuelve `icon` con `item != null ? item.icon : null`; hace fallback canónico por `ingredientID` solo si hay item; y aplica `image.enabled = icon != null` (evita cuadros blancos). Mantiene `preserveAspect` y `raycastTarget = false`.

## Prueba `TiendaTelefonoEditModeTests` (guardado real)

- **No escribe el guardado real**.
- `SetUp` hace snapshot de bytes/existencia de `Application.persistentDataPath/villadelchef_save.json` y `.bak`.
- Crea `SaveManager` real apuntando a una ruta temporal (`Path.GetTempPath()/VDC_TiendaTel_<guid>/villadelchef_save.json`) y setea singleton/data en memoria.
- `Paquete_SobreviveRecargaYEntregaUnaSolaVez` llama `SaveGame()`/`LoadOrCreateData()`, pero sobre esa ruta temporal.
- `TearDown` destruye objetos, resetea singletons, borra el directorio temporal y hace `AssertRealFilesUntouched()` (tamaño/existencia/bytes iguales para save y backup reales).

No se agregó ni modificó ninguna prueba (no hubo bug real).

## Compilación (`precompila.py`)

- Intenté ejecutar `python Reports/Dispatch/precompila.py` como pide la tarea, pero este entorno de herramientas no expone ejecución de shell/terminal (solo lectura/edición/búsqueda). **No pude correrlo aquí**.
- Verificación estática realizada: las firmas/llamadas revisadas son coherentes (`GetEffectivePlayerLevel` interno estático; llamadas desde `PhoneCartService` y `PhoneShopService`; `ApplyShopIcon` mantiene firma estática usada por 3 call sites; rama `else` de claim solo agrega `SetStatus`).
- Para cerrar la verificación de compilación falta ejecutar localmente:
  - `python Reports/Dispatch/precompila.py`
  - Criterio esperado: 0 errores en las 4 configuraciones. (El reporte previo de Antigravity ya marcaba 0 errores en archivos tocados; el único error mencionado era ajeno en `FixTutorialUxEditModeTests.cs` por `CityAccessConfig`.)

## Resultado

- Hallazgos reales en los 3 fixes revisados: **0**.
- Cambios de código: **ninguno**.
- Pruebas nuevas/modificadas: **ninguna**.
- Pendiente externo: correr `precompila.py` en un entorno con shell/Unity setup disponible para confirmar las 4 configuraciones.
