#if UNITY_EDITOR
using System.IO;
using ProjectAether.Backend;
using ProjectAether.Progression;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ProjectAether.EditorTools
{
    /// <summary>
    /// One-click Android build configurator, APK builder, Unity 6 New Input System switcher,
    /// and UGS Cloud Code live backend toggle.
    /// </summary>
    public static class AndroidBuildSetupHelper
    {
        [MenuItem("Project Aether/Build/Configure Android Build (IL2CPP + ARM64 + ASTC)", priority = 30)]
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

        [MenuItem("Project Aether/Build/Build Android APK (Windhaven Island)", priority = 31)]
        public static void BuildAndroidApk()
        {
            ConfigureAndroidSettings();

            string islandScene = "Assets/_Project/Scenes/WindhavenIsland.unity";
            if (!File.Exists(islandScene))
            {
                WindhavenIslandSceneBuilder.BuildWindhavenIsland();
            }

            string outDir = "Builds/Android";
            Directory.CreateDirectory(outDir);
            string apkPath = Path.Combine(outDir, "ProjectAether.apk");

            var options = new BuildPlayerOptions
            {
                scenes = new[] { islandScene },
                locationPathName = apkPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == BuildResult.Succeeded)
                Debug.Log($"[ProjectAether] Android APK built successfully: {apkPath} ({report.summary.totalSize / (1024f * 1024f):F1} MB)");
            else
                Debug.LogError($"[ProjectAether] Android APK build failed: {report.summary.result}. Ensure Android Build Support + SDK/NDK is installed in Unity Hub.");
        }

        [MenuItem("Project Aether/Build/Build Android Dev APK (Profiler Enabled)", priority = 32)]
        public static void BuildAndroidDevApk()
        {
            ConfigureAndroidSettings();
            string islandScene = "Assets/_Project/Scenes/WindhavenIsland.unity";
            if (!File.Exists(islandScene)) WindhavenIslandSceneBuilder.BuildWindhavenIsland();

            string outDir = "Builds/Android";
            Directory.CreateDirectory(outDir);
            string apkPath = Path.Combine(outDir, "ProjectAether_Dev.apk");

            var options = new BuildPlayerOptions
            {
                scenes = new[] { islandScene },
                locationPathName = apkPath,
                target = BuildTarget.Android,
                options = BuildOptions.Development | BuildOptions.ConnectWithProfiler
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == BuildResult.Succeeded)
                Debug.Log($"[ProjectAether] Android Dev APK built: {apkPath} ({report.summary.totalSize / (1024f * 1024f):F1} MB)");
            else
                Debug.LogError($"[ProjectAether] Android Dev APK failed: {report.summary.result}");
        }

        [MenuItem("Project Aether/Build/Build Windows x64 (.exe)", priority = 33)]
        public static void BuildWindowsExecutable()
        {
            string islandScene = "Assets/_Project/Scenes/WindhavenIsland.unity";
            if (!File.Exists(islandScene)) WindhavenIslandSceneBuilder.BuildWindhavenIsland();

            string outDir = "Builds/Windows";
            Directory.CreateDirectory(outDir);
            string exePath = Path.Combine(outDir, "ProjectAether.exe");

            var options = new BuildPlayerOptions
            {
                scenes = new[] { islandScene },
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == BuildResult.Succeeded)
                Debug.Log($"[ProjectAether] Windows x64 build succeeded: {exePath} ({report.summary.totalSize / (1024f * 1024f):F1} MB)");
            else
                Debug.LogError($"[ProjectAether] Windows x64 build failed: {report.summary.result}. Ensure Windows Build Support is installed.");
        }

        [MenuItem("Project Aether/Build/Sync Build Settings Scene List", priority = 34)]
        public static void SyncBuildScenesList()
        {
            var list = new System.Collections.Generic.List<EditorBuildSettingsScene>();
            string island = "Assets/_Project/Scenes/WindhavenIsland.unity";
            string arena = "Assets/_Project/Scenes/GreyBoxArena.unity";
            if (File.Exists(island)) list.Add(new EditorBuildSettingsScene(island, true));
            if (File.Exists(arena)) list.Add(new EditorBuildSettingsScene(arena, true));
            EditorBuildSettings.scenes = list.ToArray();
            Debug.Log($"[ProjectAether] Synced {list.Count} scene(s) into Build Settings.");
        }

        [MenuItem("Project Aether/Setup/Fix Input Manager Warning (Switch to New Input System)", priority = 40)]
        public static void SwitchToNewInputSystemOnly()
        {
            var settingsAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (settingsAssets == null || settingsAssets.Length == 0)
            {
                Debug.LogWarning("[ProjectAether] Could not load ProjectSettings.asset.");
                return;
            }

            var so = new SerializedObject(settingsAssets[0]);
            var prop = so.FindProperty("activeInputHandler");
            if (prop != null)
            {
                prop.intValue = 1; // 1 = Input System Package (New) only -> eliminates Unity 6 Input Manager warning
                so.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets();
                Debug.Log("[ProjectAether] Switched activeInputHandler to New Input System Only (1). Restart Unity Editor if prompted to clear the deprecation warning.");
            }
        }

        [MenuItem("Project Aether/Backend/Toggle UGS Cloud Code (Define UGS_ENABLED)", priority = 50)]
        public static void ToggleUgsCloudCodeDefine()
        {
            bool enabledStandalone = ToggleDefineForTarget(NamedBuildTarget.Standalone, "UGS_ENABLED");
            ToggleDefineForTarget(NamedBuildTarget.Android, "UGS_ENABLED");

            var inv = Object.FindAnyObjectByType<PlayerInventoryManager>();
            if (inv != null)
            {
                MonoBehaviour targetBackend;
                if (enabledStandalone)
                {
                    var ugs = inv.GetComponent<UgsCloudBackendService>();
                    if (ugs == null) ugs = inv.gameObject.AddComponent<UgsCloudBackendService>();
                    targetBackend = ugs;
                }
                else
                {
                    var mock = inv.GetComponent<LocalMockBackendService>();
                    if (mock == null) mock = inv.gameObject.AddComponent<LocalMockBackendService>();
                    targetBackend = mock;
                }

                var so = new SerializedObject(inv);
                so.FindProperty("_backendServiceComponent").objectReferenceValue = targetBackend;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            Debug.Log($"[ProjectAether] UGS_ENABLED is now {(enabledStandalone ? "ENABLED (UgsCloudBackendService)" : "DISABLED (LocalMockBackendService)")}.");
        }

        private static bool ToggleDefineForTarget(NamedBuildTarget target, string symbol)
        {
            string current = PlayerSettings.GetScriptingDefineSymbols(target);
            bool has = current.Contains(symbol);
            string updated;
            if (has)
            {
                updated = current.Replace(symbol + ";", "").Replace(";" + symbol, "").Replace(symbol, "");
            }
            else
            {
                updated = string.IsNullOrEmpty(current) ? symbol : current + ";" + symbol;
            }
            PlayerSettings.SetScriptingDefineSymbols(target, updated);
            return !has;
        }
    }
}
#endif
