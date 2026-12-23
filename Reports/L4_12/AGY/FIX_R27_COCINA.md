# FIX_R27_COCINA — CookStationUI MobileSkin null-sprite (R27)

**Proyecto:** Villa del Chef  
**Tarea:** FIX_R27_COCINA (L4_12/AGY)  
**Fecha:** 2026-12-23  
**Alcance:** Solo `Assets/_Projet/Scripts/UI/CookStationUI.cs` + prueba EditMode + este informe. Sin cambios de escenas, SaveData, arte, fórmulas, ni firmas públicas.

## Hallazgo verificado (alto, confirmado)

- **Archivo:** `Assets/_Projet/Scripts/UI/CookStationUI.cs`
- **Ubicación:** `MobileSkin` (líneas ~1028-1032)
- **Problema real:** `MobileSkin` asignaba `image.sprite = sprite` y configuraba `type/raycastTarget/pixelsPerUnitMultiplier`, pero **no deshabilitaba `Image` cuando `sprite == null`**. En uGUI, un `Image` habilitado sin sprite renderiza un rectángulo blanco (placeholder), violando R27.
- **Evidencia local:** el helper hermano `MobileImage` (líneas ~1033-1037) ya usaba `image.enabled = sprite != null;`, confirmando el patrón esperado.
- **Riesgo de exposición:** los llamadores pasan sprites desde `Resources.Load<Sprite>(...)` (`ui_wood_panel_9slice`, `ui_button_danger_9slice`, `ui_button_secondary_9slice`, `ui_button_success_9slice`, `ui_phone_card_9slice`, `PrimaryButtonSprite()`), que pueden ser `null` si falta el asset. `MobileButton` delega en `MobileSkin`, por lo que todos sus usos quedaban cubiertos por el mismo riesgo.

## Corrección aplicada (mínima)

En `MobileSkin` se añadió:

```csharp
image.enabled = sprite != null;
```

Esto oculta el `Image` cuando no hay sprite (sin cuadro blanco) y lo habilita cuando sí hay sprite válido. No se cambiaron firmas, parámetros, llamadas, ni lógica de gameplay/tiempos/precios.

## Revisión de riesgos bajos / otros casos en CookStationUI

Se revisaron todas las asignaciones `*.sprite =` en `CookStationUI.cs` (grep):

| Línea | Contexto | Resultado |
|---|---|---|
| 235 | CloseBtn header: fallback entre dos `Resources.Load` y conserva sprite previo si ambos null; además fuerza `closeImg.color` rojo y hay texto "✕" hijo. | **No cambiado** (no es cuadro blanco: sería un fondo rojo con texto; además el fallback es intencional). No cumple "cuadro blanco real". |
| 310 | `stationImage` estación | Ya protegido (`enabled = appliance!=null`). |
| 338 | `stationImage` appliance | Ya protegido (`enabled = stationImage.sprite!=null`). |
| 575 | `portrait` | Ya protegido (`enabled = portrait.sprite!=null`). |
| 744 | `dishImage` | Ya protegido (`enabled = dishImage.sprite!=null`). |
| 1030 | `MobileSkin` | **Corregido** (hallazgo alto). |
| 1035 | `MobileImage` | Ya protegido (`enabled = sprite!=null`). |

También se revisó el informe `Reports/L4_12/AGY/AUDIT_R27_PLACEHOLDERS.md`: solo reporta 1 alto (`CookStationUI.cs:1030`) y lista el resto de archivos auditados como descartados/protegidos. No se tocaron esos archivos (fuera de alcance y ya descartados por el audit; no se observaron falsos negativos dentro del alcance de esta tarea).

## Prueba EditMode agregada

- **Archivo:** `Assets/_Projet/Scripts/Core/Editor/R27CookStationMobileSkinEditModeTests.cs`
- **Categoría:** `R27`
- **Qué valida:**
  - `MobileSkin_NullSprite_DisablesImage_NoWhitePlaceholder`: con sprite `null`, `Image.enabled == false` y no hay sprite asignado (evita cuadro blanco). También verifica que respeta `hit=true`.
  - `MobileSkin_WithSprite_EnablesImage`: con sprite válido, `Image.enabled == true`, sprite asignado y respeta `hit=false`.

La prueba usa reflexión sobre el método privado estático para no cambiar la API pública. No ejecuté Unity/runner de tests (restricción de la tarea).

## Verificación realizada

- Lectura/verificación manual del código real antes del cambio (confirmado el hallazgo).
- Grep de asignaciones `.sprite =` en `CookStationUI.cs` para revisar riesgos bajos/reales.
- No se ejecutó Unity ni compilación por pedido explícito del usuario.

## Pendientes / notas

- Compilar/ejecutar EditMode tests en Unity (`R27CookStationMobileSkinEditModeTests`) para confirmar en el runner. (No ejecutado por restricción.)
- El audit R27 original cubrió otros archivos y los marcó como descartados; no se re-auditaron fuera de `CookStationUI.cs` en esta tarea.
