using System;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Core
{
    public static class ChapterEvents
    {
        public static event Action<string, string> OnChapterUnlocked; // (chapterID, chapterName)
        public static void TriggerChapterUnlocked(string chapterID, string chapterName) => VillaDelChef.Core.GameEvents.SafeInvokeAction(OnChapterUnlocked, chapterID, chapterName, nameof(OnChapterUnlocked));

        public static event Action<RecipeSO> OnRecipeCooked;
        public static void TriggerRecipeCooked(RecipeSO recipe) => VillaDelChef.Core.GameEvents.SafeInvokeAction(OnRecipeCooked, recipe, nameof(OnRecipeCooked));

        public static event Action<string, int> OnChapterProgress; // (chapterID, progressPercent)
        public static void TriggerChapterProgress(string chapterID, int progress) => VillaDelChef.Core.GameEvents.SafeInvokeAction(OnChapterProgress, chapterID, progress, nameof(OnChapterProgress));
    }
}