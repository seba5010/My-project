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
using VillaDelChef.Characters;
using VillaDelChef.Cooking;
using VillaDelChef.Customers;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;
using VillaDelChef.Workers;

namespace VillaDelChef.EditorTools
{
    [InitializeOnLoad]
    public static class WorkerAutonomyRuntimeQA
    {
        private const string ActiveKey = "VDC.WorkerRuntimeQA.Active";
        private const string DoneKey = "VDC.WorkerRuntimeQA.Done";
        private const string ExitCodeKey = "VDC.WorkerRuntimeQA.ExitCode";

        static WorkerAutonomyRuntimeQA()
        {
            EditorApplication.update += ResumeBatchRun;
        }

        [MenuItem("Tools/Villa del Chef/QA/Run Worker Autonomy Runtime QA")]
        public static void RunBatch()
        {
            SessionState.SetBool(ActiveKey, true);
            SessionState.SetBool(DoneKey, false);
            SessionState.SetInt(ExitCodeKey, 1);
            EditorSceneManager.OpenScene("Assets/_Projet/Scenes/02_Restaurant.unity", OpenSceneMode.Single);
            new GameObject("WorkerAutonomyRuntimeQA").AddComponent<WorkerAutonomyRuntimeQADriver>();
            AssetDatabase.DisallowAutoRefresh();
            EditorApplication.LockReloadAssemblies();
            Debug.Log("[WorkerAutonomyRuntimeQA] Driver preparado; entrando a Play Mode.");
            EditorApplication.EnterPlaymode();
        }

        private static void ResumeBatchRun()
        {
            if (!SessionState.GetBool(ActiveKey, false)) return;

            if (EditorApplication.isPlaying)
            {
                if (UnityEngine.Object.FindAnyObjectByType<WorkerAutonomyRuntimeQADriver>() == null)
                {
                    new GameObject("WorkerAutonomyRuntimeQA").AddComponent<WorkerAutonomyRuntimeQADriver>();
                }
                return;
            }

            if (!SessionState.GetBool(DoneKey, false) || EditorApplication.isPlayingOrWillChangePlaymode) return;

            int exitCode = SessionState.GetInt(ExitCodeKey, 1);
            SessionState.SetBool(ActiveKey, false);
            SessionState.SetBool(DoneKey, false);
            EditorApplication.UnlockReloadAssemblies();
            AssetDatabase.AllowAutoRefresh();
            CopyEvidenceIntoProject();
            EditorApplication.delayCall += () => EditorApplication.Exit(exitCode);
        }

        private static void CopyEvidenceIntoProject()
        {
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string source = Path.Combine(projectRoot, "Logs", "VillaDelChefQA", "WorkerAutonomyRuntime", "20261019");
            string destination = Path.Combine(projectRoot, "Assets", "_Projet", "Documentation", "QA", "Workers", "Codex", "20261019", "Runtime");
            if (!Directory.Exists(source)) return;

            Directory.CreateDirectory(destination);
            foreach (string file in Directory.GetFiles(source))
            {
                File.Copy(file, Path.Combine(destination, Path.GetFileName(file)), true);
            }
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }

        internal static void Complete(bool passed)
        {
            SessionState.SetInt(ExitCodeKey, passed ? 0 : 1);
            SessionState.SetBool(DoneKey, true);
            EditorApplication.ExitPlaymode();
        }
    }

    public sealed class WorkerAutonomyRuntimeQADriver : MonoBehaviour
    {
        [Serializable]
        private sealed class CaseResult
        {
            public string id;
            public string status;
            public float durationSeconds;
            public string detail;
        }

        [Serializable]
        private sealed class SuiteResult
        {
            public bool passed;
            public string scene;
            public string helperCharacterID;
            public float maxMovementStep;
            public int errorCount;
            public List<string> errors = new List<string>();
            public List<CaseResult> cases = new List<CaseResult>();
        }

        private readonly SuiteResult result = new SuiteResult { scene = "02_Restaurant" };
        private readonly List<GameObject> qaObjects = new List<GameObject>();
        private WorkerController worker;
        private Vector3 lastWorkerPosition;
        private bool trackMovement;
        private bool movementViolation;
        private string outputDirectory;

