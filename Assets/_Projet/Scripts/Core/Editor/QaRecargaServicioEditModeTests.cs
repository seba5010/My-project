#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Cooking;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTools.Tests
{
    /// <summary>
    /// QA_RECARGA_SERVICIO: regresión de recarga/cierre de app en medio del servicio.
    /// Cubre casos de mesa bloqueada por plato servido huérfano, reservas transitorias
    /// y guardia anti-duplicado del mostrador.
    /// </summary>
    [Category("QA_RECARGA_SERVICIO")]
    public class QaRecargaServicioEditModeTests
    {
        private readonly List<UnityEngine.Object> _created = new List<UnityEngine.Object>();

        [TearDown]
        public void TearDown()
        {
            for (int i = _created.Count - 1; i >= 0; i--)
            {
                if (_created[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(_created[i]);
                }
            }
            _created.Clear();
        }

        private Table CreateTestTable(string name)
        {
            var go = new GameObject(name);
            _created.Add(go);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 10;
            var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            _created.Add(tex);
            var sprite = Sprite.Create(tex, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f), 32f);
            _created.Add(sprite);
            sr.sprite = sprite;

            var fData = ScriptableObject.CreateInstance<FurnitureSO>();
            _created.Add(fData);
            fData.furnitureID = "table_wood";
            fData.sizeX = 2;
            fData.sizeY = 2;
            fData.maxDinersCapacity = 4;

            var table = go.AddComponent<Table>();
            table.furnitureData = fData;
            table.overrideSizeX = 2;
            table.overrideSizeY = 2;
            table.gridPosition = new Vector2Int(10, 8);
            table.instanceID = $"test_table_{Guid.NewGuid():N}";
            table.SyncTableSocketsAndSlots();
            return table;
        }

        private DishInstance CreateTestDish(string recipeId)
        {
            RecipeSO recipe = Resources.Load<RecipeSO>($"Recipes/{recipeId}");
            if (recipe == null)
            {
                recipe = ScriptableObject.CreateInstance<RecipeSO>();
                _created.Add(recipe);
                recipe.recipeID = recipeId;
                recipe.recipeName = recipeId;
                var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
                _created.Add(tex);
                var sp = Sprite.Create(tex, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f), 16f);
                _created.Add(sp);
                recipe.finishedDishSprite = sp;
                recipe.icon = sp;
            }

            var dishGo = new GameObject($"Dish_{recipe.recipeID}");
            _created.Add(dishGo);
            var dish = dishGo.AddComponent<DishInstance>();
            dish.Setup(recipe);
            return dish;
        }

        [Test]
        public void Table_RestoreServedDishWithoutCustomer_BecomesDirtyAndUnblocksTable()
        {
            Table table = CreateTestTable("Mesa_Orfana");
            DishInstance dish = CreateTestDish("rec_completo_italiano");
            table.PlaceDish(dish);

            TableSurfaceSlot occupied = table.surfaceSlots.Find(s => s != null && s.servingState == TableSlotServingState.Served);
            Assert.IsNotNull(occupied, "Precondición: debe existir un plato servido.");

            // Simula estado transitorio de servicio activo antes de recargar.
            table.isReserved = true;
            table.isOrderTakingReserved = true;
            table.isCleaningReserved = true;
            table.currentOrder = dish.recipeData;
            table.tableState = TableState.Eating;

            var save = new SaveData();
            Table.PopulateAllTablesSaveData(save);
            SaveData loaded = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(save));

            // Mesa "recargada": limpia visual/estado runtime y restaura desde save.
            table.ClearAllPlacedDishes();
            table.isReserved = true;
            table.isOrderTakingReserved = true;
            table.isCleaningReserved = true;
            table.tableState = TableState.WaitingFood;

            Table.RestoreAllTablesFromSave(loaded);

            Assert.IsTrue(table.needsCleaning, "La mesa no debe quedar bloqueada en Eating sin cliente.");
            Assert.AreEqual(TableState.Dirty, table.tableState, "Debe quedar sucia para poder limpiarse.");
            Assert.IsFalse(table.isReserved, "La reserva de mesa debe liberarse al cargar.");
            Assert.IsFalse(table.isOrderTakingReserved, "La reserva de toma de pedido debe liberarse al cargar.");
            Assert.IsFalse(table.isCleaningReserved, "La reserva de limpieza debe liberarse al cargar.");
            Assert.IsNull(table.currentCustomer, "No debe quedar referencia a cliente tras recarga.");
            Assert.AreEqual(0, table.pendingDinerOrders.Count, "Las órdenes pendientes runtime no deben sobrevivir a la recarga.");
            Assert.AreEqual(TableSlotServingState.EmptyDirty, occupied.servingState,
                "El plato servido huérfano debe pasar a vajilla sucia, no a servido activo.");
            // Bloquea construcción por estar sucia (correcto), pero no por reservas/cliente fantasma.
            Assert.IsTrue(table.needsCleaning, "Debe poder entrar al flujo de limpieza.");
            Assert.IsFalse(table.isCleaningReserved, "No debe quedar reservada de limpieza eternamente.");
        }

        [Test]
        public void Table_RestoreDirtyEntry_ClearsTransientReservations()
        {
            Table table = CreateTestTable("Mesa_Sucia");
            DishInstance dish = CreateTestDish("rec_completo_italiano");
            table.PlaceDish(dish);
            table.MarkDirty();

            var save = new SaveData();
            Table.PopulateAllTablesSaveData(save);
            SaveData loaded = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(save));

            table.FinishCleaning();
            table.isReserved = true;
            table.isOrderTakingReserved = true;
            table.isCleaningReserved = true;
            table.tableState = TableState.Reserved;

            Table.RestoreAllTablesFromSave(loaded);

            Assert.AreEqual(TableState.Dirty, table.tableState);
            Assert.IsTrue(table.needsCleaning);
            Assert.IsFalse(table.isReserved);
            Assert.IsFalse(table.isOrderTakingReserved);
            Assert.IsFalse(table.isCleaningReserved);
        }

        [Test]
        public void DeliveryCounter_RestoreFromSave_IsGuardedAgainstDoubleRestore()
        {
            var go = new GameObject("DeliveryCounter_Test");
            _created.Add(go);
            var counter = go.AddComponent<DeliveryCounter>();

            var data = new SaveData();
            data.deliveryCounterDishes = new List<ReadyDishSaveEntry>();
            data.kitchenCarriedDishes = new List<ReadyDishSaveEntry>();

            counter.RestoreFromSave(data);
            int countAfterFirst = counter.readyDishes.Count;

            // Segunda llamada no debe duplicar ni reinyectar estado.
            data.deliveryCounterDishes.Add(new ReadyDishSaveEntry { recipeID = "rec_no_existe" });
            counter.RestoreFromSave(data);

            Assert.AreEqual(countAfterFirst, counter.readyDishes.Count,
                "RestoreFromSave debe ser idempotente para evitar duplicados al recargar.");
        }

        [Test]
        public void DeliveryCounter_RestoreFromSave_EmptySave_DoesNotCreateDishes()
        {
            var go = new GameObject("DeliveryCounter_Empty");
            _created.Add(go);
            var counter = go.AddComponent<DeliveryCounter>();

            counter.RestoreFromSave(new SaveData());

            Assert.AreEqual(0, counter.readyDishes.Count);
        }
    }
}
#endif
