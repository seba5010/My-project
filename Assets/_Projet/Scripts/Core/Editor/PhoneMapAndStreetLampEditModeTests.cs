#if UNITY_EDITOR
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.UI;
using VillaDelChef.URBAN;

namespace VillaDelChef.EditorTests
{
    public sealed class PhoneMapAndStreetLampEditModeTests
    {
        [Test]
        public void PhoneCityMapJson_AceptaRiosYCerrosCuandoExisten()
        {
            const string json = "{\"pois\":[{\"id\":\"p1\",\"name\":\"Plaza\",\"category\":\"espacio_publico\",\"x\":10,\"y\":20}],\"roads\":[{\"id\":\"r1\",\"name\":\"Calle\",\"kind\":\"primary\",\"segments\":[{\"a\":{\"x\":0,\"y\":0},\"b\":{\"x\":10,\"y\":0}}]}],\"rivers\":[{\"name\":\"Rio Elqui\",\"points\":[{\"x\":-50,\"y\":-20},{\"x\":-10,\"y\":-10}]}],\"cerros\":[{\"name\":\"Cerro\",\"x\":120,\"y\":140,\"radius\":30}]}";

            PhoneUIController.PhoneCityMapJson map = JsonUtility.FromJson<PhoneUIController.PhoneCityMapJson>(json);

            Assert.IsNotNull(map);
            Assert.AreEqual(1, map.pois.Count);
            Assert.AreEqual(1, map.roads.Count);
            Assert.IsNotNull(map.rivers);
            Assert.AreEqual(1, map.rivers.Count);
            Assert.AreEqual("Rio Elqui", map.rivers[0].name);
            Assert.AreEqual(2, map.rivers[0].points.Count);
            Assert.IsNotNull(map.cerros);
            Assert.AreEqual(1, map.cerros.Count);
            Assert.AreEqual("Cerro", map.cerros[0].name);
            Assert.AreEqual(30f, map.cerros[0].radius, 0.01f);
        }

        [Test]
        public void StreetLampRuntimeSpawner_CalculaPostesPorSeccion_ConEspacioYSinEsquinas()
        {
            CiudadSecciones.SeccionInfo seccion = CiudadSecciones.ObtenerPorId("S14");
            Assert.IsNotNull(seccion);

            List<Vector2> posiciones = StreetLampRuntimeSpawner.CalcularPosicionesParaSeccion(seccion);

            Assert.IsNotNull(posiciones);
            Assert.Greater(posiciones.Count, 0, "La seccion S14 debe tener postes en calles principales.");

            for (int i = 0; i < posiciones.Count; i++)
            {
                Vector2 a = posiciones[i];
                Assert.IsTrue(seccion.Rect.Contains(new Vector2Int(Mathf.RoundToInt(a.x), Mathf.RoundToInt(a.y))),
                    $"El poste {i} debe quedar dentro de la seccion.");

                bool cercaDeEsquina = (Mathf.Abs(a.x - 22.5f) < 6f && Mathf.Abs(a.y - (-1.5f)) < 6f);
                Assert.IsFalse(cercaDeEsquina, "No debe poner postes encima de una esquina.");

                for (int j = i + 1; j < posiciones.Count; j++)
                {
                    float dist = Vector2.Distance(a, posiciones[j]);
                    Assert.GreaterOrEqual(dist, 7.9f, "Los postes no deben quedar amontonados.");
                }
            }
        }
    }
}
#endif
