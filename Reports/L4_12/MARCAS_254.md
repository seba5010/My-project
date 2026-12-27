# Informe MARCAS_254 — Retiro de fachadas e iconos con marcas reales en código y pruebas

**Fecha:** 2026-12-27  
**Estado:** `ENTREGADA_PARA_REVISION`

---

## 1. Qué se cambió (archivo y línea)

1. **`Assets/_Projet/Scripts/Urban/VicunaCityWorldManager.cs`**
   - **Línea 798**: `LoadSprite("Exterior/facade_hotel_terral_left")` → `LoadSprite("Exterior/facade_hotel_viento_vicuna")` (verificada su existencia en `Assets/_Projet/Resources/Exterior/`).
   - **Línea 872**: `LoadSprite("Exterior/facade_comercio_vicuna_right")` → `LoadSprite("Exterior/facade_cafe_vicuna")` (verificada su existencia en `Assets/_Projet/Resources/Exterior/`). No había tamaños ni variantes horarias asociadas en esas llamadas.

2. **`Assets/_Projet/Scripts/Core/Editor/PlazaCompositionBuilder.cs`**
   - **Línea 177** (`Store_Cafe_Zamora`): `facade_comercio_vicuna_right.png` → `Assets/_Projet/Art/Environment/SectoresV1/casa_hoy_verde.png`.
   - **Línea 185** (`Store_Chivato_Negro`): `facade_comercio_vicuna_right.png` → `Assets/_Projet/Art/Environment/SectoresV1/casa_hoy_porton.png`.
   - **Línea 195** (`Store_Fuente_El_Cobre`): `facade_comercio_vicuna_right.png` → `Assets/_Projet/Art/Environment/SectoresV1/casa_hoy_balcon.png`.
   - **Línea 219** (`Store_Supermercado_Unimarc`): `facade_comercio_vicuna_right.png` → `Assets/_Projet/Art/Environment/SectoresV1/casa_hoy_ocre.png`.
   - **Línea 229** (`Store_Cafe_Elqui_Chacabuco`): `facade_comercio_vicuna_right.png` → `Assets/_Projet/Art/Environment/SectoresV1/edificio_hoy_locales.png`.

3. **`Assets/_Projet/Scripts/Core/Editor/PlazaCompositionBuilder.VicunaCity2026.cs`**
   - **Línea 2178** (`VIC-019` en `FixedChacabucoPoiSpecs`): respaldo cambiado de `Assets/_Projet/Art/Exterior/Facades/facade_comercio_vicuna_right_cruz_verde.png` a `Assets/_Projet/Art/Exterior/Facades/facade_farmacia_vicuna.png`. No se modificó nada más en el archivo.

4. **`Assets/_Projet/Scripts/Core/Editor/RestaurantSceneSetupEditor.cs`**
   - **Línea 2692**: `Assets/_Projet/Art/Exterior/Facades/facade_hotel_terral_left.png` → `Assets/_Projet/Art/Exterior/Facades/facade_hotel_viento_vicuna.png`.
   - **Línea 2693**: `Assets/_Projet/Art/Exterior/Facades/facade_comercio_vicuna_right.png` → `Assets/_Projet/Art/Exterior/Facades/facade_cafe_vicuna.png`.

5. **`Assets/_Projet/Scripts/Core/Editor/ScenePositioningAndTilemapRepairEditor.cs`**
   - **Líneas 547–554** (`EnsureCruzVerdeFacadeImported`): reemplazada la lista de variantes `facade_comercio_vicuna_right_cruz_verde*.png` por `facade_farmacia_vicuna*.png` (`_dawn`, `_sunset`, `_night`, `_night_lit`, `_night_unlit`, `_closed`, `_closed_lit`, con guarda `File.Exists`).
   - **Líneas 644–675** (`AssignCruzVerdeFacadeInScene`): carga `Assets/_Projet/Resources/Exterior/facade_farmacia_vicuna.png` como sprite de día (`farmaciaDay`) y sus variantes `_dawn`, `_sunset`, `_night_lit` y `_night_unlit` con respaldo al sprite de día (`?? farmaciaDay` / `?? nvc.nightSprite`) cuando no exista variante.

6. **Pruebas actualizadas**
   - **`Assets/_Projet/Scripts/Core/Editor/ComprehensiveIntegrationRunner.cs` (líneas 146–147)**: `Exterior/facade_hotel_terral_left_dawn` y `_sunset` → `Exterior/facade_hotel_viento_vicuna_dawn` y `_sunset` (ambas existen en `Resources/Exterior/`).
   - **`Assets/_Projet/Scripts/Core/Editor/DayNightLightingEditModeTests.cs` (líneas 704–710)**: `Exterior/facade_hotel_terral_left_dawn`, `_sunset` y `_night_lit` → `Exterior/facade_hotel_viento_vicuna_dawn`, `_sunset` y `_night_lit` (las tres variantes existen en `Resources/Exterior/`).
   - **`Assets/_Projet/Scripts/Core/Editor/ServingAndFacadesV2EditModeTests.cs` (líneas 347–348 y 388–410)**: retiradas `facade_hotel_terral_left.png` y `facade_comercio_vicuna_right.png` de `canonicalFacades` (tabla con respaldos V1) y reemplazada la verificación de `cruz_verde` por la comprobación de existencia, GUID en `.meta` y dimensiones válidas de `Resources/Exterior/facade_hotel_viento_vicuna.png`, `Resources/Exterior/facade_cafe_vicuna.png` y `Resources/Exterior/facade_farmacia_vicuna.png`.

7. **Prueba nueva**
   - **`Assets/_Projet/Scripts/Core/Editor/SinMarcasRealesEditModeTests.cs` (NUEVO, `[Category("VDC_MARCAS_254")]`)**:
     - `Resources_NoContieneArchivosConMarcasReales`: recorre `Assets/_Projet/Resources` y falla si algún nombre de archivo contiene `spotify`, `youtube`, `cruz_verde`, `terral`, `bilbaina`, `unimarc`, `bancoestado` o `capel`.
     - `CityMapJson_NombresVisiblesSinMarcasReales`: lee `Resources/Urban/Vicuna2026/city_map.json` y falla si algún `pois[].name` contiene cualquiera de esos nombres.

8. **Revisión de iconos del teléfono (`UI/Phone/icon_spotify`, `icon_youtube`, `icon_app_music`)**
   - Verificado en `Assets/_Projet/Scripts/UI/PhoneUIController.cs` (líneas 404–413) y `Reports/L4_12/HUD_251.md` que `PhoneUIController.cs` ya fue limpiado en `HUD_251`: `radioLogo` e `iconMusic` cargan `UI/Phone/icon_retro_radio` y no quedan cargas de `icon_spotify`, `icon_youtube` ni `icon_app_music`.

---

## 2. Qué quedó pendiente

- **Retiro de PNGs por el supervisor**: sacar de `Assets/_Projet/Resources/Exterior/` las fachadas `facade_hotel_terral_left*`, `facade_comercio_vicuna_right*` y `facade_comercio_vicuna_right_cruz_verde*` (y sus `.meta`), así como los iconos de marcas en `Resources/UI/Phone/`, para que `SinMarcasRealesEditModeTests.Resources_NoContieneArchivosConMarcasReales` pase en verde.
- **Compilación y ejecución en Unity**: no se ejecutó consola ni Unity en esta sesión; queda pendiente correr en EditMode `SinMarcasRealesEditModeTests`, `DayNightLightingEditModeTests` y `ServingAndFacadesV2EditModeTests`, además de `ComprehensiveIntegrationRunner.RunAll()`.
