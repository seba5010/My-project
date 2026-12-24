#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using VillaDelChef.Characters;
using VillaDelChef.Customers;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_CHARACTER_CATALOG")]
    public class CharacterCatalogEditModeTests
    {
        private const string CharactersFolder = "Assets/_Projet/Resources/Characters";
        private const string IndexJsonPath = "Assets/_Projet/Resources/Characters/character_index.json";

        [SetUp]
        public void SetUp()
        {
            CharacterCatalog.ResetCacheForTests();
        }

        [TearDown]
        public void TearDown()
        {
            CharacterCatalog.ResetCacheForTests();
        }

        [Test]
        public void CharacterIndexJson_MatchesAllCharacterSOsAndFlagsExactly()
        {
            Assert.IsTrue(File.Exists(IndexJsonPath), $"No existe {IndexJsonPath}");
            string json = File.ReadAllText(IndexJsonPath);
            var root = JsonUtility.FromJson<CharacterIndexRoot>(json);
            Assert.IsNotNull(root, "character_index.json no pudo deserializarse.");
            Assert.IsNotNull(root.characters, "character_index.json no contiene 'characters'.");

            string[] guids = AssetDatabase.FindAssets("t:CharacterSO", new[] { CharactersFolder });
            var expectedById = new Dictionary<string, CharacterSO>(StringComparer.OrdinalIgnoreCase);
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var so = AssetDatabase.LoadAssetAtPath<CharacterSO>(path);
                Assert.IsNotNull(so, $"No se pudo cargar CharacterSO en {path}");
                string id = string.IsNullOrWhiteSpace(so.characterID) ? so.name : so.characterID.Trim();
                expectedById[id] = so;
            }

            Assert.AreEqual(expectedById.Count, root.characters.Length,
                "El índice JSON debe listar exactamente la misma cantidad de CharacterSO que Resources/Characters.");

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var entry in root.characters)
            {
                Assert.IsNotNull(entry);
                Assert.IsFalse(string.IsNullOrWhiteSpace(entry.id), "Entrada con id vacío en character_index.json.");
                Assert.IsTrue(seen.Add(entry.id), $"ID duplicado en character_index.json: {entry.id}");
                Assert.IsTrue(expectedById.TryGetValue(entry.id, out CharacterSO so),
                    $"El índice contiene '{entry.id}' pero no existe en Resources/Characters.");

                Assert.AreEqual(so.displayName ?? string.Empty, entry.displayName ?? string.Empty, $"displayName distinto para {entry.id}");
                Assert.AreEqual(so.selectableAsPlayer, entry.selectableAsPlayer, $"selectableAsPlayer distinto para {entry.id}");
                Assert.AreEqual(so.selectableAsHelper, entry.selectableAsHelper, $"selectableAsHelper distinto para {entry.id}");
                Assert.AreEqual(so.canAppearAsCustomer, entry.selectableAsCustomer, $"selectableAsCustomer distinto para {entry.id}");
            }
        }

        [Test]
        public void CharacterCatalog_Load_ReturnsCorrectAssetAndCachesIt()
        {
            Assert.IsFalse(CharacterCatalog.IsUsingFallbackLoadAll, "Debe usar character_index.json y no caer a LoadAll.");

            List<string> allIds = CharacterCatalog.GetIds(CharacterFilter.All);
            Assert.Greater(allIds.Count, 0);

            string targetId = allIds[0];
            CharacterSO first = CharacterCatalog.Load(targetId);
            Assert.IsNotNull(first);
            Assert.IsTrue(string.Equals(targetId, first.characterID, StringComparison.OrdinalIgnoreCase));

            CharacterSO second = CharacterCatalog.Load(targetId.ToUpperInvariant());
            Assert.AreSame(first, second, "Load debe devolver la instancia cacheada sin recargar.");
        }

        [Test]
        public void CharacterCatalog_Filters_MatchCharacterSOFlags()
        {
            List<string> allIds = CharacterCatalog.GetIds(CharacterFilter.All);
            List<string> playerIds = CharacterCatalog.GetIds(CharacterFilter.Player);
            List<string> helperIds = CharacterCatalog.GetIds(CharacterFilter.Helper);
            List<string> customerIds = CharacterCatalog.GetIds(CharacterFilter.Customer);

            Assert.Greater(allIds.Count, 0);
            Assert.Greater(playerIds.Count, 0);
            Assert.Greater(helperIds.Count, 0);
            Assert.Greater(customerIds.Count, 0);

            foreach (string id in allIds)
            {
                Assert.IsTrue(CharacterCatalog.TryGetEntry(id, out var entry));
                // Personajes deshabilitados temporalmente (decisión del dueño 2026-12-24) no se ofrecen.
                bool disabled = TemporarilyDisabledCharacters.IsDisabled(id);
                Assert.AreEqual(entry.selectableAsPlayer && !disabled, playerIds.Contains(id), $"Filtro Player inconsistente para {id}");
                Assert.AreEqual(entry.selectableAsHelper && !disabled, helperIds.Contains(id), $"Filtro Helper inconsistente para {id}");
                Assert.AreEqual(entry.selectableAsCustomer && !disabled, customerIds.Contains(id), $"Filtro Customer inconsistente para {id}");
            }
        }

        [Test]
        public void CharacterCatalog_ReleaseAndReleaseAllExcept_UpdatesCache()
        {
            List<string> allIds = CharacterCatalog.GetIds(CharacterFilter.All);
            Assert.GreaterOrEqual(allIds.Count, 3);

            string id0 = allIds[0];
            string id1 = allIds[1];
            string id2 = allIds[2];

            CharacterCatalog.Load(id0);
            CharacterCatalog.Load(id1);
            CharacterCatalog.Load(id2);
            Assert.GreaterOrEqual(CharacterCatalog.CachedCount, 3);

            CharacterCatalog.Release(id0);
            int afterReleaseOne = CharacterCatalog.CachedCount;
            Assert.Less(afterReleaseOne, 3);

            CharacterCatalog.ReleaseAllExcept(new[] { id1 });
            Assert.AreEqual(1, CharacterCatalog.CachedCount, "Solo debe quedar id1 en caché después de ReleaseAllExcept.");
        }

        [Test]
        public void CharacterCatalog_TrimUnused_RespectsIntervalAndAllowsForce()
        {
            List<string> allIds = CharacterCatalog.GetIds(CharacterFilter.All);
            Assert.GreaterOrEqual(allIds.Count, 3);

            string id0 = allIds[0];
            string id1 = allIds[1];
            string id2 = allIds[2];

            CharacterCatalog.Load(id0);
            CharacterCatalog.Load(id1);
            CharacterCatalog.Load(id2);
            Assert.IsTrue(CharacterCatalog.IsCached(id0));
            Assert.IsTrue(CharacterCatalog.IsCached(id1));
            Assert.IsTrue(CharacterCatalog.IsCached(id2));

            bool firstTrim = CharacterCatalog.TrimUnused(new[] { id0 });
            Assert.IsTrue(firstTrim, "La primera llamada a TrimUnused debe ejecutarse.");
            Assert.IsTrue(CharacterCatalog.IsCached(id0), "id0 está en keepIds y debe permanecer en caché.");
            Assert.IsFalse(CharacterCatalog.IsCached(id1), "id1 debe salir de caché tras TrimUnused.");
            Assert.IsFalse(CharacterCatalog.IsCached(id2), "id2 debe salir de caché tras TrimUnused.");

            CharacterCatalog.Load(id1);
            Assert.IsTrue(CharacterCatalog.IsCached(id1));

            bool secondTrim = CharacterCatalog.TrimUnused(new[] { id0 });
            Assert.IsFalse(secondTrim, "TrimUnused debe respetar el intervalo mínimo de 60s y no ejecutarse de inmediato.");
            Assert.IsTrue(CharacterCatalog.IsCached(id1), "Al omitirse TrimUnused por intervalo, id1 permanece en caché.");

            bool forcedTrim = CharacterCatalog.TrimUnused(new[] { id0 }, force: true);
            Assert.IsTrue(forcedTrim, "TrimUnused con force=true (cierre de jornada) debe ejecutarse aunque no haya pasado el intervalo.");
            Assert.IsFalse(CharacterCatalog.IsCached(id1), "id1 debe salir de caché tras TrimUnused forzado.");
            Assert.IsTrue(CharacterCatalog.IsCached(id0), "id0 debe permanecer protegido en caché.");
        }

        private sealed class MockSaveManager : SaveManager
        {
            private SaveData _data = new SaveData();
            public override SaveData CurrentSave { get => _data; set => _data = value; }
            public override SaveData SaveData => _data;
            public override bool SaveGame() => true;
            public override void MarkDirty() { }
        }

        [Test]
        public void CustomerManager_ReleaseDepartedCustomer_RemovesFromCacheAndProtectsActivePlayerAndHelper()
        {
            List<string> customerIds = CharacterCatalog.GetIds(CharacterFilter.Customer);
            Assert.GreaterOrEqual(customerIds.Count, 4, "Se requieren al menos 4 personajes elegibles.");

            string playerId = customerIds[0];
            string helperId = customerIds[1];
            string departingCustomerId = customerIds[2];
            string otherCustomerId = customerIds[3];

            CharacterSO playerSO = CharacterCatalog.Load(playerId);
            CharacterSO helperSO = CharacterCatalog.Load(helperId);
            CharacterSO departingSO = CharacterCatalog.Load(departingCustomerId);
            CharacterSO otherSO = CharacterCatalog.Load(otherCustomerId);
            Assert.IsNotNull(playerSO);
            Assert.IsNotNull(helperSO);
            Assert.IsNotNull(departingSO);
            Assert.IsNotNull(otherSO);

            FieldInfo saveField = typeof(SaveManager).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic);
            FieldInfo cmField = typeof(CustomerManager).GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
            object prevSave = saveField?.GetValue(null);
            object prevCm = cmField?.GetValue(null);

            var created = new List<UnityEngine.Object>();
            try
            {
                var saveGo = new GameObject("TestSaveManager");
                created.Add(saveGo);
                var mockSave = saveGo.AddComponent<MockSaveManager>();
                mockSave.CurrentSave = new SaveData
                {
                    selectedPlayerCharacterID = playerId,
                    selectedHelperCharacterID = helperId
                };
                saveField?.SetValue(null, mockSave);

                var cmGo = new GameObject("TestCustomerManager");
                created.Add(cmGo);
                var cm = cmGo.AddComponent<CustomerManager>();
                cmField?.SetValue(null, cm);

                var cust1Go = new GameObject("TestCustomer1");
                created.Add(cust1Go);
                var cust1 = cust1Go.AddComponent<CustomerController>();
                cust1.characterAppearance = departingSO;

                var cust2Go = new GameObject("TestCustomer2");
                created.Add(cust2Go);
                var cust2 = cust2Go.AddComponent<CustomerController>();
                cust2.characterAppearance = departingSO;

                cm.activeCustomers.Add(cust1);
                cm.activeCustomers.Add(cust2);

                // Si cust1 se va pero cust2 sigue activo con el mismo characterID, NO debe liberarse.
                cm.NotifyCustomerRemoved(cust1, departingCustomerId);
                Assert.IsTrue(CharacterCatalog.IsCached(departingCustomerId),
                    "No debe liberarse el characterID mientras otro cliente activo lo siga usando.");

                // Cuando el último cliente con ese ID se va, sí debe liberarse del caché.
                cm.NotifyCustomerRemoved(cust2, departingCustomerId);
                Assert.IsFalse(CharacterCatalog.IsCached(departingCustomerId),
                    "Al irse el último cliente con ese characterID, debe salir del caché.");

                // Nunca debe liberar al jugador ni al ayudante actual, ni siquiera al forzar TrimUnused.
                cm.ReleaseCustomerCharacterIfUnused(playerId);
                cm.ReleaseCustomerCharacterIfUnused(helperId);
                cm.TrimUnusedCharacterCache(force: true);

                Assert.IsTrue(CharacterCatalog.IsCached(playerId), "El jugador actual nunca debe liberarse del caché.");
                Assert.IsTrue(CharacterCatalog.IsCached(helperId), "El ayudante actual nunca debe liberarse del caché.");
                Assert.IsFalse(CharacterCatalog.IsCached(otherCustomerId), "Un personaje sin uso debe liberarse en TrimUnused.");
            }
            finally
            {
                for (int i = created.Count - 1; i >= 0; i--)
                {
                    if (created[i] != null) UnityEngine.Object.DestroyImmediate(created[i]);
                }
                saveField?.SetValue(null, prevSave);
                cmField?.SetValue(null, prevCm);
            }
        }
    }
}
#endif
