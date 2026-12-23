# Auditoría QA: Burbujas sobre Clientes (`QA_BURBUJAS_CLIENTES`)

- **Fecha**: 2026-12-22
- **Agente**: Antigravity (Gemini Hydrogen Medium)
- **Ámbito**: Burbujas sobre clientes (pedido, cuenta regresiva de paciencia, burbujas narrativas y aviso de recuperación de servicio) con cámara zoom 5 en móvil apaisado (`2400x1080`, `1280x720`) y PC (`1920x1080`), conforme a R10, R27 y R28.

## Hallazgos y Correcciones

### 1. `Assets/_Projet/Scripts/Customers/CustomerController.cs`
- **Icono del plato perdido tras diálogo narrativo (`CustomerController.cs:2494-2518`)**: `ShowNarrativeDialogue` desactivaba `orderIconRenderer.enabled = false` al iniciar, pero al finalizar restauraba `customerNameText`, `recipeNameText` y `patienceBar` sin reactivar `orderIconRenderer.enabled`, dejando la burbuja sin icono de plato durante el resto de `WaitingForFood`.
  - **Corrección**: Al finalizar `ShowNarrativeDialogue`, se restaura `orderIconRenderer.sprite = dishSprite; orderIconRenderer.enabled = dishSprite != null;` y se invoca `UpdateBubbleContentVisibility()`.
- **Orden de dibujo fijo superado por personajes/muebles en zona sur (`CustomerController.cs:537-621, 1077-1086, 2486`)**: Los `sortingOrder` de la burbuja estaban fijos en `20..26`, mientras los personajes caminando en `y < -1.5` alcanzan `sortingOrder = 40..115` (`LateUpdate`), dibujándose encima de su propia burbuja.
  - **Corrección**: Se agregó `GetBubbleBaseSortingOrder()` (`Mathf.Clamp(Mathf.Max(20, charOrder + 10), 20, 170)`) y `UpdateOrderBubbleSortingOrder()`, sincronizando todos los sub-renderers de la burbuja por encima del cliente/mobiliario y siempre por debajo de la interfaz (`Canvas >= 190`).
- **Superposición entre clientes vecinos (`CustomerController.cs:762-842`)**: Dos comensales en sillas adyacentes (`|dx| < 0.85`, `|dy| < 0.85`) colocaban sus burbujas a la misma altura, tapándose entre sí.
  - **Corrección**: Se agregó `ComputeNeighborBubbleOffset()` con registro estático `_activeBubbleCustomers` para escalonar verticalmente (`+0.65 u`) de forma determinística la burbuja del cliente vecino superpuesto.
- **Limpieza al desactivar (`CustomerController.cs:2900`)**: `OnDisable()` no ocultaba `orderBubble`/`patienceBar` ni limpiaba `isDialogueActive`.
  - **Corrección**: Se ocultan `orderBubble` y `patienceBar` y se reinicia `isDialogueActive = false` en `OnDisable()`.

### 2. `Assets/_Projet/Scripts/UI/CustomerPatienceCountdownUI.cs`
- **Desalineación de `sortingLayerID` y `sortingOrder` fijo (`CustomerPatienceCountdownUI.cs:14-19, 49-50`)**: `PatienceTimeText` fijaba `sortingOrder = 24` sin copiar `sortingLayerID` ni respetar el `sortingOrder` dinámico del cliente.
  - **Corrección**: Se agregó `SyncSorting()` invocada desde `Bind()` y `EnsureVisual()` / `CustomerController.UpdateOrderBubbleSortingOrder()`.

### 3. `Assets/_Projet/Scripts/UI/NarrativeBubbleUI.cs`
- **Burbujas flotantes al irse/reciclarse el cliente (`NarrativeBubbleUI.cs:204-292`)**: Si un cliente pasaba a inactivo/pool o era destruido mientras el mensaje estaba en cola o mostrándose, `DisplayMessage` usaba `Vector3.zero` o mantenía la burbuja flotando en escena hasta agotar la duración.
  - **Corrección**: Se aborta `DisplayMessage` antes de mostrar si `!useWorldPosition && (customer == null || !customer.gameObject.activeInHierarchy)` y se interrumpe la espera en cuanto el cliente desaparece o se desactiva.
- **Deformación de texto/icono y tamaño real en `AutoSizeBubble` (`NarrativeBubbleUI.cs:324-345, 397-398, 421`)**: Escalar `bubbleGO.transform.localScale` directamente deformaba los hijos `TextMesh` y `NarrativeIcon` de manera no uniforme, no dividía por `bgRenderer.sprite.bounds.size`, no envolvía líneas largas y no reiniciaba escala al reciclar del pool.
  - **Corrección**: Se reinicia `localScale = Vector3.one` antes de medir, se agrega `WrapTextForBubble(..., 34)`, se divide por `sprite.bounds.size`, se compensa la escala de `TextMesh` y `NarrativeIcon` con `(1/sx, 1/sy, 1)` y se deshabilita `bgRenderer` si `sprite == null`.
- **Solapamiento con `orderBubble`, mensajes duplicados y `sortingOrder` (`NarrativeBubbleUI.cs:147-166, 234-250`)**: Se deduplican mensajes idénticos activos/en cola para el mismo cliente, se eleva `targetPosition.y` por encima de `orderBubble` cuando está activo y se sincroniza `sortingOrder` (`30..175`) con `customer.characterRenderer`.

### 4. `Assets/_Projet/Scripts/UI/ServiceRecoveryPresenter.cs`
- **Inyección de `SafeAreaFitter` en Canvas raíz compartido (`ServiceRecoveryPresenter.cs:136-143`)**: `ApplySafeArea()` añadía `SafeAreaFitter` al `Canvas` padre en lugar de `panelRoot`, pudiendo alterar otros elementos del HUD.
  - **Corrección**: Se aplica solo sobre `panelRoot` (si no posee `Canvas`).
- **Coordenada de UI usada como coordenada de mundo (`ServiceRecoveryPresenter.cs:232, 445`)**: `ShowRecoveryOptions` y `ExecuteBuyFromSupplier` pasaban `transform.position` / `Vector3.up * 2f` a `FloatingTextManager.Instance.Show`.
  - **Corrección**: Se usa `_currentCustomer.transform.position + Vector3.up * 1.5f`.
- **Panel abierto tras salida del cliente y raycasts en `Awake` (`ServiceRecoveryPresenter.cs:81-125`)**: `Awake()` no limpiaba `blocksRaycasts`/`interactable` ni `Update()` cerraba el modal si el cliente pasaba a `Leaving` o inactivo.
  - **Corrección**: Se desactivan raycasts en `Awake()`, se protege `panelRoot != null` en `Update()` y se cierra automáticamente si el cliente se va o queda inactivo.

## Pruebas Agregadas
- `Assets/_Projet/Scripts/Core/Editor/QaBurbujasClientesEditModeTests.cs` (`[Category("VDC_QA_BURBUJAS_CLIENTES")]`): 6 pruebas EditMode cubriendo `sortingOrder` sobre cliente/muebles y bajo UI, restauración de icono tras diálogo narrativo, des-solapamiento de clientes vecinos, ocultamiento al desactivar y no duplicación, descarte de `NarrativeBubbleUI` para clientes inactivos sin deformación de texto, y cierre de `ServiceRecoveryPresenter` al irse el cliente junto a tamaños responsivos en `2400x1080`, `1280x720` y `1920x1080`.
- **Estado de ejecución**: `NOT_RUN` (prohibición explícita de ejecutar Unity en esta sesión).
