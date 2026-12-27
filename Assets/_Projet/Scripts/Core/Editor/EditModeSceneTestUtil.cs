#if UNITY_EDITOR
using System.IO;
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
    /// CUALQUIER escena cargada (no solo la activa) no tiene titulo y quedo modificada (o sin ruta
    /// en batchmode). Se asegura la carpeta temporal y se guarda la escena sin titulo en Temp antes
    /// de crear la escena aditiva.
    /// </summary>
    internal static class EditModeSceneTestUtil
    {
        private const string TempFolder = "Temp";

        public static void EnsureAdditiveSceneCreationAllowed(string tempFilePrefix = "VDC_UntitledSceneBeforeEditModeTests")
        {
            if (!Directory.Exists(TempFolder))
                Directory.CreateDirectory(TempFolder);

            int sceneCount = SceneManager.sceneCount;
            for (int i = 0; i < sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (!scene.IsValid() || !scene.isLoaded) continue;
                if (!string.IsNullOrEmpty(scene.path)) continue;

                if (!Application.isBatchMode && !scene.isDirty) continue;

                // El nombre conserva "InitTestScene": BuildManager solo permite construir en el restaurante o en
                // escenas temporales de prueba, y la escena toma el nombre del archivo al guardarse.
                string path = $"{TempFolder}/InitTestScene_{tempFilePrefix}_{i}.unity";
                if (!EditorSceneManager.SaveScene(scene, path))
                {
                    Assert.Ignore($"No se pudo guardar la escena sin titulo '{scene.name}' en '{path}'; se omite para no perder cambios.");
                }
            }
        }
    }
}
#endif
