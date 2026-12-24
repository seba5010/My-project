#if UNITY_EDITOR
using NUnit.Framework;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Verifica la decisión pura de auto-pausa al salir de la app (Android/foco).
    /// La lógica está extraída en PauseMenuUI.ShouldAutoPauseOnAppInterruption para
    /// no depender de escena ni de ciclo de vida de Unity.
    /// </summary>
    [Category("PAUSA_AL_SALIR_APP")]
    public class PausaAlSalirAppEditModeTests
    {
        [Test]
        public void ShouldAutoPause_LostFocus_Restaurant_NoModal_ReturnsTrue()
        {
            bool result = PauseMenuUI.ShouldAutoPauseOnAppInterruption(
                appLostFocusOrPaused: true,
                activeSceneName: "02_Restaurant",
                alreadyPaused: false,
                timeAlreadyPaused: false,
                isEditorRuntime: false,
                allowInEditor: false);

            Assert.IsTrue(result, "Perder foco en 02_Restaurant sin modal de pausa debe abrir la pausa.");
        }

        [Test]
        public void ShouldAutoPause_LostFocus_MainMenu_ReturnsFalse()
        {
            bool result = PauseMenuUI.ShouldAutoPauseOnAppInterruption(
                appLostFocusOrPaused: true,
                activeSceneName: "01_MainMenu",
                alreadyPaused: false,
                timeAlreadyPaused: false,
                isEditorRuntime: false,
                allowInEditor: false);

            Assert.IsFalse(result, "No debe abrir pausa en el menú principal.");
        }

        [Test]
        public void ShouldAutoPause_AlreadyPaused_ReturnsFalse()
        {
            bool result = PauseMenuUI.ShouldAutoPauseOnAppInterruption(
                appLostFocusOrPaused: true,
                activeSceneName: "02_Restaurant",
                alreadyPaused: true,
                timeAlreadyPaused: true,
                isEditorRuntime: false,
                allowInEditor: false);

            Assert.IsFalse(result, "No debe reabrir pausa si ya hay un modal de pausa activo.");
        }

        [Test]
        public void ShouldAutoPause_TimeAlreadyPausedByOtherModal_ReturnsFalse()
        {
            bool result = PauseMenuUI.ShouldAutoPauseOnAppInterruption(
                appLostFocusOrPaused: true,
                activeSceneName: "02_Restaurant",
                alreadyPaused: false,
                timeAlreadyPaused: true,
                isEditorRuntime: false,
                allowInEditor: false);

            Assert.IsFalse(result, "No debe abrir pausa si otro modal ya detuvo el tiempo.");
        }

        [Test]
        public void ShouldAutoPause_EditorFocusLoss_DefaultDisabled_ReturnsFalse()
        {
            bool result = PauseMenuUI.ShouldAutoPauseOnAppInterruption(
                appLostFocusOrPaused: true,
                activeSceneName: "02_Restaurant",
                alreadyPaused: false,
                timeAlreadyPaused: false,
                isEditorRuntime: true,
                allowInEditor: false);

            Assert.IsFalse(result, "En Editor, perder foco de ventana no debe pausar por defecto.");
        }

        [Test]
        public void ShouldAutoPause_EditorFocusLoss_WithSerializedOption_ReturnsTrue()
        {
            bool result = PauseMenuUI.ShouldAutoPauseOnAppInterruption(
                appLostFocusOrPaused: true,
                activeSceneName: "02_Restaurant",
                alreadyPaused: false,
                timeAlreadyPaused: false,
                isEditorRuntime: true,
                allowInEditor: true);

            Assert.IsTrue(result, "En Editor solo debe pausar si la opción serializada lo permite.");
        }

        [Test]
        public void ShouldAutoPause_ResumeSignal_ReturnsFalse()
        {
            bool result = PauseMenuUI.ShouldAutoPauseOnAppInterruption(
                appLostFocusOrPaused: false,
                activeSceneName: "02_Restaurant",
                alreadyPaused: false,
                timeAlreadyPaused: false,
                isEditorRuntime: false,
                allowInEditor: false);

            Assert.IsFalse(result, "Al recuperar foco/app no debe forzar pausa.");
        }

        [Test]
        public void ShouldAutoPause_IntroScene_ReturnsFalse()
        {
            bool result = PauseMenuUI.ShouldAutoPauseOnAppInterruption(
                appLostFocusOrPaused: true,
                activeSceneName: "03_Prologue",
                alreadyPaused: false,
                timeAlreadyPaused: false,
                isEditorRuntime: false,
                allowInEditor: false);

            Assert.IsFalse(result, "No debe abrir pausa en la intro/prólogo.");
        }
    }
}
#endif
