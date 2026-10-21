using System;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Core
{
    public static class ChapterEvents
    {
        public static event Action<string, string> OnChapterUnlocked; // (chapterID, chapterName)
        public static void TriggerChapterUnlocked(string chapterID, string chapterName) => OnChapterUnlocked?.Invoke(chapterID, chapterName);

        public static event Action<RecipeSO> OnRecipeCooked;
        public static void TriggerRecipeCooked(RecipeSO recipe) => OnRecipeCooked?.Invoke(recipe);

        public static event Action<string, int> OnChapterProgress; // (chapterID, progressPercent)
        public static void TriggerChapterProgress(string chapterID, int progress) => OnChapterProgress?.Invoke(chapterID, progress);
    }
}