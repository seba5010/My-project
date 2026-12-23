using UnityEngine;

namespace VillaDelChef.Core
{
    // Android puede entregar foco y pausa en cualquier orden.
    public sealed class AppInterruption
    {
        private bool paused, unfocused, saved;
        private int savedFrame = -1;
        public bool Suspended => paused || unfocused;

        public void SetPause(bool value)
        {
            paused = value;
            if (!Suspended) saved = false;
        }

        public void SetFocus(bool focused)
        {
            unfocused = !focused;
            if (!Suspended) saved = false;
        }

        public void RecordSave(int frame)
        {
            savedFrame = frame;
            saved = Suspended;
        }

        public void SaveOnce(int frame, bool loading, bool dirty, System.Func<bool> write,
            System.Func<bool> snapshotMatches = null)
        {
            if (loading) return;
            if (!dirty && (saved || savedFrame == frame) &&
                (snapshotMatches == null || snapshotMatches()))
            {
                saved = Suspended;
                return;
            }
            // Un intento fallido no puede heredar la confirmacion anterior.
            saved = false;
            savedFrame = -1;
            if (write()) RecordSave(frame);
        }
    }

    /// <summary>
    /// Estado global del cierre de la aplicación / salida de PlayMode.
    /// Permite que las rutinas de limpieza (OnDisable/OnDestroy) no cambien
    /// padres ni creen objetos cuando Unity ya está destruyendo la escena.
    /// </summary>
    public static class RuntimeLifecycle
    {
        private static bool quitting;

        /// <summary>True desde OnApplicationQuit hasta el siguiente inicio de PlayMode.</summary>
        public static bool IsQuitting => quitting;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            quitting = false;
            // Application.quitting también se dispara al salir de PlayMode en el editor.
            Application.quitting -= HandleQuitting;
            Application.quitting += HandleQuitting;
        }

        private static void HandleQuitting() => quitting = true;

        /// <summary>Marca el inicio del cierre. Idempotente.</summary>
        public static void MarkQuitting() => quitting = true;
    }

#if UNITY_EDITOR
    /// <summary>
    /// En el Editor marca el cierre desde ExitingPlayMode, antes de Application.quitting:
    /// algunas rutinas de OnDisable/OnDestroy podrían ejecutarse en ese intervalo.
    /// </summary>
    [UnityEditor.InitializeOnLoad]
    internal static class PlayModeExitObserver
    {
        static PlayModeExitObserver()
        {
            UnityEditor.EditorApplication.playModeStateChanged -= HandlePlayModeStateChanged;
            UnityEditor.EditorApplication.playModeStateChanged += HandlePlayModeStateChanged;
        }

        private static void HandlePlayModeStateChanged(UnityEditor.PlayModeStateChange state)
        {
            if (state == UnityEditor.PlayModeStateChange.ExitingPlayMode)
                RuntimeLifecycle.MarkQuitting();
        }
    }
#endif
}
