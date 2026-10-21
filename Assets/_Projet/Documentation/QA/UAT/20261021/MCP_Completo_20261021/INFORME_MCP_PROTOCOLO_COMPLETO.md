# Informe MCP — Protocolo Maestro completo

- Fecha: 21-10-2026
- Motor: Unity 6000.6.2f1
- Ejecutor: `villa-chef-audit` MCP
- Escenas: `01_MainMenu` y `02_Restaurant`
- Resoluciones: 1920×1080 (16:9) y 2400×1080 (20:9)
- Capturas verificadas: **68/68**
- Fuente de captura: **`UnityEngine.ScreenCapture` exclusivamente**
- Dictamen: **REQUIERE CORRECCIONES; no apto para certificar Release 1.0**

## Resumen

| Perfil | PASS | OBSERVACIÓN | FAIL | Total |
|---|---:|---:|---:|---:|
| 1920×1080 | 8 | 1 | 25 | 34 |
| 2400×1080 | 6 | 0 | 28 | 34 |

La captura MCP quedó validada: cada PNG corresponde al Game View, con Play Mode activo, escena y dimensiones comprobadas antes de devolver la imagen. La compatibilidad 20:9 presenta una regresión crítica: desde `02_Restaurant` la cámara muestra texturas/letras gigantes y deja el mundo prácticamente inutilizable. El menú principal sí se adapta correctamente.

## Resultado caso por caso

| Caso | 16:9 | 20:9 | Resultado observado / fallo reproducible |
|---:|:---:|:---:|---|
| 1 | PASS | PASS | Menú centrado, ribbon con margen y botones completos. |
| 2 | PASS | PASS | Pausa a la izquierda del reloj, sin solapamiento; HUD legible. |
| 3 | PASS | PASS | Modal centrado, pausa real y controles visibles. |
| 4 | FAIL | FAIL | `trigger_frenzy` se ejecuta, pero el banner no aparece en la captura. |
| 5 | PASS | FAIL | Escala coherente en 16:9; en 20:9 el mundo queda ampliado de forma extrema. |
| 6 | PASS | FAIL | Hay variedad visible en 16:9; 20:9 no permite inspeccionar el salón. |
| 7 | FAIL | FAIL | En 16:9 la puerta permanece cerrada con NPCs próximos; un `spawn_customer` también devolvió fallo. 20:9 no es evaluable por la cámara. |
| 8 | FAIL | FAIL | Panel del tutorial casi sin contraste, texto prácticamente invisible y sin flecha bouncing verificable. |
| 9 | FAIL | FAIL | Vista general con grandes zonas planas/vacías; 20:9 queda dominado por una textura gigante. |
| 10 | FAIL | FAIL | No se verifican los 17 hitos en una vista coherente; 20:9 inutilizable. |
| 11 | OBSERVACIÓN | FAIL | En 16:9 se aprecia cambio de tinte nocturno, pero una sola captura no certifica suavidad temporal; 20:9 falla visualmente. |
| 12 | FAIL | FAIL | No se aprecia halo/atenuación Light2D cálida alrededor del farol nocturno. |
| 13 | FAIL | FAIL | No hay 10 peatones simultáneos ni evidencia de cuatro conductas. |
| 14 | FAIL | FAIL | El árbol conserva una copa de masas redondeadas y no demuestra el estándar botánico patrimonial exigido; 20:9 además rompe el encuadre. |
| 15 | PASS | PASS | Teléfono nítido, contenido completo y dentro de Safe Area. |
| 16 | PASS | PASS | El MCP desplazó el `ScrollRect`; `cameraOrthographicSize` permaneció idéntico antes/después. |
| 17 | FAIL | FAIL | Tras fijar 18:45, teléfono y HUD avanzan a minutos diferentes durante la captura; no se certifica igualdad exacta. |
| 18 | FAIL | FAIL | Solo se abrió el mercado; no se ejecutó ni verificó compra atómica, descuento de oro e ingreso al inventario. |
| 19 | FAIL | FAIL | El control superior aparece como círculo vacío; la `X` no es claramente visible. |
| 20 | FAIL | FAIL | Textos, flechas, receta y botones se superponen; en 20:9 el problema se agrava. |
| 21 | FAIL | FAIL | No se distingue de forma clara una segregación activa/bloqueada con escala de grises, candado y tooltip. |
| 22 | FAIL | FAIL | Automatización: `Station_Horno Industrial` no existe como objeto activo durante runtime; no hay evidencia válida de opacidad. |
| 23 | FAIL | FAIL | Automatización: el selector parcial `Delivery` enfocó el camión exterior, no la barra/plato. No valida calidad culinaria. |
| 24 | PASS | PASS | El protagonista enfocado no muestra halo blanco evidente en ambos perfiles. |
| 25 | FAIL | FAIL | No se observa una sombra elíptica de contacto claramente diferenciada bajo los pies. |
| 26 | FAIL | FAIL | Captura estática sin recorrido cardinal; no certifica pivote ni altura durante animación. |
| 27 | FAIL | FAIL | Solo se observa aproximación/espera; no se completó pedido, consumo, propina y salida. |
| 28 | FAIL | FAIL | El panel informa “Sin Ayudante Asignado”; no se activó un Friend canónico para probar el flujo. |
| 29 | FAIL | FAIL | Se ve el ghost, pero no se coloca un objeto final para comparar ratio 1:1. |
| 30 | FAIL | FAIL | Solo se ejecutó una rotación de 90°; faltan las cuatro orientaciones y comprobar `Quaternion.identity`. |
| 31 | FAIL | FAIL | La mesa enfocada no presenta cuatro sillas cardinales; no se certifica auto-facing completo. |
| 32 | FAIL | FAIL | `StoryCampaignUI` no existe en la escena activa; el Libro/Álbum no pudo abrirse. |
| 33 | FAIL | FAIL | La pizarra enfocada está vacía; no muestra Especial del Día ni bonificación. |
| 34 | FAIL | FAIL | `StoryCampaignUI` no existe y no aparece ninguna interfaz de calendario/estación activa. |

