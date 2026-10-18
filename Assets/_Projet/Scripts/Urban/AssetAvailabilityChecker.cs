using UnityEngine;
using System.Collections.Generic;
using System.Linq;

namespace VillaDelChef.URBAN
{
    /// <summary>
    /// Checks availability of required Vicuña city assets and reports missing ones
    /// </summary>
    public class AssetAvailabilityChecker : MonoBehaviour
    {
        [Header("Required Assets for Vicuña City")]
        public List<string> requiredAssets = new List<string>
        {
            // Plaza Gabriela Mistral
            "Floor/floor_vereda_vicuna",
            "Decorations/decor_arbol_pimiento",
            "Decorations/decor_palmera_patrimonial_vicuna",
            "Decorations/decor_torre_bauer",
            "Decorations/decor_pileta_mistral",
            "Exterior/facade_iglesia_inmaculada_vicuna",
            "Exterior/facade_pueblito_artesanos_vicuna",
            "Exterior/facade_municipalidad_vicuna",
            "Exterior/facade_casa_cultura_vicuna",
            "Exterior/store_carniceria_bruno",
            "Exterior/store_panaderia_tomas",
            "Decorations/decor_banca_vicuna",
            "Decorations/street_lamp_vicuna",
            "Decorations/light_halo_warm",
            "Decorations/decor_pirca_elqui",
            "Decorations/decor_planter_bougainvillea",
            
            // Food assets (Completo Italiano standard)
            "Food/InUse/PreparedDishes/rec_completo_italiano",
            
            // Urban elements
            "Floor/road_cobblestone_elqui",
            "Decorations/street_sign_vicuna",
            "Decorations/arch_restaurant_entrance",
            "Decorations/delivery_truck_blue",
            "Decorations/city_trash_bin",
            "Decorations/door_restaurant_double",
            "Decorations/door_restaurant_double_open"
        };

        private void Awake()
        {
            CheckAllAssets();
        }

        public void CheckAllAssets()
        {
            Debug.Log("<color=#3498DB><b>[AssetAvailabilityChecker]</b></color> === INICIANDO VERIFICACIÓN DE ASSETS VICUÑA ===");
            
            List<string> missingAssets = new List<string>();
            List<string> foundAssets = new List<string>();
            
            foreach (string assetPath in requiredAssets)
            {
                Sprite sprite = Resources.Load<Sprite>(assetPath);
                if (sprite != null)
                {
                    foundAssets.Add(assetPath);
                }
                else
                {
                    missingAssets.Add(assetPath);
                }
            }
            
            // Report found assets
            if (foundAssets.Count > 0)
            {
                Debug.Log($"<color=#27AE60>[FOUND]</color> {foundAssets.Count} assets encontrados:");
                foreach (string asset in foundAssets.Take(10)) // Show first 10
                {
                    Debug.Log($"  ✓ {asset}");
                }
                if (foundAssets.Count > 10)
                {
                    Debug.Log($"  ... y {foundAssets.Count - 10} más");
                }
            }
            
            // Report missing assets
            if (missingAssets.Count > 0)
            {
                Debug.LogWarning($"<color=#E74C3C>[MISSING]</color> {missingAssets.Count} assets FALTAN:");
                foreach (string asset in missingAssets)
                {
                    Debug.LogWarning($"  ✗ {asset}");
                }
                
                Debug.Log("<color=#E74C3C>ADVERTENCIA:</color> Algunos assets requeridos para Vicuña ciudad no están disponibles.");
                Debug.Log("Estos deben ser generados por Antigravity siguiendo las instrucciones en INSTRUCCIONES_ANTIGRAVITY.md");
            }
            else
            {
                Debug.Log("<color=#27AE60><b>=== TODOS LOS ASSETS DISPONIBLES ===</b></color>");
                Debug.Log("Todos los assets requeridos para la ciudad de Vicuña están presentes y listos para validación.");
            }
            
            Debug.Log("<color=#3498DB><b>[AssetAvailabilityChecker]</b></color> === VERIFICACIÓN COMPLETADA ===");
        }
        
#if UNITY_EDITOR
        [ContextMenu("Check Asset Availability")]
        public void EditorCheckAssets()
        {
            CheckAllAssets();
        }
#endif
    }
}