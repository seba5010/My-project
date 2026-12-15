using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Cooking;
using VillaDelChef.Economy;
using VillaDelChef.Inventory;
using VillaDelChef.ScriptableObjects;
using K=VillaDelChef.UI.KitchenReferenceLayout;
namespace VillaDelChef.UI
{
    // Small auxiliary sheet uses the approved recipe UI's own colors, buttons and type.
    public class KitchenEquipmentView:MonoBehaviour
    {
        private static GameObject sheet;
        public static void Open(bool supplies)
        {
            if(sheet!=null)Destroy(sheet);
            sheet=new GameObject("KitchenEquipment",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            var canvas=sheet.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=190;
            var scaler=sheet.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1350,727);scaler.matchWidthOrHeight=0.5f;
            var panel=K.Shape(sheet.transform,"Panel",675,355,980,590,KitchenGlyph.Rounded,K.Cream).transform;
            panel.GetComponent<KitchenReferenceGraphic>().raycastTarget=true;
            K.Text(panel,"Title",490,38,830,40,supplies?"Almacén de cocina":"Utensilios reutilizables",30,K.Ink,false);
            K.Button(panel,"Close",936,34,48,40,"×",()=>Destroy(sheet),K.Gold,K.Gold);
            if(supplies)
            {
                K.Text(panel,"Explanation",490,94,850,50,"Compra insumos para cafetera y hervidor. Cada compra agrega una unidad.",22,K.Ink,false);
                string[] ids={"ing_agua_potable","ing_cafe_molido","ing_te_seco"};
                for(int i=0;i<ids.Length;i++)
                {
                    var item=Resources.Load<IngredientSO>("Ingredients/"+ids[i]);if(item==null)continue;
                    int y=180+i*100;
                    K.Image(panel,"Supply",160,y,65,65,item.icon);
                    K.Text(panel,"SupplyName",440,y,420,65,item.ingredientName+" · "+item.buyPrice+" monedas",24,K.Ink,false);
                    K.Button(panel,"Buy",800,y,190,55,"Comprar",()=>Buy(item),K.Green,K.Green);
                }
            }
            else
            {
                KitchenEquipment.EnsureStarterKit();var tools=KitchenEquipment.Tools;
                for(int i=0;i<tools.Length;i++)
                {
                    var tool=tools[i];int col=i%5,row=i/5;
                    K.Image(panel,"Tool",100+col*192,140+row*148,104,92,tool.front);
                    K.Text(panel,"Name",100+col*192,206+row*148,184,40,tool.toolName,17,K.Ink,false);
                }
                K.Text(panel,"Footnote",490,557,880,30,"Se usan durante la preparación y no se consumen como ingredientes.",20,K.Ink,false);
            }
        }
        private static void Buy(IngredientSO item)
        {
            var stock=InventoryManager.Instance;var economy=EconomyManager.Instance;
            if(item==null||stock==null||economy==null)return;
            if(!economy.SpendCoins(item.buyPrice)){FloatingTextManager.Instance?.ShowWarning("Monedas insuficientes",Vector3.zero);return;}
            stock.AddItem(item.ingredientID,1);Save.SaveManager.Instance?.MarkDirty();
            var actor=KitchenActor.DefaultActor;
            bool actorIsHelper=actor!=null&&actor.GetComponent<Workers.WorkerController>()!=null;
            Vector3 feedbackPos=actor!=null&&(!actorIsHelper||Workers.WorkerController.ShowHelperBubbles)
                ? actor.transform.position+Vector3.up
                : (Characters.PlayerController.Instance!=null?Characters.PlayerController.Instance.transform.position+Vector3.up:Vector3.zero);
            FloatingTextManager.Instance?.ShowSuccess("+1 "+item.ingredientName,feedbackPos);
        }
    }
}
