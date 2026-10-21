# Villa Chef Audit MCP

Servidor MCP local para que un modelo pueda iniciar Play Mode, ejecutar acciones semanticas del juego, capturar el Game View y recibir el PNG para evaluacion visual.

## Configuracion en Codex

Desde una terminal, una sola vez:

```powershell
codex mcp add villa-chef-audit -- node "D:\escritorio\My project\Tools\VillaChefAuditMCP\server.mjs"
```

Reinicie la sesion de Codex despues de registrarlo. El servidor no requiere `npm install` ni paquetes de terceros.

Configuracion TOML equivalente:

```toml
[mcp_servers.villa-chef-audit]
command = "node"
args = ["D:\\escritorio\\My project\\Tools\\VillaChefAuditMCP\\server.mjs"]
startup_timeout_sec = 180
tool_timeout_sec = 180
```

## Flujo recomendado

1. Llame directamente a `capture_game` indicando escena y resolucion. La herramienta abre Unity, entra en Play Mode y espera el bootstrap automaticamente.
2. Revise que la respuesta incluya `verifiedUnityCapture: true`, `captureSource: UnityEngine.ScreenCapture`, escena y dimensiones correctas.
3. Use `game_action` para preparar el siguiente estado visual.
4. `game_action` para abrir UI, cambiar hora, enfocar objetos o pulsar botones.
5. `capture_game` despues de cada estado importante.
6. `stop_game_session` al terminar.

Las capturas y mensajes temporales quedan en `Library/VillaChefAuditMcp/`, por lo que no contaminan `Assets` ni Git.

`capture_game` funciona en modo fail-closed: si Unity no abre, Play Mode no esta activo, la escena no coincide o el PNG no tiene la resolucion solicitada, devuelve un error y **no entrega ninguna imagen**. Un agente no debe sustituir ese error por una captura del escritorio mediante computer-use.

## Acciones disponibles

- `toggle_pause`, `toggle_phone`
- `open_inventory`, `open_market`, `open_story_book`, `open_album`, `open_staff`
- `toggle_build_mode`
- `prepare_build_ghost`, `rotate_build_selection`
- `trigger_frenzy`, `end_frenzy`
- `show_tutorial`, `hide_tutorial`
- `open_cooking_station`, `close_cooking_station`
- `audit_phone_scroll`, `close_overlays`
- `open_restaurant`, `close_restaurant`, `spawn_customer`
- `set_world_time` (hora decimal; `20.5` = 20:30)
- `focus_object` (nombre exacto o parcial de GameObject)
- `click_ui` (nombre exacto o parcial de un `Button` activo)
- `click_screen` (coordenadas del Game View; usar solo si no hay nombre semantico)
- `load_scene`, `wait`

## Seguridad de la auditoria

El puente no ofrece comandos de shell arbitrarios ni escritura sobre assets. Solamente acepta el catalogo anterior. Las capturas se sanea a nombres PNG y permanecen dentro de `Library/VillaChefAuditMcp/captures`.

Cada PNG entregado debe cumplir simultaneamente:

- Heartbeat perteneciente a este proyecto de Unity.
- Editor en Play Mode.
- Escena solicitada activa.
- Resolucion de Game View solicitada.
- Procedencia declarada `UnityEngine.ScreenCapture`.
- Firma PNG y dimensiones IHDR verificadas antes de enviarla al modelo.

## Verificacion rapida

```powershell
node "Tools/VillaChefAuditMCP/server.mjs" --self-test
```

La comprobacion aislada del puente (util cuando otros scripts del juego tienen errores) es:

```powershell
dotnet build "Tools/VillaChefAuditMCP/BridgeCompileCheck.proj"
```

Con Unity disponible, la regresion extremo a extremo que exige una captura real de `02_Restaurant` es:

```powershell
npm run test:live --prefix "Tools/VillaChefAuditMCP"
```

La prueba falla si no recibe un PNG Unity-only certificado; nunca usa el escritorio como alternativa.

La corrida completa del Protocolo Maestro (34 casos en 1920×1080 y 2400×1080) se ejecuta con:

```powershell
npm run audit:protocol --prefix "Tools/VillaChefAuditMCP"
```

Genera 68 PNG y un `manifest.json` en `Assets/_Projet/Documentation/QA/UAT/<fecha>/MCP_Completo_<fecha>/`.
