#if UNITY_EDITOR
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Core.Editor
{
    public sealed class HelperIdentityResolutionEditModeTests
    {
        [Test]
        public void ResolveByID_NullOrWhitespace_ReturnsNull()
        {
            CharacterSO fromNull = CharacterSO.ResolveByID(null);
            CharacterSO fromEmpty = CharacterSO.ResolveByID(string.Empty);
            CharacterSO fromWhitespace = CharacterSO.ResolveByID("   ");

            Assert.That(fromNull, Is.Null);
            Assert.That(fromEmpty, Is.Null);
            Assert.That(fromWhitespace, Is.Null);
        }

        [Test]
        public void ResolveByID_UnknownId_ReturnsNull()
        {
            CharacterSO result = CharacterSO.ResolveByID("no_existe_personaje_12345");

            Assert.That(result, Is.Null);
        }

        [Test]
        public void ResolveByID_AllCharacters_ResolveByCanonicalIdNameAndCaseVariants()
        {
            CharacterSO[] allCharacters = Resources.LoadAll<CharacterSO>("Characters");
            Assert.That(allCharacters, Is.Not.Null);
            Assert.That(allCharacters.Length, Is.GreaterThan(0));

            foreach (CharacterSO character in allCharacters)
            {
                if (character == null) continue;
                if (string.IsNullOrWhiteSpace(character.characterID)) continue;

                CharacterSO byId = CharacterSO.ResolveByID(character.characterID);
                CharacterSO byIdUpper = CharacterSO.ResolveByID(character.characterID.ToUpperInvariant());
                CharacterSO byIdLower = CharacterSO.ResolveByID(character.characterID.ToLowerInvariant());
                CharacterSO byAssetName = CharacterSO.ResolveByID(character.name);
                CharacterSO byAssetNameMixedCase = CharacterSO.ResolveByID("  " + character.name.ToLowerInvariant() + "  ");

                Assert.That(byId, Is.SameAs(character), $"characterID: {character.characterID}");
                Assert.That(byIdUpper, Is.SameAs(character), $"characterID upper: {character.characterID}");
                Assert.That(byIdLower, Is.SameAs(character), $"characterID lower: {character.characterID}");
                Assert.That(byAssetName, Is.SameAs(character), $"asset name: {character.name}");
                Assert.That(byAssetNameMixedCase, Is.SameAs(character), $"asset name mixed case: {character.name}");
            }
        }

        [Test]
        public void ResolveByID_UsesTrimmedValue()
        {
            CharacterSO[] allCharacters = Resources.LoadAll<CharacterSO>("Characters");
            Assert.That(allCharacters, Is.Not.Null);
            Assert.That(allCharacters.Length, Is.GreaterThan(0));

            CharacterSO sample = null;
            foreach (CharacterSO candidate in allCharacters)
            {
                if (candidate != null && !string.IsNullOrWhiteSpace(candidate.characterID))
                {
                    sample = candidate;
                    break;
                }
            }

            Assert.That(sample, Is.Not.Null, "No se encontró un CharacterSO válido para la prueba.");

            CharacterSO resolved = CharacterSO.ResolveByID("  " + sample.characterID + "  ");

            Assert.That(resolved, Is.SameAs(sample));
        }
    }
}
#endif
