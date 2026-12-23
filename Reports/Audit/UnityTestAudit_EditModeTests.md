# Unity Test Audit — EditMode Tests (Core/Editor)

**Project:** Villa del Chef  
**Scope:** 6 EditMode test classes under `Assets/_Projet/Scripts/Core/Editor/`  
**Working directory:** `D:\escritorio\juego creado\My project`  
**Prepared by:** agent-4 (delegated by lead)  
**Status:** Complete — findings documented below

---

## 1. Audit Rubric Adopted

No explicit rubric was provided, so the following dimensions were adopted. Each is mapped to the relevant AGENTS.md rules where applicable.

| # | Dimension | What it checks | AGENTS.md anchor |
|---|-----------|----------------|------------------|
| A | Correctness | Tests verify the intended production behavior, not just internal arrangement. | — |
| B | Determinism | Stable pass/fail across runs; no order-dependence or time-of-day dependence. | — |
| C | Isolation / static-state hygiene | No cross-test leakage via static lists, singletons, multicast events, static probe fields. | R34 (GameEvents) |
| D | Setup/teardown leaks | GameObjects, EditMode scopes, additive scenes, LogAssert expectations, static overrides cleaned up. | R30 (runners) |
| E | Resources-asset reliance | Dependence on `Resources.Load` by path makes tests fragile to asset moves/renames. | — |
| F | Reflection brittleness | Access to private fields/properties/methods via reflection breaks on refactor. | — |
| G | Assertion quality | Specific, meaningful assertions; `LogAssert.Expect` matched; no vacuous checks. | — |
| H | Coverage gaps | Untested behaviors; missing AGENTS.md rule checks (e.g. R27 placeholder/size rules). | R27, R34 |

Severity labels: **Critical** (likely false pass/fail or cross-test leakage), **Major** (fragility/maintainability risk), **Minor** (polish/naming).

---

## 2. Executive Summary

All six files compile and follow a consistent, legitimate pattern: `EditModeStaticScope` + reflection-based static-instance injection, `TearDown` with `DestroyImmediate`, `Resources.Load` for fixtures, `LogAssert.Expect` for warning assertions, and a `RunRoutine` coroutine helper. The suites are *mostly* well-intentioned and correctly structured.

Key cross-cutting findings:

1. **Static-state leakage is the biggest systemic risk.** Several tests mutate statics (`KitchenActor.ActiveActors`, `CookingStation.allActiveStations`, `RecipeManager._instance`, `GameEvents` multicast, `ChefVsChefController.QaPlaytestUnlockEnabled`, `CityAccessConfig` overrides, `SceneAvailability`/`PrologueVisualController` probe fields). Most save/restore, but not all, and a failure between mutation and restore can leave global state polluted for subsequent tests.
2. **Reflection on private members is pervasive and brittle.** Every file uses reflection to reach backing fields (`<Instance>k__BackingField`, `_instance`), private static fields, and private methods. Any rename of a backing field or private member silently breaks tests (compile-time safety is lost).
3. **`Resources.Load` dependencies are everywhere.** Fixture recipes, quests, NPCs, vendors, and ingredients are loaded by path. Missing/moved assets produce null-reference failures rather than clear, actionable test failures.
4. **R27 coverage in `ProductCardLayoutEditModeTests.cs` is incomplete.** The suite checks name width (≥250px), wrapping, and `RectMask2D`, but does **not** test the missing-sprite → `Image.enabled = false` rule (no white placeholder boxes), which is an explicit R27 requirement.
5. **`PrologoCargaSeguraEditModeTests.cs` returns `new AsyncOperation()`**, a type whose constructor is not part of the supported public API surface; the "fake" async op never completes, so real async load/unload behavior is not exercised—only the probe-based control flow.
6. **`PolishedWorldMultiplayerMapTests.cs` `GameEvents_SafeInvoke_IsolatesThrowingSubscriber`** is the strongest R34-conformant test in the set and serves as a model for how exception isolation should be verified.

No test was found to call `EditorApplication.Exit()` directly, consistent with **R30**. No Unity CLI batch invocation was found in the test files (that lives in root launcher/CI scripts), consistent with **R31**.

---

## 3. Per-Class Findings

### 3.1 PlatosMisionPersistenciaEditModeTests.cs

**Namespace:** `VillaDelChef.EditorTests` | **Lines:** 280

**What it tests:** Quest persistence, dish save/reload, quest-progress linking/counting; deferred link restoration; old-save compatibility; inactive/completed-link non-registration.

