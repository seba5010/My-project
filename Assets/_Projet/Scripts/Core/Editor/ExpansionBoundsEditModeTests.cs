#if UNITY_EDITOR
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Building;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// FIX_TERRAZA: los <c>ExpansionSO.gridBounds</c> de las expansiones con habitación interior
    /// (Huerto, Terraza, Taller y Mercado) deben ser rectángulos válidos dentro de la grilla 32x24
    /// y no solaparse entre sí, con la cocina canónica 16x6 (x 8..23, y 1..6) ni con el comedor.
    /// Los valores se derivan de la huella real de cada <c>RestaurantExpansionRoom</c> en
    /// 02_Restaurant.unity convertida a coordenadas de grilla (origen -16,-12; celda 1).
    /// </summary>
    [Category("VDC_EXPANSIONES")]
    public sealed class ExpansionBoundsEditModeTests
    {
        private static readonly string[] RoomExpansionIDs =
        {
            "exp_crops", "exp_terrace", "exp_crafting", "exp_market"
        };

        private readonly List<Object> createdObjects = new List<Object>();
        private GridManager grid;

        [SetUp]
        public void SetUp()
        {
            grid = Track(new GameObject("ExpansionBounds_Grid")).AddComponent<GridManager>();
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null) Object.DestroyImmediate(createdObjects[i]);
            }
            createdObjects.Clear();
            grid = null;
        }

        [Test]
        public void ExpansionGridBounds_AreInsideGridAndDoNotOverlapRooms()
        {
            var names = new List<string>();
            var rects = new List<RectInt>();

            foreach (string id in RoomExpansionIDs)
            {
                ExpansionSO exp = Resources.Load<ExpansionSO>("Expansions/" + id);
                Assert.IsNotNull(exp, $"No se encontró Resources/Expansions/{id}.asset.");

                RectInt bounds = exp.gridBounds;
                Assert.Greater(bounds.width, 0, $"{id}: gridBounds debe tener ancho positivo.");
                Assert.Greater(bounds.height, 0, $"{id}: gridBounds debe tener alto positivo.");
                Assert.GreaterOrEqual(bounds.xMin, 0, $"{id}: gridBounds no puede salir por el oeste de la grilla.");
                Assert.GreaterOrEqual(bounds.yMin, 0, $"{id}: gridBounds no puede salir por el sur de la grilla.");
                Assert.LessOrEqual(bounds.xMax, grid.gridWidth, $"{id}: gridBounds no puede salir por el este de la grilla.");
                Assert.LessOrEqual(bounds.yMax, grid.gridHeight, $"{id}: gridBounds no puede salir por el norte de la grilla.");

                names.Add(id);
                rects.Add(bounds);
            }

            // Las expansiones no deben pisarse entre sí (los bordes compartidos no cuentan).
            for (int i = 0; i < rects.Count; i++)
            {
                for (int j = i + 1; j < rects.Count; j++)
                {
                    Assert.IsFalse(rects[i].Overlaps(rects[j]),
                        $"{names[i]} {rects[i]} se solapa con {names[j]} {rects[j]}.");
                }
            }

            // Ni invadir la cocina canónica (R15: 16x6 en 8,1) ni el comedor.
            RectInt kitchen = grid.kitchenBounds;
            RectInt dining = grid.diningBounds;
            for (int i = 0; i < rects.Count; i++)
            {
                Assert.IsFalse(rects[i].Overlaps(kitchen),
                    $"{names[i]} {rects[i]} invade la cocina {kitchen}.");
                Assert.IsFalse(rects[i].Overlaps(dining),
                    $"{names[i]} {rects[i]} invade el comedor {dining}.");
            }
        }

        private T Track<T>(T created) where T : Object
        {
            createdObjects.Add(created);
            return created;
        }
    }
}
#endif
