using UnityEngine;
using VillaDelChef.Customers;

namespace VillaDelChef.UI
{
    public sealed class CustomerPatienceCountdownUI : MonoBehaviour
    {
        [SerializeField] private CustomerController customer;
        [SerializeField] private TextMesh countdownText;

        public TextMesh CountdownText => countdownText;

        public void Bind(CustomerController target)
        {
            customer = target;
            EnsureVisual();
            Refresh();
        }

        public void Refresh()
        {
            if (countdownText == null) EnsureVisual();
            if (countdownText == null) return;
            countdownText.text = FormatSeconds(customer != null ? customer.currentPatience : 0f);
        }

        public static string FormatSeconds(float seconds)
        {
            int totalSeconds = Mathf.Max(0, Mathf.FloorToInt(seconds));
            return $"{totalSeconds / 60:00}:{totalSeconds % 60:00}";
        }

        private void EnsureVisual()
        {
            if (countdownText != null) return;
            Transform existing = transform.Find("PatienceTimeText");
            GameObject textObject = existing != null ? existing.gameObject : new GameObject("PatienceTimeText");
            if (existing == null) textObject.transform.SetParent(transform, false);
            textObject.transform.localPosition = new Vector3(0f, -0.38f, 0f);
            countdownText = textObject.GetComponent<TextMesh>();
            if (countdownText == null) countdownText = textObject.AddComponent<TextMesh>();
            countdownText.font = UIFontHelper.GetCozyFont();
            countdownText.fontSize = 32;
            countdownText.characterSize = 0.045f;
            countdownText.fontStyle = FontStyle.Bold;
            countdownText.alignment = TextAlignment.Center;
            countdownText.anchor = TextAnchor.MiddleCenter;
            countdownText.color = new Color(0.22f, 0.12f, 0.08f);
            MeshRenderer renderer = textObject.GetComponent<MeshRenderer>();
            renderer.sortingOrder = 24;
        }
    }
}
