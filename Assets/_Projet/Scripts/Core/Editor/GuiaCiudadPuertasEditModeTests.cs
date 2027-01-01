#if UNITY_EDITOR
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.URBAN;
using VillaDelChef.EditorTools;

namespace VillaDelChef.Core.Editor
{
    /// <summary>La guía del teléfono debe llevar a la puerta real de cada local que se visita por dentro.</summary>
    [Category("GUIA_PUERTAS")]
    public sealed class GuiaCiudadPuertasEditModeTests
    {
        [SetUp] public void SetUp() { GuiaCiudad.ReiniciarParaPruebas(); }
        [TearDown] public void TearDown() { GuiaCiudad.ReiniciarParaPruebas(); }

        [Test]
        public void CadaLocalConInterior_TienePuertaRealEnLaGuia()
        {
            foreach (var local in PlazaCompositionBuilder.GetPoiInteriorDoorSpecsForTests())
            {
                GuiaCiudad.DestinoCiudad destino = GuiaCiudad.BuscarDestino(local.Key);
                Assert.IsNotNull(destino, $"Falta {local.Key} en la guía.");
                Assert.AreEqual(local.Value.interiorId, destino.InteriorId,
                    $"{local.Key} sin puerta real: correr Reports/Dispatch/puertas_ciudad.py después de hornear.");
                Assert.LessOrEqual(Vector2.Distance(destino.PuertaMundo, destino.PosicionMundo), 5f,
                    $"El frente de {local.Key} quedó lejos de su puerta.");
                Assert.Less(Vector2.Distance(GuiaCiudad.WorldToDoc(destino.PosicionMundo), destino.PosicionMapaDoc), 0.01f,
                    $"El pin de {local.Key} no está sobre su puerta.");
            }
        }

        [Test]
        public void DosLocales_NoCompartenPuerta()
        {
            var destinos = GuiaCiudad.Destinos;
            for (int i = 0; i < destinos.Count; i++)
                for (int j = i + 1; j < destinos.Count; j++)
                    if (!string.IsNullOrEmpty(destinos[i].InteriorId) && !string.IsNullOrEmpty(destinos[j].InteriorId))
                        Assert.Greater(Vector2.Distance(destinos[i].PosicionMundo, destinos[j].PosicionMundo), 1.5f,
                            $"{destinos[i].Id} y {destinos[j].Id} apuntan a la misma puerta.");
        }
    }
}
#endif
