# Fix textos UI visibles (L4_12 / AGY) — Hallazgos 4,5,8,9,10,11,12

- **Fecha**: 2026-12-22
- **Alcance**: solo literales visibles (y un ajuste mínimo de truncado en UI) para hallazgos 4,5,8,9,10,11,12 de `AUDIT_TEXTOS_UI.md`, únicamente en archivos **no ocupados**.
- **Restricciones respetadas**: no se ejecutó Unity; no se hizo git commit/push/reset/checkout/clean/stash/add; no se borraron archivos; no se tocaron arte, escenas, `QuestSO` originales, `SaveData` ni fórmulas de precios/tiempos; no se tocaron archivos ocupados.
- **Firmas/API**: no se cambió ninguna firma de método. No se requirió búsqueda de firmas en `Assets/_Projet/Scripts/Core/Editor/`.
- **Verificación**: cada hallazgo se confirmó leyendo el código fuente real antes de editar. Si el texto auditado no coincidía con el código actual, se reporta como falso positivo/obsoleto y no se modifica.

## Archivos ocupados (NO tocados)
`PhoneUIController.Missions.cs`, `PhoneUIController.RecipeBook.cs`, `QuestManager.cs`, `PrologueController.cs`, `RecipeMasteryUI.cs`, `InventoryUI.cs`, `MarketUI.cs`, `BuildUI.cs`, `QuestUI.cs`, `CustomerController.cs`, `KitchenVisualOverlayAddon.cs`, `OrderBoardService.cs`, `DayNightVisualController.cs`, `PreservationManager.cs`, `FrenzyManager.cs` y los `.asset` de `Resources/Quests`, `Resources/Recipes`, `Resources/Ingredients`.

## Resumen

| Hallazgo | Archivo | Estado |
|---|---|---|
| 4 | `Assets/_Projet/Scripts/UI/PhoneUIController.Multijugador.cs` | Corregido (no ocupado) |
| 5 | `Assets/_Projet/Scripts/UI/PhoneUIController.MusicUnified.cs`, `Assets/_Projet/Scripts/UI/Music/InGameMusicJukeboxUI.cs` | Corregido (no ocupados) |
| 8 | `Assets/_Projet/Scripts/UI/PrologueController.cs` | **Pendiente (archivo ocupado) + auditoría obsoleta/falso positivo** |
| 9 | `Assets/_Projet/Scripts/UI/PhoneUIController.cs` | Corregido (no ocupado) |
| 10 | `Assets/_Projet/Scripts/UI/RecipeMasteryUI.cs` | **Pendiente (archivo ocupado)** |
| 11 | `Assets/_Projet/Scripts/UI/PhoneUIController.cs` | Corregido (no ocupado) |
| 12 | `Assets/_Projet/Scripts/UI/PhoneUIController.cs`, `Assets/_Projet/Scripts/Phone/PhoneShopService.cs` | Corregido (no ocupados) |

---

## Hallazgo 4 — Multijugador: jerga interna / inglés visible
**Archivo**: `Assets/_Projet/Scripts/UI/PhoneUIController.Multijugador.cs`

### Antes
```csharp
AddLabel(statusCard, $"Chef VS Chef QA: {(ChefVsChefController.IsVsModeUnlocked ? "ACTIVO (Playtest)" : "Bloqueado (R35)")}",
    14, TextAnchor.MiddleLeft, GoldenTitle, true, 22);
```
```csharp
AddMultiplayerActionCard("VsCard", "Modo Chef VS Chef (Arena Simétrica)",
    ChefVsChefController.IsVsModeUnlocked
        ? "Arena VS habilitada para QA: cocinas espejo aisladas sin alterar tu partida."
        : "Requiere certificación 100% base (puedes activar QA Playtest aquí para revisar).",
    ChefVsChefController.IsVsModeUnlocked ? "INICIAR ARENA VS" : "ACTIVAR QA PLAYTEST VS",
```

### Después
```csharp
AddLabel(statusCard, $"Modo Chef VS Chef: {(ChefVsChefController.IsVsModeUnlocked ? "Disponible (prueba)" : "Próximamente")}",
    14, TextAnchor.MiddleLeft, GoldenTitle, true, 22);
```
```csharp
AddMultiplayerActionCard("VsCard", "Modo Chef VS Chef (Arena Simétrica)",
    ChefVsChefController.IsVsModeUnlocked
        ? "Arena VS habilitada para prueba: cocinas espejo aisladas sin alterar tu partida."
        : "Se habilitará en una actualización futura.",
    ChefVsChefController.IsVsModeUnlocked ? "INICIAR ARENA VS" : "ACTIVAR PRUEBA VS",
```

