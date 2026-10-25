#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using VillaDelChef.Characters;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTools
{
    // Read-only contact sheets of existing animation frames, with the idle floor reference in red.
    public sealed class CharacterAnimationStripQA
    {
        private const int QaLayer = 31;
        private readonly GameObject root;
        private readonly Camera camera;
        private readonly RenderTexture target;
        private readonly CharacterSO character;
        private readonly List<string> metrics = new List<string> { "outfit,clip,sample,sprite,texture,rect,packed,headDelta,floorDelta" };
        private static readonly string[] Clips = { "Idle_Down", "Walk_Right", "Cook_Down", "Cook_Up", "Cook_Left", "Cook_Right", "Pickup", "Carry_Serve" };
        private static readonly string[] Labels = { "Reposo", "Caminar", "Cocina sur", "Cocina norte", "Cocina oeste", "Cocina este", "Recoger", "Transportar" };

        public CharacterAnimationStripQA(CharacterSO character)
        {
            this.character = character; root = new GameObject("QA_FrameStrip_" + character.characterID); root.layer = QaLayer;
            camera = new GameObject("QA_StripCamera").AddComponent<Camera>(); camera.transform.SetParent(root.transform);
            camera.gameObject.layer = QaLayer; camera.cullingMask = 1 << QaLayer;
            camera.orthographic = true; camera.orthographicSize = 7.6f;
            camera.transform.position = new Vector3(8, -5.5f, -10); camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.17f, 0.21f, 0.23f); target = new RenderTexture(1920, 1440, 24); camera.targetTexture = target;
            Text(character.characterID, new Vector3(-1.9f, 1.8f), 0.12f);
            for (int row = 0; row < Clips.Length; row++) Text(Labels[row], new Vector3(-1.9f, -row * 1.6f + 0.75f), 0.07f);
            foreach (CharacterOutfit outfit in Enum.GetValues(typeof(CharacterOutfit)))
            {
                float x = (int)outfit * 5.6f;
                Text(outfit.ToString(), new Vector3(x + 0.3f, 1.5f), 0.1f);
                var controller = character.GetAnimator(outfit, false);
                if (controller == null || outfit == CharacterOutfit.Normal && !character.HasValidWalkAndIdle())
                { Text("Sin hoja propia", new Vector3(x + 0.3f, 0.5f), 0.09f); continue; }
                var sampleGO = new GameObject("Sampler", typeof(SpriteRenderer)); sampleGO.layer = QaLayer; var sample = sampleGO.GetComponent<SpriteRenderer>();
                // This renderer is only a geometry probe. Keeping it visible pollutes
                // the contact sheet with a full-size atlas sample at world origin.
                sample.enabled = false;
                var idle = controller.animationClips.FirstOrDefault(c => c.name == "Idle_Down");
                if (idle == null) { DestroyObject(sampleGO); continue; }
                var idleBinding = AnimationUtility.GetObjectReferenceCurveBindings(idle).First(b => b.propertyName == "m_Sprite");
                sample.sprite = AnimationUtility.GetObjectReferenceCurve(idle, idleBinding).First().value as Sprite;
                float idleScale = Scale(sample.sprite);
                float floor = sample.sprite.vertices.Min(v => v.y) * idleScale;
                float head = sample.sprite.vertices.Max(v => v.y) * idleScale;
                for (int row = 0; row < Clips.Length; row++)
                {
                    float y = -row * 1.6f;
                    var lineGO = new GameObject("Floor", typeof(LineRenderer)); lineGO.layer = QaLayer; lineGO.transform.SetParent(root.transform);
                    var line = lineGO.GetComponent<LineRenderer>(); line.positionCount = 2;
                    line.SetPositions(new[] { new Vector3(x - 0.3f, y + floor), new Vector3(x + 5.1f, y + floor) });
                    line.startWidth = line.endWidth = 0.018f; line.startColor = line.endColor = Color.red;
                    line.sharedMaterial = new Material(Shader.Find("Sprites/Default")); line.sortingOrder = 2;
                    var clip = controller.animationClips.FirstOrDefault(c => c.name == Clips[row]); if (clip == null) continue;
                    var binding = AnimationUtility.GetObjectReferenceCurveBindings(clip).First(b => b.propertyName == "m_Sprite");
                    var keys = AnimationUtility.GetObjectReferenceCurve(clip, binding);
                    for (int frame = 0; frame < 4; frame++)
                    {
                        sample.sprite = keys[Mathf.RoundToInt(frame * (keys.Length - 1) / 3f)].value as Sprite;
                        if (sample.sprite == null) continue;
                        var go = new GameObject(clip.name + "_" + frame, typeof(SpriteRenderer)); go.layer = QaLayer; go.transform.SetParent(root.transform);
                        var renderer = go.GetComponent<SpriteRenderer>(); renderer.sprite = sample.sprite; renderer.sortingOrder = 3;
                        float scale = Scale(sample.sprite); go.transform.localScale = Vector3.one * scale;
                        go.transform.position = new Vector3(x + frame * 1.4f + 0.4f, y);
                        float topDelta = sample.sprite.vertices.Max(v => v.y) * scale - head;
                        float floorDelta = sample.sprite.vertices.Min(v => v.y) * scale - floor;
                        Rect rect = sample.sprite.rect;
                        metrics.Add(string.Join(",", outfit.ToString(), clip.name, frame.ToString(),
                            sample.sprite.name, sample.sprite.texture.name,
                            $"{rect.x}:{rect.y}:{rect.width}:{rect.height}", sample.sprite.packed.ToString(),
                            topDelta.ToString(System.Globalization.CultureInfo.InvariantCulture), floorDelta.ToString(System.Globalization.CultureInfo.InvariantCulture)));
                    }
                }
                DestroyObject(sampleGO);
            }
        }
        private static float Scale(Sprite sprite)
        {
            Rect sourceRect = GetSourceSpriteRect(sprite, sprite.rect);
            return CharacterAppearanceController.TargetWorldHeight * sprite.pixelsPerUnit / sourceRect.height;
        }

        private static Rect GetSourceSpriteRect(Sprite sprite, Rect fallback)
        {
            string path = AssetDatabase.GetAssetPath(sprite);
            AssetImporter importer = !string.IsNullOrEmpty(path) ? AssetImporter.GetAtPath(path) : null;
            if (!(importer is TextureImporter)) return fallback;
            var serializedImporter = new SerializedObject(importer);
            SerializedProperty sprites = serializedImporter.FindProperty("m_SpriteSheet.m_Sprites");
            if (sprites == null || !sprites.isArray) return fallback;
            for (int index = 0; index < sprites.arraySize; index++)
            {
                SerializedProperty entry = sprites.GetArrayElementAtIndex(index);
                SerializedProperty name = entry.FindPropertyRelative("m_Name") ?? entry.FindPropertyRelative("name");
                if (name == null || name.stringValue != sprite.name) continue;
                SerializedProperty rect = entry.FindPropertyRelative("m_Rect") ?? entry.FindPropertyRelative("rect");
                if (rect != null) return rect.rectValue;
            }
            return fallback;
        }
        private void Text(string text, Vector3 position, float size)
        {
            var go = new GameObject("Label", typeof(TextMesh)); go.layer = QaLayer; go.transform.SetParent(root.transform); go.transform.position = position;
            var mesh = go.GetComponent<TextMesh>(); mesh.text = text; mesh.fontSize = 32; mesh.characterSize = size;
            mesh.color = Color.white; mesh.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            go.GetComponent<MeshRenderer>().sharedMaterial = mesh.font.material;
        }
        public void WriteAndDispose()
        {
            string directory = "Logs/CharacterAnimationQA"; Directory.CreateDirectory(directory);
            if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                camera.Render();
            }
            var previous = RenderTexture.active; RenderTexture.active = target;
            var pixels = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            pixels.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0); pixels.Apply();
            byte[] png = pixels.EncodeToPNG(); string name = "qa_strip_" + character.characterID + ".png";
            File.WriteAllBytes(Path.Combine(directory, name), png);
            string required = "Temp/QA_V2/" + character.characterID; Directory.CreateDirectory(required); File.WriteAllBytes(Path.Combine(required, name), png);
            File.WriteAllLines(Path.Combine(directory, character.characterID + "_geometry.csv"), metrics);
            RenderTexture.active = previous; camera.targetTexture = null; target.Release();
            DestroyObject(pixels); DestroyObject(target); DestroyObject(root);
        }

        private static void DestroyObject(UnityEngine.Object value)
        {
            if (value == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(value);
            else UnityEngine.Object.DestroyImmediate(value);
        }
    }
}
#endif
