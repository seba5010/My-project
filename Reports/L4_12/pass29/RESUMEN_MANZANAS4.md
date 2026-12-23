# MANZANAS4 · Vicuña · 17 de diciembre de 2026

## Diagnóstico y cambio

En BlockPlan.Populate el casco acababa en Y=168 inclusive. El barrido de fachadas ignoraba frentes más al norte y la búsqueda por vecindad descartaba toda componente que saliera del casco. AFUERAS1 tampoco admitía solares dentro de ese límite. La reconstrucción externa de Tilemap_Roads y Tilemap_Sidewalks de la pasada 28 encontró cuatro componentes grandes desde Y=99 hasta 189 en X=-61..21, 91..126, 131..166 y 171..195. El bloque central ya cerraba en Y=160. También se recuperan dos cuadras menores al norte.

El casco ahora abarca [-100,210) × [-95,194), incluida la vía de Independencia con sus veredas. Al este de Baquedano las calles continúan fuera del damero. Se eligieron diez casillas de fondo en [200,210) × [-85,190) para una hilera de solares. Solo entran celdas libres. Ambos sectores usan el reparto existente por frentes, techos L/U, patios de greda y huertos. El límite de AFUERAS1 acompaña al urbano.

El Pueblito VIC-005 está al norte de la plaza en la captura 09 y en el generador. Se mantuvo su ubicación. El adoquín gris existente forma una cenefa y guías en gris azulado. Se añadieron dos bancas, dos maceteros de lavanda y dos faroles. Se conservan el zaguán y las filas de acceso a los cinco puestos.

## Verificación

- Se extendió Manzanas2_CoberturaPorCuadraYAccesoDesdeGabrielaMistral. Exige al menos 35 cuadras cerradas evaluadas, construcción presente y hasta 35 % de tierra por cuadra y por cada uno de cinco tramos orientales. Cuenta las huellas de fachadas y módulos y el pavimento de patios como suelo cubierto. Descuenta agua, senderos y plaza. Mantiene la comprobación anterior del 75 % del interior y el BFS. Se actualizó el ámbito de Manzanas3 y Afueras1.
- Sobre las vías del bake anterior se identificaron 35 cuadras cerradas de al menos 120 celdas además de la plaza. Simulación local de los rectángulos del patio sin solapamientos, con las 336 celdas libres conectadas desde la entrada y los cinco mostradores alcanzables. No incluye el recorrido exterior desde la calle.
- Roslyn externo SDK 10.0.401 con referencias Bee 1900b0aE.dag, sin analizadores Unity. Assembly-CSharp y Assembly-CSharp-Editor terminaron con código 0, cero errores y 2 y 20 advertencias respectivamente. Temporales en Temp/M4. git diff --check sin errores de espacios en ambos C#.
- Claude debe ejecutar el bake, EditMode y capturas. Revisar especialmente los fondos largos al noroeste, la transición rural de Baquedano y el acceso completo desde Gabriela Mistral. La cobertura final y el aspecto visual quedan por confirmar. Sin ejecutar Unity ni modificar escenas, arte, metadatos o patrimonio.
