using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.Cooking;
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
#pragma warning disable CS0649
        private string bookResultSpritePath;
#pragma warning restore CS0649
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
            if (screenContent == null) EnsureUIBuilt();
            if (iconRecipeBook == null || bookLocked == null) LoadRecipeBookResources();

            BeginScreen(View.Recetario, "MI RECETARIO");

            // Garantizar RectMask2D en el viewport del scroll (R27)
            if (contentScroll != null && contentScroll.viewport != null &&
                contentScroll.viewport.GetComponent<RectMask2D>() == null)
            {
                contentScroll.viewport.gameObject.AddComponent<RectMask2D>();
            }
            RectTransform cover = AddCard("RecipeBookCover", 160, ScreenCreamColor, bookPaper);
            RectTransform bannerArt = NewUIObject("BookCoverArt", cover).GetComponent<RectTransform>();
            bannerArt.anchorMin = bannerArt.anchorMax = new Vector2(.20f, .5f);
            bannerArt.anchoredPosition = Vector2.zero;
            bannerArt.sizeDelta = new Vector2(110, 110);
            Image bannerImage = bannerArt.gameObject.AddComponent<Image>();
            ApplyIconSprite(bannerImage, iconRecipeBook);
            bannerImage.preserveAspect = true;
            bannerImage.raycastTarget = false;
            RectTransform bannerTitle = NewUIObject("BookCoverText", cover).GetComponent<RectTransform>();
            bannerTitle.anchorMin = new Vector2(.42f, .10f);
            bannerTitle.anchorMax = new Vector2(.98f, .9f);
            bannerTitle.offsetMin = bannerTitle.offsetMax = Vector2.zero;
            AddFullText(bannerTitle, "RECETARIO\nDEL VALLE\nSabores e historias", 21,
                TextAnchor.MiddleCenter, GoldenTitle, true);

            List<RecipeSO> all = RecipeManager.ExcludeHiddenInV1(GetDishMenuRecipes());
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
            CreateButton("GUÍA DE EXPERIMENTACIÓN", EmeraldGreen, ShowRecipeBookExperiment, 57);
            RenderMockupShelves();

            IEnumerable<RecipeSO> filtered = all;
            if (bookFilter == BookFilter.Aprendidas) filtered = filtered.Where(IsBookRecipeUnlocked);
            if (bookFilter == BookFilter.Secretas) filtered = filtered.Where(r => !IsBookRecipeUnlocked(r));
            if (bookFilter == BookFilter.Favoritas) filtered = filtered.Where(r => Favorites().Contains(r.recipeID));
            var favorites = new HashSet<string>(Favorites());
            var recipes = RecipeMenuOrdering.PinFavorites(FilterMockupBookShelves(filtered), favorites).ToList();
            if (recipes.Count == 0)
            {
                AddInfoText("Todavía no hay recetas en esta sección. Explora, habla con vecinos o experimenta.", 100);
                CreateButton("Volver al Inicio del Teléfono", SageLight, ShowHome, 44);
                return;
            }
            foreach (RecipeSO recipe in recipes) CreateBookRecipeRow(recipe);
            CreateButton("Volver al Inicio del Teléfono", SageLight, ShowHome, 44);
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
            string stationRequirement = MissingStationRequirement(recipe);
            int rowHeight = !string.IsNullOrEmpty(stationRequirement) ? 168 : (!learned ? 132 : 112);
            RectTransform row = AddCard("RecipeBook_" + recipe.recipeID, rowHeight);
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
            Sprite sprite = learned ? ((recipe.finishedDishSprite != null ? recipe.finishedDishSprite : recipe.icon)) : ((bookLocked != null ? bookLocked : bookFragment));
            ApplyIconSprite(icon, sprite);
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
            AddLabel(labels, title, 18, TextAnchor.MiddleLeft, DarkText, true, 48);
            string details;
            if (learned)
            {
                details = "Aprendida · " + BookStars(recipe.recipeID);
            }
            else if (secret)
            {
                details = recipe.unlockLevel > 1 ? $"Pistas y fragmentos · Nivel {recipe.unlockLevel}" : "Pistas y fragmentos disponibles";
            }
            else if (RecipeManager.Instance != null && !RecipeManager.Instance.CanUnlockRecipe(recipe, out string lockReason) && !string.IsNullOrWhiteSpace(lockReason))
            {
                details = $"{lockReason.Replace("★", " estrellas")} · {DishStationName(recipe.requiredStation)}";
            }
            else
            {
                details = $"Bloqueada · Nivel {Mathf.Max(1, recipe.unlockLevel)} · {DishStationName(recipe.requiredStation)}";
            }
            AddLabel(labels, details, 14, TextAnchor.MiddleLeft, learned ? EmeraldGreen : MutedText, false, !learned ? 54 : 36);
            if (!string.IsNullOrEmpty(stationRequirement))
                AddLabel(labels, stationRequirement, 15, TextAnchor.MiddleLeft, GoldenTitle, true, 44);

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

        // Línea breve y honesta: la receta está desbloqueada pero su estación aún no existe.
        // Se apoya en RecipeManager.HasAvailableStationFor para no duplicar reglas de compatibilidad.
        private static string MissingStationRequirement(RecipeSO recipe)
        {
            RecipeManager manager = RecipeManager.Instance;
            if (recipe == null || manager == null || !manager.IsRecipeUnlocked(recipe.recipeID)) return null;
            // En escenas sin cocina cargada (p. ej. Vicuña) no hay estaciones: no afirmar que faltan.
            if (CookingStation.allActiveStations.Count == 0 && ApplianceWorkstation.Active.Count == 0) return null;
            if (manager.HasAvailableStationFor(recipe)) return null;
            string requirement = "Requiere: " + DishStationName(recipe.requiredStation);
            return IsStationPlaced(recipe) ? requirement : requirement + " (cómpralo en Construir)";
        }

        // Distingue "no la tienes colocada" de "la tienes pero no está disponible ahora":
        // solo en el primer caso se invita a comprarla en Construir.
        private static bool IsStationPlaced(RecipeSO recipe)
        {
            foreach (CookingStation station in CookingStation.allActiveStations)
                if (station != null && ProductionProfiles.CanCook(station.stationType, recipe.requiredStation)) return true;
            ProductionAction action = ProductionProfiles.ForCooking(recipe.requiredStation);
            foreach (ApplianceWorkstation appliance in ApplianceWorkstation.Active)
                if (appliance != null && appliance.Action == action) return true;
            return false;
        }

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
            FieldInfo field = (recipe != null ? recipe.GetType().GetField("requiredDiscoveryFragments") : null);
            return field != null ? Mathf.Max(1, Convert.ToInt32(field.GetValue(recipe))) : 3;
        }

        private static int CollectedFragments(string recipeID)
        {
            // Lectura sin dependencia de compilación sobre el Lote 01. Listas guardadas con JsonUtility.
            SaveData save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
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
            var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            if (save == null) return new List<string>();
            if (save.recipeBookFavorites == null) save.recipeBookFavorites = new List<string>();
            return save.recipeBookFavorites;
        }

        private void ToggleBookFavorite(string id)
        {
            var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            if (save == null || string.IsNullOrWhiteSpace(id)) return;
            List<string> fav = Favorites();
            if (!fav.Remove(id)) fav.Add(id);
            SaveManager.Instance.MarkDirty();
        }

        public void ShowRecipeBookPage(RecipeSO recipe)
        {
            if (screenContent == null) EnsureUIBuilt();
            if (recipe == null) { ShowRecipeBook(); return; }
            BeginScreen(View.RecetaPagina, "HOJA DE RECETA");
            CreateButton("‹ Volver al recetario", SageLight, ShowRecipeBook, 46);
            bool known = IsBookRecipeUnlocked(recipe);
            bool secret = IsBookSecret(recipe);
            bool favorited = Favorites().Contains(recipe.recipeID);

            if (known) RenderDynamicBookSpread(recipe);
            RectTransform paper = AddCard("RecipePagePaper", known ? 368 : 328, bookPaper != null ? Color.white : ScreenCreamColor, bookPaper);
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
            ApplyIconSprite(dishImage, known ? (recipe.finishedDishSprite != null ? recipe.finishedDishSprite : recipe.icon) : bookLocked);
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
                if (ProductionProfiles.IsCraftApplianceStation(recipe.requiredStation))
                {
                    AddInfoText("Se prepara en el electrodoméstico " + DishStationName(recipe.requiredStation) +
                        "\nTiempo estimado: " + recipe.cookTimeSeconds.ToString("0.#") + " s", 78);
                }
                else
                {
                    AddInfoText("Estación: " + DishStationName(recipe.requiredStation) +
                        "\nTiempo estimado: " + recipe.cookTimeSeconds.ToString("0.#") + " s", 78);
                }
                string stationRequirement = MissingStationRequirement(recipe);
                if (!string.IsNullOrEmpty(stationRequirement)) AddInfoText(stationRequirement, 42);
                if (!string.IsNullOrWhiteSpace(recipe.description)) AddInfoText(recipe.description, 100);
                RenderBookStepDetails(recipe);
                if (ProductionProfiles.IsCraftApplianceStation(recipe.requiredStation))
                    AddInfoText("La receta se prepara en tu electrodoméstico físico (cómpralo en Construir), no desde el teléfono.", 76);
                else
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
                    {
                        string fragmentHint = CityAccessConfig.IsCityAccessAllowed(out _)
                            ? "Busca notas y objetos interactivos en Vicuña."
                            : "Busca notas en el restaurante.";
                        AddInfoText($"Fragmentos de hoja encontrados: {collected} / {required}.\n{fragmentHint}", 92);
                    }
                    if (mode == 1 || mode == 4)
                        AddInfoText("Podrías descubrirla al combinar ingredientes y técnicas en el Laboratorio.", 90);
                    if (mode == 3)
                        AddInfoText("Completa la misión del personaje que conoce este plato.", 72);
                }
                else AddInfoText("Avanza en tu aprendizaje culinario para aprender esta receta.", 73);
                if (secret)
                {
                    AddInfoText("Nivel mínimo: " + Mathf.Max(1, recipe.unlockLevel), 47);
                }
                else
                {
                    AddInfoText($"Nivel mínimo: {Mathf.Max(1, recipe.unlockLevel)}\nEstación requerida: {DishStationName(recipe.requiredStation)}", 76);
                }
                RecipeManager manager = RecipeManager.Instance;
                if (manager != null && !manager.CanUnlockRecipe(recipe, out string reason) && !string.IsNullOrWhiteSpace(reason))
                    AddInfoText(reason, 66);
                CreateButton("Guía de Experimentación", EmeraldGreen, ShowRecipeBookExperiment, 55);
            }
        }

        public void ShowRecipeBookExperiment()
        {
            if (screenContent == null) EnsureUIBuilt();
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
                ApplyIconSprite(sprite, ingredient.icon); sprite.preserveAspect=true; sprite.raycastTarget=false;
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
            CreateButton("CONSULTAR COMBINACIÓN", EmeraldGreen, DoBookExperiment, 63);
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
            // La experimentación es estrictamente física en las estaciones de cocina (CookStationUI)
            // El recetario del smartphone jamás consume materiales desde lejos.
            bookFeedback = "🧪 Para experimentar esta receta y combinar ingredientes reales, acércate presencialmente a una cocina, horno, freidora o parrilla en tu restaurante.";
            ShowRecipeBookExperiment();
        }
    }
}
