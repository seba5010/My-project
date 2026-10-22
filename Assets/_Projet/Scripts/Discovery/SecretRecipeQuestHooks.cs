using System.Collections;
using System.Linq;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Discovery
{
    /// <summary>
    /// Eventos del QUEST MANAGER actual y amistad del comerciante -> mismo registro de fragmentos.
    /// No concede monedas, estrellas, recetas ni premios dobles: delega en CollectFragment.
    /// </summary>
    public sealed class SecretRecipeQuestHooks : MonoBehaviour
    {
        private static SecretRecipeQuestHooks instance;
        private SecretRecipeClueSO[] clues;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (instance != null || Object.FindAnyObjectByType<SecretRecipeQuestHooks>() != null) return;
            new GameObject("SecretRecipeQuestHooks").AddComponent<SecretRecipeQuestHooks>();
        }
        private void Awake()
        {
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this; DontDestroyOnLoad(gameObject);
            clues = Resources.LoadAll<SecretRecipeClueSO>("RecipeDiscovery/Clues");
        }
        private void OnEnable()
        {
            GameEvents.OnQuestCompleted += OnQuestCompleted;
            GameEvents.OnMerchantRelationshipChanged += OnMerchantChanged;
        }
        private void OnDisable()
        {
            GameEvents.OnQuestCompleted -= OnQuestCompleted;
            GameEvents.OnMerchantRelationshipChanged -= OnMerchantChanged;
        }
        private void OnDestroy() { if (instance == this) instance = null; }
        private IEnumerator Start()
        {
            while (RecipeDiscoveryService.Instance == null || RecipeManager.Instance == null ||
                   !RecipeManager.Instance.IsInitialized || QuestManager.Instance == null)
                yield return null;
            TryGrantPreviouslyCompleted();
        }
        private void OnQuestCompleted(QuestSO quest)
        {
            if (quest != null) TryGrantPreviouslyCompleted();
        }
        private void OnMerchantChanged(string merchant, int level) { TryGrantPreviouslyCompleted(); }
        private void TryGrantPreviouslyCompleted()
        {
            var service = RecipeDiscoveryService.Instance;
            var quests = QuestManager.Instance;
            if (service == null || quests == null || clues == null) return;
            foreach (var clue in clues)
            {
                if (clue == null || clue.AlreadyCollected()) continue;
                bool quest = clue.grantWhenQuestCompleted && !string.IsNullOrEmpty(clue.completedQuestID)
                    && quests.IsQuestCompleted(clue.completedQuestID);
                bool relation = clue.grantWhenRelationshipReached && !string.IsNullOrEmpty(clue.merchantID)
                    && quests.GetMerchantRelationship(clue.merchantID) >= Mathf.Max(1, clue.minimumRelationship);
                if ((quest || relation) && clue.MeetsRequirements(out _))
                    service.CollectFragment(clue.recipeID, clue.fragmentID);
            }
        }
    }
}
