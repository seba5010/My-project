# FIX_T3_RECETAS y FIX_ALCANCE_H02

Modifiqué `Assets/_Projet/Scripts/Core/Editor/QaDatosRecetasEditModeTests.cs` y creé este informe. T3 ya no tenía Assert.Ignore. Ahora filtra antes de ambas comprobaciones y reúne todos los IDs y valores inválidos en un único fallo.

Según RecipeManager.IsRecipeOrderable, se consideran vendibles los platos con outputIngredient nulo y hiddenInV1 falso, sin depender del progreso de una partida. La lectura de 119 assets identificó 37 preparaciones, 6 ocultos y 76 vendibles. Ningún ID vendible incumple sellPrice > 0 o cookTimeSeconds finito > 0.

H-02 ya estaba implementado en PhoneUIController.Multijugador.cs. CanPlaytestVs evalúa Application.isEditor || Debug.isDebugBuild. En producción la tarjeta muestra «Próximamente» y retorna antes de crear el botón. No modifiqué la interfaz ni ChefVsChefController.IsVsModeUnlocked.

`python Reports/Dispatch/precompila.py` terminó con código 0 y 0 errores en Assembly-CSharp, Assembly-CSharp-Editor, Jugador-PC y Jugador-Android. Verificación estática sin ejecutar Unity ni las pruebas EditMode.
