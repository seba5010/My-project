using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using NUnit.Framework;
using VillaDelChef.Network.Transport;
using VillaDelChef.Phone.MusicProviders;

namespace VillaDelChef.Tests
{
    public class PaseYMusicaLocalEditModeTests
    {
        private const BindingFlags Oculto = BindingFlags.NonPublic | BindingFlags.Static;

        private static void Guardar(string url, string pase, DateTime cuando) =>
            typeof(OnlineRelayTransport).GetMethod("GuardarPase", Oculto).Invoke(null, new object[] { url, pase, cuando });

        private static string Leer(string url, DateTime cuando) =>
            (string)typeof(OnlineRelayTransport).GetMethod("PaseGuardado", Oculto).Invoke(null, new object[] { url, cuando });

        [TearDown]
        public void Limpiar() => OnlineRelayTransport.OlvidarPase();

        [Test]
        public void ElPaseSeReutilizaDoceMinutosYSoloEnSuServidor()
        {
            var t = new DateTime(2026, 12, 28, 10, 0, 0, DateTimeKind.Utc);
            Guardar("https://uno.test", "abc", t);
            Assert.AreEqual("abc", Leer("https://uno.test", t.AddMinutes(11)));
            Assert.IsNull(Leer("https://uno.test", t.AddMinutes(12)));
            Assert.IsNull(Leer("https://uno.test", t.AddMinutes(-1)), "Si el reloj retrocede se pide otro");
            Assert.IsNull(Leer("https://otro.test", t.AddMinutes(1)));
        }

        [Test]
        public void ElPaseRechazadoSeOlvida()
        {
            Guardar("https://uno.test", "abc", DateTime.UtcNow);
            OnlineRelayTransport.OlvidarPase();
            Assert.IsNull(Leer("https://uno.test", DateTime.UtcNow));
        }

#if UNITY_EDITOR_WIN
        [Test]
        public void LaVentanaDeMusicaSePuedePasarAWindows()
        {
            IntPtr ruta = Marshal.AllocHGlobal(8192);
            IntPtr copia = IntPtr.Zero;
            try
            {
                object dialogo = typeof(LocalMusicImportService).GetMethod("CrearDialogo", Oculto)
                    .Invoke(null, new object[] { ruta, 4096 });
                int largo = Marshal.SizeOf(dialogo.GetType());
                Assert.AreEqual(152, largo, "Tamaño de OPENFILENAMEW en 64 bits");
                copia = Marshal.AllocHGlobal(largo);
                Assert.DoesNotThrow(() => Marshal.StructureToPtr(dialogo, copia, false));
                Marshal.DestroyStructure(copia, dialogo.GetType());
            }
            finally
            {
                Marshal.FreeHGlobal(ruta);
                if (copia != IntPtr.Zero) Marshal.FreeHGlobal(copia);
            }
        }
#endif

        [Test]
        public void OpenverseNoPideMasDeVeintePorPagina()
        {
            string codigo = File.ReadAllText("Assets/_Projet/Scripts/Phone/MusicProviders/OpenverseProvider.cs");
            StringAssert.Contains("page_size=20\"", codigo);
        }
    }
}
