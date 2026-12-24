# FIX_TEXTOS_MOVIL

**Alcance:** correcciones mínimas de legibilidad móvil (R28.4 / R27.4) según `Reports/L4_12/AGY/AUDIT_TEXTOS_MOVIL.md`.  
**Restricciones respetadas:** no se ejecutó Unity; no se hizo git commit/push/reset/checkout/clean/stash/add; no se borraron archivos; no se tocaron arte/escenas/QuestSO/SaveData ni fórmulas de precios/tiempos. No se tocaron archivos prohibidos (Table.cs, PlayerController, TouchInputManager, CustomerController, TutorialManager, TutorialUI, TutorialTargetIndicator, SaveData, CustomerManager, WorkerManager) ni pruebas de otros agentes (QaFlujoCocinar, TableCustomerTap, FixTutorialGuia, QaExpansiones, QaRecetarioMaestria).

## Cambios aplicados

### `Assets/_Projet/Scripts/UI/MicrowaveUI.cs`
- Tarjetas de acción: título/detail/botón subidos a mínimo 14 pt con `UIFontHelper.ScaleFontSize(..., 14)`.
- Nombres largos de receta/ítem en tarjeta: `BestFit` con `resizeTextMinSize = 14` y `resizeTextMaxSize` escalado (sin dividir por factor de escala).
- Detail de tarjeta: de 11 pt a 14 pt, con wrap/overflow y altura de tarjeta aumentada (70 → 88) para evitar corte.
- Botón de acción: 12 pt → 14 pt, altura 42 → 44, padding interno y BestFit min 14 para labels largos.
- Mensaje vacío: 13 pt → 14 pt escalado, wrap/overflow y altura 100 → 110.
- Modal (título/subtítulo/cerrar): tamaños escalados con `ScaleFontSize` + `RegisterScaledText` (VDC_TextScale).
- Subtítulo: 11 pt → 14 pt, bloque ampliado (32 → 40) y reposicionado; tabs/scroll ajustados para no solaparse.
- Tabs: 12 pt → 14 pt, BestFit min 14, padding interno y altura de barra/botones aumentada.

### `Assets/_Projet/Scripts/UI/PreservationUI.cs`
- Misma corrección estructural que MicrowaveUI en tarjetas: título/detail/botón mínimo 14 pt, BestFit min 14 para nombres largos, wrap/overflow.
- Card height 68 → 88; detail height útil ampliada (antes 22 px a 11 pt).
- Botón de acción: 12 pt → 14 pt con BestFit min 14 y padding.
- Mensaje vacío: 14 pt fijo → 14 pt escalado/registrado, wrap/overflow.
- Título/subtítulo/cerrar: escalados con `ScaleFontSize` + `RegisterScaledText`.
- Subtítulo: 12 pt → 14 pt, altura 32 → 40 y layout ajustado (tab bar/scroll) para evitar solape.
- Tabs: 11 pt → 14 pt, BestFit min 14, padding interno y altura 32 → 38.

### `Assets/_Projet/Scripts/UI/PhoneMessageUI.cs`
- Preview día: 12 pt → 14 pt.
- Preview contenido: 13 pt → 14 pt.
- `AddLabel`/`AddFullText`: clamp mínimo `Mathf.Max(14, fontSize)` + `UIFontHelper.ScaleFontSize(baseSize, 14)` + `RegisterScaledText` (patrón consistente con PhoneUIController, sin cambiar firmas). Evita futuros call sites < 14 y responde a VDC_TextScale.

### `Assets/_Projet/Scripts/UI/PhoneUIController.cs`
- Etiqueta de app (launcher, línea ~1751): `fontSize = 14` fijo → `UIFontHelper.ScaleFontSize(14, 14)` + `RegisterScaledText` (R28.4/VDC_TextScale).

### `Assets/_Projet/Scripts/UI/OrderBoardInitializer.cs`
- Columna central de receta (nombre largo): redistribución segura de anchos (izq 110/130 → 96/112; centro 160/190 → 180/240; derecha sin cambio) para dar más espacio al nombre sin desbordar la tarjeta (card 480, padding+spacing considerados).
- `RecipeNameText`: BestFit activado con `resizeTextMinSize = 14` y `resizeTextMaxSize = ScaleFontSize(14,14)`; overflow vertical a `Overflow`; altura preferida 40 → 44. Cumple “BestFit con mínimo 14 para nombres de recetas largos”.

## Verificación de hallazgos
- Se confirmó en código que los hallazgos del audit eran reales en los archivos tocados (font sizes fijos < 14 o sin escala en Microwave/Preservation/PhoneMessageUI/PhoneUIController; columna de receta estrecha en OrderBoardInitializer).
- No se aplicó cambio de contraste en `PhoneUIController` línea ~2235: el texto ya queda >=15 por clamp del helper (falso positivo de tamaño); el audit marcó contraste como “revisar en dispositivo”.
- No se cambió el uso de `/ scaleFactor` en `RecipeMasteryUI`/`MultiplayerLobbyUI` (falso positivo R28.4, layout).

## Prueba EditMode agregada
- `Assets/_Projet/Scripts/Core/Editor/QaTextosMovilEditModeTests.cs`
- Verifica que todos los `Text` generados por `MicrowaveUI` y `PreservationUI` (incluyendo tarjetas y mensajes vacíos simulados) tengan `fontSize >= 14` y que los textos con BestFit tengan `resizeTextMinSize >= 14`.
- Incluye caso explícito de nombre largo de receta/plato con BestFit mínimo 14.
- Cumple restricciones de tests EditMode: no depende de Awake/Start/OnEnable (invoca métodos privados por reflexión), limpia canvas estático de `UICanvasHelper` por reflexión, no toca pruebas de otros agentes.

## Pendientes / notas
- No se ejecutó Unity/compilación (pedido explícito). La prueba y los cambios deben validarse en el Editor por Claude/QA.
- No se modificó lógica, fórmulas, tiempos ni precios.
- No se tocó `OrderBoardUI.cs` ni otros scripts fuera de los listados; si se requiere ajustar también instancias ya serializadas en escenas/prefabs, queda pendiente para quien pueda abrir Unity.
- Otros archivos de UI/Phone podrían tener tamaños fijos sin registro VDC (no <14 reportados por este audit); solo se corrigieron los hallazgos listados en el audit indicado.
