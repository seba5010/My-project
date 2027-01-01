#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Characters;
using VillaDelChef.Cooking;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;
using VillaDelChef.UI.Multiplayer;

namespace VillaDelChef.EditorTools
{
    /// <summary>Encargo 298: memoria en el celular.</summary>
    public class MemoriaEditModeTests
    {
        [SetUp]
        public void Preparar()
        {
            CharacterCatalog.ResetCacheForTests();
            KitchenEquipment.VaciarCache();
        }

        [TearDown]
        public void Limpiar() => Core.LiberadorMemoria.VaciarCaches();

        [Test]
        public void ElegirIds_NoCargaHojas_YSoloCargaAlQueSale()
        {
            var ids = CharacterCatalog.GetIds(CharacterFilter.Customer);
            Assert.Greater(ids.Count, 1);
            Assert.AreEqual(0, CharacterCatalog.CachedCount);

            var elegido = CharacterCatalog.TomarAlAzar(new List<string>(ids), ch => true);
            Assert.IsNotNull(elegido);
            Assert.AreEqual(1, CharacterCatalog.CachedCount);
        }

        [Test]
        public void TomarAlAzar_SueltaLosQueNoSirven()
        {
            var ids = new List<string> { "alex", "conny" };
            var elegido = CharacterCatalog.TomarAlAzar(ids, ch => ch.characterID == "conny");
            Assert.AreEqual("conny", elegido.characterID);
            Assert.AreEqual(1, CharacterCatalog.CachedCount);

            Assert.IsNull(CharacterCatalog.TomarAlAzar(ids, ch => false));
            Assert.AreEqual(0, ids.Count);
            Assert.AreEqual(0, CharacterCatalog.CachedCount);
        }

        [Test]
        public void Indice_CoincideConLosAssets()
        {
            foreach (var ch in Resources.LoadAll<CharacterSO>("Characters"))
            {
                Assert.IsTrue(CharacterCatalog.TryGetEntry(ch.characterID, out var entrada), ch.name);
                Assert.AreEqual(ch.name, entrada.id);
                Assert.AreEqual(ch.canAppearAsCustomer, entrada.selectableAsCustomer, ch.name);
                Assert.AreEqual(ch.selectableAsHelper, entrada.selectableAsHelper, ch.name);
                if (ch.isMerchant) Assert.IsFalse(entrada.selectableAsCustomer, ch.name);
            }
        }

        [Test]
        public void Retratos_CoincidenConLosPersonajes()
        {
            var retratos = Resources.Load<RetratosPersonajesSO>(RetratosPersonajesSO.Ruta);
            Assert.IsNotNull(retratos);
            foreach (var id in CharacterCatalog.GetIds(CharacterFilter.Helper))
            {
                var ch = CharacterCatalog.Load(id);
                var entrada = retratos.Buscar(id);
                Assert.IsNotNull(entrada, id);
                Assert.AreEqual(ch.displayName, entrada.nombre, id);
                Assert.AreSame(ch.normalPreview != null ? ch.normalPreview : ch.portrait, entrada.retrato, id);
                Assert.AreEqual(ch.HasCompleteOutfit(CharacterOutfit.ChefWhite) || ch.HasCompleteOutfit(CharacterOutfit.ChefBlack),
                    entrada.puedeAyudar, id);
            }
        }

        [Test]
        public void Fichas_SonLosMismosAyudantes_SinCargarHojas_YElElegidoSiCarga()
        {
            var fichas = HelperIntroDialogUI.FichasDeAyudantes();
            Assert.AreEqual(0, CharacterCatalog.CachedCount);
            Assert.Greater(fichas.Count, 1);
            foreach (var ficha in fichas)
            {
                Assert.IsNull(ficha.normalAnimator, ficha.characterID);
                Assert.IsNotNull(ficha.normalPreview, ficha.characterID);
            }

            var completo = HelperIntroDialogUI.FichaCompleta(fichas[0]);
            Assert.AreNotSame(fichas[0], completo);
            Assert.IsNotNull(completo.normalAnimator);
            Assert.AreEqual(1, CharacterCatalog.CachedCount);

            var esperados = HelperIntroDialogUI.GetEligibleHelperFriends().ConvertAll(c => c.characterID);
            CollectionAssert.AreEqual(esperados, fichas.ConvertAll(c => c.characterID));
        }

