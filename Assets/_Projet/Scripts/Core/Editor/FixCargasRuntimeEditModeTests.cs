#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Narrative.V8;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;
using VillaDelChef.URBAN;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Regresiones de FIX_CARGAS_RUNTIME: los caches de Resources y el cache del spawner
    /// peatonal deben reutilizar el objeto cargado y nunca devolver uno destruido.
    /// </summary>
    [TestFixture]
    public sealed class FixCargasRuntimeEditModeTests
    {
        private readonly List<Object> createdObjects = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            ClearCharacterCache();
            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null) Object.DestroyImmediate(createdObjects[i]);
            }
            createdObjects.Clear();
            if (V8ConversationBubbleUI.Instance != null)
            {
                Object.DestroyImmediate(V8ConversationBubbleUI.Instance.gameObject);
            }
        }

        private static Dictionary<string, CharacterSO> GetCharacterCache()
        {
            var field = typeof(CookStationUI).GetField("characterCache",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "No se encontró CookStationUI.characterCache.");
            var cache = field.GetValue(null) as Dictionary<string, CharacterSO>;
            Assert.IsNotNull(cache, "characterCache no es un Dictionary<string, CharacterSO>.");
            return cache;
        }

        private static void ClearCharacterCache()
        {
            var field = typeof(CookStationUI).GetField("characterCache",
                BindingFlags.Static | BindingFlags.NonPublic);
            (field?.GetValue(null) as Dictionary<string, CharacterSO>)?.Clear();
        }

        [Test]
        public void CookStationUI_CacheDePersonajes_ReutilizaYDescartaDestruidos()
        {
            var go = new GameObject("[FixCargas] CookStationUI");
            createdObjects.Add(go);
            var ui = go.AddComponent<CookStationUI>();
            Assert.IsNotNull(ui);

            var loadMethod = typeof(CookStationUI).GetMethod("LoadCharacterCached",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(loadMethod, "No se encontró CookStationUI.LoadCharacterCached.");

            var cache = GetCharacterCache();
            cache.Clear();

            var character = ScriptableObject.CreateInstance<CharacterSO>();
            try
            {
                character.characterID = "fix_cargas_test_character";
                cache[character.characterID] = character;

                var first = loadMethod.Invoke(null, new object[] { character.characterID }) as CharacterSO;
                Assert.AreSame(character, first, "El cache debe devolver el CharacterSO ya cargado.");

                Object.DestroyImmediate(character);
                var afterDestroy = loadMethod.Invoke(null, new object[] { "fix_cargas_test_character" }) as CharacterSO;
                Assert.IsTrue(afterDestroy == null,
                    "El cache no debe devolver un CharacterSO destruido: debe volver a buscar.");
            }
            finally
            {
                if (character != null) Object.DestroyImmediate(character);
                cache.Clear();
            }
        }

        [Test]
        public void CookStationUI_SpritePrimario_SeCargaUnaSolaVez()
        {
            var go = new GameObject("[FixCargas] CookStationUI Sprite");
            createdObjects.Add(go);
            var ui = go.AddComponent<CookStationUI>();
            Assert.IsNotNull(ui);

            var method = typeof(CookStationUI).GetMethod("PrimaryButtonSprite",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, "No se encontró CookStationUI.PrimaryButtonSprite.");

            var first = method.Invoke(ui, null) as Sprite;
            var second = method.Invoke(ui, null) as Sprite;
            Assert.IsNotNull(first, "El sprite UI/Buttons/ui_button_primary_9slice debe existir en Resources.");
            Assert.AreSame(first, second, "El sprite primario debe reutilizarse desde el campo cacheado.");

            var field = typeof(CookStationUI).GetField("mobilePrimaryButtonSprite",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "No se encontró mobilePrimaryButtonSprite.");
            Assert.AreSame(first, field.GetValue(ui) as Sprite);
        }

        [Test]
        public void V8ConversationCoordinator_CacheaSpawnerYRefrescaSiSeDestruye()
        {
            var coordinator = V8ConversationCoordinator.EnsureInstance();
            Assert.IsNotNull(coordinator);
            createdObjects.Add(coordinator.gameObject);

            var spawnerGo = new GameObject("[FixCargas] PedestrianSpawner");
            createdObjects.Add(spawnerGo);
            var spawner = spawnerGo.AddComponent<VicunaPedestrianSpawner>();
            Assert.IsNotNull(spawner);

            var method = typeof(V8ConversationCoordinator).GetMethod("GetPedestrianSpawner",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, "No se encontró V8ConversationCoordinator.GetPedestrianSpawner.");

            var field = typeof(V8ConversationCoordinator).GetField("_cachedPedestrianSpawner",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "No se encontró _cachedPedestrianSpawner.");
            field.SetValue(coordinator, spawner);

            var first = method.Invoke(coordinator, null) as VicunaPedestrianSpawner;
            Assert.AreSame(spawner, first, "Con cache válido debe devolverse el spawner cacheado.");

            Object.DestroyImmediate(spawnerGo);
            var afterDestroy = method.Invoke(coordinator, null) as VicunaPedestrianSpawner;
            Assert.IsFalse(object.ReferenceEquals(first, afterDestroy),
                "El cache no debe devolver un spawner destruido: debe volver a buscar.");
        }
    }
}
#endif
