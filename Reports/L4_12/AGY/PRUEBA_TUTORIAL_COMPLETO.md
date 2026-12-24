# PRUEBA_TUTORIAL_COMPLETO

## Cobertura

TutorialCompletoEditModeTests.cs aporta cinco casos EditMode. Dos recorren la partida nueva, uno de ellos con recarga en ServeCustomer. Dos aíslan acciones anticipadas porque TutorialManager recuerda la cocción y el cobro adelantados. El quinto salta el tutorial desde el inicio.

| Paso | Acción del recorrido |
| --- | --- |
| HarvestFirstCrop | Añadir tomate al inventario y emitir TriggerPhoneShopDelivered |
| CookFirstDish | TriggerCookingStarted con una receta de plato |
| ServeCustomer | TriggerCustomerServed con satisfacción verdadera |
| ExplainMarketAndFarming | NextStepFromButton |
| ExplainQuestsAndFinish | NextStepFromButton |
| Completed | Verificar persistencia, salida, recompensas y recarga |

La prueba exige que los eventos ajenos no cambien el paso ni generen guardados. La entrega a la mesa y el cobro insatisfactorio no acreditan el servicio. Se conserva el avance manual previsto en los dos primeros pasos y la cosecha alternativa cubierta por FirstSessionFlowTests.

## Corrección

NextStepFromButton permitía pasar de ServeCustomer a ExplainMarketAndFarming sin cobrar. Ahora en ese paso vuelve a emitir la guía actual. Se conserva el botón interactivo exigido por RevTutorialHoyEditModeTests. No se modificaron textos, fórmulas ni SaveData.cs.

## Aislamiento y salida

Se amplió a internal la visibilidad del mock y tres helpers de FirstSessionFlowTests. El mock derivado captura SaveGame como JSON en memoria. La reanudación destruye el tutorial, deserializa otra instancia de SaveData y ejecuta Awake, OnEnable y Start por reflexión. TearDown limpia objetos, suscripciones, singletons y la opción de sesión en memoria.

Completar y saltar comparten las mismas comprobaciones de estado, recompensa, evento único y persistencia. RestaurantExitDoorTrigger debe retirar el bloqueo del tutorial incluso sin gestor activo. El acceso efectivo a Vicuña sigue sujeto a CityAccessConfig.

## Verificación

Última ejecución de `python Reports/Dispatch/precompila.py` con código de salida 0.

| Configuración | Errores |
| --- | ---: |
| Assembly-CSharp | 0 |
| Assembly-CSharp-Editor | 0 |
| Jugador-PC | 0 |
| Jugador-Android | 0 |

Por instrucción del usuario no se ejecutó Unity. La compilación no verifica las aserciones en ejecución.
