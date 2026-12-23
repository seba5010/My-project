using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.UI;

namespace VillaDelChef.Progression
{
    /// <summary>
    /// Tipo de recompensa que entrega un hito de reputación del restaurante.
    /// </summary>
    public enum ReputationMilestoneRewardKind
    {
        /// <summary>Receta desbloqueada mediante <see cref="RecipeManager.UnlockRecipe"/>.</summary>
        Recipe,
        /// <summary>Mueble entregado al buzón de mobiliario pendiente de colocar.</summary>
        Furniture
    }

    /// <summary>
    /// Un hito de reputación: se cobra una sola vez al cruzar su número de estrellas.
    /// </summary>
    [Serializable]
    public class ReputationMilestone
    {
        /// <summary>Estrella del hito (1 a 5).</summary>
        public int stars;

        /// <summary>Naturaleza de la recompensa.</summary>
        public ReputationMilestoneRewardKind rewardKind;

        /// <summary>ID canónico del recurso (recipeID o furnitureID de Resources).</summary>
        public string rewardID;

        /// <summary>Carpeta de Resources donde vive el recurso ("Recipes" o "Furniture").</summary>
        public string resourcesFolder;

        /// <summary>Texto legible de la recompensa para el aviso del HUD.</summary>
        public string rewardText;

        public ReputationMilestone(int stars, ReputationMilestoneRewardKind rewardKind, string rewardID, string resourcesFolder, string rewardText)
        {
            this.stars = stars;
            this.rewardKind = rewardKind;
            this.rewardID = rewardID;
            this.resourcesFolder = resourcesFolder;
            this.rewardText = rewardText;
        }

        /// <summary>Ruta relativa para <c>Resources.Load</c> (ej. "Recipes/rec_empanada_pino").</summary>
        public string ResourcesPath => string.IsNullOrEmpty(resourcesFolder) ? rewardID : resourcesFolder + "/" + rewardID;
    }

    /// <summary>
    /// VDC-L3-05: hitos de reputación (estrellas del restaurante) que desbloquean recetas o muebles.
    /// La reputación de <see cref="EconomyManager"/> se convierte en estrellas con
    /// <see cref="ReputationPerStar"/> puntos por estrella (0 a <see cref="MaxStars"/>).
    /// Los hitos ya cobrados se persisten en PlayerPrefs (<see cref="PlayerPrefsKey"/>),
    /// nunca en <c>SaveData.cs</c>, para no tocar la partida principal.
    /// </summary>
    public static class ReputationMilestones
    {
        /// <summary>Clave de PlayerPrefs con las estrellas ya cobradas (CSV, ej. "1,2,3").</summary>
        public const string PlayerPrefsKey = "VDC_RepMilestones";

        /// <summary>Puntos de reputación necesarios para ganar una estrella.</summary>
        public const float ReputationPerStar = 20f;

        /// <summary>Tope de estrellas del restaurante.</summary>
        public const int MaxStars = 5;

        /// <summary>
        /// Tabla canónica de hitos. Todas las recompensas existen en
        /// <c>Assets/_Projet/Resources/Recipes</c> o <c>Assets/_Projet/Resources/Furniture</c>.
        /// </summary>
        private static readonly ReputationMilestone[] milestones = new ReputationMilestone[]
        {
            new ReputationMilestone(1, ReputationMilestoneRewardKind.Recipe, "rec_empanada_pino", "Recipes", "la receta Empanada de Pino al Horno"),
            new ReputationMilestone(2, ReputationMilestoneRewardKind.Furniture, "chair_cushion", "Furniture", "la Silla Acolchada Rubí"),
            new ReputationMilestone(3, ReputationMilestoneRewardKind.Recipe, "rec_curanto_en_olla", "Recipes", "la receta Curanto en Olla (Pulmay)"),
            new ReputationMilestone(4, ReputationMilestoneRewardKind.Furniture, "table_round_wood", "Furniture", "la Mesa Redonda de Caoba Noble"),
            new ReputationMilestone(5, ReputationMilestoneRewardKind.Recipe, "rec_dulce_papaya_elqui", "Recipes", "la receta Dulce de Papaya")
        };

        /// <summary>Estrellas observadas en el último evento de reputación (base de comparación).</summary>
        private static float lastStars;

        /// <summary>Tabla completa de hitos (solo lectura).</summary>
        public static IReadOnlyList<ReputationMilestone> All => milestones;

