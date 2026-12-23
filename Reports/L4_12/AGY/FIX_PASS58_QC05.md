# Pasada 58 · QC-05

En `pass58/editmode.xml` (líneas 916–919 y 953–956), NUnit intentó invocar dos métodos de instancia sin una instancia de la clase de prueba. Ambos fallaron antes de entrar en el test. Las trazas no permiten determinar por qué faltaba la instancia.

Convertí en estáticos `StoryService_18_Load_RestoresOnlyWaitingOrders_AndClosesOnce`, sus tres auxiliares de creación y limpieza, y `PhoneMessageUI_WithoutService_ShowsBothEmptyStateLines`. Se conservaron las aserciones y el código del juego.

Roslyn (SDK 10.0.401) compiló Assembly-CSharp y Assembly-CSharp-Editor con 0 errores en ambos. Usé las respuestas de Bee con salidas en `Temp/QC05_pass58` y la referencia recién compilada del juego. No ejecuté Unity. Queda pendiente confirmar el resultado en EditMode.
