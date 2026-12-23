# Revisión 5 · Cierre de servicio

21 de diciembre de 2026

1. `CustomerManager` expone si la corrutina de restauración sigue en curso. `RestaurantOperatingManager` permite el cierre por plazo de 10 s solo cuando ya no hay una restauración activa. Si el servicio ya publicó `Closed`, recuperar clientes tarde no genera otro cierre ni otro resumen. La siguiente apertura habilita un nuevo cierre.
2. El guardado invalida la marca anterior y registra el frame solo si `SaveGame()` devuelve `true`. Un fallo al entrar en `Closing` permite reintentar en `Closed` durante el mismo frame.
3. `FinDeDiaFix2EditModeTests` asigna `CustomerManager.Instance` y comprueba que cuenta un cliente activo.
4. Las pruebas usan `SaveManager` con su almacenamiento real y una ruta temporal aislada. Se agregó una prueba de escritura fallida y reintento que verifica el JSON final. Se omite en sesiones configuradas solo en memoria.

La regresión de restauración tardía cuenta eventos `Closed` con la corrutina activa y abandonada. Simula la recuperación y salida del cliente y comprueba un solo cierre por servicio, incluida una reapertura posterior.

Roslyn con SDK 10.0.401 y respuestas de Bee `1900b0aE.dag`. Ambos ensamblados devolvieron código 0 y cero errores. `Assembly-CSharp` emitió dos advertencias, CS0414 en `DayStatsTracker.cs` y UAC1015 en `SaveData_CharacterAffinity.cs`. `Assembly-CSharp-Editor` compiló sin advertencias. Registros en `Temp/AGYFixReview5/`. No se ejecutaron Unity ni las pruebas EditMode.
