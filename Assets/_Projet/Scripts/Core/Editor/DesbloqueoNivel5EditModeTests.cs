#if UNITY_EDITOR
using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.Network.Modes;
using VillaDelChef.NPC;
using VillaDelChef.Progression;
using VillaDelChef.Save;
using VillaDelChef.UI;
using Object = UnityEngine.Object;

namespace VillaDelChef.EditorTools
{
    /// <summary>
    /// Partida aislada con un nivel dado y el tutorial terminado o no. Usa la configuración real de la ciudad.
    /// </summary>
    internal sealed class NivelDePrueba : IDisposable
    {
        private sealed class Saves : SaveManager
        {
            public override bool SaveGame() => false;
            public override void MarkDirty() { }
        }

        private const BindingFlags Flags = BindingFlags.Static | BindingFlags.NonPublic;
        private static readonly FieldInfo SaveField = typeof(SaveManager).GetField("_instance", Flags);
        private static readonly FieldInfo ProgressionField = typeof(ProgressionManager).GetField("<Instance>k__BackingField", Flags);
        private static readonly FieldInfo TutorialField = typeof(TutorialManager).GetField("_instance", Flags);

        private readonly GameObject host;
        private readonly object previousSave;
        private readonly object previousProgression;
        private readonly object previousTutorial;
        private readonly bool previousQa;
        private readonly TutorialManager tutorial;

        public SaveData Save { get; }

        public int Nivel
        {
            set => Save.level = value;
        }

        public bool TutorialTerminado
        {
            set
            {
                Save.tutorialCompleted = value;
                tutorial.isTutorialActive = !value;
                tutorial.currentStep = value ? TutorialStep.Completed : TutorialStep.CookFirstDish;
            }
        }

        public NivelDePrueba(int nivel)
        {
            previousSave = SaveField.GetValue(null);
            previousProgression = ProgressionField.GetValue(null);
            previousTutorial = TutorialField.GetValue(null);
            previousQa = ChefVsChefController.QaPlaytestUnlockEnabled;
            ChefVsChefController.QaPlaytestUnlockEnabled = false;
            CityAccessConfig.ClearOverrideForTests();
            CityAccessConfig.InvalidateCache();

            host = new GameObject("NivelDePrueba");
            host.SetActive(false); // sin Awake ni archivo de guardado real
            var saves = host.AddComponent<Saves>();
            Save = new SaveData { level = nivel };
            saves.CurrentSave = Save;
            tutorial = host.AddComponent<TutorialManager>();
            SaveField.SetValue(null, saves);
            ProgressionField.SetValue(null, null);
            TutorialField.SetValue(null, tutorial);
            TutorialTerminado = true;
        }

        public void Dispose()
        {
            SaveField.SetValue(null, previousSave);
            ProgressionField.SetValue(null, previousProgression);
            TutorialField.SetValue(null, previousTutorial);
            ChefVsChefController.QaPlaytestUnlockEnabled = previousQa;
            Object.DestroyImmediate(host);
        }
    }

    public sealed class DesbloqueoNivel5EditModeTests
    {
        private NivelDePrueba nivel;
        private GameObject holder;

        [SetUp]
        public void SetUp()
        {
            nivel = new NivelDePrueba(4);
            holder = new GameObject("Desbloqueo_Test");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(holder);
            nivel.Dispose();
        }

        [Test]
        public void Nivel4_CiudadYMultijugadorCerrados()
        {
            Assert.IsFalse(RestaurantExitDoorTrigger.IsCityAccessAllowed(out string ciudad));
            Assert.AreEqual(CityAccessConfig.DefaultBlockedMessage, ciudad);
            Assert.IsFalse(MultijugadorAcceso.Permitido(out string motivo));
            Assert.AreEqual(MultijugadorAcceso.MensajeNivel, motivo);
            Assert.IsFalse(ChefVsChefController.IsVsModeUnlocked);
        }

        [Test]
        public void Nivel5_CiudadYMultijugadorAbiertos()
        {
            nivel.Nivel = 5;

            Assert.IsTrue(RestaurantExitDoorTrigger.IsCityAccessAllowed(out _));
            Assert.IsTrue(MultijugadorAcceso.Permitido(out string motivo));
            Assert.IsEmpty(motivo);
            Assert.IsTrue(ChefVsChefController.IsVsModeUnlocked);
        }

