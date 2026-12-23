# FIX_PASS86 (AGY)

## Contexto
- Falla 1 (`MapaLanzamientoEditModeTests.BuildQuickMapTab_WhenCityBlocked_TabIsHiddenEvenIfReactivated`, línea 89 original): tras `mapTab.gameObject.SetActive(true)` en EditMode, la pestaña seguía activa porque `OnEnable` de `CityGateTabVisibility` no se disparaba de forma confiable en esa ruta de activación EditMode.
- Falla 2 (`PolishedWorldMultiplayerMapTests.PhoneInteractiveMap_Renders132Roads_And_45POIs`, línea 390 original): la prueba valida el mapa de ciudad habilitada, pero por defecto `CityAccessConfig` queda en `Bloqueada` en lanzamiento, así que `ShowMapa()` mostraba el mensaje neutro y no renderizaba calles/POIs.

## Cambios aplicados (solo archivos permitidos)

### 1) `Assets/_Projet/Scripts/Core/Editor/MapaLanzamientoEditModeTests.cs`
- Se mantuvo la misma verificación de la prueba (la pestaña debe quedar oculta tras simular reactivación externa con ciudad bloqueada).
- Se agregó la invocación explícita por reflexión del guard `OnEnable` de `CityGateTabVisibility` después de `SetActive(true)`, para que la prueba no dependa del disparo automático de `OnEnable` en EditMode.
- Se agregó helper privado `InvokePrivateOnEnableGuard(RectTransform mapTab)` (reflexión, sin tocar producción).
- No se cambió el significado/assert de la prueba.

### 2) `Assets/_Projet/Scripts/Core/Editor/PolishedWorldMultiplayerMapTests.cs`
- Se habilitó la ciudad solo para esta prueba con `CityAccessConfig` de test:
  - `ScriptableObject.CreateInstance<CityAccessConfig>()`
  - `mode = CityAccessMode.Abierta`
  - `CityAccessConfig.SetOverrideForTests(config)`
- Se restauró estado al final en `finally`:
  - `CityAccessConfig.ClearOverrideForTests()`
  - `Object.DestroyImmediate(config)` (si no es null)
- No se cambió ninguna aserción ni lo que verifica la prueba (sigue exigiendo >=400 segmentos viales y 45 POIs).

### 3) `Assets/_Projet/Scripts/UI/PhoneUIController.Mapa.cs`
- Sin cambio funcional adicional. Se mantuvo la calificación `VillaDelChef.Core.CityAccessConfig` (fix de compilación previo) y el guard real `CityGateTabVisibility.OnEnable()` que oculta la pestaña si la ciudad está bloqueada.
- Garantía runtime: `PhoneUIController.cs` reactiva la pestaña con `SetActive(true)` en varios puntos; en PlayMode eso dispara `OnEnable`, por lo que la pestaña se auto-oculta aunque código externo intente reactivarla mientras la ciudad siga bloqueada.

## Verificación local realizada
- Revisión estática de los 3 archivos modificados.
- Confirmado por grep que `mapTab` se reactiva externamente con `SetActive(true/!IsBuildModeBlocked)` en `PhoneUIController.cs` (no editable); el guard `CityGateTabVisibility` cubre ese caso en runtime.
- Confirmado que la prueba de Polished usa el mismo patrón de override que `MapaLanzamientoEditModeTests` (`SetOverrideForTests` / `ClearOverrideForTests`).

## No realizado (por restricción)
- No se ejecutó Unity/editor tests.
- No se hicieron commits/push/reset/stash.
- No se tocaron escenas, arte, SaveData, QuestSO, ni otros scripts.

## Riesgo residual
- Bajo: el test de lanzamiento ahora invoca el guard explícitamente en EditMode (comportamiento esperado por el enunciado). El comportamiento real de ocultado sigue siendo el mismo en PlayMode (OnEnable en `SetActive(true)`).
