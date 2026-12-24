# GUARDAR_TRAS_COMPRAS · Solicitud de guardado diferido tras compras y recompensas

- **Referencia**: `Reports/L4_12/AGY/GUARDAR_TRAS_COBRO.md` y `Reports/L4_12/AGY/REV_GUARDAR_TRAS_COBRO.md` (`SaveManager.RequestSaveSoon`, antirrebote de `1.5 s`).
- **Restricciones respetadas**:
  - No se ejecutó Unity.
  - No se ejecutaron comandos git (`commit`, `push`, `add`, `reset`, `checkout`, `clean`, `stash`).
  - No se modificó `SaveData`, montos, recompensas, fórmulas de economía ni flujos.
  - No se tocaron `PauseMenuUI`, `HUDController`, `SafeAreaFitter`, escenas, arte ni paquetes.
  - Solo se agregó una línea `RequestSaveSoon` por cada sitio tras confirmar y descontar/acreditar el dinero.

---

## Llamadas agregadas (`archivo:línea`)

| Flujo | Ubicación (`archivo:línea`) | Método | Línea agregada |
| :--- | :--- | :--- | :--- |
| Compra directa tienda teléfono (`PhoneUIController.ShowShop` → `ExecutePurchase`) | `Assets/_Projet/Scripts/Phone/PhoneShopService.cs:349` | `TryOrder` | `SaveManager.Instance?.RequestSaveSoon("compra_tienda_directa");` |
| Compra carrito teléfono (`PhoneUIController.ShowCart` → `ExecuteCartCheckout`) | `Assets/_Projet/Scripts/Phone/PhoneShopService.cs:510` | `ExecuteCheckoutCart` | `SaveManager.Instance?.RequestSaveSoon("compra_tienda_carrito");` |
| Compra de expansión del restaurante | `Assets/_Projet/Scripts/Managers/ExpansionManager.cs:226` | `UnlockExpansion` | `SaveManager.Instance?.RequestSaveSoon("compra_expansion");` |
| Contratar o cambiar ayudante (`HelperIntroDialogUI` y `StaffMenuUI`) | `Assets/_Projet/Scripts/UI/HelperIntroDialogUI.cs:713` | `TryHireHelper` | `SaveManager.Instance?.RequestSaveSoon("contratar_ayudante");` |
| Compra de mueble en `BuildManager` (colocación pagada en suelo) | `Assets/_Projet/Scripts/Building/BuildManager.cs:1009` | `TryPlaceObject` | `if (!wasMovingObject && !isPlacingPending) Save.SaveManager.Instance?.RequestSaveSoon("compra_mueble");` |
| Venta de mueble en `BuildManager` | `Assets/_Projet/Scripts/Building/BuildManager.cs:1095` | `SellObject` | `Save.SaveManager.Instance?.RequestSaveSoon("venta_mueble");` |
| Compra de mueble/aparato en `BuildManager` (colocación pagada en mesón) | `Assets/_Projet/Scripts/Building/BuildManager.cs:1979` | `TryPlaceCountertop` | `if (purchase) Save.SaveManager.Instance?.RequestSaveSoon("compra_mueble_meson");` |
| Desbloqueo de recetas pagado | `Assets/_Projet/Scripts/NPC/VendorController.cs:449` | `TryPurchaseItemInternal` | `if (recipeToDeliver != null) Save.SaveManager.Instance?.RequestSaveSoon("desbloqueo_receta_pagado");` |
| Cobro de recompensa de misión | `Assets/_Projet/Scripts/Managers/QuestManager.cs:1500` | `CompleteQuest` | `SaveManager.Instance?.RequestSaveSoon("cobro_recompensa_mision");` |

---

## Pruebas EditMode

- **Archivo**: `Assets/_Projet/Scripts/Core/Editor/GuardarTrasComprasEditModeTests.cs`
- **Cobertura**:
  - `SourceCode_AllPurchaseAndRewardMethods_CallRequestSaveSoon`: verifica mediante lectura directa del código fuente que cada método objetivo contiene la llamada `RequestSaveSoon(...)` correspondiente.
  - `PhoneShopDirectPurchase_WithMockSaveManager_RequestsSaveSoonWithoutWritingRealSave`: usa `MockSaveManager : SaveManager` (regla R19) y ruta temporal aislada (`SaveManager.SetSaveFilePathForTests`) para comprobar que una compra real en `PhoneShopService.TryOrder` emite una solicitud `RequestSaveSoon("compra_tienda_directa")` y ejecuta `SaveGame()` en el mock tras `1.5 s`, sin escribir nunca el guardado real en disco.

---

## Verificación

- **Precompilación (`python Reports/Dispatch/precompila.py`)**: **0 errores** en las 4 configuraciones:
  - `Assembly-CSharp`: 0 errores (6 archivos nuevos)
  - `Assembly-CSharp-Editor`: 0 errores (107 archivos nuevos)
  - `Jugador-PC`: 0 errores (6 archivos nuevos)
  - `Jugador-Android`: 0 errores (6 archivos nuevos)
- **Unity Test Runner**: No ejecutado (prohibido ejecutar Unity en esta tarea).
