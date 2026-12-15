#if UNITY_EDITOR
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.EditorTools;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Pruebas EditMode de <see cref="PlazaCompositionBuilder"/> (VDC-L6-03-DEV).
    ///
    /// No abren ninguna escena real del juego: cada prueba usa una escena aditiva vacía
    /// creada con <see cref="EditorSceneManager.NewScene"/> y la
    /// cierra en <see cref="TearDown"/>.
    /// </summary>
    public sealed class PlazaCompositionBuilderEditModeTests
    {
        private const float PositionTolerance = 0.001f;
        private const float PlazaMinX = 26f;
        private const float PlazaMaxX = 54f;
        private const float PlazaMinY = 2f;
        private const float PlazaMaxY = 28f;

        private Scene testScene;
        private List<PlazaCompositionBuilder.Row> rows;

        [SetUp]
        public void SetUp()
        {
            testScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(testScene);
            rows = PlazaCompositionBuilder.ReadPlan(PlazaCompositionBuilder.CsvPath);
        }

        [TearDown]
        public void TearDown()
        {
            if (testScene.IsValid() && testScene.isLoaded)
                EditorSceneManager.CloseScene(testScene, true);
        }

        // a) El plano tiene más de 200 filas.
        [Test]
        public void ReadPlan_ReadsMoreThanTwoHundredRows()
        {
            Assert.IsNotNull(rows, "ReadPlan no debe devolver null.");
            Assert.Greater(rows.Count, 200,
                "El plano " + PlazaCompositionBuilder.CsvPath + " debe contener más de 200 filas y tiene " + rows.Count + ".");

            Assert.IsFalse(string.IsNullOrEmpty(rows[0].nombre_go), "La primera fila debe tener nombre_go.");
            Assert.IsFalse(string.IsNullOrEmpty(rows[0].sprite_candidato), "La primera fila debe tener sprite_candidato.");
            Assert.IsFalse(string.IsNullOrEmpty(rows[0].capa), "La primera fila debe tener capa.");
        }

        // b) BuildInScene no instancia ninguna fila REF_.
        [Test]
        public void BuildInScene_DoesNotInstantiateProtectedRefRows()
        {
            GameObject root = PlazaCompositionBuilder.BuildInScene(testScene, rows);
            Assert.IsNotNull(root);

            Transform[] all = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                Assert.IsFalse(all[i].name.StartsWith(PlazaCompositionBuilder.ProtectedPrefix),
                    "Se instanció una fila protegida: " + all[i].name);
            }

            Assert.IsNull(FindDeep(root.transform, "REF_Landmark_Torre_Bauer"),
                "La Torre Bauer v4 es patrimonio blindado y no debe instanciarse.");
            Assert.IsNull(FindDeep(root.transform, "REF_Memorial_Plaza_Reviewed_Override"),
                "El memorial de Gabriela Mistral v5 es patrimonio blindado y no debe instanciarse.");
        }

        // c) El escenario cultural queda en (42,6) con sortingOrder 8 (R24).
        [Test]
        public void BuildInScene_PlacesEscenarioAtCanonicalPositionWithSortingOrder8()
        {
            GameObject root = PlazaCompositionBuilder.BuildInScene(testScene, rows);
            Assert.IsNotNull(root);

            Transform escenario = FindDeep(root.transform, "Decor_Escenario_Plaza_Mistral");
            Assert.IsNotNull(escenario, "Debe existir Decor_Escenario_Plaza_Mistral (R24).");

            Vector3 position = escenario.position;
            Assert.That(position.x, Is.EqualTo(42f).Within(PositionTolerance), "El escenario debe estar en X = 42.");
            Assert.That(position.y, Is.EqualTo(6f).Within(PositionTolerance), "El escenario debe estar en Y = 6.");
            Assert.That(position.z, Is.EqualTo(0f).Within(PositionTolerance), "El escenario debe estar en Z = 0.");

            SpriteRenderer renderer = escenario.GetComponent<SpriteRenderer>();
            Assert.IsNotNull(renderer, "El escenario debe tener SpriteRenderer.");
            Assert.AreEqual(8, renderer.sortingOrder, "El escenario debe usar sortingOrder 8 (R24).");
        }

        // d) Llamarlo dos veces no duplica el raíz.
        [Test]
        public void BuildInScene_CalledTwice_DoesNotDuplicateRoot()
        {
            PlazaCompositionBuilder.BuildInScene(testScene, rows);
            PlazaCompositionBuilder.BuildInScene(testScene, rows);

            int rootCount = 0;
            GameObject root = null;
            GameObject[] sceneRoots = testScene.GetRootGameObjects();
            for (int i = 0; i < sceneRoots.Length; i++)
            {
                if (sceneRoots[i] != null && sceneRoots[i].name == PlazaCompositionBuilder.RootName)
                {
                    rootCount++;
                    root = sceneRoots[i];
                }
            }

            Assert.AreEqual(1, rootCount,
                "Debe existir exactamente un raíz " + PlazaCompositionBuilder.RootName + " tras dos construcciones.");
            Assert.IsNotNull(root);

            int expected = CountInstantiableRows();
            SpriteRenderer[] renderers = root.GetComponentsInChildren<SpriteRenderer>(true);
            Assert.AreEqual(expected, renderers.Length,
                "El número de objetos debe ser el de filas no REF_ (" + expected + ") y no duplicarse.");
        }

        // e) Ningún hijo cae fuera de X 26..54 e Y 2..28, salvo la capa suelo.
        [Test]
        public void BuildInScene_NonSueloChildrenStayInsidePlazaFootprint()
        {
            GameObject root = PlazaCompositionBuilder.BuildInScene(testScene, rows);
            Assert.IsNotNull(root);

            SpriteRenderer[] renderers = root.GetComponentsInChildren<SpriteRenderer>(true);
            Assert.Greater(renderers.Length, 0, "La composición debe crear objetos con SpriteRenderer.");

            for (int i = 0; i < renderers.Length; i++)
            {
                Transform current = renderers[i].transform;
                if (IsInsideSueloGroup(current, root.transform))
                    continue;

                Vector3 position = current.position;
                Assert.That(position.x, Is.InRange(PlazaMinX, PlazaMaxX),
                    "Objeto fuera de X " + PlazaMinX + ".." + PlazaMaxX + ": " + current.name + " (" + position.x + ").");
                Assert.That(position.y, Is.InRange(PlazaMinY, PlazaMaxY),
                    "Objeto fuera de Y " + PlazaMinY + ".." + PlazaMaxY + ": " + current.name + " (" + position.y + ").");
            }
        }

        private int CountInstantiableRows()
        {
            int count = 0;
            if (rows == null)
                return count;

            for (int i = 0; i < rows.Count; i++)
            {
                PlazaCompositionBuilder.Row row = rows[i];
                if (row == null || string.IsNullOrEmpty(row.nombre_go))
                    continue;
                if (row.nombre_go.StartsWith(PlazaCompositionBuilder.ProtectedPrefix))
                    continue;
                count++;
            }

            return count;
        }

        private static bool IsInsideSueloGroup(Transform child, Transform root)
        {
            Transform current = child;
            while (current != null && current != root)
            {
                if (current.name == "Suelo")
                    return true;
                current = current.parent;
            }

            return false;
        }

        private static Transform FindDeep(Transform parent, string name)
        {
            if (parent == null)
                return null;

            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (child.name == name)
                    return child;

                Transform found = FindDeep(child, name);
                if (found != null)
                    return found;
            }

            return null;
        }
    }
}
#endif
