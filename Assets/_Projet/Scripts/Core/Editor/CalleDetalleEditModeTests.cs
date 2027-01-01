#if UNITY_EDITOR
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.URBAN;

namespace VillaDelChef.EditorTests
{
    public sealed class CalleDetalleEditModeTests
    {
        [Test]
        public void TodasLasSecciones_TienenPiezas_SiempreIgualesYDentro()
        {
            foreach (var sec in CiudadSecciones.Todas)
            {
                List<CalleDetalleSpawner.Pieza> a = CalleDetalleSpawner.CalcularPiezas(sec), b = CalleDetalleSpawner.CalcularPiezas(sec);
                Assert.Greater(a.Count, 8, sec.Id + " quedó casi vacía");
                Assert.LessOrEqual(a.Count, 220, sec.Id);
                Assert.AreEqual(a.Count, b.Count, sec.Id);
                for (int i = 0; i < a.Count; i++)
                {
                    Assert.AreEqual(a[i].Pie, b[i].Pie);
                    Assert.AreEqual(a[i].Dibujo, b[i].Dibujo);
                    Assert.IsTrue(sec.Rect.Contains(Vector2Int.FloorToInt(a[i].Pie)), sec.Id + " " + a[i].Pie);
                }
            }
        }

        [Test]
        public void Piezas_NoTapanPuertasNiEsquinas_YSoloLosAutosVanEnLaCalle()
        {
            foreach (var sec in CiudadSecciones.Todas)
                foreach (var p in CalleDetalleSpawner.CalcularPiezas(sec))
                {
                    bool calzada = p.Clase == CalleDetalleSpawner.Clase.Auto || p.Clase == CalleDetalleSpawner.Clase.Tapa;
                    Assert.AreEqual(calzada, RedVialCiudad.EstaEnCalzada(p.Pie), p.Dibujo + " " + p.Pie);
                    if (p.Clase == CalleDetalleSpawner.Clase.Tapa) continue;
                    foreach (var d in GuiaCiudad.Destinos)
                        Assert.GreaterOrEqual(Vector2.Distance(p.Pie, d.PuertaMundo), 2.9f, p.Dibujo + " tapa " + d.Nombre);
                }
        }

        [Test]
        public void AutosEstacionados_DejanLibreLaPistaDelTrafico()
        {
            int autos = 0;
            foreach (var sec in CiudadSecciones.Todas)
                foreach (var p in CalleDetalleSpawner.CalcularPiezas(sec))
                {
                    if (p.Clase != CalleDetalleSpawner.Clase.Auto) continue;
                    autos++;
                    // El centro del auto de lado queda una casilla más arriba que sus ruedas.
                    bool deLado = p.Dibujo.Contains("lado");
                    Vector2 centro = p.Pie + (deLado ? Vector2.up * 0.9f : Vector2.zero);
                    Vector2 pista = RedVialCiudad.PuntoDePistaMasCercano(centro);
                    float libre = deLado ? Mathf.Abs(pista.y - centro.y) : Mathf.Abs(pista.x - centro.x);
                    Assert.GreaterOrEqual(libre, 2.3f, p.Dibujo + " " + p.Pie + " pista " + pista);
                }
            Assert.Greater(autos, 20);
        }

        [Test]
        public void VeredaNorte_FrenteALasFachadas_NoLlevaArbolesNiPostes()
        {
            foreach (var sec in CiudadSecciones.Todas)
                foreach (var p in CalleDetalleSpawner.CalcularPiezas(sec))
                {
                    if (p.Clase != CalleDetalleSpawner.Clase.Arbol && p.Clase != CalleDetalleSpawner.Clase.Poste) continue;
                    foreach (float eje in RedVialCiudad.EjesHorizontalesOrdenados)
                        foreach (float x in RedVialCiudad.EjesVerticalesOrdenados)
                            if (Mathf.Abs(p.Pie.y - (eje + 3.4f)) < 0.05f && Mathf.Abs(Mathf.Abs(p.Pie.x - x) - 3.4f) > 0.5f &&
                                Mathf.Abs(Mathf.Abs(p.Pie.x - x) - 3.15f) > 0.5f)
                                Assert.IsTrue(EstaEnCalleVertical(p.Pie), p.Dibujo + " " + p.Pie);
                }
        }

        private static bool EstaEnCalleVertical(Vector2 pie)
        {
            foreach (float x in RedVialCiudad.EjesVerticalesOrdenados)
                if (Mathf.Abs(Mathf.Abs(pie.x - x) - 3.3f) < 0.3f) return true;
            return false;
        }

        [Test]
        public void Profundidad_ElChefPasaPorDelanteYPorDetras()
        {
            var arbol = new Vector3(10f, 30f, 1.8f);
            Assert.Less(CalleDetalleProfundidad.CapaPara(new Vector2(10f, 29f), arbol), 6);
            Assert.Greater(CalleDetalleProfundidad.CapaPara(new Vector2(10f, 31f), arbol), 6);
            Assert.Greater(CalleDetalleProfundidad.CapaPara(new Vector2(20f, 29f), arbol), 6);
        }
    }
}
#endif
