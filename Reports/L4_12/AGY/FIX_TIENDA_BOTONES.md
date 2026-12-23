# FIX_TIENDA_BOTONES

## Alcance
- Archivo tocado (único): `Assets/_Projet/Scripts/UI/PhoneUIController.cs`
- No se tocaron escenas, `.meta`, arte, `.asset`, ni otros `.cs`.
- No se ejecutó Unity. No se usó git.

## Causa confirmada
- `CreateButton` y `CreateSmallPillButton` mezclaban el color del botón con `ScreenCreamColor` al `0.76f`, dejando el fondo casi igual al crema de la pantalla.

## Cambios aplicados (antes -> después)

### 1) Fondo de botón distinguible + borde + sombra (aplica a todos los botones del teléfono)
- `Assets/_Projet/Scripts/UI/PhoneUIController.cs:3418-3428` (antes 3405-3416 contexto / método antes en 3418-3435)
  - **Antes:** `Color readableBg = Color.Lerp(color, ScreenCreamColor, 0.76f);` + sin borde/sombra; texto oscuro fijo.
  - **Después:** `Color readableBg = Color.Lerp(color, ScreenCreamColor, 0.40f);` (distinto del crema), se aplica marco con `ApplyButtonFrame(...)`, y color de texto automático por contraste (`GetButtonTextColor`).
- `Assets/_Projet/Scripts/UI/PhoneUIController.cs:3463-3484` (antes 3437-3457)
  - **Antes:** `CreateButton` creaba botón con fondo lerp `0.76f`, sin `Outline/Shadow`.
  - **Después:** `CreateButton` usa lerp `0.40f`, llama `ApplyButtonFrame(btnCard.gameObject, true)`, texto con contraste y `raycastTarget = false` conservado.
- `Assets/_Projet/Scripts/UI/PhoneUIController.cs:3484-3509` (antes 3437-3457)
  - **Antes:** `private void CreateSmallPillButton(Transform parent, string label, UnityAction action, Color color, float height = 38f)` con lerp `0.76f`, sin borde/sombra, texto oscuro fijo.
  - **Después:** firma compatible `(..., float height = 38f, bool selected = true)`. Seleccionado/acción = relleno fuerte `Lerp(color, ScreenCreamColor, 0.38f)`; no seleccionado = tono suave `Lerp(color, ScreenCreamColor, 0.58f)` + borde. Aplica `ApplyButtonFrame`, texto por contraste, `raycastTarget = false` conservado.

### 2) Helpers de marco y contraste
- `Assets/_Projet/Scripts/UI/PhoneUIController.cs:3430-3461` (nuevo)
  - `ApplyButtonFrame(GameObject target, bool strong)`: agrega `Outline` (UI) marrón/oscuro suave `1.5px` (`effectDistance = (1.5,-1.5)`, alpha 0.55 fuerte / 0.35 suave) y `Shadow` inferior leve (`(0,-2)`, alpha 0.28/0.18). Evita confundir `Outline` con `Shadow` (Outline hereda de Shadow).
  - `GetButtonTextColor(Color bg)`: luminancia; usa blanco sobre fondos oscuros, `DarkText` sobre fondos claros (contraste legible).

### 3) Estado visual seleccionado (sin corchetes / sin checkmarks de selección)
- `Assets/_Projet/Scripts/UI/PhoneUIController.cs:1554-1575` (`CreateDishCategoryPill`, antes 1548-1560)
  - **Antes:** activo `EmeraldGreen` / inactivo `ScreenCreamColor`; texto `"[ " + caption + " ]"` cuando activo; sin borde/sombra.
  - **Después:** activo relleno fuerte `Lerp(EmeraldGreen, ScreenCreamColor, 0.28f)`, inactivo suave `Lerp(SageLight, ScreenCreamColor, 0.58f)`, sin corchetes, con `ApplyButtonFrame` y texto con contraste + `raycastTarget=false`.
- `Assets/_Projet/Scripts/UI/PhoneUIController.cs:1922-1947` (`CreateCategoryPill` tienda, antes 1909-1928)
  - **Antes:** activo/inactivo casi crema + corchetes `[ ... ]` para activo.
  - **Después:** mismo esquema fuerte/suave con borde; sin corchetes; texto contraste + `raycastTarget=false`.
- `Assets/_Projet/Scripts/UI/PhoneUIController.cs:1852-1896` (cantidad y entrega en tienda, antes 1839-1883)
  - **Antes:** `1/5/10 un.` usaban `EmeraldGreen : MutedText` (pero el lerp 0.76 los apagaba); Directo/Paquete usaban prefijo `✓` y colores apagados.
  - **Después:** `1/5/10 un.` pasan `selected: quantity == N` con color base `EmeraldGreen` (seleccionado fuerte / no seleccionado suave). Directo/Paquete sin `✓`, con `selected: isDirect / !isDirect`; textos de precio/info conservados (`Directo (+25%)`, `Paquete Buzón (+5🪙)`).
- `Assets/_Projet/Scripts/UI/PhoneUIController.cs:2769-2795` (`CreateContactSelectorPill`) y `2890-2912` (`CreateSocialTabPill`) y `3299-3328` (`AddWardrobeButton` perfil)
  - **Antes:** activos/inactivos con crema/plano, sin marco; wardrobe usaba `✓`.
  - **Después:** estado seleccionado fuerte / no seleccionado suave con borde; sin `✓`; texto con contraste + `raycastTarget=false`.

### 4) Otros botones manuales del teléfono (consistencia visual)
- `Assets/_Projet/Scripts/UI/PhoneUIController.cs:1091-1110` (`CreateNavButton` back/close): antes fondo crema `0.94/0.90/0.85` sin borde; después fondo distinguible + `ApplyButtonFrame` + contraste.
- `Assets/_Projet/Scripts/UI/PhoneUIController.cs:1333-1351` (CTA Misiones/Cobrar widget): antes verde/ámbar plano sin borde; después lerp 0.30 + marco + contraste.
- `Assets/_Projet/Scripts/UI/PhoneUIController.cs:2566-2587` (`MakeCircleControl` Radio Elqui): agrega marco/borde-sombra y `raycastTarget=false` al texto.
- `Assets/_Projet/Scripts/UI/PhoneUIController.cs:2717-2749` (botón Enviar chat): antes color plano sin marco; después lerp 0.35 + marco + contraste.

## Cumplimiento de restricciones
- Sin cambios de tamaños de layout, textos de precios ni lógica de compra.
- R27/4.6.1: textos de botones con `raycastTarget = false`; no se tocó el botón X del teléfono ni su jerarquía (solo se estilizó `CreateNavButton` manteniendo su acción/posicionamiento). El toast ya usaba `SetAsLastSibling()` (sin cambios).
- No se cambió `SaveData` / gameplay / tiempos / economía.
- No se ejecutó Unity.

## Verificación estática realizada
- Relectura de cada bloque editado con `Read` tras los cambios.
- Grep de símbolos usados: `ApplyButtonFrame`, `GetButtonTextColor`, `CreateSmallPillButton` (firma compatible con llamadas existentes), `CreateButton` (sin cambio de firma), `Outline/Shadow` (UnityEngine.UI, ya presente en el proyecto).
- No hay llamadas a `CreateSmallPillButton` fuera de `PhoneUIController.cs` (grep); `CreateButton` se usa en otros parciales del mismo `PhoneUIController` con la misma firma.

## Nota de compilación
- No pude ejecutar compilación Unity/Batch en este entorno (no solicitado y no ejecuté Unity). Cambios son locales, C# estándar Unity UI (`UnityEngine.UI.Outline/Shadow`) y compatibles con firmas existentes.
