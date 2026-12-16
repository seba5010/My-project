#if UNITY_EDITOR
using System;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using VillaDelChef.Characters;
using VillaDelChef.Customers;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_D19_PERSONALITIES")]
    public sealed class PersonalityDatabaseEditModeTests
    {
        private const string FictionalExampleJson = @"{
  ""id"": ""ejemplo_personaje_ficticio"",
  ""estilo"": ""EJEMPLO: personaje inventado, cordial y breve."",
  ""muletillas"": [""EJEMPLO: ya veo"", ""EJEMPLO: suena bien""],
  ""saludo"": [""EJEMPLO: Hola uno."", ""EJEMPLO: Hola dos."", ""EJEMPLO: Hola tres.""],
  ""pedido"": [""EJEMPLO: Quiero probar {recipeName}, por favor.""],
  ""comida_rica"": [""EJEMPLO: Quedó delicioso.""],
  ""comida_mala"": [""EJEMPLO: No quedó como esperaba.""],
  ""espera_larga"": [""EJEMPLO: ¿Cuánto falta para el pedido?""],
  ""enojo"": [""EJEMPLO: Demoró demasiado, me retiro.""],
  ""despedida"": [""EJEMPLO: Hasta pronto.""],
  ""propina"": [""EJEMPLO: Dejo una propina.""],
  ""como_ayudante"": [""EJEMPLO: Chef, revisemos los insumos.""],
  ""telefono_chat"": [""EJEMPLO: Hola chef desde el chat ficticio."", ""EJEMPLO: Segundo saludo ficticio.""],
  ""musica_gusta"": [""EJEMPLO: Esta música me alegra la visita.""],
  ""musica_no_gusta"": [""EJEMPLO: Preferiría otro género.""],
  ""gustos_comida"": [""receta_ficticia_ejemplo""],
  ""generos_musica"": [""genero_ficticio_ejemplo""]
}";

        [TearDown]
        public void TearDown()
        {
            PersonalityDatabase.Reload(Array.Empty<TextAsset>());
        }

        [Test]
        public void T1_LoadsExampleJsonFromTextAssetAndResolvesAllContexts()
        {
            TextAsset asset = new TextAsset(FictionalExampleJson) { name = "ejemplo_personaje_ficticio" };
            PersonalityDatabase.Reload(new[] { asset });

            Assert.IsTrue(PersonalityDatabase.TryGetProfile("EJEMPLO_PERSONAJE_FICTICIO", out PersonalityProfile profile));
            Assert.IsNotNull(profile);
            Assert.AreEqual("EJEMPLO: personaje inventado, cordial y breve.", profile.estilo);
            Assert.AreEqual(2, profile.muletillas.Length);
            Assert.AreEqual(1, profile.gustos_comida.Length);
            Assert.AreEqual("receta_ficticia_ejemplo", profile.gustos_comida[0]);
            Assert.AreEqual(1, profile.generos_musica.Length);
            Assert.AreEqual("genero_ficticio_ejemplo", profile.generos_musica[0]);

            Assert.AreEqual("EJEMPLO: Quiero probar {recipeName}, por favor.",
                PersonalityDatabase.GetLine("ejemplo_personaje_ficticio", PersonalityDatabase.Pedido, "fallback"));
            Assert.AreEqual("EJEMPLO: Quedó delicioso.",
                PersonalityDatabase.GetLine("ejemplo_personaje_ficticio", PersonalityDatabase.ComidaRica, "fallback"));
            Assert.AreEqual("EJEMPLO: No quedó como esperaba.",
                PersonalityDatabase.GetLine("ejemplo_personaje_ficticio", PersonalityDatabase.ComidaMala, "fallback"));
            Assert.AreEqual("EJEMPLO: ¿Cuánto falta para el pedido?",
                PersonalityDatabase.GetLine("ejemplo_personaje_ficticio", PersonalityDatabase.EsperaLarga, "fallback"));
            Assert.AreEqual("EJEMPLO: Demoró demasiado, me retiro.",
                PersonalityDatabase.GetLine("ejemplo_personaje_ficticio", PersonalityDatabase.Enojo, "fallback"));
            Assert.AreEqual("EJEMPLO: Hasta pronto.",
                PersonalityDatabase.GetLine("ejemplo_personaje_ficticio", PersonalityDatabase.Despedida, "fallback"));
            Assert.AreEqual("EJEMPLO: Dejo una propina.",
                PersonalityDatabase.GetLine("ejemplo_personaje_ficticio", PersonalityDatabase.Propina, "fallback"));
            Assert.AreEqual("EJEMPLO: Chef, revisemos los insumos.",
                PersonalityDatabase.GetLine("ejemplo_personaje_ficticio", PersonalityDatabase.ComoAyudante, "fallback"));
            Assert.AreEqual("EJEMPLO: Esta música me alegra la visita.",
                PersonalityDatabase.GetLine("ejemplo_personaje_ficticio", PersonalityDatabase.MusicaGusta, "fallback"));
            Assert.AreEqual("EJEMPLO: Preferiría otro género.",
                PersonalityDatabase.GetLine("ejemplo_personaje_ficticio", PersonalityDatabase.MusicaNoGusta, "fallback"));
        }

        [Test]
        public void T2_FallbackWhenDatasetOrContextIsMissing()
        {
            PersonalityDatabase.Reload(Array.Empty<TextAsset>());

            Assert.AreEqual("Frase genérica actual",
                PersonalityDatabase.GetLine("personaje_inexistente", PersonalityDatabase.Saludo, "Frase genérica actual"));
            Assert.AreEqual("Frase genérica actual",
                PersonalityDatabase.GetLine(null, PersonalityDatabase.Saludo, "Frase genérica actual"));
            Assert.AreEqual("Frase genérica actual",
                PersonalityDatabase.GetLine("ejemplo_personaje_ficticio", string.Empty, "Frase genérica actual"));

            TextAsset partialAsset = new TextAsset(@"{ ""id"": ""ejemplo_parcial"", ""saludo"": [""EJEMPLO: Solo saludo.""] }")
            {
                name = "ejemplo_parcial"
            };
            PersonalityDatabase.Reload(new[] { partialAsset });

            Assert.AreEqual("EJEMPLO: Solo saludo.",
                PersonalityDatabase.GetLine("ejemplo_parcial", PersonalityDatabase.Saludo, "fallback"));
            Assert.AreEqual("Fallback enojo",
                PersonalityDatabase.GetLine("ejemplo_parcial", PersonalityDatabase.Enojo, "Fallback enojo"));
            Assert.AreEqual("Fallback desconocido",
                PersonalityDatabase.GetLine("ejemplo_parcial", "contexto_inexistente", "Fallback desconocido"));
        }

        [Test]
        public void T3_NeverRepeatsLastLineWhenMultipleOptionsExist()
        {
            TextAsset asset = new TextAsset(FictionalExampleJson) { name = "ejemplo_personaje_ficticio" };
            PersonalityDatabase.Reload(new[] { asset });

            string previous = PersonalityDatabase.GetLine("ejemplo_personaje_ficticio", PersonalityDatabase.Saludo, "fallback");
            Assert.IsFalse(string.IsNullOrEmpty(previous));

            for (int i = 0; i < 30; i++)
            {
                string current = PersonalityDatabase.GetLine("ejemplo_personaje_ficticio", PersonalityDatabase.Saludo, "fallback");
                Assert.AreNotEqual(previous, current, $"Se repitió la última frase en la iteración {i}.");
                previous = current;
            }
        }

        [Test]
        public void T4_InvalidJsonLogsWarningAndDoesNotBreakValidProfiles()
        {
            TextAsset brokenJson = new TextAsset("{ \"id\": \"roto\", ") { name = "roto_sintaxis" };
            TextAsset missingId = new TextAsset("{ \"saludo\": [\"EJEMPLO: Sin id\"] }") { name = "sin_id" };
            TextAsset validJson = new TextAsset(FictionalExampleJson) { name = "valido" };
            TextAsset duplicateId = new TextAsset("{ \"id\": \"ejemplo_personaje_ficticio\", \"despedida\": [\"EJEMPLO: Duplicado\"] }")
            {
                name = "duplicado"
            };

            LogAssert.Expect(LogType.Warning, new Regex(@"\[PersonalityDatabase\].*nulo"));
            LogAssert.Expect(LogType.Warning, new Regex(@"\[PersonalityDatabase\].*JSON inválido.*roto_sintaxis"));
            LogAssert.Expect(LogType.Warning, new Regex(@"\[PersonalityDatabase\].*sin id válido.*sin_id"));
            LogAssert.Expect(LogType.Warning, new Regex(@"\[PersonalityDatabase\].*Id duplicado.*duplicado"));

            Assert.DoesNotThrow(() =>
                PersonalityDatabase.Reload(new TextAsset[] { null, brokenJson, missingId, validJson, duplicateId }));

            Assert.AreEqual("EJEMPLO: Hasta pronto.",
                PersonalityDatabase.GetLine("ejemplo_personaje_ficticio", PersonalityDatabase.Despedida, "fallback"));
        }

        [Test]
        public void T5_CustomerPresenterUsesPersonalityFallbackAndPreservesStoryPriority()
        {
            TextAsset asset = new TextAsset(FictionalExampleJson) { name = "ejemplo_personaje_ficticio" };
            PersonalityDatabase.Reload(new[] { asset });

            CustomerDialogueSO catalog = ScriptableObject.CreateInstance<CustomerDialogueSO>();
            try
            {
                catalog.entries.Add(new CustomerDialogueEntry
                {
                    dialogueEvent = CustomerDialogueEvent.Order,
                    archetype = CustomerArchetype.Normal,
                    text = "Catálogo genérico: {recipeName}.",
                    isGeneral = false
                });

                var presenter = new CustomerOrderDialoguePresenter(catalog);

                bool shownWithDataset = presenter.TryPresent(
                    "ord_d19_1", CustomerDialogueEvent.Order, CustomerArchetype.Normal,
                    "Empanada", "rec_empanada", null, null, 1f, 0,
                    "ejemplo_personaje_ficticio", out string datasetText);
                Assert.IsTrue(shownWithDataset);
                Assert.AreEqual("EJEMPLO: Quiero probar Empanada, por favor.", datasetText);

                bool shownWithoutDataset = presenter.TryPresent(
                    "ord_d19_2", CustomerDialogueEvent.Order, CustomerArchetype.Normal,
                    "Empanada", "rec_empanada", null, null, 2f, 0,
                    "personaje_sin_dataset", out string fallbackText);
                Assert.IsTrue(shownWithoutDataset);
                Assert.AreEqual("Catálogo genérico: Empanada.", fallbackText);

                bool shownStory = presenter.TryPresent(
                    "ord_d19_3", CustomerDialogueEvent.Order, CustomerArchetype.Normal,
                    "Empanada", "rec_empanada", "story_1", "Historia autoral: {recipeName}.", 3f, 0,
                    "ejemplo_personaje_ficticio", out string storyText);
                Assert.IsTrue(shownStory);
                Assert.AreEqual("Historia autoral: Empanada.", storyText);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(catalog);
            }
        }

        [Test]
        public void T6_PhoneChatGreetingConsultsPersonalityDatabaseWithFallback()
        {
            TextAsset asset = new TextAsset(FictionalExampleJson) { name = "ejemplo_personaje_ficticio" };
            PersonalityDatabase.Reload(new[] { asset });

            string greeting = PhoneUIController.ResolveContactDefaultGreeting("ejemplo_personaje_ficticio", "Saludo genérico");
            Assert.IsTrue(
                greeting == "EJEMPLO: Hola chef desde el chat ficticio." ||
                greeting == "EJEMPLO: Segundo saludo ficticio.",
                "Se esperaba una frase de telefono_chat del dataset ficticio.");

            string fallback = PhoneUIController.ResolveContactDefaultGreeting("contacto_sin_dataset", "Saludo genérico");
            Assert.AreEqual("Saludo genérico", fallback);
        }
    }
}
#endif
