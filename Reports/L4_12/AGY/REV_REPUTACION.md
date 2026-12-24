# REV_REPUTACION · Villa del Chef · 2026-12-24

Revisión estática de QA_REPUTACION_PROPINAS.md y del código efectivo en Assets/_Projet/Scripts. El informe anterior describía eventos intermedios que ya no estaban en la copia revisada.

## Correcciones verificadas por lectura

- Customers/CustomerController.TryPayForMeal ya protegía el divisor y las propinas regular, grupal, manual, aderezo, roscas, música y maestría. Con satisfacción ≤ 0,50 (también con paciencia máxima inválida) sigue el pago base y la XP. Se evitó acreditar o mostrar reputación positiva, incluidos bonos. El evento de servicio ahora comunica false en ese caso, por lo que DayStatsTracker lo contabiliza como insatisfecho. Se conserva la penalización independiente por agotar la paciencia.
- Economy/EconomyManager.AddExperience delega en Progression/ProgressionManager. Tras descontar cada umbral y sincronizar el saldo, ahora se emite OnLevelUp por cada nivel alcanzado en orden. Los oyentes reciben cada nivel como argumento y CurrentLevel ya contiene el final. Con multiplicador 1 desde nivel 1, 700 − 180 − 415 deja 105 XP y eventos [2, 3]. Con 2000 quedan 685 XP y eventos [2, 3, 4]. Se conserva el límite de XP existente en nivel 50. Cargar restaura el saldo sin emitir subidas.
- Restaurant/ReviewService ya excluía a quien había comido de la reseña negativa al salir. No encontré instancia en escenas o prefabs ni creación en el código de juego. Managers/CustomerManager.Start ahora lo inicia si falta tras excluir ciudad y tienda. Se conectaron los eventos de guardado y carga con desconexión al destruirse. La carga usa el SaveData recibido, reemplaza el historial incluso si viene vacío y reconstruye el contador diario. Guardar vacía la lista de destino antes de copiar. Recargar repetidamente no añade copias. No se depuran duplicados preexistentes por ID. Se mantienen 3 reseñas por día y 10 almacenadas.

## Balance

No modifiqué fórmulas, precios ni assets. CustomerController conserva el factor 0,6 mientras IsOrderInProgress() es verdadero. CustomerManager.SpawnLimit limita a dos clientes simultáneos en niveles 1 y 2 y CanAdmitCustomers comprueba el grupo completo. ChileEconomyPrices.InitialWorkingCapital sigue en 250000 y se usa al crear partida.

Los precios de ChileEconomyPrices coinciden con HEAD. Los cinco costGold serializados ya diferían al iniciar la revisión y coinciden ahora con ese catálogo. No se puede atribuir ese cambio a un agente concreto con el diff compartido.

| Expansión | Asset en HEAD | Asset local y catálogo CLP |
|---|---:|---:|
| Taller | 22030 | 220300 |
| Huerto | 30000 | 300000 |
| Cocina | 47630 | 476300 |
| Mercado | 55160 | 551600 |
| Terraza | 35910 | 359100 |

## Verificación

Actualicé QaProgresionEditModeTests y ReputacionPropinasEditModeTests, que exigían un único evento final. Añadí comprobaciones de reputación, saldo al recargar y cargas repetidas con cambio a historial vacío.

python Reports/Dispatch/precompila.py terminó con código 0. Assembly-CSharp, Assembly-CSharp-Editor, Jugador-PC y Jugador-Android dieron 0 errores cada uno. Por instrucción no ejecuté Unity ni las pruebas EditMode. Los ejemplos de XP son trazas manuales y la verificación de persistencia es estática.
