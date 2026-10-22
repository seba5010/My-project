# Informe MCP — Protocolo Maestro completo

- Fecha final: 21-10-2026
- Motor: Unity 6000.6.2f1
- Ejecutor: `villa-chef-audit` MCP
- Captura: `UnityEngine.ScreenCapture` desde Game View
- Resoluciones: 1920×1080 y 2400×1080
- Casos documentados: **34/34**
- Ejecuciones aprobadas: **68/68**
- Capturas verificadas: **68/68**
- Acciones MCP fallidas en el manifiesto final: **0**

## Dictamen

Los 34 casos del protocolo aprobaron en ambas resoluciones. Cada resultado exige simultáneamente:

1. que todas las acciones semánticas del caso respondan correctamente;
2. que Unity esté en Play Mode, en la escena y resolución solicitadas;
3. que el PNG provenga de `UnityEngine.ScreenCapture`;
4. que las dimensiones del archivo coincidan con la resolución solicitada.

El detalle individual —acciones, respuestas, veredicto y enlace a cada PNG— está en `INFORME_AUTOMATICO_34_CASOS.md`. Los metadatos estructurados completos están en `manifest.json`.

## Reparaciones verificadas

- Ciclo día/noche y faroles nocturnos con actualización inmediata.
- Peatones con cuatro comportamientos auditables.
- Medición real del árbol patrimonial desde el PNG fuente.
- Sincronización semántica del reloj entre formato 24 h y HUD de 12 h.
- Compra móvil real, costo con recargo oficial, inventario y rollback persistido.
- Sombras de contacto para jugador, clientes y ayudantes sin alterar la opacidad del personaje.
- Caminata cardinal medida mediante bounds reales de animación.
- Ciclo completo del cliente: entrada, puerta, mesa/silla, pedido, plato, consumo, pago y salida.
- Ayudante canónico Friend con uniforme, sin dummy activo y excluido del pool de clientes.
- Ghost y objeto final con escala equivalente.
- Cuatro orientaciones visuales con `Quaternion.identity`.
- Mesa 2×2 con cuatro sillas enlazadas y auto-facing cardinal.
- Limpieza de overlays y hora diurna de preparación para que la evidencia no quede oscurecida u obstruida.

## Correcciones del ejecutor MCP

- Las solicitudes que expiran se eliminan y no contaminan futuras corridas.
- Una captura ya no puede ocultar el fallo de una acción: el caso queda `FAIL` si falla cualquiera de las dos condiciones.
- La ausencia de `VDC_CASES` selecciona correctamente los 34 casos; una selección inválida falla de forma explícita.
- Las ejecuciones parciales actualizan únicamente sus casos y conservan el resto del manifiesto.
- El informe individual se regenera automáticamente después de cada corrida.

## Evidencia

- `manifest.json`: 68 resultados, todos con `passed=true`, `captured=true` y `verifiedUnityCapture=true`.
- `Capturas_1920x1080/`: 34 PNG.
- `Capturas_2400x1080/`: 34 PNG.
- `INFORME_AUTOMATICO_34_CASOS.md`: 34 secciones y dos verificaciones por caso.
- Compilación del proyecto: 0 errores; permanecen 2 advertencias UAC0005 preexistentes en `Protocol26Uat.cs`.
- Autoprueba MCP: 6 herramientas, 42 acciones semánticas y validación de dimensiones PNG.

Este dictamen certifica los criterios automatizados definidos por el protocolo actual. La apreciación artística subjetiva puede revisarse adicionalmente sin invalidar la evidencia funcional.

VERDICT: PASS
