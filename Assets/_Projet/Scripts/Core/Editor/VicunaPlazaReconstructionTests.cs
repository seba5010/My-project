using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.Characters;
using VillaDelChef.Core;
using VillaDelChef.EditorTools;
using VillaDelChef.PlayerInput;
using VillaDelChef.URBAN;

namespace VillaDelChef.EditorTests
{
    public sealed class VicunaPlazaReconstructionTests
    {
        private const string MemorialHash = "D15DF0B9363E207928FE8911E223292D56A7D311EE14FD72E907CF92A9A84FA8";
        private const string TorreHash = "18DC504A34E82092B4A173E84F5B77AA68D50A7F5D8324A75DE995C231578C59";

        private GameObject root;
        private VicunaWorldCoordinateSystem coordinates;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("VicunaCoordinates_Test");
            coordinates = root.AddComponent<VicunaWorldCoordinateSystem>();
            coordinates.RestorePrototypeAnchors();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(root);
        }

        [Test]
        public void GEO001_FourStreetBoundariesExist()
        {
            AssertAnchor(VicunaWorldCoordinateSystem.AnchorId.PlazaNorthBoundary);
            AssertAnchor(VicunaWorldCoordinateSystem.AnchorId.PlazaSouthBoundary);
            AssertAnchor(VicunaWorldCoordinateSystem.AnchorId.PlazaWestBoundary);
            AssertAnchor(VicunaWorldCoordinateSystem.AnchorId.PlazaEastBoundary);
        }

        [Test]
        public void GEO002_StreetBoundariesKeepTheirRelativeOrientation()
        {
            Vector3 north = coordinates.GetWorldAnchor(VicunaWorldCoordinateSystem.AnchorId.PlazaNorthBoundary);
            Vector3 south = coordinates.GetWorldAnchor(VicunaWorldCoordinateSystem.AnchorId.PlazaSouthBoundary);
            Vector3 west = coordinates.GetWorldAnchor(VicunaWorldCoordinateSystem.AnchorId.PlazaWestBoundary);
            Vector3 east = coordinates.GetWorldAnchor(VicunaWorldCoordinateSystem.AnchorId.PlazaEastBoundary);

            Assert.Greater(north.y, south.y);
            Assert.Greater(east.x, west.x);
            Assert.That(north.x, Is.EqualTo(south.x).Within(0.001f));
            Assert.That(east.y, Is.EqualTo(west.y).Within(0.001f));
        }

        [Test]
        public void GEO003_TorreBauerIsOutsidePlazaInterior()
        {
            Vector3 world = coordinates.GetWorldAnchor(VicunaWorldCoordinateSystem.AnchorId.TorreBauer);
            Vector3 local = coordinates.transform.InverseTransformPoint(world);
            Assert.IsFalse(coordinates.PlazaInteriorRect.Contains(local), "Torre Bauer no puede quedar dentro de la plaza.");
        }

        [Test]
        public void GEO006_PlayableBoundsCoverExpandedPlaza()
        {
            Bounds bounds = coordinates.GetPlayableWorldBounds();
            foreach (VicunaWorldCoordinateSystem.AnchorId id in new[]
                     {
                         VicunaWorldCoordinateSystem.AnchorId.PlazaNorthBoundary,
                         VicunaWorldCoordinateSystem.AnchorId.PlazaSouthBoundary,
                         VicunaWorldCoordinateSystem.AnchorId.PlazaWestBoundary,
                         VicunaWorldCoordinateSystem.AnchorId.PlazaEastBoundary
                     })
            {
                Assert.IsTrue(bounds.Contains(coordinates.GetWorldAnchor(id)), $"Bounds no contienen {id}.");
            }
        }

        [Test]
        public void GEO009_ProtectedPatrimonialAssetsKeepCanonicalHashes()
        {
            AssertHash("Assets/_Projet/Art/Environment/VicunaGeo2026/Candidatos/cand_memorial_rostro_mistral_v5.png", MemorialHash);
            AssertHash("Assets/_Projet/Art/Environment/Decorations/decor_monumento_mistral.png", MemorialHash);
            AssertHash("Assets/_Projet/Resources/Decorations/decor_monumento_mistral.png", MemorialHash);
            AssertHash("Assets/_Projet/Art/Environment/VicunaGeo2026/Candidatos/cand_torre_bauer_almenada_v4.png", TorreHash);
            AssertHash("Assets/_Projet/Art/Environment/Decorations/decor_torre_bauer.png", TorreHash);
            AssertHash("Assets/_Projet/Resources/Decorations/decor_torre_bauer.png", TorreHash);
            AssertHash("Assets/_Projet/Art/Environment/Decorations/decor_torre_bauer_night_lit.png", TorreHash);
            AssertHash("Assets/_Projet/Resources/Decorations/decor_torre_bauer_night_lit.png", TorreHash);
        }

        [Test]
        public void CoordinateConversion_RoundTripsWithoutDrift()
        {
            Vector2 source = new Vector2(-50.091508f, 35.325154f);
            Vector2 roundTrip = coordinates.WorldToDocument(coordinates.DocumentToWorld(source));
            Assert.That(roundTrip.x, Is.EqualTo(source.x).Within(0.0001f));
            Assert.That(roundTrip.y, Is.EqualTo(source.y).Within(0.0001f));
        }

