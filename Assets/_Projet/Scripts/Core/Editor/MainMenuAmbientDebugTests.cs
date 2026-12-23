using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.UI.MainMenu;

namespace VillaDelChef.EditorTests
{
    public class MainMenuAmbientDebugTests
    {
        private Scene previewScene;

        [SetUp]
        public void SetUp()
        {
            previewScene = EditorSceneManager.OpenPreviewScene("Assets/_Projet/Scenes/01_MainMenu.unity");
            PreparePreviewCanvas();
        }

        /// <summary>
        /// En una escena de previsualización EditMode el componente Canvas no ejecuta su
        /// actualización de runtime: su RectTransform raíz conserva la escala (0,0,0)
        /// serializada en la escena y todas las coordenadas de mundo de la jerarquía colapsan
        /// al origen, invalidando cualquier medición con TransformPoint/InverseTransformPoint.
        /// Se restablece un canvas coherente (escala 1, 1920x1080) antes de medir.
        /// </summary>
        private void PreparePreviewCanvas()
        {
            Canvas canvas = previewScene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Canvas>(true))
                .FirstOrDefault(found => found != null && found.isRootCanvas);
            Assert.IsNotNull(canvas, "01_MainMenu debe tener un Canvas raíz.");

            // Primero se vacía el layout pendiente y luego se fijan valores deterministas
            // (en batchmode no hay Game View que dimensione el canvas).
            Canvas.ForceUpdateCanvases();
            var canvasRect = (RectTransform)canvas.transform;
            canvasRect.localScale = Vector3.one;
            canvasRect.localPosition = Vector3.zero;
            canvasRect.sizeDelta = new Vector2(1920f, 1080f);
        }

        [TearDown]
        public void TearDown()
        {
            // La escena de previsualización SIEMPRE se cierra, incluso si una aserción falla a mitad
            // de la prueba: una escena abierta contamina los SetUp de suites posteriores que crean
            // escenas aditivas (pass37: "Cannot create a new scene additively with an untitled scene unsaved").
            if (previewScene.IsValid() && previewScene.isLoaded)
            {
                EditorSceneManager.ClosePreviewScene(previewScene);
            }
        }

