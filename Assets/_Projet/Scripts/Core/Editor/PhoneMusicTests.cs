#if UNITY_EDITOR
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Phone;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    public class PhoneMusicTests
    {
#if VDC_ENABLE_STREAMING_BRIDGES // Futuro: ver IDEA_MUSICA_REACCIONES_CLIENTES.md
        [Test]
        public void SpotifyRemoteInitialStateIsDisconnected()
        {
            var go = new GameObject("SpotifyRemoteTest");
            var bridge = go.AddComponent<SpotifyRemoteBridge>();

            Assert.AreEqual(SpotifyRemoteState.Desconectado, bridge.State);
            Assert.IsFalse(bridge.HasConfiguredCredentials());

            bridge.ConfigureApiCredentials("test_client_id_123", "villadelchef://callback");
            Assert.IsTrue(bridge.HasConfiguredCredentials());
            Assert.AreEqual("test_client_id_123", bridge.GetClientId());
            Assert.AreEqual("villadelchef://callback", bridge.GetRedirectUri());

            Object.DestroyImmediate(go);
        }
#endif

        [Test]
        public void StreamingBridgeIsDisabledWhileRadioElquiIsTheOnlyMusicUi()
        {
            // R29: el codigo de Spotify/YouTube se conserva, pero desactivado tras VDC_ENABLE_STREAMING_BRIDGES.
            var bridgeType = typeof(PhoneUIController).Assembly.GetType("VillaDelChef.Phone.SpotifyRemoteBridge");
#if VDC_ENABLE_STREAMING_BRIDGES
            Assert.IsNotNull(bridgeType,
                "Con VDC_ENABLE_STREAMING_BRIDGES definido, SpotifyRemoteBridge debe volver a compilar.");
#else
            Assert.IsNull(bridgeType,
                "R29: SpotifyRemoteBridge debe permanecer desactivado mientras Radio Elqui sea la unica interfaz de musica.");
#endif
        }

        [Test]
        public void PhoneMusicUiDoesNotExposeSpotifyOrYouTube()
        {
            // R29: ninguna superficie visible del telefono debe ofrecer Spotify ni YouTube Music
            // (sin pestañas MusicTab.Spotify/YouTube, sin campos de logos ni botones hacia esos servicios).
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Static |
                                       BindingFlags.Public | BindingFlags.NonPublic |
                                       BindingFlags.DeclaredOnly;
            System.Type type = typeof(PhoneUIController);

            foreach (FieldInfo field in type.GetFields(flags))
            {
                string name = field.Name.ToLowerInvariant();
                StringAssert.DoesNotContain("spotify", name, "Campo residual de Spotify en PhoneUIController: " + field.Name);
                StringAssert.DoesNotContain("youtube", name, "Campo residual de YouTube en PhoneUIController: " + field.Name);
            }

            foreach (MethodInfo method in type.GetMethods(flags))
            {
                string name = method.Name.ToLowerInvariant();
                StringAssert.DoesNotContain("spotify", name, "Metodo residual de Spotify en PhoneUIController: " + method.Name);
                StringAssert.DoesNotContain("youtube", name, "Metodo residual de YouTube en PhoneUIController: " + method.Name);
            }

            foreach (System.Type nested in type.GetNestedTypes(flags))
            {
                Assert.AreNotEqual("MusicTab", nested.Name,
                    "La pestana multiple Spotify/YouTube/Local fue retirada: solo existe Radio Elqui.");
            }
        }

        [Test]
        public void CustomRadioInitializesCleanlyWithoutCrashing()
        {
            var go = new GameObject("CustomRadioTest");
            try
            {
                var radio = go.AddComponent<CustomRadioManager>();
                // EditMode does not invoke Awake for this runtime component.
                typeof(CustomRadioManager).GetMethod("Awake",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                    .Invoke(radio, null);
                Assert.IsNotNull(radio.MusicDirectory);
                Assert.GreaterOrEqual(radio.TrackCount, 0);
                Assert.AreEqual(0.85f, radio.Volume, 0.05f);
                radio.SetVolume(0.5f);
                Assert.AreEqual(0.5f, radio.Volume, 0.01f);
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
#endif
