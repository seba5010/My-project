#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using VillaDelChef.Economy;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTools
{
    /// <summary>
    /// VDC-L3-02: simulador económico de solo lectura. Lee RecipeSO, IngredientSO, FurnitureSO y
    /// ExpansionSO, aplica en memoria los precios de ChileEconomyPrices (sin escribirlos en los assets)
    /// y la curva del Recetario V1, y estima ingresos por hora de servicio para los niveles 1 a 20.
    /// Escribe Documentation/PlanLanzamiento/ECONOMIA_SIMULACION_V1.md. No cambia precios ni assets.
    /// No llama a EditorApplication.Exit (R30).
    /// </summary>
    public static class EconomySimulator
    {
        public const string ReportRelativePath = "_Projet/Documentation/PlanLanzamiento/ECONOMIA_SIMULACION_V1.md";

        // ---- Supuestos del modelo (ajustables) ----
        /// <summary>Valores por defecto de CustomerManager.minSpawnInterval / maxSpawnInterval.</summary>
        public const float DefaultMinSpawnInterval = 8f;
        public const float DefaultMaxSpawnInterval = 18f;
        /// <summary>Segundos por pedido para tomar la comanda, emplatar, entregar y cobrar.</summary>
        public const float ServiceOverheadSeconds = 20f;
        /// <summary>Segundos de manipulación por cada paso de preparación intermedia.</summary>
        public const float PrepHandlingSeconds = 8f;
        /// <summary>Fracción de la capacidad teórica que un jugador logra sostener (traslados, limpieza, errores).</summary>
        public const float PlayerEfficiency = 0.6f;
        public const int MaxLevel = 20;

        public class DishStat
        {
            public string id;
            public int level;
            public bool inV1Curve;
            public int price;
            public int cost;
            public float seconds;
            public int Margin => price - cost;
        }

        public class PricedItem
        {
            public string id;
            public int level;
            public int cost;
        }

        public class SimulationInput
        {
            public List<DishStat> dishes = new List<DishStat>();
            public List<PricedItem> expansions = new List<PricedItem>();
            public List<PricedItem> furniture = new List<PricedItem>();
            public float minSpawnInterval = DefaultMinSpawnInterval;
            public float maxSpawnInterval = DefaultMaxSpawnInterval;
            public int initialCapital = ChileEconomyPrices.InitialWorkingCapital;
        }

        public class LevelRow
        {
            public int level;
            public int v1Dishes;
            public int automaticDishes;
            public float avgMargin;
            public float dishesPerHour;
            public float incomePerHourV1;
            public float incomePerHourAll;
            public string firstExpansionId;
            public int firstExpansionCost;
            public float minutesFromZero;
            public float minutesWithCapital;
            public int newFurniture;
            public int newFurnitureCost;
        }

        [MenuItem("Tools/Villa del Chef/Economia/Simular")]
        public static void RunFromMenu()
        {
            RunBatch();
        }

        /// <summary>Recoge datos, construye el informe y lo escribe en disco. Devuelve true si se escribió.</summary>
        public static bool RunBatch()
        {
            try
            {
                SimulationInput input = CollectInput();
                string report = BuildReport(input);
                string path = Path.Combine(Application.dataPath, ReportRelativePath);
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, report, new UTF8Encoding(false));
                AssetDatabase.Refresh();
                Debug.Log($"[EconomySimulator] Informe escrito en {path} ({input.dishes.Count} platos, {input.expansions.Count} expansiones).");
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError("[EconomySimulator] Falló la simulación: " + e);
                return false;
            }
        }

        // ------------------------------------------------------------------ Datos

        public static SimulationInput CollectInput()
        {
            var input = new SimulationInput();
            var recipes = LoadAll<RecipeSO>("Assets/_Projet/Resources/Recipes");

            // Preparaciones: ingrediente de salida -> receta que lo produce.
            var producers = new Dictionary<IngredientSO, RecipeSO>();
            foreach (var r in recipes)
                if (r != null && r.outputIngredient != null && !producers.ContainsKey(r.outputIngredient))
                    producers.Add(r.outputIngredient, r);

            var hidden = new HashSet<string>(RecipeBookV1Applier.HiddenRecipeIds);
            foreach (var r in recipes)
            {
                if (r == null || r.outputIngredient != null || string.IsNullOrEmpty(r.recipeID)) continue;
                if (r.hiddenInV1 || hidden.Contains(r.name) || hidden.Contains(r.recipeID)) continue;
                if (r.discoveryMode != RecipeDiscoveryMode.Automatico) continue;
                if (r.requiredMasteryStars > 0 || r.requiredTotalMasteryStars > 0) continue;

                bool inCurve = RecipeBookV1Applier.UnlockLevels.TryGetValue(r.name, out int curveLevel);
                int directFloorCost = 0, cost = 0;
                float seconds = Mathf.Max(1f, r.cookTimeSeconds);
                foreach (var line in r.requiredIngredients ?? new List<IngredientRequirement>())
                {
                    if (line == null || line.ingredient == null || line.amount <= 0) continue;
                    int amount = line.amount;
                    if (line.ingredient.buyPrice > 0)
                        directFloorCost += IngredientPrice(line.ingredient) * amount;
                    cost += IngredientCost(line.ingredient, producers, 0) * amount;
                    seconds += PrepSeconds(line.ingredient, producers, 0) * amount;
                }

                int price = ChileEconomyPrices.GetDishPrice(r);
                // Réplica del piso de margen de GetDishPrice con precios de porción ya convertidos (sin mutar assets).
                price = Mathf.Max(price, RoundTo100(directFloorCost * 17 / 10 + 40));

                input.dishes.Add(new DishStat
                {
                    id = r.recipeID,
                    level = inCurve ? curveLevel : Mathf.Max(1, r.unlockLevel),
                    inV1Curve = inCurve,
                    price = price,
                    cost = cost,
                    seconds = seconds,
                });
            }

            var expansionPrices = ReadExpansionPrices();
            foreach (var e in LoadAll<ExpansionSO>("Assets/_Projet/Resources/Expansions"))
            {
                if (e == null) continue;
                int cost = expansionPrices != null && expansionPrices.TryGetValue(e.expansionID ?? string.Empty, out int p) ? p : e.costGold;
                input.expansions.Add(new PricedItem { id = e.expansionID, level = Mathf.Max(1, e.requiredRestaurantLevel), cost = cost });
            }

            foreach (var f in LoadAll<FurnitureSO>("Assets/_Projet/Resources/Furniture"))
            {
                if (f == null) continue;
                input.furniture.Add(new PricedItem
                {
                    id = f.furnitureID,
                    level = Mathf.Max(1, f.unlockLevel),
                    cost = ChileEconomyPrices.GetFurniturePrice(f.furnitureID, f.category),
                });
            }
            return input;
        }

        private static List<T> LoadAll<T>(string folder) where T : UnityEngine.Object
        {
            var list = new List<T>();
            foreach (string guid in AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { folder }))
            {
                var asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset != null) list.Add(asset);
            }
            return list;
        }

        private static int IngredientPrice(IngredientSO ing) =>
            ChileEconomyPrices.GetIngredientPortionPrice(ing.ingredientID, ing.buyPrice);

        private static int IngredientCost(IngredientSO ing, Dictionary<IngredientSO, RecipeSO> producers, int depth)
        {
            if (ing == null) return 0;
            if (ing.buyPrice > 0) return IngredientPrice(ing);
            if (depth > 4 || !producers.TryGetValue(ing, out RecipeSO prep)) return 0;
            int sum = 0;
            foreach (var line in prep.requiredIngredients ?? new List<IngredientRequirement>())
                if (line != null && line.ingredient != null && line.amount > 0)
                    sum += IngredientCost(line.ingredient, producers, depth + 1) * line.amount;
            return sum / Mathf.Max(1, prep.outputAmount);
        }

        private static float PrepSeconds(IngredientSO ing, Dictionary<IngredientSO, RecipeSO> producers, int depth)
        {
            if (ing == null || ing.buyPrice > 0 || depth > 4 || !producers.TryGetValue(ing, out RecipeSO prep)) return 0f;
            float seconds = Mathf.Max(0f, prep.cookTimeSeconds) + PrepHandlingSeconds;
            foreach (var line in prep.requiredIngredients ?? new List<IngredientRequirement>())
                if (line != null && line.ingredient != null && line.amount > 0)
                    seconds += PrepSeconds(line.ingredient, producers, depth + 1) * line.amount;
            return seconds / Mathf.Max(1, prep.outputAmount);
        }

        private static Dictionary<string, int> ReadExpansionPrices()
        {
            var field = typeof(ChileEconomyPrices).GetField("ExpansionPrices", BindingFlags.NonPublic | BindingFlags.Static);
            return field?.GetValue(null) as Dictionary<string, int>;
        }

        private static int RoundTo100(int value) => ((Mathf.Max(0, value) + 99) / 100) * 100;

        // ------------------------------------------------------------------ Modelo

        public static List<LevelRow> Simulate(SimulationInput input)
        {
            var rows = new List<LevelRow>();
            if (input == null) return rows;
            float avgSpawn = Mathf.Max(1f, (input.minSpawnInterval + input.maxSpawnInterval) * 0.5f);
            float arrivalsPerHour = 3600f / avgSpawn;

            for (int level = 1; level <= MaxLevel; level++)
            {
                var all = input.dishes.Where(d => d.level <= level).ToList();
                var v1 = all.Where(d => d.inV1Curve).ToList();
                var row = new LevelRow { level = level, v1Dishes = v1.Count, automaticDishes = all.Count };

                row.incomePerHourV1 = IncomePerHour(v1, arrivalsPerHour, out row.avgMargin, out row.dishesPerHour);
                row.incomePerHourAll = IncomePerHour(all, arrivalsPerHour, out _, out _);

                var expansion = input.expansions.Where(e => e.level <= level).OrderBy(e => e.cost).FirstOrDefault();
                if (expansion != null)
                {
                    row.firstExpansionId = expansion.id;
                    row.firstExpansionCost = expansion.cost;
                    row.minutesFromZero = row.incomePerHourV1 > 0f ? expansion.cost / row.incomePerHourV1 * 60f : float.PositiveInfinity;
                    int remaining = Mathf.Max(0, expansion.cost - input.initialCapital);
                    row.minutesWithCapital = row.incomePerHourV1 > 0f ? remaining / row.incomePerHourV1 * 60f : float.PositiveInfinity;
                }

                var furniture = input.furniture.Where(f => f.level == level).ToList();
                row.newFurniture = furniture.Count;
                row.newFurnitureCost = furniture.Sum(f => f.cost);
                rows.Add(row);
            }
            return rows;
        }

        private static float IncomePerHour(List<DishStat> dishes, float arrivalsPerHour, out float avgMargin, out float dishesPerHour)
        {
            avgMargin = 0f;
            dishesPerHour = 0f;
            if (dishes == null || dishes.Count == 0) return 0f;
            avgMargin = (float)dishes.Average(d => d.Margin);
            float avgCycle = (float)dishes.Average(d => d.seconds) + ServiceOverheadSeconds;
            float kitchenPerHour = 3600f / Mathf.Max(1f, avgCycle);
            dishesPerHour = Mathf.Min(arrivalsPerHour, kitchenPerHour) * PlayerEfficiency;
            return Mathf.Max(0f, avgMargin) * dishesPerHour;
        }

        // ------------------------------------------------------------------ Informe

        public static string BuildReport(SimulationInput input)
        {
            var rows = Simulate(input);
            var ci = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            sb.AppendLine("# Simulación económica V1 de Villa del Chef");
            sb.AppendLine();
            sb.AppendLine($"**VDC-L3-02 · Generado por `EconomySimulator.RunBatch` el {DateTime.Now.ToString("yyyy-MM-dd HH:mm", ci)}.** Solo lectura: no cambia precios ni assets.");
            sb.AppendLine();
            sb.AppendLine("## 1. Supuestos");
            sb.AppendLine();
            sb.AppendLine($"- Precios en CLP según `ChileEconomyPrices` (platos, porciones, muebles y expansiones), calculados en memoria.");
            sb.AppendLine($"- Curva de desbloqueo del Recetario V1 (`RecipeBookV1Applier.UnlockLevels`); se excluyen las 6 recetas ocultas, las preparaciones, las recetas no automáticas y las que exigen maestría.");
            sb.AppendLine($"- Llegada de clientes: un cliente cada {((input.minSpawnInterval + input.maxSpawnInterval) * 0.5f).ToString("0.#", ci)} s (`CustomerManager` {input.minSpawnInterval.ToString("0.#", ci)}–{input.maxSpawnInterval.ToString("0.#", ci)} s, sin multiplicadores de reputación, frenesí ni reloj).");
            sb.AppendLine($"- Cocina de un solo cocinero: ciclo = cocción + preparaciones intermedias (+{PrepHandlingSeconds.ToString("0", ci)} s por paso) + {ServiceOverheadSeconds.ToString("0", ci)} s de servicio; eficiencia del jugador {PlayerEfficiency.ToString("0%", ci)}.");
            sb.AppendLine($"- Margen = precio del plato − costo de insumos (insumos elaborados se costean por su receta de preparación). Sin propinas ({ChileEconomyPrices.SuggestedTipPercent} % sugerido, voluntario), sueldos ni mermas.");
            sb.AppendLine($"- Capital inicial: {Money(input.initialCapital)}. «Min. desde 0» ignora ese capital; «Min. con capital» lo descuenta.");
            sb.AppendLine($"- Datos leídos: {input.dishes.Count} platos, {input.expansions.Count} expansiones, {input.furniture.Count} muebles.");
            sb.AppendLine();
            sb.AppendLine("## 2. Tabla por nivel");
            sb.AppendLine();
            sb.AppendLine("| Nivel | Platos curva V1 | Platos automáticos | Margen medio | Platos/h | Ingreso/h (V1) | Ingreso/h (todos) | Primera expansión | Min. desde 0 | Min. con capital | Muebles nuevos (costo) |");
            sb.AppendLine("|---:|---:|---:|---:|---:|---:|---:|---|---:|---:|---|");
            foreach (var r in rows)
            {
                string exp = string.IsNullOrEmpty(r.firstExpansionId) ? "—" : $"`{r.firstExpansionId}` {Money(r.firstExpansionCost)}";
                sb.AppendLine($"| {r.level} | {r.v1Dishes} | {r.automaticDishes} | {Money(Mathf.RoundToInt(r.avgMargin))} | {r.dishesPerHour.ToString("0.0", ci)} | {Money(Mathf.RoundToInt(r.incomePerHourV1))} | {Money(Mathf.RoundToInt(r.incomePerHourAll))} | {exp} | {Minutes(r.minutesFromZero, r.firstExpansionId)} | {Minutes(r.minutesWithCapital, r.firstExpansionId)} | {r.newFurniture} ({Money(r.newFurnitureCost)}) |");
            }
            sb.AppendLine();
            sb.AppendLine("## 3. Propuesta de ajuste (objetivo: primera expansión entre 45 y 60 min)");
            sb.AppendLine();
            foreach (string line in TuningProposal(input, rows)) sb.AppendLine("- " + line);
            sb.AppendLine();
            sb.AppendLine("Esta propuesta es orientativa. Cualquier cambio de precio requiere aprobación del dueño y una partida de prueba.");
            return sb.ToString();
        }

        private static IEnumerable<string> TuningProposal(SimulationInput input, List<LevelRow> rows)
        {
            var first = rows.FirstOrDefault(r => !string.IsNullOrEmpty(r.firstExpansionId));
            if (first == null)
            {
                yield return "No hay expansiones con costo legible; revisar `Resources/Expansions`.";
                yield break;
            }
            float income = rows.First(r => r.level == first.level).incomePerHourV1;
            yield return $"La primera expansión accesible es `{first.firstExpansionId}` en el nivel {first.level} por {Money(first.firstExpansionCost)}. Con {Money(Mathf.RoundToInt(income))}/h el jugador la paga en {Minutes(first.minutesFromZero, first.firstExpansionId)} min desde cero y en {Minutes(first.minutesWithCapital, first.firstExpansionId)} min usando el capital inicial.";
            if (income <= 0f)
            {
                yield return "El ingreso estimado es nulo: revisar precios de platos o costos de insumos antes de ajustar expansiones.";
                yield break;
            }
            int costFor45 = Mathf.RoundToInt(income * 0.75f);
            int costFor60 = Mathf.RoundToInt(income);
            if (first.minutesFromZero > 60f)
                yield return $"Está sobre la meta. Opciones: bajar `{first.firstExpansionId}` a {Money(costFor45)}–{Money(costFor60)}, o subir el ingreso/h en un {((first.minutesFromZero / 52.5f - 1f) * 100f).ToString("0", CultureInfo.InvariantCulture)} % (precios de los 3 platos de apertura o menor intervalo de clientes).";
            else if (first.minutesFromZero < 45f)
                yield return $"Está bajo la meta. Opciones: subir `{first.firstExpansionId}` a {Money(costFor45)}–{Money(costFor60)}, o reducir el margen de los platos de apertura.";
            else
                yield return "El tiempo desde cero ya cae en la meta de 45–60 min; no se recomienda cambiar el costo.";
            if (first.minutesWithCapital < 45f && input.initialCapital > 0)
                yield return $"El capital inicial ({Money(input.initialCapital)}) acorta mucho la espera. Si la meta se mide desde el inicio de partida, conviene que la primera expansión cueste al menos el capital inicial más 45 min de ingreso (≈ {Money(input.initialCapital + costFor45)}), o reservar ese capital para insumos y muebles.";
            var flat = rows.Where(r => r.level > 1 && r.incomePerHourV1 <= rows[r.level - 2].incomePerHourV1).Select(r => r.level).ToList();
            if (flat.Count > 0)
                yield return $"En los niveles {string.Join(", ", flat)} el ingreso/h no sube con el plato nuevo (plato más lento o de menor margen); revisar precio o tiempo de esos platos para que cada nivel se sienta como progreso.";
        }

        private static string Money(int value) => "$" + value.ToString("N0", CultureInfo.InvariantCulture).Replace(',', '.');

        private static string Minutes(float minutes, string expansionId)
        {
            if (string.IsNullOrEmpty(expansionId)) return "—";
            if (float.IsInfinity(minutes) || float.IsNaN(minutes)) return "∞";
            return minutes.ToString("0", CultureInfo.InvariantCulture);
        }
    }
}
#endif
