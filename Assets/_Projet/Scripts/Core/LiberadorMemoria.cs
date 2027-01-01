using UnityEngine;
using UnityEngine.SceneManagement;

namespace VillaDelChef.Core
{
    /// <summary>
    /// Al cambiar de escena (también al salir de un local) y al cerrar el VS suelta las cachés de dibujos
    /// y descarga una sola vez lo que ya nadie usa. Lo que sigue en pantalla tiene su referencia y no se toca.
    /// </summary>
    public sealed class LiberadorMemoria : MonoBehaviour
    {
        private static LiberadorMemoria _instancia;
        private int _desdeCuadro;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Enganchar()
        {
            SceneManager.sceneLoaded -= AlCargarEscena;
            SceneManager.sceneLoaded += AlCargarEscena;
        }

        private static void AlCargarEscena(Scene escena, LoadSceneMode modo)
        {
            // Las secciones de la ciudad entran en modo aditivo: ahí no se descarga nada.
            if (modo == LoadSceneMode.Single) Programar();
        }

        /// <summary>Pide la limpieza para el cuadro siguiente; varios pedidos juntos cuentan como uno.</summary>
        public static void Programar()
        {
            if (!Application.isPlaying) return;
            if (_instancia == null)
            {
                var go = new GameObject("LiberadorMemoria");
                DontDestroyOnLoad(go);
                _instancia = go.AddComponent<LiberadorMemoria>();
            }
            _instancia._desdeCuadro = Time.frameCount + 1; // para entonces ya se destruyó lo que se cerró
            _instancia.enabled = true;
        }

        private void LateUpdate()
        {
            if (Time.frameCount < _desdeCuadro) return;
            enabled = false;
            VaciarCaches();
            Resources.UnloadUnusedAssets();
        }

        public static void VaciarCaches()
        {
            Characters.CharacterCatalog.VaciarCache();
            Characters.DialogueManager.VaciarCache();
            Narrative.V8.V8IdentityResolver.VaciarCache();
            UI.CookStationUI.VaciarCache();
            UI.HelperIntroDialogUI.VaciarFichas();
            UI.Multiplayer.HojaPelea.VaciarCache();
            UI.Multiplayer.MusicaVs.VaciarCache();
            UI.Multiplayer.VsPiezas.VaciarCache();
            URBAN.VehiculoCiudad.VaciarCacheSprites();
            URBAN.Interiores.InteriorPersonal.VaciarCache();
            Cooking.KitchenEquipment.VaciarCache();
        }
    }
}
