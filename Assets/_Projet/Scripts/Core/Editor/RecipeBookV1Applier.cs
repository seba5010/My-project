#if UNITY_EDITOR
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTools
{
    /// <summary>
    /// VDC-L3-09-APLICAR: aplica el Recetario V1 aprobado
    /// (Assets/_Projet/Documentation/PlanLanzamiento/RECETARIO_V1.md).
    /// Marca seis recetas como ocultas en 1.0 y fija el unlockLevel de las 22 recetas
    /// de la curva automática (sección 4). No toca precios, iconos ni ningún otro campo.
    /// No llama a EditorApplication.Exit (R30).
    /// </summary>
    public static class RecipeBookV1Applier
    {
        public const string RecipesFolder = "Assets/_Projet/Resources/Recipes";

        /// <summary>Recetas que se ocultan de la oferta automática y de los pedidos (secciones 2 y 3).</summary>
        public static readonly IReadOnlyList<string> HiddenRecipeIds = new List<string>
        {
            "rec_mote_con_huesillos",
            "rec_pastel_de_choclo",
            "rec_cazuela",
            "rec_apple_pie",
            "rec_hotdog",
            "rec_burger",
        };

        /// <summary>Curva de unlockLevel, tabla de 22 filas de la sección 4 (nombre de archivo → nivel).</summary>
        public static readonly IReadOnlyDictionary<string, int> UnlockLevels = new Dictionary<string, int>
        {
            { "rec_ensalada_chilena", 1 },
            { "rec_pan_amasado", 1 },
            { "rec_completo_italiano", 1 },
            { "rec_pebre", 2 },
            { "rec_sopaipillas", 3 },
            { "rec_barros_luco", 4 },
            { "rec_mote_huesillos", 5 },
            { "rec_empanada_pino", 6 },
            { "rec_carbonada", 7 },
            { "rec_cazuela_pollo", 8 },
            { "rec_porotos_granados", 9 },
            { "rec_humitas", 10 },
            { "rec_anticuchos", 11 },
            { "rec_charquican", 12 },
            { "rec_caldillo_de_congrio", 13 },
            { "rec_machas_a_la_parmesana", 14 },
            { "rec_curanto_en_olla", 15 },
            { "rec_pastel_choclo", 16 },
            { "rec_chupe_de_jaiba", 17 },
            { "rec_asado_parrillero", 18 },
            { "rec_paila_marina", 19 },
            { "rec_costillar_de_cerdo", 20 },
        };

        [MenuItem("Tools/Villa del Chef/Recetario/Aplicar V1")]
        public static void ApplyFromMenu()
        {
            ApplyBatch();
        }

        /// <summary>
        /// Aplica el recetario. Devuelve la cantidad de assets modificados; -1 si faltó algún asset.
        /// </summary>
        public static int ApplyBatch()
        {
            var log = new StringBuilder("[RecipeBookV1Applier] Recetario V1\n");
            int changed = 0;
            int missing = 0;

            foreach (string id in HiddenRecipeIds)
            {
                RecipeSO recipe = Load(id);
                if (recipe == null) { missing++; log.AppendLine($"  FALTA {id}"); continue; }
                if (!recipe.hiddenInV1)
                {
                    recipe.hiddenInV1 = true;
                    EditorUtility.SetDirty(recipe);
                    changed++;
                    log.AppendLine($"  oculta  {id}");
                }
                else log.AppendLine($"  ya oculta {id}");
            }

            foreach (var pair in UnlockLevels)
            {
                RecipeSO recipe = Load(pair.Key);
                if (recipe == null) { missing++; log.AppendLine($"  FALTA {pair.Key}"); continue; }
                if (recipe.unlockLevel != pair.Value)
                {
                    log.AppendLine($"  nivel   {pair.Key}: {recipe.unlockLevel} -> {pair.Value}");
                    recipe.unlockLevel = pair.Value;
                    EditorUtility.SetDirty(recipe);
                    changed++;
                }
                else log.AppendLine($"  nivel   {pair.Key}: {pair.Value} (sin cambio)");
            }

            AssetDatabase.SaveAssets();
            log.AppendLine($"  Total: {changed} cambios, {missing} assets faltantes.");
            if (missing > 0) Debug.LogWarning(log.ToString());
            else Debug.Log(log.ToString());
            return missing > 0 ? -1 : changed;
        }

        private static RecipeSO Load(string fileName)
        {
            return AssetDatabase.LoadAssetAtPath<RecipeSO>($"{RecipesFolder}/{fileName}.asset");
        }
    }
}
#endif
