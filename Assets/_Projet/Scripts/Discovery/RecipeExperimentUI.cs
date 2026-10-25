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

        private Component targetStationComponent;

        public static void Open()
        {
            OpenForStation(null);
        }

        public static void OpenForStation(Component station)
        {
            if (instance != null)
            {
                instance.targetStationComponent = station;
                instance.gameObject.SetActive(true);
                instance.Refresh();
                return;
            }
            var go = new GameObject("RecipeExperimentCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 225;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1350,727);
            scaler.matchWidthOrHeight = .5f;
            var comp = go.AddComponent<RecipeExperimentUI>();
            comp.targetStationComponent = station;
        }

        private void Awake()
        {
            instance = this;
            foreach (var ingredient in Resources.LoadAll<IngredientSO>("Ingredients"))
                if (ingredient != null && !string.IsNullOrEmpty(ingredient.ingredientID) && !allIngredients.ContainsKey(ingredient.ingredientID))
                    allIngredients.Add(ingredient.ingredientID, ingredient);
            Build();
        }

        private void OnEnable() { Refresh(); }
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

            var panel = K.Shape(transform,"ExperimentBook",675,363,1120,645,KitchenGlyph.Rounded,
                new Color(.95f,.86f,.65f),new Color(.75f,.56f,.35f)).transform;
            K.Text(panel,"Title",560,41,740,45,"Cuaderno de experimentos culinarios",30,K.Ink,false);
            K.CloseButton(panel,"Close",1060,38,41,() => Destroy(gameObject));
            K.Text(panel,"Help",560,89,950,32,
                "Toca ingredientes para añadir unidades. Aprende experimentando y dominando técnicas.",17,K.Ink,false);

            K.Shape(panel,"LeftPaper",350,326,620,427,KitchenGlyph.Rounded,new Color(1f,.97f,.84f));
            K.Text(panel,"IngredientsTitle",345,139,570,35,"Ingredientes disponibles",24,K.Ink,false);
            ingredientGrid = K.Rect(panel,"IngredientsGrid",50,170,596,325);
            K.Button(panel,"Prev",138,550,142,38,"Anterior",()=>{page=Math.Max(0,page-1); Refresh();},K.Gold,K.Gold);
            K.Button(panel,"Next",552,550,142,38,"Siguiente",()=>{page++; Refresh();},K.Gold,K.Gold);
            K.Button(panel,"Clear",335,550,190,38,"Limpiar mezcla",()=>{selected.Clear();Refresh();},new Color(.88f,.7f,.5f),new Color(.88f,.7f,.5f));

            K.Shape(panel,"RightPaper",851,326,337,427,KitchenGlyph.Rounded,new Color(1f,.97f,.84f));
            K.Text(panel,"TechniquesTitle",855,135,320,34,"Elige la técnica",23,K.Ink,false);
            techniqueGroup=K.Rect(panel,"TechniqueButtons",686,166,330,190);
            resultIcon = K.Image(panel,"ResultImage",851,450,140,140,null);
            selectionText=K.Text(panel,"Selection",847,353,302,46,"Ingredientes: ninguno",17,K.Ink,false);
            feedbackText=K.Text(panel,"Feedback",850,544,325,49,"Prepara tu primera mezcla.",16,K.Ink,false);
            K.Button(panel,"Try",852,598,300,57,"EXPERIMENTAR",Attempt,K.Green,K.Green);
            Refresh();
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
            var service=RecipeExperimentService.Instance;
            if (service==null) {feedbackText.text="Aún no está listo el servicio de experimentación.";return;}
            var offered=new List<IngredientRequirement>();
            foreach (var pair in selected)
                if (pair.Value>0 && allIngredients.TryGetValue(pair.Key,out var ing))
                    offered.Add(new IngredientRequirement {ingredient=ing,amount=pair.Value});
            ExperimentEvaluation result=service.TryExperiment(offered,selectedMethod,targetStationComponent);
            feedbackText.text=result.feedback+(result.gainedXP?" (+2 XP por la primera pista)":"");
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
