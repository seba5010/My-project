using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using VillaDelChef.Save;
using VillaDelChef.UI;

namespace VillaDelChef.Core
{
    /// <summary>
    /// Video de apertura (logo, cocina base y elenco) que se ve al abrir el juego, antes del
    /// menú. Se salta con cualquier toque, clic, tecla o botón. Si el video falta, falla o no
    /// carga a tiempo, termina solo para que el arranque nunca quede bloqueado.
    /// </summary>
    public sealed class OpeningIntroPlayer : MonoBehaviour
    {
        public const string ClipResourcePath = "Video/apertura_juego";
        public const string SkipHint = "Toca para saltar";
        public const float PrepareTimeoutSeconds = 5f;
        /// <summary>Evita que el mismo toque que abrió la app salte el video.</summary>
        public const float SkipGraceSeconds = 0.4f;

        private VideoPlayer player;
        private RenderTexture target;
        private bool failed;
        private bool reachedEnd;

        public static VideoClip LoadClip() => Resources.Load<VideoClip>(ClipResourcePath);

        public static bool ShouldPlay(bool isBatchMode, bool hasClip) => !isBatchMode && hasClip;

        /// <summary>Decisión pura de cierre del video.</summary>
        public static bool ShouldFinish(float elapsed, double clipLength, bool skipPressed, bool ended, bool hasFailed)
        {
            if (hasFailed || ended) return true;
            if (skipPressed && elapsed >= SkipGraceSeconds) return true;
            return elapsed > clipLength + 2.0; // red de seguridad si el dispositivo no avisa el final
        }

        public static IEnumerator PlayIfAvailable()
        {
            if (Application.isBatchMode) yield break;
#if DEVELOPMENT_BUILD && !UNITY_EDITOR
            if (QaLaunchOptions.SkipIntro) yield break;
#endif
            VideoClip clip = LoadClip();
            if (!ShouldPlay(Application.isBatchMode, clip != null)) yield break;

            var intro = new GameObject("[OpeningIntro]").AddComponent<OpeningIntroPlayer>();
            yield return intro.Run(clip);
            // El fondo negro se mantiene hasta que cargue el menú (la escena destruye el objeto).
        }

        private IEnumerator Run(VideoClip clip)
        {
            RawImage screen = BuildUI(clip, out Text hint);

            target = new RenderTexture((int)clip.width, (int)clip.height, 0);
            player = gameObject.AddComponent<VideoPlayer>();
            player.playOnAwake = false;
            player.isLooping = false;
            player.waitForFirstFrame = true;
            player.source = VideoSource.VideoClip;
            player.clip = clip;
            player.renderMode = VideoRenderMode.RenderTexture;
            player.targetTexture = target;
            player.audioOutputMode = VideoAudioOutputMode.Direct;
            player.errorReceived += (_, message) =>
            {
                failed = true;
                Debug.LogWarning($"[OpeningIntroPlayer] No se pudo reproducir la apertura: {message}");
            };
            player.loopPointReached += _ => reachedEnd = true;

            player.Prepare();
            float waited = 0f;
            while (!player.isPrepared && !failed && waited < PrepareTimeoutSeconds)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }

            if (player.isPrepared && !failed)
            {
                float volume = SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null
                    ? Mathf.Clamp01(SaveManager.Instance.CurrentSave.musicVolume) : 1f;
                if (player.audioTrackCount > 0) player.SetDirectAudioVolume(0, volume);
                screen.texture = target;
                screen.enabled = true;
                hint.enabled = true;
                player.Play();

                float elapsed = 0f;
                while (!ShouldFinish(elapsed, clip.length, Input.anyKeyDown, reachedEnd, failed))
                {
                    // Tope por cuadro: al volver de segundo plano no se corta el video.
                    elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
                    yield return null;
                }
            }

            player.Stop();
            screen.enabled = false;
            hint.enabled = false;
        }

        private RawImage BuildUI(VideoClip clip, out Text hint)
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5000;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var background = NewChild<Image>("Fondo", transform);
            background.color = Color.black;
            background.raycastTarget = false;

            var screen = NewChild<RawImage>("Video", transform);
            screen.raycastTarget = false;
            screen.enabled = false;
            var fitter = screen.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = clip != null && clip.height > 0 ? (float)clip.width / clip.height : 16f / 9f;

            var safe = new GameObject("SafeArea", typeof(RectTransform)).GetComponent<RectTransform>();
            safe.SetParent(transform, false);
            Stretch(safe);
            safe.gameObject.AddComponent<SafeAreaFitter>();

            hint = NewChild<Text>("Saltar", safe);
            hint.font = UIFontHelper.GetCozyFont();
            hint.fontSize = 34;
            hint.color = Color.white;
            hint.alignment = TextAnchor.LowerRight;
            hint.text = SkipHint;
            hint.raycastTarget = false;
            hint.enabled = false;
            hint.rectTransform.offsetMin = new Vector2(40f, 24f);
            hint.rectTransform.offsetMax = new Vector2(-40f, -24f);
            var outline = hint.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
            outline.effectDistance = new Vector2(2f, -2f);
            return screen;
        }

        private static T NewChild<T>(string name, Transform parent) where T : Graphic
        {
            var graphic = new GameObject(name, typeof(RectTransform)).AddComponent<T>();
            graphic.transform.SetParent(parent, false);
            Stretch(graphic.rectTransform);
            return graphic;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private void OnDestroy()
        {
            if (target == null) return;
            target.Release();
            Destroy(target);
        }
    }
}
