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
        public void Genres_AllCanonicalFamiliesNormalizeCorrectly()
        {
            Assert.AreEqual("urbano", MusicTasteTipPolicy.NormalizeGenre("Hip Hop"));
            Assert.AreEqual("urbano", MusicTasteTipPolicy.NormalizeGenre("Trap"));
            Assert.AreEqual("urbano", MusicTasteTipPolicy.NormalizeGenre("Música Urbana"));
            Assert.AreEqual("reggaeton", MusicTasteTipPolicy.NormalizeGenre("Reguetón"));
            Assert.AreEqual("reggaeton", MusicTasteTipPolicy.NormalizeGenre("Dembow"));
            Assert.AreEqual("pop", MusicTasteTipPolicy.NormalizeGenre("Synthpop"));
            Assert.AreEqual("rock", MusicTasteTipPolicy.NormalizeGenre("Hard Rock"));
            Assert.AreEqual("indie", MusicTasteTipPolicy.NormalizeGenre("Indie Rock"));
            Assert.AreEqual("alternativo", MusicTasteTipPolicy.NormalizeGenre("Alternative"));
            Assert.AreEqual("cumbia", MusicTasteTipPolicy.NormalizeGenre("Nueva Cumbia"));
            Assert.AreEqual("latino", MusicTasteTipPolicy.NormalizeGenre("Latin Music"));
            Assert.AreEqual("salsa", MusicTasteTipPolicy.NormalizeGenre("Salsa"));
            Assert.AreEqual("bachata", MusicTasteTipPolicy.NormalizeGenre("Bachata"));
            Assert.AreEqual("electronica", MusicTasteTipPolicy.NormalizeGenre("EDM"));
            Assert.AreEqual("electronica", MusicTasteTipPolicy.NormalizeGenre("Techno"));
            Assert.AreEqual("jazz", MusicTasteTipPolicy.NormalizeGenre("Smooth Jazz"));
            Assert.AreEqual("clasica", MusicTasteTipPolicy.NormalizeGenre("Música Clásica"));
            Assert.AreEqual("acustica", MusicTasteTipPolicy.NormalizeGenre("Acústico"));
            Assert.AreEqual("folclore", MusicTasteTipPolicy.NormalizeGenre("Cueca"));
            Assert.AreEqual("folclore", MusicTasteTipPolicy.NormalizeGenre("Música Chilena"));
            Assert.AreEqual("lofi", MusicTasteTipPolicy.NormalizeGenre("Lo-Fi"));
            Assert.AreEqual("rnb", MusicTasteTipPolicy.NormalizeGenre("R&B"));
            Assert.AreEqual("", MusicTasteTipPolicy.NormalizeGenre("Desconocido"));
            Assert.AreEqual("", MusicTasteTipPolicy.NormalizeGenre("Unknown"));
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
        public void FourTierHierarchy_ResolvesCorrectlyAcrossAllLevels()
        {
            var character = ScriptableObject.CreateInstance<CharacterSO>();
            var customer = ScriptableObject.CreateInstance<CustomerSO>();
            try
            {
                // Nivel 1: CharacterSO con gustos explícitos
                character.characterID = "test_char";
                character.preferredMusicGenres = new List<string> { "salsa" };
                customer.preferredMusicGenres = new List<string> { "rock" };
                customer.archetype = CustomerArchetype.Impaciente;
                CollectionAssert.AreEqual(new[] { "salsa" },
                    MusicTasteTipPolicy.ResolveGenres(character, customer));

                // Nivel 3: CharacterSO vacío -> cae a CustomerSO
                character.preferredMusicGenres.Clear();
                CollectionAssert.AreEqual(new[] { "rock" },
                    MusicTasteTipPolicy.ResolveGenres(character, customer));

                // Nivel 4: CustomerSO vacío -> cae al arquetipo por defecto
                customer.preferredMusicGenres.Clear();
                CollectionAssert.AreEqual(new[] { "rock", "electronica" },
                    MusicTasteTipPolicy.ResolveGenres(character, customer));
            }
            finally
            {
                Object.DestroyImmediate(character);
                Object.DestroyImmediate(customer);
            }
        }

        [Test]
        public void Pedestrian_ListeningRequiresThreeSecondsWithinRange()
        {
            var preferred = new[] { "folclore" };
            float listened = MusicTasteTipPolicy.CountPedestrianListeningSeconds(0f, 1.5f, true, true, "Cueca", preferred);
            Assert.AreEqual(1.5f, listened);

            // Fuera de rango acústico no acumula
            listened = MusicTasteTipPolicy.CountPedestrianListeningSeconds(listened, 2f, false, true, "Cueca", preferred);
            Assert.AreEqual(1.5f, listened);

            // Audio pausado no acumula
            listened = MusicTasteTipPolicy.CountPedestrianListeningSeconds(listened, 2f, true, false, "Cueca", preferred);
            Assert.AreEqual(1.5f, listened);

            // Género incompatible no acumula
            listened = MusicTasteTipPolicy.CountPedestrianListeningSeconds(listened, 2f, true, true, "Techno", preferred);
            Assert.AreEqual(1.5f, listened);

            // Completa 3 segundos y se topeá
            listened = MusicTasteTipPolicy.CountPedestrianListeningSeconds(listened, 2.5f, true, true, "Cueca", preferred);
            Assert.AreEqual(3f, listened);
        }

        [Test]
        public void Pedestrian_BonusIsBoundedBetween100And300CLP()
        {
            int bonusAlex = MusicTasteTipPolicy.CalculatePedestrianBonus("alex");
            int bonusConny = MusicTasteTipPolicy.CalculatePedestrianBonus("conny");
            int bonusDiego = MusicTasteTipPolicy.CalculatePedestrianBonus("diego_serena");

            Assert.GreaterOrEqual(bonusAlex, MusicTasteTipPolicy.MinPedestrianBonusClp);
            Assert.LessOrEqual(bonusAlex, MusicTasteTipPolicy.MaxPedestrianBonusClp);

            Assert.GreaterOrEqual(bonusConny, MusicTasteTipPolicy.MinPedestrianBonusClp);
            Assert.LessOrEqual(bonusConny, MusicTasteTipPolicy.MaxPedestrianBonusClp);

            Assert.GreaterOrEqual(bonusDiego, MusicTasteTipPolicy.MinPedestrianBonusClp);
            Assert.LessOrEqual(bonusDiego, MusicTasteTipPolicy.MaxPedestrianBonusClp);
        }

        [Test]
        public void V8Profile_CanCarryOptionalPersonalMusicTastes()
        {
            var data = JsonUtility.FromJson<V8CharacterProfile>(
                @"{""character_id"":""ejemplo"",""preferred_music_genres"":[""jazz"",""pop""]}");
            CollectionAssert.AreEqual(new[] { "jazz", "pop" }, data.preferred_music_genres);
        }
    }
}
#endif
