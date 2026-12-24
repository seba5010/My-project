# EXPANSIONES_DATOS_Y_FLUJO

## Datos

En Assets/_Projet/Resources/Expansions/ se verificó que únicamente cambió la línea costGold de cada YAML. Los precios coinciden con ExpansionPrices en ChileEconomyPrices.cs.

| Archivo | Antes | Ahora (CLP) |
|---|---:|---:|
| exp_crafting.asset | 22.030 | 220.300 |
| exp_crops.asset | 30.000 | 300.000 |
| exp_terrace.asset | 35.910 | 359.100 |
| exp_market.asset | 55.160 | 551.600 |
| exp_kitchen.asset | 47.630 | 476.300 |

La búsqueda con ripgrep de los importes antiguos, incluidos literales con separadores, no encontró expectativas antiguas de expansión. Las coincidencias de 30.000 corresponden a recompensas. La cocina sigue fuera de venta.

## Prueba EditMode

En Assets/_Projet/Scripts/Core/Editor/ se añadió ExpansionCompraCompletaEditModeTests.cs y su .meta. Se extendieron mediante partial la clase de ExpansionesFlujoEditModeTests.cs y su mock para reutilizar preparación, salas, gestores y limpieza. El caso nuevo llama al gestor directamente y recarga el resultado de la compra. Los casos existentes conservan la cobertura de UI y de las cuatro salas precargadas.

El Taller se intenta comprar con 220.299 CLP y luego con 660.900 CLP. Se comprueban el rechazo sin efectos, el saldo de 440.600 CLP, un solo evento, apertura de puerta y paso, retirada del sello, límite derecho de cámara de 9 a 15,5, solicitud compra_expansion y rechazo de recompra antes y después de recargar con otro gestor.

El mock intercepta SaveGame y conserva JSON en memoria mediante PopulateSaveData. RequestSaveSoon usa el temporizador real con avance simulado de 1,6 s. El flujo de producción también pide guardado inmediato. Se conservó ese comportamiento. No se modificaron fórmulas, SaveData ni código de ejecución.

Se corrigió una fuga del entorno de pruebas. Leer RecipeMasteryManager.Instance en SetUp podía crear un GameObject ajeno a la limpieza y restaurarlo después. Ahora se lee el campo estático por reflexión sin instanciarlo. Los eventos se desconectan en finally y TearDown restaura los gestores y destruye los objetos de prueba.

## Verificación

python Reports/Dispatch/precompila.py terminó con código 0 y cero errores en Assembly-CSharp, Assembly-CSharp-Editor, Jugador-PC y Jugador-Android. No se ejecutó Unity ni se corrieron las pruebas EditMode. La recarga en memoria queda pendiente de validación en Unity.
