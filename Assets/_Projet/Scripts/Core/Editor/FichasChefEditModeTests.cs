#if UNITY_EDITOR
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using VillaDelChef.Characters;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.Core.Editor
{
    public sealed class FichasChefEditModeTests
    {
        private CharacterSO copy;

        [TearDown]
        public void TearDown()
        {
            if (copy != null) Object.DestroyImmediate(copy);
        }

        [TestCase("camilo")]
        [TestCase("seba")]
        [TestCase("sebas")]
        [TestCase("gabriel")]
        [TestCase("jerry")]
        [TestCase("luis")]
        [TestCase("luis_oscar")]
        [TestCase("nico")]
        [TestCase("nikol")]
        [TestCase("rafa")]
        [TestCase("tori")]
        [TestCase("valentin")]
        [TestCase("yisus")]
        [TestCase("millaray")]
        public void FriendsWithUniforms_HaveBothPortraitsAndAllSocialRoles(string id)
        {
            var character = Resources.Load<CharacterSO>($"Characters/{id}");
            Assert.That(character, Is.Not.Null);
            Assert.That(character.selectableAsPlayer && character.selectableAsHelper &&
                character.canAppearAsCustomer, Is.True);
            Assert.That(PrologueController.UsesStreetClothesOnly(character), Is.False);
            Assert.That(character.HasCompleteOutfit(CharacterOutfit.ChefBlack), Is.True);
            Assert.That(character.HasCompleteOutfit(CharacterOutfit.ChefWhite), Is.True);
            string prefix = $"Assets/_Projet/Art/Characters/Friends/{id}/{id}_";
            Assert.That(AssetDatabase.GetAssetPath(character.blackChefPreview), Is.EqualTo(prefix + "rnchef.png"));
            Assert.That(AssetDatabase.GetAssetPath(character.whiteChefPreview), Is.EqualTo(prefix + "rbchef.png"));
            Assert.That(character.GetPreviewSprite(CharacterOutfit.ChefBlack, false),
                Is.SameAs(character.blackChefPreview));
            Assert.That(character.GetPreviewSprite(CharacterOutfit.ChefWhite, false),
                Is.SameAs(character.whiteChefPreview));
        }

        private static void AssertIdle(Sprite sprite, string id, string code)
        {
            Assert.That(sprite != null, Is.True, $"{id} {code}");
            string sheet = $"movimientos_{code}_reconstructed";
            // El reposo usa el cuadro más parado de la fila frontal (00 a 03), no siempre el primero.
            Assert.That(sprite.name, Does.Match("^" + sheet + "_0[0-3]$"));
            Assert.That(AssetDatabase.GetAssetPath(sprite),
                Is.EqualTo($"Assets/_Projet/Generated/CharacterSprites/{id}/{sheet}.png"));
        }

        [TestCase("camilo", CharacterOutfit.ChefBlack, "rnchef")]
        [TestCase("seba", CharacterOutfit.ChefWhite, "rbchef")]
        [TestCase("alex", CharacterOutfit.ChefBlack, "rnchef")]
        [TestCase("alex", CharacterOutfit.ChefWhite, "rbchef")]
        public void MissingPreviewUsesOwnReconstructedIdleEvenInStrictMode(
            string id, CharacterOutfit outfit, string code)
        {
            copy = Object.Instantiate(Resources.Load<CharacterSO>($"Characters/{id}"));
            if (outfit == CharacterOutfit.ChefBlack) copy.blackChefPreview = null;
            else copy.whiteChefPreview = null;

            var recovered = copy.GetPreviewSprite(outfit, false);
            AssertIdle(recovered, id, code);
            Assert.That(copy.GetPreviewSprite(outfit), Is.SameAs(recovered));
            Assert.That(copy.HasCompleteOutfit(outfit), Is.True);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void MissingAnimatorDoesNotEnableSelectionAndWarnsOnceOnSubstitution()
        {
            copy = Object.Instantiate(Resources.Load<CharacterSO>("Characters/alex"));
            copy.blackChefAnimator = null;
            Assert.That(copy.HasCompleteOutfit(CharacterOutfit.ChefBlack), Is.False);
            Assert.That(copy.GetAnimator(CharacterOutfit.ChefBlack, false), Is.Null);
            Assert.That(copy.GetPreviewSprite(CharacterOutfit.ChefBlack, false), Is.SameAs(copy.blackChefPreview));
            LogAssert.NoUnexpectedReceived();

            LogAssert.Expect(LogType.Warning,
                "[CharacterSO] alex: falta RuntimeAnimatorController de ChefBlack. Respaldo: ChefWhite.");
            Assert.That(copy.GetAnimator(CharacterOutfit.ChefBlack), Is.SameAs(copy.whiteChefAnimator));
            Assert.That(copy.GetAnimator(CharacterOutfit.ChefBlack), Is.SameAs(copy.whiteChefAnimator));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void StreetBackupIsExplicitAndWarningIsSharedByPreviewAndAnimator()
        {
            copy = Object.Instantiate(Resources.Load<CharacterSO>("Characters/camilo"));
            copy.blackChefPreview = copy.whiteChefPreview = null;
            copy.blackChefAnimator = copy.whiteChefAnimator = null;
            Assert.That(PrologueController.UsesStreetClothesOnly(copy), Is.True);
            Assert.That(copy.GetPreviewSprite(CharacterOutfit.ChefWhite, false), Is.Null);
            LogAssert.NoUnexpectedReceived();

            LogAssert.Expect(LogType.Warning,
                "[CharacterSO] camilo: falta Sprite de ChefWhite. Respaldo: Normal.");
            Assert.That(copy.GetPreviewSprite(CharacterOutfit.ChefWhite), Is.SameAs(copy.normalPreview));
            Assert.That(copy.GetAnimator(CharacterOutfit.ChefWhite), Is.SameAs(copy.normalAnimator));
            Assert.That(copy.HasCompleteOutfit(CharacterOutfit.ChefWhite), Is.False);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void WorldAppearanceDoesNotKeepStreetClothesWhenChefPreviewIsMissing()
        {
            copy = Object.Instantiate(Resources.Load<CharacterSO>("Characters/alex"));
            copy.whiteChefPreview = null;
            var actor = new GameObject("FichasChefTest", typeof(SpriteRenderer));
            try
            {
                var renderer = actor.GetComponent<SpriteRenderer>();
                renderer.sprite = copy.normalMovementSprites[0];
                actor.AddComponent<CharacterAppearanceController>().ApplyCharacter(copy, CharacterOutfit.ChefWhite);
                Assert.That(actor.GetComponent<Animator>().runtimeAnimatorController, Is.SameAs(copy.whiteChefAnimator));
                Assert.That(renderer.sprite != null, Is.True);
                Assert.That(AssetDatabase.GetAssetPath(renderer.sprite),
                    Is.EqualTo("Assets/_Projet/Generated/CharacterSprites/alex/movimientos_rbchef_reconstructed.png"));
            }
            finally
            {
                Object.DestroyImmediate(actor);
            }
        }

        [TestCase(CharacterOutfit.ChefWhite)]
        [TestCase(CharacterOutfit.Normal)]
        public void CurrentOutfitTracksFallbackAndRestoredUniform(CharacterOutfit backup)
        {
            copy = Object.Instantiate(Resources.Load<CharacterSO>("Characters/alex"));
            const CharacterOutfit requested = CharacterOutfit.ChefBlack;
            var original = copy.blackChefAnimator;
            copy.blackChefAnimator = null;
            if (backup == CharacterOutfit.Normal) copy.whiteChefAnimator = null;

            var actor = new GameObject("FichasChefTest", typeof(SpriteRenderer));
            try
            {
                var appearance = actor.AddComponent<CharacterAppearanceController>();
                LogAssert.Expect(LogType.Warning,
                    $"[CharacterSO] alex: falta RuntimeAnimatorController de ChefBlack. Respaldo: {backup}.");
                appearance.ApplyCharacter(copy, requested);

                var animator = actor.GetComponent<Animator>();
                Assert.That(appearance.CurrentOutfit, Is.EqualTo(backup));
                Assert.That(animator.runtimeAnimatorController, Is.SameAs(copy.GetAnimator(backup, false)));
                Assert.That(copy.GetPreviewSprite(appearance.CurrentOutfit, false),
                    Is.SameAs(backup == CharacterOutfit.Normal ? copy.normalPreview : copy.whiteChefPreview));

                copy.blackChefAnimator = original;
                if (appearance.CurrentOutfit != requested)
                    appearance.ApplyCharacter(copy, requested);

                Assert.That(appearance.CurrentOutfit, Is.EqualTo(requested));
                Assert.That(animator.runtimeAnimatorController, Is.SameAs(original));
                Assert.That(copy.GetPreviewSprite(appearance.CurrentOutfit, false), Is.SameAs(copy.blackChefPreview));
            }
            finally
            {
                Object.DestroyImmediate(actor);
            }
        }

        [Test]
        public void StrictCustomerNeverBorrowsChefResources()
        {
            copy = Object.Instantiate(Resources.Load<CharacterSO>("Characters/alex"));
            copy.normalPreview = null;
            copy.normalMovementSprites = null;
            copy.normalAnimator = null;
            Assert.That(copy.GetPreviewSprite(CharacterOutfit.Normal, false), Is.Null);
            Assert.That(copy.GetAnimator(CharacterOutfit.Normal, false), Is.Null);
            LogAssert.NoUnexpectedReceived();
        }
    }
}
#endif
