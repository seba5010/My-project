# Matriz de reproducción P0 — Auditoría humana UAT-02

**Corte:** 2026-10-20, después de compilar y ejecutar los parches.  
**Fuente:** `Villa_del_Chef_Auditoria_Prueba_Humana_Correcciones_Confirmadas_v2.docx` y `Assets/_Projet/Documentation/TAREAS_PENDIENTES_CONSOLIDADAS_20261020.md` (sección 8).  
**Alcance:** los 12 hallazgos P0 confirmados por el propietario.  
**Regla:** `PARCIAL_AUTOMATIZADO` no es PASS. La causa raíz y el PASS requieren evidencia sobre el HEAD/build exactos y, cuando es visual o de input, revisión humana sobre una sesión gráfica.

## 1. Orden de ataque

1. **Aseguramiento de control y dinero:** `VDC-UAT-003`, `007`, `016`, `043`, `049`.
2. **Primer servicio viable:** `VDC-UAT-017`, `018`, `021`.
3. **Construcción y presentación:** `VDC-UAT-030`, `032`, `037`.
4. **Auditoría visual de personajes:** `VDC-UAT-027` (requiere tira QA y revisión humana).

## 2. Matriz

| ID | Pág./captura del Word | Padre(s) | Síntoma confirmado | Resultado esperado | Prueba mínima | Responsable de triaje | Estado |
|---|---|---|---|---|---|---|---|
| `VDC-UAT-003` | p. 1 / IMG-02 | `VDC-UI-001` | La rueda desplaza el teléfono y además hace zoom al mundo. | Scroll sobre el teléfono no llega a la cámara; fuera del teléfono el zoom sigue funcionando. | Abrir teléfono, hacer scroll dentro y fuera; verificar `Camera.orthographicSize` y posición antes/después. | UI/Input | `PARCIAL_AUTOMATIZADO` |
| `VDC-UAT-007` | p. 3 / — | `VDC-BUILD-002`, `VDC-UI-001` | PC fullscreen sin salida clara, menú ni modo ventana. | Pausa permite menú/salir con save; modo ventana usa barra nativa. | Alt+Enter/Escape, intentar salir y volver al escritorio; comprobar save. | UI/Input | `PARCIAL_AUTOMATIZADO` |
| `VDC-UAT-016` | p. 11 / — | `VDC-UI-001` | El icono de Frenesí queda permanentemente visible. | Se limpia al expirar, cancelar, cerrar local o cambiar de escena. | Activar/expirar/cancelar/cerrar local/cambiar escena; comprobar `activeSelf` y eventos. | UI/Input | `PARCIAL_AUTOMATIZADO` |
| `VDC-UAT-017` | p. 2 / — | `VDC-G1-001`, `VDC-BALANCE-001` | Oleada excesiva de clientes al abrir. | Llegadas graduales según capacidad y progreso. | Abrir partida limpia y medir clientes/minuto, cola y mesas libres durante 5 minutos. | Gameplay | `PARCIAL_AUTOMATIZADO` |
| `VDC-UAT-018` | p. 2 / — | `VDC-G1-001`, `VDC-BALANCE-001` | Paciencia insuficiente para los pedidos iniciales. | Primeras recetas realizables sin helper obligatorio. | Cronometrar pedido inicial completo: pedido→cocina→entrega→cobro. | Gameplay | `PARCIAL_AUTOMATIZADO` |
| `VDC-UAT-021` | p. 7 / — | `VDC-CITY-002`, `VDC-G1-001` | Algunos NPC atraviesan muros. | Rutas respetan colisiones; el fallback no teletransporta. | Grabar ruta de varios NPC; comprobar colliders, waypoints y distancia recorrida. | Gameplay | `PARCIAL_AUTOMATIZADO` |
| `VDC-UAT-027` | p. 4 / IMG-05, IMG-09 | `VDC-QA-AMBIENT-001` | Spritesheets con recorte, anclaje o secuencias defectuosas. | Tira QA por personaje/acción; runtime sin saltos ni duplicados. | Comparar `_Drop`, cuerpo completo, pies y frames por acción; revisar PPU/anclaje. | Arte/importación | `REQUIERE_REVISION_HUMANA` |
| `VDC-UAT-030` | p. 4 / IMG-04 | `VDC-UI-001`, `VDC-BUILD-001` | El horno deja ver el piso por dentro o detrás. | Opacidad/sorting correctos encendido y apagado. | Capturar horno en cocina y en build mode; revisar `SpriteRenderer.sortingOrder`, alpha y oclusión. | UI/Input | `PENDIENTE_APROBACION_ARTE` |
| `VDC-UAT-032` | p. 5 / IMG-07 | `VDC-BUILD-001` | El objeto cambia de escala al seleccionarlo/construirlo. | Inventario, ghost y colocado mantienen escala coherente. | Colocar el mismo mueble en varias rotaciones; medir `localScale` en los tres estados. | UI/Input | `PENDIENTE_RUNTIME` |
| `VDC-UAT-037` | p. 2 / — | `VDC-CITY-002` | Objetos exteriores sin colisión. | `Collider2D` por objeto sin bloquear corredores válidos. | Caminar contra cada objeto y por el corredor central; revisar `CompositeCollider2D`. | Gameplay | `PARCIAL_AUTOMATIZADO` |
| `VDC-UAT-043` | p. 9 / — | `VDC-VENDOR-001` | El catálogo permite/aparenta comprar comida descompuesta. | Ítem inválido no se compra, cobra ni entrega. | Forzar stock descompuesto; intentar compra y verificar oro, inventario y entrega. | Gameplay | `PARCIAL_AUTOMATIZADO` |
| `VDC-UAT-049` | p. 10 / — | `VDC-PHONE-QA-001`, `VDC-PHONE-002` | El teléfono cobra y no entrega el producto. | Compra UI real atómica; reinicio y rollback; no basta EditMode. | Compra desde la UI, confirmar débito, entrega, save/load y reintento. | Gameplay | `PARCIAL_AUTOMATIZADO` |

