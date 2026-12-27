#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Characters;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// VDC-L3-07 (GDD §17 / UAT-052): contrato de los 4 Milagros canónicos del GDD §17.2,
    /// ciclo completo disponible -> activo -> fatiga -> recarga -> disponible, bloqueo de
    /// otro Milagro durante la fatiga, estado visible en el botón del HUD sin placeholders
    /// blancos (R27), mensaje del mentor con el nombre configurable y desbloqueo por hazaña
    /// usando solo datos del restaurante (sin ciudad).
    /// Solo API pública; SaveManager simulado según R19.
    /// </summary>
    [Category("VDC_L3_MIRACLES")]
    public class MiraclesEditModeTests
    {
        private static readonly string[] CanonicalMiracleIds =
        {
            "milagro_enfoque_total",
            "milagro_manos_rapidas",
            "milagro_tiempo_lento",
            "milagro_servicio_impecable"
        };

        private class MockSaveManager : SaveManager
        {
            private SaveData data = new SaveData();
            public override SaveData CurrentSave { get => data; set => data = value; }
            public override SaveData SaveData => data;
            public override void MarkDirty() { isSaveDirty = true; }
        }

        private GameObject saveGO;
        private MockSaveManager save;
        private GameObject managerGO;
        private MiracleManager manager;
        private GameObject hudButtonGO;
        private MiracleHUDButton hudButton;
        private readonly List<MiracleSO> created = new List<MiracleSO>();

        [SetUp]
        public void SetUp()
        {
            MiracleManager.SetInstanceForTesting(null);

            saveGO = new GameObject("MiraclesTest_Save");
            save = saveGO.AddComponent<MockSaveManager>();
            SetSaveInstance(save);

            managerGO = new GameObject("MiraclesTest_Manager");
            manager = managerGO.AddComponent<MiracleManager>();
            MiracleManager.SetInstanceForTesting(manager);
            manager.LoadMiraclesFromResources();
            Time.timeScale = 1f;
        }

        [TearDown]
        public void TearDown()
        {
            if (hudButtonGO != null) Object.DestroyImmediate(hudButtonGO);
            hudButton = null;
            MiracleManager.SetInstanceForTesting(null);
            if (managerGO != null) Object.DestroyImmediate(managerGO);
            SetSaveInstance(null);
            if (saveGO != null) Object.DestroyImmediate(saveGO);
            foreach (MiracleSO so in created)
            {
                if (so != null) Object.DestroyImmediate(so);
            }
            created.Clear();
            Time.timeScale = 1f;
        }

        private static void SetSaveInstance(SaveManager value)
        {
            FieldInfo field = typeof(SaveManager).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic);
            if (field != null) field.SetValue(null, value);
        }

        private static MiracleSO LoadCanonical(string id)
        {
            MiracleSO[] all = Resources.LoadAll<MiracleSO>("Miracles");
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].miracleID == id) return all[i];
            }
            return null;
        }

        private MiracleSO CreateRuntimeMiracle(string id, Sprite icon = null)
        {
            MiracleSO so = ScriptableObject.CreateInstance<MiracleSO>();
            so.miracleID = id;
            so.miracleName = id;
            so.duration = 15f;
            so.cooldown = 60f;
            so.fatigueDuration = 5f;
            so.miraclePointsCost = 0;
            so.icon = icon;
            created.Add(so);
            manager.allMiracles.Add(so);
            return so;
        }

        private MiracleHUDButton CreateHudButton()
        {
            hudButtonGO = new GameObject("MiraclesTest_HUDButton",
                typeof(RectTransform), typeof(CanvasGroup), typeof(Image), typeof(Button));
            hudButton = hudButtonGO.AddComponent<MiracleHUDButton>();

            GameObject iconGO = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconGO.transform.SetParent(hudButtonGO.transform, false);
            hudButton.iconImage = iconGO.GetComponent<Image>();

            GameObject labelGO = new GameObject("Label", typeof(RectTransform), typeof(Text));
            labelGO.transform.SetParent(hudButtonGO.transform, false);
            hudButton.buttonText = labelGO.GetComponent<Text>();

            hudButton.buttonImage = hudButtonGO.GetComponent<Image>();
            hudButton.button = hudButtonGO.GetComponent<Button>();
            return hudButton;
        }

        [Test]
        public void CanonicalCatalog_HasFourGddMiracles_WithDurationCooldownFatigueAndFeat()
        {
            foreach (string id in CanonicalMiracleIds)
            {
                MiracleSO miracle = LoadCanonical(id);
                Assert.IsNotNull(miracle, $"Falta el MiracleSO canónico '{id}' en Resources/Miracles");

                Assert.Greater(miracle.duration, 0f, $"{id}: duración positiva");
                Assert.Greater(miracle.cooldown, 0f, $"{id}: recarga positiva");
                Assert.Greater(miracle.fatigueDuration, 0f, $"{id}: debe existir fatiga");
                Assert.LessOrEqual(miracle.fatigueDuration, 10f,
                    $"{id}: fatiga breve (GDD §17.2), nunca una penalización larga");
                Assert.AreNotEqual(MiracleSO.MiracleFeat.Ninguna, miracle.unlockFeat,
                    $"{id}: el set inicial se desbloquea por hazaña (plan §9.7)");
                Assert.Greater(miracle.unlockFeatTarget, 0, $"{id}: objetivo de hazaña");
                Assert.AreEqual(0, miracle.miraclePointsCost,
                    $"{id}: las hazañas no gastan puntos de milagro");
            }
        }

        [Test]
        public void CanonicalMiracles_HaveDistinctGddEffects()
        {
            MiracleSO enfoque = LoadCanonical("milagro_enfoque_total");
            MiracleSO manos = LoadCanonical("milagro_manos_rapidas");
            MiracleSO tiempo = LoadCanonical("milagro_tiempo_lento");
            MiracleSO servicio = LoadCanonical("milagro_servicio_impecable");
            Assert.IsNotNull(enfoque);
            Assert.IsNotNull(manos);
            Assert.IsNotNull(tiempo);
            Assert.IsNotNull(servicio);

            Assert.Greater(manos.cookSpeedMultiplier, 1f, "Manos Rápidas acelera la cocina");
            Assert.Greater(enfoque.cookSpeedMultiplier, 1f, "Enfoque Total acelera la preparación");
            Assert.Greater(enfoque.criticalChance, 0f, "Enfoque Total mejora la precisión (platos perfectos)");
            Assert.Less(tiempo.customerPatienceDecayMultiplier, 1f,
                "Tiempo Lento reduce el desgaste de paciencia");
            Assert.Greater(servicio.moveSpeedMultiplier, 1f, "Servicio Impecable acelera la atención");
            Assert.Greater(servicio.reputationMultiplier, 1f, "Servicio Impecable mejora la reputación");

            Assert.Greater(tiempo.cooldown, manos.cooldown,
                "Un milagro más potente exige una recarga más larga (GDD §17.2)");
        }

        [Test]
        public void FullCycle_AvailableActiveFatigueCooldownAvailable()
        {
            MiracleSO miracle = LoadCanonical("milagro_manos_rapidas");
            Assert.IsNotNull(miracle);
            Assert.IsTrue(manager.TryUnlockMiracle(miracle.miracleID));

            Assert.AreEqual(MiracleManager.MiracleCycleState.Normal, manager.CurrentCycleState);

            Assert.IsTrue(manager.TryActivateMiracle(miracle.miracleID));
            Assert.AreEqual(MiracleManager.MiracleCycleState.Active, manager.CurrentCycleState);
            Assert.IsTrue(manager.IsOnCooldown(miracle.miracleID),
                "La recarga comienza al activarse (GDD §17.1)");

            manager.ForceEndActiveForTesting();
            Assert.IsTrue(manager.IsInFatigue);
            Assert.Greater(manager.GetFatigueRemaining(), 0f);
            Assert.IsNotNull(manager.GetFatigueMiracle());
            Assert.AreEqual(miracle.miracleID, manager.GetFatigueMiracle().miracleID);
            Assert.AreEqual(MiracleManager.MiracleCycleState.Fatigue, manager.CurrentCycleState);

            manager.ForceEndFatigueForTesting();
            Assert.AreEqual(MiracleManager.MiracleCycleState.Cooldown, manager.CurrentCycleState);

            manager.AdvanceCooldowns(miracle.cooldown + 1f);
            Assert.AreEqual(MiracleManager.MiracleCycleState.Normal, manager.CurrentCycleState);
            Assert.IsTrue(manager.TryActivateMiracle(miracle.miracleID),
                "Al terminar la recarga el milagro vuelve a estar disponible");
        }

        [Test]
        public void CannotActivateAnotherMiracle_DuringFatigue()
        {
            Assert.IsTrue(manager.TryUnlockMiracle("milagro_enfoque_total"));
            Assert.IsTrue(manager.TryUnlockMiracle("milagro_tiempo_lento"));

            Assert.IsTrue(manager.TryActivateMiracle("milagro_enfoque_total"));
            manager.ForceEndActiveForTesting();
            Assert.IsTrue(manager.IsInFatigue);

            Assert.IsFalse(manager.TryActivateMiracle("milagro_tiempo_lento"),
                "Durante la fatiga no se puede activar otro Milagro (GDD §17.1)");
            Assert.IsFalse(manager.IsMiracleActive);

            manager.ForceEndFatigueForTesting();
            Assert.IsTrue(manager.TryActivateMiracle("milagro_tiempo_lento"),
                "Sin fatiga, otro milagro fuera de recarga sí puede usarse");
        }

        [Test]
        public void HudButton_ShowsAvailableActiveFatigueAndCooldown_AndHidesNullIcon()
        {
            MiracleSO miracle = LoadCanonical("milagro_manos_rapidas");
            Assert.IsNotNull(miracle);
            Assert.IsTrue(manager.TryUnlockMiracle(miracle.miracleID));
            Assert.IsTrue(manager.EquipMiracle(miracle.miracleID));

            CreateHudButton();

            hudButton.RefreshStateFromManager();
            Assert.IsTrue(hudButton.button.interactable, "Disponible: el botón debe poder pulsarse");
            StringAssert.Contains(miracle.miracleName, hudButton.buttonText.text);
            Assert.IsTrue(hudButton.iconImage.enabled, "El ícono canónico existe y debe mostrarse");

            Assert.IsTrue(manager.TryActivateMiracle(miracle.miracleID));
            hudButton.RefreshStateFromManager();
            Assert.IsFalse(hudButton.button.interactable, "Activo: no se puede reactivar");
            StringAssert.Contains(miracle.miracleName, hudButton.buttonText.text);

            manager.ForceEndActiveForTesting();
            hudButton.RefreshStateFromManager();
            Assert.IsFalse(hudButton.button.interactable, "Fatiga: no se puede activar otro");
            StringAssert.Contains("Fatiga", hudButton.buttonText.text);

            manager.ForceEndFatigueForTesting();
            hudButton.RefreshStateFromManager();
            Assert.IsFalse(hudButton.button.interactable, "Recarga: todavía no está disponible");
            StringAssert.Contains("Recarga", hudButton.buttonText.text);

            manager.AdvanceCooldowns(miracle.cooldown + 1f);
            hudButton.RefreshStateFromManager();
            Assert.IsTrue(hudButton.button.interactable);
            StringAssert.Contains(miracle.miracleName, hudButton.buttonText.text);

            // R27: un milagro sin ícono nunca deja un cuadro blanco.
            MiracleSO noIcon = CreateRuntimeMiracle("m_test_sin_icono");
            Assert.IsTrue(manager.TryUnlockMiracle(noIcon.miracleID));
            manager.SetEquippedMiracleForTesting(noIcon.miracleID);
            hudButton.RefreshStateFromManager();
            Assert.IsFalse(hudButton.iconImage.enabled, "R27: sin sprite, Image.enabled debe ser false");
        }

        [Test]
        public void MentorTeachingMessage_UsesConfigurableMentorName()
        {
            MiracleSO miracle = LoadCanonical("milagro_tiempo_lento");
            Assert.IsNotNull(miracle);

            string message = HUDController.BuildFirstMiracleTeachingMessage(miracle);
            StringAssert.StartsWith(TutorialManager.MentorName + ":", message,
                "El mentor debe tomarse del valor configurable, no de un nombre fijo");
            StringAssert.Contains(miracle.miracleName, message);
            StringAssert.Contains("fatiga", message.ToLowerInvariant());
            StringAssert.Contains("recarga", message.ToLowerInvariant());

            string fallback = HUDController.BuildFirstMiracleTeachingMessage(null);
            StringAssert.StartsWith(TutorialManager.MentorName + ":", fallback);
        }

        [Test]
        public void FeatUnlocks_AllFourCanonical_UsingOnlyRestaurantSaveData()
        {
            // Datos que se consiguen sin salir de 02_Restaurant: clientes, recetas y nivel.
            save.CurrentSave.customersServedTotal = 50;
            save.CurrentSave.unlockedRecipes = new List<string> { "r1", "r2", "r3", "r4", "r5", "r6" };
            save.CurrentSave.level = 8;

            List<string> newlyUnlocked = manager.EvaluateFeatUnlocks();

            foreach (string id in CanonicalMiracleIds)
            {
                Assert.IsTrue(manager.IsUnlocked(id),
                    $"{id} debe desbloquearse sin salir del restaurante ni abrir la ciudad");
            }
            CollectionAssert.IsSubsetOf(CanonicalMiracleIds, newlyUnlocked);
            Assert.AreEqual(0, manager.GetMiraclePoints(), "Las hazañas no gastan puntos");
        }

        [Test]
        public void EquipAndPoints_PersistInExistingSaveDataFields()
        {
            MiracleSO miracle = LoadCanonical("milagro_enfoque_total");
            Assert.IsNotNull(miracle);

            Assert.IsTrue(manager.TryUnlockMiracle(miracle.miracleID));
            manager.AddMiraclePoints(42);
            Assert.IsTrue(manager.EquipMiracle(miracle.miracleID));
            manager.SaveMiracleData();

            Assert.AreEqual(42, save.CurrentSave.miraclePoints);
            Assert.AreEqual(miracle.miracleID, save.CurrentSave.equippedMiracleID);
            CollectionAssert.Contains(save.CurrentSave.unlockedMiracles, miracle.miracleID);
        }

        [Test]
        public void TiempoLento_Canonical_SlowsPatience_WithoutTouchingTimeScale()
        {
            Time.timeScale = 1f;
            Assert.IsTrue(manager.TryUnlockMiracle("milagro_tiempo_lento"));
            Assert.IsTrue(manager.TryActivateMiracle("milagro_tiempo_lento"));

            Assert.AreEqual(0.5f, manager.GetActiveMultiplier("patiencedecay"), 0.001f);
            Assert.AreEqual(1f, Time.timeScale, 0.0001f,
                "Tiempo Lento nunca debe tocar Time.timeScale");

            manager.ForceEndActiveForTesting();
            Assert.AreEqual(1f, manager.GetActiveMultiplier("patiencedecay"), 0.001f,
                "La fatiga no hereda Tiempo Lento");
            Assert.AreEqual(1f, Time.timeScale, 0.0001f);
        }

        [Test]
        public void PlayerMoveMultiplier_AppliesServicioImpecable_AndFatiguePenalty()
        {
            Assert.AreEqual(4.2f, PlayerController.ApplyMiracleMoveMultiplier(4.2f, null), 0.001f,
                "Sin gestor de Milagros la velocidad no cambia");

            Assert.IsTrue(manager.TryUnlockMiracle("milagro_servicio_impecable"));
            Assert.IsTrue(manager.TryActivateMiracle("milagro_servicio_impecable"));
            Assert.AreEqual(4.2f * 1.3f, PlayerController.ApplyMiracleMoveMultiplier(4.2f, manager), 0.001f,
                "Servicio Impecable acelera al chef ×1,3");

            manager.ForceEndActiveForTesting();
            Assert.AreEqual(4.2f * 0.85f, PlayerController.ApplyMiracleMoveMultiplier(4.2f, manager), 0.001f,
                "La fatiga breve frena el movimiento ×0,85");
        }

        [Test]
        public void HudButton_HiddenWhenClosed_VisibleWhenOpen_AndVisibleDuringCooldownEvenIfClosed()
        {
            MiracleSO miracle = LoadCanonical("milagro_manos_rapidas");
            Assert.IsNotNull(miracle);
            Assert.IsTrue(manager.TryUnlockMiracle(miracle.miracleID));
            Assert.IsTrue(manager.EquipMiracle(miracle.miracleID));

            var opGO = new GameObject("MiraclesTest_OperatingManager");
            var opMgr = opGO.AddComponent<RestaurantOperatingManager>();
            PropertyInfo opProp = typeof(RestaurantOperatingManager).GetProperty("Instance", BindingFlags.Static | BindingFlags.Public);
            RestaurantOperatingManager prevOp = RestaurantOperatingManager.Instance;
            opProp?.SetValue(null, opMgr);
            try
            {
                opMgr.RestoreFromSave(new SaveData { restaurantOpen = false });
                CreateHudButton();
                CanvasGroup cg = hudButton.GetComponent<CanvasGroup>();

                hudButton.RefreshStateFromManager();
                Assert.AreEqual(0f, cg.alpha, 0.001f, "Con restaurante cerrado y sin ciclo activo debe ocultarse");
                Assert.IsFalse(cg.blocksRaycasts);

                opMgr.OpenRestaurant();
                hudButton.RefreshStateFromManager();
                Assert.AreEqual(1f, cg.alpha, 0.001f, "Con restaurante abierto debe verse");
                Assert.IsTrue(cg.blocksRaycasts);

                Assert.IsTrue(manager.TryActivateMiracle(miracle.miracleID));
                opMgr.CloseRestaurant();
                hudButton.RefreshStateFromManager();
                Assert.AreEqual(1f, cg.alpha, 0.001f, "En recarga/activo debe seguir visible aunque el restaurante cierre");
                Assert.IsTrue(cg.blocksRaycasts);
            }
            finally
            {
                opProp?.SetValue(null, prevOp);
                Object.DestroyImmediate(opGO);
            }
        }

        [Test]
        public void HudButton_HasWoodAndGoldStyle_CaptionMilagro_MinFont14_AndMobileAnchoredY()
        {
            MiracleSO miracle = LoadCanonical("milagro_enfoque_total");
            Assert.IsNotNull(miracle);
            Assert.IsTrue(manager.TryUnlockMiracle(miracle.miracleID));
            Assert.IsTrue(manager.EquipMiracle(miracle.miracleID));

            CreateHudButton();
            hudButton.RefreshStateFromManager();

            Assert.IsNotNull(hudButton.captionText);
            Assert.AreEqual("MILAGRO", hudButton.captionText.text);
            Assert.GreaterOrEqual(hudButton.captionText.fontSize, 14);
            Assert.GreaterOrEqual(hudButton.buttonText.fontSize, 14);

            hudButton.ApplyPlatformAnchorPosition(true);
            var rt = hudButton.GetComponent<RectTransform>();
            Assert.AreEqual(MiracleHUDButton.MobileAnchoredY, rt.anchoredPosition.y, 0.01f);
        }
    }
}
#endif
