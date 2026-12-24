#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// QA_BOTON_ATRAS: Pruebas EditMode para EscapeRouter, EscapePriority, PauseMenuUI,
    /// BuildManager, MainMenuController, PrologueController y limpieza de registro al desactivar/destruir.
    /// </summary>
    [Category("QA_BOTON_ATRAS")]
    public class BotonAtrasEditModeTests
    {
        private class MockSaveManager : SaveManager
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

        private readonly List<UnityEngine.Object> createdObjects = new List<UnityEngine.Object>();
        private SaveManager previousSaveInstance;
        private BuildManager previousBuildInstance;
        private PauseMenuUI previousPauseInstance;
        private float previousTimeScale;

        [SetUp]
        public void SetUp()
        {
            previousTimeScale = Time.timeScale;
            previousSaveInstance = GetStaticField<SaveManager>(typeof(SaveManager), "_instance");
            previousBuildInstance = GetStaticField<BuildManager>(typeof(BuildManager), "<Instance>k__BackingField");
            previousPauseInstance = GetStaticField<PauseMenuUI>(typeof(PauseMenuUI), "instance");

            EscapeRouter.ResetForTests();

            var saveGo = CreateObject("MockSaveManager");
            var mockSave = saveGo.AddComponent<MockSaveManager>();
            mockSave.CurrentSave = new SaveData();
            SetStaticField(typeof(SaveManager), "_instance", mockSave);
        }

        [TearDown]
        public void TearDown()
        {
            EscapeRouter.ResetForTests();
            Time.timeScale = previousTimeScale;

            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(createdObjects[i]);
                }
            }
            createdObjects.Clear();

            SetStaticField(typeof(SaveManager), "_instance", previousSaveInstance);
            SetStaticField(typeof(BuildManager), "<Instance>k__BackingField", previousBuildInstance);
            SetStaticField(typeof(PauseMenuUI), "instance", previousPauseInstance);
        }

        [Test]
        public void UnSoloToque_CierraSoloPanelSuperior_YNoAbrePausaEnMismoFrame()
        {
            int closedBottom = 0;
            int closedTop = 0;
            object bottomOwner = new object();
            object topOwner = new object();

            EscapeRouter.Register(bottomOwner, () => closedBottom++);
            EscapeRouter.Register(topOwner, () => closedTop++);

            bool handled = EscapeRouter.HandleBackPress(escapePressedOverride: true);

            Assert.IsTrue(handled, "El primer toque de Atrás debe cerrar el panel superior.");
            Assert.AreEqual(1, closedTop, "Solo debe cerrarse el panel superior.");
            Assert.AreEqual(0, closedBottom, "No debe cerrarse el panel inferior en el mismo frame.");
            Assert.IsTrue(EscapeRouter.WasConsumedThisFrame, "Escape debe quedar consumido en el frame.");

            var pauseGo = CreateObject("PauseMenuUI_Test");
            var pause = pauseGo.AddComponent<PauseMenuUI>();
            SetStaticField(typeof(PauseMenuUI), "instance", pause);

            bool pauseConsumed = pause.ProcessEscapeAndBack(escapePressedOverride: true);
            Assert.IsFalse(pauseConsumed, "La pausa no debe abrirse en el mismo frame en que se cerró un panel.");
            Assert.IsFalse(pause.IsOpen, "PauseMenuUI debe permanecer cerrado tras cerrar otro panel.");
        }

        [Test]
        public void TodoCerrado_AtrasAbrePausa_YDesdePausaLaCierra()
        {
            var pauseGo = CreateObject("PauseMenuUI_Test");
            var pause = pauseGo.AddComponent<PauseMenuUI>();
            SetStaticField(typeof(PauseMenuUI), "instance", pause);

            Assert.IsFalse(pause.IsOpen);

            bool opened = pause.ProcessEscapeAndBack(escapePressedOverride: true);
            Assert.IsTrue(opened, "Con todo cerrado, Atrás debe abrir la pausa.");
            Assert.IsTrue(pause.IsOpen, "PauseMenuUI debe quedar abierto.");

            // Simula siguiente frame
            EscapeRouter.ResetForTests();

            bool closed = pause.ProcessEscapeAndBack(escapePressedOverride: true);
            Assert.IsTrue(closed, "Desde la pausa, Atrás debe cerrarla.");
            Assert.IsFalse(pause.IsOpen, "PauseMenuUI debe quedar cerrado.");
        }

        [Test]
        public void ModoConstruccion_ConObjetoEnMano_AtrasCancelaAntesDeSalir()
        {
            var bmGo = CreateObject("BuildManager_Test");
            var bm = bmGo.AddComponent<BuildManager>();
            SetStaticField(typeof(BuildManager), "<Instance>k__BackingField", bm);

            var furniture = ScriptableObject.CreateInstance<FurnitureSO>();
            furniture.furnitureID = "test_chair";
            furniture.furnitureName = "Silla Test";
            createdObjects.Add(furniture);

            bm.isBuildMode = true;
            bm.selectedFurniture = furniture;

            Assert.IsTrue(EscapeRouter.HasHigherPriorityModalOpen(EscapePriority.Pause),
                "Mientras el modo construcción está activo, PauseMenuUI no debe tener prioridad sobre Escape.");

            MethodInfo processEscape = typeof(BuildManager).GetMethod(
                "ProcessEscapeInBuildMode",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(processEscape, "BuildManager debe exponer ProcessEscapeInBuildMode.");

            bool firstHandled = (bool)processEscape.Invoke(bm, new object[] { (bool?)true });
            Assert.IsTrue(firstHandled, "El primer toque debe ser consumido por BuildManager.");
            Assert.IsNull(bm.selectedFurniture, "El primer toque debe cancelar el objeto en mano.");
            Assert.IsTrue(bm.isBuildMode, "El primer toque NO debe salir del modo construcción si había un objeto en mano.");

            // Simula siguiente frame
            EscapeRouter.ResetForTests();

            bool secondHandled = (bool)processEscape.Invoke(bm, new object[] { (bool?)true });
            Assert.IsTrue(secondHandled, "El segundo toque debe ser consumido por BuildManager.");
            Assert.IsFalse(bm.isBuildMode, "El segundo toque sin objeto en mano debe salir del modo construcción.");
        }

        [Test]
        public void PrologueYMainMenu_AtrasRetrocedePaso_OCierraModal()
        {
            var prologueGo = CreateObject("PrologueController_Test");
            var prologue = prologueGo.AddComponent<PrologueController>();
            SetPrivateField(prologue, "currentStep", 1);

            prologue.HandleBackPressed();
            Assert.AreEqual(0, prologue.CurrentStep, "En 03_Prologue, Atrás desde el paso 1 debe volver al paso 0.");

            var menuGo = CreateObject("MainMenuController_Test");
            var menu = menuGo.AddComponent<MainMenuController>();
            var optionsGo = CreateObject("OptionsPanel");
            optionsGo.SetActive(true);
            menu.optionsPanel = optionsGo;

            var errorModalGo = CreateObject("SceneErrorModal");
            errorModalGo.SetActive(true);
            SetPrivateField(menu, "sceneErrorModal", errorModalGo);

            MethodInfo handleBack = typeof(MainMenuController).GetMethod(
                "HandleBackPressed",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(handleBack);

            // Primero cierra sceneErrorModal sin cerrar optionsPanel ni salir del juego
            handleBack.Invoke(menu, null);
            Assert.IsNull(GetPrivateField<GameObject>(menu, "sceneErrorModal"),
                "Atrás debe cerrar sceneErrorModal antes que otros paneles.");
            Assert.IsTrue(optionsGo.activeSelf, "optionsPanel no debe cerrarse en el mismo toque.");

            // Segundo toque cierra optionsPanel
            handleBack.Invoke(menu, null);
            Assert.IsFalse(optionsGo.activeSelf, "El segundo Atrás debe cerrar optionsPanel.");
        }

        [Test]
        public void PanelesDesactivadosODestruidos_NoQuedanRegistradosEnEscapeRouter()
        {
            var orderGo = CreateObject("OrderBoardUI_Test");
            var orderBoard = orderGo.AddComponent<OrderBoardUI>();
            EscapeRouter.Register(orderBoard, orderBoard.Close);
            Assert.AreEqual(1, EscapeRouter.BackStackCount);

            orderGo.SetActive(false);
            InvokePrivate(orderBoard, "OnDisable");
            Assert.AreEqual(0, EscapeRouter.BackStackCount, "OrderBoardUI desactivado debe desregistrarse de EscapeRouter.");

            var questGo = CreateObject("QuestUI_Test");
            var questUi = questGo.AddComponent<QuestUI>();
            EscapeRouter.Register(questUi, questUi.Close);
            Assert.AreEqual(1, EscapeRouter.BackStackCount);

            questGo.SetActive(false);
            InvokePrivate(questUi, "OnDisable");
            Assert.AreEqual(0, EscapeRouter.BackStackCount, "QuestUI desactivado debe desregistrarse de EscapeRouter.");

            var storyGo = CreateObject("StoryCampaignUI_Test");
            var storyUi = storyGo.AddComponent<StoryCampaignUI>();
            EscapeRouter.Register(storyUi, storyUi.Close);
            Assert.AreEqual(1, EscapeRouter.BackStackCount);

            InvokePrivate(storyUi, "OnDestroy");
            UnityEngine.Object.DestroyImmediate(storyGo);
            Assert.AreEqual(0, EscapeRouter.BackStackCount, "StoryCampaignUI destruido debe desregistrarse de EscapeRouter.");
        }

        private GameObject CreateObject(string name)
        {
            var go = new GameObject(name);
            createdObjects.Add(go);
            return go;
        }

        private static T GetStaticField<T>(Type type, string fieldName) where T : class
        {
            FieldInfo fi = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(fi, $"Campo estático no encontrado: {type.Name}.{fieldName}");
            return fi.GetValue(null) as T;
        }

        private static void SetStaticField(Type type, string fieldName, object value)
        {
            FieldInfo fi = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(fi, $"Campo estático no encontrado: {type.Name}.{fieldName}");
            fi.SetValue(null, value);
        }

        private static void InvokePrivate(object target, string methodName, params object[] args)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(method, $"Método no encontrado: {target.GetType().Name}.{methodName}");
            method.Invoke(target, args);
        }

        private static T GetPrivateField<T>(object target, string fieldName) where T : class
        {
            FieldInfo fi = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            return fi != null ? fi.GetValue(target) as T : null;
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo fi = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            if (fi != null) fi.SetValue(target, value);
        }
    }
}
#endif
