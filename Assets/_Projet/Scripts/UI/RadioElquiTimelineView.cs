using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VillaDelChef.Phone;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Visualiza el progreso de la pista sin reconstruir el telefono por frame.
    /// El seek se solicita solo al soltar el cursor/dedo.
    /// </summary>
    public sealed class RadioElquiTimelineView : MonoBehaviour,
        IPointerDownHandler, IPointerUpHandler, IBeginDragHandler, IEndDragHandler
    {
        private Slider progress;
        private Text elapsed;
        private Text durationLabel;
        private UnifiedMusicHub hub;
        private bool dragging;
        private int lastCommittedFrame = -1;
        private int lastElapsedSecond = int.MinValue;
        private int lastDurationSecond = int.MinValue;
        private bool lastReady;

        public void Initialize(Slider progressSlider, Text elapsedLabel, Text totalLabel, UnifiedMusicHub musicHub)
        {
            progress = progressSlider;
            elapsed = elapsedLabel;
            durationLabel = totalLabel;
            hub = musicHub;
            // Las etiquetas nuevas necesitan su primer valor incluso en el mismo segundo.
            lastElapsedSecond = lastDurationSecond = int.MinValue;
            dragging = false;
            Refresh();
        }

        private void Update() { Refresh(); }

        private void Refresh()
        {
            if (progress == null) return;
            if (hub == null)
            {
                dragging = false;
                hub = UnifiedMusicHub.Instance;
            }
            float total = hub != null ? hub.PlaybackDuration : 0f;
            float position = hub != null ? hub.PlaybackPosition : 0f;
            bool ready = hub != null && hub.CanSeek && total > 0.1f;
            progress.interactable = ready;
            if (!dragging)
                progress.SetValueWithoutNotify(ready ? Mathf.Clamp01(position / total) : 0f);

            // Solo se reescriben las etiquetas cuando cambia el segundo mostrado
            // (o el estado de disponibilidad): FormatTime asigna strings nuevas.
            float shown = dragging ? progress.value * total : position;
            int elapsedSecond = ready ? Mathf.FloorToInt(shown) : -1;
            if (elapsed != null && (elapsedSecond != lastElapsedSecond || ready != lastReady))
                elapsed.text = ready ? FormatTime(shown) : "0:00";
            lastElapsedSecond = elapsedSecond;
            lastReady = ready;

            bool hasDuration = total > 0.1f && !float.IsNaN(total) && !float.IsInfinity(total);
            int durationSecond = hasDuration ? Mathf.FloorToInt(total) : -1;
            if (durationLabel != null && durationSecond != lastDurationSecond)
                durationLabel.text = hasDuration ? FormatTime(total) : "--:--";
            lastDurationSecond = durationSecond;
        }

        public void OnPointerDown(PointerEventData eventData) { dragging = true; }
        public void OnBeginDrag(PointerEventData eventData) { dragging = true; }
        public void OnEndDrag(PointerEventData eventData)
        {
            CommitSeek();
            dragging = false;
        }
        public void OnPointerUp(PointerEventData eventData)
        {
            CommitSeek();
            dragging = false;
        }

        private void CommitSeek()
        {
            if (Time.frameCount == lastCommittedFrame) return;
            lastCommittedFrame = Time.frameCount;
            if (hub != null && progress != null && hub.CanSeek)
                hub.SeekNormalized(progress.value);
        }

        public static string FormatTime(float seconds)
        {
            if (float.IsNaN(seconds) || float.IsInfinity(seconds) || seconds < 0f) seconds = 0f;
            int value = Mathf.FloorToInt(Mathf.Min(seconds, 359999f));
            int hours = value / 3600;
            int minutes = (value % 3600) / 60;
            int secs = value % 60;
            return hours > 0 ? string.Format("{0}:{1:00}:{2:00}", hours, minutes, secs)
                             : string.Format("{0}:{1:00}", minutes, secs);
        }
    }
}
