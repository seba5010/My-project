#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Discovery;
using VillaDelChef.Managers;
using VillaDelChef.NPC;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;
using Object = UnityEngine.Object;

namespace VillaDelChef.EditorTools
{
    /// <summary>
    /// QA_LANZAMIENTO_SIN_CIUDAD: el lanzamiento es solo restaurante (02_Restaurant)
    /// e intro (03_Prologue). Mientras <see cref="CityAccessConfig"/> mantenga la ciudad
    /// bloqueada, el jugador no debe llegar a 05_Vicuna ni a 04_ShopInterior, ni ver
    /// textos que lo manden a la plaza o a la tienda física.
    /// </summary>
    [Category("LANZAMIENTO")]
    public class QaLanzamientoSinCiudadEditModeTests
    {
        private CityAccessConfig config;
        private SaveManager saveManager;

        [SetUp]
        public void SetUp()
        {
            ShopTransitionManager.ResetTransitionStateForTests();
            config = ScriptableObject.CreateInstance<CityAccessConfig>();
            config.mode = CityAccessMode.Bloqueada;
            CityAccessConfig.SetOverrideForTests(config);
        }

        [TearDown]
        public void TearDown()
        {
            CityAccessConfig.ClearOverrideForTests();
            ShopTransitionManager.ResetTransitionStateForTests();

            if (saveManager != null)
            {
                Object.DestroyImmediate(saveManager.gameObject);
                saveManager = null;
            }

            if (config != null)
            {
                Object.DestroyImmediate(config);
                config = null;
            }
        }

        private SaveManager CreateInactiveSaveManager(SaveData data)
        {
            GameObject host = new GameObject("QA_Lanzamiento_SaveManager");
            host.SetActive(false); // Sin Awake ni acceso al archivo de guardado real.
            saveManager = host.AddComponent<SaveManager>();
            saveManager.CurrentSave = data;
            return saveManager;
        }

        [Test]
        public void BanderaUnica_CityAccessConfig_PideNivel5PorDefecto()
        {
            using var nivel = new NivelDePrueba(4);
            CityAccessConfig fresh = ScriptableObject.CreateInstance<CityAccessConfig>();
            try
            {
                Assert.AreEqual(CityAccessMode.PorNivel, fresh.mode, "La ciudad se abre por nivel.");
                Assert.AreEqual(5, fresh.requiredLevel);
                Assert.IsFalse(fresh.IsCityAccessible(out string reason));
                Assert.AreEqual(CityAccessConfig.DefaultBlockedMessage, reason);
            }
            finally
            {
                Object.DestroyImmediate(fresh);
            }

            // Configuración efectiva del proyecto (asset de Resources o valores por defecto del código).
            CityAccessConfig.ClearOverrideForTests();
            CityAccessConfig.InvalidateCache();
            Assert.IsFalse(CityAccessConfig.IsCityAccessAllowed(out string effectiveReason),
                "En nivel 4 la configuración efectiva debe mantener la ciudad cerrada.");
            Assert.IsFalse(string.IsNullOrEmpty(effectiveReason));
            nivel.Nivel = 5;
            Assert.IsTrue(CityAccessConfig.IsCityAccessAllowed(out _), "En nivel 5 la ciudad queda abierta.");
        }

        [Test]
        public void PuertaEntranceDoubleDoors_NoInvitaANiPermiteSalir_ConCiudadBloqueada()
        {
            GameObject doorGo = new GameObject("QA_Entrance_DoubleDoors");
            try
            {
                RestaurantExitDoorTrigger door = doorGo.AddComponent<RestaurantExitDoorTrigger>();

                Assert.IsFalse(RestaurantExitDoorTrigger.IsCityAccessAllowed(out string reason));
                Assert.IsFalse(string.IsNullOrEmpty(reason));
                Assert.AreEqual(reason, door.InteractionPrompt,
                    "Con la ciudad bloqueada la puerta debe mostrar el motivo, nunca el prompt de salida.");
                StringAssert.DoesNotContain("Salir a Vicuña", door.InteractionPrompt);
            }
            finally
            {
                Object.DestroyImmediate(doorGo);
            }
        }