        /// <summary>
        /// Conecta los hitos al evento de reputación existente y fija la base de comparación.
        /// Idempotente: puede invocarse varias veces sin duplicar suscriptores.
        /// </summary>
        public static void Initialize()
        {
            GameEvents.OnReputationChanged -= HandleReputationChanged;
            GameEvents.OnReputationChanged += HandleReputationChanged;
            lastStars = ReadCurrentStars();
        }

        /// <summary>
        /// Convierte puntos de reputación en estrellas del restaurante (0 a <see cref="MaxStars"/>).
        /// </summary>
        public static float StarsFromReputation(int reputation)
        {
            if (reputation <= 0) return 0f;
            return Mathf.Clamp(reputation / ReputationPerStar, 0f, MaxStars);
        }

        /// <summary>Estrellas actuales según <see cref="EconomyManager"/> o, en su ausencia, el guardado.</summary>
        public static float ReadCurrentStars()
        {
            EconomyManager economy = EconomyManager.Instance;
            if (economy != null) return StarsFromReputation(economy.Reputation);

            SaveManager saveManager = SaveManager.Instance;
            SaveData save = saveManager != null ? saveManager.CurrentSave : null;
            return save != null ? StarsFromReputation(save.reputation) : 0f;
        }

        /// <summary>Devuelve el hito de un número de estrellas, o null si no existe.</summary>
        public static ReputationMilestone Find(int stars)
        {
            for (int i = 0; i < milestones.Length; i++)
            {
                if (milestones[i] != null && milestones[i].stars == stars) return milestones[i];
            }
            return null;
        }

        /// <summary>Mensaje de esquina para el jugador (R14, sin modales centrales).</summary>
        public static string BuildNotificationMessage(ReputationMilestone milestone)
        {
            if (milestone == null) return string.Empty;
            string reward = string.IsNullOrWhiteSpace(milestone.rewardText) ? milestone.rewardID : milestone.rewardText;
            string stars = milestone.stars == 1 ? "1 estrella" : milestone.stars + " estrellas";
            return $"Hito: {stars}. Desbloqueaste {reward}.";
        }

        /// <summary>
        /// Resumen corto del próximo hito para la tarjeta del tracker de misiones (R14).
        /// </summary>
        public static string BuildTrackerHint()
        {
            int next = GetNextUnclaimedStars();
            if (next <= 0) return "Reputación máxima: todos los hitos conquistados";

            ReputationMilestone milestone = Find(next);
            string reward = milestone != null && !string.IsNullOrWhiteSpace(milestone.rewardText)
                ? milestone.rewardText
                : "una recompensa";
            return $"Hito {next}★: {reward}";
        }

        /// <summary>
        /// Detecta los hitos cruzados entre dos lecturas de estrellas, los cobra (una sola vez)
        /// y devuelve sus números de estrellas en orden ascendente.
        /// Los ya cobrados se omiten: la operación es idempotente.
        /// </summary>
        public static List<int> EvaluateNewMilestones(float oldStars, float newStars)
        {
            List<int> crossed = new List<int>();
            if (float.IsNaN(oldStars) || float.IsNaN(newStars)) return crossed;
            if (float.IsInfinity(oldStars) || float.IsInfinity(newStars)) return crossed;
            if (newStars <= oldStars) return crossed;

            List<int> claimed = GetClaimedMilestones();
            bool changed = false;

            for (int i = 0; i < milestones.Length; i++)
            {
                ReputationMilestone milestone = milestones[i];
                if (milestone == null) continue;
                if (milestone.stars <= oldStars) continue;
                if (milestone.stars > newStars) continue;
                if (claimed.Contains(milestone.stars)) continue;

                claimed.Add(milestone.stars);
                crossed.Add(milestone.stars);
                changed = true;
            }

            // Persistir antes de entregar: una recompensa fallida nunca debe volver a cobrar el hito.
            if (changed) StoreClaimedMilestones(claimed);

            for (int i = 0; i < crossed.Count; i++)
            {
                GrantReward(Find(crossed[i]));
            }

            return crossed;
        }

        /// <summary>Estrellas ya cobradas, en orden ascendente.</summary>
        public static List<int> GetClaimedMilestones()
        {
            List<int> result = new List<int>();
            string raw = PlayerPrefs.GetString(PlayerPrefsKey, string.Empty);
            if (string.IsNullOrEmpty(raw)) return result;

            string[] parts = raw.Split(',');
            for (int i = 0; i < parts.Length; i++)
            {
                int star;
                if (int.TryParse(parts[i].Trim(), out star) && star >= 1 && star <= MaxStars && !result.Contains(star))
                {
                    result.Add(star);
                }
            }
            result.Sort();
            return result;
        }

