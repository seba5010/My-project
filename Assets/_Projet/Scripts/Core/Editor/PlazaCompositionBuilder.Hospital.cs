#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using VillaDelChef.URBAN;

namespace VillaDelChef.EditorTools
{
    public static partial class PlazaCompositionBuilder
    {
        private static readonly RectInt PredioHospital = new RectInt(27, 178, 59, 9);
        private const string CarpetaHospital = "Assets/_Projet/Art/Exterior/Facades/";
        private const string NombreHospital = "POI_ext_01_hospital_san_juan_de_dios_de_vicuna";
        private const string InformeHospital = "Reports/Dispatch/relevo/hospital_vicuna/";

        // La vista frontal del juego despliega los pabellones entre San Martín y Prat.
        // Se conserva el paso norte entre x=68 y x=72 hacia Independencia.
        private static void InstalarHospital(Scene scene)
        {
            var all = CollectAllTransforms(scene);
            var host = all.Single(t => t.name == NombreHospital);
            var maps = all.Select(t => t.GetComponent<Tilemap>()).Where(m => m != null).ToArray();
            var paving = maps.Single(m => m.name == "Tilemap_PavimentoPatios");
            var road = maps.Single(m => m.name == "Tilemap_Roads");
            var cement = CreateScaledRuntimeTile("Assets/_Projet/Art/Environment/Tiles/floor_cement_vicuna.png", Color.white, .5f);
            var paso = CreateScaledRuntimeTile("Assets/_Projet/Art/Environment/Tiles/floor_cement_vicuna.png",
                new Color(1.22f,1.22f,1.22f), .5f);
            if (cement == null) throw new InvalidOperationException("Falta el pavimento del hospital");
            foreach (var point in PredioHospital.allPositionsWithin)
            {
                var pos = (Vector3Int)point;
                if (road.HasTile(pos)) throw new InvalidOperationException("Calzada en el predio " + pos);
                foreach (var m in maps)
                    if ((m.name.StartsWith("Tilemap_Manzanas") || m.name.StartsWith("Tilemap_Patios") ||
                         m.name.StartsWith("Tilemap_Pirca")) && m.HasTile(pos))
                        m.SetTile(pos, null);
                bool eje = pos.y == 179 || (pos.x == 70 && pos.y > 179) ||
                    (pos.y == 180 && (pos.x == 77 || pos.x == 43 || pos.x == 44));
                paving.SetTile(pos, eje ? paso : cement);
                paving.SetTransformMatrix(pos, cement.transform);
            }
            foreach (var t in all)
            {
                if (t.name.StartsWith("TODO_ARTE_fachada_ext_01_") && t.parent == host)
                    t.gameObject.SetActive(false);
                if (!t.name.StartsWith("Manzana_") && !t.name.StartsWith("Interior_") && t.name != "PatioPrivado") continue;
                if (PredioHospital.Contains(Vector2Int.FloorToInt(t.position)) && t.GetComponent<BoxCollider2D>())
                    t.gameObject.SetActive(false);
            }
            var stop = all.Single(t => t.name == "Paradero_hospital").GetComponent<FastTravelStop>();
            stop.sectorDescription = "Arturo Prat 591";
            stop.displayName = "Paradero Hospital San Juan de Dios de Vicuña";
            void Piece(string name, string path, float x, float bottom, int order, float depth, float width = 0, float scale = 1)
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (!sprite) throw new FileNotFoundException(path);
                var obj = name == NombreHospital ? host.gameObject : host.Find(name)?.gameObject;
                if (!obj)
                {
                    obj = new GameObject(name);
                    obj.transform.SetParent(host, false);
                }
                if (!obj.TryGetComponent(out SpriteRenderer sr)) sr = obj.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.sortingOrder = order;
                sr.enabled = true;
                obj.transform.localScale = new Vector3(scale,scale,1);
                obj.transform.position = new Vector3(x - sprite.bounds.center.x * scale, bottom - sprite.bounds.min.y * scale, 0);
                if (!obj.TryGetComponent(out BoxCollider2D box)) box = obj.AddComponent<BoxCollider2D>();
                box.enabled = true;
                box.isTrigger = false;
                box.size = new Vector2(width > 0 ? width : sprite.bounds.size.x, depth);
                box.offset = new Vector2(sprite.bounds.center.x, sprite.bounds.min.y + depth * .5f);
                WireTimeOfDayVariants(obj, sprite, path);
                EditorUtility.SetDirty(obj);
            }
            Piece(NombreHospital, CarpetaHospital + "facade_hospital_vicuna.png",79,180.5f,5,6.5f);
            var light = host.GetComponent<WindowLightController>();
            light.forceLit = true;
            light.organicNeighborhoodVariation = false;
            var board = host.Find("Letrero_SanJuanDeDios");
            if (!board)
            {
                board = new GameObject("Letrero_SanJuanDeDios", typeof(SpriteRenderer)).transform;
                board.SetParent(host,false);
            }
            board.position = new Vector3(80.1875f,182.3125f,0);
            board.localScale = new Vector3(.125f,.125f,1);
            var sign = board.GetComponent<SpriteRenderer>();
            sign.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(CarpetaHospital + "hospital_san_juan_de_dios_letrero.png");
            sign.sortingOrder = 6;
            Piece("Urgencia_SanMartin", CarpetaHospital + "hospital_vicuna_urgencia.png",37,181,5,5.125f);
            Piece("Pabellones_Patio", CarpetaHospital + "hospital_vicuna_pabellones.png",57.5f,181,5,4.75f);
            const string decor = "Assets/_Projet/Art/Environment/Decorations/decor_";
            Piece("Banca_Oeste", decor + "banca_vicuna.png",48,180,6,.5f,2.6f);
            Piece("Banca_Este", decor + "banca_vicuna.png",65,180,6,.5f,2.6f);
            Piece("Palmera_Acceso", decor + "palmera_patrimonial_vicuna.png",72.375f,180.5f,6,.6f,.7f,.5f);
            Piece("Pimiento_SanMartin", decor + "arbol_pimiento.png",28.5f,182,4,.6f,.7f);
            Piece("Pimiento_Patio", decor + "arbol_pimiento.png",47.5f,182.5f,4,.6f,.7f);
            Piece("Pimiento_Independencia", decor + "arbol_pimiento.png",66.5f,182.5f,4,.6f,.7f);
            Piece("Jardinera_SanMartin", decor + "planter_bougainvillea.png",29,180.25f,6,.5f,1.5f);
            Piece("Jardinera_Patio", decor + "planter_bougainvillea.png",57.5f,180.25f,6,.5f,1.5f);
            Piece("Jardinera_Independencia", decor + "planter_bougainvillea.png",67.25f,180.25f,6,.5f,1.5f);
        }

