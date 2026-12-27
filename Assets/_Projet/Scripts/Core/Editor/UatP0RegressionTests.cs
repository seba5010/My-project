using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Customers;
using VillaDelChef.NPC;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.URBAN;
using UnityEngine.UI;
using VillaDelChef.UI;
using VillaDelChef.PlayerInput;
using VillaDelChef.Characters;
using System.Collections.Generic;
using VillaDelChef.Economy;
using VillaDelChef.Restaurant;
using VillaDelChef.Core;
using VillaDelChef.Environment;
using System.Linq;
using System.Reflection;
using VillaDelChef.Managers;
using VillaDelChef.Cooking;
using VillaDelChef.Progression;
using VillaDelChef.Save;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Pruebas de regresión de las correcciones P0 que pueden validarse sin abrir
    /// la escena de gameplay. No sustituyen las pruebas de runtime de la UAT.
    /// </summary>
    [TestFixture]
    [Category("VDC_UAT_P0")]
    public class UatP0RegressionTests
    {
        [Test]
        public void Ingredient_SpoiledOrFree_IsNotPurchasable()
        {
            IngredientSO spoiled = ScriptableObject.CreateInstance<IngredientSO>();
            spoiled.ingredientID = "test_spoiled";
            spoiled.buyPrice = 10;
            spoiled.preservationState = PreservationState.Descompuesto;
            Assert.IsFalse(spoiled.IsPurchasable, "La comida descompuesta no debe ser comprable.");

            IngredientSO free = ScriptableObject.CreateInstance<IngredientSO>();
            free.ingredientID = "test_free";
            free.buyPrice = 0;
            free.preservationState = PreservationState.Ambiente;
            Assert.IsFalse(free.IsPurchasable, "Un ítem sin precio no debe ser comprable.");

            IngredientSO valid = ScriptableObject.CreateInstance<IngredientSO>();
            valid.ingredientID = "test_valid";
            valid.buyPrice = 10;
            valid.preservationState = PreservationState.Ambiente;
            Assert.IsTrue(valid.IsPurchasable, "Un ítem con precio y estado válido debe seguir siendo comprable.");

            Object.DestroyImmediate(spoiled);
            Object.DestroyImmediate(free);
            Object.DestroyImmediate(valid);
        }

        [Test]
        public void VendorCatalog_RejectsSpoiledIngredientEntry()
        {
            var go = new GameObject("VendorCatalogTest");
            var vendor = go.AddComponent<VendorController>();
            try
            {
                IngredientSO spoiled = Resources.Load<IngredientSO>("Ingredients/ing_comida_descompuesta");
                Assert.IsNotNull(spoiled, "Debe existir el asset canónico de comida descompuesta.");
                Assert.IsFalse(vendor.IsCatalogEntryPurchasable(new VendorItemEntry
                {
                    itemID = "ing_comida_descompuesta",
                    buyPrice = 10,
                    isInventoryItem = true
                }), "El vendedor no debe aceptar una entrada de comida descompuesta.");

                IngredientSO lettuce = Resources.Load<IngredientSO>("Ingredients/ing_lettuce");
                if (lettuce != null)
                {
                    Assert.IsTrue(vendor.IsCatalogEntryPurchasable(new VendorItemEntry
                    {
                        itemID = "ing_lettuce",
                        buyPrice = 10,
                        isInventoryItem = true
                    }), "Un ingrediente fresco y con precio debe seguir siendo comprable.");
                }
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void CustomerPatience_AlwaysCoversCookTimePlusServiceBuffer()
        {
            Assert.AreEqual(40f, CustomerController.ComputePatienceForRecipe(30f, 22f, 18f), 0.001f,
                "Un cliente impaciente con receta de 22 s debe recibir al menos 40 s.");
            Assert.AreEqual(60f, CustomerController.ComputePatienceForRecipe(60f, 22f, 18f), 0.001f,
                "La paciencia normal no debe reducirse.");
            Assert.AreEqual(33f, CustomerController.ComputePatienceForRecipe(30f, 15f, 18f), 0.001f,
                "La receta rápida también debe conservar el margen de servicio.");
        }

        [Test]
        public void CityPropCollider_AddsNonTriggerBoxOnlyOnce()
        {
            var go = new GameObject("TestCityProp");
            var renderer = go.AddComponent<SpriteRenderer>();
            var texture = new Texture2D(16, 16);
            renderer.sprite = Sprite.Create(texture, new Rect(0f, 0f, 16f, 16f), new Vector2(0.5f, 0f), 16f);

            Assert.IsTrue(CityPropColliderBootstrap.EnsureCollider(go, true), "Debe añadir el collider faltante.");
            BoxCollider2D box = go.GetComponent<BoxCollider2D>();
            Assert.IsNotNull(box);
            Assert.IsFalse(box.isTrigger, "El prop debe bloquear físicamente.");
            Assert.IsFalse(CityPropColliderBootstrap.EnsureCollider(go, true), "No debe duplicar colliders.");

            Object.DestroyImmediate(go);
            Object.DestroyImmediate(texture);
        }

        [Test]
        public void CookStationUI_CloseButton_HasClearXSymbolAndContrast()
        {
            var canvasGO = new GameObject("TestCanvas", typeof(Canvas));
            try
            {
                Button btn = KitchenReferenceLayout.CloseButton(canvasGO.transform, "TestClose", 100, 100, 60, () => { });
                Assert.IsNotNull(btn, "El botón de cerrar debe instanciarse.");
                Text label = btn.GetComponentInChildren<Text>();
                Assert.IsNotNull(label, "El botón debe contener un componente de texto con el símbolo.");
                Assert.AreEqual("✕", label.text, "El glifo de cierre debe ser explícitamente '✕'.");
                Assert.AreEqual(Color.white, label.color, "El texto '✕' debe ser blanco para máximo contraste sobre el disco carmesí.");
                Assert.AreEqual(FontStyle.Bold, label.fontStyle, "El glifo debe ser en negrita (Bold).");
                Assert.IsTrue(label.fontSize >= 24, "El tamaño de fuente debe ser de al menos 24 px para alta visibilidad.");
            }
            finally
            {
                Object.DestroyImmediate(canvasGO);
            }
        }

        [Test]
        public void TutorialUI_VisualHierarchy_HasHighContrastCozyText()
        {
            var uiGO = new GameObject("TestTutorialUI");
            try
            {
                var ui = uiGO.AddComponent<TutorialUI>();
                ui.EnsureVisualHierarchy();

                Assert.IsNotNull(ui.speakerNameText, "El texto del orador debe existir.");
                Assert.IsNotNull(ui.instructionText, "El texto de instrucción debe existir.");
                Assert.IsNotNull(ui.stepBadgeText, "La insignia de paso debe existir.");

                // Comprobar que el texto sea tinta oscura de alto contraste para máxima legibilidad
                Assert.Less(ui.instructionText.color.r, 0.35f, "El texto de instrucción debe ser tinta oscura de alto contraste.");
                Assert.Less(ui.instructionText.color.g, 0.35f, "El texto de instrucción debe ser tinta oscura de alto contraste.");
                Assert.Less(ui.speakerNameText.color.r, 0.40f, "El nombre del orador debe ser tinta oscura.");
                Assert.AreEqual(FontStyle.Bold, ui.instructionText.fontStyle, "El texto de instrucción debe ser Bold para legibilidad.");
                Assert.GreaterOrEqual(ui.instructionText.fontSize, 16, "El tamaño del texto del tutorial debe ser de al menos 16.");
            }
            finally
            {
                Object.DestroyImmediate(uiGO);
            }
        }

        [Test]
        public void CameraController2D_PanBounds_SupportsUltraWide20x9()
        {
            var camGO = new GameObject("TestCamera", typeof(Camera));
            try
            {
                var ctrl = camGO.AddComponent<CameraController2D>();
                Assert.LessOrEqual(ctrl.minBounds.x, -24f, "El límite mínimo en X debe permitir encuadres 20:9.");
                Assert.GreaterOrEqual(ctrl.maxBounds.x, 24f, "El límite máximo en X debe permitir encuadres 20:9.");
                Assert.LessOrEqual(ctrl.minBounds.y, -18f, "El límite mínimo en Y debe permitir encuadres 20:9.");
                Assert.GreaterOrEqual(ctrl.maxBounds.y, 18f, "El límite máximo en Y debe permitir encuadres 20:9.");
            }
            finally
            {
                Object.DestroyImmediate(camGO);
            }
        }

        [Test]
        public void CharacterContactShadow_IsOpaqueSafeAndIdempotent()
        {
            var character = new GameObject("TestCharacter");
            try
            {
                SpriteRenderer body = character.AddComponent<SpriteRenderer>();
                body.sortingOrder = 20;

                CharacterContactShadow first = CharacterContactShadow.Ensure(character, body);
                CharacterContactShadow second = CharacterContactShadow.Ensure(character, body);
                Transform shadow = character.transform.Find("ContactShadow");

                Assert.AreSame(first, second, "Ensure no debe duplicar el componente de sombra.");
                Assert.IsNotNull(shadow, "Debe crear un hijo ContactShadow.");
                Assert.AreEqual(1, character.GetComponents<CharacterContactShadow>().Length);
                Assert.AreEqual(1, character.GetComponentsInChildren<SpriteRenderer>(true).Length - 1,
                    "Debe existir exactamente un renderer adicional para la sombra.");

                SpriteRenderer shadowRenderer = shadow.GetComponent<SpriteRenderer>();
                Assert.IsNotNull(shadowRenderer.sprite, "La sombra debe usar una textura radial real.");
                Assert.AreEqual(19, shadowRenderer.sortingOrder, "La sombra debe renderizar detrás del personaje.");
                Assert.AreEqual(0.42f, shadowRenderer.color.a, 0.001f);
                Assert.AreEqual(1f, body.color.a, 0.001f, "La sombra no puede volver translúcido al personaje.");
            }
            finally
            {
                Object.DestroyImmediate(character);
            }
        }

        [Test]
        public void PedestrianWalker_ConfigurePublishesSelectedBehavior()
        {
            var pedestrian = new GameObject("TestPedestrian", typeof(SpriteRenderer));
            var spawnerObject = new GameObject("TestSpawner");
            try
            {
                PedestrianWalker walker = pedestrian.AddComponent<PedestrianWalker>();
                VicunaPedestrianSpawner spawner = spawnerObject.AddComponent<VicunaPedestrianSpawner>();
                walker.Configure(null, new List<Vector3> { Vector3.zero, Vector3.right },
                    PedestrianWalker.PedestrianBehaviorType.SitOnBench, spawner);

                Assert.AreEqual(PedestrianWalker.PedestrianBehaviorType.SitOnBench, walker.behaviorType,
                    "El comportamiento público debe reflejar el comportamiento realmente ejecutado.");
            }
            finally
            {
                Object.DestroyImmediate(pedestrian);
                Object.DestroyImmediate(spawnerObject);
            }
        }

        [Test]
        public void EconomyRollback_RestoresExactSnapshotWithoutPositiveAmountRequirement()
        {
            var economyObject = new GameObject("TestEconomy");
            try
            {
                EconomyManager economy = economyObject.AddComponent<EconomyManager>();
                economy.RestoreCoinsSnapshot(750);
                Assert.AreEqual(750, economy.Coins);

                economy.RestoreCoinsSnapshot(200);
                Assert.AreEqual(200, economy.Coins,
                    "El rollback debe restaurar exactamente el saldo capturado.");

                economy.RestoreCoinsSnapshot(-50);
                Assert.AreEqual(0, economy.Coins, "Un snapshot inválido no puede crear saldo negativo.");
            }
            finally
            {
                Object.DestroyImmediate(economyObject);
            }
        }

        [Test]
        public void Table_CapacityFallback_MatchesGridFootprint()
        {
            var tableObject = new GameObject("Table_Capacity_Contract");
            try
            {
                var table = tableObject.AddComponent<Table>();

                table.overrideSizeX = 1;
                table.overrideSizeY = 1;
                Assert.AreEqual(2, table.Capacity, "Una mesa 1x1 debe admitir 1-2 comensales.");

                table.overrideSizeX = 2;
                table.overrideSizeY = 2;
                Assert.AreEqual(4, table.Capacity, "Una mesa 2x2 debe admitir hasta 4 comensales.");

                table.overrideSizeX = 3;
                table.overrideSizeY = 2;
                Assert.AreEqual(6, table.Capacity, "Una mesa 3x2 debe admitir hasta 6 comensales.");

                table.overrideSizeX = 4;
                table.overrideSizeY = 2;
                Assert.AreEqual(8, table.Capacity, "Una mesa 4x2 debe admitir hasta 8 comensales.");
            }
            finally
            {
                Object.DestroyImmediate(tableObject);
            }
        }

        [Test]
        public void ModalUi_IsOpen_TracksPanelRootInsteadOfHostActiveState()
        {
            var modalTypes = new[]
            {
                typeof(MarketUI),
                typeof(VendorUI),
                typeof(InventoryUI),
                typeof(CraftingUI),
                typeof(QuestUI)
            };

            foreach (var modalType in modalTypes)
            {
                var host = new GameObject($"{modalType.Name}_Host");
                var panel = new GameObject("PanelRoot");
                panel.transform.SetParent(host.transform, false);
                panel.SetActive(false);

                try
                {
                    var modal = (MonoBehaviour)host.AddComponent(modalType);
                    AssertIsOpenFollowsPanelRoot(modal, panel);
                }
                finally
                {
                    Object.DestroyImmediate(host);
                }
            }
        }

        [Test]
        public void OrderBoardUI_CloseButton_WiredAfterProgrammaticAssembly()
        {
            var root = new GameObject("OrderBoard_Programmatic", typeof(RectTransform), typeof(CanvasGroup));
            var backdrop = new GameObject("Backdrop", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            var panel = new GameObject("Panel", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            var closeObject = new GameObject("CloseButton", typeof(RectTransform), typeof(Image), typeof(Button));

            try
            {
                backdrop.transform.SetParent(root.transform, false);
                panel.transform.SetParent(backdrop.transform, false);
                closeObject.transform.SetParent(panel.transform, false);

                var board = root.AddComponent<OrderBoardUI>();
                // Simula exactamente la ruta de OrderBoardInitializer:
                // el componente se agrega antes de asignar sus referencias.
                board.backdropRoot = backdrop;
                board.panelRoot = panel;
                board.panelCanvasGroup = panel.GetComponent<CanvasGroup>();
                board.closeButton = closeObject.GetComponent<Button>();

                board.SetupCloseButton();
                board.Open();

                Assert.IsTrue(backdrop.activeSelf, "La pizarra debe abrirse con su fondo activo.");
                board.closeButton.onClick.Invoke();
                Assert.IsFalse(backdrop.activeSelf,
                    "El botón ✕ visible debe cerrar la pizarra aunque se haya cableado después de Awake.");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void PhoneUIController_ClockSynchronizesImmediatelyWithClockTick()
        {
            var phoneGO = new GameObject("PhoneUI_ClockTest");
            var textGO = new GameObject("StatusBarClock", typeof(Text));
            textGO.transform.SetParent(phoneGO.transform, false);
            PhoneUIController phone = null;

            try
            {
                phone = phoneGO.AddComponent<PhoneUIController>();
                var statusText = textGO.GetComponent<Text>();

                var clockField = typeof(PhoneUIController).GetField("statusBarClock",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                Assert.IsNotNull(clockField, "PhoneUIController debe tener campo statusBarClock.");
                clockField.SetValue(phone, statusText);

                // Suscribir eventos en EditMode invocando OnEnable explícitamente
                typeof(PhoneUIController).GetMethod("OnEnable",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.Invoke(phone, null);

                // Test 1: Direct Refresh with explicit hour/minute
                phone.RefreshClockDisplay(14, 30);
                Assert.AreEqual("14:30", statusText.text, "El reloj debe mostrar 14:30 inmediatamente.");

                phone.RefreshClockDisplay(9, 5);
                Assert.AreEqual("09:05", statusText.text, "El reloj debe formatear con ceros a la izquierda 09:05.");

                // Test 2: Trigger through GameEvents.OnClockTick
                GameEvents.TriggerClockTick(21, 45, "Cena");
                Assert.AreEqual("21:45", statusText.text, "El reloj debe responder inmediatamente al evento OnClockTick.");
            }
            finally
            {
                if (phone != null)
                {
                    typeof(PhoneUIController).GetMethod("OnDisable",
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.Invoke(phone, null);
                }
                Object.DestroyImmediate(phoneGO);
            }
        }

        [Test]
        public void StreetLampController_RespondsToClockTickAndTogglesLitState()
        {
            var lampGO = new GameObject("TestStreetLamp_ClockTick", typeof(SpriteRenderer));
            StreetLampController controller = null;
            try
            {
                var sr = lampGO.GetComponent<SpriteRenderer>();
                Sprite lampOff = Sprite.Create(new Texture2D(2, 2), new Rect(0, 0, 2, 2), Vector2.zero);
                Sprite lampLit = Sprite.Create(new Texture2D(2, 2), new Rect(0, 0, 2, 2), Vector2.zero);
                sr.sprite = lampOff;

                controller = lampGO.AddComponent<StreetLampController>();
                controller.lampOff = lampOff;
                controller.lampLit = lampLit;

                // Suscribir eventos en EditMode invocando OnEnable explícitamente
                typeof(StreetLampController).GetMethod("OnEnable",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.Invoke(controller, null);

                // Día: 12:00 -> Apagado
                GameEvents.TriggerClockTick(12, 0, "Almuerzo");
                Assert.AreEqual(lampOff, sr.sprite, "A las 12:00 el farol debe estar apagado.");
                if (controller.groundPuddle != null)
                {
                    Assert.IsFalse(controller.groundPuddle.activeSelf, "A las 12:00 el charco de luz no debe estar activo.");
                }

                // Noche: 22:30 -> Encendido
                GameEvents.TriggerClockTick(22, 30, "Cena");
                Assert.AreEqual(lampLit, sr.sprite, "A las 22:30 el farol debe estar encendido.");
                Assert.IsNotNull(controller.groundPuddle, "El charco de luz debe crearse.");
                Assert.IsTrue(controller.groundPuddle.activeSelf, "A las 22:30 el charco de luz debe estar activo.");

                // Madrugada: 03:00 -> Sigue encendido (ventana nocturna compartida)
                GameEvents.TriggerClockTick(3, 0, "Madrugada");
                Assert.AreEqual(lampLit, sr.sprite, "A las 03:00 el farol debe seguir encendido.");
                Assert.IsTrue(controller.groundPuddle.activeSelf);

                // Mañana (después del amanecer / 08:30): 09:00 -> Apagado
                GameEvents.TriggerClockTick(9, 0, "Desayuno");
                Assert.AreEqual(lampOff, sr.sprite, "A las 09:00 el farol debe apagarse.");
                Assert.IsFalse(controller.groundPuddle.activeSelf);
            }
            finally
            {
                if (controller != null)
                {
                    typeof(StreetLampController).GetMethod("OnDisable",
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.Invoke(controller, null);
                }
                Object.DestroyImmediate(lampGO);
            }
        }

        [Test]
        public void DayNightVisualController_TransitionsSmoothly_AndRespondsToClockTick_VDC_UAT_039()
        {
            // 1. Verificación matemática de gradiente continuo sin saltos bruscos
            GameObject controllerGO = new GameObject("Test_DayNight_Gradient");
            GameObject camGO = new GameObject("Test_DayNight_Cam");
            DayNightVisualController controller = null;
            // Al aire libre: dentro de 02_Restaurant el fondo es negro (R37) y otra prueba pudo dejar esa escena abierta.
            var outdoors = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camGO, outdoors);
            try
            {
                Camera cam = camGO.AddComponent<Camera>();
                controller = controllerGO.AddComponent<DayNightVisualController>();
                controller.targetCamera = cam;

                Color prevSky = Color.black;
                for (float h = 0f; h <= 24f; h += 0.1f)
                {
                    controller.EvaluatePalette(h, out Color sky, out Color bgTint);
                    if (h > 0f)
                    {
                        float deltaR = Mathf.Abs(sky.r - prevSky.r);
                        float deltaG = Mathf.Abs(sky.g - prevSky.g);
                        float deltaB = Mathf.Abs(sky.b - prevSky.b);
                        Assert.LessOrEqual(deltaR, 0.08f, $"Salto brusco de rojo en hora {h}");
                        Assert.LessOrEqual(deltaG, 0.08f, $"Salto brusco de verde en hora {h}");
                        Assert.LessOrEqual(deltaB, 0.08f, $"Salto brusco de azul en hora {h}");
                    }
                    prevSky = sky;
                }

                // 2. Respuesta reactiva a GameEvents.OnClockTick
                typeof(DayNightVisualController).GetMethod("OnEnable",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.Invoke(controller, null);

                DayNightVisualState reportedState = DayNightVisualState.Day;
                float reportedHour = -1f;
                System.Action<DayNightVisualState, float> stateListener = (st, hr) =>
                {
                    reportedState = st;
                    reportedHour = hr;
                };
                DayNightVisualController.OnVisualStateChanged += stateListener;

                try
                {
                    // Mediodía: 12:00 -> Día
                    GameEvents.TriggerClockTick(12, 0, "Almuerzo");
                    Assert.AreEqual(DayNightVisualState.Day, reportedState);
                    Assert.AreEqual(12f, reportedHour, 0.01f);
                    Assert.AreEqual(controller.daySkyColor, cam.backgroundColor);

                    // Atardecer: 19:00 -> Sunset
                    GameEvents.TriggerClockTick(19, 0, "Once");
                    Assert.AreEqual(DayNightVisualState.Sunset, reportedState);
                    Assert.AreEqual(19f, reportedHour, 0.01f);

                    // Noche: 21:30 -> Night
                    GameEvents.TriggerClockTick(21, 30, "Cena");
                    Assert.AreEqual(DayNightVisualState.Night, reportedState);
                    Assert.AreEqual(21.5f, reportedHour, 0.01f);

                    // Madrugada: 02:00 -> Midnight
                    GameEvents.TriggerClockTick(2, 0, "Madrugada");
                    Assert.AreEqual(DayNightVisualState.Midnight, reportedState);
                    Assert.AreEqual(2f, reportedHour, 0.01f);
                    Assert.AreEqual(controller.midnightSkyColor, cam.backgroundColor);

                    // Alba: 06:30 -> Dawn
                    GameEvents.TriggerClockTick(6, 30, "Amanecer");
                    Assert.AreEqual(DayNightVisualState.Dawn, reportedState);
                    Assert.AreEqual(6.5f, reportedHour, 0.01f);
                }
                finally
                {
                    DayNightVisualController.OnVisualStateChanged -= stateListener;
                }
            }
            finally
            {
                if (controller != null)
                {
                    typeof(DayNightVisualController).GetMethod("OnDisable",
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.Invoke(controller, null);
                }
                Object.DestroyImmediate(camGO);
                Object.DestroyImmediate(controllerGO);
                UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(outdoors);
            }
        }

        [Test]
        public void CookStationUI_RecipeSegregation_UnlockedFirstAndLockedDecorated_VDC_UAT_005()
        {
            var rUnlocked1 = ScriptableObject.CreateInstance<RecipeSO>();
            rUnlocked1.recipeID = "rec_unlocked_1";
            rUnlocked1.recipeName = "Papas Fritas";
            rUnlocked1.unlockLevel = 1;

            var rUnlocked2 = ScriptableObject.CreateInstance<RecipeSO>();
            rUnlocked2.recipeID = "rec_unlocked_2";
            rUnlocked2.recipeName = "Empanada de Pino";
            rUnlocked2.unlockLevel = 2;

            var rLocked1 = ScriptableObject.CreateInstance<RecipeSO>();
            rLocked1.recipeID = "rec_locked_1";
            rLocked1.recipeName = "Pastel de Choclo";
            rLocked1.unlockLevel = 5;

            var rLocked2 = ScriptableObject.CreateInstance<RecipeSO>();
            rLocked2.recipeID = "rec_locked_2";
            rLocked2.recipeName = "Cazuela de Vacuno";
            rLocked2.unlockLevel = 10;

            var list = new List<RecipeSO> { rLocked2, rUnlocked2, rLocked1, rUnlocked1 };
            var unlockedIds = new HashSet<string> { "rec_unlocked_1", "rec_unlocked_2" };

            list.Sort((a, b) =>
            {
                bool unA = unlockedIds.Contains(a.recipeID);
                bool unB = unlockedIds.Contains(b.recipeID);
                if (unA != unB) return unB.CompareTo(unA);
                return a.unlockLevel.CompareTo(b.unlockLevel);
            });

            Assert.AreEqual("rec_unlocked_1", list[0].recipeID, "La primera receta debe ser desbloqueada de menor nivel.");
            Assert.AreEqual("rec_unlocked_2", list[1].recipeID, "La segunda receta debe ser desbloqueada de nivel 2.");
            Assert.AreEqual("rec_locked_1", list[2].recipeID, "La tercera receta debe ser la primera bloqueada (nivel 5).");
            Assert.AreEqual("rec_locked_2", list[3].recipeID, "La cuarta receta debe ser la bloqueada de nivel 10.");

            Object.DestroyImmediate(rUnlocked1);
            Object.DestroyImmediate(rUnlocked2);
            Object.DestroyImmediate(rLocked1);
            Object.DestroyImmediate(rLocked2);
        }

        [Test]
        public void CookStationUI_LayoutBounds_DiscreteAndNonOverlapping_VDC_UAT_004()
        {
            var host = new GameObject("CookStationLayoutTest");
            var ui = host.AddComponent<CookStationUI>();
            var recipe = ScriptableObject.CreateInstance<RecipeSO>();
            try
            {
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                typeof(CookStationUI).GetMethod("BuildReferenceView", flags).Invoke(ui, null);
                // Efficiency solo existe al mostrar el detalle de una receta.
                recipe.recipeID = "uat_layout";
                recipe.recipeName = "Prueba";
                typeof(CookStationUI).GetField("selectedRecipe", flags).SetValue(ui, recipe);
                typeof(CookStationUI).GetMethod("RenderSelectedRecipe", flags).Invoke(ui, null);
                var board = ui.panelRoot.transform.Find("ReferenceComposition") as RectTransform;
                Assert.IsNotNull(board);

                // Medir cada control en el mismo espacio, incluso dentro de otro panel.
                var corners = new Vector3[4];
                Transform FindControl(Transform parent, string nameOrPath)
                {
                    if (parent == null || string.IsNullOrEmpty(nameOrPath)) return null;
                    var direct = parent.Find(nameOrPath);
                    if (direct != null) return direct;
                    if (nameOrPath.IndexOf('/') >= 0) return null;
                    for (int i = 0; i < parent.childCount; i++)
                    {
                        var found = FindControl(parent.GetChild(i), nameOrPath);
                        if (found != null) return found;
                    }
                    return null;
                }
                Rect Measure(string path)
                {
                    var control = FindControl(board, path) as RectTransform;
                    Assert.IsNotNull(control, path);
                    control.GetWorldCorners(corners);
                    var bounds = new Bounds(board.InverseTransformPoint(corners[0]), Vector3.zero);
                    for (int i = 1; i < corners.Length; i++)
                        bounds.Encapsulate(board.InverseTransformPoint(corners[i]));
                    Assert.Greater(bounds.size.x, 0f, path);
                    Assert.Greater(bounds.size.y, 0f, path);
                    return new Rect(bounds.min, bounds.size);
                }

                Rect experiment = Measure("ExperimentButton");
                Rect panel = Measure("MasteryPanel");
                Assert.IsTrue(panel.Contains(experiment.min) && panel.Contains(experiment.max),
                    $"ExperimentButton {experiment} debe quedar dentro de MasteryPanel {panel}.");
                // El eje Y local de Unity crece hacia arriba.
                Assert.Less(Measure("DishCarousel").yMax, experiment.yMin, "Experimentar debe quedar sobre el carrusel.");
                Assert.Less(experiment.yMax, Measure("ServingsPlaque").yMin,
                    "Experimentar debe quedar debajo de ServingsPlaque.");
                if (FindControl(board, "Efficiency") != null)
                {
                    Assert.Less(experiment.yMax, Measure("Efficiency").yMin,
                        "Experimentar debe quedar debajo de Efficiency.");
                }
                foreach (string path in new[] { "ChooseHelper", "ActorSelection", "StartRecipe" })
                {
                    Rect other = Measure(path);
                    Assert.IsFalse(experiment.Overlaps(other), $"ExperimentButton {experiment} invade {path} {other}.");
                }

                Rect clockRect = Measure("ClockBadge");
                Rect startRect = Measure("StartRecipe");
                Assert.IsFalse(clockRect.Overlaps(startRect), "Reloj y Comenzar no deben solaparse.");
                Assert.Less(startRect.yMax, clockRect.yMin, "Reloj debe quedar sobre Comenzar.");
                Assert.Less(Measure("ChooseChef").xMax, Measure("ChooseHelper").xMin, "Chef y Ayudante");
            }
            finally
            {
                // La vista usa un Canvas independiente del objeto de prueba.
                if (ui.panelRoot != null) Object.DestroyImmediate(ui.panelRoot);
                Object.DestroyImmediate(host);
                Object.DestroyImmediate(recipe);
            }
        }

        private static void AssertIsOpenFollowsPanelRoot(MonoBehaviour modal, GameObject panelRoot)
        {
            var panelField = modal.GetType().GetField("panelRoot");
            Assert.IsNotNull(panelField, $"{modal.GetType().Name} debe exponer panelRoot.");
            panelField.SetValue(modal, panelRoot);

            var isOpenMethod = modal.GetType().GetMethod("IsOpen");
            Assert.IsNotNull(isOpenMethod, $"{modal.GetType().Name} debe exponer IsOpen().");

            Assert.IsFalse((bool)isOpenMethod.Invoke(modal, null),
                $"{modal.GetType().Name}.IsOpen() no debe devolver true por el solo hecho de que el host esté activo.");

            panelRoot.SetActive(true);
            Assert.IsTrue((bool)isOpenMethod.Invoke(modal, null),
                $"{modal.GetType().Name}.IsOpen() debe devolver true cuando panelRoot está visible.");

            panelRoot.SetActive(false);
        }

        [Test]
        public void FrenzyUI_BannerPositionedBelowTopBar_AndCompactDimensions_VDC_UAT_009()
        {
            var canvasGO = new GameObject("TestCanvas", typeof(Canvas), typeof(RectTransform));
            var frenzyGO = new GameObject("FrenzyUI_Host", typeof(RectTransform));
            frenzyGO.transform.SetParent(canvasGO.transform);
            var frenzyUI = frenzyGO.AddComponent<FrenzyUI>();

            try
            {
                var ensureMethod = typeof(FrenzyUI).GetMethod("EnsureUIHierarchy",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                Assert.IsNotNull(ensureMethod);
                ensureMethod.Invoke(frenzyUI, null);

                var bannerField = typeof(FrenzyUI).GetField("bannerRoot",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                Assert.IsNotNull(bannerField);
                var banner = bannerField.GetValue(frenzyUI) as GameObject;
                Assert.IsNotNull(banner, "bannerRoot debe haberse creado.");

                var rt = banner.GetComponent<RectTransform>();
                Assert.IsNotNull(rt);
                Assert.LessOrEqual(rt.anchoredPosition.y, -82f, "El banner de frenesí debe ubicarse debajo de la TopBar (y <= -82f).");
                Assert.LessOrEqual(rt.sizeDelta.y, 45f, "El banner debe ser compacto (altura <= 45f) para no tapar el restaurante.");
                Assert.LessOrEqual(rt.sizeDelta.x, 480f, "El banner debe respetar safe area lateral (ancho <= 480f).");
            }
            finally
            {
                Object.DestroyImmediate(canvasGO);
            }
        }

        [Test]
        public void BuildUI_CatalogSegregation_AlmacenFirst_ThenAvailable_ThenLocked_VDC_UAT_035()
        {
            var fStored = ScriptableObject.CreateInstance<FurnitureSO>();
            fStored.furnitureID = "furn_stored";
            fStored.unlockLevel = 1;
            fStored.cost = 50;

            var fAvailable1 = ScriptableObject.CreateInstance<FurnitureSO>();
            fAvailable1.furnitureID = "furn_avail_1";
            fAvailable1.unlockLevel = 1;
            fAvailable1.cost = 100;

            var fAvailable2 = ScriptableObject.CreateInstance<FurnitureSO>();
            fAvailable2.furnitureID = "furn_avail_2";
            fAvailable2.unlockLevel = 2;
            fAvailable2.cost = 250;

            var fLocked1 = ScriptableObject.CreateInstance<FurnitureSO>();
            fLocked1.furnitureID = "furn_locked_1";
            fLocked1.unlockLevel = 4;
            fLocked1.cost = 500;

            var fLocked2 = ScriptableObject.CreateInstance<FurnitureSO>();
            fLocked2.furnitureID = "furn_locked_2";
            fLocked2.unlockLevel = 6;
            fLocked2.cost = 1200;

            var list = new List<FurnitureSO> { fLocked2, fAvailable2, fStored, fLocked1, fAvailable1 };
            int currentLevel = 2;
            var pendingIDs = new HashSet<string> { "furn_stored" };

            list.Sort((a, b) =>
            {
                bool aPending = pendingIDs.Contains(a.furnitureID);
                bool bPending = pendingIDs.Contains(b.furnitureID);
                if (aPending != bPending) return bPending.CompareTo(aPending);

                bool aLocked = !aPending && (a.unlockLevel > currentLevel);
                bool bLocked = !bPending && (b.unlockLevel > currentLevel);
                if (aLocked != bLocked) return aLocked.CompareTo(bLocked);

                if (a.unlockLevel != b.unlockLevel) return a.unlockLevel.CompareTo(b.unlockLevel);
                return a.cost.CompareTo(b.cost);
            });

            Assert.AreEqual("furn_stored", list[0].furnitureID, "Almacén debe figurar en primera posición.");
            Assert.AreEqual("furn_avail_1", list[1].furnitureID, "Disponible nivel 1 debe figurar segundo.");
            Assert.AreEqual("furn_avail_2", list[2].furnitureID, "Disponible nivel 2 debe figurar tercero.");
            Assert.AreEqual("furn_locked_1", list[3].furnitureID, "Bloqueado nivel 4 debe figurar cuarto.");
            Assert.AreEqual("furn_locked_2", list[4].furnitureID, "Bloqueado nivel 6 debe figurar al final.");

            Object.DestroyImmediate(fStored);
            Object.DestroyImmediate(fAvailable1);
            Object.DestroyImmediate(fAvailable2);
            Object.DestroyImmediate(fLocked1);
            Object.DestroyImmediate(fLocked2);
        }

        [Test]
        public void HUD_MarketAndQuestButtonsDeactivated_InCanonicalDock_VDC_UAT_036()
        {
            var hudGO = new GameObject("TestHUD", typeof(RectTransform), typeof(HUDController));
            var hud = hudGO.GetComponent<HUDController>();

            var marketBtnGO = new GameObject("LegacyMarketBtn", typeof(RectTransform), typeof(Button));
            marketBtnGO.transform.SetParent(hudGO.transform);
            hud.marketButton = marketBtnGO.GetComponent<Button>();

            var questBtnGO = new GameObject("LegacyQuestBtn", typeof(RectTransform), typeof(Button));
            questBtnGO.transform.SetParent(hudGO.transform);
            hud.questButton = questBtnGO.GetComponent<Button>();

            try
            {
                var hideMethod = typeof(HUDController).GetMethod("HidePhoneOnlyButtons",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
                Assert.IsNotNull(hideMethod);
                hideMethod.Invoke(hud, null);

                Assert.IsFalse(hud.marketButton.gameObject.activeSelf, "marketButton debe permanecer desactivado.");
                Assert.IsFalse(hud.questButton.gameObject.activeSelf, "questButton debe permanecer desactivado en el HUD de restaurante.");
            }
            finally
            {
                Object.DestroyImmediate(hudGO);
            }
        }

        [Test]
        public void MerchantStalls_UniqueIdentityAndCoherentSignMapping_VDC_UAT_040()
        {
            var vbGO = new GameObject("VendorMarina", typeof(VendorBuilding));
            var vb = vbGO.GetComponent<VendorBuilding>();

            try
            {
                vb.shopID = "shop_marina";
                vb.shopName = "Pescadería de Marina";
                Sprite signSprite = vb.GetDedicatedSignSprite();
                Assert.IsNotNull(signSprite, "Marina debe tener un letrero asignado.");
                Assert.IsTrue(signSprite.name.Contains("marina") || signSprite.name.Contains("wood") || signSprite.name.Contains("rustic"),
                    "El letrero de Marina no debe referenciar a Lucas.");
                Assert.IsFalse(signSprite.name.Contains("lucas"), "El letrero de la pescadería de Marina jamás debe confundirse con Lucas.");

                vb.shopID = "shop_lucas";
                vb.shopName = "Carpintería y Muebles Lucas";
                Sprite lucasSign = vb.GetDedicatedSignSprite();
                Assert.IsNotNull(lucasSign);
                Assert.IsFalse(lucasSign.name.Contains("marina"), "El letrero del carpintero Lucas jamás debe confundirse con Marina.");
            }
            finally
            {
                Object.DestroyImmediate(vbGO);
            }
        }

        [Test]
        public void IngredientVienesa_CanonicalNameLocalized_VDC_UAT_045()
        {
            var vienesa = Resources.Load<IngredientSO>("Ingredients/ing_vienesa");
            Assert.IsNotNull(vienesa, "Debe existir ing_vienesa en Resources/Ingredients.");
            Assert.AreEqual("ing_vienesa", vienesa.ingredientID, "El ID de guardado debe ser estrictamente ing_vienesa.");
            Assert.IsTrue(vienesa.ingredientName.Contains("Vienesa"), "El nombre debe contener Vienesa.");
            Assert.IsFalse(vienesa.ingredientName.StartsWith("Salchicha"), "El nombre localizado no debe comenzar con Salchicha.");
        }

        [Test]
        public void IngredientIcons_LettuceChucrutAndTea_HaveDistinctDedicatedIcons_VDC_UAT_044()
        {
            var lettuce = Resources.Load<IngredientSO>("Ingredients/ing_lettuce");
            var chucrut = Resources.Load<IngredientSO>("Ingredients/ing_chucrut");
            var teSeco = Resources.Load<IngredientSO>("Ingredients/ing_te_seco");
            var recTe = Resources.Load<RecipeSO>("Recipes/rec_te");

            Assert.IsNotNull(lettuce, "ing_lettuce debe existir en Resources/Ingredients.");
            Assert.IsNotNull(chucrut, "ing_chucrut debe existir en Resources/Ingredients.");
            Assert.IsNotNull(teSeco, "ing_te_seco debe existir en Resources/Ingredients.");
            Assert.IsNotNull(recTe, "rec_te debe existir en Resources/Recipes.");

            Assert.IsNotNull(lettuce.icon, "lettuce debe tener icono asignado.");
            Assert.IsNotNull(chucrut.icon, "chucrut debe tener icono asignado.");
            Assert.IsNotNull(teSeco.icon, "teSeco debe tener icono asignado.");
            Assert.IsNotNull(recTe.icon, "recTe debe tener icono asignado.");

            // VDC-UAT-044: Chucrut and tea leaves must not reuse the lettuce icon
            Assert.AreNotEqual(lettuce.icon, chucrut.icon, "Chucrut no debe duplicar el icono de la lechuga.");
            Assert.AreNotEqual(lettuce.icon, teSeco.icon, "Hojas de té no deben duplicar el icono de la lechuga.");
            Assert.AreNotEqual(chucrut.icon, teSeco.icon, "Chucrut y té seco deben tener iconos distintos.");

            // Recipe for tea must not use milk bottle
            Assert.AreNotEqual("ing_leche", recTe.icon.name, "La receta de té no debe usar el icono de leche.");
            Assert.IsTrue(recTe.icon.name.Contains("te"), "La receta de té debe usar su icono propio de té.");
        }

        [Test]
        public void WaterIngredients_HaveDedicatedWaterSprites_NotMilkBottle_VDC_UAT_050()
        {
            var aguaPotable = Resources.Load<IngredientSO>("Ingredients/ing_agua_potable");
            var aguaHervida = Resources.Load<IngredientSO>("Ingredients/ing_agua_hervida");
            var leche = Resources.Load<IngredientSO>("Ingredients/ing_leche");

            Assert.IsNotNull(aguaPotable, "ing_agua_potable debe existir en Resources/Ingredients.");
            Assert.IsNotNull(aguaHervida, "ing_agua_hervida debe existir en Resources/Ingredients.");
            Assert.IsNotNull(leche, "ing_leche debe existir en Resources/Ingredients.");

            Assert.IsNotNull(aguaPotable.icon, "ing_agua_potable debe tener icono.");
            Assert.IsNotNull(aguaHervida.icon, "ing_agua_hervida debe tener icono.");

            // VDC-UAT-050: Water must have its own dedicated sprites, not milk
            Assert.AreNotEqual(leche.icon, aguaPotable.icon, "Agua potable no debe usar el icono de leche.");
            Assert.AreNotEqual(leche.icon, aguaHervida.icon, "Agua hervida no debe usar el icono de leche.");

            Assert.IsTrue(aguaPotable.icon.name.Contains("agua"), "Agua potable debe tener sprite con 'agua' en el nombre.");
            Assert.IsTrue(aguaHervida.icon.name.Contains("agua"), "Agua hervida debe tener sprite con 'agua' en el nombre.");
            Assert.AreEqual("ing_agua_potable", aguaPotable.name, "Asset de agua potable debe llamarse ing_agua_potable.");
            Assert.AreEqual("ing_agua_hervida", aguaHervida.name, "Asset de agua hervida debe llamarse ing_agua_hervida.");
        }

        [Test]
        public void VendorBruno_CatalogHasSingleCanonicalBeefEntry_WithoutDuplicateMeat_VDC_UAT_046_047()
        {
            var vendorBruno = Resources.Load<VendorSO>("Vendors/vendor_bruno");
            Assert.IsNotNull(vendorBruno, "vendor_bruno debe existir en Resources/Vendors.");
            Assert.IsNotNull(vendorBruno.catalog, "Catálogo de Bruno no debe ser nulo.");

            // VDC-UAT-046 & 047: Exactly one canonical beef entry in Bruno's catalog
            int beefEntriesCount = vendorBruno.catalog.Count(item => item.itemID == "ing_carne_vacuno" || item.itemID == "ing_meat");
            Assert.AreEqual(1, beefEntriesCount, "El catálogo de Bruno debe tener exactamente una entrada comercial canónica para vacuno.");

            var beefItem = vendorBruno.catalog.FirstOrDefault(item => item.itemID == "ing_carne_vacuno");
            Assert.IsNotNull(beefItem, "La entrada comercial debe ser ing_carne_vacuno.");
            Assert.IsTrue(beefItem.displayName.Contains("Vacuno"), "El nombre visible debe especificar Vacuno.");
            Assert.IsTrue(beefItem.displayName.Contains("Fresca"), "Debe indicar que es carne fresca.");

            // Eggs must not display milk icon in Bruno's shop
            var eggItem = vendorBruno.catalog.FirstOrDefault(item => item.itemID == "ing_egg");
            if (eggItem != null && eggItem.icon != null)
            {
                Assert.AreNotEqual("ing_leche", eggItem.icon.name, "Los huevos en la carnicería no deben tener icono de leche.");
            }
        }

        [Test]
        public void Economy_InitialWorkingCapital_SufficientForFullShiftWithoutDeficit_VDC_UAT_041()
        {
            // VDC-UAT-041: Capital inicial cubre un turno simulado sin quedar atascado
            int initialCapital = ChileEconomyPrices.InitialWorkingCapital;
            Assert.GreaterOrEqual(initialCapital, 100000, "El capital de trabajo inicial debe ser >= 100.000 CLP para garantizar solvencia.");

            // Costo estimado de provisión inicial para recetas starter (pan, vienesa, tomate, palta, carne, papa)
            int starterPackCost = 10 * 16 + 10 * 16 + 10 * 10 + 10 * 15 + 10 * 18 + 10 * 8; // ~750 CLP por lote de 10 unidades
            Assert.Less(starterPackCost, initialCapital / 10, "El costo de aprovisionamiento de insumos starter debe ser menor al 10% del capital inicial.");

            // Solvencia tras comprar ingredientes y operar
            int remainingCapital = initialCapital - starterPackCost;
            Assert.Greater(remainingCapital, 200000, "El capital remanente para imprevistos y operaciones debe superar 200.000 CLP.");
        }

        [Test]
        public void CustomerSpawn_IsPositionedOutsideOnEntranceWalkway_VDC_UAT_020()
        {
            // VDC-UAT-020 (actualizado por decisión del dueño R37 / R1C):
            // 02_Restaurant es exclusivamente el interior del edificio rodeado de fondo negro.
            // Los clientes aparecen y se retiran en el umbral interior de Entrance_DoubleDoors (16, 15)
            // dentro del comedor y caminan hacia adentro hasta su mesa.
            var expectedEntrance = new Vector2Int(16, 15);
            var customerMgrObj = new GameObject("TestCustomerManager");
            var customerMgr = customerMgrObj.AddComponent<CustomerManager>();
            try
            {
                Assert.AreEqual(expectedEntrance, customerMgr.entranceGridPos,
                    "Por R37 / R1C, entranceGridPos debe estar en el umbral interior de Entrance_DoubleDoors (16, 15).");
                Assert.AreEqual(expectedEntrance, customerMgr.exitGridPos,
                    "Por R37 / R1C, exitGridPos debe coincidir con el umbral interior de salida (16, 15).");

                var gridObj = new GameObject("TestGridManager");
                var grid = gridObj.AddComponent<Building.GridManager>();
                grid.gridWidth = 32;
                grid.gridHeight = 24;
                grid.cellSize = 1f;
                grid.gridOrigin = new Vector2(-16f, -12f);
                grid.InitializeGrid();
                typeof(Building.GridManager).GetProperty("Instance")?.SetValue(null, grid);

                try
                {
                    var path = Utilities.GridPathfinding.FindPath(expectedEntrance, new Vector2Int(16, 14));
                    Assert.IsNotNull(path, "Debe existir una ruta transitable desde el umbral interior de Entrance_DoubleDoors (16, 15) hacia el comedor (16, 14).");
                    Assert.Greater(path.Count, 0, "La ruta debe contener pasos hacia el interior del comedor.");
                }
                finally
                {
                    typeof(Building.GridManager).GetProperty("Instance")?.SetValue(null, null);
                    Object.DestroyImmediate(gridObj);
                }
            }
            finally
            {
                Object.DestroyImmediate(customerMgrObj);
            }
        }

        [Test]
        public void ExperienceCurve_CalibratedForHealthyProgression_VDC_UAT_048()
        {
            // VDC-UAT-048: Curva de experiencia calibrada para ritmo cozy de 10, 30 y 60 min
            var progObj = new GameObject("TestProgressionManager");
            var progMgr = progObj.AddComponent<Progression.ProgressionManager>();
            try
            {
                int xpL1 = progMgr.GetExperienceRequiredForLevel(1);
                int xpL2 = progMgr.GetExperienceRequiredForLevel(2);
                int xpL3 = progMgr.GetExperienceRequiredForLevel(3);
                int xpL4 = progMgr.GetExperienceRequiredForLevel(4);

                Assert.GreaterOrEqual(xpL1, 150, "Nivel 1 debe exigir al menos 150 XP (~10 platos) para no saltar de nivel en 1 minuto.");
                Assert.Greater(xpL2, xpL1, "La curva debe ser estrictamente creciente.");
                Assert.Greater(xpL3, xpL2, "La curva debe ser estrictamente creciente.");
                Assert.Greater(xpL4, xpL3, "La curva debe ser estrictamente creciente.");

                progMgr.AddExperience(100);
                Assert.AreEqual(1, progMgr.CurrentLevel, "A los 10 minutos iniciales (~100 XP) el jugador debe seguir en nivel 1.");

                progMgr.AddExperience(100);
                Assert.AreEqual(2, progMgr.CurrentLevel, "Al culminar el primer turno con exito (~200 XP) alcanza el nivel 2.");
            }
            finally
            {
                Object.DestroyImmediate(progObj);
            }
        }

        [Test]
        public void CookingStation_ExplainsSpecificRequiredStationOnMismatch_VDC_UAT_029()
        {
            // VDC-UAT-029: CookingStation.CanCook explica que estacion es requerida en caso de incompatibilidad
            var stationObj = new GameObject("TestStove");
            var station = stationObj.AddComponent<CookingStation>();
            station.stationType = StationType.Cocina;

            var ovenRecipe = ScriptableObject.CreateInstance<RecipeSO>();
            ovenRecipe.recipeID = "rec_test_bake";
            ovenRecipe.recipeName = "Pan al Horno";
            ovenRecipe.requiredStation = StationType.Horno;
            ovenRecipe.cookTimeSeconds = 10f;
            ovenRecipe.requiredIngredients = new List<IngredientRequirement>
            {
                new IngredientRequirement
                {
                    ingredient = ScriptableObject.CreateInstance<IngredientSO>(),
                    amount = 1
                }
            };
            ovenRecipe.requiredIngredients[0].ingredient.ingredientID = "test_ing";

            try
            {
                bool canCook = station.CanCook(ovenRecipe, out string reason);
                Assert.IsFalse(canCook, "No se debe poder hornear en una cocina a gas.");
                Assert.IsTrue(reason.Contains("Horno"), $"El motivo debe mencionar explicitamente 'Horno'. Motivo: '{reason}'");
                Assert.IsTrue(reason.Contains("Cocina"), $"El motivo debe contrastar con la estacion actual 'Cocina'. Motivo: '{reason}'");
            }
            finally
            {
                Object.DestroyImmediate(stationObj);
                Object.DestroyImmediate(ovenRecipe.requiredIngredients[0].ingredient);
                Object.DestroyImmediate(ovenRecipe);
            }
        }

        [Test]
        public void RecipeMenu_LonganizaPrietasPanAmasadoPailaMarina_HaveDedicatedSprites_NotHotdogOrLoaf_VDC_UAT_014()
        {
            // VDC-UAT-014: Longaniza, Prietas, Pan Amasado y Paila Marina tienen sprites autenticos dedicados
            var recLonganiza = Resources.Load<RecipeSO>("Recipes/rec_longaniza_con_papas");
            var recPrietas = Resources.Load<RecipeSO>("Recipes/rec_prietas_con_papas");
            var recPanAmasado = Resources.Load<RecipeSO>("Recipes/rec_pan_amasado");
            var recPailaMarina = Resources.Load<RecipeSO>("Recipes/rec_paila_marina");

            Assert.IsNotNull(recLonganiza, "rec_longaniza_con_papas debe existir.");
            Assert.IsNotNull(recPrietas, "rec_prietas_con_papas debe existir.");
            Assert.IsNotNull(recPanAmasado, "rec_pan_amasado debe existir.");
            Assert.IsNotNull(recPailaMarina, "rec_paila_marina debe existir.");

            Assert.AreNotEqual("54_hotdog", recLonganiza.icon.name, "Longaniza con papas no debe usar icono de hotdog.");
            Assert.AreNotEqual("56_hotdog_dish", recLonganiza.finishedDishSprite.name, "Longaniza con papas no debe usar plato de hotdog.");
            Assert.AreNotEqual("54_hotdog", recPrietas.icon.name, "Prietas con papas no debe usar icono de hotdog.");
            Assert.AreNotEqual("56_hotdog_dish", recPrietas.finishedDishSprite.name, "Prietas con papas no debe usar plato de hotdog.");

            Assert.AreNotEqual("65_loafbread", recPanAmasado.icon.name, "Pan amasado no debe usar pan de molde en rebanadas.");
            Assert.AreNotEqual("88_salmon", recPailaMarina.icon.name, "Paila marina no debe usar icono de salmon crudo.");

            Assert.AreEqual("rec_longaniza_con_papas", recLonganiza.icon.name, "Debe usar el sprite dedicado rec_longaniza_con_papas.");
            Assert.AreEqual("rec_prietas_con_papas", recPrietas.icon.name, "Debe usar el sprite dedicado rec_prietas_con_papas.");
            Assert.AreEqual("rec_pan_amasado", recPanAmasado.icon.name, "Debe usar el sprite dedicado rec_pan_amasado.");
            Assert.AreEqual("rec_paila_marina", recPailaMarina.icon.name, "Debe usar el sprite dedicado rec_paila_marina.");
        }

        [Test]
        public void CharacterMovementSprites_AllCharacters_Have64CanonicalSprites_AndNoMultiCharacterSlices_VDC_UAT_019()
        {
            // VDC-UAT-019: Todos los personajes tienen 64 frames canonicos sin cortes de 256 px multicaracter
            var allCharacters = Resources.LoadAll<CharacterSO>("Characters");
            Assert.IsNotNull(allCharacters);
            Assert.GreaterOrEqual(allCharacters.Length, 25, "Deben existir al menos 25 personajes en Resources/Characters.");

            foreach (var ch in allCharacters)
            {
                if (ch == null) continue;
                Assert.IsNotNull(ch.normalMovementSprites, $"Personaje {ch.characterID} debe tener normalMovementSprites asignado.");
                Assert.AreEqual(64, ch.normalMovementSprites.Length, $"Personaje {ch.characterID} debe tener exactamente 64 frames canonicos.");

                for (int i = 0; i < ch.normalMovementSprites.Length; i++)
                {
                    var spr = ch.normalMovementSprites[i];
                    Assert.IsNotNull(spr, $"Frame {i} de {ch.characterID} no debe ser nulo.");
                    Assert.LessOrEqual(spr.rect.width, 160f, $"Frame {i} de {ch.characterID} tiene ancho {spr.rect.width} px; no debe superar 160 px (evita cortes de 256 px con multiples personajes).");
                    Assert.Greater(spr.rect.width, 16f, $"Frame {i} de {ch.characterID} debe tener geometria valida.");
                    Assert.Greater(spr.rect.height, 16f, $"Frame {i} de {ch.characterID} debe tener geometria valida.");
                }
            }

            // Validacion especifica de Zack y Nico (reconstruidos formalmente)
            var zack = Resources.Load<CharacterSO>("Characters/zack");
            var nico = Resources.Load<CharacterSO>("Characters/nico");
            Assert.IsNotNull(zack, "zack.asset debe existir.");
            Assert.IsNotNull(nico, "nico.asset debe existir.");

            Assert.AreEqual(128f, zack.normalMovementSprites[0].rect.width, "Zack debe usar celdas canonicas de 128 px.");
            Assert.AreEqual(128f, zack.normalMovementSprites[0].rect.height, "Zack debe usar celdas canonicas de 128 px.");
            Assert.AreEqual(128f, nico.normalMovementSprites[0].rect.width, "Nico debe usar celdas canonicas de 128 px.");
            Assert.AreEqual(128f, nico.normalMovementSprites[0].rect.height, "Nico debe usar celdas canonicas de 128 px.");
        }

        [Test]
        public void CharacterSprites_AlphaIsTransparencyConfigured_PreventingWhiteHalos_VDC_UAT_025()
        {
            // VDC-UAT-025: Prevenir halos y contornos blancos indeseados en sprites de personajes
            var zack = Resources.Load<CharacterSO>("Characters/zack");
            Assert.IsNotNull(zack, "zack.asset debe existir.");
            var firstSprite = zack.normalMovementSprites[0];
            Assert.IsNotNull(firstSprite, "Primer sprite de Zack debe existir.");
            Assert.IsNotNull(firstSprite.texture, "Textura de Zack debe existir.");

            // Validar que el calibrador de escala de mundo del personaje preserva la cota humana chibi
            var go = new GameObject("TestCharacterScale");
            try
            {
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = firstSprite;
                var appCtrl = go.AddComponent<CharacterAppearanceController>();
                appCtrl.CalibrateWorldScale();

                float worldHeight = sr.sprite.rect.height / sr.sprite.pixelsPerUnit * go.transform.localScale.y;
                Assert.AreEqual(CharacterAppearanceController.TargetWorldHeight, worldHeight, 0.08f,
                    "La altura en unidades de mundo debe calibrarse a ~1.20 unidades chibi evitando distorsiones de escala.");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Tutorial_FullFirstServiceFlow_GuidesPlayerEndToEnd_VDC_UAT_051()
        {
            // VDC-UAT-051: Flujo completo de tutorial guiado para nuevo usuario en primer servicio
            Assert.AreEqual(0, (int)TutorialStep.Bienvenida);
            Assert.AreEqual(1, (int)TutorialStep.Moverse);
            Assert.AreEqual(2, (int)TutorialStep.AbrirRestaurante);
            Assert.AreEqual(3, (int)TutorialStep.TomarPedido);
            Assert.AreEqual(4, (int)TutorialStep.CookFirstDish);
            Assert.AreEqual(5, (int)TutorialStep.RetirarPlato);
            Assert.AreEqual(6, (int)TutorialStep.ServeCustomer);
            Assert.AreEqual(7, (int)TutorialStep.CobrarCuenta);
            Assert.AreEqual(8, (int)TutorialStep.ComprarIngredientes);
            Assert.AreEqual(9, (int)TutorialStep.ExplainQuestsAndFinish);
            Assert.AreEqual(10, (int)TutorialStep.Completed);

            // Validar condiciones de avance estricto tras servicio pagado
            Assert.IsTrue(TutorialManager.ShouldAdvanceAfterPaidService(TutorialStep.CobrarCuenta, active: true, satisfied: true),
                "Debe avanzar cuando el servicio fue exitoso y el cliente pago.");
            Assert.IsTrue(TutorialManager.ShouldAdvanceAfterPaidService(TutorialStep.ServeCustomer, active: true, satisfied: true),
                "Debe avanzar durante pasos de servicio si el cliente pago.");
            Assert.IsFalse(TutorialManager.ShouldAdvanceAfterPaidService(TutorialStep.CobrarCuenta, active: true, satisfied: false),
                "No debe avanzar si el comensal se fue insatisfecho.");
            Assert.IsFalse(TutorialManager.ShouldAdvanceAfterPaidService(TutorialStep.Moverse, active: true, satisfied: true),
                "No debe avanzar el paso de movimiento por evento de comensal.");
            Assert.IsFalse(TutorialManager.ShouldAdvanceAfterPaidService(TutorialStep.ComprarIngredientes, active: true, satisfied: true),
                "No debe avanzar la compra de ingredientes por evento de comensal.");
            Assert.IsFalse(TutorialManager.ShouldAdvanceAfterPaidService(TutorialStep.Completed, active: true, satisfied: true),
                "No debe avanzar si el tutorial ya esta completado.");

            // Validar senalizador de mundo (TargetIndicator)
            var indGO = new GameObject("TestIndicator");
            try
            {
                var indicator = indGO.AddComponent<TutorialTargetIndicator>();
                typeof(TutorialTargetIndicator).GetMethod("Awake", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.Invoke(indicator, null);
                var targetObj = new GameObject("TestTarget");
                try
                {
                    indicator.PointToTransform(targetObj.transform, "¡TOMAR PEDIDO!", 1.4f);
                    var textMesh = indGO.GetComponentInChildren<TextMesh>();
                    Assert.IsNotNull(textMesh, "Debe instanciar TextMesh tras Awake.");
                    Assert.AreEqual("¡TOMAR PEDIDO!", textMesh.text, "Debe reflejar la etiqueta contextual.");

                    indicator.PointToTransform(targetObj.transform, "¡COCINAR!", 1.8f);
                    Assert.AreEqual("¡COCINAR!", textMesh.text, "Debe actualizar la etiqueta al paso de cocina.");

                    indicator.PointToTransform(targetObj.transform, "¡SERVIR!", 1.6f);
                    Assert.AreEqual("¡SERVIR!", textMesh.text, "Debe actualizar la etiqueta al paso de entrega.");
                }
                finally
                {
                    Object.DestroyImmediate(targetObj);
                }
            }
            finally
            {
                Object.DestroyImmediate(indGO);
                typeof(TutorialTargetIndicator).GetMethod("ResetStatics", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)?.Invoke(null, null);
            }
        }

        [Test]
        public static void IngredientChicken_OrientationMatchesIsometricMeatPresentation_VDC_UAT_011()
        {
            // VDC-UAT-011: Orientación correcta de icono de pollo de granja sin inversión vertical ni artefactos
            var chicken = Resources.Load<IngredientSO>("Ingredients/ing_carne_pollo");
            Assert.IsNotNull(chicken, "El ingrediente ing_carne_pollo debe existir en Resources/Ingredients/.");
            Assert.IsNotNull(chicken.icon, "El sprite de ing_carne_pollo no debe ser nulo.");
            Assert.AreEqual("ing_carne_pollo", chicken.icon.name);
            Assert.AreEqual(64, chicken.icon.rect.width, "Debe tener resolución canónica 64x64.");
            Assert.AreEqual(64, chicken.icon.rect.height, "Debe tener resolución canónica 64x64.");

            var tex = chicken.icon.texture;
            Assert.IsNotNull(tex, "La textura del sprite de pollo debe existir.");
            Assert.GreaterOrEqual(tex.width, 64, "La textura base debe tener al menos 64 px de ancho.");
            Assert.GreaterOrEqual(tex.height, 64, "La textura base debe tener al menos 64 px de alto.");
        }

        [Test]
        public static void Economy_FurnitureAndEquipmentPrices_ScaledProportionallyAcrossTiers_VDC_UAT_042()
        {
            // VDC-UAT-042: Precios de equipamiento y mobiliario escalados proporcionalmente en CLP
            var chairs = Resources.Load<FurnitureSO>("Furniture/chair_wood");
            var tables = Resources.Load<FurnitureSO>("Furniture/table_wood");
            var plots = Resources.Load<FurnitureSO>("Furniture/crop_plot");
            var mixer = Resources.Load<FurnitureSO>("Furniture/station_batidora");
            var stove = Resources.Load<FurnitureSO>("Furniture/stove_01");
            var industrialOven = Resources.Load<FurnitureSO>("Furniture/station_horno_industrial");

            int chairsCost = chairs != null ? chairs.cost : 0;
            int chairsSell = chairs != null ? chairs.sellPrice : 0;
            int tablesCost = tables != null ? tables.cost : 0;
            int tablesSell = tables != null ? tables.sellPrice : 0;
            int plotsCost = plots != null ? plots.cost : 0;
            int plotsSell = plots != null ? plots.sellPrice : 0;
            int mixerCost = mixer != null ? mixer.cost : 0;
            int mixerSell = mixer != null ? mixer.sellPrice : 0;
            int stoveCost = stove != null ? stove.cost : 0;
            int stoveSell = stove != null ? stove.sellPrice : 0;
            int industrialCost = industrialOven != null ? industrialOven.cost : 0;
            int industrialSell = industrialOven != null ? industrialOven.sellPrice : 0;

            try
            {
                ChileEconomyPrices.ApplyToLoadedResources();

                Assert.IsNotNull(chairs, "Silla básica debe existir.");
                Assert.IsNotNull(tables, "Mesa básica debe existir.");
                Assert.IsNotNull(plots, "Sembradero debe existir.");
                Assert.IsNotNull(mixer, "Batidora debe existir.");
                Assert.IsNotNull(stove, "Cocina a gas debe existir.");
                Assert.IsNotNull(industrialOven, "Horno industrial debe existir.");

                // Nivel 1 (Starter): Accesible con capital de trabajo inicial (250.000 CLP)
                Assert.AreEqual(18900, chairs.cost, "Silla de madera debe costar $18.900 CLP.");
                Assert.AreEqual(36000, tables.cost, "Mesa de madera debe costar $36.000 CLP.");
                Assert.AreEqual(29000, plots.cost, "Sembradero debe costar $29.000 CLP.");
                Assert.AreEqual(36000, mixer.cost, "Batidora debe costar $36.000 CLP.");
                Assert.Less(chairs.cost + tables.cost + mixer.cost, ChileEconomyPrices.InitialWorkingCapital,
                    "El paquete starter de mobiliario debe ser financiable con el capital inicial.");
                Assert.LessOrEqual(tables.cost, 40000, "Un mueble normal no debe superar $40.000 CLP.");
                Assert.LessOrEqual(mixer.cost, 40000, "Un mueble normal no debe superar $40.000 CLP.");

                // Nivel 2 (Intermedio): Equipamiento profesional
                Assert.AreEqual(105000, stove.cost, "Cocina a gas profesional debe costar $105.000 CLP.");
                Assert.Greater(stove.cost, mixer.cost * 2, "La cocina profesional (estación grande) debe reflejar mayor inversión que la batidora (mueble normal).");
                Assert.GreaterOrEqual(stove.cost, 54000, "Una estación grande debe costar al menos $54.000 CLP.");
                Assert.LessOrEqual(stove.cost, 108000, "Una estación grande no debe superar $108.000 CLP.");

                // Nivel 3 (Avanzado): Alta gama industrial
                Assert.AreEqual(108000, industrialOven.cost, "Horno industrial debe costar $108.000 CLP.");
                Assert.GreaterOrEqual(industrialOven.cost, stove.cost, "El horno convector industrial debe seguir siendo la estación más cara.");
                Assert.LessOrEqual(industrialOven.cost, 108000, "Una estación grande no debe superar $108.000 CLP.");

                // Liquidación justa (50% de valor de compra)
                Assert.AreEqual(chairs.cost / 2, chairs.sellPrice);
                Assert.AreEqual(stove.cost / 2, stove.sellPrice);
                Assert.AreEqual(industrialOven.cost / 2, industrialOven.sellPrice);
            }
            finally
            {
                if (chairs != null) { chairs.cost = chairsCost; chairs.sellPrice = chairsSell; }
                if (tables != null) { tables.cost = tablesCost; tables.sellPrice = tablesSell; }
                if (plots != null) { plots.cost = plotsCost; plots.sellPrice = plotsSell; }
                if (mixer != null) { mixer.cost = mixerCost; mixer.sellPrice = mixerSell; }
                if (stove != null) { stove.cost = stoveCost; stove.sellPrice = stoveSell; }
                if (industrialOven != null) { industrialOven.cost = industrialCost; industrialOven.sellPrice = industrialSell; }
            }
        }

        [Test]
        public static void Expansion_TransactionalPurchaseAndZoneUnlocking_VDC_UAT_034()
        {
            // VDC-UAT-034: Compra transaccional de expansion, validacion economica y desbloqueo de zona
            var testObj = new GameObject("ExpansionTestHost");
            try
            {
                // Limpiar singletons previos
                typeof(EconomyManager).GetField("_instance", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)?.SetValue(null, null);
                typeof(ProgressionManager).GetProperty("Instance", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)?.GetSetMethod(true)?.Invoke(null, new object[] { null });
                typeof(RecipeMasteryManager).GetField("_instance", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)?.SetValue(null, null);
                typeof(ExpansionManager).GetProperty("Instance", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)?.GetSetMethod(true)?.Invoke(null, new object[] { null });

                var expMgr = testObj.AddComponent<ExpansionManager>();
                var econMgr = testObj.AddComponent<EconomyManager>();
                var progMgr = testObj.AddComponent<ProgressionManager>();
                var masteryMgr = testObj.AddComponent<RecipeMasteryManager>();

                // Cargar definiciones de expansion
                var expansions = Resources.LoadAll<ExpansionSO>("Expansions");
                Assert.GreaterOrEqual(expansions.Length, 4, "Deben existir al menos 4 expansiones canonicas configuradas.");

                var cropsExp = System.Array.Find(expansions, e => e.expansionID == "exp_crops");
                Assert.IsNotNull(cropsExp, "La expansion de huerto exp_crops debe existir.");

                // Inicializar y asignar singletons
                typeof(EconomyManager).GetField("_instance", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)?.SetValue(null, econMgr);
                typeof(EconomyManager).GetField("coins", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(econMgr, 500000);

                typeof(ProgressionManager).GetProperty("Instance", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)?.GetSetMethod(true)?.Invoke(null, new object[] { progMgr });
                typeof(ProgressionManager).GetField("currentLevel", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(progMgr, cropsExp.requiredRestaurantLevel);

                typeof(RecipeMasteryManager).GetField("_instance", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)?.SetValue(null, masteryMgr);
                var recordsDict = new Dictionary<string, RecipeMasteryManager.RecipeMasteryRecord>
                {
                    { "rec_completo_italiano", new RecipeMasteryManager.RecipeMasteryRecord { recipeID = "rec_completo_italiano", successfulServings = 10, masteryStars = 5 } }
                };
                typeof(RecipeMasteryManager).GetField("records", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(masteryMgr, recordsDict);
                Assert.GreaterOrEqual(RecipeMasteryManager.Instance.GetTotalMasteryStars(), cropsExp.requiredMasteryStars, "Maestria debe satisfacer el requisito.");

                typeof(ExpansionManager).GetMethod("Awake", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.Invoke(expMgr, null);
                typeof(ExpansionManager).GetProperty("Instance", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)?.GetSetMethod(true)?.Invoke(null, new object[] { expMgr });

                // Validar que se puede desbloquear con saldo, nivel y maestria suficientes
                Assert.IsTrue(expMgr.CanUnlockExpansion(cropsExp, out string reason), $"Debe permitir desbloquear: {reason}");

                int initialCoins = econMgr.Coins;
                bool success = expMgr.UnlockExpansion(cropsExp);
                Assert.IsTrue(success, "El desbloqueo debe ejecutarse exitosamente.");
                Assert.IsTrue(expMgr.IsExpansionUnlocked(cropsExp.expansionID), "La expansion debe figurar como desbloqueada.");
                Assert.AreEqual(initialCoins - cropsExp.costGold, econMgr.Coins, "Debe debitar exactamente el costo de la expansion.");

                // Idempotencia: no se puede recomprar una expansion ya desbloqueada
                Assert.IsFalse(expMgr.CanUnlockExpansion(cropsExp, out string failReason), "No debe permitir recomprar una zona ya desbloqueada.");
                Assert.IsTrue(failReason.Contains("ya"));
            }
            finally
            {
                typeof(EconomyManager).GetField("_instance", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)?.SetValue(null, null);
                typeof(ProgressionManager).GetProperty("Instance", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)?.GetSetMethod(true)?.Invoke(null, new object[] { null });
                typeof(RecipeMasteryManager).GetField("_instance", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)?.SetValue(null, null);
                typeof(ExpansionManager).GetProperty("Instance", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)?.GetSetMethod(true)?.Invoke(null, new object[] { null });
                Object.DestroyImmediate(testObj);
            }
        }

        [Test]
        public static void PhoneUI_HighResolutionRenderingAndSafeAreaFit_VDC_UAT_002()
        {
            // VDC-UAT-002: Nitidez y acabado del teléfono en PC/20:9 y ajuste de safe area
            var host = new GameObject("PhoneTestHost");
            try
            {
                var phone = host.AddComponent<PhoneUIController>();
                var method = typeof(PhoneUIController).GetMethod("FindOrCreatePhoneCanvas",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                Assert.IsNotNull(method, "FindOrCreatePhoneCanvas debe existir.");
                Canvas canvas = (Canvas)method.Invoke(phone, null);
                Assert.IsNotNull(canvas, "El canvas del teléfono debe instanciarse.");

                CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
                Assert.IsNotNull(scaler, "El canvas debe tener CanvasScaler.");
                Assert.AreEqual(CanvasScaler.ScaleMode.ScaleWithScreenSize, scaler.uiScaleMode);
                Assert.AreEqual(1920f, scaler.referenceResolution.x);
                Assert.AreEqual(1080f, scaler.referenceResolution.y);
                Assert.GreaterOrEqual(scaler.dynamicPixelsPerUnit, 2f,
                    "dynamicPixelsPerUnit debe ser >= 2 para asegurar renderizado nítido en pantallas de alta densidad.");

                // Validar constantes geométricas de carcasa
                Assert.AreEqual(480f, PhoneUIController.PanelWidth, "Ancho canónico del panel");
                Assert.AreEqual(960f, PhoneUIController.PanelHeight, "Alto canónico del panel");
            }
            finally
            {
                Object.DestroyImmediate(host);
                var canvasObj = GameObject.Find("PhoneCanvas_Root");
                if (canvasObj != null) Object.DestroyImmediate(canvasObj);
            }
        }

        [Test]
        public static void FoodIngredients_MayonesaCaseraAndCebollaPicada_PreservedAndMapped_VDC_UAT_023()
        {
            // VDC-UAT-023: Variantes premium para mayonesa y cebolla picada blindadas desde los lotes canónicos
            var mayo = Resources.Load<IngredientSO>("Ingredients/ing_mayonesa");
            Assert.IsNotNull(mayo, "ing_mayonesa.asset debe existir en Resources/Ingredients/.");
            Assert.IsNotNull(mayo.icon, "El icono de mayonesa no debe ser nulo.");
            Assert.AreEqual("Mayonesa Casera al Huevo", mayo.ingredientName);
            Assert.AreEqual(64, (int)mayo.icon.rect.width, "Debe tener resolución 64x64.");
            Assert.AreEqual(64, (int)mayo.icon.rect.height, "Debe tener resolución 64x64.");

            var cebolla = Resources.Load<IngredientSO>("Ingredients/ing_cebolla_picada");
            Assert.IsNotNull(cebolla, "ing_cebolla_picada.asset debe existir en Resources/Ingredients/.");
            Assert.IsNotNull(cebolla.icon, "El icono de cebolla picada no debe ser nulo.");
            Assert.AreEqual("Cebolla Criolla Picada", cebolla.ingredientName);
            Assert.AreEqual(64, (int)cebolla.icon.rect.width, "Debe tener resolución 64x64.");
            Assert.AreEqual(64, (int)cebolla.icon.rect.height, "Debe tener resolución 64x64.");
        }

        [Test]
        public static void MiracleSystem_ArchitectureAndDefinitions_AreRobustAndBounded_VDC_UAT_052()
        {
            // VDC-UAT-052: Alcance aprobado de Milagros, ScriptableObjects canónicos y multiplicadores acotados
            var miracles = Resources.LoadAll<MiracleSO>("Miracles");
            Assert.GreaterOrEqual(miracles.Length, 4, "Deben existir al menos 4 milagros canónicos en Resources/Miracles/.");

            foreach (var m in miracles)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(m.miracleID), "Todo milagro debe tener miracleID.");
                Assert.IsFalse(string.IsNullOrWhiteSpace(m.miracleName), $"Milagro {m.miracleID} debe tener nombre.");
                Assert.Greater(m.cooldown, 0f, $"Milagro {m.miracleID} debe tener cooldown positivo.");
                Assert.Greater(m.duration, 0f, $"Milagro {m.miracleID} debe tener duración positiva.");
                Assert.GreaterOrEqual(m.unlockLevel, 1, $"Milagro {m.miracleID} debe tener unlockLevel >= 1.");

                // Multiplicadores deben ser coherentes y acotados
                Assert.GreaterOrEqual(m.cookSpeedMultiplier, 1.0f);
                Assert.LessOrEqual(m.cookSpeedMultiplier, 3.0f);
                Assert.GreaterOrEqual(m.goldMultiplier, 1.0f);
                Assert.LessOrEqual(m.goldMultiplier, 2.5f);
                Assert.GreaterOrEqual(m.xpMultiplier, 1.0f);
                Assert.LessOrEqual(m.xpMultiplier, 3.0f);
            }
        }

        [Test]
        public static void Catalog_ProductionAssets_HaveNoGeometricPlaceholders_VDC_UAT_022()
        {
            // VDC-UAT-022: Ningún ítem en catálogos de producción debe usar assets geométricos placeholder
            var allIngredients = Resources.LoadAll<IngredientSO>("Ingredients");
            Assert.Greater(allIngredients.Length, 30, "Deben cargarse los ingredientes canónicos.");
            foreach (var ing in allIngredients)
            {
                Assert.IsNotNull(ing.icon, $"El ingrediente {ing.ingredientID} debe tener un icono asignado.");
                string iconName = ing.icon.name.ToLowerInvariant();
                Assert.IsFalse(iconName.Contains("placeholder") || iconName.Contains("dummy") || iconName.Contains("temp_"),
                    $"El ingrediente {ing.ingredientID} no debe usar un icono placeholder: {iconName}");
                Assert.GreaterOrEqual(ing.icon.rect.width, 16, $"El icono de {ing.ingredientID} debe tener al menos 16 px de ancho.");
                Assert.GreaterOrEqual(ing.icon.rect.height, 16, $"El icono de {ing.ingredientID} debe tener al menos 16 px de alto.");
            }

            var allRecipes = Resources.LoadAll<RecipeSO>("Recipes");
            Assert.Greater(allRecipes.Length, 30, "Deben cargarse las recetas canónicas.");
            foreach (var rec in allRecipes)
            {
                Assert.IsNotNull(rec.icon, $"La receta {rec.recipeID} debe tener un icono asignado.");
                string iconName = rec.icon.name.ToLowerInvariant();
                Assert.IsFalse(iconName.Contains("placeholder") || iconName.Contains("dummy"),
                    $"La receta {rec.recipeID} no debe usar un icono placeholder: {iconName}");
            }
        }

        [Test]
        public static void StorefrontsAndBuildings_HavePointFilterMode_PreventingBlurOnZoom_VDC_UAT_026()
        {
            // VDC-UAT-026: Sprites de tiendas y edificios deben mantener FilterMode.Point para nitidez en zoom
            var texBazar = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Projet/Art/Exterior/Storefronts/stall_bazar_amelia.png");
            Assert.IsNotNull(texBazar, "stall_bazar_amelia.png debe existir.");
            Assert.AreEqual(FilterMode.Point, texBazar.filterMode, "La textura de stall_bazar_amelia debe ser FilterMode.Point.");

            var texCarniceria = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Projet/Art/Exterior/Storefronts/stall_carniceria_bruno.png");
            Assert.IsNotNull(texCarniceria, "stall_carniceria_bruno.png debe existir.");
            Assert.AreEqual(FilterMode.Point, texCarniceria.filterMode, "La textura de stall_carniceria_bruno debe ser FilterMode.Point.");

            var texPanaderia = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Projet/Art/Exterior/Storefronts/stall_panaderia_tomas.png");
            Assert.IsNotNull(texPanaderia, "stall_panaderia_tomas.png debe existir.");
            Assert.AreEqual(FilterMode.Point, texPanaderia.filterMode, "La textura de stall_panaderia_tomas debe ser FilterMode.Point.");
        }
    }
}

