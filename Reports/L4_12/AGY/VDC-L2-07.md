# VDC-L2-07

## Próximo objetivo

- UI/QuestHUDTrackerUI.cs:444,499,537,552 mantiene la tarjeta arriba a la derecha, ancho máximo 440 y alto 132, con pista y barra. Sin objetivo activo muestra acceso a Misiones y progreso cero.
- UI/QuestHUDTrackerUI.cs:676 comparte Managers/QuestManager.cs:605 con UI/PhoneUIController.cs:1309. La prioridad de cobro dentro de la categoría y el progreso relativo los decide el gestor.
- UI/QuestHUDTrackerUI.cs:353,725 abre Misiones desde el botón de 90 × 30, sin recurrir al modal.
- Core/Editor/QuestTrackerEditModeTests.cs:88,128 cubre prioridad, cobro, pista, barra, estado vacío y separación del botón en 1920 × 1080 y 2400 × 1080. Quedan pendientes las capturas 16:9 y 20:9 y comprobar el toque en Unity.

Rutas relativas a Assets/_Projet/Scripts. Roslyn aislado de Unity 6000.6.2f1 compiló Assembly-CSharp y Assembly-CSharp-Editor sin errores, con advertencias. Sin ejecutar Unity ni EditMode.
