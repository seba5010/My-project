#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using VillaDelChef.Characters;
using VillaDelChef.Cooking;
using VillaDelChef.Customers;
using VillaDelChef.Managers;
using VillaDelChef.Narrative;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;
using VillaDelChef.Workers;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// VDC-L4-11: Tests EditMode del primer ayudante (GDD §11) y de la tarjeta de personaje
    /// usada por <see cref="HelperIntroDialogUI"/>.
    /// Cubre: silueta negra generada en runtime, diálogo con el desconocido, aceptar
    /// (contrata a un Friend real de Resources/Characters, nunca un dummy), rechazar
    /// (no instancia ningún NPC en la cocina) y la instanciación del prefab de tarjetas
    /// sin referencias nulas (con degradación procedural si el prefab está incompleto).
    /// Usa mock polimórfico de <see cref="SaveManager"/> en memoria y archivo de guardado
    /// aislado según la regla R19.
    /// </summary>
    [TestFixture]
    [Category("VDC_L4_11_HELPER_INTRO")]
    public sealed class FirstHelperEditModeTests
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
        private readonly List<UnityEngine.Object> createdAssets = new List<UnityEngine.Object>();
        private SaveManager previousSaveInstance;
        private WorkerManager previousWorkerInstance;
        private HelperIntroDialogUI previousDialogInstance;
        private bool originalShowHelperBubbles;
        private string tempSavePath;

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

            // Aislar el archivo de guardado: aceptar la oferta llama a SaveGame() y
            // jamás debe tocar la partida real del jugador (R19).
            string tempDir = string.IsNullOrEmpty(Application.temporaryCachePath)
                ? Path.GetTempPath()
                : Application.temporaryCachePath;
            tempSavePath = Path.Combine(tempDir, "VDC_L4_11_first_helper_test_save.json");
            TryDeleteFile(tempSavePath);
            TryDeleteFile(tempSavePath + ".bak");
            SaveManager.SetSaveFilePathForTests(tempSavePath);

            // Limpiar singletons previos antes de que Awake de los nuevos componentes los vea.
            SetStaticField(typeof(SaveManager), "_instance", null);
            SetStaticPropertyBacking(typeof(WorkerManager), "Instance", null);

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

            for (int i = createdAssets.Count - 1; i >= 0; i--)
            {
                if (createdAssets[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(createdAssets[i]);
                }
            }
            createdAssets.Clear();

            SetStaticField(typeof(SaveManager), "_instance", previousSaveInstance);
            SetStaticPropertyBacking(typeof(WorkerManager), "Instance", previousWorkerInstance);
            SetStaticPropertyBacking(typeof(HelperIntroDialogUI), "Instance", previousDialogInstance);
            WorkerController.ShowHelperBubbles = originalShowHelperBubbles;

            SaveManager.ClearSaveFilePathForTests();
            TryDeleteFile(tempSavePath);
            TryDeleteFile(tempSavePath + ".tmp");
            TryDeleteFile(tempSavePath + ".bak");
        }

        [Test]
        public void HelperContract_LegacyFlagCannotOverrideSelectedFriend()
        {
            var data = SaveManager.Instance.CurrentSave;
            JsonUtility.FromJsonOverwrite("{\"helperContracted\":true}", data);
            var chapter = WorkerManager.Instance.gameObject.AddComponent<Narrative.Chapter04_HelperFriend>();
            Assert.IsFalse(data.helperContracted);
            Assert.AreEqual(0, chapter.GetProgress());

            var friend = HelperIntroDialogUI.GetEligibleHelperFriends()[0];
            data.selectedHelperCharacterID = friend.characterID;
            Assert.IsTrue(chapter.helperContracted);
            Assert.AreEqual(20, chapter.GetProgress());
            Assert.IsFalse(JsonUtility.ToJson(data).Contains("\"helperContracted\""));

            data.selectedHelperCharacterID = "";
            Assert.IsFalse(chapter.helperContracted);
            Assert.AreEqual(0, chapter.GetProgress());
            Assert.IsFalse(chapter.HireHelper("not_a_friend_999"));
        }

        [Test]
        public void InvalidHelper_ZackRemainsEligibleForNewAndRestoredOrders()
        {
            var data = mockSaveManager.CurrentSave;
            var zack = CharacterSO.ResolveByID("zack");
            Assert.IsNotNull(zack);
            Assert.IsFalse(zack.selectableAsHelper);
            data.selectedHelperCharacterID = "zack";
            workerManager.ReconcileHelper(data);
            Assert.IsEmpty(workerManager.activeWorkers);

            var staff = Track(new GameObject("Staff")).AddComponent<StaffMenuUI>();
            var label = Track(new GameObject("Name", typeof(RectTransform), typeof(Text))).GetComponent<Text>();
            SetPrivateField(staff, "currentHelperNameText", label);
            InvokeInstance(staff, "RefreshOverviewDisplay");
            Assert.AreEqual("Sin Ayudante Asignado", label.text);

            var customers = Track(new GameObject("Diners")).AddComponent<CustomerManager>();
            customers.availableFriends = new List<CharacterSO> { zack };
            Assert.AreSame(zack, customers.SelectEligibleFriendAppearance());

            var filter = typeof(CustomerManager).GetMethod("GetExcludedDinerIdentities",
                BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            var excluded = (HashSet<string>)filter.Invoke(null, new object[] { data });
            Assert.IsFalse(excluded.Contains("ZACK"));
            Assert.IsTrue(excluded.Contains("alex"));
            var friend = HelperIntroDialogUI.GetEligibleHelperFriends()[0];
            data.selectedHelperCharacterID = friend.name;
            excluded = (HashSet<string>)filter.Invoke(null, new object[] { data });
            Assert.IsTrue(excluded.Contains(friend.name));
            Assert.IsTrue(excluded.Contains(friend.characterID));
        }

        [Test]
        public void CH04_OnlyAcceptedHelperDeliveriesCount_AndPaymentKeepsItsEvents()
        {
            var data = mockSaveManager.CurrentSave;
            var friend = HelperIntroDialogUI.GetEligibleHelperFriends()[0];
            data.selectedHelperCharacterID = friend.characterID;
            workerManager.ReconcileHelper(data);
            var helper = workerManager.activeWorkers[0];
            var chapter = workerManager.gameObject.AddComponent<Chapter04_HelperFriend>();
            var bridge = workerManager.gameObject.AddComponent<ChapterEventBridge>();
            var recipe = ScriptableObject.CreateInstance<RecipeSO>();
            createdAssets.Add(recipe);
            recipe.recipeID = "ch04_test";
            var customerData = ScriptableObject.CreateInstance<CustomerSO>();
            createdAssets.Add(customerData);

            CustomerController WaitingCustomer()
            {
                var diner = Track(new GameObject("Diner")).AddComponent<CustomerController>();
                diner.customerData = customerData;
                diner.orderedDish = recipe;
                diner.currentState = CustomerState.WaitingForFood;
                return diner;
            }
            DishInstance Dish()
            {
                var dish = Track(new GameObject("Dish")).AddComponent<DishInstance>();
                dish.recipeData = recipe;
                dish.gameObject.SetActive(false); // Omitir el rebote visual, ajeno a la entrega.
                return dish;
            }

            int unlocks = 0, results = 0, orders = 0;
            void Unlocked(string id, string title) { if (id == "CH04") unlocks++; }
            void Completed(CustomerSO who, RecipeSO what, bool ok)
            {
                if (who == customerData && what == recipe && ok) results++;
            }
            void Served(CustomerSO who, bool byHelper) { if (who == customerData) orders++; }
            ChapterUnlockedEvents.OnChapterUnlocked += Unlocked;
            ChapterGameEvents.OnOrderCompletedWithResult += Completed;
            ChapterGameEvents.OnOrderServed += Served;
            try
            {
                InvokeInstance(bridge, "Subscribe");
                chapter.Initialize();
                helper.enabled = false;
                ChapterGameEvents.TriggerGameMinuteChanged(0);
                Assert.AreEqual(0f, chapter.helperServiceTime);
                helper.enabled = true;
                ChapterGameEvents.TriggerGameMinuteChanged(1);
                Assert.AreEqual(1f, data.helperServiceTime);
                var manual = WaitingCustomer();
                manual.attendedByWorker = true; // Tomar la comanda no equivale a servirla.
                Assert.IsTrue(manual.ReceiveDish(Dish()));
                Assert.IsFalse(manual.ReceiveDishFrom(Dish(), helper));
                var outsider = Track(new GameObject("Unmanaged")).AddComponent<WorkerController>();
                Assert.IsTrue(WaitingCustomer().ReceiveDishFrom(Dish(), outsider));
                Assert.AreEqual(0, chapter.helperOrdersServed);

                var last = manual;
                for (int n = 1; n <= 10; n++)
                {
                    Assert.IsFalse(chapter.IsUnlocked());
                    last = WaitingCustomer();
                    Assert.IsTrue(last.ReceiveDishFrom(Dish(), helper));
                    Assert.AreEqual(n, data.helperOrdersServed);
                    if (n == 5) chapter.Initialize();
                }
                Assert.IsTrue(data.ch04Unlocked);
                Assert.AreEqual(1, unlocks);
                Assert.AreEqual(1f, chapter.helperServiceTime);
                data.selectedHelperCharacterID = "";
                workerManager.ReconcileHelper(data);
                ChapterGameEvents.TriggerGameMinuteChanged(2);
                Assert.AreEqual(1f, chapter.helperServiceTime);
                InvokeInstance(bridge, "HandleCustomerServed", last, true);
                InvokeInstance(bridge, "HandleCustomerServed", WaitingCustomer(), false);
                Assert.AreEqual(1, results);
                Assert.AreEqual(12, orders);
                Assert.AreEqual(10, chapter.helperOrdersServed);
            }
            finally
            {
                ChapterUnlockedEvents.OnChapterUnlocked -= Unlocked;
                ChapterGameEvents.OnOrderCompletedWithResult -= Completed;
                ChapterGameEvents.OnOrderServed -= Served;
                InvokeInstance(bridge, "Unsubscribe");
                InvokeInstance(chapter, "OnDestroy");
            }
        }

        private static void InvokeInstance(object target, string name, params object[] args)
        {
            var method = target.GetType().GetMethod(name,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(method, name);
            method.Invoke(target, args);
        }

        [Test]
        public void ReconcileHelper_ReloadAndReplacement_UpdateIdentityAndCustomerPool()
        {
            var friends = HelperIntroDialogUI.GetEligibleHelperFriends().FindAll(c =>
                c.canAppearAsCustomer && c.HasValidWalkAndIdle() && c.GetAnimator(CharacterOutfit.Normal, false) != null);
            Assert.GreaterOrEqual(friends.Count, 2);
            var first = friends[0];
            var next = friends[1];
            var manager = WorkerManager.Instance;
            var customers = manager.gameObject.AddComponent<CustomerManager>();
            customers.availableFriends = new List<CharacterSO> { first, next };
            var data = SaveManager.Instance.CurrentSave;
            data.selectedHelperCharacterID = " " + first.name.ToUpperInvariant() + " ";
            data.helperChefOutfit = HelperIntroDialogUI.ResolveDefaultChefOutfit(first);
            manager.ReconcileHelper(data);
            Assert.AreEqual(1, manager.activeWorkers.Count);
            var original = manager.activeWorkers[0];
            Assert.AreSame(next, customers.SelectEligibleFriendAppearance());
            var priorPolicy = ScriptableObject.CreateInstance<WorkerPolicySO>();
            createdAssets.Add(priorPolicy);
            original.ApplyPolicy(priorPolicy);
            manager.ReconcileHelper(data);
            Assert.AreSame(original, manager.activeWorkers[0]);
            Assert.IsNull(original.workerPolicy);

            data = new SaveData
            {
                selectedHelperCharacterID = next.characterID,
                helperChefOutfit = HelperIntroDialogUI.ResolveDefaultChefOutfit(next)
            };
            SaveManager.Instance.CurrentSave = data;
            manager.ReconcileHelper(data);
            Assert.AreEqual(1, manager.activeWorkers.Count);
            var worker = manager.activeWorkers[0];
            Assert.AreEqual("worker_" + next.characterID, worker.workerData.workerID);
            Assert.AreEqual(next.displayName, worker.workerData.workerName);
            var appearance = worker.GetComponent<CharacterAppearanceController>();
            Assert.AreSame(next, appearance.CurrentCharacter);
            Assert.AreEqual(data.helperChefOutfit, appearance.CurrentOutfit);
            Assert.AreSame(first, customers.SelectEligibleFriendAppearance());

            data.selectedHelperCharacterID = "";
            manager.ReconcileHelper(data);
            Assert.IsEmpty(manager.activeWorkers);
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

            Transform titleTransform = dialog.transform.Find("InviteTitle");
            Transform bodyTransform = dialog.transform.Find("InviteBody");
            Assert.IsNotNull(titleTransform, "El diálogo debe tener el título del desconocido.");
            Assert.IsNotNull(bodyTransform, "El diálogo debe tener el cuerpo del desconocido.");

            Text title = titleTransform.GetComponent<Text>();
            Text body = bodyTransform.GetComponent<Text>();
            Assert.IsNotNull(title);
            Assert.IsNotNull(body);
            Assert.AreEqual(HelperIntroDialogUI.StrangerDialogTitle, title.text);
            StringAssert.StartsWith(HelperIntroDialogUI.StrangerDialogBody, body.text);
            StringAssert.Contains("Sueldo:", body.text, "El jugador debe saber cuánto cuesta antes de contratar.");
        }

        [Test]
        public void OpenInviteModal_WithCandidateWithoutAnySprite_DisablesSilhouetteImage()
        {
            HelperIntroDialogUI.ShowIfAvailable();
            var dialog = HelperIntroDialogUI.Instance;
            Assert.IsNotNull(dialog);

            var candidateWithoutSprite = ScriptableObject.CreateInstance<CharacterSO>();
            createdAssets.Add(candidateWithoutSprite);
            candidateWithoutSprite.characterID = "custom_mock_test";
            candidateWithoutSprite.displayName = "Sin retrato";

            dialog.OpenInviteModal(candidateWithoutSprite);

            Image silhouette = dialog.CandidateSilhouetteImage;
            Assert.IsNotNull(silhouette);
            Assert.IsNull(silhouette.sprite, "Un candidato sin preview ni retrato no debe producir sprite de silueta.");
            Assert.IsFalse(silhouette.enabled, "Sin sprite, Image.enabled debe quedar en false (R27) para no pintar un cuadro blanco.");
            Assert.AreEqual(HelperIntroDialogUI.SilhouetteTintColor, silhouette.color,
                "La silueta se genera en runtime oscureciendo el sprite del personaje (negro con alfa original).");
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
            Assert.IsNotNull(spawnedWorker);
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
                "PopulateGrid con characterCardPrefab asignado no debe lanzar NullReferenceException.");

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

        [Test]
        public void CharacterCardUI_AutoBindReferences_FindsElementsNestedInDecorativeFrames()
        {
            var cardRoot = Track(new GameObject("NestedCardPrefab", typeof(RectTransform), typeof(Image), typeof(Button)));

            var iconFrame = new GameObject("IconFrame", typeof(RectTransform));
            iconFrame.transform.SetParent(cardRoot.transform, false);
            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(iconFrame.transform, false);

            var nameFrame = new GameObject("NameFrame", typeof(RectTransform));
            nameFrame.transform.SetParent(cardRoot.transform, false);
            var nameGo = new GameObject("Name", typeof(RectTransform), typeof(Text));
            nameGo.transform.SetParent(nameFrame.transform, false);

            var statusFrame = new GameObject("StatusFrame", typeof(RectTransform));
            statusFrame.transform.SetParent(cardRoot.transform, false);
            var statusGo = new GameObject("Status", typeof(RectTransform), typeof(Text));
            statusGo.transform.SetParent(statusFrame.transform, false);

            var cardUI = cardRoot.AddComponent<CharacterCardUI>();
            Assert.IsTrue(cardUI.TryAutoBindReferences(),
                "R27: los elementos encapsulados en marcos decorativos deben encontrarse de forma jerárquica.");
            Assert.AreSame(iconGo.GetComponent<Image>(), cardUI.PreviewImage);
            Assert.AreSame(nameGo.GetComponent<Text>(), cardUI.NameText);
            Assert.AreSame(statusGo.GetComponent<Text>(), cardUI.StatusText);
            Assert.AreSame(cardRoot.GetComponent<Button>(), cardUI.SelectButton);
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

        private static void TryDeleteFile(string path)
        {
            try
            {
                if (!string.IsNullOrEmpty(path) && File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch
            {
                // La limpieza del archivo temporal de pruebas nunca debe ocultar el resultado del test.
            }
        }

        private static T GetStaticField<T>(Type type, string fieldName)
        {
            var field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            return field != null ? (T)field.GetValue(null) : default;
        }

        private static void SetStaticField(Type type, string fieldName, object value)
        {
            var field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(field, $"{type.Name}.{fieldName} not found");
            field.SetValue(null, value);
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
            Assert.IsNotNull(backing, $"{type.Name}.{propName} setter/backing field not found");
            backing.SetValue(null, value);
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(field, $"{target.GetType().Name}.{fieldName} not found");
            field.SetValue(target, value);
        }
    }
}
#endif
