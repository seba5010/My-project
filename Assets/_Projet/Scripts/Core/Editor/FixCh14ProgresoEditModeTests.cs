#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Narrative;
using VillaDelChef.Save;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// FIX_CH14_PROGRESO: pruebas EditMode para GetProgress() en CH14 y capítulos CH03..CH16.
    /// - CH14 no salta a 100 con 1 logro desbloqueado, llega a 100 al completar todos y es estable al reabrir.
    /// - CH08 no salta a 100 con 1 reseña positiva.
    /// - Ningún capítulo CH03..CH16 divide por cero ni sale de [0, 100] con denominadores en 0.
    /// </summary>
    [Category("VDC_L4_12_FIX_CH14_PROGRESO")]
    public class FixCh14ProgresoEditModeTests
    {
        private class MockSaveManager : SaveManager
        {
            private SaveData mockData = new SaveData();
            public override SaveData CurrentSave { get => mockData; set => mockData = value; }
            public override SaveData SaveData => mockData;
            public override void MarkDirty() { isSaveDirty = true; }
        }

        private readonly List<GameObject> objects = new List<GameObject>();
        private MockSaveManager mockSave;

        [SetUp]
        public void SetUp()
        {
            Cleanup();

            var saveGo = new GameObject("MockSaveManager_FIX_CH14_PROGRESO");
            objects.Add(saveGo);
            mockSave = saveGo.AddComponent<MockSaveManager>();
            mockSave.CurrentSave = new SaveData
            {
                saveVersion = SaveManager.CURRENT_SAVE_VERSION,
                level = 1,
                coins = 0
            };
            SetSingleton(typeof(SaveManager), "_instance", mockSave);
        }

        [TearDown]
        public void TearDown() => Cleanup();

        [Test]
        public void CH14_GetProgress_IsProportional_Reaches100OnFullCompletion_AndIsStableOnReopen()
        {
            var go = CreateObject("CH14_Progress");
            var chapter = go.AddComponent<Chapter14_LogrosTrofeos>();
            chapter.Initialize();

            Assert.AreEqual(0, chapter.GetProgress(), "Sin logros desbloqueados el progreso debe ser 0.");

            int totalLogros = chapter.definicionesLogros.Count;
            Assert.Greater(totalLogros, 1, "Debe haber más de 1 logro por defecto.");

            // Desbloquear 1 logro: antes del fix saltaba a 100 al reabrir por (progresoGeneral * 100f) * 40f.
            var primero = chapter.definicionesLogros[0];
            chapter.ActualizarProgresoLogro(primero.nombreLogro, primero.progresoRequerido);

            int esperadoUno = Mathf.RoundToInt(100f * 1f / totalLogros);
            int progresoAntesDeReabrir = chapter.GetProgress();
            Assert.AreEqual(esperadoUno, progresoAntesDeReabrir, "1 logro desbloqueado debe reflejar proporción real.");
            Assert.Less(progresoAntesDeReabrir, 100, "1 logro no debe marcar 100%.");

            // Simular guardado + reapertura con una nueva instancia.
            mockSave.CurrentSave.totalLogrosDesbloqueados = chapter.totalLogrosDesbloqueados;
            mockSave.CurrentSave.definicionesLogros = chapter.definicionesLogros;
            mockSave.CurrentSave.progresoGeneral = chapter.progresoGeneral;

            var goReabierto = CreateObject("CH14_Reopened");
            var chapterReabierto = goReabierto.AddComponent<Chapter14_LogrosTrofeos>();
            chapterReabierto.Initialize();

            Assert.AreEqual(progresoAntesDeReabrir, chapterReabierto.GetProgress(),
                "Al reabrir el progreso debe mantenerse estable.");

            // Completar todos los logros disponibles.
            for (int i = 0; i < chapterReabierto.definicionesLogros.Count; i++)
            {
                var logro = chapterReabierto.definicionesLogros[i];
                if (logro == null || logro.desbloqueado) continue;
                chapterReabierto.ActualizarProgresoLogro(logro.nombreLogro, logro.progresoRequerido);
            }

            Assert.AreEqual(100, chapterReabierto.GetProgress(),
                "Al completar todos los logros el progreso debe alcanzar exactamente 100.");
        }

        [Test]
        public void CH14_GetProgress_ZeroTotals_DoesNotDivideByZero()
        {
            var go = CreateObject("CH14_Zero");
            var chapter = go.AddComponent<Chapter14_LogrosTrofeos>();
            chapter.definicionesLogros = new List<Chapter14_LogrosTrofeos.LogroDefinicion>();
            chapter.totalLogrosDisponibles = 0;

            Assert.AreEqual(0, chapter.GetProgress());

            chapter.ch14Unlocked = true;
            Assert.AreEqual(100, chapter.GetProgress());
        }

        [Test]
        public void CH08_GetProgress_OnePositiveReview_DoesNotJumpTo100()
        {
            var go = CreateObject("CH08_Progress");
            var chapter = go.AddComponent<Chapter08_ResenasFeedback>();
            chapter.Initialize();

            Assert.AreEqual(0, chapter.GetProgress());

            chapter.RegistrarReseñaManual(5, "Excelente", "c1");
            int progreso = chapter.GetProgress();
            Assert.Greater(progreso, 0);
            Assert.Less(progreso, 100, "1 reseña positiva de 20 requeridas no debe saturar el progreso a 100.");
        }

        [Test]
        public void Chapters03To16_GetProgress_ZeroDenominators_StayWithin0And100()
        {
            var ch03 = CreateObject("CH03_Zero").AddComponent<Chapter03_IngredienteFaltante>();
            ch03.criticalIngredients.Clear();
            Assert.That(ch03.GetProgress(), Is.InRange(0, 100));

            var ch08 = CreateObject("CH08_Zero").AddComponent<Chapter08_ResenasFeedback>();
            ch08.metaReseñas = 0;
            Assert.That(ch08.GetProgress(), Is.InRange(0, 100));

            var ch10 = CreateObject("CH10_Zero").AddComponent<Chapter10_SistemaPedidos>();
            ch10.tamanioMaximoCola = 0;
            ch10.tiempoMaximoEspera = 0f;
            Assert.That(ch10.GetProgress(), Is.InRange(0, 100));

            var ch11 = CreateObject("CH11_Zero").AddComponent<Chapter11_ProgresionFinal>();
            ch11.nivelMaximoCampaña = 0;
            ch11.experienciaSiguienteNivel = 0;
            Assert.That(ch11.GetProgress(), Is.InRange(0, 100));

            var ch12 = CreateObject("CH12_Zero").AddComponent<Chapter12_CampanaCompleta>();
            ch12.totalCapítulosCampaña = 0;
            ch12.estrellasMaximas = 0;
            Assert.That(ch12.GetProgress(), Is.InRange(0, 100));

            var ch13 = CreateObject("CH13_Zero").AddComponent<Chapter13_SistemaMisiones>();
            ch13.totalMisionesCampaña = 0;
            Assert.That(ch13.GetProgress(), Is.InRange(0, 100));

            var ch15 = CreateObject("CH15_Zero").AddComponent<Chapter15_EventosEstacionales>();
            ch15.totalEstacionesAño = 0;
            ch15.historialEventos = null;
            Assert.That(ch15.GetProgress(), Is.InRange(0, 100));

            var ch16 = CreateObject("CH16_Zero").AddComponent<Chapter16_MiniJuegosOpcionales>();
            ch16.totalMiniJuegosMeta = 0;
            Assert.That(ch16.GetProgress(), Is.InRange(0, 100));
        }

        [Test]
        public void Chapters17To24_GetProgress_ZeroDenominators_StayWithin0And100()
        {
            var ch17 = CreateObject("CH17_Zero").AddComponent<Chapter17_PersonalizacionDecoracion>();
            ch17.totalElementosMeta = 0;
            Assert.That(ch17.GetProgress(), Is.InRange(0, 100));

            var ch19 = CreateObject("CH19_Zero").AddComponent<Chapter19_TutorialOnboarding>();
            ch19.totalTutorialesPrincipales = 0;
            ch19.pasosTutorialActual = null;
            ch19.historialTutoriales = null;
            Assert.That(ch19.GetProgress(), Is.InRange(0, 100));

            var ch20 = CreateObject("CH20_Zero").AddComponent<Chapter20_ConstruccionMejorada>();
            ch20.historialColocaciones = null;
            Assert.That(ch20.GetProgress(), Is.InRange(0, 100));

            var ch21 = CreateObject("CH21_Zero").AddComponent<Chapter21_SistemaEconomia>();
            ch21.economyManager = null;
            Assert.That(ch21.GetProgress(), Is.InRange(0, 100));
            Assert.Less(ch21.GetProgress(), 100, "Sin EconomyManager ni desbloqueo no debe reportar progreso completo.");

            var ch22 = CreateObject("CH22_Zero").AddComponent<Chapter22_SistemaClientesAvanzado>();
            ch22.clientesMeta = 0;
            ch22.totalClientesAtendidos = 0;
            ch22.clientesPorPersonalidad = null;
            ch22.historialClientes = null;
            Assert.That(ch22.GetProgress(), Is.InRange(0, 100));

            var ch23 = CreateObject("CH23_Zero").AddComponent<Chapter23_AudioCompleto>();
            ch23.pistasMusicaMeta = 0;
            ch23.sfxMeta = 0;
            ch23.volumenMusica = 0.7f;
            ch23.volumenSFX = 0.8f;
            Assert.That(ch23.GetProgress(), Is.InRange(0, 100));
            Assert.Less(ch23.GetProgress(), 100, "Volumen configurado no debe saturar progreso sin pistas/SFX reproducidos.");

            var ch24 = CreateObject("CH24_Zero").AddComponent<Chapter24_RecetasCompleto>();
            ch24.recetasMetaTotal = 0;
            ch24.recetasPorCategoria = null;
            ch24.historialRecetas = null;
            Assert.That(ch24.GetProgress(), Is.InRange(0, 100));
        }

        private GameObject CreateObject(string name)
        {
            var go = new GameObject(name);
            objects.Add(go);
            return go;
        }

        private void Cleanup()
        {
            for (int i = 0; i < objects.Count; i++)
            {
                if (objects[i] != null) UnityEngine.Object.DestroyImmediate(objects[i]);
            }
            objects.Clear();

            ClearSingleton(typeof(SaveManager), "_instance");
        }

        private static void SetSingleton(Type type, string fieldName, object value)
        {
            var field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (field != null)
            {
                field.SetValue(null, value);
                return;
            }

            var prop = type.GetProperty(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (prop != null && prop.CanWrite)
            {
                prop.SetValue(null, value);
                return;
            }

            Assert.Fail($"SetSingleton: no se encontró campo ni propiedad escribible '{fieldName}' en {type.Name}.");
        }

        private static void ClearSingleton(Type type, string fieldName)
        {
            SetSingleton(type, fieldName, null);
        }
    }
}
#endif
