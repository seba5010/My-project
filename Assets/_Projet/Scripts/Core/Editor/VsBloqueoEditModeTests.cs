using System;
using System.Reflection;
using System.Runtime.Serialization;
using NUnit.Framework;
using VillaDelChef.EditorTools;
using UnityEngine;
using VillaDelChef.Network;
using VillaDelChef.Network.Modes;
using VillaDelChef.Network.Protocol;

namespace VillaDelChef.Core.Editor
{
    [TestFixture]
    public class VsBloqueoEditModeTests
    {
        private GameObject _holder;
        private MultiplayerManager _previousMultiplayerInstance;
        private ChefVsChefController _previousVsInstance;
        private bool _previousQaUnlock;

        private NivelDePrueba _nivel;

        [SetUp]
        public void SetUp()
        {
            _nivel = new NivelDePrueba(4);
            _holder = new GameObject("VsBloqueoEditModeTests_Holder");
            _previousQaUnlock = ChefVsChefController.QaPlaytestUnlockEnabled;
            ChefVsChefController.QaPlaytestUnlockEnabled = false;

            _previousMultiplayerInstance = MultiplayerManager.Instance;
            _previousVsInstance = ChefVsChefController.Instance;

            SetStaticField(typeof(ChefVsChefController), "qaPlaytestUnlockEnabled", false);
            SetStaticProperty(typeof(ChefVsChefController), "Instance", null);
            SetStaticField(typeof(MultiplayerManager), "_instance", null);
        }

        [TearDown]
        public void TearDown()
        {
            ChefVsChefController.QaPlaytestUnlockEnabled = _previousQaUnlock;
            _nivel?.Dispose();
            _nivel = null;

            SetStaticProperty(typeof(ChefVsChefController), "Instance", _previousVsInstance);
            SetStaticField(typeof(MultiplayerManager), "_instance", _previousMultiplayerInstance);

            ArenaVsRuntimeZone.ExitActiveArena();
            CleanupArenaInstance();

            if (_holder != null)
                UnityEngine.Object.DestroyImmediate(_holder);

            // Limpieza defensiva de objetos creados por el flujo bajo prueba.
            var strayRemoteChef = GameObject.Find("RemoteChef_ChefRemoto");
            if (strayRemoteChef != null)
                UnityEngine.Object.DestroyImmediate(strayRemoteChef);

            var strayArena = GameObject.Find("ArenaVsRuntimeZone");
            if (strayArena != null)
                UnityEngine.Object.DestroyImmediate(strayArena);

            var strayArenaWorld = GameObject.Find("ArenaVs_IsolatedWorld");
            if (strayArenaWorld != null)
                UnityEngine.Object.DestroyImmediate(strayArenaWorld);

            var scoreboard = UnityEngine.Object.FindAnyObjectByType<VillaDelChef.UI.Multiplayer.LiveSalesScoreboardUI>(FindObjectsInactive.Include);
            if (scoreboard != null)
                UnityEngine.Object.DestroyImmediate(scoreboard.gameObject);
        }

        [Test]
        public void MultiplayerManager_SinNivel_NoCreaNiEntraASalas()
        {
            var mm = CreateUninitializedManager();

            Assert.IsFalse(mm.HostSession("Sala", MultiplayerGameMode.Coop, 7777));
            Assert.IsFalse(mm.JoinSession("127.0.0.1", 7777, MultiplayerGameMode.RecipeTrading));
            Assert.AreEqual(NetworkRole.None, mm.Role);
        }