        /// <summary>Indica si el hito de esas estrellas ya fue cobrado.</summary>
        public static bool IsMilestoneClaimed(int stars)
        {
            return GetClaimedMilestones().Contains(stars);
        }

        /// <summary>Próxima estrella sin cobrar (0 si ya están todos los hitos).</summary>
        public static int GetNextUnclaimedStars()
        {
            List<int> claimed = GetClaimedMilestones();
            for (int i = 0; i < milestones.Length; i++)
            {
                ReputationMilestone milestone = milestones[i];
                if (milestone == null) continue;
                if (!claimed.Contains(milestone.stars)) return milestone.stars;
            }
            return 0;
        }

        /// <summary>
        /// Limpia estado en memoria y las estrellas cobradas de PlayerPrefs.
        /// Uso exclusivo de pruebas automatizadas: no invocar desde gameplay.
        /// </summary>
        public static void ResetForTests()
        {
            GameEvents.OnReputationChanged -= HandleReputationChanged;
            lastStars = 0f;
            if (PlayerPrefs.HasKey(PlayerPrefsKey))
            {
                PlayerPrefs.DeleteKey(PlayerPrefsKey);
                PlayerPrefs.Save();
            }
        }

        /// <summary>Reacción al evento existente de reputación.</summary>
        private static void HandleReputationChanged(int reputation)
        {
            float newStars = StarsFromReputation(reputation);
            float oldStars = lastStars;
            lastStars = newStars;

            if (newStars <= oldStars) return;
            EvaluateNewMilestones(oldStars, newStars);
        }

        /// <summary>Entrega la recompensa con la API existente y avisa en la esquina del HUD.</summary>
        private static void GrantReward(ReputationMilestone milestone)
        {
            if (milestone == null) return;

            bool granted;
            switch (milestone.rewardKind)
            {
                case ReputationMilestoneRewardKind.Recipe:
                    granted = GrantRecipe(milestone.rewardID);
                    break;
                case ReputationMilestoneRewardKind.Furniture:
                    granted = GrantFurniture(milestone.rewardID);
                    break;
                default:
                    granted = false;
                    break;
            }

            if (!granted)
            {
                Debug.LogWarning($"[ReputationMilestones] Hito {milestone.stars}★ cobrado, pero la recompensa '{milestone.rewardID}' no pudo entregarse (sistema no disponible).");
            }

            string message = BuildNotificationMessage(milestone);

            // VDC-L3-05: el aviso viaja por el toast de esquina del tracker de misiones (R14).
            QuestHUDTrackerUI tracker = QuestHUDTrackerUI.Instance;
            if (tracker != null && tracker.ShowMilestoneToast(message)) return;

            if (!HUDController.NotifyPlayer(message, 6f) && HUDController.Instance == null)
            {
                Debug.Log("[ReputationMilestones] " + message);
            }
        }

        /// <summary>Desbloquea una receta con el mismo canal que los comerciantes.</summary>
        private static bool GrantRecipe(string recipeID)
        {
            if (string.IsNullOrEmpty(recipeID)) return false;

            RecipeManager recipeManager = RecipeManager.Instance;
            if (recipeManager == null) return false;

            if (!recipeManager.IsRecipeUnlocked(recipeID))
            {
                recipeManager.UnlockRecipe(recipeID);
            }
            return true;
        }

        /// <summary>
        /// Entrega el mueble al buzón de mobiliario pendiente de colocar
        /// (<c>SaveData.pendingFurnitureToPlace</c>), el mismo canal durable que usan los
        /// comerciantes al vender un mueble.
        /// </summary>
        private static bool GrantFurniture(string furnitureID)
        {
            if (string.IsNullOrEmpty(furnitureID)) return false;

            SaveManager saveManager = SaveManager.Instance;
            SaveData save = saveManager != null ? saveManager.CurrentSave : null;
            if (save == null) return false;

            if (save.pendingFurnitureToPlace == null)
            {
                save.pendingFurnitureToPlace = new List<string>();
            }
            if (!save.pendingFurnitureToPlace.Contains(furnitureID))
            {
                save.pendingFurnitureToPlace.Add(furnitureID);
            }
            saveManager.MarkDirty();
            return true;
        }

        /// <summary>Escribe las estrellas cobradas como CSV en PlayerPrefs.</summary>
        private static void StoreClaimedMilestones(List<int> stars)
        {
            if (stars == null) return;
            stars.Sort();
            PlayerPrefs.SetString(PlayerPrefsKey, string.Join(",", stars));
            PlayerPrefs.Save();
        }
    }
}
