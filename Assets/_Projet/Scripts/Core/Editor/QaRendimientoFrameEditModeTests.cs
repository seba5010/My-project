#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Guardas EditMode de QA_RENDIMIENTO_FRAME (lanzamiento Android).
    /// Evitan reintroducir costos por frame en Customers, Cooking, Workers y Restaurant:
    /// búsquedas de escena o cargas de Resources dentro de Update/LateUpdate/FixedUpdate,
    /// y nuevas instrucciones de espera asignadas en bucles por paso físico.
    /// </summary>
    [TestFixture]
    [Category("VDC_L4_12_QA_RENDIMIENTO")]
    public sealed class QaRendimientoFrameEditModeTests
    {
        private static readonly string[] AuditedFolders =
        {
            "Assets/_Projet/Scripts/Customers",
            "Assets/_Projet/Scripts/Cooking",
            "Assets/_Projet/Scripts/Workers",
            "Assets/_Projet/Scripts/Restaurant"
        };

        // Tokens que jamás deben ejecutarse dentro de un método por frame:
        // recorren la escena completa o acceden al disco de Resources.
        private static readonly string[] ForbiddenInsideUpdate =
        {
            "FindObjectOfType",
            "FindObjectsOfType",
            "FindAnyObjectByType",
            "FindFirstObjectByType",
            "FindObjectsByType",
            "GameObject.Find(",
            "Resources.Load"
        };

        private sealed class UpdateLikeBody
        {
            public string name;
            public int startLine;
            public string text;
        }

        private static string ProjectRoot => Path.GetFullPath(Path.Combine(Application.dataPath, ".."));

        private static string Relative(string fullPath) =>
            fullPath.Replace(ProjectRoot, string.Empty).Replace('\\', '/').TrimStart('/');

        private static IEnumerable<string> RuntimeSources()
        {
            foreach (string folder in AuditedFolders)
            {
                string fullFolder = Path.Combine(ProjectRoot, folder);
                Assert.IsTrue(Directory.Exists(fullFolder), fullFolder);
                foreach (string file in Directory.GetFiles(fullFolder, "*.cs", SearchOption.AllDirectories))
                {
                    string normalized = file.Replace('\\', '/');
                    // Los tests viven bajo Editor y no corren en el build del juego.
                    if (normalized.Contains("/Editor/")) continue;
                    yield return normalized;
                }
            }
        }

        [Test]
        public void WalkLoops_ReuseWaitForFixedUpdate_InsteadOfAllocatingPerPhysicsStep()
        {
            var offenders = new List<string>();
            var missing = new HashSet<string> { "CustomerController.cs", "KitchenActor.cs", "WorkerController.cs" };
            foreach (string file in RuntimeSources())
            {
                string[] lines = File.ReadAllLines(file);
                if (missing.Remove(Path.GetFileName(file)))
                    StringAssert.Contains("yield return _waitForFixedUpdate;", string.Join("\n", lines), file);
                for (int i = 0; i < lines.Length; i++)
                {
                    if (lines[i].Contains("yield return new WaitForFixedUpdate"))
                    {
                        offenders.Add($"{Relative(file)}:{i + 1}");
                    }
                }
            }

            CollectionAssert.IsEmpty(missing);
            CollectionAssert.IsEmpty(
                offenders,
                "Cada paso físico no debe crear un nuevo WaitForFixedUpdate: reutiliza una instancia estática.");
        }

        [Test]
        public void UpdateLikeMethods_DoNotRunSceneSearchesOrResourceLoads()
        {
            var offenders = new List<string>();
            int inspected = 0;
            foreach (string file in RuntimeSources())
            {
                foreach (UpdateLikeBody body in ExtractUpdateLikeBodies(File.ReadAllLines(file)))
                {
                    inspected++;
                    foreach (string token in ForbiddenInsideUpdate)
                    {
                        if (body.text.IndexOf(token, StringComparison.Ordinal) >= 0)
                        {
                            offenders.Add($"{Relative(file)}:{body.startLine} ({body.name}) contiene '{token}'");
                        }
                    }
                }
            }

            Assert.Greater(inspected, 0);
            CollectionAssert.IsEmpty(
                offenders,
                "Cachea la referencia fuera de Update/LateUpdate/FixedUpdate (con chequeo null y re-búsqueda al destruirse).");
        }

        /// <summary>
        /// Extrae el cuerpo de los métodos Update/LateUpdate/FixedUpdate con conteo de llaves.
        /// Si un cuerpo no cierra (comentario con llaves desbalanceadas, por ejemplo) se descarta
        /// para no reportar falsos positivos.
        /// </summary>
        private static IEnumerable<UpdateLikeBody> ExtractUpdateLikeBodies(string[] lines)
        {
            var declaration = new Regex(@"\bvoid\s+(Update|LateUpdate|FixedUpdate)\s*\(");
            for (int i = 0; i < lines.Length; i++)
            {
                Match match = declaration.Match(lines[i]);
                if (!match.Success) continue;

                string text = lines[i];
                int depth = 0;
                bool opened = false;
                bool completed = false;
                int j = i;
                while (j < lines.Length)
                {
                    if (j > i) text += "\n" + lines[j];
                    string line = lines[j];
                    int open = line.Split('{').Length - 1;
                    int close = line.Split('}').Length - 1;
                    depth += open - close;
                    if (open > 0) opened = true;

                    if (!opened && line.Contains("=>")) { completed = true; break; } // cuerpo en expresión
                    if (opened && depth <= 0) { completed = true; break; }
                    j++;
                }

                if (!completed) yield break;

                yield return new UpdateLikeBody
                {
                    name = match.Groups[1].Value,
                    startLine = i + 1,
                    text = text
                };
                i = j;
            }
        }
    }
}
#endif
