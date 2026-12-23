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
using VillaDelChef.Progression;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTools
{
    /// <summary>
    /// VDC-L3-02: simulador económico de Editor de solo lectura. Lee los datos REALES del proyecto
    /// (RecipeSO, IngredientSO, FurnitureSO, ExpansionSO, QuestSO y la curva de XP de ProgressionManager),
    /// aplica en memoria los precios de ChileEconomyPrices (sin escribirlos en los assets) y estima,
    /// para cada nivel 1..20: ingreso por hora de servicio con el mobiliario inicial (4 mesas, decisión
    /// del dueño), costo de ingredientes, margen, horas de juego para pagar cada expansión y mueble,
    /// y XP por hora frente a la XP del siguiente nivel.
    /// Escribe Reports/L4_12/ECONOMIA/simulacion_economia.csv y RESUMEN.md (solo propuesta: no cambia
    /// ningún asset). No llama a EditorApplication.Exit (R30).
    /// </summary>
    public static class EconomySimulator
    {
        // ------------------------------------------------------------------ Rutas

        /// <summary>Informe heredado (dentro de Assets). Se conserva por compatibilidad.</summary>
        public const string ReportRelativePath = "_Projet/Documentation/PlanLanzamiento/ECONOMIA_SIMULACION_V1.md";

        /// <summary>CSV por nivel, relativo a la raíz del proyecto.</summary>
        public const string CsvRelativePath = "Reports/L4_12/ECONOMIA/simulacion_economia.csv";

        /// <summary>Resumen con propuesta de curva y de recompensas, relativo a la raíz del proyecto.</summary>
        public const string SummaryRelativePath = "Reports/L4_12/ECONOMIA/RESUMEN.md";

        // ------------------------------------------------------------------ Supuestos del modelo

        /// <summary>Valores por defecto de CustomerManager.minSpawnInterval / maxSpawnInterval (CustomerManager.cs:31-32).</summary>
        public const float DefaultMinSpawnInterval = 8f;
        public const float DefaultMaxSpawnInterval = 18f;

        /// <summary>Segundos por pedido para tomar la comanda, emplatar, entregar y cobrar.</summary>
        public const float ServiceOverheadSeconds = 20f;

        /// <summary>Segundos de manipulación por cada paso de preparación intermedia.</summary>
        public const float PrepHandlingSeconds = 8f;

        /// <summary>Fracción de la capacidad teórica que un jugador logra sostener (traslados, limpieza, errores).</summary>
        public const float PlayerEfficiency = 0.6f;

        public const int MaxLevel = 20;

        /// <summary>4 mesas iniciales humildes de madera: decisión del dueño (AGENTS.md regla 13.8).</summary>
        public const int InitialTableCount = 4;

        /// <summary>Respaldo de asientos por mesa; el valor real se lee de table_wood.maxDinersCapacity.</summary>
        public const int DefaultSeatsPerTable = 4;

        /// <summary>CustomerController.eatingDuration (CustomerController.cs:63).</summary>
        public const float EatingDurationSeconds = 6f;

        /// <summary>Tiempo estimado de pago y liberación de la mesa.</summary>
        public const float PaymentSeconds = 5f;

        /// <summary>Minutos de ingreso que se proponen como recompensa según la categoría de la misión.</summary>
        public const int DailyQuestMinutes = 5;
        public const int SecondaryQuestMinutes = 8;
        public const int MerchantQuestMinutes = 10;
        public const int StoryQuestMinutes = 15;

        /// <summary>Mismos topes que el reescalado actual de recompensas (ChileEconomyPrices.cs:270).</summary>
        public const int MinQuestReward = 2500;
        public const int MaxQuestReward = 40000;

        private static readonly string[] CanonicalExpansionOrder =
        {
            "exp_crops", "exp_terrace", "exp_crafting", "exp_market", "exp_kitchen",
        };

        // ------------------------------------------------------------------ Modelo

        public class DishStat
        {
            public string id;
            public int level;
            public bool inV1Curve;
            public int price;
            public int assetPrice;
            public int cost;
            public float seconds;
            public int xpReward;
            public int Margin => price - cost;
        }

        public class PricedItem
        {
            public string id;
            public int level;
            public int cost;
            public int assetCost;
        }

        public class QuestStat
        {
            public string id;
            public QuestType type;
            public QuestCategory category;
            public int requiredLevel;
            public int rewardCoins;
            public int rewardXP;
            public int rewardReputation;
        }

        public class SimulationInput
        {
            public List<DishStat> dishes = new List<DishStat>();
            public List<PricedItem> expansions = new List<PricedItem>();
            public List<PricedItem> furniture = new List<PricedItem>();
            public List<QuestStat> quests = new List<QuestStat>();
            public float minSpawnInterval = DefaultMinSpawnInterval;
            public float maxSpawnInterval = DefaultMaxSpawnInterval;
            public int initialCapital = ChileEconomyPrices.InitialWorkingCapital;
            public int tableCount = InitialTableCount;
            public int seatsPerTable = DefaultSeatsPerTable;
            /// <summary>Cuántas recetas tienen un nivel del asset distinto al de la curva V1 aprobada (solo referencia).</summary>
            public int v1CurveDifferences;
            /// <summary>Curva de XP inyectable para pruebas. Si es null se usa la real de ProgressionManager.</summary>
            public Func<int, int> xpRequiredForLevel;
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

            // ---- Campos del simulador L3-02 (CSV + RESUMEN)
            public float averageAssetPrice;
            public float averageTicket;
            public float averageIngredientCost;
            public float ingredientCostPerHour;
            public float xpPerHour;
            public int xpToNextLevel;
            public float hoursToNextLevel;
            public int seats;
            public Dictionary<string, float> expansionHours = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
            public float furnitureHours;
        }

        // ------------------------------------------------------------------ Menú

        [MenuItem("Tools/Villa del Chef/Economia/Simular")]
        public static void RunFromMenu()
        {
            RunBatch();
        }

        /// <summary>
        /// Entrada QA de la tarjeta VDC-L3-02: escribe el CSV por nivel y el RESUMEN con la propuesta
        /// de curva y de recompensas. No llama a EditorApplication.Exit (R30).
        /// </summary>
        [MenuItem("Tools/Villa del Chef/QA/Simulador económico")]
        public static void RunFromQaMenu()
        {
            RunEconomyBatch();
        }

        /// <summary>Recoge datos, construye el informe heredado y lo escribe en disco. Devuelve true si se escribió.</summary>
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

        /// <summary>
        /// Escribe Reports/L4_12/ECONOMIA/simulacion_economia.csv y RESUMEN.md. Solo lectura de assets:
        /// las propuestas quedan como texto, nunca se escriben en los ScriptableObjects.
        /// Devuelve true si ambos archivos se escribieron. No llama a EditorApplication.Exit (R30).
        /// </summary>
        public static bool RunEconomyBatch()
        {
            try
            {
                SimulationInput input = CollectInput();
                string csv = BuildCsv(input);
                string summary = BuildEconomySummary(input);

                string csvPath = ProjectRootPath(CsvRelativePath);
                string summaryPath = ProjectRootPath(SummaryRelativePath);
                Directory.CreateDirectory(Path.GetDirectoryName(csvPath));
                Directory.CreateDirectory(Path.GetDirectoryName(summaryPath));
                File.WriteAllText(csvPath, csv, new UTF8Encoding(false));
                File.WriteAllText(summaryPath, summary, new UTF8Encoding(false));
                Debug.Log($"[EconomySimulator] CSV escrito en {csvPath} y resumen en {summaryPath} ({input.dishes.Count} platos, {input.quests.Count} misiones).");
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError("[EconomySimulator] Falló la simulación económica: " + e);
                return false;
            }
        }

        private static string ProjectRootPath(string relativePath)
        {
            return Path.GetFullPath(Path.Combine(Application.dataPath, "..", relativePath));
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
                    level = Mathf.Max(1, r.unlockLevel),
                    inV1Curve = inCurve,
                    price = price,
                    assetPrice = r.sellPrice,
                    cost = cost,
                    seconds = seconds,
                    xpReward = Mathf.Max(0, r.experienceReward),
                });

                // La curva V1 aprobada se conserva solo como referencia de la propuesta.
                if (inCurve && curveLevel != Mathf.Max(1, r.unlockLevel)) input.v1CurveDifferences++;
            }

            var expansionPrices = ReadExpansionPrices();
            foreach (var e in LoadAll<ExpansionSO>("Assets/_Projet/Resources/Expansions"))
            {
                if (e == null) continue;
                int cost = expansionPrices != null && expansionPrices.TryGetValue(e.expansionID ?? string.Empty, out int p) ? p : e.costGold;
                input.expansions.Add(new PricedItem
                {
                    id = e.expansionID,
                    level = Mathf.Max(1, e.requiredRestaurantLevel),
                    cost = cost,
                    assetCost = e.costGold,
                });
            }

            foreach (var f in LoadAll<FurnitureSO>("Assets/_Projet/Resources/Furniture"))
            {
                if (f == null) continue;
                input.furniture.Add(new PricedItem
                {
                    id = f.furnitureID,
                    level = Mathf.Max(1, f.unlockLevel),
                    cost = ChileEconomyPrices.GetFurniturePrice(f.furnitureID, f.category),
                    assetCost = f.cost,
                });
                if (f.furnitureID == "table_wood" && f.maxDinersCapacity > 0)
                    input.seatsPerTable = f.maxDinersCapacity;
            }

            foreach (var q in LoadAll<QuestSO>("Assets/_Projet/Resources/Quests"))
            {
                if (q == null) continue;
                input.quests.Add(new QuestStat
                {
                    id = q.questID,
                    type = q.questType,
                    category = q.category,
                    requiredLevel = Mathf.Max(1, q.requiredLevel),
                    rewardCoins = q.rewardCoins,
                    rewardXP = q.rewardXP,
                    rewardReputation = q.rewardReputation,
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
        private static int RoundTo50(int value) => ((Mathf.Max(0, value) + 49) / 50) * 50;
        private static int RoundTo10000(int value) => ((Mathf.Max(0, value) + 9999) / 10000) * 10000;

        // ------------------------------------------------------------------ Curva de XP real

        /// <summary>Lee la curva real de ProgressionManager (ProgressionManager.cs:45-54) en un objeto temporal inactivo.</summary>
        private static int[] BuildXpCurve(Func<int, int> custom)
        {
            var values = new int[MaxLevel + 1];
            if (custom != null)
            {
                for (int level = 1; level <= MaxLevel; level++) values[level] = Mathf.Max(0, custom(level));
                return values;
            }

            GameObject temp = null;
            try
            {
                temp = new GameObject("EconomySimulator_XpCurve");
                temp.hideFlags = HideFlags.HideAndDontSave;
                temp.SetActive(false);
                var progression = temp.AddComponent<ProgressionManager>();
                for (int level = 1; level <= MaxLevel; level++)
                    values[level] = Mathf.Max(0, progression.GetExperienceRequiredForLevel(level));
            }
            finally
            {
                if (temp != null) UnityEngine.Object.DestroyImmediate(temp);
            }
            return values;
        }

        // ------------------------------------------------------------------ Simulación

        public static List<LevelRow> Simulate(SimulationInput input)
        {
            var rows = new List<LevelRow>();
            if (input == null) return rows;
            float avgSpawn = Mathf.Max(1f, (input.minSpawnInterval + input.maxSpawnInterval) * 0.5f);
            float arrivalsPerHour = 3600f / avgSpawn;
            int seats = Mathf.Max(1, input.tableCount * input.seatsPerTable);
            int[] xpCurve = BuildXpCurve(input.xpRequiredForLevel);

            for (int level = 1; level <= MaxLevel; level++)
            {
                var all = input.dishes.Where(d => d != null && d.level <= level).ToList();
                var v1 = all.Where(d => d.inV1Curve).ToList();
                var row = new LevelRow
                {
                    level = level,
                    v1Dishes = v1.Count,
                    automaticDishes = all.Count,
                    seats = seats,
                    xpToNextLevel = xpCurve[level],
                };

                row.incomePerHourV1 = IncomePerHour(v1, arrivalsPerHour, seats, out row.avgMargin, out row.dishesPerHour);
                row.incomePerHourAll = IncomePerHour(all, arrivalsPerHour, seats, out _, out _);

                row.averageAssetPrice = all.Count > 0 ? (float)all.Average(d => d.assetPrice) : 0f;
                row.averageTicket = all.Count > 0 ? (float)all.Average(d => d.price) : 0f;
                row.averageIngredientCost = all.Count > 0 ? (float)all.Average(d => d.cost) : 0f;
                float avgXp = all.Count > 0 ? (float)all.Average(d => d.xpReward) : 0f;
                row.ingredientCostPerHour = row.averageIngredientCost * row.dishesPerHour;
                row.xpPerHour = avgXp * row.dishesPerHour;
                row.hoursToNextLevel = row.xpPerHour > 0f && row.xpToNextLevel > 0
                    ? row.xpToNextLevel / row.xpPerHour
                    : float.PositiveInfinity;

                foreach (var expansion in input.expansions)
                {
                    if (expansion == null || expansion.level > level) continue;
                    row.expansionHours[expansion.id ?? string.Empty] =
                        row.incomePerHourV1 > 0f ? expansion.cost / row.incomePerHourV1 : float.PositiveInfinity;
                }

                var furniture = input.furniture.Where(f => f != null && f.level == level).ToList();
                row.newFurniture = furniture.Count;
                row.newFurnitureCost = furniture.Sum(f => f.cost);
                row.furnitureHours = row.incomePerHourV1 > 0f
                    ? row.newFurnitureCost / row.incomePerHourV1
                    : float.PositiveInfinity;

                var expansionAtLevel = input.expansions
                    .Where(e => e != null && e.level <= level)
                    .OrderBy(e => e.cost)
                    .FirstOrDefault();
                if (expansionAtLevel != null)
                {
                    row.firstExpansionId = expansionAtLevel.id;
                    row.firstExpansionCost = expansionAtLevel.cost;
                    row.minutesFromZero = row.incomePerHourV1 > 0f ? expansionAtLevel.cost / row.incomePerHourV1 * 60f : float.PositiveInfinity;
                    int remaining = Mathf.Max(0, expansionAtLevel.cost - input.initialCapital);
                    row.minutesWithCapital = row.incomePerHourV1 > 0f ? remaining / row.incomePerHourV1 * 60f : float.PositiveInfinity;
                }

                rows.Add(row);
            }
            return rows;
        }

        private static float IncomePerHour(List<DishStat> dishes, float arrivalsPerHour, int seats, out float avgMargin, out float dishesPerHour)
        {
            avgMargin = 0f;
            dishesPerHour = 0f;
            if (dishes == null || dishes.Count == 0) return 0f;
            avgMargin = (float)dishes.Average(d => d.Margin);
            float avgCycle = (float)dishes.Average(d => d.seconds) + ServiceOverheadSeconds;
            float kitchenPerHour = 3600f / Mathf.Max(1f, avgCycle);
            float turnover = avgCycle + EatingDurationSeconds + PaymentSeconds;
            float seatsPerHour = seats * 3600f / Mathf.Max(1f, turnover);
            dishesPerHour = Mathf.Min(arrivalsPerHour, Mathf.Min(kitchenPerHour, seatsPerHour)) * PlayerEfficiency;
            return Mathf.Max(0f, avgMargin) * dishesPerHour;
        }

        // ------------------------------------------------------------------ CSV

        /// <summary>CSV por nivel (separador coma, decimales invariantes, sin símbolo de moneda).</summary>
        public static string BuildCsv(SimulationInput input)
        {
            var rows = Simulate(input);
            var expansions = OrderedExpansions(input);
            var sb = new StringBuilder();
            sb.Append("nivel,platos_disponibles,platos_en_curva_v1,precio_medio_asset,precio_medio_efectivo,costo_ingredientes_medio,margen_medio,platos_por_hora,ingreso_por_hora,ingreso_por_hora_todos,costo_ingredientes_por_hora,xp_por_hora,xp_siguiente_nivel,horas_para_siguiente_nivel,asientos");
            foreach (var expansion in expansions) sb.Append(",horas_").Append(SanitizeColumn(expansion.id));
            sb.Append(",muebles_nuevos,costo_muebles_nuevos,horas_para_muebles_nuevos");
            sb.AppendLine();

            foreach (var row in rows)
            {
                sb.Append(row.level).Append(',');
                sb.Append(row.automaticDishes).Append(',');
                sb.Append(row.v1Dishes).Append(',');
                sb.Append(Int(row.averageAssetPrice)).Append(',');
                sb.Append(Int(row.averageTicket)).Append(',');
                sb.Append(Int(row.averageIngredientCost)).Append(',');
                sb.Append(Int(row.avgMargin)).Append(',');
                sb.Append(Num(row.dishesPerHour)).Append(',');
                sb.Append(Int(row.incomePerHourV1)).Append(',');
                sb.Append(Int(row.incomePerHourAll)).Append(',');
                sb.Append(Int(row.ingredientCostPerHour)).Append(',');
                sb.Append(Int(row.xpPerHour)).Append(',');
                sb.Append(row.xpToNextLevel).Append(',');
                sb.Append(Hours(row.hoursToNextLevel)).Append(',');
                sb.Append(row.seats);
                foreach (var expansion in expansions)
                {
                    sb.Append(',');
                    if (row.expansionHours.TryGetValue(expansion.id ?? string.Empty, out float hours))
                        sb.Append(Hours(hours));
                }
                sb.Append(',').Append(row.newFurniture);
                sb.Append(',').Append(row.newFurnitureCost);
                sb.Append(',').Append(Hours(row.furnitureHours));
                sb.AppendLine();
            }
            return sb.ToString();
        }

        private static List<PricedItem> OrderedExpansions(SimulationInput input)
        {
            if (input == null || input.expansions == null) return new List<PricedItem>();
            return input.expansions
                .Where(e => e != null)
                .GroupBy(e => e.id ?? string.Empty, StringComparer.OrdinalIgnoreCase)
                .Select(g => g.First())
                .OrderBy(e => ExpansionPriority(e.id))
                .ThenBy(e => e.id ?? string.Empty, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private static int ExpansionPriority(string id)
        {
            for (int i = 0; i < CanonicalExpansionOrder.Length; i++)
                if (string.Equals(CanonicalExpansionOrder[i], id, StringComparison.OrdinalIgnoreCase)) return i;
            return CanonicalExpansionOrder.Length;
        }

        private static string SanitizeColumn(string id) =>
            string.IsNullOrEmpty(id) ? "sin_id" : id.Replace(' ', '_').Replace(',', '_').Replace(';', '_');

        private static string Int(float value)
        {
            if (float.IsInfinity(value) || float.IsNaN(value)) return "inf";
            return Mathf.RoundToInt(value).ToString(CultureInfo.InvariantCulture);
        }

        private static string Num(float value)
        {
            if (float.IsInfinity(value) || float.IsNaN(value)) return "inf";
            return value.ToString("0.##", CultureInfo.InvariantCulture);
        }

        private static string Hours(float value)
        {
            if (float.IsInfinity(value) || float.IsNaN(value)) return "inf";
            return value.ToString("0.##", CultureInfo.InvariantCulture);
        }

        // ------------------------------------------------------------------ RESUMEN.md

        /// <summary>
        /// Resumen con metodología, fuentes citadas (archivo:línea), tabla por nivel, expansiones,
        /// muebles, misiones y las propuestas de curva y de recompensas. Solo propuesta: no toca assets.
        /// </summary>
        public static string BuildEconomySummary(SimulationInput input)
        {
            var rows = Simulate(input);
            var ci = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            sb.AppendLine("# Simulación económica VDC-L3-02");
            sb.AppendLine();
            sb.AppendLine($"**Generado por `EconomySimulator.BuildEconomySummary` el {DateTime.Now.ToString("yyyy-MM-dd HH:mm", ci)}. Solo lectura: no se modificó ningún asset.**");
            sb.AppendLine();
            sb.AppendLine("Meta de la tarjeta: **primera expansión comprable entre 45 y 60 minutos de juego** (plan de lanzamiento §2 y tarjeta VDC-L3-02).");
            sb.AppendLine();
            AppendSources(sb);
            AppendAssumptions(sb, input);
            AppendLevelTable(sb, rows);
            AppendExpansionSection(sb, input, rows);
            AppendFurnitureSection(sb, input, rows);
            AppendQuestSection(sb, input, rows);
            AppendCurveProposal(sb, input, rows);
            return sb.ToString();
        }

        private static void AppendSources(StringBuilder sb)
        {
            sb.AppendLine("## 1. Fuentes de datos (archivo:línea)");
            sb.AppendLine();
            sb.AppendLine("Tipos y campos usados por el simulador, verificados en el código:");
            sb.AppendLine();
            sb.AppendLine("- `RecipeSO`: `Assets/_Projet/Scripts/ScriptableObjects/RecipeSO.cs:54` (ingredientes), `:56` (tiempo de cocción), `:66` (precio de venta), `:67` (XP), `:68` (nivel de desbloqueo), `:70` (oculta en V1).");
            sb.AppendLine("- `IngredientSO`: `Assets/_Projet/Scripts/ScriptableObjects/IngredientSO.cs:109` (precio de compra por porción).");
            sb.AppendLine("- `FurnitureSO`: `Assets/_Projet/Scripts/ScriptableObjects/FurnitureSO.cs:84` (costo), `:86` (nivel), `:71` (capacidad de comensales de la mesa).");
            sb.AppendLine("- `ExpansionSO`: `Assets/_Projet/Scripts/ScriptableObjects/ExpansionSO.cs:10` (ID), `:21` (nivel requerido), `:22` (costo del asset).");
            sb.AppendLine("- `QuestSO`: `Assets/_Projet/Scripts/ScriptableObjects/QuestSO.cs:52` (oro), `:53` (XP), `:54` (reputación), `:107` (nivel requerido), `:118` (categoría).");
            sb.AppendLine("- `ProgressionManager`: `Assets/_Projet/Scripts/Progression/ProgressionManager.cs:45` (curva de XP por nivel).");
            sb.AppendLine("- `ChileEconomyPrices`: `Assets/_Projet/Scripts/Economy/ChileEconomyPrices.cs:17` (capital inicial), `:110` (precios de expansión), `:259` (reescalado ×40 de recompensas).");
            sb.AppendLine("- `CustomerManager`: `Assets/_Projet/Scripts/Managers/CustomerManager.cs:31` (intervalo de llegada de clientes).");
            sb.AppendLine("- `CustomerController`: `Assets/_Projet/Scripts/Customers/CustomerController.cs:63` (duración de la comida).");
            sb.AppendLine("- 4 mesas iniciales humildes: `AGENTS.md` regla 13.8 (decisión del dueño).");
            sb.AppendLine();
        }

        private static void AppendAssumptions(StringBuilder sb, SimulationInput input)
        {
            var ci = CultureInfo.InvariantCulture;
            sb.AppendLine("## 2. Supuestos del modelo");
            sb.AppendLine();
            sb.AppendLine($"- Precios en CLP según `ChileEconomyPrices`, calculados en memoria (platos, porciones, muebles y expansiones).");
            sb.AppendLine($"- Platos de cliente = recetas con `outputIngredient` nulo, sin `hiddenInV1`, con descubrimiento automático y sin requisitos de maestría; nivel = `unlockLevel` real del asset.");
            sb.AppendLine($"- Llegada de clientes: un cliente cada {((input.minSpawnInterval + input.maxSpawnInterval) * 0.5f).ToString("0.#", ci)} s (`CustomerManager` {input.minSpawnInterval.ToString("0.#", ci)}–{input.maxSpawnInterval.ToString("0.#", ci)} s, sin multiplicadores de reputación, frenesí ni reloj).");
            sb.AppendLine($"- Cocina de un solo cocinero: ciclo = cocción + preparaciones intermedias (+{PrepHandlingSeconds.ToString("0", ci)} s por paso) + {ServiceOverheadSeconds.ToString("0", ci)} s de servicio; eficiencia del jugador {PlayerEfficiency.ToString("0%", ci)}.");
            sb.AppendLine($"- Mobiliario inicial: {input.tableCount} mesas × {input.seatsPerTable} asientos = {input.tableCount * input.seatsPerTable} asientos; rotación = ciclo + comida ({EatingDurationSeconds.ToString("0", ci)} s) + pago ({PaymentSeconds.ToString("0", ci)} s).");
            sb.AppendLine($"- Margen = precio del plato − costo de insumos (insumos elaborados se costean por su receta de preparación). Sin propinas ({ChileEconomyPrices.SuggestedTipPercent} % sugerido, voluntario), sueldos ni mermas.");
            sb.AppendLine($"- Capital inicial: {Money(input.initialCapital)}. Las proyecciones de compra lo suman al ingreso acumulado.");
            sb.AppendLine($"- Datos leídos: {input.dishes.Count} platos, {input.expansions.Count} expansiones, {input.furniture.Count} muebles, {(input.quests != null ? input.quests.Count : 0)} misiones.");
            sb.AppendLine();
        }

        private static void AppendLevelTable(StringBuilder sb, List<LevelRow> rows)
        {
            sb.AppendLine("## 3. Tabla por nivel");
            sb.AppendLine();
            sb.AppendLine("| Nivel | Platos | Precio medio | Costo ingr. medio | Margen medio | Platos/h | Ingreso/h | Costo ingr./h | XP/h | XP sig. nivel | Horas a sig. nivel |");
            sb.AppendLine("|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|");
            foreach (var r in rows)
            {
                sb.AppendLine($"| {r.level} | {r.automaticDishes} | {Money(Mathf.RoundToInt(r.averageTicket))} | {Money(Mathf.RoundToInt(r.averageIngredientCost))} | {Money(Mathf.RoundToInt(r.avgMargin))} | {Dec(r.dishesPerHour)} | {Money(Mathf.RoundToInt(r.incomePerHourV1))} | {Money(Mathf.RoundToInt(r.ingredientCostPerHour))} | {Dec(r.xpPerHour)} | {r.xpToNextLevel} | {HourText(r.hoursToNextLevel)} |");
            }
            sb.AppendLine();
        }

        private static void AppendExpansionSection(StringBuilder sb, SimulationInput input, List<LevelRow> rows)
        {
            if (rows == null || rows.Count == 0) return;
            sb.AppendLine("## 4. Expansiones: costo y horas de juego para pagarlas");
            sb.AppendLine();
            sb.AppendLine("| Expansión | Nivel | Costo del asset | Costo efectivo CLP | Horas al desbloquear | Horas al nivel 20 | Horas acumuladas desde nivel 1 (con capital inicial) |");
            sb.AppendLine("|---|---:|---:|---:|---:|---:|---:|");
            foreach (var expansion in OrderedExpansions(input))
            {
                var unlockRow = rows.FirstOrDefault(r => r.level == expansion.level);
                var lastRow = rows[rows.Count - 1];
                float atUnlock = unlockRow != null && unlockRow.expansionHours.TryGetValue(expansion.id ?? string.Empty, out float h1) ? h1 : float.PositiveInfinity;
                float atMax = lastRow.expansionHours.TryGetValue(expansion.id ?? string.Empty, out float h2) ? h2 : float.PositiveInfinity;
                float cumulative = CumulativeHoursToAfford(input, rows, expansion.cost);
                sb.AppendLine($"| `{expansion.id}` | {expansion.level} | {Money(expansion.assetCost)} | {Money(expansion.cost)} | {HourText(atUnlock)} | {HourText(atMax)} | {HourText(cumulative)} |");
            }
            sb.AppendLine();
            sb.AppendLine("El costo efectivo es el de `ChileEconomyPrices` cuando el ID está definido ahí (`ChileEconomyPrices.cs:110-113`); si no, el `costGold` del asset.");
            sb.AppendLine();
        }

        private static void AppendFurnitureSection(StringBuilder sb, SimulationInput input, List<LevelRow> rows)
        {
            if (rows == null || rows.Count == 0) return;
            sb.AppendLine("## 5. Muebles: costo y horas de juego para pagar cada uno");
            sb.AppendLine();
            sb.AppendLine("| Mueble | Nivel | Costo | Horas al desbloquear |");
            sb.AppendLine("|---|---:|---:|---:|");
            foreach (var item in input.furniture.Where(f => f != null).OrderBy(f => f.level).ThenBy(f => f.cost).ThenBy(f => f.id, StringComparer.OrdinalIgnoreCase))
            {
                var row = rows[Mathf.Clamp(item.level, 1, rows.Count) - 1];
                float hours = row.incomePerHourV1 > 0f ? item.cost / row.incomePerHourV1 : float.PositiveInfinity;
                sb.AppendLine($"| `{item.id}` | {item.level} | {Money(item.cost)} | {HourText(hours)} |");
            }
            sb.AppendLine();
        }

        private static void AppendQuestSection(StringBuilder sb, SimulationInput input, List<LevelRow> rows)
        {
            sb.AppendLine("## 6. Misiones: recompensas actuales y propuesta");
            sb.AppendLine();
            sb.AppendLine("Recompensa efectiva actual: `ChileEconomyPrices` reescala en tiempo de ejecución `rewardCoins ×40` con tope 2.500–40.000 CLP cuando el valor es menor a 2.000 (`ChileEconomyPrices.cs:259-271`).");
            sb.AppendLine();
            foreach (var group in input.quests.Where(q => q != null).GroupBy(q => q.category).OrderBy(g => g.Key))
            {
                int count = group.Count();
                int raw = group.Sum(q => q.rewardCoins);
                int effective = group.Sum(q => EffectiveQuestCoins(q.rewardCoins));
                int proposed = group.Sum(q => ProposeQuestReward(input, rows, q));
                sb.AppendLine($"- **{group.Key}** ({count}): oro actual del asset {Money(raw)}; efectivo ×40 {Money(effective)}; propuesto {Money(proposed)}.");
            }
            sb.AppendLine();
            sb.AppendLine("| Misión | Tipo | Categoría | Nivel | Oro actual (asset) | Efectivo ×40 | Propuesta CLP |");
            sb.AppendLine("|---|---|---|---:|---:|---:|---:|");
            foreach (var q in input.quests.Where(q => q != null).OrderBy(q => q.category).ThenBy(q => q.requiredLevel).ThenBy(q => q.id, StringComparer.OrdinalIgnoreCase))
            {
                sb.AppendLine($"| `{q.id}` | {q.type} | {q.category} | {q.requiredLevel} | {Money(q.rewardCoins)} | {Money(EffectiveQuestCoins(q.rewardCoins))} | {Money(ProposeQuestReward(input, rows, q))} |");
            }
            sb.AppendLine();
            sb.AppendLine($"Propuesta: recompensa = ingreso neto de N minutos al nivel requerido ({DailyQuestMinutes} min Diaria, {SecondaryQuestMinutes} min Secundaria, {MerchantQuestMinutes} min Comerciante, {StoryQuestMinutes} min Historia), redondeada a 100 y acotada a {Money(MinQuestReward)}–{Money(MaxQuestReward)}.");
            sb.AppendLine();
        }

        private static void AppendCurveProposal(StringBuilder sb, SimulationInput input, List<LevelRow> rows)
        {
            sb.AppendLine("## 7. Propuesta de curva");
            sb.AppendLine();
            sb.AppendLine("### 7.1 XP por nivel");
            sb.AppendLine();
            sb.AppendLine("| Nivel | XP actual | XP/h simulada | Minutos objetivo | XP propuesta |");
            sb.AppendLine("|---:|---:|---:|---:|---:|");
            foreach (var r in rows)
            {
                sb.AppendLine($"| {r.level} | {r.xpToNextLevel} | {Dec(r.xpPerHour)} | {TargetMinutesForLevel(r.level)} | {ProposeXpRequirement(r)} |");
            }
            sb.AppendLine();
            sb.AppendLine("La XP propuesta apunta a sesiones de 10–40 min por nivel (el nivel 2 en 10–12 min según el plan) usando la XP/h real simulada.");
            sb.AppendLine();

            sb.AppendLine("### 7.2 Expansiones");
            sb.AppendLine();
            var first = OrderedExpansions(input).FirstOrDefault(e => e.cost > 0);
            if (first == null)
            {
                sb.AppendLine("No hay expansiones con costo legible; revisar `Resources/Expansions`.");
                sb.AppendLine();
                return;
            }
            var firstRow = rows.FirstOrDefault(r => r.level == Mathf.Clamp(first.level, 1, MaxLevel));
            float income = firstRow != null ? firstRow.incomePerHourV1 : 0f;
            if (income <= 0f)
            {
                sb.AppendLine("El ingreso estimado es nulo: revisar precios de platos o costos de insumos antes de ajustar expansiones.");
                sb.AppendLine();
                return;
            }
            int targetFor45 = Mathf.RoundToInt(input.initialCapital + income * 0.75f);
            int targetFor60 = Mathf.RoundToInt(input.initialCapital + income);
            int scaleBase = Mathf.Max(1, first.cost);
            int targetMid = Mathf.RoundToInt(input.initialCapital + income * 52.5f / 60f);
            float scale = targetMid / (float)scaleBase;
            sb.AppendLine($"- Primera expansión `{first.id}` (nivel {first.level}): con {Money(Mathf.RoundToInt(income))}/h, la meta 45–60 min con capital inicial implica un costo de {Money(targetFor45)}–{Money(targetFor60)} (hoy {Money(first.cost)}).");
            sb.AppendLine($"- Si se mide desde cero sin capital: costo = ingreso/h × 0,75–1,0 h = {Money(Mathf.RoundToInt(income * 0.75f))}–{Money(Mathf.RoundToInt(income))}.");
            sb.AppendLine($"- Escalando todas las expansiones por el mismo factor ({Dec(scale)}×) para conservar su orden actual:");
            sb.AppendLine();
            sb.AppendLine("| Expansión | Costo actual | Costo propuesto |");
            sb.AppendLine("|---|---:|---:|");
            foreach (var expansion in OrderedExpansions(input))
            {
                if (expansion.cost <= 0) continue;
                sb.AppendLine($"| `{expansion.id}` | {Money(expansion.cost)} | {Money(RoundTo10000(Mathf.RoundToInt(expansion.cost * scale)))} |");
            }
            sb.AppendLine();
            sb.AppendLine("Esta propuesta es orientativa. Cualquier cambio de precio requiere aprobación del dueño y una partida de prueba. El simulador no modifica assets.");
        }

        // ------------------------------------------------------------------ Cálculos de la propuesta

        /// <summary>Recompensa efectiva que hoy aplica ChileEconomyPrices (ChileEconomyPrices.cs:268-271), sin mutar el asset.</summary>
        public static int EffectiveQuestCoins(int rewardCoins)
        {
            if (rewardCoins <= 0) return 0;
            if (rewardCoins >= 2000) return rewardCoins;
            return Mathf.Clamp(rewardCoins * 40, MinQuestReward, MaxQuestReward);
        }

        /// <summary>Minutos objetivo para pasar de un nivel al siguiente.</summary>
        public static int TargetMinutesForLevel(int level)
        {
            return Mathf.Clamp(Mathf.RoundToInt(10f + (level - 1) * 1.5f), 10, 40);
        }

        /// <summary>XP propuesta para el siguiente nivel: la XP/h simulada × los minutos objetivo.</summary>
        public static int ProposeXpRequirement(LevelRow row)
        {
            if (row == null) return 0;
            if (row.xpPerHour <= 0f) return row.xpToNextLevel;
            return RoundTo50(Mathf.RoundToInt(row.xpPerHour * TargetMinutesForLevel(row.level) / 60f));
        }

        /// <summary>Recompensa propuesta en CLP para una misión, según su categoría y el nivel requerido.</summary>
        public static int ProposeQuestReward(SimulationInput input, List<LevelRow> rows, QuestStat quest)
        {
            if (quest == null || rows == null || rows.Count == 0) return 0;
            int level = Mathf.Clamp(quest.requiredLevel, 1, Mathf.Min(MaxLevel, rows.Count));
            float income = rows[level - 1].incomePerHourV1;
            int minutes = QuestMinutes(quest.category);
            int value = RoundTo100(Mathf.RoundToInt(income * minutes / 60f));
            return Mathf.Clamp(value, MinQuestReward, MaxQuestReward);
        }

        private static int QuestMinutes(QuestCategory category)
        {
            switch (category)
            {
                case QuestCategory.Diaria: return DailyQuestMinutes;
                case QuestCategory.Comerciante: return MerchantQuestMinutes;
                case QuestCategory.Historia: return StoryQuestMinutes;
                default: return SecondaryQuestMinutes;
            }
        }

        /// <summary>Horas de juego continuas desde el nivel 1 para pagar un costo, acumulando ingreso nivel a nivel.</summary>
        public static float CumulativeHoursToAfford(SimulationInput input, List<LevelRow> rows, int cost)
        {
            if (rows == null || rows.Count == 0) return float.PositiveInfinity;
            int capital = input != null ? input.initialCapital : 0;
            if (capital >= cost) return 0f;
            float hours = 0f;
            float earned = 0f;
            foreach (var row in rows)
            {
                if (capital + earned >= cost) return hours;
                float h = row.hoursToNextLevel;
                if (float.IsInfinity(h) || float.IsNaN(h) || h <= 0f) h = 1f;
                earned += row.incomePerHourV1 * h;
                hours += h;
            }
            return capital + earned >= cost ? hours : float.PositiveInfinity;
        }

        // ------------------------------------------------------------------ Informe heredado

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

        private static string Dec(float value)
        {
            if (float.IsInfinity(value) || float.IsNaN(value)) return "∞";
            return value.ToString("0.#", CultureInfo.InvariantCulture).Replace('.', ',');
        }

        private static string HourText(float hours)
        {
            if (float.IsInfinity(hours) || float.IsNaN(hours)) return "∞";
            return Dec(hours) + " h";
        }

        private static string Minutes(float minutes, string expansionId)
        {
            if (string.IsNullOrEmpty(expansionId)) return "—";
            if (float.IsInfinity(minutes) || float.IsNaN(minutes)) return "∞";
            return minutes.ToString("0", CultureInfo.InvariantCulture);
        }
    }
}
#endif
