#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using VillaDelChef.Characters;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;
using VillaDelChef.Workers;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// VDC-L4-11: Tests EditMode del flujo del primer ayudante (GDD §11) y reparación del bug
    /// de instanciación del prefab de tarjetas en <see cref="HelperIntroDialogUI"/>.
    /// Usa mock polimórfico de <see cref="SaveManager"/> en memoria según regla R19.
    /// </summary>
    [TestFixture]
    [Category("VDC_L4_11_HELPER_INTRO")]
    public sealed class HelperIntroDialogEditModeTests
    {
        private class MockSaveManager : SaveManager
        {
            private SaveData mockData = new SaveData();

            public override SaveData CurrentSave
            {
                get => mockData;
                set => mockData = value;
            }

            public override SaveData SaveData => mockData;

            public override void MarkDirty()
            {
                isSaveDirty = true;
            }
        }

        private readonly List<GameObject> createdObjects = new List<GameObject>();
        private SaveManager previousSaveInstance;
        private WorkerManager previousWorkerInstance;
        private HelperIntroDialogUI previousDialogInstance;
        private bool originalShowHelperBubbles;

        private MockSaveManager mockSaveManager;
        private WorkerManager workerManager;
        private Canvas testCanvas;

        [SetUp]
        public void SetUp()
        {
            previousSaveInstance = GetStaticField<SaveManager>(typeof(SaveManager), "_instance");
            previousWorkerInstance = WorkerManager.Instance;
            previousDialogInstance = HelperIntroDialogUI.Instance;
            originalShowHelperBubbles = WorkerController.ShowHelperBubbles;

            WorkerController.ShowHelperBubbles = false;

            var saveGo = Track(new GameObject("L411_MockSaveManager"));
            mockSaveManager = saveGo.AddComponent<MockSaveManager>();
            mockSaveManager.CurrentSave = new SaveData
            {
                selectedPlayerCharacterID = "alex",
                selectedHelperCharacterID = "",
                helperIntroTriggered = false,
                helperSelectionSkipped = false
            };
            SetStaticField(typeof(SaveManager), "_instance", mockSaveManager);

            var workerMgrGo = Track(new GameObject("L411_WorkerManager"));
            workerManager = workerMgrGo.AddComponent<WorkerManager>();
            SetStaticPropertyBacking(typeof(WorkerManager), "Instance", workerManager);

            SetStaticPropertyBacking(typeof(HelperIntroDialogUI), "Instance", null);

            var canvasGo = Track(new GameObject("L411_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)));
            testCanvas = canvasGo.GetComponent<Canvas>();
            testCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        }

        [TearDown]
        public void TearDown()
        {
            if (workerManager != null)
            {
                for (int i = workerManager.activeWorkers.Count - 1; i >= 0; i--)
                {
                    var w = workerManager.activeWorkers[i];
                    if (w != null)
                    {
                        UnityEngine.Object.DestroyImmediate(w.gameObject);
                    }
                }
                workerManager.activeWorkers.Clear();
            }

            if (HelperIntroDialogUI.Instance != null && HelperIntroDialogUI.Instance != previousDialogInstance)
            {
                UnityEngine.Object.DestroyImmediate(HelperIntroDialogUI.Instance.gameObject);
            }

            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(createdObjects[i]);
                }
            }
            createdObjects.Clear();

            SetStaticField(typeof(SaveManager), "_instance", previousSaveInstance);
            SetStaticPropertyBacking(typeof(WorkerManager), "Instance", previousWorkerInstance);
            SetStaticPropertyBacking(typeof(HelperIntroDialogUI), "Instance", previousDialogInstance);
            WorkerController.ShowHelperBubbles = originalShowHelperBubbles;
        }

        [Test]
        public void ShowIfAvailable_ShowsBlackSilhouette_AndShortStrangerDialogue_FromResourcesFriends()
        {
            HelperIntroDialogUI.ShowIfAvailable();

            var dialog = HelperIntroDialogUI.Instance;
            Assert.IsNotNull(dialog, "ShowIfAvailable debe instanciar el modal de bienvenida del primer ayudante.");
            Assert.IsTrue(dialog.IsModalVisible, "El modal del desconocido debe mostrarse visible.");

            CharacterSO candidate = dialog.CurrentStrangerCandidate;
            Assert.IsNotNull(candidate, "Debe resolver un personaje Friend real desde Resources/Characters.");
            Assert.IsTrue(candidate.selectableAsHelper, "El candidato debe ser elegible como ayudante.");
            Assert.AreNotEqual("alex", candidate.characterID, "El candidato nunca puede ser el protagonista.");
            Assert.IsTrue(
                candidate.HasCompleteOutfit(CharacterOutfit.ChefWhite) || candidate.HasCompleteOutfit(CharacterOutfit.ChefBlack),
                "El candidato debe contar con al menos un uniforme de chef completo.");

            Image silhouette = dialog.CandidateSilhouetteImage;
            Assert.IsNotNull(silhouette, "El diálogo debe contener una imagen de silueta del candidato.");
            Assert.AreEqual(Color.black, silhouette.color, "La silueta del desconocido debe renderizarse en negro (GDD §11).");
            Assert.IsFalse(silhouette.raycastTarget, "La silueta no debe bloquear raycasts de botones.");
            if (silhouette.sprite != null)
            {
                Assert.IsTrue(silhouette.enabled, "Si el candidato tiene sprite, la silueta debe estar habilitada.");
            }
            else
            {
                Assert.IsFalse(silhouette.enabled, "Si falta el sprite, Image.enabled debe ser false (R27).");
            }

            var title = dialog.transform.Find("InviteTitle")?.GetComponent<Text>();
            var body = dialog.transform.Find("InviteBody")?.GetComponent<Text>();
            Assert.IsNotNull(title);
            Assert.IsNotNull(body);
            Assert.AreEqual(HelperIntroDialogUI.StrangerDialogTitle, title.text);
            Assert.AreEqual(HelperIntroDialogUI.StrangerDialogBody, body.text);
        }

        [Test]
        public void AcceptStrangerOffer_HiresFriendFromResources_SpawnsHelperInKitchen_AndKeepsBubblesDisabled()
        {
            var ftmGo = Track(new GameObject("L411_FloatingTextManager"));
            ftmGo.AddComponent<FloatingTextManager>();
            int bubblesBefore = UnityEngine.Object.FindObjectsByType<FloatingText>(FindObjectsInactive.Exclude).Length;

            HelperIntroDialogUI.ShowIfAvailable();
            var dialog = HelperIntroDialogUI.Instance;
            Assert.IsNotNull(dialog);
            CharacterSO expectedFriend = dialog.CurrentStrangerCandidate;
            Assert.IsNotNull(expectedFriend);

            Assert.IsNotNull(dialog.AcceptButton, "Debe existir botón Aceptar.");
            dialog.AcceptButton.onClick.Invoke();

            Assert.AreEqual(expectedFriend.characterID, mockSaveManager.SaveData.selectedHelperCharacterID,
                "Aceptar debe guardar el characterID del Friend contratado.");
            Assert.IsTrue(mockSaveManager.SaveData.helperIntroTriggered, "helperIntroTriggered debe quedar en true.");
            Assert.IsFalse(mockSaveManager.SaveData.helperSelectionSkipped, "helperSelectionSkipped debe quedar en false.");
            Assert.IsFalse(dialog.IsModalVisible, "El modal debe cerrarse tras aceptar.");

            Assert.AreEqual(1, workerManager.activeWorkers.Count,
                "Aceptar debe instanciar exactamente 1 ayudante en la cocina.");
            var spawnedWorker = workerManager.activeWorkers[0];
            var appearance = spawnedWorker.GetComponent<CharacterAppearanceController>();
            Assert.IsNotNull(appearance, "El ayudante instanciado debe tener CharacterAppearanceController.");
            Assert.AreEqual(expectedFriend, appearance.CurrentCharacter,
                "El ayudante debe ser el personaje Friend de Resources/Characters, nunca un dummy (AGENTS 4.5).");

            Assert.IsFalse(WorkerController.ShowHelperBubbles,
                "WorkerController.ShowHelperBubbles debe permanecer false (sin popups sobre la cabeza del ayudante).");
            int bubblesAfter = UnityEngine.Object.FindObjectsByType<FloatingText>(FindObjectsInactive.Exclude).Length;
            Assert.AreEqual(bubblesBefore, bubblesAfter,
                "Contratar al ayudante no debe instanciar popups FloatingText sobre su cabeza.");
        }

        [Test]
        public void RejectStrangerOffer_MarksSkipped_AndDoesNotInstantiateNpcInKitchen()
        {
            HelperIntroDialogUI.ShowIfAvailable();
            var dialog = HelperIntroDialogUI.Instance;
            Assert.IsNotNull(dialog);
            Assert.IsNotNull(dialog.RejectButton, "Debe existir botón Rechazar.");

            dialog.RejectButton.onClick.Invoke();

            Assert.IsTrue(mockSaveManager.SaveData.helperIntroTriggered, "helperIntroTriggered debe quedar en true.");
            Assert.IsTrue(mockSaveManager.SaveData.helperSelectionSkipped, "helperSelectionSkipped debe quedar en true.");
            Assert.IsTrue(string.IsNullOrEmpty(mockSaveManager.SaveData.selectedHelperCharacterID),
                "Rechazar no debe asignar ningún selectedHelperCharacterID.");
            Assert.AreEqual(0, workerManager.activeWorkers.Count,
                "Rechazar NO debe instanciar ningún NPC en la cocina (AGENTS 4.5).");
            Assert.IsFalse(dialog.IsModalVisible, "El modal debe cerrarse tras rechazar.");
        }

        [Test]
        public void PopulateGrid_WithValidCardPrefab_InstantiatesCardsWithoutNullRef()
        {
            var dialogRoot = Track(new GameObject("L411_DialogWithPrefab", typeof(RectTransform)));
            dialogRoot.transform.SetParent(testCanvas.transform, false);
            var dialog = dialogRoot.AddComponent<HelperIntroDialogUI>();

            var selectionPanel = Track(new GameObject("SelectionPanel", typeof(RectTransform)));
            selectionPanel.transform.SetParent(dialogRoot.transform, false);

            var gridContainer = Track(new GameObject("GridContainer", typeof(RectTransform)));
            gridContainer.transform.SetParent(selectionPanel.transform, false);

            GameObject validCardPrefab = BuildValidCardPrefab();

            SetPrivateField(dialog, "modalRoot", dialogRoot);
            SetPrivateField(dialog, "selectionPanel", selectionPanel);
            SetPrivateField(dialog, "characterGridContainer", gridContainer.transform);
            SetPrivateField(dialog, "characterCardPrefab", validCardPrefab);

            Assert.DoesNotThrow(() => dialog.OpenSelectionPanel(),
                "PopulateGrid con characterCardPrefab asignado no debe lanzar NullReferenceException (bug líneas 169-174).");

            Assert.Greater(gridContainer.transform.childCount, 0,
                "Debe instanciar tarjetas de personajes Friends en el contenedor.");

            for (int i = 0; i < gridContainer.transform.childCount; i++)
            {
                var cardUI = gridContainer.transform.GetChild(i).GetComponent<CharacterCardUI>();
                Assert.IsNotNull(cardUI, "Cada tarjeta instanciada debe tener CharacterCardUI.");
                Assert.IsTrue(cardUI.IsConfigured, "Cada tarjeta instanciada desde el prefab debe quedar enlazada.");
            }
        }

        [Test]
        public void PopulateGrid_WithMalformedCardPrefab_FallsBackToProceduralCardWithoutNullRef()
        {
            var dialogRoot = Track(new GameObject("L411_DialogWithBadPrefab", typeof(RectTransform)));
            dialogRoot.transform.SetParent(testCanvas.transform, false);
            var dialog = dialogRoot.AddComponent<HelperIntroDialogUI>();

            var selectionPanel = Track(new GameObject("SelectionPanel_Bad", typeof(RectTransform)));
            selectionPanel.transform.SetParent(dialogRoot.transform, false);

            var gridContainer = Track(new GameObject("GridContainer_Bad", typeof(RectTransform)));
            gridContainer.transform.SetParent(selectionPanel.transform, false);

            GameObject malformedPrefab = Track(new GameObject("MalformedCardPrefab", typeof(RectTransform)));

            SetPrivateField(dialog, "modalRoot", dialogRoot);
            SetPrivateField(dialog, "selectionPanel", selectionPanel);
            SetPrivateField(dialog, "characterGridContainer", gridContainer.transform);
            SetPrivateField(dialog, "characterCardPrefab", malformedPrefab);

            LogAssert.ignoreFailingMessages = true;
            try
            {
                Assert.DoesNotThrow(() => dialog.OpenSelectionPanel(),
                    "PopulateGrid con prefab malformado debe degradar a tarjeta procedural sin NullReferenceException.");
            }
            finally
            {
                LogAssert.ignoreFailingMessages = false;
            }

            Assert.Greater(gridContainer.transform.childCount, 0,
                "El respaldo procedural debe poblar tarjetas válidas cuando el prefab está incompleto.");

            for (int i = 0; i < gridContainer.transform.childCount; i++)
            {
                var cardUI = gridContainer.transform.GetChild(i).GetComponent<CharacterCardUI>();
                Assert.IsNotNull(cardUI);
                Assert.IsTrue(cardUI.IsConfigured);
            }
        }

        private GameObject BuildValidCardPrefab()
        {
            var prefab = Track(new GameObject("ValidCardPrefab", typeof(RectTransform), typeof(Image), typeof(Button)));

            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(prefab.transform, false);

            var nameGo = new GameObject("Name", typeof(RectTransform), typeof(Text));
            nameGo.transform.SetParent(prefab.transform, false);

            var statusGo = new GameObject("Status", typeof(RectTransform), typeof(Text));
            statusGo.transform.SetParent(prefab.transform, false);

            var cardUI = prefab.AddComponent<CharacterCardUI>();
            cardUI.SetReferences(
                iconGo.GetComponent<Image>(),
                nameGo.GetComponent<Text>(),
                statusGo.GetComponent<Text>(),
                prefab.GetComponent<Button>());

            return prefab;
        }

        private GameObject Track(GameObject go)
        {
            createdObjects.Add(go);
            return go;
        }

        private static T GetStaticField<T>(Type type, string fieldName)
        {
            var field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            return field != null ? (T)field.GetValue(null) : default;
        }

        private static void SetStaticField(Type type, string fieldName, object value)
        {
            var field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            field?.SetValue(null, value);
        }

        private static void SetStaticPropertyBacking(Type type, string propName, object value)
        {
            var prop = type.GetProperty(propName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            var setter = prop?.GetSetMethod(true);
            if (setter != null)
            {
                setter.Invoke(null, new[] { value });
                return;
            }
            var backing = type.GetField($"<{propName}>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
            backing?.SetValue(null, value);
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            field?.SetValue(target, value);
        }
    }
}
#endif
