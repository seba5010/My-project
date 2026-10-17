using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Cooking;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.ScriptableObjects;
using K = VillaDelChef.UI.KitchenReferenceLayout;

namespace VillaDelChef.UI
{
    public class CookStationUI : MonoBehaviour
    {
        private static CookStationUI _instance;
        public static CookStationUI Instance { get { if(_instance==null)_instance=Object.FindAnyObjectByType<CookStationUI>(FindObjectsInactive.Include);return _instance;} }
        // Preserve serialized fields used by existing scenes/editor tooling. Runtime view replaces their old layout.
        public GameObject panelRoot;
        public Text stationTitleText;
        public Transform recipeListContainer;
        public GameObject recipeCardPrefab;
        public Button closeButton;
        private GameObject view;
        private RectTransform artboard;
        private Transform ingredients;
        private Transform recipeDetail;
        private Transform guide;
        private Text guideText;
        private Transform stripContent;
        private ScrollRect strip;
        private Button start;
        private Text startLabel;
        private Text clock;
        private Text selectionText;
        private Image stationImage;
        private Image dishImage;
        private Image portrait;
        private Transform portraitFallback;
        private CookingStation targetStation;
        private ApplianceWorkstation targetAppliance;
        private readonly Dictionary<RecipeSO,ApplianceOperation> operations=new Dictionary<RecipeSO,ApplianceOperation>();
        private RecipeSO selectedRecipe;
        private readonly List<RecipeSO> recipes=new List<RecipeSO>();
        private int selectedIndex;
        private bool refreshPending;
        private readonly List<KitchenReferenceGraphic> recipeHalos=new List<KitchenReferenceGraphic>();

