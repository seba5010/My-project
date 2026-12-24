using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    /// <summary>QA de la zona de lavado y residuos (2026-12-24): reglas puras de la papelera.</summary>
    public class FregaderoEditModeTests
    {
        [Test]
        public void WasteBin_OnlySpoiledItemsAreDiscardable()
        {
            Assert.IsTrue(WasteBinFunction.IsSpoiledItem(WasteBinFunction.SpoiledIngredientID, null));
            Assert.IsFalse(WasteBinFunction.IsSpoiledItem("ing_papa_lavada", null));
            Assert.IsFalse(WasteBinFunction.IsSpoiledItem(null, null));
            Assert.IsFalse(WasteBinFunction.IsSpoiledItem("   ", null));

            var fresh = ScriptableObject.CreateInstance<IngredientSO>();
            var rotten = ScriptableObject.CreateInstance<IngredientSO>();
            try
            {
                fresh.preservationState = PreservationState.Lavado;
                rotten.preservationState = PreservationState.Descompuesto;
                Assert.IsFalse(WasteBinFunction.IsSpoiledItem("ing_tomate_lavado", fresh));
                Assert.IsTrue(WasteBinFunction.IsSpoiledItem("ing_tomate_x", rotten));
            }
            finally
            {
                Object.DestroyImmediate(fresh);
                Object.DestroyImmediate(rotten);
            }
        }

        [Test]
        public void WasteBin_CountUnits_IgnoresNegativeAndNull()
        {
            Assert.AreEqual(0, WasteBinFunction.CountUnits(null));
            var list = new List<KeyValuePair<string, int>>
            {
                new KeyValuePair<string, int>("a", 3),
                new KeyValuePair<string, int>("b", -2),
                new KeyValuePair<string, int>("c", 1),
            };
            Assert.AreEqual(4, WasteBinFunction.CountUnits(list));
        }
    }
}