        [Test]
        public void AnchorRegistry_ContainsEveryIdExactlyOnce()
        {
            List<VicunaWorldCoordinateSystem.AnchorId> ids = coordinates.Anchors.Select(anchor => anchor.id).ToList();
            Assert.AreEqual(System.Enum.GetValues(typeof(VicunaWorldCoordinateSystem.AnchorId)).Length, ids.Count);
            Assert.AreEqual(ids.Count, ids.Distinct().Count());
        }

        [Test]
        public void PrototypeScene_IsIsolatedAndContainsSpatialAuthority_WhenPresent()
        {
            if (!File.Exists(VicunaPrototypeSceneBuilder.PrototypeScenePath))
                Assert.Ignore("El prototipo todavía no fue generado por su builder seguro.");

            Scene scene = EditorSceneManager.OpenScene(VicunaPrototypeSceneBuilder.PrototypeScenePath, OpenSceneMode.Single);
            VicunaWorldCoordinateSystem system = Object.FindAnyObjectByType<VicunaWorldCoordinateSystem>(FindObjectsInactive.Include);
            Assert.NotNull(system);
            Assert.AreEqual(11, system.GetComponentsInChildren<VicunaWorldAnchor>(true).Length);

            VicunaCityWorldManager legacy = Object.FindAnyObjectByType<VicunaCityWorldManager>(FindObjectsInactive.Include);
            Assert.NotNull(legacy);
            Assert.IsTrue(legacy.enabled, "El guard debe ser visible para RestaurantBootstrap.");
            Assert.IsFalse(legacy.buildOnStart);

            PlayerController player = Object.FindAnyObjectByType<PlayerController>(FindObjectsInactive.Include);
            CameraController2D camera = Object.FindAnyObjectByType<CameraController2D>(FindObjectsInactive.Include);
            Assert.NotNull(player);
            Assert.NotNull(camera);
            Assert.That(player.moveSpeed, Is.EqualTo(1.8f).Within(0.001f));
            Assert.LessOrEqual(player.walkBoundsMin.x, -60f);
            Assert.GreaterOrEqual(player.walkBoundsMax.x, 60f);
            Assert.IsFalse(EditorBuildSettings.scenes.Any(entry => entry.path == VicunaPrototypeSceneBuilder.PrototypeScenePath));
        }

        [Test]
        public void ActivePlazaScene_UsesFunctionalRestaurantCoreAndPreservesBuildGuid()
        {
            Assert.IsTrue(File.Exists(PlazaRestaurantSceneBuilder.ScenePath));
            Assert.AreEqual(
                "f165e67f5fc78ef4aa68a3038dafbd51",
                AssetDatabase.AssetPathToGUID(PlazaRestaurantSceneBuilder.ScenePath));

            Scene scene = EditorSceneManager.OpenScene(PlazaRestaurantSceneBuilder.ScenePath, OpenSceneMode.Single);
            Assert.NotNull(GameObject.Find("Main Camera"));
            Assert.NotNull(GameObject.Find("PlayerAvatar_Chef"));
            Assert.NotNull(Object.FindAnyObjectByType<RestaurantBootstrap>(FindObjectsInactive.Include));
            Assert.NotNull(GameObject.Find("Entrance_DoubleDoors"));
            Assert.IsNull(GameObject.Find("[City_Vicuna_World]"),
                "La maqueta horneada legacy no debe permanecer serializada en la escena activa.");
        }

        [Test]
        public void LegacyPlazaArchive_IsRecoverableAndExcludedFromBuild()
        {
            Assert.IsTrue(File.Exists(PlazaRestaurantSceneBuilder.LegacyScenePath));
            Assert.IsFalse(EditorBuildSettings.scenes.Any(entry => entry.path == PlazaRestaurantSceneBuilder.LegacyScenePath));
        }

        [Test]
        public void LegacyCityGenerator_IsBlockedInBothProductionRestaurantScenes()
        {
            Scene restaurant = EditorSceneManager.OpenScene(
                PlazaRestaurantSceneBuilder.RestaurantScenePath,
                OpenSceneMode.Single);
            Assert.IsTrue(VicunaCityBuilderEditor.IsProtectedProductionScene(restaurant));

            Scene plaza = EditorSceneManager.OpenScene(
                PlazaRestaurantSceneBuilder.ScenePath,
                OpenSceneMode.Single);
            Assert.IsTrue(VicunaCityBuilderEditor.IsProtectedProductionScene(plaza));
        }

        private void AssertAnchor(VicunaWorldCoordinateSystem.AnchorId id)
        {
            Assert.IsTrue(coordinates.TryGetAnchor(id, out _), $"Falta ancla {id}.");
        }

        private static void AssertHash(string path, string expected)
        {
            Assert.IsTrue(File.Exists(path), $"Falta asset protegido: {path}");
            using SHA256 sha = SHA256.Create();
            using FileStream stream = File.OpenRead(path);
            string actual = string.Concat(sha.ComputeHash(stream).Select(value => value.ToString("X2")));
            Assert.AreEqual(expected, actual, $"Cambió el asset protegido: {path}");
        }
    }
}
