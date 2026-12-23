using System.Collections;
using UnityEngine;
using VillaDelChef.Interaction;
using VillaDelChef.Managers;
using VillaDelChef.Progression;
using VillaDelChef.UI;

namespace VillaDelChef.Restaurant
{
    /// <summary>
    /// Plantas esquineras de cocina (Prop_Plant_Wash / Prop_Plant_Storage / Prop_Plant_Dispatch):
    /// se riegan una vez por día de juego y por planta. La primera vez del día produce un
    /// pequeño balanceo visual y +2 XP. La persistencia diaria vive en PlayerPrefs
    /// (<see cref="KitchenPropDailyState"/>), nunca en SaveData.cs.
    ///
    /// Interacción: contrato IInteractable de las estaciones existentes. Sin halos de luz.
    /// </summary>
    public class PlantWateringFunction : MonoBehaviour, IInteractable
    {
        public const int WaterExperience = 2;
        public const float SwayDurationSeconds = 0.9f;
        public const float SwayMaxAngleDegrees = 5f;

        [Tooltip("Identificador estable de la planta. Si está vacío se usa el nombre del GameObject.")]
        public string propID = "";

        private Coroutine swayRoutine;
        private Quaternion restRotation;
        private bool hasRestRotation;

        public string PropID => string.IsNullOrEmpty(propID) ? gameObject.name : propID;

        public string InteractionPrompt => IsWateredToday ? $"{DisplayName}: regada hoy" : $"Regar {DisplayName}";
        public bool CanInteract => true;

        private string DisplayName
        {
            get
            {
                string shortName = PropID.Replace("Prop_Plant_", "").Replace('_', ' ').ToLowerInvariant();
                switch (shortName)
                {
                    case "wash": return "planta del lavado";
                    case "storage": return "planta del almacén";
                    case "dispatch": return "planta del despacho";
                    default: return string.IsNullOrEmpty(shortName) ? "planta de cocina" : $"planta ({shortName})";
                }
            }
        }

        public bool IsWateredToday => IsWateredOnDay(KitchenPropDailyState.CurrentDay);

        public bool IsWateredOnDay(int day) => KitchenPropDailyState.IsMarkedToday(PropID, day);

        public void Interact()
        {
            TryWater(KitchenPropDailyState.CurrentDay);
        }

        /// <summary>
        /// Riega la planta si no fue regada ese día. Devuelve true solo cuando riega.
        /// </summary>
        public bool TryWater(int day)
        {
            if (day < 1 || string.IsNullOrWhiteSpace(PropID)) return false;
            if (KitchenPropDailyState.IsMarkedToday(PropID, day))
            {
                if (Application.isPlaying) HUDController.NotifyPlayer($"{DisplayName}: ya la regaste hoy. Vuelve mañana.", 2.5f);
                return false;
            }

            KitchenPropDailyState.MarkToday(PropID, day);
            var progression = ProgressionManager.Instance;
            if (progression != null) progression.AddExperience(WaterExperience);
            if (!Application.isPlaying) return true;
            var floating = FloatingTextManager.Instance;
            if (progression != null && floating != null) floating.ShowXP(WaterExperience, transform.position + Vector3.up * 0.5f);
            string reward = progression != null ? $": +{WaterExperience} XP" : "";
            HUDController.NotifyPlayer($"🚿 {DisplayName} regada{reward}", 2.5f);
            var audio = AudioManager.ExistingInstance;
            if (audio != null) audio.PlayTouchPop(0.3f);
            PlaySway();
            return true;
        }

        /// <summary>Ángulo del balanceo en función del tiempo normalizado [0..1] (función pura).</summary>
        public static float SwayAngleAt(float normalizedTime)
        {
            float t = Mathf.Clamp01(normalizedTime);
            // Dos vaivenes que se apagan hacia el final.
            return Mathf.Sin(t * Mathf.PI * 4f) * SwayMaxAngleDegrees * (1f - t);
        }

        public void PlaySway()
        {
            if (!Application.isPlaying || !isActiveAndEnabled) return;
            if (!hasRestRotation)
            {
                restRotation = transform.localRotation;
                hasRestRotation = true;
            }
            if (swayRoutine != null) StopCoroutine(swayRoutine);
            swayRoutine = StartCoroutine(SwayRoutine());
        }

        private IEnumerator SwayRoutine()
        {
            float elapsed = 0f;
            while (elapsed < SwayDurationSeconds)
            {
                elapsed += Time.deltaTime;
                float angle = SwayAngleAt(elapsed / SwayDurationSeconds);
                transform.localRotation = restRotation * Quaternion.Euler(0f, 0f, angle);
                yield return null;
            }
            transform.localRotation = restRotation;
            swayRoutine = null;
        }

        private void OnDisable()
        {
            if (swayRoutine != null)
            {
                StopCoroutine(swayRoutine);
                swayRoutine = null;
            }
            if (hasRestRotation)
            {
                transform.localRotation = restRotation;
                hasRestRotation = false;
            }
        }
    }
}
