# Matriz de reproducción P0 — Auditoría humana UAT-02

**Corte:** 2026-10-20  
**Fuente:** `Villa_del_Chef_Auditoria_Prueba_Humana_Correcciones_Confirmadas_v2.docx` y `Assets/_Projet/Documentation/TAREAS_PENDIENTES_CONSOLIDADAS_20261020.md` (sección 8).  
**Alcance:** los 12 hallazgos P0 confirmados por el propietario.  
**Regla:** `POR_REPRODUCIR` no significa corregido. La causa raíz y el PASS requieren evidencia sobre el HEAD/build exactos.

## 1. Orden de ataque

1. **Aseguramiento de control y dinero:** `VDC-UAT-003`, `007`, `016`, `043`, `049`.
2. **Primer servicio viable:** `VDC-UAT-017`, `018`, `021`.
3. **Construcción y presentación:** `VDC-UAT-030`, `032`, `037`.
4. **Auditoría visual de personajes:** `VDC-UAT-027` (requiere tira QA y revisión humana).

## 2. Matriz

| ID | Pág./captura del Word | Padre(s) | Síntoma confirmado | Resultado esperado | Prueba mínima | Responsable de triaje | Estado |
|---|---|---|---|---|---|---|---|
| `VDC-UAT-003` | p. 1 / IMG-02 | `VDC-UI-001` | La rueda desplaza el teléfono y además hace zoom al mundo. | Scroll sobre el teléfono no llega a la cámara; fuera del teléfono el zoom sigue funcionando. | Abrir teléfono, hacer scroll dentro y fuera; verificar `Camera.orthographicSize` y posición antes/después. | UI/Input | `POR_REPRODUCIR` |
| `VDC-UAT-007` | p. 3 / — | `VDC-BUILD-002`, `VDC-UI-001` | PC fullscreen sin salida clara, menú ni modo ventana. | Pausa permite menú/salir con save; modo ventana usa barra nativa. | Alt+Enter/Escape, intentar salir y volver al escritorio; comprobar save. | UI/Input | `POR_REPRODUCIR` |
| `VDC-UAT-016` | p. 11 / — | `VDC-UI-001` | El icono de Frenesí queda permanentemente visible. | Se limpia al expirar, cancelar, cerrar local o cambiar de escena. | Activar/expirar/cancelar/cerrar local/cambiar escena; comprobar `activeSelf` y eventos. | UI/Input | `POR_REPRODUCIR` |
| `VDC-UAT-017` | p. 2 / — | `VDC-G1-001`, `VDC-BALANCE-001` | Oleada excesiva de clientes al abrir. | Llegadas graduales según capacidad y progreso. | Abrir partida limpia y medir clientes/minuto, cola y mesas libres durante 5 minutos. | Gameplay | `POR_REPRODUCIR` |
| `VDC-UAT-018` | p. 2 / — | `VDC-G1-001`, `VDC-BALANCE-001` | Paciencia insuficiente para los pedidos iniciales. | Primeras recetas realizables sin helper obligatorio. | Cronometrar pedido inicial completo: pedido→cocina→entrega→cobro. | Gameplay | `POR_REPRODUCIR` |
| `VDC-UAT-021` | p. 7 / — | `VDC-CITY-002`, `VDC-G1-001` | Algunos NPC atraviesan muros. | Rutas respetan colisiones; el fallback no teletransporta. | Grabar ruta de varios NPC; comprobar colliders, waypoints y distancia recorrida. | Gameplay | `POR_REPRODUCIR` |
| `VDC-UAT-027` | p. 4 / IMG-05, IMG-09 | `VDC-QA-AMBIENT-001` | Spritesheets con recorte, anclaje o secuencias defectuosas. | Tira QA por personaje/acción; runtime sin saltos ni duplicados. | Comparar `_Drop`, cuerpo completo, pies y frames por acción; revisar PPU/anclaje. | Arte/importación | `POR_REPRODUCIR` |
| `VDC-UAT-030` | p. 4 / IMG-04 | `VDC-UI-001`, `VDC-BUILD-001` | El horno deja ver el piso por dentro o detrás. | Opacidad/sorting correctos encendido y apagado. | Capturar horno en cocina y en build mode; revisar `SpriteRenderer.sortingOrder`, alpha y oclusión. | UI/Input | `POR_REPRODUCIR` |
| `VDC-UAT-032` | p. 5 / IMG-07 | `VDC-BUILD-001` | El objeto cambia de escala al seleccionarlo/construirlo. | Inventario, ghost y colocado mantienen escala coherente. | Colocar el mismo mueble en varias rotaciones; medir `localScale` en los tres estados. | UI/Input | `POR_REPRODUCIR` |
| `VDC-UAT-037` | p. 2 / — | `VDC-CITY-002` | Objetos exteriores sin colisión. | `Collider2D` por objeto sin bloquear corredores válidos. | Caminar contra cada objeto y por el corredor central; revisar `CompositeCollider2D`. | Gameplay | `POR_REPRODUCIR` |
| `VDC-UAT-043` | p. 9 / — | `VDC-VENDOR-001` | El catálogo permite/aparenta comprar comida descompuesta. | Ítem inválido no se compra, cobra ni entrega. | Forzar stock descompuesto; intentar compra y verificar oro, inventario y entrega. | Gameplay | `POR_REPRODUCIR` |
| `VDC-UAT-049` | p. 10 / — | `VDC-PHONE-QA-001`, `VDC-PHONE-002` | El teléfono cobra y no entrega el producto. | Compra UI real atómica; reinicio y rollback; no basta EditMode. | Compra desde la UI, confirmar débito, entrega, save/load y reintento. | Gameplay | `POR_REPRODUCIR` |

## 3. Criterio de cierre por tarjeta

Una UAT P0 solo puede pasar a `ENTREGADA_PARA_REVISION` cuando exista:

- reproducción sobre el build exacto, con fecha y hash;
- causa raíz o hipótesis descartada con evidencia;
- parche mínimo revisado;
- prueba automática o pasos manuales reproducibles;
- captura/video/log cuando el defecto sea visual o de input;
- confirmación de que no se rompió el flujo G1 ni el save.

## 4. Límites de esta matriz

- No se ejecutó Unity ni el juego para este documento.
- No se modificó código, escena, prefab, arte ni configuración.
- Los informes de triaje de UI/Input, Gameplay y Arte se guardan en carpetas separadas bajo `QA/UAT/20261020/`.
- Cualquier cambio de arte requiere comparación visual y aprobación del propietario; no se reemplazan sprites canónicos en lote.
