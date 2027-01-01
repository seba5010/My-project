#if UNITY_EDITOR
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;
using VillaDelChef.URBAN;

namespace VillaDelChef.EditorTests
{
    public class HospitalVicunaEditModeTests
    {
        // Deja una escena vacía: si la ciudad queda abierta, las pruebas que siguen la toman por el restaurante.
        [TearDown]
        public void CerrarCiudad() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        [TestCase("Assets/_Projet/Scenes/Ciudad/Ciudad_S02_SanMartinNorte.unity")]
        [TestCase("Assets/_Projet/Scenes/05_Vicuna.unity")]
        public void Hospital_FachadasYAccesos(string path)
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
            var hospital = all.Single(t => t.name.StartsWith("POI_ext_01_hospital_"));
            // La escena fuente mantiene los sectores periféricos inactivos hasta la llegada.
            if (scene.name == "05_Vicuna")
                foreach (var t in all.Where(t => t.name == "Chunk_0_5" || t.name == "Chunk_1_5" || t.name == "Chunk_2_5"))
                    t.gameObject.SetActive(true);
            Assert.IsTrue(hospital.gameObject.activeInHierarchy);
            Physics2D.SyncTransforms();
            var ciclo = hospital.GetComponent<WindowLightController>();
            foreach (var sp in new[] { ciclo.dayFacade, ciclo.dawnFacade, ciclo.sunsetFacade, ciclo.nightLitFacade, ciclo.nightUnlitFacade })
            {
                Assert.IsNotNull(sp);
                StringAssert.StartsWith("facade_hospital_vicuna", sp.name);
                Assert.AreEqual(16, sp.pixelsPerUnit);
                Assert.AreEqual(FilterMode.Point, sp.texture.filterMode);
            }
            Assert.IsTrue(ciclo.forceLit);
            Assert.IsNotNull(hospital.Find("Urgencia_SanMartin"));
            Assert.IsNotNull(hospital.Find("Pabellones_Patio"));
            var stop = all.Single(t => t.name == "Paradero_hospital").GetComponent<FastTravelStop>();
            var pavement = all.Single(t => t.name == "Tilemap_PavimentoPatios").GetComponent<Tilemap>();
            var boxes = all.Select(t => t.GetComponent<BoxCollider2D>())
                .Where(c => c && c.isActiveAndEnabled && !c.isTrigger && c.bounds.max.y > 178 && c.bounds.min.y < 190).ToArray();
            void Paso(Vector2 point)
            {
                foreach (var box in boxes)
                    if (box.bounds.SqrDistance(new Vector3(point.x, point.y, box.bounds.center.z)) < .32f * .32f)
                        Assert.Fail("Paso ocupado por " + box.name + " en " + point);
            }
            var start = (Vector2)stop.transform.position + (Vector2)stop.arrivalOffset;
            for (float y = start.y; y >= 179.5f; y -= .25f) Paso(new Vector2(start.x,y));
            for (float x = 27; x <= 86; x += .25f)
            {
                Paso(new Vector2(x,179.5f));
                if (x < 86) Assert.IsTrue(pavement.HasTile(new Vector3Int((int)x,179,0)));
            }
            foreach (string id in new[] { "EXT-01", "hospital_urgencia" })
            {
                var dest = GuiaCiudad.BuscarDestino(id);
                Assert.IsNotNull(dest);
                StringAssert.Contains("Hospital San Juan de Dios de Vicuña", dest.Nombre);
                Assert.AreEqual("S02", dest.SeccionId);
                Paso(dest.PuertaMundo);
                foreach (var from in new[] { start, GuiaCiudad.BuscarDestino(GuiaCiudad.IdRestaurante).PuertaMundo })
                {
                    var route = GuiaCiudad.CalcularRuta(from, dest.PuertaMundo);
                    Assert.GreaterOrEqual(route.Count,2);
                    Assert.LessOrEqual(Vector2.Distance(route.Last(),dest.PuertaMundo), .5f);
                    for (int i = 1; i < route.Count; i++)
                        Assert.IsFalse(GuiaCiudad.SegmentoCruzaManzana(route[i-1],route[i]),
                            $"Tramo bloqueado hacia {id} entre {route[i-1]} y {route[i]}");
                }
                var entrance = id == "EXT-01" ? hospital : hospital.Find("Urgencia_SanMartin");
                Assert.LessOrEqual(entrance.GetComponent<BoxCollider2D>().bounds.SqrDistance(dest.PuertaMundo), 2.5f);
            }
        }
    }
}
#endif
