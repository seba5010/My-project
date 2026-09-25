#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Core.Editor
{
    /// <summary>
    /// Herramienta de Auditoría e Inspección Visual de Frames 4x16 (Fase 7.UI.C.1B).
    /// Permite inspeccionar en Editor los 64 fotogramas de cualquier Friend,
    /// verificando visualmente que cada celda contenga un cuerpo humano completo sin cortes.
    /// </summary>
    public class CharacterFrameAuditWindow : EditorWindow
    {
        private CharacterSO selectedCharacter;
        private Vector2 scrollPos;
        private int selectedIndex = 0;
        private string[] characterNames = new string[0];
        private CharacterSO[] allCharacters = new CharacterSO[0];

        [MenuItem("Tools/Villa del Chef/Characters/Audit Normal Movement Frames", priority = 30)]
        public static void OpenWindow()
        {
            var win = GetWindow<CharacterFrameAuditWindow>("Frame Integrity Audit (4x16)");
            win.minSize = new Vector2(500, 600);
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
            EditorGUILayout.LabelField("Auditoría de Integridad Visual de Fotogramas (4x16)", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Verifica que cada uno de los 64 fotogramas contenga un cuerpo completo sin cortes en cabeza, torso ni piernas.", MessageType.Info);

            if (allCharacters == null || allCharacters.Length == 0)
            {
                EditorGUILayout.HelpBox("No se encontraron CharacterSOs en Resources/Characters.", MessageType.Warning);
                if (GUILayout.Button("Recargar Personajes")) LoadCharacters();
                return;
            }

            int newIndex = EditorGUILayout.Popup("Seleccionar Personaje:", selectedIndex, characterNames);
            if (newIndex != selectedIndex || selectedCharacter == null)
            {
                selectedIndex = newIndex;
                selectedCharacter = allCharacters[selectedIndex];
            }

            if (selectedCharacter == null) return;

            EditorGUILayout.Space(6);
            bool has64 = selectedCharacter.HasCanonicalMovementSprites;
            EditorGUILayout.LabelField($"Character ID: {selectedCharacter.characterID} | Frames Canónicos: {(has64 ? "64 [OK]" : $"{selectedCharacter.normalMovementSprites?.Length ?? 0} [INCOMPLETO]")}");

            if (has64 && selectedCharacter.normalMovementSprites[0] != null)
            {
                var s0 = selectedCharacter.normalMovementSprites[0];
                EditorGUILayout.LabelField($"Dimensiones de Celda: {s0.rect.width} x {s0.rect.height} px | Textura: {s0.texture?.width} x {s0.texture?.height} px");
            }

            EditorGUILayout.Space(6);
            scrollPos = EditorGUILayout.BeginScrollView(scrollPos);

            string[] rowTitles = new string[]
            {
                "Fila 0: Idle Down (Rostro/Frente)",
                "Fila 1: Walk Down (Caminata Frente)",
                "Fila 2: Idle Up (Espalda)",
                "Fila 3: Walk Up (Caminata Espalda)",
                "Fila 4: Idle Left (Perfil Izquierdo)",
                "Fila 5: Walk Left (Caminata Izquierda)",
                "Fila 6: Idle Right (Perfil Derecho)",
                "Fila 7: Walk Right (Caminata Derecha)",
                "Fila 8: Cook Down",
                "Fila 9: Cook Up",
                "Fila 10: Cook Left",
                "Fila 11: Cook Right",
                "Fila 12: Think (Reflexión/Pausa)",
                "Fila 13: Pickup",
                "Fila 14: Carry / Serve",
                "Fila 15: Celebrate (Festejo)"
            };

            for (int r = 0; r < 16; r++)
            {
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.LabelField(rowTitles[r], EditorStyles.boldLabel);

                EditorGUILayout.BeginHorizontal();
                for (int c = 0; c < 4; c++)
                {
                    int frameIndex = r * 4 + c;
                    Sprite s = (selectedCharacter.normalMovementSprites != null && selectedCharacter.normalMovementSprites.Length > frameIndex)
                        ? selectedCharacter.normalMovementSprites[frameIndex]
                        : null;

                    EditorGUILayout.BeginVertical(GUILayout.Width(100));
                    EditorGUILayout.LabelField($"Frame {frameIndex} (Col {c})", EditorStyles.miniLabel);

                    if (s != null && s.texture != null)
                    {
                        Rect previewRect = GUILayoutUtility.GetRect(80, 80, GUILayout.ExpandWidth(false));
                        DrawSpritePreview(previewRect, s);
                        EditorGUILayout.LabelField($"{s.rect.width:F0}x{s.rect.height:F0}", EditorStyles.centeredGreyMiniLabel);
                    }
                    else
                    {
                        GUILayout.Box("NULL", GUILayout.Width(80), GUILayout.Height(80));
                    }
                    EditorGUILayout.EndVertical();
                }
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.EndVertical();
                EditorGUILayout.Space(2);
            }

            EditorGUILayout.EndScrollView();
        }

        private static void DrawSpritePreview(Rect position, Sprite sprite)
        {
            if (sprite == null || sprite.texture == null) return;

            Texture2D tex = sprite.texture;
            Rect spriteRect = sprite.rect;
            Rect texCoords = new Rect(
                spriteRect.x / tex.width,
                spriteRect.y / tex.height,
                spriteRect.width / tex.width,
                spriteRect.height / tex.height
            );

            float aspect = spriteRect.width / Mathf.Max(1f, spriteRect.height);
            Rect targetRect = position;
            if (aspect > 1f)
            {
                targetRect.height = position.width / aspect;
                targetRect.y += (position.height - targetRect.height) * 0.5f;
            }
            else
            {
                targetRect.width = position.height * aspect;
                targetRect.x += (position.width - targetRect.width) * 0.5f;
            }

            GUI.DrawTextureWithTexCoords(targetRect, tex, texCoords);
        }
    }
}
#endif
