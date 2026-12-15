using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Building;
using VillaDelChef.Cooking;
using VillaDelChef.ScriptableObjects;
using K = VillaDelChef.UI.KitchenReferenceLayout;

namespace VillaDelChef.UI
{
    // Capture 2: floating circles in an arc, current step highlighted by a large gold arrow.
    // There is no rectangular recipe panel above the appliance.
    public class KitchenStationView : MonoBehaviour
    {
        private IProductionFeedback station;
        private GameObject root;
        private RectTransform board;
        private Transform steps;
        private RectTransform pointer;
        private Text caption;
        private Text stateText;
        private Text timerText;
        private Button dishAction;
        private Image dishIcon;
        private KitchenReferenceGraphic progressRing;
        private Transform clockGroup;
        private Transform roleButtons;
        private Transform cancel;
        private RecipeSO builtRecipe;
        private int builtPage=-1;
        private readonly List<Button> stepButtons=new List<Button>();
        private readonly List<CanvasGroup> stepGroups=new List<CanvasGroup>();
        private readonly List<KitchenReferenceGraphic> stepRings=new List<KitchenReferenceGraphic>();
        private readonly List<KitchenReferenceGraphic> checks=new List<KitchenReferenceGraphic>();
        private readonly List<int> stepIndices=new List<int>();
        private bool lastPrep;

