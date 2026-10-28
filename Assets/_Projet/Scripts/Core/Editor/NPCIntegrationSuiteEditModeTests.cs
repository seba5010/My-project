#if UNITY_EDITOR
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using VillaDelChef.Customers;
using VillaDelChef.Economy;
using VillaDelChef.NPC;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_NPC_INTEGRATION")]
    public sealed class NPCIntegrationSuiteEditModeTests
    {
        [Test]
        public void VendorSchedule_BusinessHoursEvaluation()
        {
            GameObject go = new GameObject("TestVendorSchedule", typeof(VendorBuilding), typeof(VendorScheduleController));
            var schedule = go.GetComponent<VendorScheduleController>();
            schedule.openAtMinute = 370;   // 06:10
            schedule.closeAtMinute = 1200; // 20:00

            // 05:59 (359 min) -> Cerrado
            Assert.IsFalse(schedule.IsWithinHours(359), "05:59 debe estar cerrado");
            // 06:09 (369 min) -> Cerrado
            Assert.IsFalse(schedule.IsWithinHours(369), "06:09 debe estar cerrado");
            // 06:10 (370 min) -> Abierto
            Assert.IsTrue(schedule.IsWithinHours(370), "06:10 debe estar abierto");
            // 12:00 (720 min) -> Abierto
            Assert.IsTrue(schedule.IsWithinHours(720), "12:00 mediodía debe estar abierto");
            // 19:59 (1199 min) -> Abierto
            Assert.IsTrue(schedule.IsWithinHours(1199), "19:59 debe estar abierto");
            // 20:00 (1200 min) -> Cerrado
            Assert.IsFalse(schedule.IsWithinHours(1200), "20:00 debe estar cerrado");
            // 23:30 (1410 min) -> Cerrado
            Assert.IsFalse(schedule.IsWithinHours(1410), "23:30 noche debe estar cerrado");

            Object.DestroyImmediate(go);
        }

        [Test]
        public void VendorBuilding_ClosedBlocksInteraction()
        {
            GameObject go = new GameObject("TestBuilding", typeof(VendorBuilding), typeof(VendorScheduleController));
            var building = go.GetComponent<VendorBuilding>();
            var schedule = go.GetComponent<VendorScheduleController>();
            building.shopName = "Bazar Test";
            building.unlockLevelRequirement = 1;

            // Simular horario cerrado
            schedule.openAtMinute = 370;
            schedule.closeAtMinute = 1200;
            schedule.SetTrading(false);

            Assert.IsFalse(building.CanInteract, "Puesto cerrado no debe permitir interactuar para comprar");
            Assert.IsTrue(building.InteractionPrompt.Contains("Cerrado por horario") ||
                          building.InteractionPrompt.Contains("cerrado"),
                          "El prompt de interacción debe advertir cierre por horario");

            Object.DestroyImmediate(go);
        }

        [Test]
        public void Customer_PhysicsNavigationComponents()
        {
            GameObject customerGO = new GameObject("TestCustomer", typeof(CustomerController));
            var customer = customerGO.GetComponent<CustomerController>();

            // Ejecutar inicialización de física de navegación mediante reflexión o llamada directa
            var method = typeof(CustomerController).GetMethod("EnsureNavigationPhysics",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Assert.IsNotNull(method, "EnsureNavigationPhysics debe existir en CustomerController");
            method.Invoke(customer, null);

            var rb = customerGO.GetComponent<Rigidbody2D>();
            Assert.IsNotNull(rb, "CustomerController debe inicializar Rigidbody2D");
            Assert.AreEqual(RigidbodyType2D.Dynamic, rb.bodyType);
            Assert.AreEqual(0f, rb.gravityScale);
            Assert.IsTrue(rb.freezeRotation);
            Assert.AreEqual(CollisionDetectionMode2D.Continuous, rb.collisionDetectionMode);
            Assert.AreEqual(RigidbodyInterpolation2D.Interpolate, rb.interpolation);

            var circle = customerGO.GetComponent<CircleCollider2D>();
            Assert.IsNotNull(circle, "CustomerController debe poseer CircleCollider2D para los pies");
            Assert.IsFalse(circle.isTrigger, "Collider de pies debe ser físico, no trigger");

            Object.DestroyImmediate(customerGO);
        }

        [Test]
        public void MerchantAssetIntegrity_SevenCanonicalSheetsExist()
        {
            string[] merchants = { "amelia", "bruno", "elena", "lucas", "marina", "sofia", "tomas" };
            foreach (string m in merchants)
            {
                string runtimePath = $"Assets/_Projet/Generated/CharacterSprites/{m}/movimientos_rnormal_reconstructed.png";
                string aliasPath = $"Assets/_Projet/Generated/CharacterSprites/{m}/movimientos_{m}_rnormal_reconstructed.png";
                foreach (string path in new[] { runtimePath, aliasPath })
                {
                Assert.IsTrue(File.Exists(path), $"Spritesheet canónica debe existir: {path}");

                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                Assert.IsNotNull(tex, $"Texture2D debe cargar en Unity: {path}");
                Assert.AreEqual(512, tex.width, $"Ancho de {m} debe ser 512");
                Assert.AreEqual(2048, tex.height, $"Alto de {m} debe ser 2048");
                    Assert.AreEqual(64, AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().Count(),
                        $"{path} debe importar exactamente 64 sprites");

                    var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                    Assert.IsNotNull(importer, $"TextureImporter debe existir: {path}");
                    Assert.AreEqual(SpriteImportMode.Multiple, importer.spriteImportMode);
                    Assert.AreEqual(16f, importer.spritePixelsPerUnit);
                    Assert.AreEqual(FilterMode.Point, importer.filterMode);
                    Assert.AreEqual(TextureImporterCompression.Uncompressed, importer.textureCompression);
                }

                CharacterSO charSO = AssetDatabase.LoadAssetAtPath<CharacterSO>($"Assets/_Projet/Resources/Characters/{m}.asset");
                Assert.IsNotNull(charSO, $"CharacterSO debe existir: Resources/Characters/{m}.asset");

                Assert.IsNotNull(charSO.normalAnimator, $"Animator normal debe existir para {m}");
                Assert.AreEqual(64, charSO.normalMovementSprites.Length, $"CharacterSO de {m} debe enlazar 64 sprites");
                Assert.AreEqual(16, charSO.normalAnimator.animationClips.Select(clip => clip.name).Distinct().Count(),
                    $"Animator de {m} debe exponer los 16 estados canonicos");
                foreach (AnimationClip clip in charSO.normalAnimator.animationClips)
                {
                    var binding = AnimationUtility.GetObjectReferenceCurveBindings(clip)
                        .FirstOrDefault(item => item.propertyName == "m_Sprite");
                    var keys = AnimationUtility.GetObjectReferenceCurve(clip, binding);
                    Assert.AreEqual(4, keys?.Length ?? 0, $"Clip {clip.name} de {m} debe tener cuatro fotogramas");
                    Assert.IsTrue(keys.All(key => AssetDatabase.GetAssetPath(key.value) == runtimePath),
                        $"Clip {clip.name} de {m} debe apuntar a la hoja reparada");
                }

                NPCSO npcSO = AssetDatabase.LoadAssetAtPath<NPCSO>($"Assets/_Projet/Resources/NPC/npc_{m}.asset");
                Assert.IsNotNull(npcSO, $"NPCSO debe existir: Resources/NPC/npc_{m}.asset");
            }
        }

        [Test]
        public void MusicTasteTip_PreservesCanonicalRules()
        {
            var preferred = new[] { "cueca", "cumbia" };
            Assert.IsTrue(MusicTasteTipPolicy.IsGenreCompatible("Cumbia / Tradicional", preferred));
            Assert.IsFalse(MusicTasteTipPolicy.IsGenreCompatible("Metal", preferred));
            Assert.AreEqual(1500, MusicTasteTipPolicy.CalculateBonus(50000, 1.0f, 8f));
        }

        [Test]
        public void VendorSchedule_TransitionsOnClockTickAndUpdatesTradingState()
        {
            GameObject go = new GameObject("TestScheduleTransitions", typeof(VendorBuilding), typeof(VendorScheduleController));
            var schedule = go.GetComponent<VendorScheduleController>();
            schedule.openAtMinute = 370;   // 06:10
            schedule.closeAtMinute = 1200; // 20:00

            // Marcar inicializado mediante reflexión
            var initField = typeof(VendorScheduleController).GetField("initialized",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            initField.SetValue(schedule, true);

            // Estado inicial cerrado
            schedule.SetTrading(false);
            Assert.IsFalse(schedule.IsTradingOpen);

            // Simular tick a las 08:30 (510 min) -> Debe abrir
            var clockMethod = typeof(VendorScheduleController).GetMethod("ClockTick",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            clockMethod.Invoke(schedule, new object[] { 8, 30, "morning" });

            Assert.IsTrue(schedule.IsTradingOpen, "El comerciante debió abrir sus puertas en horario de mañana");

            // Simular tick a las 21:00 (1260 min) -> Debe cerrar
            clockMethod.Invoke(schedule, new object[] { 21, 0, "night" });
            Assert.IsFalse(schedule.IsTradingOpen, "El comerciante debió cerrar sus puertas fuera de horario");

            Object.DestroyImmediate(go);
        }

        [Test]
        public void WorkerController_ReleaseReservations_ClearsOrderTakingAndCleaning()
        {
            GameObject workerGO = new GameObject("TestWorker", typeof(VillaDelChef.Workers.WorkerController));
            var worker = workerGO.GetComponent<VillaDelChef.Workers.WorkerController>();

            GameObject tableGO = new GameObject("TestTable", typeof(VillaDelChef.Restaurant.Table));
            var table = tableGO.GetComponent<VillaDelChef.Restaurant.Table>();
            table.isCleaningReserved = true;
            table.isOrderTakingReserved = true;

            var tableField = typeof(VillaDelChef.Workers.WorkerController).GetField("currentlyReservedTable",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            tableField.SetValue(worker, table);

            worker.ReleaseReservations();

            Assert.IsFalse(table.isCleaningReserved, "isCleaningReserved debe liberarse al cancelar o finalizar");
            Assert.IsFalse(table.isOrderTakingReserved, "isOrderTakingReserved debe liberarse al cancelar o finalizar");
            Assert.IsNull(tableField.GetValue(worker), "currentlyReservedTable debe quedar nulo tras ReleaseReservations");

            Object.DestroyImmediate(workerGO);
            Object.DestroyImmediate(tableGO);
        }

        [Test]
        public void WorkerController_ReleaseReservations_ClearsDeliveryReserved()
        {
            GameObject workerGO = new GameObject("TestWorkerDeliveryRes", typeof(VillaDelChef.Workers.WorkerController));
            var worker = workerGO.GetComponent<VillaDelChef.Workers.WorkerController>();

            var dinerOrder = new VillaDelChef.Restaurant.Table.DinerOrderInfo();
            dinerOrder.isDeliveryReserved = true;

            var dinerField = typeof(VillaDelChef.Workers.WorkerController).GetField("currentlyReservedDinerOrder",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            dinerField.SetValue(worker, dinerOrder);

            worker.ReleaseReservations();

            Assert.IsFalse(dinerOrder.isDeliveryReserved, "isDeliveryReserved debe liberarse limpiamente al cancelar o liberar");
            Assert.IsNull(dinerField.GetValue(worker), "currentlyReservedDinerOrder debe quedar nulo tras ReleaseReservations");

            Object.DestroyImmediate(workerGO);
        }

        [Test]
        public void WorkerController_ReportBlockReason_DetectsRealChangesWithoutFalsePositives()
        {
            GameObject workerGO = new GameObject("TestWorkerBlock", typeof(VillaDelChef.Workers.WorkerController));
            var worker = workerGO.GetComponent<VillaDelChef.Workers.WorkerController>();

            worker.ReportBlockReason(VillaDelChef.Workers.BlockReason.PathBlocked, "Casilla 5,5");
            Assert.AreEqual(VillaDelChef.Workers.BlockReason.PathBlocked, worker.currentBlockReason);
            Assert.AreEqual("Casilla 5,5", worker.currentBlockContext);

            worker.ReportBlockReason(VillaDelChef.Workers.BlockReason.None, "");
            Assert.AreEqual(VillaDelChef.Workers.BlockReason.None, worker.currentBlockReason);

            Object.DestroyImmediate(workerGO);
        }
    }
}
#endif
