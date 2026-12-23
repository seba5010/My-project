#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Cooking;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Regresiones de FIX_POOL_FLOTANTES: los visuales más frecuentes del servicio
    /// (vapor de platos, ingrediente/utensilio del chef e icono de salida del
    /// electrodoméstico) se reutilizan con SetActive en lugar de Instantiate/Destroy,
    /// descartando siempre las entradas que Unity haya destruido.
    /// </summary>
    [TestFixture]
    public sealed class FixPoolFlotantesEditModeTests
    {
        private readonly List<Object> createdObjects = new List<Object>();
        private readonly List<Object> createdRenderAssets = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null) Object.DestroyImmediate(createdObjects[i]);
            }
            createdObjects.Clear();

            // Textura primero en la lista, sprite después: al recorrer al revés se
            // destruye el Sprite antes que su Texture2D.
            for (int i = createdRenderAssets.Count - 1; i >= 0; i--)
            {
                if (createdRenderAssets[i] != null) Object.DestroyImmediate(createdRenderAssets[i]);
            }
            createdRenderAssets.Clear();

            ClearSteamSpriteCache();
            ClearKitchenToolCache();
        }

        private Sprite CreateSprite(string name)
        {
            Texture2D texture = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            texture.name = name + "_texture";
            texture.filterMode = FilterMode.Point;
            texture.SetPixel(0, 0, Color.white);
            texture.Apply();
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 16f);
            sprite.name = name;
            createdRenderAssets.Add(texture);
            createdRenderAssets.Add(sprite);
            return sprite;
        }

        private static void ClearSteamSpriteCache()
        {
            FieldInfo field = typeof(FoodMotionAnimator).GetField("cachedSteamSprite", BindingFlags.Static | BindingFlags.NonPublic);
            if (field == null) return;
            Sprite cached = field.GetValue(null) as Sprite;
            field.SetValue(null, null);
            if (cached != null)
            {
                Texture2D texture = cached.texture;
                Object.DestroyImmediate(cached);
                if (texture != null) Object.DestroyImmediate(texture);
            }
        }

        private static void ClearKitchenToolCache()
        {
            FieldInfo field = typeof(KitchenEquipment).GetField("tools", BindingFlags.Static | BindingFlags.NonPublic);
            if (field != null) field.SetValue(null, null);
        }

        private static List<GameObject> GetSteamPuffChildren(Transform parent)
        {
            List<GameObject> result = new List<GameObject>();
            for (int i = 0; i < parent.childCount; i++)
            {
                GameObject child = parent.GetChild(i).gameObject;
                if (child.name.StartsWith("SteamPuff_")) result.Add(child);
            }
            return result;
        }

        [Test]
        public void FoodMotionAnimator_Vapor_ReutilizaLosMismosPuffs()
        {
            GameObject host = new GameObject("[FixPool] SteamHost");
            createdObjects.Add(host);
            FoodMotionAnimator animator = host.AddComponent<FoodMotionAnimator>();
            animator.steamPuffCount = 3;

            animator.SetupSteam(true);
            List<GameObject> firstPuffs = GetSteamPuffChildren(host.transform);
            Assert.AreEqual(3, firstPuffs.Count, "Deben existir 3 puffs de vapor al activar el vapor.");

            animator.SetupSteam(false);
            List<GameObject> hiddenPuffs = GetSteamPuffChildren(host.transform);
            Assert.AreEqual(3, hiddenPuffs.Count, "Al apagar el vapor los puffs deben desactivarse, no destruirse.");
            foreach (GameObject puff in hiddenPuffs)
            {
                Assert.IsFalse(puff.activeSelf, "El puff reutilizable debe quedar desactivado.");
            }

            animator.SetupSteam(true);
            List<GameObject> reusedPuffs = GetSteamPuffChildren(host.transform);
            Assert.AreEqual(3, reusedPuffs.Count, "No deben crearse puffs duplicados al reactivar el vapor.");
            foreach (GameObject puff in firstPuffs)
            {
                CollectionAssert.Contains(reusedPuffs, puff, "Los puffs originales deben reutilizarse.");
            }
        }

        [Test]
        public void FoodMotionAnimator_Vapor_DescartaPuffDestruidoYLoReemplaza()
        {
            GameObject host = new GameObject("[FixPool] SteamHostDestroyed");
            createdObjects.Add(host);
            FoodMotionAnimator animator = host.AddComponent<FoodMotionAnimator>();
            animator.steamPuffCount = 3;

            animator.SetupSteam(true);
            List<GameObject> puffs = GetSteamPuffChildren(host.transform);
            Assert.AreEqual(3, puffs.Count);
            Object.DestroyImmediate(puffs[0]);

            animator.SetupSteam(false);
            animator.SetupSteam(true);
            List<GameObject> after = GetSteamPuffChildren(host.transform);
            Assert.AreEqual(3, after.Count, "El puff destruido debe reemplazarse y no devolverse desde el pool.");
            foreach (GameObject puff in after)
            {
                Assert.IsTrue(puff != null && puff.activeSelf);
            }
        }

        [Test]
        public void KitchenActor_IngredienteSostenido_ReutilizaElObjeto()
        {
            GameObject actorGo = new GameObject("[FixPool] KitchenActor");
            createdObjects.Add(actorGo);
            KitchenActor actor = actorGo.AddComponent<KitchenActor>();
            Sprite icon = CreateSprite("fixpool_ingredient");

            MethodInfo show = typeof(KitchenActor).GetMethod("ShowIngredientCarry", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(show, "No se encontró KitchenActor.ShowIngredientCarry.");
            show.Invoke(actor, new object[] { icon });

            FieldInfo visualField = typeof(KitchenActor).GetField("ingredientCarryVisual", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(visualField, "No se encontró KitchenActor.ingredientCarryVisual.");
            GameObject first = visualField.GetValue(actor) as GameObject;
            Assert.IsNotNull(first, "Debe crearse el visual del ingrediente.");
            Assert.IsTrue(first.activeSelf);

            MethodInfo finish = typeof(KitchenActor).GetMethod("FinishTask", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(finish, "No se encontró KitchenActor.FinishTask.");
            finish.Invoke(actor, null);

            Assert.IsTrue(first != null, "El visual debe conservarse para reutilizarse.");
            Assert.IsFalse(first.activeSelf, "Tras la tarea el visual debe quedar desactivado, no destruido.");

            show.Invoke(actor, new object[] { icon });
            GameObject second = visualField.GetValue(actor) as GameObject;
            Assert.AreSame(first, second, "La siguiente recogida debe reutilizar el mismo GameObject.");
            Assert.IsTrue(second.activeSelf);
            SpriteRenderer renderer = second.GetComponent<SpriteRenderer>();
            Assert.IsNotNull(renderer);
            Assert.AreSame(icon, renderer.sprite, "El sprite debe reiniciarse al reutilizar.");
        }

        [Test]
        public void KitchenActor_Utensilio_ReutilizaElObjetoAlCambiarLaVista()
        {
            GameObject actorGo = new GameObject("[FixPool] KitchenActorTool");
            createdObjects.Add(actorGo);
            KitchenActor actor = actorGo.AddComponent<KitchenActor>();

            KitchenToolSO tool = ScriptableObject.CreateInstance<KitchenToolSO>();
            createdObjects.Add(tool);
            tool.toolID = "fixpool_tool";
            tool.front = CreateSprite("fixpool_tool_front");
            tool.back = CreateSprite("fixpool_tool_back");
            tool.right = CreateSprite("fixpool_tool_right");
            tool.left = CreateSprite("fixpool_tool_left");

            FieldInfo toolsField = typeof(KitchenEquipment).GetField("tools", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(toolsField, "No se encontró KitchenEquipment.tools.");
            toolsField.SetValue(null, new KitchenToolSO[] { tool });

            RecipeSO recipe = ScriptableObject.CreateInstance<RecipeSO>();
            createdObjects.Add(recipe);
            recipe.recipeID = "fixpool_recipe";
            recipe.requiredToolIDs = new List<string> { "fixpool_tool" };

            MethodInfo showTool = typeof(KitchenActor).GetMethod("ShowTool", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(showTool, "No se encontró KitchenActor.ShowTool.");
            showTool.Invoke(actor, new object[] { recipe, ProductionAction.Chop, 0, 0 });

            FieldInfo toolField = typeof(KitchenActor).GetField("toolVisual", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(toolField, "No se encontró KitchenActor.toolVisual.");
            GameObject first = toolField.GetValue(actor) as GameObject;
            Assert.IsNotNull(first, "Debe crearse el visual del utensilio.");

            showTool.Invoke(actor, new object[] { recipe, ProductionAction.Chop, 90, 0 });
            GameObject second = toolField.GetValue(actor) as GameObject;
            Assert.AreSame(first, second, "Al cambiar la vista del utensilio debe reutilizarse el GameObject.");
            SpriteRenderer renderer = second.GetComponent<SpriteRenderer>();
            Assert.IsNotNull(renderer);
            Assert.AreSame(tool.right, renderer.sprite, "El sprite debe actualizarse a la vista derecha.");
        }

        [Test]
        public void ApplianceWorkstation_IconoDeSalida_SeReutilizaTrasReset()
        {
            GameObject host = new GameObject("[FixPool] Appliance");
            createdObjects.Add(host);
            ApplianceWorkstation appliance = host.AddComponent<ApplianceWorkstation>();

            IngredientSO ingredient = ScriptableObject.CreateInstance<IngredientSO>();
            createdObjects.Add(ingredient);
            ingredient.ingredientID = "fixpool_ingredient";
            ingredient.icon = CreateSprite("fixpool_output");

            FieldInfo pendingField = typeof(ApplianceWorkstation).GetField("pending", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(pendingField, "No se encontró ApplianceWorkstation.pending.");
            pendingField.SetValue(appliance, new ApplianceOperation { id = "fixpool_op", name = "fixpool", output = ingredient, amount = 1 });

            MethodInfo showOutput = typeof(ApplianceWorkstation).GetMethod("ShowOutput", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(showOutput, "No se encontró ApplianceWorkstation.ShowOutput.");
            showOutput.Invoke(appliance, null);

            FieldInfo outputField = typeof(ApplianceWorkstation).GetField("outputVisual", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(outputField, "No se encontró ApplianceWorkstation.outputVisual.");
            GameObject first = outputField.GetValue(appliance) as GameObject;
            Assert.IsNotNull(first, "Debe crearse el icono de salida.");
            Assert.IsTrue(first.activeSelf);

            MethodInfo reset = typeof(ApplianceWorkstation).GetMethod("Reset", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(reset, "No se encontró ApplianceWorkstation.Reset.");
            reset.Invoke(appliance, null);

            Assert.IsTrue(first != null, "El icono debe conservarse para reutilizarse.");
            Assert.IsFalse(first.activeSelf, "Tras Reset el icono debe quedar desactivado, no destruido.");

            pendingField.SetValue(appliance, new ApplianceOperation { id = "fixpool_op2", name = "fixpool2", output = ingredient, amount = 1 });
            showOutput.Invoke(appliance, null);
            GameObject second = outputField.GetValue(appliance) as GameObject;
            Assert.AreSame(first, second, "La siguiente operación debe reutilizar el mismo GameObject.");
            Assert.IsTrue(second.activeSelf);
            SpriteRenderer renderer = second.GetComponent<SpriteRenderer>();
            Assert.IsNotNull(renderer);
            Assert.AreSame(ingredient.icon, renderer.sprite);
        }
    }
}
#endif