        [Test]
        public void CachesVaciasTrasElCambio()
        {
            CharacterCatalog.Load("alex");
            VillaDelChef.Narrative.V8.V8IdentityResolver.GetCharacter("alex");
            HojaPelea.Cargar("camilo", CharacterOutfit.ChefBlack);
            Assert.Greater(Cuantos(typeof(HojaPelea), "Cargadas"), 0);

            Core.LiberadorMemoria.VaciarCaches();

            Assert.AreEqual(0, CharacterCatalog.CachedCount);
            Assert.AreEqual(0, Cuantos(typeof(HojaPelea), "Cargadas"));
            Assert.AreEqual(0, Cuantos(typeof(VillaDelChef.Narrative.V8.V8IdentityResolver), "CharacterCache"));
            Assert.AreEqual(0, Cuantos(typeof(CookStationUI), "characterCache"));
            Assert.AreEqual(0, Cuantos(typeof(VillaDelChef.URBAN.VehiculoCiudad), "_spriteCache"));
            Assert.AreEqual(0, Cuantos(typeof(VillaDelChef.URBAN.Interiores.InteriorPersonal), "CacheCuadros"));
        }

        private static int Cuantos(Type tipo, string campo)
        {
            var info = tipo.GetField(campo, BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(info, tipo.Name + "." + campo);
            return ((ICollection)info.GetValue(null)).Count;
        }

        [Test]
        public void Utensilios_SeCarganDeAUno_YElEquipoInicialEstaCompleto()
        {
            Assert.IsNotNull(KitchenEquipment.Find("ladle"));
            var todos = typeof(KitchenEquipment).GetField("tools", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNull(todos.GetValue(null), "Pedir un utensilio no debe cargar los 15.");

            var completos = new List<string>();
            foreach (var tool in Resources.LoadAll<KitchenToolSO>("KitchenTools"))
            {
                Assert.AreEqual(tool.name, tool.toolID);
                if (tool.Complete) completos.Add(tool.toolID);
            }
            CollectionAssert.AreEquivalent(completos, KitchenEquipment.EquipoInicial);
        }

        [TestCase("Atlas_Characters")]
        [TestCase("Atlas_Furniture")]
        public void Atlas_Vacio(string nombre)
        {
            string texto = File.ReadAllText($"Assets/_Projet/Art/Atlases/{nombre}.spriteatlasv2");
            StringAssert.Contains("packables: []", texto);
        }

        [TestCase("Resources/Characters/Pelea")]
        [TestCase("Resources/Interiores")]
        [TestCase("Art/Characters")]
        [TestCase("Generated/CharacterSprites")]
        [TestCase("Resources/Exterior")]
        public void Texturas_SinCopiaLegible_YSinOtrosCambios(string carpeta)
        {
            foreach (var meta in Directory.GetFiles("Assets/_Projet/" + carpeta, "*.meta", SearchOption.AllDirectories))
            {
                string texto = File.ReadAllText(meta);
                if (!texto.Contains("TextureImporter:")) continue;
                StringAssert.Contains("isReadable: 0", texto, meta);
                Assert.IsTrue(Regex.IsMatch(texto, @"filterMode: 0\b"), meta + " debe seguir en Point");
            }
        }

        [Test]
        public void MusicaVs_EnStreaming()
        {
            foreach (var meta in Directory.GetFiles("Assets/_Projet/Resources/Music/VS", "*.meta"))
            {
                string texto = File.ReadAllText(meta);
                if (texto.Contains("AudioImporter:")) StringAssert.Contains("loadType: 2", texto, meta);
            }
        }
    }
}
#endif
