#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Save;

namespace VillaDelChef.EditorTests
{
    public class KitchenSaveRepairToolEditModeTests
    {
        private string root;
        private string savePath;

        [SetUp]
        public void SetUp()
        {
            root = Path.Combine(Path.GetTempPath(), "vdc_kitchen_repair_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            savePath = Path.Combine(root, "villadelchef_save.json");
        }

        [TearDown]
        public void TearDown()
        {
            try { if (Directory.Exists(root)) Directory.Delete(root, true); } catch { }
        }

        [Test]
        public void DiagnoseAndRepair_RemovesOnlyInvalidFurnitureAndMountedDependents_AndCreatesBackup()
        {
            var data = new SaveData
            {
                placedFurniture = new List<PlacedFurnitureData>
                {
                    new PlacedFurnitureData { furnitureID = "kitchen_worktop", instanceID = "host", gridX = 13, gridY = 4 },
                    new PlacedFurnitureData
                    {
                        furnitureID = "station_batidora", instanceID = "mixer", gridX = 13, gridY = 4,
                        surfaceHostID = "host", surfaceSlot = 0
                    },
                    new PlacedFurnitureData { furnitureID = "missing_qa_furniture", instanceID = "bad", gridX = 4, gridY = 4 },
                    new PlacedFurnitureData
                    {
                        furnitureID = "station_juguera", instanceID = "orphan", gridX = 4, gridY = 4,
                        surfaceHostID = "bad", surfaceSlot = 0
                    }
                }
            };
            File.WriteAllText(savePath, JsonUtility.ToJson(data, true));

            var invalid = VillaDelChef.EditorTools.KitchenSaveRepairTool.FindInvalidEntries(data);
            Assert.AreEqual(2, invalid.Count, "Debe diagnosticar el mueble inexistente y su aparato montado.");
            Assert.IsTrue(invalid.Any(x => x.Contains("missing_qa_furniture")));
            Assert.IsTrue(invalid.Any(x => x.Contains("station_juguera")));

            bool changed;
            string report;
            bool ok = VillaDelChef.EditorTools.KitchenSaveRepairTool.TryRepair(savePath, true, out changed, out report);

            Assert.IsTrue(ok, report);
            Assert.IsTrue(changed);
            Assert.IsTrue(Directory.GetFiles(root, "*.repair-*.bak").Length == 1, "La reparación debe crear un backup.");

            var repaired = JsonUtility.FromJson<SaveData>(File.ReadAllText(savePath));
            Assert.AreEqual(2, repaired.placedFurniture.Count);
            Assert.IsTrue(repaired.placedFurniture.Any(e => e.instanceID == "host"));
            Assert.IsTrue(repaired.placedFurniture.Any(e => e.instanceID == "mixer"));
            Assert.IsFalse(repaired.placedFurniture.Any(e => e.instanceID == "bad" || e.instanceID == "orphan"));

            var backup = JsonUtility.FromJson<SaveData>(
                File.ReadAllText(Directory.GetFiles(root, "*.repair-*.bak")[0]));
            Assert.AreEqual(4, backup.placedFurniture.Count, "El backup debe conservar el snapshot original completo.");
        }

        [Test]
        public void Repair_WithNoInvalidEntries_IsANoOp()
        {
            var data = new SaveData
            {
                placedFurniture = new List<PlacedFurnitureData>
                {
                    new PlacedFurnitureData { furnitureID = "kitchen_worktop", instanceID = "host", gridX = 13, gridY = 4 }
                }
            };
            File.WriteAllText(savePath, JsonUtility.ToJson(data, true));
            string original = File.ReadAllText(savePath);

            bool changed;
            string report;
            bool ok = VillaDelChef.EditorTools.KitchenSaveRepairTool.TryRepair(savePath, true, out changed, out report);

            Assert.IsTrue(ok, report);
            Assert.IsFalse(changed);
            Assert.AreEqual(original, File.ReadAllText(savePath));
            Assert.AreEqual(0, Directory.GetFiles(root, "*.repair-*.bak").Length);
        }
    }
}
#endif