**Motivo**: elimina jerga interna/inglés visible (`QA`, `R35`, `Playtest`, `certificación 100% base`) manteniendo la lógica intacta. El botón bloqueado conserva su acción existente (acceso de prueba) pero con etiqueta en español; no se cambió lógica.

### Ajuste extra de toponimia visible en el mismo archivo (instrucción general de "quitar valle")
**Antes**
```csharp
AddMultiplayerActionCard("TradeCard", "Intercambio de Recetas del Valle",
    "Propón tus recetas desbloqueadas e intercámbialas con otro chef.",
```
**Después**
```csharp
AddMultiplayerActionCard("TradeCard", "Intercambio de Recetas",
    "Propón tus recetas desbloqueadas e intercámbialas con otro chef.",
```

---

## Hallazgo 5 — Radio Elqui: "Play" en inglés
**Archivos**: `Assets/_Projet/Scripts/UI/PhoneUIController.MusicUnified.cs`, `Assets/_Projet/Scripts/UI/Music/InGameMusicJukeboxUI.cs`

### Antes (`PhoneUIController.MusicUnified.cs:202`)
```csharp
MusicButton(buttons, musicHub.IsPlaying ? "Pausar" : (musicHub.IsLoading ? "Cargando" : "Play"),
    86, () => musicHub.TogglePlayback(), MusicAccent);
```
### Después
```csharp
MusicButton(buttons, musicHub.IsPlaying ? "Pausar" : (musicHub.IsLoading ? "Cargando" : "Reproducir"),
    86, () => musicHub.TogglePlayback(), MusicAccent);
```

### Antes (`PhoneUIController.MusicUnified.cs:554`)
```csharp
MusicButton(buttons, "Play", 62, () => musicHub.PlayNow(song));
```
### Después
```csharp
MusicButton(buttons, "Reproducir", 62, () => musicHub.PlayNow(song));
```

### Antes (`InGameMusicJukeboxUI.cs:140`)
```csharp
playPauseText.text = hub.IsPlaying ? "⏸ Pausa" : "▶ Play";
```
### Después
```csharp
playPauseText.text = hub.IsPlaying ? "⏸ Pausa" : "▶ Reproducir";
```

**Motivo**: unifica UI de Radio Elqui en español. Se mantuvo la marca **Radio Elqui** intacta.

---

## Hallazgo 8 — Prólogo (OCUPADO / auditoría obsoleta)
**Archivo**: `Assets/_Projet/Scripts/UI/PrologueController.cs` (**OCUPADO, NO TOCADO**)

- La auditoría indicaba `PrologueController.cs:539` con: `…Con tu {outfitDesc}, el restaurante está listo para su preparación.\n\nRevisa la cocina, planifica tus compras y abre cuando lo decidas.`
- **Verificación real en código**: la línea 539 actual es `SetEventSystemFocus(focusTarget);` (no texto visible). El texto real actual está en `PrologueController.cs:937`:
  - Actual: `"¡Bienvenido a Villa del Chef, <b>{validatedPlayerName}</b>!\n\nCon tu {outfitDesc}, la cocina ya es tuya.\n\nPrepara los fogones, planifica tus compras y abre tu propio restaurante cuando estés listo."`
- **Conclusión**: hallazgo de auditoría obsoleto/falso positivo respecto al texto citado; el texto actual ya no contiene "listo para su preparación" y no menciona Vicuña/Valle/Elqui.
- **Pendiente (solo si el propietario quiere ajustar redacción igualmente, en archivo ocupado)**: `Assets/_Projet/Scripts/UI/PrologueController.cs:937` — texto propuesto opcional (sin tocar yo): `¡Bienvenido a Villa del Chef, <b>{validatedPlayerName}</b>!\n\nCon tu {outfitDesc}, el restaurante está listo para abrir.\n\nRevisa la cocina, planifica tus compras y ábrelo cuando quieras.`

---

## Hallazgo 9 — Truncado de objetivo en widget del teléfono
**Archivo**: `Assets/_Projet/Scripts/UI/PhoneUIController.cs`

### Antes
```csharp
if (desc.Length > 42) desc = desc.Substring(0, 41).TrimEnd() + "…";
progressLine = $"{desc} ({current}/{required})";
```