        public static void ActualizarHospitalVicuna()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Usar el editor por lotes.");
            foreach (var path in new[] { "Assets/_Projet/Scenes/Ciudad/Ciudad_S02_SanMartinNorte.unity", "Assets/_Projet/Scenes/05_Vicuna.unity" })
            {
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                InstalarHospital(scene);
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException(path);
                Debug.Log("Hospital actualizado en " + path);
            }
            if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
                VerHospitalVicuna();
        }

        public static void VerHospitalVicuna()
        {
            EditorSceneManager.OpenScene("Assets/_Projet/Scenes/Ciudad/Ciudad_S02_SanMartinNorte.unity", OpenSceneMode.Single);
            var cam = new GameObject("CamaraHospital").AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.gray;
            void Capture(string file, float x, float y, int width, int height, int pixels)
            {
                cam.transform.position = new Vector3(x,y,-20);
                cam.orthographicSize = height / (2f*pixels);
                var rt = RenderTexture.GetTemporary(width,height,24);
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(width,height,TextureFormat.RGB24,false);
                tex.ReadPixels(new Rect(0,0,width,height),0,0);
                tex.Apply();
                File.WriteAllBytes(InformeHospital + file + ".png",tex.EncodeToPNG());
                cam.targetTexture = null;
                RenderTexture.active = null;
                RenderTexture.ReleaseTemporary(rt);
            }
            Capture("manzana",56,181,1216,384,16);
            Capture("prat",77,182,1056,528,48);
            Capture("san_martin",37,183,1152,528,48);
        }
    }
}
#endif
