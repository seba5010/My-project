#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.Save;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// EXP_KITCHEN2: exp_kitchen no se vende hasta que exista su sala interior.
    /// Verifica que RestaurantBootstrap no cree su cartel en runtime, que ninguna
    /// ruta de compra la acepte y que un save antiguo que ya la tenga comprada
    /// siga cargando sin error y sin perderla al volver a guardar.
    /// </summary>
    [Category("VDC_EXP_KITCHEN")]
    public sealed class ExpKitchenEditModeTests
    {
        // R19: mock polimórfico de SaveManager. El campo privado base
        // currentSaveData queda en null, así que SaveGame() no escribe a disco.
        private sealed class MockSaveManager : SaveManager
        {
            private SaveData mockData = new SaveData();

            public override SaveData CurrentSave
            {
                get => mockData;
                set => mockData = value;
            }

            public override SaveData SaveData => mockData;

            public override void MarkDirty()
            {
                isSaveDirty = true;
            }
        }

        private readonly List<Object> createdObjects = new List<Object>();
        private readonly List<GameObject> spawnedSigns = new List<GameObject>();

        private GameObject saveGO;
        private MockSaveManager save;
        private ExpansionManager previousExpansionManager;
        private GridManager previousGridManager;
        private SaveManager previousSaveManager;

        [SetUp]
        public void SetUp()
        {
            // Aislamiento de singletons: no heredar estado de otras suites.
            previousExpansionManager = ExpansionManager.Instance;
            SetStaticPropertyOrField(typeof(ExpansionManager), "Instance", null);

            previousGridManager = GridManager.Instance;
            SetStaticPropertyOrField(typeof(GridManager), "Instance", null);

            previousSaveManager = SaveManager.ExistingInstance;
            saveGO = new GameObject("ExpKitchen_Test_Save");
            save = saveGO.AddComponent<MockSaveManager>();
            SetStaticField(typeof(SaveManager), "_instance", save);
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = spawnedSigns.Count - 1; i >= 0; i--)
            {
                if (spawnedSigns[i] != null) Object.DestroyImmediate(spawnedSigns[i]);
            }
            spawnedSigns.Clear();

            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null) Object.DestroyImmediate(createdObjects[i]);
            }
            createdObjects.Clear();

            SetStaticField(typeof(SaveManager), "_instance", previousSaveManager);
            previousSaveManager = null;

            if (saveGO != null)
            {
                Object.DestroyImmediate(saveGO);
                saveGO = null;
            }
            save = null;

            SetStaticPropertyOrField(typeof(GridManager), "Instance", previousGridManager);
            previousGridManager = null;

            SetStaticPropertyOrField(typeof(ExpansionManager), "Instance", previousExpansionManager);
            previousExpansionManager = null;
        }

        [Test]
        public void ExpKitchen_RuntimeSign_IsNotCreated()
        {
            var host = new GameObject("ExpKitchen_Test_Bootstrap");
            createdObjects.Add(host);
            var bootstrap = host.AddComponent<RestaurantBootstrap>();

            bool kitchenExistedBefore = FindSign(ExpansionCatalogGate.KitchenExpansionID) != null;
            int expectedSpawns = CountMissingSellableSigns();
            HashSet<GameObject> signsBefore = CollectSignInstanceIds();

            InvokePrivate(bootstrap, "SpawnInitialExpansionSigns");
            CollectSpawnedSigns(signsBefore);

            Assert.IsFalse(ExpansionCatalogGate.IsSellable(ExpansionCatalogGate.KitchenExpansionID),
                "exp_kitchen no debe ser vendible mientras no tenga sala interior.");
            Assert.IsTrue(ExpansionCatalogGate.IsSellable("exp_crops"),
                "Las demás expansiones conservan su venta.");
            if (expectedSpawns > 0)
            {
                Assert.Greater(spawnedSigns.Count, 0,
                    "El barrido debe seguir creando carteles para las expansiones vendibles que falten.");
            }
            Assert.IsFalse(ContainsSpawnedKitchenSign(),
                "RestaurantBootstrap no debe crear el cartel de exp_kitchen en runtime.");
            if (!kitchenExistedBefore)
            {
                Assert.IsTrue(FindSign(ExpansionCatalogGate.KitchenExpansionID) == null,
                    "No debe existir ningún cartel de exp_kitchen tras el barrido.");
            }
        }

        [Test]
        public void ExpKitchen_CannotBePurchased()
        {
            ExpansionSO realKitchen = Resources.Load<ExpansionSO>("Expansions/exp_kitchen");
            Assert.IsTrue(realKitchen != null,
                "exp_kitchen.asset debe conservarse: esta tarea no borra el asset ni su arte.");
            Assert.IsFalse(ExpansionCatalogGate.IsSellable(realKitchen.expansionID),
                "El asset real de exp_kitchen debe quedar fuera de venta.");

            var host = new GameObject("ExpKitchen_Test_ExpansionManager");
            createdObjects.Add(host);
            var manager = host.AddComponent<ExpansionManager>();

            ExpansionSO kitchen = CreateExpansion(ExpansionCatalogGate.KitchenExpansionID);
            ExpansionSO control = CreateExpansion("exp_control_test");

            Assert.IsTrue(manager.CanUnlockExpansion(control, out string controlReason),
                $"El control con los mismos requisitos debe ser comprable. Motivo: {controlReason}");

            Assert.IsFalse(manager.CanUnlockExpansion(kitchen, out string reason),
                "exp_kitchen no debe poder comprarse.");
            Assert.AreEqual(ExpansionCatalogGate.NotSellableReason, reason,
                "El rechazo debe venir de la compuerta de catálogo, no de nivel o monedas.");

            Assert.IsFalse(manager.UnlockExpansion(kitchen),
                "UnlockExpansion debe rechazar exp_kitchen.");
            Assert.IsFalse(manager.IsExpansionUnlocked(ExpansionCatalogGate.KitchenExpansionID),
                "El intento rechazado no debe desbloquearla.");
        }

        [Test]
        public void ExpKitchen_AlreadyPurchasedSave_LoadsAndStaysUnlocked()
        {
            var host = new GameObject("ExpKitchen_Test_LoadSave");
            createdObjects.Add(host);
            var manager = host.AddComponent<ExpansionManager>();

            var catalog = new List<ExpansionSO>(Resources.LoadAll<ExpansionSO>("Expansions"));
            Assert.IsTrue(catalog.Exists(e => e != null && e.expansionID == ExpansionCatalogGate.KitchenExpansionID),
                "El catálogo de Resources debe conservar exp_kitchen.");
            SetPrivateField(manager, "allExpansions", catalog);

            var saveData = new SaveData();
            saveData.NormalizeCollections();
            saveData.unlockedExpansions.Add(ExpansionCatalogGate.KitchenExpansionID);
            saveData.unlockedExpansions.Add("exp_crops");

            // No debe lanzar: la carga de saves antiguos no pasa por la compuerta de venta.
            manager.LoadFromSaveData(saveData);

            Assert.IsTrue(manager.IsExpansionUnlocked(ExpansionCatalogGate.KitchenExpansionID),
                "Un save antiguo con exp_kitchen comprada debe seguir cargando.");
            Assert.IsTrue(manager.IsExpansionUnlocked("exp_crops"),
                "El resto de expansiones compradas también debe cargar.");

            var roundtrip = new SaveData();
            roundtrip.NormalizeCollections();
            manager.PopulateSaveData(roundtrip);
            CollectionAssert.Contains(roundtrip.unlockedExpansions, ExpansionCatalogGate.KitchenExpansionID,
                "La expansión ya comprada no debe perderse al volver a guardar.");
        }

        private ExpansionSO CreateExpansion(string id)
        {
            ExpansionSO exp = ScriptableObject.CreateInstance<ExpansionSO>();
            exp.expansionID = id;
            exp.displayName = id;
            exp.requiredRestaurantLevel = 1;
            exp.costGold = 0;
            exp.requiredMasteryStars = 0;
            createdObjects.Add(exp);
            return exp;
        }

        private static HashSet<GameObject> CollectSignInstanceIds()
        {
            var ids = new HashSet<GameObject>();
            foreach (ExpansionSign sign in Object.FindObjectsByType<ExpansionSign>(FindObjectsInactive.Include))
            {
                if (sign != null) ids.Add(sign.gameObject);
            }
            return ids;
        }

        private void CollectSpawnedSigns(HashSet<GameObject> idsBefore)
        {
            foreach (ExpansionSign sign in Object.FindObjectsByType<ExpansionSign>(FindObjectsInactive.Include))
            {
                if (sign == null) continue;
                if (!idsBefore.Contains(sign.gameObject))
                {
                    spawnedSigns.Add(sign.gameObject);
                }
            }
        }

        private bool ContainsSpawnedKitchenSign()
        {
            foreach (GameObject go in spawnedSigns)
            {
                if (go == null) continue;
                ExpansionSign sign = go.GetComponent<ExpansionSign>();
                if (sign != null && sign.expansionData != null &&
                    sign.expansionData.expansionID == ExpansionCatalogGate.KitchenExpansionID)
                {
                    return true;
                }
            }
            return false;
        }

        private static int CountMissingSellableSigns()
        {
            int missing = 0;
            foreach (ExpansionSO exp in Resources.LoadAll<ExpansionSO>("Expansions"))
            {
                if (exp == null || !ExpansionCatalogGate.IsSellable(exp.expansionID)) continue;
                if (FindSign(exp.expansionID) == null) missing++;
            }
            return missing;
        }

        private static ExpansionSign FindSign(string expansionID)
        {
            foreach (ExpansionSign sign in Object.FindObjectsByType<ExpansionSign>(FindObjectsInactive.Include))
            {
                if (sign != null && sign.expansionData != null && sign.expansionData.expansionID == expansionID)
                {
                    return sign;
                }
            }
            return null;
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"No se encontró el campo {fieldName}.");
            field.SetValue(target, value);
        }

        private static void SetStaticField(System.Type type, string fieldName, object value)
        {
            FieldInfo field = type.GetField(fieldName,
                BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"No se encontró el campo estático {fieldName}.");
            field.SetValue(null, value);
        }

        private static void SetStaticPropertyOrField(System.Type type, string memberName, object value)
        {
            PropertyInfo prop = type.GetProperty(memberName,
                BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (prop != null && prop.CanWrite)
            {
                prop.SetValue(null, value);
                return;
            }

            FieldInfo backing = type.GetField($"<{memberName}>k__BackingField",
                                    BindingFlags.Static | BindingFlags.NonPublic)
                                ?? type.GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic)
                                ?? type.GetField(memberName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(backing, $"No se encontró el miembro estático {memberName}.");
            backing.SetValue(null, value);
        }

        private static void InvokePrivate(object target, string methodName)
        {
            MethodInfo method = target.GetType().GetMethod(methodName,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(method, $"No se encontró el método {methodName}.");
            method.Invoke(target, null);
        }
    }
}
#endif