        [Test]
        public void MultiplayerManager_HandshakeVsNivel5_IniciaPartida()
        {
            _nivel.Nivel = 5;
            var controller = _holder.AddComponent<ChefVsChefController>();
            SetStaticProperty(typeof(ChefVsChefController), "Instance", controller);
            controller.ResetMatch();

            var mm = CreateUninitializedManager();
            SetInstanceField(mm, "<Role>k__BackingField", NetworkRole.Host);
            SetInstanceField(mm, "<ActiveMode>k__BackingField", MultiplayerGameMode.ChefVsChef);
            var packet = new NetworkPacket(NetworkPacketType.HelloHandshake, "remote", new HandshakePayload
            {
                playerName = "ChefRemoto", characterId = "camilo", outfit = "ChefWhite",
                gameMode = "ChefVsChef", protocolVersion = 1
            });
            typeof(MultiplayerManager).GetMethod("ProcessPacket", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(mm, new object[] { packet });

            Assert.AreEqual(ChefVsChefState.InMatch, controller.State);
        }

        [Test]
        public void MultiplayerManager_HandshakeVsBloqueado_NoIniciaPartida()
        {
            var controller = _holder.AddComponent<ChefVsChefController>();
            SetStaticProperty(typeof(ChefVsChefController), "Instance", controller);
            controller.ResetMatch();

            var mm = CreateUninitializedManager();
            SetInstanceField(mm, "<Role>k__BackingField", NetworkRole.Host);
            SetInstanceField(mm, "<ActiveMode>k__BackingField", MultiplayerGameMode.ChefVsChef);

            var packet = new NetworkPacket(NetworkPacketType.HelloHandshake, "remote", new HandshakePayload
            {
                playerName = "ChefRemoto",
                characterId = "camilo",
                outfit = "ChefWhite",
                gameMode = "ChefVsChef",
                protocolVersion = 1
            });

            MethodInfo processPacket = typeof(MultiplayerManager).GetMethod("ProcessPacket", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(processPacket, "MultiplayerManager.ProcessPacket no encontrado.");
            processPacket.Invoke(mm, new object[] { packet });

            Assert.AreEqual(ChefVsChefState.Idle, controller.State, "Un handshake VS bloqueado no debe iniciar la partida.");
            Assert.AreEqual(0, controller.LocalSalesCoins, "No debe mutar estado de partida al rechazar.");
        }

        [Test]
        public void MultiplayerManager_HandshakeVsDesbloqueadoQa_IniciaPartida()
        {
            if (!ChefVsChefController.CanPlaytestVs)
                Assert.Ignore("El desbloqueo QA solo aplica en editor/development build.");

            ChefVsChefController.QaPlaytestUnlockEnabled = true;
            Assert.IsTrue(ChefVsChefController.IsVsModeUnlocked, "Precondición: QA unlock debe estar activo.");

            var controller = _holder.AddComponent<ChefVsChefController>();
            SetStaticProperty(typeof(ChefVsChefController), "Instance", controller);
            controller.ResetMatch();

            var mm = CreateUninitializedManager();
            SetInstanceField(mm, "<Role>k__BackingField", NetworkRole.Host);
            SetInstanceField(mm, "<ActiveMode>k__BackingField", MultiplayerGameMode.ChefVsChef);

            var packet = new NetworkPacket(NetworkPacketType.HelloHandshake, "remote", new HandshakePayload
            {
                playerName = "ChefRemoto",
                characterId = "camilo",
                outfit = "ChefWhite",
                gameMode = "ChefVsChef",
                protocolVersion = 1
            });

            MethodInfo processPacket = typeof(MultiplayerManager).GetMethod("ProcessPacket", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(processPacket, "MultiplayerManager.ProcessPacket no encontrado.");
            processPacket.Invoke(mm, new object[] { packet });

            Assert.AreEqual(ChefVsChefState.InMatch, controller.State, "Con QA unlock activo, el handshake VS debe iniciar partida como antes.");
        }

        [Test]
        public void ArenaVsRuntimeZone_LaunchIsolatedArena_Bloqueado_NoInstanciaNiEntra()
        {
            CleanupArenaInstance();

            ArenaVsRuntimeZone result = ArenaVsRuntimeZone.LaunchIsolatedArena();

            Assert.IsNull(result, "La arena no debe lanzarse cuando el VS está bloqueado.");
            Assert.IsNull(ArenaVsRuntimeZone.Instance, "No debe quedar instancia de arena al rechazar el lanzamiento.");
            Assert.IsFalse(ArenaVsRuntimeZone.IsArenaMatchActive, "No debe marcarse arena activa al rechazar.");
            Assert.IsNull(GameObject.Find("ArenaVsRuntimeZone"), "No debe crear GameObject de arena bloqueada.");
        }

        [Test]
        public void ArenaVsRuntimeZone_LaunchIsolatedArena_QaDesbloqueado_ConservaEntrada()
        {
            if (!ChefVsChefController.CanPlaytestVs)
                Assert.Ignore("El desbloqueo QA solo aplica en editor/development build.");

            ChefVsChefController.QaPlaytestUnlockEnabled = true;
            Assert.IsTrue(ChefVsChefController.IsVsModeUnlocked, "Precondición: QA unlock debe estar activo.");
            CleanupArenaInstance();

            var controller = _holder.AddComponent<ChefVsChefController>();
            SetStaticProperty(typeof(ChefVsChefController), "Instance", controller);
            controller.ResetMatch();

            ArenaVsRuntimeZone result = ArenaVsRuntimeZone.LaunchIsolatedArena();

            Assert.IsNotNull(result, "Con QA unlock activo, la arena debe lanzarse.");
            Assert.IsTrue(ArenaVsRuntimeZone.IsArenaMatchActive, "Con QA unlock activo, la arena debe quedar activa.");

            ArenaVsRuntimeZone.ExitActiveArena();
        }

        private MultiplayerManager CreateUninitializedManager()
        {
            var go = new GameObject("MultiplayerManager_Test");
            go.SetActive(false);
            go.transform.SetParent(_holder.transform, false);
            // AddComponent en GO inactivo no ejecuta Awake en edit mode: evita DontDestroyOnLoad/red real.
            return go.AddComponent<MultiplayerManager>();
        }

        private static void CleanupArenaInstance()
        {
            ArenaVsRuntimeZone existing = ArenaVsRuntimeZone.Instance;
            if (existing != null)
            {
                UnityEngine.Object.DestroyImmediate(existing.gameObject);
            }

            SetStaticProperty(typeof(ArenaVsRuntimeZone), "Instance", null);

            var arenaGo = GameObject.Find("ArenaVsRuntimeZone");
            if (arenaGo != null)
                UnityEngine.Object.DestroyImmediate(arenaGo);

            var arenaWorld = GameObject.Find("ArenaVs_IsolatedWorld");
            if (arenaWorld != null)
                UnityEngine.Object.DestroyImmediate(arenaWorld);
        }

        private static void SetInstanceField(object target, string fieldName, object value)
        {
            Assert.IsNotNull(target, "Target null para reflexión.");
            Type type = target.GetType();
            FieldInfo field = null;
            while (type != null && field == null)
            {
                field = type.GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                type = type.BaseType;
            }

            Assert.IsNotNull(field, $"Campo {fieldName} no encontrado en {target.GetType().Name}.");
            field.SetValue(target, value);
        }

        private static void SetStaticField(Type type, string fieldName, object value)
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"Campo estático {fieldName} no encontrado en {type.Name}.");
            field.SetValue(null, value);
        }

        private static void SetStaticProperty(Type type, string propertyName, object value)
        {
            PropertyInfo prop = type.GetProperty(propertyName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(prop, $"Propiedad estática {propertyName} no encontrada en {type.Name}.");
            MethodInfo setter = prop.GetSetMethod(true);
            Assert.IsNotNull(setter, $"Setter no encontrado para {type.Name}.{propertyName}.");
            setter.Invoke(null, new object[] { value });
        }
    }
}
