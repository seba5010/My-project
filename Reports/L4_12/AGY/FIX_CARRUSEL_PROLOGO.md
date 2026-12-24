# FIX_CARRUSEL_PROLOGO

## Alcance
- Tarea: mejorar el carrusel de selección de protagonista en `PrologueController` (41 personajes).
- Restricciones respetadas: no se ejecutó Unity; no se usaron comandos git; no se tocaron arte, escenas, `QuestSO`, `SaveData` ni fórmulas de precios/tiempos; no se cambiaron firmas existentes; cambios mínimos y aditivos.
- Archivos modificados/creados en esta tarea:
  - `Assets/_Projet/Scripts/UI/PrologueController.cs`
  - `Assets/_Projet/Scripts/Core/Editor/PrologueCarruselEditModeTests.cs`
  - `Reports/L4_12/AGY/FIX_CARRUSEL_PROLOGO.md`

## Verificación en código (flujo actual)

- Carga/listado de personajes (`LoadAvailableCharacters`): carga `Resources/Characters`, filtra `selectableAsPlayer` y preview/animator `Normal` completos; mantiene el orden recibido de `Resources.LoadAll` y no cambia el guardado. Si la lista queda vacía, crea fallback temporal `alex` (no cambia arte ni save).
- Índice/navegación:
  - `OnPrevCharacter()` y `OnNextCharacter()` solo actúan si `availableCharacters.Count > 0`, reproducen SFX de botón y actualizan el índice.
  - Antes del fix el wrap ya era lineal con módulo (`-1 + count` para prev, `+1` para next). Se mantuvo la semántica y se extrajo a helper puro para hacerlo explícito y testeable.
- Visualización (`UpdateCharacterDisplay()`): si la lista está vacía no indexa (evita fallo) y actualiza indicador a `0 / 0`; si hay elementos, normaliza el índice con wrap, muestra nombre, lore y preview `Normal` sin fallback cross-outfit.
- UI: los botones prev/next son clicks (`onClick`), no hay lógica de mantener pulsado ni de deslizar en `PrologueController`. No se agregó hold/swipe.
- Guardado/arte: no se modificó ningún campo de save, IDs, orden de carga, sprites ni recursos.

## Cambio aplicado (mínimo y seguro)

1. **Indicador de posición legible en móvil (R28, >=16 pt)**
   - Se agregó `public Text characterPositionText` en el bloque de selección de personaje.
   - `UpdateCharacterDisplay()` actualiza el indicador con formato `"{actual} / {total}"` (1-based), por ejemplo `7 / 41`.
   - `EnsureCharacterPositionText()` crea el texto si falta y lo coloca junto al nombre (`characterNameText`): mismo padre, justo debajo del nombre, como hermano siguiente en jerarquía. Si no existe nombre pero existe `characterSelectPanel`, usa el panel como fallback de padre.
   - Estilo móvil: `UIFontHelper.ApplyCozyStyle(..., 18, Color.white, true)` y enforcement de mínimo 16 pt (`EnforceCharacterPositionTextStyle`), `raycastTarget = false`.

2. **Wrap robusto y testeable en ambos sentidos + lista vacía**
   - Se agregaron helpers públicos estáticos (aditivos, sin cambiar firmas existentes):
     - `WrapCharacterIndex(int index, int count)` → wrap seguro para prev/next (incluye negativos y fuera de rango); devuelve `0` si `count <= 0`.
     - `FormatCharacterPosition(int indexZeroBased, int count)` → formato `N / Total`; para lista vacía devuelve `0 / 0`.
   - `OnPrevCharacter/OnNextCharacter` usan `WrapCharacterIndex`.
   - `UpdateCharacterDisplay()` normaliza `currentCharacterIndex` con `WrapCharacterIndex` antes de indexar; si no hay personajes, no falla.

## Prueba EditMode agregada

- Archivo: `Assets/_Projet/Scripts/Core/Editor/PrologueCarruselEditModeTests.cs`
- Categoría: `VDC_PROLOGUE_CAROUSEL`
- No llama `Awake/Start/OnEnable`; prueba helpers puros.
- Cobertura:
  - Formato indicador `7 / 41` (1-based).
  - Wrap de índice fuera de rango en formato.
  - Wrap prev/next con 41 personajes (`-1 -> 40`, `41 -> 0`).
  - Conteo vacío/inválido seguro (`0 / 0`, índice 0).

## Verificación ejecutada

- Revisión estática del flujo en `PrologueController.cs`.
- Búsqueda de firmas cambiadas: no se cambiaron firmas existentes (solo adiciones de campo/métodos). No se ejecutó grep adicional sobre Core/Editor para firmas existentes porque no hubo renombres/cambios de firma.
- No se ejecutaron tests de Unity/EditMode (Unity no disponible para ejecutar en este entorno por instrucción de la tarea).

## Riesgos / pendientes

- La posición visual exacta del indicador depende del layout real de la escena del prólogo (anchors/size del `characterNameText`). El código lo coloca junto al nombre cuando existe, pero conviene validar en Unity con la escena real en móvil (resolución portrait/landscape usada por el proyecto) que no solape subtítulo/lore.
- No se ejecutó la prueba EditMode en Unity porque la tarea prohíbe ejecutar Unity aquí; debe correrla Claude/Unity al validar.
- No se detectaron otros consumidores que requieran cambios de firma.