## Fallos prioritarios para corrección

1. **P0 — Cámara 20:9 rota**: reproducir en 2400×1080 entrando directamente a `02_Restaurant`. El fondo/mundo se amplía hasta mostrar fragmentos gigantes de letras y formas. Revisar `CameraController2D`, cálculo de aspecto y cualquier sprite de fondo ligado a resolución.
2. **P0 — Recetario ilegible**: `CookStationUI` superpone receta, tutorial, ingredientes, flechas, controles laterales y HUD. Definir layout responsive separado para 16:9/20:9 y jerarquía modal que bloquee HUD incompatible.
3. **P1 — Tutorial sin contraste**: texto crema/blanco sobre pergamino casi blanco; la flecha de objetivo no aparece en la evidencia del paso inicial.
4. **P1 — Frenesí invisible**: `FrenzyManager.TriggerFrenzy(30)` responde correctamente, pero `FrenzyUI` no renderiza banner visible.
5. **P1 — Story/Calendar ausentes**: no hay `StoryCampaignUI` activo/cargable en `02_Restaurant`; casos 7.1 y 7.3 no pueden iniciarse.
6. **P1 — Pizarra vacía**: `Blackboard_ChefSpecial` existe, pero no presenta texto ni plato especial.
7. **P1 — Flujo de cliente incompleto**: no se logró certificar spawn exterior → puerta → mesa → pedido → consumo → pago → salida.
8. **P2 — Evidencia de horno/comida**: el runner debe enfocar por componente (`CookingStation`/`DeliveryCounter`) en vez de nombre parcial para evitar falsos encuadres.
9. **P2 — Construcción incompleta**: añadir acciones MCP para colocar/cancelar de forma aislada, recorrer las cuatro rotaciones y crear mesa con cuatro sillas de prueba sin persistir el save.

## Evidencia y verificaciones técnicas

- `manifest.json`: respuesta completa de cada acción y metadatos de cada captura.
- `Capturas_1920x1080/`: 34 PNG del perfil PC.
- `Capturas_2400x1080/`: 34 PNG del perfil móvil panorámico.
- `contact_*.jpg`: ocho hojas de contacto para revisión rápida.
- MCP self-test: 6 herramientas, 27 acciones y validación PNG — PASS.
- Bridge compile check: 0 advertencias, 0 errores — PASS.
- Build completo `Assembly-CSharp-Editor.csproj`: 0 errores, 2 advertencias de análisis en `Protocol26Uat.cs` — PASS con advertencias.
- Último resultado EditMode disponible (03:08 del 21-10-2026): 270/270 PASS. Este XML es previo a la presente corrida visual y se cita como evidencia histórica, no como reejecución fresca.

VERDICT: FAIL
