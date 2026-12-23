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

        private RecipeBookPresentationSO FindBookProfile(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            return Resources.LoadAll<RecipeBookPresentationSO>("RecipeBook/Presentation")
                .FirstOrDefault(x => x != null && x.recipeID == id);
        }

        private RecipeBookShelf BookSectionOf(RecipeSO recipe)
        {
            if (recipe == null) return RecipeBookShelf.Otras;
            var profile = FindBookProfile(recipe.recipeID);
            if (profile != null) return profile.shelf;
            // Solo Postre está definido inequívocamente en el esquema original.
            return recipe.category == RecipeCategory.Postre ? RecipeBookShelf.Postres : RecipeBookShelf.Otras;
        }

        private void PickBookShelf(string shelf)
        {
            mockupShelf = shelf;
            bookFilter = BookFilter.Todas;
            ShowRecipeBook();
        }

        private IEnumerable<RecipeSO> FilterMockupBookShelves(IEnumerable<RecipeSO> recipes)
        {
            if (mockupShelf == "Todas") return recipes;
            if (mockupShelf == "Secretas") return recipes.Where(IsBookSecret);
            if (mockupShelf == "Experimentaciones")
            {
                var tries = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave?.experimentRecords : null);
                HashSet<string> tried = tries == null ? new HashSet<string>() :
                    new HashSet<string>(tries.Where(x => x != null).Select(x => x.recipeID));
                return recipes.Where(r => tried.Contains(r.recipeID));
            }
            if (Enum.TryParse(mockupShelf, out RecipeBookShelf selected))
                return recipes.Where(r => BookSectionOf(r) == selected);
            return recipes;
        }

        private void RenderMockupShelves()
        {
            var all = GetDishMenuRecipes();
            AddInfoText("SECCIONES DEL RECETARIO · VILLA DEL CHEF", 42);
            var shelves = new []
            {
                new [] { "Todas", "Todas las recetas" },
                new [] { "Tradicionales", "Platos tradicionales" },
                new [] { "Mar", "Comida del mar" },
                new [] { "Postres", "Postres y bebidas" },
                new [] { "Internacionales", "Comida internacional" },
                new [] { "Secretas", "Recetas secretas" },
                new [] { "Experimentaciones", "Mis experimentaciones" },
                new [] { "Otras", "Otras preparaciones" },
            };
            foreach (string[] section in shelves)
            {
                string code = section[0], caption = section[1];
                int count = FilterMockupBookShelvesFor(code, all).Count();
                RectTransform panel = AddCard("BookShelf_" + code, 50,
                    mockupShelf == code ? new Color(0.90f, .72f, .44f, 1f) : ScreenCreamColor);
                Text label = AddFullText(panel, caption + "   " + count, 17,
                    TextAnchor.MiddleCenter, DarkText, true);
                label.raycastTarget = false;
                var btn = panel.gameObject.AddComponent<Button>();
                btn.targetGraphic = panel.GetComponent<Image>();
                ApplyButtonColors(btn);
                btn.onClick.AddListener(() => PickBookShelf(code));
            }
            AddInfoText("Sección: " + mockupShelf + " · " +
                FilterMockupBookShelves(all).Count() + " recetas", 42);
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
            RectTransform spread = AddCard("BookOpen_" + recipe.recipeID, 246,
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
                var v = page.gameObject.AddComponent<VerticalLayoutGroup>();
                v.padding = new RectOffset(8,8,7,7);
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
            var reqs = recipe.requiredIngredients == null ? new List<IngredientRequirement>() : recipe.requiredIngredients;
            foreach(var req in reqs.Where(x => x != null && x.ingredient != null).Take(3))
                AddLabel(right,req.amount+"× "+req.ingredient.ingredientName,15,TextAnchor.MiddleLeft,DarkText,false,30);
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
