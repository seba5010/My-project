#if UNITY_EDITOR
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    public sealed class ExtendedPorPersonajeEditModeTests
    {
        [Test]
        public void SelectableCharacters_HaveExtendedAnimationSetWith64NonNullFrames()
        {
            CharacterSO[] characters = Resources.LoadAll<CharacterSO>("Characters");
            CharacterSO[] selectable = characters
                .Where(character => character != null &&
                                    (character.canAppearAsCustomer || character.selectableAsHelper))
                .ToArray();

            Assert.That(selectable, Is.Not.Empty,
                "No se encontraron CharacterSO seleccionables (cliente/ayudante) en Resources/Characters.");

            foreach (CharacterSO character in selectable)
            {
                string characterId = character.characterID;
                Assert.That(string.IsNullOrWhiteSpace(characterId), Is.False,
                    $"CharacterSO '{character.name}' tiene characterID vacío.");

                string resourcePath = "CharacterExtendedAnimations/" + characterId;
                CharacterExtendedAnimationSetSO set =
                    Resources.Load<CharacterExtendedAnimationSetSO>(resourcePath);

                Assert.That(set, Is.Not.Null,
                    $"Falta Resources/{resourcePath}.asset para '{characterId}' ({character.displayName}).");

                Assert.That(set.Frames, Is.Not.Null,
                    $"'{characterId}' tiene Frames nulo en su set Extended.");

                Assert.That(set.Frames.Length, Is.EqualTo(64),
                    $"'{characterId}' debe tener 64 frames en su set Extended y tiene {set.Frames.Length}.");

                for (int i = 0; i < set.Frames.Length; i++)
                {
                    Assert.That(set.Frames[i], Is.Not.Null,
                        $"'{characterId}' tiene frame nulo en índice {i} del set Extended.");
                }
            }
        }
    }
}
#endif
