#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VillaDelChef.Customers;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTools
{
    public static class CustomerOrderBubbleVisualQA
    {
        [Serializable]
        private sealed class CharacterResult
        {
            public string characterID;
            public string displayName;
            public int framesChecked;
            public bool passed;
            public string detail;
        }

        [Serializable]
        private sealed class QaResult
        {
            public bool passed;
            public string recipeID;
            public string recipeName;
            public string capture16x9;
            public string capture20x9;
            public List<CharacterResult> characters = new List<CharacterResult>();
        }

        public static void RunBatch()
        {
            QaResult result = new QaResult();
            var objects = new List<UnityEngine.Object>();

            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                string projectRoot = Directory.GetParent(Application.dataPath).FullName;
                string outputDirectory = GetOutputDirectory(projectRoot);
                Directory.CreateDirectory(outputDirectory);

                RecipeSO recipe = AssetDatabase.LoadAssetAtPath<RecipeSO>(
                    "Assets/_Projet/Resources/Recipes/rec_completo_italiano.asset");
                if (recipe == null || recipe.finishedDishSprite == null)
                {
                    throw new InvalidOperationException("rec_completo_italiano o finishedDishSprite no disponible.");
                }

                result.recipeID = recipe.recipeID;
                result.recipeName = recipe.recipeName;

                Camera camera = CreateCamera(objects);
                CreateBackdrop(objects);

                string[] characterIDs = { "dafne", "alex", "andres_arica" };
                float[] positions = { -3.2f, 0f, 3.2f };

                for (int index = 0; index < characterIDs.Length; index++)
                {
                    CharacterSO character = AssetDatabase.LoadAssetAtPath<CharacterSO>(
                        $"Assets/_Projet/Resources/Characters/{characterIDs[index]}.asset");
                    if (character == null || character.normalPreview == null)
                    {
                        throw new InvalidOperationException($"CharacterSO incompleto: {characterIDs[index]}");
                    }

                    GameObject customerObject = new GameObject($"Customer_{characterIDs[index]}");
                    objects.Add(customerObject);
                    customerObject.transform.position = new Vector3(positions[index], -2.25f, 0f);

                    SpriteRenderer renderer = customerObject.AddComponent<SpriteRenderer>();
                    renderer.sprite = character.normalPreview;
                    renderer.sortingOrder = 10;
                    renderer.flipX = index == 2;
                    NormalizeCharacterHeight(customerObject.transform, renderer.sprite, 2.15f);

                    CustomerController controller = customerObject.AddComponent<CustomerController>();
                    controller.characterAppearance = character;
                    controller.characterRenderer = renderer;
                    controller.orderedDish = recipe;
                    controller.RefreshOrderBubblePresentation();
                    controller.orderBubble.SetActive(true);
                    controller.patienceBar.SetActive(true);

                    CharacterResult characterResult = ValidateCharacter(controller, character, recipe);
                    result.characters.Add(characterResult);
                    CreateStateLabel(objects, positions[index], index == 0 ? "CAMINANDO" : index == 1 ? "SENTADO" : "GIRO IZQ.");
                }

                result.capture16x9 = Path.Combine(outputDirectory, "customer_bubble_16x9.png");
                result.capture20x9 = Path.Combine(outputDirectory, "customer_bubble_20x9.png");
                Warmup(camera);
                Capture(camera, 1920, 1080, result.capture16x9);
                Capture(camera, 2400, 1080, result.capture20x9);

                result.passed = result.characters.TrueForAll(item => item.passed);
                File.WriteAllText(
                    Path.Combine(outputDirectory, "result.json"),
                    JsonUtility.ToJson(result, true));

                Debug.Log($"[CustomerOrderBubbleVisualQA] PASS={result.passed} output={outputDirectory}");
                EditorApplication.Exit(result.passed ? 0 : 1);
            }
            catch (Exception exception)
            {
                result.passed = false;
                string projectRoot = Directory.GetParent(Application.dataPath).FullName;
                string outputDirectory = GetOutputDirectory(projectRoot);
                Directory.CreateDirectory(outputDirectory);
                File.WriteAllText(
                    Path.Combine(outputDirectory, "result.json"),
                    JsonUtility.ToJson(result, true));
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
            finally
            {
                foreach (UnityEngine.Object item in objects)
                {
                    if (item != null)
                    {
                        UnityEngine.Object.DestroyImmediate(item);
                    }
                }
            }
        }

        private static CharacterResult ValidateCharacter(
            CustomerController controller,
            CharacterSO character,
            RecipeSO recipe)
        {
            CharacterResult result = new CharacterResult
            {
                characterID = character.characterID,
                displayName = character.displayName,
                passed = true,
                detail = "OK"
            };

            var frames = new List<Sprite> { character.normalPreview };
            if (character.normalMovementSprites != null)
            {
                foreach (Sprite frame in character.normalMovementSprites)
                {
                    if (frame != null && !frames.Contains(frame))
                    {
                        frames.Add(frame);
                    }
                    if (frames.Count >= 9)
                    {
                        break;
                    }
                }
            }

            try
            {
                foreach (Sprite frame in frames)
                {
                    controller.characterRenderer.sprite = frame;
                    NormalizeCharacterHeight(controller.transform, frame, 2.15f);
                    controller.RefreshOrderBubblePresentation();

                    float expectedY = controller.characterRenderer.bounds.max.y + 0.12f;
                    float bubbleBottomY = GetBubbleBottomY(controller);
                    if (Mathf.Abs(bubbleBottomY - expectedY) > 0.002f)
                    {
                        throw new InvalidOperationException("El borde inferior del bocadillo no mantiene separación sobre la cabeza.");
                    }

                    Transform cloudTransform = controller.orderBubble.transform.Find("BubbleBG");
                    SpriteRenderer cloudRenderer = cloudTransform != null ? cloudTransform.GetComponent<SpriteRenderer>() : null;
                    float expectedWidth = Mathf.Clamp(controller.characterRenderer.bounds.size.x * 1.05f, 0.55f, 1.0f);
                    if (cloudRenderer == null || Mathf.Abs(cloudRenderer.bounds.size.x - expectedWidth) > 0.02f)
                    {
                        throw new InvalidOperationException("El ancho de la nube no es proporcional al personaje.");
                    }

                    Bounds cloudBounds = cloudRenderer.bounds;
                    Bounds iconBounds = controller.orderIconRenderer.bounds;
                    const float iconTolerance = 0.001f;
                    if (iconBounds.min.x < cloudBounds.min.x - iconTolerance ||
                        iconBounds.max.x > cloudBounds.max.x + iconTolerance ||
                        iconBounds.min.y < cloudBounds.min.y - iconTolerance ||
                        iconBounds.max.y > cloudBounds.max.y + iconTolerance)
                    {
                        throw new InvalidOperationException("El ícono del plato sobresale de la nube.");
                    }
                    if (controller.customerNameText.text != character.displayName ||
                        controller.recipeNameText.text != recipe.recipeName ||
                        controller.orderIconRenderer.sprite != recipe.finishedDishSprite)
                    {
                        throw new InvalidOperationException("Nombre, receta o plato no coinciden con los datos canónicos.");
                    }
                    result.framesChecked++;
                }
            }
            catch (Exception exception)
            {
                result.passed = false;
                result.detail = exception.Message;
            }

            controller.characterRenderer.sprite = character.normalPreview;
            NormalizeCharacterHeight(controller.transform, character.normalPreview, 2.15f);
            controller.RefreshOrderBubblePresentation();
            return result;
        }

        private static float GetBubbleBottomY(CustomerController controller)
        {
            float bottomY = float.PositiveInfinity;
            foreach (SpriteRenderer renderer in controller.orderBubble.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (renderer != null && renderer.sprite != null)
                {
                    bottomY = Mathf.Min(bottomY, renderer.bounds.min.y);
                }
            }
            return bottomY;
        }

        private static Camera CreateCamera(List<UnityEngine.Object> objects)
        {
            GameObject cameraObject = new GameObject("CustomerBubbleQACamera");
            objects.Add(cameraObject);
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5.1f;
            camera.transform.position = new Vector3(0f, 0.7f, -10f);
            camera.backgroundColor = new Color(0.16f, 0.11f, 0.09f);
            camera.clearFlags = CameraClearFlags.SolidColor;
            return camera;
        }

        private static string GetOutputDirectory(string projectRoot)
        {
            return Path.Combine(
                projectRoot,
                "Assets",
                "_Projet",
                "Documentation",
                "QA",
                "Customers",
                "Codex",
                "20261019",
                "VisualBubble");
        }

        private static void CreateBackdrop(List<UnityEngine.Object> objects)
        {
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Quad);
            objects.Add(floor);
            floor.name = "Floor";
            floor.transform.position = new Vector3(0f, -2.35f, 2f);
            floor.transform.localScale = new Vector3(18f, 2f, 1f);
            Renderer renderer = floor.GetComponent<Renderer>();
            renderer.sharedMaterial = new Material(Shader.Find("Sprites/Default"));
            renderer.sharedMaterial.color = new Color(0.42f, 0.25f, 0.14f);
            objects.Add(renderer.sharedMaterial);
        }

        private static void CreateStateLabel(List<UnityEngine.Object> objects, float x, string value)
        {
            GameObject labelObject = new GameObject($"Label_{value}");
            objects.Add(labelObject);
            labelObject.transform.position = new Vector3(x, -3.75f, 0f);
            TextMesh label = labelObject.AddComponent<TextMesh>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = 40;
            label.characterSize = 0.06f;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.color = new Color(1f, 0.86f, 0.6f);
            label.text = value;
            labelObject.GetComponent<MeshRenderer>().sortingOrder = 40;
        }

        private static void NormalizeCharacterHeight(Transform transform, Sprite sprite, float height)
        {
            float spriteHeight = sprite != null ? sprite.bounds.size.y : 1f;
            float scale = spriteHeight > 0.001f ? height / spriteHeight : 1f;
            transform.localScale = new Vector3(scale, scale, 1f);
        }

        private static void Capture(Camera camera, int width, int height, string path)
        {
            RenderTexture renderTexture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            RenderTexture previous = RenderTexture.active;

            try
            {
                camera.targetTexture = renderTexture;
                RenderTexture.active = renderTexture;
                camera.Render();
                texture.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
                texture.Apply();
                File.WriteAllBytes(path, texture.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = previous;
                UnityEngine.Object.DestroyImmediate(texture);
                UnityEngine.Object.DestroyImmediate(renderTexture);
            }
        }

        private static void Warmup(Camera camera)
        {
            RenderTexture renderTexture = RenderTexture.GetTemporary(320, 180, 24, RenderTextureFormat.ARGB32);
            RenderTexture previous = RenderTexture.active;

            try
            {
                camera.targetTexture = renderTexture;
                RenderTexture.active = renderTexture;
                camera.Render();
                camera.Render();
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(renderTexture);
            }
        }
    }
}
#endif
