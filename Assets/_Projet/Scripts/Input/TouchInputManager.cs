using UnityEngine;
using UnityEngine.EventSystems;
using VillaDelChef.Building;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Farming;
using VillaDelChef.Interaction;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.UI;

namespace VillaDelChef.PlayerInput
{
    // Leer el estado de los punteros una vez procesado el EventSystem.
    [DefaultExecutionOrder(10)]
    public class TouchInputManager : MonoBehaviour
    {
        public static TouchInputManager Instance { get; private set; }

        [Header("Interaction Settings")]
        public float tapThreshold = 0.25f;
        public float dragThreshold = 12f; // pixels
        public float longPressDuration = 0.6f;
        [Header("Pinch Zoom Settings")]
        public float pinchZoomSensitivity = 0.05f;

        private Vector2 touchStartPos;
        private float touchStartTime;
        private bool isDragging = false;
        private bool isLongPressTriggered = false;
        private bool singleTouchActive;
        private bool pinchBlocked;
        private bool mousePressConsumed;
        private readonly System.Collections.Generic.List<RaycastResult> uiHits = new System.Collections.Generic.List<RaycastResult>();
        private float prevNewInputPinchDistance = -1f;
        private bool touchStartedOnUI = false;
        private bool touchStartedOnDraggedFurniture = false;
        private bool mouseStartedOnUI = false;

        /// <summary>Indica si el toque actual se originó sobre un elemento de interfaz (R32).</summary>
        public bool TouchStartedOnUI => touchStartedOnUI;

        // PC Right/Middle mouse pan state
        private Vector2 mousePanStartPos;
        private bool isMousePanDragging = false;

        private Camera mainCamera;
        private bool isLegacyInputAvailable = true;
        private GameObject _cachedGhostPreview;
        private readonly System.Collections.Generic.List<SpriteRenderer> _cachedGhostRenderers = new System.Collections.Generic.List<SpriteRenderer>(8);

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
                return;
            }
            mainCamera = VillaDelChef.Core.MainCameraCache.Get();

            try
            {
                int _ = Input.touchCount;
                isLegacyInputAvailable = true;
            }
            catch (System.InvalidOperationException)
            {
                isLegacyInputAvailable = false;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private bool IsTouchOverUI(int touchId, Vector2 position, bool checkPosition)
        {
            var events = EventSystem.current;
            if (events == null) return false;
            if (events.IsPointerOverGameObject(touchId)) return true;
            // Al soltar, el módulo puede haber descartado ya el puntero.
            if (!checkPosition) return false;
            events.RaycastAll(new PointerEventData(events) { position = position, pointerId = touchId }, uiHits);
            foreach (var hit in uiHits)
                if (hit.module is UnityEngine.UI.GraphicRaycaster) return true;
            return false;
        }

        private void ResetInputOnFocusLoss()
        {
            CancelTouch();
            pinchBlocked = false;
            isMousePanDragging = false;
            mouseStartedOnUI = false;
            // Ignorar el arrastre o la suelta residual hasta el siguiente clic.
            mousePressConsumed = true;
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) ResetInputOnFocusLoss();
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus) ResetInputOnFocusLoss();
        }

        private void CancelTouch()
        {
            singleTouchActive = false;
            touchStartedOnUI = touchStartedOnDraggedFurniture = false;
            isDragging = isLongPressTriggered = false;
            prevNewInputPinchDistance = -1f;
        }

        private static bool IsWorldGestureBlocked()
        {
            return UIInputFocusGuard.IsTextInputFocused ||
                   UIInputFocusGuard.KitchenBlocksInput ||
                   UIInputFocusGuard.IsPhoneBlockingWorld ||
                   UIInputFocusGuard.IsModalBlockingWorld;
        }

        private bool IsTouchOverDraggedFurniture(Vector2 screenPos)
        {
            if (mainCamera == null) return false;
            var build = BuildManager.Instance;
            if (build == null || !build.isBuildMode || build.selectedFurniture == null) return false;

            Vector3 worldPos = mainCamera.ScreenToWorldPoint(screenPos);
            worldPos.z = 0f;

            const float pad = 0.25f;
            if (build.ghostPreviewInstance != null)
            {
                if (_cachedGhostPreview != build.ghostPreviewInstance)
                {
                    _cachedGhostPreview = build.ghostPreviewInstance;
                    _cachedGhostRenderers.Clear();
                    _cachedGhostPreview.GetComponentsInChildren(false, _cachedGhostRenderers);
                }
                for (int i = 0; i < _cachedGhostRenderers.Count; i++)
                {
                    var sr = _cachedGhostRenderers[i];
                    if (sr == null || !sr.enabled) continue;
                    Bounds b = sr.bounds;
                    if (worldPos.x >= b.min.x - pad && worldPos.x <= b.max.x + pad &&
                        worldPos.y >= b.min.y - pad && worldPos.y <= b.max.y + pad)
                    {
                        return true;
                    }
                }

                Vector3 gp = build.ghostPreviewInstance.transform.position;
                if (Mathf.Abs(worldPos.x - gp.x) <= 0.75f && Mathf.Abs(worldPos.y - gp.y) <= 0.75f)
                {
                    return true;
                }
            }
            else if (_cachedGhostPreview != null)
            {
                _cachedGhostPreview = null;
                _cachedGhostRenderers.Clear();
            }

            return false;
        }

        private void Update()
        {
            if (mainCamera == null) mainCamera = VillaDelChef.Core.MainCameraCache.Get();
            if (mainCamera == null) return;

#if ENABLE_INPUT_SYSTEM
            if (!isLegacyInputAvailable)
            {
                HandleNewInputSystem();
                return;
            }
#endif

            // Handle touch on mobile
            if (Input.touchCount > 0)
            {
                HandleTouches();
            }
            // Handle mouse on desktop / editor
            else
            {
                if (singleTouchActive || pinchBlocked) CancelTouch();
                pinchBlocked = false;
                if (Application.isMobilePlatform && !Input.mousePresent) return;
                HandleMouseInput();
            }
        }

