#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Managers;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    [Category("QA_MISIONES_PROGRESO")]
    public class QuestProgressOriginEditModeTests
    {
        [Test]
        public void ApplyQuestProgress_SameOrigin_DoesNotAdvanceTwice()
        {
            var go = new GameObject("QA_QuestOrigin");
            var mgr = go.AddComponent<QuestManager>();
            var quest = ScriptableObject.CreateInstance<QuestSO>();

            try
            {
                quest.questID = "qa_origin";
                quest.questType = QuestType.CookDishes;
                quest.targetID = "rec_test";
                quest.requiredAmount = 3;
                quest.title = "QA";

                mgr.allQuests = new List<QuestSO> { quest };
                mgr.activeQuests = new List<ActiveQuest>
                {
                    new ActiveQuest { questData = quest, isAccepted = true, currentProgress = 0, isCompleted = false }
                };

                MethodInfo method = typeof(QuestManager).GetMethod("ApplyQuestProgress", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.NotNull(method, "No se encontró ApplyQuestProgress por reflexión.");

                method.Invoke(mgr, new object[] { QuestType.CookDishes, "rec_test", 1, null, "origin:1" });
                method.Invoke(mgr, new object[] { QuestType.CookDishes, "rec_test", 1, null, "origin:1" });
                method.Invoke(mgr, new object[] { QuestType.CookDishes, "rec_test", 1, null, "origin:2" });

                Assert.AreEqual(2, mgr.activeQuests[0].currentProgress);
            }
            finally
            {
                Object.DestroyImmediate(quest);
                Object.DestroyImmediate(go);
            }
        }
    }
}
#endif
