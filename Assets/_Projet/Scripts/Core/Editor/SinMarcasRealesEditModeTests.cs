#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// MARCAS_254: Verifica que Assets/_Projet/Resources y city_map.json
    /// no contengan nombres de marcas o negocios reales prohibidos.
    /// </summary>
    [Category("VDC_MARCAS_254")]
    public sealed class SinMarcasRealesEditModeTests
    {
        private static readonly string[] MarcasProhibidas =
        {
            "spotify",
            "youtube",
            "cruz_verde",
            "terral",
            "bilbaina",
            "unimarc",
            "bancoestado",
            "capel"
        };

        [Serializable]
        private sealed class CityMapRoot
        {
            public CityMapPoi[] pois;
        }

        [Serializable]
        private sealed class CityMapPoi
        {
            public string id;
            public string name;
        }

        [Test]
        public void Resources_NoContieneArchivosConMarcasReales()
        {
            string resourcesRoot = Path.Combine(Application.dataPath, "_Projet", "Resources");
            Assert.IsTrue(Directory.Exists(resourcesRoot), $"No existe la carpeta {resourcesRoot}");

            var hallazgos = new List<string>();
            string[] files = Directory.GetFiles(resourcesRoot, "*", SearchOption.AllDirectories);
            for (int i = 0; i < files.Length; i++)
            {
                string filePath = files[i];
                if (filePath.EndsWith(".meta", StringComparison.OrdinalIgnoreCase))
                    continue;

                string fileName = Path.GetFileName(filePath);
                string normalized = NormalizeForMatch(fileName);
                for (int j = 0; j < MarcasProhibidas.Length; j++)
                {
                    if (normalized.IndexOf(MarcasProhibidas[j], StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        string rel = filePath.Substring(resourcesRoot.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                        hallazgos.Add($"{rel} (contiene '{MarcasProhibidas[j]}')");
                        break;
                    }
                }
            }

            Assert.IsEmpty(hallazgos,
                "Se encontraron archivos con marcas reales en Assets/_Projet/Resources:\n - " + string.Join("\n - ", hallazgos));
        }

        [Test]
        public void CityMapJson_NombresVisiblesSinMarcasReales()
        {
            string jsonPath = Path.Combine(Application.dataPath, "_Projet", "Resources", "Urban", "Vicuna2026", "city_map.json");
            Assert.IsTrue(File.Exists(jsonPath), $"No existe {jsonPath}");

            string json = File.ReadAllText(jsonPath, Encoding.UTF8);
            CityMapRoot root = JsonUtility.FromJson<CityMapRoot>(json);
            Assert.IsNotNull(root, "No se pudo deserializar city_map.json.");
            Assert.IsNotNull(root.pois, "city_map.json no contiene arreglo 'pois'.");
            Assert.Greater(root.pois.Length, 0, "city_map.json no contiene POIs.");

            var hallazgos = new List<string>();
            for (int i = 0; i < root.pois.Length; i++)
            {
                CityMapPoi poi = root.pois[i];
                if (poi == null || string.IsNullOrEmpty(poi.name)) continue;

                string normalized = NormalizeForMatch(poi.name);
                string normalizedUnderscore = normalized.Replace(' ', '_');
                for (int j = 0; j < MarcasProhibidas.Length; j++)
                {
                    string marca = MarcasProhibidas[j];
                    if (normalized.IndexOf(marca, StringComparison.OrdinalIgnoreCase) >= 0 ||
                        normalizedUnderscore.IndexOf(marca, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        hallazgos.Add($"{poi.id}: \"{poi.name}\" (coincide con '{marca}')");
                        break;
                    }
                }
            }

            Assert.IsEmpty(hallazgos,
                "Se encontraron nombres visibles con marcas reales en city_map.json:\n - " + string.Join("\n - ", hallazgos));
        }

        private static string NormalizeForMatch(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;
            string decomposed = text.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(decomposed.Length);
            for (int i = 0; i < decomposed.Length; i++)
            {
                char c = decomposed[i];
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                {
                    sb.Append(char.ToLowerInvariant(c));
                }
            }
            return sb.ToString().Normalize(NormalizationForm.FormC);
        }
    }
}
#endif
