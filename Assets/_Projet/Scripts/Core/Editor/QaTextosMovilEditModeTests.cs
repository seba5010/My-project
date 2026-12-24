#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// QA_TEXTOS_MOVIL: Verifica que MicrowaveUI y PreservationUI no usan textos menores a 14 pt
    /// y que los nombres largos usan BestFit con mínimo 14 (R28.4).
    /// </summary>
    [Category("VDC_QA_TEXTOS_MOVIL")]
    public class QaTextosMovilEditModeTests
    {
        private readonly List<UnityEngine.Object> createdObjects = new List<UnityEngine.Object>();

        [SetUp]
        public void SetUp()
        {
            ResetUiCanvasHelperCache();
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(createdObjects[i]);
                }
            }
            createdObjects.Clear();
            ResetUiCanvasHelperCache();
        }

        private void Track(UnityEngine.Object obj)
        {
            if (obj != null) createdObjects.Add(obj);
        }

        private static void ResetUiCanvasHelperCache()
        {
            FieldInfo modalCanvasField = typeof(UICanvasHelper).GetField("_modalOverlayCanvas", BindingFlags.Static | BindingFlags.NonPublic);
            if (modalCanvasField != null)
            {
                Canvas cached = modalCanvasField.GetValue(null) as Canvas;
                if (cached != null)
                {
                    UnityEngine.Object.DestroyImmediate(cached.gameObject);
                }
                modalCanvasField.SetValue(null, null);
            }
        }

        private static void InvokePrivate(object target, string methodName, params object[] args)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, $"No se encontró el método privado {methodName} en {target.GetType().Name}.");
            method.Invoke(target, args);
        }

        private static T GetPrivateField<T>(object target, string fieldName) where T : class
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"No se encontró el campo privado {fieldName} en {target.GetType().Name}.");
            return field.GetValue(target) as T;
        }

        private static void AssertTextsMeetMinimum(GameObject root, string context)
        {
            Assert.IsNotNull(root, $"{context}: root nulo.");
            Text[] texts = root.GetComponentsInChildren<Text>(true);
            Assert.Greater(texts.Length, 0, $"{context}: no se encontraron Text para validar.");

            for (int i = 0; i < texts.Length; i++)
            {
                Text t = texts[i];
                Assert.GreaterOrEqual(t.fontSize, 14,
                    $"{context}: '{t.name}' tiene fontSize {t.fontSize} (< 14). Texto='{t.text}'");

                if (t.resizeTextForBestFit)
                {
                    Assert.GreaterOrEqual(t.resizeTextMinSize, 14,
                        $"{context}: '{t.name}' usa BestFit con minSize {t.resizeTextMinSize} (< 14). Texto='{t.text}'");
                }
            }
        }

        [Test]
        public void MicrowaveUI_AllTexts_Minimum14Pt_AndRecipeNamesUseBestFitMin14()
        {
            GameObject go = new GameObject("MicrowaveUI_Test", typeof(RectTransform), typeof(MicrowaveUI));
            Track(go);
            MicrowaveUI ui = go.GetComponent<MicrowaveUI>();

            InvokePrivate(ui, "EnsureUIHierarchy");

            GameObject panelRoot = GetPrivateField<GameObject>(ui, "panelRoot");
            Assert.IsNotNull(panelRoot, "MicrowaveUI debe construir panelRoot.");
            Track(panelRoot);

            // Simula tarjetas reales (nombres largos) y mensaje vacío.
            InvokePrivate(ui, "CreateActionCard",
                null,
                "Cazuela de Vacuno con Choclo y Papas Doradas XL",
                "En inventario: 3 un. congeladas.\nDescongelar para usar en recetas calientes de inmediato.",
                "⚡ Descongelar Rápido (1s)",
                new Color(0.15f, 0.75f, 0.95f),
                (Action)(() => { }));
            InvokePrivate(ui, "CreateEmptyMessage", "No tienes platillos guardados en frío.");

            AssertTextsMeetMinimum(panelRoot, "MicrowaveUI");

            // El título de receta debe usar BestFit con mínimo 14.
            Text[] texts = panelRoot.GetComponentsInChildren<Text>(true);
            bool foundRecipeTitle = false;
            for (int i = 0; i < texts.Length; i++)
            {
                if (texts[i].name == "Title" && texts[i].text.Contains("Cazuela de Vacuno"))
                {
                    foundRecipeTitle = true;
                    Assert.IsTrue(texts[i].resizeTextForBestFit, "MicrowaveUI: el título de receta debe usar BestFit.");
                    Assert.GreaterOrEqual(texts[i].resizeTextMinSize, 14, "MicrowaveUI: BestFit de receta debe tener min 14.");
                }
            }
            Assert.IsTrue(foundRecipeTitle, "MicrowaveUI: no se encontró el título de receta simulado.");
        }

        [Test]
        public void PreservationUI_AllTexts_Minimum14Pt_AndRecipeNamesUseBestFitMin14()
        {
            GameObject go = new GameObject("PreservationUI_Test", typeof(RectTransform), typeof(PreservationUI));
            Track(go);
            PreservationUI ui = go.GetComponent<PreservationUI>();

            InvokePrivate(ui, "EnsureUIHierarchy");

            GameObject panelRoot = GetPrivateField<GameObject>(ui, "panelRoot");
            Assert.IsNotNull(panelRoot, "PreservationUI debe construir panelRoot.");
            Track(panelRoot);

            InvokePrivate(ui, "CreateActionCard",
                null,
                "Porotos Granados con Mazamorra y Albahaca Fresca",
                "Fresco a temp. ambiente: 2 un.\nRequiere conservación para mantener calidad.",
                "❄️ Congelar (100% Preservación)",
                new Color(0.1f, 0.65f, 0.85f),
                (Action)(() => { }));
            InvokePrivate(ui, "CreateEmptyMessage", "No tienes alimentos perecederos.");

            AssertTextsMeetMinimum(panelRoot, "PreservationUI");

            Text[] texts = panelRoot.GetComponentsInChildren<Text>(true);
            bool foundRecipeTitle = false;
            for (int i = 0; i < texts.Length; i++)
            {
                if (texts[i].name == "Title" && texts[i].text.Contains("Porotos Granados"))
                {
                    foundRecipeTitle = true;
                    Assert.IsTrue(texts[i].resizeTextForBestFit, "PreservationUI: el título de receta debe usar BestFit.");
                    Assert.GreaterOrEqual(texts[i].resizeTextMinSize, 14, "PreservationUI: BestFit de receta debe tener min 14.");
                }
            }
            Assert.IsTrue(foundRecipeTitle, "PreservationUI: no se encontró el título de receta simulado.");
        }
    }
}
#endif