**Strengths:**
- Uses `EditModeStaticScope` + `EditModeScope` for temporal isolation.
- Proper `try/finally` + `DestroyImmediate` teardown on the shared `host`.
- `LinkManager` injected via reflection as `SaveManager` instance; `DeliveryCounter` injected as instance.
- Covers the deferred-link edge case (`RetirarAntesDeCargarMisiones`) and old-save compatibility (`SaveAntiguoSinVinculo`).
- Meaningful `LogAssert.Expect` for save/load warnings.

**Findings:**

| ID | Severity | Dimension | Finding | Proposed fix |
|----|----------|-----------|---------|--------------|
| PM-1 | Major | C (isolation) | `KitchenActor.ActiveActors.Add(...)` mutates a **static list** that is never cleared. Actors accumulate across tests and can leak into later tests that query active actors. | In `TearDown` (or a `CleanupActors` helper), call `KitchenActor.ActiveActors.RemoveAll(a => a.gameObject == host || a == null)` and clear orphaned entries. |
| PM-2 | Major | F (reflection) | Private method `Invoke()` / `ReadSave()` and backing fields (`<Instance>k__BackingField`) accessed by reflection. Renames break tests silently with no compile error. | Add a small internal test-facing accessor layer (e.g. `TestHooks` class with `[System.Diagnostics.Conditional("UNITY_EDITOR")]` public static methods) so tests call public API instead of reflection. |
| PM-3 | Major | E (Resources) | `Resources.Load<QuestSO>("Quests/HistoriasRestaurante/quest_hist_01")` and `Resources.Load<RecipeSO>("Recipes/rec_humitas")`. Missing assets → null → NPE, hard to diagnose. | Guard with `Assert.IsNotNull` + descriptive message at load time; better, load fixtures once in a `oneTimeSetUp` and fail fast with the exact path. |
| PM-4 | Minor | G (assertions) | `NewManager()` may add multiple `QuestManager` components to `host` if called repeatedly in one test; only the last is "active" but earlier instances linger on the destroyed object (harmless after `DestroyImmediate`, but sloppy). | Track created `QuestManager` instances and `DestroyImmediate` them individually, or reuse a single instance per test. |
| PM-5 | Minor | A (correctness) | `later = Object.Instantiate(quest)` clones a ScriptableObject in SetUp; `later.questID` is mutated. ScriptableObject clones in EditMode persist until destroyed; TearDown destroys `later`, good. | Already handled—no change needed. |

**Overall:** Correct and well-structured; mitigate static-list pollution and reflection brittleness.

---

### 3.2 PolishedWorldMultiplayerMapTests.cs

**Namespace:** `VillaDelChef.EditorTests` | **Category:** `VDC_POLISH_SUITE` | **Lines:** 445

**What it tests:** NPC/vendor canonical assets, scene/storefront alignment, colliders, sprite atlases, multiplayer UI, `GameEvents` exception isolation (R34).

**Strengths:**
- `GameEvents_SafeInvoke_IsolatesThrowingSubscriber` directly validates **R34**: iterates `GetInvocationList()` implicitly via the SUT, skips destroyed targets, wraps each in try-catch, verifies the good subscriber still runs and a warning is logged. Model test.
- `try/finally` restores `ChefVsChefController.QaPlaytestUnlockEnabled` and `CityAccessConfig` overrides.
- `finally` always removes `GameEvents` handlers (critical for static-event hygiene).
- Additive-scene tests open/close scenes safely via `OpenSceneSafely`; TearDown closes scenes opened additively.

**Findings:**

