#if UNITY_EDITOR
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Economy;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.URBAN;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_MUSIC_TIPS")]
    public sealed class PedestrianMusicTipsEditModeTests
    {
        private GameObject _pedestrianObj;
        private PedestrianWalker _walker;
        private CharacterSO _character;

        [SetUp]
        public void SetUp()
        {
            PedestrianWalker.ResetPedestrianMusicCooldowns();
            _pedestrianObj = new GameObject("TestPedestrian");
            _walker = _pedestrianObj.AddComponent<PedestrianWalker>();
            _character = ScriptableObject.CreateInstance<CharacterSO>();
            _character.characterID = "pedestrian_tester";
            _character.displayName = "Peatón de Prueba";
            _character.preferredMusicGenres = new List<string> { "cumbia", "folclore" };
            _character.preferredAttitude = NarrativeAttitude.Curioso;

            var waypoints = new List<Vector3> { Vector3.zero, new Vector3(10f, 0f, 0f) };
            _walker.Configure(_character, waypoints, PedestrianWalker.PedestrianBehaviorType.StreetWalker, null);
        }

        [TearDown]
        public void TearDown()
        {
            PedestrianWalker.ResetPedestrianMusicCooldowns();
            if (_pedestrianObj != null) Object.DestroyImmediate(_pedestrianObj);
            if (_character != null) Object.DestroyImmediate(_character);
        }

        [Test]
        public void InRange_WithCompatibleMusic_AccumulatesListeningTime()
        {
            _walker.ProcessMusicListeningFrame(1.5f, withinRange: true, isEffective: true, genre: "cumbia");
            Assert.AreEqual(1.5f, _walker.PedestrianListeningSeconds, 0.01f);
            Assert.IsFalse(_walker.HasGivenMusicTip);
        }

        [Test]
        public void OutOfRange_DoesNotAccumulateListeningTime()
        {
            _walker.ProcessMusicListeningFrame(1.5f, withinRange: false, isEffective: true, genre: "cumbia");
            Assert.AreEqual(0f, _walker.PedestrianListeningSeconds, 0.01f);
            Assert.IsFalse(_walker.HasGivenMusicTip);
        }

        [Test]
        public void IncompatibleGenre_DoesNotAccumulateListeningTime()
        {
            _walker.ProcessMusicListeningFrame(1.5f, withinRange: true, isEffective: true, genre: "techno");
            Assert.AreEqual(0f, _walker.PedestrianListeningSeconds, 0.01f);
            Assert.IsFalse(_walker.HasGivenMusicTip);
        }

        [Test]
        public void MusicNotEffective_DoesNotAccumulateListeningTime()
        {
            _walker.ProcessMusicListeningFrame(2.0f, withinRange: true, isEffective: false, genre: "cumbia");
            Assert.AreEqual(0f, _walker.PedestrianListeningSeconds, 0.01f);
            Assert.IsFalse(_walker.HasGivenMusicTip);
        }

        [Test]
        public void CompletingListeningThreshold_TriggersTipWithForcedRoll()
        {
            _walker.ProcessMusicListeningFrame(3.5f, withinRange: true, isEffective: true, genre: "cumbia", forcedProbabilityRoll: 0.1f);
            Assert.IsTrue(_walker.HasGivenMusicTip, "El peatón debe haber entregado la propina");
            Assert.AreEqual(3.0f, _walker.PedestrianListeningSeconds, 0.01f);
        }

        [Test]
        public void Cooldown_PreventsImmediateDuplicateRewardForSameCharacter()
        {
            // Primer peatón con este characterID
            _walker.ProcessMusicListeningFrame(3.5f, withinRange: true, isEffective: true, genre: "cumbia", forcedProbabilityRoll: 0.1f);
            Assert.IsTrue(_walker.HasGivenMusicTip);

            // Segundo peatón con la misma identidad inmediatamente después
            var secondObj = new GameObject("SecondPedestrian");
            try
            {
                var secondWalker = secondObj.AddComponent<PedestrianWalker>();
                secondWalker.Configure(_character, new List<Vector3> { Vector3.zero }, PedestrianWalker.PedestrianBehaviorType.StreetWalker, null);

                secondWalker.ProcessMusicListeningFrame(3.5f, withinRange: true, isEffective: true, genre: "cumbia", forcedProbabilityRoll: 0.1f);
                Assert.IsFalse(secondWalker.HasGivenMusicTip, "El cooldown debe bloquear una segunda recompensa inmediata");
            }
            finally
            {
                Object.DestroyImmediate(secondObj);
            }
        }

        [Test]
        public void DialogueCatalog_ReturnsPersonalityCoherentLines()
        {
            string linePragmatico = PedestrianMusicDialogueCatalog.GetReactionDialogue(_character);
            Assert.IsNotNull(linePragmatico);
            Assert.IsTrue(linePragmatico.Length > 0);
            Assert.IsTrue(linePragmatico.StartsWith("♫"));

            _character.preferredAttitude = NarrativeAttitude.Acogedor;
            string lineAcogedor = PedestrianMusicDialogueCatalog.GetReactionDialogue(_character);
            Assert.IsNotNull(lineAcogedor);
            Assert.IsTrue(lineAcogedor.StartsWith("♫"));
        }
    }
}
#endif
