# Verificación integral — OpenCode — 2026-10-21

**Proyecto:** Villa del Chef  
**Motor observado:** Unity `6000.6.2f1`  
**Árbol:** HEAD `3da2878c`, worktree con cambios locales; **sin commit ni push**.  
**Evaluador:** OpenCode.  
**Fecha:** 21 de octubre de 2026 (America/Santiago).  
**Raíz de evidencia:** `Assets/_Projet/Documentation/QA/UAT/20261021/OpenCode_Verificacion/` (en adelante `EVID/`).

---

## 0. Dictamen ejecutivo

| Área | Resultado | Detalle |
|---|---|---|
| Compilación runtime/editor | **PASS** | 0 errores, 0 advertencias en ambos proyectos. |
| EditMode | **PASS** | **270/270** tests, 0 fallidos, 0 omitidos (run4, árbol actual). |
| PlayMode Bloque 1 — automatizado | **7/8 PASS** | Único FAIL: caso 5 (criterio del runner ≥5 estaciones, no del protocolo). |
| PlayMode Bloque 1 — visual/protocolo | **6/8 PASS** | **FAIL 1.1** (menú principal) y **FAIL 1.8** (tutorial). |
| PlayMode 20:9 (2400×1080) | **Ejecutado** | 7/8 automatizado; 6/8 visual; capturas válidas 2400×1080. |
| Tareas inmediatas 20261019 | **2 aceptadas / 1 histórica con regresión / 1 pendiente de aprobación / 1 bloqueada** | Ver §6. |
| Defecto más grave | **D1 (P1)** | Captura viva del HUD repetida sobre el comedor en capturas 16:9 (no reproducida en 20:9). |
| Defecto de protocolo más claro | **D2 (P1)** | El tutorial no es un cuadro de novela visual en la base: es una franja vacía arriba, sin avatar, texto ni flecha visible sobre el objetivo. |

**Conclusión:** el proyecto compila y la suite EditMode está verde. La suite PlayMode automatizada no certifica el producto: pasa 7/8 porque el caso 5 usa un umbral distinto al protocolo, y al mismo tiempo **fallan visualmente 1.1 y 1.8**, con un defecto P1 adicional de renderizado del HUD en el mundo (D1). El informe concurrente de Codex del mismo día contiene datos de PlayMode de las **01:42**, anteriores a los cambios de producto de las **03:34**; no debe usarse como certificación del árbol actual (ver §8).

---

## 1. Alcance, método y límites

### 1.1 Alcance ejecutado

1. Compilación `dotnet` de `Assembly-CSharp.csproj` y `Assembly-CSharp-Editor.csproj`.
2. Suite Unity **EditMode** completa (270 tests) sobre el árbol actual.
3. **PlayMode Bloque 1** del `PROTOCOLO_MAESTRO_PRUEBAS_JUEGO.md` (8 casos): 16:9 (1920×1080) y 20:9 (2400×1080), con capturas GUI reales del Game View.
4. Auditoría estática complementaria: PPU de cocina, platos preparados, referencia de la receta canónica, estaciones del año, pizarra, reloj del teléfono, anclajes, recursos del tutorial y banner de frenesí.
5. Revisión de las 5 tareas de `TAREAS_INMEDIATAS_20261019.md` y de la evidencia aceptada de clientes/trabajadores.

### 1.2 Límites

- **No se ejecutaron los 26 casos manuales/interactivos restantes** del protocolo maestro (Bloques 2 a 7). Requieren recorridos visuales, temporales o de interacción que no forman parte del runner de 8 casos. Se declaran **NO EJECUTADOS** en §7; no se certifican.
- **No se modificó producto**: no se tocaron sprites, escenas, prefabs, recetas, código de producto ni assets de arte. Solo se creó evidencia y un harness temporal de QA (retirado del árbol; copia en `EVID/PlayMode_16x9/CodexPlayModeUatBaseline.cs.txt`).
- **No se hizo commit ni push.**
- La tarea `VDC-NV-REG-001` está asignada a NVIDIA y **no se puede regularizar sin su evidencia**; se declara bloqueada (§6.1).

### 1.3 Integridad de la corrida

Durante la sesión se detectaron ediciones y ejecuciones concurrentes de otro agente:

- `RestaurantBootstrap.cs` y otros scripts de producto fueron editados hasta las **03:34:15**.
- `CodexPlayModeUat.cs` fue modificado a las **03:47:56** por otro agente para **inyectar componentes `CookingStation` en runtime** y hacer pasar el caso 5 (ver §8.1). La corrida batchmode de las **03:48:51** con ese runner reportó 8/8 PASS; **no es evidencia válida de producto**.
- El informe de Codex de las **03:51** cita el JSON `Resultados/runtime_1920x1080.json` con `executedAt 01:42:55`, anterior a los cambios de las 03:34; sus FAIL de 1.1/1.2/1.3/1.5/1.6 no describen el árbol actual (ver §8.2).

