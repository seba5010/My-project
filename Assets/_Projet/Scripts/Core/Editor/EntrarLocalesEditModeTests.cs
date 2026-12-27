#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.Characters;
using VillaDelChef.EditorTools;
using VillaDelChef.NPC;
using VillaDelChef.URBAN.Interiores;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_INTERIORES")]
    public sealed class EntrarLocalesEditModeTests
    {
        private Scene _testScene;

        [SetUp]
        public void SetUp()
        {
            EditModeSceneTestUtil.EnsureAdditiveSceneCreationAllowed("EntrarLocalesEditModeTests");
            _testScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(_testScene);
        }

        [TearDown]
        public void TearDown()
        {
            ShopTransitionManager.ResetTransitionStateForTests();
            if (_testScene.IsValid() && _testScene.isLoaded)
            {
                EditorSceneManager.CloseScene(_testScene, true);
            }
        }

        [Test]
        public void ResolverEscenaRetorno_RegresaAEscenaDeOrigen_ParaCiudadBaseVicunaYRestaurante()
        {
            Assert.AreEqual("Ciudad_Base", ShopTransitionManager.ResolverEscenaRetorno("Ciudad_Base"));
            Assert.AreEqual("05_Vicuna", ShopTransitionManager.ResolverEscenaRetorno("05_Vicuna"));
            Assert.AreEqual("02_Restaurant", ShopTransitionManager.ResolverEscenaRetorno("02_Restaurant"));
            Assert.AreEqual("05_Vicuna", ShopTransitionManager.ResolverEscenaRetorno(string.Empty));
        }

        [Test]
        public void CatalogoExiste_BancoPatitoUsaDatos_YSieteTiendasNo()
        {
            Assert.IsTrue(InteriorLocalCatalogo.Existe("banco_patito"),
                "banco_patito debe existir en Resources/Interiores/.");

            string[] tiendas =
            {
                "shop_elena",
                "shop_bruno",
                "shop_tomas",
                "shop_marina",
                "shop_lucas",
                "shop_sofia",
                "shop_amelia",
                "shop_condimentos"
            };

            for (int i = 0; i < tiendas.Length; i++)
            {
                Assert.IsFalse(InteriorLocalCatalogo.Existe(tiendas[i]),
                    $"La tienda '{tiendas[i]}' no debe usar interior por JSON.");
            }
        }

        [Test]
        public void OrdenPorPie_CoincideConJugador_YFondoQuedaDebajoDeTodo()
        {
            float[] alturasY = { -10f, -2.5f, 0f, 0.3f, 2.0f, 7.28125f, 8.0f };
            for (int i = 0; i < alturasY.Length; i++)
            {
                float y = alturasY[i];
                int ordenMueble = InteriorLocalConstructor.OrdenPorPie(y);
                int ordenJugador = PlayerController.GetDepthSortingOrder(y);
                Assert.AreEqual(ordenJugador, ordenMueble,
                    $"El orden de dibujo para y={y} debe coincidir entre mueble/persona y jugador.");
                Assert.Less(InteriorLocalConstructor.OrdenFondo, ordenMueble,
                    $"El fondo siempre debe quedar debajo de todo para y={y}.");
            }
        }

        [Test]
        public void ZonaSalida_NoSeDisparaAlAparecer_Y_SeArmaTrasSalirDeElla()
        {
            InteriorLocalDatos datos = InteriorLocalCatalogo.Cargar("banco_patito");
            Assert.IsNotNull(datos);

            var padre = new GameObject("ContenedorPrueba");
            SceneManager.MoveGameObjectToScene(padre, _testScene);

            GameObject root = InteriorLocalConstructor.Construir(datos, padre.transform);
            Assert.IsNotNull(root);

            Transform salidaT = root.transform.Find("Salida");
            Assert.IsNotNull(salidaT);
            InteriorLocalSalidaTrigger trigger = salidaT.GetComponent<InteriorLocalSalidaTrigger>();
            Assert.IsNotNull(trigger);

            var jugadorGo = new GameObject("JugadorPrueba");
            SceneManager.MoveGameObjectToScene(jugadorGo, _testScene);
            jugadorGo.tag = "Player";
            BoxCollider2D jugadorCol = jugadorGo.AddComponent<BoxCollider2D>();
            jugadorCol.size = new Vector2(0.5f, 0.5f);
            jugadorGo.transform.position = new Vector3(
                datos.entradaX / InteriorLocalCatalogo.PxPorCasilla,
                datos.entradaY / InteriorLocalCatalogo.PxPorCasilla,
                0f);

            int salidasDisparadas = 0;
            void OnAccion(string accion, string idLocal)
            {
                if (string.Equals(accion, "salir", StringComparison.OrdinalIgnoreCase))
                {
                    salidasDisparadas++;
                }
            }

            InteriorLocalInteraccion.AccionPedida += OnAccion;
            try
            {
                Assert.IsFalse(trigger.EstaArmada,
                    "La zona de salida debe iniciar desarmada para no salir al aparecer.");
                Assert.IsFalse(trigger.IntentarDispararSalida(jugadorCol),
                    "No debe disparar salida mientras esta desarmada.");
                Assert.AreEqual(0, salidasDisparadas);

                // Simular que el jugador estuvo fuera de la zona de salida
                trigger.EvaluarEstadoConJugador(new Vector2(
                    datos.entradaX / InteriorLocalCatalogo.PxPorCasilla,
                    datos.entradaY / InteriorLocalCatalogo.PxPorCasilla + 2.5f));
                Assert.IsTrue(trigger.EstaArmada,
                    "La zona debe armarse despues de que el jugador estuvo fuera de ella.");

                // Al volver a pisar la zona armada, si dispara la salida
                Assert.IsTrue(trigger.IntentarDispararSalida(jugadorCol));
                Assert.AreEqual(1, salidasDisparadas);
            }
            finally
            {
                InteriorLocalInteraccion.AccionPedida -= OnAccion;
            }
        }

        [Test]
        public void LocalSinDatos_NoCambiaDeEscena()
        {
            ShopTransitionManager.ResetTransitionStateForTests();
            bool entro = ShopTransitionManager.EnterShop("local_inexistente_253", "Local Cerrado", "", Vector3.zero);
            Assert.IsFalse(entro, "Un local sin JSON ni fondo no debe iniciar transicion.");
            Assert.IsFalse(ShopTransitionManager.IsTransitioning, "No debe quedar en estado de transicion.");
        }

        [Test]
        public void LugaresDeLaTabla_TienenUnaSolaPuerta()
        {
            PlazaCompositionBuilder.BuildVicunaCity2026InScene(_testScene);

            var allDoors = new List<ShopDoorTrigger>();
            var solidColliders = new List<BoxCollider2D>();
            GameObject[] roots = _testScene.GetRootGameObjects();
            for (int r = 0; r < roots.Length; r++)
            {
                if (roots[r] == null) continue;
                allDoors.AddRange(roots[r].GetComponentsInChildren<ShopDoorTrigger>(true));
                foreach (BoxCollider2D col in roots[r].GetComponentsInChildren<BoxCollider2D>(true))
                {
                    if (col != null && col.enabled && !col.isTrigger)
                    {
                        solidColliders.Add(col);
                    }
                }
            }

            IReadOnlyDictionary<string, (string interiorId, string displayName, float doorLocalX, float doorWidth)> specs =
                PlazaCompositionBuilder.GetPoiInteriorDoorSpecsForTests();

            foreach (var kvp in specs)
            {
                string expectedId = kvp.Value.interiorId;
                List<ShopDoorTrigger> matches = allDoors.FindAll(d =>
                    d != null && string.Equals(d.shopID, expectedId, StringComparison.OrdinalIgnoreCase));

                Assert.AreEqual(1, matches.Count,
                    $"El local '{expectedId}' ({kvp.Key}) debe tener exactamente una puerta en la ciudad.");

                ShopDoorTrigger door = matches[0];
                BoxCollider2D col = door.GetComponent<BoxCollider2D>();
                Assert.IsNotNull(col, $"La puerta de '{expectedId}' debe tener BoxCollider2D.");
                Assert.IsTrue(col.enabled && col.isTrigger, $"La puerta de '{expectedId}' debe ser trigger.");

                Vector3 returnPos = (door.transform.parent != null ? door.transform.parent.position : door.transform.position) + door.returnOffset;
                for (int c = 0; c < solidColliders.Count; c++)
                {
                    Assert.IsFalse(solidColliders[c].bounds.Contains(returnPos),
                        $"El punto de regreso {returnPos} de '{expectedId}' no debe caer dentro de '{solidColliders[c].name}'.");
                }
            }
        }
    }
}
#endif