        private void Awake(){if(_instance==null)_instance=this;else if(_instance!=this)Destroy(this);}
        private void OnEnable(){Core.GameEvents.OnInventoryUpdated+=StockChanged;Core.GameEvents.OnLevelUp+=LevelChanged;Core.GameEvents.OnColdStorageUpdated+=ColdChanged;}
        private void OnDisable(){Core.GameEvents.OnInventoryUpdated-=StockChanged;Core.GameEvents.OnLevelUp-=LevelChanged;Core.GameEvents.OnColdStorageUpdated-=ColdChanged;if(view!=null)view.SetActive(false);}
        private void OnDestroy(){if(view!=null)Destroy(view);if(_instance==this)_instance=null;}
        private void StockChanged(string id,int amount)=>refreshPending=true;
        private void LevelChanged(int level)=>refreshPending=true;
        private void ColdChanged()=>refreshPending=true;
        private void Start()
        {
            EnsureLayoutIntegrity();
            Close();
        }
        public void EnsureLayoutIntegrity()
        {
            if (Application.isPlaying && view == null) BuildReferenceView();
            if (view != null && targetStation == null && targetAppliance == null) view.SetActive(false);
        }
        private void BuildReferenceView()
        {
            var legacy = panelRoot;
            try
            {
                // The new Canvas is independent so a hidden old dialog cannot disable it through a CanvasGroup.
                view = new GameObject("CookingReferenceOverlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                var canvas = view.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 1900;
                var scaler = view.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1350, 727); scaler.matchWidthOrHeight = 0.5f;
                var shade = K.Shape(view.transform, "RestaurantDim", 0, 0, 1, 1, KitchenGlyph.Rounded, new Color(0, 0, 0, 0.55f));
                var shadeRect = shade.rectTransform; shadeRect.anchorMin = Vector2.zero; shadeRect.anchorMax = Vector2.one; shadeRect.offsetMin = shadeRect.offsetMax = Vector2.zero; shade.raycastTarget = true; shade.radius = 0;
                artboard = K.Rect(view.transform, "ReferenceComposition", 0, 0, 1350, 727); artboard.anchorMin = artboard.anchorMax = new Vector2(0.5f, 0.5f); artboard.anchoredPosition = Vector2.zero;
                BuildHeader(); BuildGuide();
                ingredients = K.Rect(artboard, "IngredientsLeft", 675, 363.5f, 1350, 727);
                // The existing station sprite is shown behind the large finished dish, as in the capture.
                K.Shape(artboard, "ApplianceShadow", 660, 466, 350, 58, KitchenGlyph.Disc, new Color(0, 0, 0, 0.3f));
                stationImage = K.Image(artboard, "SelectedAppliance", 667, 395, 385, 290, null);
                dishImage = K.Image(artboard, "LargeFinishedDish", 652, 327, 370, 225, null);
                var output = K.Shape(artboard, "OutputArrow", 888, 375, 90, 54, KitchenGlyph.Arrow, new Color(0.67f, 0.86f, 0.94f), new Color(0.33f, 0.57f, 0.7f)); output.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(2, -3);
                recipeDetail = K.Rect(artboard, "MasteryAndRewardsRight", 675, 363.5f, 1350, 727);
                var down = K.Shape(artboard, "StartArrow", 710, 446, 94, 48, KitchenGlyph.Arrow, K.Gold, new Color(1, 0.67f, 0.12f)); down.rectTransform.localRotation = Quaternion.Euler(0, 0, -90);
                K.Shape(artboard, "ClockDarkRim", 496, 516, 86, 86, KitchenGlyph.Disc, new Color(0.16f, 0.19f, 0.2f));
                K.Shape(artboard, "ClockSilverRim", 496, 516, 76, 76, KitchenGlyph.Disc, new Color(0.94f, 0.98f, 0.97f));
                K.Shape(artboard, "ClockFace", 496, 516, 65, 65, KitchenGlyph.Disc, new Color(0.23f, 0.52f, 0.68f), new Color(0.03f, 0.17f, 0.31f));
                var hand = K.Shape(artboard, "ClockHand1", 496, 504, 3, 25, KitchenGlyph.Rounded, Color.white); hand.radius = 0;
                K.Shape(artboard, "ClockHand2", 504, 516, 18, 3, KitchenGlyph.Rounded, Color.white).radius = 0;
                clock = K.Text(artboard, "CookDuration", 496, 550, 132, 30, "", 22, new Color(0.76f, 0.92f, 1));
                K.Shape(artboard, "StartGoldRim", 718, 516, 361, 83, KitchenGlyph.Rounded, K.Gold, new Color(0.92f, 0.65f, 0.12f)).radius = 22;
                K.Shape(artboard, "StartLightRim", 718, 513, 344, 66, KitchenGlyph.Rounded, new Color(0.93f, 1, 0.57f)).radius = 17;
                start = K.Button(artboard, "StartRecipe", 718, 514, 332, 58, "", BeginSelected, new Color(0.77f, 0.94f, 0.4f), new Color(0.52f, 0.76f, 0.25f));
                startLabel = K.Text(start.transform, "StartLabel", 166, 29, 316, 54, "¡Comenzar!", 38, new Color(0.25f, 0.39f, 0.1f), false);
                K.Button(artboard, "ChooseChef", 610, 583, 175, 33, "Chef", () => SelectActor(false), new Color(0.96f, 0.94f, 0.8f), new Color(0.73f, 0.72f, 0.59f));
                K.Button(artboard, "ChooseHelper", 802, 583, 175, 33, "Ayudante", () => SelectActor(true), new Color(0.96f, 0.94f, 0.8f), new Color(0.73f, 0.72f, 0.59f));
                selectionText = K.Text(artboard, "ActorSelection", 710, 611, 470, 25, "", 15, K.Cream);
                BuildRecipeStrip();
                if (legacy != null)
                {
                    if (legacy == gameObject || transform.IsChildOf(legacy.transform))
                    {
                        var group = legacy.GetComponent<CanvasGroup>();
                        if (group == null) group = legacy.AddComponent<CanvasGroup>();
                        group.alpha = 0; group.blocksRaycasts = false; group.interactable = false;
                    }
                    else legacy.SetActive(false);
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[CookStationUI] Error al inicializar panel de cocina: {ex}", this);
            }
            finally
            {
                panelRoot = view;
                if (view != null) view.SetActive(false);
            }
        }
        private void BuildHeader()
        {
            K.Shape(artboard,"GrillHeaderShadow",654,65,746,110,KitchenGlyph.Rounded,new Color(0.12f,0.1f,0.09f)).radius=8;
            K.Shape(artboard,"CopperHeaderFrame",650,57,740,103,KitchenGlyph.Rounded,new Color(0.8f,0.59f,0.43f),new Color(0.36f,0.23f,0.17f)).radius=7;
            K.Shape(artboard,"DarkGrillInterior",650,57,708,78,KitchenGlyph.Rounded,new Color(0.19f,0.18f,0.17f),new Color(0.36f,0.33f,0.29f)).radius=0;
            for(int i=0;i<14;i++)K.Shape(artboard,"GrillBar_"+i,312+i*51,57,18,81,KitchenGlyph.Rounded,new Color(0.7f,0.71f,0.66f),new Color(0.25f,0.26f,0.25f)).radius=0;
            stationTitleText=K.Text(artboard,"StationName",650,61,670,70,"",46,K.Cream);
            closeButton=K.CircleButton(artboard,"CloseRecipeBook",1018,33,62,Close,new Color(0.62f,0.63f,0.56f));
            K.Text(closeButton.transform,"CloseX",31,30,50,50,"×",42,new Color(0.4f,0.41f,0.34f),false);
        }
        private void BuildGuide()
        {
            guide=K.Rect(artboard,"Guide",675,363.5f,1350,727);
            K.Shape(guide,"SpeechShadow",1070,178,490,137,KitchenGlyph.Rounded,new Color(0.13f,0.24f,0.27f)).radius=22;
            K.Shape(guide,"SpeechPaper",1067,172,485,132,KitchenGlyph.Rounded,new Color(0.94f,0.99f,1),new Color(0.8f,0.91f,0.93f)).radius=20;
            var tail=K.Shape(guide,"SpeechTail",809,193,44,39,KitchenGlyph.Arrow,new Color(0.86f,0.94f,0.95f));tail.rectTransform.localRotation=Quaternion.Euler(0,0,180);
            guideText=K.Text(guide,"GuideWords",1067,172,445,104,"Elige una receta. Luego prepara sus ingredientes sobre la estación.",23,new Color(0.18f,0.34f,0.39f),false);
            K.Shape(guide,"PortraitRim",755,162,117,117,KitchenGlyph.Disc,new Color(0.99f,0.95f,0.77f));
            var disc=K.Shape(guide,"PortraitMask",755,162,102,102,KitchenGlyph.Disc,new Color(0.3f,0.46f,0.44f));
            if (disc.gameObject.GetComponent<CanvasRenderer>() == null) disc.gameObject.AddComponent<CanvasRenderer>();
            var mask=disc.gameObject.AddComponent<Mask>();mask.showMaskGraphic=true;
            portrait=K.Image(disc.transform,"Portrait",51,51,102,102,null);
            portraitFallback=K.Text(disc.transform,"PortraitFallback",51,51,96,72,"Chef",22,K.Cream).transform;
        }
        private void BuildRecipeStrip()
        {
            var viewport=K.Rect(artboard,"DishCarousel",675,671,1190,112);
            viewport.gameObject.AddComponent<RectMask2D>();
            var catcher=viewport.gameObject.AddComponent<Image>();catcher.color=new Color(0,0,0,0.001f);
            strip=viewport.gameObject.AddComponent<ScrollRect>();strip.horizontal=true;strip.vertical=false;strip.movementType=ScrollRect.MovementType.Clamped;
            var content=K.Rect(viewport,"Content",0,0,1190,112);content.anchorMin=content.anchorMax=new Vector2(0,1);content.pivot=new Vector2(0,1);content.anchoredPosition=Vector2.zero;
            strip.content=content;strip.viewport=viewport;stripContent=content;recipeListContainer=content;
            K.Button(artboard,"PreviousRecipes",35,672,50,64,"‹",()=>Page(-1),new Color(0.33f,0.34f,0.3f,0.75f),new Color(0.15f,0.17f,0.17f,0.75f));
            K.Button(artboard,"NextRecipes",1315,672,50,64,"›",()=>Page(1),new Color(0.33f,0.34f,0.3f,0.75f),new Color(0.15f,0.17f,0.17f,0.75f));
        }
        private void Page(int direction){if(strip!=null)strip.horizontalNormalizedPosition=Mathf.Clamp01(strip.horizontalNormalizedPosition+direction*0.35f);}
        public void OpenForStation(CookingStation station)
        {
            if(station==null||station.currentState!=StationState.Idle)return;
            gameObject.SetActive(true);EnsureLayoutIntegrity();targetStation=station;targetAppliance=null;operations.Clear();
            stationTitleText.text=station.stationData!=null?station.stationData.stationName:station.stationType.ToString();
            Sprite appliance=station.stationData!=null?(station.stationData.spriteFront!=null?station.stationData.spriteFront:station.stationData.icon):null;
            if(appliance==null){var renderer=station.GetComponent<SpriteRenderer>();if(renderer!=null)appliance=renderer.sprite;}
            stationImage.sprite=appliance;stationImage.enabled=appliance!=null;
            recipes.Clear();if(RecipeManager.Instance!=null)recipes.AddRange(RecipeManager.Instance.allRecipes.FindAll(r=>r!=null&&ProductionProfiles.CanCook(station.stationType,r.requiredStation)));
            selectedIndex=recipes.FindIndex(r=>RecipeManager.Instance.IsRecipeUnlocked(r.recipeID));if(selectedIndex<0)selectedIndex=0;
            selectedRecipe=recipes.Count>0?recipes[selectedIndex]:null;
            BuildStripItems(appliance);RenderSelectedRecipe();view.SetActive(true);FitToSafeArea();UpdatePortrait();
        }
        public void OpenForAppliance(ApplianceWorkstation appliance)
        {
            if(appliance==null||appliance.State!=StationState.Idle)return;
            gameObject.SetActive(true);EnsureLayoutIntegrity();targetStation=null;targetAppliance=appliance;operations.Clear();recipes.Clear();
            stationTitleText.text=appliance.Title;stationImage.sprite=appliance.ApplianceSprite;stationImage.enabled=stationImage.sprite!=null;
            // The adapter catalog is already filtered by exact backend, station type and transformation direction.
            foreach(var op in appliance.Operations()){var recipe=appliance.Preview(op);operations[recipe]=op;recipes.Add(recipe);}
            selectedIndex=recipes.FindIndex(Unlocked);if(selectedIndex<0)selectedIndex=0;selectedRecipe=recipes.Count>0?recipes[selectedIndex]:null;
            BuildStripItems(appliance.ApplianceSprite);RenderSelectedRecipe();view.SetActive(true);FitToSafeArea();UpdatePortrait();
        }
        private bool Unlocked(RecipeSO recipe)=>targetAppliance!=null&&operations.TryGetValue(recipe,out var op)?targetAppliance.Unlocked(op):RecipeManager.Instance!=null&&RecipeManager.Instance.IsRecipeUnlocked(recipe.recipeID);
        private int Stars(RecipeSO recipe)=>targetAppliance!=null&&operations.TryGetValue(recipe,out var op)?targetAppliance.Stars(op):RecipeManager.Instance!=null?RecipeManager.Instance.GetMasteryStars(recipe.recipeID):0;
        private float TimeFor(RecipeSO recipe)=>CookingRules.EffectiveCookTime(recipe.cookTimeSeconds,Stars(recipe));
        public void Close(){if(view!=null)view.SetActive(false);targetStation=null;targetAppliance=null;selectedRecipe=null;operations.Clear();}
        private void Update()
        {
            if(targetStation==null&&targetAppliance==null||view==null||!view.activeSelf)return;
            if(targetAppliance!=null?targetAppliance.State!=StationState.Idle:targetStation.currentState!=StationState.Idle){Close();return;}
            FitToSafeArea();
            if(refreshPending)
            {
                refreshPending=false;
                if(targetAppliance!=null)
                {
                    string selectedID=selectedRecipe!=null?selectedRecipe.recipeID:"";
                    var target=targetAppliance;OpenForAppliance(target);
                    int index=recipes.FindIndex(r=>r.recipeID==selectedID);
                    if(index>=0){selectedIndex=index;selectedRecipe=recipes[index];}
                }
                RenderSelectedRecipe();
            }
            var actor=KitchenActor.DefaultActor;selectionText.text=actor!=null?$"{actor.Role} seleccionado · {actor.Status}":"Selecciona chef o ayudante";
        }
        private void FitToSafeArea()
        {
            var canvasRect=view.GetComponent<RectTransform>();
            float pixelsPerUnit=Screen.height/Mathf.Max(1,canvasRect.rect.height);
            Rect safe=Screen.safeArea;float w=safe.width/Mathf.Max(0.001f,pixelsPerUnit),h=safe.height/Mathf.Max(0.001f,pixelsPerUnit);
            float scale=Mathf.Min(w/1350f,h/727f);artboard.localScale=Vector3.one*scale;
            artboard.anchoredPosition=(safe.center-new Vector2(Screen.width,Screen.height)*0.5f)/Mathf.Max(0.001f,pixelsPerUnit);
        }
        private void SelectActor(bool helper)
        {
            foreach(var actor in KitchenActor.ActiveActors)
                if(actor!=null&&(actor.GetComponent<Workers.WorkerController>()!=null)==helper){actor.Select();return;}
            if(targetStation!=null||targetAppliance!=null)FloatingTextManager.Instance?.ShowWarning("No hay ayudante contratado",(targetAppliance!=null?targetAppliance.transform.position:targetStation.transform.position)+Vector3.up);
        }
        private void UpdatePortrait()
        {
            var save=Save.SaveManager.Instance?.CurrentSave;
            string id=save!=null?save.selectedHelperCharacterID:"";
            if(string.IsNullOrEmpty(id)&&save!=null)id=save.selectedPlayerCharacterID;
            var character=!string.IsNullOrEmpty(id)?Resources.Load<CharacterSO>("Characters/"+id):null;
            portrait.sprite=character!=null?character.portrait:null;portrait.enabled=portrait.sprite!=null;
            portraitFallback.gameObject.SetActive(portrait.sprite==null);
        }
        private void BuildStripItems(Sprite appliance)
        {
            K.Clear(stripContent);recipeHalos.Clear();
            ((RectTransform)stripContent).sizeDelta=new Vector2(Mathf.Max(1190,recipes.Count*184),112);
            for(int i=0;i<recipes.Count;i++)
            {
                int index=i;var recipe=recipes[i];float x=92+i*184;
                var tile=K.Rect(stripContent,"Recipe_"+recipe.recipeID,x,56,180,110);
                var halo=K.Shape(tile,"SelectedHalo",90,55,150,66,KitchenGlyph.Disc,new Color(0.77f,1,0.31f,0.35f));recipeHalos.Add(halo);
                K.Image(tile,"ApplianceMotif",90,73,60,54,appliance).color=new Color(0.3f,0.3f,0.3f,0.7f);
                K.Image(tile,"Dish",90,44,138,85,recipe.finishedDishSprite!=null?recipe.finishedDishSprite:recipe.icon);
                var hit=tile.gameObject.AddComponent<Image>();hit.color=Color.clear;
                var button=tile.gameObject.AddComponent<Button>();button.targetGraphic=hit;button.onClick.AddListener(()=>{selectedIndex=index;selectedRecipe=recipes[index];RenderSelectedRecipe();});
                bool unlocked=Unlocked(recipe);
                string duration=K.Duration(TimeFor(recipe));
                K.Shape(tile,"TinyClock",29,96,18,18,KitchenGlyph.Disc,new Color(0.7f,0.88f,0.96f));
                K.Shape(tile,"TinyClockFace",29,96,13,13,KitchenGlyph.Disc,new Color(0.08f,0.27f,0.4f));
                K.Shape(tile,"TinyClockHand",29,93,1.6f,7,KitchenGlyph.Rounded,Color.white).radius=0;
                K.Text(tile,"Duration",102,96,146,26,unlocked?duration:$"Nivel {recipe.unlockLevel}",19,new Color(0.75f,0.91f,0.98f));
            }
            strip.horizontalNormalizedPosition=0;
        }
        private void RenderSelectedRecipe()
        {
            K.Clear(ingredients);K.Clear(recipeDetail);
            for(int i=0;i<recipeHalos.Count;i++)recipeHalos[i].gameObject.SetActive(i==selectedIndex);
            if(selectedRecipe==null){dishImage.enabled=false;start.interactable=false;startLabel.text="Sin recetas";clock.text="";return;}
            var recipe=selectedRecipe;guideText.text=$"Vamos a preparar {recipe.recipeName}. Revisa los ingredientes y toca ¡Comenzar!";dishImage.sprite=recipe.finishedDishSprite!=null?recipe.finishedDishSprite:recipe.icon;dishImage.enabled=dishImage.sprite!=null;
            int count=recipe.requiredIngredients!=null?recipe.requiredIngredients.Count:0;
            // Scroll keeps every ingredient reachable without compressing circles into illegible dots.
            var viewport=K.Rect(ingredients,"IngredientViewport",245,326,400,330);viewport.gameObject.AddComponent<RectMask2D>();
            var catcher=viewport.gameObject.AddComponent<Image>();catcher.color=new Color(0,0,0,0.001f);
            var scroller=viewport.gameObject.AddComponent<ScrollRect>();scroller.horizontal=false;scroller.vertical=true;scroller.movementType=ScrollRect.MovementType.Clamped;
            var content=K.Rect(viewport,"IngredientContent",0,0,400,Mathf.Max(330,count*154));content.pivot=new Vector2(0,1);content.anchoredPosition=Vector2.zero;scroller.viewport=viewport;scroller.content=content;
            for(int i=0;i<count;i++)
            {
                var req=recipe.requiredIngredients[i];if(req==null||req.ingredient==null)continue;
                int stock=InventoryManager.Instance!=null?InventoryManager.Instance.GetItemCount(req.ingredient.ingredientID):0;bool enough=stock>=req.amount;
                float y=80+i*154;
                var circle=K.CircleButton(content,"Ingredient_"+i,117,y,140,()=>ShowIngredient(req),enough?new Color(0.48f,0.76f,0.18f):new Color(0.85f,0.32f,0.24f));circle.transition=Selectable.Transition.None;
                K.Image(circle.transform,"IngredientIcon",70,70,112,112,req.ingredient.icon);
                K.Text(content,"Quantity_"+i,248,y+49,112,45,$"{stock}/{req.amount}",32,enough?new Color(0.59f,0.9f,0.26f):new Color(1,0.58f,0.42f));
                K.Text(content,"IngredientName_"+i,117,y+80,220,26,req.ingredient.ingredientName,16,K.Cream);
                if(enough)K.Shape(content,"Check_"+i,188,y+35,51,51,KitchenGlyph.Check,new Color(0.5f,0.85f,0.17f));
                var arrow=K.Shape(content,"IngredientArrow_"+i,320,y+4,160,47,KitchenGlyph.Arrow,new Color(0.67f,0.84f,0.92f),new Color(0.34f,0.56f,0.68f));
                arrow.rectTransform.localRotation=Quaternion.Euler(0,0,count<=2?(i==0?-22:12):0);
            }
            if(count>2)K.Text(ingredients,"MoreIngredients",220,506,350,27,$"{count} ingredientes · Desliza para ver todos",15,K.Cream);
            K.Text(recipeDetail,"RecipeName",1100,268,350,60,recipe.recipeName,30,K.Cream);
            int stars=Stars(recipe);
            ApplianceOperation selectedOperation=null;if(targetAppliance!=null)operations.TryGetValue(recipe,out selectedOperation);
            bool hasMastery=selectedOperation==null||selectedOperation.kind==ApplianceOperationKind.Craft;
            for(int i=0;i<(hasMastery?3:0);i++)
            {
                K.Shape(recipeDetail,"StarRim_"+i,1038+i*62,318,58,58,KitchenGlyph.Star,new Color(0.61f,0.62f,0.58f));
                K.Shape(recipeDetail,"Star_"+i,1038+i*62,318,45,45,KitchenGlyph.Star,i<stars?K.Gold:new Color(0.2f,0.23f,0.22f));
            }
            int batches=hasMastery&&RecipeManager.Instance!=null?RecipeManager.Instance.GetCompletedBatches(recipe.recipeID):0;
            string mastery=!hasMastery?ProductionProfiles.Verb(selectedOperation.action):stars>=3?"¡Receta dominada!":$"{(targetAppliance!=null?"Elabora y recoge":"Cocina y entrega")} {Mathf.Max(0,CookingRules.NextMasteryGoal(batches)-batches)} veces más para la próxima estrella";
            K.Text(recipeDetail,"MasteryProgress",1100,374,330,70,mastery,21,new Color(1,0.88f,0.48f));
            K.Shape(recipeDetail,"ServingsPlate",991,435,37,15,KitchenGlyph.Disc,Color.white);
            K.Text(recipeDetail,"Servings",1117,435,250,35,selectedOperation!=null?$"{selectedOperation.amount} · {selectedOperation.Destination}":recipe.outputIngredient!=null?$"{recipe.outputAmount} · Inventario de insumos":"1 plato por tanda",selectedOperation!=null?17:22,K.Cream);
            K.Shape(recipeDetail,"Coin",990,475,28,28,KitchenGlyph.Disc,K.Gold,new Color(0.85f,0.55f,0.12f));
            K.Text(recipeDetail,"SaleReward",1117,475,250,35,selectedOperation!=null?(selectedOperation.craft!=null?$"+{selectedOperation.craft.experienceReward} XP":"Transferencia sin energía"):recipe.outputIngredient!=null?$"+{recipe.experienceReward} XP":$"${recipe.sellPrice:N0}",selectedOperation!=null?18:24,new Color(1,0.88f,0.47f));
            K.Text(recipeDetail,"Efficiency",1100,517,305,30,hasMastery?$"Maestría: elaboración −{stars*5}%":"Conservación / almacenamiento",17,K.Cream);
            clock.text=recipe.cookTimeSeconds<=0?"Acción directa":K.Duration(TimeFor(recipe));
            string reason="Sin operación disponible";
            bool canCook=targetAppliance!=null?selectedOperation!=null&&targetAppliance.Check(selectedOperation,out reason):targetStation!=null&&targetStation.CanCook(recipe,out reason);start.interactable=canCook;
            startLabel.text=canCook?"¡Comenzar!":!Unlocked(recipe)?$"Nivel {recipe.unlockLevel}":reason;
            startLabel.fontSize=canCook?38:24;
        }
        private void ShowIngredient(IngredientRequirement req)
        {
            if(req?.ingredient==null)return;
            int stock=InventoryManager.Instance!=null?InventoryManager.Instance.GetItemCount(req.ingredient.ingredientID):0;
            guideText.text=stock>=req.amount?$"{req.ingredient.ingredientName}: tienes {stock} y necesitas {req.amount}. ¡Todo listo!":$"Te faltan {req.amount-stock} de {req.ingredient.ingredientName}. Consíguelos en tus cultivos o proveedores antes de comenzar.";
        }
        private void BeginSelected(){if(selectedRecipe==null)return;if(targetAppliance!=null){if(operations.TryGetValue(selectedRecipe,out var op)&&targetAppliance.RequestStart(op))Close();}else if(targetStation!=null&&targetStation.StartCooking(selectedRecipe))Close();}
    }
}
