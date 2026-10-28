#if UNITY_EDITOR
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Economy;
using VillaDelChef.Narrative.V8;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_MUSIC_TIPS")]
    public sealed class MusicTasteTipPolicyEditModeTests
    {
        [Test]
        public void Genres_MatchAccentsAndMultiGenreMetadata()
        {
            var preferred = new[] { "electrónica", "hip-hop" };
            Assert.IsTrue(MusicTasteTipPolicy.IsGenreCompatible("Electrónica / Pop", preferred));
            Assert.IsTrue(MusicTasteTipPolicy.IsGenreCompatible("Rap", preferred));
            Assert.IsFalse(MusicTasteTipPolicy.IsGenreCompatible("Cumbia", preferred));
            Assert.IsFalse(MusicTasteTipPolicy.IsGenreCompatible("Desconocido", preferred));
            Assert.IsFalse(MusicTasteTipPolicy.IsGenreCompatible(null, preferred));
            Assert.IsFalse(MusicTasteTipPolicy.IsGenreCompatible("Pop", new string[0]));
        }

        [Test]
        public void MatchingAudio_MustReallyPlayForEightSeconds()
        {
            var preferred = new[] { "cumbia" };
            float listened = MusicTasteTipPolicy.CountListeningSeconds(0, 4, true, true, "cumbia", preferred);
            Assert.AreEqual(4, listened);
            listened = MusicTasteTipPolicy.CountListeningSeconds(listened, 9, true, false, "cumbia", preferred);
            Assert.AreEqual(4, listened, "Pausa no cuenta como escucha");
            listened = MusicTasteTipPolicy.CountListeningSeconds(listened, 8, false, true, "cumbia", preferred);
            Assert.AreEqual(4, listened, "Fuera de la mesa no recibe bonificacion");
            listened = MusicTasteTipPolicy.CountListeningSeconds(listened, 9, true, true, "rock", preferred);
            Assert.AreEqual(4, listened, "Genero no compatible no cuenta");
            listened = MusicTasteTipPolicy.CountListeningSeconds(listened, 4, true, true, "cumbia", preferred);
            Assert.AreEqual(8, listened);
        }

        [Test]
        public void Tip_IsBoundedByDishPriceSatisfactionAndListening()
        {
            Assert.AreEqual(0, MusicTasteTipPolicy.CalculateBonus(6900, 0.9f, 7.9f));
            Assert.AreEqual(0, MusicTasteTipPolicy.CalculateBonus(6900, 0.5f, 8f));
            Assert.AreEqual(345, MusicTasteTipPolicy.CalculateBonus(6900, 0.9f, 8f));
            Assert.AreEqual(1500, MusicTasteTipPolicy.CalculateBonus(75000, 0.9f, 8f));
            Assert.AreEqual(0, MusicTasteTipPolicy.CalculateBonus(0, 1f, 30f));
        }

        [Test]
        public void NamedCharacter_PreferencesOverrideGenericArchetype()
        {
            var character = ScriptableObject.CreateInstance<CharacterSO>();
            var customer = ScriptableObject.CreateInstance<CustomerSO>();
            try
            {
                character.characterID = "personaje_demo_test";
                character.preferredMusicGenres = new List<string> { "salsa" };
                customer.archetype = CustomerArchetype.Impaciente;
                CollectionAssert.AreEqual(new[] { "salsa" },
                    MusicTasteTipPolicy.ResolveGenres(character, customer));
            }
            finally
            {
                Object.DestroyImmediate(character);
                Object.DestroyImmediate(customer);
            }
        }

        [Test]
        public void V8Profile_CanCarryOptionalPersonalMusicTastes()
        {
            var data = JsonUtility.FromJson<V8CharacterProfile>(
                "{\\\"character_id\\\":\\\"ejemplo\\\",\\\"preferred_music_genres\\\":[\\\"jazz\\\",\\\"pop\\\"]}");
            CollectionAssert.AreEqual(new[] { "jazz", "pop" }, data.preferred_music_genres);
        }
    }
}
#endif
