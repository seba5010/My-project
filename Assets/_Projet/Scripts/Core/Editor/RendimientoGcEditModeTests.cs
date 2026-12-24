#if UNITY_EDITOR
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Building;
using VillaDelChef.Save;
using VillaDelChef.UI;
using VillaDelChef.Utilities;
using VillaDelChef.Workers;

namespace VillaDelChef.EditorTests
{
    [TestFixture]
    public sealed class RendimientoGcEditModeTests
    {
        private sealed class MockSaveManager : SaveManager
        {
            public override SaveData CurrentSave { get; set; } = new SaveData();
            public override SaveData SaveData => CurrentSave;
            public override void MarkDirty() { }
        }

        private static readonly FieldInfo SaveSlot = typeof(SaveManager).GetField("_instance",
            BindingFlags.Static | BindingFlags.NonPublic);
        private static readonly PropertyInfo GridSlot = typeof(GridManager).GetProperty("Instance");
        private object previousSave;
        private GridManager previousGrid;
        private GameObject root;
        private GridManager grid;

        [SetUp]
        public void SetUp()
        {
            previousSave = SaveSlot.GetValue(null);
            previousGrid = GridManager.Instance;
            root = new GameObject("GC test");
            root.SetActive(false);
            SaveSlot.SetValue(null, root.AddComponent<MockSaveManager>());
            grid = root.AddComponent<GridManager>();
            GridSlot.SetValue(null, grid);
            grid.InitializeGrid();
            for (int x = 10; x <= 14; x++)
                for (int y = 8; y <= 12; y++)
                    grid.GetCell(x, y).isWalkable = true;
        }

        [TearDown]
        public void TearDown()
        {
            GridSlot.SetValue(null, previousGrid);
            SaveSlot.SetValue(null, previousSave);
            Object.DestroyImmediate(root);
        }

        [Test]
        public void Path_PreservesTieOrderAndRespondsToChangedGrid()
        {
            var start = new Vector2Int(12, 10);
            var end = start + Vector2Int.one;
            var first = GridPathfinding.FindPath(start, end);
            grid.GetCell(12, 11).isWalkable = false;
            CollectionAssert.AreEqual(new[] { start + Vector2Int.right, end },
                GridPathfinding.FindPath(start, end));
            CollectionAssert.AreEqual(new[] { start + Vector2Int.up, end }, first);
            grid.GetCell(13, 10).isWalkable = false;
            grid.GetCell(11, 10).isWalkable = false;
            grid.GetCell(12, 9).isWalkable = false;
            Assert.IsNull(GridPathfinding.FindPath(start, end));
            Assert.IsEmpty(GridPathfinding.FindPath(start, start));
        }

        [Test]
        public void Neighbors_ReturnIndependentListsInCardinalOrder()
        {
            var p = new Vector2Int(12, 10);
            var first = GridPathfinding.GetAllWalkableNeighbors(p, grid);
            GridPathfinding.GetAllWalkableNeighbors(p, grid).Clear();
            CollectionAssert.AreEqual(new[] { p + Vector2Int.up, p + Vector2Int.right,
                p + Vector2Int.down, p + Vector2Int.left }, first);
        }

        private Text Label()
        {
            var label = new GameObject("Label", typeof(RectTransform));
            label.transform.SetParent(root.transform, false);
            return label.AddComponent<Text>();
        }

        [Test]
        public void WorkerCard_RefreshesContextAndPolicyEvenWhenStateIsUnchanged()
        {
            var worker = root.AddComponent<WorkerController>();
            var card = root.AddComponent<WorkerCardUI>();
            card.workerNameText = Label();
            card.blockReasonText = Label();
            var policy = ScriptableObject.CreateInstance<WorkerPolicySO>();
            try
            {
                worker.workerPolicy = policy;
                policy.policyName = "A";
                worker.currentBlockContext = "Mesa 1";
                card.Initialize(worker, null);
                card.RefreshDisplay();
                Assert.AreEqual("Ayudante [A]", card.workerNameText.text);
                Assert.AreEqual(worker.GetBlockReasonText(), card.blockReasonText.text);
                policy.policyName = "B";
                worker.currentBlockContext = "Mesa 2";
                card.RefreshDisplay();
                Assert.AreEqual("Ayudante [B]", card.workerNameText.text);
                Assert.AreEqual(worker.GetBlockReasonText(), card.blockReasonText.text);
            }
            finally { Object.DestroyImmediate(policy); }
        }
    }
}
#endif
