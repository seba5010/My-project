#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Cobertura del fix de la grilla de selección de ayudante (L4-12 / AGY):
    /// con ~40 personajes el contenedor debe quedar dentro de un ScrollRect vertical
    /// con RectMask2D para no desbordar la UI (R27, R28/R32 móvil).
    /// </summary>
    [TestFixture]
    [Category("VDC_L4_12_HELPER_GRID_SCROLL")]
    public sealed class HelperIntroDialogGridScrollTests
    {
        private readonly List<UnityEngine.Object> createdObjects = new List<UnityEngine.Object>();

        [TearDown]
        public void TearDown()
        {
            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                UnityEngine.Object obj = createdObjects[i];
                if (obj == null) continue;
                if (obj is GameObject go)
                {
                    UnityEngine.Object.DestroyImmediate(go);
                }
                else
                {
                    UnityEngine.Object.DestroyImmediate(obj);
                }
            }
            createdObjects.Clear();
        }

        [Test]
        public void PopulateGrid_With40FakeCharacters_WrapsContainerInScrollRectWithRectMask2D()
        {
            LogAssert.ignoreFailingMessages = true;
            try
            {
                GameObject dialogRoot = Track(new GameObject("HelperIntroDialog_TestRoot", typeof(RectTransform)));
                HelperIntroDialogUI dialog = dialogRoot.AddComponent<HelperIntroDialogUI>();
                InvokeInstanceMethod(dialog, "Awake");

                GameObject selectionPanel = Track(new GameObject("SelectionPanel", typeof(RectTransform)));
                selectionPanel.transform.SetParent(dialogRoot.transform, false);
                selectionPanel.SetActive(true);

                GameObject gridContainer = Track(new GameObject("GridContainer", typeof(RectTransform)));
                RectTransform gridRT = gridContainer.GetComponent<RectTransform>();
                gridRT.SetParent(selectionPanel.transform, false);
                gridRT.anchorMin = new Vector2(0.5f, 0.5f);
                gridRT.anchorMax = new Vector2(0.5f, 0.5f);
                gridRT.sizeDelta = new Vector2(380f, 260f);
                gridRT.anchoredPosition = Vector2.zero;

                SetPrivateField(dialog, "modalRoot", dialogRoot);
                SetPrivateField(dialog, "selectionPanel", selectionPanel);
                SetPrivateField(dialog, "characterGridContainer", gridRT);
                SetPrivateField(dialog, "characterCardPrefab", null);

                List<CharacterSO> fakeFriends = new List<CharacterSO>(40);
                for (int i = 0; i < 40; i++)
                {
                    CharacterSO character = Track(ScriptableObject.CreateInstance<CharacterSO>());
                    character.characterID = $"fake_friend_{i:D2}";
                    character.displayName = $"Amigo {i:D2}";
                    character.selectableAsHelper = true;
                    fakeFriends.Add(character);
                }

                SetPrivateField(dialog, "availableFriends", fakeFriends);

                InvokeInstanceMethod(dialog, "EnsureScrollableGrid");
                InvokeInstanceMethod(dialog, "PopulateGrid");

                // El contenedor original se conserva como content (compatibilidad con referencias)
                // y queda envuelto por un viewport con ScrollRect + RectMask2D.
                ScrollRect scrollRect = gridRT.GetComponentInParent<ScrollRect>();
                Assert.IsNotNull(scrollRect, "La grilla de ayudantes debe quedar bajo un ScrollRect.");
                Assert.IsTrue(scrollRect.vertical, "El ScrollRect debe permitir desplazamiento vertical.");
                Assert.IsFalse(scrollRect.horizontal, "El ScrollRect no debe desplazarse horizontalmente.");

                RectTransform viewport = scrollRect.viewport != null ? scrollRect.viewport : scrollRect.GetComponent<RectTransform>();
                Assert.IsNotNull(viewport, "El ScrollRect debe tener viewport.");
                Assert.IsNotNull(viewport.GetComponent<RectMask2D>(), "El viewport debe tener RectMask2D (R27).");
                Assert.AreSame(gridRT, scrollRect.content, "El contenedor original debe ser el content del ScrollRect.");

                GridLayoutGroup layout = gridRT.GetComponent<GridLayoutGroup>();
                Assert.IsNotNull(layout, "El content debe tener GridLayoutGroup para mantener la grilla.");
                ContentSizeFitter fitter = gridRT.GetComponent<ContentSizeFitter>();
                Assert.IsNotNull(fitter, "El content debe tener ContentSizeFitter para crecer con 40 tarjetas.");
                Assert.AreEqual(ContentSizeFitter.FitMode.PreferredSize, fitter.verticalFit,
                    "El content debe ajustar su alto vertical al número de tarjetas.");

                // Las 40 tarjetas deben poblarse dentro del content scrollable.
                int cardCount = 0;
                for (int i = 0; i < gridRT.childCount; i++)
                {
                    if (gridRT.GetChild(i).GetComponent<CharacterCardUI>() != null)
                    {
                        cardCount++;
                    }
                }
                Assert.AreEqual(40, cardCount, "Deben instanciarse las 40 tarjetas falsas dentro del content scrollable.");
            }
            finally
            {
                LogAssert.ignoreFailingMessages = false;
            }
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            Assert.IsNotNull(target, $"Target nulo al asignar '{fieldName}'.");
            Type type = target.GetType();
            FieldInfo field = null;
            while (type != null && field == null)
            {
                field = type.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                type = type.BaseType;
            }
            Assert.IsNotNull(field, $"No se encontró el campo '{fieldName}' en {target.GetType().Name}.");
            field.SetValue(target, value);
        }

        private static void InvokeInstanceMethod(object target, string methodName)
        {
            Assert.IsNotNull(target, $"Target nulo al invocar '{methodName}'.");
            Type type = target.GetType();
            MethodInfo method = null;
            while (type != null && method == null)
            {
                method = type.GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                type = type.BaseType;
            }
            Assert.IsNotNull(method, $"No se encontró el método '{methodName}' en {target.GetType().Name}.");
            method.Invoke(target, null);
        }

        private T Track<T>(T obj) where T : UnityEngine.Object
        {
            if (obj != null) createdObjects.Add(obj);
            return obj;
        }
    }
}
#endif
