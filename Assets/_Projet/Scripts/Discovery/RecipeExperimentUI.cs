using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Inventory;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;
using K = VillaDelChef.UI.KitchenReferenceLayout;

namespace VillaDelChef.Discovery
{
    /// <summary>
    /// Modal funcional de experimentación. Se abre desde RecipeMasteryUI;
    /// puede abrirse también desde una mesa de cocina con RecipeExperimentUI.Open().
    /// UI de respaldo autoconstruida; no requiere prefabs ni sustituye paneles existentes.
    /// </summary>
    public sealed class RecipeExperimentUI : MonoBehaviour
    {
        private static RecipeExperimentUI instance;
        private RectTransform ingredientGrid;
        private RectTransform techniqueGroup;
        private Text selectionText;
        private Text feedbackText;
        private Image resultIcon;
        private readonly Dictionary<string, int> selected = new Dictionary<string, int>();
        private readonly Dictionary<string, IngredientSO> allIngredients = new Dictionary<string, IngredientSO>();
        private List<IngredientSO> available = new List<IngredientSO>();
        private CookingMethod selectedMethod = CookingMethod.Horneado;
        private int page;
        private const int PAGE_SIZE = 12;
        private static readonly Color brown = new Color(.56f,.36f,.19f);

        private Text stationTitleText;
        private Image stationIcon;
        private Component targetStationComponent;
        private CanvasScaler canvasScaler;
        private ExteriorUITheme exteriorTheme;

        public static void Open()
        {
            OpenForStation(null);
        }

