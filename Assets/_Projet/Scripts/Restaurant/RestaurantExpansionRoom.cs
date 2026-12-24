using System;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.PlayerInput;

namespace VillaDelChef.Restaurant
{
    /// <summary>
    /// R1C / R37: Controlador de habitación interior de expansión pegada a los muros de 02_Restaurant.
    /// - Mientras no esté comprada: bloquea el paso con muro sellado (lockedDoorBlocker),
    ///   oculta la puerta interior abierta (openDoorVisual) y desactiva el paso por la puerta.
    /// - Al comprarse (ExpansionManager / GameEvents.OnExpansionUnlocked): abre la puerta interior,
    ///   habilita el paso limpio a través del muro compartido sin alterar la jerarquía R18 y
    ///   actualiza los límites dinámicos de CameraController2D.
    /// </summary>
    public class RestaurantExpansionRoom : MonoBehaviour
    {
        [Header("Expansion Identity")]
        public string expansionID;
        public Rect roomBounds;
        [Tooltip("Nombre del muro estructural R18 compartido con el restaurante (Wall_Left, Wall_Top_Left, Wall_Right).")]
        public string sharedWallName;

        [Header("Door & Lock References")]
        [Tooltip("Bloqueador sólido (muro sellado + puerta cerrada + BoxCollider2D) activo mientras la habitación está cerrada.")]
        public GameObject lockedDoorBlocker;
        [Tooltip("Visual de puerta interior abierta, activo solo cuando la habitación está comprada.")]
        public GameObject openDoorVisual;
        [Tooltip("Trigger de paso en la puerta abierta para permitir al jugador cruzar el muro compartido.")]
        public BoxCollider2D openDoorTrigger;

        [Header("Interior Lock/Unlock Visuals")]
        [Tooltip("Sombreado/cierre visual interior (no parche negro plano) activo mientras la habitación está bloqueada.")]
        public GameObject lockedInteriorOverlay;
        [Tooltip("Mobiliario interior coherente de la habitación, activo al desbloquearla.")]
        public GameObject unlockedInteriorGroup;
        // Mantener activos los colisionadores y el registro de cultivos durante el bloqueo.
        public SpriteRenderer[] hiddenWhileLocked = new SpriteRenderer[0];

        [SerializeField] private bool isUnlocked;

        private Collider2D cachedSharedWallCollider;

        public bool IsUnlocked => isUnlocked;
        public Rect RoomBounds => roomBounds;

        private void OnEnable()
        {
            GameEvents.OnExpansionUnlocked += HandleExpansionUnlocked;
        }

        private void OnDisable()
        {
            GameEvents.OnExpansionUnlocked -= HandleExpansionUnlocked;
        }

        private void Start()
        {
            bool unlocked = IsPurchasedInRuntime();
            ApplyLockState(unlocked, notifyCamera: true);
        }

        private bool IsPurchasedInRuntime()
        {
            if (string.IsNullOrEmpty(expansionID)) return isUnlocked;

            var expManager = ExpansionManager.Instance;
            if (expManager != null && expManager.IsExpansionUnlocked(expansionID))
                return true;

            var saveManagerRef = Save.SaveManager.ExistingInstance;
            var save = saveManagerRef != null ? saveManagerRef.CurrentSave : null;
            if (save != null && save.unlockedExpansions != null &&
                save.unlockedExpansions.Exists(id => string.Equals(id, expansionID, StringComparison.OrdinalIgnoreCase)))
                return true;

            // Si existen gestores en runtime, ellos son la fuente de verdad (evita puerta abierta sin comprar).
            if (expManager != null || save != null)
                return false;

            return isUnlocked;
        }

        private void HandleExpansionUnlocked(ExpansionSO exp)
        {
            if (exp == null || string.IsNullOrEmpty(expansionID)) return;
            if (!string.Equals(exp.expansionID, expansionID, StringComparison.OrdinalIgnoreCase)) return;

            ApplyLockState(true, notifyCamera: true);
        }

