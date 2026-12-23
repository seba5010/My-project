using UnityEditor;
using UnityEditor.Build;

namespace VillaDelChef.Core.Editor
{
    public sealed class DeviceMusicBuildProcessor : BuildPlayerProcessor
    {
        public override void PrepareForBuild(BuildPlayerContext context)
        {
            BuildTarget target = context.BuildPlayerOptions.target;
            if (target == BuildTarget.StandaloneWindows || target == BuildTarget.StandaloneWindows64)
                context.AddAdditionalPathToStreamingAssets(
                    "Assets/_Projet/Scripts/Phone/DeviceNowPlaying.ps1", "DeviceNowPlaying.ps1");
        }
    }
}
