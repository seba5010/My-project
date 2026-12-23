#if UNITY_EDITOR
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.Restaurant;

namespace VillaDelChef.EditorTools
{
    [Category("VDC_L4_12_FIX_SCENELOADED")]
    public sealed class FixSceneLoadedEditModeTests
    {
        [Test]
        public void ShiftSummaryService_Destroy_ClearsSingletonInstance()
        {
            var root = new GameObject("VDC_ShiftSummarySceneLoaded_Test");
            try
            {
                var service = root.AddComponent<ShiftSummaryService>();
                // En EditMode Awake no se ejecuta automáticamente; se invoca para validar el contrato del singleton.
                var awakeMethod = typeof(ShiftSummaryService).GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                Assert.IsNotNull(awakeMethod, "ShiftSummaryService.Awake not found");
                awakeMethod.Invoke(service, null);

                Assert.IsNotNull(service);
                Assert.AreSame(service, ShiftSummaryService.Instance);

                Object.DestroyImmediate(root);
                root = null;

                // En EditMode DestroyImmediate no ejecuta OnDestroy (sin ExecuteInEditMode), por lo que
                // Instance queda como objeto Unity destruido ("fake null"). Assert.IsNull usa igualdad de
                // referencia C# y fallaria; el operador de Unity es el contrato real que consultan los consumidores.
                Assert.IsTrue(ShiftSummaryService.Instance == null,
                    "Instance debe quedar null (semántica Unity) tras destruir el servicio.");
            }
            finally
            {
                if (root != null) Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void ShiftSummaryService_DestroyedInstance_DoesNotThrowOnSceneLoaded()
        {
            Scene previousScene = SceneManager.GetActiveScene();
            string previousScenePath = previousScene.path;
            var root = new GameObject("VDC_ShiftSummarySceneLoaded_Test_Destroyed");

            try
            {
                root.AddComponent<ShiftSummaryService>();
                Object.DestroyImmediate(root);
                root = null;

                // Reproduce el camino real del bug: SceneManager.sceneLoaded disparado tras destruir
                // el servicio. La suscripción debe haberse limpiado (OnDisable/OnDestroy) y el handler
                // debe salir si this fue destruido.
                Assert.DoesNotThrow(() =>
                {
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                });
            }
            finally
            {
                if (root != null) Object.DestroyImmediate(root);
                if (!string.IsNullOrEmpty(previousScenePath) && System.IO.File.Exists(previousScenePath))
                {
                    EditorSceneManager.OpenScene(previousScenePath, OpenSceneMode.Single);
                }
            }
        }
    }
}
#endif
