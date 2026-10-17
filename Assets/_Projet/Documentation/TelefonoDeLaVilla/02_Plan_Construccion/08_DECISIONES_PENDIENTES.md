# Decisiones de diseño abiertas — deben consultarse, no inventarse

| ID | Pregunta | Valor provisional seguro | Cómo se valida |
|---|---|---|---|
| D01 | ¿Instalación sobre main o feature/gravitas? | Trabajar copia de feature, jamás fusionar a main sin permiso | confirmar rama activa del desarrollador |
| D02 | ¿Catálogo tienda digital comparte stock con NPC? | stock digital independiente / sin límites falsos | aprobar concepto |
| D03 | ¿Pedido directo tiene recargo? | 25% heredado del prototipo, provisional | balance economía |
| D04 | ¿Tiempo paquete real o de juego? | UTC real 120 s heredado del prototipo | test de offline y ritmo de juego |
| D05 | ¿Retiro en teléfono, buzón o ambos? | teléfono v1; buzón opcional futuro | decidir experiencia |
| D06 | ¿Entrega de muebles? | colocar en `pendingFurnitureToPlace` tras revisión API | validar 3 muebles y recarga |
| D07 | ¿Comida perecedera se deteriora en tránsito? | no añadir degradación sin diseño | compatibilidad PreservationManager |
| D08 | ¿App Música controla Spotify de verdad? | no; enlaces oficiales solo | investigar permisos y políticas antes de vincular |
| D09 | ¿YouTube Music reproduciendo dentro del juego? | no; enlace sin extracción | análisis legal/API |
| D10 | ¿Radio streaming local? | solo música propia/licenciada | validar licencias y fuentes |
| D11 | ¿Chat con NPCs primero o online? | NPC y borradores locales primero | validar narrativa e identidad |
| D12 | ¿Perfil social se registra? | offline, sin correo/cuentas | backend posterior |
| D13 | ¿Abrir teléfono pausa el juego? | NO, restaurante continúa | experiencia usuario/QA |
| D14 | ¿Cerrar conserva pantalla o vuelve a inicio? | conserva estado del carrito, pantalla último estado a decidir | prueba UX |
| D15 | ¿Notificaciones de pedidos se pierden si se borra historial? | no, pedidos fuente de verdad | QA integración |
| D16 | ¿Aprobación visual por cada icono? | capturas antes de subir Git; assets nuevos limitados | propietario |
