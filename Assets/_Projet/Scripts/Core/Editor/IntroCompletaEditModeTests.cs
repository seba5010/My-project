#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Characters;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    [TestFixture, Category("PRUEBA_INTRO_COMPLETA")]
    public class IntroCompletaEditModeTests
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private readonly Stack<Action> restore = new Stack<Action>();
        private readonly List<string> destinations = new List<string>();
        private GameObject root;
        private PrologueController intro;
        private MemorySave manager;
        private GameObject[] panels;
        private List<string> ids;

        private sealed class MemorySave : SaveManager
        {
            public SaveData Written;
            public override bool SaveGame()
            {
                // Copia en el instante de guardar para detectar cambios posteriores sin SaveGame.
                var s = CurrentSave;
                Written = new SaveData
                {
                    playerName = s.playerName, selectedPlayerCharacterID = s.selectedPlayerCharacterID,
                    selectedChefOutfit = s.selectedChefOutfit, playerCharacterLocked = s.playerCharacterLocked,
                    prologueCompleted = s.prologueCompleted, hasStartedGame = s.hasStartedGame,
                    currentSceneName = s.currentSceneName, prologueStep = s.prologueStep,
                    restaurantOpen = s.restaurantOpen
                };
                return true;
            }
        }

        private void ReplaceStatic(Type type, string name, object value)
        {
            var field = type.GetField(name, BindingFlags.Static | BindingFlags.NonPublic);
            Assert.NotNull(field, type.Name + "." + name);
            var previous = field.GetValue(null);
            restore.Push(() => field.SetValue(null, previous));
            field.SetValue(null, value);
        }

        private GameObject Child(string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(root.transform, false);
            return go;
        }

        [SetUp]
        public void SetUp()
        {
            Assert.IsFalse(Application.isPlaying);
            CharacterCatalog.ResetCacheForTests();
            destinations.Clear();
            root = new GameObject("03_Prologue_Test", typeof(RectTransform));
            root.SetActive(false);
            ((RectTransform)root.transform).sizeDelta = new Vector2(800, 600);
            manager = Child("Save").AddComponent<MemorySave>();
            manager.CurrentSave = new SaveData();
            ReplaceStatic(typeof(SaveManager), "_applicationQuitting", false);
            ReplaceStatic(typeof(SaveManager), "_instance", manager);
            ReplaceStatic(typeof(SceneAvailability), "CanLoadForTests",
                new Func<string, bool>(s => s == "03_Prologue" || s == "01_MainMenu" || s == "02_Restaurant"));
            Assert.AreEqual("03_Prologue", SceneAvailability.GetInitialGameplayScene());

            intro = root.AddComponent<PrologueController>();
            var visual = root.AddComponent<PrologueVisualController>();
            visual.prologueController = intro;
            var type = typeof(PrologueController);
            type.GetField("visual", Private).SetValue(intro, visual);
            type.GetField("transitionForTests", Private).SetValue(intro, new Action<string>(destinations.Add));
            ReplaceStatic(type, "OnStepChanged", new Action<int>(_ => visual.ApplyResponsiveLayout()));
            panels = new[]
            {
                intro.mentorIntroPanel = Child("Carta"), intro.nameInputPanel = Child("Nombre"),
                intro.characterSelectPanel = Child("Carrusel"), intro.confirmCharacterPanel = Child("Confirmar"),
                intro.outfitSelectPanel = Child("Uniforme"), intro.welcomeStoryPanel = Child("Bienvenida")
            };
            foreach (var panel in panels)
                ((RectTransform)panel.transform).sizeDelta = Vector2.zero;
            foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.Public))
                if (field.FieldType == typeof(Button))
                    field.SetValue(intro, Child(field.Name).AddComponent<Button>());
            intro.mentorBodyText = Child("Historia").AddComponent<Text>();
            intro.welcomeStoryText = Child("Final").AddComponent<Text>();
            intro.characterNameText = Child("Friend").AddComponent<Text>();
            intro.nameInputField = Child("Chef").AddComponent<InputField>();
            intro.nameInputField.textComponent = Child("Texto").AddComponent<Text>();

            type.GetMethod("LoadAvailableCharacters", Private).Invoke(intro, null);
            ids = (List<string>)type.GetField("availableCharacterIds", Private).GetValue(intro);
            type.GetMethod("HookUIEvents", Private).Invoke(intro, null);
            intro.ShowStep(0);
            CheckStep(0);
            Assert.IsNotEmpty(intro.mentorBodyText.text);
        }

        [TearDown]
        public void TearDown()
        {
            if (root != null) UnityEngine.Object.DestroyImmediate(root);
            while (restore.Count > 0) restore.Pop()();
            destinations.Clear();
            CharacterCatalog.ResetCacheForTests();
        }

        private void CheckStep(int step)
        {
            Assert.AreEqual(step, intro.CurrentStep);
            for (int i = 0; i < panels.Length; i++)
                Assert.AreEqual(i == step, panels[i].activeSelf, panels[i].name);
            Assert.Greater(((RectTransform)panels[step].transform).rect.width, 0f);
            Assert.IsEmpty(destinations);
        }

        private static void Press(Button button)
        {
            Assert.IsTrue(button.interactable, button.name);
            button.onClick.Invoke();
        }

        [TestCase(CharacterOutfit.ChefBlack)]
        [TestCase(CharacterOutfit.ChefWhite)]
        public void NuevaPartida_CartaHastaRestaurante(CharacterOutfit outfit)
        {
            Press(intro.mentorContinueBtn);
            CheckStep(1);
            intro.nameInputField.text = "Sol";
            Press(intro.submitNameBtn);
            CheckStep(2);

            var expected = CharacterCatalog.GetIds(CharacterFilter.Player);
            expected.RemoveAll(id => id == "juan" || id == "tomas");
            CollectionAssert.AreEqual(expected, ids);
            Assert.Greater(ids.Count, 3);
            Assert.Less(CharacterCatalog.CachedCount, ids.Count);
            Assert.IsFalse(CharacterCatalog.IsUsingFallbackLoadAll);
            Press(intro.prevCharacterBtn);
            Assert.AreEqual(CharacterCatalog.Load(ids[ids.Count - 1]).displayName, intro.characterNameText.text);
            Press(intro.nextCharacterBtn);
            Assert.AreEqual(CharacterCatalog.Load(ids[0]).displayName, intro.characterNameText.text);
            Press(intro.nextCharacterBtn);
            Press(intro.selectCharacterBtn);
            CheckStep(3);
            Assert.AreEqual(ids[1], intro.SelectedCharacter.characterID);
            Press(intro.confirmCharacterBtn);
            CheckStep(4);
            Press(outfit == CharacterOutfit.ChefBlack ? intro.chooseBlackOutfitBtn : intro.chooseWhiteOutfitBtn);
            CheckStep(5);
            StringAssert.Contains("Sol", intro.welcomeStoryText.text);
            Press(intro.enterRestaurantBtn);
            CheckRestaurant(ids[1], outfit, "Sol");
        }

        [Test]
        public void DobleSalto_EntraConChefValido()
        {
            Press(intro.skipIntroBtn);
            CheckStep(0);
            Assert.IsNull(manager.Written);
            Press(intro.skipIntroBtn);
            Assert.NotNull(intro.SelectedCharacter);
            CheckRestaurant(intro.SelectedCharacter.characterID, intro.SelectedOutfit, "Chef");
        }

        [Test]
        public void VolverDesdeCarta_NoCreaPartida()
        {
            intro.HandleBackPressed();
            CollectionAssert.AreEqual(new[] { "01_MainMenu" }, destinations);
            Assert.IsNull(manager.Written);
            Assert.IsFalse(manager.CurrentSave.hasStartedGame);
            Assert.IsFalse(manager.CurrentSave.prologueCompleted);
            Assert.IsEmpty(manager.CurrentSave.selectedPlayerCharacterID);
        }

        private void CheckRestaurant(string id, CharacterOutfit outfit, string playerName)
        {
            CollectionAssert.AreEqual(new[] { "02_Restaurant" }, destinations);
            var saved = manager.Written;
            Assert.NotNull(saved);
            Assert.AreEqual("02_Restaurant", saved.currentSceneName);
            Assert.AreEqual(playerName, saved.playerName);
            Assert.AreEqual(id, saved.selectedPlayerCharacterID);
            Assert.AreEqual(outfit, saved.selectedChefOutfit);
            Assert.IsTrue(saved.playerCharacterLocked && saved.hasStartedGame && saved.prologueCompleted);
            Assert.AreEqual(5, saved.prologueStep);
            Assert.IsFalse(saved.restaurantOpen);
            CollectionAssert.Contains(ids, id);
            Assert.That(outfit, Is.EqualTo(CharacterOutfit.ChefBlack).Or.EqualTo(CharacterOutfit.ChefWhite));
            Assert.IsTrue(intro.SelectedCharacter.HasCompleteOutfit(outfit));

            // El restaurante consume la copia guardada, sin depender del estado vivo del selector.
            manager.CurrentSave = saved;
            CollectionAssert.Contains(CharacterCatalog.GetIds(CharacterFilter.Customer), id);
            CollectionAssert.Contains(CharacterCatalog.GetIds(CharacterFilter.Helper), id);
            var customers = Child("Clientes").AddComponent<CustomerManager>();
            var diners = (List<string>)typeof(CustomerManager).GetMethod("GetEligibleFriendIds", Private)
                .Invoke(customers, null);
            Assert.IsNotEmpty(diners);
            CollectionAssert.DoesNotContain(diners, id);
            var helpers = HelperIntroDialogUI.GetEligibleHelperFriends();
            Assert.IsNotEmpty(helpers);
            Assert.IsFalse(helpers.Exists(ch => string.Equals(ch.characterID, id, StringComparison.OrdinalIgnoreCase)));

            Assert.IsTrue(CharacterCatalog.IsCached(id));
            Assert.Greater(CharacterCatalog.CachedCount, 1);
            CharacterCatalog.ReleaseAllExcept(new[] { saved.selectedPlayerCharacterID });
            Assert.AreEqual(1, CharacterCatalog.CachedCount);
            Assert.IsTrue(CharacterCatalog.IsCached(id));
            Assert.AreSame(intro.SelectedCharacter, CharacterCatalog.Load(id));
        }

        [Test]
        public void Carrusel_TodasLasFichasSonFriendsConUniforme()
        {
            Assert.IsNotEmpty(ids);
            foreach (string id in ids)
            {
                Assert.That(id, Is.Not.EqualTo("juan").IgnoreCase.And.Not.EqualTo("tomas").IgnoreCase);
                var friend = CharacterCatalog.Load(id);
                Assert.NotNull(friend, id);
                Assert.AreEqual(id, friend.characterID);
                Assert.IsTrue(friend.selectableAsPlayer && friend.canAppearAsCustomer, id);
                Assert.IsTrue(PrologueController.HasCompleteChefOutfit(friend), id);
            }
        }
    }
}
#endif