### Después
```csharp
if (desc.Length > 60)
{
    int cut = desc.LastIndexOf(' ', 59);
    if (cut < 30) cut = 59;
    desc = desc.Substring(0, cut).TrimEnd() + "…";
}
progressLine = $"{desc} ({current}/{required})";
```

**Motivo**: evita cortar palabras a mitad (ej. "oc…") y amplía el límite visible a 60 caracteres con corte en espacio. Cambio mínimo y seguro; no se tocaron firmas ni layout externo. La sugerencia de "subir a 2 líneas la altura del Text" no se aplicó por ser cambio de layout fuera del literal mínimo (queda como mejora visual opcional si el dueño la aprueba).

---

## Hallazgo 10 — "valle" en pista de receta (OCUPADO)
**Archivo**: `Assets/_Projet/Scripts/UI/RecipeMasteryUI.cs` (**OCUPADO, NO TOCADO**)

- **Verificación real**: `RecipeMasteryUI.cs:614` contiene el literal visible:
  - Actual: `hint = $"📜 Requiere encontrar {recipe.requiredDiscoveryFragments} fragmentos de recetas ocultos en el valle.";`
- **Pendiente** (archivo ocupado): `Assets/_Projet/Scripts/UI/RecipeMasteryUI.cs:614`
  - Texto propuesto: `hint = $"📜 Requiere encontrar {recipe.requiredDiscoveryFragments} fragmentos de recetas ocultos en el restaurante.";`

---

## Hallazgo 11 — Topónimos Vicuña/Valle de Elqui visibles en perfil/teléfono
**Archivo**: `Assets/_Projet/Scripts/UI/PhoneUIController.cs`

### Antes
```csharp
private string activeChefTitle = "Chef Artesanal del Elqui";
private static readonly string[] ChefPrestigeTitles =
{
    "Chef Artesanal del Elqui",
    "Maestro del Fuego de Vicuña",
    "Soberano de la Casona Gastronómica",
    "Embajador Culinario Gabriela Mistral",
    "Guardián de Tradiciones Elquinas"
};
```
### Después
```csharp
private string activeChefTitle = "Chef Artesanal de la Casona";
private static readonly string[] ChefPrestigeTitles =
{
    "Chef Artesanal de la Casona",
    "Maestro del Fuego de la Casona",
    "Soberano de la Casona Gastronómica",
    "Embajador Culinario Gabriela Mistral",
    "Guardián de Tradiciones Culinarias"
};
```

### Antes
```csharp
return $"Valle de Elqui · {phaseWeather}";
```
### Después
```csharp
return $"Tu restaurante · {phaseWeather}";
```

### Antes
```csharp
CreateChatBubble("Saludos desde Vicuña. He probado platos por todo el Valle y los tuyos prometen.", true);
```
### Después
```csharp
CreateChatBubble("Saludos, chef. He probado platos por todas partes y los tuyos prometen.", true);
```

### Antes
```csharp
AddLabel(col, "Vicuña · Valle de Elqui, Chile", 11, TextAnchor.MiddleLeft, MutedText, false, 15);
```
### Después
```csharp
AddLabel(col, "Restaurante Villa del Chef", 11, TextAnchor.MiddleLeft, MutedText, false, 15);
```

### Antes
```csharp
AddStatItem(sRow2, "Jornada en Vicuña", $"Día {dayNum} · {interval}", GoldenTitle);
```
### Después
```csharp
AddStatItem(sRow2, "Jornada de servicio", $"Día {dayNum} · {interval}", GoldenTitle);
```

### Antes
```csharp
Text quoteText = AddLabel(quoteCard, "“Bajo el cielo más limpio del mundo, cada sabor cuenta la historia del Elqui.”", 12, TextAnchor.MiddleCenter, DarkText, false, 32);
quoteText.fontStyle = FontStyle.Italic;
AddLabel(quoteCard, "— Casona Gastronómica de Vicuña", 11, TextAnchor.MiddleCenter, WarmAmber, true, 16);
```
### Después
```csharp
Text quoteText = AddLabel(quoteCard, "“Con dedicación y buen sazón, cada plato cuenta la historia de la casa.”", 12, TextAnchor.MiddleCenter, DarkText, false, 32);
quoteText.fontStyle = FontStyle.Italic;
AddLabel(quoteCard, "— Casona Gastronómica Villa del Chef", 11, TextAnchor.MiddleCenter, WarmAmber, true, 16);
```

