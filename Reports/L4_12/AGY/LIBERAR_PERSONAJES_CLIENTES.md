# Informe LIBERAR_PERSONAJES_CLIENTES

## Objetivo
Evitar que `CharacterCatalog` retenga indefinidamente en caché los `CharacterSO` (y sus spritesheets/animators) de todos los clientes que visitan el restaurante durante una jornada larga.

## Cambios Realizados

1. **[CharacterCatalog.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Characters/CharacterCatalog.cs)**
   - Se agregó `DefaultTrimIntervalSeconds = 60f`, `LastTrimTime` y `IsCached(string id)` (todos `public`).
   - Se agregó `public static bool TrimUnused(IEnumerable<string> keepIds, bool force = false, float minIntervalSeconds = DefaultTrimIntervalSeconds)`:
     - Protege contra llamadas repetidas en menos de 60 segundos de juego (`Time.unscaledTime`), salvo cuando `force = true` (cierre de jornada).
     - Limpia de `_cache` cualquier personaje fuera de `keepIds` mediante `PruneCacheExcept` y llama a `Resources.UnloadUnusedAssets()`.
   - Se actualizó `ResetCacheForTests()` para reiniciar `_lastTrimTime = float.NegativeInfinity`.

2. **[CustomerController.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Customers/CustomerController.cs)**
   - En `OnReturnToPool()`, se captura `releasedCharacterId` antes de limpiar `characterAppearance` y `appearanceController.ResetAppearance()`, y se notifica a `CustomerManager.Instance.NotifyCustomerRemoved(this, releasedCharacterId)` para que ni el objeto ni el caché conserven referencias al personaje.
   - Se agregó `OnDestroy()` (respetando `RuntimeLifecycle.IsQuitting`) para liberar también la referencia y notificar a `CustomerManager.Instance.NotifyCustomerRemoved(this, releasedCharacterId)` si el cliente se destruye directamente.

3. **[CustomerManager.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Managers/CustomerManager.cs)**
   - En `HandleCustomerLeft`, `NotifyCustomerRemoved` y `ReleaseAllActiveCustomersToPool`, se libera el `characterID` del cliente saliente vía `CharacterCatalog.Release(id)` únicamente si ningún cliente activo, ni el jugador actual (`SaveManager.CurrentSave.selectedPlayerCharacterID` / `PlayerController.Instance`), ni el ayudante actual (`SaveManager.CurrentSave.selectedHelperCharacterID` / `WorkerManager.activeWorkers`) lo está usando.
   - Se invoca `CharacterCatalog.TrimUnused(protectedIds, force: false)` tras la salida/retorno al pool, respetando el intervalo máximo de 60 segundos.
   - Al cerrar la jornada (`RestaurantOperatingManager.OnOperatingPhaseChanged` con `RestaurantOperatingState.Closed`, o `HandleOperatingStateChanged(false)` con `ActiveCustomerCount == 0`), se llama `TrimUnusedCharacterCache(force: true)` para ejecutar `Resources.UnloadUnusedAssets()` manteniendo protegidos al jugador y ayudante actuales.

4. **[CharacterCatalogEditModeTests.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Core/Editor/CharacterCatalogEditModeTests.cs)**
   - `CharacterCatalog_TrimUnused_RespectsIntervalAndAllowsForce`: verifica que `TrimUnused` respeta el intervalo de 60s y permite forzar la descarga al cerrar la jornada.
   - `CustomerManager_ReleaseDepartedCustomer_RemovesFromCacheAndProtectsActivePlayerAndHelper`: verifica que al irse un cliente compartido con otro activo su `characterID` permanece en caché, que al irse el último se libera del caché, y que jugador y ayudante nunca se liberan.

## Verificación (`precompila.py`)
- Comando ejecutado: `python Reports/Dispatch/precompila.py`
- **0 errores** en `CharacterCatalog.cs`, `CustomerController.cs` y `CustomerManager.cs`.
- Bloqueo externo preexistente/concurrente en `Assembly-CSharp` (fuera del alcance de esta tarea):
  - `Assets\_Projet\Scripts\UI\UIInputFocusGuard.cs(209,74): error CS0117: 'EscapeRouter' no contiene una definición para 'EscapePriority'`
  - Al detenerse `precompila.py` en ese error de `Assembly-CSharp`, el script no avanzó a `Assembly-CSharp-Editor`, `Jugador-PC` ni `Jugador-Android`.
