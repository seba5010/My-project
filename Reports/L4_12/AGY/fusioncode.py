from pathlib import Path
b=Path('Assets/_Projet/Scripts/Building')
def edit(file,old,new):
 p=b/file
 s=p.read_text(encoding='utf8')
 assert old in s,old
 p.write_text(s.replace(old,new),encoding='utf8')
edit('KitchenModuleJoin.cs','        internal static bool NeedsBase','''        // Las parejas se forman de oeste a este. Una mesa se prolonga sin límite.
        internal static void PresentRow(List<GridObject> row, HashSet<Vector2Int> cells)
        {
            var fronts = row.FindAll(o => o.rotationDegrees == 0 && o.furnitureData.useKitchenModules &&
                Front(o.furnitureData.furnitureID) != null);
            fronts.Sort((a, b) => a.gridPosition.x.CompareTo(b.gridPosition.x));
            bool Adjacent(int i) => i >= 0 && i + 1 < fronts.Count &&
                Front(fronts[i].furnitureData.furnitureID) == Front(fronts[i+1].furnitureData.furnitureID) &&
                fronts[i].gridPosition + Vector2Int.right * fronts[i].CurrentSizeX == fronts[i+1].gridPosition;

            bool pairedLeft = false;
            for (int i = 0; i < fronts.Count; i++)
            {
                GridObject obj = fronts[i];
                string id = Front(obj.furnitureData.furnitureID);
                bool continuous = id == "kitchen_worktop" || id == "station_mesaamasado" || id == "counter_delivery";
                bool left = continuous ? Adjacent(i-1) : pairedLeft;
                bool right = (continuous || !left) && id != "kitchen_dish_rack" && Adjacent(i);
                pairedLeft = !continuous && right;
                string suffix = At(cells, obj.gridPosition, obj.CurrentSizeX);
                if (left || right)
                {
                    // Un vecino de otro tipo comparte el labio, pero conserva su propio cuerpo.
                    bool outerJoin = suffix == "med" && left != right;
                    suffix = "par_" + Suffix(left, right) + (outerJoin ? "_ext" : "");
                }
                KitchenFurniturePresentation.Ensure(obj, suffix);
            }
            foreach (var obj in row)
                if (obj.rotationDegrees != 0 && Front(obj.furnitureData.furnitureID) != null)
                    KitchenFurniturePresentation.Ensure(obj, "solo");
        }

        internal static bool NeedsBase''')
edit('KitchenRunContinuity.cs','''            foreach (var obj in modules)
            {
                if (KitchenModuleJoin.Front(obj.furnitureData.furnitureID) == null) continue;
                KitchenFurniturePresentation.Ensure(obj, KitchenModuleJoin.At(cells, obj.gridPosition, obj.CurrentSizeX));
            }''','''            KitchenModuleJoin.PresentRow(modules, cells);''')
edit('KitchenFurniturePresentation.cs','using UnityEngine;', 'using UnityEngine;\nusing VillaDelChef.Cooking;')
edit('KitchenFurniturePresentation.cs','        private void LateUpdate() { if (gridObject != null) data = gridObject.furnitureData; if (data != null) RefreshIfDirty(); }','''        private SpriteRenderer pot;
        private CookingStation stove;
        private ApplianceWorkstation appliance;
        private static Sprite[] potFrames;

        public static int PotFrame(StationState state, float seconds)
        {
            if (state != StationState.Cooking && state != StationState.Burnt) return 0;
            return (state == StationState.Burnt ? 9 : 1) + Mathf.FloorToInt(seconds * 9f) % 8;
        }

        private void LateUpdate()
        {
            if (gridObject != null) data = gridObject.furnitureData;
            if (data != null) RefreshIfDirty();
            if (pot != null && pot.enabled) UpdatePot();
        }

        private void UpdatePot()
        {
            var state = stove != null ? stove.State : appliance != null ? appliance.State : StationState.Idle;
            pot.sprite = potFrames[PotFrame(state, Time.time)];
        }

        private void RefreshUtensils(bool front)
        {
            bool gas = data.furnitureID == "stove_01";
            if (pot != null) pot.enabled = false;
            if (!gas && data.furnitureID != "station_mesaamasado") return;
            if (gas && front)
            {
                if (potFrames == null || potFrames.Length != 17 || potFrames[0] == null)
                {
                    potFrames = Resources.LoadAll<Sprite>("Furniture/Unidos/stove_01/olla");
                    System.Array.Sort(potFrames, (a,b) => string.CompareOrdinal(a.name, b.name));
                }
                if (potFrames.Length != 17) return;
                if (pot == null)
                {
                    pot = new GameObject("Olla", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
                    pot.transform.SetParent(visual.transform, false);
                }
                stove = GetComponent<CookingStation>();
                appliance = GetComponent<ApplianceWorkstation>();
                pot.enabled = true;
                pot.transform.localPosition = new Vector3(-13, 19, 0) / 32f;
                pot.sortingLayerID = visual.sortingLayerID;
                pot.sortingOrder = Mathf.Min(8, visual.sortingOrder + 1);
                pot.sharedMaterial = visual.sharedMaterial;
                pot.color = visual.color;
                UpdatePot();
            }
            // Conservar los sockets y sus ocupantes funcionales de partidas anteriores.
            foreach (var sr in GetComponentsInChildren<SpriteRenderer>(true))
                if (sr.name == "Prop_CookingPot" || sr.name == "Prop_Prep_CuttingBoard" || sr.name == "Prop_Prep_ChefKnife")
                    sr.forceRenderingOff = front;
        }''')
edit('KitchenFurniturePresentation.cs','            if (data.furnitureID == "stove_01" && gridObject != null &&','            RefreshUtensils(rotation == 0 && !mounted);\n            if (data.furnitureID == "stove_01" && gridObject != null &&')
edit('../Cooking/CookingStation.cs','            if (freeSocket != null && host.TryGetSocketId','''            // Reservar visualmente la hornilla izquierda para la olla animada.
            if (furnitureData != null && furnitureData.furnitureID == "stove_01" && rotationDegrees == 0 &&
                host.GetSocket("hornilla_der") is Transform right)
                freeSocket = host.GetClosestFreeSocket(SocketKind.Hornilla, right.position) ?? freeSocket;
            if (freeSocket != null && host.TryGetSocketId''')