        [Test]
        public void TransicionesUrbanas_Rechazadas_SinCambiarEstado()
        {
            Assert.IsFalse(ShopTransitionManager.ExitRestaurantToVicuna(),
                "La puerta del restaurante no debe preparar una salida a 05_Vicuna.");
            Assert.IsFalse(ShopTransitionManager.EnterShop("shop_qa", "Tienda QA", "npc_qa", Vector3.up),
                "No debe abrirse el interior de tienda 04_ShopInterior.");
            Assert.IsFalse(ShopTransitionManager.ExitShop(),
                "Sin retorno válido, salir de la tienda tampoco debe cargar la ciudad.");

            Assert.IsFalse(ShopTransitionManager.IsTransitioning);
            Assert.IsFalse(ShopTransitionManager.HasReturnPosition);
        }

        [TestCase("05_Vicuna", true)]
        [TestCase("04_ShopInterior", true)]
        [TestCase("02_Restaurant_Plaza", false)]
        public void SaveAntiguoFueraDelRestaurante_ArrancaEnRestaurante_SinModificarPartida(string scene, bool expectsInteriorSpawn)
        {
            var data = new SaveData
            {
                hasStartedGame = true,
                prologueCompleted = true,
                currentSceneName = scene,
                hasExteriorPosition = true,
                exteriorPosX = 53f,
                exteriorPosY = 23f,
                exteriorPosZ = 1f
            };
            SaveManager manager = CreateInactiveSaveManager(data);
            string before = JsonUtility.ToJson(data);

            Assert.AreEqual(ShopTransitionManager.RestaurantSceneName, manager.GetTargetGameplayScene(),
                "Un guardado urbano antiguo debe reanudar en 02_Restaurant.");

            bool consumed = ShopTransitionManager.ConsumePendingSpawnPosition(
                ShopTransitionManager.RestaurantSceneName, out Vector3 spawn);
            Assert.AreEqual(expectsInteriorSpawn, consumed);
            if (expectsInteriorSpawn)
            {
                Assert.AreEqual(ShopTransitionManager.DefaultRestaurantInteriorSpawn, spawn,
                    "El jugador debe aparecer en la puerta interior, no en coordenadas de la ciudad.");
                Assert.IsFalse(ShopTransitionManager.ConsumePendingSpawnPosition(
                    ShopTransitionManager.RestaurantSceneName, out _));
            }
            Assert.AreEqual(before, JsonUtility.ToJson(data),
                "Redirigir la partida no debe alterar la escena ni la posición guardadas.");
        }

        [Test]
        public void AppMapaDelTelefono_QuedaBloqueada_MientrasLaCiudadNoExista()
        {
            Assert.IsTrue(PhoneUIController.IsCityAccessLockedForPhone(),
                "La pestaña Mapa y los encargos de comerciantes del teléfono dependen de la ciudad y deben quedar bloqueados en el lanzamiento.");

            config.mode = CityAccessMode.Abierta;
            Assert.IsFalse(PhoneUIController.IsCityAccessLockedForPhone(),
                "Con la ciudad abierta el canal del teléfono vuelve a habilitarse.");
        }

        [Test]
        public void TextoDeDescubrimiento_NoNombraLaCiudad_CuandoEstaBloqueada()
        {
            string blocked = ContextualTutorialManager.GetDiscoveryMessage(false);
            string allowed = ContextualTutorialManager.GetDiscoveryMessage(true);

            StringAssert.DoesNotContain("Vicu", blocked);
            StringAssert.Contains("Vicuña", allowed);
        }

