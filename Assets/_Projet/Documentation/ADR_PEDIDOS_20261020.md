# Decisiones canónicas de pedidos y paciencia — 1.0

Fecha: 20 de octubre de 2026.  
Tarjeta: `VDC-ORD-001`.  
Estado: **ACEPTADA_TECNICA por dirección** bajo la delegación del propietario para terminar las tareas disponibles.

## Decisiones

| ADR | Decisión 1.0 | Consecuencia verificable |
|---|---|---|
| `ADR-ORDER-01` | Los tickets activos son exclusivamente runtime. Guardar/cargar ocurre con el restaurante cerrado y sin clientes, tickets, platos o pagos en curso. | `SaveData` no serializa referencias Unity ni tickets activos; al cargar no se recrean servicios parciales ni se conceden premios/penalizaciones. |
| `ADR-ORDER-02` | Si un integrante agota paciencia, se retira el grupo completo y se cancelan sus tickets de forma atómica. | Reservas y platos asociados se liberan una sola vez; la mesa no vuelve a disponible si quedó sucia. |
| `ADR-ORDER-03` | El pedido es automático. La preparación automática requiere un helper Friend contratado. | Sin helper no aparece trabajador dummy ni se inicia cocina automática. |
| `ADR-ORDER-04` | La paciencia no puede extenderse durante el servicio 1.0. | No existe compra, anuncio, gema ni acción repetible que modifique el temporizador. |
| `ADR-ORDER-05` | La pizarra de comandas es un modal compacto del HUD, separado del teléfono, no pausa la simulación y tiene cierre inmediato. | Safe area, estados legibles además del color y una sola suscripción a eventos. |

## Contrato de identidad y guardado

- `customerSessionId` se regenera por cada aparición del pool y nunca se persiste.
- `orderId` se deriva de la sesión y la receta durante runtime; no usa `GetInstanceID`.
- El historial diario, si se implementa, se deriva únicamente de tickets terminales y no reactiva pedidos.
- Saves legacy sin estos datos cargan con restaurante cerrado y colecciones runtime vacías.
- Cualquier futura persistencia de turnos activos requiere una ADR nueva y migración completa de cliente, mesa, plato, estación, tiempos y pagos; queda fuera de 1.0.

## Aprobación de paquetes delegados

Se aceptan técnicamente como insumo de implementación, sin afirmar integración ni aprobación estética final:

- `VDC-ORD-006-DEL`: seis eventos, diez arquetipos, variables verificadas, anti-repeat y seguridad editorial.
- `VDC-ORD-008-DEL`: burbuja/pizarra 16:9 y 20:9, safe area, botones 44–48 px y pendientes de arte explícitos.
- `VDC-EXP-006-DEL`: corpus narrativo etiquetado `FICTION`/`DOCUMENTED`, IDs no personales y conflictos editoriales declarados.
- `VDC-EXP-007-DEL`: ocho superficies compactas, cierres claros, sin reemplazo de arte original y pendientes de integración separados.

Los elementos `PENDIENTE_CONFIRMAR`, `PENDIENTE_ARTE` y `[BALANCE_PENDIENTE]` no se convierten en hechos implementados por esta aprobación.
