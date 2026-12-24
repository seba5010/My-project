#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace VillaDelChef.EditorTools
{
    [TestFixture]
    public class RendimientoUpdateEditModeTests
    {
        private static readonly string[] TargetScripts =
        {
            "Assets/_Projet/Scripts/Building/KitchenPartitionGridSync.cs",
            "Assets/_Projet/Scripts/Crafting/CraftingStation.cs",
            "Assets/_Projet/Scripts/Customers/CustomerController.cs",
            "Assets/_Projet/Scripts/Environment/DayNightVisualController.cs",
            "Assets/_Projet/Scripts/Input/CameraController2D.cs",
            "Assets/_Projet/Scripts/Input/TouchInputManager.cs",
            "Assets/_Projet/Scripts/UI/CookStationUI.cs",
            "Assets/_Projet/Scripts/UI/FrenzyUI.cs",
            "Assets/_Projet/Scripts/UI/PhoneUIController.cs",
            "Assets/_Projet/Scripts/UI/PrologueController.cs",
            "Assets/_Projet/Scripts/UI/RecipeMasteryUI.cs",
            "Assets/_Projet/Scripts/UI/TableOrderNotesUI.cs",
            "Assets/_Projet/Scripts/UI/TutorialTargetIndicator.cs",
            "Assets/_Projet/Scripts/Workers/WorkerController.cs"
        };

        private static readonly Regex MethodSignatureRegex = new Regex(
            @"(?:private|public|protected|internal)?\s*void\s+(Update|LateUpdate)\s*\(\s*\)\s*\{",
            RegexOptions.Compiled);

        private static readonly Regex UncachedLookupRegex = new Regex(
            @"\b(?:FindObjectsByType|FindFirstObjectByType|FindObjectOfType|GameObject\.Find|GetComponentsInChildren)\b",
            RegexOptions.Compiled);

        private static readonly Regex CacheOrIntervalGuardRegex = new Regex(
            @"\b(?:dirty|pendingScreenLayout|Time\.unscaledTime|Time\.time|_next\w+|next\w+|_cached\w+|cache\w*|Exhausted|LookupDone)\b",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        [Test]
        public void UpdateAndLateUpdate_DoNotPerformUncachedLookups()
        {
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            var violations = new List<string>();

            foreach (string relativePath in TargetScripts)
            {
                string fullPath = Path.Combine(projectRoot, relativePath);
                Assert.IsTrue(File.Exists(fullPath), $"No se encontro el script esperado: {relativePath}");

                string content = File.ReadAllText(fullPath);
                foreach (Match match in MethodSignatureRegex.Matches(content))
                {
                    string methodName = match.Groups[1].Value;
                    string body = ExtractMethodBody(content, match.Index + match.Length - 1);
                    if (string.IsNullOrEmpty(body)) continue;

                    Match lookupMatch = UncachedLookupRegex.Match(body);
                    if (lookupMatch.Success && !CacheOrIntervalGuardRegex.IsMatch(body))
                    {
                        violations.Add($"{relativePath} -> {methodName}() contiene '{lookupMatch.Value}' sin cache o intervalo.");
                    }
                }
            }

            Assert.IsEmpty(violations, string.Join("\n", violations));
        }

        [Test]
        public void UpdateHelpers_RetainCacheGuards()
        {
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));

            string customer = File.ReadAllText(Path.Combine(projectRoot, "Assets/_Projet/Scripts/Customers/CustomerController.cs"));
            Assert.IsTrue(customer.Contains("_characterRendererLookupExhausted"),
                "CustomerController.ResolveCharacterRenderer debe mantener cache/guarda _characterRendererLookupExhausted.");

            string touch = File.ReadAllText(Path.Combine(projectRoot, "Assets/_Projet/Scripts/Input/TouchInputManager.cs"));
            Assert.IsTrue(touch.Contains("_cachedGhostPreview") && touch.Contains("_cachedGhostRenderers"),
                "TouchInputManager.IsTouchOverDraggedFurniture debe cachear los SpriteRenderer de ghostPreviewInstance.");

            string dayNight = File.ReadAllText(Path.Combine(projectRoot, "Assets/_Projet/Scripts/Environment/DayNightVisualController.cs"));
            Assert.IsTrue(dayNight.Contains("ambientOverlayLookupDone"),
                "DayNightVisualController.EnsureAmbientOverlay debe evitar GameObject.Find repetido con ambientOverlayLookupDone.");
        }

        private readonly List<UnityEngine.Object> _createdObjects = new List<UnityEngine.Object>();

        [TearDown]
        public void TearDown()
        {
            try
            {
                for (int i = _createdObjects.Count - 1; i >= 0; i--)
                {
                    if (_createdObjects[i] != null)
                        UnityEngine.Object.DestroyImmediate(_createdObjects[i]);
                }
            }
            finally
            {
                _createdObjects.Clear();
            }
        }

        [Test]
        public void UpdateAndLateUpdate_RetainUiAndSpriteGuards()
        {
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));

            string stationView = File.ReadAllText(Path.Combine(projectRoot, "Assets/_Projet/Scripts/UI/KitchenStationView.cs"));
            Assert.IsTrue(stationView.Contains("SetTextIfChanged"),
                "KitchenStationView.LateUpdate debe evitar reasignar caption.text y stateText.text sin cambios.");
            Assert.IsTrue(stationView.Contains("if (dishIcon.sprite != nextDishSprite)"),
                "KitchenStationView.LateUpdate debe evitar reasignar dishIcon.sprite sin cambios.");

            string furniturePres = File.ReadAllText(Path.Combine(projectRoot, "Assets/_Projet/Scripts/Building/KitchenFurniturePresentation.cs"));
            Assert.IsTrue(furniturePres.Contains("if (pot.sprite != next) pot.sprite = next;"),
                "KitchenFurniturePresentation.UpdatePot debe evitar reasignar pot.sprite cada frame cuando el fotograma no cambia.");
            Assert.IsFalse(furniturePres.Contains("GetComponentsInChildren<SpriteRenderer>().Length"),
                "KitchenFurniturePresentation.RefreshIfDirty no debe asignar arreglos GetComponentsInChildren<SpriteRenderer>() en LateUpdate.");

            string vendorUi = File.ReadAllText(Path.Combine(projectRoot, "Assets/_Projet/Scripts/UI/VendorUI.cs"));
            Assert.IsTrue(vendorUi.Contains("lastRestockDaysLeft") && vendorUi.Contains("lastRestockSeconds"),
                "VendorUI.Update debe cachear el contador de rotación/reabastecimiento antes de formatear texto.");
        }

        private static string ExtractMethodBody(string source, int openBraceIndex)
        {
            if (openBraceIndex < 0 || openBraceIndex >= source.Length || source[openBraceIndex] != '{')
                return string.Empty;

            int depth = 0;
            for (int i = openBraceIndex; i < source.Length; i++)
            {
                char c = source[i];
                if (c == '{') depth++;
                else if (c == '}')
                {
                    depth--;
                    if (depth == 0)
                    {
                        return source.Substring(openBraceIndex, i - openBraceIndex + 1);
                    }
                }
            }

            return string.Empty;
        }
    }
}
#endif
