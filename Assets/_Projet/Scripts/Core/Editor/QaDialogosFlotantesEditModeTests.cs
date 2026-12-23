#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// QA_DIALOGOS_FLOTANTES: pruebas EditMode para el diálogo de presentación del ayudante,
    /// diálogos de conversación con personajes y textos flotantes (tamaño >= 16 pt, retratos sin
    /// cuadro blanco, botones táctiles, avance sin doble salto, cierre limpio sin raycasts activos,
    /// pool/reciclaje, apilamiento sin solapamiento y limpieza al pausar/cambiar escena).
    /// </summary>
    [TestFixture]
    [Category("VDC_QA_DIALOGOS_FLOTANTES")]
    public sealed class QaDialogosFlotantesEditModeTests
    {
        private class MockSaveManager : SaveManager
        {
            private SaveData data = new SaveData();
            public override SaveData CurrentSave { get => data; set => data = value; }
            public override SaveData SaveData => data;
            public override bool SaveGame() => true;
            public override void MarkDirty() { isSaveDirty = true; }
        }

        private readonly List<UnityEngine.Object> createdObjects = new List<UnityEngine.Object>();
        private SaveManager previousSaveInstance;
        private HelperIntroDialogUI previousHelperInstance;
        private NPCConversationDialogueUI previousNpcDialogInstance;
        private FloatingTextManager previousFloatingManagerInstance;
        private ObjectPoolManager previousPoolInstance;
        private MockSaveManager mockSave;

        [SetUp]
        public void SetUp()
        {
            previousSaveInstance = GetStaticField<SaveManager>(typeof(SaveManager), "_instance");
            previousHelperInstance = HelperIntroDialogUI.Instance;
            previousNpcDialogInstance = NPCConversationDialogueUI.Instance;
            previousFloatingManagerInstance = FloatingTextManager.Instance;
            previousPoolInstance = ObjectPoolManager.Instance;

            SetStaticField(typeof(SaveManager), "_instance", null);
            SetStaticPropertyBacking(typeof(HelperIntroDialogUI), "Instance", null);
            SetStaticPropertyBacking(typeof(NPCConversationDialogueUI), "Instance", null);
            SetStaticPropertyBacking(typeof(FloatingTextManager), "Instance", null);
            SetStaticPropertyBacking(typeof(ObjectPoolManager), "Instance", null);

            GameObject saveGo = TrackGo(new GameObject("QA_DF_MockSave"));
            mockSave = saveGo.AddComponent<MockSaveManager>();
            mockSave.CurrentSave = new SaveData
            {
                selectedPlayerCharacterID = "alex",
                selectedHelperCharacterID = "",
                helperIntroTriggered = false,
                helperSelectionSkipped = false
            };
            SetStaticField(typeof(SaveManager), "_instance", mockSave);
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                UnityEngine.Object obj = createdObjects[i];
                if (obj != null) UnityEngine.Object.DestroyImmediate(obj);
            }
            createdObjects.Clear();

            SetStaticField(typeof(SaveManager), "_instance", previousSaveInstance);
            SetStaticPropertyBacking(typeof(HelperIntroDialogUI), "Instance", previousHelperInstance);
            SetStaticPropertyBacking(typeof(NPCConversationDialogueUI), "Instance", previousNpcDialogInstance);
            SetStaticPropertyBacking(typeof(FloatingTextManager), "Instance", previousFloatingManagerInstance);
            SetStaticPropertyBacking(typeof(ObjectPoolManager), "Instance", previousPoolInstance);
        }

        [Test]
        public void HelperIntroDialog_PresentationMin16Pt_TouchButtons_NoWhitePortrait_AndCloseCleansRaycasts()
        {
            GameObject canvasGo = TrackGo(new GameObject("QA_DF_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)));
            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            MethodInfo createFallback = typeof(HelperIntroDialogUI).GetMethod(
                "CreateFallbackModal", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(createFallback, "HelperIntroDialogUI.CreateFallbackModal debe existir.");
            createFallback.Invoke(null, null);

            HelperIntroDialogUI dialog = HelperIntroDialogUI.Instance;
            Assert.IsNotNull(dialog);
            TrackGo(dialog.gameObject);

            FieldInfo titleField = typeof(HelperIntroDialogUI).GetField("inviteTitleText", BindingFlags.Instance | BindingFlags.NonPublic);
            FieldInfo bodyField = typeof(HelperIntroDialogUI).GetField("inviteBodyText", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(titleField);
            Assert.IsNotNull(bodyField);

            Text titleTxt = titleField.GetValue(dialog) as Text;
            Text bodyTxt = bodyField.GetValue(dialog) as Text;
            Assert.IsNotNull(titleTxt);
            Assert.IsNotNull(bodyTxt);
            Assert.GreaterOrEqual(titleTxt.fontSize, 16);
            Assert.GreaterOrEqual(bodyTxt.fontSize, 16);
            Assert.GreaterOrEqual(titleTxt.resizeTextMinSize, 16);
            Assert.GreaterOrEqual(bodyTxt.resizeTextMinSize, 16);

            Assert.IsNotNull(dialog.AcceptButton);
            Assert.IsNotNull(dialog.RejectButton);
            RectTransform acceptRt = dialog.AcceptButton.GetComponent<RectTransform>();
            RectTransform rejectRt = dialog.RejectButton.GetComponent<RectTransform>();
            Assert.GreaterOrEqual(acceptRt.sizeDelta.y, 48f);
            Assert.GreaterOrEqual(rejectRt.sizeDelta.y, 48f);

            Text acceptLabel = dialog.AcceptButton.GetComponentInChildren<Text>(true);
            Text rejectLabel = dialog.RejectButton.GetComponentInChildren<Text>(true);
            Assert.IsNotNull(acceptLabel);
            Assert.IsNotNull(rejectLabel);
            Assert.GreaterOrEqual(acceptLabel.fontSize, 16);
            Assert.GreaterOrEqual(rejectLabel.fontSize, 16);

            if (dialog.CandidateSilhouetteImage != null && dialog.CandidateSilhouetteImage.sprite == null)
            {
                Assert.IsFalse(dialog.CandidateSilhouetteImage.enabled, "Silueta sin sprite no debe mostrar cuadro.");
            }

            dialog.RejectStrangerOffer();
            Assert.IsFalse(dialog.IsModalVisible);
            Graphic[] activeGraphics = dialog.GetComponentsInChildren<Graphic>(false);
            for (int i = 0; i < activeGraphics.Length; i++)
            {
                Assert.IsFalse(
                    activeGraphics[i].gameObject.activeInHierarchy && activeGraphics[i].raycastTarget,
                    "No debe quedar raycastTarget activo al cerrar HelperIntroDialogUI.");
            }
        }

        [Test]
        public void NPCConversationDialogue_Min16Pt_NoWhitePortrait_LargeButtons_AndCleanClose()
        {
            GameObject canvasGo = TrackGo(new GameObject("QA_DF_NpcCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)));
            GameObject go = TrackGo(new GameObject("QA_DF_NpcDialog", typeof(RectTransform)));
            go.transform.SetParent(canvasGo.transform, false);

            NPCConversationDialogueUI ui = go.AddComponent<NPCConversationDialogueUI>();
            SetStaticPropertyBacking(typeof(NPCConversationDialogueUI), "Instance", ui);
            ui.EnsureLayout();

            Assert.IsNotNull(ui.panelRoot);
            Assert.IsFalse(ui.IsOpen(), "panelRoot debe iniciar desactivado para no bloquear raycasts.");

            Assert.IsNotNull(ui.nameText);
            Assert.IsNotNull(ui.roleText);
            Assert.IsNotNull(ui.dialogueText);
            Assert.GreaterOrEqual(ui.nameText.fontSize, 16);
            Assert.GreaterOrEqual(ui.roleText.fontSize, 16);
            Assert.GreaterOrEqual(ui.dialogueText.fontSize, 16);
            Assert.GreaterOrEqual(ui.dialogueText.resizeTextMinSize, 16);

            Assert.IsNotNull(ui.portraitImage);
            if (ui.portraitImage.sprite == null)
            {
                Assert.IsFalse(ui.portraitImage.enabled, "Retrato sin sprite no debe mostrar cuadro blanco.");
            }

            RectTransform closeRt = ui.closeButton.GetComponent<RectTransform>();
            RectTransform acceptRt = ui.acceptQuestButton.GetComponent<RectTransform>();
            RectTransform shopRt = ui.openShopButton.GetComponent<RectTransform>();
            Assert.GreaterOrEqual(closeRt.sizeDelta.x, 48f);
            Assert.GreaterOrEqual(closeRt.sizeDelta.y, 48f);
            Assert.GreaterOrEqual(acceptRt.sizeDelta.y, 48f);
            Assert.GreaterOrEqual(shopRt.sizeDelta.y, 48f);
            Assert.GreaterOrEqual(ui.acceptQuestButtonText.fontSize, 16);
            Assert.GreaterOrEqual(ui.openShopButtonText.fontSize, 16);

            ui.panelRoot.SetActive(true);
            Assert.IsTrue(ui.IsOpen());
            ui.Close();
            Assert.IsFalse(ui.IsOpen());

            Graphic[] activeGraphics = ui.GetComponentsInChildren<Graphic>(false);
            for (int i = 0; i < activeGraphics.Length; i++)
            {
                Assert.IsFalse(activeGraphics[i].raycastTarget, "No debe quedar ningún raycast activo al cerrar NPCConversationDialogueUI.");
            }
        }

        [Test]
        public void NPCConversationDialogue_AdvanceDebounce_DoesNotSkipTwoLinesInOneTap()
        {
            GameObject canvasGo = TrackGo(new GameObject("QA_DF_AdvanceCanvas", typeof(Canvas)));
            GameObject go = TrackGo(new GameObject("QA_DF_NpcAdvance", typeof(RectTransform)));
            go.transform.SetParent(canvasGo.transform, false);

            NPCConversationDialogueUI ui = go.AddComponent<NPCConversationDialogueUI>();
            SetStaticPropertyBacking(typeof(NPCConversationDialogueUI), "Instance", ui);
            ui.EnsureLayout();
            ui.panelRoot.SetActive(true);

            FieldInfo isTypingField = typeof(NPCConversationDialogueUI).GetField("isTyping", BindingFlags.Instance | BindingFlags.NonPublic);
            FieldInfo fullStrField = typeof(NPCConversationDialogueUI).GetField("fullDialogueString", BindingFlags.Instance | BindingFlags.NonPublic);
            FieldInfo openedFrameField = typeof(NPCConversationDialogueUI).GetField("openedFrame", BindingFlags.Instance | BindingFlags.NonPublic);
            FieldInfo lastAdvTimeField = typeof(NPCConversationDialogueUI).GetField("lastAdvanceUnscaledTime", BindingFlags.Instance | BindingFlags.NonPublic);
            MethodInfo onBackdropMethod = typeof(NPCConversationDialogueUI).GetMethod("OnBackdropClicked", BindingFlags.Instance | BindingFlags.NonPublic);

            Assert.IsNotNull(isTypingField);
            Assert.IsNotNull(fullStrField);
            Assert.IsNotNull(openedFrameField);
            Assert.IsNotNull(lastAdvTimeField);
            Assert.IsNotNull(onBackdropMethod);

            isTypingField.SetValue(ui, true);
            fullStrField.SetValue(ui, "Primera línea completa de diálogo.");
            openedFrameField.SetValue(ui, Time.frameCount - 5);
            lastAdvTimeField.SetValue(ui, Time.unscaledTime - 1f);

            // Primer toque: completa el texto, NO cierra el diálogo
            onBackdropMethod.Invoke(ui, null);
            Assert.IsFalse((bool)isTypingField.GetValue(ui));
            Assert.AreEqual("Primera línea completa de diálogo.", ui.dialogueText.text);
            Assert.IsTrue(ui.IsOpen(), "El primer toque solo debe completar la escritura, sin cerrar.");

            // Segundo toque inmediato en el mismo frame/ventana: debe ser ignorado por el debounce
            onBackdropMethod.Invoke(ui, null);
            Assert.IsTrue(ui.IsOpen(), "Un doble toque en el mismo instante no debe saltar y cerrar el diálogo.");
        }

        [Test]
        public void FloatingTextManager_PoolsAndRecycles_WithoutCreatingEndlessObjects()
        {
            GameObject poolGo = TrackGo(new GameObject("QA_DF_PoolMgr"));
            ObjectPoolManager poolMgr = poolGo.AddComponent<ObjectPoolManager>();
            SetStaticPropertyBacking(typeof(ObjectPoolManager), "Instance", poolMgr);

            GameObject ftMgrGo = TrackGo(new GameObject("QA_DF_FtMgr"));
            FloatingTextManager mgr = ftMgrGo.AddComponent<FloatingTextManager>();
            SetStaticPropertyBacking(typeof(FloatingTextManager), "Instance", mgr);

            MethodInfo prewarm = typeof(FloatingTextManager).GetMethod("PrewarmPool", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(prewarm);
            prewarm.Invoke(mgr, null);

            int initialAvailable = poolMgr.GetAvailableCount("FloatingText");
            Assert.AreEqual(15, initialAvailable);

            mgr.ShowGold(500, Vector3.zero);
            Assert.AreEqual(1, mgr.ActiveCount);
            Assert.AreEqual(14, poolMgr.GetAvailableCount("FloatingText"));

            mgr.ClearAllActive();
            Assert.AreEqual(0, mgr.ActiveCount);
            Assert.AreEqual(15, poolMgr.GetAvailableCount("FloatingText"), "Al limpiar, el texto debe volver al pool reciclado.");
        }

        [Test]
        public void FloatingTextManager_NonOverlappingStacking_ShortDuration_AndClearAllActive()
        {
            GameObject ftMgrGo = TrackGo(new GameObject("QA_DF_StackMgr"));
            FloatingTextManager mgr = ftMgrGo.AddComponent<FloatingTextManager>();
            SetStaticPropertyBacking(typeof(FloatingTextManager), "Instance", mgr);

            Vector3 origin = new Vector3(2f, 3f, 0f);
            mgr.ShowGold(100, origin);
            mgr.ShowXP(25, origin);
            mgr.ShowReputation(2, origin);

            Assert.AreEqual(3, mgr.ActiveCount);

            FloatingText[] spawned = mgr.GetComponentsInChildren<FloatingText>(false);
            Assert.AreEqual(3, spawned.Length);

            for (int i = 0; i < spawned.Length; i++)
            {
                Assert.LessOrEqual(spawned[i].duration, 1.2f, "Los textos flotantes no deben tapar la cocina por mucho tiempo.");
                for (int j = i + 1; j < spawned.Length; j++)
                {
                    float dy = Mathf.Abs(spawned[i].transform.position.y - spawned[j].transform.position.y);
                    Assert.GreaterOrEqual(dy, 0.45f, "Varios textos simultáneos deben apilarse sin encimarse ilegibles.");
                }
            }

            mgr.ClearAllActive();
            Assert.AreEqual(0, mgr.ActiveCount);
            FloatingText[] activeAfterClear = mgr.GetComponentsInChildren<FloatingText>(false);
            Assert.AreEqual(0, activeAfterClear.Length, "ClearAllActive debe devolver todos los textos al pool.");
        }

        private GameObject TrackGo(GameObject go)
        {
            if (go != null) createdObjects.Add(go);
            return go;
        }

        private static T GetStaticField<T>(Type type, string fieldName) where T : class
        {
            FieldInfo f = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(f, $"{type.Name}.{fieldName} not found");
            return f.GetValue(null) as T;
        }

        private static void SetStaticField(Type type, string fieldName, object value)
        {
            FieldInfo f = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (f != null) f.SetValue(null, value);
        }

        private static void SetStaticPropertyBacking(Type type, string propName, object value)
        {
            FieldInfo backing = type.GetField($"<{propName}>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
            if (backing != null)
            {
                backing.SetValue(null, value);
                return;
            }
            PropertyInfo prop = type.GetProperty(propName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(prop, $"{type.Name}.{propName} not found");
            prop.SetValue(null, value);
        }
    }
}
#endif
