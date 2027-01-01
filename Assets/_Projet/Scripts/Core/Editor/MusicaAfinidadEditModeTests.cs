using System.Collections.Generic;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Economy;
using VillaDelChef.Phone.MusicProviders;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Core.Editor
{
    public class MusicaAfinidadEditModeTests
    {
        [Test]
        public void AlternatingSources_ReactOncePerSongOrFavoriteGenrePerVisit()
        {
            var visit = new MusicVisitReactions();
            string[] favorites = { "rock", "pop", "urbano" };
            Assert.IsTrue(visit.TryReact("Uno", "Duo", "Rock / Jazz", favorites));
            Assert.IsTrue(visit.TryReact("Dos", "Duo", "Pop", favorites));
            Assert.IsFalse(visit.TryReact(" UNO ", "duo", "Rap", favorites));
            Assert.IsFalse(visit.TryReact("Tres", "Duo", "Jazz / rock", favorites));
            Assert.IsFalse(visit.TryReact("Cuatro", "Duo", "Hip-Hop", favorites));
            visit.Clear();
            Assert.IsTrue(visit.TryReact("Uno", "Duo", "Rock", favorites));
        }

        [Test]
        public void MissingPath_UsesLocalFallback()
        {
            var track = LocalTrackMetadata.Parse(new byte[0], null);
            Assert.AreEqual("Archivo local", track.title);
            Assert.AreEqual("Desconocido", track.genre);
        }

        [TestCase(3, "(13)", "pop")]
        [TestCase(4, "17", "rock")]
        [TestCase(4, "Hip-Hop", "urbano")]
        [TestCase(3, "Sin clasificar", "Desconocido")]
        public void Id3(int version, string genre, string expected)
        {
            using var buffer = new MemoryStream();
            using var writer = new BinaryWriter(buffer);
            void Frame(string key, string value, byte marker, Encoding encoding)
            {
                byte[] content = encoding.GetBytes(value);
                writer.Write(Encoding.ASCII.GetBytes(key));
                writer.Write(new byte[] { 0, 0, 0, (byte)(content.Length + 1), 0, 0, marker });
                writer.Write(content);
            }
            writer.Write(Encoding.ASCII.GetBytes("ID3"));
            writer.Write(new byte[] { (byte)version, 0, 0, 0, 0, 0, 0 });
            Frame("TIT2", "\uFEFFCanción", 1, Encoding.Unicode);
            Frame("TPE1", "Dúo", 0, Encoding.GetEncoding(28591));
            Frame("TCON", genre, 3, Encoding.UTF8);
            byte[] bytes = buffer.ToArray();
            bytes[9] = (byte)(bytes.Length - 10);
            var track = LocalTrackMetadata.Parse(bytes, "Jazz/otro.mp3");
            Assert.AreEqual("Canción", track.title);
            Assert.AreEqual("Dúo", track.artist);
            Assert.AreEqual(expected, track.genre);
        }

        [Test]
        public void Vorbis()
        {
            using var buffer = new MemoryStream();
            using var writer = new BinaryWriter(buffer);
            writer.Write(Encoding.ASCII.GetBytes("OggS"));
            writer.Write(new byte[22]);
            writer.Write(new byte[] { 2, 7, 0 });
            writer.Write(Encoding.ASCII.GetBytes("\u0001vorbis\u0003vorbis"));
            writer.Write(0);
            writer.Write(3);
            foreach (string tag in new[] { "title=Río", "ARTIST=Sol", "Genre=Cueca" })
            {
                byte[] field = Encoding.UTF8.GetBytes(tag);
                writer.Write(field.Length);
                writer.Write(field);
            }
            byte[] bytes = buffer.ToArray();
            bytes[28] = (byte)(bytes.Length - 36);
            var track = LocalTrackMetadata.Parse(bytes, "a.ogg");
            Assert.AreEqual("Río", track.title);
            Assert.AreEqual("Sol", track.artist);
            Assert.AreEqual("folclore", track.genre);
        }

        [Test]
        public void Respaldo()
        {
            var track = LocalTrackMetadata.Parse(Encoding.ASCII.GetBytes("ID3"), "Rock/Sol - Mar.mp3");
            Assert.AreEqual("Sol", track.artist);
            Assert.AreEqual("Mar", track.title);
            Assert.AreEqual("rock", track.genre);
            Assert.AreEqual("jazz", LocalTrackMetadata.Parse(null, "Mar [Jazz].wav").genre);
            Assert.AreEqual("Desconocido", LocalTrackMetadata.Parse(null, "Rockefeller.wav").genre);
        }

        [TestCase("EDM", "electrónica")]
        [TestCase("Ballads", "baladas")]
        [TestCase("Classical", "clásica")]
        [TestCase("Hip_Hop", "urbano")]
        [TestCase("Reguetón", "reggaeton")]
        public void Sinonimos(string tag, string preference)
        {
            Assert.IsTrue(MusicTasteTipPolicy.IsGenreCompatible(tag, new[] { preference }));
            Assert.AreEqual(MusicTasteTipPolicy.NormalizeGenre(preference),
                MusicTasteTipPolicy.CanonicalGenres("remix," + tag));
        }

        [Test]
        public void EscuchaYBonos()
        {
            Assert.IsFalse(MusicTasteTipPolicy.IsGenreCompatible("xyz", new[] { "xyz" }));
            var prefs = new[] { "pop" };
            Assert.AreEqual(0f, MusicTasteTipPolicy.CountListeningSeconds(0, 9, true, false, "pop", prefs));
            Assert.AreEqual(0f, MusicTasteTipPolicy.CountListeningSeconds(0, 9, false, true, "pop", prefs));
            Assert.AreEqual(0f, MusicTasteTipPolicy.CountListeningSeconds(0, 9, true, true, "xyz", prefs));
            float heard = MusicTasteTipPolicy.CountListeningSeconds(0, 20, true, true, "Synthpop", prefs);
            Assert.AreEqual(8f, heard);
            Assert.AreEqual(0, MusicTasteTipPolicy.CalculateBonus(10000, 1, 7));
            Assert.AreEqual(0, MusicTasteTipPolicy.CalculateBonus(10000, 0.5f, heard));
            Assert.AreEqual(500, MusicTasteTipPolicy.CalculateBonus(10000, 1, heard));
            Assert.AreEqual(1500, MusicTasteTipPolicy.CalculateBonus(90000, 1, heard));
            Assert.AreEqual(95f, 100f * MusicTasteTipPolicy.PatienceDecayMultiplier, 0.001f);
        }

        [Test]
        public void AfinidadMusical_TablaNeutraPorConfirmar_NoAsumeGustos()
        {
            Assert.IsNull(VillaDelChef.Characters.AfinidadMusical.ObtenerPerfil("personaje_que_no_existe"));
            var perfil = VillaDelChef.Characters.AfinidadMusical.ObtenerPerfil("lily");
            Assert.IsNotNull(perfil);
            Assert.IsFalse(perfil.confirmadoPorPersona);
            Assert.AreEqual(0, perfil.generosQueLeGustan.Length);
            Assert.AreEqual(0, perfil.generosQueNoLeGustan.Length);
            Assert.IsFalse(VillaDelChef.Characters.AfinidadMusical.LeGustaGenero("lily", "pop"));
            Assert.IsFalse(VillaDelChef.Characters.AfinidadMusical.NoLeGustaGenero("lily", "rock"));
        }

        [Test]
        public void AfinidadMusical_LeeGustosDelDatoEditableDelPersonaje()
        {
            var personaje = ScriptableObject.CreateInstance<CharacterSO>();
            try
            {
                personaje.characterID = "alex";
                personaje.preferredMusicGenres = new List<string> { "pop" };
                var perfil = VillaDelChef.Characters.AfinidadMusical.ObtenerPerfilDesde(personaje);
                Assert.IsNotNull(perfil);
                Assert.IsTrue(MusicTasteTipPolicy.IsGenreCompatible("Pop", perfil.generosQueLeGustan));
                Assert.IsFalse(MusicTasteTipPolicy.IsGenreCompatible("Rock", perfil.generosQueLeGustan));
                personaje.preferredMusicGenres.Clear();
                Assert.IsNull(VillaDelChef.Characters.AfinidadMusical.ObtenerPerfilDesde(personaje),
                    "Sin gustos en el dato editable no se inventa ninguno.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(personaje);
            }
        }

        [Test]
        public void AfinidadMusical_BonusPacienciaMaximo_EsDiezPorciento()
        {
            Assert.AreEqual(0.10f, VillaDelChef.Characters.AfinidadMusical.BonusPacienciaMaximo, 0.001f);
            string comentario = VillaDelChef.Characters.AfinidadMusical.ComentarioPositivo("pop");
            Assert.IsFalse(string.IsNullOrWhiteSpace(comentario));
        }
    }
}
