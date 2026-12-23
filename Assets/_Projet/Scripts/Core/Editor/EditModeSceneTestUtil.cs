#if UNITY_EDITOR
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Utilidades compartidas por las suites EditMode que crean escenas aditivas vacias con
    /// <see cref="EditorSceneManager.NewScene(NewSceneSetup, NewSceneMode)"/>.
    ///
    /// Unity lanza "Cannot create a new scene additively with an untitled scene unsaved" si
    /// CUALQUIER escena cargada (no solo la activa) no tiene titulo y quedo modificada. En
    /// batchmode se reemplaza por una escena Single limpia; en el editor interactivo se guardan
    /// solo las escenas sin titulo modificadas en Temp antes de continuar.
    /// </summary>
    internal static class EditModeSceneTestUtil
    {
        private const string TempFolder = "Temp";

        public static void EnsureAdditiveSceneCreationAllowed(string tempFilePrefix = "VDC_UntitledSceneBeforeEditModeTests")
        {
            int sceneCount = SceneManager.sceneCount;
            for (int i = 0; i < sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (!scene.IsValid() || !scene.isLoaded) continue;
                if (!string.IsNullOrEmpty(scene.path)) continue;

                if (Application.isBatchMode)
                {
                    // En CI no hay trabajo humano que conservar: escena limpia y unica.
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                    return;
                }

                if (!scene.isDirty) continue;

                string path = $"{TempFolder}/{tempFilePrefix}_{i}.unity";
                if (!EditorSceneManager.SaveScene(scene, path))
                {
                    Assert.Ignore($"No se pudo guardar la escena sin titulo '{scene.name}' en '{path}'; se omite para no perder cambios.");
                }
            }
        }
    }
}
#endif