**Motivo**: elimina topónimos visibles Vicuña/Valle de Elqui/Elqui para lanzamiento solo-restaurante. Se conservó la marca **Radio Elqui** (no tocada).

### Ajustes extra de toponimia visible en el mismo archivo (misma regla, no ocupados)
**Antes** (`PhoneUIController.cs:2923`)
```csharp
CreateFriendDirectoryCard("Marina", "Pescadora Artesanal", "Ribera Elqui", GetContactAvatar("Marina"));
```
**Después**
```csharp
CreateFriendDirectoryCard("Marina", "Pescadora Artesanal", "Muelle Local", GetContactAvatar("Marina"));
```

**Antes** (`PhoneUIController.cs:3015`)
```csharp
CreateChatBubble("Esa parrilla de Villa del Chef va a hacer historia en el valle.", true);
```
**Después**
```csharp
CreateChatBubble("Esa parrilla de Villa del Chef va a hacer historia en la ciudad.", true);
```

**Antes** (`PhoneUIController.cs:3023`)
```csharp
CreateChatBubble("¡Hola Chef! Salmón fresco y mariscos recién llegados del Elqui para tu menú.", true);
```
**Después**
```csharp
CreateChatBubble("¡Hola Chef! Salmón fresco y mariscos recién llegados para tu menú.", true);
```

**No modificado a propósito**: `PhoneUIController.cs:667` contiene "Valle de Elqui" pero es un **comentario** (no visible al jugador). Se dejó intacto por mínima intrusión.

---

## Hallazgo 12 — Unidad de tiempo de entrega inconsistente
**Archivos**: `Assets/_Projet/Scripts/UI/PhoneUIController.cs`, `Assets/_Projet/Scripts/Phone/PhoneShopService.cs`

### Antes (`PhoneUIController.cs:2366`)
```csharp
CreateDeliveryOptionCard(deliveryRow, PhoneDeliveryMode.Paquete, "Enviar como paquetes", $"Llegan al buzón en {PhoneShopPricing.DeliverySeconds} s", ShowCart);
```
### Después
```csharp
CreateDeliveryOptionCard(deliveryRow, PhoneDeliveryMode.Paquete, "Enviar como paquetes", $"Llegan al buzón en {PhoneShopPricing.DeliverySeconds / 60} min", ShowCart);
```

### Antes (`PhoneShopService.cs:366`)
```csharp
return $"Directo {ChileanCurrency.Format(direct)} vs Paquete {ChileanCurrency.Format(parcel)} (+{PhoneShopPricing.DeliverySeconds} s)";
```
### Después
```csharp
return $"Directo {ChileanCurrency.Format(direct)} vs Paquete {ChileanCurrency.Format(parcel)} (+{PhoneShopPricing.DeliverySeconds / 60} min)";
```

**Motivo**: unifica la unidad visible a minutos (`2 min`) sin cambiar la constante de tiempo (`PhoneShopPricing.DeliverySeconds`).

---

## Extra mínimo en archivo no ocupado tocado por alcance de toponimia visible
**Archivo**: `Assets/_Projet/Scripts/UI/Music/InGameMusicJukeboxUI.cs`

### Antes
```csharp
string artist = !string.IsNullOrEmpty(current.artist) ? current.artist : "Artista de Vicuña";
```
### Después
```csharp
string artist = !string.IsNullOrEmpty(current.artist) ? current.artist : "Artista local";
```

**Motivo**: literal visible con topónimo "Vicuña"; reemplazo neutro para lanzamiento solo-restaurante.

---

## Pendientes (no modificados por estar ocupados)

1. `Assets/_Projet/Scripts/UI/PrologueController.cs:937` (**OCUPADO**): texto de bienvenida del prólogo. La auditoría citó línea/texto obsoleto (539). El texto actual no tiene "listo para su preparación" ni toponimia Valle/Elqui; solo queda decisión opcional de redacción del propietario. Propuesta opcional: `¡Bienvenido a Villa del Chef, <b>{validatedPlayerName}</b>!\n\nCon tu {outfitDesc}, el restaurante está listo para abrir.\n\nRevisa la cocina, planifica tus compras y ábrelo cuando quieras.`
2. `Assets/_Projet/Scripts/UI/RecipeMasteryUI.cs:614` (**OCUPADO**): `hint = $"📜 Requiere encontrar {recipe.requiredDiscoveryFragments} fragmentos de recetas ocultos en el valle.";` → propuesto: `hint = $"📜 Requiere encontrar {recipe.requiredDiscoveryFragments} fragmentos de recetas ocultos en el restaurante.";`

