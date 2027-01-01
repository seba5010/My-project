#if UNITY_EDITOR
using System.IO;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Network.Registro;

namespace VillaDelChef.Core.Editor
{
    [TestFixture]
    public class RegistroErroresEditModeTests
    {
        private static Informe Nuevo(string mensaje, string pila = "en A()", int veces = 1) =>
            new Informe { message = mensaje, stack = pila, count = veces };

        [Test]
        public void Limpiar_QuitaRutasCorreosPasesYClaves()
        {
            string sucio = @"C:\Users\Juan Perez\AppData\x.cs y /home/pedro/juego y correo a.b@ejemplo.cl "
                + "eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiIxIn0.firma123 ws://192.168.1.5:8000/ws/?token=abc123 clave=secreta9";
            string limpio = RegistroLogica.Limpiar(sucio);
            foreach (string dato in new[] { "Juan", "Perez", "pedro", "a.b@", "eyJ", "192.168", "abc123", "secreta9" })
                StringAssert.DoesNotContain(dato, limpio);
            StringAssert.Contains("x.cs", limpio);
        }

        [Test]
        public void Limpiar_QuitaNombresDeAmigosYTextosDeChat()
        {
            string limpio = RegistroLogica.Limpiar("Falló el mensaje de Camila: nos vemos a las 5. Camilafeliz queda",
                new[] { "camila", "nos vemos a las 5", "yo" });
            Assert.AreEqual("Falló el mensaje de <privado>: <privado>. Camilafeliz queda", limpio);
            StringAssert.DoesNotContain("hola", RegistroLogica.Limpiar("{\"text\":\"hola a todos\",\"id\":3}"));
        }

        [Test]
        public void Huella_IgnoraNumerosYRuidoDeRedNoSeInforma()
        {
            Assert.AreEqual(RegistroLogica.Huella("Cliente 12 en 0x7fa3", "a:88"), RegistroLogica.Huella("Cliente 7 en 0x11bb", "a:90"));
            Assert.AreNotEqual(RegistroLogica.Huella("Cliente", "a"), RegistroLogica.Huella("Mesa", "a"));
            Assert.IsTrue(RegistroLogica.EsRuidoDeRed("Curl error 7: Failed to connect"));
            Assert.IsTrue(RegistroLogica.EsRuidoDeRed("Cannot connect to destination host"));
            Assert.IsFalse(RegistroLogica.EsRuidoDeRed("NullReferenceException"));
        }

        [Test]
        public void Cola_AgrupaYRespetaLosTopes()
        {
            var cola = new ColaRegistro();
            Assert.IsTrue(cola.Agregar(Nuevo("Falla 1")));
            Assert.IsFalse(cola.Agregar(Nuevo("Falla 2")));
            Assert.AreEqual(2, cola.errors[0].count);

            for (int i = 0; i < 30; i++) cola.Agregar(Nuevo("Otra " + (char)('A' + i)));
            Assert.AreEqual(RegistroLogica.MaxDistintos, cola.errors.Count, "máximo de errores distintos por sesión");

            var vieja = new ColaRegistro();
            for (int i = 0; i < 70; i++) vieja.errors.Add(Nuevo("v" + i));
            vieja.Recortar();
            Assert.AreEqual(RegistroLogica.MaxInformes, vieja.errors.Count);
            Assert.AreEqual("v20", vieja.errors[0].message, "se botan los más viejos");

            var pesada = new ColaRegistro();
            for (int i = 0; i < 4; i++) pesada.errors.Add(new Informe { message = "p" + i, previous_log = new string('x', 400000) });
            pesada.Recortar();
            Assert.AreEqual(2, pesada.errors.Count);
        }

        [Test]
        public void Cola_LoteDeVeinteYConfirmarNoPierdeLoQueSeRepitio()
        {
            var cola = new ColaRegistro();
            for (int i = 0; i < 25; i++) cola.errors.Add(Nuevo("e" + (char)('A' + i)));
            var lote = cola.Lote();
            Assert.AreEqual(RegistroLogica.TamanoLote, lote.errors.Count);
            cola.Agregar(Nuevo("eA"));
            cola.Confirmar(lote);
            Assert.AreEqual(6, cola.errors.Count);
            Assert.AreEqual(1, cola.errors[0].count);
        }

        [Test]
        public void MarcaDeSesion_SoloCierreForzadoSiSeguiaEnPrimerPlano()
        {
            Assert.IsTrue(RegistroLogica.FueCierreForzado(new MarcaSesion { abierta = true, primer_plano = true }));
            Assert.IsFalse(RegistroLogica.FueCierreForzado(new MarcaSesion { abierta = true, primer_plano = false }));
            Assert.IsFalse(RegistroLogica.FueCierreForzado(new MarcaSesion { abierta = false, primer_plano = true }));
            Assert.IsFalse(RegistroLogica.FueCierreForzado(null));
        }

        [Test]
        public void Json_UsaLosNombresDelServidor()
        {
            var lote = new ColaRegistro();
            lote.errors.Add(new Informe { message = "x", install_id = "abc", previous_log = "antes", ts = "2026-01-01T00:00:00Z" });
            string json = RegistroLogica.ArmarJson(lote);
            StringAssert.StartsWith("{\"errors\":[{\"message\":\"x\"", json);
            foreach (string campo in new[] { "stack", "scene", "client_version", "platform", "device_model", "ts", "install_id", "ram_mb",
                         "memory_mb", "resolution", "session_minutes", "game_day", "level", "previous_log", "count" })
                StringAssert.Contains("\"" + campo + "\":", json);
        }

        [Test]
        public void Apagar_BorraLaColaYLaMarca()
        {
            bool habia = PlayerPrefs.HasKey(RegistroErrores.PreferenciaActivo);
            int antes = PlayerPrefs.GetInt(RegistroErrores.PreferenciaActivo, 1);
            string carpeta = Path.Combine(Path.GetTempPath(), "vdc_registro_" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(carpeta);
            try
            {
                RegistroErrores.UsarCarpetaParaPruebas(carpeta);
                File.WriteAllText(Path.Combine(carpeta, "cola.json"), "{}");
                File.WriteAllText(Path.Combine(carpeta, "sesion.json"), "{}");
                RegistroErrores.Activo = false;
                Assert.IsFalse(RegistroErrores.Activo);
                Assert.IsEmpty(Directory.GetFiles(carpeta));
            }
            finally
            {
                RegistroErrores.UsarCarpetaParaPruebas(null);
                if (habia) PlayerPrefs.SetInt(RegistroErrores.PreferenciaActivo, antes);
                else PlayerPrefs.DeleteKey(RegistroErrores.PreferenciaActivo);
                Directory.Delete(carpeta, true);
            }
        }
    }
}
#endif
