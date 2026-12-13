#if UNITY_IOS
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;
using UnityEngine;
#endif

namespace Com.MMsGamingCo.Ricomet.Editor
{

    /// <summary>
    /// iOS build settings Unity's Player Settings can't set: the App Tracking Transparency
    /// prompt text (asked before ads start), the framework the prompt needs, and StoreKit for
    /// the App Store country check in AdConsent.
    /// </summary>
    public static class IosPostBuild
    {
        public const string TrackingDescription = "Lets us show ads that are more relevant to you. Ads keep Ricomet free.";

#if UNITY_IOS
        [PostProcessBuild(999)]
        public static void OnPostProcessBuild(BuildTarget target, string buildPath)
        {
            if (target != BuildTarget.iOS) return;

            string plistPath = Path.Combine(buildPath, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(plistPath);
            plist.root.SetString("NSUserTrackingUsageDescription", TrackingDescription);
            plist.WriteToFile(plistPath);

            string projectPath = PBXProject.GetPBXProjectPath(buildPath);
            var project = new PBXProject();
            project.ReadFromFile(projectPath);
            // Weak link so devices before iOS 14 still launch.
            project.AddFrameworkToProject(project.GetUnityFrameworkTargetGuid(), "AppTrackingTransparency.framework", true);
            project.AddFrameworkToProject(project.GetUnityFrameworkTargetGuid(), "StoreKit.framework", false);
            project.WriteToFile(projectPath);

            Debug.Log("IosPostBuild: added tracking description, AppTrackingTransparency and StoreKit.");
        }
#endif
    }

}
