#if UNITY_EDITOR
using NUnit.Framework;
using VillaDelChef.Save;

namespace VillaDelChef.EditorTests
{
    public class GuardadoNubeEditModeTests
    {
        private static string Partida(int dia, int nivel, int plata, long fecha = 1766000000)
        {
            return "{\"saveVersion\":16,\"hasStartedGame\":true,\"currentDay\":" + dia +
                   ",\"gameDay\":" + dia + ",\"level\":" + nivel + ",\"coins\":" + plata +
                   ",\"lastSaveTimestampSeconds\":" + fecha + "}";
        }

        [Test]
        public void Huella_IgnoraSoloLaHoraDelUltimoGuardado()
        {
            string a = Partida(5, 3, 1200, 1000);
            string b = Partida(5, 3, 1200, 9999);
            Assert.AreEqual(CloudSaveLogic.Huella(a), CloudSaveLogic.Huella(b));
            Assert.IsFalse(CloudSaveLogic.SonDistintas(a, b), "Mismo progreso en otro momento no es conflicto.");
        }

        [Test]
        public void SonDistintas_DetectaOtraPartidaYRechazaSinEmpezar()
        {
            string local = Partida(5, 3, 1200);
            string nube = Partida(9, 6, 4800);
            Assert.IsTrue(CloudSaveLogic.SonDistintas(local, nube));
            Assert.IsFalse(CloudSaveLogic.TienePartida("{\"currentDay\":9}"));
            Assert.IsFalse(CloudSaveLogic.SonDistintas("{\"currentDay\":9}", nube));
        }

        [Test]
        public void Snapshot_MuestraDiaNivelPlataYFecha()
        {
            var snap = CloudSaveLogic.CrearSnapshot(Partida(12, 4, 15200, 1766000000), null);
            Assert.AreEqual(12, snap.Day);
            Assert.AreEqual(4, snap.Level);
            Assert.AreEqual(15200, snap.Coins);
            StringAssert.Contains("Día 12", snap.Resumen);
            StringAssert.Contains("Nivel 4", snap.Resumen);
            StringAssert.Contains("$15.200", snap.Resumen);
            Assert.IsNotEmpty(snap.FechaTexto);
        }

        [Test]
        public void GzipBase64_SeDecodificaSinPerderElJson()
        {
            string json = Partida(7, 2, 900);
            string b64 = CloudSaveLogic.CodificarGzipBase64(json);
            Assert.AreEqual(json, CloudSaveLogic.DecodificarGzipBase64(b64));
        }

        [Test]
        public void RutaCopiaDescartada_NoPisaUnaCopiaExistente()
        {
            string basePath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "vdc_guardado_test.json");
            string ruta = CloudSaveLogic.RutaCopiaDescartada(basePath, new System.DateTimeOffset(2026, 12, 28, 12, 0, 0, System.TimeSpan.Zero), "nube");
            StringAssert.Contains(".descartada-nube-20261228-120000", ruta);
            Assert.IsFalse(System.IO.File.Exists(ruta));
        }

        [Test]
        public void MensajeFallo_AvisaSinPerderPartidaLocal()
        {
            string sinConexion = CloudSaveLogic.MensajeFallo(0, "sin_conexion");
            string conflicto = CloudSaveLogic.MensajeFallo(409, "revision_conflict");
            StringAssert.Contains("sigue en el equipo", sinConexion);
            StringAssert.Contains("Elige", conflicto);
            Assert.IsFalse(CloudSaveLogic.DebeAvisarFallo(409, "revision_conflict"));
        }

    }
}
#endif
