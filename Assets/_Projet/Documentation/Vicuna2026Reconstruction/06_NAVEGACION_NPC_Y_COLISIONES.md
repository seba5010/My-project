# 06 — Navegación NPC y colisiones

## Estado observado

- `VicunaPedestrianSpawner` usa listas de waypoints rígidas basadas en la maqueta anterior.
- La ocupación de bancas es una posición aleatoria, no una reserva de asiento vinculada al objeto.
- El detector de atasco usa `120` frames, por lo que cambia con los FPS.
- Al superar ese umbral el peatón se destruye; no replantea su ruta.
- `maxPedestrianLifetime` es 120 s, insuficiente para algunos recorridos de una plaza de 84 unidades más desvíos.
- El renderer nace con `sortingOrder = 20`, mientras el jugador ordena profundidad desde su Y.
- La escena alternativa contiene 143 colliders y la principal 60; aún no existe visualización de solapes y corredores del prototipo.

## Diseño de corrección

1. Crear un grafo de nodos bajo `06_PedestrianNavigation`, derivado de senderos ya aprobados.
2. Registrar accesos y cruces desde `VicunaWorldCoordinateSystem`.
3. Asociar `SeatPoint` y reserva temporal a cada banca real.
4. Medir atasco en segundos; intentar replanteamiento limitado antes de retirar al NPC.
5. Calcular lifetime desde longitud de ruta y velocidad, con margen para pausas.
6. Unificar sorting por punto de contacto de los pies.
7. Mantener separados peatones ambientales y clientes; el acceso al restaurante será un punto de transición, no un segundo `CustomerManager`.

## Estado de aceptación

**NO PROBADO.** No existe aún terreno ni grafo final. Las pruebas NPC-001..005 permanecen abiertas; no se modificó el spawner durante este ciclo para evitar diseñar rutas sobre una plaza todavía inexistente.
