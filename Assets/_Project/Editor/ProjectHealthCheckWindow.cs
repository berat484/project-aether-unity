#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using ProjectAether.Audio;
using ProjectAether.Combat;
using ProjectAether.Progression;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProjectAether.EditorTools
{
    /// <summary>
    /// One-click Unity Editor pre-playtest and build readiness validator.
    /// Checks URP, AnimeCelLit shader, Input System, scenes, core managers, and mobile draw/triangle budgets.
    /// </summary>
    public class ProjectHealthCheckWindow : EditorWindow
    {
        private readonly List<CheckResult> _results = new();
        private Vector2 _scroll;
        private bool _ran;

        private struct CheckResult
        {
            public string Area;
            public string Detail;
            public MessageType Level;
            public string FixLabel;
            public System.Action FixAction;
        }

        [MenuItem("Project Aether/QA/Full Playtest & Build Health Check", priority = 10)]
        public static void ShowWindow()
        {
            var win = GetWindow<ProjectHealthCheckWindow>("Aether Health Check");
            win.RunAllChecks();
        }

        private void OnGUI()
        {
            GUILayout.Label("Project Aether — Full Playtest & Build Health Check", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Run this before your first Playtest or Android/Windows build to catch missing URP settings, " +
                "shader issues, legacy Input Manager warnings, missing scene systems, or budget overruns.",
                MessageType.Info);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Re-Run Checks", GUILayout.Height(30))) RunAllChecks();
            if (GUILayout.Button("Build Windhaven", GUILayout.Height(30)))
            {
                WindhavenIslandSceneBuilder.BuildWindhavenIsland();
                RunAllChecks();
            }
            if (GUILayout.Button("Build GreyBox", GUILayout.Height(30)))
            {
                GreyBoxArenaSceneBuilder.BuildPlayableArena();
                RunAllChecks();
            }
            if (GUILayout.Button("Play Scene", GUILayout.Height(30)))
            {
                EditorApplication.isPlaying = true;
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(8);
            if (!_ran) return;

            int passed = 0;
            int errors = 0;
            foreach (var r in _results)
            {
                if (r.Level == MessageType.Info) passed++;
                else if (r.Level == MessageType.Error) errors++;
            }

            string summary = errors > 0
                ? $"Status: {errors} ERROR(S), {passed}/{_results.Count} OK — Fix errors before building."
                : $"Status: {passed}/{_results.Count} Checks OK — Ready for Playtest!";
            EditorGUILayout.HelpBox(summary, errors > 0 ? MessageType.Error : MessageType.Info);

            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            foreach (var r in _results)
            {
                EditorGUILayout.BeginHorizontal("box");
                string badge = r.Level == MessageType.Info ? "[PASS]" : (r.Level == MessageType.Warning ? "[WARN]" : "[FAIL]");
                GUILayout.Label($"{badge} {r.Area}", GUILayout.Width(190));
                GUILayout.Label(r.Detail, EditorStyles.wordWrappedMiniLabel);
                if (r.FixAction != null && GUILayout.Button(r.FixLabel ?? "Fix", GUILayout.Width(90)))
                {
                    r.FixAction.Invoke();
                    RunAllChecks();
                    GUIUtility.ExitGUI();
                }
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.EndScrollView();

            EditorGUILayout.Space(6);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Build Windows x64 (.exe)", GUILayout.Height(32)))
                AndroidBuildSetupHelper.BuildWindowsExecutable();
            if (GUILayout.Button("Build Android APK", GUILayout.Height(32)))
                AndroidBuildSetupHelper.BuildAndroidApk();
            EditorGUILayout.EndHorizontal();
        }

        private void RunAllChecks()
        {
            _results.Clear();
            _ran = true;

            CheckUrpPipeline();
            CheckAnimeCelShader();
            CheckInputSystemMode();
            CheckScenesExist();
            CheckActiveSceneSystems();
            CheckSceneBudget();
            CheckTextureSizes();

            Repaint();
        }

        private void CheckUrpPipeline()
        {
            bool hasUrp = GraphicsSettings.currentRenderPipeline != null;
            _results.Add(new CheckResult
            {
                Area = "URP Pipeline",
                Detail = hasUrp
                    ? $"Active RP: {GraphicsSettings.currentRenderPipeline.name}"
                    : "No RenderPipelineAsset assigned! AnimeCelLit will render pink/blank.",
                Level = hasUrp ? MessageType.Info : MessageType.Error
            });
        }

        private void CheckAnimeCelShader()
        {
            Shader s = Shader.Find("ProjectAether/URP/AnimeCelLit");
            bool ok = s != null && s.isSupported;
            _results.Add(new CheckResult
            {
                Area = "AnimeCelLit Shader",
                Detail = ok
                    ? "Found & supported on current graphics API."
                    : "Shader 'ProjectAether/URP/AnimeCelLit' missing or unsupported.",
                Level = ok ? MessageType.Info : MessageType.Error
            });
        }

        private void CheckInputSystemMode()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            int handler = -1;
            if (assets != null && assets.Length > 0)
            {
                var so = new SerializedObject(assets[0]);
                var prop = so.FindProperty("activeInputHandler");
                if (prop != null) handler = prop.intValue;
            }

            bool ok = handler == 1;
            _results.Add(new CheckResult
            {
                Area = "Input System",
                Detail = ok
                    ? "New Input System Only (1) — clean Unity 6 mode."
                    : $"activeInputHandler={handler}. Switch to New Input System Only to remove warnings.",
                Level = ok ? MessageType.Info : MessageType.Warning,
                FixLabel = "Switch",
                FixAction = AndroidBuildSetupHelper.SwitchToNewInputSystemOnly
            });
        }

        private void CheckScenesExist()
        {
            bool hasWindhaven = File.Exists("Assets/_Project/Scenes/WindhavenIsland.unity");
            bool hasGreyBox = File.Exists("Assets/_Project/Scenes/GreyBoxArena.unity");
            _results.Add(new CheckResult
            {
                Area = "Scenes",
                Detail = $"WindhavenIsland: {(hasWindhaven ? "OK" : "Not generated")} | GreyBoxArena: {(hasGreyBox ? "OK" : "Not generated")}",
                Level = (hasWindhaven && hasGreyBox) ? MessageType.Info : MessageType.Warning,
                FixLabel = "Sync List",
                FixAction = AndroidBuildSetupHelper.SyncBuildScenesList
            });
        }

        private void CheckActiveSceneSystems()
        {
            var active = EditorSceneManager.GetActiveScene();
            bool hasAudio = Object.FindAnyObjectByType<ProceduralAudioManager>() != null;
            bool hasJuice = Object.FindAnyObjectByType<CombatJuiceController>() != null;
            bool hasInv = Object.FindAnyObjectByType<PlayerInventoryManager>() != null;
            bool allOk = hasAudio && hasJuice && hasInv;

            _results.Add(new CheckResult
            {
                Area = "Scene Systems",
                Detail = $"[{active.name}] Audio:{(hasAudio ? "OK" : "MISSING")} Juice:{(hasJuice ? "OK" : "MISSING")} Inventory:{(hasInv ? "OK" : "MISSING")}",
                Level = allOk ? MessageType.Info : MessageType.Warning
            });
        }

        private void CheckSceneBudget()
        {
            var renderers = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
            int totalTris = 0;
            var uniqueMats = new HashSet<Material>();
            foreach (var r in renderers)
            {
                if (r is MeshRenderer && r.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh != null)
                    totalTris += mf.sharedMesh.triangles.Length / 3;
                foreach (var m in r.sharedMaterials)
                    if (m != null) uniqueMats.Add(m);
            }

            // Mobile target from docs/GDD.md §7: <= 200 draw calls / materials ideally batched
            bool ok = uniqueMats.Count <= 200;
            _results.Add(new CheckResult
            {
                Area = "Scene Budget",
                Detail = $"Renderers: {renderers.Length} | Approx Tris: {totalTris:N0} | Unique Mats: {uniqueMats.Count} (Mobile target <= 200 draw calls)",
                Level = ok ? MessageType.Info : MessageType.Warning
            });
        }

        private void CheckTextureSizes()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/_Project/Art" });
            int oversized = 0;
            foreach (string g in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp != null && imp.maxTextureSize > 2048) oversized++;
            }

            _results.Add(new CheckResult
            {
                Area = "Texture Budget",
                Detail = oversized == 0
                    ? $"All {guids.Length} texture(s) under Assets/_Project/Art respect <= 2048px cap."
                    : $"{oversized} texture(s) exceed 2048px cap.",
                Level = oversized == 0 ? MessageType.Info : MessageType.Warning
            });
        }
    }
}
#endif