        [Test]
        public void SorteoDiario_ExcluyeMisionesDeCiudad_CuandoEstaBloqueada()
        {
            QuestSO cityDaily = ScriptableObject.CreateInstance<QuestSO>();
            QuestSO restaurantDaily = ScriptableObject.CreateInstance<QuestSO>();
            try
            {
                cityDaily.questID = "qa_daily_city";
                cityDaily.category = QuestCategory.Diaria;
                cityDaily.questType = QuestType.StartMerchantMission;
                cityDaily.requiredLevel = 1;

                restaurantDaily.questID = "qa_daily_restaurant";
                restaurantDaily.category = QuestCategory.Diaria;
                restaurantDaily.questType = QuestType.ServeCustomers;
                restaurantDaily.requiredLevel = 1;

                Assert.IsTrue(QuestManager.IsCityBoundDailyQuest(cityDaily));
                Assert.IsFalse(QuestManager.IsCityBoundDailyQuest(restaurantDaily));

                var onlyCityPool = new List<QuestSO> { cityDaily };
                Assert.AreEqual(0, QuestManager.SelectDailyQuests(onlyCityPool, 10, 123, 3, true, false).Count,
                    "Con la ciudad bloqueada no debe sortearse una diaria que exige ir a la ciudad.");
                Assert.AreEqual(1, QuestManager.SelectDailyQuests(onlyCityPool, 10, 123, 3, true, true).Count,
                    "Con la ciudad abierta la misma diaria vuelve a ser elegible.");

                var mixedPool = new List<QuestSO> { cityDaily, restaurantDaily };
                List<QuestSO> blockedDraw = QuestManager.SelectDailyQuests(mixedPool, 10, 123, 3, true, false);
                Assert.AreEqual(1, blockedDraw.Count);
                Assert.AreEqual("qa_daily_restaurant", blockedDraw[0].questID);
            }
            finally
            {
                Object.DestroyImmediate(cityDaily);
                Object.DestroyImmediate(restaurantDaily);
            }
        }

        [Test]
        public void PistasDeRecetasDeLaCiudad_SeReubicanEnElRestaurante()
        {
            List<RecipeDiscoveryWorldBootstrap.SpotSpec> blocked =
                RecipeDiscoveryWorldBootstrap.GetSpotSpecs("02_Restaurant", cityAccessible: false);
            List<RecipeDiscoveryWorldBootstrap.SpotSpec> open =
                RecipeDiscoveryWorldBootstrap.GetSpotSpecs("02_Restaurant", cityAccessible: true);

            Assert.IsTrue(blocked.Exists(spec => spec.fragmentID == "pastel_abue_02"),
                "La pista pastel_abue_02 debe existir dentro del restaurante cuando la ciudad está cerrada.");
            Assert.IsTrue(blocked.Exists(spec => spec.fragmentID == "pastel_abue_03"),
                "La pista pastel_abue_03 debe existir dentro del restaurante cuando la ciudad está cerrada.");
            Assert.IsFalse(open.Exists(spec => spec.fragmentID == "pastel_abue_02"));
            Assert.IsFalse(open.Exists(spec => spec.fragmentID == "pastel_abue_03"));
        }

        [Test]
        public void EscenasDeLanzamiento_SiguenHabilitadasEnBuildSettings()
        {
            var enabledScenes = new HashSet<string>();
            UnityEditor.EditorBuildSettingsScene[] scenes = UnityEditor.EditorBuildSettings.scenes;
            for (int i = 0; i < scenes.Length; i++)
            {
                if (scenes[i] == null || !scenes[i].enabled) continue;
                enabledScenes.Add(Path.GetFileNameWithoutExtension(scenes[i].path));
            }

            Assert.IsTrue(enabledScenes.Contains("00_Boot"), "00_Boot debe estar en la build.");
            Assert.IsTrue(enabledScenes.Contains("01_MainMenu"), "01_MainMenu debe estar en la build.");
            Assert.IsTrue(enabledScenes.Contains("02_Restaurant"), "02_Restaurant debe estar en la build.");
            Assert.IsTrue(enabledScenes.Contains("03_Prologue"), "03_Prologue debe estar en la build.");
        }
    }
}
#endif
