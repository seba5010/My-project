using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.Cooking;
using VillaDelChef.Discovery;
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
#pragma warning disable CS0649
        private string bookResultSpritePath;
#pragma warning restore CS0649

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
            AddInfoText($"{learned} conocidas · {secret} secretas · {Favorites().Count} favoritas", 50);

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
            CreateButton("CUADERNO DE SECRETOS", EmeraldGreen, ShowRecipeBookExperiment, 57);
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
                        "\n" + RecipeTimeText(recipe), 100);
                }
                else
                {
                    AddInfoText("Estación: " + DishStationName(recipe.requiredStation) +
                        "\n" + RecipeTimeText(recipe), 100);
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
                        AddInfoText("Podrías descubrirla combinando ingredientes en las estaciones de tu cocina.", 90);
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
                CreateButton("Cuaderno de secretos", EmeraldGreen, ShowRecipeBookExperiment, 55);
            }
        }

        public void ShowRecipeBookExperiment()
        {
            if (screenContent == null) EnsureUIBuilt();
            if (iconRecipeBook == null || bookLocked == null) LoadRecipeBookResources();
            BeginScreen(View.RecetarioLaboratorio, "CUADERNO DE SECRETOS");

            RectTransform intro = AddCard("SecretNotebookBanner", 96, ScreenCreamColor, bookPaper);
            AddLabel(intro, "Anotaciones de recetas secretas.\nExperimenta en tu cocina para descubrirlas.",
                16, TextAnchor.MiddleCenter, DarkText, true);

            List<RecipeSO> secrets = RecipeManager.ExcludeHiddenInV1(GetDishMenuRecipes())
                .Where(r => r != null && r.discoveryMode != RecipeDiscoveryMode.Automatico)
                .OrderBy(r => IsBookRecipeUnlocked(r) ? 1 : 0)
                .ThenBy(r => Math.Max(1, Math.Max(r.unlockLevel, r.minExperimentLevel)))
                .ThenBy(r => r.recipeID, StringComparer.Ordinal)
                .ToList();

            if (secrets.Count == 0)
            {
                AddInfoText("No hay recetas secretas registradas por ahora.", 72);
            }
            else
            {
                var save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
                var records = save != null ? save.experimentRecords : null;
                var ingById = new Dictionary<string, string>(StringComparer.Ordinal);
                foreach (var ing in Resources.LoadAll<IngredientSO>("Ingredients"))
                {
                    if (ing != null && !string.IsNullOrEmpty(ing.ingredientID) && !ingById.ContainsKey(ing.ingredientID))
                        ingById[ing.ingredientID] = ing.ingredientName;
                }

                foreach (RecipeSO recipe in secrets)
                {
                    CreateSecretNotebookCard(recipe, records, ingById);
                }
            }

            CreateButton("Ir a la tienda", EmeraldGreen, ShowShop, 48);
            CreateButton("Volver al recetario", SageLight, ShowRecipeBook, 46);
        }

        private void CreateSecretNotebookCard(
            RecipeSO recipe,
            List<RecipeExperimentSaveEntry> records,
            Dictionary<string, string> ingNames)
        {
            bool learned = IsBookRecipeUnlocked(recipe);
            RecipeExperimentSaveEntry record = records != null
                ? records.Find(x => x != null && x.recipeID == recipe.recipeID)
                : null;
            record?.EnsureLists();

            string title = learned ? recipe.recipeName : "???";
            string riddle = PistasExperimento.Adivinanza(recipe);
            int minLevel = Math.Max(1, Math.Max(recipe.unlockLevel, recipe.minExperimentLevel));
            string station = DishStationName(recipe.requiredStation);
            int attempts = record != null ? record.attempts : 0;

            var distinctReqIds = new HashSet<string>(StringComparer.Ordinal);
            if (recipe.requiredIngredients != null)
            {
                foreach (var req in recipe.requiredIngredients)
                    if (req != null && req.ingredient != null && !string.IsNullOrEmpty(req.ingredient.ingredientID))
                        distinctReqIds.Add(req.ingredient.ingredientID);
            }

            var confirmedNames = new List<string>();
            if (learned && recipe.requiredIngredients != null)
            {
                foreach (var req in recipe.requiredIngredients)
                    if (req != null && req.ingredient != null)
                        confirmedNames.Add(req.ingredient.ingredientName);
            }
            else if (record != null && record.confirmedIngredients != null)
            {
                foreach (string id in record.confirmedIngredients)
                    confirmedNames.Add(ingNames.TryGetValue(id, out string n) ? n : id);
            }

            string confirmedLine = confirmedNames.Count > 0
                ? "Confirmados: " + string.Join(", ", confirmedNames)
                : "Confirmados: ninguno todavía";

            bool allConfirmed = distinctReqIds.Count > 0 && record != null &&
                record.confirmedIngredients != null &&
                distinctReqIds.All(id => record.confirmedIngredients.Contains(id));

            string techLine;
            if (recipe.discoveryMode == RecipeDiscoveryMode.Fragmentos)
            {
                int found = CollectedFragments(recipe.recipeID);
                int req = RequiredFragments(recipe);
                techLine = $"Hojas: {found} de {req}";
            }
            else if (learned || allConfirmed)
            {
                techLine = "Técnica: " + PistasExperimento.NombreTecnica(recipe.experimentMethod);
            }
            else
            {
                techLine = "Técnica: ?";
            }

            RectTransform card = AddCard("SecretNotebook_" + recipe.recipeID, 250);
            VerticalLayoutGroup v = card.gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(12, 12, 10, 10);
            v.spacing = 4;
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;

            RectTransform topRow = NewUIObject("Header", card).GetComponent<RectTransform>();
            LayoutElement topLe = topRow.gameObject.AddComponent<LayoutElement>();
            topLe.minHeight = topLe.preferredHeight = 62;
            HorizontalLayoutGroup h = topRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 10;
            h.childAlignment = TextAnchor.MiddleLeft;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = false;

            RectTransform art = NewUIObject("DishArt", topRow).GetComponent<RectTransform>();
            LayoutElement artLe = art.gameObject.AddComponent<LayoutElement>();
            artLe.minWidth = artLe.preferredWidth = 56;
            artLe.minHeight = artLe.preferredHeight = 56;
            Image artImg = art.gameObject.AddComponent<Image>();
            Sprite dishSprite = recipe.finishedDishSprite != null ? recipe.finishedDishSprite : recipe.icon;
            ApplyIconSprite(artImg, dishSprite != null ? dishSprite : bookLocked);
            artImg.preserveAspect = true;
            artImg.raycastTarget = false;
            artImg.color = learned ? Color.white : new Color(0.10f, 0.08f, 0.08f, 0.90f);

            RectTransform titleCol = NewUIObject("TitleCol", topRow).GetComponent<RectTransform>();
            LayoutElement titleLe = titleCol.gameObject.AddComponent<LayoutElement>();
            titleLe.flexibleWidth = 1;
            AddFullText(titleCol, $"{title}\n{station} · Nivel {minLevel}", 16, TextAnchor.MiddleLeft, DarkText, true);

            AddLabel(card, riddle, 15, TextAnchor.MiddleLeft, MutedText, false, 48);
            AddLabel(card, confirmedLine, 15, TextAnchor.MiddleLeft, learned ? EmeraldGreen : DarkText, false, 38);
            AddLabel(card, $"{techLine} · Pruebas: {attempts}", 15, TextAnchor.MiddleLeft, DarkText, false, 28);
        }
    }
}
