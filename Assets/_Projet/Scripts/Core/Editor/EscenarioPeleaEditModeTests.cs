#if UNITY_EDITOR
using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Economy;
using VillaDelChef.EditorTests;
using VillaDelChef.Network.Modes;
using VillaDelChef.Network.Protocol;
using VillaDelChef.Network.Transport;
using VillaDelChef.Save;
using VillaDelChef.UI.Multiplayer;

namespace VillaDelChef.Core.Editor
{
    [TestFixture]
    public class EscenarioPeleaEditModeTests
    {
        [Test]
        public void Elegir_EsDeterminista()
        {
            int[] semillas = { 0, 1, 42, 123456, int.MaxValue, -1, -98765, int.MinValue };
            foreach (int semilla in semillas)
            {
                EscenarioVs primero = EscenarioPelea.Elegir(semilla);
                EscenarioVs segundo = EscenarioPelea.Elegir(semilla);
                Assert.AreEqual(primero, segundo, $"Semilla {semilla} debe ser determinista");
            }
        }

        [Test]
        public void Elegir_RepartoParejoEn4000Semillas()
        {
            int[] conteo = new int[4];
            const int total = 4000;
            for (int i = 0; i < total; i++)
            {
                EscenarioVs e = EscenarioPelea.Elegir(i);
                conteo[(int)e]++;
            }

            for (int i = 0; i < conteo.Length; i++)
            {
                float porcentaje = conteo[i] * 100f / total;
                Assert.GreaterOrEqual(porcentaje, 20f, $"Escenario {(EscenarioVs)i} quedó bajo 20%: {porcentaje:0.00}%");
                Assert.LessOrEqual(porcentaje, 30f, $"Escenario {(EscenarioVs)i} quedó sobre 30%: {porcentaje:0.00}%");
            }
        }

        [Test]
        public void Elegir_FuncionaConSemillasNegativas()
        {
            int[] conteo = new int[4];
            const int total = 4000;
            for (int i = 1; i <= total; i++)
            {
                EscenarioVs e = EscenarioPelea.Elegir(-i);
                Assert.IsTrue(Enum.IsDefined(typeof(EscenarioVs), e));
                conteo[(int)e]++;
            }

            Assert.IsTrue(Enum.IsDefined(typeof(EscenarioVs), EscenarioPelea.Elegir(int.MinValue)));
            for (int i = 0; i < conteo.Length; i++)
            {
                float porcentaje = conteo[i] * 100f / total;
                Assert.GreaterOrEqual(porcentaje, 20f, $"Semillas negativas: {(EscenarioVs)i} bajo 20%: {porcentaje:0.00}%");
                Assert.LessOrEqual(porcentaje, 30f, $"Semillas negativas: {(EscenarioVs)i} sobre 30%: {porcentaje:0.00}%");
            }
        }

        [Test]
        public void DibujoYNombres_CoincidenConContrato()
        {
            Assert.AreEqual("fondo_cocina", EscenarioPelea.Dibujo(EscenarioVs.Cocina));
            Assert.AreEqual("fondo_comedor", EscenarioPelea.Dibujo(EscenarioVs.Comedor));
            Assert.AreEqual("fondo_plaza", EscenarioPelea.Dibujo(EscenarioVs.Plaza));
            Assert.AreEqual("fondo_cerro", EscenarioPelea.Dibujo(EscenarioVs.Cerro));

            Assert.AreEqual("LA COCINA", EscenarioPelea.Nombre(EscenarioVs.Cocina));
            Assert.AreEqual("EL COMEDOR", EscenarioPelea.Nombre(EscenarioVs.Comedor));
            Assert.AreEqual("LA PLAZA", EscenarioPelea.Nombre(EscenarioVs.Plaza));
            Assert.AreEqual("EL CERRO", EscenarioPelea.Nombre(EscenarioVs.Cerro));
        }

        [Test]
        public void SpritesDeEscenarios_CarganDeResourcesYMiden1600x760()
        {
            foreach (EscenarioVs escenario in Enum.GetValues(typeof(EscenarioVs)))
            {
                string nombre = EscenarioPelea.Dibujo(escenario);
                Sprite sprite = Resources.Load<Sprite>("UI/VS/" + nombre);
                Assert.IsNotNull(sprite, $"Falta el sprite UI/VS/{nombre}");
                Assert.IsNotNull(sprite.texture, $"Falta la textura de UI/VS/{nombre}");
                Assert.AreEqual(1600, sprite.texture.width, $"Ancho inesperado en {nombre}");
                Assert.AreEqual(760, sprite.texture.height, $"Alto inesperado en {nombre}");
            }
        }

        [Test]
        public void Parse_AceptaValidos_YDevuelveNullEnTextoInvalido()
        {
            Assert.AreEqual(EscenarioVs.Cocina, EscenarioPelea.Parse("cocina"));
            Assert.AreEqual(EscenarioVs.Comedor, EscenarioPelea.Parse("COMEDOR"));
            Assert.AreEqual(EscenarioVs.Plaza, EscenarioPelea.Parse(" Plaza "));
            Assert.AreEqual(EscenarioVs.Cerro, EscenarioPelea.Parse("cerro"));

            Assert.IsNull(EscenarioPelea.Parse(null));
            Assert.IsNull(EscenarioPelea.Parse(""));
            Assert.IsNull(EscenarioPelea.Parse("   "));
            Assert.IsNull(EscenarioPelea.Parse("invalido"));
            Assert.IsNull(EscenarioPelea.Parse("vicuna"));
        }
    }
}
#endif
