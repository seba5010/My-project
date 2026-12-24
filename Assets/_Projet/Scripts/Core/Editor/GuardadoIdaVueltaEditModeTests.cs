#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// PRUEBAS_GUARDADO_IDA_VUELTA (L4_12/AGY)
    /// Verifica roundtrip JSON (JsonUtility) de SaveData en memoria: no disco, no persistentDataPath, no SaveManager real.
    /// </summary>
    [Category("L4_12_GUARDADO_IDA_VUELTA")]
    public sealed class GuardadoIdaVueltaEditModeTests
    {
        [Test]
        public void SaveData_JsonRoundTrip_PreservesRequestedCoreFields()
        {
            var source = new SaveData
            {
                coins = 123456,
                level = 9,
                experience = 3450,
                selectedHelperCharacterID = "helper_sofia",
                helperChefOutfit = CharacterOutfit.ChefWhite,
                helperIntroTriggered = true,
                tutorialCompleted = true,
                tutorialStep = 7,
                currentSceneName = "05_Vicuna",
                hasExteriorPosition = true,
                exteriorPosX = 12.5f,
                exteriorPosY = -3.25f,
                exteriorPosZ = 1f
            };

            source.inventory.Add(new InventoryItemEntry { itemID = "ing_tomate", amount = 7 });
            source.inventory.Add(new InventoryItemEntry { itemID = "ing_palta", amount = 2 });
            source.unlockedExpansions.AddRange(new[] { "exp_crops", "exp_terrace", "exp_market" });
            source.unlockedRecipes.AddRange(new[] { "rec_completo_italiano", "rec_humita", "rec_porotos" });

            string json = JsonUtility.ToJson(source, false);
            var loaded = JsonUtility.FromJson<SaveData>(json);

            Assert.NotNull(loaded, "JsonUtility.FromJson devolvió null para SaveData.");

            // Oro / nivel / XP
            Assert.AreEqual(123456, loaded.coins, "Monedas (oro) no sobrevivieron al roundtrip.");
            Assert.AreEqual(9, loaded.level, "Nivel no sobrevivió al roundtrip.");
            Assert.AreEqual(3450, loaded.experience, "XP (experience) no sobrevivió al roundtrip.");

            // Inventario
            Assert.NotNull(loaded.inventory, "Inventario es null tras roundtrip.");
            Assert.AreEqual(2, loaded.inventory.Count, "Conteo de inventario no coincide.");
            Assert.AreEqual("ing_tomate", loaded.inventory[0].itemID);
            Assert.AreEqual(7, loaded.inventory[0].amount);
            Assert.AreEqual("ing_palta", loaded.inventory[1].itemID);
            Assert.AreEqual(2, loaded.inventory[1].amount);

            // Expansiones desbloqueadas
            Assert.NotNull(loaded.unlockedExpansions, "unlockedExpansions es null tras roundtrip.");
            CollectionAssert.AreEqual(
                new[] { "exp_crops", "exp_terrace", "exp_market" },
                loaded.unlockedExpansions,
                "Expansiones desbloqueadas no se preservaron.");

            // Ayudante contratado
            Assert.AreEqual("helper_sofia", loaded.selectedHelperCharacterID, "Ayudante contratado (selectedHelperCharacterID) no se preservó.");
            Assert.AreEqual(CharacterOutfit.ChefWhite, loaded.helperChefOutfit, "Outfit del ayudante no se preservó.");
            Assert.IsTrue(loaded.helperIntroTriggered, "helperIntroTriggered no se preservó.");

            // Recetas aprendidas
            Assert.NotNull(loaded.unlockedRecipes, "unlockedRecipes es null tras roundtrip.");
            CollectionAssert.AreEqual(
                new[] { "rec_completo_italiano", "rec_humita", "rec_porotos" },
                loaded.unlockedRecipes,
                "Recetas aprendidas no se preservaron.");

            // Progreso del tutorial
            Assert.IsTrue(loaded.tutorialCompleted, "tutorialCompleted no se preservó.");
            Assert.AreEqual(7, loaded.tutorialStep, "tutorialStep no se preservó.");

            // Escena y posición exterior (R1/R37)
            Assert.AreEqual("05_Vicuna", loaded.currentSceneName, "currentSceneName no se preservó.");
            Assert.IsTrue(loaded.hasExteriorPosition, "hasExteriorPosition no se preservó.");
            Assert.AreEqual(12.5f, loaded.exteriorPosX, 0.0001f, "exteriorPosX no se preservó.");
            Assert.AreEqual(-3.25f, loaded.exteriorPosY, 0.0001f, "exteriorPosY no se preservó.");
            Assert.AreEqual(1f, loaded.exteriorPosZ, 0.0001f, "exteriorPosZ no se preservó.");
        }

        [Test]
        public void SaveData_MinimalLegacyJson_LoadsDefaultsWithoutException()
        {
            // Save antiguo sin campos nuevos: simula partida pre-R1/R37/pre-expansiones/pre-helper.
            const string legacyJson = "{\"saveVersion\":1,\"coins\":500,\"level\":2,\"experience\":100,\"tutorialCompleted\":true,\"tutorialStep\":3}";

            SaveData loaded = null;
            Assert.DoesNotThrow(() =>
            {
                loaded = JsonUtility.FromJson<SaveData>(legacyJson);
                // Ruta real de carga normaliza colecciones; debe ser segura en memoria.
                loaded.NormalizeCollections();
            }, "La carga/normalización de un save mínimo antiguo lanzó excepción.");

            Assert.NotNull(loaded);

            // Campos presentes en el JSON mínimo.
            Assert.AreEqual(500, loaded.coins);
            Assert.AreEqual(2, loaded.level);
            Assert.AreEqual(100, loaded.experience);
            Assert.IsTrue(loaded.tutorialCompleted);
            Assert.AreEqual(3, loaded.tutorialStep);

            // Campos nuevos ausentes deben quedar en valores por defecto seguros.
            Assert.AreEqual(string.Empty, loaded.currentSceneName, "currentSceneName default esperado: string.Empty.");
            Assert.IsFalse(loaded.hasExteriorPosition, "hasExteriorPosition default esperado: false.");
            Assert.AreEqual(0f, loaded.exteriorPosX, 0.0001f);
            Assert.AreEqual(0f, loaded.exteriorPosY, 0.0001f);
            Assert.AreEqual(0f, loaded.exteriorPosZ, 0.0001f);

            Assert.NotNull(loaded.inventory, "inventory debe normalizarse a lista no nula.");
            Assert.IsEmpty(loaded.inventory);
            Assert.NotNull(loaded.unlockedExpansions, "unlockedExpansions debe normalizarse a lista no nula.");
            Assert.IsEmpty(loaded.unlockedExpansions);
            Assert.NotNull(loaded.unlockedRecipes, "unlockedRecipes debe normalizarse a lista no nula.");
            Assert.IsEmpty(loaded.unlockedRecipes);

            Assert.AreEqual(string.Empty, loaded.selectedHelperCharacterID, "Ayudante por defecto debe ser string.Empty.");
            Assert.IsFalse(loaded.helperIntroTriggered, "helperIntroTriggered default esperado: false.");
        }

        [Test]
        public void SaveData_EmptyJsonObject_LoadsDefaultsWithoutException()
        {
            const string emptyJson = "{}";

            SaveData loaded = null;
            Assert.DoesNotThrow(() =>
            {
                loaded = JsonUtility.FromJson<SaveData>(emptyJson);
                loaded.NormalizeCollections();
            }, "Un JSON vacío '{}' no debe romper la carga.");

            Assert.NotNull(loaded);
            Assert.AreEqual(VillaDelChef.Economy.ChileEconomyPrices.InitialWorkingCapital, loaded.coins,
                "Default de coins debe ser el capital inicial canónico (no tocar fórmula).");
            Assert.AreEqual(1, loaded.level);
            Assert.AreEqual(0, loaded.experience);
            Assert.IsFalse(loaded.tutorialCompleted);
            Assert.AreEqual(0, loaded.tutorialStep);
            Assert.AreEqual(string.Empty, loaded.currentSceneName);
            Assert.IsFalse(loaded.hasExteriorPosition);
            Assert.NotNull(loaded.inventory);
            Assert.NotNull(loaded.unlockedExpansions);
            Assert.NotNull(loaded.unlockedRecipes);
            Assert.AreEqual(string.Empty, loaded.selectedHelperCharacterID);
        }

        [Test]
        public void SaveData_DictionaryBackedFields_RoundTripThroughSerializationCallback()
        {
            // Observación solicitada por la tarea: los Dictionary no los serializa JsonUtility directamente;
            // SaveData los preserva vía ISerializationCallbackReceiver (listas backing). Esta prueba confirma el mecanismo.
            var source = new SaveData();
            source.merchantRelationships["don_ramon"] = 3;
            source.storyEpisodes["vdc_story_001"] = new VillaDelChef.StoryEpisodes.StoryEpisodeState
            {
                story_id = "vdc_story_001",
                status = VillaDelChef.StoryEpisodes.EpisodeStatus.Active,
                version = 1
            };

            string json = JsonUtility.ToJson(source, false);
            var loaded = JsonUtility.FromJson<SaveData>(json);

            Assert.NotNull(loaded);
            Assert.NotNull(loaded.merchantRelationships);
            Assert.IsTrue(loaded.merchantRelationships.TryGetValue("don_ramon", out int rel), "merchantRelationships no sobrevivió al roundtrip (Dictionary).");
            Assert.AreEqual(3, rel);

            Assert.NotNull(loaded.storyEpisodes);
            Assert.IsTrue(loaded.storyEpisodes.TryGetValue("vdc_story_001", out var episode), "storyEpisodes no sobrevivió al roundtrip (Dictionary).");
            Assert.NotNull(episode);
            Assert.AreEqual("vdc_story_001", episode.story_id);
            Assert.AreEqual(VillaDelChef.StoryEpisodes.EpisodeStatus.Active, episode.status);
        }
    }
}
#endif
