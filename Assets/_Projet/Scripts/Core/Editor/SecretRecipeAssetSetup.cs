#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.Discovery;

namespace VillaDelChef.EditorTools
{
    public static class SecretRecipeAssetSetup
    {
        private const string ResourceRoot = "Assets/_Projet/Resources/RecipeDiscovery";
        private static readonly string[] Names = {"obj_caja_recetas", "obj_atril_recetas", "obj_tarro_recetas", "obj_pila_recetas", "obj_pergamino_enrollado", "obj_cuaderno_viejo"};
        [MenuItem("Villa del Chef/Secretos/Lote 04 - Preparar sprites y pistas")]
        public static void Prepare()
        {
            foreach (string name in Names)
            {
                string path = ResourceRoot + "/World/" + name + ".png";
                TextureImporter tex = AssetImporter.GetAtPath(path) as TextureImporter;
                if (tex == null) { Debug.LogWarning("[Lote04] No existe PNG " + path); continue; }
                tex.textureType = TextureImporterType.Sprite;
                tex.spriteImportMode = SpriteImportMode.Single;
                tex.spritePixelsPerUnit = 128;
                tex.filterMode = FilterMode.Point;
                tex.mipmapEnabled = false;
                tex.textureCompression = TextureImporterCompression.Uncompressed;
                tex.alphaIsTransparency = true;
                tex.SaveAndReimport();
            }
            Directory.CreateDirectory(ResourceRoot + "/Clues");
            // Debe existir el RecipeSO descubierto o CollectFragment no acepta los fragmentos.
            // Clonamos el pastel existente preservando sus referencias GUID de ingredientes y platos.
            EnsureSecretPastelRecipe();
            Configure("clue_01_caja_pastel", "pastel_abue_01", "Caja de recetas", "Busca una caja de papeles en el restaurante.", "Primera hoja recuperada.", "obj_caja_recetas", "", "", 0, false);
            Configure("clue_02_atril_elena", "pastel_abue_02", "Atril del mercado", "Consulta el atril cercano al puesto de Elena, tras ayudarla.", "Segunda hoja recuperada.", "obj_atril_recetas", "quest_elena_03", "", 0, false);
            Configure("clue_03_tarro_elena", "pastel_abue_03", "Tarro de recetas", "Un tarro del mercado guarda notas de cocina. Gánate la confianza de Elena.", "Tercera hoja recuperada.", "obj_tarro_recetas", "", "elena", 2, true);
            Configure("clue_04_pista_mision", "pastel_abue_04_quest", "Recompensa de Elena", "Ayuda a Elena con su encargo familiar para obtener otra pista.", "Elena compartió un fragmento.", "obj_pila_recetas", "quest_elena_03", "", 0, false, true);
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            Debug.Log("[Lote04] Recursos configurados. Coloca los escondites solo en zonas accesibles; el menú de demostración no guarda tu escena.");
        }
        private static void EnsureSecretPastelRecipe()
        {
            const string targetPath = "Assets/_Projet/Resources/Recipes/rec_pastel_choclo_abuela.asset";
            // Mantener cambios manuales de una receta que ya existe: no rescribirla en sucesivas ejecuciones.
            var existing = AssetDatabase.LoadAssetAtPath<VillaDelChef.ScriptableObjects.RecipeSO>(targetPath);
            if (existing != null) return;
            var original = AssetDatabase.LoadAssetAtPath<VillaDelChef.ScriptableObjects.RecipeSO>(
                "Assets/_Projet/Resources/Recipes/rec_pastel_choclo.asset");
            if (original == null)
            {
                Debug.LogError("[Lote04] No existe rec_pastel_choclo.asset; la misión secreta queda pendiente de configuración.");
                return;
            }
            var recipe = ScriptableObject.CreateInstance<VillaDelChef.ScriptableObjects.RecipeSO>();
            EditorUtility.CopySerialized(original, recipe);
            recipe.recipeID = "rec_pastel_choclo_abuela";
            recipe.recipeName = "Pastel de Choclo de la Abuela";
            recipe.unlockLevel = Mathf.Max(10, original.unlockLevel);
            recipe.minExperimentLevel = recipe.unlockLevel;
            recipe.discoveryMode = VillaDelChef.ScriptableObjects.RecipeDiscoveryMode.Fragmentos;
            recipe.requiredDiscoveryFragments = 3;
            recipe.description = "Receta familiar descubierta al reconstruir tres páginas antiguas del Valle.";
            AssetDatabase.CreateAsset(recipe, targetPath);
            EditorUtility.SetDirty(recipe);
            Debug.Log("[Lote04] Nueva receta secreta creada por copia de Pastel de Choclo; sin cambiar el original.");
        }

        private static void Configure(string file, string fragment, string name, string hint, string found,
            string world, string quest, string merchant, int relationship, bool timed, bool questGift=false)
        {
            string path = ResourceRoot + "/Clues/" + file + ".asset";
            var clue = AssetDatabase.LoadAssetAtPath<SecretRecipeClueSO>(path);
            if (clue == null) { clue = ScriptableObject.CreateInstance<SecretRecipeClueSO>(); AssetDatabase.CreateAsset(clue, path); }
            clue.recipeID = "rec_pastel_choclo_abuela"; clue.fragmentID = fragment;
            clue.displayName = name; clue.publicHint = hint; clue.discoveredText = found;
            clue.completedQuestID = quest; clue.merchantID = merchant;
            clue.minimumRelationship = relationship; clue.requiredLevel = 0;
            clue.useGameTime = timed; clue.openingHour=9; clue.closingHour=19;
            clue.grantWhenQuestCompleted = questGift; clue.grantWhenRelationshipReached = false;
            clue.worldSprite = AssetDatabase.LoadAssetAtPath<Sprite>(ResourceRoot + "/World/" + world + ".png");
            EditorUtility.SetDirty(clue);
        }
        [MenuItem("Villa del Chef/Secretos/Lote 04 - Crear objetos DEMO (sin activar)")]
        public static void MakeSceneSamples()
        {
            Prepare();
            GameObject root = new GameObject("LOTE04_PENDIENTE_DE_COLOCAR_NO_ACTIVAR_AUN");
            Undo.RegisterCreatedObjectUndo(root,"Crear demo de recetas ocultas");
            Vector3 origin = SceneView.lastActiveSceneView != null ? SceneView.lastActiveSceneView.pivot : Vector3.zero;
            string[] defs = {"clue_01_caja_pastel", "clue_02_atril_elena", "clue_03_tarro_elena"};
            for(int i=0;i<defs.Length;i++)
            {
                var clue=AssetDatabase.LoadAssetAtPath<SecretRecipeClueSO>(ResourceRoot + "/Clues/" + defs[i] + ".asset");
                GameObject go = new GameObject("Escondite_" + defs[i]);go.transform.SetParent(root.transform);
                go.transform.position = origin + new Vector3(i*2.2f,0,0);
                var sprite=go.AddComponent<SpriteRenderer>();sprite.sprite=clue.worldSprite;sprite.sortingOrder=2;
                var col=go.AddComponent<BoxCollider2D>();col.isTrigger=true;
                if(sprite.sprite!=null) col.size=sprite.sprite.bounds.size;
                var cache=go.AddComponent<SecretRecipeCache>();cache.clue=clue;
                cache.hideAfterFinding=false;
            }
            root.SetActive(false); // Sin ubicaciones inventadas ni colisiones en escenas activas.
            Selection.activeGameObject=root;
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log("[Lote04] 3 objetos de muestra DESACTIVADOS. Ubícalos manualmente y luego activa el grupo.");
        }
    }
}
#endif