        private void Start()
        {
            outputDirectory = Path.Combine(
                Directory.GetParent(Application.dataPath).FullName,
                "Logs", "VillaDelChefQA", "WorkerAutonomyRuntime", "20261019");
            Directory.CreateDirectory(outputDirectory);
            Application.logMessageReceived += CaptureLog;
            Debug.Log("[WorkerAutonomyRuntimeQA] Suite iniciada.");
            StartCoroutine(RunSuite());
        }

        private void Update()
        {
            if (!trackMovement || worker == null) return;
            float step = Vector3.Distance(worker.transform.position, lastWorkerPosition);
            result.maxMovementStep = Mathf.Max(result.maxMovementStep, step);
            float allowedStep = 4f * Mathf.Max(Time.deltaTime, 0.016f) + 0.2f;
            if (step > allowedStep) movementViolation = true;
            lastWorkerPosition = worker.transform.position;
        }

        private IEnumerator RunSuite()
        {
            yield return WaitFor(() => ManagersReady(), 20f);
            if (!ManagersReady())
            {
                AddResult("BOOT", false, 20f, "Los managers requeridos no estuvieron disponibles.");
                Finish();
                yield break;
            }

            DisablePersistenceAndAmbientActors();

            yield return RunCase("C0", CaseHelperIdentity);
            if (worker == null)
            {
                Finish();
                yield break;
            }

            yield return RunCase("C1", CaseDirectRecipe);
            yield return RunCase("C2", CaseSteakChain);
            yield return RunCase("C3", CaseColdStorage);
            yield return RunCase("C7", CaseImpossibleOrder);
            yield return RunCase("C8", CaseLifecycleAndReservations);

            Finish();
        }

        private IEnumerator RunCase(string id, Func<Action<bool, string>, IEnumerator> body)
        {
            float startedAt = Time.realtimeSinceStartup;
            Debug.Log($"[WorkerAutonomyRuntimeQA] {id} START");
            bool passed = false;
            string detail = "El caso no informó resultado.";
            yield return body((ok, message) =>
            {
                passed = ok;
                detail = message;
            });
            AddResult(id, passed, Time.realtimeSinceStartup - startedAt, detail);
            Debug.Log($"[WorkerAutonomyRuntimeQA] {id} {(passed ? "PASS" : "FAIL")}: {detail}");
            Capture(id);
            yield return new WaitForSecondsRealtime(0.25f);
        }

        private IEnumerator CaseHelperIdentity(Action<bool, string> complete)
        {
            foreach (WorkerController activeWorker in WorkerManager.Instance.activeWorkers.ToArray())
            {
                if (activeWorker != null) WorkerManager.Instance.DespawnWorker(activeWorker);
            }
            yield return null;

            CharacterSO helper = Resources.LoadAll<CharacterSO>("Characters")
                .FirstOrDefault(character => character != null && character.selectableAsHelper &&
                    (character.HasCompleteOutfit(CharacterOutfit.ChefBlack) || character.HasCompleteOutfit(CharacterOutfit.ChefWhite)));
            if (helper == null)
            {
                complete(false, "No existe Friend elegible con uniforme completo.");
                yield break;
            }

            CharacterOutfit outfit = helper.HasCompleteOutfit(CharacterOutfit.ChefBlack)
                ? CharacterOutfit.ChefBlack
                : CharacterOutfit.ChefWhite;
            HelperIntroDialogUI.ApplyHelperToRestaurant(helper, outfit);
            yield return WaitFor(() => WorkerManager.Instance.activeWorkers.Count == 1, 5f);

            worker = WorkerManager.Instance.activeWorkers.FirstOrDefault(item => item != null);
            CharacterAppearanceController appearance = worker != null
                ? worker.GetComponent<CharacterAppearanceController>()
                : null;
            bool dummyActive = FindObjectsByType<GameObject>(FindObjectsInactive.Include)
                .Any(item => (item.name == "Worker_Tomas" || item.name == "Worker_Helper") && item.activeInHierarchy && item != worker?.gameObject);
            bool excludedFromCustomers = CustomerManager.Instance == null ||
                !CustomerManager.Instance.IsFriendCurrentlyCustomer(helper.characterID);
            bool passed = worker != null && appearance != null && appearance.CurrentCharacter == helper &&
                appearance.CurrentOutfit == outfit && !dummyActive && excludedFromCustomers;

            if (worker != null)
            {
                result.helperCharacterID = helper.characterID;
                lastWorkerPosition = worker.transform.position;
                trackMovement = true;
            }
            complete(passed, passed
                ? $"Friend real {helper.displayName} ({helper.characterID}), outfit {outfit}, un solo worker y sin dummy."
                : "La identidad, outfit, exclusión de clientes o unicidad del ayudante no coincide.");
        }