#if ENABLE_INPUT_SYSTEM
        private void HandleNewInputSystem()
        {
            var touch = UnityEngine.InputSystem.Touchscreen.current;
            var mouse = UnityEngine.InputSystem.Mouse.current;

            UnityEngine.InputSystem.Controls.TouchControl active0 = null;
            UnityEngine.InputSystem.Controls.TouchControl active1 = null;
            int pressedCount = 0;
            if (touch != null)
            {
                for (int i = 0; i < touch.touches.Count; i++)
                {
                    var tc = touch.touches[i];
                    if (tc.press.isPressed)
                    {
                        if (pressedCount == 0) active0 = tc;
                        else if (pressedCount == 1) active1 = tc;
                        pressedCount++;
                    }
                    else if (tc.press.wasReleasedThisFrame && active0 == null)
                    {
                        active0 = tc;
                    }
                }
            }

            if (active0 == null)
            {
                if (singleTouchActive || prevNewInputPinchDistance > 0f) CancelTouch();
                pinchBlocked = false;
            }
            if (active0 != null)
            {
                // UAT-003: No procesar gestos en el mundo ni zoom si la UI del teléfono o foco bloquea el input
                if (IsWorldGestureBlocked())
                {
                    CancelTouch();
                    pinchBlocked = true;
                    return;
                }

                if (pressedCount >= 2)
                {
                    var first = active0.position.ReadValue();
                    var second = active1.position.ReadValue();
                    pinchBlocked |= touchStartedOnUI || touchStartedOnDraggedFurniture || pressedCount > 2 ||
                        IsTouchOverUI(active0.touchId.ReadValue(), first, active0.press.wasPressedThisFrame) ||
                        IsTouchOverUI(active1.touchId.ReadValue(), second, active1.press.wasPressedThisFrame) ||
                        (active0.press.wasPressedThisFrame && IsTouchOverDraggedFurniture(first)) ||
                        (active1.press.wasPressedThisFrame && IsTouchOverDraggedFurniture(second));
                    singleTouchActive = false;
                    if (pinchBlocked)
                    {
                        prevNewInputPinchDistance = -1f;
                        return;
                    }

                    float distance = Vector2.Distance(first, second);
                    if (prevNewInputPinchDistance > 0f && CameraController2D.Instance != null)
                        CameraController2D.Instance.Zoom((distance - prevNewInputPinchDistance) * pinchZoomSensitivity);
                    prevNewInputPinchDistance = distance;
                    return;
                }

                prevNewInputPinchDistance = -1f;
                var pos = active0.position.ReadValue();
                var phase = active0.phase.ReadValue() switch
                {
                    UnityEngine.InputSystem.TouchPhase.Began => TouchPhase.Began,
                    UnityEngine.InputSystem.TouchPhase.Moved => TouchPhase.Moved,
                    UnityEngine.InputSystem.TouchPhase.Stationary => TouchPhase.Stationary,
                    UnityEngine.InputSystem.TouchPhase.Ended => TouchPhase.Ended,
                    _ => TouchPhase.Canceled
                };
                ProcessSingleTouch(phase, pos, active0.delta.ReadValue(),
                    IsTouchOverUI(active0.touchId.ReadValue(), pos, phase == TouchPhase.Began || phase == TouchPhase.Ended));
            }
            else if (mouse != null)
            {
                if (IsWorldGestureBlocked())
                {
                    mousePressConsumed = true;
                    isMousePanDragging = false;
                    isDragging = false;
                    return;
                }
                // La rueda tiene un único dueño: CameraController2D.HandleMouseWheelZoom().
                // Aquí solo se conserva el paneo táctil/ratón para no aplicar el zoom dos veces
                // ni antes de comprobar si el puntero está sobre una UI.
                Vector2 mousePos = mouse.position.ReadValue();

                bool pointerOverUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

                // Manejo de arrastre de cámara con botón derecho o botón central (rueda)
                bool isRightPan = mouse.rightButton.isPressed && (BuildManager.Instance == null || !BuildManager.Instance.isBuildMode);
                bool isMiddlePan = mouse.middleButton.isPressed;

                if (mouse.rightButton.wasPressedThisFrame || mouse.middleButton.wasPressedThisFrame)
                {
                    if (!pointerOverUI && (isRightPan || isMiddlePan))
                    {
                        mousePanStartPos = mousePos;
                        isMousePanDragging = true;
                    }
                    else
                    {
                        isMousePanDragging = false;
                    }
                }
                else if (isMousePanDragging && (isRightPan || isMiddlePan))
                {
                    Vector3 delta = mainCamera.ScreenToViewportPoint(mousePos - mousePanStartPos);
                    Vector3 move = new Vector3(delta.x * 14f, delta.y * 14f, 0f);
                    if (CameraController2D.Instance is var cameraController2DRef3 && cameraController2DRef3 != null) cameraController2DRef3.Pan(move);
                    mousePanStartPos = mousePos;
                }
                else if (mouse.rightButton.wasReleasedThisFrame || mouse.middleButton.wasReleasedThisFrame)
                {
                    isMousePanDragging = false;
                }

                if (mouse.leftButton.wasPressedThisFrame) mousePressConsumed = false;
                if (mousePressConsumed && (mouse.leftButton.isPressed || mouse.leftButton.wasReleasedThisFrame)) return;
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    mouseStartedOnUI = pointerOverUI;
                    if (mouseStartedOnUI)
                    {
                        isDragging = false;
                        isLongPressTriggered = false;
                        return;
                    }
                }
                else if (mouse.leftButton.wasReleasedThisFrame && mouseStartedOnUI)
                {
                    mouseStartedOnUI = false;
                    isDragging = false;
                    isLongPressTriggered = false;
                    return;
                }

                if (mouseStartedOnUI || pointerOverUI)
                {
                    return;
                }

                if (BuildManager.Instance != null && BuildManager.Instance.isBuildMode && BuildManager.Instance.selectedFurniture != null)
                {
                    Vector3 mouseWorld = mainCamera.ScreenToWorldPoint(mousePos);
                    mouseWorld.z = 0f;
                    BuildManager.Instance.UpdateHoverPosition(mouseWorld);

                    if (mouse.leftButton.wasPressedThisFrame)
                    {
                        mousePressConsumed = true;
                        BuildManager.Instance.TryPlaceObject();
                        return;
                    }
                    if (mouse.rightButton.wasPressedThisFrame)
                    {
                        BuildManager.Instance.RotateSelection();
                        return;
                    }
                }

                if (mouse.leftButton.wasPressedThisFrame)
                {
                    touchStartPos = mousePos;
                    touchStartTime = Time.time;
                    isDragging = false;
                    isLongPressTriggered = false;
                }
                else if (mouse.leftButton.isPressed)
                {
                    float dist = Vector2.Distance(mousePos, touchStartPos);
                    if (dist > dragThreshold)
                    {
                        isDragging = true;
                        Vector3 delta = mainCamera.ScreenToViewportPoint(mousePos - touchStartPos);
                        Vector3 move = new Vector3(delta.x * 12f, delta.y * 12f, 0f);
                        if (CameraController2D.Instance is var cameraController2DRef4 && cameraController2DRef4 != null) cameraController2DRef4.Pan(move);
                        touchStartPos = mousePos;
                    }
                }
                else if (mouse.leftButton.wasReleasedThisFrame)
                {
                    // En PC con ratón, un clic izquierdo sin arrastrar debe registrar siempre la interacción
                    if (!isDragging)
                    {
                        HandleTap(mousePos);
                    }
                    isDragging = false;
                }
            }
        }
