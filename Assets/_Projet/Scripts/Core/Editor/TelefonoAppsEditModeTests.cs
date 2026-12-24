#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Managers;
using VillaDelChef.Narrative;
using VillaDelChef.Phone;
using VillaDelChef.Phone.MusicProviders;
using VillaDelChef.Save;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Pruebas EditMode de QA para las apps del teléfono en 02_Restaurant (excepto Tienda):
    /// Mensajes, Misiones (navegación), Paquetes, Radio Elqui (R29) y navegación general
    /// de PhoneUIController + EscapeRouter + PhoneTab.
    /// </summary>
    [Category("QA_TELEFONO_APPS")]
    public sealed class TelefonoAppsEditModeTests
    {
        private class MockSaveManager : SaveManager
        {
            private SaveData data = new SaveData();
            public override SaveData CurrentSave { get => data; set => data = value; }
            public override SaveData SaveData => data;
            public override void MarkDirty() { isSaveDirty = true; }
        }

        private GameObject saveGO;
        private GameObject phoneGO;
        private GameObject msgSvcGO;
        private GameObject radioHostGO;
        private MockSaveManager save;
        private PhoneUIController phone;
        private bool prevMenuPaused;

        [SetUp]
        public void SetUp()
        {
            prevMenuPaused = AudioManager.MenuPaused;
            AudioManager.MenuPaused = false;
            EscapeRouter.ResetForTests();

            saveGO = new GameObject("TelefonoQA_Save");
            save = saveGO.AddComponent<MockSaveManager>();
            save.CurrentSave.saveVersion = 13;
            save.CurrentSave.coins = 5000;
            SetStaticField(typeof(SaveManager), "_instance", save);

            phoneGO = new GameObject("TelefonoQA_Phone");
            phone = phoneGO.AddComponent<PhoneUIController>();
            phone.EnsureUIBuilt();
        }

        [TearDown]
        public void TearDown()
        {
            EscapeRouter.ResetForTests();
            AudioManager.MenuPaused = prevMenuPaused;

            if (phone != null) InvokePrivateMethod(phone, "OnDestroy");
            if (phoneGO != null) UnityEngine.Object.DestroyImmediate(phoneGO);

            if (msgSvcGO != null)
            {
                SetStaticPropertyOrField(typeof(VillageMessageService), "Instance", null);
                UnityEngine.Object.DestroyImmediate(msgSvcGO);
            }

            if (radioHostGO != null)
            {
                SetStaticPropertyOrField(typeof(UnifiedMusicHub), "Instance", null);
                SetStaticPropertyOrField(typeof(VillaDelChef.Phone.CustomRadioManager), "Instance", null);
                UnityEngine.Object.DestroyImmediate(radioHostGO);
            }

            SetStaticField(typeof(SaveManager), "_instance", null);
            if (saveGO != null) UnityEngine.Object.DestroyImmediate(saveGO);
        }

        [Test]
        public void Navigation_OpenSwitchApps_BackAndEscapeRouter_NeverLeavesOldAppUnderneath()
        {
            Assert.IsNotNull(phone.PhoneTab, "PhoneTab debe construirse en EnsureUIBuilt.");
            Assert.IsFalse(phone.IsOpenForTests);

            // Abrir en Inicio
            phone.TogglePhone();
            Assert.IsTrue(phone.IsOpenForTests);
            Assert.AreEqual(PhoneUIController.View.Inicio, GetCurrentView());

            // Cambiar entre Misiones -> Paquetes -> Mensajes -> Radio Elqui: solo debe quedar la app activa
            phone.OpenToView(PhoneUIController.View.Misiones);
            Assert.AreEqual(PhoneUIController.View.Misiones, GetCurrentView());
            RectTransform content = GetPrivateField<RectTransform>(phone, "screenContent");
            Assert.IsNotNull(content.Find("MissionsHeaderCard"));

            phone.OpenToView(PhoneUIController.View.Paquetes);
            Assert.AreEqual(PhoneUIController.View.Paquetes, GetCurrentView());
            Assert.IsNull(content.Find("MissionsHeaderCard"), "Misiones no debe quedar abierta debajo de Paquetes.");
            Assert.IsNotNull(content.Find("EmptyParcelsCard"));

            phone.OpenToView(PhoneUIController.View.Mensajes);
            Assert.AreEqual(PhoneUIController.View.Mensajes, GetCurrentView());
            Assert.IsNull(content.Find("EmptyParcelsCard"), "Paquetes no debe quedar abierto debajo de Mensajes.");
            Assert.IsNotNull(content.Find("PhoneMessageUI"));

            // Botón Atrás de Android (EscapeRouter.HandleBackPress) vuelve a Inicio desde Mensajes
            Assert.IsTrue(EscapeRouter.HandleBackPress(true), "EscapeRouter debe procesar Atrás en el teléfono.");
            Assert.IsTrue(phone.IsOpenForTests, "Desde una app, Atrás vuelve a Inicio sin cerrar el teléfono.");
            Assert.AreEqual(PhoneUIController.View.Inicio, GetCurrentView());

            // Un segundo Atrás cierra el teléfono (simular avance de frame en EditMode)
            typeof(EscapeRouter).GetField("consumedFrame", BindingFlags.Static | BindingFlags.NonPublic)?.SetValue(null, -1);
            Assert.IsTrue(EscapeRouter.HandleBackPress(true));
            Assert.IsFalse(phone.IsOpenForTests, "Desde Inicio, Atrás debe cerrar el teléfono.");
        }

        [Test]
        public void Messages_CompactDetail_BackButtonReturnsToListBeforeHome()
        {
            EnsureMessageService();
            var svc = VillageMessageService.Instance;
            svc.QueueMessage(new VillageMessage
            {
                messageId = "msg_compact_1",
                senderFictionalName = "Elena",
                senderRole = SenderRole.Merchant,
                text = null, // También valida tolerancia a texto nulo
                dayGenerated = 2,
                isRead = false
            });

            phone.OpenToView(PhoneUIController.View.Mensajes);
            RectTransform content = GetPrivateField<RectTransform>(phone, "screenContent");
            PhoneMessageUI msgUi = content.GetComponentInChildren<PhoneMessageUI>(true);
            Assert.IsNotNull(msgUi);

            // Simular vista compacta con detalle abierto
            SetPrivateField(msgUi, "_compactDetail", true);
            InvokePrivateMethod(phone, "NavigateBack");

            Assert.AreEqual(PhoneUIController.View.Mensajes, GetCurrentView(),
                "En detalle compacto, Volver debe regresar a la lista de mensajes antes de salir a Inicio.");
            Assert.IsFalse(GetPrivateField<bool>(msgUi, "_compactDetail"));

            // Segundo Volver ya regresa a Inicio
            InvokePrivateMethod(phone, "NavigateBack");
            Assert.AreEqual(PhoneUIController.View.Inicio, GetCurrentView());

            AssertMin14PtAndNoWhitePlaceholders(content, allowInputWhite: false);
        }

        [Test]
        public void VillageMessageService_DeduplicatesAndPersistsReadAndDeletedAcrossReload()
        {
            EnsureMessageService();
            var svc = VillageMessageService.Instance;

            var msg1 = new VillageMessage
            {
                messageId = "msg_dup_1",
                senderFictionalName = "Bruno",
                senderRole = SenderRole.Merchant,
                text = "Mensaje 1",
                dayGenerated = 3,
                isRead = false
            };
            svc.QueueMessage(msg1);
            svc.QueueMessage(msg1); // Duplicado

            Assert.AreEqual(1, svc.GetMessagesForPhone().Count, "No deben encolarse mensajes con mismo messageId.");

            svc.MarkAsRead("msg_dup_1");
            svc.OnSaveGame(save.CurrentSave);

            // Simular recarga
            svc.OnLoadGame(save.CurrentSave);
            var afterReload = svc.GetMessagesForPhone();
            Assert.AreEqual(1, afterReload.Count);
            Assert.IsTrue(afterReload[0].isRead, "El estado leído debe persistir al recargar.");

            // Eliminar todos y comprobar que BindSaveLifecycle no resucita mensajes borrados
            svc.DeleteMessage("msg_dup_1");
            Assert.AreEqual(0, svc.GetMessagesForPhone().Count);
            InvokePrivateMethod(svc, "BindSaveLifecycle");
            Assert.AreEqual(0, svc.GetMessagesForPhone().Count,
                "BindSaveLifecycle no debe rehidratar mensajes eliminados antes de guardar.");
        }

        [Test]
        public void Paquetes_EmptyState_NoClippedText_Min14Pt_AndNoWhitePlaceholders()
        {
            phone.OpenToView(PhoneUIController.View.Paquetes);
            RectTransform content = GetPrivateField<RectTransform>(phone, "screenContent");
            Transform emptyCard = content.Find("EmptyParcelsCard");
            Assert.IsNotNull(emptyCard);

            foreach (LayoutElement le in emptyCard.GetComponentsInChildren<LayoutElement>(true))
            {
                Text t = le.GetComponent<Text>();
                if (t != null && t.text.Contains("Compra en la Tienda Online"))
                {
                    Assert.GreaterOrEqual(le.preferredHeight, 44f,
                        "El subtítulo de 2 líneas en Paquetes vacíos no debe quedar cortado con 22 px.");
                }
            }

            AssertMin14PtAndNoWhitePlaceholders(content, allowInputWhite: false);
        }

        [Test]
        public void RadioElqui_R29_PauseSilencesRadio_NoSpotifyOrYouTube_Min14Pt()
        {
            radioHostGO = new GameObject("TelefonoQA_Radio");
            radioHostGO.SetActive(false);
            VillaDelChef.Phone.CustomRadioManager radio = radioHostGO.AddComponent<VillaDelChef.Phone.CustomRadioManager>();
            UnifiedMusicHub hub = radioHostGO.AddComponent<UnifiedMusicHub>();
            SetPrivateField(phone, "musicHub", hub);

            // Persistencia aislada en RadioElqui/musica_usuario.json
            PropertyInfo savePathProp = typeof(UnifiedMusicHub).GetProperty("SavePath", BindingFlags.Instance | BindingFlags.NonPublic);
            string savePath = savePathProp?.GetValue(hub) as string;
            Assert.IsNotNull(savePath);
            StringAssert.EndsWith(Path.Combine("RadioElqui", "musica_usuario.json"), savePath);

            // Pausa silencia radio y música (decisión del dueño)
            MethodInfo setMenuPaused = typeof(VillaDelChef.Phone.CustomRadioManager).GetMethod("SetMenuPaused", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(setMenuPaused);
            setMenuPaused.Invoke(radio, new object[] { true });
            Assert.IsTrue(GetPrivateField<bool>(radio, "menuPaused"));
            Assert.IsFalse(radio.IsAudible, "Con pausa activa la radio no debe ser audible.");
            setMenuPaused.Invoke(radio, new object[] { false });
            Assert.IsFalse(GetPrivateField<bool>(radio, "menuPaused"));

            // UI de Radio Elqui: sin Spotify/YouTube, textos >= 14 pt, sin cuadros blancos indebidos
            phone.OpenToView(PhoneUIController.View.Musica);
            RectTransform content = GetPrivateField<RectTransform>(phone, "screenContent");
            foreach (Text t in content.GetComponentsInChildren<Text>(true))
            {
                string lower = (t.text ?? string.Empty).ToLowerInvariant();
                Assert.IsFalse(lower.Contains("spotify"), $"R29: mención prohibida a Spotify en '{t.text}'.");
                Assert.IsFalse(lower.Contains("youtube"), $"R29: mención prohibida a YouTube en '{t.text}'.");
            }
            AssertMin14PtAndNoWhitePlaceholders(content, allowInputWhite: true);
        }

        private void EnsureMessageService()
        {
            if (msgSvcGO != null) return;
            msgSvcGO = new GameObject("TelefonoQA_MsgService");
            var svc = msgSvcGO.AddComponent<VillageMessageService>();
            SetStaticPropertyOrField(typeof(VillageMessageService), "Instance", svc);
            InvokePrivateMethod(svc, "BindSaveLifecycle");
        }

        private PhoneUIController.View GetCurrentView()
        {
            return GetPrivateField<PhoneUIController.View>(phone, "currentView");
        }

        private static void AssertMin14PtAndNoWhitePlaceholders(Transform root, bool allowInputWhite)
        {
            Assert.IsNotNull(root);
            foreach (Text t in root.GetComponentsInChildren<Text>(true))
            {
                Assert.GreaterOrEqual(t.fontSize, 14, $"Texto '{t.text}' tiene fuente < 14 pt ({t.fontSize}).");
            }

            foreach (Image img in root.GetComponentsInChildren<Image>(true))
            {
                if (!img.enabled || img.sprite != null) continue;
                bool allowed = allowInputWhite && (img.gameObject.name == "SeekHandle" ||
                                                   img.gameObject.name == "MusicInput" ||
                                                   img.gameObject.name == "ImportText");
                if (!allowed)
                {
                    Assert.IsFalse(img.color == Color.white,
                        $"Cuadro blanco sin sprite detectado (R27) en '{img.gameObject.name}'.");
                }
            }
        }

        private static T GetPrivateField<T>(object target, string fieldName)
        {
            FieldInfo f = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(f, $"Campo privado '{fieldName}' no encontrado en {target.GetType().Name}.");
            return (T)f.GetValue(target);
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo f = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(f, $"Campo privado '{fieldName}' no encontrado en {target.GetType().Name}.");
            f.SetValue(target, value);
        }

        private static void InvokePrivateMethod(object target, string methodName, params object[] args)
        {
            MethodInfo m = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(m, $"Método privado '{methodName}' no encontrado en {target.GetType().Name}.");
            m.Invoke(target, args);
        }

        private static void SetStaticField(Type type, string fieldName, object value)
        {
            FieldInfo f = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (f != null) f.SetValue(null, value);
        }

        private static void SetStaticPropertyOrField(Type type, string memberName, object value)
        {
            PropertyInfo p = type.GetProperty(memberName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (p != null && p.SetMethod != null) { p.SetValue(null, value); return; }
            FieldInfo f = type.GetField(memberName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (f != null) f.SetValue(null, value);
        }
    }
}
#endif
