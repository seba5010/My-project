using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Network.Contenido;
using VillaDelChef.Network.Modes;
using VillaDelChef.UI;

namespace VillaDelChef.Tests
{
    public class ContenidoRemotoEditModeTests
    {
        private const string Servidor = "http://127.0.0.1:8000";
        private string _carpeta;

        [SetUp]
        public void SetUp()
        {
            _carpeta = Path.Combine(Path.GetTempPath(), "vdc_contenido_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_carpeta);
            ContenidoRemoto.UsarCarpetaParaPruebas(_carpeta);
        }

        [TearDown]
        public void TearDown()
        {
            ContenidoRemoto.UsarCarpetaParaPruebas(null);
            if (Directory.Exists(_carpeta)) Directory.Delete(_carpeta, true);
        }

        /// <summary>Solo la cabecera PNG: la revisión no decodifica la imagen.</summary>
        private ArchivoRemoto Png(string ruta, int ancho, int alto)
        {
            var datos = new byte[32];
            new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13, 0x49, 0x48, 0x44, 0x52 }.CopyTo(datos, 0);
            datos[18] = (byte)(ancho >> 8); datos[19] = (byte)ancho;
            datos[22] = (byte)(alto >> 8); datos[23] = (byte)alto;
            File.WriteAllBytes(ruta, datos);
            return new ArchivoRemoto { url = "/media/contenido/a.png", bytes = datos.Length, sha256 = ContenidoLogica.Sha256(ruta) };
        }

        private static string Hash(char c) => new string(c, 64);

        private static string Json(string extra = "") =>
            "{\"revision\":3,\"version_minima\":\"0.1.0\",\"vs_activo\":false,\"ciudad_activa\":true," + extra +
            "\"escenarios\":[{\"codigo\":\"feria-de-noche\",\"nombre\":\"<b>LA FERIA</b>\",\"orden\":1,\"publico\":false," +
            "\"dia\":{\"url\":\"/media/contenido/d.png\",\"sha256\":\"" + Hash('a') + "\",\"bytes\":100},\"noche\":null}]," +
            "\"novedades\":[{\"codigo\":\"navidad\",\"titulo\":\"Hola\",\"texto\":\"Texto\",\"desde\":\"2020-01-01T00:00:00Z\",\"hasta\":null,\"imagen\":null}]}";

        [Test]
        public void HashMaloSeRechaza()
        {
            string ruta = Path.Combine(_carpeta, "a.tmp");
            var archivo = Png(ruta, 1600, 760);
            Assert.IsTrue(ContenidoLogica.ValidarDescarga(ruta, archivo, true));
            archivo.sha256 = Hash('0');
            Assert.IsFalse(ContenidoLogica.ValidarDescarga(ruta, archivo, true));
        }

        [Test]
        public void MedidasOTamanoMalosSeRechazan()
        {
            string ruta = Path.Combine(_carpeta, "a.tmp");
            var chico = Png(ruta, 1600, 759);
            Assert.IsFalse(ContenidoLogica.ValidarDescarga(ruta, chico, true));
            var grande = Png(ruta, 1025, 100);
            Assert.IsFalse(ContenidoLogica.ValidarDescarga(ruta, grande, false));
            var bueno = Png(ruta, 1024, 1024);
            Assert.IsTrue(ContenidoLogica.ValidarDescarga(ruta, bueno, false));
            bueno.bytes++;
            Assert.IsFalse(ContenidoLogica.ValidarDescarga(ruta, bueno, false));
        }

        [TestCase("/media/../secreto.png")]
        [TestCase("/media/%2e%2e/secreto.png")]
        [TestCase("/media/%252e%252e/secreto.png")]
        [TestCase("/media\\secreto.png")]
        [TestCase("media/relativa.png")]
        [TestCase("file:///c:/secreto.png")]
        [TestCase("http://otro.example/a.png")]
        [TestCase("//otro.example/a.png")]
        [TestCase("http://127.0.0.1:9000/a.png")]
        [TestCase("https://127.0.0.1:8000/a.png")]
        [TestCase("http://127.0.0.1:8000@otro.example/a.png")]
        public void DireccionPeligrosaUOtroServidorSeRechaza(string url)
        {
            Assert.IsFalse(ContenidoLogica.ResolverUrl(Servidor, url, out _));
        }

        [Test]
        public void DireccionDelMismoServidorSeAcepta()
        {
            Assert.IsTrue(ContenidoLogica.ResolverUrl(Servidor, "/media/contenido/a.png", out string url));
            Assert.AreEqual(Servidor + "/media/contenido/a.png", url);
            Assert.IsTrue(ContenidoLogica.ResolverUrl(Servidor, url, out _));
        }

        [Test]
        public void ManifiestoRotoNoReemplazaAlBueno()
        {
            Assert.IsTrue(ContenidoRemoto.VsActivo, "sin respuesta del servidor vale true");
            Assert.IsTrue(ContenidoRemoto.CiudadActiva);
            Assert.IsTrue(ContenidoRemoto.Aplicar(Json(), "\"1\"", Servidor));
            Assert.IsFalse(ContenidoRemoto.Aplicar("<html>error</html>", "", Servidor));
            Assert.IsFalse(ContenidoRemoto.Aplicar("{}", "", Servidor));
            Assert.IsFalse(ContenidoRemoto.Aplicar("{\"revision\":1,\"escenarios\":[}", "", Servidor));
            Assert.IsFalse(ContenidoRemoto.VsActivo);
            Assert.IsTrue(ContenidoRemoto.CiudadActiva);

            ContenidoRemoto.UsarCarpetaParaPruebas(_carpeta); // como al volver a abrir el juego
            Assert.IsFalse(ContenidoRemoto.VsActivo);
            Assert.AreEqual(1, ContenidoRemoto.Novedades().Count);
        }