        /// <summary>
        /// Aplica el estado visual y físico (cerrada vs. puerta interior abierta) de la habitación.
        /// </summary>
        public void ApplyLockState(bool unlocked, bool notifyCamera = true)
        {
            isUnlocked = unlocked;
            foreach (var visual in hiddenWhileLocked)
                if (visual != null) visual.enabled = unlocked;

            if (lockedDoorBlocker != null)
            {
                lockedDoorBlocker.SetActive(!unlocked);
                // El muro del restaurante ya cubre el vano: el sello solo aporta la colisión.
                // Su dibujo sobresalía del muro y se veía como un letrero vacío.
                foreach (var seal in lockedDoorBlocker.GetComponentsInChildren<SpriteRenderer>(true))
                    seal.enabled = false;
            }

            if (openDoorVisual != null)
                openDoorVisual.SetActive(unlocked);

            if (openDoorTrigger != null)
                openDoorTrigger.enabled = unlocked;

            if (lockedInteriorOverlay != null)
                lockedInteriorOverlay.SetActive(!unlocked);

            if (unlockedInteriorGroup != null)
                unlockedInteriorGroup.SetActive(unlocked);

            if (unlocked)
            {
                UnblockDoorwayGridCells();
            }

            if (notifyCamera && CameraController2D.Instance != null)
            {
                CameraController2D.Instance.RefreshInteriorRoomBounds();
            }
        }

        private void UnblockDoorwayGridCells()
        {
            if (GridManager.Instance == null || openDoorTrigger == null) return;

            Vector3 worldCenter = openDoorTrigger.transform.TransformPoint(openDoorTrigger.offset);
            Vector3 lossy = openDoorTrigger.transform.lossyScale;
            Vector2 halfSize = new Vector2(
                Mathf.Abs(openDoorTrigger.size.x * lossy.x) * 0.5f,
                Mathf.Abs(openDoorTrigger.size.y * lossy.y) * 0.5f);

            if (halfSize.x <= 0.01f || halfSize.y <= 0.01f) return;

            Vector2Int minCell = GridManager.Instance.WorldToGrid(new Vector3(worldCenter.x - halfSize.x, worldCenter.y - halfSize.y, 0f));
            Vector2Int maxCell = GridManager.Instance.WorldToGrid(new Vector3(worldCenter.x + halfSize.x, worldCenter.y + halfSize.y, 0f));

            for (int x = minCell.x; x <= maxCell.x; x++)
            {
                for (int y = minCell.y; y <= maxCell.y; y++)
                {
                    GridCell cell = GridManager.Instance.GetCell(x, y);
                    if (cell != null && cell.isStaticObstacle && cell.occupyingObject == null)
                    {
                        GridManager.Instance.UnblockDoorwayCell(x, y);
                    }
                }
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!isUnlocked || other == null) return;
            if (!IsPlayerCollider(other)) return;

            Collider2D wallCol = ResolveSharedWallCollider();
            if (wallCol != null)
            {
                Physics2D.IgnoreCollision(other, wallCol, true);
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other == null) return;
            if (!IsPlayerCollider(other)) return;

            Collider2D wallCol = ResolveSharedWallCollider();
            if (wallCol != null)
            {
                Physics2D.IgnoreCollision(other, wallCol, false);
            }
        }

        private Collider2D ResolveSharedWallCollider()
        {
            if (cachedSharedWallCollider != null) return cachedSharedWallCollider;
            if (string.IsNullOrEmpty(sharedWallName)) return null;

            GameObject wallGO = GameObject.Find(sharedWallName);
            if (wallGO != null)
            {
                cachedSharedWallCollider = wallGO.GetComponent<Collider2D>();
            }
            return cachedSharedWallCollider;
        }

        private static bool IsPlayerCollider(Collider2D col)
        {
            if (col == null) return false;
            if (col.CompareTag("Player")) return true;
            return col.GetComponentInParent<VillaDelChef.Characters.PlayerController>() != null;
        }
    }
}
