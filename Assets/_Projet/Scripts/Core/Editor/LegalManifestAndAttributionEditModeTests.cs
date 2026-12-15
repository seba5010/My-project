#if UNITY_EDITOR
using System.IO;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Managers;
using VillaDelChef.Phone.MusicProviders;
using VillaDelChef.Save;

namespace VillaDelChef.Core.Editor.Tests
{
    /// <summary>
    /// Suite de pruebas EditMode para la certificación legal y de atribuciones (VDC-LEGAL-001).
    /// Valida: existencia del manifiesto legal, política de privacidad offline,
    /// ausencia de SDKs invasivos de telemetría, persistencia local segura,
    /// cobertura de los 12 audios oficiales y trazabilidad del patrimonio artístico.
    /// </summary>
    public class LegalManifestAndAttributionEditModeTests
    {
        private static readonly string ProjectRoot = Directory.GetParent(Application.dataPath).FullName;
        private static readonly string LegalManifestPath = Path.Combine(ProjectRoot, "Assets", "_Projet", "Documentation", "LEGAL_MANIFEST_AND_ATTRIBUTIONS.md");
        private static readonly string AudioManifestPath = Path.Combine(ProjectRoot, "Assets", "_Projet", "Documentation", "AUDIO_MANIFEST_AND_COVERAGE.md");
        private static readonly string MainMenuScenePath = Path.Combine(ProjectRoot, "Assets", "_Projet", "Scenes", "01_MainMenu.unity");

        [Test]
        public void Legal_01_ManifestDocumentExists_AndContainsAllMandatorySections()
        {
            Assert.IsTrue(File.Exists(LegalManifestPath), $"El manifiesto legal no existe en {LegalManifestPath}");

            string content = File.ReadAllText(LegalManifestPath);
            Assert.IsTrue(content.Contains("MANIFIESTO LEGAL, ATRIBUCIONES DE PROPIEDAD INTELECTUAL"), "Título principal no encontrado en manifiesto legal.");
            Assert.IsTrue(content.Contains("com.seba5010.villadelchef"), "Application Identifier no documentado en manifiesto legal.");
            Assert.IsTrue(content.Contains("seba5010"), "Autor titular (seba5010) no documentado en manifiesto legal.");
            Assert.IsTrue(content.Contains("Política de Privacidad Offline"), "Sección de Privacidad Offline no encontrada.");
            Assert.IsTrue(content.Contains("Manifiesto y Trazabilidad de Audio"), "Sección de Audio no encontrada.");
            Assert.IsTrue(content.Contains("Manifiesto y Trazabilidad de Arte Visual"), "Sección de Arte Visual no encontrada.");
            Assert.IsTrue(content.Contains("Elenco Social de Personajes (Friends)"), "Sección de Friends no encontrada.");
            Assert.IsTrue(content.Contains("Fuentes Tipográficas"), "Sección de Fuentes no encontrada.");
            Assert.IsTrue(content.Contains("Declaración de Cumplimiento de Release 1.0"), "Sección de Cumplimiento 1.0 no encontrada.");
        }

        [Test]
        public void Legal_02_OfflinePrivacyGuarantee_NoInvasiveTrackingSDKsInSourceCode()
        {
            string scriptsDir = Path.Combine(ProjectRoot, "Assets", "_Projet", "Scripts");
            Assert.IsTrue(Directory.Exists(scriptsDir), "Carpeta Scripts no existe.");

            string[] csharpFiles = Directory.GetFiles(scriptsDir, "*.cs", SearchOption.AllDirectories);
            string[] forbiddenPatterns = new[]
            {
                "Adjust.trackEvent",
                "AppsFlyer.sendEvent",
                "FirebaseAnalytics",
                "Facebook.Unity.FB.Init",
                "GoogleAnalyticsV4"
            };

            foreach (string file in csharpFiles)
            {
                if (file.EndsWith("LegalManifestAndAttributionEditModeTests.cs")) continue;
                string text = File.ReadAllText(file);
                foreach (string forbidden in forbiddenPatterns)
                {
                    Assert.IsFalse(text.Contains(forbidden),
                        $"Detección de telemetría/tracking invasivo prohibido '{forbidden}' en {file}. Villa del Chef es 100% offline.");
                }
            }
        }

