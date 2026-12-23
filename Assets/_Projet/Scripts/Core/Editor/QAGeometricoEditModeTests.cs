#if UNITY_EDITOR && VDC_QA_GEOMETRICO
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Restaurant;

namespace VillaDelChef.Core.Editor
{
    /// <summary>
    /// EditMode tests del QA geométrico del restaurante.
    /// Cada prueba crea sus propios GameObjects, texturas y sprites; no depende de escenas.
    /// </summary>
    [Category("QA_GEOMETRICO_RESTAURANTE")]
    public sealed class QAGeometricoEditModeTests
    {
        private readonly List<GameObject> _createdGameObjects = new List<GameObject>();
        private readonly List<Sprite> _createdSprites = new List<Sprite>();
        private readonly List<Texture2D> _createdTextures = new List<Texture2D>();

        [TearDown]
        public void TearDown()
        {
            for (int i = _createdGameObjects.Count - 1; i >= 0; i--)
            {
                if (_createdGameObjects[i] != null)
                {
                    Object.DestroyImmediate(_createdGameObjects[i]);
                }
            }
            _createdGameObjects.Clear();

            for (int i = _createdSprites.Count - 1; i >= 0; i--)
            {
                if (_createdSprites[i] != null)
                {
                    Object.DestroyImmediate(_createdSprites[i]);
                }
            }
            _createdSprites.Clear();

            for (int i = _createdTextures.Count - 1; i >= 0; i--)
            {
                if (_createdTextures[i] != null)
                {
                    Object.DestroyImmediate(_createdTextures[i]);
                }
            }
            _createdTextures.Clear();
        }

        [Test]
        public void Test_DetectaOllaFlotante()
        {
            SpriteRenderer stove = CreateRenderer(
                "Stove_Test", new Vector3(0f, -10.5f, 0f),
                CreateOpaqueSprite(16, 16, new RectInt(0, 0, 16, 16)));
            SpriteRenderer pot = CreateRenderer(
                "Prop_CookingPotTest", new Vector3(0f, -9.9f, 0f),
                CreateOpaqueSprite(16, 16, new RectInt(0, 8, 16, 8)));

            // La base visible se mide por alfa (mitad inferior transparente): -9.9 + 8/16 = -9.4.
            Assert.AreEqual(-9.4f, QAGeometricoRestaurante.GetVisibleWorldBounds(pot).min.y, 0.001f);

            List<QAFinding> findings = new List<QAFinding>();
            QAGeometricoRestaurante.CheckFlotando(pot, new List<SpriteRenderer> { stove }, findings);
            Assert.AreEqual(1, findings.Count, "La olla elevada debe reportarse como FLOTANDO.");
            Assert.AreEqual("FLOTANDO", findings[0].regla);
            Assert.IsTrue(findings[0].medidaPx > 0f, "La separación medida debe ser mayor a cero.");

            // Apoyada sobre la cubierta de la cocina (top -9.5): sin hallazgo.
            pot.transform.position = new Vector3(0f, -10f, 0f);
            findings.Clear();
            QAGeometricoRestaurante.CheckFlotando(pot, new List<SpriteRenderer> { stove }, findings);
            Assert.AreEqual(0, findings.Count, "La olla apoyada no debe reportarse.");
        }

        [Test]
        public void Test_PasilloLibreFilasY234()
        {
            BoxCollider2D blocker = CreateCollider("Blocker_Test", new Vector3(-2.5f, -8.5f, 0f));
            List<QAFinding> findings = new List<QAFinding>();
            QAGeometricoRestaurante.CheckPasillo(new List<Collider2D> { blocker }, findings);
            Assert.AreEqual(1, findings.Count, "Un collider en la fila y=3 del corredor debe reportarse.");
            Assert.AreEqual("PASILLO", findings[0].regla);

            blocker.transform.position = new Vector3(-6f, -5.5f, 0f);
            Physics2D.SyncTransforms();
            findings.Clear();
            QAGeometricoRestaurante.CheckPasillo(new List<Collider2D> { blocker }, findings);
            Assert.AreEqual(0, findings.Count, "Fuera del corredor no debe reportarse.");
        }

        [Test]
        public void Test_PuertaInteriorDespejada()
        {
            BoxCollider2D blocker = CreateCollider("Blocker_Door_Test", new Vector3(-2.5f, -5f, 0f));
            List<QAFinding> findings = new List<QAFinding>();
            QAGeometricoRestaurante.CheckPasillo(new List<Collider2D> { blocker }, findings);
            Assert.AreEqual(1, findings.Count, "Un collider sobre la puerta interior de cocina debe reportarse.");
            Assert.AreEqual("PASILLO", findings[0].regla);
        }

        [Test]
        public void Test_EspecieroAnchoCorrecto()
        {
            SpriteRenderer shelf = CreateRenderer(
                "Speciero_Test", Vector3.zero,
                CreateOpaqueSprite(20, 16, new RectInt(0, 0, 20, 16)));
            GridObject grid = shelf.gameObject.AddComponent<GridObject>();
            grid.overrideSizeX = 1;
            grid.overrideSizeY = 1;

            List<QAFinding> findings = new List<QAFinding>();
            QAGeometricoRestaurante.CheckMasAncho(shelf, findings);
            Assert.AreEqual(1, findings.Count, "20 px visibles en una casilla de 16 px deben reportarse.");
            Assert.AreEqual("MAS_ANCHO", findings[0].regla);

            shelf.sprite = CreateOpaqueSprite(16, 16, new RectInt(0, 0, 16, 16));
            findings.Clear();
            QAGeometricoRestaurante.CheckMasAncho(shelf, findings);
            Assert.AreEqual(0, findings.Count, "16 px visibles caben en una casilla.");
        }

