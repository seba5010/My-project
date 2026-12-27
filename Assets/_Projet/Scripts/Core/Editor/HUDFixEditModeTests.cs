#if UNITY_EDITOR
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Cobertura EditMode de FIX_HUD (R28.4 legibilidad mínima y auditoría de hallazgos QA_HUD).
    /// Una prueba por corrección aplicada en código.
    /// </summary>
    [TestFixture]
    [Category("VDC_L4_12_FIX_HUD")]
    public class HUDFixEditModeTests
    {
        private static string ReadProjectFile(string relativePath)
        {
            string fullPath = Path.Combine(Application.dataPath, "..", relativePath).Replace('\\', '/');
            Assert.IsTrue(File.Exists(fullPath), $"No se encontró el archivo esperado: {relativePath}");
            return File.ReadAllText(fullPath);
        }

        [Test]
        public void InventoryUI_UsesMinimumReadableFontSizes_ForTabsAndStoredItemCards()
        {
            string src = ReadProjectFile("Assets/_Projet/Scripts/UI/InventoryUI.cs");

            // R28.4: tabs y tarjetas del inventario no deben usar tamaños base < 14 pt.
            StringAssert.DoesNotContain("ApplyCozyStyle(t, 13, textColor, true);", src,
                "Las pestañas del inventario deben usar >= 14 pt.");
            StringAssert.DoesNotContain("ApplyCozyStyle(nameText, 11, Color.white, true);", src,
                "El nombre de objeto almacenado debe usar >= 14 pt.");
            StringAssert.DoesNotContain("ApplyCozyStyle(countText, 12, new Color(0.35f, 0.95f, 0.55f), true);", src,
                "El contador de almacén debe usar >= 14 pt.");
            StringAssert.DoesNotContain("ApplyCozyStyle(btnTxt, 11, new Color(0.12f, 0.08f, 0.02f), true);", src,
                "El botón COLOCAR del inventario debe usar >= 14 pt.");

            StringAssert.Contains("ApplyCozyStyle(t, 14, textColor, true);", src);
            StringAssert.Contains("ApplyCozyStyle(nameText, 14, Color.white, true);", src);
            StringAssert.Contains("ApplyCozyStyle(countText, 14, new Color(0.35f, 0.95f, 0.55f), true);", src);
            StringAssert.Contains("ApplyCozyStyle(btnTxt, 14, new Color(0.12f, 0.08f, 0.02f), true);", src);
        }

        [Test]
        public void BuildUI_UsesMinimumReadableFontSizes_ForTabsAndContextActions()
        {
            string src = ReadProjectFile("Assets/_Projet/Scripts/UI/BuildUI.cs");

            // R28.4: tabs/contexto del modo construcción no deben quedar bajo 14 pt.
            StringAssert.DoesNotContain("ApplyCozyStyle(t, 13, tabTextColor, true);", src,
                "Las pestañas de construcción deben usar >= 14 pt.");
            StringAssert.DoesNotContain("ApplyCozyStyle(txt, 13, Color.white, true);", src,
                "El botón fallback ALMACÉN debe usar >= 14 pt.");
            StringAssert.DoesNotContain("ApplyCozyStyle(emTxt, 13, new Color(0.95f, 0.90f, 0.80f), true);", src,
                "El mensaje de almacén vacío debe usar >= 14 pt.");
            StringAssert.DoesNotContain("ApplyCozyStyle(t, 13, Color.white, true);", src,
                "Los botones contextuales de construcción deben usar >= 14 pt.");

            StringAssert.Contains("ApplyCozyStyle(t, 14, tabTextColor, true);", src);
            StringAssert.Contains("ApplyCozyStyle(txt, 14, Color.white, true);", src);
            StringAssert.Contains("ApplyCozyStyle(emTxt, 14, new Color(0.95f, 0.90f, 0.80f), true);", src);
            StringAssert.Contains("ApplyCozyStyle(t, 14, Color.white, true);", src);
        }

        [Test]
        public void OrderBoardUI_UsesMinimumReadableFontSizes_ForStateAndReasonLabels()
        {
            string src = ReadProjectFile("Assets/_Projet/Scripts/UI/OrderBoardUI.cs");

            // R28.4: textos de comandas/estado deben ser legibles en móvil.
            StringAssert.DoesNotContain("ApplyCozyStyle(btnText, 13, textColorNormal, true);", src,
                "El texto del botón de comanda debe usar >= 14 pt.");
            StringAssert.DoesNotContain("ApplyCozyStyle(workerStateText, 13, textColorNormal, false);", src,
                "El estado del trabajador en comanda debe usar >= 14 pt.");
            StringAssert.DoesNotContain("ApplyCozyStyle(blockReasonText, 12, reasonColor, false);", src,
                "La razón de bloqueo de comanda debe usar >= 14 pt.");

            StringAssert.Contains("ApplyCozyStyle(btnText, 14, textColorNormal, true);", src);
            StringAssert.Contains("ApplyCozyStyle(workerStateText, 14, textColorNormal, false);", src);
            StringAssert.Contains("ApplyCozyStyle(blockReasonText, 14, reasonColor, false);", src);
        }

        [Test]
        public void OrderCardUI_UsesMinimumReadableFontSizes_ForCardLabels()
        {
            string src = ReadProjectFile("Assets/_Projet/Scripts/UI/OrderCardUI.cs");

            // R28.4: etiquetas de tarjetas de orden no deben quedar por debajo de 14 pt.
            StringAssert.DoesNotContain("ApplyCozyStyle(btnText, 13, textColorNormal, true);", src,
                "El botón de tarjeta de orden debe usar >= 14 pt.");
            StringAssert.DoesNotContain("ApplyCozyStyle(stateText, 13, textColorNormal, true);", src,
                "El estado de tarjeta de orden debe usar >= 14 pt.");
            StringAssert.DoesNotContain("ApplyCozyStyle(priorityText, 11, new Color(0.4f, 0.3f, 0.2f, 1f), false);", src,
                "La prioridad de tarjeta debe usar >= 14 pt.");

            StringAssert.Contains("ApplyCozyStyle(btnText, 14, textColorNormal, true);", src);
            StringAssert.Contains("ApplyCozyStyle(stateText, 14, textColorNormal, true);", src);
            StringAssert.Contains("ApplyCozyStyle(priorityText, 14, new Color(0.4f, 0.3f, 0.2f, 1f), false);", src);
        }

        [Test]
        public void OrderBoardInitializer_UsesMinimumReadableFontSizes_ForGeneratedOrderCards()
        {
            string src = ReadProjectFile("Assets/_Projet/Scripts/UI/OrderBoardInitializer.cs");

            // R28.4: tarjetas generadas por inicializador deben respetar mínimo legible.
            StringAssert.DoesNotContain("ApplyCozyStyle(recipeText, 13, UIDesignTheme.ColorTextDark, true);", src,
                "El nombre de receta generado debe usar >= 14 pt.");
            StringAssert.DoesNotContain("ApplyCozyStyle(stateText, 13, UIDesignTheme.ColorTextDark, true);", src,
                "El estado generado debe usar >= 14 pt.");
            StringAssert.DoesNotContain("ApplyCozyStyle(priorityText, 11, new Color(0.4f, 0.3f, 0.2f, 1f), false);", src,
                "La prioridad generada debe usar >= 14 pt.");
            StringAssert.DoesNotContain("ApplyCozyStyle(btnText, 13, UIDesignTheme.ColorTextDark, true);", src,
                "El botón generado debe usar >= 14 pt.");

            StringAssert.Contains("ApplyCozyStyle(recipeText, 14, UIDesignTheme.ColorTextDark, true);", src);
            StringAssert.Contains("ApplyCozyStyle(stateText, 14, UIDesignTheme.ColorTextDark, true);", src);
            StringAssert.Contains("ApplyCozyStyle(priorityText, 14, new Color(0.4f, 0.3f, 0.2f, 1f), false);", src);
            StringAssert.Contains("ApplyCozyStyle(btnText, 14, UIDesignTheme.ColorTextDark, true);", src);
        }

        [Test]
        public void CookStationUI_ShadeRaycast_RemainsForbiddenToTouch_DocumentedOnly()
        {
            // Hallazgo QA_HUD confirmado en código: CookStationUI.Vista.cs (BuildReferenceView)
            // arma el fondo oscuro RestaurantDim con shade.raycastTarget = true y un Button que cierra al tocar fuera.
            string src = ReadProjectFile("Assets/_Projet/Scripts/UI/CookStationUI.Vista.cs");
            StringAssert.Contains("shade.raycastTarget = true;", src,
                "El fondo oscuro RestaurantDim debe recibir el toque y no dejarlo pasar.");
            StringAssert.Contains("shadeBtn.onClick.AddListener(Close);", src,
                "El fondo oscuro RestaurantDim debe cerrar la vista al tocar fuera.");
        }
    }
}
#endif
