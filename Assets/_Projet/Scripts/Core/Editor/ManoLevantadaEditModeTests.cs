using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Characters;
using VillaDelChef.Customers;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Pedido 2026-12-25: animación de mano levantada para pedir la cuenta y aviso de comanda
    /// colocado fuera del globo del cliente.
    /// </summary>
    public class ManoLevantadaEditModeTests
    {
        private readonly List<Object> created = new List<Object>();

        private T Make<T>(string name) where T : Component
        {
            var go = new GameObject(name);
            created.Add(go);
            return go.AddComponent<T>();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var item in created)
                if (item != null) Object.DestroyImmediate(item);
            created.Clear();
        }

        private static Sprite MakeSprite(string name, float x)
        {
            var tex = new Texture2D(512, 128);
            var sprite = Sprite.Create(tex, new Rect(x, 0f, 128f, 128f), new Vector2(0.5f, 0f), 16f);
            sprite.name = name;
            return sprite;
        }

        [Test]
        public void SinDibujo_NoCambiaElSprite_NiRepiteBusqueda()
        {
            var sr = Make<SpriteRenderer>("Cliente");
            var original = MakeSprite("original", 0f);
            created.Add(original.texture);
            created.Add(original);
            sr.sprite = original;
            var anim = Make<RaiseHandAnimation>("ClienteAnim");

            anim.Bind("personaje_sin_dibujo_levanta_mano", sr, null);
            bool started = anim.TryBegin();

            Assert.IsFalse(started);
            Assert.IsFalse(anim.IsAvailable);
            Assert.IsTrue(anim.Searched);
            Assert.AreSame(original, sr.sprite);

            // Segunda llamada: no debe reintentar carga.
            anim.Bind("otro_personaje", sr, null);
            Assert.IsTrue(anim.Searched);
            Assert.IsFalse(anim.IsAvailable);
        }

        [Test]
        public void ConCuatroSprites_AvanzaYAlTerminarRestauraElOriginal()
        {
            var sr = Make<SpriteRenderer>("Cliente");
            var animatorGo = Make<Animator>("ClienteAnimator");
            var original = MakeSprite("original", 0f);
            created.Add(original.texture);
            created.Add(original);
            sr.sprite = original;
            animatorGo.enabled = true;

            var frames = new[]
            {
                MakeSprite("f2", 256f),
                MakeSprite("f0", 0f),
                MakeSprite("f3", 384f),
                MakeSprite("f1", 128f)
            };
            foreach (var f in frames) { created.Add(f.texture); created.Add(f); }

            var anim = Make<RaiseHandAnimation>("ClienteAnim");
            anim.BindFrames(frames, sr, animatorGo);
            IEnumerator routine = anim.BeginRoutineForTest();
            Assert.IsNotNull(routine);

            // Sube 0,1,2,3
            Assert.IsTrue(routine.MoveNext());
            Assert.AreEqual("f0", sr.sprite.name);
            Assert.IsFalse(animatorGo.enabled, "La animación debe tomar control del sprite.");

            Assert.IsTrue(routine.MoveNext());
            Assert.AreEqual("f1", sr.sprite.name);
            Assert.IsTrue(routine.MoveNext());
            Assert.AreEqual("f2", sr.sprite.name);
            Assert.IsTrue(routine.MoveNext());
            Assert.AreEqual("f3", sr.sprite.name);

            // Agita entre 2 y 3 mientras espera.
            Assert.IsTrue(routine.MoveNext());
            Assert.AreEqual("f2", sr.sprite.name);
            Assert.IsTrue(routine.MoveNext());
            Assert.AreEqual("f3", sr.sprite.name);

            typeof(RaiseHandAnimation).GetField("stopRequested", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(anim, true);
            // Baja 3,2,1,0 y restaura.
            Assert.IsTrue(routine.MoveNext());
            Assert.AreEqual("f3", sr.sprite.name);
            Assert.IsTrue(routine.MoveNext());
            Assert.AreEqual("f2", sr.sprite.name);
            Assert.IsTrue(routine.MoveNext());
            Assert.AreEqual("f1", sr.sprite.name);
            Assert.IsTrue(routine.MoveNext());
            Assert.AreEqual("f0", sr.sprite.name);
            Assert.IsFalse(routine.MoveNext());

            Assert.AreSame(original, sr.sprite, "Al terminar debe restaurar el sprite original.");
            Assert.IsTrue(animatorGo.enabled, "Al terminar debe restaurar el Animator.");
        }

        [Test]
        public void AvisoDeComanda_QuedaSobreLaMesa_FueraDelGlobo()
        {
            Vector3 customer = new Vector3(2f, 1f, 0f);
            Vector3 table = new Vector3(2f, 0.5f, 0f);
            Vector3 oldOverHead = customer + Vector3.up * 1.0f;

            Vector3 notice = CustomerController.GetOrderNoticePosition(customer, table);

            Assert.That(notice.y, Is.LessThan(oldOverHead.y - 0.3f),
                "El aviso no debe quedar a la altura de la cabeza/globo.");
            Assert.That(Vector2.Distance(notice, table), Is.LessThan(0.5f),
                "El aviso debe quedar sobre la mesa asignada.");

            // Sin mesa: al lado/bajo, tampoco sobre la cabeza.
            Vector3 fallback = CustomerController.GetOrderNoticePosition(customer, null);
            Assert.That(fallback.y, Is.LessThan(oldOverHead.y - 0.3f));
            Assert.That(Mathf.Abs(fallback.x - customer.x), Is.GreaterThan(0.1f),
                "Sin mesa debe salir al lado del cliente, no encima.");
        }
    }
}
