#if UNITY_EDITOR
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.NPC;
using VillaDelChef.URBAN;

namespace VillaDelChef.EditorTests
{
    [Category("STOREFRONTS_SCHEDULE_COLLIDERS")]
    public sealed class StorefrontScheduleAndColliderEditModeTests
    {
        private GameObject _stallObject;
        private StallVisualStateController _controller;
        private Sprite _spOpen;
        private Sprite _spDawn;
        private Sprite _spSunset;
        private Sprite _spNight;
        private Sprite _spClosed;

        [SetUp]
        public void Setup()
        {
            _stallObject = new GameObject("TestStall_Storefront");
            SpriteRenderer sr = _stallObject.AddComponent<SpriteRenderer>();

            _spOpen = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.zero);
            _spDawn = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.zero);
            _spSunset = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.zero);
            _spNight = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.zero);
            _spClosed = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.zero);

            _controller = _stallObject.AddComponent<StallVisualStateController>();
            _controller.spriteOpen = _spOpen;
            _controller.spriteDawn = _spDawn;
            _controller.spriteSunset = _spSunset;
            _controller.spriteNight = _spNight;
            _controller.spriteClosed = _spClosed;

            // L6-06-DEV-B: el horario comercial lo decide DayPhaseSchedule (06:00 - 20:30).
            // Los campos heredados openHour/closingHour quedaron obsoletos y ocultos.
            Assert.IsTrue(VillaDelChef.Environment.DayPhaseSchedule.IsShopOpen(12f),
                "DayPhaseSchedule debe considerar abierto el mediodía");
            _controller.closedWithLightHour = 20.5f;
            _controller.closedDarkHour = 23.5f;
        }

        [TearDown]
        public void TearDown()
        {
            if (_stallObject != null)
            {
                Object.DestroyImmediate(_stallObject);
            }
            if (_spOpen != null) Object.DestroyImmediate(_spOpen);
            if (_spDawn != null) Object.DestroyImmediate(_spDawn);
            if (_spSunset != null) Object.DestroyImmediate(_spSunset);
            if (_spNight != null) Object.DestroyImmediate(_spNight);
            if (_spClosed != null) Object.DestroyImmediate(_spClosed);
        }

        [Test]
        public void StallVisualState_MorningDawn_DisplaysDawnSprite()
        {
            // 07:00 AM: morning dawn
            _controller.UpdateStallState(7.0f);
            SpriteRenderer sr = _stallObject.GetComponent<SpriteRenderer>();

            Assert.AreEqual(StallVisualState.Open, _controller.CurrentState);
            Assert.AreEqual(_spDawn, sr.sprite, "En horario de mañana (05:00 - 08:30) debe exhibir la variante _dawn");
        }

        [Test]
        public void StallVisualState_Midday_DisplaysOpenSprite()
        {
            // 12:00 PM: midday open
            _controller.UpdateStallState(12.0f);
            SpriteRenderer sr = _stallObject.GetComponent<SpriteRenderer>();

            Assert.AreEqual(StallVisualState.Open, _controller.CurrentState);
            Assert.AreEqual(_spOpen, sr.sprite, "En horario diurno pleno debe exhibir la variante base abierta");
        }

        [Test]
        public void StallVisualState_AfternoonSunset_DisplaysSunsetSprite()
        {
            // 18:30 PM: afternoon sunset
            _controller.UpdateStallState(18.5f);
            SpriteRenderer sr = _stallObject.GetComponent<SpriteRenderer>();

            Assert.AreEqual(StallVisualState.Open, _controller.CurrentState);
            Assert.AreEqual(_spSunset, sr.sprite, "En horario de tarde/atardecer (17:00 - 20:30) debe exhibir la variante _sunset");
        }

        [Test]
        public void StallVisualState_NightLit_DisplaysNightSprite()
        {
            // 21:30 PM: closed with lit window
            _controller.UpdateStallState(21.5f);
            SpriteRenderer sr = _stallObject.GetComponent<SpriteRenderer>();

            Assert.AreEqual(StallVisualState.ClosedWithLight, _controller.CurrentState);
            Assert.AreEqual(_spNight, sr.sprite, "En horario nocturno comercial (20:30 - 23:30) debe exhibir la variante _night con vitrina iluminada");
        }

        [Test]
        public void StallVisualState_MidnightDark_DisplaysClosedDarkSprite()
        {
            // 02:00 AM: dark night closed
            _controller.UpdateStallState(2.0f);
            SpriteRenderer sr = _stallObject.GetComponent<SpriteRenderer>();

            Assert.AreEqual(StallVisualState.ClosedDark, _controller.CurrentState);
            Assert.AreEqual(_spClosed, sr.sprite, "En horario de madrugada/oscuridad (23:30 - 05:00) debe exhibir la variante _closed hermética");
        }

        [Test]
        public void VendorSchedule_BusinessHours_Open0600To2030()
        {
            GameObject go = new GameObject("Test_VendorSchedule");
            try
            {
                VendorBuilding vb = go.AddComponent<VendorBuilding>();
                VendorScheduleController sched = go.AddComponent<VendorScheduleController>();
                sched.openAtMinute = 360;  // 06:00
                sched.closeAtMinute = 1230; // 20:30

                Assert.IsTrue(sched.IsWithinHours(360), "06:00 debe estar abierto");
                Assert.IsTrue(sched.IsWithinHours(720), "12:00 debe estar abierto");
                Assert.IsTrue(sched.IsWithinHours(1140), "19:00 debe estar abierto");
                Assert.IsTrue(sched.IsWithinHours(1229), "20:29 debe estar abierto");

                Assert.IsFalse(sched.IsWithinHours(1230), "20:30 debe estar cerrado");
                Assert.IsFalse(sched.IsWithinHours(1320), "22:00 debe estar cerrado");
                Assert.IsFalse(sched.IsWithinHours(120), "02:00 debe estar cerrado");
                Assert.IsFalse(sched.IsWithinHours(359), "05:59 debe estar cerrado");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void RestaurantScene_Storefronts_ArePositionedInAuthoredPlaza_WithFullSolidCollider()
        {
            string scenePath = "Assets/_Projet/Scenes/05_Vicuna.unity";
            Assert.IsTrue(File.Exists(scenePath), "La escena 05_Vicuna.unity debe existir (ejecutar SplitRestaurantAndCityBatch en Unity)");

            // Si la escena ya está abierta (por ejemplo, al ejecutar la prueba
            // desde el editor con el restaurante cargado), se valida esa misma
            // instancia en vez de intentar cargarla dos veces.
            Scene scene = SceneManager.GetSceneByPath(scenePath);
            bool openedHere = !scene.IsValid() || !scene.isLoaded;
            if (openedHere)
            {
                scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
            }

            try
            {
                var expectedPositions = new System.Collections.Generic.Dictionary<string, Vector3>
                {
                    { "Tienda_Pescaderia_Marina",    new Vector3(-12f, 21f, 0f) },
                    { "Tienda_Carniceria_Bruno",     new Vector3(-8f,  21f, 0f) },
                    { "Tienda_Verduleria_Elena",     new Vector3(-4f,  21f, 0f) },
                    { "Tienda_Panaderia_Tomas",      new Vector3(2f,   21f, 0f) },
                    { "Tienda_Especias_Condimentos", new Vector3(6f,   21f, 0f) },
                    { "Tienda_Bazar_Amelia",         new Vector3(10f,  21f, 0f) },
                    { "Tienda_Queseria_Sofia",       new Vector3(16f,  21f, 0f) }
                };

                foreach (var kvp in expectedPositions)
                {
                    string tiendaName = kvp.Key;
                    Vector3 expectedPos = kvp.Value;

                    // Amelia puede estar desactivada hasta su desbloqueo; GameObject.Find
                    // ignora objetos inactivos, así que se busca en toda la jerarquía.
                    GameObject go = FindInSceneIncludingInactive(scene, tiendaName);
                    Assert.IsNotNull(go, $"Debe existir el GameObject {tiendaName} en la escena");
                    Assert.AreEqual(expectedPos.x, go.transform.position.x, 0.2f, $"{tiendaName} debe coincidir con la posición X acomodada");
                    Assert.AreEqual(expectedPos.y, go.transform.position.y, 0.2f, $"{tiendaName} debe coincidir con la posición Y acomodada");

                    BoxCollider2D col = go.GetComponent<BoxCollider2D>();
                    Assert.IsNotNull(col, $"{tiendaName} debe poseer un BoxCollider2D físico");
                    Assert.IsFalse(col.isTrigger, $"{tiendaName} BoxCollider2D no debe ser trigger (debe ser sólido e intransitable)");
                    Assert.AreEqual(4.0f, col.size.x, 0.1f, $"{tiendaName} BoxCollider2D debe cubrir 4 unidades de ancho");
                    Assert.AreEqual(5.0f, col.size.y, 0.1f, $"{tiendaName} BoxCollider2D debe cubrir 5 unidades de alto completo");
                    Assert.AreEqual(2.5f, col.offset.y, 0.1f, $"{tiendaName} BoxCollider2D offset.y debe ser 2.5 (centrado verticalmente)");
                }
            }
            finally
            {
                if (openedHere)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }

        [Test]
        public void RestaurantScene_Storefronts_ArePositionedAtY21_WithFullSolidCollider()
        {
            RestaurantScene_Storefronts_ArePositionedInAuthoredPlaza_WithFullSolidCollider();
        }

        private static GameObject FindInSceneIncludingInactive(Scene scene, string objectName)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform candidate in root.GetComponentsInChildren<Transform>(true))
                {
                    if (candidate.name == objectName)
                    {
                        return candidate.gameObject;
                    }
                }
            }

            return null;
        }
    }
}
#endif