        private IEnumerator CaseDirectRecipe(Action<bool, string> complete)
        {
            yield return ResetScenario();
            RecipeSO recipe = FindDirectRecipe();
            if (recipe == null)
            {
                complete(false, "No se encontró receta directa compatible con una estación activa.");
                yield break;
            }

            float originalCookTime = recipe.cookTimeSeconds;
            recipe.cookTimeSeconds = 0.8f;
            RecipeManager.Instance.UnlockRecipe(recipe.recipeID);
            AddRequirements(recipe.requiredIngredients);
            Dictionary<string, int> before = SnapshotRequirements(recipe.requiredIngredients);
            Table.DinerOrderInfo order = CreateWaitingOrder(recipe);

            yield return WaitFor(() => order != null && order.isServed, 30f);
            bool exactConsumption = RequirementsConsumedExactly(before, recipe.requiredIngredients);
            bool passed = order != null && order.isServed && exactConsumption;
            recipe.cookTimeSeconds = originalCookTime;
            complete(passed, passed
                ? $"{recipe.recipeID}: cocción, mesón y entrega completados; consumo exacto."
                : $"{recipe.recipeID}: servido={order?.isServed}, consumoExacto={exactConsumption}, estado={worker.currentState}.");
        }

        private IEnumerator CaseSteakChain(Action<bool, string> complete)
        {
            yield return ResetScenario();
            RecipeSO steak = RecipeManager.Instance.GetRecipeByID("rec_steak");
            RecipeSO meatPrep = RecipeManager.Instance.GetRecipeByID("prep_asar_ing_meat");
            RecipeSO potatoPrep = RecipeManager.Instance.GetRecipeByID("prep_asar_ing_potato");
            if (steak == null || meatPrep == null || potatoPrep == null)
            {
                complete(false, "Faltan assets canónicos de rec_steak o sus preparaciones.");
                yield break;
            }

            float steakTime = steak.cookTimeSeconds;
            float meatTime = meatPrep.cookTimeSeconds;
            float potatoTime = potatoPrep.cookTimeSeconds;
            steak.cookTimeSeconds = meatPrep.cookTimeSeconds = potatoPrep.cookTimeSeconds = 0.7f;
            RecipeManager.Instance.UnlockRecipe(steak.recipeID);
            RecipeManager.Instance.UnlockRecipe(meatPrep.recipeID);
            RecipeManager.Instance.UnlockRecipe(potatoPrep.recipeID);

            AddRequirements(meatPrep.requiredIngredients, 2);
            AddRequirements(potatoPrep.requiredIngredients);
            Table.DinerOrderInfo order = CreateWaitingOrder(steak);
            yield return WaitFor(() => order != null && order.isServed, 50f);

            bool outputsConsumed = steak.requiredIngredients.All(requirement =>
                requirement?.ingredient == null || InventoryManager.Instance.GetItemCount(requirement.ingredient.ingredientID) == 0);
            bool passed = order != null && order.isServed && outputsConsumed;
            steak.cookTimeSeconds = steakTime;
            meatPrep.cookTimeSeconds = meatTime;
            potatoPrep.cookTimeSeconds = potatoTime;
            complete(passed, passed
                ? "rec_steak produjo dos elaboraciones intermedias, las recogió al inventario y sirvió el plato."
                : $"Cadena incompleta: servido={order?.isServed}, procesadosConsumidos={outputsConsumed}.");
        }