## 3. Criterio de cierre por tarjeta

Una UAT P0 solo puede pasar a `ENTREGADA_PARA_REVISION` cuando exista:

- reproducción sobre el build exacto, con fecha y hash;
- causa raíz o hipótesis descartada con evidencia;
- parche mínimo revisado;
- prueba automática o pasos manuales reproducibles;
- captura/video/log cuando el defecto sea visual o de input;
- confirmación de que no se rompió el flujo G1 ni el save.

## 4. Límites de esta matriz

- Sí se ejecutaron compilación, EditMode, smoke PlayMode, build Windows y smoke del ejecutable (dos pasadas: 2026-10-20 primera y segunda); los resultados están en `Evidencia/resumen_final_20261020.md`.
- No se pulsaron botones en una sesión gráfica ni se capturaron 16:9/20:9; por eso no hay PASS de UAT.
- Los cambios de `027`, `030` y `032` no se aplicaron a ciegas: dependen de assets, arte o reproducción exacta.
- Los informes de triaje de UI/Input, Gameplay y Arte se guardan en carpetas separadas bajo `QA/UAT/20261020/`.
- Cualquier cambio de arte requiere comparación visual y aprobación del propietario; no se reemplazan sprites canónicos en lote.

## 5. Evidencia de la ejecución final (2026-10-20, segunda pasada)

| Comprobación | Resultado | Archivo |
|---|---|---|
| Compilación | 0 errores, 0 warnings (5 corregidos) | consola / `BuildTest3.log` |
| EditMode | 161/172 PASS, 11 failed (10 RecipeAudit + 1 nico.asset), 0 skipped | `Logs/QA_UAT_20261020/EditModeTest3.xml` |
| Smoke PlayMode | `02_Restaurant`, `PauseMenuUI=True`, 135 colliders, 12/12 props, pausa `timeScale=0`, sin excepciones | `Logs/QA_UAT_20261020/PlayModeTest3.log` |
| Smoke ejecutable | `00_Boot` → `01_MainMenu`, sin excepciones | `Logs/QA_UAT_20261020/Player_Final2_Smoke.log` |
| Build Windows | Succeeded, 0 errores, 3 warnings, 816,7 MB | `Logs/QA_UAT_20261020/BuildTest3.log` |

**Build:** `Builds/Windows/VillaDelChef/VillaDelChef.exe`, SHA-256 `6833A3B986DA4ACF7EF8B009BAE7136A01BE3734071D9DDC57B3DD115830536A`; `Assembly-CSharp.dll` SHA-256 `930964CCD9343C6F8C8D70A4F6E555D84A4074580C0165E6A2A1DB4F0D1C2F50`.
