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
        private bool wasPinching = false;
        private float prevNewInputPinchDistance = -1f;
        private bool touchStartedOnUI = false;
        private bool mouseStartedOnUI = false;

        /// <summary>Indica si el toque actual se originó sobre un elemento de interfaz (R32).</summary>
        public bool TouchStartedOnUI => touchStartedOnUI;

        // PC Right/Middle mouse pan state
        private Vector2 mousePanStartPos;
        private bool isMousePanDragging = false;

        private Camera mainCamera;
        private bool isLegacyInputAvailable = true;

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

        private static bool IsTouchOverUI(int touchId)
        {
            if (EventSystem.current == null) return false;
            return EventSystem.current.IsPointerOverGameObject(touchId) ||
                   EventSystem.current.IsPointerOverGameObject();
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
                HandleMouseInput();
            }
        }

#if ENABLE_INPUT_SYSTEM
        private void HandleNewInputSystem()
        {
            var touch = UnityEngine.InputSystem.Touchscreen.current;
            var mouse = UnityEngine.InputSystem.Mouse.current;

            if (touch != null && touch.touches.Count > 0)
            {
                // UAT-003: No procesar gestos en el mundo ni zoom si la UI del teléfono bloquea el input
                if (PhoneUIController.Instance != null && PhoneUIController.Instance.BlocksWorldInput)
                {
                    wasPinching = false;
                    isDragging = false;
                    prevNewInputPinchDistance = -1f;
                    return;
                }
                // Pinch to zoom with 2 fingers (R32: no hacer zoom si algún toque comenzó sobre UI)
                if (touch.touches.Count >= 2 && touch.touches[0].press.isPressed && touch.touches[1].press.isPressed)
                {
                    if (touchStartedOnUI ||
                        IsTouchOverUI(touch.touches[0].touchId.ReadValue()) ||
                        IsTouchOverUI(touch.touches[1].touchId.ReadValue()))
                    {
                        prevNewInputPinchDistance = -1f;
                        return;
                    }
                    wasPinching = true;
                    Vector2 p0 = touch.touches[0].position.ReadValue();
                    Vector2 p1 = touch.touches[1].position.ReadValue();
                    float currentDist = Vector2.Distance(p0, p1);

                    if (prevNewInputPinchDistance > 0f)
                    {
                        float deltaDist = currentDist - prevNewInputPinchDistance;
                        CameraController2D.Instance?.Zoom(deltaDist * pinchZoomSensitivity);
                    }
                    prevNewInputPinchDistance = currentDist;
                    isDragging = true;
                    return;
                }
                else
                {
                    prevNewInputPinchDistance = -1f;
                }

                var t0 = touch.touches[0];
                int t0Id = t0.touchId.ReadValue();
                Vector2 pos = t0.position.ReadValue();

                if (t0.press.wasPressedThisFrame)
                {
                    if (IsTouchOverUI(t0Id))
                    {
                        touchStartedOnUI = true;
                        isDragging = false;
                        isLongPressTriggered = false;
                        return;
                    }
                    else
                    {
                        touchStartedOnUI = false;
                        touchStartPos = pos;
                        touchStartTime = Time.time;
                        isDragging = false;
                        isLongPressTriggered = false;
                    }
                }
                else if (t0.press.isPressed)
                {
                    if (touchStartedOnUI || IsTouchOverUI(t0Id))
                    {
                        return;
                    }

                    if (!isDragging)
                    {
                        float dist = Vector2.Distance(pos, touchStartPos);
                        if (dist > dragThreshold)
                        {
                            isDragging = true;
                        }
                        else if (!isLongPressTriggered && (Time.time - touchStartTime >= longPressDuration))
                        {
                            isLongPressTriggered = true;
                            HandleLongPress(pos);
                        }
                    }

                    if (isDragging)
                    {
                        if (BuildManager.Instance != null && BuildManager.Instance.isBuildMode && BuildManager.Instance.selectedFurniture != null)
                        {
                            Vector3 worldPos = mainCamera.ScreenToWorldPoint(pos);
                            worldPos.z = 0f;
                            BuildManager.Instance.UpdateHoverPosition(worldPos);
                        }
                        else
                        {
                            Vector3 delta = mainCamera.ScreenToViewportPoint(pos - touchStartPos);
                            Vector3 move = new Vector3(delta.x * 12f, delta.y * 12f, 0f);
                            CameraController2D.Instance?.Pan(move);
                            touchStartPos = pos;
                        }
                    }
                }
                else if (t0.press.wasReleasedThisFrame)
                {
                    if (touchStartedOnUI)
                    {
                        touchStartedOnUI = false;
                        isDragging = false;
                        isLongPressTriggered = false;
                        wasPinching = false;
                        prevNewInputPinchDistance = -1f;
                        return;
                    }

                    if (BuildManager.Instance != null && BuildManager.Instance.isBuildMode && BuildManager.Instance.selectedFurniture != null)
                    {
                        Vector3 worldPos = mainCamera.ScreenToWorldPoint(pos);
                        worldPos.z = 0f;
                        BuildManager.Instance.UpdateHoverPosition(worldPos);
                        BuildManager.Instance.TryPlaceObject();
                    }
                    else if (!isDragging && !isLongPressTriggered && !wasPinching && (Time.time - touchStartTime <= tapThreshold))
                    {
                        if (!IsTouchOverUI(t0Id))
                        {
                            HandleTap(pos);
                        }
                    }
                    isDragging = false;
                    isLongPressTriggered = false;
                    wasPinching = false;
                    prevNewInputPinchDistance = -1f;
                }
            }
            else if (mouse != null)
            {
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
                    CameraController2D.Instance?.Pan(move);
                    mousePanStartPos = mousePos;
                }
                else if (mouse.rightButton.wasReleasedThisFrame || mouse.middleButton.wasReleasedThisFrame)
                {
                    isMousePanDragging = false;
                }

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
                        CameraController2D.Instance?.Pan(move);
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
            // UAT-003: No procesar gestos en el mundo ni zoom si la UI del teléfono bloquea el input
            if (PhoneUIController.Instance != null && PhoneUIController.Instance.BlocksWorldInput)
            {
                wasPinching = false;
                isDragging = false;
                return;
            }

            // Pinch to zoom with 2 fingers (R32: bloquear si el toque inició o cae sobre UI)
            if (Input.touchCount >= 2)
            {
                Touch touch0 = Input.GetTouch(0);
                Touch touch1 = Input.GetTouch(1);
                if (touchStartedOnUI || IsTouchOverUI(touch0.fingerId) || IsTouchOverUI(touch1.fingerId))
                {
                    return;
                }

                wasPinching = true;

                Vector2 prevPos0 = touch0.position - touch0.deltaPosition;
                Vector2 prevPos1 = touch1.position - touch1.deltaPosition;

                float prevMagnitude = (prevPos0 - prevPos1).magnitude;
                float currentMagnitude = (touch0.position - touch1.position).magnitude;
                float deltaMagnitude = currentMagnitude - prevMagnitude;

                CameraController2D.Instance?.Zoom(deltaMagnitude * 0.1f);
                return;
            }

            if (Input.touchCount == 0)
            {
                wasPinching = false;
                return;
            }

            // Single finger gesture
            Touch touch = Input.GetTouch(0);

            if (wasPinching)
            {
                if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                {
                    wasPinching = false;
                }
                return;
            }

            ProcessSingleTouch(touch.phase, touch.position, touch.deltaPosition, IsTouchOverUI(touch.fingerId));
        }

        /// <summary>
        /// Procesa un toque individual aplicando la salvaguarda táctil R32: si el toque
        /// comenzó sobre la UI, jamás desplaza la cámara aunque el dedo salga de la UI.
        /// </summary>
        public void ProcessSingleTouch(TouchPhase phase, Vector2 position, Vector2 deltaPosition, bool isOverUI)
        {
            if (mainCamera == null) mainCamera = VillaDelChef.Core.MainCameraCache.Get();

            if (phase == TouchPhase.Began)
            {
                if (isOverUI)
                {
                    touchStartedOnUI = true;
                    isDragging = false;
                    isLongPressTriggered = false;
                    return;
                }
                touchStartedOnUI = false;
            }

            if (touchStartedOnUI)
            {
                if (phase == TouchPhase.Ended || phase == TouchPhase.Canceled)
                {
                    touchStartedOnUI = false;
                    isDragging = false;
                    isLongPressTriggered = false;
                }
                return;
            }

            if (isOverUI)
            {
                return;
            }

            switch (phase)
            {
                case TouchPhase.Began:
                    touchStartPos = position;
                    touchStartTime = Time.time;
                    isDragging = false;
                    isLongPressTriggered = false;
                    break;

                case TouchPhase.Moved:
                    float distanceMoved = Vector2.Distance(position, touchStartPos);
                    if (distanceMoved > dragThreshold)
                    {
                        isDragging = true;
                        if (mainCamera != null)
                        {
                            Vector2 deltaWorld = mainCamera.ScreenToWorldPoint(position) - mainCamera.ScreenToWorldPoint(position - deltaPosition);

                            if (BuildManager.Instance != null && BuildManager.Instance.isBuildMode && BuildManager.Instance.selectedFurniture != null)
                            {
                                Vector3 worldPos = mainCamera.ScreenToWorldPoint(position);
                                worldPos.z = 0f;
                                BuildManager.Instance.UpdateHoverPosition(worldPos);
                            }
                            else
                            {
                                CameraController2D.Instance?.Pan(deltaWorld);
                            }
                        }
                    }
                    break;

                case TouchPhase.Stationary:
                    if (!isDragging && !isLongPressTriggered && (Time.time - touchStartTime >= longPressDuration))
                    {
                        isLongPressTriggered = true;
                        if (mainCamera != null) HandleLongPress(position);
                    }
                    break;

                case TouchPhase.Ended:
                case TouchPhase.Canceled:
                    if (phase == TouchPhase.Ended && mainCamera != null)
                    {
                        if (BuildManager.Instance != null && BuildManager.Instance.isBuildMode && BuildManager.Instance.selectedFurniture != null)
                        {
                            Vector3 worldPos = mainCamera.ScreenToWorldPoint(position);
                            worldPos.z = 0f;
                            BuildManager.Instance.UpdateHoverPosition(worldPos);
                            BuildManager.Instance.TryPlaceObject();
                        }
                        else if (!isDragging && !isLongPressTriggered && !wasPinching && (Time.time - touchStartTime <= tapThreshold))
                        {
                            HandleTap(position);
                        }
                    }
                    isDragging = false;
                    isLongPressTriggered = false;
                    break;
            }
        }

        private void HandleMouseInput()
        {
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
                CameraController2D.Instance?.Pan(move);
                mousePanStartPos = Input.mousePosition;
            }
            else if (Input.GetMouseButtonUp(1) || Input.GetMouseButtonUp(2))
            {
                isMousePanDragging = false;
            }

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
                    CameraController2D.Instance?.Pan(move);
                    touchStartPos = Input.mousePosition;
                }
                else if (!isDragging && !isLongPressTriggered && (Time.time - touchStartTime >= longPressDuration))
                {
                    isLongPressTriggered = true;
                    HandleLongPress(Input.mousePosition);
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
            for(int i=0;i<count;i++)
            {
                var hit=_pickKitchenBuffer[i];
                if(hit==null)continue;var obj=hit.GetComponentInParent<GridObject>();
                if(!building&&hit.GetComponentInParent<VillaDelChef.NPC.StorefrontCollisionSegment>()!=null)continue;
                var actor=hit.GetComponentInParent<KitchenActor>();
                if(building&&(obj==null||!obj.playerMovable))continue;
                var customer=hit.GetComponentInParent<VillaDelChef.Customers.CustomerController>();
                float priority=!building&&actor!=null?100:!building&&customer!=null?95:obj!=null&&obj.SurfaceHost!=null?90:obj is KitchenWorkSurface?10:30;
                float score=priority-Vector2.SqrMagnitude((Vector2)hit.bounds.center-point);
                if(score>bestScore){best=hit;bestScore=score;}
            }
            return best;
        }
        private void HandleTap(Vector2 screenPos)
        {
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
                        interactable.Interact();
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
                    VillaDelChef.UI.FloatingTextManager.Instance?.Show("✨ ¡Mesa limpia!", table.transform.position + Vector3.up * 0.5f, Color.green);
                    AudioManager.Instance?.PlayCoin();
                    return;
                }
            }
        }

        public void RotateBuildSelection()
        {
            BuildManager.Instance?.RotateSelection();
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
                    }
                }
            }
        }
    }
}

