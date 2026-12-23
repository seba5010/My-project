using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// LEGACY_IDS: todo ID de receta escrito como literal en las tablas de identidad del
    /// restaurante y de la radio debe existir como RecipeSO en Resources/Recipes.
    /// Los IDs sin asset equivalente conocido se documentan en Reports/L4_12/AGY/LEGACY_IDS.md.
    /// </summary>
    public class RecipeIdReferencesEditModeTests
    {
        private static readonly string[] AuditedSourceFiles =
        {
            "Assets/_Projet/Scripts/Narrative/CustomRadioManager.cs",
            "Assets/_Projet/Scripts/Restaurant/RestaurantIdentityEvaluator.cs"
        };

        // IDs sin RecipeSO equivalente en el catálogo actual (ver LEGACY_IDS.md).
        // Si algún día se crea su asset, KnownUnresolvedIds_AreStillMissing falla para exigir limpiar esta lista.
        private static readonly string[] KnownUnresolvedIds =
        {
            "rec_completo_clasico",
            "rec_churrasco_clasico",
            "rec_chancho_piedra",
            "rec_chupe_locos",
            "rec_pisco_sour_elqui"
        };

        private static readonly string[] LegacyIds =
        {
            "rec_lentejas_longaniza",
            "rec_costillar_cerdo"
        };

        private static readonly Regex RecipeIdLiteral =
            new Regex("\"((?:rec|prep)_[A-Za-z0-9_]+)\"", RegexOptions.Compiled);

        [Test]
        public void RecipeIdsInAuditedFiles_ResolveInResources_OrAreDocumented()
        {
            HashSet<string> documented = new HashSet<string>(KnownUnresolvedIds);

            foreach (string relativePath in AuditedSourceFiles)
            {
                string fullPath = Path.Combine(ProjectRoot, relativePath);
                Assert.IsTrue(File.Exists(fullPath), "No se encontró el archivo auditado: " + relativePath);

                foreach (Match match in RecipeIdLiteral.Matches(File.ReadAllText(fullPath)))
                {
                    string id = match.Groups[1].Value;
                    if (documented.Contains(id)) continue;

                    RecipeSO recipe = Resources.Load<RecipeSO>("Recipes/" + id);
                    Assert.IsTrue(recipe != null,
                        relativePath + ": el ID de receta '" + id + "' no existe en Resources/Recipes");
                }
            }
        }

        [Test]
        public void KnownUnresolvedIds_AreStillMissing()
        {
            foreach (string id in KnownUnresolvedIds)
            {
                RecipeSO recipe = Resources.Load<RecipeSO>("Recipes/" + id);
                Assert.IsTrue(recipe == null,
                    "El ID documentado como inexistente ya tiene asset: '" + id +
                    "'. Quítalo de KnownUnresolvedIds y actualiza Reports/L4_12/AGY/LEGACY_IDS.md.");
            }
        }

        [Test]
        public void LegacyRecipeIds_DoNotAppearAnywhereInScripts()
        {
            string scriptsRoot = Path.Combine(ProjectRoot, "Assets/_Projet/Scripts");
            string[] files = Directory.GetFiles(scriptsRoot, "*.cs", SearchOption.AllDirectories);
            Assert.IsNotEmpty(files, "No se encontraron scripts en " + scriptsRoot);

            foreach (string file in files)
            {
                if (Path.GetFileName(file) == "RecipeIdReferencesEditModeTests.cs") continue;

                string text = File.ReadAllText(file);
                foreach (string legacy in LegacyIds)
                {
                    Assert.IsFalse(text.Contains("\"" + legacy + "\""),
                        file + ": reapareció el ID legacy '" + legacy + "'");
                }
            }
        }

        private static string ProjectRoot
        {
            get { return Path.GetDirectoryName(Application.dataPath); }
        }
    }
}
