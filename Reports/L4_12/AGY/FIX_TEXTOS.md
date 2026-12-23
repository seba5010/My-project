# Fix textos UI visibles — L4_12 / AGY

- **Fecha**: 2026-12-22
- **Alcance**: corrección de cadenas de texto visibles (sin cambios de lógica) para los hallazgos **1, 2, 3, 6 y 7** de `AUDIT_TEXTOS_UI.md`.
- **Restricciones respetadas**: no se ejecutó Unity; no se hizo git commit/push/reset/checkout/clean/stash/add; no se borraron archivos; no se tocaron arte, escenas, `QuestSO`, `SaveData` ni fórmulas de precios/tiempos; no se tocaron `PhoneUIController`, `RecipeMasteryUI` ni `PrologueController`.
- **Verificación**: cada hallazgo se confirmó leyendo la línea exacta en el código fuente antes de editar. No hubo falsos positivos en los 5 hallazgos corregidos.
- **Firmas/API**: no se cambió ninguna firma de método; solo literales de texto.

## Resumen

| Hallazgo | Archivo | Estado |
|---|---|---|
| 1 | `Assets/_Projet/Scripts/Phone/PhoneShopService.cs` | Corregido |
| 2 | `Assets/_Projet/Scripts/Phone/PhoneShopService.cs` | Corregido |
| 3 | `Assets/_Projet/Scripts/UI/StoryCampaignUI.cs` | Corregido |
| 6 | `Assets/_Projet/Scripts/Managers/ContextualTutorialManager.cs` | Corregido |
| 7 | `Assets/_Projet/Scripts/Managers/TutorialManager.cs` | Corregido |

## Hallazgo 1 — Confirmación de compra/carrito (PhoneShopService.cs:510-511)

**Antes**
```csharp
message = mode == PhoneDeliveryMode.Directo
    ? $"Compra confirmada: {specs.Count} producto(s), {units} unidad(es) por {ChileanCurrency.Format((int)total)}. Ya estan en tu inventario."
    : $"Pedido confirmado: {specs.Count} producto(s), {units} unidad(es) por {ChileanCurrency.Format((int)total)}. Llegaran al buzon en 2 minutos reales.";
```

**Después**
```csharp
message = mode == PhoneDeliveryMode.Directo
    ? $"Compra confirmada: {specs.Count} productos, {units} unidades por {ChileanCurrency.Format((int)total)}. Ya están en tu inventario."
    : $"Pedido confirmado: {specs.Count} productos, {units} unidades por {ChileanCurrency.Format((int)total)}. Llegarán al buzón en 2 minutos.";
```

**Motivo**: tildes faltantes (`están`, `Llegarán`, `buzón`), redacción más clara (plural fijo) y se elimina "reales" innecesario manteniendo "2 minutos".

## Hallazgo 2 — Errores/estado del carrito (PhoneShopService.cs:381, 403, 415, 420, 426, 498)

**Antes / Después (por literal)**

- L381: `"Ya se esta procesando el carrito."` → `"Ya se está procesando el carrito."`
- L403: `"El carrito esta vacio. Agrega productos desde la tienda."` → `"El carrito está vacío. Agrega productos desde la tienda."`
- L415: `"Hay un producto del carrito que ya no esta en el catalogo."` → `"Hay un producto del carrito que ya no está en el catálogo."`
- L420: `"... Quitalo del carrito para continuar."` → `"... Quítalo del carrito para continuar."`
- L426: `"Cantidad o precio no valido en «..."` → `"Cantidad o precio no válido en «..."`
- L498: `"Fallo el guardado. Se revirtio la compra completa en memoria; comprueba el archivo de partida."` → `"Falló el guardado. Se revirtió la compra completa en memoria; comprueba el archivo de partida."`

**Motivo**: corrección ortográfica (tildes) en mensajes de estado/error visibles al jugador.

## Hallazgo 3 — Libro de historias (StoryCampaignUI.cs:160, 162, 164)