## Notas
- No se ejecutó Unity ni compilación (pendiente validación en Unity por el usuario).
- No se cambiaron firmas, SaveData, precios, tiempos, arte, escenas ni QuestSO.
- "Radio Elqui" se mantuvo como marca canónica (R29). Los identificadores internos `RadioElqui*` no son texto visible y no se tocaron.
- Queda fuera de mi alcance cualquier "Vicuña/Valle/Elqui/valle" visible en archivos ocupados u otros archivos no incluidos en estos hallazgos; no se realizó barrido global para evitar conflicto con otros agentes.

---

## Pase 2 (2026-12-22) — textos pendientes en archivos ya liberados

- **Alcance**: solo textos pendientes de este reporte que quedaron en archivos no ocupados al momento de este pase. No se tocó lógica, firmas, SaveData, precios, tiempos, arte, escenas ni QuestSO. No se ejecutó Unity ni comandos Git.
- **Archivos ocupados respetados (no tocados)**: `PhoneUIController.Missions.cs`, `PhoneUIController.RecipeBook.cs`, `QuestManager.cs`, `PrologueController.cs`, `CustomerController.cs`, `CropSelectionUI.cs`, `CropPlot.cs`, `KitchenVisualOverlayAddon.cs`, `OrderBoardService.cs`, `DayNightVisualController.cs`, `PreservationManager.cs`, `FrenzyManager.cs` y los `.asset` de `Resources/Quests`, `Resources/Recipes`, `Resources/Ingredients`.
- **Verificación**: se confirmó el literal real en código antes de editar. No se cambiaron firmas, por lo que no se requirió grep de firmas en `Assets/_Projet/Scripts/Core/Editor/`.

### Hallazgo 10 — RecipeMasteryUI.cs:614 (aplicado)

**Archivo**: `Assets/_Projet/Scripts/UI/RecipeMasteryUI.cs` (ya liberado; no estaba en la lista de ocupados de este pase).

**Antes**
```csharp
hint = $"📜 Requiere encontrar {recipe.requiredDiscoveryFragments} fragmentos de recetas ocultos en el valle.";
```

**Después**
```csharp
hint = $"📜 Requiere encontrar {recipe.requiredDiscoveryFragments} fragmentos de recetas ocultos en el restaurante.";
```

**Motivo**: elimina la referencia visible "valle" para el lanzamiento solo-restaurante, manteniendo la lógica/condición intacta.

### Pendientes que siguen ocupados (no modificados)

1. **Hallazgo 8** — `Assets/_Projet/Scripts/UI/PrologueController.cs:937` (**OCUPADO**): redacción opcional del mensaje de bienvenida (la auditoría original citaba línea/texto obsoleto; el texto actual ya no contiene "listo para su preparación" ni toponimia Valle/Elqui). Solo si el propietario lo pide.
2. **Hallazgo 6 de `FIX_UI_ICONOS2.md`** — `Assets/_Projet/Scripts/UI/BuildUI.cs:253-270` (archivo ahora libre, pero pendiente de tipo layout/scroll `RectMask2D`/`UIScrollHelper`, **no es texto**): no se aplicó en este pase porque la instrucción fue "solo textos pendientes" y "sin tocar logica". Queda pendiente para el agente encargado cuando corresponda.
3. **Hallazgo 12 de `FIX_UI_ICONOS2.md`** — `Assets/_Projet/Scripts/UI/PhoneUIController.Missions.cs` (**OCUPADO**): falso positivo/sin defecto, sin acción.
4. `CropSelectionUI.cs` y `PhoneUIController.RecipeBook.cs:365` (**OCUPADOS**): revisión R27 pendiente cuando se liberen.

### Resumen Pase 2

| Ítem | Archivo | Estado |
|---|---|---|
| Hallazgo 10 (texto "valle" -> "restaurante") | `RecipeMasteryUI.cs:614` | **Corregido** |
| Hallazgo 8 (prólogo) | `PrologueController.cs:937` | **Pendiente (ocupado)** |
| Hallazgo 6 FIX_UI_ICONOS2 (scroll/RectMask2D) | `BuildUI.cs` | **Pendiente (no texto / no lógica en este pase)** |