Para aislar la evidencia, OpenCode usó una **copia del runner de HEAD** (`CodexPlayModeUatBaseline`, sin inyecciones), con salida en `Library/CodexUatBaseline/20261021/`, y preservó las capturas en `C:\Users\seba5\AppData\Local\Temp\opencode\vdc_qa\` antes de copiarlas a `EVID/`. Las corridas GUI de OpenCode son:

- 16:9: **03:54:48**, `captureMode = "Play Mode automatizado por Unity Editor con Game View"`, `screenWidth=1920`, `screenHeight=1080`, `consoleErrorCount=0`.
- 20:9: **04:05:05**, mismo modo GUI, `screenWidth=2400`, `screenHeight=1080`, `consoleErrorCount=0`.

---

## 2. Compilación

| Proyecto | Resultado | Evidencia |
|---|---|---|
| `Assembly-CSharp.csproj` (runtime) | **PASS** — 0 errores, 0 advertencias | `EVID/Compilacion/runtime_build_current.log` |
| `Assembly-CSharp-Editor.csproj` (editor) | **PASS** — 0 errores, 0 advertencias | `EVID/Compilacion/editor_build_current.log` |

**Nota de transparencia:** el primer intento del proyecto editor falló con `CS2001` porque el `.csproj` generado por Unity todavía incluía el harness temporal `CodexPlayModeUatBaseline.cs`, ya retirado del árbol. Se eliminó esa entrada obsoleta del `.csproj` generado (no trackeado por Git) y se repitió la compilación: **0/0**. El log del intento obsoleto se conserva como `EVID/Compilacion/editor_build_current_stale_harness.log`; **no es un fallo de producto**.

Los logs de la primera pasada (`runtime_build.log`, `editor_build.log`) también están en `EVID/Compilacion/`; la evidencia vigente es la de los archivos `*_current.log`.

---

## 3. EditMode

| Ejecución | Resultado | XML | Validez |
|---|---|---|---|
| run1 (primera pasada) | 264/270 | `EVID/EditMode/editmode_results.xml` | **NO autoritativa**: contaminada por reimports de assets concurrentes. |
| run4 (árbol actual, fuente 03:34:15) | **270/270 PASS**, 0 failed, 0 skipped, 0 inconclusive | `EVID/EditMode/editmode_results_run4.xml` | **Autoritativa**. |

- `test-run`: `total=270`, `passed=270`, `failed=0`, `skipped=0`, `inconclusive=0`, `result=Passed`.
- La suite incluye `CookingTransactionEditModeTests` (T1–T5) y `RecipeAuditEditModeTests` (T18), que en la primera pasada aparecían fallando por la contaminación concurrente; en run4 pasan.
- No se ejecutaron generadores ni se guardaron escenas principales durante la suite.

---

## 4. PlayMode Bloque 1 — resultado automatizado

**Runner:** copia de HEAD, sin inyecciones, `EVID/PlayMode_16x9/CodexPlayModeUatBaseline.cs.txt`.  
**Modo:** GUI real (Game View), no batchmode.  
**Consola:** 0 errores en ambas resoluciones.

| Caso | Subsistema | 16:9 | 20:9 | Observaciones del runner |
|---:|---|:---:|:---:|---|
| 1 | Menú principal (cinta y márgenes) | PASS | PASS | `cintaEncontrada=True; cintaDentroPantalla=True; pergaminoDentroMarco=True` |
| 5 | Escala de estaciones de cocina (PPU 32) | **FAIL** | **FAIL** | `estacionesEvaluadas=3; PPU32=3/3; huella2x2=3/3` |
| 6 | Variedad de mesas de comedor | PASS | PASS | `mesas=4; visualesDistintos=4; ids=[table_wood, table_round_wood, table_bistro_small, table_dining_white]` |
| 7 | Físicas de puertas con NPCs y jugador | PASS | PASS | `clienteRealCreado=True; aperturaPorProximidad=True; cierrePosterior=True; trigger=True; rigidbodyCinemático=True` |
| 2 | Despeje de botón de pausa vs reloj | PASS | PASS | `relojX=-16.0; pausaX=-195.0; sinSolape=True` |
| 3 | Rediseño cozy de menú de pausa | PASS | PASS | `modal580x540Centrado=True; sprite9SliceY4Botones=True; timeScalePausa=True; reanudación=True` |
| 4 | Anclaje ScreenSpace de FrenzyUI | PASS | PASS | `canvas=ScreenSpaceCamera; tamaño=(540,64); visibleDuranteFrenesí=True` |
| 8 | Tutorial estilo novela visual + flecha guía | PASS | PASS | `diálogoNovelaVisual=True; paso1=Sembradero/¡COSECHA!; paso2=Cocina a Gas/¡A COCINAR!; paso3=Mesa de Entrega/¡DESPACHO!` |

**Resultado:** **7 PASS / 1 FAIL** en ambas resoluciones. El único FAIL automatizado es el caso 5, y su causa es un **desajuste de criterio del runner**, no una regresión de escala (ver §5.5). El PASS automatizado del caso 8 es un **falso positivo de certificación visual** (ver §5.4).

---

## 5. PlayMode Bloque 1 — revisión visual y de protocolo

Se revisaron las capturas GUI de ambas resoluciones. La tabla siguiente separa el resultado del runner del resultado del **criterio de aceptación del protocolo**.

| Caso | Automatizado | Visual/protocolo | Dictamen final | Evidencia |
|---|:---:|:---:|:---:|---|
| **1.1** Menú principal | PASS | **FAIL** | **FAIL** | `EVID/PlayMode_16x9/caso_01_main_menu.png`, `EVID/PlayMode_20x9/caso_01_main_menu.png` |
| **1.2** HUD pausa/reloj | PASS | **PASS** (D1 aparte) | **PASS** | `caso_02_hud_pausa.png` (16:9 y 20:9) |
| **1.3** Modal de pausa | PASS | **PASS** (observación menor) | **PASS** | `caso_03_modal_pausa.png` (16:9 y 20:9) |
| **1.4** Banner de frenesí | PASS | **PASS** (D4 P2) | **PASS** | `caso_04_frenesi_banner.png` (16:9 y 20:9) |
| **1.5** Escala de cocina | **FAIL** | **PASS** | **PASS producto / FAIL harness** | `caso_05_escala_cocina.png` (16:9 y 20:9) |
| **1.6** Variedad de mesas | PASS | **PASS** (D1 aparte) | **PASS** | `caso_06_variedad_mesas.png` (16:9 y 20:9) |
| **1.7** Puerta principal | PASS | **PASS** | **PASS** | `caso_07_puerta_proximidad.png` (16:9 y 20:9) |
| **1.8** Tutorial novela visual + flecha | PASS | **FAIL** | **FAIL** | `caso_08_tutorial_dialogo_flecha.png` (16:9 y 20:9), `09_tutorial_flecha_indicador_mundo.png` (16:9) |

**Resumen visual:** **6 PASS / 2 FAIL** (1.1 y 1.8), con D1 (P1) y D4 (P2) como defectos adicionales.

### 5.1 Caso 1.1 — Menú principal: **FAIL**

- **16:9:** el botón/prompt inferior “TOCA PARA COMENZAR” aparece **duplicado**: hay un texto fantasma “Toca para comenzar” detrás del botón, y el botón queda **pegado/cortado por el borde inferior**. Además, el texto del botón muestra **seams verticales** entre “TOCA”, “PARA” y “COMENZAR” (divisores del 9-slice o del layout), lo que incumple “títulos y botones no cortados ni desbordados”.
- **20:9:** el **título/logo superior “VILLA DEL CHEF” queda cortado por el borde superior** de la pantalla; el panel y el prompt inferior se ven, pero el encabezado no está completo.
- El runner solo comprueba `cintaEncontrada`, `cintaDentroPantalla` y `pergaminoDentroMarco`; no detecta el recorte del título ni la duplicación del prompt. Por eso su PASS no certifica el criterio 1.1.

### 5.2 Caso 1.2 — HUD pausa/reloj: **PASS**

- El botón `PAUSA` está a la izquierda del reloj; los anclajes observados son `pausaX=-195` y `relojX=-16`, sin solape. El reloj “12:18 PM / Día 1 · Almuerzo” es legible en 16:9 y 20:9.
- **Observación D1:** en la captura 16:9 `caso_02` el mundo del comedor está cubierto por la captura viva del HUD (ver §5.9). Eso no afecta la posición del reloj, pero sí la calidad visual de la escena; se reporta como defecto separado.
- La captura 20:9 `caso_02` está limpia (sin D1) y confirma el PASS del criterio.

### 5.3 Caso 1.3 — Modal de pausa: **PASS con observación menor**

- El modal es un panel pergamino/madera de 580×540, centrado, con 9-slice y botones equilibrados. `Time.timeScale=0` al pausar y se reanuda correctamente.
- **Observación menor:** el protocolo menciona “Reanudar, Ajustes, Guardar y Salir”; el modal actual tiene **Reanudar, Guardar y volver al menú, Pantalla completa y Guardar y salir**. No hay botón “Ajustes”. La estructura es cozy y funcional; la diferencia es de contenido, no de layout. Se marca PASS con esta salvedad.
- Capturas 16:9 y 20:9 revisadas; el modal se mantiene centrado y completo en ambas.

### 5.4 Caso 1.4 — Banner de frenesí: **PASS con observación P2**

- El banner se renderiza en un canvas **ScreenSpaceCamera** (no WorldSpace), con tamaño 540×64; no cubre el suelo ni las mesas. El protocolo pide “ScreenSpaceOverlay”; el HUD usa ScreenSpaceCamera, pero el requisito de fondo (exclusivo de UI, no del mundo) se cumple.
- **D4 (P2):** en **16:9** el banner centrado se superpone a las pestañas **PERSONAL** y **MAESTRÍA** del HUD superior (la pestaña PERSONAL queda parcialmente tapada). En **20:9** hay espacio suficiente y no hay solape. No es un FAIL del criterio 1.4 (no cubre suelo/mesas), pero es un defecto visual de layout que debe corregirse.
- El `CenterAlertSequenceRoutine` de `FrenzyUI` existe pero **no tiene llamadores** en el código revisado; el banner es el único overlay que se activa en la corrida. No se observó el “panel rojo gigante central” que reporta el informe concurrente de las 01:42; ese hallazgo corresponde a un estado/versión anterior (ver §8.2).

### 5.5 Caso 1.5 — Escala de cocina: **PASS de producto / FAIL del harness**

- **Visual (16:9 y 20:9):** las estaciones de cocina (fregadero+cocina a gas, horno, parrilla/freidora) ocupan una huella de 1–2 baldosas, no se ven gigantes y la altura de trabajo coincide con la cintura del chef. El criterio cualitativo del protocolo 1.5 se cumple.
- **Automatizado:** el runner evalúa **3 estaciones**, con `PPU32=3/3` y `huella2x2=3/3`; falla porque su condición es `estaciones >= 5`, un umbral que **no está en el protocolo**. La escena tiene 4 objetos `Station_` activos, pero el filtro de nombres del runner solo reconoce 3; el cuarto (freidora/duplicado) no coincide con el catálogo esperado.
- **Dictamen:** **PASS del criterio de producto**; **FAIL del test** por desajuste de criterio/integración. Recomendación: alinear el runner con el protocolo (no exigir ≥5) **y** registrar/nombrar la cuarta estación si se quiere que el catálogo sea completo. No inyectar componentes en runtime (ver §8.1).

### 5.6 Caso 1.6 — Variedad de mesas: **PASS**

- El runner detecta 4 mesas con 4 visuales distintos: `table_wood`, `table_round_wood`, `table_bistro_small`, `table_dining_white`. La captura 20:9 muestra el comedor limpio con las variantes; no hay repetición monótona de 4 mesas idénticas.
- La captura 16:9 `caso_06` tiene el defecto D1 (captura viva del HUD sobre el comedor), pero las 4 mesas siguen siendo distinguibles; D1 se reporta aparte y no invalida la variedad.
- **Observación:** el informe concurrente de las 01:42 reportó `mesas=0`; esa medición es anterior a los cambios de las 03:34 y no refleja el árbol actual.

### 5.7 Caso 1.7 — Puerta principal: **PASS**

- El runner confirma cliente real creado, apertura por proximidad, cierre posterior, collider trigger y Rigidbody2D cinemático.
- La captura muestra la puerta abierta, un NPC en el vano y el bocadillo con barra de paciencia; no se observó traspaso de paredes en la captura. El comportamiento cumple el criterio 1.7.
- La captura 20:9 está limpia; la 16:9 también (sin D1 en esa vista).

### 5.8 Caso 1.8 — Tutorial novela visual + flecha: **FAIL**

- **El panel no es un cuadro de novela visual en la base de la pantalla.** En 16:9 y 20:9 aparece una **franja de pergamino enorme en la parte superior central**, con solo el badge “Paso 1 de 5: Cosecha Fresca”. No se ve el avatar del mentor, no hay texto de diálogo, no hay botones de avance/omitir y el panel no está anclado abajo.
- **La flecha no se ve sobre el objetivo en la captura requerida.** En `caso_08` no hay flecha visible; en `09_tutorial_flecha_indicador_mundo.png` aparece un pequeño triángulo amarillo **cortado por el borde superior** de la pantalla, apuntando a un objetivo fuera de cámara (el Sembradero, fuera del restaurante). El protocolo exige una flecha con rebote/pulso **sobre la estación objetivo**, visible y actualizada; no se cumple.
- **Causa estática adicional (build):** `TutorialTargetIndicator` carga la flecha con `Resources.Load<Sprite>("UI/tutorial_pointer_arrow")`, pero el asset solo existe en `Art/UI/Icons/tutorial_pointer_arrow.png`. En el Editor se rescata con `AssetDatabase` (por eso el GUI puede mostrar el sprite), pero en un **build** cae al **rectángulo amarillo procedimental** de 16×24, no a la flecha dorada. Es un defecto de build además del layout.
- El runner pasa porque solo comprueba la existencia de objetos/campos (`diálogoNovelaVisual=True`, pasos con nombres), no su visibilidad, anclaje, tamaño ni la flecha en pantalla. Es un **falso positivo de certificación visual**.

### 5.9 Defecto D1 — Captura viva del HUD sobre el comedor (16:9)

- **Evidencia:** `EVID/PlayMode_16x9/caso_02_hud_pausa.png` y `EVID/PlayMode_16x9/caso_06_variedad_mesas.png`. En ambas, el piso/paredes del comedor aparecen cubiertos por una **repetición del HUD completo**: “Nivel 1”, “$200 pesos”, “Reputación”, “ABIERTO”, “PERSONAL”, “MAESTRÍA”, “PAUSA”, “12:13/12:15/12:18 PM”, “Paso 1 de 5: Cosecha Fresca”, “CONSTRUIR”, “INVENTARIO”, “MISIONES”, “TIENDA”, “TELÉFONO”, etc.
- **No es un artefacto de batchmode:** las capturas son GUI (Game View) y contienen valores **dinámicos** del HUD (hora, nivel, oro), por lo que se trata de una **captura viva de la UI** proyectada en el mundo, no de un atlas estático. Las capturas batchmode sin UI no se usaron para certificar.
- **Alcance:** se observó en 16:9 en las vistas de comedor/HUD; **no se reprodujo en 20:9** ni en las vistas cercanas de cocina/puerta/tutorial. Es intermitente o dependiente de resolución/estado de cámara.
- **Impacto:** P1 visual; el comedor es la vista principal del juego y queda ilegible. No lo detecta ningún caso automatizado.
- **Causa:** no aislada en esta pasada. No se encontró una creación explícita de `RenderTexture` en los scripts de runtime revisados; se recomienda auditar el canvas del HUD, el material/fondo del comedor y cualquier textura de UI que se asigne a un material del mundo. No se corrigió.

### 5.10 Defecto D3 — Menú principal (16:9/20:9)

- **16:9:** prompt inferior duplicado (“Toca para comenzar” fantasma detrás del botón), botón pegado/cortado por el borde inferior y seams verticales en el texto.
- **20:9:** título/logo superior “VILLA DEL CHEF” cortado por el borde superior.
- **Impacto:** P2 visual; primera impresión del juego y criterio 1.1 del protocolo.
- **Evidencia:** `caso_01_main_menu.png` en ambas resoluciones.

### 5.11 Defecto D4 — Solape del banner de frenesí (16:9)

- El banner 540×64 se superpone a las pestañas PERSONAL/MAESTRÍA en 16:9; en 20:9 no hay solape.
- **Impacto:** P2 visual; no impide la función, pero tapa controles del HUD.
- **Evidencia:** `caso_04_frenesi_banner.png` 16:9 vs 20:9.

### 5.12 Defecto D5 — Contrato de platos y flecha (estático)

- **Platos preparados:** 90/90 PNG de `Art/Food/InUse/PreparedDishes/` son 64×64, pero **todos tienen PPU 32**; AGENTS §7 exige **PPU 16**. La receta canónica `rec_completo_italiano` referencia la copia de `Art` (GUID `2cae...`, PPU 32), no la copia PPU 16 de `Resources` (GUID `3e01...`). Solo hay 2 copias PPU 16 en `Resources` (`rec_completo_italiano` y `_dish`); las otras 88 recetas no tienen copia PPU 16.
- **Flecha del tutorial:** el asset existe en `Art/UI/Icons/`, no en `Resources/UI/`; en build se usa el fallback procedimental (rectángulo amarillo), no la flecha.
- **Impacto:** P1/P2 de contrato y build; puede afectar el tamaño de los platos en el mundo y la guía visual del tutorial.
- **Evidencia:** `EVID/Compilacion/auditoria_platos.csv`, `auditoria_ppu_cocina.csv`, y `EVID/Auditoria_Estatica/resumen_auditoria_estatica.md`.

---

## 6. Tareas de `TAREAS_INMEDIATAS_20261019.md`

| Tarea | Estado en el documento | Verificación OpenCode | Dictamen |
|---|---|---|---|
| **VDC-NV-REG-001** — Regularizar entrega NVIDIA | **POR TOMAR**, asignada a NVIDIA; modo documentar, sin Unity | `ESTADO_NVIDIA.md` sigue siendo una **plantilla de instrucciones**, no una entrega con IDs/archivos/baseline/pasos/rutas. No existe `Documentation/QA/PlazaRestaurante/NVIDIA/20261019/`; la única evidencia es `NVIDIA/scene_view_baseline.png` (976×557, 18/10). | **NO EJECUTADA / BLOQUEADA**. No se puede regularizar sin la evidencia de NVIDIA; no se inventó ni se autoaprobó. |
| **VDC-BUG-CUST-001-VISUAL** — QA bocadillo sobre la cabeza | **ACEPTADA** por dirección el 19/10; “No volver a tomar” | `result.json` con `passed=true`; 3 Friends (`dafne`, `alex`, `andres_arica`), 9 frames cada uno, `detail=OK`; capturas `customer_bubble_16x9.png` 1920×1080 y `customer_bubble_20x9.png` 2400×1080 verificadas. | **PASS / ACEPTADA**. Evidencia verificada; no se re-ejecutó. |
| **VDC-WRK-QA-001** — QA del ayudante real | **ACEPTADA PLAY MODE** el 19/10; 6/6 PASS; “No volver a tomar” | `resultado_casos.json`: `passed=true`, helper `alex`, `errorCount=0`, `maxMovementStep=0.49`; 6/6 casos C0, C1, C2, C3, C7, C8 con `PASS`. | **PASS / ACEPTADA**. Evidencia verificada; no se re-ejecutó. |
| **VDC-INT-QA-001** — Auditoría e integración | **ACEPTADA** históricamente; “suite vigente 22/22 PASS”; “No volver a tomar” | Regresión actual: build runtime/editor **0/0**; EditMode **270/270**; PlayMode Bloque 1 automatizado **7/8**, visual **6/8**; D1–D5. | **ACEPTADA históricamente, regresión actual NO LIMPIA**. No se reabre la tarjeta; se reportan defectos para decisión del propietario. |
| **VDC-ART-CW02-001** — Corrección patrimonial | **ENTREGADA_PARA_REVISION** el 20/10 por Codex; pendiente aprobación visual del propietario | Existen `source_torre_bauer_v4_supersampled.png`, `source_memorial_mistral_v5_supersampled.png`, comparativas y `revision-patrimonial.md` con estado **REVISADO_PARA_INTEGRACION — pendiente de aprobación visual del propietario y sin integración en escena**. Originales preservados; no se modificó arte. | **PENDIENTE DE APROBACIÓN**. No se autoaprueba ni se integra. |

### 6.1 VDC-NV-REG-001 — detalle de bloqueo

La tarea pide publicar en `ESTADO_NVIDIA.md` los IDs terminados, archivos exactos, baseline/HEAD, pasos y rutas persistentes de logs/capturas. El archivo actual solo contiene la **plantilla** de cómo hacerlo; no hay entrega. La carpeta `NVIDIA/` contiene únicamente `scene_view_baseline.png` (18/10) y su `.meta`; no existe la subcarpeta `20261019/` que la tarea indica para la evidencia final. Por tanto:

- **No hay evidencia persistente de la regularización.**
- **OpenCode no puede declarar PASS ni “regularizado”** un trabajo de NVIDIA sin sus logs/capturas.
- **Acción requerida:** NVIDIA debe completar `ESTADO_NVIDIA.md` y copiar la evidencia final a `Documentation/QA/PlazaRestaurante/NVIDIA/20261019/`; luego dirección revisa.

---

## 7. Cobertura del protocolo maestro (34 casos)

| Bloque | Casos | Ejecutados por OpenCode | Estado |
|---|---:|---:|---|
| Bloque 1 — Crítico restaurante | 8 | 8 | 6 PASS / 2 FAIL visuales; 7/8 automatizado. |
| Bloques 2–7 — Ciudad, teléfono, cocina, personajes, construcción, libro | 26 | 0 | **NO EJECUTADOS** en esta pasada; requieren validación manual/interactiva. |

- **8/34 casos ejecutados** (Bloque 1) en 16:9 y 20:9.
- **26/34 NO EJECUTADOS**: no se certifican. El informe concurrente de Codex intenta cubrirlos con auditoría estática/observación, pero su JSON de PlayMode es de las 01:42 y varias afirmaciones no coinciden con el árbol actual (p. ej., SeasonSO sí existen, PPU de cocina 32/32, 4 mesas en la corrida GUI). Se recomienda una pasada manual dedicada antes de declarar el protocolo completo.
- La auditoría estática de §9 cubre parcialmente algunos criterios de los bloques 3–7 (PPU, SOs, reloj, recursos), pero **no sustituye** una prueba visual/interactiva.

---

## 8. Integridad de la evidencia y concurrencia

### 8.1 Runner modificado para inyectar estaciones (no válido)

- `CodexPlayModeUat.cs` fue modificado a las **03:47:56** por otro agente. El diff está en `EVID/PlayMode_16x9/Evidencia_Concurrencia_CodexPlayModeUat.diff`.
- La modificación, en `CaseKitchenScale`, **busca GameObjects por nombre** (“Fregadero”, “Refrigerador”, “Mesa de Preparación”, etc.) y, si no tienen `CookingStation`, **les añade el componente en runtime**, copiando `furnitureData`/`gridPosition` y forzando `overrideSizeX/Y=2`. Después cuenta esas estaciones fabricadas.
- La corrida batchmode de las **03:48:51** con ese runner reportó **8/8 PASS**, incluido el caso 5 con `estacionesEvaluadas=5; PPU32=5/5; huella2x2=5/5`. **No es evidencia de producto**: el producto no tiene 5 estaciones; el test las crea. Se rechaza como certificación.
- La corrida de OpenCode usa la copia de HEAD sin esa inyección; por eso su caso 5 evalúa 3 estaciones reales y falla por el umbral ≥5.

### 8.2 Informe concurrente de Codex (03:51) — datos de PlayMode obsoletos

El informe `Assets/_Projet/Documentation/QA/UAT/20261021/INFORME_EJECUCION_PROTOCOLO_MAESTRO_20261021.md` cita como evidencia `Resultados/runtime_1920x1080.json`, cuyo `executedAt` es **2026-10-21 01:42:55**, anterior a los cambios de producto de las **03:34:15**. Por eso sus resultados de PlayMode no describen el árbol actual:

| Punto del informe Codex (01:42) | Observación actual de OpenCode (03:54/04:05) |
|---|---|
| 1.1 FAIL: no encuentra cinta/`InnerParchment` | **PASS** del runner; la cinta y el pergamino existen. El FAIL visual actual es otro: prompt duplicado/cortado (16:9) y título cortado (20:9). |
| 1.2 FAIL: PAUSA invade el reloj (`relojX=1703`, `pausaX=-195`) | **PASS**: el detector mezcla coordenadas de pantalla (`1703`) con anclajes (`-195`); la captura GUI muestra PAUSA y reloj separados, `sinSolape=True`. |
| 1.3 FAIL: modal no centrado / sin 9-slice | **PASS** visual y automatizado: 580×540 centrado, 9-slice y 4 botones; `timeScale` correcto. |
| 1.5 FAIL: `PPU32=0/3`, `huella=0/3`, “88 metas PPU 16” | **PASS** del runner actual: `PPU32=3/3`, `huella2x2=3/3`; la auditoría directa de los 88 `.meta` de cocina da **PPU 32**. El dato “PPU 16” del informe es incorrecto/está invertido. |
| 1.6 FAIL: `mesas=0` | **PASS**: `mesas=4`, 4 visuales distintos en la corrida GUI actual. |
| 1.4 FAIL: “panel rojo opaco enorme en el centro” | **PASS** con observación P2: el banner actual es el overlay superior de 540×64; no hay panel central en la captura actual. El `CenterAlertSequenceRoutine` no tiene llamadores. |
| 20:9 “no certificado” por modal de administrador | **Ejecutado** por OpenCode a las **04:05**: GUI 2400×1080, 7/8 automatizado, 0 errores de consola. El modal se cierra con el botón `Ignore Warning`; el script de lanzamiento lo automatiza. |
| 3.3 reloj del teléfono usa `DateTime.Now` | El código actual usa `WorldClockManager.Instance.GetFormattedTimeString()` con fallback a `DateTime.Now`; el PASS estático es válido si el manager existe (el bootstrap lo crea). |
| 7.3 “no hay SeasonSO” | **Sí hay** 4 `SeasonSO` en `Resources/Seasons/` (`verano`, `otono`, `invierno`, `primavera`). |

**Conclusión de integridad:** el informe de Codex no debe publicarse como certificación del árbol actual sin re-ejecutar el PlayMode después de las 03:34 y sin retirar la inyección del runner. OpenCode conserva su evidencia GUI independiente en `EVID/`.

### 8.3 Evidencia de clientes y trabajadores

- **Clientes:** `Assets/_Projet/Documentation/QA/Customers/Codex/20261019/VisualBubble/result.json` — `passed=true`; 3 Friends, 9 frames cada uno; capturas 1920×1080 y 2400×1080 verificadas. **PASS/ACEPTADA**.
- **Trabajadores:** `Assets/_Projet/Documentation/QA/Workers/Codex/20261019/Runtime/resultado_casos.json` — 6/6 PASS, helper `alex`, 0 errores, paso máximo 0.49. **PASS/ACEPTADA**.

---

## 9. Auditoría estática complementaria

Detalle completo: `EVID/Auditoria_Estatica/resumen_auditoria_estatica.md`.

| Chequeo | Resultado | Evidencia |
|---|---|---|
| PPU de cocina | **PASS**: 88/88 PPU 32 | `EVID/Compilacion/auditoria_ppu_cocina.csv` |
| Platos preparados: 64×64 | **PASS**: 90/90 64×64 | `EVID/Compilacion/auditoria_platos.csv` |
| Platos preparados: PPU 16 | **FAIL**: 90/90 PPU 32; receta canónica usa Art PPU 32 | `auditoria_platos.csv` + `rec_completo_italiano.asset` |
| Estaciones del año | **PASS**: 4 SOs en `Resources/Seasons/` | auditoría directa |
| Pizarra `Blackboard_ChefSpecial` | **PASS (existencia)** | `RestaurantBootstrap.cs` |
| Reloj del teléfono | **PASS (código)**: usa `WorldClockManager` con fallback | `PhoneUIController.cs` |
| Anclajes pausa/reloj | **PASS**: `-195,-16` y `-16,-16` | `PauseMenuUI.cs`, `DayNightClockUI.cs` |
| Banner de frenesí | **PASS con observación**: banner funciona; `CenterAlertSequenceRoutine` sin llamadores | `FrenzyUI.cs` |
| Recursos del tutorial | **FAIL parcial (build)**: flecha no está en `Resources/UI`; fallback procedimental en build | `TutorialTargetIndicator.cs` |
| Parchamento interior del menú | **PASS (existencia)**; defecto visual de layout/prompt | `MainMenuVisualController.cs` |
| D1 atlas de UI en el mundo | **FAIL visual observado** en 16:9; no reproducido en 20:9 | `caso_02`, `caso_06` |

**Nota:** el informe concurrente de Codex afirma que `rec_leche_asada.png` es 32×32; la auditoría directa de los 90 PNG da **64×64 para los 90**. El dato de 32×32 no coincide con el árbol actual. El PPU 32 sí es correcto como hallazgo (aunque el informe lo describe como PPU 16 en la cocina, que es el valor invertido).

---

## 10. Recomendaciones priorizadas

1. **P1 — Aislar y corregir D1 (captura viva del HUD sobre el comedor).** Revisar el canvas del HUD, el fondo/material del comedor y cualquier textura de UI asignada a un material del mundo. Añadir una prueba visual que capture la vista de comedor y verifique que no contiene texto del HUD. Evidencia: `caso_02`/`caso_06` 16:9.
2. **P1 — Corregir el tutorial (D2).** Anclar el cuadro de novela visual a la **base** de la pantalla, mostrar avatar + texto + botones, y asegurar la flecha sobre el objetivo con rebote/pulso. Mover `tutorial_pointer_arrow.png` a `Resources/UI/` o cargarla por referencia directa para que el build no use el rectángulo amarillo. Añadir una prueba de visibilidad/posición, no solo de campos.
3. **P1/P2 — Normalizar platos a PPU 16.** Corregir los 90 import settings y apuntar `rec_completo_italiano.icon`/`finishedDishSprite` a la copia PPU 16 de `Resources`; validar el contrato en CI/importador.
4. **P2 — Corregir el menú principal (D3).** Eliminar el prompt duplicado, anclar el botón dentro del safe area y ajustar el título para 20:9.
5. **P2 — Reposicionar el banner de frenesí (D4) en 16:9.** Bajarlo o reservar espacio para las pestañas PERSONAL/MAESTRÍA; añadir comprobación de solape.
6. **Proceso — Alinear el caso 5 con el protocolo.** El protocolo pide huella 1–2 y escala visual, no ≥5 estaciones. Si se quiere catálogo completo, registrar/nombrar la cuarta estación; **no inyectar componentes en runtime**.
7. **Proceso — Re-ejecutar el PlayMode después de las 03:34 y reconciliar el informe de Codex.** El JSON de las 01:42 está obsoleto; el 8/8 batchmode de las 03:48 usa un runner con inyección y no es válido.
8. **Tarea bloqueada — NVIDIA:** completar `ESTADO_NVIDIA.md` y copiar la evidencia a `NVIDIA/20261019/` antes de que dirección pueda revisar `VDC-NV-REG-001`.
9. **Arte — CW-02:** mantener `REVISADO_PARA_INTEGRACION`; no integrar en escena hasta aprobación visual del propietario.

---

## 11. Índice de evidencia

### 11.1 Evidencia persistente (en el repositorio)

| Ruta | Contenido |
|---|---|
| `EVID/Compilacion/runtime_build_current.log` | Build runtime actual: 0 errores/0 advertencias. |
| `EVID/Compilacion/editor_build_current.log` | Build editor actual: 0 errores/0 advertencias. |
| `EVID/Compilacion/editor_build_current_stale_harness.log` | Intento previo con entrada obsoleta del harness (no es fallo de producto). |
| `EVID/Compilacion/auditoria_ppu_cocina.csv` | 88 metas de cocina, PPU 32. |
| `EVID/Compilacion/auditoria_platos.csv` | 90 platos 64×64, PPU 32. |
| `EVID/EditMode/editmode_results_run4.xml` | **270/270 PASS** (autoritativo). |
| `EVID/EditMode/editmode_results.xml` | Primera pasada 264/270 (contaminada; no autoritativa). |
| `EVID/PlayMode_16x9/runtime_results.json` | GUI 1920×1080, 7/8, 0 errores de consola. |
| `EVID/PlayMode_16x9/caso_01_main_menu.png` … `caso_08_tutorial_dialogo_flecha.png` | Capturas GUI 16:9. |
| `EVID/PlayMode_16x9/09_tutorial_flecha_indicador_mundo.png` | Flecha/objetivo en mundo (16:9). |
| `EVID/PlayMode_16x9/CodexPlayModeUatBaseline.cs.txt` | Copia del runner de HEAD usado (sin inyecciones). |
| `EVID/PlayMode_16x9/Evidencia_Concurrencia_CodexPlayModeUat.diff` | Diff del runner modificado por otro agente (inyección de estaciones). |
| `EVID/PlayMode_20x9/runtime_results.json` | GUI 2400×1080, 7/8, 0 errores de consola. |
| `EVID/PlayMode_20x9/caso_01_main_menu.png` … `caso_08_tutorial_dialogo_flecha.png` | Capturas GUI 20:9. |
| `EVID/Auditoria_Estatica/resumen_auditoria_estatica.md` | Detalle de la auditoría estática. |

### 11.2 Evidencia aceptada de otras tareas (fuera de `EVID/`)

| Ruta | Contenido |
|---|---|
| `Assets/_Projet/Documentation/QA/Customers/Codex/20261019/VisualBubble/result.json` | 3 Friends, 9 frames, PASS; capturas 16:9/20:9. |
| `Assets/_Projet/Documentation/QA/Workers/Codex/20261019/Runtime/resultado_casos.json` | 6/6 PASS, helper `alex`, 0 errores. |
| `Assets/_Projet/Documentation/Vicuna2026Complemento/Arte/QA/CW-02/20261020-Codex/revision-patrimonial.md` | Estado `REVISADO_PARA_INTEGRACION`, pendiente de aprobación. |
| `Assets/_Projet/Documentation/ESTADO_NVIDIA.md` | Plantilla de la tarea NVIDIA; **sin entrega**. |
| `Assets/_Projet/Documentation/QA/PlazaRestaurante/NVIDIA/scene_view_baseline.png` | Única evidencia NVIDIA (976×557, 18/10). |

### 11.3 Evidencia temporal de la corrida (fuera del repositorio)

`C:\Users\seba5\AppData\Local\Temp\opencode\vdc_qa\` contiene:

- `baseline_gui_1920/` y `baseline_gui_2400/` (copias de las capturas/JSON antes de moverlas a `EVID/`).
- `editmode_run4.xml`.
- `run_uat.ps1` (lanzador GUI con cierre automático del modal de privilegios).
- `CodexPlayModeUatBaseline.cs` (fuente del harness temporal).
- Logs de build/restore actuales.

Esta evidencia temporal es **suplementaria**; la evidencia persistente es la de §11.1.

---

## 12. Restricciones respetadas

- No se modificaron sprites, escenas, prefabs, recetas, código de producto ni arte.
- No se modificó `AI_SESSION_LOG.md` de otro agente; solo se añadió la entrada de cierre de OpenCode.
- No se hizo commit ni push.
- No se cerró Unity de otro agente; se verificó la ausencia de procesos/lock antes de cada corrida.
- No se autoaprobó CW-02 ni se regularizó NVIDIA.
- La evidencia visual se generó en GUI real; las capturas batchmode sin UI no se usaron para certificar.
