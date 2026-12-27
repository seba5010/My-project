using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Save;

namespace VillaDelChef.UI
{
    // Extensión no destructiva. Usa los métodos y el Canvas de PhoneUIController (Lote 02).
    public sealed partial class PhoneUIController
    {
        private string mockupShelf = "Todas";

        // Una sola lectura: antes se recargaban los perfiles por cada receta de cada sección.
        private static Dictionary<string, RecipeBookPresentationSO> bookProfiles;

        private RecipeBookPresentationSO FindBookProfile(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (bookProfiles == null || bookProfiles.Values.Any(x => x == null))
            {
                bookProfiles = new Dictionary<string, RecipeBookPresentationSO>();
                foreach (var profile in Resources.LoadAll<RecipeBookPresentationSO>("RecipeBook/Presentation"))
                    if (profile != null && !string.IsNullOrEmpty(profile.recipeID)) bookProfiles[profile.recipeID] = profile;
            }
            return bookProfiles.TryGetValue(id, out var found) ? found : null;
        }

        private RecipeBookShelf BookSectionOf(RecipeSO recipe)
        {
            if (recipe == null) return RecipeBookShelf.Otras;
            var profile = FindBookProfile(recipe.recipeID);
            return profile != null ? profile.shelf : RecipeBookPresentationSO.DefaultShelf(recipe);
        }

        private void PickBookShelf(string shelf)
        {
            mockupShelf = shelf;
            bookFilter = BookFilter.Todas;
            ShowRecipeBook();
        }

        private IEnumerable<RecipeSO> FilterMockupBookShelves(IEnumerable<RecipeSO> recipes) =>
            FilterMockupBookShelvesFor(mockupShelf, recipes);

        private static readonly string[][] BookShelves =
        {
            new[] { "Todas", "Todas" },
            new[] { "Tradicionales", "Tradicionales" },
            new[] { "Mar", "Del mar" },
            new[] { "Postres", "Postres y bebidas" },
            new[] { "Internacionales", "Internacionales" },
            new[] { "Otras", "Otras" },
            new[] { "Secretas", "Secretas" },
            new[] { "Experimentaciones", "Mis pruebas" },
        };

        private void RenderMockupShelves()
        {
            var all = GetDishMenuRecipes();
            // Una sección sin recetas no se ofrece, salvo que sea la abierta.
            var visible = BookShelves
                .Select(shelf => (code: shelf[0], caption: shelf[1], count: FilterMockupBookShelvesFor(shelf[0], all).Count()))
                .Where(shelf => shelf.count > 0 || shelf.code == mockupShelf).ToList();
            AddInfoText("SECCIONES", 42);
            int rows = Mathf.CeilToInt(visible.Count / 2f);
            RectTransform board = AddCard("BookShelves", rows * 51 + 4);
            GridLayoutGroup grid = board.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(188, 43);
            grid.spacing = new Vector2(8, 8);
            grid.padding = new RectOffset(10, 6, 6, 6);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            foreach (var shelf in visible)
            {
                bool open = mockupShelf == shelf.code;
                CreateSmallPillButton(board, $"{shelf.caption} · {shelf.count}", () => PickBookShelf(shelf.code),
                    open ? WarmAmber : new Color(.68f, .58f, .48f, 1f), 42, open);
            }
        }

        private IEnumerable<RecipeSO> FilterMockupBookShelvesFor(string shelf, IEnumerable<RecipeSO> recipes)
        {
            if (shelf == "Todas") return recipes;
            if (shelf == "Secretas") return recipes.Where(IsBookSecret);
            if (shelf == "Experimentaciones")
            {
                var records = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave?.experimentRecords : null);
                var ids = records == null ? new HashSet<string>() :
                    new HashSet<string>(records.Where(x => x != null).Select(x => x.recipeID));
                return recipes.Where(r => ids.Contains(r.recipeID));
            }
            if (Enum.TryParse(shelf, out RecipeBookShelf section))
                return recipes.Where(r => BookSectionOf(r) == section);
            return recipes;
        }

