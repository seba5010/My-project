using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Core;
using VillaDelChef.Interaction;
using VillaDelChef.Phone;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Building.Decorations
{
    /// <summary>
    /// Adaptador NO invasivo que reutiliza IInteractable, GameEvents,
    /// WorldClockManager (via OnClockTick) y Radio Elqui (UnifiedMusicHub).
    /// No mueve el GridObject ni toca guardados, economía o controles.
    /// Asegurar TuliluffyPersonalityAnimator en el hijo Visual antes de instalar.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(GridObject))]
    public sealed class TuliluffyActionBridge : MonoBehaviour, IInteractable
    {
        [Header("Reacciones a eventos globales")]
        [SerializeField, Min(1f)] private float globalReactionCooldown = 20f;
        [SerializeField, Range(0f, 1f)] private float serviceReactionChance = 0.25f;
        [SerializeField, Range(0f, 1f)] private float specialReactionChance = 0.65f;
        [Header("Radio Elqui")]
        [SerializeField, Min(3f)] private float musicDanceInterval = 32f;
        [SerializeField, Range(0f, 1f)] private float musicDanceChance = 0.40f;

        private TuliluffyPersonalityAnimator personality;
        private UnifiedMusicHub musicHub;
        private float nextGlobalReaction;
        private float nextMusicPoll;
        private float nextMusicDance;
        private bool lastMusicPlaying;

        public string InteractionPrompt => "Saludar a Tuliluffy";
        public bool CanInteract => isActiveAndEnabled &&
            (BuildManager.Instance == null || !BuildManager.Instance.isBuildMode);

        private void Awake()
        {
            personality = GetComponentInChildren<TuliluffyPersonalityAnimator>(true);
        }

        private void OnEnable()
        {
            if (personality == null) personality = GetComponentInChildren<TuliluffyPersonalityAnimator>(true);
            GameEvents.OnCustomerServed += HandleCustomerServed;
            GameEvents.OnQuestCompleted += HandleQuestCompleted;
            GameEvents.OnLevelUp += HandleLevelUp;
            GameEvents.OnClockTick += HandleClockTick;
            // Desincroniza múltiples macetas para evitar que todas reaccionen a la vez.
            nextGlobalReaction = Time.time + Random.Range(0.5f, 4f);
            nextMusicDance = Time.time + Random.Range(9f, musicDanceInterval + 9f);
            nextMusicPoll = 0f;
            TryBindMusic();
        }

        private void OnDisable()
        {
            GameEvents.OnCustomerServed -= HandleCustomerServed;
            GameEvents.OnQuestCompleted -= HandleQuestCompleted;
            GameEvents.OnLevelUp -= HandleLevelUp;
            GameEvents.OnClockTick -= HandleClockTick;
            UnbindMusic();
        }

        private void Update()
        {
            if (Time.time < nextMusicPoll) return;
            nextMusicPoll = Time.time + 1.5f;
            TryBindMusic();
            if (musicHub == null || !musicHub.IsPlaying) return;
            if (Time.time < nextMusicDance) return;
            nextMusicDance = Time.time + musicDanceInterval + Random.Range(0f, 7f);
            if (Random.value <= musicDanceChance) TryGlobalReaction("baile", 1f);
        }

        public void Interact()
        {
            // TouchInputManager.HandleTap() ya resuelve IInteractable; no crear otro input.
            if (!CanInteract || personality == null) return;
            personality.PlayTapReaction();
        }

        /// <summary>
        /// Llamar desde el sistema REAL de riego, únicamente después de confirmar riego.
        /// No añade mecánica de agua ni gasta inventario por su cuenta.
        /// </summary>
        public bool ReactToWater() => CanInteract && personality != null && personality.PlayReaction("riego");

        /// <summary>Llamar solo si llega a existir un evento real de viento fuerte.</summary>
        public bool ReactToWind() => personality != null && personality.PlayReaction("viento");

        private void HandleCustomerServed(object customer, bool satisfied)
        {
            TryGlobalReaction(satisfied ? "feliz" : "triste", serviceReactionChance);
        }

        private void HandleQuestCompleted(QuestSO quest)
        {
            TryGlobalReaction("brillo", specialReactionChance);
        }

        private void HandleLevelUp(int level)
        {
            TryGlobalReaction("saltito", specialReactionChance);
        }

        private void HandleClockTick(int hour, int minute, string intervalName)
        {
            // OnClockTick es la ÚNICA fuente temporal: sin TimeManager paralelo.
            // Sólo reacciona en una transición puntual, no cada minuto.
            if (minute != 0) return;
            if (hour == 23) TryGlobalReaction("siesta", 1f);
            else if (hour == 6) TryGlobalReaction("despertar", 1f);
        }

        private void TryBindMusic()
        {
            var current = UnifiedMusicHub.Instance;
            if (ReferenceEquals(current, musicHub)) return;
            UnbindMusic();
            musicHub = current;
            if (musicHub == null) return;
            lastMusicPlaying = musicHub.IsPlaying;
            musicHub.OnUpdated += HandleMusicUpdated;
        }

        private void UnbindMusic()
        {
            if (musicHub != null) musicHub.OnUpdated -= HandleMusicUpdated;
            musicHub = null;
            lastMusicPlaying = false;
        }

        private void HandleMusicUpdated()
        {
            if (musicHub == null) return;
            bool playing = musicHub.IsPlaying;
            if (playing && !lastMusicPlaying)
            {
                nextMusicDance = Time.time + musicDanceInterval + Random.Range(0f, 7f);
                TryGlobalReaction("baile", musicDanceChance);
            }
            lastMusicPlaying = playing;
        }

        private bool TryGlobalReaction(string key, float chance)
        {
            if (personality == null || !isActiveAndEnabled || Time.time < nextGlobalReaction)
                return false;
            if (BuildManager.Instance != null && BuildManager.Instance.isBuildMode)
                return false;
            if (Random.value > Mathf.Clamp01(chance)) return false;
            if (!personality.PlayReaction(key)) return false;
            nextGlobalReaction = Time.time + globalReactionCooldown + Random.Range(0f, 4f);
            return true;
        }
    }
}
