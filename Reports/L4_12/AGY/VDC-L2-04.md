# VDC-L2-04 · Arcos de comerciantes

Rutas relativas a Assets/_Projet/Scripts.

- Managers/QuestManager.cs:464,467,478,513,694. La validación existente de orden y actitud se conserva. Para cocinar se exige el mayor nivel entre la misión y la receta objetivo. Sin receta se mantiene el requisito de misión.
- UI/VendorUI.cs:650 y UI/PhoneUIController.Missions.cs:528,580,584. La pestaña Comerciantes ya permitía aceptar con la ciudad bloqueada. Ahora también muestra «Disponible en nivel N» sin botón de aceptación cuando solo falta nivel.
- Core/Editor/LanzSoloRestauranteEditModeTests.cs:228. Casos con requisito de misión reducido para comprobar la receta real, bloqueo, texto, umbral y requisito de misión superior. Bruno 03 exige 4, Amelia 02 exige 8 y Marina 03 exige 7. El 7 de Amelia en la prueba anterior corresponde a datos simulados.

Roslyn aislado en Temp/L20406Roslyn. Assembly-CSharp y Assembly-CSharp-Editor compilaron sin errores. EditMode pendiente de Claude. Sin ejecución de Unity ni acceso a partidas reales.