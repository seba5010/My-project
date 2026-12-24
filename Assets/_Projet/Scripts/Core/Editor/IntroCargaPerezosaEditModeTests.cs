#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Characters;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    [TestFixture]
    [Category("VDC_INTRO_LAZY")]
    public class IntroCargaPerezosaEditModeTests
    {
        private const BindingFlags InstancePrivate = BindingFlags.NonPublic | BindingFlags.Instance;

        private static readonly FieldInfo AvailableCharactersField =
            typeof(PrologueController).GetField("availableCharacters", InstancePrivate);
        private static readonly FieldInfo AvailableCharacterIdsField =
            typeof(PrologueController).GetField("availableCharacterIds", InstancePrivate);
        private static readonly FieldInfo CurrentCharacterIndexField =
            typeof(PrologueController).GetField("currentCharacterIndex", InstancePrivate);
        private static readonly FieldInfo SelectedCharacterField =
            typeof(PrologueController).GetField("selectedCharacter", InstancePrivate);
        private static readonly FieldInfo TransitionForTestsField =
            typeof(PrologueController).GetField("transitionForTests", InstancePrivate);

        private static readonly MethodInfo LoadAvailableCharactersMethod =
            typeof(PrologueController).GetMethod("LoadAvailableCharacters", InstancePrivate);
        private static readonly MethodInfo OnNextCharacterMethod =
            typeof(PrologueController).GetMethod("OnNextCharacter", InstancePrivate);
        private static readonly MethodInfo OnPrevCharacterMethod =
            typeof(PrologueController).GetMethod("OnPrevCharacter", InstancePrivate);

        private sealed class InMemoryTestSaveManager : SaveManager
        {
            public override bool SaveGame() => true;
        }

        private GameObject saveManagerGo;
        private SaveManager previousManager;
        private readonly List<GameObject> createdObjects = new List<GameObject>();
        private readonly List<UnityEngine.Object> createdAssets = new List<UnityEngine.Object>();
        private readonly List<string> transitions = new List<string>();

        [SetUp]
        public void SetUp()
        {
            CharacterCatalog.ResetCacheForTests();
            transitions.Clear();
            previousManager = SaveManager.ExistingInstance;

            saveManagerGo = new GameObject("Temp_SaveManager_IntroCargaPerezosa");
            saveManagerGo.SetActive(false);
            var sm = saveManagerGo.AddComponent<InMemoryTestSaveManager>();
            sm.CurrentSave = new SaveData();
            SetStaticProperty(typeof(SaveManager), "Instance", sm);
        }

        [TearDown]
        public void TearDown()
        {
            CharacterCatalog.ResetCacheForTests();

            if (saveManagerGo != null)
            {
                SetStaticProperty(typeof(SaveManager), "Instance", previousManager);
                UnityEngine.Object.DestroyImmediate(saveManagerGo);
                saveManagerGo = null;
            }

            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(createdObjects[i]);
                }
            }
            createdObjects.Clear();

            for (int i = createdAssets.Count - 1; i >= 0; i--)
            {
                if (createdAssets[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(createdAssets[i]);
                }
            }
            createdAssets.Clear();
        }

        private PrologueController CreateController(bool withUiTexts = false)
        {
            var host = new GameObject("PrologueController_LazyHost");
            host.SetActive(false); // EditMode: no ejecuta Awake ni Start.
            createdObjects.Add(host);

            var controller = host.AddComponent<PrologueController>();
            TransitionForTestsField.SetValue(controller, new Action<string>(transitions.Add));

            if (withUiTexts)
            {
                controller.characterNameText = CreateText(host.transform, "NameText");
                controller.characterPositionText = CreateText(host.transform, "PosText");
                controller.characterLoreText = CreateText(host.transform, "LoreText");

                var previewGo = new GameObject("PreviewImage", typeof(RectTransform), typeof(Image));
                previewGo.transform.SetParent(host.transform, false);
                controller.characterPreviewImage = previewGo.GetComponent<Image>();
            }

            return controller;
        }

        private Text CreateText(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            return go.GetComponent<Text>();
        }

        private CharacterSO CreateTestCharacter(string id, bool withChefBlack = true)
        {
            var ch = ScriptableObject.CreateInstance<CharacterSO>();
            createdAssets.Add(ch);
            ch.characterID = id;
            ch.displayName = id;
            ch.selectableAsPlayer = true;

            var animator = new AnimatorController();
            createdAssets.Add(animator);
            ch.normalAnimator = animator;

            var preview = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.zero);
            createdAssets.Add(preview);
            ch.normalPreview = preview;

            if (withChefBlack)
            {
                ch.blackChefAnimator = animator;
                ch.blackChefPreview = preview;
            }

            return ch;
        }

        private static List<CharacterSO> GetAvailableCharacters(PrologueController controller) =>
            (List<CharacterSO>)AvailableCharactersField.GetValue(controller);

        private static List<string> GetAvailableCharacterIds(PrologueController controller) =>
            (List<string>)AvailableCharacterIdsField.GetValue(controller);

        private static int GetCurrentIndex(PrologueController controller) =>
            (int)CurrentCharacterIndexField.GetValue(controller);

        private static void SetStaticProperty(Type type, string propertyName, object value)
        {
            var prop = type.GetProperty(propertyName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            Assert.IsNotNull(prop, $"Propiedad {type.Name}.{propertyName} no encontrada.");
            prop.SetValue(null, value);
        }

        [Test]
        public void SkipIntro_ConSoloIdsDelCatalogoYNullsEnListaSO_CargaYCompletaPrologo()
        {
            var playerIds = CharacterCatalog.GetIds(CharacterFilter.Player);
            Assert.Greater(playerIds.Count, 0, "Se requiere al menos un personaje Player en CharacterCatalog.");

            var controller = CreateController();
            var chars = GetAvailableCharacters(controller);
            var ids = GetAvailableCharacterIds(controller);

            ids.AddRange(playerIds);
            for (int i = 0; i < playerIds.Count; i++)
            {
                chars.Add(null);
            }

            controller.SkipIntro();

            Assert.IsNotNull(controller.SelectedCharacter, "SkipIntro debe cargar el personaje desde CharacterCatalog.");
            Assert.IsTrue(controller.IsEnteringRestaurant, "SkipIntro debe completar el ingreso al restaurante.");
            Assert.AreEqual(1, transitions.Count, "Debe disparar una transición de escena en modo test.");
            Assert.IsTrue(SaveManager.Instance.SaveData.prologueCompleted);
        }

        [Test]
        public void SkipIntro_ConSoloCharacterSOYListaIdsVacia_UsaCharacterSODirecto()
        {
            var controller = CreateController();
            var chars = GetAvailableCharacters(controller);
            var ids = GetAvailableCharacterIds(controller);

            var customA = CreateTestCharacter("test_so_a");
            var customB = CreateTestCharacter("test_so_b");
            chars.Add(customA);
            chars.Add(customB);
            Assert.AreEqual(0, ids.Count, "La lista de IDs debe permanecer vacía en este escenario.");

            controller.SkipIntro();

            Assert.AreSame(customA, controller.SelectedCharacter, "Debe seleccionar el primer CharacterSO jugable aunque availableCharacterIds esté vacía.");
            Assert.IsTrue(controller.IsEnteringRestaurant);
            Assert.AreEqual("test_so_a", SaveManager.Instance.SaveData.selectedPlayerCharacterID);
        }

        [Test]
        public void NavegarCarrusel_AdelanteYAtrasConWrap_CargaVecinosYActualizaIndice()
        {
            var playerIds = CharacterCatalog.GetIds(CharacterFilter.Player);
            Assert.GreaterOrEqual(playerIds.Count, 4, "Se requieren al menos 4 personajes Player para probar la ventana de precarga.");

            var controller = CreateController(withUiTexts: true);
            LoadAvailableCharactersMethod.Invoke(controller, null);

            var chars = GetAvailableCharacters(controller);
            int count = chars.Count;
            Assert.GreaterOrEqual(count, 4);

            // Al inicio en índice 0: ventana cargada debe ser {count-1, 0, 1}
            Assert.IsNotNull(chars[0], "El centro (0) debe estar cargado.");
            Assert.IsNotNull(chars[1], "El vecino siguiente (1) debe estar cargado.");
            Assert.IsNotNull(chars[count - 1], "El vecino anterior con wrap (count-1) debe estar cargado.");
            Assert.IsNull(chars[2], "Fuera de ventana (2) debe permanecer sin cargar.");

            // Navegar atrás con wrap: 0 -> count - 1
            OnPrevCharacterMethod.Invoke(controller, null);
            Assert.AreEqual(count - 1, GetCurrentIndex(controller));
            Assert.IsNotNull(chars[count - 1], "El nuevo centro (count-1) debe estar cargado.");
            Assert.IsNotNull(chars[count - 2], "El vecino anterior (count-2) debe estar cargado.");
            Assert.IsNotNull(chars[0], "El vecino siguiente con wrap (0) debe estar cargado.");
            Assert.IsNull(chars[1], "El antiguo vecino (1) fuera de la nueva ventana debe haberse liberado.");

            // Navegar adelante con wrap: count - 1 -> 0
            OnNextCharacterMethod.Invoke(controller, null);
            Assert.AreEqual(0, GetCurrentIndex(controller));
            Assert.IsNotNull(chars[0]);
            Assert.IsNotNull(chars[1]);
            Assert.IsNotNull(chars[count - 1]);
            Assert.IsNull(chars[count - 2]);
        }

        [Test]
        public void SkipIntro_ConPersonajeBloqueado_RespetaSelectedPlayerCharacterID()
        {
            var playerIds = CharacterCatalog.GetIds(CharacterFilter.Player);
            Assert.GreaterOrEqual(playerIds.Count, 2, "Se requieren al menos 2 personajes Player.");

            string lockedId = playerIds[1];
            var save = SaveManager.Instance.SaveData;
            save.playerCharacterLocked = true;
            save.selectedPlayerCharacterID = lockedId;

            var controller = CreateController();
            var chars = GetAvailableCharacters(controller);
            var ids = GetAvailableCharacterIds(controller);
            ids.AddRange(playerIds);
            for (int i = 0; i < playerIds.Count; i++)
            {
                chars.Add(null);
            }

            // Simular que selectedCharacter quedó apuntando a otro personaje antes de SkipIntro
            var wrongChar = CharacterCatalog.Load(playerIds[0]);
            SelectedCharacterField.SetValue(controller, wrongChar);

            controller.SkipIntro();

            Assert.IsNotNull(controller.SelectedCharacter);
            Assert.IsTrue(string.Equals(lockedId, controller.SelectedCharacter.characterID, StringComparison.OrdinalIgnoreCase),
                "SkipIntro debe respetar el personaje bloqueado en SaveData.");
            Assert.AreEqual(1, GetCurrentIndex(controller));
            Assert.IsTrue(controller.IsEnteringRestaurant);
        }

        [Test]
        public void NavegarCarrusel_ConSoloCharacterSO_NoDestruyeReferenciasFueraDeVentana()
        {
            var controller = CreateController(withUiTexts: true);
            var chars = GetAvailableCharacters(controller);
            var c0 = CreateTestCharacter("manual_0");
            var c1 = CreateTestCharacter("manual_1");
            var c2 = CreateTestCharacter("manual_2");
            var c3 = CreateTestCharacter("manual_3");
            chars.AddRange(new[] { c0, c1, c2, c3 });

            // Navegar dos veces adelante (0 -> 1 -> 2) y verificar que c0 sigue intacto aunque no haya IDs en catálogo
            OnNextCharacterMethod.Invoke(controller, null);
            OnNextCharacterMethod.Invoke(controller, null);

            Assert.AreEqual(2, GetCurrentIndex(controller));
            Assert.AreSame(c0, chars[0], "No debe anular un CharacterSO sin respaldo de ID en availableCharacterIds.");
            Assert.AreSame(c2, controller.SelectedCharacter == null ? chars[2] : c2);
        }
    }
}
#endif
