#if UNITY_EDITOR
using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Characters;
using VillaDelChef.Core;
using VillaDelChef.Discovery;
using VillaDelChef.NPC;
using VillaDelChef.Save;
using VillaDelChef.URBAN;
using Object = UnityEngine.Object;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// L4-12 (ESCENA_CIUDAD_278): la ciudad de Vicuña puede jugarse por secciones en
    /// Ciudad_Base. Estas pruebas garantizan que jugador, guardado, transiciones y
    /// bootstraps reconozcan cualquier escena de ciudad sin depender exclusivamente
    /// de 05_Vicuna, sin abrir la ciudad al público (CityAccessConfig intacto).
    /// </summary>
    [Category("ESCENA_CIUDAD")]
    public sealed class EscenaCiudadBaseEditModeTests
    {
        private static readonly FieldInfo CanLoadProbe =
            typeof(SceneAvailability).GetField("CanLoadForTests", BindingFlags.Static | BindingFlags.NonPublic);
        private static readonly FieldInfo SaveInstanceField =
            typeof(SaveManager).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic);

        private object _previousProbe;
        private object _previousSaveInstance;

        /// <summary>Mock polimórfico R19 de SaveManager: nunca toca el archivo real.</summary>
        private sealed class MockSaveManager : SaveManager
        {
            private SaveData mockData = new SaveData();

            public override SaveData CurrentSave
            {
                get => mockData;
                set => mockData = value;
            }

            public override SaveData SaveData => mockData;

            public override void MarkDirty()
            {
                isSaveDirty = true;
            }
        }

        [SetUp]
        public void SetUp()
        {
            Assert.IsNotNull(CanLoadProbe, "SceneAvailability.CanLoadForTests no encontrado.");
            Assert.IsNotNull(SaveInstanceField, "SaveManager._instance no encontrado.");
            _previousProbe = CanLoadProbe.GetValue(null);
            _previousSaveInstance = SaveInstanceField.GetValue(null);
            CanLoadProbe.SetValue(null, null);
            SaveInstanceField.SetValue(null, null);
            ShopTransitionManager.ResetTransitionStateForTests();
        }

        [TearDown]
        public void TearDown()
        {
            ShopTransitionManager.ResetTransitionStateForTests();
            SaveInstanceField.SetValue(null, _previousSaveInstance);
            CanLoadProbe.SetValue(null, _previousProbe);
        }

        [Test]
        public void VelocidadParaEscena_CiudadBaseYVicuna_UsaVelocidadExterior()
        {
            var go = new GameObject("Test_VelocidadEscenaCiudad");
            go.SetActive(false);
            try
            {
                var jugador = go.AddComponent<PlayerController>();
                float velocidadBase = jugador.moveSpeed;

                Assert.Greater(jugador.VelocidadParaEscena(CiudadSecciones.EscenaBase), velocidadBase,
                    "Ciudad_Base debe usar la velocidad exterior.");
                Assert.AreEqual(jugador.VelocidadParaEscena("05_Vicuna"), jugador.VelocidadParaEscena(CiudadSecciones.EscenaBase),
                    "Ciudad_Base y 05_Vicuna deben compartir la misma velocidad exterior.");
                Assert.AreEqual(velocidadBase, jugador.VelocidadParaEscena("02_Restaurant"));
                Assert.AreEqual(velocidadBase, jugador.VelocidadParaEscena("04_ShopInterior"));
                Assert.AreEqual(velocidadBase, jugador.VelocidadParaEscena(string.Empty));
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void LimitesCaminata_CiudadBase_PermitenTodoVicunaCentro()
        {
            Vector2 minInicial = new Vector2(-13.5f, -21.5f);
            Vector2 maxInicial = new Vector2(73.5f, 41.5f);

            PlayerController.ResolverLimitesCaminataEscena(
                CiudadSecciones.EscenaBase,
                tieneLimitesPropios: false,
                minInicial,
                maxInicial,
                out Vector2 min,
                out Vector2 max);

            Assert.Greater(max.x, 190f, "Ciudad_Base no debe quedar limitado al antiguo borde del restaurante.");
            Assert.Greater(max.y, 181f);
            Assert.Less(min.x, -94f);
            Assert.Less(min.y, 14f);

            Vector2[] puntos = { new Vector2(-94f, 181f), new Vector2(190f, 100f), new Vector2(88f, 14f) };
            for (int i = 0; i < puntos.Length; i++)
            {
                Vector2 punto = puntos[i];
                Assert.IsTrue(punto.x >= min.x && punto.x <= max.x && punto.y >= min.y && punto.y <= max.y,
                    $"El punto {punto} debe quedar dentro de los límites de caminata de Ciudad_Base ({min}..{max}).");
            }

            PlayerController.ResolverLimitesCaminataEscena(
                "05_Vicuna", false, minInicial, maxInicial, out Vector2 minVicuna, out Vector2 maxVicuna);
            Assert.AreEqual(min, minVicuna);
            Assert.AreEqual(max, maxVicuna);

            PlayerController.ResolverLimitesCaminataEscena(
                CiudadSecciones.EscenaBase, true, minInicial, maxInicial, out Vector2 minPropio, out Vector2 maxPropio);
            Assert.AreEqual(minInicial, minPropio, "Los límites propios (interiores) no deben sobrescribirse.");
            Assert.AreEqual(maxInicial, maxPropio, "Los límites propios (interiores) no deben sobrescribirse.");

            // El comportamiento histórico fuera de la ciudad (restaurante) se conserva intacto.
            PlayerController.ResolverLimitesCaminataEscena(
                ShopTransitionManager.RestaurantSceneName, false,
                new Vector2(-6f, -4f), new Vector2(6f, 4f),
                out Vector2 minRestaurante, out Vector2 maxRestaurante);
            Assert.AreEqual(new Vector2(-13.5f, -21.5f), minRestaurante);
            Assert.AreEqual(new Vector2(73.5f, 41.5f), maxRestaurante);
        }

        [Test]
        public void SaveManager_IsNonRestaurantGameplayScene_ReconoceCiudadBase()
        {
            Assert.IsTrue(SaveManager.IsNonRestaurantGameplayScene(CiudadSecciones.EscenaBase));
            Assert.IsTrue(SaveManager.IsNonRestaurantGameplayScene("05_Vicuna"));
            Assert.IsTrue(SaveManager.IsNonRestaurantGameplayScene(ShopTransitionManager.ShopInteriorSceneName));
            Assert.IsFalse(SaveManager.IsNonRestaurantGameplayScene(ShopTransitionManager.RestaurantSceneName));
            Assert.IsFalse(SaveManager.IsNonRestaurantGameplayScene("03_Prologue"));
            Assert.IsFalse(SaveManager.IsNonRestaurantGameplayScene(null));
        }

        [Test]
        public void EscenaCiudadParaCargar_PrefiereCiudadBase_SiEstaDisponible()
        {
            CanLoadProbe.SetValue(null, new Func<string, bool>(
                s => string.Equals(s, CiudadSecciones.EscenaBase, StringComparison.OrdinalIgnoreCase)));
            Assert.AreEqual(CiudadSecciones.EscenaBase, ShopTransitionManager.EscenaCiudadParaCargar());

            CanLoadProbe.SetValue(null, new Func<string, bool>(
                s => string.Equals(s, ShopTransitionManager.CitySceneName, StringComparison.OrdinalIgnoreCase)));
            Assert.AreEqual(ShopTransitionManager.CitySceneName, ShopTransitionManager.EscenaCiudadParaCargar());

            CanLoadProbe.SetValue(null, new Func<string, bool>(_ => false));
            Assert.AreEqual(ShopTransitionManager.CitySceneName, ShopTransitionManager.EscenaCiudadParaCargar());
        }

        [Test]
        public void SyncCurrentSceneToSave_CiudadBase_PersisteVicunaCanonica()
        {
            var host = new GameObject("Test_EscenaCiudadBase_Save");
            host.SetActive(false); // Evita Awake y el acceso al guardado real.
            try
            {
                MockSaveManager mock = host.AddComponent<MockSaveManager>();
                mock.CurrentSave = new SaveData { currentSceneName = ShopTransitionManager.RestaurantSceneName };
                SaveInstanceField.SetValue(null, mock);

                ShopTransitionManager.SyncCurrentSceneToSave(CiudadSecciones.EscenaBase);
                Assert.AreEqual(ShopTransitionManager.CitySceneName, mock.CurrentSave.currentSceneName,
                    "Ciudad_Base debe persistirse con el nombre canónico 05_Vicuna.");
                Assert.IsTrue(mock.isSaveDirty, "El cambio de escena debe marcar el guardado como sucio.");

                mock.isSaveDirty = false;
                ShopTransitionManager.SyncCurrentSceneToSave(ShopTransitionManager.CitySceneName);
                Assert.IsFalse(mock.isSaveDirty, "Si ya está en 05_Vicuna no debe marcar cambios.");

                ShopTransitionManager.SyncCurrentSceneToSave(ShopTransitionManager.ShopInteriorSceneName);
                Assert.AreEqual(ShopTransitionManager.CitySceneName, mock.CurrentSave.currentSceneName,
                    "Una escena no jugable no debe sobrescribir la escena actual.");

                mock.CurrentSave = new SaveData
                {
                    hasStartedGame = true,
                    prologueCompleted = true,
                    currentSceneName = CiudadSecciones.EscenaBase
                };
                // GetTargetGameplayScene lee el campo privado, no la propiedad del doble de prueba
                typeof(SaveManager).GetField("currentSaveData",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                    .SetValue(mock, mock.CurrentSave);
                Assert.AreEqual(ShopTransitionManager.RestaurantSceneName, mock.GetTargetGameplayScene(),
                    "Un guardado de Ciudad_Base debe reanudar por la puerta del restaurante.");
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void TransicionCiudad_CiudadBase_ConsumeSpawnYNormalizaRetornoHeredado()
        {
            CanLoadProbe.SetValue(null, new Func<string, bool>(s =>
                string.Equals(s, CiudadSecciones.EscenaBase, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(s, ShopTransitionManager.CitySceneName, StringComparison.OrdinalIgnoreCase)));
            Vector3 posicion = new Vector3(4f, 2f, 0f);

            ShopTransitionManager.PrepareTransitionToCity(posicion);
            Assert.AreEqual(CiudadSecciones.EscenaBase, ShopTransitionManager.ReturnSceneName,
                "La transición debe apuntar a Ciudad_Base cuando está disponible.");
            Assert.IsTrue(ShopTransitionManager.ConsumePendingSpawnPosition(CiudadSecciones.EscenaBase, out Vector3 spawn));
            Assert.AreEqual(posicion, spawn);

            // Un retorno heredado con el nombre antiguo 05_Vicuna también se consume en Ciudad_Base.
            ShopTransitionManager.ReturnSceneName = ShopTransitionManager.CitySceneName;
            ShopTransitionManager.ReturnPosition = posicion;
            ShopTransitionManager.HasReturnPosition = true;
            Assert.IsTrue(ShopTransitionManager.ConsumePendingSpawnPosition(CiudadSecciones.EscenaBase, out Vector3 spawnHeredado));
            Assert.AreEqual(posicion, spawnHeredado);
        }

        [Test]
        public void Discovery_GetSpotSpecs_CiudadBase_EquivaleAVicuna()
        {
            var enBase = RecipeDiscoveryWorldBootstrap.GetSpotSpecs(CiudadSecciones.EscenaBase, cityAccessible: true);
            var enVicuna = RecipeDiscoveryWorldBootstrap.GetSpotSpecs("05_Vicuna", cityAccessible: true);

            Assert.AreEqual(enVicuna.Count, enBase.Count);
            Assert.AreEqual(2, enBase.Count, "La ciudad debe conservar sus dos escondites de recetas.");
            Assert.AreEqual(enVicuna[0].name, enBase[0].name);
            Assert.AreEqual(enVicuna[1].name, enBase[1].name);
        }
    }
}
#endif