        [Test]
        public void CamposDesconocidosSeIgnoranYElTextoQuedaPlano()
        {
            Assert.IsTrue(ContenidoLogica.Leer(Json("\"algo_nuevo\":{\"x\":1},"), out var m));
            Assert.AreEqual(1, m.escenarios.Count);
            Assert.IsNull(m.escenarios[0].noche);
            Assert.IsFalse(m.escenarios[0].publico);
            Assert.IsNull(m.novedades[0].imagen);
        }

        [Test]
        public void ElLimiteDeEspacioYLaLimpiezaSoloTocanLaCarpetaDeImagenes()
        {
            var m = new ManifiestoContenido();
            foreach (char c in "abc")
                m.escenarios.Add(new EscenarioRemotoDto { codigo = "esc-" + c, dia = new ArchivoRemoto { url = "/a", bytes = 40, sha256 = Hash(c) } });
            var plan = ContenidoLogica.Planificar(m, 100);
            Assert.AreEqual(2, plan.Count);

            string imagenes = Path.Combine(_carpeta, "imagenes");
            Directory.CreateDirectory(imagenes);
            string queda = Path.Combine(imagenes, ContenidoLogica.NombreArchivo(plan[0].Archivo));
            string sobra = Path.Combine(imagenes, Hash('f') + ".img");
            string fuera = Path.Combine(_carpeta, "leidas.json");
            File.WriteAllText(queda, "x");
            File.WriteAllText(sobra, "x");
            File.WriteAllText(fuera, "x");
            ContenidoLogica.Limpiar(imagenes, plan);
            Assert.IsTrue(File.Exists(queda));
            Assert.IsFalse(File.Exists(sobra));
            Assert.IsTrue(File.Exists(fuera));
        }

        [Test]
        public void LosDosLadosEligenElMismoEscenario()
        {
            string[] anfitrion = { "uno:aa", "dos:bb", "tres:cc" };
            string[] invitado = { "tres:cc", "uno:aa", "dos:otro-hash" };
            string[] comunes = ContenidoLogica.Compartidos(anfitrion, invitado);
            CollectionAssert.AreEqual(new[] { "uno:aa", "tres:cc" }, comunes);
            var vistos = new HashSet<int>();
            for (int semilla = 1; semilla <= 300; semilla++)
            {
                int indice = EscenarioPelea.ElegirIndice(semilla, comunes.Length);
                Assert.AreEqual(indice, EscenarioPelea.ElegirIndice(semilla, comunes.Length));
                Assert.That(indice, Is.InRange(0, 8));
                vistos.Add(indice);
            }
            Assert.AreEqual(9, vistos.Count, "salen los 7 y los dos compartidos");
        }

        [Test]
        public void RivalConVersionViejaUsaSoloLosSiete()
        {
            Assert.IsEmpty(ContenidoLogica.Compartidos(new[] { "uno:aa" }, null));
            for (int semilla = 1; semilla <= 100; semilla++)
                Assert.AreEqual((int)EscenarioPelea.Elegir(semilla), EscenarioPelea.ElegirIndice(semilla, 0));
        }

        [Test]
        public void ElManifiestoSeVuelveAPedirALosTreintaMinutos()
        {
            var ahora = new DateTime(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);
            Assert.IsTrue(ContenidoLogica.TocaConsultar(0, ahora));
            Assert.IsFalse(ContenidoLogica.TocaConsultar(ahora.AddMinutes(-29).Ticks, ahora));
            Assert.IsTrue(ContenidoLogica.TocaConsultar(ahora.AddMinutes(-30).Ticks, ahora));
            Assert.IsTrue(ContenidoLogica.TocaConsultar(ahora.AddHours(1).Ticks, ahora), "reloj atrasado");
        }

        [Test]
        public void LasNovedadesSinLeerSeCuentanHastaAbrirlas()
        {
            Assert.AreEqual(0, ContenidoRemoto.NovedadesSinLeer());
            Assert.IsTrue(ContenidoRemoto.Aplicar(Json(), "", Servidor));
            Assert.AreEqual(1, ContenidoRemoto.NovedadesSinLeer());
            ContenidoRemoto.MarcarLeidas(ContenidoRemoto.Novedades());
            Assert.AreEqual(0, ContenidoRemoto.NovedadesSinLeer());
        }

        [Test]
        public void ElAvisoDelServidorSaleUnaVezPorTexto()
        {
            var go = new GameObject("AvisoPrueba");
            var aviso = go.AddComponent<AvisoSocialUI>();
            try
            {
                aviso.LimpiarEstadoPruebas();
                Assert.IsFalse(aviso.MostrarAvisoServidor(""));
                Assert.IsTrue(aviso.MostrarAvisoServidor("Volvemos a las 8."));
                Assert.IsFalse(aviso.MostrarAvisoServidor("Volvemos a las 8."));
                Assert.IsTrue(aviso.MostrarAvisoServidor("Ya volvimos."));
            }
            finally
            {
                aviso.LimpiarEstadoPruebas();
                UnityEngine.Object.DestroyImmediate(go);
                var canvas = GameObject.Find("AvisoSocial_Canvas");
                if (canvas != null) UnityEngine.Object.DestroyImmediate(canvas);
            }
        }

        [Test]
        public void ComparaVersiones()
        {
            Assert.Greater(ContenidoLogica.CompararVersiones("1.10.0", "1.9.9"), 0);
            Assert.Less(ContenidoLogica.CompararVersiones("0.9", "1.0.0"), 0);
            Assert.AreEqual(0, ContenidoLogica.CompararVersiones("1.0", "1.0.0"));
            Assert.AreEqual(0, ContenidoLogica.CompararVersiones("", "0"));
        }
    }
}
