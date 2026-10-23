using UnityEngine;
using UnityEditor;
using VillaDelChef.Narrative;

namespace VillaDelChef.Core.Editor
{
    /// <summary>
    /// Editor tool to create the default CampaignContract asset.
    /// Accessible via Tools > Villa del Chef > Create Campaign Contract Asset
    /// </summary>
    public class CreateCampaignContractAsset
    {
        [MenuItem("Tools/Villa del Chef/Create Campaign Contract Asset", false, 200)]
        public static void CreateCampaignContractAssetMenu()
        {
            string assetPath = "Assets/_Projet/Resources/CampaignContracts/Default.asset";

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
            AssetDatabase.CreateAsset(contract, assetPath);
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
            string assetPath = "Assets/_Projet/Resources/CampaignContracts/Default.asset";
            CampaignContract contract = ScriptableObject.CreateInstance<CampaignContract>();
            contract.contractID = "VDC_Campaign_Default";
            contract.campaignName = "Historia de la Villa";
            contract.currentState = CampaignContract.CampaignState.NotStarted;

            contract.InitializeDefaultContract();

            string directory = System.IO.Path.GetDirectoryName(assetPath);
            if (!System.IO.Directory.Exists(directory))
            {
                System.IO.Directory.CreateDirectory(directory);
            }

            AssetDatabase.CreateAsset(contract, assetPath);
            EditorUtility.SetDirty(contract);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[CreateCampaignContractAsset] Batch creation successful: {assetPath} with {contract.chapters.Count} chapters (CH01-CH12).");
        }
    }
}