        [Test]
        public void Menu_UsesCompleteDirectionalFramesOnThePavement()
        {
            Scene scene = previewScene;
            var random = Random.state;
            try
            {
                var spawner = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<AmbientCharacterSpawner>(true)).Single();
                var menu = spawner.GetComponent<MainMenuVisualController>();
                Assert.IsTrue(spawner.enabled && spawner.enableAmbientSpawning);
                Assert.IsNotNull(spawner.ambientContainer);
                spawner.InitializeSpawner();
                CollectionAssert.IsSubsetOf(new[] { "bruno", "elena", "marina", "mauricio", "sofia" },
                    spawner.AvailableFriends.Select(friend => friend.characterID).ToArray());
                Assert.AreEqual(4, spawner.predefinedPaths.Count);
                foreach (var path in spawner.predefinedPaths)
                {
                    Assert.GreaterOrEqual(path.Count, 2);
                    Assert.IsTrue(path.ValidateRouteAgainstObstacles(spawner.obstacleZones, out var error), error);
                    foreach (var point in path.waypoints)
                    {
                        Assert.AreEqual(path.GetWaypoint(0).position.y, point.position.y);
                        Assert.That(point.position.y, Is.InRange(-340f, -230f));
                        Assert.That(point.position.x, Is.InRange(-560f, -120f));
                        Assert.Less(point.position.y + 128, 150f, "Logo integrado en el fondo");
                    }
                }

                Assert.IsTrue(spawner.TrySpawnAmbientCharacter());
                Assert.IsTrue(spawner.TrySpawnAmbientCharacter());
                var actor = spawner.ActiveActors[0];
                var image = actor.characterImage;
                Assert.IsNull(image.GetComponentInParent<RectMask2D>());
                Assert.IsNull(image.GetComponentInParent<Mask>());
                foreach (var friend in spawner.AvailableFriends)
                {
                    Assert.IsTrue(AmbientCharacterActor.HasMenuFrames(friend), friend.characterID);
                    var sheet = new Texture2D(2, 2);
                    try
                    {
                        string file = AssetDatabase.GetAssetPath(friend.normalMovementSprites[16]);
                        StringAssert.EndsWith("movimientos_rnormal_reconstructed.png", file);
                        Assert.IsTrue(sheet.LoadImage(File.ReadAllBytes(file)));
                        foreach (var path in spawner.predefinedPaths)
                        {
                            actor.Initialize(friend, path, null);
                            Assert.AreEqual(path.GetWaypoint(0).position, actor.LogicalPosition);
                            Assert.AreEqual(Vector3.one, actor.ActorRoot.localScale);
                            Assert.AreEqual(Vector3.one, actor.VisualRoot.localScale);
                            Assert.AreEqual(Vector3.one, image.rectTransform.localScale);
                            Assert.AreEqual(new Vector2(.5f, 0), actor.ActorRoot.pivot);
                            Assert.AreEqual(Image.Type.Simple, image.type);
                            Assert.IsTrue(image.preserveAspect && !image.useSpriteMesh);
                            var delta = path.GetWaypoint(1).position - actor.LogicalPosition;
                            var direction = CharacterAnimationUtility.GetDirectionFromDelta(delta);
                            Assert.AreEqual(delta.x > 0 ? FacingDirection.Right : FacingDirection.Left, direction);
                            Assert.AreEqual(direction, actor.LastFacingDirection);
                            Assert.AreEqual(CharacterAction.Walk, actor.CurrentAction);
                            Assert.AreSame(friend.normalMovementSprites[delta.x > 0 ? 28 : 20], image.sprite);
                            foreach (var action in new[] { CharacterAction.Idle, CharacterAction.Walk })
                            {
                                actor.SetAction(action, direction);
                                int start = (delta.x > 0 ? 24 : 16) + (action == CharacterAction.Walk ? 4 : 0);
                                for (int i = 0; i < 4; i++)
                                {
                                    Assert.IsTrue(image.enabled);
                                    Assert.AreSame(friend.normalMovementSprites[start + i], image.sprite);
                                    Assert.AreEqual(image.sprite.rect.size, image.rectTransform.rect.size);
                                    if (path == spawner.predefinedPaths[0] || path == spawner.predefinedPaths[1])
                                        CheckPixels(sheet, image, actor.ActorRoot, start + i);
                                    actor.spriteAnimator.UpdateAnimation(1f / actor.spriteAnimator.CurrentFps);
                                }
                            }
                        }
                    }
                    finally { Object.DestroyImmediate(sheet); }
                }

                var viewport = (RectTransform)spawner.ambientContainer.parent;
                viewport.anchorMin = viewport.anchorMax = Vector2.one * .5f;
                viewport.sizeDelta = new Vector2(1920, 1080);
                menu.backgroundAspectFitter.enabled = false;
                var bg = menu.villaBackgroundImage.rectTransform;
                bg.anchorMin = bg.anchorMax = Vector2.one * .5f;
                bg.sizeDelta = viewport.sizeDelta;
                bg.position = viewport.position;
                var panel = menu.menuButtonsPanel;
                panel.gameObject.SetActive(true);
                panel.position = viewport.position;
                actor.ActorRoot.anchoredPosition = new Vector2(-480, -242);
                var front = spawner.ActiveActors[1];
                front.ActorRoot.anchoredPosition = new Vector2(-350, -338);
                spawner.RefreshPresentation();
                Assert.Less(actor.transform.GetSiblingIndex(), front.transform.GetSiblingIndex());
                Assert.AreEqual(1f, actor.GetComponent<CanvasGroup>().alpha);
                panel.position = image.rectTransform.position;
                spawner.RefreshPresentation();
                Assert.AreEqual(0f, actor.GetComponent<CanvasGroup>().alpha);
                panel.gameObject.SetActive(false);
                actor.ActorRoot.anchoredPosition = new Vector2(-950, -242);
                spawner.RefreshPresentation();
                Assert.AreEqual(0f, actor.GetComponent<CanvasGroup>().alpha);
            }
            finally
            {
                Random.state = random;
            }
        }

        [Test]
        public void Menu_SoleCalibrationMatchesSourceIncludingPendingSheets()
        {
            foreach (var friend in Resources.LoadAll<VillaDelChef.ScriptableObjects.CharacterSO>("Characters"))
            {
                if (friend == null || friend.characterID == "juan") continue;
                var frames = friend.normalMovementSprites;
                if (frames == null || frames.Length < 32 || frames[16] == null) continue;
                var path = AssetDatabase.GetAssetPath(frames[16]);
                if (!path.EndsWith("movimientos_rnormal_reconstructed.png")) continue;
                var sheet = new Texture2D(2, 2);
                try
                {
                    Assert.IsTrue(sheet.LoadImage(File.ReadAllBytes(path)), path);
                    var idle = friend.menuIdleSolePixels;
                    for (int i = 16; i < 32; i++)
                    {
                        int x = i % 4 * 128;
                        int y = sheet.height - (i / 4 + 1) * 128;
                        var pixels = sheet.GetPixels(x, y, 128, 128);
                        int first = System.Array.FindIndex(pixels, pixel => pixel.a > 0);
                        int expected = i % 8 >= 4 ? 6 : (i < 24 ? idle.x : idle.y);
                        Assert.Greater(first, 0, friend.characterID);
                        Assert.AreEqual(expected, first / 128, $"{friend.characterID} frame {i}");
                    }
                    if (friend.IsAmbientEligible)
                        Assert.AreEqual(idle == new Vector2Int(6, 6),
                            AmbientCharacterActor.HasMenuFrames(friend), friend.characterID);
                }
                finally
                {
                    Object.DestroyImmediate(sheet);
                }
            }
        }

        private static void CheckPixels(Texture2D sheet, Image image, RectTransform feet, int index)
        {
            var rect = image.sprite.rect;
            Assert.AreEqual(new Rect(index % 4 * 128, sheet.height - (index / 4 + 1) * 128, 128, 128), rect);
            var pixels = sheet.GetPixels((int)rect.x, (int)rect.y, 128, 128);
            int first = System.Array.FindIndex(pixels, p => p.a > 0);
            int last = System.Array.FindLastIndex(pixels, p => p.a > 0);
            Assert.Greater(first, 0);
            Assert.AreEqual(6, first / 128);
            Assert.That(last / 128, Is.InRange(100, 126));
            int topWidth = 0;
            for (int x = 0; x < 128; x++)
                if (pixels[last / 128 * 128 + x].a > 80f / 255f) topWidth++;
            Assert.Less(topWidth, 32, "Corte plano de cabeza dentro del margen transparente");
            var rt = image.rectTransform;
            var visualParent = image.transform.parent as RectTransform;
            Vector2 visualAnchored = visualParent != null ? visualParent.anchoredPosition : Vector2.zero;
            var sole = rt.TransformPoint(new Vector3(0, rt.rect.yMin + first / 128, 0));
            float soleVsFeet = feet.InverseTransformPoint(sole).y;
            Assert.AreEqual(0f, soleVsFeet, .001f,
                $"Frame {index}: la primera fila opaca ({first / 128}) no coincide con los pies. " +
                $"soleVsFeet={soleVsFeet}, imageRect={rt.rect}, feet={feet.rect}, " +
                $"imageWorld={rt.position}, feetWorld={feet.position}, " +
                $"visualRootAnchored={visualAnchored}.");
        }
    }
}
