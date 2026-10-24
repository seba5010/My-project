using NUnit.Framework;
using UnityEngine;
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
    }
}
