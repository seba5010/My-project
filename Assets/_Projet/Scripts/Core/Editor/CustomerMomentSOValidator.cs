using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Core.Editor
{
    /// <summary>
    /// Validador de CustomerMomentSO para asegurar cobertura completa de momentos y variantes.
    /// Menú: Tools > Villa del Chef > Validar CustomerMoments
    /// </summary>
    public static class CustomerMomentSOValidator
    {
        private const string MENU_PATH = "Tools/Villa del Chef/Validar CustomerMoments";
        private const string RESOURCES_PATH = "Narrative/customer_moments_catalog";

        // Momentos base requeridos
        private static readonly string[] RequiredMomentIds = new[]
        {
            "arrival",
            "order",
            "waiting_60",
            "waiting_30",
            "waiting_10",
            "served",
            "failed"
        };

        // Arquetipos principales que requieren cobertura mínima
        private static readonly CustomerArchetype[] PrimaryArchetypes = new[]
        {
            CustomerArchetype.Normal,
            CustomerArchetype.Impaciente,
            CustomerArchetype.Gourmet,
            CustomerArchetype.Turista
        };

        private const int MinVariantsPerArchetype = 3;

        [MenuItem(MENU_PATH, false, 200)]
        public static void ValidateCustomerMoments()
        {
            var moments = LoadAllMoments();
            var report = new ValidationReport();

            if (moments.Count == 0)
            {
                report.AddError("No se encontraron CustomerMomentSO en Resources/" + RESOURCES_PATH);
                PrintReport(report);
                return;
            }

            report.AddInfo($"Total momentos cargados: {moments.Count}");

            // 1. Verificar momentos base requeridos
            ValidateRequiredMoments(moments, report);

            // 2. Verificar variantes por arquetipo principal
            ValidateVariantsPerArchetype(moments, report);

            // 3. Verificar cobertura de tags (receta, franja, historia)
            ValidateTagCoverage(moments, report);

            // 4. Verificar variantes sin texto vacío
            ValidateEmptyVariants(moments, report);

            // 5. Verificar IDs únicos de variantes
            ValidateUniqueVariantIds(moments, report);

            // 6. Verificar prioridades razonables
            ValidatePriorities(moments, report);

            PrintReport(report);

            // Mostrar ventana de resultados si hay errores
            if (report.HasErrors)
            {
                ValidationResultWindow.ShowWindow(report);
            }
        }

        private static List<CustomerMomentSO> LoadAllMoments()
        {
            var moments = new List<CustomerMomentSO>();
            var loaded = Resources.LoadAll<CustomerMomentSO>(RESOURCES_PATH);
            if (loaded != null)
            {
                moments.AddRange(loaded);
            }

            // También buscar en todo el proyecto por si no están en Resources
            var guids = AssetDatabase.FindAssets("t:CustomerMomentSO");
            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var asset = AssetDatabase.LoadAssetAtPath<CustomerMomentSO>(path);
                if (asset != null && !moments.Contains(asset))
                {
                    moments.Add(asset);
                }
            }

            return moments;
        }

        private static void ValidateRequiredMoments(List<CustomerMomentSO> moments, ValidationReport report)
        {
            var momentIdsPresent = new HashSet<string>(moments.Select(m => m.momentId).Where(id => !string.IsNullOrWhiteSpace(id)));

            foreach (var requiredId in RequiredMomentIds)
            {
                if (!momentIdsPresent.Contains(requiredId))
                {
                    report.AddError($"Falta momento base requerido: '{requiredId}'");
                }
                else
                {
                    // Verificar que tenga al menos una variante válida
                    var momentsForId = moments.Where(m => m.momentId == requiredId).ToList();
                    int validVariants = momentsForId.Sum(m => m.dialogueVariants?.Count(v => !string.IsNullOrWhiteSpace(v.text)) ?? 0);
                    if (validVariants == 0)
                    {
                        report.AddError($"Momento '{requiredId}' existe pero no tiene variantes con texto válido");
                    }
                    else
                    {
                        report.AddInfo($"Momento '{requiredId}': OK ({validVariants} variantes válidas)");
                    }
                }
            }
        }

        private static void ValidateVariantsPerArchetype(List<CustomerMomentSO> moments, ValidationReport report)
        {
            foreach (var archetype in PrimaryArchetypes)
            {
                var archetypeMoments = moments.Where(m => m.archetype == archetype).ToList();

                foreach (var requiredMomentId in RequiredMomentIds)
                {
                    var momentsForArchetypeAndMoment = archetypeMoments.Where(m => m.momentId == requiredMomentId).ToList();
                    int totalVariants = momentsForArchetypeAndMoment.Sum(m => m.dialogueVariants?.Count(v => !string.IsNullOrWhiteSpace(v.text)) ?? 0);

                    if (totalVariants < MinVariantsPerArchetype)
                    {
                        report.AddWarning(
                            $"Arquetipo '{archetype}', momento '{requiredMomentId}': solo {totalVariants} variantes (mínimo {MinVariantsPerArchetype})");
                    }
                    else
                    {
                        report.AddInfo($"Arquetipo '{archetype}', momento '{requiredMomentId}': OK ({totalVariants} variantes)");
                    }
                }
            }
        }

        private static void ValidateTagCoverage(List<CustomerMomentSO> moments, ValidationReport report)
        {
            var recipeTagsFound = new HashSet<string>();
            var timeOfDayTagsFound = new HashSet<string>();
            var storyTagsFound = new HashSet<string>();

            foreach (var moment in moments)
            {
                if (moment.recipeTags != null)
                    foreach (var tag in moment.recipeTags) recipeTagsFound.Add(tag);
                if (moment.timeOfDayTags != null)
                    foreach (var tag in moment.timeOfDayTags) timeOfDayTagsFound.Add(tag);
                if (moment.storyTags != null)
                    foreach (var tag in moment.storyTags) storyTagsFound.Add(tag);
            }

            report.AddInfo($"Tags de receta encontrados: {string.Join(", ", recipeTagsFound.OrderBy(t => t))}");
            report.AddInfo($"Tags de franja horaria encontrados: {string.Join(", ", timeOfDayTagsFound.OrderBy(t => t))}");
            report.AddInfo($"Tags de historia encontrados: {string.Join(", ", storyTagsFound.OrderBy(t => t))}");

            // Verificar tags esperados mínimos
            var expectedTimeOfDay = new[] { "breakfast", "lunch", "once", "dinner" };
            foreach (var expected in expectedTimeOfDay)
            {
                if (!timeOfDayTagsFound.Contains(expected))
                {
                    report.AddWarning($"Tag de franja horaria esperado no encontrado: '{expected}'");
                }
            }
        }

        private static void ValidateEmptyVariants(List<CustomerMomentSO> moments, ValidationReport report)
        {
            int emptyCount = 0;
            foreach (var moment in moments)
            {
                if (moment.dialogueVariants == null) continue;
                foreach (var variant in moment.dialogueVariants)
                {
                    if (string.IsNullOrWhiteSpace(variant.text))
                    {
                        emptyCount++;
                        report.AddError($"Variante vacía en momento '{moment.momentId}' (arquetipo: {moment.archetype}, variantId: {variant.variantId})");
                    }
                }
            }
            if (emptyCount == 0)
            {
                report.AddInfo("Todas las variantes tienen texto (ninguna vacía)");
            }
        }

        private static void ValidateUniqueVariantIds(List<CustomerMomentSO> moments, ValidationReport report)
        {
            var seenIds = new HashSet<string>();
            foreach (var moment in moments)
            {
                if (moment.dialogueVariants == null) continue;
                foreach (var variant in moment.dialogueVariants)
                {
                    string id = string.IsNullOrWhiteSpace(variant.variantId)
                        ? $"{moment.momentId}_auto"
                        : variant.variantId;

                    if (seenIds.Contains(id))
                    {
                        report.AddWarning($"variantId duplicado: '{id}' (momento: {moment.momentId})");
                    }
                    else
                    {
                        seenIds.Add(id);
                    }
                }
            }
        }

        private static void ValidatePriorities(List<CustomerMomentSO> moments, ValidationReport report)
        {
            foreach (var moment in moments)
            {
                if (moment.priority < -100 || moment.priority > 100)
                {
                    report.AddWarning($"Prioridad fuera de rango recomendado [-100, 100]: momento '{moment.momentId}' = {moment.priority}");
                }
            }
        }

        private static void PrintReport(ValidationReport report)
        {
            Debug.Log("=== VALIDACIÓN CUSTOMER MOMENTS ===");
            foreach (var info in report.Infos)
                Debug.Log($"[INFO] {info}");
            foreach (var warning in report.Warnings)
                Debug.LogWarning($"[WARN] {warning}");
            foreach (var error in report.Errors)
                Debug.LogError($"[ERROR] {error}");

            Debug.Log($"=== RESUMEN: {report.Infos.Count} info, {report.Warnings.Count} warnings, {report.Errors.Count} errors ===");
        }

        private class ValidationReport
        {
            public List<string> Infos = new List<string>();
            public List<string> Warnings = new List<string>();
            public List<string> Errors = new List<string>();

            public bool HasErrors => Errors.Count > 0;

            public void AddInfo(string msg) => Infos.Add(msg);
            public void AddWarning(string msg) => Warnings.Add(msg);
            public void AddError(string msg) => Errors.Add(msg);
        }

        private class ValidationResultWindow : EditorWindow
        {
            private ValidationReport _report;
            private Vector2 _scroll;

            public static void ShowWindow(ValidationReport report)
            {
                var window = GetWindow<ValidationResultWindow>("Validación CustomerMoments");
                window._report = report;
                window.minSize = new Vector2(500, 400);
            }

            private void OnGUI()
            {
                _scroll = EditorGUILayout.BeginScrollView(_scroll);

                GUILayout.Label("Resultados de Validación", EditorStyles.boldLabel);
                EditorGUILayout.Space();

                DrawSection("Errores", _report.Errors, MessageType.Error);
                DrawSection("Advertencias", _report.Warnings, MessageType.Warning);
                DrawSection("Información", _report.Infos, MessageType.Info);

                EditorGUILayout.EndScrollView();
            }

            private void DrawSection(string title, List<string> items, MessageType type)
            {
                if (items.Count == 0) return;

                EditorGUILayout.HelpBox($"{title}: {items.Count}", type);
                foreach (var item in items)
                {
                    EditorGUILayout.LabelField("• " + item, EditorStyles.wordWrappedLabel);
                }
                EditorGUILayout.Space();
            }
        }
    }
}