#if UNITY_EDITOR
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Pruebas EditMode de QA_ATRAS_ANDROID: enrutamiento de tecla Escape / botón Atrás de Android,
    /// guarda de un solo cierre por frame y orden de prioridad entre modales, teléfono, cocina y pausa.
    /// </summary>
    [TestFixture]
    [Category("VDC_QA_ATRAS_ANDROID")]
    public class QaAtrasAndroidEditModeTests
    {
        private GameObject canvasGO;
        private GameObject summaryGO;
        private GameObject inventoryGO;

        [SetUp]
        public void SetUp()
        {
            EscapeRouter.ResetForTests();
            canvasGO = new GameObject(
                "QaAtrasCanvas",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            Canvas canvas = canvasGO.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        }

        [TearDown]
        public void TearDown()
        {
            EscapeRouter.ResetForTests();
            typeof(DaySummaryUI).GetProperty("Instance", BindingFlags.Static | BindingFlags.Public)?.SetValue(null, null);
            typeof(InventoryUI).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic)?.SetValue(null, null);
            if (inventoryGO != null) Object.DestroyImmediate(inventoryGO);
            if (summaryGO != null) Object.DestroyImmediate(summaryGO);
            if (canvasGO != null) Object.DestroyImmediate(canvasGO);
        }

        [Test]
        public void EscapeRouter_TryConsume_AllowsOnlyOneConsumerPerFrame()
        {
            bool first = EscapeRouter.TryConsume(EscapePriority.Panel, true);
            bool second = EscapeRouter.TryConsume(EscapePriority.Pause, true);
            bool third = EscapeRouter.TryConsume(EscapePriority.World, true);

            Assert.IsTrue(first, "El primer panel activo debe consumir Escape.");
            Assert.IsTrue(EscapeRouter.WasConsumedThisFrame, "EscapeRouter debe marcar el frame como consumido.");
            Assert.IsFalse(second, "No debe permitir abrir pausa en el mismo frame.");
            Assert.IsFalse(third, "No debe propagar Escape al mundo en el mismo frame.");
        }

        [Test]
        public void EscapeRouter_DialogOpen_BlocksLowerPrioritiesUntilDialogConsumes()
        {
            summaryGO = new GameObject("DaySummaryMock", typeof(RectTransform));
            summaryGO.transform.SetParent(canvasGO.transform, false);
            GameObject panelRoot = new GameObject("PanelRoot", typeof(RectTransform));
            panelRoot.transform.SetParent(summaryGO.transform, false);
            panelRoot.SetActive(true);

            DaySummaryUI summary = summaryGO.AddComponent<DaySummaryUI>();
            typeof(DaySummaryUI).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(summary, null);
            summary.EnsureUI();
            summary.Show();

            Assert.IsTrue(summary.IsVisible);
            Assert.IsTrue(EscapeRouter.HasHigherPriorityModalOpen(EscapePriority.Panel),
                "Un diálogo abierto debe bloquear paneles inferiores.");
            Assert.IsTrue(EscapeRouter.HasHigherPriorityModalOpen(EscapePriority.Phone),
                "Un diálogo abierto debe bloquear el teléfono subyacente.");

            bool panelAttempt = EscapeRouter.TryConsume(EscapePriority.Panel, true);
            Assert.IsFalse(panelAttempt, "Un panel inferior no debe consumir Escape si hay un diálogo encima.");
            Assert.IsFalse(EscapeRouter.WasConsumedThisFrame, "El intento rechazado no debe consumir el frame.");

            bool dialogAttempt = EscapeRouter.TryConsume(EscapePriority.Dialog, true);
            Assert.IsTrue(dialogAttempt, "El diálogo superior debe poder consumir Escape.");
        }

        [Test]
        public void EscapeRouter_InventoryOpen_BlocksPauseAndWorldPriorities()
        {
            inventoryGO = new GameObject("InventoryMock", typeof(RectTransform));
            inventoryGO.transform.SetParent(canvasGO.transform, false);
            GameObject panelRoot = new GameObject("PanelRoot", typeof(RectTransform));
            panelRoot.transform.SetParent(inventoryGO.transform, false);

            InventoryUI inventory = inventoryGO.AddComponent<InventoryUI>();
            typeof(InventoryUI).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(inventory, null);
            inventory.panelRoot = panelRoot;
            inventory.Open();

            Assert.IsTrue(inventory.IsOpen());
            Assert.IsTrue(EscapeRouter.HasHigherPriorityModalOpen(EscapePriority.Pause),
                "Con inventario abierto, la pausa no debe activarse.");
            Assert.IsTrue(EscapeRouter.HasHigherPriorityModalOpen(EscapePriority.World),
                "Con inventario abierto, el mundo no debe cancelar tareas.");

            Assert.IsFalse(EscapeRouter.TryConsume(EscapePriority.Pause, true));
            Assert.IsTrue(EscapeRouter.TryConsume(EscapePriority.Panel, true));
        }

        [Test]
        public void DaySummary_HandleEscapePressed_MarksFrameConsumed()
        {
            summaryGO = new GameObject("DaySummaryEscape", typeof(RectTransform));
            summaryGO.transform.SetParent(canvasGO.transform, false);
            GameObject panelRoot = new GameObject("PanelRoot", typeof(RectTransform));
            panelRoot.transform.SetParent(summaryGO.transform, false);

            DaySummaryUI summary = summaryGO.AddComponent<DaySummaryUI>();
            typeof(DaySummaryUI).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(summary, null);
            summary.EnsureUI();
            summary.Show();
            Assert.IsTrue(summary.IsVisible);

            summary.HandleEscapePressed();

            Assert.IsFalse(summary.IsVisible);
            Assert.IsTrue(EscapeRouter.WasConsumedThisFrame,
                "Cerrar DaySummaryUI con Escape debe marcar el frame consumido.");
            Assert.IsFalse(EscapeRouter.TryConsume(EscapePriority.Pause, true),
                "Pause no debe abrirse en el mismo frame tras cerrar DaySummaryUI.");
        }

        [Test]
        public void PhoneUIController_NavigateBack_ReturnsToHomeBeforeClosing()
        {
            string phonePath = Path.Combine(
                Application.dataPath, "_Projet", "Scripts", "UI", "PhoneUIController.cs");
            Assert.IsTrue(File.Exists(phonePath));
            string src = File.ReadAllText(phonePath);

            StringAssert.Contains("EscapeRouter.TryConsume(EscapePriority.Phone)", src);
            StringAssert.Contains("else if (currentView != View.Inicio) ShowHome();", src);
            StringAssert.Contains("else TogglePhone();", src);
        }
    }
}
#endif
