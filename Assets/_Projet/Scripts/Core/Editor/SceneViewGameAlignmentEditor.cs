#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace VillaDelChef.EditorTools
{
    /// <summary>
    /// Alinea la vista de Escena con la cámara real del juego para revisar
    /// 02_Restaurant con el mismo encuadre que se ve en Play Mode.
    /// </summary>
    public static class SceneViewGameAlignmentEditor
    {
        private const string AlignRequestPath = "Temp/align_scene_to_game.flag";
        private const string MissingSpritesRequestPath = "Temp/audit_missing_sprites.flag";
        private const string EvidencePath = "Logs/missing_sprites_02.txt";

        [InitializeOnLoadMethod]
        private static void CheckRequests()
        {
            EditorApplication.delayCall += () =>
            {
                if (File.Exists(AlignRequestPath))
                {
                    try { File.Delete(AlignRequestPath); } catch { }
                    AlignToGameCamera();
                }

                if (File.Exists(MissingSpritesRequestPath))
                {
                    try { File.Delete(MissingSpritesRequestPath); } catch { }
                    AuditMissingSprites();
                }
            };
        }

        [MenuItem("Tools/Villa del Chef/Urbanismo/Alinear Vista de Escena con la Cámara del Juego", false, 196)]
        public static void AlignToGameCamera()
        {
            Camera camera = Camera.main;
            if (camera == null)
            {
                Camera[] cameras = Object.FindObjectsByType<Camera>(FindObjectsInactive.Exclude);
                if (cameras.Length > 0) camera = cameras[0];
            }

            if (camera == null)
            {
                Debug.LogError("[SceneViewAlign] No se encontró una cámara del juego en la escena activa.");
                return;
            }

            SceneView view = SceneView.lastActiveSceneView;
            if (view == null)
            {
                Debug.LogError("[SceneViewAlign] No hay una ventana de Scene View activa.");
                return;
            }

            Vector3 position = camera.transform.position;
            view.in2DMode = true;
            view.orthographic = true;
            view.pivot = new Vector3(position.x, position.y, 0f);
            view.rotation = Quaternion.identity;
            view.size = camera.orthographicSize;
            view.Repaint();

            Debug.Log($"<color=#27AE60><b>[SceneViewAlign]</b></color> Vista de Escena alineada con '{camera.name}' " +
                      $"en ({position.x:0.##}, {position.y:0.##}) · size {camera.orthographicSize:0.##}.");
        }

        [MenuItem("Tools/Villa del Chef/QA/Auditar Sprites Faltantes en la Escena", false, 902)]
        public static void AuditMissingSprites()
        {
            var lines = new System.Collections.Generic.List<string>
            {
                "timestamp=" + System.DateTimeOffset.Now.ToString("O"),
                "scene=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().path
            };

            SpriteRenderer[] renderers = Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include);
            int missing = 0;
            foreach (SpriteRenderer renderer in renderers)
            {
                if (!renderer.enabled) continue;
                if (renderer.sprite == null || renderer.sprite.texture == null)
                {
                    missing++;
                    lines.Add($"SpriteRenderer MISSING | {GetPath(renderer.transform)} | pos={renderer.transform.position} | active={renderer.gameObject.activeInHierarchy}");
                }
            }

            UnityEngine.UI.Image[] images = Object.FindObjectsByType<UnityEngine.UI.Image>(FindObjectsInactive.Include);
            foreach (UnityEngine.UI.Image image in images)
            {
                if (!image.enabled) continue;
                if (image.sprite == null && image.color.a > 0.01f)
                {
                    missing++;
                    lines.Add($"Image MISSING | {GetPath(image.transform)} | color={image.color} | active={image.gameObject.activeInHierarchy}");
                }
            }

            Directory.CreateDirectory(Path.GetDirectoryName(EvidencePath));
            File.WriteAllLines(EvidencePath, lines);
            Debug.Log($"[MissingSprites] Auditoría finalizada: {missing} sprite(s) faltante(s). Evidencia: {EvidencePath}");
        }

        private static string GetPath(Transform transform)
        {
            string path = transform.name;
            while (transform.parent != null)
            {
                transform = transform.parent;
                path = transform.name + "/" + path;
            }
            return path;
        }
    }
}
#endif

// Recompilación para alinear la vista de escena.
