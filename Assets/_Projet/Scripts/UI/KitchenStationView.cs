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
        /// <summary>
        /// Capa de la interfaz del restaurante. Los personajes llegan a 125 junto a la pared sur de la cocina
        /// (ver PlayerController.GetDepthSortingOrder): con menos que eso se dibujan sobre los botones.
        /// </summary>
        public const int HudSortingOrder = 140;

        private IProductionFeedback station;
        private GameObject root;
        private RectTransform board;
        private Transform steps;
        private RectTransform pointer;
        private Text caption;
        private Text stateText;
        private Image captionBg;
        private Image stateTextBg;
        private Text timerText;
        private Button dishAction;
        private Button chefBtn;
        private Button helperBtn;
        private Image dishIcon;
        private Image clockDish; // lo que se está cocinando, dentro del reloj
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
        private Canvas rootCanvas;
        private float nextStationLookup;
        private (string name, int amount) ingredientKey;
        private (int step, int count) promptKey;
        private string ingredientLabel, stepPrompt;
        private int lastSeconds = -1, lastGrace = -1;
        private string graceLabel, destination, destinationLabel;
        private static readonly List<KitchenStationView> views = new List<KitchenStationView>();
        private static readonly List<Rect> busy = new List<Rect>();
        private Vector3 _lastClampCamPos;
        private float _lastClampCamOrtho = -1f;

        private static bool SetTextIfChanged(Text label, string value)
        {
            if (label == null || label.text == value) return false;
            label.text = value;
            return true;
        }

        private static void SetTextWithPlaque(Text label, Image bg, string value)
        {
            if (label == null) return;
            bool textChanged = SetTextIfChanged(label, value);
            if (bg == null) return;
            bool show = !string.IsNullOrEmpty(value) && label.gameObject.activeInHierarchy;
            bool visibilityChanged = bg.gameObject.activeSelf != show;
            if (visibilityChanged) bg.gameObject.SetActive(show);
            if (show && (textChanged || visibilityChanged))
            {
                float w = Mathf.Clamp(label.preferredWidth + 24f, 80f, 450f);
                var rt = bg.rectTransform;
                if (!Mathf.Approximately(rt.sizeDelta.x, w))
                    rt.sizeDelta = new Vector2(w, rt.sizeDelta.y);
            }
        }

        /// <summary>True mientras la estación muestra sus propios controles o flechas en pantalla.</summary>
        public bool HasVisibleControls =>
            root != null && root.activeInHierarchy &&
            ((steps != null && steps.gameObject.activeInHierarchy) ||
             (pointer != null && pointer.gameObject.activeInHierarchy) ||
             (dishAction != null && dishAction.gameObject.activeInHierarchy) ||
             (clockGroup != null && clockGroup.gameObject.activeInHierarchy));
        private Vector3 _lastClampStationPos;
        private int _lastClampScreenW = -1;
        private int _lastClampScreenH = -1;
        private Rect _lastClampSafeArea;
        private Rect _lastClampBar;
        private Camera _lastClampCamera;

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
        private void OnEnable(){if(!views.Contains(this))views.Add(this);}
        private void OnDisable(){views.Remove(this);if(root!=null && root.activeSelf)root.SetActive(false);}
        private void OnDestroy()
        {
            if (root == null) return;
            if (Application.isPlaying) Destroy(root);
            else DestroyImmediate(root);
        }
        private void Build()
        {
            lastSeconds = -1;
            root=new GameObject("StationActionBubbles",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster));
            rootCanvas=root.GetComponent<Canvas>();
            var canvas=rootCanvas;canvas.renderMode=RenderMode.WorldSpace;canvas.sortingOrder=HudSortingOrder+20;canvas.worldCamera=VillaDelChef.Core.MainCameraCache.Get();
            board=root.GetComponent<RectTransform>();board.sizeDelta=new Vector2(460,250);
            steps=K.Rect(board,"PreparationSteps",230,135,460,210);
            pointer=K.Shape(board,"ActiveStepPointer",230,66,72,37,KitchenGlyph.Arrow,K.Gold,new Color(1,0.61f,0.07f)).rectTransform;pointer.localRotation=Quaternion.Euler(0,0,-90);
            stateTextBg=CreateLabelPlaque(board,"TaskState_Bg",230,14,28);
            stateText=K.Text(board,"TaskState",230,14,440,26,"",15,K.Cream);
            captionBg=CreateLabelPlaque(board,"ActiveStepLabel_Bg",230,42,32);
            caption=K.Text(board,"ActiveStepLabel",230,42,440,32,"",18,K.Cream);
            dishAction=K.CircleButton(board,"ReadyOrSpoiledDish",230,135,98,()=>{if(station.State==StationState.DishReady)station.CollectResult();else station.Interact();},K.Green);
            dishIcon=K.Image(dishAction.transform,"Dish",49,49,77,77,null);
            clockGroup=K.Rect(board,"ClockGroup",230,135,98,98);
            K.Shape(clockGroup,"SilverClockRim",49,49,88,88,KitchenGlyph.Disc,new Color(0.93f,0.98f,0.98f));
            K.Shape(clockGroup,"BlueClockFace",49,49,76,76,KitchenGlyph.Disc,new Color(0.22f,0.5f,0.65f),new Color(0.03f,0.17f,0.28f));
            clockDish=K.Image(clockGroup,"CookingDish",49,49,62,62,null);
            progressRing=K.Shape(clockGroup,"CountdownRing",49,49,96,96,KitchenGlyph.Ring,K.Gold);progressRing.thickness=5;
            timerText=K.Text(clockGroup,"Countdown",49,104,160,31,"",22,new Color(0.77f,0.93f,1));
            roleButtons=K.Rect(board,"RoleChoices",230,224,270,48);
            chefBtn=K.Button(roleButtons,"Chef",65,24,124,48,"Chef",()=>SelectRole(false),new Color(0.99f,0.97f,0.83f),new Color(0.77f,0.78f,0.65f));
            AddTouchHitZone(chefBtn,124f,48f);
            helperBtn=K.Button(roleButtons,"Helper",205,24,124,48,"Ayudante",()=>SelectRole(true),new Color(0.99f,0.97f,0.83f),new Color(0.77f,0.78f,0.65f));
            AddTouchHitZone(helperBtn,124f,48f);
            cancel=K.Button(board,"CancelPreparation",435,33,48,48,"×",()=>{ if (station.TaskOwner is var kitchenActorRef && kitchenActorRef != null) kitchenActorRef.CancelTask(); },new Color(0.95f,0.94f,0.81f),new Color(0.67f,0.69f,0.6f)).transform;
            cancel.SetAsLastSibling();
            root.SetActive(false);
        }

        private static Image CreateLabelPlaque(Transform parent, string name, float x, float y, float h)
        {
            var rt = K.Rect(parent, name, x, y, 200, h);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice");
            if (img.sprite != null) img.type = Image.Type.Sliced;
            img.color = new Color(0.08f, 0.05f, 0.03f, 0.80f);
            img.raycastTarget = false;
            rt.gameObject.SetActive(false);
            return img;
        }
        private static void AddTouchHitZone(Button button,float width,float height)
        {
            if(button==null)return;
            button.GetComponentInChildren<Text>(true).fontSize = 19;
            var hitGo=new GameObject("TouchHitZone",typeof(RectTransform),typeof(Image));
            hitGo.transform.SetParent(button.transform,false);
            var rt=hitGo.GetComponent<RectTransform>();
            rt.anchorMin=new Vector2(0.5f,0.5f);rt.anchorMax=new Vector2(0.5f,0.5f);rt.pivot=new Vector2(0.5f,0.5f);
            rt.anchoredPosition=Vector2.zero;rt.sizeDelta=new Vector2(width,height);
            var img=hitGo.GetComponent<Image>();img.color=new Color(0f,0f,0f,0f);img.raycastTarget=true;
            hitGo.transform.SetAsFirstSibling();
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
                button.navigation = new Navigation { mode = Navigation.Mode.None };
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
            if (FloatingTextManager.Instance is var floatingTextManagerRef && floatingTextManagerRef != null) floatingTextManagerRef.ShowWarning("No hay ayudante contratado",station.Object.transform.position+Vector3.up);
        }
        private void LayoutDishResult(bool showResult)
        {
            if (board.sizeDelta.y == 250f) return;
            board.sizeDelta = new Vector2(460, 250f);
            _lastClampCamera = null;
        }

        /// <summary>Sube la guía sobre la franja de ingredientes que faltan cuando se tapan.</summary>
        public static float AvoidBar(Vector2 center, Vector2 half, Rect bar, float top)
        {
            bool overlaps = bar.height > 0f && center.x + half.x > bar.xMin && center.x - half.x < bar.xMax &&
                center.y + half.y > bar.yMin && center.y - half.y < bar.yMax;
            return overlaps ? Mathf.Min(bar.yMax + half.y + 6f, Mathf.Max(center.y, top - half.y)) : center.y;
        }

        private static float LeftOf(Vector2 center, Vector2 half, Rect area)
        {
            bool overlaps = center.x + half.x > area.xMin && center.y + half.y > area.yMin && center.y - half.y < area.yMax;
            return overlaps ? Mathf.Min(center.x, area.xMin - half.x - 6f) : center.x;
        }

        /// <summary>Corre la guía a la izquierda de las comandas y del objetivo para que no los tape.</summary>
        private static float AvoidNotes(Vector2 center, Vector2 half, float min)
        {
            var notes = TableOrderNotesUI.Instance;
            var goal = QuestHUDTrackerUI.Instance;
            if (notes != null && notes.TryGetScreenRect(out Rect area)) center.x = LeftOf(center, half, area);
            if (goal != null && TableOrderNotesUI.TryGetScreenRect(goal.trackerCard, float.MaxValue, out area)) center.x = LeftOf(center, half, area);
            return Mathf.Max(min, center.x);
        }

        /// <summary>
        /// Corre la guía de ingredientes lo menos posible (izquierda, derecha o arriba) para que el reloj o el
        /// plato listo de otra estación no tape el círculo que hay que tocar. Si no cabe, la deja donde está.
        /// </summary>
        /// <param name="content">Zona útil de la guía, medida desde su centro.</param>
        /// <param name="centers">Zona donde puede quedar el centro sin salirse de la pantalla.</param>
        public static Vector2 AvoidStations(Vector2 center, Rect content, List<Rect> areas, Rect centers)
        {
            const float gap = 6f;
            if (IsFree(center, content, areas)) return center;
            Vector2 best = center;
            float shortest = float.MaxValue;
            foreach (Rect area in areas)
                for (int side = 0; side < 3; side++)
                {
                    Vector2 option = center;
                    if (side == 0) option.x = area.xMin - gap - content.xMax;
                    else if (side == 1) option.x = area.xMax + gap - content.xMin;
                    else option.y = area.yMax + gap - content.yMin;
                    float distance = (option - center).magnitude;
                    if (distance >= shortest || side == 2 && option.y < center.y ||
                        option.x < centers.xMin || option.x > centers.xMax || option.y > centers.yMax ||
                        !IsFree(option, content, areas)) continue;
                    shortest = distance;
                    best = option;
                }
            return best;
        }

        private static bool IsFree(Vector2 center, Rect content, List<Rect> areas)
        {
            content.position += center;
            foreach (Rect area in areas) if (content.Overlaps(area)) return false;
            return true;
        }

        /// <summary>Relojes y platos listos de las demás estaciones, en píxeles.</summary>
        private void FindBusyStations()
        {
            busy.Clear();
            foreach (var view in views)
            {
                if (view == null || view == this || view.root == null || !view.root.activeSelf) continue;
                if (TableOrderNotesUI.TryGetScreenRect(view.clockGroup as RectTransform, float.MaxValue, out Rect area))
                {
                    area.yMin -= area.height * 0.22f; // los segundos van debajo del reloj
                    busy.Add(area);
                }
                if (TableOrderNotesUI.TryGetScreenRect(view.dishAction.transform as RectTransform, float.MaxValue, out area)) busy.Add(area);
                if (TableOrderNotesUI.TryGetScreenRect(view.roleButtons as RectTransform, float.MaxValue, out area)) busy.Add(area);
            }
        }

        private void LateUpdate()
        {
            if(root==null)return;
            // La interfaz no usa el operador de nulidad de Unity al destruir el componente.
            if ((station as UnityEngine.Object) == null)
            {
                if (root.activeSelf) root.SetActive(false);
                _lastClampCamera = null;
                if (Time.unscaledTime < nextStationLookup) return;
                station = GetComponent<IProductionFeedback>();
                nextStationLookup = station == null ? Time.unscaledTime + 1f : 0f;
                lastPrep = false;
            }
            if (station == null || station.Object == null)
            {
                if (root.activeSelf) root.SetActive(false);
                _lastClampCamera = null;
                return;
            }
            // Autonomous workers never expose the player's manual ingredient buttons.
            bool isWorkerPreparing=station.State==StationState.Preparing && station.TaskOwner!=null &&
                station.TaskOwner.IsHelper;
            bool visible=!isWorkerPreparing && station.State!=StationState.Idle &&
                (BuildManager.Instance==null||!BuildManager.Instance.isBuildMode);
            if (root.activeSelf != visible) root.SetActive(visible);
            if (!visible) { _lastClampCamera = null; return; }
            var camera=VillaDelChef.Core.MainCameraCache.Get();
            if(rootCanvas==null)rootCanvas=root.GetComponent<Canvas>();
            if(rootCanvas!=null && rootCanvas.worldCamera != camera)rootCanvas.worldCamera=camera;
            LayoutDishResult(station.State == StationState.DishReady || station.State == StationState.Burnt);
            Vector3 stationPos = station.Object.transform.position;
            Vector3 camPos = camera != null ? camera.transform.position : Vector3.zero;
            float camOrtho = camera != null ? camera.orthographicSize : 0f;
            Rect safe = Screen.safeArea;
            // La guía queda debajo de la barra superior; el margen es para la flecha, que asoma por arriba.
            safe.yMax = Mathf.Max(safe.yMin + 1f, Mathf.Min(safe.yMax, Screen.height - RestaurantHUDPresentation.HeaderPixels - 14f));
            Rect bar = MissingIngredientsBarUI.VisibleArea();
            // Mientras se prepara se recalcula siempre: otra estación puede empezar o terminar sin mover la cámara.
            bool preparing = station.State == StationState.Preparing;
            if (preparing || lastPrep || _lastClampCamera != camera || _lastClampStationPos != stationPos ||
                _lastClampCamPos != camPos || !Mathf.Approximately(_lastClampCamOrtho, camOrtho) ||
                _lastClampScreenW != Screen.width || _lastClampScreenH != Screen.height || _lastClampSafeArea != safe ||
                _lastClampBar != bar)
            {
                _lastClampCamera = camera;
                _lastClampStationPos = stationPos;
                _lastClampCamPos = camPos;
                _lastClampCamOrtho = camOrtho;
                _lastClampScreenW = Screen.width;
                _lastClampScreenH = Screen.height;
                _lastClampSafeArea = safe;
                _lastClampBar = bar;

                float scale=camera!=null?camOrtho*2f/Mathf.Max(360,Screen.height):0.01f;
                // Fit the arc on narrow devices instead of letting the last bubble be clipped.
                scale*=Mathf.Min(1f,Mathf.Max(1,Screen.width-16)/460f);
                board.localScale=Vector3.one*scale;
                board.position=stationPos+Vector3.up*(0.65f+board.rect.height*scale*0.5f);
                if(camera!=null)
                {
                    var screen=camera.WorldToScreenPoint(board.position);
                    float pixelScale=scale*Screen.height/(camOrtho*2f);
                    Vector2 half=board.rect.size*pixelScale/2;
                    screen.x=Mathf.Clamp(screen.x,safe.xMin+half.x+4,Mathf.Max(safe.xMin+half.x+4,safe.xMax-half.x-4));
                    screen.y=Mathf.Clamp(screen.y,safe.yMin+half.y+4,Mathf.Max(safe.yMin+half.y+4,safe.yMax-half.y-4));
                    screen.y=AvoidBar(screen,half,bar,safe.yMax-4);
                    screen.x=AvoidNotes(screen,half,safe.xMin+half.x+4);
                    if (preparing)
                    {
                        FindBusyStations();
                        int shown = Mathf.Clamp(station.PreparationStepCount - station.PreparationStep / 5 * 5, 1, 5);
                        // Mitad del arco de círculos; el mínimo es lo que ocupa el texto de abajo.
                        float reach = Mathf.Max(130f, (shown - 1) * 0.5f * (shown <= 3 ? 102 : 86) + 43f) * pixelScale;
                        var content = Rect.MinMaxRect(-reach, -95f * pixelScale, reach, 57f * pixelScale);
                        var centers = Rect.MinMaxRect(safe.xMin + half.x + 4, 0f, safe.xMax - half.x - 4, safe.yMax - half.y - 4);
                        Vector2 free = AvoidStations(screen, content, busy, centers);
                        // Esquivar el reloj no puede volver a tapar las comandas, el objetivo ni la franja de compras.
                        if (AvoidNotes(free, half, centers.xMin) == free.x && AvoidBar(free, half, bar, safe.yMax - 4) == free.y)
                        {
                            screen.x = free.x;
                            screen.y = free.y;
                        }
                    }
                    board.position=camera.ScreenToWorldPoint(screen);
                }
            }
            bool prep=station.State==StationState.Preparing,ready=station.State==StationState.DishReady,burnt=station.State==StationState.Burnt;
            steps.gameObject.SetActive(prep);cancel.gameObject.SetActive(prep);
            dishAction.gameObject.SetActive(ready||burnt);clockGroup.gameObject.SetActive(!prep&&!ready&&!burnt);
            roleButtons.gameObject.SetActive(ready||burnt);
            if (ready || burnt)
            {
                bool hasHelper = HasHiredHelper();
                if (helperBtn != null && helperBtn.gameObject.activeSelf != hasHelper)
                    helperBtn.gameObject.SetActive(hasHelper);
                if (chefBtn != null)
                {
                    var chefRT = (RectTransform)chefBtn.transform;
                    Vector2 targetPos = new Vector2(hasHelper ? 65f : 135f, -24f);
                    if (chefRT.anchoredPosition != targetPos) chefRT.anchoredPosition = targetPos;
                }
            }
            bool canAdvance = prep && station.CanAdvancePreparation && station.PreparationStep < station.PreparationStepCount;
            pointer.gameObject.SetActive(canAdvance || ready);
            stateText.gameObject.SetActive(prep);
            if (!prep && stateTextBg != null && stateTextBg.gameObject.activeSelf) stateTextBg.gameObject.SetActive(false);
            if(prep)
            {
                if(!lastPrep||builtRecipe!=station.DisplayRecipe||builtPage!=station.PreparationStep/5)RebuildSteps();
                for(int i=0;i<stepButtons.Count;i++)
                {
                    int index=stepIndices[i];bool active=canAdvance && index==station.PreparationStep,complete=index<station.PreparationStep;
                    stepButtons[i].interactable = active;
                    if (active && !UIInputFocusGuard.KitchenBlocksInput && Time.timeScale > 0 &&
                        (HelperIntroDialogUI.Instance == null || !HelperIntroDialogUI.Instance.IsModalVisible) &&
                        !UIInputFocusGuard.IsTextInputFocused &&
                        (PhoneUIController.Instance == null || !PhoneUIController.Instance.BlocksWorldInput))
                    {
                        var events = UnityEngine.EventSystems.EventSystem.current;
                        if (events != null && (events.currentSelectedGameObject == null ||
                            !events.currentSelectedGameObject.activeInHierarchy ||
                            events.currentSelectedGameObject != stepButtons[i].gameObject &&
                            events.currentSelectedGameObject.transform.IsChildOf(steps)))
                            events.SetSelectedGameObject(stepButtons[i].gameObject);
                    }
                    if (stepGroups[i].alpha != (active || complete ? 1f : 0.5f)) stepGroups[i].alpha = active || complete ? 1f : 0.5f;
                    if (checks[i].gameObject.activeSelf != complete) checks[i].gameObject.SetActive(complete);
                    var ring=stepRings[i];
                    Color targetRingColor = active ? K.Gold : complete ? K.Green : new Color(0.68f, 0.7f, 0.64f);
                    if (ring != null && (ring.color != targetRingColor || ring.lowerColor != targetRingColor))
                    {
                        ring.color = ring.lowerColor = targetRingColor;
                        ring.SetVerticesDirty();
                    }
                    Vector3 targetScale = Vector3.one * (active ? 1.15f : 0.88f);
                    if (stepButtons[i].transform.localScale != targetScale) stepButtons[i].transform.localScale = targetScale;
                    if(active)pointer.anchoredPosition=new Vector2(((RectTransform)stepButtons[i].transform).anchoredPosition.x,-66+Mathf.Sin(Time.unscaledTime*4f)*5);
                }
                var reqs = builtRecipe != null ? builtRecipe.requiredIngredients : null;
                int current = station.PreparationStep;
                var req = reqs != null && current < reqs.Count ? reqs[current] : null;
                if (req != null && req.ingredient != null)
                {
                    var key = (req.ingredient.ingredientName, req.amount);
                    if (ingredientLabel == null || ingredientKey != key)
                    {
                        ingredientKey = key;
                        ingredientLabel = $"{ingredientKey.name} ×{ingredientKey.amount}";
                    }
                    SetTextWithPlaque(caption, captionBg, ingredientLabel);
                }
                else SetTextWithPlaque(caption, captionBg, station.FinalAction);
                if (canAdvance)
                {
                    int count = station.PreparationStepCount;
                    if (stepPrompt == null || promptKey != (current, count))
                    {
                        promptKey = (current, count);
                        stepPrompt = $"Toca el círculo iluminado · Paso {Mathf.Min(current + 1, count)}/{count}";
                    }
                    SetTextWithPlaque(stateText, stateTextBg, stepPrompt);
                }
                else SetTextWithPlaque(stateText, stateTextBg, station.IsPreparingAtStation ? "Preparando…" : "Chef en camino…");
            }
            else if(ready||burnt)
            {
                Sprite nextDishSprite = station.DisplayRecipe != null
                    ? (station.DisplayRecipe.finishedDishSprite != null ? station.DisplayRecipe.finishedDishSprite : station.DisplayRecipe.icon)
                    : null;
                if (dishIcon.sprite != nextDishSprite) dishIcon.sprite = nextDishSprite;
                bool showDishIcon = nextDishSprite != null;
                if (dishIcon.enabled != showDishIcon) dishIcon.enabled = showDishIcon;
                Color targetDishColor = burnt ? new Color(0.23f, 0.19f, 0.16f) : Color.white;
                if (dishIcon.color != targetDishColor) dishIcon.color = targetDishColor;
                var rim=dishAction.targetGraphic as KitchenReferenceGraphic;
                Color targetRimColor = burnt ? new Color(0.9f, 0.31f, 0.19f) : K.Green;
                if (rim != null && (rim.color != targetRimColor || rim.lowerColor != targetRimColor))
                {
                    rim.color = rim.lowerColor = targetRimColor;
                    rim.SetVerticesDirty();
                }
                dishAction.interactable=station.TaskOwner==null;
                pointer.anchoredPosition=new Vector2(230,-66+Mathf.Sin(Time.unscaledTime*4f)*5);
                if (burnt) SetTextWithPlaque(caption, captionBg, "Se estropeó · Toca para limpiar");
                else if (station.TaskOwner != null)
                    SetTextWithPlaque(caption, captionBg, station.TaskOwner.IsHelper ? "Ayudante viene a retirarlo" : "Chef viene a retirarlo");
                else if (station.CanSpoil)
                {
                    int seconds = Mathf.CeilToInt(Mathf.Max(0, station.GraceSeconds - station.ReadyAge));
                    if (seconds != lastGrace)
                    {
                        lastGrace = seconds;
                        graceLabel = $"¡Listo! Retirar en {K.Duration(seconds)}";
                    }
                    SetTextWithPlaque(caption, captionBg, graceLabel);
                }
                else if (station is ApplianceWorkstation appliance)
                {
                    string target = appliance.CurrentOperation?.Destination;
                    if (destinationLabel == null || destination != target)
                    {
                        destination = target;
                        destinationLabel = "¡Listo! Retirar · " + target;
                    }
                    SetTextWithPlaque(caption, captionBg, destinationLabel);
                }
                else SetTextWithPlaque(caption, captionBg, station.DisplayRecipe != null && station.DisplayRecipe.outputIngredient != null
                    ? "¡Listo! Retirar al inventario" : "¡Listo! Toca para llevar al mesón");
            }
            else
            {
                Sprite cooking = station.State == StationState.Cooking && station.DisplayRecipe != null
                    ? (station.DisplayRecipe.finishedDishSprite != null ? station.DisplayRecipe.finishedDishSprite : station.DisplayRecipe.icon)
                    : null;
                if (clockDish.sprite != cooking) clockDish.sprite = cooking;
                if (clockDish.enabled != (cooking != null)) clockDish.enabled = cooking != null;
                SetTextWithPlaque(caption, captionBg, station.State == StationState.Cleaning ? "Limpiando…" : "");
                int seconds = station.State == StationState.Cooking
                    ? Mathf.CeilToInt(Mathf.Max(0, station.Duration - station.Elapsed)) : 2;
                if (seconds != lastSeconds)
                {
                    lastSeconds = seconds;
                    timerText.text = K.Duration(seconds);
                }
                float targetFill = station.Duration > 0 ? Mathf.Clamp01(station.Elapsed / station.Duration) : 0f;
                if (Mathf.Abs(progressRing.ringFill - targetFill) > 0.002f ||
                    (targetFill <= 0f && progressRing.ringFill > 0f) ||
                    (targetFill >= 1f && progressRing.ringFill < 1f))
                {
                    progressRing.ringFill = targetFill;
                    progressRing.SetVerticesDirty();
                }
            }
            lastPrep=prep;
        }

        private static bool HasHiredHelper()
        {
            foreach (var actor in KitchenActor.ActiveActors)
            {
                if (actor != null && actor.IsHelper) return true;
            }
            return false;
        }
    }
}
