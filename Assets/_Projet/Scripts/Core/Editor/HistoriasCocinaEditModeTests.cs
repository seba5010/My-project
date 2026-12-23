#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    public sealed class HistoriasCocinaEditModeTests
    {
        private const string ResourcesPath = "Quests/HistoriasRestaurante";
        private const int ExpectedQuestCount = 20;
        private const QuestType ExpectedQuestType = QuestType.DescubrirRecetaExperimentando; // 16
        private const QuestCategory ExpectedCategory = QuestCategory.Historia; // 0
        private const string ExpectedParentArcID = "historias_restaurante";

        private QuestSO[] allHistorias;

        [SetUp]
        public void SetUp()
        {
            // Asegurar modo Bloqueada (default) sin override de pruebas
            CityAccessConfig.ClearOverrideForTests();
            CityAccessConfig.InvalidateCache();

            // Cargar todas las quest_hist_* desde Resources
            allHistorias = Resources.LoadAll<QuestSO>(ResourcesPath);
        }

        [TearDown]
        public void TearDown()
        {
            CityAccessConfig.ClearOverrideForTests();
            CityAccessConfig.InvalidateCache();
        }

        [Test]
        public void CarganTodasLas20HistoriasDelRestaurante()
        {
            Assert.AreEqual(ExpectedQuestCount, allHistorias.Length,
                $"Se esperaban {ExpectedQuestCount} quest_hist_* en Resources/{ResourcesPath}, se encontraron {allHistorias.Length}");

            var foundIds = new HashSet<string>(allHistorias.Where(q => q != null).Select(q => q.questID));
            for (int i = 1; i <= ExpectedQuestCount; i++)
            {
                string expectedId = $"quest_hist_{i:D2}";
                Assert.IsTrue(foundIds.Contains(expectedId),
                    $"Falta el asset {expectedId} en Resources/{ResourcesPath}");
            }
        }

        [Test]
        public void TodasTienenQuestTypeDescubrirRecetaExperimentando()
        {
            // Las quests hist_02, hist_08 y hist_14 fueron cambiadas a CookDishes (0)
            // porque no existe receta de choclo experimentable en el nivel 1 (decision del director).
            // Estas misiones quedan fuera de esta validación y se validan como CookDishes por targetID.
            var excludedQuestIDs = new HashSet<string> { "quest_hist_02", "quest_hist_08", "quest_hist_14" };

            foreach (var q in allHistorias)
            {
                if (excludedQuestIDs.Contains(q.questID)) continue;

                Assert.IsNotNull(q, "Un asset cargado es nulo");
                Assert.AreEqual(ExpectedQuestType, q.questType,
                    $"{q.questID}: questType debería ser {(int)ExpectedQuestType} (DescubrirRecetaExperimentando), es {(int)q.questType}");
            }
        }

        [Test]
        public void TodasTienenCategoriaHistoria()
        {
            foreach (var q in allHistorias)
            {
                Assert.IsNotNull(q, "Un asset cargado es nulo");
                Assert.AreEqual(ExpectedCategory, q.category,
                    $"{q.questID}: categoría debería ser {(int)ExpectedCategory} (Historia), es {(int)q.category}");
            }
        }

        [Test]
        public void TodasSonParteDelArcHistoriasRestaurante()
        {
            foreach (var q in allHistorias)
            {
                Assert.IsNotNull(q, "Un asset cargado es nulo");
                Assert.IsTrue(q.isPartOfArc,
                    $"{q.questID}: isPartOfArc debería ser true");
                Assert.AreEqual(ExpectedParentArcID, q.parentArcID,
                    $"{q.questID}: parentArcID debería ser '{ExpectedParentArcID}', es '{q.parentArcID}'");
            }
        }

        [Test]
        public void RequiredLevelEstaEntre1Y10()
        {
            foreach (var q in allHistorias)
            {
                Assert.IsNotNull(q, "Un asset cargado es nulo");
                Assert.GreaterOrEqual(q.requiredLevel, 1,
                    $"{q.questID}: requiredLevel debería ser >= 1, es {q.requiredLevel}");
                Assert.LessOrEqual(q.requiredLevel, 10,
                    $"{q.questID}: requiredLevel debería ser <= 10, es {q.requiredLevel}");
            }
        }

        [Test]
        public void NingunaEsCityBoundDailyQuestMientrasCiudadBloqueada()
        {
            // Verificar que la ciudad está bloqueada por defecto (modo Bloqueada)
            string reason;
            Assert.IsFalse(CityAccessConfig.IsCityAccessAllowed(out reason),
                "La ciudad debería estar bloqueada por defecto para esta prueba");

            // Las quest_hist_* (category=Historia) nunca son city-bound dailies
            foreach (var q in allHistorias)
            {
                Assert.IsNotNull(q, "Un asset cargado es nulo");
                Assert.IsFalse(QuestManager.IsCityBoundDailyQuest(q),
                    $"{q.questID}: Historia quest no debe ser city-bound daily (category=Historia, no Diaria)");
            }
        }
    }
}
#endif