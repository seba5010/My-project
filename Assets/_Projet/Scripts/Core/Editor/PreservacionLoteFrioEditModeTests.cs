#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Save;

namespace VillaDelChef.EditorTests
{
    public sealed class PreservacionLoteFrioEditModeTests
    {
        private const BindingFlags InstanceFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const BindingFlags StaticFlags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        private readonly List<UnityEngine.Object> created = new List<UnityEngine.Object>();

        [TearDown]
        public void TearDown()
        {
            for (int i = created.Count - 1; i >= 0; i--)
            {
                if (created[i] != null) UnityEngine.Object.DestroyImmediate(created[i]);
            }
            created.Clear();
        }

        private T Track<T>(T obj) where T : UnityEngine.Object
        {
            created.Add(obj);
            return obj;
        }

        private static void SetInstance(Type type, object value)
        {
            FieldInfo field = type.GetField("<Instance>k__BackingField", StaticFlags)
                ?? type.GetField("_instance", StaticFlags)
                ?? type.GetField("Instance", StaticFlags);
            Assert.IsNotNull(field, $"No se encontró campo Instance en {type.Name}");
            field.SetValue(null, value);
        }

        private static object GetInstance(Type type)
        {
            FieldInfo field = type.GetField("<Instance>k__BackingField", StaticFlags)
                ?? type.GetField("_instance", StaticFlags)
                ?? type.GetField("Instance", StaticFlags);
            Assert.IsNotNull(field, $"No se encontró campo Instance en {type.Name}");
            return field.GetValue(null);
        }

        private static void SetField(object target, string name, object value)
        {
            FieldInfo field = target.GetType().GetField(name, InstanceFlags);
            Assert.IsNotNull(field, $"No se encontró campo {name} en {target.GetType().Name}");
            field.SetValue(target, value);
        }

        private static T GetField<T>(object target, string name)
        {
            FieldInfo field = target.GetType().GetField(name, InstanceFlags);
            Assert.IsNotNull(field, $"No se encontró campo {name} en {target.GetType().Name}");
            return (T)field.GetValue(target);
        }

        private static void InvokePrivate(object target, string name, params object[] args)
        {
            MethodInfo method = target.GetType().GetMethod(name, InstanceFlags);
            Assert.IsNotNull(method, $"No se encontró método {name} en {target.GetType().Name}");
            method.Invoke(target, args);
        }

        private struct TestEnv
        {
            public EditModeStaticScope Scope;
            public GameObject SaveGo;
            public GameObject InvGo;
            public GameObject ColdGo;
            public KitchenTestSaveManager Save;
            public InventoryManager Inv;
            public PreservationManager Cold;
        }

        private TestEnv CreateEnv()
        {
            var env = new TestEnv();
            env.Scope = new EditModeStaticScope(typeof(PreservationManager), typeof(InventoryManager), typeof(SaveManager));

            env.SaveGo = Track(new GameObject("Save_Test"));
            env.SaveGo.SetActive(false);
            env.Save = env.SaveGo.AddComponent<KitchenTestSaveManager>();
            SetInstance(typeof(SaveManager), env.Save);

            env.InvGo = Track(new GameObject("Inv_Test"));
            env.InvGo.SetActive(false);
            env.Inv = env.InvGo.AddComponent<InventoryManager>();
            SetInstance(typeof(InventoryManager), env.Inv);
            SetField(env.Inv, "hydratedFromSave", true); // evitar carga por defecto

            env.ColdGo = Track(new GameObject("Cold_Test"));
            env.ColdGo.SetActive(false);
            env.Cold = env.ColdGo.AddComponent<PreservationManager>();
            SetInstance(typeof(PreservationManager), env.Cold);
            // OnEnable no corre en EditMode para AddComponent; suscribir como lo haría el ciclo real.
            InvokePrivate(env.Cold, "BindInventoryEvents");
            SetField(env.Cold, "checkTimer", 0f);

            return env;
        }

        private void CleanupEnv(TestEnv env)
        {
            // Destruir primero para ejecutar OnDestroy (desuscribe eventos aislados).
            if (env.ColdGo != null) UnityEngine.Object.DestroyImmediate(env.ColdGo);
            if (env.InvGo != null) UnityEngine.Object.DestroyImmediate(env.InvGo);
            if (env.SaveGo != null) UnityEngine.Object.DestroyImmediate(env.SaveGo);
            env.Scope.Dispose();
        }

