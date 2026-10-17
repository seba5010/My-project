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

        private void Awake()
        {
            ApplianceWorkstation.Ensure(this);
            if (stationRenderer == null)
            {
                stationRenderer = GetComponent<SpriteRenderer>();
            }
        }

        public void Interact()
        {
            OnInteract();
        }

        public void OnInteract()=>ApplianceWorkstation.Ensure(this).Interact();
        private void LateUpdate()
        {
            var adapter=GetComponent<ApplianceWorkstation>();if(adapter==null)return;
            isOperating=adapter.State==StationState.Cooking;
            operationProgress=isOperating&&adapter.Duration>0?Mathf.Clamp01(adapter.Elapsed/adapter.Duration):0;
            if(runningFX!=null)runningFX.SetActive(isOperating);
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

