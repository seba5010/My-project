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
        public void Elegir_RepartoParejoEn7000Semillas()
        {
            int[] conteo = new int[7];
            const int total = 7000;
            for (int i = 0; i < total; i++)
            {
                EscenarioVs e = EscenarioPelea.Elegir(i);
                conteo[(int)e]++;
            }

            for (int i = 0; i < conteo.Length; i++)
            {
                float porcentaje = conteo[i] * 100f / total;
                Assert.GreaterOrEqual(porcentaje, 10f, $"Escenario {(EscenarioVs)i} quedó bajo 10%: {porcentaje:0.00}%");
                Assert.LessOrEqual(porcentaje, 19f, $"Escenario {(EscenarioVs)i} quedó sobre 19%: {porcentaje:0.00}%");
            }
        }

        [Test]
        public void Elegir_FuncionaConSemillasNegativas()
        {
            int[] conteo = new int[7];
            const int total = 7000;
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
                Assert.GreaterOrEqual(porcentaje, 10f, $"Semillas negativas: {(EscenarioVs)i} bajo 10%: {porcentaje:0.00}%");
                Assert.LessOrEqual(porcentaje, 19f, $"Semillas negativas: {(EscenarioVs)i} sobre 19%: {porcentaje:0.00}%");
            }
        }

        [Test]
        public void Enum_NumerosViejosNoCambiaron()
        {
            Assert.AreEqual(0, (int)EscenarioVs.Cocina);
            Assert.AreEqual(1, (int)EscenarioVs.Comedor);
            Assert.AreEqual(2, (int)EscenarioVs.Plaza);
            Assert.AreEqual(3, (int)EscenarioVs.Cerro);
            Assert.AreEqual(4, (int)EscenarioVs.Casino);
            Assert.AreEqual(5, (int)EscenarioVs.Rio);
            Assert.AreEqual(6, (int)EscenarioVs.Terminal);
            Assert.AreEqual(7, (int)EscenarioVs.Ring);
            Assert.AreEqual(EscenarioVs.Ring, EscenarioPelea.Parse("ring"));
            Assert.AreEqual("fondo_ring", EscenarioPelea.Dibujo(EscenarioVs.Ring));
            Assert.AreEqual(8, Enum.GetValues(typeof(EscenarioVs)).Length);
        }

        [Test]
        public void DibujoYNombres_CoincidenConContrato()
        {
            Assert.AreEqual("fondo_cocina", EscenarioPelea.Dibujo(EscenarioVs.Cocina));
            Assert.AreEqual("fondo_comedor", EscenarioPelea.Dibujo(EscenarioVs.Comedor));
            Assert.AreEqual("fondo_plaza", EscenarioPelea.Dibujo(EscenarioVs.Plaza));
            Assert.AreEqual("fondo_cerro", EscenarioPelea.Dibujo(EscenarioVs.Cerro));
            Assert.AreEqual("fondo_casino", EscenarioPelea.Dibujo(EscenarioVs.Casino));
            Assert.AreEqual("fondo_rio", EscenarioPelea.Dibujo(EscenarioVs.Rio));
            Assert.AreEqual("fondo_terminal", EscenarioPelea.Dibujo(EscenarioVs.Terminal));

            Assert.AreEqual("LA COCINA", EscenarioPelea.Nombre(EscenarioVs.Cocina));
            Assert.AreEqual("EL COMEDOR", EscenarioPelea.Nombre(EscenarioVs.Comedor));
            Assert.AreEqual("LA PLAZA", EscenarioPelea.Nombre(EscenarioVs.Plaza));
            Assert.AreEqual("EL CERRO", EscenarioPelea.Nombre(EscenarioVs.Cerro));
            Assert.AreEqual("EL CASINO", EscenarioPelea.Nombre(EscenarioVs.Casino));
            Assert.AreEqual("EL PUENTE", EscenarioPelea.Nombre(EscenarioVs.Rio));
            Assert.AreEqual("EL TERMINAL", EscenarioPelea.Nombre(EscenarioVs.Terminal));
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
            Assert.AreEqual(EscenarioVs.Casino, EscenarioPelea.Parse("casino"));
            Assert.AreEqual(EscenarioVs.Rio, EscenarioPelea.Parse("rio"));
            Assert.AreEqual(EscenarioVs.Rio, EscenarioPelea.Parse("río"));
            Assert.AreEqual(EscenarioVs.Rio, EscenarioPelea.Parse("puente"));
            Assert.AreEqual(EscenarioVs.Terminal, EscenarioPelea.Parse("terminal"));

            Assert.IsNull(EscenarioPelea.Parse(null));
            Assert.IsNull(EscenarioPelea.Parse(""));
            Assert.IsNull(EscenarioPelea.Parse("   "));
            Assert.IsNull(EscenarioPelea.Parse("invalido"));
            Assert.IsNull(EscenarioPelea.Parse("vicuna"));
        }
    }
}
#endif