        [Test]
        public void Test_SortlingOrderReglasDocumentadas()
        {
            SpriteRenderer lower = CreateRenderer(
                "Lower_Test", new Vector3(0f, -10f, 0f),
                CreateOpaqueSprite(16, 16, new RectInt(0, 0, 16, 16)));
            SpriteRenderer upper = CreateRenderer(
                "Upper_Test", new Vector3(0f, -9.5f, 0f),
                CreateOpaqueSprite(16, 16, new RectInt(0, 0, 16, 16)));
            lower.sortingOrder = 5;
            upper.sortingOrder = 10;

            List<QAFinding> findings = new List<QAFinding>();
            QAGeometricoRestaurante.CheckOrden(lower, upper, findings);
            Assert.AreEqual(1, findings.Count, "El objeto inferior dibujado detrás debe reportarse.");
            Assert.AreEqual("ORDEN", findings[0].regla);

            lower.sortingOrder = 20;
            findings.Clear();
            QAGeometricoRestaurante.CheckOrden(lower, upper, findings);
            Assert.AreEqual(0, findings.Count, "El objeto inferior dibujado delante es correcto.");

            lower.sortingOrder = -30;
            findings.Clear();
            QAGeometricoRestaurante.CheckOrden(lower, upper, findings);
            Assert.AreEqual(0, findings.Count, "Los pisos documentados (R18) quedan exentos.");
        }

        [Test]
        public void Test_EncimadosIgnoraCubiertaDeclarada()
        {
            SpriteRenderer prop = CreateRenderer(
                "Prop_Test", Vector3.zero,
                CreateOpaqueSprite(16, 16, new RectInt(0, 0, 16, 16)));
            SpriteRenderer other = CreateRenderer(
                "Other_Test", new Vector3(0.2f, 0.1f, 0f),
                CreateOpaqueSprite(16, 16, new RectInt(0, 0, 16, 16)));

            List<QAFinding> findings = new List<QAFinding>();
            QAGeometricoRestaurante.CheckEncimados(prop, other, findings);
            Assert.AreEqual(1, findings.Count, "Dos siluetas solapadas sin anclaje deben reportarse.");
            Assert.AreEqual("ENCIMADOS", findings[0].regla);

            other.gameObject.AddComponent<KitchenSurfaceAnchor>();
            findings.Clear();
            QAGeometricoRestaurante.CheckEncimados(prop, other, findings);
            Assert.AreEqual(0, findings.Count, "Una cubierta declarada no debe reportarse.");
        }

        [Test]
        public void Test_FueraDetectaObjetoFueraDeCamara()
        {
            SpriteRenderer far = CreateRenderer(
                "Far_Test", new Vector3(100f, 0f, 0f),
                CreateOpaqueSprite(16, 16, new RectInt(0, 0, 16, 16)));
            Bounds cameraBounds = new Bounds(Vector3.zero, new Vector3(20f, 12f, 1f));

            List<QAFinding> findings = new List<QAFinding>();
            QAGeometricoRestaurante.CheckFuera(far, cameraBounds, findings);
            Assert.AreEqual(1, findings.Count, "Un objeto fuera de cámara debe reportarse.");
            Assert.AreEqual("FUERA", findings[0].regla);

            far.transform.position = Vector3.zero;
            findings.Clear();
            QAGeometricoRestaurante.CheckFuera(far, cameraBounds, findings);
            Assert.AreEqual(0, findings.Count);

            SpriteRenderer noSprite = CreateRenderer("NoSprite_Test", Vector3.zero, null);
            QAGeometricoRestaurante.CheckFuera(noSprite, findings);
            Assert.AreEqual(1, findings.Count, "Un SpriteRenderer sin sprite debe reportarse.");
            Assert.AreEqual("FUERA", findings[0].regla);
        }

        // ------------------------------------------------------------------
        // Utilidades de creación y limpieza
        // ------------------------------------------------------------------

        private SpriteRenderer CreateRenderer(string name, Vector3 position, Sprite sprite)
        {
            GameObject go = CreateGameObject(name, position);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            return sr;
        }

        private BoxCollider2D CreateCollider(string name, Vector3 position)
        {
            GameObject go = CreateGameObject(name, position);
            BoxCollider2D box = go.AddComponent<BoxCollider2D>();
            box.size = Vector2.one;
            return box;
        }

        private GameObject CreateGameObject(string name, Vector3 position)
        {
            GameObject go = new GameObject(name);
            go.transform.position = position;
            _createdGameObjects.Add(go);
            return go;
        }

        /// <summary>Crea un sprite RGBA legible con una región opaca blanca y el resto transparente.</summary>
        private Sprite CreateOpaqueSprite(int width, int height, RectInt opaqueRegion)
        {
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            Color transparent = new Color(1f, 1f, 1f, 0f);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    bool inside = x >= opaqueRegion.xMin && x < opaqueRegion.xMax &&
                                  y >= opaqueRegion.yMin && y < opaqueRegion.yMax;
                    texture.SetPixel(x, y, inside ? Color.white : transparent);
                }
            }
            texture.Apply();
            _createdTextures.Add(texture);

            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0f), 16f);
            _createdSprites.Add(sprite);
            return sprite;
        }
    }
}
#endif
