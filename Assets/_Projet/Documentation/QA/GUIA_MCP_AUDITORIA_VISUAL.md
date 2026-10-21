# Guia MCP de auditoria visual

El proyecto incorpora un puente local para que un modelo pueda observar el Game View y dirigir pruebas sin depender de coordenadas de escritorio.

## Componentes

- `Assets/_Projet/Scripts/Core/Editor/VillaChefAuditMcpBridge.cs`: ejecuta acciones dentro de Unity y genera capturas.
- `Tools/VillaChefAuditMCP/server.mjs`: expone esas capacidades mediante MCP stdio.
- `Library/VillaChefAuditMcp/`: transporte temporal de solicitudes, respuestas y PNG; esta carpeta no se versiona.

## Herramientas MCP

| Herramienta | Proposito |
|---|---|
| `audit_status` | Confirma Editor, Play Mode, escena y resolucion. |
| `start_game_session` | Abre una escena y entra en Play Mode. |
| `game_action` | Ejecuta una accion semantica o pulsa UI. |
| `capture_game` | Abre/verifica Unity y Play Mode, captura exclusivamente Game View y entrega un PNG validado al modelo. |
| `stop_game_session` | Sale de Play Mode. |
| `list_audit_actions` | Informa el catalogo vigente. |

## Patron para un caso visual

1. Invocar `capture_game` con `scene=02_Restaurant`, `width=1920`, `height=1080` y `auto_start=true`.
2. Confirmar en la respuesta `verifiedUnityCapture=true`, fuente Unity, escena y resolucion.
3. Evaluar la captura base devuelta por el propio puente.
4. Ejecutar la accion requerida por el protocolo.
5. Esperar animaciones o carga.
6. Capturar el estado resultante.
7. Comparar visualmente con los criterios de aceptacion y anotar PASS, FAIL u OBSERVACION.

Para 20:9 se reutiliza la misma sesion con 2400x1080, evitando abrir una segunda instancia de Unity.

## Limitaciones intencionales

- El MCP no decide por si solo si una composicion es bonita o legible: devuelve la imagen para que el modelo la evalúe.
- `click_screen` solo interactua con UI reconocida por `EventSystem`; no inyecta entrada global de Windows.
- Compras, contrataciones y otras acciones que alteren el guardado deben auditarse con una copia o fixture de save. El puente no las automatiza directamente.
- Si `capture_game` falla, queda prohibido sustituirla por una captura del monitor o del escritorio. El caso se registra como bloqueado hasta recuperar Unity.
