using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.UI;

namespace VillaDelChef.Tests
{
    [TestFixture]
    public class FrenzyAndButtonAuditEditModeTests
    {
        private GameObject testRoot;
        private FrenzyManager frenzyManager;
        private RestaurantOperatingManager operatingManager;
        private FieldInfo saveDataField;
        private object originalSaveData;
        private bool saveDataSuppressed;

        [SetUp]
        public void SetUp()
        {
            testRoot = new GameObject("TestRoot_FrenzyAndButton");
            
            var opGo = new GameObject("OperatingManager");
            opGo.transform.SetParent(testRoot.transform);
            operatingManager = opGo.AddComponent<RestaurantOperatingManager>();

            var fzGo = new GameObject("FrenzyManager");
            fzGo.transform.SetParent(testRoot.transform);
            frenzyManager = fzGo.AddComponent<FrenzyManager>();

            // En EditMode AddComponent no ejecuta Awake/Start. Los singletons y
            // la suscripción a OnOperatingStateChanged son necesarios para la prueba.
            InvokeLifecycle(operatingManager, "Awake");
            InvokeLifecycle(operatingManager, "Start");
            InvokeLifecycle(frenzyManager, "Awake");
            InvokeLifecycle(frenzyManager, "Start");

            // Otros tests pueden dejar un SaveManager sin ruta válida; PersistState
            // intentaría guardar y el runner fallaría por el log de error.
            SuppressSavePersistence();
            operatingManager.CloseRestaurant();
        }

        [TearDown]
        public void TearDown()
        {
            RestoreSavePersistence();
            if (frenzyManager != null) InvokeLifecycle(frenzyManager, "OnDestroy");
            if (operatingManager != null) InvokeLifecycle(operatingManager, "OnDestroy");
            if (testRoot != null)
            {
                Object.DestroyImmediate(testRoot);
            }
        }

        [Test]
        public void Frenzy_CannotTrigger_WhenRestaurantIsClosed()
        {
            // Asegurar que el restaurante esté cerrado
            operatingManager.CloseRestaurant();
            Assert.IsFalse(RestaurantOperatingManager.Instance.IsOpen, "El restaurante debe estar cerrado.");
            Assert.IsFalse(FrenzyManager.CanTriggerFrenzy, "CanTriggerFrenzy debe ser false cuando el local está cerrado.");

            // Intentar activar el modo frenesí
            frenzyManager.TriggerFrenzy(15f);

            // Verificar que NO se activó
            Assert.IsFalse(FrenzyManager.IsFrenzyActive, "El Modo Frenesí NO debe activarse si el restaurante está cerrado.");
        }

        [Test]
        public void Frenzy_CanTrigger_WhenRestaurantIsOpen()
        {
            // Abrir el restaurante
            operatingManager.OpenRestaurant();
            Assert.IsTrue(RestaurantOperatingManager.Instance.IsOpen, "El restaurante debe estar abierto.");
            Assert.IsTrue(FrenzyManager.CanTriggerFrenzy, "CanTriggerFrenzy debe ser true cuando el local está abierto.");

            // Activar el modo frenesí
            frenzyManager.TriggerFrenzy(20f);

            // Verificar que SÍ se activó
            Assert.IsTrue(FrenzyManager.IsFrenzyActive, "El Modo Frenesí SÍ debe activarse cuando el restaurante está abierto.");

            // Limpiar
            frenzyManager.EndFrenzy();
            Assert.IsFalse(FrenzyManager.IsFrenzyActive, "El Modo Frenesí debe finalizar correctamente tras EndFrenzy().");
        }

        [Test]
        public void Frenzy_EndsImmediately_WhenRestaurantCloses()
        {
            // Abrir y activar
            operatingManager.OpenRestaurant();
            frenzyManager.TriggerFrenzy(30f);
            Assert.IsTrue(FrenzyManager.IsFrenzyActive, "Frenesí debe estar activo.");

            // Cerrar el restaurante mientras el frenesí está activo
            operatingManager.CloseRestaurant();

            // Verificar que se finaliza de inmediato
            Assert.IsFalse(FrenzyManager.IsFrenzyActive, "El Modo Frenesí debe terminarse inmediatamente si el restaurante se cierra.");
        }

        [Test]
        public void ButtonSetup_AssignsTargetGraphic_AndDisablesChildRaycasts()
        {
            var btnGo = new GameObject("TestButton", typeof(RectTransform), typeof(Button), typeof(Image));
            btnGo.transform.SetParent(testRoot.transform);

            var btn = btnGo.GetComponent<Button>();
            var btnImg = btnGo.GetComponent<Image>();
            btn.targetGraphic = null; // Simular botón sin targetGraphic

            // Crear texto hijo
            var txtGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            txtGo.transform.SetParent(btnGo.transform);
            var txt = txtGo.GetComponent<Text>();
            txt.raycastTarget = true; // Por defecto en Unity suele estar en true

            // Crear icono hijo
            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(btnGo.transform);
            var iconImg = iconGo.GetComponent<Image>();
            iconImg.raycastTarget = true;

            // Ejecutar SetupButton
            UIFontHelper.SetupButton(btn);

            // Verificaciones
            Assert.IsNotNull(btn.targetGraphic, "SetupButton debe auto-asignar targetGraphic si es null.");
            Assert.IsTrue(btn.targetGraphic.raycastTarget, "El targetGraphic debe tener raycastTarget activo para recibir clics.");
            Assert.IsTrue(btn.interactable, "El botón debe estar interactuable.");
            Assert.IsFalse(txt.raycastTarget, "El texto hijo debe tener raycastTarget en false para no bloquear el clic al botón.");
            Assert.IsFalse(iconImg.raycastTarget, "El icono hijo debe tener raycastTarget en false para no bloquear el clic al botón.");
        }

        private void SuppressSavePersistence()
        {
            if (SaveManager.Instance == null) return;
            saveDataField = typeof(SaveManager).GetField(
                "currentSaveData",
                BindingFlags.Instance | BindingFlags.NonPublic);
            if (saveDataField == null) return;

            originalSaveData = saveDataField.GetValue(SaveManager.Instance);
            saveDataField.SetValue(SaveManager.Instance, null);
            saveDataSuppressed = true;
        }

        private void RestoreSavePersistence()
        {
            if (!saveDataSuppressed || saveDataField == null || SaveManager.Instance == null) return;
            saveDataField.SetValue(SaveManager.Instance, originalSaveData);
            saveDataSuppressed = false;
        }

        private static void InvokeLifecycle(object target, string methodName)
        {
            if (target == null) return;
            MethodInfo method = target.GetType().GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(method, $"{target.GetType().Name}.{methodName} not found");
            method.Invoke(target, null);
        }
    }
}
