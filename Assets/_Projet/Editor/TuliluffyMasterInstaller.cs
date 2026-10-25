#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Building.Decorations;
using VillaDelChef.Interaction;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTools
{
    /// <summary>
    /// Pipeline maestro de instalación y validación completa de Tuliluffy V3 en Villa del Chef.
    /// Ejecutable desde el editor de Unity o en modo headless (batchmode).
    /// </summary>
    public static class TuliluffyMasterInstaller
    {
        private const string PrefabsDir = "Assets/_Projet/Prefabs/Furniture/Tuliluffy";
        private const string FurnitureDir = "Assets/_Projet/Resources/Furniture";
        private static readonly string[] Variants =
            { "terracota", "azul", "crema", "verde", "roja", "madera", "flor" };

        [MenuItem("Villa del Chef/Tuliluffy/00 - INSTALACION MAESTRA COMPLETA (01 + 03 + 05)", priority = 0)]
        public static void InstallAll()
        {
            Debug.Log("[TuliluffyMasterInstaller] === INICIANDO PIPELINE MAESTRO DE TULILUFFY V3 ===");

            // Paso 1: Configurar sprites base, generar 7 prefabs y 7 FurnitureSO
            Debug.Log("[TuliluffyMasterInstaller] Paso 1: Ejecutando TuliluffyPackInstaller.Install()...");
            TuliluffyPackInstaller.Install();

            // Paso 1.5: Asegurar enlace bidireccional FurnitureSO en GridObject del prefab
            LinkFurnitureDataToPrefabs();

            // Paso 2: Importar 13 secuencias de animación extra e instalar PersonalityAnimator
            Debug.Log("[TuliluffyMasterInstaller] Paso 2: Ejecutando TuliluffyExtraAnimationsInstaller.InstallExtra()...");
            TuliluffyExtraAnimationsInstaller.InstallExtra();

            // Paso 3: Conectar TuliluffyActionBridge y TuliluffyTapArea
            Debug.Log("[TuliluffyMasterInstaller] Paso 3: Ejecutando TuliluffyActionBridgeInstaller.Install()...");
            TuliluffyActionBridgeInstaller.Install();

            // Paso 4: Validación integral
            Debug.Log("[TuliluffyMasterInstaller] Paso 4: Validando integración completa...");
            bool ok = ValidateAll();

            if (ok)
            {
                Debug.Log("<color=green>[TuliluffyMasterInstaller] INSTALACION MAESTRA COMPLETADA CON EXITO (7/7 VARIANTES 100% OPERATIVAS).</color>");
            }
            else
            {
                Debug.LogError("<color=red>[TuliluffyMasterInstaller] FALLO EN VALIDACION DE INSTALACION MAESTRA.</color>");
            }
        }

        private static void LinkFurnitureDataToPrefabs()
        {
            foreach (string variant in Variants)
            {
                string id = $"decor_tuliluffy_{variant}";
                string soPath = $"{FurnitureDir}/{id}.asset";
                string prefabPath = $"{PrefabsDir}/Tuliluffy_{variant}.prefab";

                var so = AssetDatabase.LoadAssetAtPath<FurnitureSO>(soPath);
                if (so == null) continue;

                GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
                try
                {
                    var grid = root.GetComponent<GridObject>();
                    if (grid != null)
                    {
                        grid.furnitureData = so;
                        grid.blocksWalkability = true;
                        grid.playerMovable = true;
                    }
                    PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Villa del Chef/Tuliluffy/Validar Integracion Maestra")]
        public static bool ValidateAll()
        {
            int errors = 0;
            foreach (string variant in Variants)
            {
                string id = $"decor_tuliluffy_{variant}";
                string soPath = $"{FurnitureDir}/{id}.asset";
                string prefabPath = $"{PrefabsDir}/Tuliluffy_{variant}.prefab";

                var so = AssetDatabase.LoadAssetAtPath<FurnitureSO>(soPath);
                if (so == null)
                {
                    Debug.LogError($"[Validacion] Falta FurnitureSO: {soPath}");
                    errors++;
                    continue;
                }

                if (so.furnitureID != id || so.category != FurnitureCategory.Decoracion || so.prefab == null)
                {
                    Debug.LogError($"[Validacion] Datos incorrectos en FurnitureSO: {id}");
                    errors++;
                }

                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                if (prefab == null)
                {
                    Debug.LogError($"[Validacion] Falta Prefab: {prefabPath}");
                    errors++;
                    continue;
                }

                var grid = prefab.GetComponent<GridObject>();
                if (grid == null)
                {
                    Debug.LogError($"[Validacion] Prefab no tiene GridObject: {variant}");
                    errors++;
                }

                var bridge = prefab.GetComponent<TuliluffyActionBridge>();
                if (bridge == null || !(bridge is IInteractable))
                {
                    Debug.LogError($"[Validacion] Prefab no tiene TuliluffyActionBridge o no implementa IInteractable: {variant}");
                    errors++;
                }

                var tapArea = prefab.transform.Find("TuliluffyTapArea");
                if (tapArea == null)
                {
                    Debug.LogError($"[Validacion] Falta TuliluffyTapArea: {variant}");
                    errors++;
                }
                else
                {
                    var col = tapArea.GetComponent<BoxCollider2D>();
                    if (col == null || !col.isTrigger)
                    {
                        Debug.LogError($"[Validacion] TuliluffyTapArea no tiene BoxCollider2D trigger: {variant}");
                        errors++;
                    }
                }

                var visual = prefab.transform.Find("Visual");
                if (visual == null)
                {
                    Debug.LogError($"[Validacion] Falta hijo Visual: {variant}");
                    errors++;
                }
                else
                {
                    var anim = visual.GetComponent<TuliluffyPersonalityAnimator>();
                    if (anim == null)
                    {
                        Debug.LogError($"[Validacion] Falta TuliluffyPersonalityAnimator en Visual: {variant}");
                        errors++;
                    }
                    else
                    {
                        if (anim.idleFrames == null || anim.idleFrames.Length != 16)
                        {
                            Debug.LogError($"[Validacion] idleFrames no tiene 16 frames: {variant}");
                            errors++;
                        }
                        if (anim.animations == null || anim.animations.Length != 13)
                        {
                            Debug.LogError($"[Validacion] animations no tiene 13 secuencias: {variant}");
                            errors++;
                        }
                    }
                }
            }

            if (errors == 0)
            {
                Debug.Log("<color=green>[Validacion] VALIDACION MAESTRA PASS: Todas las 7 variantes de Tuliluffy están íntegras.</color>");
                return true;
            }
            else
            {
                Debug.LogError($"[Validacion] VALIDACION MAESTRA FAIL: Se detectaron {errors} errores.");
                return false;
            }
        }
    }
}
#endif
