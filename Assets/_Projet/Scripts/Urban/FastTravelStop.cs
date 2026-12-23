using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Economy;
using VillaDelChef.Interaction;
using VillaDelChef.Managers;
using VillaDelChef.NPC;
using VillaDelChef.Save;
using VillaDelChef.UI;

namespace VillaDelChef.URBAN
{
    /// <summary>
    /// Paradero de micro / colectivo urbano en <c>05_Vicuna.unity</c> (R2B).
    /// Permite viaje rápido entre Plaza Gabriela Mistral, Terminal de Buses, Hospital San Juan de Dios,
    /// Mirador Cerro de La Virgen y la entrada del Restaurante.
    /// Desbloqueado al completar el tutorial y con tarifa en CLP según <see cref="ChileEconomyPrices"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FastTravelStop : MonoBehaviour, IInteractable
    {
        public const string TutorialLockedMessage = "Termina el tutorial para usar los paraderos de Vicuña";

        [Header("Identidad del Paradero")]
        public string stopId = string.Empty;
        public string displayName = "Paradero Vicuña";
        public string sectorDescription = string.Empty;

        [Tooltip("True para el paradero del Mirador Cerro de La Virgen (tarifa periférica CLP).")]
        public bool isMiradorStop;

        [Header("Punto de Llegada Caminable")]
        [Tooltip("Desplazamiento relativo sobre la vereda caminable libre de colisionadores.")]
        public Vector2 arrivalOffset = new Vector2(0f, -1.5f);

        [Header("Red de Paraderos Enlazados")]
        [SerializeField]
        private List<FastTravelStop> linkedStops = new List<FastTravelStop>();

        /// <summary>
        /// Emitido tras completar un viaje rápido: (origen, destino, tarifaCobradaClp).
        /// </summary>
        public static event Action<FastTravelStop, FastTravelStop, int> OnFastTravelCompleted;

        /// <summary>
        /// Emitido al interactuar con un paradero desbloqueado para que la UI muestre destinos disponibles.
        /// </summary>
        public static event Action<FastTravelStop> OnFastTravelMenuRequested;

        public IReadOnlyList<FastTravelStop> LinkedStops => linkedStops;

        public Vector3 ArrivalPosition => transform.position + new Vector3(arrivalOffset.x, arrivalOffset.y, 0f);

        public string InteractionPrompt
        {
            get
            {
                if (!IsUnlockedByTutorial())
                    return TutorialLockedMessage;

                int baseFare = ChileEconomyPrices.GetFastTravelFareClp(isMiradorStop);
                return displayName + "\nMicro / Colectivo (" + ChileanCurrency.Format(baseFare) + " CLP)\n[Tocar]";
            }
        }

        public bool CanInteract => linkedStops != null && linkedStops.Count > 0;

        /// <summary>
        /// Evalúa si el viaje rápido está desbloqueado tras completar el tutorial.
        /// </summary>
        public static bool IsUnlockedByTutorial()
        {
            return RestaurantExitDoorTrigger.IsExitAllowedByTutorial();
        }

        /// <summary>
        /// Calcula la tarifa en CLP desde este paradero hacia <paramref name="destination"/>
        /// usando <see cref="ChileEconomyPrices"/>.
        /// </summary>
        public int GetFareTo(FastTravelStop destination)
        {
            bool involvesMirador = isMiradorStop || (destination != null && destination.isMiradorStop);
            return ChileEconomyPrices.GetFastTravelFareClp(involvesMirador);
        }

        /// <summary>
        /// Enlaza este paradero con todos los demás paraderos válidos de la red.
        /// </summary>
        public void SetLinkedStops(IEnumerable<FastTravelStop> stops)
        {
            if (linkedStops == null)
                linkedStops = new List<FastTravelStop>();
            linkedStops.Clear();

            if (stops == null)
                return;

            foreach (FastTravelStop stop in stops)
            {
                if (stop == null || stop == this)
                    continue;
                if (!linkedStops.Contains(stop))
                    linkedStops.Add(stop);
            }
        }

        public bool IsLinkedTo(string targetStopId)
        {
            if (string.IsNullOrEmpty(targetStopId) || linkedStops == null)
                return false;

            for (int i = 0; i < linkedStops.Count; i++)
            {
                if (linkedStops[i] != null &&
                    string.Equals(linkedStops[i].stopId, targetStopId, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        public void Interact()
        {
            if (!IsUnlockedByTutorial())
            {
                ShowFeedback(TutorialLockedMessage, new Color(1f, 0.85f, 0.35f));
                if (AudioManager.Instance is var audioManagerRef && audioManagerRef != null) audioManagerRef.PlayButtonClick();
                return;
            }

            if (OnFastTravelMenuRequested != null)
            {
                SafeInvokeMenuRequested(this);
                return;
            }

            // Respaldo autónomo si ninguna UI está suscrita: viajar al primer paradero enlazado
            if (linkedStops != null && linkedStops.Count > 0 && linkedStops[0] != null)
            {
                TryTravelTo(linkedStops[0], null, out string reason);
                if (!string.IsNullOrEmpty(reason))
                    ShowFeedback(reason, new Color(1f, 0.55f, 0.4f));
            }
        }

        /// <summary>
        /// Ejecuta el viaje rápido hacia <paramref name="destination"/> cobrando la tarifa CLP
        /// y reposicionando al jugador sobre la vereda caminable del paradero destino.
        /// </summary>
        public bool TryTravelTo(
            FastTravelStop destination,
            Transform playerTransform,
            out string failureReason,
            EconomyManager economyOverride = null,
            bool? tutorialUnlockedOverride = null)
        {
            failureReason = string.Empty;

            if (destination == null || destination == this)
            {
                failureReason = "Destino de paradero inválido.";
                return false;
            }

            bool unlocked = tutorialUnlockedOverride.HasValue
                ? tutorialUnlockedOverride.Value
                : IsUnlockedByTutorial();
            if (!unlocked)
            {
                failureReason = TutorialLockedMessage;
                ShowFeedback(failureReason, new Color(1f, 0.85f, 0.35f));
                return false;
            }

            int fare = GetFareTo(destination);
            EconomyManager economy = economyOverride != null ? economyOverride : EconomyManager.Instance;
            if (economy != null && !economy.SpendCoins(fare))
            {
                failureReason = "Necesitas " + ChileanCurrency.Format(fare) + " CLP para viajar en micro.";
                ShowFeedback(failureReason, new Color(1f, 0.55f, 0.4f));
                return false;
            }

            Transform targetPlayer = playerTransform;
            if (targetPlayer == null)
            {
                GameObject playerGo = GameObject.FindWithTag("Player");
                if (playerGo != null)
                    targetPlayer = playerGo.transform;
            }

            Vector3 arrival = destination.ArrivalPosition;
            if (targetPlayer != null)
            {
                targetPlayer.position = new Vector3(arrival.x, arrival.y, targetPlayer.position.z);
            }

            // Actualizar culling por chunks en la zona destino inmediatamente
            VicunaChunkCuller culler = UnityEngine.Object.FindAnyObjectByType<VicunaChunkCuller>();
            if (culler != null)
                culler.UpdateCulling(new Vector2(arrival.x, arrival.y));

            if (SaveManager.ExistingInstance != null && SaveManager.ExistingInstance.CurrentSave != null)
            {
                SaveData save = SaveManager.ExistingInstance.CurrentSave;
                save.hasExteriorPosition = true;
                save.exteriorPosX = arrival.x;
                save.exteriorPosY = arrival.y;
                save.exteriorPosZ = 0f;
            }

            if (AudioManager.Instance is var audioManagerRef && audioManagerRef != null) audioManagerRef.PlayCoin();
            ShowFeedback("Llegaste a " + destination.displayName + " (-" + ChileanCurrency.Format(fare) + " CLP)", new Color(0.55f, 0.95f, 0.65f));
            SafeInvokeCompleted(this, destination, fare);
            return true;
        }

        private void ShowFeedback(string message, Color color)
        {
            if (FloatingTextManager.Instance != null)
                FloatingTextManager.Instance.Show(message, transform.position + Vector3.up * 1.4f, color);
        }

        private static void SafeInvokeCompleted(FastTravelStop origin, FastTravelStop destination, int fare)
        {
            Action<FastTravelStop, FastTravelStop, int> handlers = OnFastTravelCompleted;
            if (handlers == null)
                return;

            Delegate[] list = handlers.GetInvocationList();
            for (int i = 0; i < list.Length; i++)
            {
                try
                {
                    if (list[i].Target is UnityEngine.Object uo && uo == null)
                        continue;
                    ((Action<FastTravelStop, FastTravelStop, int>)list[i])(origin, destination, fare);
                }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                }
            }
        }

        private static void SafeInvokeMenuRequested(FastTravelStop origin)
        {
            Action<FastTravelStop> handlers = OnFastTravelMenuRequested;
            if (handlers == null)
                return;

            Delegate[] list = handlers.GetInvocationList();
            for (int i = 0; i < list.Length; i++)
            {
                try
                {
                    if (list[i].Target is UnityEngine.Object uo && uo == null)
                        continue;
                    ((Action<FastTravelStop>)list[i])(origin);
                }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                }
            }
        }
    }
}
