#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using ProjectAether.Character;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ProjectAether.EditorTools
{
    /// <summary>
    /// Audits the project's readiness to transition from procedural/grey-box placeholders
    /// to real 3D VRoid/Mixamo/Blender assets, real Animator clips, LODGroups, and AnimeCelLit materials.
    /// Also provides one-click batch converters for newly imported FBX/VRM prefabs.
    /// </summary>
    public class AssetMigrationAuditWindow : EditorWindow
    {
        private const string CONTROLLER_PATH = "Assets/_Project/Animations/ProjectAether_Humanoid.controller";

        private static readonly string[] RequiredAnimStates =
        {
            "Idle", "Run", "Jump", "Glide", "Climb", "Attack1", "Attack2", "Attack3", "Skill", "Burst"
        };

        private Vector2 _scroll;
        private readonly List<AuditRow> _rows = new();
        private bool _hasAudited;

        private struct AuditRow
        {
            public string Category;
            public string Name;
            public string Status;
            public MessageType Level;
            public UnityEngine.Object Asset;
        }

        [MenuItem("Project Aether/Real 3D Asset Migration & Audit", priority = 3)]
        public static void ShowWindow()
        {
            var win = GetWindow<AssetMigrationAuditWindow>("3D Asset Audit");
            win.RunAudit();
        }

        private void OnGUI()
        {
            GUILayout.Label("Project Aether — Real 3D Asset & Animation Migration", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Tracks which characters, enemies, animations, audio clips, and materials are still procedural placeholders " +
                "vs. production assets (.fbx/.vrm/.glb + Animator clips + LODGroup + AnimeCelLit).",
                MessageType.Info);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Run Project Audit", GUILayout.Height(30))) RunAudit();
            if (GUILayout.Button("Generate LODGroup on Selected", GUILayout.Height(30))) AddLodGroupToSelected();
            if (GUILayout.Button("Convert Selected Mats -> AnimeCelLit", GUILayout.Height(30))) ConvertSelectedMaterialsToCel();
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(8);
            if (!_hasAudited) return;

            int okCount = 0;
            foreach (var r in _rows) if (r.Level == MessageType.Info) okCount++;
            float pct = _rows.Count > 0 ? (okCount / (float)_rows.Count) * 100f : 0f;

            EditorGUILayout.LabelField($"Production Asset Readiness: {okCount}/{_rows.Count} ({pct:0.0}%)", EditorStyles.boldLabel);
            Rect barRect = GUILayoutUtility.GetRect(18, 18, "TextField");
            EditorGUI.ProgressBar(barRect, pct / 100f, $"{pct:0}% Real Assets Bound");

            EditorGUILayout.Space(6);
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            foreach (var row in _rows)
            {
                EditorGUILayout.BeginHorizontal("box");
                string badge = row.Level == MessageType.Info ? "[OK]" : (row.Level == MessageType.Warning ? "[PLACEHOLDER]" : "[MISSING]");
                GUILayout.Label($"{badge} {row.Category}: {row.Name}", GUILayout.Width(280));
                GUILayout.Label(row.Status, EditorStyles.wordWrappedMiniLabel);
                if (row.Asset != null && GUILayout.Button("Ping", GUILayout.Width(48)))
                    EditorGUIUtility.PingObject(row.Asset);
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.EndScrollView();
        }

        private void RunAudit()
        {
            _rows.Clear();
            _hasAudited = true;

            AuditModelFiles();
            AuditAudioFiles();
            AuditCharacters();
            AuditAnimatorController();

            Repaint();
        }

        private void AuditModelFiles()
        {
            string[] modelGuids = AssetDatabase.FindAssets("t:Model", new[] { "Assets/_Project" });
            _rows.Add(new AuditRow
            {
                Category = "3D Models",
                Name = "FBX/VRM/GLB files",
                Status = modelGuids.Length > 0
                    ? $"{modelGuids.Length} imported 3D model asset(s) found."
                    : "0 imported meshes found. Import real character/enemy/env models under Assets/_Project/Art/.",
                Level = modelGuids.Length > 0 ? MessageType.Info : MessageType.Warning
            });
        }

        private void AuditAudioFiles()
        {
            string[] audioGuids = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/_Project/Audio" });
            _rows.Add(new AuditRow
            {
                Category = "Audio",
                Name = "BGM/SFX clips",
                Status = audioGuids.Length > 0
                    ? $"{audioGuids.Length} audio clip(s) found under Assets/_Project/Audio."
                    : "0 audio files found (using ProceduralAudioManager synth). Drop .wav/.ogg clips into override slots.",
                Level = audioGuids.Length > 0 ? MessageType.Info : MessageType.Warning
            });
        }

        private void AuditCharacters()
        {
            string[] charGuids = AssetDatabase.FindAssets("t:CharacterData", new[] { "Assets/_Project" });
            if (charGuids.Length == 0)
            {
                _rows.Add(new AuditRow
                {
                    Category = "Character",
                    Name = "CharacterData",
                    Status = "No CharacterData assets yet. Run Project Aether → Setup MVP Assets.",
                    Level = MessageType.Error
                });
                return;
            }

            foreach (string guid in charGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var data = AssetDatabase.LoadAssetAtPath<CharacterData>(path);
                if (data == null) continue;

                bool hasPrefab = data.CharacterPrefab != null;
                bool isProcedural = hasPrefab && data.CharacterPrefab.GetComponentInChildren<ProceduralCharacterRig>(true) != null;
                bool hasLod = hasPrefab && data.CharacterPrefab.GetComponentInChildren<LODGroup>(true) != null;

                string status = !hasPrefab
                    ? "No prefab bound."
                    : (isProcedural
                        ? "Using ProceduralCharacterRig placeholder. Swap via 'Setup Humanoid Character & Animator'."
                        : $"Real prefab bound{(hasLod ? " + LODGroup" : " (no LODGroup yet)")}.");

                MessageType level = (!hasPrefab) ? MessageType.Error : (isProcedural ? MessageType.Warning : MessageType.Info);
                _rows.Add(new AuditRow
                {
                    Category = "Character",
                    Name = string.IsNullOrEmpty(data.DisplayName) ? data.CharacterId : data.DisplayName,
                    Status = status,
                    Level = level,
                    Asset = data
                });
            }
        }

        private void AuditAnimatorController()
        {
            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(CONTROLLER_PATH);
            if (ctrl == null)
            {
                _rows.Add(new AuditRow
                {
                    Category = "Animator",
                    Name = "ProjectAether_Humanoid",
                    Status = "Controller not created yet. Run 'Setup Humanoid Character & Animator' → Step 1.",
                    Level = MessageType.Warning
                });
                return;
            }

            var states = ctrl.layers[0].stateMachine.states;
            var foundWithMotion = new HashSet<string>(StringComparer.Ordinal);
            foreach (var cs in states)
            {
                if (cs.state != null && cs.state.motion != null)
                    foundWithMotion.Add(cs.state.name);
            }

            int missing = 0;
            var missingNames = new List<string>();
            foreach (string req in RequiredAnimStates)
            {
                if (!foundWithMotion.Contains(req))
                {
                    missing++;
                    missingNames.Add(req);
                }
            }

            _rows.Add(new AuditRow
            {
                Category = "Animator",
                Name = "Humanoid Clips",
                Status = missing == 0
                    ? "All 10 required animation states have assigned Motion clips."
                    : $"{missing}/{RequiredAnimStates.Length} states missing clips: {string.Join(", ", missingNames)}.",
                Level = missing == 0 ? MessageType.Info : MessageType.Warning,
                Asset = ctrl
            });
        }

        private static void AddLodGroupToSelected()
        {
            var go = Selection.activeGameObject;
            if (go == null)
            {
                EditorUtility.DisplayDialog("3D Asset Audit", "Select a prefab or GameObject in the Hierarchy/Project first.", "OK");
                return;
            }

            var renderers = go.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                EditorUtility.DisplayDialog("3D Asset Audit", "No Renderers found on selected object.", "OK");
                return;
            }

            var lodGroup = go.GetComponent<LODGroup>();
            if (lodGroup == null) lodGroup = go.AddComponent<LODGroup>();
            var lods = new[]
            {
                new LOD(0.45f, renderers),
                new LOD(0.18f, renderers),
                new LOD(0.05f, Array.Empty<Renderer>()) // Cull at very small screen size for mobile budget
            };
            lodGroup.SetLODs(lods);
            lodGroup.RecalculateBounds();
            EditorUtility.SetDirty(go);
            Debug.Log($"[ProjectAether] Configured LODGroup (cull @ 5% screen height) on '{go.name}'. Assign decimated LOD1/LOD2 meshes to maximize mobile savings.");
        }

        private static void ConvertSelectedMaterialsToCel()
        {
            var go = Selection.activeGameObject;
            if (go == null)
            {
                EditorUtility.DisplayDialog("3D Asset Audit", "Select a GameObject/Prefab with Renderers first.", "OK");
                return;
            }

            Shader celShader = Shader.Find("ProjectAether/URP/AnimeCelLit");
            if (celShader == null)
            {
                EditorUtility.DisplayDialog("3D Asset Audit", "Shader 'ProjectAether/URP/AnimeCelLit' not found.", "OK");
                return;
            }

            if (!AssetDatabase.IsValidFolder("Assets/_Project/Materials"))
                AssetDatabase.CreateFolder("Assets/_Project", "Materials");

            int converted = 0;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null || mats[i].shader == celShader) continue;
                    Texture tex = mats[i].HasProperty("_BaseMap") ? mats[i].GetTexture("_BaseMap")
                                : (mats[i].HasProperty("_MainTex") ? mats[i].GetTexture("_MainTex") : null);
                    Color tint = mats[i].HasProperty("_BaseColor") ? mats[i].GetColor("_BaseColor")
                               : (mats[i].HasProperty("_Color") ? mats[i].GetColor("_Color") : Color.white);

                    var celMat = new Material(celShader) { name = $"{mats[i].name}_AnimeCel" };
                    if (tex != null) celMat.SetTexture("_BaseMap", tex);
                    if (celMat.HasProperty("_BaseColor")) celMat.SetColor("_BaseColor", tint);

                    string matPath = AssetDatabase.GenerateUniqueAssetPath($"Assets/_Project/Materials/{celMat.name}.mat");
                    AssetDatabase.CreateAsset(celMat, matPath);
                    mats[i] = celMat;
                    changed = true;
                    converted++;
                }
                if (changed) r.sharedMaterials = mats;
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[ProjectAether] Converted {converted} material(s) on '{go.name}' to URP/AnimeCelLit.");
        }
    }
}
#endif
