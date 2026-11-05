using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Characters;
using VillaDelChef.Managers;
using VillaDelChef.Phone;
using VillaDelChef.Progression;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Core.Editor
{
    [TestFixture]
    public class MiracleIntegrationEditModeTests
    {
        private GameObject miracleGO;
        private MiracleManager miracleManager;
        private GameObject progressionGO;
        private ProgressionManager progressionManager;

        [SetUp]
        public void SetUp()
        {
            miracleGO = new GameObject("Test_MiracleManager");
            miracleManager = miracleGO.AddComponent<MiracleManager>();
            MiracleManager.SetInstanceForTesting(miracleManager);

            progressionGO = new GameObject("Test_ProgressionManager");
            progressionManager = progressionGO.AddComponent<ProgressionManager>();
        }

        [TearDown]
        public void TearDown()
        {
            MiracleManager.SetInstanceForTesting(null);
            if (miracleGO != null) Object.DestroyImmediate(miracleGO);
            if (progressionGO != null) Object.DestroyImmediate(progressionGO);
        }

        [Test]
        public void MiracleManager_AdvanceCooldowns_DoesNotThrowCollectionModifiedException()
        {
            // Simular varios milagros en enfriamiento simultaneo
            miracleManager.SetCooldownForTesting("milagro_fuego", 5.0f);
            miracleManager.SetCooldownForTesting("milagro_cosecha", 2.0f);
            miracleManager.SetCooldownForTesting("milagro_abundancia", 10.0f);

            // Avanzar tiempo suficiente para que expire el del medio (2.0s)
            Assert.DoesNotThrow(() =>
            {
                miracleManager.AdvanceCooldowns(3.0f);
            });

            // Verificar estados de cooldown
            Assert.AreEqual(2.0f, miracleManager.GetCooldownRemaining("milagro_fuego"), 0.001f);
            Assert.AreEqual(0.0f, miracleManager.GetCooldownRemaining("milagro_cosecha"), 0.001f); // Expirado y removido
            Assert.AreEqual(7.0f, miracleManager.GetCooldownRemaining("milagro_abundancia"), 0.001f);
        }

        [Test]
        public void MiracleManager_GetActiveMultiplier_ReturnsCorrectValues()
        {
            // Sin milagro activo -> todos retornan 1.0f
            Assert.AreEqual(1.0f, miracleManager.GetActiveMultiplier("cookspeed"), 0.001f);
            Assert.AreEqual(1.0f, miracleManager.GetActiveMultiplier("gold"), 0.001f);
            Assert.AreEqual(1.0f, miracleManager.GetActiveMultiplier("xp"), 0.001f);
            Assert.AreEqual(1.0f, miracleManager.GetActiveMultiplier("reputation"), 0.001f);
            Assert.AreEqual(1.0f, miracleManager.GetActiveMultiplier("ingredientcost"), 0.001f);

            // Crear y activar milagro de prueba
            var testMiracle = ScriptableObject.CreateInstance<MiracleSO>();
            testMiracle.miracleID = "test_milagro_maestro";
            testMiracle.miracleName = "Milagro Maestro";
            testMiracle.cookSpeedMultiplier = 2.5f;
            testMiracle.goldMultiplier = 1.5f;
            testMiracle.xpMultiplier = 2.0f;
            testMiracle.reputationMultiplier = 1.3f;
            testMiracle.ingredientCostReduction = 0.25f; // 25% descuento -> multiplicador 0.75
            testMiracle.revivesBurnedDish = true;

            miracleManager.SetActiveMiracleForTesting(testMiracle, 60f);

            // Con milagro activo -> retorna valores configurados
            Assert.AreEqual(2.5f, miracleManager.GetActiveMultiplier("cookspeed"), 0.001f);
            Assert.AreEqual(1.5f, miracleManager.GetActiveMultiplier("gold"), 0.001f);
            Assert.AreEqual(2.0f, miracleManager.GetActiveMultiplier("xp"), 0.001f);
            Assert.AreEqual(1.3f, miracleManager.GetActiveMultiplier("reputation"), 0.001f);
            Assert.AreEqual(0.75f, miracleManager.GetActiveMultiplier("ingredientcost"), 0.001f);
            Assert.IsTrue(miracleManager.CanReviveBurnedDish());

            Object.DestroyImmediate(testMiracle);
        }

        [Test]
        public void PhoneShopPricing_GetEffectiveUnitPrice_AppliesDiscount()
        {
            // Sin milagro: precio base no cambia
            Assert.AreEqual(100, PhoneShopPricing.GetEffectiveUnitPrice(100));

            // Con milagro de 20% de descuento en ingredientes
            var testMiracle = ScriptableObject.CreateInstance<MiracleSO>();
            testMiracle.ingredientCostReduction = 0.20f;
            miracleManager.SetActiveMiracleForTesting(testMiracle, 60f);

            Assert.AreEqual(80, PhoneShopPricing.GetEffectiveUnitPrice(100));
            Assert.AreEqual(16, PhoneShopPricing.GetEffectiveUnitPrice(20));

            Object.DestroyImmediate(testMiracle);
        }

        [Test]
        public void ProgressionManager_AddExperience_AppliesMiracleMultiplier()
        {
            int initialXP = progressionManager.CurrentExperience;
            int initialLevel = progressionManager.CurrentLevel;

            // Activar milagro con 2.0x XP
            var testMiracle = ScriptableObject.CreateInstance<MiracleSO>();
            testMiracle.xpMultiplier = 2.0f;
            miracleManager.SetActiveMiracleForTesting(testMiracle, 60f);

            // Otorgar 20 de XP base -> debe otorgar 40 de XP efectivo
            progressionManager.AddExperience(20);

            Assert.AreEqual(initialXP + 40, progressionManager.CurrentExperience);

            Object.DestroyImmediate(testMiracle);
        }

        [Test]
        public void CharacterMiracleAura_Ensure_IsIdempotentAndSortedBehindCharacter()
        {
            var character = new GameObject("TestCharacterAura");
            try
            {
                var body = character.AddComponent<SpriteRenderer>();
                body.sortingOrder = 25;

                CharacterMiracleAura first = CharacterMiracleAura.Ensure(character, body);
                CharacterMiracleAura second = CharacterMiracleAura.Ensure(character, body);

                Assert.AreSame(first, second, "Ensure debe ser idempotente.");
                Assert.AreEqual(1, character.GetComponents<CharacterMiracleAura>().Length);

                Transform auraRoot = character.transform.Find("MiracleAuraRoot");
                Assert.IsNotNull(auraRoot, "Debe existir un hijo MiracleAuraRoot.");

                Transform groundRing = auraRoot.Find("AuraGroundRing");
                Assert.IsNotNull(groundRing, "Debe existir AuraGroundRing.");

                var ringRenderer = groundRing.GetComponent<SpriteRenderer>();
                Assert.IsNotNull(ringRenderer.sprite, "El anillo debe poseer un sprite runtime.");
                Assert.AreEqual(24, ringRenderer.sortingOrder, "El aura debe renderizarse estrictamente detrás del personaje (Regla 10).");
            }
            finally
            {
                Object.DestroyImmediate(character);
            }
        }

        [Test]
        public void CharacterMiracleAura_VisualState_TransitionsBetweenInactiveEquippedAndActive()
        {
            var character = new GameObject("TestCharacterAuraState");
            try
            {
                var body = character.AddComponent<SpriteRenderer>();
                CharacterMiracleAura aura = CharacterMiracleAura.Ensure(character, body);

                var miracle = ScriptableObject.CreateInstance<MiracleSO>();
                miracle.miracleID = "milagro_fuego";
                miracle.cookSpeedMultiplier = 2.0f;

                // Estado Inactive
                aura.SetVisualState(CharacterMiracleAura.AuraVisualState.Inactive, null);
                Assert.AreEqual(CharacterMiracleAura.AuraVisualState.Inactive, aura.CurrentState);

                // Estado Equipped
                aura.SetVisualState(CharacterMiracleAura.AuraVisualState.Equipped, miracle);
                Assert.AreEqual(CharacterMiracleAura.AuraVisualState.Equipped, aura.CurrentState);
                Assert.Greater(aura.CurrentColor.a, 0f);

                // Estado Active
                aura.SetVisualState(CharacterMiracleAura.AuraVisualState.Active, miracle);
                Assert.AreEqual(CharacterMiracleAura.AuraVisualState.Active, aura.CurrentState);

                Object.DestroyImmediate(miracle);
            }
            finally
            {
                Object.DestroyImmediate(character);
            }
        }

        [Test]
        public void CharacterMiracleAura_GetMiracleColor_ResolvesCanonicalColors()
        {
            var cookMiracle = ScriptableObject.CreateInstance<MiracleSO>();
            cookMiracle.cookSpeedMultiplier = 1.25f;
            Color cookColor = CharacterMiracleAura.GetMiracleColor(cookMiracle);
            Assert.AreEqual(1.0f, cookColor.r, 0.01f); // Componente roja/fuego

            var goldMiracle = ScriptableObject.CreateInstance<MiracleSO>();
            goldMiracle.goldMultiplier = 1.30f;
            Color goldColor = CharacterMiracleAura.GetMiracleColor(goldMiracle);
            Assert.Greater(goldColor.g, goldColor.r); // Componente verde/esmeralda predominante

            var calmMiracle = ScriptableObject.CreateInstance<MiracleSO>();
            calmMiracle.reputationMultiplier = 1.40f;
            Color calmColor = CharacterMiracleAura.GetMiracleColor(calmMiracle);
            Assert.Greater(calmColor.b, calmColor.r); // Componente azul/calma predominante

            var customMiracle = ScriptableObject.CreateInstance<MiracleSO>();
            customMiracle.miracleColor = Color.magenta;
            Color customColor = CharacterMiracleAura.GetMiracleColor(customMiracle);
            Assert.AreEqual(Color.magenta, customColor);

            Object.DestroyImmediate(cookMiracle);
            Object.DestroyImmediate(goldMiracle);
            Object.DestroyImmediate(calmMiracle);
            Object.DestroyImmediate(customMiracle);
        }

        [Test]
        public void MiracleManager_EquipAndUnequip_UpdatesStateAndFiresEvents()
        {
            var testMiracle = ScriptableObject.CreateInstance<MiracleSO>();
            testMiracle.miracleID = "milagro_collar_nico";
            testMiracle.miracleName = "Collar de los Tres Fragmentos";

            miracleManager.allMiracles.Add(testMiracle);

            bool equippedFired = false;
            bool unequippedFired = false;

            MiracleManager.OnMiracleEquipped += (m) => equippedFired = (m.miracleID == "milagro_collar_nico");
            MiracleManager.OnMiracleUnequipped += (m) => unequippedFired = (m.miracleID == "milagro_collar_nico");

            // No se puede equipar si no está desbloqueado
            bool equipFailed = miracleManager.EquipMiracle("milagro_collar_nico");
            Assert.IsFalse(equipFailed, "No debe permitir equipar un milagro no desbloqueado.");

            // Desbloquear primero
            miracleManager.AddMiraclePoints(500);
            miracleManager.TryUnlockMiracle("milagro_collar_nico");

            // Ahora sí se puede equipar
            bool equipSuccess = miracleManager.EquipMiracle("milagro_collar_nico");
            Assert.IsTrue(equipSuccess, "Debe equipar un milagro desbloqueado.");
            Assert.IsTrue(equippedFired, "Debe disparar evento OnMiracleEquipped.");
            Assert.AreEqual("milagro_collar_nico", miracleManager.EquippedMiracleID);
            Assert.AreEqual(testMiracle, miracleManager.GetEquippedMiracle());

            // Desequipar
            miracleManager.UnequipMiracle();
            Assert.IsTrue(unequippedFired, "Debe disparar evento OnMiracleUnequipped.");
            Assert.IsEmpty(miracleManager.EquippedMiracleID);
            Assert.IsNull(miracleManager.GetEquippedMiracle());

            Object.DestroyImmediate(testMiracle);
        }
    }
}
