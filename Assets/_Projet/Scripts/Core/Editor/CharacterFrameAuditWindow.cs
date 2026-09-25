#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Core.Editor
{
    /// <summary>
    /// Herramienta de Auditoría e Inspección Visual de Frames V2 (Fase 7.UI.C.1D).
    /// Permite inspeccionar frame a frame y por filas de animación (4 frames simultáneos),
    /// visualizar métricas de cuerpo (Body BBox, Feet Y, Center X, Visual Offset),
    /// y aplicar o persistir overrides manuales por personaje sin alterar los PNGs fuente.
    /// </summary>
    public class CharacterFrameAuditWindow : EditorWindow
    {
        private enum AuditMode
        {
            SingleFrame,
            AnimationRow,
            All64Frames
        }

        private AuditMode currentMode = AuditMode.SingleFrame;
        private CharacterSO selectedCharacter;
        private int selectedIndex = 0;
        private string[] characterNames = new string[0];
        private CharacterSO[] allCharacters = new CharacterSO[0];
        private Vector2 scrollPos;

        // Single Frame Inspection state
        private int currentFrameIndex = 0;
        private bool isEditingManual = false;
        private RectInt manualRectEdit;
        private Vector2 manualOffsetEdit;

        // Animation Row state
        private int selectedRow = 0;

        private static readonly string[] StateNames = new string[]
        {
            "IdleDown (0-3)", "WalkDown (4-7)", "IdleUp (8-11)", "WalkUp (12-15)",
            "IdleLeft (16-19)", "WalkLeft (20-23)", "IdleRight (24-27)", "WalkRight (28-31)",
            "CookDown (32-35)", "CookUp (36-39)", "CookLeft (40-43)", "CookRight (44-47)",
            "Think (48-51)", "Pickup (52-55)", "Carry_Serve (56-59)", "Celebrate (60-63)"
        };

        [MenuItem("Tools/Villa del Chef/Characters/Audit Normal Movement Frames", priority = 30)]
        public static void OpenWindow()
        {
            var win = GetWindow<CharacterFrameAuditWindow>("Frame Audit V2");
            win.minSize = new Vector2(620, 680);
            win.LoadCharacters();
            win.Show();
        }

        private void OnEnable()
        {
            LoadCharacters();
        }

        private void LoadCharacters()
        {
            allCharacters = Resources.LoadAll<CharacterSO>("Characters");
            if (allCharacters != null && allCharacters.Length > 0)
            {
                characterNames = new string[allCharacters.Length];
                for (int i = 0; i < allCharacters.Length; i++)
                {
                    characterNames[i] = allCharacters[i] != null ? allCharacters[i].characterID : $"Null_{i}";
                }
                if (selectedIndex >= 0 && selectedIndex < allCharacters.Length)
                {
                    selectedCharacter = allCharacters[selectedIndex];
                }
            }
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Auditoría y Normalización de Frames V2 (Fase 7.UI.C.1D)", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Calibración individual por personaje: separa ActorRoot (posición lógica) de VisualRoot (offset/escala) y valida cuerpo completo.", MessageType.Info);

            if (allCharacters == null || allCharacters.Length == 0)
            {
                EditorGUILayout.HelpBox("No se encontraron CharacterSOs en Resources/Characters.", MessageType.Warning);
                if (GUILayout.Button("Recargar Personajes")) LoadCharacters();
                return;
            }

            EditorGUILayout.BeginHorizontal();
            int newIndex = EditorGUILayout.Popup("Personaje:", selectedIndex, characterNames);
            if (newIndex != selectedIndex || selectedCharacter == null)
            {
                selectedIndex = newIndex;
                selectedCharacter = allCharacters[selectedIndex];
                isEditingManual = false;
            }
            if (GUILayout.Button("Recargar", GUILayout.Width(70))) LoadCharacters();
            EditorGUILayout.EndHorizontal();

            if (selectedCharacter == null) return;

            var profile = selectedCharacter.extractionProfile;
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField($"Character ID: {selectedCharacter.characterID} | Ambient Eligible: {(profile != null && profile.ambientEligible ? "YES [PASS]" : "NO/REVIEW")}");
            if (profile != null)
            {
                EditorGUILayout.LabelField($"Source: {profile.sourceWidth} x {profile.sourceHeight} px | Canvas Normalizado: {profile.normalizedCanvasWidth} x {profile.normalizedCanvasHeight} px");
                EditorGUILayout.LabelField($"Reference Body: {profile.bodyReferenceHeight:F1}h x {profile.bodyReferenceWidth:F1}w px | Feet Baseline: y={profile.baselineY:F1}");
            }
            else
            {
                EditorGUILayout.HelpBox("Este personaje no cuenta con un CharacterSpriteExtractionProfile asignado.", MessageType.Warning);
            }
            EditorGUILayout.EndVertical();

            EditorGUILayout.Space(4);
            currentMode = (AuditMode)GUILayout.Toolbar((int)currentMode, new string[] { "Frame Individual (Override)", "Fila de Animación (4 Frames)", "Catálogo 64 Frames" });
            EditorGUILayout.Space(6);

            scrollPos = EditorGUILayout.BeginScrollView(scrollPos);

            switch (currentMode)
            {
                case AuditMode.SingleFrame:
                    DrawSingleFrameMode(profile);
                    break;
                case AuditMode.AnimationRow:
                    DrawAnimationRowMode(profile);
                    break;
                case AuditMode.All64Frames:
                    DrawAll64FramesMode();
                    break;
            }

            EditorGUILayout.EndScrollView();
        }

        private void DrawSingleFrameMode(CharacterSpriteExtractionProfile profile)
        {
            EditorGUILayout.LabelField("MODO: INSPECCIÓN FRAME A FRAME & MANUAL OVERRIDE", EditorStyles.boldLabel);
            int maxFrames = 64;
            if (profile != null && profile.frameRects != null && profile.frameRects.Length > 0)
            {
                maxFrames = profile.frameRects.Length;
            }
            else if (selectedCharacter != null && selectedCharacter.normalMovementSprites != null && selectedCharacter.normalMovementSprites.Length > 0)
            {
                maxFrames = selectedCharacter.normalMovementSprites.Length;
            }
            int maxIndex = Mathf.Max(0, maxFrames - 1);
            currentFrameIndex = Mathf.Clamp(currentFrameIndex, 0, maxIndex);

            EditorGUILayout.BeginHorizontal();
            currentFrameIndex = EditorGUILayout.IntSlider($"Frame (0-{maxIndex}):", currentFrameIndex, 0, maxIndex);
            if (GUILayout.Button("< Ant", GUILayout.Width(50)) && currentFrameIndex > 0) currentFrameIndex--;
            if (GUILayout.Button("Sig >", GUILayout.Width(50)) && currentFrameIndex < maxIndex) currentFrameIndex++;
            EditorGUILayout.EndHorizontal();

            int row = currentFrameIndex / 4;
            int col = currentFrameIndex % 4;
            string stateName = row < StateNames.Length ? StateNames[row] : $"Row {row}";
            EditorGUILayout.LabelField($"Estado: {stateName} | Columna: {col}");

            RectInt autoRect = (profile != null && profile.frameRects != null && currentFrameIndex < profile.frameRects.Length) ? profile.frameRects[currentFrameIndex] : default;
            RectInt bodyBbox = (profile != null && profile.frameContentBounds != null && currentFrameIndex < profile.frameContentBounds.Length) ? profile.frameContentBounds[currentFrameIndex] : default;

            FrameOverride fo = default;
            bool hasOverride = profile != null && profile.TryGetManualOverride(currentFrameIndex, out fo);

            float refH = profile != null && profile.bodyReferenceHeight > 0 ? profile.bodyReferenceHeight : 100f;
            bool isAnatomicallyComplete = bodyBbox.width > 0 && bodyBbox.height >= (refH * 0.45f);
            string statusLabel = isAnatomicallyComplete ? "[PASS] Cuerpo Completo Detectado" : (bodyBbox.height > 0 ? "[WARN] Posible Cuerpo Parcial / Incompleto" : "[FAIL] Frame Vacío");

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField($"AUTO RECT:  x={autoRect.x}, y={autoRect.y}, w={autoRect.width}, h={autoRect.height}");
            EditorGUILayout.LabelField($"BODY BBOX:  x={bodyBbox.x}, y={bodyBbox.y}, w={bodyBbox.width}, h={bodyBbox.height}");
            EditorGUILayout.LabelField($"FEET Y:     {bodyBbox.y + bodyBbox.height} px");
            EditorGUILayout.LabelField($"BODY CTR X: {bodyBbox.x + bodyBbox.width / 2f:F1} px");
            EditorGUILayout.LabelField($"VISUAL OFFSET: {(profile != null ? profile.globalVisualOffset.ToString() : "Vector2.zero")}");
            EditorGUILayout.LabelField($"ESTADO:     {statusLabel}");
            EditorGUILayout.EndVertical();

            EditorGUILayout.Space(6);
            if (hasOverride)
            {
                EditorGUILayout.HelpBox($"Frame con Override Manual Activo: x={fo.manualRect.x}, y={fo.manualRect.y}, w={fo.manualRect.width}, h={fo.manualRect.height}", MessageType.Info);
            }

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("USE AUTO"))
            {
                if (profile != null)
                {
                    profile.RemoveManualOverride(currentFrameIndex);
                    EditorUtility.SetDirty(profile);
                    isEditingManual = false;
                }
            }

            if (GUILayout.Button(isEditingManual ? "CANCEL EDIT" : "EDIT MANUAL"))
            {
                isEditingManual = !isEditingManual;
                if (isEditingManual)
                {
                    manualRectEdit = hasOverride ? fo.manualRect : autoRect;
                    manualOffsetEdit = hasOverride ? fo.manualOffset : Vector2.zero;
                }
            }

            if (isEditingManual && GUILayout.Button("SAVE OVERRIDE"))
            {
                if (profile != null)
                {
                    profile.SetManualOverride(currentFrameIndex, manualRectEdit, manualOffsetEdit, "Manual adjustment in AuditWindow");
                    EditorUtility.SetDirty(profile);
                    AssetDatabase.SaveAssets();
                    isEditingManual = false;
                }
            }

            if (GUILayout.Button("NEXT FRAME") && currentFrameIndex < maxIndex)
            {
                currentFrameIndex++;
                isEditingManual = false;
            }
            EditorGUILayout.EndHorizontal();

            if (isEditingManual)
            {
                EditorGUILayout.Space(4);
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.LabelField("Edición Manual de Rect del Frame:", EditorStyles.boldLabel);
                int rx = EditorGUILayout.IntField("X:", manualRectEdit.x);
                int ry = EditorGUILayout.IntField("Y:", manualRectEdit.y);
                int rw = EditorGUILayout.IntField("Width:", manualRectEdit.width);
                int rh = EditorGUILayout.IntField("Height:", manualRectEdit.height);
                manualRectEdit = new RectInt(rx, ry, rw, rh);
                manualOffsetEdit = EditorGUILayout.Vector2Field("Offset Local:", manualOffsetEdit);
                EditorGUILayout.EndVertical();
            }

            EditorGUILayout.Space(8);
            // Mostrar preview del sprite normalizado
            if (selectedCharacter.normalMovementSprites != null && currentFrameIndex < selectedCharacter.normalMovementSprites.Length)
            {
                Sprite s = selectedCharacter.normalMovementSprites[currentFrameIndex];
                if (s != null && s.texture != null)
                {
                    EditorGUILayout.LabelField("Previsualización del Frame Normalizado (con Baseline y Pivot Inferior):", EditorStyles.boldLabel);
                    Rect r = GUILayoutUtility.GetRect(160, 160, GUILayout.ExpandWidth(false));
                    EditorGUI.DrawRect(r, new Color(0.15f, 0.13f, 0.10f));
                    DrawSpritePreview(r, s);
                }
            }
        }

        private void DrawAnimationRowMode(CharacterSpriteExtractionProfile profile)
        {
            EditorGUILayout.LabelField("MODO: FILA DE ANIMACIÓN (4 FRAMES SIMULTÁNEOS)", EditorStyles.boldLabel);
            selectedRow = EditorGUILayout.Popup("Fila / Estado:", selectedRow, StateNames);
            EditorGUILayout.Space(6);

            int startFrame = selectedRow * 4;
            EditorGUILayout.BeginHorizontal();

            for (int col = 0; col < 4; col++)
            {
                int fIdx = startFrame + col;
                EditorGUILayout.BeginVertical(EditorStyles.helpBox, GUILayout.Width(135));
                EditorGUILayout.LabelField($"Frame [{fIdx}] (Col {col})", EditorStyles.boldLabel);

                if (selectedCharacter.normalMovementSprites != null && fIdx < selectedCharacter.normalMovementSprites.Length)
                {
                    Sprite s = selectedCharacter.normalMovementSprites[fIdx];
                    if (s != null && s.texture != null)
                    {
                        Rect r = GUILayoutUtility.GetRect(120, 140);
                        EditorGUI.DrawRect(r, new Color(0.14f, 0.12f, 0.10f));
                        DrawSpritePreview(r, s);
                        // Línea roja de suelo / baseline
                        EditorGUI.DrawRect(new Rect(r.x, r.yMax - 8, r.width, 2), new Color(1f, 0.2f, 0.2f, 0.8f));
                    }
                    else
                    {
                        EditorGUILayout.LabelField("[Sprite Nulo]", EditorStyles.miniLabel);
                    }
                }
                else
                {
                    EditorGUILayout.LabelField("[No Disponible]", EditorStyles.miniLabel);
                }

                if (profile != null && profile.frameContentBounds != null && fIdx < profile.frameContentBounds.Length)
                {
                    var bbox = profile.frameContentBounds[fIdx];
                    EditorGUILayout.LabelField($"BBox: {bbox.width}x{bbox.height} px", EditorStyles.miniLabel);
                }

                EditorGUILayout.EndVertical();
            }

            EditorGUILayout.EndHorizontal();
        }

        private void DrawAll64FramesMode()
        {
            int totalAvailable = selectedCharacter.normalMovementSprites != null ? selectedCharacter.normalMovementSprites.Length : 0;
            int totalRows = Mathf.CeilToInt(totalAvailable / 4f);
            if (totalRows == 0) totalRows = 16;

            EditorGUILayout.LabelField($"MODO: CATÁLOGO COMPLETO ({totalAvailable} Frames / {totalRows} Filas)", EditorStyles.boldLabel);
            if (totalAvailable < 32)
            {
                EditorGUILayout.HelpBox($"Este personaje posee un set incompleto ({totalAvailable} frames).", MessageType.Warning);
                return;
            }

            for (int row = 0; row < totalRows; row++)
            {
                string title = row < StateNames.Length ? StateNames[row] : $"Fila {row}";
                EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
                EditorGUILayout.BeginHorizontal();

                for (int col = 0; col < 4; col++)
                {
                    int idx = row * 4 + col;
                    if (selectedCharacter.normalMovementSprites != null && idx < selectedCharacter.normalMovementSprites.Length)
                    {
                        Sprite s = selectedCharacter.normalMovementSprites[idx];
                        if (s != null)
                        {
                            Rect r = GUILayoutUtility.GetRect(64, 74, GUILayout.Width(64), GUILayout.Height(74));
                            EditorGUI.DrawRect(r, new Color(0.15f, 0.13f, 0.10f));
                            DrawSpritePreview(r, s);
                        }
                    }
                }

                EditorGUILayout.EndHorizontal();
                EditorGUILayout.Space(2);
            }
        }

        private void DrawSpritePreview(Rect rect, Sprite sprite)
        {
            if (sprite == null || sprite.texture == null) return;
            Rect texCoords = new Rect(
                sprite.rect.x / sprite.texture.width,
                sprite.rect.y / sprite.texture.height,
                sprite.rect.width / sprite.texture.width,
                sprite.rect.height / sprite.texture.height
            );
            GUI.DrawTextureWithTexCoords(rect, sprite.texture, texCoords);
        }
    }
}
#endif
