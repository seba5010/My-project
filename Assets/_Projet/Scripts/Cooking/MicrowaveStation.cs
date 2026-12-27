using System.Collections;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Interaction;
using VillaDelChef.Managers;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.Cooking
{
    /// <summary>
    /// Estación de Microondas Digital para Villa del Chef.
    /// Permite descongelar ingredientes rápidamente (1-2s) y recalentar platillos fríos o congelados
    /// del refrigerador, devolviéndoles su temperatura óptima, volutas de vapor humeante y 100% de valor.
    /// </summary>
    public class MicrowaveStation : GridObject, IInteractable
    {
        public string InteractionPrompt => isOperating ? "Microondas Funcionando..." : "Usar Microondas (Calentar / Descongelar)";
        public bool CanInteract => true;

        [Header("Configuración de Estación")]
        public StationSO stationData;
        public SpriteRenderer stationRenderer;
        public Transform foodSpawnPoint;

        [Header("Efectos Audiovisuales")]
        public GameObject runningFX;
        public Color runningGlowColor = new Color(1f, 0.85f, 0.4f, 1f);

        [Header("Estado de Operación")]
        public bool isOperating = false;
        public float operationProgress = 0f;

        private ApplianceWorkstation adapter;
        private SpriteRenderer[] cachedRunningFXRenderers;
        private GameObject cachedRunningFXOwner;
        private bool? lastOperatingFXState;

        private void Awake()
        {
            adapter = ApplianceWorkstation.Ensure(this);
            if (stationRenderer == null)
            {
                stationRenderer = GetComponent<SpriteRenderer>();
            }
            EnsureRunningFXBehindStation();
        }

        /// <summary>
        /// R10: cualquier efecto luminoso opcional del microondas debe quedar detrás del mueble
        /// y con alpha suave para no opacar la estación ni los alimentos.
        /// </summary>
        public void EnsureRunningFXBehindStation()
        {
            if (runningFX == null) return;
            if (stationRenderer == null) stationRenderer = GetComponent<SpriteRenderer>();
            if (stationRenderer == null) return;

            int behindOrder = stationRenderer.sortingOrder - 1;
            if (cachedRunningFXRenderers == null || cachedRunningFXOwner != runningFX)
            {
                cachedRunningFXOwner = runningFX;
                cachedRunningFXRenderers = runningFX.GetComponentsInChildren<SpriteRenderer>(true);
            }
            for (int i = 0; i < cachedRunningFXRenderers.Length; i++)
            {
                var fxRenderer = cachedRunningFXRenderers[i];
                if (fxRenderer == null) continue;
                fxRenderer.sortingLayerID = stationRenderer.sortingLayerID;
                if (fxRenderer.sortingOrder >= stationRenderer.sortingOrder)
                    fxRenderer.sortingOrder = behindOrder;
                if (fxRenderer.color.a > 0.45f)
                    fxRenderer.color = new Color(fxRenderer.color.r, fxRenderer.color.g, fxRenderer.color.b, 0.35f);
            }
        }

        public void Interact()
        {
            OnInteract();
        }

        public void OnInteract()
        {
            if (VillaDelChef.StoryEpisodes.RecuerdosService.Instance != null &&
                VillaDelChef.StoryEpisodes.RecuerdosService.Instance.TryTriggerMicrowaveStoryReheat(this))
            {
                return;
            }
            ApplianceWorkstation.Ensure(this).Interact();
        }
        private void LateUpdate()
        {
            if (adapter == null && !TryGetComponent(out adapter)) return;
            isOperating=adapter.State==StationState.Cooking;
            operationProgress=isOperating&&adapter.Duration>0?Mathf.Clamp01(adapter.Elapsed/adapter.Duration):0;
            if (runningFX != null)
            {
                if (!lastOperatingFXState.HasValue || lastOperatingFXState.Value != isOperating)
                {
                    lastOperatingFXState = isOperating;
                    if (isOperating) EnsureRunningFXBehindStation();
                    if (runningFX.activeSelf != isOperating) runningFX.SetActive(isOperating);
                }
            }
        }
        private IEnumerator WaitForProcessing(ApplianceWorkstation adapter,string id,System.Action callback)
        {
            while(adapter!=null&&adapter.CurrentOperation?.id==id&&(adapter.State==StationState.Preparing||adapter.State==StationState.Cooking))yield return null;
            if(adapter!=null&&adapter.CurrentOperation?.id==id&&adapter.State==StationState.DishReady)callback?.Invoke();
        }


        /// <summary>
        /// Inicia un ciclo de calentamiento de platillo frío.
        /// </summary>
        public void StartReheatingRoutine(Save.StoredPreparedDishEntry dishEntry, System.Action onComplete = null)
        {
            if(dishEntry==null)return;
            var adapter=ApplianceWorkstation.Ensure(this);
            var op=adapter.Operations().Find(o=>o.storedDishID==dishEntry.storageID);
            if(op!=null&&adapter.RequestStart(op)&&onComplete!=null)StartCoroutine(WaitForProcessing(adapter,op.id,onComplete));
        }



        /// <summary>
        /// Inicia un ciclo de descongelamiento rápido de ingrediente.
        /// </summary>
        public void StartDefrostRoutine(string frozenIngredientID, System.Action onComplete = null)
        {
            var adapter=ApplianceWorkstation.Ensure(this);
            var op=adapter.Operations().Find(o=>o.kind==ApplianceOperationKind.Defrost&&o.input!=null&&o.input.ingredientID==frozenIngredientID);
            if(op!=null&&adapter.RequestStart(op)&&onComplete!=null)StartCoroutine(WaitForProcessing(adapter,op.id,onComplete));
        }


    }
}

