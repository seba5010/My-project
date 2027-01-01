#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using VillaDelChef.Characters;
using VillaDelChef.Core;
using VillaDelChef.Narrative.V8;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI.Multiplayer;

namespace VillaDelChef.EditorTests
{
    [TestFixture]
    [Category("VDC_VALENTIN")]
    public sealed class ValentinEditModeTests
    {
        [Test]
        public void Valentin_ExisteConIdYNombreCorrectos()
        {
            CharacterSO valentin = Resources.Load<CharacterSO>("Characters/valentin");
            Assert.IsNotNull(valentin, "Falta Resources/Characters/valentin.asset.");
            Assert.AreEqual("valentin", valentin.characterID);
            Assert.AreEqual("Valentín", valentin.displayName);
            Assert.IsFalse(valentin.usesCustomLayout);
        }

        [Test]
        public void Valentin_TieneTresFotosTresAnimadoresY64Sprites()
        {
            CharacterSO valentin = Resources.Load<CharacterSO>("Characters/valentin");
            Assert.IsNotNull(valentin);

            Assert.IsNotNull(valentin.normalPreview, "Falta normalPreview.");
            Assert.IsNotNull(valentin.blackChefPreview, "Falta blackChefPreview.");
            Assert.IsNotNull(valentin.whiteChefPreview, "Falta whiteChefPreview.");
            Assert.IsNotNull(valentin.portrait, "Falta portrait.");

            Assert.IsNotNull(valentin.normalAnimator, "Falta normalAnimator.");
            Assert.IsNotNull(valentin.blackChefAnimator, "Falta blackChefAnimator.");
            Assert.IsNotNull(valentin.whiteChefAnimator, "Falta whiteChefAnimator.");

            Assert.IsNotNull(valentin.normalMovementSprites);
            Assert.AreEqual(64, valentin.normalMovementSprites.Length, "Debe tener 64 sprites de movimiento.");
            for (int i = 0; i < valentin.normalMovementSprites.Length; i++)
            {
                Assert.IsNotNull(valentin.normalMovementSprites[i], $"Sprite nulo en indice {i}.");
            }
        }

        [Test]
        public void ValentinYConny_CoincidenEnPpuTamanoDeCeldaYPivote()
        {
            CharacterSO conny = Resources.Load<CharacterSO>("Characters/conny");
            CharacterSO valentin = Resources.Load<CharacterSO>("Characters/valentin");
            Assert.IsNotNull(conny, "Falta conny.asset.");
            Assert.IsNotNull(valentin, "Falta valentin.asset.");

            Assert.AreEqual(64, conny.normalMovementSprites.Length);
            Assert.AreEqual(64, valentin.normalMovementSprites.Length);

            Sprite connyFrame = conny.normalMovementSprites[0];
            Sprite valentinFrame = valentin.normalMovementSprites[0];
            Assert.AreEqual(connyFrame.pixelsPerUnit, valentinFrame.pixelsPerUnit, 0.001f);
            Assert.AreEqual(connyFrame.rect.width, valentinFrame.rect.width, 0.001f);
            Assert.AreEqual(connyFrame.rect.height, valentinFrame.rect.height, 0.001f);
            Assert.AreEqual(connyFrame.pivot.x, valentinFrame.pivot.x, 0.01f);
            Assert.AreEqual(connyFrame.pivot.y, valentinFrame.pivot.y, 0.01f);

            string connySheet = AssetDatabase.GetAssetPath(connyFrame);
            string valentinSheet = AssetDatabase.GetAssetPath(valentinFrame);
            TextureImporter connyImp = AssetImporter.GetAtPath(connySheet) as TextureImporter;
            TextureImporter valentinImp = AssetImporter.GetAtPath(valentinSheet) as TextureImporter;
            Assert.IsNotNull(connyImp);
            Assert.IsNotNull(valentinImp);
            Assert.AreEqual(connyImp.spritePixelsPerUnit, valentinImp.spritePixelsPerUnit, 0.001f);
            Assert.AreEqual(connyImp.filterMode, valentinImp.filterMode);
            Assert.AreEqual(connyImp.textureCompression, valentinImp.textureCompression);
        }

        [Test]
        public void Valentin_TieneCuatroFamiliasExtendidasConCuatroDirecciones()
        {
            CharacterExtendedAnimationSetSO set =
                Resources.Load<CharacterExtendedAnimationSetSO>("CharacterExtendedAnimations/valentin");
            Assert.IsNotNull(set, "Falta CharacterExtendedAnimations/valentin.asset.");
            Assert.AreEqual("valentin", set.CharacterID);
            Assert.IsNotNull(set.Frames);
            Assert.AreEqual(64, set.Frames.Length);

            foreach (CharacterExtendedAction action in Enum.GetValues(typeof(CharacterExtendedAction)))
            {
                foreach (CharacterDirection direction in Enum.GetValues(typeof(CharacterDirection)))
                {
                    AnimationClip clip = set.GetClip(action, direction);
                    Assert.IsNotNull(clip, $"Falta clip extendido {action} {direction}.");
                }
            }
        }

        [Test]
        public void Valentin_EsElegibleComoJugadorAyudanteYCliente_YNoEstaDeshabilitado()
        {
            Assert.IsFalse(TemporarilyDisabledCharacters.IsDisabled("valentin"));

            CharacterCatalog.ResetCacheForTests();
            List<string> players = CharacterCatalog.GetIds(CharacterFilter.Player);
            List<string> helpers = CharacterCatalog.GetIds(CharacterFilter.Helper);
            List<string> customers = CharacterCatalog.GetIds(CharacterFilter.Customer);

            Assert.IsTrue(players.Any(id => string.Equals(id, "valentin", StringComparison.OrdinalIgnoreCase)),
                "valentin debe aparecer como jugador elegible.");
            Assert.IsTrue(helpers.Any(id => string.Equals(id, "valentin", StringComparison.OrdinalIgnoreCase)),
                "valentin debe aparecer como ayudante elegible.");
            Assert.IsTrue(customers.Any(id => string.Equals(id, "valentin", StringComparison.OrdinalIgnoreCase)),
                "valentin debe aparecer como cliente elegible.");
        }

        [Test]
        public void Valentin_SinPerfilV8UsaRespaldoYTieneLaminaPelea()
        {
            var bank = new V8ConversationBank();
            Assert.IsFalse(bank.HasProfile("valentin"));

            string frase = FrasesVs.Elegir("valentin", true, 0);
            Assert.IsFalse(string.IsNullOrWhiteSpace(frase), "FrasesVs debe devolver respaldo comun.");

            Assert.DoesNotThrow(() =>
            {
                Sprite[] hoja = HojaPelea.Cargar("valentin", CharacterOutfit.ChefBlack);
                Assert.IsNotNull(hoja, "Valentin ya tiene su lamina de pelea con uniforme negro.");
                Assert.AreEqual(24, hoja.Length, "La lamina de pelea debe traer sus 24 poses.");
            });
        }
    }
}
#endif
