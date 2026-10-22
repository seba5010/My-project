using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UI
{
    /// <summary>
    /// App "Recetario" dentro del TELÉFONO EXISTENTE. Es una parte de PhoneUIController,
    /// reutiliza BeginScreen/AddCard/Canvas/scroll/status/safe-area y no abre otro smartphone.
    /// La conexión con Lote 01 es opcional para que el catálogo funcione antes de instalarlo.
    /// </summary>
    public sealed partial class PhoneUIController
    {
        private enum BookFilter { Todas, Aprendidas, Secretas, Favoritas }
        private BookFilter bookFilter = BookFilter.Todas;
        private Sprite iconRecipeBook, bookPaper, bookFragment, bookLocked, bookOpen;
        private readonly Dictionary<string, int> bookSelectedIngredients = new Dictionary<string, int>();
        private CookingMethod bookSelectedTechnique = CookingMethod.Horneado;
        private int bookIngredientPage;
        private string bookFeedback = "Combina ingredientes de tu inventario y elige una técnica.";
        private string bookResultSpritePath;
        private const int BookPageIngredients = 8;

        private void LoadRecipeBookResources()
        {
            iconRecipeBook = Resources.Load<Sprite>("UI/Phone/RecipeBook/icon_app_recipebook");
            bookPaper = Resources.Load<Sprite>("UI/Phone/RecipeBook/recipe_page_paper");
            bookFragment = Resources.Load<Sprite>("UI/Phone/RecipeBook/recipe_fragment");
            bookLocked = Resources.Load<Sprite>("UI/Phone/RecipeBook/recipe_locked");
            bookOpen = Resources.Load<Sprite>("UI/Phone/RecipeBook/recipe_open_book");
        }

        public void ShowRecipeBook()
        {
            BeginScreen(View.Recetario, "MI RECETARIO");
            RectTransform cover = AddCard("RecipeBookCover", 160, ScreenCreamColor, bookPaper);
            RectTransform bannerArt = NewUIObject("BookCoverArt", cover).GetComponent<RectTransform>();
            bannerArt.anchorMin = bannerArt.anchorMax = new Vector2(.20f, .5f);
            bannerArt.anchoredPosition = Vector2.zero;
            bannerArt.sizeDelta = new Vector2(110, 110);
            Image bannerImage = bannerArt.gameObject.AddComponent<Image>();
            ApplySprite(bannerImage, iconRecipeBook, Color.white);
            bannerImage.preserveAspect = true;
            bannerImage.raycastTarget = false;
            RectTransform bannerTitle = NewUIObject("BookCoverText", cover).GetComponent<RectTransform>();
            bannerTitle.anchorMin = new Vector2(.42f, .10f);
            bannerTitle.anchorMax = new Vector2(.98f, .9f);
            bannerTitle.offsetMin = bannerTitle.offsetMax = Vector2.zero;
            AddFullText(bannerTitle, "RECETARIO\nDEL VALLE\nSabores e historias", 21,
                TextAnchor.MiddleCenter, GoldenTitle, true);

            List<RecipeSO> all = GetDishMenuRecipes();
            int learned = all.Count(IsBookRecipeUnlocked);
            int secret = all.Count(r => !IsBookRecipeUnlocked(r) && IsBookSecret(r));
            AddInfoText($"{learned} conocidas  |  {secret} secretos pendientes  |  {Favorites().Count} favoritas", 50);

            RectTransform filters = AddCard("BookFilters", 108);
            GridLayoutGroup grid = filters.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(188, 43);
            grid.spacing = new Vector2(8, 8);
            grid.padding = new RectOffset(10, 6, 6, 6);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            BookFilterButton(filters, BookFilter.Todas, "Todas");
            BookFilterButton(filters, BookFilter.Aprendidas, "Aprendidas");
            BookFilterButton(filters, BookFilter.Secretas, "Por descubrir");
            BookFilterButton(filters, BookFilter.Favoritas, "Favoritas");
            CreateButton("LABORATORIO · Experimentar", EmeraldGreen, ShowRecipeBookExperiment, 57);
            RenderMockupShelves();

            IEnumerable<RecipeSO> filtered = all;
            if (bookFilter == BookFilter.Aprendidas) filtered = filtered.Where(IsBookRecipeUnlocked);
            if (bookFilter == BookFilter.Secretas) filtered = filtered.Where(r => !IsBookRecipeUnlocked(r));
            if (bookFilter == BookFilter.Favoritas) filtered = filtered.Where(r => Favorites().Contains(r.recipeID));
            var recipes = FilterMockupBookShelves(filtered).ToList();
            if (recipes.Count == 0)
            {
                AddInfoText("Todavía no hay recetas en esta sección. Explora, habla con vecinos o experimenta.", 100);
                return;
            }
            foreach (RecipeSO recipe in recipes) CreateBookRecipeRow(recipe);
        }

        private void BookFilterButton(Transform root, BookFilter filter, string caption)
        {
            bool activeFilter = bookFilter == filter;
            CreateSmallPillButton(root, caption, () => { bookFilter = filter; ShowRecipeBook(); },
                activeFilter ? EmeraldGreen : new Color(.68f, .58f, .48f, 1f), 42);
        }

        private void CreateBookRecipeRow(RecipeSO recipe)
        {
            bool learned = IsBookRecipeUnlocked(recipe);
            bool secret = IsBookSecret(recipe);
            RectTransform row = AddCard("RecipeBook_" + recipe.recipeID, 100);
            HorizontalLayoutGroup h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.padding = new RectOffset(14, 12, 10, 10);
            h.spacing = 12;
            h.childAlignment = TextAnchor.MiddleLeft;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = false;

            RectTransform iconHolder = NewUIObject("RecipeIcon", row).GetComponent<RectTransform>();
            LayoutElement le = iconHolder.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = le.minWidth = 78;
            le.preferredHeight = le.minHeight = 78;
            Image icon = iconHolder.gameObject.AddComponent<Image>();
            Sprite sprite = learned ? (recipe.finishedDishSprite ?? recipe.icon) : (bookLocked ?? bookFragment);
            ApplySprite(icon, sprite, Color.white);
            icon.preserveAspect = true;
            icon.raycastTarget = false;

            RectTransform labels = NewUIObject("RecipeInfo", row).GetComponent<RectTransform>();
            LayoutElement info = labels.gameObject.AddComponent<LayoutElement>();
            info.flexibleWidth = 1;
            VerticalLayoutGroup v = labels.gameObject.AddComponent<VerticalLayoutGroup>();
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            v.spacing = 1;
            string title = !learned && secret ? "??? · Receta secreta" : recipe.recipeName;
            AddLabel(labels, title, 18, TextAnchor.MiddleLeft, DarkText, true, 36);
            string details = learned ? ("Aprendida · " + BookStars(recipe.recipeID)) :
                secret ? "Pistas y fragmentos disponibles" : "Pendiente · nivel " + recipe.unlockLevel;
            AddLabel(labels, details, 14, TextAnchor.MiddleLeft, learned ? EmeraldGreen : MutedText, false, 32);

            Button click = row.gameObject.AddComponent<Button>();
            click.targetGraphic = row.GetComponent<Image>();
            click.onClick.AddListener(() => ShowRecipeBookPage(recipe));
            ApplyButtonColors(click);
        }

        private static string BookStars(string id)
        {
            int stars = RecipeMasteryManager.Instance != null ? RecipeMasteryManager.Instance.GetStars(id) : 0;
            stars = Mathf.Clamp(stars, 0, 5);
            return new string('★', stars) + new string('☆', 5 - stars);
        }

        private bool IsBookRecipeUnlocked(RecipeSO recipe) =>
            recipe != null && RecipeManager.Instance != null && RecipeManager.Instance.IsRecipeUnlocked(recipe.recipeID);

        private static int BookDiscoveryMode(RecipeSO recipe)
        {
            if (recipe == null) return 0;
            FieldInfo field = recipe.GetType().GetField("discoveryMode");
            if (field == null) return 0;  // Lote 01 todavía sin instalar.
            return Convert.ToInt32(field.GetValue(recipe));
        }

        private static bool IsBookSecret(RecipeSO recipe) => BookDiscoveryMode(recipe) != 0;

        private static int RequiredFragments(RecipeSO recipe)
        {
            FieldInfo field = recipe?.GetType().GetField("requiredDiscoveryFragments");
            return field != null ? Mathf.Max(1, Convert.ToInt32(field.GetValue(recipe))) : 3;
        }

        private static int CollectedFragments(string recipeID)
        {
            // Lectura sin dependencia de compilación sobre el Lote 01. Listas guardadas con JsonUtility.
            SaveData save = SaveManager.Instance?.CurrentSave;
            FieldInfo field = save?.GetType().GetField("discoveredRecipeFragments");
            if (field?.GetValue(save) is IEnumerable records)
            {
                foreach (object item in records)
                {
                    if (item == null) continue;
                    FieldInfo id = item.GetType().GetField("recipeID");
                    if ((string)id?.GetValue(item) != recipeID) continue;
                    FieldInfo fragments = item.GetType().GetField("collectedFragmentIDs");
                    if (fragments?.GetValue(item) is ICollection collected) return collected.Count;
                }
            }
            return 0;
        }

        private List<string> Favorites()
        {
            var save = SaveManager.Instance?.CurrentSave;
            if (save == null) return new List<string>();
            if (save.recipeBookFavorites == null) save.recipeBookFavorites = new List<string>();
            return save.recipeBookFavorites;
        }

        private void ToggleBookFavorite(string id)
        {
            var save = SaveManager.Instance?.CurrentSave;
            if (save == null || string.IsNullOrWhiteSpace(id)) return;
            List<string> fav = Favorites();
            if (!fav.Remove(id)) fav.Add(id);
            SaveManager.Instance.MarkDirty();
        }

        public void ShowRecipeBookPage(RecipeSO recipe)
        {
            if (recipe == null) { ShowRecipeBook(); return; }
            BeginScreen(View.RecetaPagina, "HOJA DE RECETA");
            CreateButton("‹ Volver al recetario", SageLight, ShowRecipeBook, 46);
            bool known = IsBookRecipeUnlocked(recipe);
            bool secret = IsBookSecret(recipe);
            bool favorited = Favorites().Contains(recipe.recipeID);

            if (known) RenderDynamicBookSpread(recipe);
            RectTransform paper = AddCard("RecipePagePaper", known ? 368 : 318, Color.white, bookPaper);
            VerticalLayoutGroup layout = paper.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(26, 26, 22, 20);
            layout.spacing = 8;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;
            AddLabel(paper, known || !secret ? recipe.recipeName : "Receta misteriosa del Valle", 23,
                TextAnchor.MiddleCenter, GoldenTitle, true, 62);

            RectTransform art = NewUIObject("DishOrMystery", paper).GetComponent<RectTransform>();
            LayoutElement imageLE = art.gameObject.AddComponent<LayoutElement>();
            imageLE.minHeight = imageLE.preferredHeight = known ? 155 : 130;
            Image dishImage = art.gameObject.AddComponent<Image>();
            ApplySprite(dishImage, known ? (recipe.finishedDishSprite ?? recipe.icon) : bookLocked, Color.white);
            dishImage.preserveAspect = true;
            dishImage.raycastTarget = false;
            AddLabel(paper, known ? BookStars(recipe.recipeID) : "?   ?   ?", 23,
                TextAnchor.MiddleCenter, known ? WarmAmber : MutedText, true, 35);
            AddLabel(paper, known ? ("Conseguida · " + DishCategoryName(recipe.category)) :
                (secret ? "Secreto aún no descubierto" : "Todavía bloqueada"), 16,
                TextAnchor.MiddleCenter, MutedText, true, 30);

            if (known)
            {
                CreateButton(favorited ? "♥ Quitar de favoritos" : "♡ Añadir a favoritos", WarmAmber,
                    () => { ToggleBookFavorite(recipe.recipeID); ShowRecipeBookPage(recipe); }, 48);
                AddInfoText("INGREDIENTES", 42);
                if (recipe.requiredIngredients != null)
                {
                    foreach (IngredientRequirement req in recipe.requiredIngredients)
                        if (req?.ingredient != null)
                            AddInfoText(req.amount + " × " + req.ingredient.ingredientName, 42);
                }
                AddInfoText("PREPARACIÓN", 42);
                AddInfoText("Estación: " + DishStationName(recipe.requiredStation) +
                    "\nTiempo estimado: " + recipe.cookTimeSeconds.ToString("0.#") + " s", 78);
                if (!string.IsNullOrWhiteSpace(recipe.description)) AddInfoText(recipe.description, 100);
                RenderBookStepDetails(recipe);
                AddInfoText("La receta se cocina en su estación física, no desde el teléfono.", 76);
            }
            else
            {
                RenderBookDiscoveryProgress(recipe);
                AddInfoText("PISTAS DEL DESCUBRIMIENTO", 44);
                ShowSecretRecipeWorldHints(recipe);
                if (secret)
                {
                    int collected = CollectedFragments(recipe.recipeID);
                    int required = RequiredFragments(recipe);
                    int mode = BookDiscoveryMode(recipe);
                    if (mode == 2 || mode == 4)
                        AddInfoText($"Fragmentos de hoja encontrados: {collected} / {required}.\nBusca notas y objetos interactivos en Vicuña.", 92);
                    if (mode == 1 || mode == 4)
                        AddInfoText("Podrías descubrirla al combinar ingredientes y técnicas en el Laboratorio.", 90);
                    if (mode == 3)
                        AddInfoText("Completa la misión del personaje que conoce este plato.", 72);
                }
                else AddInfoText("Avanza en tu aprendizaje culinario para aprender esta receta.", 73);
                AddInfoText("Nivel mínimo: " + recipe.unlockLevel, 47);
                RecipeManager manager = RecipeManager.Instance;
                if (manager != null && !manager.CanUnlockRecipe(recipe, out string reason) && !string.IsNullOrWhiteSpace(reason))
                    AddInfoText(reason, 66);
                CreateButton("Ir al laboratorio", EmeraldGreen, ShowRecipeBookExperiment, 55);
            }
        }

        public void ShowRecipeBookExperiment()
        {
            BeginScreen(View.RecetarioLaboratorio, "LABORATORIO");
            CreateButton("‹ Volver al recetario", SageLight, ShowRecipeBook, 46);
            RectTransform intro = AddCard("ExperimentBanner", 108, ScreenCreamColor, bookPaper);
            AddLabel(intro, "¡Descubre nuevos sabores!\nEl nivel, la mezcla y la técnica cambian el resultado.",
                17, TextAnchor.MiddleCenter, DarkText, true);
            var inventory = InventoryManager.Instance;
            if (inventory == null)
            {
                AddInfoText("El inventario todavía no está disponible.", 75);
                return;
            }
            List<IngredientSO> all = Resources.LoadAll<IngredientSO>("Ingredients")
                .Where(ing => ing != null && inventory.GetItemCount(ing.ingredientID) > 0)
                .GroupBy(ing => ing.ingredientID).Select(g => g.First())
                .OrderBy(ing => ing.ingredientName).ToList();

            int total = bookSelectedIngredients.Values.Sum();
            AddInfoText($"Seleccionados: {total} / 8 ingredientes. Toca para añadir; vuelve a tocar al máximo para quitar.", 72);
            if (all.Count == 0) AddInfoText("Tu despensa está vacía. Compra o cosecha ingredientes.", 76);
            int maxPage = Math.Max(0, (all.Count - 1) / BookPageIngredients);
            bookIngredientPage = Mathf.Clamp(bookIngredientPage, 0, maxPage);
            RectTransform pager = AddCard("BookIngredientPages", 46);
            HorizontalLayoutGroup ph = pager.gameObject.AddComponent<HorizontalLayoutGroup>();
            ph.padding = new RectOffset(5, 5, 3, 3); ph.spacing = 5;
            ph.childControlWidth = true; ph.childControlHeight = true;
            ph.childForceExpandWidth = true; ph.childForceExpandHeight = false;
            CreateSmallPillButton(pager, "‹", () => {bookIngredientPage=Math.Max(0,bookIngredientPage-1);ShowRecipeBookExperiment();}, EmeraldGreen);
            CreateSmallPillButton(pager, $"{bookIngredientPage + 1} / {maxPage + 1}", () => {}, MutedText);
            CreateSmallPillButton(pager, "›", () => {bookIngredientPage=Math.Min(maxPage,bookIngredientPage+1);ShowRecipeBookExperiment();}, EmeraldGreen);

            foreach (IngredientSO ingredient in all.Skip(bookIngredientPage * BookPageIngredients).Take(BookPageIngredients))
            {
                int selected = bookSelectedIngredients.TryGetValue(ingredient.ingredientID, out int n) ? n : 0;
                RectTransform tile = AddCard("BookIngredient_" + ingredient.ingredientID, 72);
                HorizontalLayoutGroup row = tile.gameObject.AddComponent<HorizontalLayoutGroup>();
                row.padding = new RectOffset(8, 8, 7, 7);
                row.spacing = 8; row.childControlWidth = true; row.childControlHeight = true;
                row.childForceExpandWidth = false; row.childForceExpandHeight = false;
                RectTransform art = NewUIObject("IngredientArt", tile).GetComponent<RectTransform>();
                LayoutElement artSize = art.gameObject.AddComponent<LayoutElement>();
                artSize.preferredWidth=artSize.minWidth=50; artSize.preferredHeight=artSize.minHeight=50;
                Image sprite = art.gameObject.AddComponent<Image>();
                ApplySprite(sprite, ingredient.icon, Color.white); sprite.preserveAspect=true; sprite.raycastTarget=false;
                RectTransform label = NewUIObject("IngredientCaption", tile).GetComponent<RectTransform>();
                LayoutElement labelSize = label.gameObject.AddComponent<LayoutElement>(); labelSize.flexibleWidth=1;
                AddFullText(label, $"{ingredient.ingredientName}\n{selected}/{inventory.GetItemCount(ingredient.ingredientID)}", 16,
                    TextAnchor.MiddleLeft, DarkText, true);
                Button b = tile.gameObject.AddComponent<Button>(); b.targetGraphic=tile.GetComponent<Image>();
                ApplyButtonColors(b); b.onClick.AddListener(() => AddBookIngredient(ingredient));
            }

            AddInfoText("TÉCNICA CULINARIA", 42);
            RectTransform methods = AddCard("BookTechniques", 175);
            GridLayoutGroup techniqueGrid = methods.gameObject.AddComponent<GridLayoutGroup>();
            techniqueGrid.cellSize=new Vector2(185,46); techniqueGrid.spacing=new Vector2(8,8);
            techniqueGrid.padding=new RectOffset(8,4,4,4); techniqueGrid.constraint=GridLayoutGroup.Constraint.FixedColumnCount;
            techniqueGrid.constraintCount=2;
            TechniqueButton(methods, CookingMethod.Ninguno, "Mezclar");
            TechniqueButton(methods, CookingMethod.Cocido, "Hervir");
            TechniqueButton(methods, CookingMethod.Asado, "Asar");
            TechniqueButton(methods, CookingMethod.Frito, "Freír");
            TechniqueButton(methods, CookingMethod.Horneado, "Hornear");
            CreateButton("EXPERIMENTAR", EmeraldGreen, DoBookExperiment, 63);
            if (!string.IsNullOrWhiteSpace(bookResultSpritePath))
            {
                Sprite resultArt = Resources.Load<Sprite>(bookResultSpritePath);
                if (resultArt != null)
                {
                    RectTransform result = AddCard("ExperimentResultArt", 136, ScreenCreamColor);
                    RectTransform center = NewUIObject("ResultSprite", result).GetComponent<RectTransform>();
                    center.anchorMin = center.anchorMax = new Vector2(.5f,.5f);
                    center.sizeDelta = new Vector2(120,120);
                    Image img = center.gameObject.AddComponent<Image>();
                    ApplySprite(img,resultArt,Color.white); img.preserveAspect=true; img.raycastTarget=false;
                }
            }
            AddInfoText(bookFeedback, 115);
        }

        private void TechniqueButton(Transform root, CookingMethod technique, string label)
        {
            CreateSmallPillButton(root, (bookSelectedTechnique == technique ? "✓ " : "") + label,
                () => { bookSelectedTechnique=technique;ShowRecipeBookExperiment(); },
                bookSelectedTechnique == technique ? EmeraldGreen : new Color(.58f,.51f,.43f,1f), 44);
        }

        private void AddBookIngredient(IngredientSO ingredient)
        {
            if (ingredient == null || InventoryManager.Instance == null) return;
            int qty = bookSelectedIngredients.TryGetValue(ingredient.ingredientID,out int count) ? count : 0;
            int stock = InventoryManager.Instance.GetItemCount(ingredient.ingredientID);
            if (qty >= stock || bookSelectedIngredients.Values.Sum() >= 8) bookSelectedIngredients.Remove(ingredient.ingredientID);
            else bookSelectedIngredients[ingredient.ingredientID] = qty + 1;
            ShowRecipeBookExperiment();
        }

        private void DoBookExperiment()
        {
            // Reflection evita un error CS0246 si el jugador aún no ha instalado el Lote 01.
            Type type = Type.GetType("VillaDelChef.Discovery.RecipeExperimentService, Assembly-CSharp");
            if (type == null)
            {
                bookFeedback = "Instala primero el Lote 01 de experimentación para realizar mezclas reales.";
                ShowRecipeBookExperiment(); return;
            }
            object service = type.GetProperty("Instance", BindingFlags.Static|BindingFlags.Public)?.GetValue(null);
            if (service == null)
            {
                bookFeedback = "El laboratorio todavía está inicializándose. Reabre el recetario.";
                ShowRecipeBookExperiment(); return;
            }
            Dictionary<string,IngredientSO> ids=Resources.LoadAll<IngredientSO>("Ingredients")
                .Where(x => x != null && !string.IsNullOrWhiteSpace(x.ingredientID))
                .GroupBy(x => x.ingredientID).ToDictionary(g=>g.Key,g=>g.First());
            List<IngredientRequirement> offered = new List<IngredientRequirement>();
            foreach(var pair in bookSelectedIngredients)
                if(pair.Value > 0 && ids.TryGetValue(pair.Key, out IngredientSO ingredient))
                    offered.Add(new IngredientRequirement { ingredient=ingredient,amount=pair.Value });
            try
            {
                MethodInfo call=type.GetMethod("TryExperiment", new[] {typeof(IList<IngredientRequirement>),typeof(CookingMethod)});
                if(call==null) throw new InvalidOperationException("TryExperiment no encontrado en Lote 01.");
                object evaluation=call.Invoke(service,new object[]{offered,bookSelectedTechnique});
                if(evaluation==null) throw new InvalidOperationException("Evaluación no disponible.");
                Type resultType=evaluation.GetType();
                bookFeedback = (string)resultType.GetField("feedback")?.GetValue(evaluation) ?? "Evaluación completada.";
                bookResultSpritePath = (string)resultType.GetField("spritePath")?.GetValue(evaluation);
                bool consumed = (bool)(resultType.GetField("consumed")?.GetValue(evaluation) ?? false);
                if (consumed) bookSelectedIngredients.Clear();
            }
            catch(Exception ex)
            {
                bookFeedback = "No se pudo completar el experimento: " + (ex.InnerException?.Message ?? ex.Message);
            }
            ShowRecipeBookExperiment();
        }
    }
}
