# VDC-L2-06 · Tutorial y capítulo 1

Rutas relativas a Assets/_Projet/Scripts.

- Managers/TutorialManager.cs:124,215,221,225,244. Se conservó el avance por compra telefónica sin huerto o cosecha con huerto, la guía de Misiones y la recarga al finalizar o saltar.
- Managers/QuestManager.cs:685. Se evita la activación anticipada de story_01_abrir durante el tutorial. Se respeta el progreso ya guardado y la finalización previa aunque Start se ejecute en otro orden.
- Managers/TutorialManager.cs:40,227, UI/TutorialUI.cs:212 y UI/HUDController.cs:412. MentorName conserva «Don Mateo» provisionalmente. El propietario decide el nombre y si coincide con «Chef Matías», vendedor viajero de NPC/ChefMatiasWorldBootstrap.cs:97. Managers/ContextualTutorialManager.cs:108 omite su consejo de plaza con la ciudad bloqueada.
- Core/Editor/TutorialToStoryEditModeTests.cs:65,112,158,188 y Core/Editor/MiracleTeachingAndPhoneEditModeTests.cs:140. Pruebas en memoria de transición, salto, mensajes sin ciudad y mentor configurable.

Roslyn aislado en Temp/L20406Roslyn. Assembly-CSharp y Assembly-CSharp-Editor compilaron sin errores. Claude tiene pendiente ejecutar EditMode y comprobar las parcelas en Play Mode. Sin ejecución de Unity ni acceso a partidas reales.