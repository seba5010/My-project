# Revisión de rutas de clientes · 22 de diciembre de 2026

Revisión estática, sin ejecutar Unity. Rutas relativas a `Assets/_Projet/Scripts/`. En el código revisado, el reintento está en `CustomerLifecycleRoutine`. Los clientes caminan con collider sólido y se sientan como trigger, tanto solos como en grupo (`Customers/CustomerController.cs:1238-1239,1278-1279,2716-2717`).

1. **Alta · Reserva retenida por oscilación** — `Customers/CustomerController.cs:1175-1188,2761-2783`. Dos clientes que se empujan en un paso estrecho pueden oscilar más de 0,003 unidades por paso sin acercarse al destino. Cada desplazamiento reinicia el contador y la espera nunca alcanza el reintento de silla.  
   **Arreglo** — Medir la mejora acumulada de la mejor distancia a la celda y limitar el tiempo por tramo. Sin progreso, salir del bucle para replanificar y, agotados los intentos, liberar la reserva.

2. **Alta · El grupo espera a un cliente de otra sesión** — `Customers/CustomerController.cs:950-951,1384-1388,1821-1824,2555-2558`, `Customers/CustomerPartyController.cs:239-261,306-310`. A se va sin receta y el pool lo reutiliza mientras B sigue en la mesa. A nunca entró en `finishedMembers` y ya no figura como `Leaving`. B puede esperar indefinidamente con la mesa reservada o, si se disuelve el grupo, expulsar al nuevo A.  
   **Arreglo** — Registrar las salidas por `CustomerSessionId` aunque el miembro no haya comido, separadas de la afinidad. Al disolver el grupo, actuar solo sobre miembros que conserven la sesión y el grupo originales.

3. **Media · Ayudante contratado durante el trayecto** — `Customers/CustomerController.cs:2716-2748,2800-2802`, `Managers/WorkerManager.cs:81-85`. Si el ayudante aparece después de iniciar la caminata, su collider sólido queda fuera de las excepciones. Los cuatro intentos internos reutilizan la misma configuración y el ayudante puede bloquear al cliente.  
   **Arreglo** — Suscribir los clientes activos a `WorkerManager.OnWorkersChanged`, actualizar las parejas de colliders activos al recibir el aviso y desuscribir en `OnDisable`. Conservar la inicialización al empezar cada caminata.

4. **Media · Salidas anticipadas sin alternativa** — `Customers/CustomerController.cs:1162-1169,1199-1214,2575-2591`. Sin mesa o tras fallar ambos intentos de asiento, el cliente ignora el resultado del camino directo. Si un obstáculo físico bloquea la puerta, desaparece en el comedor aunque haya un vecino accesible y emite la salida en estado `FindingTable` o `WalkingToTable`.  
   **Arreglo** — Compartir una única rutina final que marque `Leaving`, pruebe puerta y vecinos, publique una vez `TriggerCustomerLeft` y devuelva al pool. Mantener la cancelación previa de la reserva fallida.

5. **Media · Éxito de ruta lejos de la puerta** — `Customers/CustomerController.cs:2575-2582,2748-2750,2799`, `Utilities/GridPathfinding.cs:75-105,247-303`. Si el umbral forma parte de varias celdas bloqueadas sin mueble, la búsqueda acepta todo el perímetro del conjunto. Un cliente ya en el extremo opuesto obtiene una ruta vacía exitosa y desaparece sin probar los vecinos reales.  
   **Arreglo** — Validar la celda final contra la puerta y sus cuatro vecinos transitables antes de aceptar la salida. Mantener la búsqueda por perímetro para el acceso a muebles.

6. **Media · Foco heredado tras interrumpir un diálogo** — `Customers/CustomerController.cs:141-156,947-975,992-1024,2296,2348-2349`, `Workers/WorkerController.cs:1402-1405`. Al devolver al pool durante una frase, se detiene la corrutina antes de limpiar `isDialogueActive`. La siguiente visita hereda el foco y el ayudante omite su comanda.  
   **Arreglo** — Restablecer explícitamente la bandera y ocultar `NarrativeDialogueText` al devolver y al reutilizar el cliente, incluso si se interrumpió el diálogo.

7. **Media · Mesa sucia sin servicio** — `Customers/CustomerController.cs:1384-1388,2555-2558`, `Customers/CustomerPartyController.cs:251-272`. Si se agotan las recetas disponibles antes de pedir, los miembros salen sin comer. Cuando el último se retira, el grupo cancela la reserva y marca la mesa sucia aunque nunca recibió platos.  
   **Arreglo** — Cancelar siempre la reserva y marcar suciedad solo si hubo servicio o queda vajilla, como en `DisbandPartyAndLeave` (líneas 298-300). Dejar disponible la mesa vacía.

8. **Baja · Doble respuesta y vecinos fijos** — `Customers/CustomerController.cs:1080,2581,2813-2839`. Una alternativa exitosa comunica primero `false` y después `true`. Además, si se configura otra salida, se prueban los vecinos de (16,15). Hoy el receptor solo reasigna un booleano, por lo que la doble respuesta no duplica el evento de salida.  
   **Arreglo** — Calcular los vecinos mediante desplazamientos sobre `exitGridPos`. Invocar el callback una sola vez con el resultado definitivo, incluido el caso sin grilla.

**Comprobaciones sin fallo confirmado.** No encontré doble publicación ni doble despawn en una misma salida normal. El pool evita encolar dos veces la instancia (`Core/ObjectPoolManager.cs:166-177`). Las corrutinas propias se detienen al devolverla (`Customers/CustomerController.cs:992-995,2594-2600`). `IgnoreAgainst` consulta colliders en el momento, comprueba nulos y no conserva referencias entre visitas (líneas 2720-2734). La cancelación individual normal libera las sillas de la mesa (`Restaurant/Table.cs:857-883`).
