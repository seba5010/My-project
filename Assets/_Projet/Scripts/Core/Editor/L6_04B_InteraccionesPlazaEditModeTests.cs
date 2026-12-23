using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Characters;
using VillaDelChef.Economy;
using VillaDelChef.Inventory;
using VillaDelChef.URBAN;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Tests
{
    /// <summary>
    /// VDC-L6-04B: interacciones autónomas de la Plaza Gabriela Mistral.
    /// Verifica que la banca bloquea el movimiento al sentarse y lo devuelve al levantarse,
    /// y que el carrito de mote descuenta el precio exacto y agrega una unidad solo con saldo suficiente.
    /// </summary>
    [Category("VDC_L6_04B")]
    public class L6_04B_InteraccionesPlazaEditModeTests
    {
        private GameObject playerObject;
        private PlayerController player;
        private GameObject benchObject;
        private BenchSitPoint bench;
        private GameObject economyObject;
        private EconomyManager economy;
        private GameObject inventoryObject;
        private InventoryManager inventory;
        private GameObject cartObject;
        private MoteCartVendor cart;
        private RecipeSO recipe;
        private SaveManager previousSave;
        private static readonly FieldInfo SaveInstance = typeof(SaveManager).GetField(
            "_instance", BindingFlags.Static | BindingFlags.NonPublic);

        [SetUp]
        public void SetUp()
        {
            playerObject = new GameObject("L604B_Player");
            playerObject.AddComponent<Rigidbody2D>().gravityScale = 0f;
            player = playerObject.AddComponent<PlayerController>();
            playerObject.transform.position = new Vector3(1f, 2f, 0f);

            benchObject = new GameObject("L604B_Bench");
            benchObject.transform.position = new Vector3(5f, 2f, 0f);
            benchObject.AddComponent<BoxCollider2D>();
            bench = benchObject.AddComponent<BenchSitPoint>();

            economyObject = new GameObject("L604B_Economy");
            // Aislar SpendCoins y AddItem de cualquier partida abierta en el editor.
            economyObject.SetActive(false);
            Assert.IsNotNull(SaveInstance);
            previousSave = (SaveManager)SaveInstance.GetValue(null);
            SaveInstance.SetValue(null, economyObject.AddComponent<SaveManager>());
            recipe = ScriptableObject.CreateInstance<RecipeSO>();
            recipe.recipeID = "rec_mote_huesillos";
            economy = economyObject.AddComponent<EconomyManager>();
            SetCoins(economy, 5000);

            inventoryObject = new GameObject("L604B_Inventory");
            inventory = inventoryObject.AddComponent<InventoryManager>();

            cartObject = new GameObject("L604B_Cart");
            cartObject.AddComponent<BoxCollider2D>();
            cart = cartObject.AddComponent<MoteCartVendor>();
        }

        [TearDown]
        public void TearDown()
        {
            if (economyObject != null && SaveInstance != null)
                SaveInstance.SetValue(null, previousSave);
            if (recipe != null) Object.DestroyImmediate(recipe);
            DestroyIfExists(cartObject);
            DestroyIfExists(inventoryObject);
            DestroyIfExists(economyObject);
            DestroyIfExists(benchObject);
            DestroyIfExists(playerObject);
            cart = null;
            inventory = null;
            economy = null;
            bench = null;
            player = null;
        }

        [Test]
        public void SentarseBloqueaElMovimientoYLevantarseLoLibera()
        {
            var body = player.GetComponent<Rigidbody2D>();
            body.linearVelocity = Vector2.right;
            player.SetTouchInput(Vector2.up);
            Assert.IsTrue(player.isActiveAndEnabled, "El jugador debe iniciar habilitado.");

            bench.Sit(player);

            Assert.IsTrue(bench.IsPlayerSeated, "La banca debe registrar al jugador sentado.");
            Assert.AreSame(player, bench.SeatedPlayer);
            Assert.AreEqual(Vector2.zero, body.linearVelocity);
            Assert.AreEqual(Vector2.zero, player.touchMoveInput);
            Assert.IsFalse(player.enabled, "Sentarse debe bloquear el controlador de movimiento.");
            Assert.AreEqual(bench.transform.position.x, player.transform.position.x, 0.001f);
            Assert.AreEqual(bench.transform.position.y, player.transform.position.y, 0.001f);

            bench.Interact();

            Assert.IsFalse(bench.IsPlayerSeated, "Interactuar de nuevo debe levantar al jugador.");
            Assert.IsTrue(player.isActiveAndEnabled, "Levantarse debe devolver el movimiento al jugador.");
            Assert.AreEqual(1f, player.transform.position.x, 0.001f);
            Assert.AreEqual(2f, player.transform.position.y, 0.001f);
        }

        [Test]
        public void ComprarMoteDescuentaElPrecioExactoYAgregaUnaUnidad()
        {
            Assert.AreEqual(1500, cart.PriceClp, "El precio por defecto del mote con huesillos debe ser 1500 CLP.");

            bool comprado = cart.TryBuyOne(out string message, economy, inventory, recipe);

            Assert.IsTrue(comprado, message);
            Assert.AreEqual(3500, economy.Coins, "Debe descontarse exactamente el precio serializado.");
            Assert.AreEqual(1, inventory.GetItemCount("rec_mote_huesillos"),
                "Debe agregarse una unidad con el ID canónico de la receta.");
            Assert.AreEqual(CoinSpendSource.Compra, economy.LastSpendSource);
            Assert.AreEqual(1500, economy.LastSpendAmount);
            Assert.IsFalse(string.IsNullOrWhiteSpace(message), "La compra debe entregar un mensaje para el aviso de esquina.");
        }

        [Test]
        public void ComprarMoteConSaldoInsuficienteNoDescuentaNiAgrega()
        {
            SetCoins(economy, 1499);

            bool comprado = cart.TryBuyOne(out string message, economy, inventory, recipe);

            Assert.IsFalse(comprado, "Con saldo insuficiente la compra debe fallar.");
            Assert.AreEqual(0, economy.LastSpendAmount);
            Assert.AreEqual(CoinSpendSource.Otro, economy.LastSpendSource);
            StringAssert.Contains("monedas suficientes", message);
            Assert.AreEqual(1499, economy.Coins, "Con saldo insuficiente no debe descontarse nada.");
            Assert.AreEqual(0, inventory.GetItemCount("rec_mote_huesillos"),
                "Con saldo insuficiente no debe agregarse ninguna unidad.");
            Assert.IsFalse(string.IsNullOrWhiteSpace(message), "La falta de fondos debe avisarse.");
        }

        private static void SetCoins(EconomyManager manager, int amount)
        {
            FieldInfo coinsField = typeof(EconomyManager).GetField(
                "coins", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(coinsField, "No se encontró el campo privado coins de EconomyManager.");
            coinsField.SetValue(manager, amount);
        }

        private static void DestroyIfExists(GameObject target)
        {
            if (target != null)
                Object.DestroyImmediate(target);
        }
    }
}
