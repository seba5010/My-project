#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Save;

namespace VillaDelChef.EditorTests
{
    // Leer los campos directamente evita que un getter busque o cree gestores en la escena.
    internal sealed class EditModeStaticScope : IDisposable
    {
        private const BindingFlags Flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private readonly Dictionary<FieldInfo, object> previous = new Dictionary<FieldInfo, object>();
        private readonly List<Action> restoreCollections = new List<Action>();

        public EditModeStaticScope(params Type[] managers)
        {
            foreach (Type type in managers) Capture(InstanceField(type));
            // Los eventos disparados por el fixture no deben llegar a los gestores de la escena.
            IsolateEvents(typeof(GameEvents));
        }

        public void IsolateEvents(Type type)
        {
            foreach (var evt in type.GetEvents(Flags))
            {
                var field = type.GetField(evt.Name, Flags);
                if (field != null && !field.IsInitOnly && typeof(Delegate).IsAssignableFrom(field.FieldType))
                    Capture(field);
            }
        }

        public static FieldInfo InstanceField(Type type) =>
            type.GetField("<Instance>k__BackingField", Flags) ?? type.GetField("_instance", Flags)
            ?? type.GetField("instance", Flags) ?? type.GetField("Instance", Flags)
            ?? throw new MissingFieldException(type.FullName, "Instance");

        private void Capture(FieldInfo field)
        {
            previous.Add(field, field.GetValue(null));
            field.SetValue(null, null);
        }

        public void IsolateActors()
        {
            Capture(typeof(KitchenActor).GetField("<Selected>k__BackingField", Flags));
            Isolate(KitchenActor.ActiveActors);
            Isolate((HashSet<KitchenActor>)typeof(KitchenActor).GetField("suspendedCarriers", Flags).GetValue(null));
        }

        public void Isolate<T>(ICollection<T> collection)
        {
            var snapshot = new List<T>(collection);
            collection.Clear();
            restoreCollections.Add(() =>
            {
                collection.Clear();
                foreach (var item in snapshot) collection.Add(item);
            });
        }

        public void Dispose()
        {
            foreach (var restore in restoreCollections) restore();
            foreach (var entry in previous) entry.Key.SetValue(null, entry.Value);
            restoreCollections.Clear();
            previous.Clear();
        }
    }

    internal sealed class KitchenTestSaveManager : SaveManager
    {
        public override SaveData CurrentSave { get; set; } = new SaveData();
        public override SaveData SaveData => CurrentSave;
        public override void MarkDirty() => isSaveDirty = true;
    }
}
#endif
