#if UNITY_EDITOR
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    public class RevCruzadoUiEditModeTests
    {
        [SetUp, TearDown]
        public void ResetEscape() => EscapeRouter.ResetForTests();

        [Test]
        public void Expansion_ReservaEscapeYEvitaReabrirPausaEnElMismoFrame()
        {
            var root = new GameObject("ExpansionTest", typeof(RectTransform));
            var expansion = ScriptableObject.CreateInstance<ExpansionSO>();
            try
            {
                var ui = root.AddComponent<ExpansionUI>();
                ui.panelRoot = root;
                ui.Open(expansion);
                Assert.IsFalse(EscapeRouter.TryConsume(EscapePriority.Pause, true));
                Assert.IsTrue(EscapeRouter.TryConsume(EscapePriority.Dialog, true));
                ui.Close();
                Assert.IsFalse(EscapeRouter.TryConsume(EscapePriority.Pause, true));
                EscapeRouter.ResetForTests();
                Assert.IsTrue(EscapeRouter.TryConsume(EscapePriority.Pause, true));
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(expansion);
            }
        }

        [Test]
        public void Utensilios_BloqueaPausaHastaCerrarConLaX()
        {
            KitchenEquipmentView.Open(true);
            var sheet = GameObject.Find("KitchenEquipment");
            try
            {
                Assert.IsNotNull(sheet);
                Assert.IsFalse(EscapeRouter.TryConsume(EscapePriority.Pause, true));
                var close = sheet.transform.Find("Panel/Close");
                Assert.AreEqual(close.parent.childCount - 1, close.GetSiblingIndex());
                close.GetComponent<Button>().onClick.Invoke();
                Assert.IsTrue(EscapeRouter.TryConsume(EscapePriority.Pause, true));
            }
            finally
            {
                if (sheet != null) Object.DestroyImmediate(sheet);
            }
        }

        [Test]
        public void Cultivos_ConPadreOculto_NoReservaEscape()
        {
            var host = new GameObject("CropTest", typeof(RectTransform));
            try
            {
                var ui = host.AddComponent<CropSelectionUI>();
                ui.panelRoot = new GameObject("Panel", typeof(RectTransform));
                ui.panelRoot.transform.SetParent(host.transform, false);
                Assert.IsTrue(ui.IsOpen);
                host.SetActive(false);
                Assert.IsFalse(ui.IsOpen);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void Elaborar_NoInvadeElTiempoDeProduccion()
        {
            var host = new GameObject("CraftTest", typeof(RectTransform));
            var recipe = ScriptableObject.CreateInstance<CraftingRecipeSO>();
            GameObject card = null;
            try
            {
                var ui = host.AddComponent<CraftingUI>();
                var build = typeof(CraftingUI).GetMethod("BuildDefaultCraftCard",
                    BindingFlags.NonPublic | BindingFlags.Instance);
                Assert.IsNotNull(build);
                card = (GameObject)build.Invoke(ui, new object[] { recipe });
                var timer = (RectTransform)card.transform.Find("Time");
                var button = (RectTransform)card.transform.Find("ProduceBtn");
                Assert.Less(timer.localPosition.x + timer.rect.xMax,
                    button.localPosition.x + button.rect.xMin);
                Assert.GreaterOrEqual(button.rect.height, 44f);
            }
            finally
            {
                if (card != null) Object.DestroyImmediate(card);
                Object.DestroyImmediate(host);
                Object.DestroyImmediate(recipe);
            }
        }
    }
}
#endif
