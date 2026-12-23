#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Customers;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// FIX_TEXTO_GRANDE_RESTO: Verifica escala tipográfica, registro en vivo en UIFontHelper,
    /// ausencia de truncado vertical y tope de burbuja en mundo en HelperIntroDialogUI,
    /// TableOrderNotesUI y NarrativeBubbleUI.
    /// </summary>
    [TestFixture]
    [Category("VDC_FIX_TEXTO_GRANDE_RESTO")]
    public sealed class FixTextoGrandeRestoEditModeTests
    {
        private sealed class InMemorySaveManager : SaveManager
        {
            private SaveData data = new SaveData();

            public override SaveData CurrentSave
            {
                get => data;
                set => data = value;
            }

            public override SaveData SaveData => data;

            public override void MarkDirty()
            {
                isSaveDirty = true;
            }
        }

        private readonly List<Object> createdObjects = new List<Object>();
        private bool hadTextScaleKey;
        private float prevTextScale;
        private SaveManager previousSaveInstance;
        private HelperIntroDialogUI previousDialogInstance;
        private TableOrderNotesUI previousNotesInstance;
        private NarrativeBubbleUI previousBubbleInstance;

        [SetUp]
        public void SetUp()
        {
            hadTextScaleKey = PlayerPrefs.HasKey(UIFontHelper.TextScalePrefsKey);
            prevTextScale = PlayerPrefs.GetFloat(UIFontHelper.TextScalePrefsKey, UIFontHelper.NormalTextScale);

            previousSaveInstance = GetStaticField<SaveManager>(typeof(SaveManager), "_instance");
            previousDialogInstance = HelperIntroDialogUI.Instance;
            previousNotesInstance = TableOrderNotesUI.Instance;
            previousBubbleInstance = NarrativeBubbleUI.Instance;

            SetStaticField(typeof(SaveManager), "_instance", null);
            SetStaticPropertyBacking(typeof(HelperIntroDialogUI), "Instance", null);
            SetStaticPropertyBacking(typeof(TableOrderNotesUI), "Instance", null);
            SetStaticPropertyBacking(typeof(NarrativeBubbleUI), "Instance", null);

            UIFontHelper.SetLargeTextEnabled(false);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object obj in createdObjects.AsEnumerable().Reverse())
            {
                if (obj != null)
                {
                    Object.DestroyImmediate(obj);
                }
            }
            createdObjects.Clear();

            SetStaticField(typeof(SaveManager), "_instance", previousSaveInstance);
            SetStaticPropertyBacking(typeof(HelperIntroDialogUI), "Instance", previousDialogInstance);
            SetStaticPropertyBacking(typeof(TableOrderNotesUI), "Instance", previousNotesInstance);
            SetStaticPropertyBacking(typeof(NarrativeBubbleUI), "Instance", previousBubbleInstance);

            if (hadTextScaleKey)
            {
                PlayerPrefs.SetFloat(UIFontHelper.TextScalePrefsKey, prevTextScale);
                PlayerPrefs.Save();
            }
            else
            {
                PlayerPrefs.DeleteKey(UIFontHelper.TextScalePrefsKey);
                PlayerPrefs.Save();
            }
        }

        [Test]
        public void HelperIntroDialogUI_SceneModal_AppliesLargeText_RefreshesLive_WithoutCompounding()
        {
            GameObject saveGo = Track(new GameObject("FixTexto_MockSave"));
            InMemorySaveManager mockSave = saveGo.AddComponent<InMemorySaveManager>();
            mockSave.CurrentSave = new SaveData
            {
                selectedPlayerCharacterID = "alex",
                selectedHelperCharacterID = "",
                helperIntroTriggered = false,
                helperSelectionSkipped = false
            };
            SetStaticField(typeof(SaveManager), "_instance", mockSave);

            GameObject modalGo = Track(new GameObject("HelperIntroModal_Scene", typeof(RectTransform)));
            HelperIntroDialogUI dialog = modalGo.AddComponent<HelperIntroDialogUI>();

            GameObject invitePanel = Track(new GameObject("InvitePanel", typeof(RectTransform)));
            invitePanel.transform.SetParent(modalGo.transform, false);

            Text titleText = CreateUiText("InviteTitle", invitePanel.transform, 18);
            Text bodyText = CreateUiText("InviteBody", invitePanel.transform, 16);
            Button acceptBtn = CreateUiButton("AcceptBtn", invitePanel.transform, 16, out Text acceptLabel);
            Button rejectBtn = CreateUiButton("RejectBtn", invitePanel.transform, 16, out Text rejectLabel);

            SetPrivateField(dialog, "modalRoot", modalGo);
            SetPrivateField(dialog, "invitePanel", invitePanel);
            SetPrivateField(dialog, "inviteTitleText", titleText);
            SetPrivateField(dialog, "inviteBodyText", bodyText);
            SetPrivateField(dialog, "chooseHelperButton", acceptBtn);
            SetPrivateField(dialog, "notNowButton", rejectBtn);

            CharacterSO candidate = Track(ScriptableObject.CreateInstance<CharacterSO>());
            candidate.characterID = "diego";
            candidate.displayName = "Diego";
            candidate.selectableAsHelper = true;

            UIFontHelper.SetLargeTextEnabled(true);
            dialog.OpenInviteModal(candidate);
            dialog.OpenInviteModal(candidate);

            int expectedTitle = UIFontHelper.ScaleFontSize(18, 16);
            int expectedBody = UIFontHelper.ScaleFontSize(16, 16);
            Assert.AreEqual(expectedTitle, titleText.fontSize, "El título del modal de escena debe escalar sin acumular.");
            Assert.AreEqual(expectedBody, bodyText.fontSize, "El cuerpo del modal de escena debe escalar sin acumular.");
            Assert.AreEqual(expectedBody, acceptLabel.fontSize, "El botón Aceptar debe escalar con Texto Grande.");
            Assert.AreEqual(expectedBody, rejectLabel.fontSize, "El botón Rechazar debe escalar con Texto Grande.");
            Assert.AreEqual(VerticalWrapMode.Overflow, bodyText.verticalOverflow);
            Assert.AreEqual(HorizontalWrapMode.Wrap, bodyText.horizontalOverflow);

            // Cambio en vivo a Normal debe reflejarse en los textos registrados
            UIFontHelper.SetLargeTextEnabled(false);
            Assert.AreEqual(18, titleText.fontSize);
            Assert.AreEqual(16, bodyText.fontSize);
            Assert.AreEqual(16, acceptLabel.fontSize);
            Assert.AreEqual(16, rejectLabel.fontSize);
        }

        [Test]
        public void TableOrderNotesUI_AppliesLargeText_RefreshesLive_AndUsesOverflowOnTitle()
        {
            GameObject canvasGo = Track(new GameObject("FixTexto_NotesCanvas", typeof(RectTransform), typeof(Canvas)));
            GameObject notesGo = Track(new GameObject("FixTexto_TableOrderNotes", typeof(RectTransform), typeof(TableOrderNotesUI)));
            notesGo.transform.SetParent(canvasGo.transform, false);
            TableOrderNotesUI notes = notesGo.GetComponent<TableOrderNotesUI>();

            RecipeSO recipe = Track(ScriptableObject.CreateInstance<RecipeSO>());
            recipe.recipeName = "Cazuela de Vacuno Tradicional con Choclo";

            GameObject tableGo = Track(new GameObject("FixTexto_Table"));
            Table table = tableGo.AddComponent<Table>();
            table.tableNumber = 4;

            GameObject custGo = Track(new GameObject("FixTexto_Customer"));
            CustomerController customer = custGo.AddComponent<CustomerController>();
            customer.orderedDish = recipe;
            customer.assignedTable = table;
            customer.maxPatience = 60f;
            customer.currentPatience = 45f;

            table.pendingDinerOrders.Add(new Table.DinerOrderInfo
            {
                customer = customer,
                recipe = recipe,
                isServed = false,
                isDeliveryReserved = false
            });

            UIFontHelper.SetLargeTextEnabled(true);
            notes.EnsureLayout();
            notes.RefreshNotes();

            int expectedHeader = UIFontHelper.ScaleFontSize(15, TableOrderNotesUI.MinFontSize);
            int expectedSlipFont = UIFontHelper.ScaleFontSize(TableOrderNotesUI.MinFontSize, TableOrderNotesUI.MinFontSize);
            Assert.AreEqual(expectedHeader, notes.headerTitleText.fontSize);

            Transform slipTr = notes.notesContainer.Find("Slip_Table_4");
            Assert.IsNotNull(slipTr, "Debe crearse Slip_Table_4.");
            Text titleText = slipTr.Find("TextColumn/RecipeTitle")?.GetComponent<Text>();
            Text statusText = slipTr.Find("TextColumn/StatusLabel")?.GetComponent<Text>();
            Text badgeText = slipTr.Find("TableBadge/Text")?.GetComponent<Text>();

            Assert.IsNotNull(titleText);
            Assert.IsNotNull(statusText);
            Assert.IsNotNull(badgeText);
            Assert.AreEqual(expectedSlipFont, titleText.fontSize);
            Assert.AreEqual(expectedSlipFont, statusText.fontSize);
            Assert.AreEqual(expectedSlipFont, badgeText.fontSize);
            Assert.AreEqual(VerticalWrapMode.Overflow, titleText.verticalOverflow, "tlText no debe usar Truncate.");

            // Cambio en vivo a Normal
            UIFontHelper.SetLargeTextEnabled(false);
            Assert.AreEqual(15, notes.headerTitleText.fontSize);
            Assert.AreEqual(TableOrderNotesUI.MinFontSize, titleText.fontSize);
            Assert.AreEqual(TableOrderNotesUI.MinFontSize, statusText.fontSize);
            Assert.AreEqual(TableOrderNotesUI.MinFontSize, badgeText.fontSize);
        }

        [Test]
        public void NarrativeBubbleUI_WorldTextMesh_ScalesWithCap_AndClampsHeight()
        {
            GameObject bubbleMgrGo = Track(new GameObject("FixTexto_NarrativeBubbleUI"));
            NarrativeBubbleUI narrative = bubbleMgrGo.AddComponent<NarrativeBubbleUI>();
            narrative.initialPoolSize = 1;
            InvokePrivate(narrative, "Awake");

            try
            {
                UIFontHelper.SetLargeTextEnabled(false);
                int normalSize = narrative.GetScaledWorldFontSize();
                Assert.AreEqual(narrative.baseFontSize, normalSize);

                UIFontHelper.SetLargeTextEnabled(true);
                int largeSize = narrative.GetScaledWorldFontSize();
                Assert.Greater(largeSize, normalSize, "En Texto Grande el TextMesh en mundo debe escalar.");
                Assert.LessOrEqual(largeSize, NarrativeBubbleUI.MaxWorldFontSize);

                // Incluso con el máximo de VDC_TextScale (1.35x), debe respetar el tope
                UIFontHelper.SetTextScale(1.35f);
                int cappedSize = narrative.GetScaledWorldFontSize();
                int expectedMax = Mathf.Clamp(
                    Mathf.RoundToInt(narrative.baseFontSize * NarrativeBubbleUI.MaxBubbleTextScale),
                    narrative.baseFontSize,
                    NarrativeBubbleUI.MaxWorldFontSize);
                Assert.AreEqual(expectedMax, cappedSize, "Debe respetar el tope para no tapar la cocina.");

                GameObject bubble = (GameObject)InvokePrivate(narrative, "CreateBubbleFromCode");
                Track(bubble);
                TextMesh tm = bubble.GetComponentInChildren<TextMesh>(true);
                Assert.IsNotNull(tm);
                Assert.AreEqual(cappedSize, tm.fontSize);

                // Verificar que AutoSizeBubble acota la altura máxima del fondo
                SpriteRenderer bg = bubble.GetComponent<SpriteRenderer>();
                Assert.IsNotNull(bg);
                bg.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 4f);
                tm.text = "Línea 1\nLínea 2\nLínea 3\nLínea 4\nLínea 5\nLínea 6\nLínea 7\nLínea 8\nLínea 9\nLínea 10";
                InvokePrivate(narrative, "AutoSizeBubble", bubble, tm);

                float worldHeight = bg.bounds.size.y;
                Assert.LessOrEqual(worldHeight, narrative.maxHeight + 0.65f,
                    "La altura de la burbuja debe quedar acotada para no tapar la cocina.");
            }
            finally
            {
                InvokePrivate(narrative, "OnDestroy");
            }
        }

        private Text CreateUiText(string name, Transform parent, int fontSize)
        {
            GameObject go = Track(new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text)));
            go.transform.SetParent(parent, false);
            Text txt = go.GetComponent<Text>();
            txt.fontSize = fontSize;
            return txt;
        }

        private Button CreateUiButton(string name, Transform parent, int fontSize, out Text label)
        {
            GameObject btnGo = Track(new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button)));
            btnGo.transform.SetParent(parent, false);
            Button btn = btnGo.GetComponent<Button>();
            label = CreateUiText("Label", btnGo.transform, fontSize);
            return btn;
        }

        private T Track<T>(T obj) where T : Object
        {
            createdObjects.Add(obj);
            return obj;
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"No se encontró el campo {fieldName}.");
            field.SetValue(target, value);
        }

        private static object InvokePrivate(object target, string methodName, params object[] args)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, $"No se encontró el método {methodName}.");
            return method.Invoke(target, args);
        }

        private static T GetStaticField<T>(System.Type type, string fieldName) where T : class
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic);
            return field != null ? field.GetValue(null) as T : null;
        }

        private static void SetStaticField(System.Type type, string fieldName, object value)
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic);
            if (field != null) field.SetValue(null, value);
        }

        private static void SetStaticPropertyBacking(System.Type type, string propertyName, object value)
        {
            FieldInfo field = type.GetField($"<{propertyName}>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
            if (field != null) field.SetValue(null, value);
        }
    }
}
#endif
