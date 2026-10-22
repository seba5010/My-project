#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTools
{
    // Accion manual y reversible. No modifica instancias, posiciones, NPC ni guardados.
    public static class Lote03MesonSkinEditor
    {
        private const string CounterAsset = "Assets/_Projet/Resources/Furniture/counter_delivery.asset";
        private const string NewArt = "Assets/_Projet/Art/Furniture/Kitchen/Stations/Lote03/";
        private const string OriginalArt = "Assets/_Projet/Art/Furniture/Counters/";

        [MenuItem("Villa del Chef/Lote 03/Aplicar visual opcional al mostrador")]
        private static void Apply() { Change(true); }

        [MenuItem("Villa del Chef/Lote 03/Restaurar aspecto original del mostrador")]
        private static void Restore() { Change(false); }

        private static void Change(bool upgraded)
        {
            var furniture = AssetDatabase.LoadAssetAtPath<FurnitureSO>(CounterAsset);
            if (furniture == null) { Debug.LogError("[Lote03] No existe el FurnitureSO del mostrador. No se modifica nada."); return; }
            string dir = upgraded ? NewArt : OriginalArt;
            string front = upgraded ? "counter_service_steel_v2_front.png" : "counter_delivery.png";
            string back = upgraded ? "counter_service_steel_v2_back.png" : "counter_delivery_back.png";
            string side = upgraded ? "counter_service_steel_v2_side.png" : "counter_delivery_side.png";
            var f = AssetDatabase.LoadAssetAtPath<Sprite>(dir + front);
            var b = AssetDatabase.LoadAssetAtPath<Sprite>(dir + back);
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(dir + side);
            if (f == null || b == null || s == null)
            {
                Debug.LogError("[Lote03] Faltan PNG importados: " + dir + ". No se realiza ningun cambio."); return;
            }
            string title = upgraded ? "Aplicar apariencia opcional" : "Restaurar apariencia original";
            if (!EditorUtility.DisplayDialog("Lote 03 - " + title,
                "Se cambiaran SOLO referencias de sprites de counter_delivery.asset. Las partidas existentes conservaran sus muebles, aunque veran la apariencia seleccionada. Antes de seguir, respalda los archivos originales.",
                "Confirmar", "Cancelar")) return;
            Undo.RecordObject(furniture, "Lote03 Visual counter_delivery");
            furniture.spriteFront = f;
            furniture.spriteBack = b;
            furniture.spriteSideRight = s;
            furniture.spriteSideLeft = null; // GridObject realiza flipX del perfil derecho
            furniture.shopIcon = f;
            EditorUtility.SetDirty(furniture);
            AssetDatabase.SaveAssets();
            Debug.Log("[Lote03] Actualizacion visual completada; volver a escena y verificar sorting, tamano, camara y colisiones en Play.");
        }
    }
}
#endif
