#if UNITY_EDITOR
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Progression;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// VDC-L3-05: Tests EditMode de los hitos de reputación del restaurante
    /// (<see cref="ReputationMilestones"/>).
    /// Valida el cruce de umbrales, la idempotencia del cobro persistido en PlayerPrefs
    /// y que cada recompensa apunte a un recurso real de <c>Resources</c>.
    /// </summary>
    [Category("VDC_L3_05_REPUTATION_MILESTONES")]
    public class ReputationMilestonesEditModeTests
    {
        [SetUp]
        public void SetUp()
        {
            ReputationMilestones.ResetForTests();
        }

        [TearDown]
        public void TearDown()
        {
            ReputationMilestones.ResetForTests();
        }

        [Test]
        public void Crossing_From_1_8_To_3_1_Returns_Stars_Two_And_Three()
        {
            List<int> crossed = ReputationMilestones.EvaluateNewMilestones(1.8f, 3.1f);

            CollectionAssert.AreEqual(new List<int> { 2, 3 }, crossed,
                "Cruzar de 1.8★ a 3.1★ debe devolver exactamente los hitos 2 y 3.");
        }

        [Test]
        public void Claimed_Milestones_Are_Not_Awarded_Twice()
        {
            List<int> first = ReputationMilestones.EvaluateNewMilestones(0.9f, 3.2f);
            CollectionAssert.AreEqual(new List<int> { 1, 2, 3 }, first,
                "El primer cruce debe cobrar los hitos 1, 2 y 3.");

            List<int> second = ReputationMilestones.EvaluateNewMilestones(3.2f, 5.0f);
            CollectionAssert.AreEqual(new List<int> { 4, 5 }, second,
                "El segundo cruce solo debe cobrar los hitos aún no cobrados (4 y 5).");

            List<int> replay = ReputationMilestones.EvaluateNewMilestones(0.5f, 5.0f);
            Assert.AreEqual(0, replay.Count,
                "Volver a cruzar los mismos hitos no debe volver a cobrarlos.");

            CollectionAssert.AreEqual(new List<int> { 1, 2, 3, 4, 5 }, ReputationMilestones.GetClaimedMilestones(),
                "PlayerPrefs VDC_RepMilestones debe conservar los cinco hitos cobrados.");
        }

        [Test]
        public void Reward_Ids_Exist_In_Resources()
        {
            Assert.AreEqual(ReputationMilestones.MaxStars, ReputationMilestones.All.Count,
                "La tabla debe tener un hito por cada estrella (1 a 5).");

            for (int i = 0; i < ReputationMilestones.All.Count; i++)
            {
                ReputationMilestone milestone = ReputationMilestones.All[i];
                Assert.IsNotNull(milestone, "La tabla de hitos no puede contener entradas nulas.");
                Assert.IsFalse(string.IsNullOrEmpty(milestone.rewardID),
                    $"El hito {milestone.stars}★ debe declarar un rewardID.");

                if (milestone.rewardKind == ReputationMilestoneRewardKind.Recipe)
                {
                    RecipeSO recipe = Resources.Load<RecipeSO>(milestone.ResourcesPath);
                    Assert.IsNotNull(recipe,
                        $"La receta de recompensa '{milestone.ResourcesPath}' del hito {milestone.stars}★ no existe en Resources.");
                }
                else
                {
                    FurnitureSO furniture = Resources.Load<FurnitureSO>(milestone.ResourcesPath);
                    Assert.IsNotNull(furniture,
                        $"El mueble de recompensa '{milestone.ResourcesPath}' del hito {milestone.stars}★ no existe en Resources.");
                }
            }
        }

        [Test]
        public void Milestone_Table_Covers_Stars_One_To_Five_Without_Duplicates()
        {
            List<int> stars = new List<int>();
            for (int i = 0; i < ReputationMilestones.All.Count; i++)
            {
                Assert.IsNotNull(ReputationMilestones.All[i]);
                stars.Add(ReputationMilestones.All[i].stars);
            }

            stars.Sort();
            CollectionAssert.AreEqual(new List<int> { 1, 2, 3, 4, 5 }, stars,
                "Las estrellas de la tabla deben ser exactamente 1, 2, 3, 4 y 5, sin duplicados.");
        }
    }
}
#endif
