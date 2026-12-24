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
    /// PRUEBAS_POOL_CLIENTES: casos faltantes F1-F8 de AUDIT_PRUEBAS_POOL_CLIENTES.md
    /// y cobertura del camino de carga perezosa en CustomerManager.SelectEligibleFriendAppearance
    /// cuando availableFriends está vacío (respaldado por CharacterCatalog).
    /// </summary>
    [TestFixture]
    [Category("PRUEBAS_POOL_CLIENTES")]
    public sealed class PoolClientesFaltantesEditModeTests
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

        private MockSaveManager mockSaveManager;
        private CustomerManager customers;

        [SetUp]
        public void SetUp()
        {
            CharacterCatalog.ResetCacheForTests();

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

            mockSaveManager = Track(new GameObject("PoolClientes_MockSave")).AddComponent<MockSaveManager>();
            mockSaveManager.CurrentSave = new SaveData();
            SetStaticField(typeof(SaveManager), "_instance", mockSaveManager);

            customers = Track(new GameObject("PoolClientes_CustomerManager")).AddComponent<CustomerManager>();
            SetStaticField(typeof(CustomerManager), "<Instance>k__BackingField", customers);
        }

        [TearDown]
        public void TearDown()
        {
            if (customers != null && customers.activeCustomers != null)
            {
                customers.activeCustomers.Clear();
            }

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

            CharacterCatalog.ResetCacheForTests();
        }

        #region Casos F1-F8 (AUDIT_PRUEBAS_POOL_CLIENTES.md)

        [Test]
        public void F1_Personaje_SinWalkAndIdleValido_NoEsElegibleComoComensal()
        {
            var personaje = Track(ScriptableObject.CreateInstance<CharacterSO>());
            personaje.characterID = "sin_movimiento";
            personaje.canAppearAsCustomer = true;
            personaje.normalMovementSprites = new Sprite[0];
            personaje.normalAnimator = Track(new AnimatorOverrideController());

            mockSaveManager.CurrentSave = new SaveData
            {
                selectedPlayerCharacterID = "alex",
                selectedHelperCharacterID = string.Empty
            };

            bool elegible = IsEligibleCustomerAppearance(personaje);

            Assert.IsFalse(elegible, "Sin frames de caminar/reposar válidos no debe ser elegible como comensal.");
        }

        [Test]
        public void F2_Personaje_SinAnimatorNormal_NoEsElegibleComoComensal()
        {
            var personaje = Track(ScriptableObject.CreateInstance<CharacterSO>());
            personaje.characterID = "sin_animator";
            personaje.canAppearAsCustomer = true;
            personaje.normalMovementSprites = CreateValidMovementSprites();
            personaje.normalAnimator = null;

            mockSaveManager.CurrentSave = new SaveData
            {
                selectedPlayerCharacterID = "alex",
                selectedHelperCharacterID = string.Empty
            };

            bool elegible = IsEligibleCustomerAppearance(personaje);

            Assert.IsFalse(elegible, "Falta GetAnimator(Normal, false) => no elegible como comensal.");
        }

        [Test]
        public void F3_Helper_SinOutfitChefCompleto_ResolveHelperDevuelveNull_Y_NoSeExcluyeDelPool()
        {
            var helper = Track(ScriptableObject.CreateInstance<CharacterSO>());
            helper.name = "ayudante_sin_chef";
            helper.characterID = "ayudante_sin_chef";
            helper.selectableAsHelper = true;
            helper.canAppearAsCustomer = true;
            // Sin whiteChefAnimator / blackChefAnimator ni previews => HasCompleteOutfit false.

            RegisterCharacterInCatalogCache(helper);

            var data = mockSaveManager.CurrentSave;
            data.selectedHelperCharacterID = helper.characterID;
            data.selectedPlayerCharacterID = "alex";

            var resuelto = data.ResolveHelper();
            Assert.IsNull(resuelto, "Sin outfit de chef completo, ResolveHelper() debe devolver null.");

            var excluded = InvokeGetExcludedDinerIdentities(data);
            Assert.IsFalse(excluded.Contains(helper.characterID),
                "Helper sin outfit de chef no debe excluirse del pool de comensales.");
            Assert.IsTrue(excluded.Contains("alex"), "El jugador sí debe excluirse.");
        }

        [Test]
        public void F4_GetExcludedDinerIdentities_SaveNulo_DevuelveHashSetVacio_SinExcepcion()
        {
            HashSet<string> resultado = null;
            Assert.DoesNotThrow(() => resultado = InvokeGetExcludedDinerIdentities(null));

            Assert.IsNotNull(resultado);
            Assert.IsEmpty(resultado, "Con save == null el conjunto de excluidos debe estar vacío.");
        }

        [Test]
        public void F5_IsFriendCurrentlyCustomer_ActiveCustomersVacio_Nulo_DevuelveFalse_SinNRE()
        {
            Assert.IsFalse(customers.IsFriendCurrentlyCustomer("alex"),
                "Lista vacía => false, sin excepción.");
            Assert.IsFalse(customers.IsFriendCurrentlyCustomer(null), "charID null => false.");
            Assert.IsFalse(customers.IsFriendCurrentlyCustomer(string.Empty), "charID vacío => false.");
            Assert.IsFalse(customers.IsFriendCurrentlyCustomer("   "), "charID solo espacios => false.");
        }

        [Test]
        public void F6_Personaje_ConCharacterIDVacio_NoEsElegibleComoComensal()
        {
            var personaje = Track(ScriptableObject.CreateInstance<CharacterSO>());
            personaje.characterID = string.Empty;
            personaje.canAppearAsCustomer = true;
            personaje.normalMovementSprites = CreateValidMovementSprites();
            personaje.normalAnimator = Track(new AnimatorOverrideController());

            bool elegible = IsEligibleCustomerAppearance(personaje);

            Assert.IsFalse(elegible, "characterID vacío => IsEligibleCustomerAppearance debe devolver false.");
        }

        [Test]
        public void F7_AvailableFriends_MezclaElegiblesYNoElegibles_FiltraSoloElegibles()
        {
            var elegible = CreateValidCustomerCharacter("elegible_01");

            var noElegible = Track(ScriptableObject.CreateInstance<CharacterSO>());
            noElegible.characterID = "no_elegible_02";
            noElegible.canAppearAsCustomer = false;

            customers.availableFriends = new List<CharacterSO> { elegible, noElegible };
            mockSaveManager.CurrentSave = new SaveData
            {
                selectedPlayerCharacterID = "otro",
                selectedHelperCharacterID = string.Empty
            };

            var resultado = InvokePrivate<List<CharacterSO>>(customers, "GetEligibleFriends");

            Assert.AreEqual(1, resultado.Count, "Debe filtrar solo al elegible.");
            Assert.AreSame(elegible, resultado[0]);
            Assert.IsFalse(resultado.Contains(noElegible));
        }

        [Test]
        public void F8_AvailableFriends_DuplicadosPorCharacterID_SeDeduplican()
        {
            var copiaA = CreateValidCustomerCharacter("duplicado_x");
            var copiaB = CreateValidCustomerCharacter("duplicado_x");

            customers.availableFriends = new List<CharacterSO> { copiaA, copiaB };
            mockSaveManager.CurrentSave = new SaveData
            {
                selectedPlayerCharacterID = "otro",
                selectedHelperCharacterID = string.Empty
            };

            var resultado = InvokePrivate<List<CharacterSO>>(customers, "GetEligibleFriends");

            Assert.AreEqual(1, resultado.Count, "Duplicados por characterID deben deduplicarse.");
            Assert.AreSame(copiaA, resultado[0]);
        }

        #endregion

        #region Camino nuevo de carga perezosa (availableFriends vacío + CharacterCatalog)

        [Test]
        public void CargaPerezosa_AvailableFriendsVacio_NuncaDevuelveJugadorNiAyudanteContratado()
        {
            List<CharacterSO> helperPool = HelperIntroDialogUI.GetEligibleHelperFriends()
                .Where(c => c != null && IsEligibleCustomerAppearance(c))
                .OrderBy(c => c.characterID, StringComparer.OrdinalIgnoreCase)
                .ToList();
            Assert.GreaterOrEqual(helperPool.Count, 3,
                "Se requieren al menos 3 Friends elegibles como ayudante y comensal en CharacterCatalog.");

            CharacterSO player = helperPool[0];
            CharacterSO helper = helperPool[1];

            customers.availableFriends = new List<CharacterSO>();
            mockSaveManager.CurrentSave = new SaveData
            {
                selectedPlayerCharacterID = player.characterID,
                selectedHelperCharacterID = helper.characterID,
                helperChefOutfit = HelperIntroDialogUI.ResolveDefaultChefOutfit(helper)
            };

            for (int i = 0; i < 30; i++)
            {
                CharacterSO selected = customers.SelectEligibleFriendAppearance();
                Assert.IsNotNull(selected, "Debe existir al menos un Friend elegible en el catálogo.");
                Assert.IsTrue(IsEligibleCustomerAppearance(selected),
                    "El personaje devuelto por carga perezosa debe ser elegible como comensal.");
                Assert.AreNotEqual(player.characterID, selected.characterID,
                    "La carga perezosa nunca debe devolver al jugador.");
                Assert.AreNotEqual(helper.characterID, selected.characterID,
                    "La carga perezosa nunca debe devolver al ayudante contratado.");
            }
        }

        [Test]
        public void CargaPerezosa_AvailableFriendsVacio_NoDevuelvePersonajeQueYaEstaComiendo()
        {
            List<CharacterSO> catalogCustomers = LoadEligibleCatalogCustomers();
            Assert.GreaterOrEqual(catalogCustomers.Count, 3,
                "Se requieren al menos 3 Friends elegibles como comensal en CharacterCatalog.");

            CharacterSO player = catalogCustomers[0];
            CharacterSO expectedRemaining = catalogCustomers[catalogCustomers.Count - 1];

            customers.availableFriends = new List<CharacterSO>();
            mockSaveManager.CurrentSave = new SaveData
            {
                selectedPlayerCharacterID = player.characterID,
                selectedHelperCharacterID = string.Empty
            };

            for (int i = 1; i < catalogCustomers.Count - 1; i++)
            {
                AddActiveCustomer(catalogCustomers[i]);
            }

            for (int i = 0; i < 10; i++)
            {
                CharacterSO selected = customers.SelectEligibleFriendAppearance();
                Assert.AreSame(expectedRemaining, selected,
                    "No debe devolver ningún personaje que ya está comiendo; solo queda el último libre.");
            }
        }

        [Test]
        public void CargaPerezosa_AvailableFriendsVacio_DevuelveNullSiNoHayElegibles()
        {
            List<CharacterSO> catalogCustomers = LoadEligibleCatalogCustomers();
            Assert.GreaterOrEqual(catalogCustomers.Count, 1,
                "Se requiere al menos 1 Friend elegible en CharacterCatalog.");

            customers.availableFriends = new List<CharacterSO>();
            mockSaveManager.CurrentSave = new SaveData
            {
                selectedPlayerCharacterID = catalogCustomers[0].characterID,
                selectedHelperCharacterID = string.Empty
            };

            for (int i = 1; i < catalogCustomers.Count; i++)
            {
                AddActiveCustomer(catalogCustomers[i]);
            }

            CharacterSO selected = customers.SelectEligibleFriendAppearance();
            Assert.IsNull(selected,
                "Cuando todos los Friends del catálogo están excluidos o comiendo, SelectEligibleFriendAppearance debe devolver null.");
        }

        #endregion

        #region Helpers

        private CharacterSO CreateValidCustomerCharacter(string id)
        {
            var character = Track(ScriptableObject.CreateInstance<CharacterSO>());
            character.name = id;
            character.characterID = id;
            character.canAppearAsCustomer = true;
            character.normalMovementSprites = CreateValidMovementSprites();
            character.normalAnimator = Track(new AnimatorOverrideController());
            return character;
        }

        private Sprite[] CreateValidMovementSprites()
        {
            var sprites = new Sprite[32];
            for (int i = 0; i < sprites.Length; i++)
            {
                sprites[i] = CreateDummySprite();
            }
            return sprites;
        }

        private Sprite CreateDummySprite()
        {
            Texture2D tex = Track(new Texture2D(2, 2));
            return Track(Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f)));
        }

        private void AddActiveCustomer(CharacterSO appearance)
        {
            var go = Track(new GameObject($"ActiveCustomer_{appearance.characterID}"));
            var controller = go.AddComponent<CustomerController>();
            controller.characterAppearance = appearance;
            customers.activeCustomers.Add(controller);
        }

        private static List<CharacterSO> LoadEligibleCatalogCustomers()
        {
            List<string> ids = CharacterCatalog.GetIds(CharacterFilter.Customer);
            var list = new List<CharacterSO>(ids.Count);
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (string id in ids)
            {
                CharacterSO ch = CharacterCatalog.Load(id);
                if (IsEligibleCustomerAppearance(ch) && seen.Add(ch.characterID))
                {
                    list.Add(ch);
                }
            }
            return list;
        }

        private static void RegisterCharacterInCatalogCache(CharacterSO character)
        {
            CharacterCatalog.GetIds(CharacterFilter.All);
            FieldInfo cacheField = typeof(CharacterCatalog).GetField("_cache", StaticFlags);
            Assert.IsNotNull(cacheField, "CharacterCatalog._cache no encontrado.");
            var cache = (Dictionary<string, CharacterSO>)cacheField.GetValue(null);
            cache[character.characterID] = character;
        }

        private static bool IsEligibleCustomerAppearance(CharacterSO character)
        {
            MethodInfo method = typeof(CustomerManager).GetMethod("IsEligibleCustomerAppearance", StaticFlags);
            Assert.IsNotNull(method, "CustomerManager.IsEligibleCustomerAppearance no encontrado.");
            return (bool)method.Invoke(null, new object[] { character });
        }

        private static HashSet<string> InvokeGetExcludedDinerIdentities(SaveData save)
        {
            MethodInfo method = typeof(CustomerManager).GetMethod("GetExcludedDinerIdentities", StaticFlags);
            Assert.IsNotNull(method, "CustomerManager.GetExcludedDinerIdentities no encontrado.");
            return (HashSet<string>)method.Invoke(null, new object[] { save });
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

        private static T InvokePrivate<T>(object target, string methodName, params object[] args)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, InstanceFlags);
            Assert.IsNotNull(method, $"No se encontró el método {methodName} en {target.GetType().Name}.");
            return (T)method.Invoke(target, args);
        }

        #endregion
    }
}
#endif