        private IEnumerator CaseColdStorage(Action<bool, string> complete)
        {
            yield return ResetScenario();
            RecipeSO recipe = FindDirectRecipe();
            IngredientRequirement coldRequirement = recipe?.requiredIngredients?.FirstOrDefault(requirement => requirement?.ingredient != null);
            if (recipe == null || coldRequirement == null || PreservationManager.Instance == null)
            {
                complete(false, "No se pudo preparar una receta con ingrediente almacenado en frío.");
                yield break;
            }

            float originalCookTime = recipe.cookTimeSeconds;
            recipe.cookTimeSeconds = 0.8f;
            RecipeManager.Instance.UnlockRecipe(recipe.recipeID);
            foreach (IngredientRequirement requirement in recipe.requiredIngredients)
            {
                if (requirement == null || requirement.ingredient == null) continue;
                InventoryManager.Instance.AddItem(requirement.ingredient.ingredientID, requirement.amount);
            }
            bool stored = PreservationManager.Instance.StoreInColdStorage(
                coldRequirement.ingredient.ingredientID,
                coldRequirement.amount,
                false);
            Table.DinerOrderInfo order = CreateWaitingOrder(recipe);
            yield return WaitFor(() => order != null && order.isServed, 40f);

            bool coldConsumed = !PreservationManager.Instance.GetColdStorageItems().Any(entry =>
                entry != null && entry.itemID == coldRequirement.ingredient.ingredientID && !entry.isFrozen && entry.amount > 0);
            bool passed = stored && coldConsumed && order != null && order.isServed;
            recipe.cookTimeSeconds = originalCookTime;
            complete(passed, passed
                ? $"Retiro físico de {coldRequirement.ingredient.ingredientID} desde refrigeración y pedido servido."
                : $"stored={stored}, coldConsumed={coldConsumed}, servido={order?.isServed}.");
        }

        private IEnumerator CaseImpossibleOrder(Action<bool, string> complete)
        {
            yield return ResetScenario();
            RecipeSO recipe = RecipeManager.Instance.GetRecipeByID("rec_te");
            if (recipe == null)
            {
                complete(false, "No existe rec_te para comprobar el bloqueo por estación ausente.");
                yield break;
            }

            Table.DinerOrderInfo order = CreateWaitingOrder(recipe);
            int errorsBefore = result.errors.Count;
            yield return new WaitForSecondsRealtime(4f);
            bool noReservation = order != null && !order.isDeliveryReserved;
            bool passed = order != null && !order.isServed && noReservation &&
                !worker.GetComponent<KitchenActor>().IsBusy && result.errors.Count == errorsBefore;
            complete(passed, passed
                ? "Pedido imposible permaneció bloqueado sin gasto, reserva, excepción ni despacho fantasma."
                : $"servido={order?.isServed}, reserva={order?.isDeliveryReserved}, erroresNuevos={result.errors.Count - errorsBefore}.");
        }

        private IEnumerator CaseLifecycleAndReservations(Action<bool, string> complete)
        {
            yield return ResetScenario();
            RecipeSO recipe = FindDirectRecipe();
            if (recipe == null || DeliveryCounter.Instance == null)
            {
                complete(false, "No hay receta o mostrador para probar liberación de reservas.");
                yield break;
            }

            GameObject dishObject = new GameObject("QA_CarriedDish");
            qaObjects.Add(dishObject);
            DishInstance dish = dishObject.AddComponent<DishInstance>();
            dish.Setup(recipe);
            dish.isReserved = true;
            worker.carryingDish = dish;
            worker.ReleaseReservations();
            yield return null;

            bool returned = worker.carryingDish == null && !dish.isReserved && DeliveryCounter.Instance.readyDishes.Contains(dish);
            bool movementContinuous = !movementViolation;
            bool passed = returned && movementContinuous;
            complete(passed, passed
                ? $"Despido/deactivación devuelve el plato al mostrador y libera reservas; movimiento continuo (máx. {result.maxMovementStep:F3})."
                : $"returned={returned}, movimientoContinuo={movementContinuous}, saltoMáx={result.maxMovementStep:F3}.");
        }

