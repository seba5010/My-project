using UnityEngine;
using UnityEditor;
using UnityEditorInternal;
using VillaDelChef.Narrative;

namespace VillaDelChef.Core.Editor
{
    /// <summary>
    /// Editor tool to create the default CampaignContract asset.
    /// Accessible via Tools > Villa del Chef > Create Campaign Contract Asset
    /// </summary>
    public class CreateCampaignContractAsset
    {
        private const string DefaultAssetPath = "Assets/_Projet/Resources/CampaignContracts/Default.asset";

        [InitializeOnLoadMethod]
        private static void RepairEmptyDefaultAssetOnEditorLoad()
        {
            string absolutePath = System.IO.Path.GetFullPath(DefaultAssetPath);
            if (!System.IO.File.Exists(absolutePath) || new System.IO.FileInfo(absolutePath).Length > 0) return;

            CreateDefaultAssetSilent();
            Debug.Log("[CreateCampaignContractAsset] Se reparó el asset Default.asset vacío conservando su archivo meta.");
        }

        [MenuItem("Tools/Villa del Chef/Create Campaign Contract Asset", false, 200)]
        public static void CreateCampaignContractAssetMenu()
        {
            string assetPath = DefaultAssetPath;

            // Check if asset already exists
            CampaignContract existingAsset = AssetDatabase.LoadAssetAtPath<CampaignContract>(assetPath);
            if (existingAsset != null)
            {
                if (!EditorUtility.DisplayDialog(
                    "Campaign Contract Already Exists",
                    $"A CampaignContract asset already exists at:\n{assetPath}\n\nDo you want to re-initialize it with default chapters (CH01-CH12)?",
                    "Re-initialize", "Cancel"))
                {
                    return;
                }
            }

            // Create the CampaignContract asset
            CampaignContract contract = ScriptableObject.CreateInstance<CampaignContract>();
            contract.name = "Default";
            contract.contractID = "VDC_Campaign_Default";
            contract.campaignName = "Historia de la Villa";
            contract.currentState = CampaignContract.CampaignState.NotStarted;

            // Initialize with the 12 canonical chapters
            contract.InitializeDefaultContract();

            // Ensure directory exists
            string directory = System.IO.Path.GetDirectoryName(assetPath);
            if (!AssetDatabase.IsValidFolder(directory))
            {
                System.IO.Directory.CreateDirectory(directory);
                AssetDatabase.Refresh();
            }

            // Create or overwrite the asset
            SaveAssetPreservingMeta(contract, assetPath);
            EditorUtility.SetDirty(contract);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[CreateCampaignContractAsset] CampaignContract asset created/updated at: {assetPath}");
            Debug.Log($"[CreateCampaignContractAsset] Chapters initialized: {contract.chapters.Count} (CH01-CH12)");

            EditorUtility.DisplayDialog(
                "Campaign Contract Created",
                $"CampaignContract asset created successfully at:\n{assetPath}\n\n{contract.chapters.Count} canonical chapters (CH01-CH12) initialized.",
                "OK");
        }

        [MenuItem("Tools/Villa del Chef/Create Campaign Contract Asset", true)]
        public static bool ValidateCreateCampaignContractAsset()
        {
            return true; // Always available
        }

        /// <summary>
        /// Versión silenciosa para invocación batchmode sin modales bloqueantes.
        /// </summary>
        public static void CreateDefaultAssetSilent()
        {
            string assetPath = DefaultAssetPath;
            CampaignContract contract = ScriptableObject.CreateInstance<CampaignContract>();
            contract.name = "Default";
            contract.contractID = "VDC_Campaign_Default";
            contract.campaignName = "Historia de la Villa";
            contract.currentState = CampaignContract.CampaignState.NotStarted;

            contract.InitializeDefaultContract();

            string directory = System.IO.Path.GetDirectoryName(assetPath);
            if (!System.IO.Directory.Exists(directory))
            {
                System.IO.Directory.CreateDirectory(directory);
            }

            SaveAssetPreservingMeta(contract, assetPath);
            EditorUtility.SetDirty(contract);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[CreateCampaignContractAsset] Batch creation successful: {assetPath} with {contract.chapters.Count} chapters (CH01-CH12).");
        }

        private static void SaveAssetPreservingMeta(CampaignContract contract, string assetPath)
        {
            CampaignContract existing = AssetDatabase.LoadAssetAtPath<CampaignContract>(assetPath);
            if (existing != null)
            {
                EditorUtility.CopySerialized(contract, existing);
                EditorUtility.SetDirty(existing);
                Object.DestroyImmediate(contract);
            }
            else if (System.IO.File.Exists(System.IO.Path.GetFullPath(assetPath)))
            {
                InternalEditorUtility.SaveToSerializedFileAndForget(new Object[] { contract }, assetPath, true);
            }
            else
            {
                AssetDatabase.CreateAsset(contract, assetPath);
            }

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }
    }
}
