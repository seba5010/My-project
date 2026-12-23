using UnityEngine;
using VillaDelChef.Restaurant;

namespace VillaDelChef.Restaurant
{
    /// <summary>
    /// Componente visual adjunto a cada mesa del restaurante.
    /// Renderiza un atril de madera noble con placa de bronce y el número de la mesa.
    /// Si la mesa tiene clientes con orden pendiente de tomar, activa un resplandor dorado (versión lit).
    /// </summary>
    [RequireComponent(typeof(Table))]
    public class TableNumberDisplay : MonoBehaviour
    {
        private Table table;
        private GameObject standObject;
        private SpriteRenderer standRenderer;
        private TextMesh standText;
        private bool wasLit = false;
        private int lastNumber = -1;

        private void Awake()
        {
            table = GetComponent<Table>();
            EnsureVisualStand();
        }

        private void Start()
        {
            RefreshVisuals(force: true);
        }

        private void OnEnable()
        {
            RefreshVisuals(force: true);
        }

        private void Update()
        {
            if (table == null) return;

            bool isLit = table.HasPendingOrderToTake;
            if (isLit != wasLit || table.tableNumber != lastNumber)
            {
                RefreshVisuals();
            }
        }

        public void RefreshNumber(int number)
        {
            if (table != null) table.tableNumber = number;
            RefreshVisuals(force: true);
        }

        public void EnsureVisualStand()
        {
            if (standObject != null && standRenderer != null) return;

            Transform existing = transform.Find("Table_NumberStand");
            if (existing != null)
            {
                standObject = existing.gameObject;
            }
            else
            {
                standObject = new GameObject("Table_NumberStand");
                standObject.transform.SetParent(transform, false);
                standObject.transform.localPosition = new Vector3(-0.35f, 0.40f, 0f);
            }

            standRenderer = standObject.GetComponent<SpriteRenderer>();
            if (standRenderer == null)
            {
                standRenderer = standObject.AddComponent<SpriteRenderer>();
            }

            // Asegurar que el stand renderice por encima de la superficie de la mesa
            SpriteRenderer tableRenderer = GetComponent<SpriteRenderer>();
            if (tableRenderer != null)
            {
                standRenderer.sortingLayerID = tableRenderer.sortingLayerID;
                standRenderer.sortingOrder = tableRenderer.sortingOrder + 2;
            }
            else
            {
                standRenderer.sortingOrder = 5;
            }
        }

        public void RefreshVisuals(bool force = false)
        {
            if (table == null) table = GetComponent<Table>();
            if (table == null) return;

            EnsureVisualStand();

            int num = table.tableNumber;
            if (num <= 0) num = 1;

            bool isLit = table.HasPendingOrderToTake;
            if (!force && isLit == wasLit && num == lastNumber) return;

            wasLit = isLit;
            lastNumber = num;

            // Cargar sprite específico por número (1..8)
            string spriteName = isLit ? $"prop_table_marker_{num}_lit" : $"prop_table_marker_{num}";
            Sprite markerSprite = (Resources.Load<Sprite>($"Furniture/Decorations/{spriteName}") is var spriteRef && spriteRef != null ? spriteRef
                                  : Resources.Load<Sprite>($"Decorations/{spriteName}"));

            // Si no está en Resources directamente, buscar en assets cargados o usar fallback genérico
            if (markerSprite == null)
            {
                string fallbackName = isLit ? "prop_table_number_stand" : "prop_table_number_stand";
                markerSprite = Resources.Load<Sprite>($"Furniture/Decorations/{fallbackName}");
            }

            if (markerSprite != null && standRenderer != null)
            {
                standRenderer.sprite = markerSprite;
                standRenderer.enabled = true;
            }

            // Si el número es mayor a 8 o no hay sprite específico, adjuntar texto legible
            if (num > 8 || markerSprite == null)
            {
                if (standText == null)
                {
                    Transform textTrans = standObject.transform.Find("Text");
                    if (textTrans == null)
                    {
                        GameObject textGO = new GameObject("Text");
                        textGO.transform.SetParent(standObject.transform, false);
                        textGO.transform.localPosition = new Vector3(0, 0.1f, -0.05f);
                        standText = textGO.AddComponent<TextMesh>();
                        standText.characterSize = 0.08f;
                        standText.fontSize = 24;
                        standText.alignment = TextAlignment.Center;
                        standText.anchor = TextAnchor.MiddleCenter;
                        standText.color = isLit ? new Color(1f, 0.95f, 0.7f) : new Color(0.9f, 0.8f, 0.5f);
                    }
                    else
                    {
                        standText = textTrans.GetComponent<TextMesh>();
                    }
                }

                if (standText != null)
                {
                    standText.text = num.ToString();
                    standText.color = isLit ? new Color(1f, 0.95f, 0.7f) : new Color(0.9f, 0.8f, 0.5f);
                    standText.gameObject.SetActive(true);
                }
            }
            else if (standText != null)
            {
                standText.gameObject.SetActive(false);
            }
        }
    }
}