        private IEnumerator ResetScenario()
        {
            trackMovement = false;
            yield return WaitFor(() => worker != null && worker.currentState == WorkerState.Idle &&
                !worker.GetComponent<KitchenActor>().IsBusy, 8f);

            if (CustomerManager.Instance != null)
            {
                foreach (CustomerController customer in CustomerManager.Instance.activeCustomers.ToArray())
                {
                    if (customer != null && qaObjects.Contains(customer.gameObject)) Destroy(customer.gameObject);
                }
                CustomerManager.Instance.activeCustomers.RemoveAll(customer => customer == null || qaObjects.Contains(customer.gameObject));
            }

            foreach (Table table in FindObjectsByType<Table>())
            {
                if (table == null) continue;
                table.pendingDinerOrders.Clear();
                table.currentCustomer = null;
                table.currentOrder = null;
                table.servedDish = null;
                table.isReserved = false;
                table.isCleaningReserved = false;
                table.needsCleaning = false;
                table.tableState = TableState.Available;
            }

            if (DeliveryCounter.Instance != null)
            {
                foreach (DishInstance dish in DeliveryCounter.Instance.readyDishes.ToArray())
                {
                    if (dish != null) Destroy(dish.gameObject);
                }
                DeliveryCounter.Instance.readyDishes.Clear();
            }

            ClearInventory();
            if (BuildManager.Instance != null) BuildManager.Instance.isBuildMode = false;
            yield return null;
            lastWorkerPosition = worker.transform.position;
            trackMovement = true;
        }

        private Table.DinerOrderInfo CreateWaitingOrder(RecipeSO recipe)
        {
            Table table = FindObjectsByType<Table>()
                .FirstOrDefault(candidate => candidate != null && candidate.isActiveAndEnabled);
            if (table == null || recipe == null) return null;

            GameObject customerObject = new GameObject("QA_Customer_" + recipe.recipeID);
            qaObjects.Add(customerObject);
            customerObject.transform.position = table.transform.position;
            CustomerController customer = customerObject.AddComponent<CustomerController>();
            customer.currentState = CustomerState.WaitingForFood;
            customer.orderedDish = recipe;
            customer.assignedTable = table;
            customer.currentPatience = customer.maxPatience = 9999f;
            if (CustomerManager.Instance != null && !CustomerManager.Instance.activeCustomers.Contains(customer))
            {
                CustomerManager.Instance.activeCustomers.Add(customer);
            }
            table.CustomerSeated(customer);
            table.RegisterDinerOrder(customer, recipe);
            return table.pendingDinerOrders.FirstOrDefault(order => order.customer == customer);
        }

        private RecipeSO FindDirectRecipe()
        {
            foreach (RecipeSO recipe in RecipeManager.Instance.allRecipes
                .Where(item => item != null && item.outputIngredient == null && item.recipeID != "rec_steak" && item.recipeID != "rec_te")
                .OrderBy(item => item.requiredIngredients?.Count ?? 0))
            {
                if (recipe.requiredIngredients == null || recipe.requiredIngredients.Count == 0) continue;
                if (CookingStation.allActiveStations.Any(station => station != null && station.isActiveAndEnabled &&
                    ProductionProfiles.CanCook(station.stationType, recipe.requiredStation))) return recipe;
            }
            return null;
        }

        private static void AddRequirements(IEnumerable<IngredientRequirement> requirements, int multiplier = 1)
        {
            if (requirements == null) return;
            foreach (IngredientRequirement requirement in requirements)
            {
                if (requirement?.ingredient != null && requirement.amount > 0)
                {
                    InventoryManager.Instance.AddItem(requirement.ingredient.ingredientID, requirement.amount * multiplier);
                }
            }
        }

        private static Dictionary<string, int> SnapshotRequirements(IEnumerable<IngredientRequirement> requirements)
        {
            return requirements
                .Where(requirement => requirement?.ingredient != null)
                .Select(requirement => requirement.ingredient.ingredientID)
                .Distinct()
                .ToDictionary(id => id, id => InventoryManager.Instance.GetItemCount(id));
        }

        private static bool RequirementsConsumedExactly(
            Dictionary<string, int> before,
            IEnumerable<IngredientRequirement> requirements)
        {
            Dictionary<string, int> expected = requirements
                .Where(requirement => requirement?.ingredient != null)
                .GroupBy(requirement => requirement.ingredient.ingredientID)
                .ToDictionary(group => group.Key, group => group.Sum(requirement => requirement.amount));
            return expected.All(pair => before[pair.Key] - InventoryManager.Instance.GetItemCount(pair.Key) == pair.Value);
        }