| ID | Severity | Dimension | Finding | Proposed fix |
|----|----------|-----------|---------|--------------|
| PM-1 | Critical | C (isolation) | `GameEvents.OnCoinsChanged` is a **static multicast delegate**. If any earlier test subscribes and never unsubscribes, this test's `badHandler`/`goodHandler` chain is polluted; conversely if this test's `Assert` fails before `finally` (it won't—finally always runs, but a catastrophic failure could), handlers linger. | Wrap subscription in a disposable `IDisposable` helper that unsubscribes on Dispose, used with `using`. Also assert handler count is restored to baseline in TearDown. |
| PM-2 | Major | B (determinism) | Opens real scenes (`02_Restaurant.unity`, `05_Vicuna.unity`, `04_ShopInterior.unity`). Tests depend on scene contents; a scene edit (moved collider, renamed object) breaks unrelated assertions. Slow in batch mode. | Where feasible, assert on prefabs/Resources assets rather than live scene objects; keep scene tests in a separate, opt-in category. |
| PM-3 | Major | F (reflection) | `CollectAllTransforms` uses `GetComponentsInChildren<Transform>(true)` including inactive objects; brittle to hierarchy changes. | Prefer named `Transform.Find` lookups with fallback, or assert on component types rather than transform names. |
| PM-4 | Minor | E (Resources) | `Resources.Load<NPCSO>`, `Resources.Load<VendorSO>`, `Resources.Load<IngredientSO>` by path. | Same guard pattern as PM-3 in PlatosMision. |
| PM-5 | Minor | D (teardown) | If `LaunchIsolatedArena()` throws before `ExitActiveArena()`, the `finally` calls `ExitActiveArena()`—good—but any runtime GameObjects created outside the arena leak. | Track arena-created objects and `DestroyImmediate` them in a broader finally. |

**Overall:** Strongest suite for R34 conformance. Primary risk is scene-dependence and static-event hygiene.

---

### 3.3 PreservacionLoteFrioEditModeTests.cs

**Namespace:** `VillaDelChef.EditorTests` | **Lines:** 340

**What it tests:** Cold-storage batch age/freshness timer preservation across shared-counter reset; orphaned-counter poda at stock zero; cold-lot age precedence over ambient counter; production retrieval restores cold age.

**Strengths:**
- Excellent `try/finally` + `CleanupEnv` pattern; destroys created GameObjects and disposes the `EditModeStaticScope`.
- Explicitly forces `BindInventoryEvents` via reflection (noted comment: `AddComponent` doesn't run `OnEnable` in EditMode)—shows awareness of EditMode lifecycle.
- Tests both directions of the age-max rule (cold age wins; ambient age wins).
- Tests the orphaned-counter bug fix explicitly (Bug 2 from report).

**Findings:**

| ID | Severity | Dimension | Finding | Proposed fix |
|----|----------|-----------|---------|--------------|
| PR-1 | Critical | D (teardown leak) | `CleanupEnv` destroys tracked GameObjects but **does not clear `created`**. `TearDown` then iterates `created` and calls `DestroyImmediate` again on already-destroyed objects. Unity tolerates this but it emits spurious errors/warnings and can mask real leaks. | Clear `created` inside `CleanupEnv` after destroying, OR make `TearDown` skip null/destroyed entries (`if (obj == null) continue;`). |
| PR-2 | Major | F (reflection) | `SetInstance` reflects `<Instance>k__BackingField`, `_instance`, or `Instance`. Backing-field names are compiler-generated and fragile. | Same test-facing accessor pattern (public static `SetInstanceForTests` on each manager). |
| PR-3 | Major | F (reflection) | `InvokePrivate(env.Cold, "BindInventoryEvents")` invokes a private method by name. | Expose `BindInventoryEventsForTests()` or call it via a public `Initialize()` that wires events. |
| PR-4 | Minor | E (magic strings) | Item IDs `"ing_leche"`, `"ing_palta"`, `"ing_tomate"` are magic strings; no `Resources.Load` here but dependence on InventoryManager recognizing those IDs. | Use constants or `IngredientSO` references loaded once with null guards. |
| PR-5 | Minor | G (assertions) | `Assert.AreEqual(0, env.Inv.GetItemCount(...))` then immediately re-adds; good. No `LogAssert` usage—fine since no warnings expected. | None needed. |

**Overall:** Best teardown discipline conceptually, but the double-destroy in TearDown is a real defect to fix. Reflection on `BindInventoryEvents` is the main brittleness.

---

### 3.4 PrimeraSesionFixEditModeTests.cs

**Namespace:** `VillaDelChef.Core.Editor` (different from the other 5) | **Lines:** 178

**What it tests:** Recipe orderability (starter pack, intermediate chains), harvest tutorial message; recipe level/kitchen requirements; unbuyable-ingredient → non-orderable.

**Strengths:**
- Saves/restores `CookingStation.allActiveStations` (static list) in SetUp/TearDown—good static hygiene.
- Resets `RecipeManager._instance` via reflection in TearDown—prevents singleton leakage.
- Uses `ScriptableObject.CreateInstance<IngredientSO>` for the unbuyable ingredient (no Resources dependency there).
- `TutorialManager.GetHarvestStepMessage(...)` static call tested directly.

**Findings:**

| ID | Severity | Dimension | Finding | Proposed fix |
|----|----------|-----------|---------|--------------|
| PS-1 | Major | F (reflection) | `CreateRecipeManager` sets `RecipeManager._instance` via reflection; TearDown resets to null. If a test fails between SetUp and TearDown... TearDown always runs, so OK—but the reflection path itself is brittle. | Public `RecipeManager.SetInstanceForTests(RecipeManager)` / `ClearInstanceForTests()`. |
| PS-2 | Major | E (Resources) | `Resources.Load<RecipeSO>("Recipes/rec_ensalada_chilena")` and `rec_pastel_de_choclo`. | Null-guard with descriptive message; load once in `oneTimeSetUp`. |
| PS-3 | Minor | C (isolation) | `TutorialManager.ProducesDish(...)` / `GetHarvestStepMessage(...)` are static; no instance injection or reset visible. If `TutorialManager` holds static mutable state, cross-test leakage possible. | Audit `TutorialManager` statics; add reset in TearDown if mutable static state exists. |
| PS-4 | Minor | B (determinism) | Test names `Tarea1`/`Tarea2`/`Tarea3` are ordered but not self-describing; fine internally but less maintainable for onboarding. | Rename to describe behavior (e.g. `StarterPackCoversLevel1Recipes_EnsaladaIsOrderable`). |

**Overall:** Solid isolation on statics; main risks are Resources loading and reflection on `RecipeManager._instance`.

---

### 3.5 ProductCardLayoutEditModeTests.cs

**Namespace:** `VillaDelChef.EditorTests` | **Category:** `VDC_L4_12_R27_PRODUCT_CARDS` | **Lines:** 150

**What it tests:** UI card name wrapping, stock/badge layout, min-size/bounds assertions; `RectMask2D` containment.

**Strengths:**
- Directly targets **R27**: name width ≥250px, horizontal wrap, `RectMask2D` on viewport, text color `(0.20,0.12,0.08)`, min font size ≥14, `preferredHeight ≤ 48`.
- `LayoutRebuilder.ForceRebuildLayoutImmediate` before measuring rects—correct for layout-dependent assertions.
- `AssertWrapsLongName` triples the text and checks `preferredHeight` growth—genuine wrapping verification.
- Layout order assertions (name above icon, above badge).

**Findings:**

| ID | Severity | Dimension | Finding | Proposed fix |
|----|----------|-----------|---------|--------------|
| PC-1 | Major | H (coverage gap / R27) | **Missing-sprite rule not tested:** R27 requires `Image.enabled = false` when sprite is unassigned (no white placeholder boxes). No test assigns a null sprite and verifies `Image.enabled == false`. | Add a test `MissingSprite_DisablesImage_NoWhitePlaceholder` that sets `sprite = null` on the card's icon Image and asserts `!image.enabled`. |
| PC-2 | Major | F (reflection / Find) | `card.Find(field)` uses `Transform.Find`, which is **not recursive** (AGENTS.md R27 rule 1 explicitly warns about this). If Name/Icon/Badge are nested under a frame, `Find` returns null and the test fails or asserts on null. | Use a recursive find helper, or cache direct child references when building cards in the test helpers. |
| PC-3 | Minor | G (assertions) | `label.rectTransform.rect.width` measured after forced rebuild—good—but `rect.width` can be 0 if the layout hasn't fully committed; they do rebuild, so acceptable. | Keep the rebuild; add `Canvas.ForceUpdateCanvases()` as belt-and-suspenders. |
| PC-4 | Minor | E (Resources) | `FurnitureSO` / `IngredientSO` created via `ScriptableObject.CreateInstance`—no Resources dependency here, good. | None. |

**Overall:** Strong R27-aligned suite; add the missing-sprite placeholder test and fix the non-recursive `Find`.

---

### 3.6 PrologoCargaSeguraEditModeTests.cs

**Namespace:** `VillaDelChef.EditorTools` (different from the other 5) | **Lines:** 264

**What it tests:** Prologue fade-to-black + `LoadSceneAsync` fallback chains (destination available / absent / restaurant also absent / none available), double-press guard, overlay restoration.

**Strengths:**
- SetUp/TearDown saves and restores static probe fields (`SceneAvailability.CanLoadForTests`, `PrologueVisualController.LoadSceneAsyncForTests`)—good static hygiene.
- `RunRoutine` coroutine runner with a 64-iteration guard prevents hanging on infinite yields.
- `LogAssert.Expect` for the fallback warning.
- Double-press test verifies `isTransitioning` guard and single load call.

**Findings:**

| ID | Severity | Dimension | Finding | Proposed fix |
|----|----------|-----------|---------|--------------|
| PC-1 | Critical | F (reflection) | Private static fields/methods accessed via reflection and cached as `static readonly FieldInfo`/`MethodInfo`: `IsTransitioningField`, `FadeRoutineMethod`, `IsEnteringRestaurantField`, plus probe fields `CanLoadForTests` / `LoadSceneAsyncForTests`. Any rename breaks compilation of the *reflection lookups* only at runtime (FieldInfo null → NPE). | Replace with public static test hooks (`PrologueTestHooks.SetCanLoadForTests(bool)`, `.SetLoadSceneAsyncForTests(Func<...>)`, `.IsTransitioning()`). |
| PC-2 | Major | B (determinism) | Returns `new AsyncOperation()` as a fake async op that never completes. The constructor is not part of the supported public API; behavior may differ across Unity versions, and real async load/unload is not exercised—only probe-driven control flow. | Inject a stub `IAsyncSceneLoader` with a controllable `isDone`/completion callback instead of constructing `AsyncOperation` directly. |
| PC-3 | Major | D (teardown) | Static probe fields are global; if a test panics/throws outside the try/finally (e.g. assertion in a coroutine not wrapped), probes stay overridden. | Ensure every probe mutation is inside `try/finally` that restores; consider a `using`-style `ProbeOverride` disposable. |
| PC-4 | Minor | G (assertions) | `RunRoutine` guard of 64 iterations—if a fade yields more frames, test fails spuriously. | Make the guard configurable or raise to a higher bound with a clear failure message. |
| PC-5 | Minor | A (correctness) | `activeHost` parameter on `CreateHarness`; in EditMode `Awake`/`Start` don't run for `AddComponent` objects regardless, so the flag may be dead code. | Remove or document; verify intent. |

**Overall:** Good fallback-chain coverage; main risks are reflection on privates and the `new AsyncOperation()` fake.

---

## 4. Cross-Cutting Recommendations

1. **Introduce a test-facing accessor layer.** Replace reflection on `<Instance>k__BackingField`, `_instance`, and private methods with public static `*ForTests` hooks on each manager/singleton. This eliminates category-F brittleness across all 6 files.
2. **Centralize static-state save/restore.** Create a base `EditModeIsolationTest` that (a) snapshots mutable statics in SetUp, (b) restores in TearDown, (c) clears `created` object lists so `DestroyImmediate` is never called twice. Apply to PreservacionLoteFrio (double-destroy) and PlatosMision (`ActiveActors`).
3. **Guard all `Resources.Load` calls.** Wrap fixture loads in a helper that `Assert.IsNotNull`s with the exact path, so a missing asset fails fast with a clear message instead of an NPE deep in the test.
4. **Complete R27 coverage in ProductCardLayout.** Add the missing-sprite → `Image.enabled = false` test (no white placeholder boxes).
5. **Replace `new AsyncOperation()`** in PrologoCargaSegura with an injectable stub scene loader.
6. **Fix `Transform.Find` non-recursiveness** in ProductCardLayout per AGENTS.md R27 rule 1.
7. **Separate scene-dependent tests.** Move `PolishedWorldMultiplayerMap` additive-scene assertions into their own category so they don't slow or break the fast EditMode suite when scenes change.
8. **No `EditorApplication.Exit()`** was found—compliant with R30. Confirm any root launcher/CI dispatcher centralizes termination (R30/R31).

---

## 5. Suggested Fix Order (Priority)

1. **PreservacionLoteFrio:** clear `created` in `CleanupEnv` (double-destroy).
2. **ProductCardLayout:** add missing-sprite placeholder test; recursive `Find`.
3. **PolishedWorldMultiplayerMap:** disposable handler unsubscribe for `GameEvents`.
4. **All files:** replace reflection on private members with public `*ForTests` hooks (largest maintainability win).
5. **All files:** null-guard `Resources.Load` fixture loads.
6. **PrologoCargaSegura:** replace `new AsyncOperation()` with injectable stub loader.

---

## 6. AGENTS.md Rule Compliance Snapshot

| Rule | Relevance | Status in audited tests |
|------|-----------|-------------------------|
| R27 | uGUI catalog: ≥250px name width, missing sprite → `Image.enabled=false`, no white placeholders, `RectMask2D` | Partially covered in ProductCardLayout (width/wrap/mask present; **missing-sprite rule not tested**) |
| R30 | Test runners return bool/count, never `EditorApplication.Exit()` | **Compliant** — no `EditorApplication.Exit()` calls found |
| R31 | Unity CLI via PowerShell `-ArgumentList` single quoted string | N/A to test files (applies to CI/launcher scripts) |
| R34 | `GameEvents` multicast: `GetInvocationList()`, skip `target == null`, per-delegate try-catch | **Compliant** — `GameEvents_SafeInvoke_IsolatesThrowingSubscriber` directly validates this |

---

**End of report.** The next step is to apply the priority fixes (section 5) and re-run the EditMode suite in batch mode to confirm no regressions.