        [Test]
        public void TutorialSinTerminar_MantieneTodoCerrado()
        {
            nivel.Nivel = 5;
            nivel.TutorialTerminado = false;

            Assert.IsFalse(RestaurantExitDoorTrigger.IsCityAccessAllowed(out string ciudad));
            Assert.AreEqual(RestaurantExitDoorTrigger.TutorialBlockedMessage, ciudad);
            Assert.IsFalse(MultijugadorAcceso.Permitido(out string motivo));
            Assert.AreEqual(MultijugadorAcceso.MensajeTutorial, motivo);
            Assert.AreEqual(TutorialNivel5.Cual.Ninguno, TutorialNivel5.Candidato(nivel.Save, "02_Restaurant", false));
        }

        [Test]
        public void SubidaEnVivo_ActualizaPuertaYPestanaDelMapa()
        {
            var door = holder.AddComponent<RestaurantExitDoorTrigger>();
            var phone = holder.AddComponent<PhoneUIController>();
            try
            {
                phone.EnsureUIBuilt();
                var tab = (RectTransform)typeof(PhoneUIController)
                    .GetField("mapTab", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(phone);
                Assert.IsNotNull(tab);
                Assert.IsFalse(tab.gameObject.activeSelf);
                Assert.AreEqual(CityAccessConfig.DefaultBlockedMessage, door.InteractionPrompt);

                nivel.Nivel = 5;
                // En EditMode OnEnable no corre: se llama al mismo método que escucha OnLevelUp.
                typeof(PhoneUIController).GetMethod("HandleNivelSubido", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(phone, new object[] { 5 });

                Assert.IsTrue(tab.gameObject.activeSelf);
                StringAssert.Contains("Salir a Vicuña", door.InteractionPrompt);
            }
            finally
            {
                var canvas = GameObject.Find("PhoneCanvas_Root");
                if (canvas != null)
                {
                    canvas.SetActive(false);
                    holder.SetActive(false);
                    Object.DestroyImmediate(canvas);
                }
            }
        }

        [Test]
        public void Tutoriales_SalenUnaSolaVezPorPartida()
        {
            nivel.Nivel = 5;
            var tutoriales = holder.AddComponent<TutorialNivel5>();
            var casos = new[]
            {
                (TutorialNivel5.Cual.Aviso, "02_Restaurant", false),
                (TutorialNivel5.Cual.Ciudad, "Ciudad_Base", false),
                (TutorialNivel5.Cual.Multijugador, "02_Restaurant", true)
            };

            foreach (var (cual, escena, multi) in casos)
            {
                Assert.AreEqual(cual, TutorialNivel5.Candidato(nivel.Save, escena, multi));
                Assert.IsTrue(tutoriales.Iniciar(cual, nivel.Save));
                Assert.AreEqual(cual, tutoriales.Actual);
                Assert.IsTrue(tutoriales.Visible);
                tutoriales.Cerrar();
                Assert.IsFalse(tutoriales.Visible);
                Assert.IsFalse(tutoriales.Iniciar(cual, nivel.Save));
                Assert.AreEqual(TutorialNivel5.Cual.Ninguno, TutorialNivel5.Candidato(nivel.Save, escena, multi));
            }

            var guardada = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(nivel.Save));
            Assert.IsTrue(guardada.avisoNivel5Visto && guardada.tutorialCiudadVisto && guardada.tutorialMultijugadorVisto);
            var nueva = new SaveData();
            Assert.IsFalse(nueva.avisoNivel5Visto || nueva.tutorialCiudadVisto || nueva.tutorialMultijugadorVisto);
        }

        [Test]
        public void Tutorial_AvanzaConSiguienteHastaCerrar()
        {
            nivel.Nivel = 5;
            var tutoriales = holder.AddComponent<TutorialNivel5>();
            Assert.IsTrue(tutoriales.Iniciar(TutorialNivel5.Cual.Ciudad, nivel.Save));

            int pasos = TutorialNivel5.Textos(TutorialNivel5.Cual.Ciudad, false).Length;
            for (int i = 0; i < pasos; i++) tutoriales.Vista.nextButton.onClick.Invoke();

            Assert.AreEqual(TutorialNivel5.Cual.Ninguno, tutoriales.Actual);
        }
    }
}
#endif
