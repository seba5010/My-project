using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace VillaDelChef.Phone
{
    public sealed class AndroidNowPlayingSource : IDeviceNowPlayingSource
    {
        public bool HasAccess { get; private set; }

        public void RefreshAccess()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            HasAccess = Invoke((bridge, activity) => bridge.CallStatic<bool>("hasAccess", activity));
#else
            HasAccess = false;
#endif
        }

        public Task<string> ReadAsync(CancellationToken cancellation)
        {
            string json = null;
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!cancellation.IsCancellationRequested)
            {
                // Java checks access before reading. A silent session returns playing=false.
                json = Invoke((bridge, activity) => bridge.CallStatic<string>("read", activity));
                HasAccess = json != null;
            }
#endif
            return Task.FromResult(json);
        }

        public void OpenSettings()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            Invoke((bridge, activity) =>
            {
                bridge.CallStatic("openSettings", activity);
                return true;
            });
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static T Invoke<T>(Func<AndroidJavaClass, AndroidJavaObject, T> call)
        {
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                using var bridge = new AndroidJavaClass("cl.villadelchef.radio.RadioListener");
                return call(bridge, activity);
            }
            catch (Exception) { return default; }
        }
#endif
    }
}
