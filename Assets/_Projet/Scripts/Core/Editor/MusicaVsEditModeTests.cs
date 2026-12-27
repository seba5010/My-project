using NUnit.Framework;
using UnityEngine;
using VillaDelChef.UI.Multiplayer;

namespace VillaDelChef.Core.Editor
{
    /// <summary>Pruebas de la música de Chef VS Chef: clips en Resources, duraciones, nombres, tonos y cálculo de inicio.</summary>
    public class MusicaVsEditModeTests
    {
        [TestCase("conecta_1")]
        [TestCase("conecta_2")]
        [TestCase("conecta_3")]
        public void ClipsDeTablero_ExistenEnResources(string nombre)
        {
            var clip = Resources.Load<AudioClip>("Music/VS/" + nombre);
            Assert.IsNotNull(clip, "Falta " + nombre);
            Assert.Greater(clip.length, 0f, nombre);
        }

        [TestCase("rock_1")]
        [TestCase("rock_2")]
        [TestCase("rock_3")]
        [TestCase("metal_1")]
        [TestCase("metal_2")]
        [TestCase("metal_3")]
        public void CancionesDePelea_ExistenYDuranEntre45Y60Segundos(string nombre)
        {
            var clip = Resources.Load<AudioClip>("Music/VS/" + nombre);
            Assert.IsNotNull(clip, "Falta " + nombre);
            Assert.That(clip.length, Is.InRange(45f, 60f), nombre);
        }

        [TestCase("entrada_33")]
        [TestCase("entrada_36")]
        [TestCase("entrada_38")]
        [TestCase("entrada_40")]
        public void Entradas_ExistenYDuranEntre8_1Y8_4Segundos(string nombre)
        {
            var clip = Resources.Load<AudioClip>("Music/VS/" + nombre);
            Assert.IsNotNull(clip, "Falta " + nombre);
            Assert.That(clip.length, Is.InRange(8.1f, 8.4f), nombre);
        }

        [TestCase("redoble_rock_2")]
        [TestCase("redoble_rock_3")]
        [TestCase("redoble_metal_2")]
        [TestCase("redoble_metal_3")]
        public void Redobles_ExistenYDuranEntre1_2Y2Segundos(string nombre)
        {
            var clip = Resources.Load<AudioClip>("Music/VS/" + nombre);
            Assert.IsNotNull(clip, "Falta " + nombre);
            Assert.That(clip.length, Is.InRange(1.2f, 2.0f), nombre);
        }

        [Test]
        public void NombresPorGrupoYTono_CumplenElContrato()
        {
            Assert.AreEqual("conecta_1", MusicaVs.NombreTablero(1));
            Assert.AreEqual("conecta_2", MusicaVs.NombreTablero(2));
            Assert.AreEqual("conecta_3", MusicaVs.NombreTablero(3));

            Assert.AreEqual("rock_1", MusicaVs.NombreCancion(false, 1));
            Assert.AreEqual("rock_2", MusicaVs.NombreCancion(false, 2));
            Assert.AreEqual("rock_3", MusicaVs.NombreCancion(false, 3));
            Assert.AreEqual("metal_1", MusicaVs.NombreCancion(true, 1));
            Assert.AreEqual("metal_2", MusicaVs.NombreCancion(true, 2));
            Assert.AreEqual("metal_3", MusicaVs.NombreCancion(true, 3));

            Assert.AreEqual("entrada_38", MusicaVs.NombreEntrada(false, 1));
            Assert.AreEqual("entrada_40", MusicaVs.NombreEntrada(false, 2));
            Assert.AreEqual("entrada_36", MusicaVs.NombreEntrada(false, 3));
            Assert.AreEqual("entrada_36", MusicaVs.NombreEntrada(true, 1));
            Assert.AreEqual("entrada_38", MusicaVs.NombreEntrada(true, 2));
            Assert.AreEqual("entrada_33", MusicaVs.NombreEntrada(true, 3));

            Assert.AreEqual("redoble_rock_2", MusicaVs.NombreRedoble(false, 2));
            Assert.AreEqual("redoble_rock_3", MusicaVs.NombreRedoble(false, 3));
            Assert.AreEqual("redoble_metal_2", MusicaVs.NombreRedoble(true, 2));
            Assert.AreEqual("redoble_metal_3", MusicaVs.NombreRedoble(true, 3));
        }

        [Test]
        public void AcotadoDeNumeros_FueraDeRangoSeAcota()
        {
            Assert.AreEqual("conecta_1", MusicaVs.NombreTablero(0));
            Assert.AreEqual("conecta_3", MusicaVs.NombreTablero(9));

            Assert.AreEqual("rock_1", MusicaVs.NombreCancion(false, -3));
            Assert.AreEqual("metal_3", MusicaVs.NombreCancion(true, 5));

            Assert.AreEqual("entrada_38", MusicaVs.NombreEntrada(false, 0));
            Assert.AreEqual("entrada_33", MusicaVs.NombreEntrada(true, 7));

            Assert.AreEqual("redoble_rock_2", MusicaVs.NombreRedoble(false, 0));
            Assert.AreEqual("redoble_rock_2", MusicaVs.NombreRedoble(false, 1));
            Assert.AreEqual("redoble_metal_3", MusicaVs.NombreRedoble(true, 4));
        }

        [Test]
        public void Desde_CalculaInicioConFaltaMayorIgualYMenorQueElLargo()
        {
            Assert.AreEqual(0f, MusicaVs.Desde(8.23f, 10f), 0.001f);
            Assert.AreEqual(0f, MusicaVs.Desde(8.23f, 8.23f), 0.001f);
            Assert.AreEqual(2.43f, MusicaVs.Desde(8.23f, 5.8f), 0.001f);
            Assert.AreEqual(0.4f, MusicaVs.Desde(1.5f, 1.1f), 0.001f);
            Assert.AreEqual(0f, MusicaVs.Desde(0f, 5f), 0.001f);
        }

        [Test]
        public void PrepararPelea_AlternaGrupoEntrePartidas()
        {
            var a = new GameObject("MusicaVs_A", typeof(MusicaVs)).GetComponent<MusicaVs>();
            var b = new GameObject("MusicaVs_B", typeof(MusicaVs)).GetComponent<MusicaVs>();
            var c = new GameObject("MusicaVs_C", typeof(MusicaVs)).GetComponent<MusicaVs>();
            try
            {
                a.PrepararPelea();
                b.PrepararPelea();
                c.PrepararPelea();
                Assert.AreNotEqual(a.EsMetal, b.EsMetal);
                Assert.AreEqual(a.EsMetal, c.EsMetal);
            }
            finally
            {
                Object.DestroyImmediate(a.gameObject);
                Object.DestroyImmediate(b.gameObject);
                Object.DestroyImmediate(c.gameObject);
            }
        }
    }
}
