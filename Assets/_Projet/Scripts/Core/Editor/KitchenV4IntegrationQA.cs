#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Cooking;
using VillaDelChef.Crafting;
using VillaDelChef.Economy;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Utilities;

namespace VillaDelChef.EditorTools
{
    // Batch integration harness. Play tests require the disposable QA project, never the player's save.
    [InitializeOnLoad]
    public static class KitchenV4IntegrationQA
    {
        private const string Running = "KitchenV4QA.Running";
        private const string Waiting = "KitchenV4QA.Waiting";
        private const string ExitCode = "KitchenV4QA.ExitCode";
        private static readonly List<string> results = new List<string>();
        private static int failures;
        private static double readyAfter;
        static KitchenV4IntegrationQA()
        {
            EditorApplication.playModeStateChanged += PlayStateChanged;
            EditorApplication.update += BeginWhenReady;
            readyAfter = EditorApplication.timeSinceStartup + 5;
        }
        private static void RequireIsolated()
        {
            if (Application.productName != "KitchenV4IsolatedQA")
                throw new InvalidOperationException("Run this harness in the disposable KitchenV4IsolatedQA project.");
        }
        internal static void Check(bool condition, string label)
        {
            if (!condition) throw new Exception(label);
            results.Add("PASS: " + label);
            Debug.Log("[KitchenV4QA] PASS: " + label);
        }
        internal static void Set(object target, string field, object value) =>
            target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
        internal static object Call(object target, string method, params object[] arguments) =>
            target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, arguments);
        private static void RecordError(string message, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            { failures++; results.Add("FAIL: " + message + "\n" + stack); }
        }
        private static void WriteReport(string name)
        {
            Directory.CreateDirectory("Logs");
            File.WriteAllLines("Logs/" + name + ".log", results.Concat(new[] {
                "Checks: " + results.Count(x => x.StartsWith("PASS:")), "Errors: " + failures,
                failures == 0 ? "VERDICT: PASS" : "VERDICT: FAIL -- see errors above" }));
        }
        public static void RunDataBatch()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("This entry point is for batch validation.");
            results.Clear(); failures = 0;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Application.logMessageReceived += RecordError;
            try
            {
                PixelArtAssetPostprocessor.EnsureBasicPackImports();
                BasicKitchenPackValidation.Validate(); Check(true, "V4 imports, tools, equipment and serialized IDs");
                BasicKitchenPackValidation.ValidateSurface(); Check(true, "Two-place surface capacity and floor ownership");
                KitchenFlowValidation.Run(); Check(true, "Cooking rules, legacy save and atomic ingredient debit");
                VillaDelChef.Core.Editor.ProductionCatalogAudit.Validate(); Check(true, "Production catalog and exact station filters");
                Check(Resources.LoadAll<RecipeSO>("Recipes").All(ProductionRecipeValidation.Valid), "All cooking recipes have valid production contracts");
                var recipes = Resources.LoadAll<CraftingRecipeSO>("CraftingRecipes");
                Check(recipes.All(ProductionRecipeValidation.Valid), "All crafting recipes have valid production contracts");
                Check(recipes.Count(r => r.requiredStation == CraftingStationType.Tostadora && r.canSpoilOnStation) == 1, "Toast explicitly spoils");
                Check(recipes.Where(r => r.requiredStation == CraftingStationType.Cafetera || r.requiredStation == CraftingStationType.Hervidor).All(r => !r.canSpoilOnStation), "Coffee, tea and water do not burn artificially");
            }
            catch (Exception ex) { failures++; results.Add("FAIL: " + ex); Debug.LogException(ex); }
            finally { Application.logMessageReceived -= RecordError; WriteReport("kitchen_v4_data"); }
            EditorApplication.Exit(failures == 0 ? 0 : 1);
        }
        public static void RunPlayBatch()
        {
            RequireIsolated();
            SessionState.SetBool(Waiting, true);
            readyAfter = EditorApplication.timeSinceStartup + 5;
        }
        private static void BeginWhenReady()
        {
            if (!SessionState.GetBool(Waiting, false)) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            { readyAfter = EditorApplication.timeSinceStartup + 5; return; }
            if (EditorApplication.timeSinceStartup < readyAfter) return;
            SessionState.SetBool(Waiting, false);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.playModeStartScene = null;
            SessionState.SetBool(Running, true);
            EditorApplication.EnterPlaymode();
        }
        private static void PlayStateChanged(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Running, false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                results.Clear(); failures = 0; Application.logMessageReceived += RecordError;
                new GameObject("KitchenV4QA_Driver").AddComponent<KitchenV4QADriver>().Begin();
            }
            else if (state == PlayModeStateChange.EnteredEditMode)
            { SessionState.SetBool(Running, false); EditorApplication.Exit(SessionState.GetInt(ExitCode, 1)); }
        }
        internal static void Finish(Exception error)
        {
            if (error != null) { failures++; results.Add("FAIL: " + error); Debug.LogException(error); }
            Application.logMessageReceived -= RecordError;
            WriteReport("kitchen_v4_play"); SessionState.SetInt(ExitCode, failures == 0 ? 0 : 1);
            EditorApplication.ExitPlaymode();
        }
    }

    public sealed class KitchenV4QADriver : MonoBehaviour
    {
        private GridManager grid;
        private BuildManager build;
        private InventoryManager inventory;
        private SaveManager saves;
        private KitchenActor chef, helper;
        private DeliveryCounter counter;
        private CraftingManager crafts;
        private float started;
        public void Begin() { started = Time.realtimeSinceStartup; StartCoroutine(Guard(Exercise())); }
        private IEnumerator Guard(IEnumerator test)
        {
            var stack = new Stack<IEnumerator>(); stack.Push(test); Exception error = null;
            while (stack.Count > 0)
            {
                object next = null; bool more = false;
                try
                {
                    if (Time.realtimeSinceStartup - started > 150) throw new TimeoutException("Play QA exceeded 150 seconds");
                    more = stack.Peek().MoveNext(); if (more) next = stack.Peek().Current;
                }
                catch (Exception ex) { error = ex; break; }
                if (!more) { stack.Pop(); continue; }
                if (next is IEnumerator nested) stack.Push(nested); else yield return next;
            }
            KitchenV4IntegrationQA.Finish(error);
        }
        private static void Check(bool ok, string label) => KitchenV4IntegrationQA.Check(ok, label);
        private T Add<T>(string label) where T : Component => new GameObject(label).AddComponent<T>();
        private GridObject Place(string id, Vector2Int position, string instance)
        {
            var furniture = Resources.Load<FurnitureSO>("Furniture/" + id);
            Check(furniture != null, "Furniture resolves: " + id);
            var item = build.CreateFunctionalFurniture(furniture);
            Check(item != null, "Functional component: " + id);
            item.instanceID = instance; build.activeFurniture.Add(item); item.Setup(furniture, position); return item;
        }
        private IEnumerator Until(Func<bool> done, string label, float seconds = 14)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!done()) { if (Time.realtimeSinceStartup > end) throw new TimeoutException(label); yield return null; }
            Check(true, label);
        }
        private IEnumerator Prepare(KitchenActor actor, ApplianceWorkstation appliance, ApplianceOperation operation)
        {
            foreach (var requirement in operation.requirements) inventory.AddItem(requirement.ingredient.ingredientID, requirement.amount + 3);
            int before = inventory.GetItemCount(operation.requirements[0].ingredient.ingredientID);
            Check(actor.RequestAppliance(appliance, operation), "Physical production command accepted: " + operation.id);
            Check(inventory.GetItemCount(operation.requirements[0].ingredient.ingredientID) == before, "No ingredient debit before arrival");
            yield return Until(() => appliance.IsPreparingAtStation, "Actor arrives by a valid perimeter path");
            Check(!build.isBuildMode && actor.IsBusy, "Actor owns preparation");
            var animator = actor.GetComponent<Animator>();
            yield return new WaitForSeconds(0.15f);
            float phase = animator.GetCurrentAnimatorStateInfo(0).normalizedTime;
            yield return new WaitForSeconds(0.2f);
            Check(animator.GetBool("IsCooking") && animator.GetCurrentAnimatorStateInfo(0).IsName("Cook")
                && animator.GetCurrentAnimatorStateInfo(0).normalizedTime > phase,
                "Real actor cooking animation advances during physical preparation");
            yield return CapturePreparation(actor, appliance, operation.id);
            while (appliance.PreparationStep < appliance.PreparationStepCount)
            { appliance.AdvancePreparation(appliance.PreparationStep); yield return new WaitForSeconds(0.42f); }
            yield return Until(() => appliance.State == StationState.Cooking || appliance.State == StationState.DishReady, "Ingredient and tool steps commit production");
            Check(inventory.GetItemCount(operation.requirements[0].ingredient.ingredientID) == before - operation.requirements.Where(q => q.ingredient == operation.requirements[0].ingredient).Sum(q => q.amount), "Ingredients consumed exactly once");
            Check(!actor.IsBusy, "Actor released during autonomous timer");
        }
        private IEnumerator Exercise()
        {
            saves = Add<SaveManager>("QA_Save");
            KitchenV4IntegrationQA.Set(saves, "currentSaveData", new SaveData { saveVersion = 7, coins = 10000, level = 50,
                selectedPlayerCharacterID = "alex", selectedChefOutfit = CharacterOutfit.ChefBlack });
            KitchenV4IntegrationQA.Set(saves, "saveFilePath", Path.GetFullPath("Temp/kitchen-v4-test-save.json"));
            inventory = Add<InventoryManager>("QA_Inventory");
            grid = Add<GridManager>("QA_Grid"); build = Add<BuildManager>("QA_Build"); build.enabled = false;
            crafts = Add<CraftingManager>("QA_Crafts"); Add<RecipeManager>("QA_Recipes"); Add<EconomyManager>("QA_Economy");
            var chefRoot = new GameObject("QA_Chef");
            chefRoot.AddComponent<VillaDelChef.Characters.CharacterAppearanceController>()
                .ApplyCharacter(Resources.Load<CharacterSO>("Characters/alex"), CharacterOutfit.ChefBlack, false);
            chefRoot.AddComponent<VillaDelChef.Characters.PlayerController>();
            chef = chefRoot.GetComponent<KitchenActor>(); chef.transform.position = grid.GridToWorld(new Vector2Int(1, 3)); chef.Select();
            var helperRoot = new GameObject("QA_Helper");
            helperRoot.AddComponent<VillaDelChef.Characters.CharacterAppearanceController>()
                .ApplyCharacter(Resources.Load<CharacterSO>("Characters/mario"), CharacterOutfit.ChefWhite, false);
            var worker = helperRoot.AddComponent<VillaDelChef.Workers.WorkerController>(); worker.enabled = false;
            helper = worker.GetComponent<KitchenActor>(); helper.transform.position = grid.GridToWorld(new Vector2Int(1, 4));
            counter = (DeliveryCounter)Place("counter_delivery", new Vector2Int(10, 2), "pass");
            var surface = (KitchenWorkSurface)Place("kitchen_worktop", new Vector2Int(4, 2), "worktop");
            var mixer = (CraftingStation)Place("station_batidora", surface.gridPosition, "mixer");
            var blender = (CraftingStation)Place("station_juguera", surface.gridPosition, "blender");
            var toast = (CraftingStation)Place("station_tostadora", surface.gridPosition, "toast");
            Check(surface.Mount(mixer, 0) && surface.Mount(blender, 1) && !surface.Mount(toast, 1), "Two appliances mount; occupied third place rejected");
            Check(grid.GetCell(4, 2).occupyingObject == surface && grid.GetCell(5, 2).occupyingObject == surface, "Only host owns floor occupancy");
            Check(GridPathfinding.FindPath(grid.WorldToGrid(chef.transform.position), mixer) != null, "Mounted appliance exposes complete host perimeter");
            foreach (int direction in new[] { 0, 90, 180, 270 })
            {
                mixer.ApplyRotationVisuals(direction); KitchenFurniturePresentation.Ensure(mixer);
                var sr = mixer.GetComponent<SpriteRenderer>();
                Check(mixer.transform.rotation == Quaternion.identity && sr.sprite == mixer.furnitureData.GetDirectionalSprite(direction, out _) && !sr.flipX, "Directional sprite with upright root: " + direction);
            }
            mixer.ApplyRotationVisuals(0);
            build.StartMovingObject(mixer); build.CancelSelection();
            Check(mixer.SurfaceHost == surface && mixer.SurfaceSlot == 0 && mixer.gameObject.activeSelf, "Cancel moving keeps original surface place");
            build.SetBuildMode(false);
            build.StartMovingObject(surface); Check(build.MovingObject == null, "Equipped surface cannot be moved");
            // Remove the deliberately unmounted third appliance before migration runs.
            build.activeFurniture.Remove(toast); Destroy(toast.gameObject);
            yield return null;
            var mix = mixer.GetComponent<ApplianceWorkstation>(); var blend = blender.GetComponent<ApplianceWorkstation>();
            yield return Prepare(chef, mix, mix.Operations().First());
            yield return Prepare(helper, blend, blend.Operations().First());
            Check(helper.Role == "Ayudante", "Helper uses the shared physical command channel");
            var snapshot = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(saves.CurrentSave));
            build.PopulateSaveData(snapshot); crafts.PopulateSaveData(snapshot);
            Check(snapshot.craftingStations.Any(e => e.instanceID == mixer.instanceID) && snapshot.craftingStations.Any(e => e.instanceID == blender.instanceID), "Shared coordinates save distinct job instance IDs");
            var restored = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(snapshot));
            Check(restored.placedFurniture.Count(e => e.surfaceHostID == surface.instanceID) == 2, "JSON persists two separate mounting places");
            KitchenV4IntegrationQA.Set(saves, "currentSaveData", restored);
            build.RestoreFromSave(restored);
            yield return null; yield return null;
            mixer = build.activeFurniture.OfType<CraftingStation>().Single(item => item.instanceID == "mixer");
            blender = build.activeFurniture.OfType<CraftingStation>().Single(item => item.instanceID == "blender");
            surface = build.activeFurniture.OfType<KitchenWorkSurface>().Single(item => item.instanceID == "worktop");
            counter = build.activeFurniture.OfType<DeliveryCounter>().Single();
            mix = mixer.GetComponent<ApplianceWorkstation>(); blend = blender.GetComponent<ApplianceWorkstation>();
            Check(counter != null && DeliveryCounter.Instance == counter, "Save/load reconstructs a functional delivery pass");
            Check(mixer.SurfaceHost == surface && blender.SurfaceHost == surface && mixer.SurfaceSlot != blender.SurfaceSlot, "World reconstruction restores both mounting places");
            Check(mixer.currentRecipe.requiredStation == CraftingStationType.Batidora && blender.currentRecipe.requiredStation == CraftingStationType.Juguera, "Restoring colocated work does not cross recipes");
            mixer.SpeedUpInstantly(); blender.SpeedUpInstantly();
            int outputBefore = inventory.GetItemCount(mixer.currentRecipe.resultIngredient.ingredientID);
            string outputID = mixer.currentRecipe.resultIngredient.ingredientID; int outputAmount = mixer.currentRecipe.resultAmount;
            Check(chef.RequestApplianceCollect(mix) && helper.RequestApplianceCollect(blend), "Two characters reserve distinct results");
            bool sawCarryAnimation = false;
            yield return Until(() => {
                var animation = helper.GetComponent<Animator>();
                if (helper.CarriedDish != null && animation.GetBool("IsCarrying") && animation.GetCurrentAnimatorStateInfo(0).IsName("Carry"))
                    sawCarryAnimation = true;
                return !chef.IsBusy && !helper.IsBusy;
            }, "Characters finish collection and delivery", 22);
            Check(sawCarryAnimation, "Real helper uses carrying animation during physical delivery");
            Check(inventory.GetItemCount(outputID) == outputBefore + outputAmount, "Crafted mixture credited once");
            Check(counter.readyDishes.Count == 1 && helper.CarriedDish == null, "Helper physically transports drink to delivery pass");
            Check(!chef.RequestApplianceCollect(mix), "Repeated collection rejected");
            Check(restored.kitchenToolUses.Count > 0 || saves.CurrentSave.kitchenToolUses.Count > 0, "Reusable tool use persisted");
            // Reuse the freed mixer place for toast, then exercise spoilage and physical cleanup.
            surface.Detach(mixer); build.activeFurniture.Remove(mixer); Destroy(mixer.gameObject); yield return null;
            toast = (CraftingStation)Place("station_tostadora", surface.gridPosition, "toast"); Check(surface.Mount(toast, 0), "Freed mounting place reused");
            var toaster = toast.GetComponent<ApplianceWorkstation>();
            yield return Prepare(chef, toaster, toaster.Operations().First());
            toast.SpeedUpInstantly(); toast.TickCrafting(61, DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            Check(toast.currentState == CraftingState.Burnt && !chef.RequestApplianceCollect(toaster), "Burnt toast cannot be collected");
            crafts.PopulateSaveData(saves.CurrentSave); crafts.LoadFromSave();
            Check(toast.currentState == CraftingState.Burnt && toast.readyElapsed >= 60, "Burnt job and elapsed collection window survive restore");
            Check(chef.RequestApplianceClean(toaster), "Physical cleanup command accepted");
            yield return Until(() => !chef.IsBusy, "Actor walks to and cleans toaster");
            Check(toast.currentState == CraftingState.Idle && saves.CurrentSave.kitchenWasteCount == 1, "Cleanup frees appliance and creates one waste unit");
            var bin = Place("kitchen_waste_bin", new Vector2Int(7, 4), "bin") as KitchenUtilityStation;
            Check(bin != null, "Waste utility is functional"); chef.Select(); bin.Interact();
            yield return Until(() => !chef.IsBusy, "Actor physically uses waste bin");
            Check(saves.CurrentSave.kitchenWasteCount == 0, "Waste bin removes only accumulated waste");
            VillaDelChef.UI.KitchenEquipmentView.Open(true);
            var buyButtons = UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None)
                .Where(button => button.name == "Buy").ToArray();
            Check(buyButtons.Length == 3, "Supply sheet exposes water, ground coffee and tea purchases");
            int coinsBefore = EconomyManager.Instance.Coins;
            foreach (var button in buyButtons) button.onClick.Invoke();
            Check(EconomyManager.Instance.Coins == coinsBefore - 12, "Three supply purchases debit the exact authored prices");
            Check(new[] { "ing_agua_potable", "ing_cafe_molido", "ing_te_seco" }.All(id => inventory.GetItemCount(id) > 0), "Purchased supplies reach inventory");
            foreach (string id in new[] { "station_cafetera", "station_hervidor" })
            {
                surface.Detach(toast); build.activeFurniture.Remove(toast); Destroy(toast.gameObject); yield return null;
                toast = (CraftingStation)Place(id, surface.gridPosition, id); Check(surface.Mount(toast, 0), "Mount new beverage appliance: " + id);
                var adapter = toast.GetComponent<ApplianceWorkstation>();
                foreach (var operation in adapter.Operations())
                {
                    yield return Prepare(chef, adapter, operation);
                    toast.SpeedUpInstantly(); toast.TickCrafting(120, DateTimeOffset.UtcNow.ToUnixTimeSeconds());
                    Check(toast.currentState == CraftingState.ReadyToCollect, "Beverage or water survives collection wait: " + operation.id);
                    int dishCount = counter.readyDishes.Count;
                    int ingredientCount = operation.output != null ? inventory.GetItemCount(operation.output.ingredientID) : 0;
                    Check(chef.RequestApplianceCollect(adapter), "Collect beverage or boiled water: " + operation.id);
                    yield return Until(() => !chef.IsBusy, "Complete beverage collection: " + operation.id, 22);
                    Check(operation.IsDish ? counter.readyDishes.Count == dishCount + 1 : inventory.GetItemCount(operation.output.ingredientID) == ingredientCount + operation.amount,
                        "Correct output destination and amount: " + operation.id);
                }
            }
            var equipment = Resources.Load<FurnitureSO>("Furniture/station_tostadora");
            int beforePurchase = EconomyManager.Instance.Coins;
            int hostsBefore = build.activeFurniture.OfType<KitchenWorkSurface>().Count();
            build.SelectFurnitureToBuild(equipment); build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(14, 4)));
            Check(build.TryPlaceObject(), "Purchase on free kitchen floor creates a real included base");
            var bought = build.activeFurniture.Last(item => item.furnitureData == equipment);
            Check(bought.SurfaceHost != null && build.activeFurniture.OfType<KitchenWorkSurface>().Count() == hostsBefore + 1,
                "Included base is tracked as an independent furniture instance");
            Check(EconomyManager.Instance.Coins == beforePurchase - equipment.cost, "Included base has no extra purchase debit");
            var boughtHost = bought.SurfaceHost;
            build.SelectFurnitureToBuild(equipment); build.UpdateHoverPosition(grid.GridToWorld(boughtHost.gridPosition));
            Check(build.TryPlaceObject(), "Second purchase uses the existing free place");
            int beforeRejected = EconomyManager.Instance.Coins;
            build.SelectFurnitureToBuild(equipment); build.UpdateHoverPosition(grid.GridToWorld(boughtHost.gridPosition));
            Check(!build.TryPlaceObject() && EconomyManager.Instance.Coins == beforeRejected, "Full worktop rejects third purchase without debit");
            build.CancelSelection();
            build.SelectFurnitureToBuild(equipment); build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(10, 10)));
            Check(!build.TryPlaceObject() && EconomyManager.Instance.Coins == beforeRejected, "Dining zone rejects automatic kitchen base");
            build.CancelSelection(); build.StartMovingObject(bought); build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(18, 4)));
            Check(build.TryPlaceObject() && bought.SurfaceHost != boughtHost && EconomyManager.Instance.Coins == beforeRejected,
                "Moving appliance remounts on new included base without repurchase");
            var emptyAfterSale = bought.SurfaceHost; build.SellObject(bought); yield return null;
            Check(!emptyAfterSale.HasMounted && EconomyManager.Instance.Coins == beforeRejected + equipment.sellPrice,
                "Sale frees only the appliance place and pays one refund");
            int beforeBaseSale = EconomyManager.Instance.Coins; build.SellObject(emptyAfterSale); yield return null;
            Check(EconomyManager.Instance.Coins == beforeBaseSale, "Included base cannot be converted into extra coins");
            build.SetBuildMode(false);
            yield return CaptureVisuals();
        }

        private IEnumerator CaptureVisuals()
        {
            foreach (var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) canvas.enabled = false;
            var surfaces = new List<KitchenWorkSurface>();
            var appliances = new List<GridObject>();
            string[] ids = { "station_batidora", "station_juguera", "station_tostadora", "station_cafetera", "station_hervidor" };
            for (int i = 0; i < 3; i++)
                surfaces.Add((KitchenWorkSurface)Place("kitchen_worktop", new Vector2Int(4 + i * 4, 10), "visual-host-" + i));
            for (int i = 0; i < ids.Length; i++)
            {
                var item = Place(ids[i], surfaces[i / 2].gridPosition, "visual-" + ids[i]);
                Check(surfaces[i / 2].Mount(item, i % 2), "Visual stage mounts " + ids[i]);
                appliances.Add(item);
            }
            Place("station_refrigerador", new Vector2Int(16, 10), "visual-fridge");
            // An existing unmodified frame provides an actor height reference.
            var frame = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Generated/CharacterFramesV2/alex/000.png");
            Check(frame != null, "Existing actor frame available for visual scale reference");
            var person = new GameObject("QA_ActorScaleReference").AddComponent<SpriteRenderer>();
            person.sprite = frame; person.sortingOrder = 20;
            person.transform.localScale = Vector3.one * (1.3f / frame.bounds.size.y);
            person.transform.position = grid.GridToWorld(new Vector2Int(7, 9));
            var camera = Add<Camera>("QA_VisualCamera");
            camera.orthographic = true; camera.orthographicSize = 4.1f;
            camera.transform.position = grid.GridToWorld(new Vector2Int(10, 10)) + new Vector3(0, 0.5f, -10);
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(0.35f, 0.39f, 0.35f);
            var target = new RenderTexture(1350, 727, 24); camera.targetTexture = target;
            string output = Path.GetFullPath("Logs/KitchenV4Visual"); Directory.CreateDirectory(output);
            var picker = typeof(VillaDelChef.PlayerInput.TouchInputManager).GetMethod("PickKitchenCollider", BindingFlags.Static | BindingFlags.NonPublic);
            foreach (int direction in new[] { 0, 90, 180, 270 })
            {
                foreach (var host in surfaces) { host.ApplyRotationVisuals(direction); host.UpdateWorldPosition(); KitchenFurniturePresentation.Ensure(host); }
                foreach (var item in appliances) { item.ApplyRotationVisuals(direction); item.UpdateWorldPosition(); KitchenFurniturePresentation.Ensure(item); }
                yield return null; yield return null;
                Physics2D.SyncTransforms();
                foreach (var item in appliances)
                {
                    var hit = item.GetComponent<Collider2D>();
                    var picked = (Collider2D)picker.Invoke(null, new object[] { (Vector2)hit.bounds.center, 0.45f, false });
                    Check(picked != null && picked.GetComponentInParent<GridObject>() == item, "Tap selects mounted appliance: " + item.furnitureData.furnitureID + " / " + direction);
                    Check(hit.isTrigger && item.transform.rotation == Quaternion.identity, "Mounted collider remains traversable and upright: " + direction);
                    var hostVisual = item.SurfaceHost.transform.Find("KitchenVisual").GetComponent<SpriteRenderer>();
                    Check(item.transform.position.y <= hostVisual.bounds.max.y && item.transform.position.y >= hostVisual.bounds.min.y,
                        "Appliance base lies on rendered support: " + item.furnitureData.furnitureID + " / " + direction);
                }
                Capture(target, Path.Combine(output, "kitchen_direction_" + direction + ".png"));
            }
            var ui = Add<VillaDelChef.UI.CookStationUI>("QA_CookingUI");
            yield return null;
            ui.OpenForAppliance(appliances[0].GetComponent<ApplianceWorkstation>());
            var overlay = GameObject.Find("CookingReferenceOverlay").GetComponent<Canvas>();
            overlay.renderMode = RenderMode.ScreenSpaceCamera; overlay.worldCamera = camera; overlay.planeDistance = 1;
            yield return null; yield return null;
            Check(overlay.isActiveAndEnabled && overlay.GetComponentsInChildren<UnityEngine.UI.Button>().Any(b => b.name == "StartRecipe"), "Cooking dialog renders with physical preparation command");
            Capture(target, Path.Combine(output, "cooking_dialog.png"));
            ui.Close(); camera.targetTexture = null; target.Release(); Destroy(target);
        }

        private IEnumerator CapturePreparation(KitchenActor actor, ApplianceWorkstation appliance, string operation)
        {
            var camera = Add<Camera>("QA_PhysicalAnimationCamera");
            camera.orthographic = true; camera.orthographicSize = 2.2f;
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(0.2f, 0.24f, 0.24f);
            camera.transform.position = (actor.transform.position + appliance.Object.transform.position) * 0.5f + new Vector3(0, 0.4f, -10);
            var target = new RenderTexture(960, 720, 24); camera.targetTexture = target;
            yield return null; yield return null;
            string directory = "Logs/CharacterAnimationQA"; Directory.CreateDirectory(directory);
            Capture(target, Path.Combine(directory, "physical_" + actor.Role + "_" + operation.Replace(':', '_') + ".png"));
            camera.targetTexture = null; target.Release(); Destroy(target); Destroy(camera.gameObject);
        }

        private static void Capture(RenderTexture target, string path)
        {
            var previous = RenderTexture.active; RenderTexture.active = target;
            var pixels = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            pixels.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0); pixels.Apply();
            File.WriteAllBytes(path, pixels.EncodeToPNG());
            RenderTexture.active = previous; Destroy(pixels);
            Check(new FileInfo(path).Length > 5000, "Unity render captured: " + Path.GetFileName(path));
        }
    }
}
#endif
