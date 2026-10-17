using UnityEngine;
namespace VillaDelChef.ScriptableObjects
{
    [CreateAssetMenu(menuName="VillaDelChef/Utensilio reutilizable")]
    public class KitchenToolSO:ScriptableObject
    {
        public string toolID,toolName;
        public bool displayOnWorkSurface;
        public Sprite front,back,right,left;
        public Sprite View(int degrees)
        {
            switch((degrees%360+360)%360){case 90:return right;case 180:return back;case 270:return left;default:return front;}
        }
        public bool Complete=>front!=null&&back!=null&&right!=null&&left!=null;
    }
}
