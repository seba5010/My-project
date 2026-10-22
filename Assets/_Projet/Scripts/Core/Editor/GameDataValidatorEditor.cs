using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Cooking;
using VillaDelChef.Crafting;
using VillaDelChef.Customers;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.Core.Editor
{
    public static class GameDataValidatorEditor
    {
        [MenuItem("Tools/Villa del Chef/Validate Game Data", priority = 10)]
        public static bool ValidateAllGameData()
        {
            int errorCount = 0;
            int warningCount = 0;

            Debug.Log("<color=cyan><b>[GameDataValidator] Iniciando validación completa de datos de juego...</b></color>");

            // 1. Ingredients
            var ingredients = Resources.LoadAll<IngredientSO>("Ingredients");
            var ingredientIds = new HashSet<string>();
            foreach (var ing in ingredients)
            {
                if (ing == null) continue;
                if (string.IsNullOrWhiteSpace(ing.ingredientID))
                {
                    Debug.LogError($"[GameDataValidator] IngredientSO '{ing.name}' no tiene ingredientID asignado.", ing);
                    errorCount++;
                }
                else if (!ingredientIds.Add(ing.ingredientID))
                {
                    Debug.LogError($"[GameDataValidator] ID duplicado en IngredientSO: '{ing.ingredientID}' en asset '{ing.name}'.", ing);
                    errorCount++;
                }
            }

            // 2. Recipes
            var recipes = Resources.LoadAll<RecipeSO>("Recipes");
            var recipeIds = new HashSet<string>();
            foreach (var rec in recipes)
            {
                if (rec == null) continue;
                if (string.IsNullOrWhiteSpace(rec.recipeID))
                {
                    Debug.LogError($"[GameDataValidator] RecipeSO '{rec.name}' no tiene recipeID asignado.", rec);
                    errorCount++;
                }
                else if (!recipeIds.Add(rec.recipeID))
                {
                    Debug.LogError($"[GameDataValidator] ID duplicado en RecipeSO: '{rec.recipeID}' en asset '{rec.name}'.", rec);
                    errorCount++;
                }

                if (rec.requiredIngredients == null || rec.requiredIngredients.Count == 0)
                {
                    Debug.LogWarning($"[GameDataValidator] RecipeSO '{rec.recipeName}' ({rec.name}) no tiene ingredientes requeridos.", rec);
                    warningCount++;
                }
            }

            // 3. Crafting Recipes
            var craftingRecipes = Resources.LoadAll<CraftingRecipeSO>("CraftingRecipes");
            var craftIds = new HashSet<string>();
            foreach (var cr in craftingRecipes)
            {
                if (cr == null) continue;
                if (string.IsNullOrWhiteSpace(cr.craftID))
                {
                    Debug.LogError($"[GameDataValidator] CraftingRecipeSO '{cr.name}' no tiene craftID asignado.", cr);
                    errorCount++;
                }
                else if (!craftIds.Add(cr.craftID))
                {
                    Debug.LogError($"[GameDataValidator] ID duplicado en CraftingRecipeSO: '{cr.craftID}' en asset '{cr.name}'.", cr);
                    errorCount++;
                }

                bool validOutput = cr.outputKind == CraftOutputKind.Ingredient
                    ? cr.resultIngredient != null && cr.resultDish == null
                    : cr.outputKind == CraftOutputKind.PreparedDish
                        && cr.resultDish != null && cr.resultDish.outputIngredient == null
                        && cr.resultIngredient == null && cr.resultAmount == 1;
                if (!validOutput)
                {
                    Debug.LogError($"[GameDataValidator] CraftingRecipeSO '{cr.name}' ({cr.craftID}) tiene una salida incompatible con {cr.outputKind}.", cr);
                    errorCount++;
                }
                if (cr.resultAmount <= 0)
                {
                    Debug.LogError($"[GameDataValidator] CraftingRecipeSO '{cr.name}' ({cr.craftID}) tiene resultAmount <= 0 ({cr.resultAmount}).", cr);
                    errorCount++;
                }
                if (cr.craftTimeSeconds < 0f)
                {
                    Debug.LogError($"[GameDataValidator] CraftingRecipeSO '{cr.name}' ({cr.craftID}) tiene craftTimeSeconds negativo ({cr.craftTimeSeconds}).", cr);
                    errorCount++;
                }
                if (cr.requiredIngredients == null || cr.requiredIngredients.Count == 0)
                {
                    Debug.LogError($"[GameDataValidator] CraftingRecipeSO '{cr.name}' ({cr.craftID}) no tiene ingredientes requeridos.", cr);
                    errorCount++;
                }
                else
                {
                    for (int i = 0; i < cr.requiredIngredients.Count; i++)
                    {
                        var req = cr.requiredIngredients[i];
                        if (req == null || req.ingredient == null)
                        {
                            Debug.LogError($"[GameDataValidator] CraftingRecipeSO '{cr.name}' ({cr.craftID}) tiene ingrediente requerido nulo en índice {i}.", cr);
                            errorCount++;
                        }
                        else if (req.amount <= 0)
                        {
                            Debug.LogError($"[GameDataValidator] CraftingRecipeSO '{cr.name}' ({cr.craftID}) tiene cantidad requerida <= 0 ({req.amount}) para '{req.ingredient.name}'.", cr);
                            errorCount++;
                        }
                    }
                }
            }

            // 4. Vendors
            var vendors = Resources.LoadAll<VendorSO>("Vendors");
            var vendorIds = new HashSet<string>();
            foreach (var v in vendors)
            {
                if (v == null) continue;
                if (string.IsNullOrWhiteSpace(v.vendorID))
                {
                    Debug.LogError($"[GameDataValidator] VendorSO '{v.name}' no tiene vendorID asignado.", v);
                    errorCount++;
                }
                else if (!vendorIds.Add(v.vendorID))
                {
                    Debug.LogError($"[GameDataValidator] ID duplicado en VendorSO: '{v.vendorID}' en asset '{v.name}'.", v);
                    errorCount++;
                }
            }

            // 5. NPCs
            var npcs = Resources.LoadAll<NPCSO>("NPC");
            var npcIds = new HashSet<string>();
            foreach (var npc in npcs)
            {
                if (npc == null) continue;
                if (string.IsNullOrWhiteSpace(npc.npcID))
                {
                    Debug.LogError($"[GameDataValidator] NPCSO '{npc.name}' no tiene npcID asignado.", npc);
                    errorCount++;
                }
                else if (!npcIds.Add(npc.npcID))
                {
                    Debug.LogError($"[GameDataValidator] ID duplicado en NPCSO: '{npc.npcID}' en asset '{npc.name}'.", npc);
                    errorCount++;
                }

                if (npc.vendorData == null)
                {
                    Debug.LogWarning($"[GameDataValidator] NPCSO '{npc.npcName}' ({npc.name}) no tiene vendorData asignado.", npc);
                    warningCount++;
                }

                if (npc.characterReference == null)
                {
                    Debug.Log($"[GameDataValidator] NPCSO '{npc.npcName}' ({npc.npcID}): [PENDIENTE ARTE NPC OFICIAL - Placeholder temporal preservado]");
                }
            }

            // 6. Customers
            var customers = Resources.LoadAll<CustomerSO>("Customers");
            var customerIds = new HashSet<string>();
            foreach (var cust in customers)
            {
                if (cust == null) continue;
                if (string.IsNullOrWhiteSpace(cust.customerID))
                {
                    Debug.LogError($"[GameDataValidator] CustomerSO '{cust.name}' no tiene customerID asignado.", cust);
                    errorCount++;
                }
                else if (!customerIds.Add(cust.customerID))
                {
                    Debug.LogError($"[GameDataValidator] ID duplicado en CustomerSO: '{cust.customerID}' en asset '{cust.name}'.", cust);
                    errorCount++;
                }
            }

            // 7. Expansions & Grid Bounds
            const int gridW = 32;
            const int gridH = 24;
            var expansions = Resources.LoadAll<ExpansionSO>("Expansions");
            var expIds = new HashSet<string>();
            foreach (var exp in expansions)
            {
                if (exp == null) continue;
                if (string.IsNullOrWhiteSpace(exp.expansionID))
                {
                    Debug.LogError($"[GameDataValidator] ExpansionSO '{exp.name}' no tiene expansionID asignado.", exp);
                    errorCount++;
                }
                else if (!expIds.Add(exp.expansionID))
                {
                    Debug.LogError($"[GameDataValidator] ID duplicado en ExpansionSO: '{exp.expansionID}' en asset '{exp.name}'.", exp);
                    errorCount++;
                }

                if (exp.gridBounds.xMin < 0 || exp.gridBounds.yMin < 0 ||
                    exp.gridBounds.xMax > gridW || exp.gridBounds.yMax > gridH)
                {
                    Debug.LogError($"[GameDataValidator] ExpansionSO '{exp.displayName}' ({exp.name}) está fuera de los límites del Grid ({gridW}x{gridH}): Bounds={exp.gridBounds}", exp);
                    errorCount++;
                }

                // Check intersection with public Market promenade (y >= 19)
                if (exp.gridBounds.yMax > 19)
                {
                    Debug.LogError($"[GameDataValidator] ExpansionSO '{exp.displayName}' invade la zona Market pública (y >= 19): Bounds={exp.gridBounds}", exp);
                    errorCount++;
                }
            }

            // 8. Furniture
            var furnitures = Resources.LoadAll<FurnitureSO>("Furniture");
            var furnitureIds = new HashSet<string>();
            foreach (var f in furnitures)
            {
                if (f == null) continue;
                if (string.IsNullOrWhiteSpace(f.furnitureID))
                {
                    Debug.LogError($"[GameDataValidator] FurnitureSO '{f.name}' no tiene furnitureID asignado.", f);
                    errorCount++;
                }
                else if (!furnitureIds.Add(f.furnitureID))
                {
                    Debug.LogError($"[GameDataValidator] ID duplicado en FurnitureSO: '{f.furnitureID}' en asset '{f.name}'.", f);
                    errorCount++;
                }
            }

            // 9. Characters (Fase 7)
            ValidateCharacters(ref errorCount, ref warningCount);

            // 10. Friends Art Directory Audit (Check ambiguous files without touching PNGs)
            string friendsPath = "Assets/_Projet/Art/Characters/Friends";
            if (System.IO.Directory.Exists(friendsPath))
            {
                string[] allPngs = System.IO.Directory.GetFiles(friendsPath, "*.png", System.IO.SearchOption.AllDirectories);
                foreach (string pngPath in allPngs)
                {
                    string fileName = System.IO.Path.GetFileName(pngPath).ToLower();
                    if ((fileName.Contains("rbnormal") || fileName == "movimientos.png") &&
                        VillaDelChef.EditorTools.CharacterSourceReview.IsLinkedReview(pngPath))
                    {
                        Debug.Log($"[GameDataValidator] Fuente historica revisada y enlazada: {pngPath}. PNG original preservado.");
                        continue;
                    }
                      var reviewed = VillaDelChef.EditorTools.CharacterSourceReview.Find(pngPath);
                      if (reviewed != null && reviewed.movement && !reviewed.approvedForLink)
                      {
                          Debug.LogWarning($"[GameDataValidator] Fuente identificada de '{reviewed.characterID}' ({reviewed.outfit}): '{pngPath}'. Recortes pendientes de calibracion visual; el reenlace experimental no fue aprobado.");
                          warningCount++;
                          continue;
                      }
                    if (fileName.Contains("rbnormal"))
                    {
                        Debug.LogWarning($"[GameDataValidator] NOMENCLATURA AMBIGUA DETECTADA: Archivo '{pngPath}' contiene 'rbnormal' (clave no oficial). Conservar intacto y no renombrar automáticamente.");
                        warningCount++;
                    }
                    if (fileName == "movimientos.png")
                    {
                        Debug.LogWarning($"[GameDataValidator] NOMENCLATURA AMBIGUA DETECTADA: Archivo '{pngPath}' no especifica sufijo de vestuario (_rnormal, _rnchef, _rbchef). Conservar intacto.");
                        warningCount++;
                    }
                }
            }

            // Summary
            if (errorCount == 0 && warningCount == 0)
            {
                Debug.Log("<color=green><b>[GameDataValidator] ¡Validación exitosa! 0 errores, 0 advertencias en la base de datos.</b></color>");
                if (!Application.isBatchMode)
                {
                    EditorUtility.DisplayDialog("Validación de Datos", "¡Validación completada con éxito!\n0 errores encontrados.", "Aceptar");
                }
            }
            else
            {
                Debug.LogWarning($"<color=yellow><b>[GameDataValidator] Validación finalizada con {errorCount} error(es) y {warningCount} advertencia(s). Revisa la Consola.</b></color>");
                if (!Application.isBatchMode)
                {
                    EditorUtility.DisplayDialog("Validación de Datos", $"Validación finalizada con:\n• {errorCount} errores\n• {warningCount} advertencias\n\nRevisa la Consola para ver los detalles.", "Aceptar");
                }
            }

            return errorCount == 0;
        }

        public static void ValidateAllGameDataBatch()
        {
            bool ok = ValidateAllGameData();
            EditorApplication.Exit(ok ? 0 : 1);
        }

        [MenuItem("Tools/Villa del Chef/Characters/Validate Character Database", priority = 11)]
        public static void ValidateCharacterDatabaseOnly()
        {
            int errorCount = 0;
            int warningCount = 0;
            Debug.Log("<color=cyan><b>[GameDataValidator] Validando Base de Datos de Personajes (Fase 7)...</b></color>");
            ValidateCharacters(ref errorCount, ref warningCount);

            if (errorCount == 0 && warningCount == 0)
            {
                Debug.Log("<color=green><b>[GameDataValidator] Todos los CharacterSO son válidos. 0 errores, 0 advertencias.</b></color>");
                if (!Application.isBatchMode)
                {
                    EditorUtility.DisplayDialog("Validación de Personajes", "Base de datos de personajes válida.\n0 errores encontrados.", "Aceptar");
                }
            }
            else
            {
                Debug.LogWarning($"<color=yellow><b>[GameDataValidator] Validación de Personajes finalizada con {errorCount} error(es) y {warningCount} advertencia(s).</b></color>");
                if (!Application.isBatchMode)
                {
                    EditorUtility.DisplayDialog("Validación de Personajes", $"Resultado:\n• {errorCount} errores\n• {warningCount} advertencias\n\nRevisa la Consola.", "Aceptar");
                }
            }
        }

        public static void ValidateCharacters(ref int errorCount, ref int warningCount)
        {
            var characters = Resources.LoadAll<CharacterSO>("Characters");
            var charIds = new HashSet<string>();
            foreach (var ch in characters)
            {
                if (ch == null) continue;

                // 1. characterID
                if (string.IsNullOrWhiteSpace(ch.characterID))
                {
                    Debug.LogError($"[GameDataValidator] CharacterSO '{ch.name}' no tiene characterID asignado.", ch);
                    errorCount++;
                }
                else if (!charIds.Add(ch.characterID))
                {
                    Debug.LogError($"[GameDataValidator] ID duplicado en CharacterSO: '{ch.characterID}' en asset '{ch.name}'.", ch);
                    errorCount++;
                }

                // 2. displayName
                if (string.IsNullOrWhiteSpace(ch.displayName))
                {
                    Debug.LogError($"[GameDataValidator] ERROR: CharacterSO '{ch.characterID}' no tiene displayName asignado.", ch);
                    errorCount++;
                }

                // 3. Customer validations (REGLA CRÍTICA: ERROR estricto si canAppearAsCustomer)
                if (ch.canAppearAsCustomer)
                {
                    if (!ch.HasValidWalkAndIdle())
                    {
                        Debug.LogWarning($"[GameDataValidator] '{ch.characterID}' no tiene fotogramas propios de caminar/reposo. Excluido del elenco activo hasta incorporar su hoja; no se usa la plantilla gris como identidad.", ch);
                        warningCount++;
                    }
                    if (ch.normalPreview == null)
                    {
                        Debug.LogError($"[GameDataValidator] ERROR ESTRICTO: CharacterSO '{ch.characterID}' tiene canAppearAsCustomer=true pero le falta normalPreview (_rnormal). Los clientes no pueden usar chefs.", ch);
                        errorCount++;
                    }
                    if (ch.normalAnimator == null)
                    {
                        Debug.LogError($"[GameDataValidator] ERROR ESTRICTO: CharacterSO '{ch.characterID}' tiene canAppearAsCustomer=true pero le falta normalAnimator (movimientos_rnormal).", ch);
                        errorCount++;
                    }
                }

                // 4. Chef outfits check
                bool hasCompleteBlackChef = ch.blackChefPreview != null && ch.blackChefAnimator != null;
                bool hasCompleteWhiteChef = ch.whiteChefPreview != null && ch.whiteChefAnimator != null;

                bool chefEligible = ch.selectableAsPlayer || ch.selectableAsHelper;
                if (!chefEligible && (!hasCompleteBlackChef || !hasCompleteWhiteChef))
                    Debug.Log($"[GameDataValidator] '{ch.characterID}': solo cliente; uniformes de chef no disponibles para seleccion. Contenido pendiente, rol Normal conservado.", ch);

                if (chefEligible && !hasCompleteBlackChef && (ch.blackChefPreview != null || ch.blackChefAnimator != null))
                {
                    Debug.LogWarning($"[GameDataValidator] CharacterSO '{ch.characterID}' no tiene outfit completo ChefBlack (_rnchef).", ch);
                    warningCount++;
                }
                if (chefEligible && !hasCompleteWhiteChef && (ch.whiteChefPreview != null || ch.whiteChefAnimator != null))
                {
                    Debug.LogWarning($"[GameDataValidator] CharacterSO '{ch.characterID}' no tiene outfit completo ChefWhite (_rbchef).", ch);
                    warningCount++;
                }

                // 5. Player validations: debe tener Normal + al menos UN outfit chef completo
                if (ch.selectableAsPlayer)
                {
                    if (ch.normalPreview == null || ch.normalAnimator == null)
                    {
                        Debug.LogError($"[GameDataValidator] ERROR: CharacterSO '{ch.characterID}' es selectableAsPlayer pero carece de vestuario Normal completo.", ch);
                        errorCount++;
                    }
                    if (!hasCompleteBlackChef && !hasCompleteWhiteChef)
                    {
                        if (PrologueController.UsesStreetClothesOnly(ch))
                        {
                            Debug.Log($"[GameDataValidator] '{ch.characterID}': Seleccionable como Player con vestuario Normal (Street Clothes).", ch);
                        }
                        else
                        {
                            Debug.LogError($"[GameDataValidator] ERROR: CharacterSO '{ch.characterID}' es selectableAsPlayer pero no tiene ningún outfit de chef completo.", ch);
                            errorCount++;
                        }
                    }
                }

                // 6. Helper validations: debe tener al menos UN outfit chef completo
                if (ch.selectableAsHelper)
                {
                    if (!hasCompleteBlackChef && !hasCompleteWhiteChef)
                    {
                        Debug.LogError($"[GameDataValidator] ERROR: CharacterSO '{ch.characterID}' es selectableAsHelper pero no tiene ningún outfit de chef completo.", ch);
                        errorCount++;
                    }
                }
            }
        }
    }
}
