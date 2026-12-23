using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.Progression;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.MiracleQuest
{
    /// <summary>
    /// Root component must remain ACTIVE in the scene. Pickups remain present as components,
    /// but all quest-exclusive visuals / colliders are hidden until Nico's quest is ACCEPTED.
    /// Do not attach to a disabled root or a protected historical landmark.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class NicoMiracleFragmentWorldGate : MonoBehaviour
    {
        public const string CanonicalQuestId = "quest_nico_tres_fragmentos";
        public const string CanonicalQuestTarget = "nico_fragmento";

        [SerializeField] private string questID = CanonicalQuestId;
        [Min(1)] [SerializeField] private int minimumPlayerLevel = 12;
        [Min(0.05f)] [SerializeField] private float refreshInterval = .25f;
        [SerializeField] private List<NicoMiracleFragmentPickup> pickups = new List<NicoMiracleFragmentPickup>();
        private float remainingToRefresh;

        public static bool ShouldShow(bool questAccepted, bool questCompleted, bool isCollected)
        {
            return questAccepted && !questCompleted && !isCollected;
        }

        private void Awake()
        {
            // Discover disabled children as well. Hide them BEFORE the first rendered frame.
            foreach (NicoMiracleFragmentPickup pickup in GetComponentsInChildren<NicoMiracleFragmentPickup>(true))
                if (pickup != null && !pickups.Contains(pickup)) pickups.Add(pickup);
            foreach (NicoMiracleFragmentPickup pickup in pickups)
            {
                if (pickup == null) continue;
                pickup.Bind(this);
                pickup.SetWorldVisible(false);
            }
        }

        private void OnEnable() { remainingToRefresh = 0f; }

        private void Update()
        {
            remainingToRefresh -= Time.unscaledDeltaTime;
            if (remainingToRefresh > 0f) return;
            remainingToRefresh = refreshInterval;
            RefreshVisibility();
        }

        public bool HasAcceptedActiveQuest()
        {
            // FAIL CLOSED: no managers, no level, not accepted => no hidden object exists in gameplay.
            if ((SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null) == null || QuestManager.Instance == null) return false;
            if (ProgressionManager.Instance == null || ProgressionManager.Instance.CurrentLevel < minimumPlayerLevel)
                return false;
            foreach (ActiveQuest activeQuest in QuestManager.Instance.activeQuests)
                if (activeQuest?.questData != null && activeQuest.questData.questID == questID &&
                    activeQuest.isAccepted && !activeQuest.isCompleted) return true;
            return false;
        }

        public bool IsCollected(string fragmentID)
        {
            var data = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            return data != null && data.nicoCollectedMiracleFragmentIds != null &&
                   data.nicoCollectedMiracleFragmentIds.Contains(fragmentID);
        }

        public void RefreshVisibility()
        {
            bool showMission = HasAcceptedActiveQuest();
            foreach (NicoMiracleFragmentPickup pickup in pickups)
                if (pickup != null)
                    pickup.SetWorldVisible(ShouldShow(showMission, false, IsCollected(pickup.FragmentID)));
        }

        public bool TryCollect(NicoMiracleFragmentPickup pickup)
        {
            if (pickup == null || !pickups.Contains(pickup) || !HasAcceptedActiveQuest()) return false;
            string id = pickup.FragmentID;
            if (id != "nico_frag_rojo" && id != "nico_frag_verde" && id != "nico_frag_azul") return false;
            SaveData data = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            if (data == null) return false;
            if (data.nicoCollectedMiracleFragmentIds == null)
                data.nicoCollectedMiracleFragmentIds = new List<string>();
            if (data.nicoCollectedMiracleFragmentIds.Contains(id)) return false;

            // Record BEFORE emitting events so reentrant listeners cannot duplicate the pickup.
            data.nicoCollectedMiracleFragmentIds.Add(id);
            // Reuse current quest progress semantics via an exclusive targetID.
            // Configure QuestSO: questType=CollectIngredients, targetID=nico_fragmento, requiredAmount=3.
            GameEvents.TriggerQuestProgressMade(QuestType.CollectIngredients, CanonicalQuestTarget, 1);
            SaveManager.Instance.MarkDirty();
            RefreshVisibility();
            return true;
        }
    }
}
