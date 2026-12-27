#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Characters;
using VillaDelChef.Workers;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_KITCHEN_DEPTH")]
    public sealed class WorkerDepthSortingEditModeTests
    {
        private readonly List<Object> tracked = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object item in tracked)
            {
                if (item != null) Object.DestroyImmediate(item);
            }

            tracked.Clear();
        }

        [Test]
        public void WorkerAndPlayer_SamePosition_SameDepthSorting_AndCorridorIsBetweenNorthAndSouthWalls()
        {
            // Muebles de referencia: pared norte (y=-6.5) y pared sur (y=-10.5).
            int northWallOrder = PlayerController.GetDepthSortingOrder(-6.5f);
            int southWallOrder = PlayerController.GetDepthSortingOrder(-10.5f);

            // Pasillo central de cocina: y entre -9.5 y -7.5.
            float corridorY = -8.5f;
            int corridorOrder = PlayerController.GetDepthSortingOrder(corridorY);

            var playerGo = Track(new GameObject("Player_DepthTest"));
            var playerSr = playerGo.AddComponent<SpriteRenderer>();
            var player = playerGo.AddComponent<PlayerController>();
            // Inicializar spriteRenderer por reflexión ya que en EditMode no corren Awake/Start
            typeof(PlayerController).GetField("spriteRenderer", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(player, playerSr);
            playerGo.transform.position = new Vector3(12f, corridorY, 0f);

            var workerGo = Track(new GameObject("Worker_DepthTest"));
            workerGo.AddComponent<SpriteRenderer>();
            var worker = workerGo.AddComponent<WorkerController>();
            workerGo.transform.position = new Vector3(12f, corridorY, 0f);

            typeof(PlayerController).GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(player, null);
            typeof(WorkerController).GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(worker, null);

            SpriteRenderer workerSr = workerGo.GetComponent<SpriteRenderer>();

            Assert.AreEqual(playerSr.sortingOrder, workerSr.sortingOrder,
                "Jugador y ayudante en la misma posición deben tener el mismo sortingOrder.");
            Assert.AreEqual(corridorOrder, workerSr.sortingOrder,
                "El ayudante debe usar la fórmula de profundidad por pies del jugador.");
            Assert.Greater(workerSr.sortingOrder, northWallOrder,
                "En el pasillo el ayudante debe dibujarse delante de los muebles de la pared norte (y=-6.5).");
            Assert.Less(workerSr.sortingOrder, southWallOrder,
                "En el pasillo el ayudante debe dibujarse detrás de los muebles de la pared sur (y=-10.5).");
        }

        [Test]
        public void GetDepthSortingOrder_MatchesExpectedCorridorAndWallValues()
        {
            Assert.AreEqual(75, PlayerController.GetDepthSortingOrder(-6.5f), "Pared norte y=-6.5");
            Assert.AreEqual(115, PlayerController.GetDepthSortingOrder(-10.5f), "Pared sur y=-10.5");
            Assert.AreEqual(95, PlayerController.GetDepthSortingOrder(-8.5f), "Pasillo y=-8.5");
            Assert.Greater(PlayerController.GetDepthSortingOrder(-7.5f), PlayerController.GetDepthSortingOrder(-6.5f));
            Assert.Less(PlayerController.GetDepthSortingOrder(-9.5f), PlayerController.GetDepthSortingOrder(-10.5f));
        }

        [Test]
        public void Hud_SeDibujaSobreLosPersonajes_EnTodoElRestaurante()
        {
            int front = PlayerController.GetDepthSortingOrder(-11.5f) + 1; // +1: el plato que lleva en la mano
            Assert.Greater(UI.KitchenStationView.HudSortingOrder, front, "Un personaje junto a la pared sur tapaba la franja de compras");
            string scene = System.IO.File.ReadAllText("Assets/_Projet/Scenes/02_Restaurant.unity");
            StringAssert.Contains("  m_SortingOrder: " + UI.KitchenStationView.HudSortingOrder + "\n",
                scene.Replace("\r\n", "\n"), "La escena debe usar la misma capa");
        }

        private T Track<T>(T item) where T : Object
        {
            tracked.Add(item);
            return item;
        }
    }
}
#endif