        [Test]
        public void StoreInColdStorage_GuardaAntiguedadDelLoteEnLaEntradaFria()
        {
            TestEnv env = CreateEnv();
            try
            {
                env.Inv.AddItem("ing_tomate", 2);
                var timers = GetField<Dictionary<string, float>>(env.Cold, "activePerishableTimers");
                timers["ing_tomate"] = 280f;

                bool stored = env.Cold.StoreInColdStorage("ing_tomate", 1, asFrozen: false);

                Assert.IsTrue(stored, "Debe poder guardar 1 unidad en frío.");
                var coldStorage = GetField<List<ColdStorageItemEntry>>(env.Cold, "coldStorage");
                Assert.AreEqual(1, coldStorage.Count);
                Assert.AreEqual("ing_tomate", coldStorage[0].itemID);
                Assert.AreEqual(1, coldStorage[0].amount);
                Assert.AreEqual(280f, coldStorage[0].freshnessTimerSeconds, 0.001f,
                    "La entrada fría debe conservar la antigüedad acumulada del lote.");
            }
            finally
            {
                CleanupEnv(env);
            }
        }

        [Test]
        public void RetrieveFromColdStorage_UsaAntiguedadGuardadaSiContadorCompartidoSeReseteo()
        {
            // Reproduce el bug del reporte: se guarda 1 en frío (timer 280), caduca la
            // unidad ambiental y el contador compartido se resetea a 0; al retirar el lote
            // frío NO debe salir fresco.
            TestEnv env = CreateEnv();
            try
            {
                env.Inv.AddItem("ing_tomate", 1); // quedará en inventario al retirar
                // Simula estado tras guardar en frío y luego caducar la unidad ambiental:
                // contador compartido reseteado a 0, pero la entrada fría conserva su edad.
                var timers = GetField<Dictionary<string, float>>(env.Cold, "activePerishableTimers");
                timers["ing_tomate"] = 0f;
                var coldStorage = GetField<List<ColdStorageItemEntry>>(env.Cold, "coldStorage");
                coldStorage.Add(new ColdStorageItemEntry
                {
                    itemID = "ing_tomate",
                    amount = 1,
                    isFrozen = false,
                    storedTimestampSeconds = 1000,
                    freshnessTimerSeconds = 280f
                });
                // La unidad "ambiental" ya no existe (caducó); el inventario actual está vacío.
                env.Inv.RemoveItem("ing_tomate", 1);

                // En este punto no hay stock en inventario ni contador (fue podado por evento),
                // pero sí hay stock en frío con antigüedad guardada.
                bool retrieved = env.Cold.RetrieveFromColdStorage("ing_tomate", 1);

                Assert.IsTrue(retrieved, "Debe poder retirar la unidad fría.");
                Assert.AreEqual(1, env.Inv.GetItemCount("ing_tomate"));
                Assert.IsTrue(timers.ContainsKey("ing_tomate"), "Debe restaurarse el contador del perecedero.");
                Assert.AreEqual(280f, timers["ing_tomate"], 0.001f,
                    "Al retirar debe usarse la antigüedad guardada del lote frío, no 0.");
            }
            finally
            {
                CleanupEnv(env);
            }
        }

        [Test]
        public void RetrieveFromColdStorage_TomaLaMayorEntreContadorActualYEdadFria()
        {
            TestEnv env = CreateEnv();
            try
            {
                var timers = GetField<Dictionary<string, float>>(env.Cold, "activePerishableTimers");
                timers["ing_leche"] = 50f; // contador ambiental actual menor
                var coldStorage = GetField<List<ColdStorageItemEntry>>(env.Cold, "coldStorage");
                coldStorage.Add(new ColdStorageItemEntry
                {
                    itemID = "ing_leche",
                    amount = 1,
                    isFrozen = true,
                    storedTimestampSeconds = 1000,
                    freshnessTimerSeconds = 200f
                });

                bool retrieved = env.Cold.RetrieveFromColdStorage("ing_leche", 1);

                Assert.IsTrue(retrieved);
                Assert.AreEqual(200f, timers["ing_leche"], 0.001f,
                    "Debe conservarse la mayor antigüedad (la del lote frío).");

                // Caso inverso: contador actual mayor que la edad fría guardada.
                coldStorage.Add(new ColdStorageItemEntry
                {
                    itemID = "ing_leche",
                    amount = 1,
                    isFrozen = true,
                    storedTimestampSeconds = 1000,
                    freshnessTimerSeconds = 30f
                });
                timers["ing_leche"] = 120f;
                retrieved = env.Cold.RetrieveFromColdStorage("ing_leche", 1);
                Assert.IsTrue(retrieved);
                Assert.AreEqual(120f, timers["ing_leche"], 0.001f,
                    "Si el contador actual ya es mayor, no debe retroceder.");
            }
            finally
            {
                CleanupEnv(env);
            }
        }

