using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace VillaDelChef.Core
{
    /// <summary>
    /// Proveedor oficial del Molde Chibi ("plantilla_movimientos_16x4" / mono gris).
    /// Decisión Técnica 46:
    /// Reemplazo por molde chibi cuando un personaje no cuente con una pose o animación específica,
    /// sirviendo como placeholder anatómico y funcional mientras los modelos de IA terminan su entrenamiento.
    /// </summary>
    public static class ChibiMoldProvider
    {
        private static Sprite[] s_cachedMoldSprites = null;
        public const string ResourcesPath = "Characters/Plantilla/plantilla_movimientos_16x4";
#if UNITY_EDITOR
        public const string EditorAssetPath = "Assets/_Projet/Art/Characters/Plantilla/plantilla_movimientos_16x4.png";
        public const string EditorResourcesPath = "Assets/_Projet/Resources/Characters/Plantilla/plantilla_movimientos_16x4.png";
#endif

        /// <summary>
        /// Obtiene los 64 sprites canónicos del molde chibi (16 filas x 4 columnas),
        /// ordenados geométricamente (Y descendente, X ascendente).
        /// </summary>
        public static Sprite[] GetAllMoldSprites()
        {
            if (s_cachedMoldSprites != null && s_cachedMoldSprites.Length == 64)
            {
                bool allValid = true;
                for (int i = 0; i < s_cachedMoldSprites.Length; i++)
                {
                    if (s_cachedMoldSprites[i] == null)
                    {
                        allValid = false;
                        break;
                    }
                }
                if (allValid) return s_cachedMoldSprites;
            }

            Sprite[] loaded = Resources.LoadAll<Sprite>(ResourcesPath);
#if UNITY_EDITOR
            if (loaded == null || loaded.Length == 0)
            {
                var assets = AssetDatabase.LoadAllAssetsAtPath(EditorAssetPath);
                if (assets == null || assets.Length == 0)
                {
                    assets = AssetDatabase.LoadAllAssetsAtPath(EditorResourcesPath);
                }
                if (assets != null && assets.Length > 0)
                {
                    List<Sprite> list = new List<Sprite>();
                    foreach (var a in assets)
                    {
                        if (a is Sprite s) list.Add(s);
                    }
                    loaded = list.ToArray();
                }
            }
#endif
            if (loaded != null && loaded.Length > 0)
            {
                s_cachedMoldSprites = CharacterAnimationUtility.GetCanonicalSprites(loaded);
                return s_cachedMoldSprites;
            }

            return Array.Empty<Sprite>();
        }

        /// <summary>
        /// Retorna el frame individual en el índice canónico especificado (0..63).
        /// </summary>
        public static Sprite GetMoldFrame(int index)
        {
            var all = GetAllMoldSprites();
            if (all == null || all.Length == 0) return null;
            if (index < 0) index = 0;
            if (index >= all.Length) index = all.Length - 1;
            return all[index];
        }

        /// <summary>
        /// Retorna los 4 frames del molde para la acción y dirección solicitadas.
        /// </summary>
        public static Sprite[] GetMoldActionFrames(CharacterAction action, CharacterDirection direction = CharacterDirection.Down)
        {
            int start = CharacterAnimationResolver.GetStartFrame(action, direction);
            var all = GetAllMoldSprites();
            if (all == null || all.Length < start + 4) return null;

            Sprite[] frames = new Sprite[4];
            for (int i = 0; i < 4; i++)
            {
                frames[i] = all[start + i];
            }
            return frames;
        }

        /// <summary>
        /// Retorna los 4 frames del molde para el estado ambiental solicitado.
        /// </summary>
        public static Sprite[] GetMoldMovementFrames(AmbientAnimationState state)
        {
            int start = CharacterAnimationUtility.GetStateStartFrame(state);
            var all = GetAllMoldSprites();
            if (all == null || all.Length < start + 4) return null;

            Sprite[] frames = new Sprite[4];
            for (int i = 0; i < 4; i++)
            {
                frames[i] = all[start + i];
            }
            return frames;
        }

        /// <summary>
        /// Determina si un sprite dado pertenece a la plantilla del molde chibi.
        /// </summary>
        public static bool IsMoldSprite(Sprite sprite)
        {
            if (sprite == null) return false;
            return sprite.name.StartsWith("plantilla_movimientos_16x4") || sprite.name.StartsWith("pose_");
        }

        /// <summary>
        /// Limpia la caché estática (útil tras recargas de dominio o pruebas).
        /// </summary>
        public static void ClearCache()
        {
            s_cachedMoldSprites = null;
        }
    }
}
