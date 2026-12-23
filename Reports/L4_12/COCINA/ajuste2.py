from pathlib import Path
def edit(file,*pairs):
 p=Path('Assets/_Projet/Scripts/'+file+'.cs')
 s=p.read_bytes()
 for a,b in pairs:
  nl=b'\r\n' if b'\r\n' in s else b'\n'
  a,b=[x.encode().replace(b'\n',nl) for x in (a,b)]
  assert s.count(a)==1,a
  s=s.replace(a,b)
 p.write_bytes(s)
edit('Core/RestaurantBootstrap',('var craftingStations = FindObjectsByType<CraftingStation>();\n            foreach (var cs in craftingStations)\n            {\n                if (cs != null)\n                {\n                    cs.RegisterWithGrid();','''var craftingStations = FindObjectsByType<CraftingStation>();
            foreach (var cs in craftingStations)
            {
                if (cs != null)
                {
                    if (cs.furnitureData != null && (cs.furnitureData.furnitureID == "station_molino" ||
                        cs.furnitureData.furnitureID == "station_mesaamasado" || cs.furnitureData.furnitureID == "station_procesador"))
                        KitchenFurniturePresentation.Ensure(cs);
                    cs.RegisterWithGrid();'''))
edit('Core/Editor/RestaurantSceneSetupEditor',('-7.20f, -10.25f, 0f), 1f, 5','-7.50f, -10.50f, 0f), 0.75f, 5'),('-6.10f, -10.20f, 0f), BasicPackCountertopScale, 5','-6.28f, -10.16f, 0f), BasicPackCountertopScale, 5'))
edit('Restaurant/KitchenPropFunctionsInstaller',('if (spiceShelf != null) installed += InstallIfMissing<SpiceShelfFunction>(spiceShelf, SpiceShelfColliderSize, SpiceShelfColliderOffset);','''if (spiceShelf != null)
            {
                var shelf = spiceShelf.GetComponent<SpriteRenderer>();
                if (shelf != null && shelf.sprite != null && shelf.sprite.name == "wall_shelf_spices")
                {
                    // El dibujo ocupa las 40 columnas centrales de 48.
                    var t = shelf.transform;
                    var scale = t.localScale;
                    scale.x *= 0.96f / Mathf.Max(0.001f, shelf.bounds.size.x * 40f / 48f);
                    t.localScale = scale;
                    t.position += Vector3.right * (-7.5f - shelf.bounds.center.x);
                }
                installed += InstallIfMissing<SpiceShelfFunction>(spiceShelf, SpiceShelfColliderSize, SpiceShelfColliderOffset);
            }'''))
edit('Building/KitchenFurniturePresentation',('            if (top && gridObject == null && showPreviewSurface)','''            bool freeMicrowave = !mounted && data.furnitureID == "station_microondas";
            if (!mounted && rotation == 0)
                FitFront(visual, width * cell, cell, (-depth * 0.5f + 0.06f) * cell);
            if (freeMicrowave || (top && gridObject == null && showPreviewSurface))'''),('                support.transform.localPosition +=','''                if (freeMicrowave)
                    FitFront(support, cell, cell, -0.44f * cell);
                else
                    support.transform.localPosition +='''),('        private void Fit(SpriteRenderer','''        // Caja opaca del arte frontal en píxeles desde arriba. No depende de la malla de importación.
        private void FitFront(SpriteRenderer sr, float width, float cell, float bottom)
        {
            if (sr.sprite == null) return;
            Rect ink;
            float height;
            switch (sr.sprite.name)
            {
                case "station_mesaamasado": ink = new Rect(7,16,50,46); height = 1.20f; break;
                case "station_prep_table_steel": ink = new Rect(2,7,45,25); height = 1.20f; break;
                case "station_sink_double": ink = new Rect(1,3,47,45); height = 1.55f; break;
                case "station_molino": ink = new Rect(12,6,46,56); height = 1.20f; break;
                case "station_microwave":
                    ink = new Rect(10,14,44,40); height = 0.78f; width *= 0.89f;
                    bottom += 1.04f * cell;
                    break;
                case "station_stove_pro": ink = new Rect(10,13,45,43); height = 1.22f; break;
                case "station_oven_industrial": ink = new Rect(10,18,44,45); height = 1.22f; break;
                case "station_fryer_basket": ink = new Rect(1,4,31,44); height = 1.35f; break;
                default: return;
            }
            float dx = width * 0.985f / ink.width;
            float dy = height * cell / ink.height;
            var parent = transform.lossyScale;
            float sx = Mathf.Max(0.001f, Mathf.Abs(parent.x));
            float sy = Mathf.Max(0.001f, Mathf.Abs(parent.y));
            var sprite = sr.sprite;
            sr.transform.localScale = new Vector3(dx / sx, dy / sy, 1) * sprite.pixelsPerUnit;
            float cx = (sprite.pivot.x - ink.center.x) * (sr.flipX ? -1 : 1);
            sr.transform.localPosition = new Vector3(cx * dx / sx,
                (bottom + (sprite.pivot.y - sprite.rect.height + ink.yMax) * dy) / sy, 0);
        }

        private void Fit(SpriteRenderer'''))
