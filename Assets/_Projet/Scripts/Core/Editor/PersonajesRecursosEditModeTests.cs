#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using VillaDelChef.Characters;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    [TestFixture]
    [Category("QA_PERSONAJES_RECURSOS")]
    public sealed class PersonajesRecursosEditModeTests
    {
        private const string CharactersFolder = "Assets/_Projet/Resources/Characters";
        private readonly List<UnityEngine.Object> createdAssets = new List<UnityEngine.Object>();
        private readonly List<GameObject> createdObjects = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            CharacterCatalog.ResetCacheForTests();
            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null) UnityEngine.Object.DestroyImmediate(createdObjects[i]);
            }
            createdObjects.Clear();

            for (int i = createdAssets.Count - 1; i >= 0; i--)
            {
                if (createdAssets[i] != null) UnityEngine.Object.DestroyImmediate(createdAssets[i]);
            }
            createdAssets.Clear();
        }

        private static List<CharacterSO> LoadAllCast()
        {
            string[] guids = AssetDatabase.FindAssets("t:CharacterSO", new[] { CharactersFolder });
            var list = new List<CharacterSO>(guids.Length);
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var ch = AssetDatabase.LoadAssetAtPath<CharacterSO>(path);
                if (ch != null) list.Add(ch);
            }
            return list;
        }

        [Test]
        public void AllCast_HaveValidResourcesForEnabledRoles()
        {
            var cast = LoadAllCast();
            Assert.GreaterOrEqual(cast.Count, 41, "Se esperan al menos 41 CharacterSO en Resources/Characters.");

            foreach (var ch in cast)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(ch.characterID), $"characterID vacío en {ch.name}");
                Assert.IsNotNull(ch.normalAnimator, $"{ch.characterID}: falta normalAnimator.");
                Assert.IsTrue(ch.HasValidWalkAndIdle(out string walkErr), $"{ch.characterID}: {walkErr}");
                Assert.IsTrue(ch.HasCompleteOutfit(CharacterOutfit.Normal), $"{ch.characterID}: falta vestuario Normal completo.");

                if (ch.selectableAsPlayer)
                {
                    Assert.IsTrue(PrologueController.IsCarouselCharacterComplete(ch),
                        $"{ch.characterID}: selectableAsPlayer pero incompleto para carrusel.");
                }

                if (ch.selectableAsHelper)
                {
                    bool hasChef = ch.HasCompleteOutfit(CharacterOutfit.ChefBlack) ||
                                   ch.HasCompleteOutfit(CharacterOutfit.ChefWhite);
                    Assert.IsTrue(hasChef, $"{ch.characterID}: selectableAsHelper pero sin uniforme de chef completo.");
                }

                if (ch.canAppearAsCustomer)
                {
                    Assert.IsNotNull(ch.GetAnimator(CharacterOutfit.Normal, allowCrossOutfitFallback: false),
                        $"{ch.characterID}: cliente sin normalAnimator estricto.");
                }
            }
        }

        [Test]
        public void CharactersWithoutChefOutfit_NeverAppearAsHelper_AndUseStreetClothesOnlyAsPlayer()
        {
            var baseChar = Resources.Load<CharacterSO>("Characters/alex");
            Assert.IsNotNull(baseChar);

            var copy = UnityEngine.Object.Instantiate(baseChar);
            createdAssets.Add(copy);
            copy.characterID = "qa_no_chef_test";
            copy.blackChefAnimator = null;
            copy.whiteChefAnimator = null;
            copy.blackChefPreview = null;
            copy.whiteChefPreview = null;
            copy.selectableAsHelper = false;

            Assert.IsTrue(PrologueController.UsesStreetClothesOnly(copy));
            Assert.IsFalse(PrologueController.HasCompleteChefOutfit(copy));
            Assert.IsFalse(copy.HasCompleteOutfit(CharacterOutfit.ChefBlack));
            Assert.IsFalse(copy.HasCompleteOutfit(CharacterOutfit.ChefWhite));

            // Incluso si selectableAsHelper estuviera en true, no tiene uniforme de chef completo.
            copy.selectableAsHelper = true;
            var save = new SaveData { selectedHelperCharacterID = copy.characterID };
            Assert.IsNull(save.ResolveHelper(), "ResolveHelper no debe aceptar personajes sin uniforme de chef.");
        }

        [Test]
        public void MissingAnimators_FallbackPreventsInvisibleCharacterAndNullRef()
        {
            var baseChar = Resources.Load<CharacterSO>("Characters/alex");
            Assert.IsNotNull(baseChar);

            var copy = UnityEngine.Object.Instantiate(baseChar);
            createdAssets.Add(copy);
            copy.blackChefAnimator = null;
            copy.whiteChefAnimator = null;
            copy.normalAnimator = null;

            var go = new GameObject("QA_FallbackActor", typeof(SpriteRenderer));
            createdObjects.Add(go);
            var sr = go.GetComponent<SpriteRenderer>();
            var appearance = go.AddComponent<CharacterAppearanceController>();

            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex(@"\[CharacterSO\] alex: falta RuntimeAnimatorController"));
            Assert.DoesNotThrow(() => appearance.ApplyCharacter(copy, CharacterOutfit.ChefBlack, allowCrossOutfitFallback: true));
            Assert.IsNotNull(sr.sprite, "El respaldo anti-invisibilidad debe asignar un sprite aunque falten todos los animators.");

            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex(@"Intentando aplicar un CharacterSO nulo"));
            Assert.DoesNotThrow(() => appearance.ApplyCharacter(null, CharacterOutfit.Normal, allowCrossOutfitFallback: false));
        }

        [Test]
        public void Carousel_OmitsIncompleteCharacters()
        {
            var baseChar = Resources.Load<CharacterSO>("Characters/alex");
            Assert.IsNotNull(baseChar);

            var incomplete = UnityEngine.Object.Instantiate(baseChar);
            createdAssets.Add(incomplete);
            incomplete.normalPreview = null;
            incomplete.normalMovementSprites = Array.Empty<Sprite>();
            incomplete.normalAnimator = null;

            Assert.IsFalse(PrologueController.IsCarouselCharacterComplete(incomplete));
            Assert.IsFalse(PrologueController.IsCarouselCharacterComplete(null));
            Assert.IsTrue(PrologueController.IsCarouselCharacterComplete(baseChar));

            var host = new GameObject("QA_PrologueHost");
            host.SetActive(false);
            createdObjects.Add(host);
            var prologue = host.AddComponent<PrologueController>();

            var charsField = typeof(PrologueController).GetField("availableCharacters", BindingFlags.NonPublic | BindingFlags.Instance);
            var idsField = typeof(PrologueController).GetField("availableCharacterIds", BindingFlags.NonPublic | BindingFlags.Instance);
            var ensureMethod = typeof(PrologueController).GetMethod("EnsureCarouselCharacterLoaded", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(charsField);
            Assert.IsNotNull(idsField);
            Assert.IsNotNull(ensureMethod);

            var ids = (List<string>)idsField.GetValue(prologue);
            var chars = (List<CharacterSO>)charsField.GetValue(prologue);
            ids.Add("no_existe_personaje_qa");
            ids.Add("alex");
            chars.Add(null);
            chars.Add(null);

            var loaded = (CharacterSO)ensureMethod.Invoke(prologue, new object[] { 0 });
            Assert.IsNotNull(loaded, "Debe omitir el ID inválido/incompleto y cargar el siguiente completo.");
            Assert.AreEqual("alex", loaded.characterID);
            Assert.AreEqual(1, ids.Count, "El slot inválido debe haberse eliminado de availableCharacterIds.");
        }
    }
}
#endif
