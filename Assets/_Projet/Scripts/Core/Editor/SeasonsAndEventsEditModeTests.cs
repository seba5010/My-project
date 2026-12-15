#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    public class SeasonsAndEventsEditModeTests
    {
        private GameObject _managerGo;
        private SeasonManager _seasonManager;

        [SetUp]
        public void SetUp()
        {
            _managerGo = new GameObject("SeasonManager_Test");
            _seasonManager = _managerGo.AddComponent<SeasonManager>();

            // Load official season assets
            var seasons = Resources.LoadAll<SeasonSO>("Seasons");
            _seasonManager.allSeasons.Clear();
            _seasonManager.allSeasons.AddRange(seasons);
            _seasonManager.allSeasons.Sort((a, b) => a.startDay.CompareTo(b.startDay));

            // Ensure isolated clean SaveData
            var mockSave = new SaveData { currentDay = 1 };
            SetMockSave(mockSave);
        }

        [TearDown]
        public void TearDown()
        {
            if (_managerGo != null)
            {
                Object.DestroyImmediate(_managerGo);
            }
            if (_mockSaveGo != null)
            {
                Object.DestroyImmediate(_mockSaveGo);
                _mockSaveGo = null;
            }
        }

        // Mock según R19: extiende SaveManager y sobreescribe las propiedades virtuales,
        // para que SaveManager.Instance escriba en memoria y nunca en el save real.
        private class SeasonMockSaveManager : SaveManager
        {
            private SaveData mockData = new SaveData();
            public override SaveData CurrentSave { get => mockData; set => mockData = value; }
            public override SaveData SaveData => mockData;
            public override void MarkDirty() { }
        }

        private GameObject _mockSaveGo;

        private void SetMockSave(SaveData save)
        {
            // En EditMode SaveManager.Instance es null si nadie creó uno: antes el save
            // simulado no se inyectaba y T04 fallaba. Se crea un mock aislado cuando falta.
            if (SaveManager.Instance == null)
            {
                _mockSaveGo = new GameObject("SeasonMockSaveManager_Test");
                _mockSaveGo.AddComponent<SeasonMockSaveManager>();
            }
            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.CurrentSave = save;
            }
        }

        [Test]
        public void T01_AllFourSeasons_ExistInResources_WithValidDurations()
        {
            Assert.AreEqual(4, _seasonManager.allSeasons.Count, "Debe haber exactamente 4 estaciones en Resources/Seasons");
            Assert.AreEqual(60, _seasonManager.TotalCycleDays, "El ciclo completo de 4 estaciones debe sumar 60 días");

            var expectedSeasons = new (string id, int startDay, int duration)[]
            {
                ("season_primavera", 1, 15),
                ("season_verano", 16, 15),
                ("season_otono", 31, 15),
                ("season_invierno", 46, 15)
            };

            for (int i = 0; i < expectedSeasons.Length; i++)
            {
                var s = _seasonManager.allSeasons[i];
                Assert.AreEqual(expectedSeasons[i].id, s.seasonID);
                Assert.AreEqual(expectedSeasons[i].startDay, s.startDay);
                Assert.AreEqual(expectedSeasons[i].duration, s.durationDays);
            }
        }

        [Test]
        public void T02_SeasonCycle_WrapsSeamlesslyBeyondDay60_WithoutDeadZones()
        {
            // Day 1 -> Primavera
            Assert.IsTrue(_seasonManager.allSeasons[0].IsDayInSeason(1, 60));
            Assert.IsFalse(_seasonManager.allSeasons[1].IsDayInSeason(1, 60));

            // Day 16 -> Verano
            Assert.IsTrue(_seasonManager.allSeasons[1].IsDayInSeason(16, 60));

            // Day 31 -> Otoño
            Assert.IsTrue(_seasonManager.allSeasons[2].IsDayInSeason(31, 60));

            // Day 46 -> Invierno
            Assert.IsTrue(_seasonManager.allSeasons[3].IsDayInSeason(46, 60));

            // Day 60 -> Invierno
            Assert.IsTrue(_seasonManager.allSeasons[3].IsDayInSeason(60, 60));

            // Day 61 -> Year 2, Day 1: Wraps cleanly to Primavera!
            Assert.IsTrue(_seasonManager.allSeasons[0].IsDayInSeason(61, 60), "Día 61 debe reiniciar en Primavera sin lagunas");
            Assert.IsFalse(_seasonManager.allSeasons[3].IsDayInSeason(61, 60));

            // Day 121 -> Year 3, Day 1: Wraps cleanly to Primavera!
            Assert.IsTrue(_seasonManager.allSeasons[0].IsDayInSeason(121, 60), "Día 121 debe reiniciar en Primavera");
        }

        [Test]
        public void T03_SeasonProgress_ClampsToZeroOneRange()
        {
            var primavera = _seasonManager.allSeasons[0];
            Assert.AreEqual(0f, primavera.GetSeasonProgress(1, 60), 0.01f);
            Assert.AreEqual(0.467f, primavera.GetSeasonProgress(8, 60), 0.05f);
            Assert.AreEqual(0.933f, primavera.GetSeasonProgress(15, 60), 0.05f);

            // Progress for wrapped day 61 (which corresponds to day 1 of cycle)
            Assert.AreEqual(0f, primavera.GetSeasonProgress(61, 60), 0.01f);
        }

        [Test]
        public void T04_SeasonalEvent_DuplicateRewards_AreStrictlyPrevented()
        {
            var save = new SaveData();
            save.currentDay = 5;
            save.claimedSeasonalEventRewards = new List<string>();
            SetMockSave(save);

            var evt = new SeasonalEvent
            {
                eventID = "fiesta_de_la_vendimia",
                eventName = "Fiesta de la Vendimia",
                startDay = 1,
                endDay = 15,
                repeatsYearly = true,
                coinReward = 5000,
                xpReward = 150
            };

            // Initial check: reward not claimed yet
            Assert.IsFalse(_seasonManager.IsRewardClaimed(evt));

            // Invoke private GrantEventRewards via reflection to simulate event trigger
            var grantMethod = typeof(SeasonManager).GetMethod("GrantEventRewards",
                BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(grantMethod);

            // First execution: should grant and claim
            grantMethod.Invoke(_seasonManager, new object[] { evt });

            Assert.IsTrue(_seasonManager.IsRewardClaimed(evt), "El evento debe quedar marcado como reclamado tras la primera concesión");
            Assert.IsTrue(save.claimedSeasonalEventRewards.Contains("fiesta_de_la_vendimia_year_1"));

            // Second execution: must be recognized as claimed and safely skipped without re-granting
            Assert.DoesNotThrow(() => grantMethod.Invoke(_seasonManager, new object[] { evt }));
            Assert.AreEqual(1, save.claimedSeasonalEventRewards.Count, "No debe duplicar entradas en claimedSeasonalEventRewards");
        }

        [Test]
        public void T05_HolidayEvent_CorrectlyFlagsRestaurantClosure()
        {
            Assert.IsFalse(_seasonManager.IsRestaurantClosedDueToHoliday());

            var holidayEvt = new SeasonalEvent
            {
                eventID = "aniversario_vicuna",
                eventName = "Aniversario de Vicuña",
                closesRestaurant = true
            };

            var activeList = typeof(SeasonManager).GetField("activeEvents",
                BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(activeList);
            var list = (List<SeasonalEvent>)activeList.GetValue(_seasonManager);
            list.Add(holidayEvt);

            Assert.IsTrue(_seasonManager.IsRestaurantClosedDueToHoliday(), "Debe detectar que el restaurante cierra por festividad");
        }
    }
}
#endif
