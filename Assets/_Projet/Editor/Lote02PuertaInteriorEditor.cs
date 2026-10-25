#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Restaurant;

namespace VillaDelChef.EditorTools
{
    /// <summary>
    /// Reparacion conservadora del vano inicial: no se ejecuta al abrir
    /// una partida y solo cambia la escena actualmente abierta tras clic manual.
    /// </summary>
    public static class Lote02PuertaInteriorEditor
    {
        private const string Art = "Assets/_Projet/Art/Construction/";
        private static readonly Vector2Int DoorCell = new Vector2Int(12, 6);
        private static readonly Vector2Int MissingWallOrigin = new Vector2Int(13, 6);
        private static readonly Vector2Int CounterCell = new Vector2Int(15, 6);

        [MenuItem("Villa del Chef/Lote 02/1 - Diagnosticar puerta interior")]
        public static void Diagnose()
        {
            GridManager grid = Object.FindAnyObjectByType<GridManager>();
            GameObject door = GameObject.Find("Door_Kitchen");
            GameObject wallL = GameObject.Find("Wall_Kitchen_Partition_Left");
            GameObject wallR = GameObject.Find("Wall_Kitchen_Partition_Right");
            GameObject wallMiddle = GameObject.Find("Wall_Kitchen_Partition_Middle");
            var problems = new List<string>();
            if (grid == null) problems.Add("Falta GridManager en la escena.");
            if (door == null) problems.Add("Falta Door_Kitchen.");
            if (wallL == null || wallR == null) problems.Add("Falta pared izquierda o derecha.");
            if (wallMiddle == null) problems.Add("Falta cerrar el hueco lateral x13..14, y6.");
            if (door != null)
            {
                var trigger = door.GetComponent<BoxCollider2D>();
                if (trigger == null || !trigger.isTrigger) problems.Add("Door_Kitchen necesita collider trigger.");
                if (door.GetComponent<DoorController>() == null) problems.Add("Door_Kitchen necesita DoorController.");
            }
            if (grid != null)
            {
                foreach (var obj in Object.FindObjectsByType<GridObject>())
                {
                    if (obj == null || obj.furnitureData == null) continue;
                    bool hit = obj.gridPosition.x < 15 && obj.gridPosition.x + obj.CurrentSizeX > 13 &&
                               obj.gridPosition.y <= 6 && obj.gridPosition.y + obj.CurrentSizeY > 6;
                    if (hit) problems.Add("Mueble ocupa x13..14 y6: " + obj.name);
                }
            }
            string msg = problems.Count == 0 ? "Vano aparentemente correcto. Probar recorrido en Play Mode." : string.Join("\n", problems);
            Debug.Log("[Lote02] " + msg);
            EditorUtility.DisplayDialog("Lote 02 - Diagnostico", msg, "Aceptar");
        }

        [MenuItem("Villa del Chef/Lote 02/2 - Reparar vano en escena abierta")]
        public static void Repair()
        {
            GridManager grid = Object.FindAnyObjectByType<GridManager>();
            GameObject door = GameObject.Find("Door_Kitchen");
            GameObject wallL = GameObject.Find("Wall_Kitchen_Partition_Left");
            GameObject wallR = GameObject.Find("Wall_Kitchen_Partition_Right");
            if (grid == null || door == null || wallL == null || wallR == null)
            {
                EditorUtility.DisplayDialog("Lote 02", "No se encontro el plano inicial completo. Abrir 02_Restaurant y ejecutar diagnostico.", "Aceptar");
                return;
            }
            foreach (var furniture in Object.FindObjectsByType<GridObject>())
            {
                if (furniture == null || furniture.furnitureData == null) continue;
                bool overlaps = furniture.gridPosition.x < 15 && furniture.gridPosition.x + furniture.CurrentSizeX > 13 &&
                                furniture.gridPosition.y <= 6 && furniture.gridPosition.y + furniture.CurrentSizeY > 6;
                if (overlaps)
                {
                    EditorUtility.DisplayDialog("Lote 02", "La casilla de reparacion esta ocupada por " + furniture.name + ". No se movio ni borro ningun mueble.", "Aceptar");
                    return;
                }
            }
            if (!EditorUtility.DisplayDialog("Lote 02 - Confirmar", "Crear pared de 2 casillas (13,6) y sincronizar la puerta EXISTENTE (12,6). No se modifica ningun guardado.", "Aplicar", "Cancelar")) return;

            GameObject middle = GameObject.Find("Wall_Kitchen_Partition_Middle");
            if (middle == null)
            {
                Sprite wallSprite = AssetDatabase.LoadAssetAtPath<Sprite>(Art + "wall_kitchen_partition.png");
                if (wallSprite == null)
                {
                    Debug.LogError("[Lote02] Falta wall_kitchen_partition.png; no se realizaron cambios.");
                    return;
                }
                middle = new GameObject("Wall_Kitchen_Partition_Middle");
                Undo.RegisterCreatedObjectUndo(middle, "Lote02 pared interior");
                middle.transform.SetParent(wallL.transform.parent, false);
                var render = middle.AddComponent<SpriteRenderer>();
                render.sprite = wallSprite;
                render.drawMode = SpriteDrawMode.Tiled;
                render.sortingLayerID = wallL.GetComponent<SpriteRenderer>().sortingLayerID;
                render.sortingOrder = 3;
                var collider = middle.AddComponent<BoxCollider2D>();
                collider.isTrigger = false;
            }
            float cell = grid.cellSize;
            Undo.RecordObject(middle.transform, "Lote02 posicion de pared");
            middle.transform.position = grid.GridToWorld(MissingWallOrigin, 2, 1);
            var sr = middle.GetComponent<SpriteRenderer>();
            if (sr != null) { Undo.RecordObject(sr, "Lote02 tamanio sprite"); sr.drawMode = SpriteDrawMode.Tiled; sr.size = new Vector2(2 * cell, cell); }
            var col = middle.GetComponent<BoxCollider2D>();
            if (col != null) { Undo.RecordObject(col, "Lote02 collider"); col.isTrigger = false; col.size = new Vector2(2 * cell, cell); }

            Undo.RecordObject(door.transform, "Lote02 puerta posicion");
            door.transform.position = grid.GridToWorld(DoorCell) + new Vector3(0, .15f * cell, 0);
            var trigger = door.GetComponent<BoxCollider2D>();
            if (trigger == null) trigger = Undo.AddComponent<BoxCollider2D>(door);
            Undo.RecordObject(trigger, "Lote02 puerta collider");
            trigger.isTrigger = true;
            trigger.size = new Vector2(1.25f * cell, 1.75f * cell);

            var controller = door.GetComponent<DoorController>();
            if (controller == null) controller = Undo.AddComponent<DoorController>(door);
            Undo.RecordObject(controller, "Lote02 sprites");
            controller.spriteClosed = AssetDatabase.LoadAssetAtPath<Sprite>(Art + "Doors/door_cantina_wood_closed.png");
            controller.spriteOpen = AssetDatabase.LoadAssetAtPath<Sprite>(Art + "Doors/door_cantina_wood_open.png");
            if (door.GetComponent<KitchenPartitionGridSync>() == null) Undo.AddComponent<KitchenPartitionGridSync>(door);
            EditorUtility.SetDirty(door);
            EditorUtility.SetDirty(middle);
            EditorSceneManager.MarkSceneDirty(door.scene);
            Debug.Log("[Lote02] Escena preparada: puerta x12,6; pared extra x13..14,6; pase x15..17,6 preservado. GUARDAR ESCENA y probar en Play.");
        }
    }
}
#endif
