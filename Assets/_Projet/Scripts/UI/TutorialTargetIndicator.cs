using UnityEngine;
using VillaDelChef.Cooking;
using VillaDelChef.Farming;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Indicador animado y flotante que señala al jugador el objetivo exacto del tutorial en el mundo del juego.
    /// Resuelve la falta de orientación visual guiando con flecha rebotante y texto contextual.
    /// </summary>
    public class TutorialTargetIndicator : MonoBehaviour
    {
        public static TutorialTargetIndicator Instance { get; private set; }

        private Transform currentTarget;
        private Vector3 manualTargetPosition;
        private bool hasManualTarget;
        private SpriteRenderer arrowRenderer;
        private TextMesh labelTextMesh;
        private GameObject indicatorRoot;
        private float baseHeight = 1.6f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
                return;
            }

            BuildIndicatorVisuals();
            Hide();
        }

        private void BuildIndicatorVisuals()
        {
            indicatorRoot = new GameObject("TargetArrow_Root");
            indicatorRoot.transform.SetParent(transform, false);

            // Sprite de la flecha
            GameObject arrowObj = new GameObject("ArrowSprite");
            arrowObj.transform.SetParent(indicatorRoot.transform, false);
            arrowRenderer = arrowObj.AddComponent<SpriteRenderer>();
            arrowRenderer.sortingOrder = 120; // Sobre todos los muebles y personajes

            // Cargar sprite de flecha dorada
            Sprite arrowSprite = Resources.Load<Sprite>("UI/tutorial_pointer_arrow");
#if UNITY_EDITOR
            if (arrowSprite == null)
            {
                arrowSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/Icons/tutorial_pointer_arrow.png");
            }
#endif
            if (arrowSprite != null)
            {
                arrowRenderer.sprite = arrowSprite;
            }
            else
            {
                // Fallback procedimental
                Texture2D tex = new Texture2D(16, 24, TextureFormat.RGBA32, false);
                tex.filterMode = FilterMode.Point;
                for (int x = 0; x < 16; x++)
                    for (int y = 0; y < 24; y++)
                        tex.SetPixel(x, y, new Color(1f, 0.85f, 0.2f, 1f));
                tex.Apply();
                arrowRenderer.sprite = Sprite.Create(tex, new Rect(0, 0, 16, 24), new Vector2(0.5f, 0f), 32f);
            }

            // Etiqueta flotante "¡Toca Aquí!"
            GameObject labelObj = new GameObject("ArrowLabel");
            labelObj.transform.SetParent(indicatorRoot.transform, false);
            labelObj.transform.localPosition = new Vector3(0f, 0.9f, 0f);

            labelTextMesh = labelObj.AddComponent<TextMesh>();
            labelTextMesh.text = "¡TOCA AQUÍ!";
            labelTextMesh.fontSize = 32;
            // TextMesh multiplica characterSize por el tamaño de la fuente. 0.08
            // generaba letras de varios metros que cubrían todo el Game View.
            labelTextMesh.characterSize = 0.014f;
            labelTextMesh.alignment = TextAlignment.Center;
            labelTextMesh.anchor = TextAnchor.MiddleCenter;
            labelTextMesh.color = new Color(1f, 0.95f, 0.3f, 1f);

            var mr = labelObj.GetComponent<MeshRenderer>();
            if (mr != null) mr.sortingOrder = 121;
        }

        private void Update()
        {
            if (indicatorRoot == null || !indicatorRoot.activeSelf) return;

            Vector3 targetPos = Vector3.zero;
            if (currentTarget != null)
            {
                targetPos = currentTarget.position;
            }
            else if (hasManualTarget)
            {
                targetPos = manualTargetPosition;
            }
            else
            {
                Hide();
                return;
            }

            // Efecto de rebote armónico suave
            float bounce = Mathf.Sin(Time.time * 5.5f) * 0.18f;
            indicatorRoot.transform.position = targetPos + new Vector3(0f, baseHeight + bounce, 0f);

            // Efecto de pulso en la escala
            float scalePulse = 1f + Mathf.Sin(Time.time * 8f) * 0.06f;
            indicatorRoot.transform.localScale = new Vector3(scalePulse, scalePulse, 1f);
        }

        public void PointToTransform(Transform target, string label = "¡TOCA AQUÍ!", float height = 1.6f)
        {
            if (target == null) return;
            currentTarget = target;
            hasManualTarget = false;
            baseHeight = height;

            if (labelTextMesh != null) labelTextMesh.text = label;
            if (indicatorRoot != null) indicatorRoot.SetActive(true);
        }

        public void PointToPosition(Vector3 pos, string label = "¡TOCA AQUÍ!", float height = 1.6f)
        {
            currentTarget = null;
            manualTargetPosition = pos;
            hasManualTarget = true;
            baseHeight = height;

            if (labelTextMesh != null) labelTextMesh.text = label;
            if (indicatorRoot != null) indicatorRoot.SetActive(true);
        }

        public void Hide()
        {
            currentTarget = null;
            hasManualTarget = false;
            if (indicatorRoot != null) indicatorRoot.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>
        /// Busca automáticamente el objeto objetivo en el mundo según la etapa del tutorial.
        /// </summary>
        public void UpdateTargetForStep(VillaDelChef.Managers.TutorialStep step)
        {
            switch (step)
            {
                case VillaDelChef.Managers.TutorialStep.HarvestFirstCrop:
                    // Buscar la primera parcela de cultivo con cultivo o la primera en escena
                    var plots = FindObjectsByType<CropPlot>();
                    CropPlot targetPlot = null;
                    foreach (var p in plots)
                    {
                        if (p != null)
                        {
                            targetPlot = p;
                            break;
                        }
                    }
                    if (targetPlot != null)
                    {
                        PointToTransform(targetPlot.transform, "¡COSECHA!", 1.4f);
                    }
                    else
                    {
                        Hide();
                    }
                    break;

                case VillaDelChef.Managers.TutorialStep.CookFirstDish:
                    // Buscar la Cocina a Gas (CookingStation de tipo Cocina)
                    var stations = FindObjectsByType<CookingStation>();
                    CookingStation stove = null;
                    foreach (var s in stations)
                    {
                        if (s != null && s.stationType == StationType.Cocina)
                        {
                            stove = s;
                            break;
                        }
                    }
                    if (stove == null && stations.Length > 0) stove = stations[0];

                    if (stove != null)
                    {
                        PointToTransform(stove.transform, "¡A COCINAR!", 1.8f);
                    }
                    else
                    {
                        Hide();
                    }
                    break;

                case VillaDelChef.Managers.TutorialStep.ServeCustomer:
                    // Buscar el mostrador de entrega
                    var counter = FindAnyObjectByType<DeliveryCounter>();
                    if (counter != null)
                    {
                        PointToTransform(counter.transform, "¡DESPACHO!", 1.6f);
                    }
                    else
                    {
                        Hide();
                    }
                    break;

                case VillaDelChef.Managers.TutorialStep.ExplainMarketAndFarming:
                case VillaDelChef.Managers.TutorialStep.ExplainQuestsAndFinish:
                case VillaDelChef.Managers.TutorialStep.Completed:
                default:
                    Hide();
                    break;
            }
        }
    }
}
