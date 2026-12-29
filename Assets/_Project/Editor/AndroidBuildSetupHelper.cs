#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace ProjectAether.EditorTools
{
    /// <summary>
    /// One-click Android build configurator: sets IL2CPP, ARM64, Landscape orientation,
    /// Minimum API 24 (Android 7.0), and ASTC texture compression for 60 FPS mobile playtesting.
    /// </summary>
    public static class AndroidBuildSetupHelper
    {
        [MenuItem("Project Aether/Configure Android Build (IL2CPP + ARM64 + ASTC)")]
        public static void ConfigureAndroidSettings()
        {
            PlayerSettings.companyName = "ProjectAetherStudio";
            PlayerSettings.productName = "Project Aether";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.projectaether.arpg");

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;

            Debug.Log("[ProjectAether] Android build settings configured: IL2CPP, ARM64, Landscape, Min API 24, ASTC.");
        }
    }
}
#endif
