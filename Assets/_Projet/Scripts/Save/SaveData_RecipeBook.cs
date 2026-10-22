using System;
using System.Collections.Generic;
namespace VillaDelChef.Save
{
    // List compatible con JsonUtility, sin Dictionary serializado.
    public partial class SaveData
    {
        public List<string> recipeBookFavorites = new List<string>();
    }
}
