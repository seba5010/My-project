#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Cooking;
using VillaDelChef.Customers;
using VillaDelChef.Environment;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Fija el comportamiento ACTUAL de la paciencia del cliente (sin cambiarlo).
    /// Referencias: CustomerController.cs (~65-77, ~1396-1401), RecipePreparationTime.cs,
    /// DayPhaseSchedule.cs.
    /// </summary>
    [Category("VDC_PATIENCE_FORMULA")]
    public sealed class PatienceFormulaEditModeTests
    {
        private readonly List<Object> tracked = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object item in tracked)
            {
                if (item != null) Object.DestroyImmediate(item);
            }

            tracked.Clear();
        }

        [Test]
        public void ComputePatienceForRecipe_UsesMaxBetweenBaseAndPrepPlusBuffer()
        {
            // UAT-018 (comentario en CustomerController): receta 22s con base 30s y buffer 18s => 40s.
            float result = CustomerController.ComputePatienceForRecipe(30f, 22f, 18f);

            Assert.AreEqual(40f, result, 0.0001f);
        }

        [Test]
        public void ComputePatienceForRecipe_KeepsBaseWhenBaseIsGreaterThanRequired()
        {
            // Base 60, preparación 22, buffer 18 => requerido 40, gana base 60.
            float result = CustomerController.ComputePatienceForRecipe(60f, 22f, 18f);

            Assert.AreEqual(60f, result, 0.0001f);
        }

        [Test]
        public void ComputePatienceForRecipe_ClampsBaseToMinimumOne()
        {
            // basePatienceSeconds <= 0 se eleva a 1.
            float result = CustomerController.ComputePatienceForRecipe(0f, 0f, 0f);

            Assert.AreEqual(1f, result, 0.0001f);
        }

        [Test]
        public void ComputePatienceForRecipe_ClampsNegativePreparationAndBufferToZero()
        {
            // preparación/buffer negativos se tratan como 0; base negativa se eleva a 1.
            float result = CustomerController.ComputePatienceForRecipe(-5f, -10f, -3f);

            Assert.AreEqual(1f, result, 0.0001f);
        }

        [Test]
        public void ComputePatienceForRecipe_UsesRecipePlusBufferWhenItExceedsBase()
        {
            float result = CustomerController.ComputePatienceForRecipe(10f, 25f, 18f);

            Assert.AreEqual(43f, result, 0.0001f);
        }

        [Test]
        public void ServiceBufferSeconds_DefaultIs18()
        {
            // serviceBufferSeconds es privado [SerializeField] en CustomerController; se fija su valor por defecto.
            var go = Track(new GameObject("Customer_PatienceTest"));
            var controller = go.AddComponent<CustomerController>();

            FieldInfo field = typeof(CustomerController).GetField("serviceBufferSeconds", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(field, "CustomerController.serviceBufferSeconds debe existir (privado de instancia).");

            float value = (float)field.GetValue(controller);
            Assert.AreEqual(18f, value, 0.0001f, "El buffer de servicio por defecto debe seguir siendo 18 segundos.");
        }

        [Test]
        public void RecipePreparationTime_SimpleRecipe_ReturnsCookTimeSeconds()
        {
            // RecipePreparationTime.ComputeSeconds (overload puro) suma cookTimeSeconds para receta simple sin cadena.
            RecipeSO recipe = Track(ScriptableObject.CreateInstance<RecipeSO>());
            recipe.cookTimeSeconds = 22f;
            recipe.requiredIngredients = new List<IngredientRequirement>();
            recipe.outputIngredient = null;

            float seconds = RecipePreparationTime.ComputeSeconds(recipe, new List<RecipeSO>(), new List<CraftingRecipeSO>());

            Assert.AreEqual(22f, seconds, 0.0001f);
        }

        [Test]
        public void PatienceUsage_MaxPatienceIsFormulaAndCurrentIsClampedToMax()
        {
            // Fija el patrón real de CustomerController (~1396-1401):
            // maxPatience = ComputePatienceForRecipe(base, RecipePreparationTime.ComputeSeconds(recipe), buffer)
            // currentPatience = Mathf.Max(0f, maxPatience)
            RecipeSO recipe = Track(ScriptableObject.CreateInstance<RecipeSO>());
            recipe.cookTimeSeconds = 22f;
            recipe.requiredIngredients = new List<IngredientRequirement>();
            recipe.outputIngredient = null;

            float basePatienceSeconds = 30f;
            float serviceBufferSeconds = 18f;
            float maxPatience = CustomerController.ComputePatienceForRecipe(
                basePatienceSeconds,
                RecipePreparationTime.ComputeSeconds(recipe, new List<RecipeSO>(), new List<CraftingRecipeSO>()),
                serviceBufferSeconds);
            float currentPatience = Mathf.Max(0f, maxPatience);

            Assert.AreEqual(40f, maxPatience, 0.0001f, "La paciencia efectiva debe incluir tiempo real de preparación + buffer.");
            Assert.AreEqual(40f, currentPatience, 0.0001f, "currentPatience se inicializa como Mathf.Max(0f, maxPatience).");
        }

        [Test]
        public void DayPhaseSchedule_PatienceDecayMultiplier_LunchRush_Is115()
        {
            Assert.AreEqual(1.15f, DayPhaseSchedule.GetPatienceDecayMultiplier(12f), 0.0001f);
            Assert.AreEqual(1.15f, DayPhaseSchedule.GetPatienceDecayMultiplier(14.99f), 0.0001f);
        }

        [Test]
        public void DayPhaseSchedule_PatienceDecayMultiplier_AfternoonCalm_Is090()
        {
            Assert.AreEqual(0.90f, DayPhaseSchedule.GetPatienceDecayMultiplier(15f), 0.0001f);
            Assert.AreEqual(0.90f, DayPhaseSchedule.GetPatienceDecayMultiplier(17.99f), 0.0001f);
        }

        [Test]
        public void DayPhaseSchedule_PatienceDecayMultiplier_DinnerRush_Is110()
        {
            Assert.AreEqual(1.10f, DayPhaseSchedule.GetPatienceDecayMultiplier(19.5f), 0.0001f);
            Assert.AreEqual(1.10f, DayPhaseSchedule.GetPatienceDecayMultiplier(21.99f), 0.0001f);
        }

        [Test]
        public void DayPhaseSchedule_PatienceDecayMultiplier_OutsideRushWindows_Is100()
        {
            Assert.AreEqual(1.0f, DayPhaseSchedule.GetPatienceDecayMultiplier(0f), 0.0001f);
            Assert.AreEqual(1.0f, DayPhaseSchedule.GetPatienceDecayMultiplier(8.5f), 0.0001f);
            Assert.AreEqual(1.0f, DayPhaseSchedule.GetPatienceDecayMultiplier(11.99f), 0.0001f);
            Assert.AreEqual(1.0f, DayPhaseSchedule.GetPatienceDecayMultiplier(18f), 0.0001f);
            Assert.AreEqual(1.0f, DayPhaseSchedule.GetPatienceDecayMultiplier(19.49f), 0.0001f);
            Assert.AreEqual(1.0f, DayPhaseSchedule.GetPatienceDecayMultiplier(22f), 0.0001f);
            Assert.AreEqual(1.0f, DayPhaseSchedule.GetPatienceDecayMultiplier(23.99f), 0.0001f);
        }

        [Test]
        public void DayPhaseSchedule_PatienceDecayMultiplier_WrapsHourWithRepeat()
        {
            // DayPhaseSchedule usa Mathf.Repeat(hour, 24f).
            Assert.AreEqual(1.15f, DayPhaseSchedule.GetPatienceDecayMultiplier(36f), 0.0001f, "36h equivale a 12h (almuerzo).");
            Assert.AreEqual(1.0f, DayPhaseSchedule.GetPatienceDecayMultiplier(-1f), 0.0001f, "-1h equivale a 23h (fuera de rush).");
        }

        private T Track<T>(T item) where T : Object
        {
            tracked.Add(item);
            return item;
        }
    }
}
#endif
