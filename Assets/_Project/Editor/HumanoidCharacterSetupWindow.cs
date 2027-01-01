#if UNITY_EDITOR
using ProjectAether.Character;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ProjectAether.EditorTools
{
    /// <summary>
    /// One-click Editor tool to generate the ProjectAether Humanoid AnimatorController
    /// and bind any VRoid (.vrm) or Mixamo/Blender (.fbx) Humanoid model directly into
    /// a CharacterData asset with optional URP AnimeCelLit shader conversion.
    /// </summary>
    public class HumanoidCharacterSetupWindow : EditorWindow
    {
        private const string ANIM_FOLDER = "Assets/_Project/Animations";
        private const string CONTROLLER_PATH = "Assets/_Project/Animations/ProjectAether_Humanoid.controller";

        [SerializeField] private GameObject _sourceHumanoidPrefab;
        [SerializeField] private CharacterData _targetCharacterData;
        [SerializeField] private bool _convertMaterialsToAnimeCel = true;

        [MenuItem("Project Aether/Setup Humanoid Character & Animator", priority = 2)]
        public static void ShowWindow() => GetWindow<HumanoidCharacterSetupWindow>("Humanoid Character Setup");

        private void OnGUI()
        {
            GUILayout.Label("Project Aether — VRoid / Mixamo Character Setup", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "1) Click 'Create/Update Humanoid Animator' once.\n" +
                "2) Drag your VRoid (.vrm) or Mixamo (.fbx) prefab + target CharacterData (e.g. char_pyro_blade).\n" +
                "3) Click 'Bind Character to Project Aether' — then press Play!",
                MessageType.Info);

            if (GUILayout.Button("1. Create / Update Humanoid AnimatorController", GUILayout.Height(32)))
            {
                var ctrl = CreateOrLoadAnimatorController();
                Selection.activeObject = ctrl;
            }

            EditorGUILayout.Space(10);
            _sourceHumanoidPrefab = (GameObject)EditorGUILayout.ObjectField("VRoid / FBX Model", _sourceHumanoidPrefab, typeof(GameObject), false);
            _targetCharacterData = (CharacterData)EditorGUILayout.ObjectField("Target CharacterData", _targetCharacterData, typeof(CharacterData), false);
            _convertMaterialsToAnimeCel = EditorGUILayout.Toggle("Convert Materials to AnimeCelLit", _convertMaterialsToAnimeCel);

            EditorGUI.BeginDisabledGroup(_sourceHumanoidPrefab == null || _targetCharacterData == null);
            if (GUILayout.Button("2. Bind Character to Project Aether", GUILayout.Height(36)))
            {
                BindCharacterPrefab(_sourceHumanoidPrefab, _targetCharacterData, _convertMaterialsToAnimeCel);
            }
            EditorGUI.EndDisabledGroup();
        }

        public static AnimatorController CreateOrLoadAnimatorController()
        {
            if (!AssetDatabase.IsValidFolder("Assets/_Project")) AssetDatabase.CreateFolder("Assets", "_Project");
            if (!AssetDatabase.IsValidFolder(ANIM_FOLDER)) AssetDatabase.CreateFolder("Assets/_Project", "Animations");

            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(CONTROLLER_PATH);
            if (existing != null) return existing;

            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(CONTROLLER_PATH);
            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("IsGliding", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("IsClimbing", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("ComboStep", AnimatorControllerParameterType.Int);
            ctrl.AddParameter("TriggerAttack", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("TriggerSkill", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("TriggerBurst", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("TriggerJump", AnimatorControllerParameterType.Trigger);

            var sm = ctrl.layers[0].stateMachine;
            var idle = sm.AddState("Idle", new Vector3(240, 120, 0));
            var run = sm.AddState("Run", new Vector3(500, 120, 0));
            var jump = sm.AddState("Jump", new Vector3(240, 0, 0));
            var glide = sm.AddState("Glide", new Vector3(500, 0, 0));
            var climb = sm.AddState("Climb", new Vector3(500, -100, 0));
            var atk1 = sm.AddState("Attack1", new Vector3(120, 260, 0));
            var atk2 = sm.AddState("Attack2", new Vector3(340, 260, 0));
            var atk3 = sm.AddState("Attack3", new Vector3(560, 260, 0));
            var skill = sm.AddState("Skill", new Vector3(240, 360, 0));
            var burst = sm.AddState("Burst", new Vector3(480, 360, 0));
            sm.defaultState = idle;

            AddCondTransition(idle, run, AnimatorConditionMode.Greater, 0.1f, "Speed");
            AddCondTransition(run, idle, AnimatorConditionMode.Less, 0.1f, "Speed");
            AddAnyTransition(sm, jump, AnimatorConditionMode.If, 0f, "TriggerJump");
            AddCondTransition(jump, idle, AnimatorConditionMode.If, 0f, "IsGrounded");
            AddAnyTransition(sm, glide, AnimatorConditionMode.If, 0f, "IsGliding");
            AddCondTransition(glide, idle, AnimatorConditionMode.IfNot, 0f, "IsGliding");
            AddAnyTransition(sm, climb, AnimatorConditionMode.If, 0f, "IsClimbing");
            AddCondTransition(climb, idle, AnimatorConditionMode.IfNot, 0f, "IsClimbing");

            AddComboTransition(sm, atk1, 1);
            AddComboTransition(sm, atk2, 2);
            AddComboTransition(sm, atk3, 3);
            AddAnyTransition(sm, skill, AnimatorConditionMode.If, 0f, "TriggerSkill");
            AddAnyTransition(sm, burst, AnimatorConditionMode.If, 0f, "TriggerBurst");

            foreach (var combatState in new[] { atk1, atk2, atk3, skill, burst })
            {
                var exit = combatState.AddTransition(idle);
                exit.hasExitTime = true;
                exit.exitTime = 0.85f;
                exit.duration = 0.12f;
            }

            EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssets();
            Debug.Log("[ProjectAether] Created Humanoid AnimatorController at " + CONTROLLER_PATH);
            return ctrl;
        }

        private static void BindCharacterPrefab(GameObject sourcePrefab, CharacterData charData, bool convertCel)
        {
            var ctrl = CreateOrLoadAnimatorController();
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Prefabs")) AssetDatabase.CreateFolder("Assets/_Project", "Prefabs");

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(sourcePrefab);
            var animator = instance.GetComponentInChildren<Animator>();
            if (animator == null) animator = instance.AddComponent<Animator>();
            animator.runtimeAnimatorController = ctrl;
            animator.applyRootMotion = false;

            if (convertCel) ConvertMaterialsToAnimeCel(instance);

            string outPath = $"Assets/_Project/Prefabs/Humanoid_{charData.CharacterId}.prefab";
            var savedPrefab = PrefabUtility.SaveAsPrefabAsset(instance, outPath);
            DestroyImmediate(instance);

            Undo.RecordObject(charData, "Bind Humanoid Character Prefab");
            charData.CharacterPrefab = savedPrefab;
            EditorUtility.SetDirty(charData);
            AssetDatabase.SaveAssets();
            Debug.Log($"[ProjectAether] Bound '{savedPrefab.name}' -> '{charData.DisplayName}'. Press Play!");
        }

        private static void ConvertMaterialsToAnimeCel(GameObject root)
        {
            Shader celShader = Shader.Find("ProjectAether/URP/AnimeCelLit");
            if (celShader == null) return;
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Materials")) AssetDatabase.CreateFolder("Assets/_Project", "Materials");

            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null || mats[i].shader == celShader) continue;
                    Texture tex = mats[i].HasProperty("_MainTex") ? mats[i].GetTexture("_MainTex")
                                : (mats[i].HasProperty("_BaseMap") ? mats[i].GetTexture("_BaseMap") : null);
                    var celMat = new Material(celShader) { name = $"{mats[i].name}_AnimeCel" };
                    if (tex != null) celMat.SetTexture("_BaseMap", tex);
                    string matPath = AssetDatabase.GenerateUniqueAssetPath($"Assets/_Project/Materials/{celMat.name}.mat");
                    AssetDatabase.CreateAsset(celMat, matPath);
                    mats[i] = celMat;
                }
                r.sharedMaterials = mats;
            }
        }

        private static void AddCondTransition(AnimatorState from, AnimatorState to, AnimatorConditionMode mode, float threshold, string param)
        {
            var t = from.AddTransition(to);
            t.hasExitTime = false;
            t.duration = 0.12f;
            t.AddCondition(mode, threshold, param);
        }

        private static void AddAnyTransition(AnimatorStateMachine sm, AnimatorState to, AnimatorConditionMode mode, float threshold, string param)
        {
            var t = sm.AddAnyStateTransition(to);
            t.hasExitTime = false;
            t.duration = 0.08f;
            t.canTransitionToSelf = false;
            t.AddCondition(mode, threshold, param);
        }

        private static void AddComboTransition(AnimatorStateMachine sm, AnimatorState to, int step)
        {
            var t = sm.AddAnyStateTransition(to);
            t.hasExitTime = false;
            t.duration = 0.06f;
            t.canTransitionToSelf = false;
            t.AddCondition(AnimatorConditionMode.If, 0f, "TriggerAttack");
            t.AddCondition(AnimatorConditionMode.Equals, step, "ComboStep");
        }
    }
}
#endif