        private void RenderDynamicBookSpread(RecipeSO recipe)
        {
            if (recipe == null) return;
            // Libro creado como interfaz: NUNCA usar el PNG de muestra con una empanada fija.
            var reqs = (recipe.requiredIngredients ?? new List<IngredientRequirement>())
                .Where(x => x != null && x.ingredient != null).Take(3).ToList();
            // Los nombres largos ocupan dos renglones: la hoja crece con ellos en vez de cortarlos.
            string Line(IngredientRequirement r) => r.amount + "× " + r.ingredient.ingredientName;
            float LineHeight(IngredientRequirement r) => Line(r).Length > 17 ? 44f : 26f;
            RectTransform spread = AddCard("BookOpen_" + recipe.recipeID, 176f + reqs.Sum(r => LineHeight(r) + 3f),
                new Color(.55f,.31f,.18f,1f));
            var h = spread.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.padding = new RectOffset(8,8,8,8);
            h.spacing=4; h.childControlWidth=true; h.childControlHeight=true;
            h.childForceExpandWidth=true; h.childForceExpandHeight=true;
            RectTransform left = NewUIObject("PageLeft",spread).GetComponent<RectTransform>();
            RectTransform right = NewUIObject("PageRight",spread).GetComponent<RectTransform>();
            foreach (RectTransform page in new[]{left,right})
            {
                var img = page.gameObject.AddComponent<Image>();
                ApplySprite(img, bookPaper, new Color(1f,.95f,.84f,1f));
                var half = page.gameObject.AddComponent<LayoutElement>(); // las dos páginas, del mismo ancho
                half.minWidth=0; half.preferredWidth=0; half.flexibleWidth=1;
                var v = page.gameObject.AddComponent<VerticalLayoutGroup>();
                v.padding = new RectOffset(12,10,9,9);
                v.spacing=3; v.childControlWidth=true; v.childControlHeight=true;
                v.childForceExpandWidth=true; v.childForceExpandHeight=false;
            }
            AddLabel(left,recipe.recipeName,16,TextAnchor.MiddleCenter,DarkText,true,36);
            RectTransform art = NewUIObject("DynamicDishArt",left).GetComponent<RectTransform>();
            var artLayout = art.gameObject.AddComponent<LayoutElement>();
            artLayout.preferredHeight=100;
            Image sprite = art.gameObject.AddComponent<Image>();
            ApplyIconSprite(sprite, recipe.finishedDishSprite != null ? recipe.finishedDishSprite : recipe.icon);
            sprite.preserveAspect=true; sprite.raycastTarget=false;
            AddLabel(left,BookStars(recipe.recipeID),15,TextAnchor.MiddleCenter,WarmAmber,true,28);
            AddLabel(right,"INGREDIENTES",16,TextAnchor.MiddleCenter,DarkText,true,28);
            foreach(var req in reqs)
                AddLabel(right,Line(req),15,TextAnchor.MiddleLeft,DarkText,false,LineHeight(req));
            AddLabel(right,"PREPARACIÓN",16,TextAnchor.MiddleCenter,DarkText,true,26);
            var profile = FindBookProfile(recipe.recipeID);
            string step = profile != null && profile.preparationSteps != null && profile.preparationSteps.Count>0
                ? profile.preparationSteps[0] : "Consulta la estación de cocina";
            AddLabel(right,step,15,TextAnchor.MiddleCenter,DarkText,false,46);
            AddLabel(right,""+recipe.cookTimeSeconds.ToString("0.#")+" s",15,TextAnchor.MiddleCenter,MutedText,false,24);
        }

        private void RenderBookDiscoveryProgress(RecipeSO recipe)
        {
            if (recipe == null || !IsBookSecret(recipe)) return;
            int current = CollectedFragments(recipe.recipeID);
            int required = RequiredFragments(recipe);
            AddInfoText("FRAGMENTOS · " + current + " / " + required, 42);
            RectTransform track = AddCard("BookFragmentTrack", 23,new Color(.25f,.20f,.27f,1f));
            RectTransform fill = NewUIObject("BookFragmentFill",track).GetComponent<RectTransform>();
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(Mathf.Clamp01((float)current/Mathf.Max(1,required)),1f);
            fill.offsetMin=Vector2.zero;
            fill.offsetMax=Vector2.zero;
            Image img = fill.gameObject.AddComponent<Image>();
            img.color=new Color(.48f,.79f,.31f,1f);
            img.raycastTarget=false;
        }

        private void RenderBookStepDetails(RecipeSO recipe)
        {
            var profile = FindBookProfile(recipe.recipeID);
            if (profile == null || profile.preparationSteps == null || profile.preparationSteps.Count == 0)
                return;
            AddInfoText("PASOS DEL RECETARIO", 45);
            for(int i=0;i<profile.preparationSteps.Count;i++)
            {
                string step=profile.preparationSteps[i];
                if(!string.IsNullOrWhiteSpace(step)) AddInfoText((i+1)+". "+step, 76);
            }
        }
    }
}