        public static void OpenForStation(Component station)
        {
            if (instance != null)
            {
                instance.InitStation(station);
                instance.gameObject.SetActive(true);
                return;
            }
            var go = new GameObject("RecipeExperimentCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 225;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1350,727);
            scaler.matchWidthOrHeight = Screen.height > Screen.width ? 0f : .5f;
            go.AddComponent<SafeAreaFitter>();
            var comp = go.AddComponent<RecipeExperimentUI>();
            comp.canvasScaler = scaler;
            comp.InitStation(station);
        }

        public void InitStation(Component station)
        {
            targetStationComponent = station;
            ConfigureResponsiveScale();
            RefreshStationHeader();
            Refresh();
        }

        private void Awake()
        {
            instance = this;
            exteriorTheme = ExteriorUITheme.Current;
            if (canvasScaler == null) canvasScaler = GetComponent<CanvasScaler>();
            foreach (var ingredient in Resources.LoadAll<IngredientSO>("Ingredients"))
                if (ingredient != null && !string.IsNullOrEmpty(ingredient.ingredientID) && !allIngredients.ContainsKey(ingredient.ingredientID))
                    allIngredients.Add(ingredient.ingredientID, ingredient);
            Build();
        }

        private void OnEnable() { ConfigureResponsiveScale(); Refresh(); }
        private void OnDestroy() { if (instance == this) instance = null; }

        private void Build()
        {
            var veil = new GameObject("Backdrop",typeof(RectTransform),typeof(Image));
            veil.transform.SetParent(transform,false);
            var veilRect = veil.GetComponent<RectTransform>();
            veilRect.anchorMin=Vector2.zero;veilRect.anchorMax=Vector2.one;
            veilRect.offsetMin=Vector2.zero;veilRect.offsetMax=Vector2.zero;
            veil.GetComponent<Image>().color=new Color(.05f,.04f,.05f,.80f);
            veil.GetComponent<Image>().raycastTarget=true;

            Transform panel;
            if (exteriorTheme != null && exteriorTheme.experimentWindow != null)
            {
                Image panelImage = K.Image(transform,"ExperimentBook",675,363,1120,645,exteriorTheme.experimentWindow);
                panelImage.preserveAspect = false;
                panelImage.type = Image.Type.Sliced;
                panelImage.raycastTarget = true;
                panel = panelImage.transform;
            }
            else
            {
                panel = K.Shape(transform,"ExperimentBook",675,363,1120,645,KitchenGlyph.Rounded,
                    new Color(.95f,.86f,.65f),new Color(.75f,.56f,.35f)).transform;
            }
            K.Text(panel,"Title",560,35,740,38,"Cuaderno de experimentos culinarios",28,K.Ink,false);
            Button close = K.CloseButton(panel,"Close",1060,38,41,() => Destroy(gameObject));
            exteriorTheme?.ApplyButton(close, ExteriorUIButtonStyle.Danger);

            // Encabezado de la estación activa
            stationIcon = K.Image(panel,"StationHeaderIcon",140,78,38,38,null);
            stationTitleText = K.Text(panel,"StationHeaderTitle",460,78,600,32,"Equipo: Cocina",18,new Color(0.24f,0.18f,0.12f),false);
            RefreshStationHeader();

            K.Text(panel,"Help",560,110,950,26,
                "Toca ingredientes para añadir unidades. Experimenta con las técnicas permitidas en este equipo.",15,K.Ink,false);

            AddThemePanel(panel,"LeftPaper",350,336,620,410,exteriorTheme != null ? exteriorTheme.ingredientsPanel : null);
            K.Text(panel,"IngredientsTitle",345,148,570,32,"Ingredientes disponibles",22,K.Ink,false);
            ingredientGrid = K.Rect(panel,"IngredientsGrid",50,178,596,320);
            Button previous = K.Button(panel,"Prev",138,550,142,38,"Anterior",()=>{page=Math.Max(0,page-1); Refresh();},K.Gold,K.Gold,ExteriorUITheme.Ink);
            Button next = K.Button(panel,"Next",552,550,142,38,"Siguiente",()=>{page++; Refresh();},K.Gold,K.Gold,ExteriorUITheme.Ink);
            Button clear = K.Button(panel,"Clear",335,550,190,38,"Limpiar mezcla",()=>{selected.Clear();Refresh();},new Color(.88f,.7f,.5f),new Color(.88f,.7f,.5f),ExteriorUITheme.Ink);
            exteriorTheme?.ApplyButton(previous, ExteriorUIButtonStyle.Parchment);
            exteriorTheme?.ApplyButton(next, ExteriorUIButtonStyle.Parchment);
            exteriorTheme?.ApplyButton(clear, ExteriorUIButtonStyle.Wood);

            AddThemePanel(panel,"RightPaper",851,336,337,410,exteriorTheme != null ? exteriorTheme.recipeCard : null);
            K.Text(panel,"TechniquesTitle",855,145,320,32,"Técnica del equipo",22,K.Ink,false);
            techniqueGroup=K.Rect(panel,"TechniqueButtons",686,176,330,180);
            resultIcon = K.Image(panel,"ResultImage",851,445,130,130,null);
            selectionText=K.Text(panel,"Selection",847,358,302,44,"Ingredientes: ninguno",16,K.Ink,false);
            feedbackText=K.Text(panel,"Feedback",850,540,325,48,"Prepara tu primera mezcla.",15,K.Ink,false);
            Button attempt = K.Button(panel,"Try",852,596,300,54,"EXPERIMENTAR",Attempt,K.Green,K.Green,ExteriorUITheme.Ink);
            exteriorTheme?.ApplyButton(attempt, ExteriorUIButtonStyle.Success);
            Refresh();
        }

        private void ConfigureResponsiveScale()
        {
            if (canvasScaler == null) canvasScaler = GetComponent<CanvasScaler>();
            if (canvasScaler != null) canvasScaler.matchWidthOrHeight = Screen.height > Screen.width ? 0f : .5f;
        }

        private static void AddThemePanel(Transform parent, string name, float x, float y, float width, float height, Sprite sprite)
        {
            if (sprite == null)
            {
                K.Shape(parent,name,x,y,width,height,KitchenGlyph.Rounded,new Color(1f,.97f,.84f));
                return;
            }
            Image image = K.Image(parent,name,x,y,width,height,sprite);
            image.preserveAspect = false;
            image.type = Image.Type.Sliced;
        }

        private static void ApplySlot(Button button, Sprite sprite)
        {
            if (button == null || sprite == null) return;
            Image image = button.GetComponent<Image>();
            if (image == null) image = button.gameObject.AddComponent<Image>();
            foreach (Graphic graphic in button.GetComponents<Graphic>())
                if (graphic != image) graphic.enabled = false;
            image.sprite = sprite;
            image.type = sprite.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
            image.color = Color.white;
            image.raycastTarget = true;
            button.targetGraphic = image;
        }

        private void RefreshStationHeader()
        {
            if (stationTitleText == null) return;
            string stationName = "Cocina General";
            Sprite stationSprite = null;

            if (targetStationComponent is Cooking.CookingStation cs)
            {
                stationName = cs.stationData != null ? cs.stationData.stationName : cs.stationType.ToString();
                stationSprite = cs.stationData != null && cs.stationData.spriteFront != null ? cs.stationData.spriteFront : (cs.stationData != null ? cs.stationData.icon : cs.GetComponent<SpriteRenderer>()?.sprite);
            }
            else if (targetStationComponent is Cooking.ApplianceWorkstation aw)
            {
                stationName = aw.Title;
                stationSprite = aw.ApplianceSprite;
            }
            else if (targetStationComponent is Crafting.CraftingStation craft)
            {
                stationName = craft.stationName;
                stationSprite = craft.GetComponent<SpriteRenderer>()?.sprite;
            }

            stationTitleText.text = "🧪 Equipo: " + stationName;
            if (stationIcon != null)
            {
                stationIcon.sprite = stationSprite;
                stationIcon.enabled = stationSprite != null;
            }
        }

        private void Refresh()
        {
            if (ingredientGrid == null || techniqueGroup == null) return;
            var inventory = InventoryManager.Instance;
            available.Clear();
            if (inventory != null)
            {
                foreach (var ing in allIngredients.Values)
                    if (inventory.GetItemCount(ing.ingredientID) > 0) available.Add(ing);
            }
            available.Sort((a,b) => string.CompareOrdinal(a.ingredientName,b.ingredientName));
            page=Mathf.Clamp(page,0,Mathf.Max(0,(available.Count-1)/PAGE_SIZE));
            K.Clear(ingredientGrid);
            int first=page*PAGE_SIZE;
            for (int i=first; i<Math.Min(first+PAGE_SIZE,available.Count); i++)
            {
                IngredientSO ingredient=available[i];
                int idx=i-first, col=idx%4,row=idx/4;
                int x=76+col*145,y=60+row*108;
                int stocked=inventory.GetItemCount(ingredient.ingredientID);
                int count=selected.TryGetValue(ingredient.ingredientID,out int num)?num:0;
                var button=K.Button(ingredientGrid,"Ingredient_"+idx,x,y,132,101,"",()=>Add(ingredient),
                    count>0?new Color(.75f,.88f,.52f):new Color(.86f,.75f,.55f),brown);
                ApplySlot(button, exteriorTheme != null ? (count > 0 ? exteriorTheme.ingredientSlotSelected : exteriorTheme.ingredientSlotNormal) : null);
                K.Image(button.transform,"Icon",66,31,45,43,ingredient.icon);
                K.Text(button.transform,"Name",66,67,120,31,ingredient.ingredientName,12,K.Ink,false);
                K.Text(button.transform,"Count",108,21,45,23,count+"/"+stocked,13,K.Ink,false);
            }
            K.Clear(techniqueGroup);
            CookingMethod[] methods = {CookingMethod.Ninguno,CookingMethod.Asado,CookingMethod.Frito,CookingMethod.Cocido,CookingMethod.Horneado};
            string[] labels = {"Mezclar","Asar","Freír","Cocer","Hornear"};

            bool hasAutoSelected = false;
            for (int i=0;i<methods.Length;i++)
            {
                var method=methods[i];
                bool isAllowed = targetStationComponent == null || RecipeExperimentService.IsTechniqueAllowedForStation(method, targetStationComponent, out _);

                if (isAllowed && !hasAutoSelected && selectedMethod != method)
                {
                    // Si el método seleccionado previamente no está permitido en esta estación, auto-seleccionar el primero permitido
                    if (!RecipeExperimentService.IsTechniqueAllowedForStation(selectedMethod, targetStationComponent, out _))
                    {
                        selectedMethod = method;
                        hasAutoSelected = true;
                    }
                }

                int col=i%2,row=i/2;
                Color btnBg = !isAllowed ? new Color(.45f,.42f,.40f, 0.5f) : (selectedMethod==method ? K.Green : new Color(.77f,.66f,.48f));
                Color btnBorder = !isAllowed ? new Color(.35f,.35f,.35f) : brown;

                var btn = K.Button(techniqueGroup,"Technique_"+i,89+col*154,33+row*55,145,47,labels[i],
                    ()=>{ 
                        if (isAllowed) 
                        { 
                            selectedMethod=method; 
                            Refresh(); 
                        } 
                        else if (feedbackText != null && targetStationComponent != null)
                        {
                            RecipeExperimentService.IsTechniqueAllowedForStation(method, targetStationComponent, out string failReason);
                            feedbackText.text = failReason;
                        }
                    },
                    btnBg, btnBorder);

                if (exteriorTheme != null)
                {
                    ExteriorUIButtonStyle style = !isAllowed
                        ? ExteriorUIButtonStyle.Danger
                        : selectedMethod == method ? ExteriorUIButtonStyle.Success : ExteriorUIButtonStyle.Parchment;
                    exteriorTheme.ApplyButton(btn, style);
                }

                if (!isAllowed)
                {
                    var txt = btn.GetComponentInChildren<Text>();
                    if (txt != null) txt.color = new Color(0.6f, 0.58f, 0.55f);
                }
            }
            int total=0;
            foreach (var count in selected.Values) total+=count;
            selectionText.text="Unidades seleccionadas: "+total+" (máx. 8)";
        }

        private void Add(IngredientSO ingredient)
        {
            if (ingredient == null || InventoryManager.Instance == null) return;
            int current=selected.TryGetValue(ingredient.ingredientID,out int n)?n:0;
            int total=0;foreach (var v in selected.Values) total+=v;
            if (total>=8 || current>=InventoryManager.Instance.GetItemCount(ingredient.ingredientID))
            {
                // Al tocar un elemento saturado se elimina de la mezcla, sin consumirlo.
                selected.Remove(ingredient.ingredientID);
            }
            else selected[ingredient.ingredientID]=current+1;
            Refresh();
        }

        private void Attempt()
        {
            if (targetStationComponent == null)
            {
                feedbackText.text = "Acércate a un equipo de cocina físico para experimentar.";
                return;
            }
            var service=RecipeExperimentService.Instance;
            if (service==null) {feedbackText.text="Aún no está listo el servicio de experimentación.";return;}
            var offered=new List<IngredientRequirement>();
            foreach (var pair in selected)
                if (pair.Value>0 && allIngredients.TryGetValue(pair.Key,out var ing))
                    offered.Add(new IngredientRequirement {ingredient=ing,amount=pair.Value});
            ExperimentEvaluation result=service.TryExperiment(offered,selectedMethod,targetStationComponent);
            feedbackText.text=result.feedback+(result.gainedXP?" (+2 XP por la primera pista)":"");
            if (result.consumed) feedbackText.text += " (Insumos consumidos).";
            Sprite resultSprite=Resources.Load<Sprite>(result.spritePath);
            if (result.outcome==ExperimentOutcome.Descubierta && result.recipe!=null)
                resultSprite=result.recipe.finishedDishSprite??result.recipe.icon??resultSprite;
            resultIcon.sprite=resultSprite;
            resultIcon.enabled=resultSprite!=null;
            if (result.consumed)selected.Clear();
            Refresh();
        }
    }
}
