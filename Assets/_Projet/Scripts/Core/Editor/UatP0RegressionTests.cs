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

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Pruebas de regresión de las correcciones P0 que pueden validarse sin abrir
    /// la escena de gameplay. No sustituyen las pruebas de runtime de la UAT.
    /// </summary>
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
    }
}
