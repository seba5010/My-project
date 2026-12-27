#if UNITY_EDITOR
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    public class FixPendientesUiEditModeTests
    {
        const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        GameObject host, overlay;

        [SetUp]
        public void Setup()
        {
            EscapeRouter.ResetForTests();
            host = new GameObject("PendingUiTest", typeof(RectTransform));
        }

        [TearDown]
        public void Cleanup()
        {
            Object.DestroyImmediate(host);
            if (overlay != null) Object.DestroyImmediate(overlay);
            EscapeRouter.ResetForTests();
        }

        static void Invoke(Component target, string method, params object[] args)
        {
            target.GetType().GetMethod(method, PrivateInstance).Invoke(target, args);
        }

        RectTransform Build(Component target, string method, string field)
        {
            Invoke(target, method);
            overlay = (GameObject)target.GetType().GetField(field, PrivateInstance).GetValue(target);
            return (RectTransform)overlay.transform;
        }

        static Transform FindByPathOrName(Transform root, string pathOrName)
        {
            if (root == null || string.IsNullOrEmpty(pathOrName)) return null;
            Transform direct = root.Find(pathOrName);
            if (direct != null) return direct;
            if (pathOrName.IndexOf('/') >= 0) return null;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindByPathOrName(root.GetChild(i), pathOrName);
                if (found != null) return found;
            }
            return null;
        }

        static Rect Bounds(Transform root, string path)
        {
            RectTransform element = (RectTransform)FindByPathOrName(root, path);
            Assert.IsNotNull(element, path);
            Vector3[] corners = new Vector3[4];
            element.GetWorldCorners(corners);
            Vector3 min = root.InverseTransformPoint(corners[0]);
            Vector3 max = root.InverseTransformPoint(corners[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        static void Check(Transform root, string close, string first, string second, params string[] labels)
        {
            Transform closeTr = FindByPathOrName(root, close);
            Assert.IsNotNull(closeTr, close);
            Assert.AreEqual(closeTr.parent.childCount - 1, closeTr.GetSiblingIndex());
            foreach (string path in new[] { close, first, second })
            {
                Rect area = Bounds(root, path);
                Assert.GreaterOrEqual(area.width, 43.99f);
                Assert.GreaterOrEqual(area.height, 43.99f);
            }
            Assert.IsFalse(Bounds(root, first).Overlaps(Bounds(root, second)));
            foreach (string label in labels)
            {
                Rect text = Bounds(root, label);
                Assert.IsFalse(text.Overlaps(Bounds(root, first)), label);
                Assert.IsFalse(text.Overlaps(Bounds(root, second)), label);
            }
        }

        [Test]
        public void DesktopActorsClearClockStartAndSelection()
        {
            CookStationUI ui = host.AddComponent<CookStationUI>();
            ui.panelRoot = host;
            Transform board = Build(ui, "BuildReferenceView", "view").Find("ReferenceComposition");
            Check(board, "CloseBtn", "ChooseChef", "ChooseHelper",
                "CookDuration", "StartRecipe", "ActorSelection");
            Assert.IsFalse(Bounds(board, "ActorSelection").Overlaps(Bounds(board, "RecipeStripWood")));
        }

        [Test]
        public void StationActorsClearCaption()
        {
            KitchenStationView station = host.AddComponent<KitchenStationView>();
            Transform board = Build(station, "Build", "root");
            Invoke(station, "LayoutDishResult", true);
            Assert.IsFalse(Bounds(board, "ActiveStepLabel").Overlaps(Bounds(board, "ReadyOrSpoiledDish")));
            Check(board, "CancelPreparation", "RoleChoices/Chef/TouchHitZone",
                "RoleChoices/Helper/TouchHitZone", "ActiveStepLabel");
        }

        [TestCase("CaptureConfirmModal")]
        [TestCase("PostalDetailModal")]
        public void BackClosesModalThenAlbumOncePerFrame(string modal)
        {
            // Como EnsureInstance, preparar las referencias antes de que pueda correr Awake.
            host.SetActive(false);
            AlbumUI album = host.AddComponent<AlbumUI>();
            Invoke(album, "EnsureFallbackHierarchyIfMissing");
            host.SetActive(true);
            album.Show();
            Transform panel = host.transform.Find("AlbumPanelRoot");
            Assert.IsTrue(UIInputFocusGuard.IsModalBlockingWorld);
            Assert.IsTrue(EscapeRouter.HasHigherPriorityModalOpen(EscapePriority.Pause));
            if (modal == "CaptureConfirmModal") Invoke(album, "ShowCaptureConfirmation");
            else Invoke(album, "ShowPostalDetailModal", new VillaDelChef.Narrative.AlbumPostal
                { identityStyle = "Familiar", caption = "Postal" });
            Transform layer = panel.Find(modal);
            Assert.IsTrue(layer != null && layer.gameObject.activeInHierarchy, modal);
            Invoke(album, "HandleBack", true);
            Assert.IsTrue(EscapeRouter.WasConsumedThisFrame, modal);
            // CloseModal desactiva la capa incluso si Destroy queda diferido.
            Assert.IsTrue(layer == null || !layer.gameObject.activeSelf, modal);
            Assert.IsTrue(panel.gameObject.activeInHierarchy);
            Invoke(album, "HandleBack", true);
            Assert.IsTrue(panel.gameObject.activeSelf);
            EscapeRouter.ResetForTests();
            Invoke(album, "HandleBack", true);
            Assert.IsFalse(panel.gameObject.activeSelf);
            Assert.IsTrue(EscapeRouter.WasConsumedThisFrame);
            Assert.IsFalse(EscapeRouter.TryConsume(EscapePriority.Pause, true));
        }
    }
}
#endif
