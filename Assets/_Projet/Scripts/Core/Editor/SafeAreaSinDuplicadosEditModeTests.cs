#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// L4-12 FIX_SAFEAREA_PAUSA:
    /// PauseMenuUI.BuildUI debe ser idempotente y no duplicar SafeAreaFitter
    /// si se ejecuta dos veces.
    /// </summary>
    [TestFixture]
    [Category("VDC_L4_12_SAFEAREA")]
    public class SafeAreaSinDuplicadosEditModeTests
    {
        private readonly List<GameObject> spawned = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            SetStaticField(typeof(PauseMenuUI), "instance", null);

            for (int i = 0; i < spawned.Count; i++)
            {
                if (spawned[i] != null) Object.DestroyImmediate(spawned[i]);
            }
            spawned.Clear();
        }

        [Test]
        public void PauseMenuUI_BuildUI_Twice_LeavesSingleSafeAreaFitter()
        {
            GameObject host = Track(new GameObject("PauseMenuUI_TestHost"));
            var ui = host.AddComponent<PauseMenuUI>();

            InvokePrivateMethod(ui, "BuildUI");
            InvokePrivateMethod(ui, "BuildUI");

            SafeAreaFitter[] fitters = ui.GetComponentsInChildren<SafeAreaFitter>(true);
            Assert.AreEqual(1, fitters.Length,
                "PauseMenuUI.BuildUI no debe duplicar SafeAreaFitter al ejecutarse dos veces.");

            Transform safeArea = ui.transform.Find("PauseCanvas/PauseSafeArea");
            Assert.IsNotNull(safeArea, "PauseMenuUI debe crear PauseCanvas/PauseSafeArea.");
            Assert.AreEqual(1, safeArea.GetComponents<SafeAreaFitter>().Length,
                "PauseSafeArea debe tener exactamente un SafeAreaFitter.");
        }

        private GameObject Track(GameObject go)
        {
            spawned.Add(go);
            return go;
        }

        private static object InvokePrivateMethod(object target, string methodName, params object[] args)
        {
            MethodInfo method = target.GetType().GetMethod(methodName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(method, $"Método '{methodName}' no encontrado en {target.GetType().Name}.");
            return method.Invoke(target, args);
        }

        private static void SetStaticField(System.Type type, string fieldName, object value)
        {
            FieldInfo field = type.GetField(fieldName,
                BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (field != null)
            {
                field.SetValue(null, value);
                return;
            }

            PropertyInfo property = type.GetProperty(fieldName,
                BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (property != null && property.CanWrite)
            {
                property.SetValue(null, value);
            }
        }
    }
}
#endif
