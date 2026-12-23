# Auditoría de textos móviles (UI/Phone) — SOLO LECTURA

**Alcance:** `Assets/_Projet/Scripts/UI` y `Assets/_Projet/Scripts/Phone` (código). Se ignora `05_Vicuna`.  
**Restricción:** no se modificó ningún archivo de juego; solo este informe.  
**Criterios (R28.4 / R27.4):** fontSize < 14 pt en móvil, división de tamaño por factor de escala de pantalla, poco contraste (texto claro sobre fondo claro), y nombres de receta/producto con ancho < 250 px / riesgo de corte.

## Verificación de falsos positivos (no cambiar)

- `Assets/_Projet/Scripts/UI/RecipeMasteryUI.cs:285-287` y `Assets/_Projet/Scripts/UI/Multiplayer/MultiplayerLobbyUI.cs:150-151` | `safe.width / scaleFactor` / `safe.height / scaleFactor` | **Falso positivo para R28.4**: la división por `scaleFactor` se usa para calcular tamaño lógico del layout (safe area), no para escalar `fontSize`. No se detectaron asignaciones de `fontSize` divididas por escala de pantalla.
- `Assets/_Projet/Scripts/UI/PhoneUIController.cs:3614,3635` | `AddLabel`/`AddFullText` clamp `UIFontHelper.ScaleFontSize(Mathf.Max(15, size), 15)` | **Falso positivo**: aunque algunos call sites pasan valores menores (ej. 13 en línea 2235), el helper fuerza mínimo 15 y escala por `VDC_TextScale`. No queda < 14 pt en runtime.
- `Assets/_Projet/Scripts/UI/PhoneUIController.cs.radioelqui.bak` | archivo `.bak` (no runtime) | Contiene `fontSize`/`resizeTextMinSize` pequeños (ej. línea 1502 `resizeTextMinSize = 11`), pero no es script activo de compilación; no tocar.

## Hallazgos

