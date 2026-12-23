# FIX_TEST_CAPA Report

## Test
- **File**: `Assets/_Projet/Scripts/Core/Editor/WorkerDepthSortingEditModeTests.cs`
- **Test**: `WorkerAndPlayer_SamePosition_SameDepthSorting_AndCorridorIsBetweenNorthAndSouthWalls`
- **Failing assertion**: `"Jugador y ayudante en la misma posicion deben tener el mismo sortingOrder"`

## Root Cause
In EditMode tests, `Awake()` and `Start()` do not run, so `PlayerController.spriteRenderer` (a private field) is never initialized. When `LateUpdate` is invoked via reflection, the check `if (spriteRenderer != null)` evaluates to `false`, so the sortingOrder is never set and the player stays at the default value of 0. The worker correctly initializes its renderer via `GetComponentInChildren<SpriteRenderer>()` and sets the proper sortingOrder.

## Fix Applied
**Option chosen**: Initialize the player's `spriteRenderer` field via reflection before invoking `LateUpdate`.

**Changes** in `WorkerDepthSortingEditModeTests.cs` (lines 38-42):
- Added `var playerSr = playerGo.AddComponent<SpriteRenderer>();` to create the SpriteRenderer component
- Added reflection to set the private `spriteRenderer` field on the `PlayerController` instance:
  ```csharp
  typeof(PlayerController).GetField("spriteRenderer", BindingFlags.Instance | BindingFlags.NonPublic)
      .SetValue(player, playerSr);
  ```

This ensures `PlayerController.LateUpdate` sees `spriteRenderer != null` and sets the correct depth sortingOrder using `GetDepthSortingOrder(transform.position.y)`, matching the worker's behavior.

## Verification
- `GetDepthSortingOrder(-8.5f) = 95` (corridor value)
- `GetDepthSortingOrder(-6.5f) = 75` (north wall)
- `GetDepthSortingOrder(-10.5f) = 115` (south wall)
- All assertions should now pass:
  1. Player and helper both have sortingOrder 95 ✓
  2. Helper sortingOrder matches corridorOrder 95 ✓
  3. 95 > 75 (in front of north wall) ✓
  4. 95 < 115 (behind south wall) ✓

## Constraints Respected
- ✅ Only the test file was modified
- ✅ No game code (`PlayerController.cs`, `WorkerController.cs`) was changed
- ✅ All other assertions in the test are maintained
- ✅ No git operations, no file deletions, no package installations