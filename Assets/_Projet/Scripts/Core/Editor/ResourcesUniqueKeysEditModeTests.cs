#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace VillaDelChef.EditorTests
{
    [TestFixture]
    [Category("VDC_L4_12_RESOURCES")]
    public sealed class ResourcesUniqueKeysEditModeTests
    {
        public sealed class KeyLocation
        {
            public string Root;
            public string FilePath;

            public KeyLocation(string root, string filePath)
            {
                Root = root;
                FilePath = filePath;
            }
        }

        [Test]
        public void ResourcesFolders_DoNotHaveDuplicateLoadKeysAcrossDifferentRoots()
        {
            string assetsPath = Path.GetFullPath(Application.dataPath);
            List<string> resourceRoots = new List<string>();
            CollectDirectoriesNamedResources(assetsPath, resourceRoots);

            Dictionary<string, List<KeyLocation>> keyToLocations = new Dictionary<string, List<KeyLocation>>(StringComparer.Ordinal);
            for (int i = 0; i < resourceRoots.Count; i++)
            {
                string root = resourceRoots[i];
                List<string> files = new List<string>();
                CollectFilesIgnoringTildeDirectories(root, files);

                for (int j = 0; j < files.Count; j++)
                {
                    string filePath = files[j];
                    string extension = Path.GetExtension(filePath);
                    if (string.Equals(extension, ".meta", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    string key = ComputeResourceKey(root, filePath);
                    if (string.IsNullOrEmpty(key))
                    {
                        continue;
                    }

                    List<KeyLocation> locations;
                    bool found = keyToLocations.TryGetValue(key, out locations);
                    if (!found)
                    {
                        locations = new List<KeyLocation>();
                        keyToLocations.Add(key, locations);
                    }

                    locations.Add(new KeyLocation(root, filePath));
                }
            }

            List<string> collisions = new List<string>();
            List<string> keys = new List<string>(keyToLocations.Keys);
            keys.Sort(StringComparer.Ordinal);
            for (int i = 0; i < keys.Count; i++)
            {
                string key = keys[i];
                List<KeyLocation> locations = keyToLocations[key];
                List<string> distinctRoots = new List<string>();
                for (int j = 0; j < locations.Count; j++)
                {
                    string locationRoot = locations[j].Root;
                    if (!distinctRoots.Contains(locationRoot))
                    {
                        distinctRoots.Add(locationRoot);
                    }
                }

                if (distinctRoots.Count > 1)
                {
                    collisions.Add("Clave duplicada: " + key);
                    for (int j = 0; j < locations.Count; j++)
                    {
                        KeyLocation location = locations[j];
                        collisions.Add("  - raíz: " + location.Root);
                        collisions.Add("    archivo: " + location.FilePath);
                    }
                }
            }

            string collisionDetails = string.Join("\n", collisions.ToArray());
            Assert.AreEqual(0, collisions.Count,
                "Se detectaron claves de Resources duplicadas entre raíces distintas. " +
                "Las claves deben ser únicas por ruta relativa a su raíz Resources (sin extensión, sin .meta, carpetas '~' ignoradas).\n" +
                "Raíces Resources encontradas: " + resourceRoots.Count + "\n" +
                collisionDetails);
        }

        public static void CollectDirectoriesNamedResources(string directory, List<string> results)
        {
            if (!Directory.Exists(directory))
            {
                return;
            }

            string trimmedDirectory = directory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string name = Path.GetFileName(trimmedDirectory);
            if (string.Equals(name, "Resources", StringComparison.Ordinal))
            {
                results.Add(Path.GetFullPath(directory));
            }

            string[] children = Directory.GetDirectories(directory);
            Array.Sort(children, StringComparer.Ordinal);
            for (int i = 0; i < children.Length; i++)
            {
                string child = children[i];
                string trimmedChild = child.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                string childName = Path.GetFileName(trimmedChild);
                if (childName.EndsWith("~", StringComparison.Ordinal))
                {
                    continue;
                }

                CollectDirectoriesNamedResources(child, results);
            }
        }

        public static void CollectFilesIgnoringTildeDirectories(string directory, List<string> results)
        {
            if (!Directory.Exists(directory))
            {
                return;
            }

            string[] files = Directory.GetFiles(directory);
            Array.Sort(files, StringComparer.Ordinal);
            for (int i = 0; i < files.Length; i++)
            {
                string filePath = files[i];
                results.Add(Path.GetFullPath(filePath));
            }

            string[] children = Directory.GetDirectories(directory);
            Array.Sort(children, StringComparer.Ordinal);
            for (int i = 0; i < children.Length; i++)
            {
                string child = children[i];
                string trimmedChild = child.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                string childName = Path.GetFileName(trimmedChild);
                if (childName.EndsWith("~", StringComparison.Ordinal))
                {
                    continue;
                }

                CollectFilesIgnoringTildeDirectories(child, results);
            }
        }

        public static string ComputeResourceKey(string resourceRoot, string filePath)
        {
            string fullRoot = Path.GetFullPath(resourceRoot);
            string fullFile = Path.GetFullPath(filePath);
            string relativePath = fullFile.Substring(fullRoot.Length);
            if (relativePath.StartsWith("\\", StringComparison.Ordinal) || relativePath.StartsWith("/", StringComparison.Ordinal))
            {
                relativePath = relativePath.Substring(1);
            }

            string relativeWithoutExtension = RemoveExtension(relativePath);
            string normalized = relativeWithoutExtension.Replace('\\', '/');
            return normalized;
        }

        public static string RemoveExtension(string relativePath)
        {
            string directory = Path.GetDirectoryName(relativePath);
            string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(relativePath);
            if (string.IsNullOrEmpty(directory))
            {
                return fileNameWithoutExtension;
            }

            string combined = Path.Combine(directory, fileNameWithoutExtension);
            return combined;
        }
    }
}
#endif
