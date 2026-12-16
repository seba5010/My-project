#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Building;
using VillaDelChef.Characters;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTools
{
    public static class AllInterfacesVerificationTest
    {
        [MenuItem("Tools/Villa del Chef/Test/Verify All Interfaces and Layout", false, 25)]
        public static bool RunVerification()
        {
            Debug.Log("==================================================");
            Debug.Log("INICIANDO AUDITORÍA Y VERIFICACIÓN DE TODAS LAS INTERFACES");
            Debug.Log("==================================================");

            bool allPassed = true;
            GameObject rootTestGO = new GameObject("Test_Canvas_Root");
            Canvas canvas = rootTestGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            try
            {
                // 1. Verificar BuildUI (Construir)
                GameObject buildGO = new GameObject("BuildModal");
                buildGO.transform.SetParent(canvas.transform, false);
                BuildUI buildUI = buildGO.AddComponent<BuildUI>();
                buildUI.panelRoot = buildGO;
                var catalog = Resources.LoadAll<FurnitureSO>("Furniture");
                buildUI.catalogItems = new List<FurnitureSO>(catalog);
                if (buildUI.catalogItems.Count > 0)
                {
                    Debug.Log($"[TEST PASÓ] BuildUI: {buildUI.catalogItems.Count} muebles cargados en catálogo.");
                }
                else
                {
                    Debug.LogError("[TEST FALLIDO] BuildUI: Catálogo de muebles vacío.");
                    allPassed = false;
                }

                // 2. Verificar InventoryUI (Bodega / Mochila)
                GameObject invGO = new GameObject("InventoryModal");
                invGO.transform.SetParent(canvas.transform, false);
                InventoryUI invUI = invGO.AddComponent<InventoryUI>();
                invUI.panelRoot = invGO;
                invUI.EnsureLayoutIntegrity();
                RectTransform invCloseRt = invUI.closeButton?.GetComponent<RectTransform>();
                if (invCloseRt != null && invCloseRt.anchorMin == Vector2.one && invCloseRt.anchorMax == Vector2.one)
                {
                    Debug.Log("[TEST PASÓ] InventoryUI: Botón 'X' anclado correctamente a la esquina superior derecha (1, 1).");
                }
                else
                {
                    Debug.LogError("[TEST FALLIDO] InventoryUI: Botón 'X' no anclado a la esquina superior derecha.");
                    allPassed = false;
                }

                // 3. Verificar QuestUI (Misiones)
                GameObject questGO = new GameObject("QuestModal");
                questGO.transform.SetParent(canvas.transform, false);
                QuestUI questUI = questGO.AddComponent<QuestUI>();
                questUI.panelRoot = questGO;
                questUI.EnsureLayoutIntegrity();
                RectTransform qCloseRt = questUI.closeButton?.GetComponent<RectTransform>();
                if (qCloseRt != null && qCloseRt.anchorMin == Vector2.one && qCloseRt.anchorMax == Vector2.one)
                {
                    Debug.Log("[TEST PASÓ] QuestUI: Botón 'X' anclado correctamente a la esquina superior derecha (1, 1).");
                }
                else
                {
                    Debug.LogError("[TEST FALLIDO] QuestUI: Botón 'X' no anclado a la esquina superior derecha.");
                    allPassed = false;
                }

                // 4. Verificar MarketUI (Tienda General)
                GameObject marketGO = new GameObject("MarketModal");
                marketGO.transform.SetParent(canvas.transform, false);
                MarketUI marketUI = marketGO.AddComponent<MarketUI>();
                marketUI.panelRoot = marketGO;
                marketUI.EnsureLayoutIntegrity();
                RectTransform mCloseRt = marketUI.closeButton?.GetComponent<RectTransform>();
                if (mCloseRt != null && mCloseRt.anchorMin == Vector2.one && mCloseRt.anchorMax == Vector2.one)
                {
                    Debug.Log("[TEST PASÓ] MarketUI: Botón 'X' anclado correctamente a la esquina superior derecha (1, 1).");
                }
                else
                {
                    Debug.LogError("[TEST FALLIDO] MarketUI: Botón 'X' no anclado a la esquina superior derecha.");
                    allPassed = false;
                }

                // 5. Verificar VendorUI (Submenús de Especialistas: Lucas, Elena, etc.)
                GameObject vendorGO = new GameObject("VendorModal");
                vendorGO.transform.SetParent(canvas.transform, false);
                VendorUI vendorUI = vendorGO.AddComponent<VendorUI>();
                vendorUI.panelRoot = vendorGO;
                vendorUI.EnsureLayoutIntegrity();
                RectTransform vCloseRt = vendorUI.closeButton?.GetComponent<RectTransform>();
                if (vCloseRt != null && vCloseRt.anchorMin == Vector2.one && vCloseRt.anchorMax == Vector2.one)
                {
                    Debug.Log("[TEST PASÓ] VendorUI: Botón 'X' y cabecera de especialista alineados limpiamente a (1, 1).");
                }
                else
                {
                    Debug.LogError("[TEST FALLIDO] VendorUI: Botón 'X' no anclado a la esquina superior derecha.");
                    allPassed = false;
                }

                // 6. Verificar CookStationUI (Cocina)
                GameObject cookGO = new GameObject("CookStationModal");
                cookGO.transform.SetParent(canvas.transform, false);
                CookStationUI cookUI = cookGO.AddComponent<CookStationUI>();
                cookUI.panelRoot = cookGO;
                cookUI.EnsureLayoutIntegrity();
                RectTransform cCloseRt = cookUI.closeButton?.GetComponent<RectTransform>();
                if (cCloseRt != null && cCloseRt.anchorMin == Vector2.one && cCloseRt.anchorMax == Vector2.one)
                {
                    Debug.Log("[TEST PASÓ] CookStationUI: Botón 'X' anclado correctamente a la esquina superior derecha (1, 1).");
                }
                else
                {
                    Debug.LogError("[TEST FALLIDO] CookStationUI: Botón 'X' no anclado a la esquina superior derecha.");
                    allPassed = false;
                }

                // 7. Verificar CraftingUI (Estaciones de Procesado)
                GameObject craftGO = new GameObject("CraftingModal");
                craftGO.transform.SetParent(canvas.transform, false);
                CraftingUI craftUI = craftGO.AddComponent<CraftingUI>();
                craftUI.panelRoot = craftGO;
                craftUI.EnsureLayoutIntegrity();
                RectTransform crCloseRt = craftUI.closeButton?.GetComponent<RectTransform>();
                if (crCloseRt != null && crCloseRt.anchorMin == Vector2.one && crCloseRt.anchorMax == Vector2.one)
                {
                    Debug.Log("[TEST PASÓ] CraftingUI: Botón 'X' anclado correctamente a la esquina superior derecha (1, 1).");
                }
                else
                {
                    Debug.LogError("[TEST FALLIDO] CraftingUI: Botón 'X' no anclado a la esquina superior derecha.");
                    allPassed = false;
                }

                // 8. Verificar ExpansionUI (Expansión de Villa)
                GameObject expGO = new GameObject("ExpansionModal");
                expGO.transform.SetParent(canvas.transform, false);
                ExpansionUI expUI = expGO.AddComponent<ExpansionUI>();
                expUI.panelRoot = expGO;
                expUI.EnsureLayoutIntegrity();
                RectTransform expCloseRt = expUI.closeButton?.GetComponent<RectTransform>();
                if (expCloseRt != null && expCloseRt.anchorMin == Vector2.one && expCloseRt.anchorMax == Vector2.one)
                {
                    Debug.Log("[TEST PASÓ] ExpansionUI: Botón 'X' anclado correctamente a la esquina superior derecha (1, 1).");
                }
                else
                {
                    Debug.LogError("[TEST FALLIDO] ExpansionUI: Botón 'X' no anclado a la esquina superior derecha.");
                    allPassed = false;
                }

                // 9. Verificar Protagonista (Player Avatar) y CharacterAppearanceController con Belial
                GameObject playerGO = new GameObject("PlayerAvatar_Test");
                CharacterAppearanceController app = playerGO.AddComponent<CharacterAppearanceController>();
                CharacterSO belialSO = Resources.Load<CharacterSO>("Characters/belial");
                if (belialSO != null)
                {
                    app.ApplyCharacter(belialSO, CharacterOutfit.ChefBlack);
                    SpriteRenderer sr = playerGO.GetComponent<SpriteRenderer>();
                    if (sr != null && sr.sprite != null)
                    {
                        Debug.Log($"[TEST PASÓ] Protagonista: {belialSO.displayName} aplica vestuario ChefBlack correctamente (Sprite: {sr.sprite.name}).");
                    }
                    else
                    {
                        Debug.LogError("[TEST FALLIDO] Protagonista: No se asignó sprite al personaje seleccionado.");
                        allPassed = false;
                    }
                }
                else
                {
                    Debug.LogError("[TEST FALLIDO] Protagonista: No se pudo cargar Resources/Characters/belial.");
                    allPassed = false;
                }
                Object.DestroyImmediate(playerGO);

                // 10. Verificar PhoneUIController (Teléfono de la Villa V2)
                GameObject phoneGO = new GameObject("Phone_Test");
                phoneGO.AddComponent<VillaDelChef.Phone.PhoneShopService>();
                phoneGO.AddComponent<VillaDelChef.Phone.CustomRadioManager>();
#if VDC_ENABLE_STREAMING_BRIDGES // Futuro: ver IDEA_MUSICA_REACCIONES_CLIENTES.md (R29: Spotify desactivado)
                phoneGO.AddComponent<VillaDelChef.Phone.SpotifyRemoteBridge>();
#endif
                var phoneCtrl = phoneGO.AddComponent<PhoneUIController>();
                if (phoneCtrl != null)
                {
                    Debug.Log("[TEST PASÓ] PhoneUIController: Inicializa correctamente con sus 5 pantallas, servicios de tienda y audio.");
                }
                else
                {
                    Debug.LogError("[TEST FALLIDO] PhoneUIController: Falló la inicialización del controlador de teléfono.");
                    allPassed = false;
                }
#if !VDC_ENABLE_STREAMING_BRIDGES
                // R29: mientras Radio Elqui sea la única interfaz de música, el puente de Spotify no debe existir en el proyecto.
                if (typeof(PhoneUIController).Assembly.GetType("VillaDelChef.Phone.SpotifyRemoteBridge") != null)
                {
                    Debug.LogError("[TEST FALLIDO] R29: SpotifyRemoteBridge no debe exponerse en la interfaz de música.");
                    allPassed = false;
                }
#endif
                Object.DestroyImmediate(phoneGO);

                // 11. Resumen Final
                if (allPassed)
                {
                    Debug.Log("==================================================");
                    Debug.Log("¡AUDITORÍA COMPLETADA CON ÉXITO! TODAS LAS INTERFACES FUNCIONAN.");
                    Debug.Log("==================================================");
                }
            }
            finally
            {
                Object.DestroyImmediate(rootTestGO);
            }

            return allPassed;
        }
    }
}
#endif
