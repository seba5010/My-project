#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Characters;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Managers;
using VillaDelChef.Progression;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;
using VillaDelChef.Workers;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// QA_ELENCO_CLIENTES: contrato del elenco social (AGENTS.md 4.5).
    /// - El protagonista y el ayudante activo nunca son comensales.
    /// - Al cambiar de ayudante, el anterior vuelve al pool.
    /// - Los comensales visten ropa casual (rnormal), nunca uniforme de chef.
    /// - Nunca se inventa un comensal dummy si hay Friends disponibles.
    /// - No hay dos comensales con la misma identidad mientras haya otros libres.
    /// - El mono de escena (worker_helper / worker_tomas) no entra al restaurante.
    /// </summary>
    [TestFixture]
    [Category("QA_ELENCO_CLIENTES")]
    public sealed class CastCustomerEligibilityEditModeTests
    {
        private sealed class MockSaveManager : SaveManager
        {
            private SaveData mockData = new SaveData();

            public override SaveData CurrentSave
            {
                get => mockData;
                set => mockData = value;
            }

            public override SaveData SaveData => mockData;
            public override bool SaveGame() => true;

            public override void MarkDirty()
            {
                isSaveDirty = true;
            }
        }

        private const BindingFlags StaticFlags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private const BindingFlags InstanceFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private readonly List<UnityEngine.Object> created = new List<UnityEngine.Object>();
        private readonly Dictionary<FieldInfo, object> previousFields = new Dictionary<FieldInfo, object>();
        private readonly Dictionary<PropertyInfo, object> previousProperties = new Dictionary<PropertyInfo, object>();

        private MockSaveManager save;
        private CustomerManager customers;
        private List<CharacterSO> cast;
        private List<CharacterSO> customerEligible;
        private List<CharacterSO> helperEligible;

        [SetUp]
        public void SetUp()
        {
            CaptureField(typeof(RuntimeLifecycle), "quitting");
            CaptureField(typeof(WorkerController), nameof(WorkerController.ShowHelperBubbles));
            CaptureField(typeof(SaveManager), "_instance");
            CaptureField(typeof(SaveManager), "_applicationQuitting");
            CaptureField(typeof(RecipeManager), "_instance");
            CaptureField(typeof(CustomerManager), "<Instance>k__BackingField");
            CaptureField(typeof(WorkerManager), "<Instance>k__BackingField");
            CaptureProperty(typeof(BuildManager), nameof(BuildManager.Instance));
            CaptureProperty(typeof(RestaurantOperatingManager), nameof(RestaurantOperatingManager.Instance));
            CaptureProperty(typeof(ProgressionManager), nameof(ProgressionManager.Instance));

            SetStaticField(typeof(RuntimeLifecycle), "quitting", false);
            SetStaticField(typeof(SaveManager), "_applicationQuitting", false);
            SetStaticField(typeof(RecipeManager), "_instance", null);
            SetStaticField(typeof(WorkerController), nameof(WorkerController.ShowHelperBubbles), false);
            SetStaticField(typeof(CustomerManager), "<Instance>k__BackingField", null);
            SetStaticField(typeof(WorkerManager), "<Instance>k__BackingField", null);
            SetStaticProperty(typeof(BuildManager), nameof(BuildManager.Instance), null);
            SetStaticProperty(typeof(RestaurantOperatingManager), nameof(RestaurantOperatingManager.Instance), null);
            SetStaticProperty(typeof(ProgressionManager), nameof(ProgressionManager.Instance), null);

            save = Track(new GameObject("QA_ELENCO_Save")).AddComponent<MockSaveManager>();
            save.CurrentSave = new SaveData();
            SetStaticField(typeof(SaveManager), "_instance", save);

            customers = Track(new GameObject("QA_ELENCO_Customers")).AddComponent<CustomerManager>();
            SetStaticField(typeof(CustomerManager), "<Instance>k__BackingField", customers);

            cast = LoadCast();
            customerEligible = cast.Where(IsEligibleCustomerAppearance).ToList();
            helperEligible = HelperIntroDialogUI.GetEligibleHelperFriends()
                .Where(c => c != null && IsEligibleCustomerAppearance(c))
                .OrderBy(c => c.characterID, StringComparer.OrdinalIgnoreCase)
                .ToList();

            customers.availableFriends = new List<CharacterSO>(cast);
            customers.availableCustomerTypes =
                new List<CustomerSO> { Track(ScriptableObject.CreateInstance<CustomerSO>()) };
        }

        [TearDown]
        public void TearDown()
        {
            WorkerManager workers = WorkerManager.Instance;
            if (workers != null && workers.activeWorkers != null)
            {
                for (int i = workers.activeWorkers.Count - 1; i >= 0; i--)
                {
                    WorkerController worker = workers.activeWorkers[i];
                    if (worker != null) UnityEngine.Object.DestroyImmediate(worker.gameObject);
                }
                workers.activeWorkers.Clear();
            }

            if (customers != null) customers.activeCustomers.Clear();

            for (int i = created.Count - 1; i >= 0; i--)
            {
                if (created[i] != null) UnityEngine.Object.DestroyImmediate(created[i]);
            }
            created.Clear();

            foreach (KeyValuePair<FieldInfo, object> entry in previousFields)
                entry.Key.SetValue(null, entry.Value);
            previousFields.Clear();

            foreach (KeyValuePair<PropertyInfo, object> entry in previousProperties)
                entry.Key.SetValue(null, entry.Value);
            previousProperties.Clear();
        }

        [Test]
        public void ProtagonistAndHelper_AreExcluded_AndRotationReturnsPreviousHelper()
        {
            Assert.GreaterOrEqual(helperEligible.Count, 3, "Se requieren al menos 3 Friends con uniforme y rnormal completos.");

            CharacterSO protagonist = helperEligible[0];
            CharacterSO firstHelper = helperEligible[1];
            CharacterSO secondHelper = helperEligible[2];
            customers.availableFriends = new List<CharacterSO> { protagonist, firstHelper, secondHelper };

            save.CurrentSave.selectedPlayerCharacterID = protagonist.characterID;
            save.CurrentSave.selectedHelperCharacterID = firstHelper.characterID;
            save.CurrentSave.helperChefOutfit = HelperIntroDialogUI.ResolveDefaultChefOutfit(firstHelper);

            Assert.AreSame(secondHelper, customers.SelectEligibleFriendAppearance(),
                "Con protagonista y ayudante excluidos solo queda el tercer Friend.");

            save.CurrentSave.selectedHelperCharacterID = secondHelper.characterID;
            save.CurrentSave.helperChefOutfit = HelperIntroDialogUI.ResolveDefaultChefOutfit(secondHelper);

            Assert.AreSame(firstHelper, customers.SelectEligibleFriendAppearance(),
                "El ayudante anterior debe volver al pool y el nuevo quedar excluido.");

            save.CurrentSave.selectedPlayerCharacterID = firstHelper.characterID;
            Assert.AreSame(protagonist, customers.SelectEligibleFriendAppearance(),
                "Cambiar el protagonista también libera al anterior para el pool.");
        }

        [Test]
        public void ActiveFriend_IsNeverDuplicated_WhileOthersAreAvailable()
        {
            Assert.GreaterOrEqual(customerEligible.Count, 2, "Se requieren al menos 2 Friends elegibles como comensales.");
            CharacterSO first = customerEligible[0];
            CharacterSO second = customerEligible[1];
            customers.availableFriends = new List<CharacterSO> { first, second };
            save.CurrentSave = new SaveData();

            CustomerController activeFirst = Track(new GameObject("QA_ELENCO_ActiveFirst")).AddComponent<CustomerController>();
            activeFirst.characterAppearance = first;
            customers.activeCustomers.Add(activeFirst);
            Assert.AreSame(second, customers.SelectEligibleFriendAppearance(),
                "No puede repetirse el Friend que ya está en una mesa si hay otro libre.");

            CustomerController activeSecond = Track(new GameObject("QA_ELENCO_ActiveSecond")).AddComponent<CustomerController>();
            activeSecond.characterAppearance = second;
            customers.activeCustomers.Add(activeSecond);
            Assert.IsNull(customers.SelectEligibleFriendAppearance(),
                "Sin Friends libres debe devolverse null, nunca un dummy ni un duplicado.");

            customers.activeCustomers.Remove(activeFirst);
            Assert.AreSame(first, customers.SelectEligibleFriendAppearance(),
                "Al retirarse un comensal su identidad vuelve a estar disponible.");
        }

        [Test]
        public void NoEligibleFriend_DoesNotCreateGenericCustomer()
        {
            Assert.GreaterOrEqual(customerEligible.Count, 1);
            CharacterSO protagonist = customerEligible[0];
            customers.availableFriends = new List<CharacterSO> { protagonist };
            save.CurrentSave = new SaveData { selectedPlayerCharacterID = protagonist.characterID };

            BuildManager build = Track(new GameObject("QA_ELENCO_Build")).AddComponent<BuildManager>();
            SetStaticProperty(typeof(BuildManager), nameof(BuildManager.Instance), build);
            build.activeFurniture.Add(CreateTableWithChairs(2));

            RestaurantOperatingManager operating = Track(new GameObject("QA_ELENCO_Op")).AddComponent<RestaurantOperatingManager>();
            SetStaticProperty(typeof(RestaurantOperatingManager), nameof(RestaurantOperatingManager.Instance), operating);
            SetPrivateField(operating, "isOpen", true);
            SetInstanceProperty(operating, "State", RestaurantOperatingState.Open);

            MethodInfo canAdmit = typeof(CustomerManager).GetMethod("CanAdmitCustomers", InstanceFlags);
            Assert.IsNotNull(canAdmit, "CustomerManager.CanAdmitCustomers no encontrado.");
            Assert.IsTrue((bool)canAdmit.Invoke(customers, new object[] { 1 }),
                "Precondición: hay mesa libre y el restaurante está abierto.");

            Assert.IsNull(customers.SelectEligibleFriendAppearance());
            Assert.IsNull(customers.CreateSingleCustomerInstance(),
                "Sin ningún Friend disponible no debe instanciarse un cliente genérico.");
            Assert.IsEmpty(customers.activeCustomers);
        }

        [Test]
        public void RestoreWaitingDiners_SkipsIneligibleFriendAppearance()
        {
            BuildManager build = Track(new GameObject("QA_ELENCO_BuildRestore")).AddComponent<BuildManager>();
            SetStaticProperty(typeof(BuildManager), nameof(BuildManager.Instance), build);
            Table table = CreateTableWithChairs(1);
            table.gridPosition = new Vector2Int(4, 4);
            Chair chair = table.chairs[0];
            chair.gridPosition = new Vector2Int(4, 3);
            build.activeFurniture.Add(table);

            CharacterSO tomas = Resources.Load<CharacterSO>("Characters/tomas");
            Assert.IsNotNull(tomas);
            customers.availableFriends = new List<CharacterSO> { tomas };
            CustomerSO type = Track(ScriptableObject.CreateInstance<CustomerSO>());
            type.customerID = "qa_restore_type";
            customers.availableCustomerTypes = new List<CustomerSO> { type };

            RecipeSO recipe = Track(ScriptableObject.CreateInstance<RecipeSO>());
            recipe.recipeID = "qa_restore_recipe";
            RecipeManager recipes = Track(new GameObject("QA_ELENCO_RecipeManager")).AddComponent<RecipeManager>();
            recipes.allRecipes = new List<RecipeSO> { recipe };
            SetStaticField(typeof(RecipeManager), "_instance", recipes);

            save.CurrentSave = new SaveData
            {
                waitingDiners = new List<WaitingDinerSaveEntry>
                {
                    new WaitingDinerSaveEntry
                    {
                        tableX = 4, tableY = 4, chairX = 4, chairY = 3,
                        characterID = tomas.characterID,
                        customerID = "qa_restore_type",
                        recipeID = "qa_restore_recipe",
                        patience = 30f,
                        maxPatience = 60f
                    }
                }
            };

            InvokePrivate(customers, "RestoreDinersAtTables", build, save);

            Assert.IsEmpty(customers.activeCustomers,
                "Un Friend que ya no puede ser comensal no debe restaurarse como cliente.");
            Assert.IsFalse(chair.isOccupied);
        }

        [Test]
        public void CustomerSetup_AlwaysUsesNormalOutfit_NeverChef()
        {
            Assert.GreaterOrEqual(helperEligible.Count, 1);
            CharacterSO character = helperEligible[0];
            Assert.IsTrue(character.HasValidWalkAndIdle());
            Assert.IsNotNull(character.GetAnimator(CharacterOutfit.Normal, false));

            CustomerSO archetype = Track(ScriptableObject.CreateInstance<CustomerSO>());
            archetype.customerID = "qa_elenco_archetype";
            archetype.characterSprite = character.GetPreviewSprite(CharacterOutfit.ChefBlack, false)
                                         ?? character.normalPreview;

            GameObject customerObject = Track(new GameObject("QA_ELENCO_CustomerSetup"));
            customerObject.AddComponent<SpriteRenderer>();
            CustomerController controller = customerObject.AddComponent<CustomerController>();
            controller.Setup(archetype, character, Vector2Int.zero, Vector2Int.zero, asParty: true);

            Assert.AreSame(character, controller.characterAppearance);
            Assert.IsNotNull(controller.appearanceController);
            Assert.AreEqual(CharacterOutfit.Normal, controller.appearanceController.CurrentOutfit,
                "Un comensal debe vestir rnormal aunque el arquetipo o la ficha tengan uniformes de chef.");

            Animator animator = customerObject.GetComponent<Animator>();
            Assert.IsNotNull(animator);
            Assert.AreSame(character.GetAnimator(CharacterOutfit.Normal, false),
                animator.runtimeAnimatorController,
                "El Animator del comensal debe ser el de ropa normal.");

            if (character.blackChefAnimator != null)
                Assert.AreNotSame(character.blackChefAnimator, animator.runtimeAnimatorController);
            if (character.whiteChefAnimator != null)
                Assert.AreNotSame(character.whiteChefAnimator, animator.runtimeAnimatorController);
        }

        [Test]
        public void MonkeyAndMerchants_NeverEnterRestaurantCast()
        {
            CharacterSO tomas = Resources.Load<CharacterSO>("Characters/tomas");
            Assert.IsNotNull(tomas, "Se espera el CharacterSO del comerciante Tomás.");
            Assert.IsFalse(tomas.canAppearAsCustomer);
            Assert.IsFalse(tomas.selectableAsHelper);
            Assert.IsFalse(IsEligibleCustomerAppearance(tomas));

            customers.availableFriends = new List<CharacterSO> { tomas };
            save.CurrentSave = new SaveData();
            Assert.IsNull(customers.SelectEligibleFriendAppearance());
            Assert.IsNull(new SaveData { selectedHelperCharacterID = "tomas" }.ResolveHelper());
            CollectionAssert.DoesNotContain(HelperIntroDialogUI.GetEligibleHelperFriends(), tomas);

            WorkerManager workers = Track(new GameObject("QA_ELENCO_Workers")).AddComponent<WorkerManager>();
            SetStaticField(typeof(WorkerManager), "<Instance>k__BackingField", workers);
            WorkerSO monkeyWorker = Resources.Load<WorkerSO>("Workers/worker_tomas");
            Assert.IsNotNull(monkeyWorker, "El asset del mono debe conservarse intacto (AGENTS 4.5).");
            workers.SpawnWorker(monkeyWorker, new Vector2Int(16, 4));
            Assert.IsEmpty(workers.activeWorkers,
                "El WorkerSO del mono no puede entrar a la cocina sin contrato de ayudante.");

            CharacterSO monkeyCharacter = Resources.Load<CharacterSO>("Characters/worker_helper");
            if (monkeyCharacter != null)
                Assert.IsFalse(IsEligibleCustomerAppearance(monkeyCharacter),
                    "El mono preservado para la villa jamás debe ser comensal del restaurante.");
        }

        [Test]
        public void CustomerIdentity_MatchesLegacyAssetNameAndCanonicalId()
        {
            CharacterSO alias = Track(ScriptableObject.CreateInstance<CharacterSO>());
            alias.name = "legacy_alias";
            alias.characterID = "canon_id";

            CustomerController active = Track(new GameObject("QA_ELENCO_AliasCustomer")).AddComponent<CustomerController>();
            active.characterAppearance = alias;
            customers.activeCustomers.Add(active);

            Assert.IsTrue(customers.IsFriendCurrentlyCustomer("legacy_alias"),
                "Un save antiguo puede guardar el nombre del asset en vez del characterID.");
            Assert.IsTrue(customers.IsFriendCurrentlyCustomer("  CANON_ID  "));
            Assert.IsFalse(customers.IsFriendCurrentlyCustomer("otro_personaje"));
        }

        [Test]
        public void HelperRotation_WorkerManagerKeepsCastConsistent()
        {
            Assert.GreaterOrEqual(helperEligible.Count, 3);
            CharacterSO protagonist = helperEligible[0];
            CharacterSO firstHelper = helperEligible[1];
            CharacterSO secondHelper = helperEligible[2];
            customers.availableFriends = new List<CharacterSO> { protagonist, firstHelper, secondHelper };

            save.CurrentSave.selectedPlayerCharacterID = protagonist.characterID;
            save.CurrentSave.selectedHelperCharacterID = firstHelper.characterID;
            save.CurrentSave.helperChefOutfit = HelperIntroDialogUI.ResolveDefaultChefOutfit(firstHelper);

            WorkerManager workers = Track(new GameObject("QA_ELENCO_Workers")).AddComponent<WorkerManager>();
            SetStaticField(typeof(WorkerManager), "<Instance>k__BackingField", workers);
            workers.ReconcileHelper(save.CurrentSave);

            Assert.AreEqual(1, workers.activeWorkers.Count);
            CharacterAppearanceController appearance = workers.activeWorkers[0].GetComponent<CharacterAppearanceController>();
            Assert.IsNotNull(appearance);
            Assert.AreSame(firstHelper, appearance.CurrentCharacter);
            Assert.AreSame(secondHelper, customers.SelectEligibleFriendAppearance());

            save.CurrentSave.selectedHelperCharacterID = secondHelper.characterID;
            save.CurrentSave.helperChefOutfit = HelperIntroDialogUI.ResolveDefaultChefOutfit(secondHelper);
            workers.ReconcileHelper(save.CurrentSave);

            Assert.AreEqual(1, workers.activeWorkers.Count, "El relevo no debe dejar dos ayudantes activos.");
            appearance = workers.activeWorkers[0].GetComponent<CharacterAppearanceController>();
            Assert.AreSame(secondHelper, appearance.CurrentCharacter);
            Assert.AreSame(firstHelper, customers.SelectEligibleFriendAppearance(),
                "El ayudante anterior debe reingresar al pool de comensales.");
        }

        [Test]
        public void PartyAdmission_RequiresEnoughUniqueFriends()
        {
            Assert.GreaterOrEqual(customerEligible.Count, 2);
            CharacterSO first = customerEligible[0];
            CharacterSO second = customerEligible[1];
            customers.availableFriends = new List<CharacterSO> { first, second };
            customers.maxSimultaneousCustomers = 8;
            save.CurrentSave = new SaveData();

            BuildManager build = Track(new GameObject("QA_ELENCO_BuildParty")).AddComponent<BuildManager>();
            SetStaticProperty(typeof(BuildManager), nameof(BuildManager.Instance), build);
            build.activeFurniture.Add(CreateTableWithChairs(4));

            RestaurantOperatingManager operating = Track(new GameObject("QA_ELENCO_OpParty")).AddComponent<RestaurantOperatingManager>();
            SetStaticProperty(typeof(RestaurantOperatingManager), nameof(RestaurantOperatingManager.Instance), operating);
            SetPrivateField(operating, "isOpen", true);
            SetInstanceProperty(operating, "State", RestaurantOperatingState.Open);

            ProgressionManager progression = Track(new GameObject("QA_ELENCO_Prog")).AddComponent<ProgressionManager>();
            SetStaticProperty(typeof(ProgressionManager), nameof(ProgressionManager.Instance), progression);
            SetPrivateField(progression, "currentLevel", 10);

            Assert.IsTrue(customers.HasAvailableTableForParty(3), "Precondición: mesa para el grupo.");
            Assert.IsFalse(customers.TrySpawnCustomerParty(3),
                "Un grupo de 3 no puede admitirse con solo 2 Friends únicos disponibles.");
            Assert.IsEmpty(customers.activeCustomers,
                "No debe crearse un grupo parcial ni repetir identidades.");
        }

        private static List<CharacterSO> LoadCast()
        {
            return Resources.LoadAll<CharacterSO>("Characters")
                .Where(c => c != null && !string.IsNullOrEmpty(c.characterID))
                .OrderBy(c => c.characterID, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private static bool IsEligibleCustomerAppearance(CharacterSO character)
        {
            MethodInfo method = typeof(CustomerManager).GetMethod("IsEligibleCustomerAppearance", StaticFlags);
            Assert.IsNotNull(method, "CustomerManager.IsEligibleCustomerAppearance no encontrado.");
            return (bool)method.Invoke(null, new object[] { character });
        }

        private Table CreateTableWithChairs(int chairCount)
        {
            GameObject tableObject = Track(new GameObject($"QA_ELENCO_Table_{chairCount}"));
            Table table = tableObject.AddComponent<Table>();
            FurnitureSO furniture = Track(ScriptableObject.CreateInstance<FurnitureSO>());
            furniture.furnitureID = $"qa_elenco_table_{chairCount}";
            furniture.sizeX = 2;
            furniture.sizeY = 2;
            furniture.maxDinersCapacity = chairCount;
            table.furnitureData = furniture;

            for (int i = 0; i < chairCount; i++)
            {
                Chair chair = Track(new GameObject($"QA_ELENCO_Chair_{i}")).AddComponent<Chair>();
                chair.attachedTable = table;
                table.chairs.Add(chair);
            }
            return table;
        }

        private T Track<T>(T obj) where T : UnityEngine.Object
        {
            if (obj != null) created.Add(obj);
            return obj;
        }

        private void CaptureField(Type type, string fieldName)
        {
            FieldInfo field = type.GetField(fieldName, StaticFlags);
            Assert.IsNotNull(field, $"No se encontró el campo estático {type.Name}.{fieldName}.");
            if (!previousFields.ContainsKey(field)) previousFields.Add(field, field.GetValue(null));
        }

        private void CaptureProperty(Type type, string propertyName)
        {
            PropertyInfo property = type.GetProperty(propertyName, StaticFlags);
            Assert.IsNotNull(property, $"No se encontró la propiedad estática {type.Name}.{propertyName}.");
            if (!previousProperties.ContainsKey(property)) previousProperties.Add(property, property.GetValue(null));
        }

        private static void SetStaticField(Type type, string fieldName, object value)
        {
            FieldInfo field = type.GetField(fieldName, StaticFlags);
            Assert.IsNotNull(field, $"No se encontró el campo estático {type.Name}.{fieldName}.");
            field.SetValue(null, value);
        }

        private static void SetStaticProperty(Type type, string propertyName, object value)
        {
            PropertyInfo property = type.GetProperty(propertyName, StaticFlags);
            Assert.IsNotNull(property, $"No se encontró la propiedad estática {type.Name}.{propertyName}.");
            property.SetValue(null, value);
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, InstanceFlags);
            Assert.IsNotNull(field, $"No se encontró el campo {fieldName} en {target.GetType().Name}.");
            field.SetValue(target, value);
        }

        private static void SetInstanceProperty(object target, string propertyName, object value)
        {
            PropertyInfo property = target.GetType().GetProperty(propertyName, InstanceFlags);
            Assert.IsNotNull(property, $"No se encontró la propiedad {propertyName} en {target.GetType().Name}.");
            property.SetValue(target, value);
        }

        private static void InvokePrivate(object target, string methodName, params object[] args)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, InstanceFlags);
            Assert.IsNotNull(method, $"No se encontró el método {methodName} en {target.GetType().Name}.");
            method.Invoke(target, args);
        }
    }
}
#endif