        [Test]
        public void Legal_03_SaveDataIsolation_PersistenceIsStrictlyLocal()
        {
            string saveManagerScript = Path.Combine(ProjectRoot, "Assets", "_Projet", "Scripts", "Save", "SaveManager.cs");
            Assert.IsTrue(File.Exists(saveManagerScript), "SaveManager.cs no existe.");

            string content = File.ReadAllText(saveManagerScript);
            Assert.IsTrue(content.Contains("Application.persistentDataPath"), "SaveManager debe guardar exclusivamente en Application.persistentDataPath.");
            Assert.IsFalse(content.Contains("UnityWebRequest.Post"), "SaveManager no debe subir partidas por red.");
            Assert.IsFalse(content.Contains("HttpClient"), "SaveManager no debe usar HttpClient para partidas.");
        }

        [Test]
        public void Legal_04_AudioManifestCoverage_All12StandardClipsExistAndAreAccountedFor()
        {
            string audioDir = Path.Combine(ProjectRoot, "Assets", "_Projet", "Audio");
            Assert.IsTrue(Directory.Exists(audioDir), "Carpeta Audio no existe.");

            string[] expectedAudios = new[]
            {
                "Music/cozy_restaurant_bgm.wav",
                "SFX/button_click.wav",
                "SFX/coin_clink.wav",
                "SFX/cooking_sizzle.wav",
                "SFX/crop_harvest.wav",
                "SFX/dish_ready.wav",
                "SFX/door_close.wav",
                "SFX/door_open.wav",
                "SFX/level_up.wav",
                "SFX/microwave_hum.wav",
                "SFX/oven_flame.wav",
                "SFX/touch_pop.wav"
            };

            foreach (string audioRel in expectedAudios)
            {
                string fullPath = Path.Combine(audioDir, audioRel);
                Assert.IsTrue(File.Exists(fullPath), $"Archivo de audio esperado no existe: {fullPath}");
            }

            Assert.IsTrue(File.Exists(AudioManifestPath), "AUDIO_MANIFEST_AND_COVERAGE.md debe existir.");
        }

        [Test]
        public void Legal_05_MainMenuCredits_AttributionAndCopyrightMatchesAuthor()
        {
            Assert.IsTrue(File.Exists(MainMenuScenePath), "01_MainMenu.unity debe existir.");
            string sceneText = File.ReadAllText(MainMenuScenePath);

            Assert.IsTrue(sceneText.Contains("seba5010"), "Los créditos de 01_MainMenu deben atribuir a seba5010.");
            Assert.IsTrue(sceneText.Contains("code_seba5010"), "Los créditos de 01_MainMenu deben contener la referencia de Instagram del creador.");
            Assert.IsTrue(sceneText.Contains("VILLA DEL CHEF"), "Los créditos deben incluir el título VILLA DEL CHEF.");
        }

        [Test]
        public void Legal_06_RadioElqui_FederatedProvidersAdhereToLicenseContracts()
        {
            // Verificamos que los proveedores oficiales existen y cumplen con la interfaz de contrato
            Assert.IsNotNull(typeof(AudiusProvider).GetInterface(nameof(IMusicProvider)), "AudiusProvider debe implementar IMusicProvider.");
            Assert.IsNotNull(typeof(CcMixterProvider).GetInterface(nameof(IMusicProvider)), "CcMixterProvider debe implementar IMusicProvider.");
            Assert.IsNotNull(typeof(OpenverseProvider).GetInterface(nameof(IMusicProvider)), "OpenverseProvider debe implementar IMusicProvider.");
            Assert.IsNotNull(typeof(LocalMusicProvider).GetInterface(nameof(IMusicProvider)), "LocalMusicProvider debe implementar IMusicProvider.");
        }

        [Test]
        public void Legal_07_FoodHeritageProtection_All8LotsRemainDocumentedAndProtected()
        {
            string agentsDoc = Path.Combine(ProjectRoot, "AGENTS.md");
            Assert.IsTrue(File.Exists(agentsDoc), "AGENTS.md debe existir.");

            string agentsText = File.ReadAllText(agentsDoc);
            Assert.IsTrue(agentsText.Contains("LOTES 01 a 08 CONSOLIDADOS"), "Regla 7 de AGENTS.md debe proteger explícitamente los Lotes 01 a 08.");
            Assert.IsTrue(agentsText.Contains("ESTÁ TERMINANTEMENTE PROHIBIDO TOCAR, REHACER, RETOCAR O SOBREESCRIBIR ESTOS ASSETS"),
                "Debe existir la prohibición taxativa de sobreescritura de comida.");
        }
    }
}
#endif
