using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Interaction;
using VillaDelChef.Managers;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.Preservation
{
    public class WashStation : GridObject, IInteractable
    {
        public string InteractionPrompt => "Lavar Verduras";
        public bool CanInteract => true;

        [Header("Station Details")]
        public StationSO stationData;
        public SpriteRenderer stationRenderer;
        public ParticleSystem waterSplashFX;

        public void Interact()
        {
            OnInteract();
        }

        public void OnInteract()
        {
            if (PreservationUI.Instance != null)
            {
                PreservationUI.Instance.OpenTab(PreservationTab.Lavado);
            }
            else
            {
                Debug.Log("[WashStation] Abriendo estación de lavado...");
            }
        }

        public void PlayWashEffect()
        {
            if (waterSplashFX != null)
            {
                waterSplashFX.Play();
            }
        }
    }
}
