#if UNITY_EDITOR
using System;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using VillaDelChef.Phone;

namespace VillaDelChef.Tests
{
    public class RadioElquiPlaylistImportTests
    {
        [MenuItem("Tools/Villa del Chef/Test/Run Radio Elqui Import Tests", false, 30)]
        public static void RunFromMenu()
        {
            var suite = new RadioElquiPlaylistImportTests();
            try
            {
                suite.CsvExport_TituloYArtista_ConComasYComillas();
                suite.CsvExport_Semicolon_OConTildes();
                suite.TxtDosOrdenesYDuplicados();
                suite.NoCoincidirArtistaDistintoNiRemix();
                suite.ArchivoMuyGrandeNoSeProcesa();
                suite.ArchivoMalformado_NoInventaMetadatos();
                Debug.Log("<color=green>[RADIO_ELQUI_TESTS_PASS] Todos los 6 tests de importación de Radio Elqui pasaron exitosamente.</color>");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[RADIO_ELQUI_TESTS_FAIL] Falló test de Radio Elqui: {ex}");
                throw;
            }
        }

        [Test]
        public void CsvExport_TituloYArtista_ConComasYComillas()
        {
            var csv = "Track Name,Artist Name,Album\n\"Canción, especial\",\"Grupo \"\"Elqui\"\"\",Disco\n";
            var report = PlaylistImportParser.Parse(csv);
            Assert.AreEqual(1, report.songs.Count);
            Assert.AreEqual("Canción, especial", report.songs[0].title);
            Assert.AreEqual("Grupo \"Elqui\"", report.songs[0].artist);
        }

        [Test]
        public void CsvExport_Semicolon_OConTildes()
        {
            var report = PlaylistImportParser.Parse("Título;Artista;Álbum\r\nCueca del Valle;Los Trovadores;Rural");
            Assert.AreEqual(1, report.songs.Count);
            Assert.AreEqual("Cueca del Valle", report.songs[0].title);
        }

        [Test]
        public void TxtDosOrdenesYDuplicados()
        {
            var a = PlaylistImportParser.Parse("Banda - Tema\nBanda - Tema", true);
            var b = PlaylistImportParser.Parse("Tema - Banda", false);
            Assert.AreEqual(2, a.songs.Count, "Importación conserva duplicados por orden");
            Assert.AreEqual("Tema", a.songs[0].title);
            Assert.AreEqual("Tema", b.songs[0].title);
            Assert.AreEqual("Banda", b.songs[0].artist);
        }

        [Test]
        public void NoCoincidirArtistaDistintoNiRemix()
        {
            Assert.IsFalse(PlaylistImportParser.ExactMatch("Tema", "Grupo Uno", "Tema", "Grupo Dos"));
            Assert.IsFalse(PlaylistImportParser.ExactMatch("Tema", "Grupo", "Tema Remix", "Grupo"));
            Assert.IsTrue(PlaylistImportParser.ExactMatch("Canción", "El Grupo", "CANCION", "El-Grupo"));
        }

        [Test]
        public void ArchivoMuyGrandeNoSeProcesa()
        {
            var report = PlaylistImportParser.Parse(new string('x', 262145));
            Assert.AreEqual(0, report.songs.Count);
            StringAssert.Contains("grande", report.warning);
        }

        [Test]
        public void ArchivoMalformado_NoInventaMetadatos()
        {
            var report = PlaylistImportParser.Parse("https://open.spotify.com/playlist/algo\nSolo un título");
            Assert.AreEqual(0, report.songs.Count);
        }
    }
}
#endif
