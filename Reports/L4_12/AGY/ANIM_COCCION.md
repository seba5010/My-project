# ANIM_COCCION

[Lámina a 3×](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/AnimCoccion/lamina.png)

La primera columna muestra el frente original en reposo. Siguen ocho cuadros a 9 fps. De arriba abajo aparecen la freidora con aceite y sacudida alternada, el fregadero con dos chorros y espuma, el horno industrial con cristal cálido, la parrilla con brasas, carne, chispas y humo corto translúcido, el molino y el procesador con vibración de un píxel y partículas. Los apoyos permanecen fijos.

KitchenFurniturePresentation reutiliza PotFrame y lee CookingStation.State o ApplianceWorkstation.State, que incluye el lavado y la elaboración de CraftingStation. Solo Cooking activa las hojas nuevas. Al salir de ese estado recupera el sprite original. La olla conserva su ciclo propio de quemado. La animación se limita al frente a 0°, igual que las uniones. Las demás orientaciones mantienen el arte direccional.

Resources/Furniture/KitchenMotion contiene 34 hojas Multiple. Cada uno de los cuatro muebles de suelo tiene ocho versiones para solo, izq, med, der y ambas mitades par con y sin ext. Cada mitad consulta su estado por separado. Los dos aparatos de encimera conservan su soporte independiente. Los cuadros sustituyen el sprite de KitchenVisual sin cambiar su capa, escala ni orden y sin añadir luces. El generador anim_coccion.py lee los frentes existentes mediante fbase.py.

## Verificación sin Unity

Revisé la lámina y corregí el desplazamiento de las patas del molino. Verifiqué 34 GUID distintos, ocho cuadros diferentes por hoja, rectángulos, PPU 32, Point y compresión desactivada. En las ocho variantes del horno todos los píxeles modificados quedan en x 7–44 e y 28–37 desde arriba, dentro del vidrio.

Roslyn C# 9 compiló Assembly-CSharp y Assembly-CSharp-Editor con código de salida 0 mediante compileanim.py. KitchenContinuityEditModeTests.Motion_OnlyWhileWorking incluye seis casos de reposo, ocho cuadros, repetición y vuelta al reposo. Por instrucción del dueño no se abrió Unity. Quedan pendientes la importación real, la ejecución EditMode y la comprobación en juego de las parejas con estados distintos y de la visibilidad de los platos.
