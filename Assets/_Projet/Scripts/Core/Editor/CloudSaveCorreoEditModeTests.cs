#if UNITY_EDITOR
using NUnit.Framework;
using VillaDelChef.Save;

namespace VillaDelChef.Core.Editor
{
    public sealed class CloudSaveCorreoEditModeTests
    {
        [Test]
        public void DireccionSeguraParaClave_AceptaHttpsYLocales()
        {
            Assert.IsTrue(CloudSaveLogic.EsDireccionSeguraParaClave("https://api.ejemplo.cl"));
            Assert.IsTrue(CloudSaveLogic.EsDireccionSeguraParaClave("HTTPS://api.ejemplo.cl/save"));
            Assert.IsTrue(CloudSaveLogic.EsDireccionSeguraParaClave("http://localhost:8000"));
            Assert.IsTrue(CloudSaveLogic.EsDireccionSeguraParaClave("http://127.0.0.1:8000"));
            Assert.IsTrue(CloudSaveLogic.EsDireccionSeguraParaClave("http://10.0.0.5:8000"));
            Assert.IsTrue(CloudSaveLogic.EsDireccionSeguraParaClave("http://192.168.1.20:8000"));
            Assert.IsTrue(CloudSaveLogic.EsDireccionSeguraParaClave("http://172.16.0.1"));
            Assert.IsTrue(CloudSaveLogic.EsDireccionSeguraParaClave("http://172.31.255.255"));
        }

        [Test]
        public void DireccionSeguraParaClave_RechazaHttpPublicoOVacio()
        {
            Assert.IsFalse(CloudSaveLogic.EsDireccionSeguraParaClave("http://example.com"));
            Assert.IsFalse(CloudSaveLogic.EsDireccionSeguraParaClave("http://8.8.8.8"));
            Assert.IsFalse(CloudSaveLogic.EsDireccionSeguraParaClave("http://172.15.0.1"));
            Assert.IsFalse(CloudSaveLogic.EsDireccionSeguraParaClave("http://172.32.0.1"));
            Assert.IsFalse(CloudSaveLogic.EsDireccionSeguraParaClave(""));
            Assert.IsFalse(CloudSaveLogic.EsDireccionSeguraParaClave(null));
            Assert.IsFalse(CloudSaveLogic.EsDireccionSeguraParaClave("ftp://localhost"));
        }
    }
}
#endif
