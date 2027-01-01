#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Cooking;
using VillaDelChef.Discovery;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Progression;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    [TestFixture]
    [Category("VDC_SECRETOS")]
    public sealed class SecretosEditModeTests
    {
        private class MockSaveManager : SaveManager
        {
            private SaveData data = new SaveData();
            public override SaveData CurrentSave { get => data; set => data = value; }
            public override SaveData SaveData => data;
            public override void MarkDirty() { isSaveDirty = true; }
        }

        private readonly List<UnityEngine.Object> created = new List<UnityEngine.Object>();
        private MockSaveManager saveMgr;
        private InventoryManager invMgr;
        private RecipeManager recipeMgr;
        private RecipeMasteryManager masteryMgr;
        private ProgressionManager progMgr;
        private RecipeExperimentService expService;

        private SaveManager prevSave;
        private InventoryManager prevInv;
        private RecipeManager prevRecipe;
        private RecipeMasteryManager prevMastery;
        private ProgressionManager prevProg;
        private RecipeExperimentService prevExp;

        [SetUp]
        public void SetUp()
        {
            prevSave = GetStatic<SaveManager>(typeof(SaveManager), "_instance");
            prevInv = GetStatic<InventoryManager>(typeof(InventoryManager), "Instance");
            prevRecipe = GetStatic<RecipeManager>(typeof(RecipeManager), "_instance");
            prevMastery = GetStatic<RecipeMasteryManager>(typeof(RecipeMasteryManager), "_instance");
            prevProg = GetStatic<ProgressionManager>(typeof(ProgressionManager), "Instance");
            prevExp = RecipeExperimentService.Instance;

            try
            {
                var saveGo = new GameObject("SecTest_Save");
                created.Add(saveGo);
                saveMgr = saveGo.AddComponent<MockSaveManager>();
                saveMgr.CurrentSave = new SaveData { level = 12 };
                SetStatic(typeof(SaveManager), "_instance", saveMgr);

                var progGo = new GameObject("SecTest_Prog");
                created.Add(progGo);
                progMgr = progGo.AddComponent<ProgressionManager>();
                SetStatic(typeof(ProgressionManager), "Instance", progMgr);
                InvokePrivate(progMgr, "Start");

                var invGo = new GameObject("SecTest_Inv");
                created.Add(invGo);
                invMgr = invGo.AddComponent<InventoryManager>();
                SetStatic(typeof(InventoryManager), "Instance", invMgr);

                var rmGo = new GameObject("SecTest_RecipeMgr");
                created.Add(rmGo);
                recipeMgr = rmGo.AddComponent<RecipeManager>();
                recipeMgr.allRecipes = new List<RecipeSO>();
                SetStatic(typeof(RecipeManager), "_instance", recipeMgr);
                SetInstanceField(recipeMgr, "IsInitialized", true);

                var masteryGo = new GameObject("SecTest_Mastery");
                created.Add(masteryGo);
                masteryMgr = masteryGo.AddComponent<RecipeMasteryManager>();
                SetStatic(typeof(RecipeMasteryManager), "_instance", masteryMgr);

                var expGo = new GameObject("SecTest_ExpService");
                created.Add(expGo);
                expService = expGo.AddComponent<RecipeExperimentService>();
                SetStatic(typeof(RecipeExperimentService), "Instance", expService);
            }
            catch
            {
                Cleanup();
                throw;
            }
        }

        [TearDown]
        public void TearDown()
        {
            Cleanup();
        }

        private void Cleanup()
        {
            try
            {
                var expUi = GetStatic<RecipeExperimentUI>(typeof(RecipeExperimentUI), "instance");
                if (expUi != null)
                    UnityEngine.Object.DestroyImmediate(expUi.gameObject);

                var allExpUi = Resources.FindObjectsOfTypeAll<RecipeExperimentUI>();
                for (int i = 0; i < allExpUi.Length; i++)
                {
                    if (allExpUi[i] != null && allExpUi[i].gameObject.scene.IsValid())
                        UnityEngine.Object.DestroyImmediate(allExpUi[i].gameObject);
                }

                var allObjects = Resources.FindObjectsOfTypeAll<GameObject>();
                for (int i = 0; i < allObjects.Length; i++)
                {
                    var go = allObjects[i];
                    if (go != null && go.name == "RecipeExperimentCanvas" && go.scene.IsValid())
                        UnityEngine.Object.DestroyImmediate(go);
                }

                for (int i = created.Count - 1; i >= 0; i--)
                {
                    if (created[i] != null) UnityEngine.Object.DestroyImmediate(created[i]);
                }
                created.Clear();
            }
            finally
            {
                SetStatic(typeof(RecipeExperimentUI), "instance", null);
                SetStatic(typeof(RecipeExperimentService), "Instance", prevExp != null ? prevExp : null);
                SetStatic(typeof(RecipeMasteryManager), "_instance", prevMastery != null ? prevMastery : null);
                SetStatic(typeof(RecipeManager), "_instance", prevRecipe != null ? prevRecipe : null);
                SetStatic(typeof(InventoryManager), "Instance", prevInv != null ? prevInv : null);
                SetStatic(typeof(ProgressionManager), "Instance", prevProg != null ? prevProg : null);
                SetStatic(typeof(SaveManager), "_instance", prevSave != null ? prevSave : null);
            }
        }

        private IngredientSO MakeIng(string id, string name)
        {
            var ing = ScriptableObject.CreateInstance<IngredientSO>();
            ing.ingredientID = id;
            ing.ingredientName = name;
            created.Add(ing);
            return ing;
        }

        private RecipeSO MakeSecretRecipe(string id, string name, CookingMethod method, int level, params (IngredientSO ing, int amt)[] reqs)
        {
            var r = ScriptableObject.CreateInstance<RecipeSO>();
            r.recipeID = id;
            r.recipeName = name;
            r.discoveryMode = RecipeDiscoveryMode.Experimentacion;
            r.experimentMethod = method;
            r.unlockLevel = level;
            r.minExperimentLevel = level;
            r.requiredStation = StationType.Horno;
            r.requiredIngredients = new List<IngredientRequirement>();
            foreach (var item in reqs)
                r.requiredIngredients.Add(new IngredientRequirement { ingredient = item.ing, amount = item.amt });
            created.Add(r);
            return r;
        }

        [Test]
        public void Comparar_YMensaJesSingularPlural()
        {
            var limon = MakeIng("ing_limon_t", "Limon");
            var papaya = MakeIng("ing_papaya_t", "Papaya");
            var azucar = MakeIng("ing_azucar_t", "Azucar");
            var tomate = MakeIng("ing_tomate_t", "Tomate");

            var receta2 = MakeSecretRecipe("rec_t2", "Dulce", CookingMethod.Cocido, 5, (limon, 1), (papaya, 1));
            var receta3 = MakeSecretRecipe("rec_t3", "Dulce Tres", CookingMethod.Cocido, 5, (limon, 1), (papaya, 1), (azucar, 1));

            // 1 acierto, falta 1 (singular)
            var comp1 = PistasExperimento.Comparar(
                new[] { new IngredientRequirement { ingredient = limon, amount = 1 } },
                receta2, CookingMethod.Cocido);
            Assert.AreEqual(1, comp1.ingredientesQueSiVan.Count);
            Assert.AreEqual(0, comp1.ingredientesQueNoVan.Count);
            Assert.AreEqual(1, comp1.faltantesDistintos);
            Assert.IsTrue(comp1.cantidadesDeAcertadosBien);
            Assert.IsTrue(comp1.tecnicaCorrecta);
            Assert.AreEqual("Limon va en esta receta. Te falta 1 ingrediente.", PistasExperimento.Mensaje(comp1));

            // 1 acierto, faltan 2 (plural)
            var compPlural = PistasExperimento.Comparar(
                new[] { new IngredientRequirement { ingredient = limon, amount = 1 } },
                receta3, CookingMethod.Cocido);
            Assert.AreEqual(2, compPlural.faltantesDistintos);
            Assert.AreEqual("Limon va en esta receta. Te faltan 2 ingredientes.", PistasExperimento.Mensaje(compPlural));

            // Tienes todo lo que lleva, pero sobra algo
            var compSobra = PistasExperimento.Comparar(
                new[]
                {
                    new IngredientRequirement { ingredient = limon, amount = 1 },
                    new IngredientRequirement { ingredient = papaya, amount = 1 },
                    new IngredientRequirement { ingredient = tomate, amount = 1 }
                },
                receta2, CookingMethod.Cocido);
            Assert.AreEqual("Tienes todo lo que lleva, pero sobra algo.", PistasExperimento.Mensaje(compSobra));

            // Ingredientes son esos, cambia la cantidad
            var compCantidad = PistasExperimento.Comparar(
                new[]
                {
                    new IngredientRequirement { ingredient = limon, amount = 2 },
                    new IngredientRequirement { ingredient = papaya, amount = 1 }
                },
                receta2, CookingMethod.Cocido);
            Assert.IsFalse(compCantidad.cantidadesDeAcertadosBien);
            Assert.AreEqual("Los ingredientes son esos, cambia la cantidad.", PistasExperimento.Mensaje(compCantidad));

            // Mezcla correcta, tecnica incorrecta
            var compTecnica = PistasExperimento.Comparar(
                new[]
                {
                    new IngredientRequirement { ingredient = limon, amount = 1 },
                    new IngredientRequirement { ingredient = papaya, amount = 1 }
                },
                receta2, CookingMethod.Asado);
            Assert.IsFalse(compTecnica.tecnicaCorrecta);
            Assert.AreEqual("La mezcla es correcta, pero no se cocina así.", PistasExperimento.Mensaje(compTecnica));

            // Nada va
            var compNada = PistasExperimento.Comparar(
                new[] { new IngredientRequirement { ingredient = tomate, amount = 1 } },
                receta2, CookingMethod.Cocido);
            Assert.AreEqual("Nada de esto va en esta receta.", PistasExperimento.Mensaje(compNada));
        }

        [Test]
        public void ElegirRecetaObjetivo_RespetaPaginaElegida_YDesempataPorRecipeID()
        {
            var a = MakeIng("ing_a", "A");
            var b = MakeIng("ing_b", "B");
            var r1 = MakeSecretRecipe("rec_b_id", "Receta B", CookingMethod.Cocido, 2, (a, 1), (b, 1));
            var r2 = MakeSecretRecipe("rec_a_id", "Receta A", CookingMethod.Cocido, 2, (a, 1), (b, 1));

            var oferta = new[] { new IngredientRequirement { ingredient = a, amount = 1 } };
            var sinPagina = PistasExperimento.ElegirRecetaObjetivo(new[] { r1, r2 }, oferta, null, 5, _ => false);
            Assert.AreSame(r2, sinPagina, "Debe desempatar por recipeID ascendente.");

            var conPagina = PistasExperimento.ElegirRecetaObjetivo(new[] { r1, r2 }, oferta, r1, 5, _ => false);
            Assert.AreSame(r1, conPagina, "Debe respetar la pagina elegida por el jugador.");
        }

        [Test]
        public void Repetido_YNivelBajo_NoGastan_YFallaGastaYDejaPista()
        {
            var ing = MakeIng("ing_rep", "Harina");
            var otro = MakeIng("ing_otro", "Sal");
            var receta = MakeSecretRecipe("rec_rep_test", "Pan Secreto", CookingMethod.Horneado, 5, (ing, 2), (otro, 1));
            recipeMgr.allRecipes.Add(receta);

            invMgr.AddItem("ing_rep", 5);
            invMgr.AddItem("ing_otro", 5);

            int eventos = 0;
            Action<ExperimentEvaluation> handler = _ => eventos++;
            RecipeExperimentService.OnExperimentResolved += handler;
            try
            {
                // Nivel bajo: no gasta
                saveMgr.CurrentSave.level = 2;
                InvokePrivate(progMgr, "HydrateFromSave", saveMgr.CurrentSave);
                var oferta = new List<IngredientRequirement> { new IngredientRequirement { ingredient = ing, amount = 1 } };
                var evalNivel = expService.TryExperiment(oferta, CookingMethod.Horneado, receta);
                Assert.IsFalse(evalNivel.consumed);
                Assert.AreEqual(5, invMgr.GetItemCount("ing_rep"));
                StringAssert.Contains("5", evalNivel.feedback);
                Assert.AreEqual(0, eventos);

                // Nivel suficiente, primera falla: gasta, da pista y guarda confirmados
                saveMgr.CurrentSave.level = 10;
                InvokePrivate(progMgr, "HydrateFromSave", saveMgr.CurrentSave);
                var evalFalla = expService.TryExperiment(oferta, CookingMethod.Horneado, receta);
                Assert.IsTrue(evalFalla.consumed);
                Assert.AreEqual(4, invMgr.GetItemCount("ing_rep"));
                StringAssert.Contains("Harina va en esta receta", evalFalla.feedback);
                Assert.AreEqual(1, eventos);

                // Repetido exacto: no gasta ni lanza evento
                var evalRep = expService.TryExperiment(oferta, CookingMethod.Horneado, receta);
                Assert.IsFalse(evalRep.consumed);
                Assert.AreEqual(4, invMgr.GetItemCount("ing_rep"));
                Assert.AreEqual("Esto ya lo probaste.", evalRep.feedback);
                Assert.AreEqual(1, eventos);
            }
            finally
            {
                RecipeExperimentService.OnExperimentResolved -= handler;
            }
        }

        [Test]
        public void GuardadoJsonUtility_PartidaViejaListasNulas_YTope40()
        {
            var entry = new RecipeExperimentSaveEntry { recipeID = "rec_save_test" };
            entry.AddConfirmedIngredient("ing_1");
            entry.AddDiscardedIngredient("ing_2");
            entry.AddDiscardedTechnique((int)CookingMethod.Frito);
            for (int i = 0; i < 45; i++)
                entry.AddTriedCombination("sig_" + i);

            Assert.AreEqual(40, entry.triedCombinations.Count, "Debe respetar el tope de 40 combinaciones.");
            Assert.IsFalse(entry.triedCombinations.Contains("sig_0"), "Debe botar las mas viejas.");
            Assert.IsTrue(entry.triedCombinations.Contains("sig_44"));

            saveMgr.CurrentSave.experimentRecords.Add(entry);
            string json = JsonUtility.ToJson(saveMgr.CurrentSave);
            var restored = JsonUtility.FromJson<SaveData>(json);
            Assert.IsNotNull(restored.experimentRecords);
            Assert.AreEqual(1, restored.experimentRecords.Count);
            CollectionAssert.Contains(restored.experimentRecords[0].confirmedIngredients, "ing_1");
            CollectionAssert.Contains(restored.experimentRecords[0].discardedIngredients, "ing_2");
            CollectionAssert.Contains(restored.experimentRecords[0].discardedTechniques, (int)CookingMethod.Frito);

            // Partida vieja sin los campos nuevos (simula listas nulas)
            var vieja = JsonUtility.FromJson<SaveData>("{\"experimentRecords\":[{\"recipeID\":\"rec_vieja\",\"attempts\":2}]}");
            vieja.experimentRecords[0].EnsureLists();
            Assert.IsNotNull(vieja.experimentRecords[0].confirmedIngredients);
            Assert.IsNotNull(vieja.experimentRecords[0].discardedIngredients);
            Assert.IsNotNull(vieja.experimentRecords[0].discardedTechniques);
            Assert.IsNotNull(vieja.experimentRecords[0].triedCombinations);
        }

        [Test]
        public void CuatroRecetasReales_SeDescubrenEnEquipoPermitido()
        {
            var casos = new (string recipeID, StationType station)[]
            {
                ("rec_dulce_papaya_elqui", StationType.Cocina),
                ("rec_churrasca_queso_cabra", StationType.Parrilla),
                ("rec_empanada_secreta_elqui", StationType.Horno),
                ("rec_cabrito_al_jugo", StationType.Cocina)
            };

            saveMgr.CurrentSave.level = 12;
            InvokePrivate(progMgr, "HydrateFromSave", saveMgr.CurrentSave);

            foreach (var c in casos)
            {
                var r = Resources.Load<RecipeSO>("Recipes/" + c.recipeID);
                Assert.IsNotNull(r, "Falta el asset " + c.recipeID);
                recipeMgr.allRecipes.Add(r);

                var stGo = new GameObject("Station_" + c.station);
                created.Add(stGo);
                var station = stGo.AddComponent<CookingStation>();
                station.stationType = c.station;

                var oferta = new List<IngredientRequirement>();
                foreach (var req in r.requiredIngredients)
                {
                    if (req == null || req.ingredient == null) continue;
                    invMgr.AddItem(req.ingredient.ingredientID, req.amount);
                    oferta.Add(new IngredientRequirement { ingredient = req.ingredient, amount = req.amount });
                }

                var res = expService.TryExperimentAtStation(oferta, r.experimentMethod, station, r);
                Assert.AreEqual(ExperimentOutcome.Descubierta, res.outcome, $"Debe descubrir {c.recipeID}: {res.feedback}");
                Assert.IsTrue(recipeMgr.IsRecipeUnlocked(c.recipeID));
            }
        }

        [Test]
        public void NombreReal_NoApareceAntesDeDescubrir_EnPantallaTelefonoNiMaestria()
        {
            var ing = MakeIng("ing_secreto_x", "Papa");
            var receta = MakeSecretRecipe("rec_oculta_nombre", "Secreto Delicioso", CookingMethod.Horneado, 2, (ing, 1));
            recipeMgr.allRecipes.Add(receta);

            // 1. Pantalla RecipeExperimentUI
            var stGo = new GameObject("Station_Horno_UI");
            created.Add(stGo);
            var station = stGo.AddComponent<CookingStation>();
            station.stationType = StationType.Horno;

            var expUI = AbrirExperimento(station);
            Assert.IsNotNull(expUI);
            expUI.SelectSecretPage(receta);
            var expTexts = expUI.GetComponentsInChildren<Text>(true);
            Assert.Greater(expTexts.Length, 0);
            foreach (var txt in expTexts)
                Assert.IsFalse(txt.text.Contains("Secreto Delicioso"), "RecipeExperimentUI no debe mostrar el nombre antes de descubrir.");

            // 2. Telefono Cuaderno de Secretos y Carta
            var phoneGo = new GameObject("SecTest_Phone");
            created.Add(phoneGo);
            var phone = phoneGo.AddComponent<PhoneUIController>();
            phone.EnsureUIBuilt();
            phone.ShowRecipeBookExperiment();
            var screenContent = typeof(PhoneUIController)
                .GetField("screenContent", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.GetValue(phone) as RectTransform;
            Assert.IsNotNull(screenContent);
            var phoneTexts = screenContent.GetComponentsInChildren<Text>(true);
            Assert.Greater(phoneTexts.Length, 0);
            foreach (var txt in phoneTexts)
                Assert.IsFalse(txt.text.Contains("Secreto Delicioso"), "El Cuaderno de Secretos no debe mostrar el nombre antes de descubrir.");

            phone.ShowDishMenu();
            foreach (var txt in screenContent.GetComponentsInChildren<Text>(true))
                Assert.IsFalse(txt.text.Contains("Secreto Delicioso"), "La Carta no debe mostrar el nombre antes de descubrir.");
            phone.ShowDishDetails(receta);
            foreach (var txt in screenContent.GetComponentsInChildren<Text>(true))
                Assert.IsFalse(txt.text.Contains("Secreto Delicioso"), "El detalle de la Carta no debe mostrar el nombre antes de descubrir.");
            InvokePrivate(phone, "OnDestroy");

            // 3. Maestria
            var mastery = RecipeMasteryUI.CreateFallbackModal();
            if (mastery != null)
            {
                mastery.SwitchTab(RecipeMasteryUI.MasteryTab.PistasDescubrimiento);
                Transform card = mastery.listContainer != null ? mastery.listContainer.Find("ClueCard_rec_oculta_nombre") : null;
                Assert.IsNotNull(card, "Debe existir la tarjeta de pista en Maestria.");
                Assert.AreEqual(170f, ((RectTransform)card).sizeDelta.y, 0.01f);
                var iconImg = card.Find("Icon")?.GetComponent<Image>();
                Assert.IsNotNull(iconImg);
                Assert.AreEqual(new Color(0.10f, 0.08f, 0.08f, 0.92f), iconImg.color);
                bool foundHornear = false;
                bool foundHorno = false;
                foreach (var txt in card.GetComponentsInChildren<Text>(true))
                {
                    Assert.IsFalse(txt.text.Contains("Secreto Delicioso"), "Maestria no debe mostrar el nombre mientras siga secreta.");
                    if (txt.text.Contains("Hornear")) foundHornear = true;
                    if (txt.text.Contains("Horno")) foundHorno = true;
                }
                Assert.IsTrue(foundHornear, "La tecnica debe mostrarse en espanol normal (Hornear).");
                Assert.IsTrue(foundHorno, "La estacion debe mostrarse en espanol normal (Horno).");
                mastery.Close();
                UnityEngine.Object.DestroyImmediate(mastery.gameObject);
            }
        }

        private static T GetStatic<T>(Type type, string member) where T : class
        {
            var f = type.GetField(member, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (f != null) return f.GetValue(null) as T;
            var p = type.GetProperty(member, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            return p != null ? p.GetValue(null) as T : null;
        }

        private static void SetStatic(Type type, string member, object value)
        {
            var f = type.GetField(member, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (f != null) { f.SetValue(null, value); return; }
            var p = type.GetProperty(member, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (p != null && p.SetMethod != null) p.SetValue(null, value);
        }

        private static void SetInstanceField(object target, string member, object value)
        {
            var p = target.GetType().GetProperty(member, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (p != null && p.SetMethod != null) { p.SetValue(target, value); return; }
            var f = target.GetType().GetField(member, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (f != null) f.SetValue(target, value);
        }

        private static void InvokePrivate(object target, string method, params object[] args)
        {
            var m = target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (m != null) m.Invoke(target, args);
        }

        private RecipeExperimentUI AbrirExperimento(Component station)
        {
            RecipeExperimentUI.OpenForStation(station);
            RecipeExperimentUI ui = GetStatic<RecipeExperimentUI>(typeof(RecipeExperimentUI), "instance");
            if (ui == null)
            {
                var all = Resources.FindObjectsOfTypeAll<RecipeExperimentUI>();
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i] != null && all[i].gameObject.scene.IsValid())
                    {
                        ui = all[i];
                        break;
                    }
                }
            }
            if (ui == null)
            {
                var canvasGo = GameObject.Find("RecipeExperimentCanvas");
                if (canvasGo != null) ui = canvasGo.GetComponent<RecipeExperimentUI>();
            }
            Assert.IsNotNull(ui, "No se encontro RecipeExperimentUI despues de OpenForStation.");
            if (!created.Contains(ui.gameObject))
                created.Add(ui.gameObject);
            if (RecipeExperimentUI.Instance == null)
                InvokePrivate(ui, "Awake");
            ui.InitStation(station);
            return ui;
        }

        [Test]
        public void UI_Bandeja8Casillas_RetratoCentrado_YProbarApagadoVisible()
        {
            var ing = MakeIng("ing_ui_test", "Queso");
            var receta = MakeSecretRecipe("rec_ui_test", "Queso Asado", CookingMethod.Horneado, 2, (ing, 1));
            recipeMgr.allRecipes.Add(receta);

            var stGo = new GameObject("Station_Horno_Vista");
            created.Add(stGo);
            var station = stGo.AddComponent<CookingStation>();
            station.stationType = StationType.Horno;

            var expUI = AbrirExperimento(station);
            Assert.IsNotNull(expUI);

            var trayItems = expUI.transform.Find("ExperimentComposition/CenterStage/TrayItems");
            Assert.IsNotNull(trayItems);
            Assert.AreEqual(8, trayItems.childCount, "MixTray debe mostrar siempre 8 casillas.");
            var grid = trayItems.GetComponent<GridLayoutGroup>();
            Assert.IsNotNull(grid);
            Assert.GreaterOrEqual(grid.cellSize.x, 44f);
            Assert.GreaterOrEqual(grid.cellSize.y, 44f);

            var emptyPrompt = expUI.transform.Find("ExperimentComposition/CenterStage/MixTray/TrayEmptyPrompt") as RectTransform;
            Assert.IsNotNull(emptyPrompt);
            Assert.IsTrue(emptyPrompt.gameObject.activeSelf);

            var countBadge = expUI.transform.Find("ExperimentComposition/CenterStage/TrayCountBadge") as RectTransform;
            Assert.IsNotNull(countBadge);
            Assert.Less(countBadge.anchoredPosition.y + countBadge.sizeDelta.y * 0.5f, 209f, "El contador debe quedar debajo del marco dorado.");
            Assert.Greater(countBadge.anchoredPosition.y - countBadge.sizeDelta.y * 0.5f, 171f, "El contador no debe tocar las casillas.");
            Assert.Greater(countBadge.anchoredPosition.x - countBadge.sizeDelta.x * 0.5f, emptyPrompt.anchoredPosition.x + emptyPrompt.sizeDelta.x * 0.5f, "El contador no debe tocar el texto de la bandeja.");

            var portrait = expUI.transform.Find("ExperimentComposition/Guide/PortraitMask/Portrait") as RectTransform;
            Assert.IsNotNull(portrait);
            Assert.AreEqual(new Vector2(36f, -36f), portrait.anchoredPosition);
            Assert.AreEqual(new Vector2(76f, 76f), portrait.sizeDelta);

            var btnTry = expUI.transform.Find("ExperimentComposition/CenterStage/BtnTry")?.GetComponent<Button>();
            Assert.IsNotNull(btnTry);
            Assert.IsFalse(btnTry.interactable);
            Assert.AreEqual(Color.white, btnTry.colors.disabledColor);
            Assert.AreEqual(1f, btnTry.GetComponent<Image>().color.a, 0.01f);
        }
    }
}
#endif