        [Test]
        public void RetrieveColdItemForProduction_UsaAntiguedadGuardadaDelLoteFrio()
        {
            TestEnv env = CreateEnv();
            try
            {
                var timers = GetField<Dictionary<string, float>>(env.Cold, "activePerishableTimers");
                timers["ing_palta"] = 0f; // reseteado por caducidad ambiental
                var coldStorage = GetField<List<ColdStorageItemEntry>>(env.Cold, "coldStorage");
                coldStorage.Add(new ColdStorageItemEntry
                {
                    itemID = "ing_palta",
                    amount = 1,
                    isFrozen = true,
                    storedTimestampSeconds = 1000,
                    freshnessTimerSeconds = 150f
                });

                bool ok = env.Cold.RetrieveColdItemForProduction("ing_palta", frozen: true, amount: 1);

                Assert.IsTrue(ok);
                Assert.AreEqual(150f, timers["ing_palta"], 0.001f,
                    "La retirada para producción también debe restaurar la antigüedad del lote frío.");
            }
            finally
            {
                CleanupEnv(env);
            }
        }

        [Test]
        public void ContadorHuerfano_SePodaAlLlegarStockACeroAntesDelTick()
        {
            // Bug 2 del reporte: consumir hasta 0 no podaba el contador fuera del tick;
            // si entraba stock nuevo antes del siguiente tick, heredaba antigüedad.
            TestEnv env = CreateEnv();
            try
            {
                env.Inv.AddItem("ing_leche", 1);
                var timers = GetField<Dictionary<string, float>>(env.Cold, "activePerishableTimers");
                timers["ing_leche"] = 290f;

                // En EditMode AddComponent no ejecuta OnEnable; forzamos la suscripción real
                // (equivalente al ciclo de vida) para que el evento de inventario llegue al manager.
                InvokePrivate(env.Cold, "BindInventoryEvents");

                // Consumo real por inventario (ruta fuera del tick).
                bool removed = env.Inv.RemoveItem("ing_leche", 1);

                Assert.IsTrue(removed);
                Assert.AreEqual(0, env.Inv.GetItemCount("ing_leche"));
                Assert.IsFalse(timers.ContainsKey("ing_leche"),
                    "Al llegar el stock a 0 debe podarse el contador huérfano inmediatamente (sin esperar tick).");

                // Entra stock nuevo antes del "siguiente tick": no debe heredar antigüedad.
                env.Inv.AddItem("ing_leche", 1);
                Assert.IsFalse(timers.ContainsKey("ing_leche"),
                    "El stock nuevo no debe heredar contador viejo; TickAmbientSpoilage lo inicializará en 0.");
            }
            finally
            {
                CleanupEnv(env);
            }
        }

        [Test]
        public void ContadorNoSePodaSiQuedaLoteFrioDelMismoItem()
        {
            // Seguridad: la poda por stock 0 en inventario no debe borrar la antigüedad
            // cuando aún existe lote frío (el lote frío guarda su edad en la entrada).
            TestEnv env = CreateEnv();
            try
            {
                env.Inv.AddItem("ing_tomate", 2);
                var timers = GetField<Dictionary<string, float>>(env.Cold, "activePerishableTimers");
                timers["ing_tomate"] = 120f;

                // Guardar 1 en frío (captura edad 120) y dejar 1 en inventario.
                Assert.IsTrue(env.Cold.StoreInColdStorage("ing_tomate", 1, false));

                // Consumir la unidad ambiental restante: stock inventario llega a 0,
                // pero queda lote frío.
                Assert.IsTrue(env.Inv.RemoveItem("ing_tomate", 1));
                Assert.AreEqual(0, env.Inv.GetItemCount("ing_tomate"));

                var coldStorage = GetField<List<ColdStorageItemEntry>>(env.Cold, "coldStorage");
                Assert.AreEqual(1, coldStorage.Count);
                Assert.AreEqual(120f, coldStorage[0].freshnessTimerSeconds, 0.001f,
                    "La entrada fría debe seguir teniendo la antigüedad guardada.");

                // El contador compartido puede ser podado o no; lo importante es que el
                // lote frío conserve su edad y al retirarlo se restaure.
                timers["ing_tomate"] = 0f; // simula reset por caducidad previa (caso del bug 1)
                Assert.IsTrue(env.Cold.RetrieveFromColdStorage("ing_tomate", 1));
                Assert.AreEqual(120f, timers["ing_tomate"], 0.001f,
                    "Aunque el contador compartido se haya reseteado, el lote frío debe salir con su edad guardada.");
            }
            finally
            {
                CleanupEnv(env);
            }
        }
    }
}
#endif
