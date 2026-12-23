# Revisión cruzada de Antigravity · 23 de diciembre de 2026

Contrasté QA_HUD_RELACIONES, QA_TUTORIAL_TACTIL, QA_DESPENSA_CONSERVACION y QA_PRIMER_ARRANQUE con el código y las cuatro suites EditMode. La revisión fue estática. No ejecuté Unity.

## HUD y tutorial

- HUDController instala los controles y RestaurantHUDPresentation calcula los anclajes. El nuevo umbral de móvil también apilaba TopBar en PC a 1152 × 864 y desplazaba el dock a la base. Limité el umbral adicional a móvil y recuperé el doble margen del dock apilado en PC. En escritorio se conserva el umbral de 1100 px o formato vertical. Si falta espacio en una fila, el reloj reduce su ancho hasta 120 px conservando el borde derecho. Queda pendiente comprobar legibilidad y escalas extremas en pantalla.
- MobileTouchControlsUI devuelve false en Standalone. GetMessageForStep, TutorialUI y TutorialTargetIndicator distinguen PC y móvil. Los pasos de cocina y servicio indican clic y WASD/E en PC. Los mensajes iniciales de huerto y teléfono son neutros. N/X corresponde a los pasos jugables y Enter/A a los explicativos. No encontré un fallo de texto que justificara cambiar esos mensajes.

## Despensa

- AddItem sincroniza y publica OnInventoryUpdated antes de retornar. El retiro anterior dejaba disponible el lote durante ese evento. Un oyente podía retirar la misma unidad otra vez. Además, cuando solo cabía parte de la cantidad se publicaba un saldo temporal antes de revertirlo. TryRetrieveFromColdEntry ahora verifica capacidad y reserva las unidades antes de publicar. Conserva la antigüedad mayor y revierte la reserva si falla el ingreso.
- StoreInColdStorage valida desbordamiento antes de retirar. Producción discrimina frío y congelado mediante isFrozen. La API genérica sigue seleccionando el primer lote suficiente por identificador. TickAmbientSpoilage usa ingredientName con respaldo al identificador y ApplyOfflineSpoilage informa el total. No cambié caducidad ni persistencia.

## Arranque y pruebas

- HandleBackPressed ya ignoraba Atrás durante la entrada al restaurante. Desde el paso cero faltaba bloquear otras solicitudes al cargar el menú. Activé el bloqueo antes de la transición y amplié las pruebas de Atrás y Saltar en ambos sentidos.
- MainMenuController bloquea antes de iniciar la corrutina. La prueba de partida nueva no pulsaba Jugar y la de doble toque solo observaba el estado del botón. Ahora capturan el destino y cuentan solicitudes mediante un delegado exclusivo del editor sin entrar en Play Mode. La reflexión falla explícitamente si falta un campo o método.
- Añadí comprobaciones de dimensiones positivas, anclaje lateral en PC, caso 1152 × 864 y lista de fuentes no vacía. El tutorial comprueba mensajes no vacíos y el texto asignado a la interfaz. Despensa simula un segundo retiro desde el evento y comprueba que el oyente se ejecutó.
- Límites de cobertura existentes. El HUD simula Pausa y PhoneTab. La prueba de compra sin candidato queda inconclusa. La prueba de reingreso examina FloatingTextManager y el retorno de tienda, sin recorrer todas las escenas.

## Precompilación

La primera pasada detectó CS0246 en QuestClaimFlowEditModeTests.cs. Añadí únicamente el import de VillaDelChef.Economy a esa prueba. QuestManager quedó intacto.

Resultado final de `python Reports/Dispatch/precompila.py` con código de salida 0.

| Configuración | Errores |
| --- | ---: |
| Assembly-CSharp | 0 |
| Assembly-CSharp-Editor | 0 |
| Jugador-PC | 0 |
| Jugador-Android | 0 |

Las pruebas EditMode y la validación visual quedan sin ejecutar por instrucción del encargo.