**Antes**
```csharp
actsContentContainer = RuntimeContent(panel, "ActsContent",
    "CRONICAS DE VILLA DEL CHEF\n\nActo I - La casona frente a la Plaza\nActo II - Sabores del Valle de Elqui\nActo III - Los amigos de la villa\n\nCompleta servicios y misiones para desbloquear cada capitulo.");
progressContentContainer = RuntimeContent(panel, "ProgressContent",
    "PROGRESO DE LA VILLA\n\nCuaderno de viaje, identidad del restaurante, reputacion y recuerdos de tus comensales.");
specialsContentContainer = RuntimeContent(panel, "SpecialsContent",
    "CALENDARIO ESTACIONAL\n\nPrimavera - Festival de la Plaza\nVerano - Cosecha del Valle\nOtono - Semana de la Cocina Chilena\nInvierno - Noches de Cazuela\n\nEspecial del chef: consulta la pizarra diaria del restaurante.");
```

**Después**
```csharp
actsContentContainer = RuntimeContent(panel, "ActsContent",
    "CRÓNICAS DE VILLA DEL CHEF\n\nActo I - La casona frente a la Plaza\nActo II - Sabores del Valle de Elqui\nActo III - Los amigos de la villa\n\nCompleta servicios y misiones para desbloquear cada capítulo.");
progressContentContainer = RuntimeContent(panel, "ProgressContent",
    "PROGRESO DE LA VILLA\n\nCuaderno de viaje, identidad del restaurante, reputación y recuerdos de tus comensales.");
specialsContentContainer = RuntimeContent(panel, "SpecialsContent",
    "CALENDARIO ESTACIONAL\n\nPrimavera - Festival de la Plaza\nVerano - Cosecha del Valle\nOtoño - Semana de la Cocina Chilena\nInvierno - Noches de Cazuela\n\nEspecial del chef: consulta la pizarra diaria del restaurante.");
```

**Motivo**: tildes faltantes (`CRÓNICAS`, `capítulo`, `reputación`, `Otoño`). No se modificaron topónimos ni estructura del texto.

## Hallazgo 6 — Banner contextual de nivel (ContextualTutorialManager.cs:120)

**Antes**
```csharp
ShowTutorialBanner("📈 NIVELES Y PROGRESIÓN",
    "Subir de nivel desbloquea nuevas recetas en el recetario, equipamiento para el restaurante y opciones comerciales en los puestos de la villa.");
```

**Después**
```csharp
ShowTutorialBanner("📈 NIVELES Y PROGRESIÓN",
    "Subir de nivel desbloquea nuevas recetas en el recetario, mobiliario y equipo para tu restaurante.");
```

**Motivo**: elimina la referencia a "puestos de la villa" (no disponible en el alcance de lanzamiento solo-restaurante) y deja el mensaje claro y útil para el jugador. Sin cambios de lógica.

## Hallazgo 7 — Paso 3 del tutorial (TutorialManager.cs:226)

**Antes**
```csharp
return opening + "Toca la mesa para tomar el pedido. Retira el plato y sirve en la mesa. Avanzas al cobrar.";
```

**Después**
```csharp
return opening + "Toca la mesa para tomar el pedido. Cuando el plato esté listo, retíralo de la estación y sírvelo en la mesa; al cobrar avanzarás.";
```

**Motivo**: redacción más clara y menos telegráfica; indica de dónde se retira el plato y usa un cierre verbal natural. Se preservó intacto el prefijo dinámico `opening +`.

## No tocado (fuera de la tarea asignada)

- Hallazgos 4, 5, 8, 9, 10, 11, 12: no corregidos por instrucción (pertenecen a otros archivos/agentes o requieren decisión del propietario).
- No se modificaron `PhoneUIController*`, `RecipeMasteryUI.cs`, `PrologueController.cs`, ni ningún otro archivo fuera de los 4 permitidos.
- No se realizaron búsquedas/cambios de firmas (no aplicaba; solo literales).
- No se ejecutó Unity ni pruebas de compilación (pendiente de validación por el usuario en Unity).

## Pendientes / observaciones

- **Compilación Unity**: pendiente de verificación por el usuario (no se ejecutó Unity por instrucción).
- Hallazgo 11 (topónimos Vicuña/Elqui en perfil del teléfono) sigue requiriendo decisión explícita del propietario, según la auditoría.
- Los hallazgos restantes del informe (4,5,8,9,10,12) quedan para sus agentes/archivos correspondientes.
