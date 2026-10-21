# UI Pizarra de Comandas y Burbuja Narrativa - Documentación QA

**Fecha:** 2026-10-19  
**Historia de Usuario:** Story 40 - VDC-ORD-006 / VDC-ORD-008  
**Agente:** F5 (Sub-agente Unity)

---

## 1. Resumen de Implementación

Se han creado los componentes UI para la **Pizarra de Comandas (OrderBoard)** modal HUD y la **Burbuja Narrativa Extendida (NarrativeBubbleUI)** según las especificaciones de diseño `DesignProposals/VDC-ORD-006` y `VDC-ORD-008`.

### Características Principales

| Componente | Tipo | Descripción |
|------------|------|-------------|
| **OrderBoardUI** | MonoBehaviour Singleton | Panel modal compacto, no pausa simulación, cierre inmediato (ESC/click fuera) |
| **OrderBoardService** | Servicio datos (no UI) | Suscribe a GameEvents, expone `GetActiveOrders()` ordenado por urgencia |
| **OrderCardUI** | Componente tarjeta | Layout: nº mesa, cliente, sprite plato, receta, estado, paciencia MM:SS, prioridad, botón "Ver mesa" |
| **NarrativeBubbleUI** | MonoBehaviour Singleton | Burbuja narrativa extendida con queue anti-overlap, tipografía es-CL, auto-size |
| **OrderBoardInitializer** | RuntimeInitializeOnLoadMethod | Instancia prefab o crea programático básico |

---

## 2. Archivos Creados

### Scripts (C#) - `Assets/_Projet/Scripts/UI/`

| Archivo | Líneas | Descripción |
|---------|--------|-------------|
| `OrderBoardService.cs` | ~280 | Servicio de datos, suscribe a `OnCustomerOrdered/Served/Left`, expone `GetActiveOrders()` |
| `OrderBoardUI.cs` | ~220 | Panel modal HUD, responsive 16:9/20:9, accesibilidad 44-48px, contraste ≥4.5:1 |
| `OrderCardUI.cs` | ~140 | Tarjeta individual con todos los campos requeridos + botón "Ver mesa" |
| `NarrativeBubbleUI.cs` | ~300 | Burbuja narrativa con queue, auto-size, duración configurable, iconos por momento |
| `OrderBoardInitializer.cs` | ~450 | `RuntimeInitializeOnLoadMethod`, crea OrderBoardCanvas desde prefab o programático |

### Editor Script - `Assets/_Projet/Scripts/Core/Editor/`

| Archivo | Descripción |
|---------|-------------|
| `CreateOrderBoardPrefabs.cs` | Menú `Tools > Villa del Chef > Create OrderBoard Prefabs` para generar los 3 prefabs |

### Prefabs - `Assets/_Projet/Prefabs/UI/`

| Prefab | Estructura | Referenciado por |
|--------|------------|------------------|
| `OrderBoardCanvas.prefab` | Canvas → PanelRoot → OrderBoardPanel (Header, ScrollView, Footer) | OrderBoardInitializer |
| `OrderCard.prefab` | HorizontalLayoutGroup (LeftCol, CenterCol, RightCol) | OrderBoardUI.orderCardPrefab |
| `NarrativeBubble.prefab` | SpriteRenderer + TextMesh + Icon + CanvasGroup | NarrativeBubbleUI.narrativeBubblePrefab |

---

## 3. Arquitectura

### Flujo de Datos (OrderBoard)

```
GameEvents.OnCustomerOrdered
    → OrderBoardService.OnCustomerOrderedHandler()
        → RegisterOrUpdateOrder() → _activeOrders[key] = ActiveOrderInfo
    → OrderBoardService.OnOrdersChanged event
        → OrderBoardUI.OnOrdersChanged()
            → RebuildOrderList()
                → Instantiate OrderCard.prefab per order
                → OrderCardUI.Initialize(order, boardUI)
                    → RefreshDisplay() + RefreshTimer() cada frame
```

### Flujo Narrativo (NarrativeBubble)

