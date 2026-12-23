#if UNITY_EDITOR
using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Phone;
using VillaDelChef.UI;
using VillaDelChef.UI.Music;
using Object = UnityEngine.Object;

namespace VillaDelChef.EditorTests
{
    public sealed class AuditR34Probe : ScriptableObject
    {
        public Action Record;
        public void Device() => Record();
        public void Scale(float scale) => Record();
        public void Track(string title, string artist, string genre) => Record();
        public void Delivery(string item, int quantity) => Record();
    }


    public sealed class AuditR34NuevosEditModeTests
    {
        [TestCase(typeof(UIFontHelper), "OnTextScaleChanged", "PublishTextScaleChanged", "Scale", 1.2f)]
        [TestCase(typeof(InGameMusicJukeboxUI), "OnTrackSwitched", "PublishTrackSwitched", "Track", "Sol", "Ana", "Jazz")]
        [TestCase(typeof(GameEvents), "OnPhoneShopDelivered", "TriggerPhoneShopDelivered", "Delivery", "pan", 3)]
        [TestCase(typeof(DeviceNowPlayingService), "Changed", "NotifyChanged", "Device")]
        public void OmiteDestruidosYAislaFallos(Type owner, string eventName, string methodName,
            string callback, params object[] args)
        {
            const BindingFlags flags = BindingFlags.Static | BindingFlags.Instance |
                                       BindingFlags.Public | BindingFlags.NonPublic;
            var field = owner.GetField(eventName, flags);
            var publish = owner.GetMethod(methodName, flags);
            Assert.NotNull(field);
            Assert.NotNull(publish);
            GameObject host = null;
            var probe = ScriptableObject.CreateInstance<AuditR34Probe>();
            try
            {
                object source = null;
                if (!field.IsStatic)
                {
                    host = new GameObject(eventName);
                    host.SetActive(false); // Sin lectura del dispositivo.
                    source = host.AddComponent(owner);
                }
                int stale = 0, failures = 0, received = 0;
                probe.Record = () => stale++;
                var destroyed = Delegate.CreateDelegate(field.FieldType, probe, callback);
                Object.DestroyImmediate(probe);
                Action fail = () => { failures++; throw new InvalidOperationException("R34"); };
                Action accept = () => received++;
                Delegate Adapt(Action action)
                {
                    if (field.FieldType == typeof(Action)) return action;
                    if (field.FieldType == typeof(Action<float>)) return new Action<float>(x => action());
                    if (field.FieldType == typeof(Action<string, int>)) return new Action<string, int>((x, y) => action());
                    return new Action<string, string, string>((x, y, z) => action());
                }

                object previous = field.GetValue(source);
                try
                {
                    field.SetValue(source, Delegate.Combine(destroyed, Adapt(fail), Adapt(accept)));
                    publish.Invoke(source, args);
                    Assert.AreEqual(0, stale);
                    Assert.AreEqual(1, failures);
                    Assert.AreEqual(1, received);
                }
                finally { field.SetValue(source, previous); }
            }
            finally
            {
                if (probe != null) Object.DestroyImmediate(probe);
                if (host != null) Object.DestroyImmediate(host);
            }
        }
    }
}
#endif