#endif

        private void HandleTouches()
        {
            if (IsWorldGestureBlocked())
            {
                CancelTouch();
                pinchBlocked = true;
                return;
            }

            Touch first = Input.GetTouch(0);
            bool overUI = IsTouchOverUI(first.fingerId, first.position,
                first.phase == TouchPhase.Began || first.phase == TouchPhase.Ended);
            if (Input.touchCount >= 2)
            {
                Touch second = Input.GetTouch(1);
                pinchBlocked |= touchStartedOnUI || touchStartedOnDraggedFurniture || Input.touchCount > 2 || overUI ||
                    IsTouchOverUI(second.fingerId, second.position, second.phase == TouchPhase.Began) ||
                    (first.phase == TouchPhase.Began && IsTouchOverDraggedFurniture(first.position)) ||
                    (second.phase == TouchPhase.Began && IsTouchOverDraggedFurniture(second.position));
                singleTouchActive = false;
                if (pinchBlocked || first.phase >= TouchPhase.Ended || second.phase >= TouchPhase.Ended) return;
                if (first.phase == TouchPhase.Began || second.phase == TouchPhase.Began) return;

                float previous = Vector2.Distance(first.position - first.deltaPosition, second.position - second.deltaPosition);
                float current = Vector2.Distance(first.position, second.position);
                if (CameraController2D.Instance != null) CameraController2D.Instance.Zoom((current - previous) * 0.1f);
                return;
            }

            ProcessSingleTouch(first.phase, first.position, first.deltaPosition, overUI);
        }

        public void ProcessSingleTouch(TouchPhase phase, Vector2 position, Vector2 deltaPosition, bool isOverUI)
        {
            if (mainCamera == null) mainCamera = VillaDelChef.Core.MainCameraCache.Get();
            if (phase == TouchPhase.Began)
            {
                CancelTouch();
                pinchBlocked = false;
                singleTouchActive = true;
                touchStartedOnUI = isOverUI;
                touchStartedOnDraggedFurniture = !isOverUI && IsTouchOverDraggedFurniture(position);
                touchStartPos = position;
                touchStartTime = Time.unscaledTime;
                return;
            }

            // Nunca heredar el fin de otro dedo, un pellizco o un gesto interrumpido.
            if (!singleTouchActive || touchStartedOnUI || isOverUI || phase == TouchPhase.Canceled)
            {
                if (phase == TouchPhase.Ended || phase == TouchPhase.Canceled) CancelTouch();
                else if (isOverUI)
                {
                    pinchBlocked = true;
                    singleTouchActive = false;
                }
                return;
            }

            float elapsed = Time.unscaledTime - touchStartTime;
            if (Vector2.Distance(position, touchStartPos) > dragThreshold) isDragging = true;
            var build = BuildManager.Instance;
            bool hasSelection = build != null && build.isBuildMode && build.selectedFurniture != null;
            if (phase == TouchPhase.Ended)
            {
                bool placeDrag = isDragging && touchStartedOnDraggedFurniture && hasSelection;
                bool tap = !isDragging && !isLongPressTriggered && elapsed <= tapThreshold;
                CancelTouch();
                if (mainCamera != null && (placeDrag || tap)) HandleTap(position);
                return;
            }

            if (mainCamera == null) return;
            if (isDragging && phase == TouchPhase.Moved)
            {
                Vector3 world = mainCamera.ScreenToWorldPoint(position);
                if (touchStartedOnDraggedFurniture && hasSelection)
                {
                    world.z = 0f;
                    build.UpdateHoverPosition(world);
                }
                else if (CameraController2D.Instance != null)
                {
                    CameraController2D.Instance.Pan(world - mainCamera.ScreenToWorldPoint(position - deltaPosition));
                }
            }
            else if (!hasSelection && !isDragging && !isLongPressTriggered && elapsed >= longPressDuration)
            {
                isLongPressTriggered = true;
                HandleLongPress(position);
                touchStartedOnDraggedFurniture = IsTouchOverDraggedFurniture(position);
            }
        }

        private void HandleMouseInput()
        {
            if (IsWorldGestureBlocked())
            {
                mousePressConsumed = true;
                isMousePanDragging = false;
                isDragging = false;
                return;
            }
            // La rueda la procesa únicamente CameraController2D para evitar doble zoom
            // y para respetar la guarda de UI antes de modificar la cámara.
            bool pointerOverUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

            // Manejo de paneo de cámara con botón derecho o botón central (rueda)
            bool isRightPan = Input.GetMouseButton(1) && (BuildManager.Instance == null || !BuildManager.Instance.isBuildMode);
            bool isMiddlePan = Input.GetMouseButton(2);

            if (Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2))
            {
                if (!pointerOverUI && (isRightPan || isMiddlePan))
                {
                    mousePanStartPos = Input.mousePosition;
                    isMousePanDragging = true;
                }
                else
                {
                    isMousePanDragging = false;
                }
            }
            else if (isMousePanDragging && (isRightPan || isMiddlePan))
            {
                Vector3 delta = mainCamera.ScreenToViewportPoint((Vector2)Input.mousePosition - mousePanStartPos);
                Vector3 move = new Vector3(delta.x * 14f, delta.y * 14f, 0f);
                if (CameraController2D.Instance is var cameraController2DRef && cameraController2DRef != null) cameraController2DRef.Pan(move);
                mousePanStartPos = Input.mousePosition;
            }
            else if (Input.GetMouseButtonUp(1) || Input.GetMouseButtonUp(2))
            {
                isMousePanDragging = false;
            }

            if (Input.GetMouseButtonDown(0)) mousePressConsumed = false;
            if (mousePressConsumed && (Input.GetMouseButton(0) || Input.GetMouseButtonUp(0))) return;
            if (Input.GetMouseButtonDown(0))
            {
                mouseStartedOnUI = pointerOverUI;
                if (mouseStartedOnUI)
                {
                    isDragging = false;
                    isLongPressTriggered = false;
                    return;
                }
            }
            else if (Input.GetMouseButtonUp(0) && mouseStartedOnUI)
            {
                mouseStartedOnUI = false;
                isDragging = false;
                isLongPressTriggered = false;
                return;
            }

            if (mouseStartedOnUI || pointerOverUI)
            {
                return;
            }

            // Actualizar hover en modo construcción
            if (BuildManager.Instance != null && BuildManager.Instance.isBuildMode && BuildManager.Instance.selectedFurniture != null)
            {
                Vector3 mouseWorld = mainCamera.ScreenToWorldPoint(Input.mousePosition);
                mouseWorld.z = 0f;
                BuildManager.Instance.UpdateHoverPosition(mouseWorld);

                if (Input.GetMouseButtonDown(0))
                {
                    mousePressConsumed = true;
                    BuildManager.Instance.TryPlaceObject();
                    return;
                }
                if (Input.GetMouseButtonDown(1))
                {
                    BuildManager.Instance.RotateSelection();
                    return;
                }
            }

            // Clic izquierdo / arrastre normal
            if (Input.GetMouseButtonDown(0))
            {
                touchStartPos = Input.mousePosition;
                touchStartTime = Time.time;
                isDragging = false;
                isLongPressTriggered = false;
            }
            else if (Input.GetMouseButton(0))
            {
                float dist = Vector2.Distance(Input.mousePosition, touchStartPos);
                if (dist > dragThreshold)
                {
                    isDragging = true;
                    Vector3 delta = mainCamera.ScreenToViewportPoint((Vector2)Input.mousePosition - touchStartPos);
                    Vector3 move = new Vector3(delta.x * 12f, delta.y * 12f, 0f);
                    if (CameraController2D.Instance is var cameraController2DRef2 && cameraController2DRef2 != null) cameraController2DRef2.Pan(move);
                    touchStartPos = Input.mousePosition;
                }
                else if (!isDragging && !isLongPressTriggered && (Time.time - touchStartTime >= longPressDuration))
                {
                    isLongPressTriggered = true;
                    HandleLongPress(Input.mousePosition);
                    mousePressConsumed = BuildManager.Instance != null && BuildManager.Instance.HasSelection;
                }
            }
            else if (Input.GetMouseButtonUp(0))
            {
                // En PC con ratón, un clic izquierdo sin arrastrar debe registrar siempre la interacción
                if (!isDragging)
                {
                    HandleTap(Input.mousePosition);
                }
                isDragging = false;
            }
        }

        private static readonly Collider2D[] _pickKitchenBuffer = new Collider2D[24];

        // A worktop and its appliances overlap in 2D. Prefer the mounted appliance at the tap,
        // then the nearest eligible object, instead of relying on physics enumeration order.
        private static Collider2D PickKitchenCollider(Vector2 point,float assistRadius,bool building)
        {
            int count=Physics2D.OverlapPoint(point,ContactFilter2D.noFilter,_pickKitchenBuffer);
            if(count==0)count=Physics2D.OverlapCircle(point,assistRadius,ContactFilter2D.noFilter,_pickKitchenBuffer);
            Collider2D best=null;float bestScore=float.NegativeInfinity;
            Collider2D bestHelper=null;float bestHelperScore=float.NegativeInfinity;
            bool hasActionableCustomerOrTable=false;
            for(int i=0;i<count;i++)
            {
                var hit=_pickKitchenBuffer[i];
                if(hit==null)continue;var obj=hit.GetComponentInParent<GridObject>();
                if(!building&&hit.GetComponentInParent<VillaDelChef.NPC.StorefrontCollisionSegment>()!=null)continue;
                var actor=hit.GetComponentInParent<KitchenActor>();
                if(building&&(obj==null||!obj.playerMovable))continue;
                var customer=hit.GetComponentInParent<VillaDelChef.Customers.CustomerController>();
                var table=hit.GetComponentInParent<Table>();
                bool actionableCustomer=!building&&customer!=null&&customer.CanInteract;
                bool actionableTable=!building&&table!=null&&(table.tableState==TableState.Dirty||table.needsCleaning||table.HasPendingOrderToTake||table.HasUnservedOrders());
                if(actionableCustomer||actionableTable) hasActionableCustomerOrTable=true;
                bool isHelperActor=!building&&actor!=null&&actor.IsHelper;
                float priority=!building&&actor!=null?100:!building&&customer!=null?95:obj!=null&&obj.SurfaceHost!=null?90:obj is KitchenWorkSurface?10:30;
                float score=priority-Vector2.SqrMagnitude((Vector2)hit.bounds.center-point);
                if(isHelperActor)
                {
                    if(score>bestHelperScore){bestHelper=hit;bestHelperScore=score;}
                    continue;
                }
                if(score>bestScore){best=hit;bestScore=score;}
            }
            // El ayudante no debe robar el toque a una mesa/cliente con acción contextual;
            // solo se prioriza si no hay mesa/cliente accionable bajo el punto.
            if(bestHelper!=null && (!hasActionableCustomerOrTable || best==null))
            {
                if(best==null || bestHelperScore>bestScore){best=bestHelper;bestScore=bestHelperScore;}
            }
            return best;
        }
        private void HandleTap(Vector2 screenPos)
        {
            if (IsWorldGestureBlocked()) return;
            Vector3 worldPos = mainCamera.ScreenToWorldPoint(screenPos);
            Vector2 worldPos2D = new Vector2(worldPos.x, worldPos.y);

            // 1. Si está en modo construcción
            if (BuildManager.Instance != null && BuildManager.Instance.isBuildMode)
            {
                if (BuildManager.Instance.selectedFurniture != null)
                {
                    BuildManager.Instance.UpdateHoverPosition(worldPos);
                    BuildManager.Instance.TryPlaceObject();
                    return;
                }

                Collider2D targetCol = PickKitchenCollider(worldPos2D,0.4f,true);
                if (targetCol != null)
                {
                    GridObject gridObj = targetCol.GetComponentInParent<GridObject>();
                    if (gridObj != null && gridObj.playerMovable && gridObj.furnitureData != null)
                    {
                        BuildManager.Instance.StartMovingObject(gridObj);
                        if (BuildManager.Instance.selectedFurniture != null)
                            BuildManager.Instance.UpdateHoverPosition(worldPos);
                        return;
                    }
                }
                return;
            }

            // 2. Detección de objetos interactivos con raycast directo y fallback de círculo de asistencia
            Collider2D col = PickKitchenCollider(worldPos2D,0.45f,false);

            if (col != null)
            {
                var kitchenActor = col.GetComponentInParent<KitchenActor>();
                if (kitchenActor != null) { kitchenActor.Select(); return; }

                // Detección polimórfica de IInteractable (Estaciones, Parcelas, Puestos comerciales, Mostrador, etc.)
                IInteractable interactable = col.GetComponentInParent<IInteractable>();
                if (interactable != null)
                {
                    // Si el usuario presiona a un cliente o mesa, marcar el foco del jugador de inmediato
                    if (interactable is CustomerController custInteract)
                    {
                        custInteract.SetPlayerFocus(20f);
                    }
                    else if (interactable is Table tableInteract)
                    {
                        tableInteract.SetPlayerFocus(20f);
                    }

                    if (interactable.CanInteract)
                    {
                        // H-16: una estación en preparación no abre su panel desde OnInteract; reabrirlo aquí.
                        if (!CookStationUI.TryReopenPreparation(interactable as CookingStation)) interactable.Interact();
                    }
                    else
                    {
                        var building = col.GetComponentInParent<VillaDelChef.NPC.VendorBuilding>();
                        if (building != null)
                        {
                            building.ShowLockedFeedback();
                        }
                    }
                    return;
                }

                // Detección especial de mesas sucias para limpieza rápida con el ratón
                var table = col.GetComponentInParent<Table>();
                if (table != null && table.tableState == TableState.Dirty)
                {
                    table.FinishCleaning();
                    if (VillaDelChef.UI.FloatingTextManager.Instance is var floatingTextManagerRef && floatingTextManagerRef != null) floatingTextManagerRef.Show("✨ ¡Mesa limpia!", table.transform.position + Vector3.up * 0.5f, Color.green);
                    if (AudioManager.Instance is var audioManagerRef && audioManagerRef != null) audioManagerRef.PlayCoin();
                    return;
                }
            }
        }

        public void RotateBuildSelection()
        {
            if (BuildManager.Instance is var buildManagerRef && buildManagerRef != null) buildManagerRef.RotateSelection();
        }

        private void HandleLongPress(Vector2 screenPos)
        {
            Vector3 worldPos = mainCamera.ScreenToWorldPoint(screenPos);
            Vector2 worldPos2D = new Vector2(worldPos.x, worldPos.y);

            Collider2D col = PickKitchenCollider(worldPos2D,0.4f,true);
            if (col != null)
            {
                GridObject gridObj = col.GetComponentInParent<GridObject>();
                if (gridObj != null && gridObj.playerMovable && gridObj.furnitureData != null)
                {
                    if (BuildManager.Instance != null)
                    {
                        BuildManager.Instance.StartMovingObject(gridObj);
                        if (BuildManager.Instance.selectedFurniture != null)
                            BuildManager.Instance.UpdateHoverPosition(worldPos);
                    }
                }
            }
        }
    }
}

