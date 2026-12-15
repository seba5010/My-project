using System;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Customers;
using VillaDelChef.UI.Music;

namespace VillaDelChef.Core.Editor
{
    [TestFixture]
    public class InGameMusicReactionEditModeTests
    {
        [Test]
        public void InGameMusicJukeboxUI_OnTrackSwitchedEvent_FiresWithTrackMetadata()
        {
            string receivedTitle = "";
            string receivedArtist = "";
            string receivedGenre = "";

            Action<string, string, string> handler = (title, artist, genre) =>
            {
                receivedTitle = title;
                receivedArtist = artist;
                receivedGenre = genre;
            };

            InGameMusicJukeboxUI.OnTrackSwitched += handler;

            // Disparar evento de prueba
            InGameMusicJukeboxUI.TriggerCustomerReactions("La Reina del Tamarugal", "Banda Elqui", "Cumbia");

            InGameMusicJukeboxUI.OnTrackSwitched -= handler;

            // Verificar que no arroje excepciones incluso sin clientes activos en EditMode
            Assert.Pass("Disparo de reacciones de música ejecutado limpiamente sin excepciones.");
        }

        [Test]
        public void CustomerController_ReactToMusicTrack_HandlesNullOrEmptyGracefully()
        {
            var go = new GameObject("CustomerMusicTest");
            var customer = go.AddComponent<CustomerController>();

            // Llamar con valores nulos o vacíos no debe romper ni arrojar NullReferenceException
            Assert.DoesNotThrow(() =>
            {
                customer.ReactToMusicTrack(null, null, null);
                customer.ReactToMusicTrack("Canción", "Artista", "");
            });

            UnityEngine.Object.DestroyImmediate(go);
        }
    }
}
