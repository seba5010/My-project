using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Crafting;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Preservation;
using VillaDelChef.Progression;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.Cooking
{
    // Adapts existing non-cooking backends to the exact same reference UI and actor command channel.
    public class ApplianceWorkstation : MonoBehaviour, IProductionFeedback
    {
        public static readonly List<ApplianceWorkstation> Active = new List<ApplianceWorkstation>();
        private GridObject _object;
        public GridObject Object { get => _object != null ? _object : (_object = GetComponent<GridObject>()); private set => _object = value; }
        public CraftingStation Craft {get;private set;}
        public KitchenActor TaskOwner {get;private set;}
        public int PreparationStep {get;private set;}
        public bool IsPreparingAtStation {get;private set;}
        private StationState state=StationState.Idle;
        private ApplianceOperation pending;
        private float elapsed,duration,nextStepTime;
        private long finishUtc;
        private bool completing;
        private StoredPreparedDishEntry preparedSnapshot;
        private GameObject outputVisual;
        private readonly Dictionary<string,RecipeSO> previews=new Dictionary<string,RecipeSO>();
        public bool IsFreezer
        {
            get
            {
                ColdStorageStation cold = Object.GetComponent<ColdStorageStation>();
                bool byStation = cold != null && cold.stationData != null && cold.stationData.stationType == StationType.Congelador;
                return byStation || Object.furnitureData != null && Object.furnitureData.furnitureID.Contains("congelador");
            }
        }
        public StationState State=>(state==StationState.Preparing||state==StationState.Cleaning)?state:Craft!=null?(Craft.currentState==CraftingState.Crafting?StationState.Cooking:Craft.currentState==CraftingState.ReadyToCollect?StationState.DishReady:Craft.currentState==CraftingState.Burnt?StationState.Burnt:StationState.Idle):state;
        public ApplianceOperation CurrentOperation
        {
            get {if(Craft!=null&&Craft.currentRecipe!=null&&(pending==null||pending.craft!=Craft.currentRecipe))pending=FromCraft(Craft.currentRecipe);return pending;}
        }
        public RecipeSO DisplayRecipe=>CurrentOperation!=null?Preview(CurrentOperation):null;
        public int PreparationStepCount=>(CurrentOperation?.requirements?.Count??0)+Mathf.Max(1,KitchenEquipment.Required(CurrentOperation?.craft?.requiredToolIDs,Action).Count);
        public float Elapsed=>Craft!=null?Craft.currentCraftTimer:elapsed;
        public float Duration=>Craft!=null?Craft.totalCraftTime:duration;
        public float GraceSeconds=>Craft!=null?Craft.GraceSeconds:0;
        public float ReadyAge=>Craft!=null?Craft.readyElapsed:0;
        public bool CanSpoil=>Craft!=null&&Craft.CanSpoil; // Only recipes explicitly authored for spoilage (e.g. toast).
        public ProductionAction Action=>CurrentOperation?.action??(Craft!=null?ProductionProfiles.ForCraft(Craft.stationType):ProductionAction.Store);
        public string FinalAction=>ProductionProfiles.Verb(Action);
        public bool BlocksBuilding=>State!=StationState.Idle||TaskOwner!=null;
        public string Title=>Craft!=null?Craft.stationName:Object.furnitureData!=null?Object.furnitureData.furnitureName:Object.GetComponent<WashStation>()!=null?"Fregadero":Object.GetComponent<MicrowaveStation>()!=null?"Microondas":IsFreezer?"Congelador":"Refrigerador";
        public Sprite ApplianceSprite {get{var sr=Object.GetComponent<SpriteRenderer>();return sr!=null?sr.sprite:Object.furnitureData?.shopIcon;}}

        public static ApplianceWorkstation Ensure(GridObject station)
        {
            if(station==null)return null;
            var result=station.GetComponent<ApplianceWorkstation>();if(result==null)result=station.gameObject.AddComponent<ApplianceWorkstation>();result.Object=station;result.Craft=station.GetComponent<CraftingStation>();return result;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]private static void ResetStatics()=>Active.Clear();
        private void Awake(){Object=GetComponent<GridObject>();Craft=GetComponent<CraftingStation>();if(GetComponent<KitchenStationView>()==null)gameObject.AddComponent<KitchenStationView>();}
        private void OnEnable(){if(!Active.Contains(this))Active.Add(this);}
        private void Start(){if(GetComponent<VillaDelChef.UIEnhancement.StationVFXObserver>()==null)gameObject.AddComponent<VillaDelChef.UIEnhancement.StationVFXObserver>();Restore();}
        private void OnDisable(){TaskOwner?.CancelTask();Active.Remove(this);}
        private void OnDestroy(){foreach(var p in previews.Values)if(p!=null)Destroy(p);}
        private void Update()
        {
            if(Craft!=null||state!=StationState.Cooking)return;
            elapsed+=Time.deltaTime;
            if(elapsed>=duration||DateTimeOffset.UtcNow.ToUnixTimeSeconds()>=finishUtc){state=StationState.DishReady;elapsed=duration;ShowOutput();SaveManager.Instance?.MarkDirty();}
        }
        public void Interact()
        {
            if(State==StationState.Idle)CookStationUI.Instance?.OpenForAppliance(this);
            else if(State==StationState.DishReady)CollectResult();
            else if(State==StationState.Burnt)KitchenActor.DefaultActor?.RequestApplianceClean(this);
            else FloatingTextManager.Instance?.Show(FinalAction+" · "+KitchenReferenceLayout.Duration(Mathf.Max(0,Duration-Elapsed)),Object.transform.position+Vector3.up,Color.yellow);
        }
        public static void OpenNearest(System.Predicate<ApplianceWorkstation> match)
        {
            ApplianceWorkstation best=null;float min=float.MaxValue;var actor=KitchenActor.DefaultActor;
            foreach(var a in Active)if(a!=null&&match(a)){float d=actor!=null?Vector2.Distance(actor.transform.position,a.transform.position):0;if(best==null||d<min){best=a;min=d;}}
            if(best!=null)best.Interact();else FloatingTextManager.Instance?.ShowWarning("Coloca el electrodoméstico correspondiente primero",actor!=null?actor.transform.position:Vector3.zero);
        }
        public List<ApplianceOperation> Operations()
        {
            var result=new List<ApplianceOperation>();
            var all=Resources.LoadAll<CraftingRecipeSO>("CraftingRecipes");
            foreach(var recipe in all)if(AcceptsCraft(recipe)&&ProductionRecipeValidation.Valid(recipe)&&recipe.availableInRecipeBook)result.Add(FromCraft(recipe));
            if(Craft!=null)return result;
            bool wash=Object.GetComponent<WashStation>()!=null,micro=Object.GetComponent<MicrowaveStation>()!=null,cold=Object.GetComponent<ColdStorageStation>()!=null;
            foreach(var ing in Resources.LoadAll<IngredientSO>("Ingredients"))
            {
                if(ing==null)continue;
                if(wash&&ing.washedVariant!=null&&ing.washedVariant!=ing&&!HasConversion(result,ing,ing.washedVariant))result.Add(Convert("wash",ing,ing.washedVariant,ApplianceOperationKind.Wash,ProductionAction.Wash,3));
                if((micro||cold&&IsFreezer)&&ing.preservationState==PreservationState.Congelado&&(ing.thawedVariant!=null||ing.previousStage!=null))result.Add(Convert("defrost",ing,ing.thawedVariant??ing.previousStage,ApplianceOperationKind.Defrost,ProductionAction.Defrost,micro?1.4f:8));
                if(cold&&IsFreezer&&ing.preservationState!=PreservationState.Congelado&&ing.frozenVariant!=null&&ing.frozenVariant!=ing&&!HasConversion(result,ing,ing.frozenVariant))result.Add(Convert("freeze",ing,ing.frozenVariant,ApplianceOperationKind.Freeze,ProductionAction.Freeze,8));
                if(cold&&InventoryManager.Instance!=null&&InventoryManager.Instance.GetItemCount(ing.ingredientID)>0)
                    result.Add(new ApplianceOperation{id="store:"+ing.ingredientID,name=(IsFreezer?"Congelar y guardar ":"Guardar en frío ")+ing.ingredientName,kind=ApplianceOperationKind.StoreIngredient,action=IsFreezer?ProductionAction.Freeze:ProductionAction.Store,input=ing,output=ing,frozen=IsFreezer,seconds=0,requirements=One(ing)});
            }
            var preservation=PreservationManager.Instance;
            if(cold&&preservation!=null)foreach(var e in preservation.GetColdStorageItems())
            {
                if(e==null||e.amount<1||e.isFrozen!=IsFreezer)continue;var ing=Resources.Load<IngredientSO>("Ingredients/"+e.itemID);if(ing==null)continue;
                result.Add(new ApplianceOperation{id="retrieve:"+e.itemID+":"+e.isFrozen,name="Retirar "+ing.ingredientName,kind=ApplianceOperationKind.RetrieveIngredient,action=ProductionAction.Retrieve,input=ing,output=ing,frozen=e.isFrozen,seconds=0});
            }
            if(micro&&preservation!=null)foreach(var e in preservation.GetStoredDishes())
            {
                var recipe=Resources.Load<RecipeSO>("Recipes/"+e.recipeID);if(recipe==null)continue;
                result.Add(new ApplianceOperation{id="reheat:"+e.storageID,name="Recalentar "+recipe.recipeName,kind=ApplianceOperationKind.ReheatDish,action=ProductionAction.Reheat,dishRecipe=recipe,storedDishID=e.storageID,seconds=2.2f});
            }
            if(cold&&DeliveryCounter.Instance!=null)foreach(var dish in DeliveryCounter.Instance.readyDishes)
            {
                if(dish==null||dish.isReserved||dish.recipeData==null)continue;
                result.Add(new ApplianceOperation{id="storeDish:"+dish.GetEntityId(),name="Guardar "+dish.recipeData.recipeName,kind=ApplianceOperationKind.StoreDish,action=ProductionAction.Store,dishRecipe=dish.recipeData,sourceDish=dish,frozen=IsFreezer,seconds=0});
            }
            return result;
        }
        public bool AcceptsCraft(CraftingRecipeSO recipe)
        {
            if(recipe==null)return false;
            if(Craft!=null)return recipe.requiredStation==Craft.stationType;
            return Object.GetComponent<WashStation>()!=null&&recipe.requiredStation==CraftingStationType.FregaderoLavado||
                Object.GetComponent<ColdStorageStation>()!=null&&IsFreezer&&recipe.requiredStation==CraftingStationType.CongeladorPreservacion;
        }
        private static bool HasConversion(List<ApplianceOperation> operations,IngredientSO input,IngredientSO output)
            =>operations.Exists(o=>o.output==output&&o.requirements!=null&&o.requirements.Count==1&&o.requirements[0].ingredient==input);
        private static List<IngredientRequirement> One(IngredientSO ing)=>new List<IngredientRequirement>{new IngredientRequirement{ingredient=ing,amount=1}};
        private static ApplianceOperation Convert(string prefix,IngredientSO input,IngredientSO output,ApplianceOperationKind kind,ProductionAction action,float time)=>new ApplianceOperation{id=prefix+":"+input.ingredientID,name=ProductionProfiles.Verb(action)+" "+input.ingredientName,kind=kind,action=action,input=input,output=output,seconds=time,level=Mathf.Max(input.unlockLevel,output.unlockLevel),requirements=One(input)};
        public static ApplianceOperation FromCraft(CraftingRecipeSO r)=>r==null?null:new ApplianceOperation{id="craft:"+r.craftID,name=r.recipeName,kind=ApplianceOperationKind.Craft,action=ProductionProfiles.ForCraft(r.requiredStation),craft=r,output=r.resultIngredient,dishRecipe=r.outputKind==CraftOutputKind.PreparedDish?r.resultDish:null,amount=r.resultAmount,level=r.requiredPlayerLevel,seconds=r.craftTimeSeconds,requirements=r.requiredIngredients};
        public RecipeSO Preview(ApplianceOperation op)
        {
            if(previews.TryGetValue(op.id,out var p))return p;
            p=ScriptableObject.CreateInstance<RecipeSO>();p.hideFlags=HideFlags.DontSave;p.recipeID=op.id;p.recipeName=op.name;p.icon=op.Icon;p.finishedDishSprite=op.Icon;p.requiredIngredients=op.requirements;p.requiredToolIDs=op.craft!=null?op.craft.requiredToolIDs:new List<string>();p.cookTimeSeconds=op.seconds;p.unlockLevel=op.level;p.canSpoilOnStation=false;previews.Add(op.id,p);return p;
        }
        public int Stars(ApplianceOperation op)=>op.kind==ApplianceOperationKind.Craft&&RecipeManager.Instance!=null?RecipeManager.Instance.GetMasteryStars(op.id):0;
        public bool Unlocked(ApplianceOperation op)=>(ProgressionManager.Instance!=null?ProgressionManager.Instance.CurrentLevel:SaveManager.Instance?.CurrentSave?.level??1)>=op.level;
        public bool Check(ApplianceOperation op,out string reason,bool starting=true)
        {
            reason="";
            if(op==null||starting&&(State!=StationState.Idle||completing))reason="Estación ocupada";
            else if(KitchenModuleRules.IsCountertop(Object.furnitureData)&&Object.SurfaceHost==null)reason="Coloca este aparato sobre un mesón";
            else if(!KitchenEquipment.Check(op.craft!=null?op.craft.requiredToolIDs:null,op.action,out reason)){}
            else if(!Unlocked(op))reason="Nivel insuficiente";
            else if(op.kind==ApplianceOperationKind.Craft&&(!AcceptsCraft(op.craft)||!ProductionRecipeValidation.Valid(op.craft)||!op.craft.availableInRecipeBook))reason="Receta incompatible o incompleta";
            else if(op.requirements==null||op.requirements.Count>0&&(InventoryManager.Instance==null||!InventoryManager.Instance.HasIngredients(op.requirements)))reason="Faltan ingredientes";
            else if(op.kind==ApplianceOperationKind.ReheatDish&&(PreservationManager.Instance==null||!PreservationManager.Instance.HasStoredDish(op.storedDishID)))reason="El plato ya no está guardado";
            else if(op.kind==ApplianceOperationKind.RetrieveIngredient&&(PreservationManager.Instance==null||!PreservationManager.Instance.HasColdItem(op.input.ingredientID,op.frozen,1)))reason="No queda stock en ese almacenamiento";
            else if(op.kind==ApplianceOperationKind.StoreDish&&(starting?(op.sourceDish==null||op.sourceDish.isReserved||DeliveryCounter.Instance==null||!DeliveryCounter.Instance.readyDishes.Contains(op.sourceDish)):TaskOwner==null||TaskOwner.CarriedDish!=op.sourceDish))reason="Plato reservado o no disponible";
            return reason.Length==0;
        }
        public bool RequestStart(ApplianceOperation op)=>KitchenActor.DefaultActor!=null&&KitchenActor.DefaultActor.RequestAppliance(this,op);
        public bool Reserve(KitchenActor actor,ApplianceOperation op)
        {
            if(actor==null||TaskOwner!=null||!Check(op,out _))return false;
            pending=op;TaskOwner=actor;state=StationState.Preparing;PreparationStep=0;IsPreparingAtStation=false;return true;
        }
        public void Arrive(KitchenActor actor){if(TaskOwner==actor)IsPreparingAtStation=true;}
        public void AdvancePreparation(int step){if(state==StationState.Preparing&&IsPreparingAtStation&&step==PreparationStep&&Time.time>=nextStepTime){PreparationStep++;nextStepTime=Time.time+0.4f;}}
        public bool Commit(KitchenActor actor)
        {
            if(TaskOwner!=actor||PreparationStep<PreparationStepCount||!Check(pending,out _,false))return false;
            var op=pending;state=StationState.Cooking;bool ok=false;
            if(op.kind==ApplianceOperationKind.Craft)ok=Craft!=null?Craft.StartCraftingImmediate(op.craft):InventoryManager.Instance!=null&&InventoryManager.Instance.ConsumeIngredients(op.requirements);
            else if(op.kind==ApplianceOperationKind.StoreIngredient)ok=PreservationManager.Instance!=null&&PreservationManager.Instance.StoreInColdStorage(op.input.ingredientID,1,op.frozen);
            else if(op.kind==ApplianceOperationKind.RetrieveIngredient)ok=PreservationManager.Instance!=null&&PreservationManager.Instance.RetrieveColdItemForProduction(op.input.ingredientID,op.frozen,1);
            else if(op.kind==ApplianceOperationKind.StoreDish)ok=actor.CommitStoreDish(op.frozen);
            else if(op.kind==ApplianceOperationKind.ReheatDish)ok=PreservationManager.Instance!=null&&PreservationManager.Instance.TryTakeStoredDishForProduction(op.storedDishID,out preparedSnapshot);
            else ok=InventoryManager.Instance!=null&&InventoryManager.Instance.ConsumeIngredients(op.requirements);
            if(!ok){state=StationState.Preparing;return false;}
            KitchenEquipment.RecordUse(op.craft!=null?op.craft.requiredToolIDs:null,op.action);
            if(op.action==ProductionAction.Wash)
            {
                WashStation wash = Object.GetComponent<WashStation>();
                if (wash != null) wash.PlayWashEffect();
            }
            IsPreparingAtStation=false;TaskOwner=null;
            if(op.kind==ApplianceOperationKind.StoreIngredient||op.kind==ApplianceOperationKind.RetrieveIngredient||op.kind==ApplianceOperationKind.StoreDish)Reset();
            else if(Craft==null){elapsed=0;duration=CookingRules.EffectiveCookTime(op.seconds,op.kind==ApplianceOperationKind.Craft?Stars(op):0);finishUtc=DateTimeOffset.UtcNow.ToUnixTimeSeconds()+(long)Mathf.Ceil(duration);}
            SaveManager.Instance?.MarkDirty();return true;
        }
        public void CollectResult(){if(KitchenActor.DefaultActor==null||!KitchenActor.DefaultActor.RequestApplianceCollect(this))FloatingTextManager.Instance?.ShowWarning("Personaje ocupado, ruta bloqueada o mesón lleno",transform.position+Vector3.up);}
        public bool ReserveCollection(KitchenActor actor){if(actor==null||TaskOwner!=null||State!=StationState.DishReady)return false;TaskOwner=actor;return true;}
        public bool CollectIngredient(KitchenActor actor)
        {
            var op=CurrentOperation;if(TaskOwner!=actor||State!=StationState.DishReady||op==null||op.IsDish||InventoryManager.Instance==null)return false;
            completing=true;
            try
            {
            bool ok;
            if(Craft!=null)ok=Craft.CollectCraftedItemImmediate();
            else
            {
                if(op.output==null)return false;Reset();InventoryManager.Instance.AddItem(op.output.ingredientID,op.amount);
                if(op.kind==ApplianceOperationKind.Craft)
                {
                    if(op.craft.experienceReward>0)ProgressionManager.Instance?.AddExperience(op.craft.experienceReward);
                    if(op.requirements.Count==1)
                    {
                        var kind=op.action==ProductionAction.Wash?ApplianceOperationKind.Wash:op.action==ProductionAction.Freeze?ApplianceOperationKind.Freeze:ApplianceOperationKind.Craft;
                        PreservationManager.Instance?.NotifyProductionOutput(kind,op.requirements[0].ingredient.ingredientID,op.output.ingredientID,op.amount,false);
                    }
                    Core.GameEvents.TriggerQuestProgressMade(QuestType.CraftItems,op.craft.craftID,op.amount);
                }
                else PreservationManager.Instance?.NotifyProductionOutput(op.kind,op.input!=null?op.input.ingredientID:"",op.output.ingredientID,op.amount);
                ok=true;
            }
            if(ok){RecipeManager.Instance?.RecordProductionBatch(op.id);Reset();}return ok;
            }
            finally{completing=false;}
        }
        public DishInstance TakeDish(KitchenActor actor)
        {
            var op=CurrentOperation;if(TaskOwner!=actor||State!=StationState.DishReady||op==null||!op.IsDish)return null;
            DishInstance dish;
            if(Craft!=null)dish=Craft.TakeCraftedDishImmediate();
            else
            {
                if(op.dishRecipe==null)return null;
                var snapshot=preparedSnapshot;var go=new GameObject("Reheated_"+op.dishRecipe.recipeID);go.transform.position=transform.position+Vector3.up*0.35f;
                dish=go.AddComponent<DishInstance>();dish.Setup(op.dishRecipe);
                if(snapshot!=null)dish.reheatCount=snapshot.reheatCount;
                if(snapshot!=null&&!string.IsNullOrEmpty(snapshot.appliedDressingID)){var dressing=Resources.Load<IngredientSO>("Ingredients/"+snapshot.appliedDressingID);if(dressing!=null)dish.ApplyDressing(dressing);dish.dressingTipBonus=snapshot.dressingTipBonus;}
                dish.ReheatDish();Core.GameEvents.TriggerDishReheated(op.dishRecipe,snapshot!=null&&snapshot.isFrozen);
            }
            if(dish!=null){dish.kitchenMasteryCredited=true;if(op.kind==ApplianceOperationKind.Craft)RecipeManager.Instance?.RecordProductionBatch(op.id);Reset();}return dish;
        }
        public bool ReserveCleaning(KitchenActor actor)
        {if(actor==null||TaskOwner!=null||State!=StationState.Burnt)return false;TaskOwner=actor;state=StationState.Cleaning;return true;}
        public bool FinishCleaning(KitchenActor actor)
        {if(TaskOwner!=actor||state!=StationState.Cleaning||Craft==null||!Craft.DiscardBurnt())return false;Reset();return true;}
        public void ReleaseTask(KitchenActor actor)
        {
            if(TaskOwner!=actor)return;TaskOwner=null;IsPreparingAtStation=false;
            if(state==StationState.Cleaning)state=StationState.Idle;
            if(state==StationState.Preparing){state=StationState.Idle;pending=null;PreparationStep=0;}
        }
        private void Reset(){state=StationState.Idle;pending=null;TaskOwner=null;IsPreparingAtStation=false;PreparationStep=0;elapsed=duration=0;finishUtc=0;preparedSnapshot=null;if(outputVisual!=null)Destroy(outputVisual);SaveManager.Instance?.MarkDirty();}
        private void ShowOutput(){if(outputVisual!=null||CurrentOperation?.Icon==null)return;outputVisual=new GameObject("ApplianceOutput");outputVisual.transform.SetParent(transform,true);outputVisual.transform.position=transform.position+Vector3.up*0.4f;var sr=outputVisual.AddComponent<SpriteRenderer>();sr.sprite=CurrentOperation.Icon;sr.sortingOrder=20;outputVisual.transform.localScale=DishInstance.ServingLocalScale(sr.sprite,outputVisual.transform.parent);}
        public static void PopulateSaveData(SaveData data)
        {
            if(data==null)return;string scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;if(Active.Count==0&&scene!="Restaurant"&&scene!="02_Restaurant")return;
            if(data.applianceJobs==null)data.applianceJobs=new List<ApplianceJobSaveEntry>();data.applianceJobs.Clear();
            foreach(var a in Active)
            {
                if(a==null||a.Craft!=null||a.pending==null||a.state==StationState.Idle||a.state==StationState.Preparing)continue;
                var op=a.pending;data.applianceJobs.Add(new ApplianceJobSaveEntry{instanceID=a.Object.instanceID,gridX=a.Object.gridPosition.x,gridY=a.Object.gridPosition.y,family=a.Object.GetType().Name,operationID=op.id,kind=(int)op.kind,action=(int)op.action,name=op.name,inputID=op.input!=null?op.input.ingredientID:"",outputID=op.output!=null?op.output.ingredientID:"",recipeID=op.dishRecipe!=null?op.dishRecipe.recipeID:"",amount=op.amount,totalSeconds=a.duration,finishUtc=a.finishUtc,isReady=a.state==StationState.DishReady,preparedDish=a.preparedSnapshot});
            }
        }
        private void Restore()
        {
            if(Craft!=null)return;var list=SaveManager.Instance?.CurrentSave?.applianceJobs;if(list==null)return;
            var e=list.Find(x=>(!string.IsNullOrEmpty(x.instanceID)?x.instanceID==Object.instanceID:x.gridX==Object.gridPosition.x&&x.gridY==Object.gridPosition.y)&&x.family==Object.GetType().Name);if(e==null)return;
            pending=new ApplianceOperation{id=e.operationID,name=e.name,kind=(ApplianceOperationKind)e.kind,action=(ProductionAction)e.action,input=Resources.Load<IngredientSO>("Ingredients/"+e.inputID),output=Resources.Load<IngredientSO>("Ingredients/"+e.outputID),dishRecipe=Resources.Load<RecipeSO>("Recipes/"+e.recipeID),amount=e.amount,seconds=e.totalSeconds};
            if(pending.kind==ApplianceOperationKind.Craft)
            {
                var recipe=System.Array.Find(Resources.LoadAll<CraftingRecipeSO>("CraftingRecipes"),r=>"craft:"+r.craftID==e.operationID);
                if(!AcceptsCraft(recipe)||!ProductionRecipeValidation.Valid(recipe)){Debug.LogError("Cannot restore appliance job: "+e.operationID,this);pending=null;return;}
                pending=FromCraft(recipe);
            }
            preparedSnapshot=e.preparedDish;duration=e.totalSeconds;finishUtc=e.finishUtc;elapsed=Mathf.Clamp(duration-(finishUtc-DateTimeOffset.UtcNow.ToUnixTimeSeconds()),0,duration);state=e.isReady||elapsed>=duration?StationState.DishReady:StationState.Cooking;if(state==StationState.DishReady)ShowOutput();
        }
    }
}
