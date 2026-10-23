#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTools
{
    public static class UatSpriteProbe
    {
        public static void Run()
        {
            foreach (RecipeSO recipe in Resources.LoadAll<RecipeSO>("Recipes"))
            {
                if (recipe == null || recipe.recipeID != "rec_completo_italiano") continue;
                Sprite sprite = recipe.finishedDishSprite != null ? recipe.finishedDishSprite : recipe.icon;
                Debug.Log($"[UatSpriteProbe] recipe={recipe.recipeID} icon={(recipe.icon != null ? recipe.icon.name : "NULL")} " +
                    $"dish={(recipe.finishedDishSprite != null ? recipe.finishedDishSprite.name : "NULL")} " +
                    $"sprite={(sprite != null ? sprite.name : "NULL")} rect={(sprite != null ? sprite.rect.ToString() : "N/A")} textureRect={(sprite != null ? sprite.textureRect.ToString() : "N/A")} packed={(sprite != null && sprite.packed)} " +
                    $"tex={(sprite != null && sprite.texture != null ? $"{sprite.texture.width}x{sprite.texture.height}" : "NULL")} " +
                    $"ppu={(sprite != null ? sprite.pixelsPerUnit : 0f)} path={(sprite != null ? AssetDatabase.GetAssetPath(sprite) : "N/A")} " +
                    $"readable={(sprite != null && sprite.texture != null && sprite.texture.isReadable)}");
            }
            Sprite direct = Resources.Load<Sprite>("Food/InUse/PreparedDishes/rec_completo_italiano");
            Debug.Log($"[UatSpriteProbe] direct={(direct != null ? direct.name : "NULL")} " +
                $"rect={(direct != null ? direct.textureRect.ToString() : "N/A")} " +
                $"tex={(direct != null && direct.texture != null ? $"{direct.texture.width}x{direct.texture.height}" : "NULL")} " +
                $"ppu={(direct != null ? direct.pixelsPerUnit : 0f)} path={(direct != null ? AssetDatabase.GetAssetPath(direct) : "N/A")}");
        }
    }
}
#endif
