#if UNITY_EDITOR
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Verifica la resolución del puntero del tutorial hacia el teléfono en el paso 0
    /// cuando el huerto está bloqueado (caso de lanzamiento).
    /// </summary>
    [Category("VDC_L2_TUTORIAL_TO_STORY")]
    public class TutorialTargetIndicatorEditModeTests
    {
        [Test]
        public void FindPhoneShopTileFromTab_WhenTileExistsAndActive_ReturnsTileTransform()
        {
            GameObject canvasObject = new GameObject("Canvas_Test", typeof(RectTransform), typeof(Canvas));
            GameObject tabObject = new GameObject("PhoneTab", typeof(RectTransform));
            GameObject tileObject = new GameObject("Tile_Tienda", typeof(RectTransform), typeof(Image), typeof(Button));
            try
            {
                RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
                tabObject.transform.SetParent(canvasRect, false);
                RectTransform tabRect = tabObject.GetComponent<RectTransform>();
                tileObject.transform.SetParent(canvasRect, false);

                Transform found = TutorialTargetIndicator.FindPhoneShopTileFromTab(tabRect);

                Assert.AreSame(tileObject.transform, found, "Debe encontrar el tile de Tienda activo en el canvas del teléfono.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tileObject);
                UnityEngine.Object.DestroyImmediate(tabObject);
                UnityEngine.Object.DestroyImmediate(canvasObject);
            }
        }

        [Test]
        public void FindPhoneShopTileFromTab_WhenMissingOrInactive_ReturnsNull()
        {
            GameObject canvasObject = new GameObject("Canvas_Test", typeof(RectTransform), typeof(Canvas));
            GameObject tabObject = new GameObject("PhoneTab", typeof(RectTransform));
            GameObject inactiveTileObject = new GameObject("Tile_Tienda", typeof(RectTransform), typeof(Image), typeof(Button));
            try
            {
                RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
                tabObject.transform.SetParent(canvasRect, false);
                RectTransform tabRect = tabObject.GetComponent<RectTransform>();
                inactiveTileObject.transform.SetParent(canvasRect, false);
                inactiveTileObject.SetActive(false);

                Transform foundInactive = TutorialTargetIndicator.FindPhoneShopTileFromTab(tabRect);
                Transform foundNull = TutorialTargetIndicator.FindPhoneShopTileFromTab(null);

                Assert.IsNull(foundInactive, "No debe apuntar a un tile de Tienda inactivo.");
                Assert.IsNull(foundNull, "Debe ser null-safe cuando no existe pestaña de teléfono.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(inactiveTileObject);
                UnityEngine.Object.DestroyImmediate(tabObject);
                UnityEngine.Object.DestroyImmediate(canvasObject);
            }
        }
    }
}
#endif
