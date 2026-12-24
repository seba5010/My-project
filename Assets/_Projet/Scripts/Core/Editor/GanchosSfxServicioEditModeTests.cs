#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Managers;
using Object = UnityEngine.Object;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_SFX_SERVICIO")]
    public sealed class GanchosSfxServicioEditModeTests
    {
        [Test]
        public void PlayServiceSfx_ConClipNull_NoLanzaExcepcionNiLogError()
        {
            var errors = new List<string>();
            void Capture(string message, string stackTrace, LogType type)
            {
                if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert)
                    errors.Add(type + ": " + message);
            }

            Application.logMessageReceived += Capture;
            GameObject go = null;
            try
            {
                go = new GameObject("VDC_GanchosSfxServicio_Temp");
                var audio = go.AddComponent<AudioManager>();

                foreach (ServiceSfx tipo in Enum.GetValues(typeof(ServiceSfx)))
                {
                    Assert.DoesNotThrow(() => audio.PlayServiceSfx(tipo), $"PlayServiceSfx lanzó excepción para {tipo}");
                }
            }
            finally
            {
                Application.logMessageReceived -= Capture;
                if (go != null) Object.DestroyImmediate(go);
            }

            Assert.IsEmpty(errors, "PlayServiceSfx no debe emitir errores/logs de error cuando falta el clip: " + string.Join(" | ", errors));
        }

        [Test]
        public void ServiceSfx_CadaValorTieneNombreDeRecursoValido()
        {
            var values = (ServiceSfx[])Enum.GetValues(typeof(ServiceSfx));
            Assert.Greater(values.Length, 0, "ServiceSfx no debe estar vacío.");

            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (ServiceSfx tipo in values)
            {
                string resourceName = AudioManager.GetServiceSfxResourceName(tipo);
                Assert.IsFalse(string.IsNullOrEmpty(resourceName), $"Falta nombre de recurso para {tipo}.");
                Assert.That(resourceName, Does.StartWith("sfx_"), $"El nombre de recurso de {tipo} debe comenzar con sfx_.");
                Assert.IsTrue(seen.Add(resourceName), $"Nombre de recurso duplicado para {tipo}: {resourceName}");
            }
        }

        [Test]
        public void PlayServiceSfx_CuandoClipFalta_SegundaLlamadaNoRepiteCargaDeResources()
        {
            GameObject go = null;
            try
            {
                go = new GameObject("VDC_GanchosSfxServicio_CacheTemp");
                var audio = go.AddComponent<AudioManager>();

                audio.PlayServiceSfx(ServiceSfx.CustomerArrived);
                int loadsAfterFirst = audio.ServiceSfxResourceLoadCount;

                audio.PlayServiceSfx(ServiceSfx.CustomerArrived);
                int loadsAfterSecond = audio.ServiceSfxResourceLoadCount;

                Assert.AreEqual(1, loadsAfterFirst, "La primera llamada debe intentar cargar el recurso una sola vez.");
                Assert.AreEqual(loadsAfterFirst, loadsAfterSecond, "La segunda llamada no debe volver a cargar Resources para el mismo tipo (incluido ausente).");
            }
            finally
            {
                if (go != null) Object.DestroyImmediate(go);
            }
        }
    }
}
#endif