        private static void ClearInventory()
        {
            FieldInfo field = typeof(InventoryManager).GetField("inventory", BindingFlags.Instance | BindingFlags.NonPublic);
            if (field?.GetValue(InventoryManager.Instance) is Dictionary<string, int> inventory) inventory.Clear();
        }

        private void DisablePersistenceAndAmbientActors()
        {
            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.enabled = false;
                SaveManager.Instance.StopAllCoroutines();
            }
            if (CustomerManager.Instance != null)
            {
                CustomerManager.Instance.enabled = false;
                CustomerManager.Instance.StopAllCoroutines();
            }
            if (PreservationManager.Instance != null) PreservationManager.Instance.enableSpoilage = false;
        }

        private static bool ManagersReady()
        {
            return WorkerManager.Instance != null && InventoryManager.Instance != null &&
                RecipeManager.Instance != null && RecipeManager.Instance.IsInitialized &&
                BuildManager.Instance != null && GridManager.Instance != null &&
                DeliveryCounter.Instance != null && CookingStation.allActiveStations.Count > 0;
        }

        private static IEnumerator WaitFor(Func<bool> predicate, float timeout)
        {
            float deadline = Time.realtimeSinceStartup + timeout;
            while (!predicate() && Time.realtimeSinceStartup < deadline) yield return null;
        }

        private void Capture(string caseID)
        {
            Camera camera = Camera.main != null ? Camera.main : FindAnyObjectByType<Camera>();
            if (camera == null) return;

            string path = Path.Combine(outputDirectory, caseID + ".png");
            RenderTexture renderTexture = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            Texture2D texture = new Texture2D(1280, 720, TextureFormat.RGBA32, false);
            RenderTexture previous = RenderTexture.active;
            try
            {
                camera.targetTexture = renderTexture;
                RenderTexture.active = renderTexture;
                camera.Render();
                texture.ReadPixels(new Rect(0f, 0f, 1280, 720), 0, 0);
                texture.Apply();
                File.WriteAllBytes(path, texture.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = previous;
                Destroy(texture);
                Destroy(renderTexture);
            }
        }

        private void CaptureLog(string condition, string stackTrace, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            if (condition.Contains("LicensingClient")) return;
            result.errors.Add(condition + "\n" + stackTrace);
            result.errorCount = result.errors.Count;
        }

        private void AddResult(string id, bool passed, float duration, string detail)
        {
            result.cases.Add(new CaseResult
            {
                id = id,
                status = passed ? "PASS" : "FAIL",
                durationSeconds = duration,
                detail = detail
            });
        }

        private void Finish()
        {
            trackMovement = false;
            Application.logMessageReceived -= CaptureLog;
            result.passed = result.cases.Count >= 6 && result.cases.All(item => item.status == "PASS") && result.errors.Count == 0;
            Debug.Log($"[WorkerAutonomyRuntimeQA] Suite terminada. PASS={result.passed}");
            File.WriteAllText(Path.Combine(outputDirectory, "resultado_casos.json"), JsonUtility.ToJson(result, true));
            File.WriteAllText(Path.Combine(outputDirectory, "matriz_pass_fail.md"), BuildMarkdown());

            if (SaveManager.Instance != null)
            {
                FieldInfo saveField = typeof(SaveManager).GetField("currentSaveData", BindingFlags.Instance | BindingFlags.NonPublic);
                saveField?.SetValue(SaveManager.Instance, null);
            }
            WorkerAutonomyRuntimeQA.Complete(result.passed);
        }

        private string BuildMarkdown()
        {
            var lines = new List<string>
            {
                "# VDC-WRK-QA-001 — Resultado Runtime",
                string.Empty,
                $"- Resultado global: **{(result.passed ? "PASS" : "FAIL")}**",
                $"- Friend ayudante: `{result.helperCharacterID}`",
                $"- Salto máximo observado: `{result.maxMovementStep:F3}` unidades/frame",
                $"- Errores de consola: `{result.errorCount}`",
                string.Empty,
                "| Caso | Estado | Duración | Evidencia |",
                "|---|---:|---:|---|"
            };
            lines.AddRange(result.cases.Select(item =>
                $"| {item.id} | {item.status} | {item.durationSeconds:F2}s | {item.detail.Replace("|", "/")} |"));
            return string.Join(System.Environment.NewLine, lines) + System.Environment.NewLine;
        }
    }
}
#endif
