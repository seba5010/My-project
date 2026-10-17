#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTools
{
    // Explicit reviews of legacy names. A changed image requires a fresh review.
    public static class CharacterSourceReview
    {
        [Serializable] public class Entry
        {
            public string path, characterID, sha256, reason;
            public CharacterOutfit outfit;
            public bool movement;
            public bool approvedForLink;
        }
        [Serializable] private class Catalog { public Entry[] entries = Array.Empty<Entry>(); }
        private const string CatalogPath = "Assets/_Projet/Documentation/CHARACTER_SOURCE_REVIEW.json";
        public static Entry Find(string assetPath)
        {
            if (!File.Exists(CatalogPath)) return null;
            var catalog = JsonUtility.FromJson<Catalog>(File.ReadAllText(CatalogPath));
            string normalized = assetPath.Replace('\\', '/');
            var entry = catalog?.entries?.FirstOrDefault(e => e.path == normalized);
            if (entry == null || !File.Exists(entry.path)) return null;
            using (var hash = SHA256.Create())
            using (var stream = File.OpenRead(entry.path))
            {
                string actual = BitConverter.ToString(hash.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
                return actual == entry.sha256 ? entry : null;
            }
        }
        public static bool IsLinkedReview(string assetPath)
        {
            var entry = Find(assetPath); if (entry == null || !entry.approvedForLink) return false;
            var character = Resources.Load<CharacterSO>("Characters/" + entry.characterID);
            if (character == null) return false;
            if (!entry.movement)
                return AssetDatabase.GetAssetPath(character.GetPreviewSprite(entry.outfit, false)) == entry.path;
            var controller = character.GetAnimator(entry.outfit, false);
            if (controller == null) return false;
            string derived = $"Assets/_Projet/Generated/CharacterSprites/{entry.characterID}/movimientos_rnormal_normalized.png";
            return controller.animationClips.Any(clip => AnimationUtility.GetObjectReferenceCurveBindings(clip)
                .Any(binding => AnimationUtility.GetObjectReferenceCurve(clip, binding)
                    .Any(key => key.value is Sprite sprite && (AssetDatabase.GetAssetPath(sprite) == entry.path || AssetDatabase.GetAssetPath(sprite) == derived))));
        }
    }
}
#endif
