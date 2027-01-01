using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.URBAN;

namespace VillaDelChef.Core.Editor
{
    public class BicicletaCiudadEditModeTests
    {
        private static void Llamar(BicicletaCiudad b, string metodo) =>
            typeof(BicicletaCiudad).GetMethod(metodo, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(b, null);

        [Test]
        public void EnElScooter_VaDePieYSobreLaTabla()
        {
            var go = new GameObject("Chef");
            try
            {
                var b = go.AddComponent<BicicletaCiudad>();
                var tipo = typeof(BicicletaCiudad).GetField("tipo", BindingFlags.Instance | BindingFlags.NonPublic);
                Llamar(b, "Preparar");
                tipo.SetValue(b, "scooter");
                Assert.IsFalse(b.VaDePie, "A pie camina normal.");
                typeof(BicicletaCiudad).GetProperty("Montado").SetValue(b, true);
                Assert.IsTrue(b.VaDePie, "En el scooter no se mueven los pies.");
                tipo.SetValue(b, "bicicleta");
                Assert.IsFalse(b.VaDePie, "En la bici sí pedalea.");
                Assert.Greater(BicicletaCiudad.AlturaDibujo("scooter"), BicicletaCiudad.AlturaDibujo("bicicleta"));
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void Bajar_ConElBotonOculto_NoFalla()
        {
            var go = new GameObject("Chef");
            try
            {
                var b = go.AddComponent<BicicletaCiudad>();
                Assert.DoesNotThrow(() => Llamar(b, "Alternar"), "Sin botón todavía no se puede subir.");
                Assert.IsFalse(b.Montado);
                Llamar(b, "Preparar");
                var texto = go.GetComponentInChildren<Text>(true);
                texto.GetComponentInParent<Button>(true).gameObject.SetActive(false);
                texto.text = "Bajar";
                Assert.DoesNotThrow(() => Llamar(b, "Bajar"));
                Assert.AreEqual("Subir", texto.text);
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