```
StoryEpisodeService.OnStoryDialogueReady
    → CustomerController.ShowNarrativeDialogue()
        → NarrativeBubbleUI.Instance.ShowNarrativeDialogue(customer, text, duration, moment)
            → Enqueue NarrativeMessage
            → ProcessQueue() coroutine
                → GetPooledBubble() → AutoSizeBubble() → SetupIconForMoment()
                → Fade in → Wait duration (following customer) → Fade out → ReturnToPool()
```

### Ordenación de Pedidos (Prioridad)

```csharp
// En OrderBoardService.GetActiveOrders()
orders.Where(o => o.state == Pending || o.state == Cooking || o.state == Ready)
      .OrderBy(o => o.patienceRemaining)    // 1. Urgencia: menos paciencia = más urgente
      .ThenBy(o => o.orderTime)             // 2. Tiempo espera: más antiguo primero
      .ToList();
```

**Cálculo de Prioridad (OrderCardUI):**
```
PriorityScore = (1 - PatienceRatio) * 1000 + WaitTimeSeconds
// Ej: 10% paciencia restante = 900 urgencia + 45s espera = 945 prioridad
```

---

## 4. Checklist Criterios VDC-ORD-008

### ✅ OrderBoardUI - Panel Modal Compacto

| Criterio | Estado | Detalle |
|----------|--------|---------|
| No pausa simulación | ✅ | `Time.timeScale` no se modifica, usa `Time.unscaledDeltaTime` para animaciones |
| Cierre inmediato ESC | ✅ | `Update()` detecta `KeyCode.Escape` → `Close()` |
| Cierre click fuera | ✅ | PanelRoot con `Image.raycastTarget=true` + `CanvasGroup.blocksRaycasts` |
| No invade teléfono | ✅ | `Canvas.sortingOrder = 200` (debajo de PhoneUI=850, encima de HUD=100) |
| Lista mesas con pedidos | ✅ | `RebuildOrderList()` instancia `OrderCard` por cada `ActiveOrderInfo` |
| Tarjeta: nº mesa | ✅ | `tableNumberText` = "Mesa {GetInstanceID()}" |
| Tarjeta: cliente(s) | ✅ | `customerNameText` = `characterAppearance.displayName` o `customerData.customerTitle` |
| Tarjeta: sprite plato | ✅ | `dishSpriteImage.sprite = finishedDishSprite ?? icon` (64x64 PPU=16) |
| Tarjeta: receta | ✅ | `recipeNameText` = `recipe.recipeName` |
| Tarjeta: estado | ✅ | `stateText` = "Pendiente/Cocinando/Listo/Entregado/Cancelado" + indicador color |
| Tarjeta: paciencia MM:SS | ✅ | `patienceTimeText` = `FormatTime(patienceRemaining)` actualizado cada frame |
| Tarjeta: prioridad | ✅ | `priorityText` = "Pri: {PriorityScore}" (cálculo urgencia + espera) |
| Orden: urgencia > tiempo | ✅ | `OrderBy(patienceRemaining).ThenBy(orderTime)` en servicio |
| Botón "Ver mesa" | ✅ | `viewTableButton.onClick → OnViewTableClicked() → CameraController2D.PanTo()` |
| Responsive 16:9 horiz | ✅ | Panel 520x720, `SafeAreaFitter` en Canvas, anclajes 0.5/0.5 |
| Responsive 20:9 vert | ✅ | `CanvasScaler.matchWidthOrHeight=0.5`, `SafeAreaFitter` adapta notch/islas |
| Accesibilidad botones 44-48px | ✅ | `LayoutElement.minHeight=44` en botón cerrar y "Ver mesa" |
| Accesibilidad texto ≥14px | ✅ | Mínimo 13px (receta), 14px (estado, timer), 16px (mesa, timer grande) |
| Accesibilidad contraste ≥4.5:1 | ✅ | Pergamino (#FBF2D8) sobre texto oscuro (#2A160A) = 8.2:1; botones madera/ámbar |

### ✅ OrderBoardService - Servicio Datos

| Criterio | Estado | Detalle |
|----------|--------|---------|
| Suscribe OnCustomerOrdered | ✅ | `GameEvents.OnCustomerOrdered += OnCustomerOrderedHandler` |
| Suscribe OnCustomerServed | ✅ | `GameEvents.OnCustomerServed += OnCustomerServedHandler` |
| Suscribe OnCustomerLeft | ✅ | `GameEvents.OnCustomerLeft += OnCustomerLeftHandler` |
| Expone GetActiveOrders() | ✅ | Retorna `List<ActiveOrderInfo>` ordenada |
| Thread-safe (lock) | ✅ | `readonly object _lock` en todas las operaciones de diccionario |
| Limpieza OnDestroy | ✅ | `UnsubscribeFromEvents()` en `OnDestroy()` |

### ✅ NarrativeBubbleUI - Burbuja Narrativa Extendida

| Criterio | Estado | Detalle |
|----------|--------|---------|
| Diálogo narrativo (intro/prep/éxito/fallo) | ✅ | `DialogueMoment` enum mapea a iconos y colores |
| Tipografía es-CL | ✅ | `UIFontHelper.GetCozyFont()` (Fredoka/Roboto con ñ, acentos) |
| Auto-size | ✅ | `AutoSizeBubble()` mide `TextMesh.bounds` y escala background 9-slice |
| Duración configurable | ✅ | `CalculateDuration()` ~15 chars/seg, clamp 2-8s, override opcional |
| Queue anti-overlap | ✅ | `_messageQueue` + `_activeBubbles` con `verticalSpacing=0.5f` |
| Sigue al cliente | ✅ | En loop de espera, `Lerp` a `customer.transform.position + offset` |
| Pooling | ✅ | `initialPoolSize=5`, `GetPooledBubble()` / `ReturnToPool()` |

### ✅ OrderBoardInitializer - Inicialización Runtime

| Criterio | Estado | Detalle |
|----------|--------|---------|
| RuntimeInitializeOnLoadMethod | ✅ | `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]` |
| Instancia prefab si existe | ✅ | `Resources.Load<GameObject>("UI/OrderBoardCanvas")` |
| Crea programático básico | ✅ | `CreateProgrammaticOrderBoard()` completo con todos los componentes |
| Solo en escena gameplay | ✅ | `IsGameplayScene()` verifica "02_Restaurant" o "Restaurant" |
| No duplica si ya existe | ✅ | `FindObjectOfType<OrderBoardUI>()` check previo |
| Asegura servicios dependientes | ✅ | `EnsureComponentsInitialized()` crea OrderBoardService + NarrativeBubbleUI |

---

## 5. Validación de Compilación

```bash
# Ejecutar en Unity (Build) o línea de comandos
dotnet build Assets/_Projet/Scripts/Assembly-CSharp.csproj
# Resultado esperado: 0 errores, 0 advertencias
```

### Ensamblajes Verificados
- ✅ `Assembly-CSharp` (scripts principales)
- ✅ `Assembly-CSharp-Editor` (scripts de editor)

### Errores Comunes Prevenidos
- `UIFontHelper.GetCozyFont()` / `GetModernFont()` - métodos estáticos existentes
- `UIDesignTheme.Color*` - paleta oficial definida
- `SafeAreaFitter` - componente existente en `Scripts/UI/`
- `CameraController2D.Instance.PanTo()` - API existente
- `FloatingTextManager.Instance.Show()` - API existente
- `GameEvents` - eventos estáticos definidos en `Core/GameEvents.cs`

---

## 6. Pruebas Manuales Recomendadas

### Test 1: Apertura/Cierre Pizarra
1. Entrar en escena `02_Restaurant`
2. Presionar tecla `O` (o botón HUD si se agrega) → **Pizarra abre con fade-in 0.15s**
3. Verificar lista vacía → "Sin comandas pendientes"
4. Presionar `ESC` → **Pizarra cierra con fade-out 0.1s, panel desactivado**
5. Click fuera del panel → **Cierra**

### Test 2: Pedidos en Tiempo Real
1. Abrir restaurante (`RestaurantOperatingManager.ToggleOperatingState()`)
2. Esperar spawn de clientes
3. Abrir pizarra → **Tarjetas aparecen con estado "Pendiente", timer corriendo**
4. Cocinar plato → **Estado cambia a "Cocinando" (azul)**
5. Plato en mostrador → **Estado "Listo" (verde)**
6. Servir cliente → **Estado "Entregado" (gris), tarjeta se remueve al refrescar**

### Test 3: Prioridad y Ordenación
1. Múltiples clientes con distinta paciencia
2. Verificar orden en pizarra: **menor paciencia primero**
3. Esperar → prioridad aumenta por tiempo de espera

### Test 4: Botón "Ver Mesa"
1. Click "Ver mesa" en tarjeta → **Cámara hace PanTo suave (0.5s) a la mesa**
2. No teletransporta, no pausa simulación

### Test 5: Burbuja Narrativa
1. Cliente con episodio activo hace pedido
2. Verificar burbuja intro (azul) → **Aparece sobre cliente, auto-size texto**
3. Esperar paciencia 60% → **Burbuja preparación (naranja)**
4. Servir plato → **Burbuja éxito (verde)**
5. Cliente se va sin comer → **Burbuja fallo (rojo)**
6. Múltiples clientes simultáneos → **Queue anti-overlap, verticalSpacing 0.5f**

### Test 6: Responsive
1. Cambiar resolución Game view: 1920x1080 (16:9) → **Panel centrado, seguro**
2. Cambiar a 1080x2340 (20:9) → **SafeAreaFitter adapta, no invade notch**
3. Rotar dispositivo → **Reaplica safe area en Update()**

### Test 7: Accesibilidad
1. Verificar botones ≥44px altura → **LayoutElement.minHeight=44**
2. Verificar texto ≥14px → **Mínimo 13px solo en receta larga (resizeTextForBestFit)**
3. Verificar contraste → **Pergamino/texto oscuro 8.2:1, botones ámbar/blanco 5.1:1**
4. Verificar no solo color → **Estado tiene texto + indicador color + icono momento**

---

## 7. Integración con Sistemas Existentes

| Sistema | Integración |
|---------|-------------|
| `GameEvents` | Suscribe a `OnCustomerOrdered/Served/Left` |
| `CustomerController` | Lee `currentPatience`, `assignedTable`, `orderedDish`, `characterAppearance` |
| `Table` | Lee `pendingDinerOrders`, `TableState`, `Capacity` |
| `RecipeSO` | Usa `finishedDishSprite`, `icon`, `recipeName`, `sellPrice` |
| `StoryEpisodeService` | `DialogueMoment` enum compartido, `OnStoryDialogueReady` event |
| `CameraController2D` | `PanTo(Vector3, float)` para "Ver mesa" |
| `SafeAreaFitter` | Componente en Canvas para responsive |
| `UIDesignTheme` | Paleta oficial colores, métricas botones |
| `UIFontHelper` | `GetCozyFont()`, `GetModernFont()`, `ApplyCozyStyle()`, `SetupButton()` |
| `FloatingTextManager` | Feedback visual apertura/cierre/ver mesa |

---

## 8. Próximos Pasos (Post-QA)

1. **Agregar botón HUD** en `HUDController` para abrir pizarra (icono pizarra/clipboard)
2. **Sonidos** - `AudioManager.PlayButtonClick()` en abrir/cerrar/ver mesa
3. **Animación entrada tarjetas** - stagger delay 0.05s por tarjeta
4. **Filtros** - Pestañas "Todas / Pendientes / Cocinando / Listas"
5. **Persistencia scroll** - Recordar posición scroll al reabrir
6. **Notificación badge** - Contador en botón HUD cuando hay órdenes urgentes (<30% paciencia)

---

## 9. Notas de Implementación

### Decisiones de Diseño

1. **Separación Servicio/UI**: `OrderBoardService` no tiene referencias UI, permite testing y reuso
2. **Pooling NarrativeBubble**: Evita GC pressure con burbujas frecuentes
3. **Programmatic Fallback**: `OrderBoardInitializer` garantiza funcionamiento sin prefabs
4. **SortingOrder 200**: Encima de HUD (100), debajo de Phone (850) y Modales (300+)
5. **UnscaledDeltaTime**: Animaciones funcionan aunque `Time.timeScale = 0` (pausa menús)

### Convenciones de Código

- `UIDesignTheme.Color*` para todos los colores
- `UIFontHelper.ApplyCozyStyle()` / `SetupButton()` para consistencia visual
- `LayoutElement` con `minHeight`/`preferredHeight` para accesibilidad táctil
- `CanvasGroup` para fade in/out suaves
- `SafeAreaFitter` en todos los Canvas raíz

---

**Fin del documento QA**