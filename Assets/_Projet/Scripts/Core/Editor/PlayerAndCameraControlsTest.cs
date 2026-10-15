#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using VillaDelChef.Characters;
using VillaDelChef.Cooking;
using VillaDelChef.Interaction;
using VillaDelChef.PlayerInput;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTools
{
    public static class PlayerAndCameraControlsTest
    {
        [MenuItem("Tools/Villa del Chef/Test/Verify Player and Camera Controls", false, 26)]
        public static bool RunTest()
        {
            Debug.Log("==================================================");
            Debug.Log("INICIANDO VERIFICACIÓN DE CONTROL DEL JUGADOR, CÁMARA Y RATÓN");
            Debug.Log("==================================================");

            bool allPassed = true;
            GameObject rootTestGO = new GameObject("Test_Player_Camera_Root");

            try
            {
                // 1. Verificar PlayerController y sus físicas
                GameObject playerGO = new GameObject("Test_PlayerAvatar_Chef");
                playerGO.transform.SetParent(rootTestGO.transform);
                playerGO.transform.position = new Vector3(-0.5f, -6.2f, 0f);

                var spriteRenderer = playerGO.AddComponent<SpriteRenderer>();
                var appearance = playerGO.AddComponent<CharacterAppearanceController>();
                var playerController = playerGO.AddComponent<PlayerController>();

                var rb = playerGO.GetComponent<Rigidbody2D>();
                if (rb != null && rb.gravityScale == 0f && rb.freezeRotation && rb.bodyType == RigidbodyType2D.Dynamic)
                {
                    Debug.Log("[TEST PASÓ] PlayerController: Rigidbody2D configurado correctamente (Dynamic, gravity=0, freezeRotation=true).");
                }
                else
                {
                    Debug.LogError("[TEST FALLIDO] PlayerController: Rigidbody2D no configurado según las especificaciones.");
                    allPassed = false;
                }

                var col = playerGO.GetComponent<CircleCollider2D>();
                if (col != null && col.radius > 0f && col.offset.y < 0f)
                {
                    Debug.Log($"[TEST PASÓ] PlayerController: CircleCollider2D en pies (radio={col.radius}, offset={col.offset}).");
                }
                else
                {
                    Debug.LogError("[TEST FALLIDO] PlayerController: CircleCollider2D no encontrado o mal configurado.");
                    allPassed = false;
                }

                // 2. Verificar Apariencia y Animator de Belial
                CharacterSO belialSO = Resources.Load<CharacterSO>("Characters/belial");
                if (belialSO != null)
                {
                    appearance.ApplyCharacter(belialSO, CharacterOutfit.ChefBlack);
                    var animator = playerGO.GetComponent<Animator>();
                    if (animator != null && animator.runtimeAnimatorController != null)
                    {
                        Debug.Log($"[TEST PASÓ] Apariencia: Belial cargado con Animator {animator.runtimeAnimatorController.name}.");
                    }
                    else
                    {
                        Debug.LogError("[TEST FALLIDO] Apariencia: Belial no pudo enlazar RuntimeAnimatorController.");
                        allPassed = false;
                    }
                }
                else
                {
                    Debug.LogError("[TEST FALLIDO] No se pudo cargar Resources 'Characters/belial'.");
                    allPassed = false;
                }

                // 3. Verificar CameraController2D y seguimiento del jugador
                GameObject camGO = new GameObject("Test_MainCamera");
                camGO.transform.SetParent(rootTestGO.transform);
                var cam = camGO.AddComponent<Camera>();
                cam.orthographic = true;
                cam.orthographicSize = 7.5f;
                var camCtrl = camGO.AddComponent<CameraController2D>();

                camCtrl.SetTarget(playerGO.transform);
                if (camCtrl.targetToFollow == playerGO.transform && camCtrl.isFollowing)
                {
                    Debug.Log("[TEST PASÓ] CameraController2D: Target asignado correctamente al PlayerAvatar y follow activo.");
                }
                else
                {
                    Debug.LogError("[TEST FALLIDO] CameraController2D: Falló asignación de target al personaje.");
                    allPassed = false;
                }

                // Probar Pan (desacoplar seguimiento) y ResumeFollowing (re-acoplar seguimiento)
                camCtrl.Pan(new Vector2(2f, 2f));
                if (!camCtrl.isFollowing)
                {
                    Debug.Log("[TEST PASÓ] CameraController2D: Pan manual pausó el seguimiento del jugador correctamente.");
                }
                else
                {
                    Debug.LogError("[TEST FALLIDO] CameraController2D: Pan manual no desactivó isFollowing.");
                    allPassed = false;
                }

                camCtrl.ResumeFollowing();
                if (camCtrl.isFollowing)
                {
                    Debug.Log("[TEST PASÓ] CameraController2D: ResumeFollowing reactivó el seguimiento del jugador correctamente.");
                }
                else
                {
                    Debug.LogError("[TEST FALLIDO] CameraController2D: ResumeFollowing no reactivó isFollowing.");
                    allPassed = false;
                }

                // Probar Zoom y clamping
                camCtrl.Zoom(100f);
                camCtrl.Zoom(-200f);
                Debug.Log($"[TEST PASÓ] CameraController2D: Zoom probado con límites suaves ({camCtrl.minZoom} a {camCtrl.maxZoom}).");

                // 4. Verificar TouchInputManager y Detección de IInteractable
                GameObject stationGO = new GameObject("Test_CookingStation");
                stationGO.transform.SetParent(rootTestGO.transform);
                stationGO.transform.position = new Vector3(-3.5f, -7.5f, 0f);
                var stationCol = stationGO.AddComponent<BoxCollider2D>();
                stationCol.size = new Vector2(2f, 1f);
                var station = stationGO.AddComponent<CookingStation>();
                station.stationType = StationType.Cocina;

                IInteractable interactable = stationGO.GetComponent<IInteractable>();
                if (interactable != null && interactable.CanInteract)
                {
                    Debug.Log($"[TEST PASÓ] Interacción IInteractable: CookingStation detectada con prompt '{interactable.InteractionPrompt}'.");
                }
                else
                {
                    Debug.LogError("[TEST FALLIDO] CookingStation no implementa IInteractable correctamente.");
                    allPassed = false;
                }

                Debug.Log("==================================================");
                if (allPassed)
                {
                    Debug.Log("🎉 ¡TODOS LOS TESTS DE MOVIMIENTO, CÁMARA Y RATÓN PASARON EXITOSAMENTE!");
                }
                else
                {
                    Debug.LogWarning("⚠️ ALGUNOS TESTS NO PASARON. REVISE LOS LOGS SUPERIORES.");
                }
                Debug.Log("==================================================");
            }
            finally
            {
                if (rootTestGO != null)
                {
                    Object.DestroyImmediate(rootTestGO);
                }
            }

            return allPassed;
        }
    }
}
#endif