| Archivo:línea | Texto / componente | Problema | Arreglo sugerido |
|---|---|---|---|
| `Assets/_Projet/Scripts/UI/MicrowaveUI.cs:407` | `Title` de tarjeta de acción (`titleT`, nombre de platillo/ingrediente) | FontSize fijo **15** sin `UIFontHelper.ScaleFontSize`/registro de escala; no responde a `VDC_TextScale` (Texto Grande). Cumple mínimo, pero inconsistente con R28.4. | Usar `UIFontHelper.ScaleFontSize(15, 14)` y registrar con `RegisterScaledText` o pasar por helper de estilo; considerar `resizeTextForBestFit` con min 14/max escalado para nombres largos. |
| `Assets/_Projet/Scripts/UI/MicrowaveUI.cs:418` | `Detail` de tarjeta (`detailT`, estado/cantidad) | FontSize fijo **11** (< 14) en móvil; texto secundario ilegible. | Subir a mínimo 14 (`ScaleFontSize(14,14)`), ajustar altura de línea/tarjeta y permitir wrap. |
| `Assets/_Projet/Scripts/UI/MicrowaveUI.cs:422` | `Detail` RectTransform `sizeDelta = (250,24)` | Altura 24 px con font 11 y ancho fijo 250 dentro de columna útil ~245 px (`card 500 - left 75 - right 180 = 245`) puede cortar texto. | Dar altura mínima 32-36, ancho por layout/anchors (`stretch`) y `VerticalWrapMode.Overflow`/`Truncate` controlado con más líneas. |
| `Assets/_Projet/Scripts/UI/MicrowaveUI.cs:451` | Botón de acción (`btnT`, "Calentar/Descongelar...") | FontSize fijo **12** (< 14). | Mínimo 14 pt; si no cabe, reducir texto o ampliar botón (ya tiene 165x42). |
| `Assets/_Projet/Scripts/UI/MicrowaveUI.cs:471` | Mensaje vacío (`CreateEmptyMessage`) | FontSize fijo **13** (< 14). | Subir a 14-15 y usar `ScaleFontSize`. |
| `Assets/_Projet/Scripts/UI/MicrowaveUI.cs:518` | Título modal `"♨️ Microondas Digital Profesional"` | FontSize fijo **18** sin escala/registro VDC. No está bajo 14, pero no respeta preferencia de texto grande. | Aplicar `ScaleFontSize(18,14)` + `RegisterScaledText` o `ApplyCozyStyle`. |
| `Assets/_Projet/Scripts/UI/MicrowaveUI.cs:535` | Subtítulo modal | FontSize fijo **11** (< 14). | Subir a mínimo 14 pt; aumentar alto del bloque (actual 32 px) para 2 líneas. |
| `Assets/_Projet/Scripts/UI/MicrowaveUI.cs:563` | Botón cerrar `"✕"` | FontSize fijo **18** sin escala/registro. | Usar helper/registro de escala (no crítico de legibilidad). |
| `Assets/_Projet/Scripts/UI/MicrowaveUI.cs:648` | Tabs (`"♨️ Recalentar"`, `"⚡ Descongelar"`, `"❄️ Guardar Sobrantes"`) | FontSize fijo **12** (< 14) en tabs táctiles. | Mínimo 14 pt; reducir texto visible si hace falta ("Recalentar"/"Descongelar"/"Guardar") o usar BestFit min 14. |
| `Assets/_Projet/Scripts/UI/PreservationUI.cs:381` | `Title` de tarjeta (ingrediente/plato) | FontSize fijo **15** sin escala/registro VDC. | Igual que Microwave: `ScaleFontSize` + registro; BestFit para nombres largos. |
| `Assets/_Projet/Scripts/UI/PreservationUI.cs:392` | `Detail` de tarjeta | FontSize fijo **11** (< 14). | Subir a 14 pt mínimo. |
| `Assets/_Projet/Scripts/UI/PreservationUI.cs:396` | `Detail` RectTransform `sizeDelta = (250,22)` | Alto 22 px con font 11 corta texto; ancho fijo 250 dentro de columna útil ~245 px (`500 - 75 - 170 = 255` pero offset derecho -170 deja ~255, título/detail fijados a 250). Riesgo de truncamiento. | Aumentar alto a 32-36 y usar layout/anchors; habilitar wrap. |
| `Assets/_Projet/Scripts/UI/PreservationUI.cs:419` | Botón de acción (`btnTxt`) | FontSize fijo **12** (< 14). | Mínimo 14 pt. |
| `Assets/_Projet/Scripts/UI/PreservationUI.cs:437` | Mensaje vacío | FontSize fijo **14** pero sin escala/registro. | Mantener >=14 y registrar con `ScaleFontSize`/`RegisterScaledText` para VDC_TextScale. |
| `Assets/_Projet/Scripts/UI/PreservationUI.cs:471` | Título modal `"Sistema de Conservación & Higiene"` | FontSize fijo **20** sin escala/registro. | Aplicar helper de escala/registro. |
| `Assets/_Projet/Scripts/UI/PreservationUI.cs:487` | Subtítulo modal | FontSize fijo **12** (< 14). | Subir a 14 pt y aumentar altura disponible (bloque actual 32 px). |
| `Assets/_Projet/Scripts/UI/PreservationUI.cs:552` | Botón `"Cerrar Estación"` | FontSize fijo **14** sin escala/registro. | Registrar/escalar para consistencia con Texto Grande. |
| `Assets/_Projet/Scripts/UI/PreservationUI.cs:578` | Tabs (`Lavado/Congelador/Compost`) | FontSize fijo **11** (< 14), labels largos en botones de 160x32. | Mínimo 14 pt; abreviar labels o usar 2 líneas/BestFit con min 14. |
| `Assets/_Projet/Scripts/UI/PhoneMessageUI.cs:656` | Preview de mensaje: `"Día " + msg.dayGenerated` | FontSize fijo **12** (< 14), sin escala. | Subir a 14 pt; ajustar spacing del row. |
| `Assets/_Projet/Scripts/UI/PhoneMessageUI.cs:662` | Preview del contenido del mensaje (`previewText`) | FontSize fijo **13** (< 14), sin escala. | Subir a 14 pt (mínimo móvil) y validar altura de fila (actual 72 px). |
| `Assets/_Projet/Scripts/UI/PhoneMessageUI.cs:825-858` | Helpers `AddLabel`/`AddFullText` | Asignan `fontSize` directo sin clamp/`ScaleFontSize`/registro. Permite que futuros call sites caigan bajo 14 y no responde a Texto Grande. | Reusar patrón de `PhoneUIController.AddLabel/AddFullText` (clamp mínimo + `UIFontHelper.ScaleFontSize` + opcional registro) o validar `Mathf.Max(14, fontSize)`. |
| `Assets/_Projet/Scripts/UI/PhoneUIController.cs:1751` | Etiqueta de app en dock/teléfono (`label.fontSize = 14`) | Tamaño exacto 14 pero fijo (sin `ScaleFontSize` ni registro), no responde a `VDC_TextScale`. | Usar `UIFontHelper.ScaleFontSize(14,14)` y registrar si debe seguir Texto Grande. |
| `Assets/_Projet/Scripts/UI/PhoneUIController.cs:2235` + `2233` | Texto botón `"+ Seleccionar"` / `"✓ Seleccionado"` sobre tarjeta | El tamaño pasado es 13 pero el helper lo eleva a 15 (ok). **Riesgo de contraste**: cuando no está seleccionado usa fondo `GoldenTitle` (`0.48,0.28,0.09`, marrón/dorado oscuro) con texto blanco; contraste aceptable en general, pero el estado seleccionado/no seleccionado cambia fuerte y depende de color sólido sin borde. Revisar en dispositivo. | Mantener texto claro >=14 (ya ocurre por clamp) y validar contraste real en móvil; considerar borde/sombra más marcada o aclarar fondo no seleccionado si se ve apagado. |
| `Assets/_Projet/Scripts/UI/OrderBoardInitializer.cs:429-431` | Columna central de receta (`CenterColumn`, nombre de receta en comanda) | Ancho **< 250 px** (`minWidth=160`, `preferredWidth=190`, `flexibleWidth=1` en tarjeta total 480). `recipeText` usa wrap+truncate sin BestFit (líneas 452-463). Nombres largos de receta pueden cortarse (riesgo R27.4). | Subir ancho mínimo/preferido a >=250 px (o redistribuir columnas) y/o habilitar BestFit con `resizeTextMinSize>=14`; permitir 2-3 líneas con altura mayor. |
| `Assets/_Projet/Scripts/UI/OrderBoardInitializer.cs:340,412,454,513,541,575` | Textos de tarjeta de comanda (`count`, cliente, receta, estado, prioridad, botón) | FontSize 14 fijo y además se setea antes de `ApplyCozyStyle`; no hay división por escala (ApplyCozyStyle escala), pero hay asignación redundante. Riesgo bajo de legibilidad, principalmente mantenimiento. | Dejar una sola fuente de verdad: pasar tamaño a `ApplyCozyStyle`/`ScaleFontSize` y evitar doble set manual. |
| `Assets/_Projet/Scripts/UI/MicrowaveUI.cs:386-413,422` / `Assets/_Projet/Scripts/UI/PreservationUI.cs:360-386,396` | Nombre de item en tarjetas de conservación/microondas | Título con `sizeDelta` fijo 250x24 y sin BestFit; nombres largos pueden truncarse visualmente en móvil. | Usar layout flexible (stretch) + `BestFit` min 14/max 15 o 2 líneas; reservar ancho >=250 px efectivo para nombre. |

## Resumen

- **Bajo 14 pt (real):** `MicrowaveUI` (11/12/13 en detalle, botones, tabs, subtítulo, vacío) y `PreservationUI` (11/12 en detalle, botones, tabs, subtítulo) y `PhoneMessageUI` (12/13 en preview de día/contenido).
- **División por factor de escala de pantalla:** no se encontraron casos reales en `fontSize`; los `/ scaleFactor` hallados son cálculo de layout (falso positivo R28.4).
- **Contraste/truncamiento:** riesgo principal de truncamiento en nombres de receta de comanda (`OrderBoardInitializer`, columna 160-190 px < 250 px). Contraste general mayormente ok (tema oscuro cálido); revisar en dispositivo el botón blanco sobre dorado/marrón del selector de tienda.
- **No se realizaron cambios de código.** 