        private void Awake()
        {
            CookingStation cooking = GetComponent<CookingStation>();
            if (cooking != null)
            {
                station = cooking;
                return;
            }
            ApplianceWorkstation appliance = GetComponent<ApplianceWorkstation>();
            station = appliance != null ? (IProductionFeedback)appliance : null;
        }
        private void Start(){Build();}
        private void OnDisable(){if(root!=null)root.SetActive(false);}
        private void OnDestroy(){if(root!=null)Destroy(root);}
        private void Build()
        {
            root=new GameObject("StationActionBubbles",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster));
            var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;canvas.sortingOrder=120;canvas.worldCamera=VillaDelChef.Core.MainCameraCache.Get();
            board=root.GetComponent<RectTransform>();board.sizeDelta=new Vector2(460,210);
            steps=K.Rect(board,"PreparationSteps",230,105,460,210);
            pointer=K.Shape(board,"ActiveStepPointer",230,30,72,37,KitchenGlyph.Arrow,K.Gold,new Color(1,0.61f,0.07f)).rectTransform;pointer.localRotation=Quaternion.Euler(0,0,-90);
            caption=K.Text(board,"ActiveStepLabel",230,163,440,40,"",18,K.Cream);
            stateText=K.Text(board,"TaskState",230,200,440,27,"",15,K.Cream);
            dishAction=K.CircleButton(board,"ReadyOrSpoiledDish",230,100,98,()=>{if(station.State==StationState.DishReady)station.CollectResult();else station.Interact();},K.Green);
            dishIcon=K.Image(dishAction.transform,"Dish",49,49,77,77,null);
            clockGroup=K.Rect(board,"ClockGroup",230,100,98,98);
            K.Shape(clockGroup,"SilverClockRim",49,49,88,88,KitchenGlyph.Disc,new Color(0.93f,0.98f,0.98f));
            K.Shape(clockGroup,"BlueClockFace",49,49,76,76,KitchenGlyph.Disc,new Color(0.22f,0.5f,0.65f),new Color(0.03f,0.17f,0.28f));
            K.Shape(clockGroup,"MinuteHand",49,36,3,27,KitchenGlyph.Rounded,Color.white).radius=0;
            K.Shape(clockGroup,"HourHand",60,49,23,3,KitchenGlyph.Rounded,Color.white).radius=0;
            progressRing=K.Shape(clockGroup,"CountdownRing",49,49,96,96,KitchenGlyph.Ring,K.Gold);progressRing.thickness=5;
            timerText=K.Text(clockGroup,"Countdown",49,104,160,31,"",22,new Color(0.77f,0.93f,1));
            roleButtons=K.Rect(board,"RoleChoices",230,191,270,31);
            K.Button(roleButtons,"Chef",65,15,124,30,"Chef",()=>SelectRole(false),new Color(0.99f,0.97f,0.83f),new Color(0.77f,0.78f,0.65f));
            K.Button(roleButtons,"Helper",205,15,124,30,"Ayudante",()=>SelectRole(true),new Color(0.99f,0.97f,0.83f),new Color(0.77f,0.78f,0.65f));
            cancel=K.Button(board,"CancelPreparation",435,33,32,32,"×",()=>station.TaskOwner?.CancelTask(),new Color(0.95f,0.94f,0.81f),new Color(0.67f,0.69f,0.6f)).transform;
            root.SetActive(false);
        }
        private void RebuildSteps()
        {
            K.Clear(steps);stepButtons.Clear();stepGroups.Clear();stepRings.Clear();checks.Clear();stepIndices.Clear();
            builtRecipe=station.DisplayRecipe;builtPage=station.PreparationStep/5;
            int first=builtPage*5,count=Mathf.Min(5,station.PreparationStepCount-first);
            float gap=count<=3?102:86;
            for(int i=0;i<count;i++)
            {
                int index=first+i;float x=230+(i-(count-1)*0.5f)*gap;
                // End bubbles sit a little lower, like the arc seen above the grill in the reference.
                float y=93+Mathf.Abs(i-(count-1)*0.5f)*13;
                var button=K.CircleButton(steps,"Step_"+index,x,y,74,()=>station.AdvancePreparation(index),new Color(0.69f,0.7f,0.62f));
                button.transition=Selectable.Transition.None;
                var group=button.gameObject.AddComponent<CanvasGroup>();stepGroups.Add(group);
                stepButtons.Add(button);stepIndices.Add(index);stepRings.Add(button.targetGraphic as KitchenReferenceGraphic);
                var reqs=builtRecipe!=null?builtRecipe.requiredIngredients:null;
                if(reqs!=null&&index<reqs.Count&&reqs[index]!=null&&reqs[index].ingredient!=null)
                    K.Image(button.transform,"Ingredient",37,37,55,55,reqs[index].ingredient.icon);
                else
                {
                    var sprite=KitchenEquipment.ToolSprite(builtRecipe,station.Action,station.Object.rotationDegrees,index-(reqs!=null?reqs.Count:0));
                    if(sprite!=null)K.Image(button.transform,"Tool",37,37,56,56,sprite);
                    else {var tool=K.Shape(button.transform,"FinalSpatula",37,37,24,48,ActionGlyph(station.Action),new Color(0.87f,0.82f,0.63f),new Color(0.53f,0.35f,0.18f));tool.rectTransform.localRotation=Quaternion.Euler(0,0,-35);}
                }
                var check=K.Shape(button.transform,"CompletedCheck",60,59,31,31,KitchenGlyph.Check,new Color(0.47f,0.8f,0.16f));checks.Add(check);
            }
        }
        private static KitchenGlyph ActionGlyph(ProductionAction a)
        {
            switch(a){case ProductionAction.Whisk:return KitchenGlyph.Whisk;case ProductionAction.Blend:return KitchenGlyph.Jug;
            case ProductionAction.Grind:case ProductionAction.Press:return KitchenGlyph.Gear;case ProductionAction.Knead:return KitchenGlyph.RollingPin;
            case ProductionAction.Wash:return KitchenGlyph.Drop;case ProductionAction.Freeze:case ProductionAction.Chill:return KitchenGlyph.Snowflake;
            case ProductionAction.Brew:return KitchenGlyph.Cup;default:return KitchenGlyph.Spatula;}
        }
        private void SelectRole(bool helper)
        {
            foreach(var actor in KitchenActor.ActiveActors)
                if(actor!=null&&(actor.GetComponent<Workers.WorkerController>()!=null)==helper){actor.Select();return;}
            FloatingTextManager.Instance?.ShowWarning("No hay ayudante contratado",station.Object.transform.position+Vector3.up);
        }
        private void LateUpdate()
        {
            if(root==null||station==null)return;
            // Autonomous workers never expose the player's manual ingredient buttons.
            bool isWorkerPreparing=station.State==StationState.Preparing && station.TaskOwner!=null &&
                station.TaskOwner.GetComponent<VillaDelChef.Workers.WorkerController>()!=null;
            bool visible=!isWorkerPreparing && station.State!=StationState.Idle &&
                (BuildManager.Instance==null||!BuildManager.Instance.isBuildMode);
            root.SetActive(visible);if(!visible)return;
            var camera=VillaDelChef.Core.MainCameraCache.Get();
            root.GetComponent<Canvas>().worldCamera=camera;
            float scale=camera!=null?camera.orthographicSize*2f/Mathf.Max(360,Screen.height):0.01f;
            // Fit the arc on narrow devices instead of letting the last bubble be clipped.
            scale*=Mathf.Min(1f,Mathf.Max(1,Screen.width-16)/460f);
            board.localScale=Vector3.one*scale;
            board.position=station.Object.transform.position+Vector3.up*(0.65f+board.rect.height*scale*0.5f);
            if(camera!=null)
            {
                var screen=camera.WorldToScreenPoint(board.position);
                float pixelScale=scale*Screen.height/(camera.orthographicSize*2f);
                Vector2 half=board.rect.size*pixelScale/2;
                Rect safe=Screen.safeArea;
                screen.x=Mathf.Clamp(screen.x,safe.xMin+half.x+4,Mathf.Max(safe.xMin+half.x+4,safe.xMax-half.x-4));
                screen.y=Mathf.Clamp(screen.y,safe.yMin+half.y+4,Mathf.Max(safe.yMin+half.y+4,safe.yMax-half.y-4));
                board.position=camera.ScreenToWorldPoint(screen);
            }
            bool prep=station.State==StationState.Preparing,ready=station.State==StationState.DishReady,burnt=station.State==StationState.Burnt;
            steps.gameObject.SetActive(prep);cancel.gameObject.SetActive(prep);
            dishAction.gameObject.SetActive(ready||burnt);clockGroup.gameObject.SetActive(!prep&&!ready&&!burnt);
            roleButtons.gameObject.SetActive(ready||burnt);
            pointer.gameObject.SetActive(prep||ready);
            stateText.gameObject.SetActive(prep);
            if(prep)
            {
                if(!lastPrep||builtRecipe!=station.DisplayRecipe||builtPage!=station.PreparationStep/5)RebuildSteps();
                for(int i=0;i<stepButtons.Count;i++)
                {
                    int index=stepIndices[i];bool active=index==station.PreparationStep,complete=index<station.PreparationStep;
                    stepButtons[i].interactable=active&&station.IsPreparingAtStation;
                    stepGroups[i].alpha=active||complete?1f:0.5f;checks[i].gameObject.SetActive(complete);
                    var ring=stepRings[i];ring.color=ring.lowerColor=active?K.Gold:complete?K.Green:new Color(0.68f,0.7f,0.64f);ring.SetVerticesDirty();
                    stepButtons[i].transform.localScale=Vector3.one*(active?1.15f:0.88f);
                    if(active)pointer.anchoredPosition=new Vector2(stepButtons[i].GetComponent<RectTransform>().anchoredPosition.x,-27+Mathf.Sin(Time.unscaledTime*4f)*5);
                }
                var reqs=station.DisplayRecipe?.requiredIngredients;
                int current=station.PreparationStep;
                string step=station.FinalAction;
                if(reqs!=null&&current<reqs.Count&&reqs[current]?.ingredient!=null)step=$"{reqs[current].ingredient.ingredientName} ×{reqs[current].amount}";
                caption.text=step;
                stateText.text=station.IsPreparingAtStation?$"Toca el círculo iluminado · Paso {Mathf.Min(current+1,station.PreparationStepCount)}/{station.PreparationStepCount}":$"{station.TaskOwner?.Role ?? "Chef"} en camino…";
            }
            else if(ready||burnt)
            {
                dishIcon.sprite=station.DisplayRecipe!=null?(station.DisplayRecipe.finishedDishSprite!=null?station.DisplayRecipe.finishedDishSprite:station.DisplayRecipe.icon):null;dishIcon.enabled=dishIcon.sprite!=null;
                dishIcon.color=burnt?new Color(0.23f,0.19f,0.16f):Color.white;
                var rim=dishAction.targetGraphic as KitchenReferenceGraphic;rim.color=rim.lowerColor=burnt?new Color(0.9f,0.31f,0.19f):K.Green;rim.SetVerticesDirty();
                dishAction.interactable=station.TaskOwner==null;
                pointer.anchoredPosition=new Vector2(230,-25+Mathf.Sin(Time.unscaledTime*4f)*5);
                caption.text=burnt?"Se estropeó · Toca para limpiar":station.TaskOwner!=null?$"{station.TaskOwner.Role} viene a retirarlo":station.CanSpoil?$"¡Listo! Retirar en {K.Duration(Mathf.Max(0,station.GraceSeconds-station.ReadyAge))}":station is ApplianceWorkstation appliance?"¡Listo! Retirar · "+appliance.CurrentOperation?.Destination:station.DisplayRecipe?.outputIngredient!=null?"¡Listo! Retirar al inventario":"¡Listo! Toca para llevar al mesón";
            }
            else
            {
                caption.text=station.State==StationState.Cleaning?"Limpiando…":"";
                timerText.text=station.State==StationState.Cooking?K.Duration(Mathf.Max(0,station.Duration-station.Elapsed)):"2 s";
                progressRing.ringFill=station.Duration>0?Mathf.Clamp01(station.Elapsed/station.Duration):0;progressRing.SetVerticesDirty();
            }
            lastPrep=prep;
        }
    }
}
