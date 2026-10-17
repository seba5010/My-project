#if UNITY_EDITOR
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Phone;

namespace VillaDelChef.EditorTests
{
    public class PhoneMusicTests
    {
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
