#if UNITY_EDITOR
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Building.Decorations;
using VillaDelChef.Interaction;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTools.Tests
{
    public class TuliluffyIntegrationEditModeTests
    {
        private static readonly string[] Variants =
            { "terracota", "azul", "crema", "verde", "roja", "madera", "flor" };

        [Test]
        public void AllTuliluffyPrefabs_KeepFurnitureAndInteractions()
        {
            foreach (string key in Variants)
            {
                string id = "decor_tuliluffy_" + key;
                var so = AssetDatabase.LoadAssetAtPath<FurnitureSO>("Assets/_Projet/Resources/Furniture/" + id + ".asset");
                Assert.IsNotNull(so, "Falta FurnitureSO: " + id);
                Assert.AreEqual(FurnitureCategory.Decoracion, so.category);
                Assert.AreEqual(id, so.furnitureID);
                Assert.AreEqual(1, so.sizeX);
                Assert.AreEqual(1, so.sizeY);
                var prefab = so.prefab;
                Assert.IsNotNull(prefab, "Prefab no asignado: " + id);
                Assert.IsNotNull(prefab.GetComponent<GridObject>());
                var bridge = prefab.GetComponent<TuliluffyActionBridge>();
                Assert.IsNotNull(bridge, "Falta TuliluffyActionBridge: " + id);
                Assert.IsTrue(bridge is IInteractable, "No se integró al input existente");
                var tapArea = prefab.transform.Find("TuliluffyTapArea");
                Assert.IsNotNull(tapArea, "Falta hitbox: " + id);
                var collider = tapArea.GetComponent<BoxCollider2D>();
                Assert.IsNotNull(collider);
                Assert.IsTrue(collider.isTrigger, "La hitbox NO debe bloquear al jugador");
                var anim = prefab.GetComponentInChildren<TuliluffyPersonalityAnimator>(true);
                Assert.IsNotNull(anim, "No hay PersonalityAnimator: " + id);
                Assert.IsNotNull(anim.idleFrames);
                Assert.AreEqual(16, anim.idleFrames.Length);
                Assert.IsNotNull(anim.animations);
                Assert.AreEqual(13, anim.animations.Length);
                Assert.IsNull(prefab.GetComponentInChildren<TuliluffySwayAnimator>(true),
                    "No se deben ejecutar simultáneamente sway y personality sobre el SpriteRenderer");
            }
        }

        [Test]
        public void AnimationsHaveSprites_AndCorrectFootprint()
        {
            foreach (string key in Variants)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                    "Assets/_Projet/Prefabs/Furniture/Tuliluffy/Tuliluffy_" + key + ".prefab");
                Assert.IsNotNull(prefab);
                var anim = prefab.GetComponentInChildren<TuliluffyPersonalityAnimator>(true);
                foreach (var sequence in anim.animations)
                {
                    Assert.IsNotNull(sequence);
                    Assert.IsFalse(string.IsNullOrEmpty(sequence.key));
                    Assert.IsTrue(sequence.frames.Length == (sequence.key == "parpadeo" ? 8 : 12));
                    foreach (var frame in sequence.frames) Assert.IsNotNull(frame, key + "/" + sequence.key);
                }
            }
        }
    }
}
#endif
