#if UNITY_EDITOR
using ProjectAether.Backend;
using ProjectAether.CameraSystem;
using ProjectAether.Character;
using ProjectAether.Combat;
using ProjectAether.Core.Events;
using ProjectAether.Economy;
using ProjectAether.Elements;
using ProjectAether.Progression;
using ProjectAether.UI;
using ProjectAether.VFX;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace ProjectAether.EditorTools
{
    /// <summary>
    /// One-click builder that configures URP GraphicsSettings, creates AnimeCel materials,
    /// colored character prefabs, and a fully wired playable Grey-Box Arena scene.
    /// </summary>
    public static class GreyBoxArenaSceneBuilder
    {
        private const string SO_ROOT = "Assets/_Project/ScriptableObjects";
        private const string SCENE_PATH = "Assets/_Project/Scenes/GreyBoxArena.unity";
        private const string URP_ASSET_PATH = "Assets/_Project/Settings/ProjectAether_URPAsset.asset";

        [MenuItem("Project Aether/1-Click Build Playable Grey-Box Arena", priority = 0)]
        public static void BuildPlayableArena()
        {
            EnsureUrpPipelineAssigned();
            ProjectAetherBootstrapWindow.GenerateAllAssets();
            EnsureFolder("Assets/_Project", "Materials");
            EnsureFolder("Assets/_Project", "Prefabs");
            EnsureFolder("Assets/_Project", "Scenes");

            var input = AssetDatabase.LoadAssetAtPath<CrossPlatformInputReader>($"{SO_ROOT}/Input/MainInputReader.asset");
            var staminaVar = AssetDatabase.LoadAssetAtPath<FloatVariable>($"{SO_ROOT}/Variables/PlayerStamina.asset");
            var reactionDb = AssetDatabase.LoadAssetAtPath<ElementReactionDatabase>($"{SO_ROOT}/Elements/ElementReactionDatabase.asset");
            var banner = AssetDatabase.LoadAssetAtPath<GachaBannerData>($"{SO_ROOT}/Economy/Banner_WindsOfAether.asset");

            var roster = ProceduralAnimeCharacterBuilder.BuildAllCharactersAndWeapons();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            BuildEnvironment();
            var player = BuildPlayer(input, staminaVar, reactionDb, roster);
            WireCamera(player.transform, input);
            BuildEnemies();
            BuildBackendAndMainHud(player, staminaVar, banner);
            MobileHudBuilder.CreateMobileHud();

            EditorSceneManager.SaveScene(scene, SCENE_PATH);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(SCENE_PATH, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("[ProjectAether] URP + Playable GreyBoxArena ready at " + SCENE_PATH + ". Press Play!");
        }

        private static void EnsureUrpPipelineAssigned()
        {
            if (GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset existingPipeline)
            {
                QualitySettings.renderPipeline = existingPipeline;
                return;
            }

            EnsureFolder("Assets/_Project", "Settings");
            var urpAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(URP_ASSET_PATH);
            if (urpAsset == null)
            {
                var rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                rendererData.name = "ProjectAether_URPRenderer";
                urpAsset = UniversalRenderPipelineAsset.Create(rendererData);
                AssetDatabase.CreateAsset(urpAsset, URP_ASSET_PATH);
                AssetDatabase.AddObjectToAsset(rendererData, urpAsset);
                AssetDatabase.SaveAssets();
            }

            GraphicsSettings.defaultRenderPipeline = urpAsset;
            QualitySettings.renderPipeline = urpAsset;
            Debug.Log("[ProjectAether] Assigned URP Render Pipeline Asset to Graphics & Quality Settings.");
        }

        private static void BuildEnvironment()
        {
            var ground = CreateBlock("Ground", new Vector3(0f, -0.5f, 0f), new Vector3(80f, 1f, 80f), CreateCelMat("Mat_Ground", new Color(0.38f, 0.58f, 0.36f)), 0);
            int climbLayer = LayerMask.NameToLayer("Climbable");
            int layer = climbLayer >= 0 ? climbLayer : 0;
            CreateBlock("ClimbWall_12m", new Vector3(0f, 6f, 16f), new Vector3(12f, 12f, 2f), CreateCelMat("Mat_ClimbWall", new Color(0.62f, 0.56f, 0.48f)), layer);
            CreateBlock("GlideTower_15m", new Vector3(-16f, 7.5f, 12f), new Vector3(6f, 15f, 6f), CreateCelMat("Mat_GlideTower", new Color(0.46f, 0.52f, 0.66f)), layer);
            _ = ground;
        }

        private static GameObject BuildPlayer(CrossPlatformInputReader input, FloatVariable staminaVar, ElementReactionDatabase db, CharacterData[] roster)
        {
            var go = new GameObject("Player");
            int pLayer = LayerMask.NameToLayer("Player");
            if (pLayer >= 0) go.layer = pLayer;
            go.transform.position = new Vector3(0f, 0.1f, 0f);

            var cc = go.AddComponent<CharacterController>();
            cc.center = new Vector3(0f, 1f, 0f);
            cc.height = 2f;

            var stamina = go.AddComponent<StaminaController>();
            SetRef(stamina, "_staminaVariable", staminaVar);

            var climb = go.AddComponent<WallClimbingController>();
            SetRef(climb, "_input", input);
            SetRef(climb, "_stamina", stamina);

            var move = go.AddComponent<ThirdPersonMovementController>();
            SetRef(move, "_input", input);
            SetRef(move, "_stamina", stamina);
            SetRef(move, "_climbing", climb);
            SetRef(move, "_cameraTransform", Camera.main != null ? Camera.main.transform : null);

            var party = go.AddComponent<PartyManager>();
            SetArrayRef(party, "_startingRoster", roster);

            var resolver = go.AddComponent<ElementalCombatResolver>();
            SetRef(resolver, "_reactionDatabase", db);
            SetMask(resolver, "_enemyLayerMask", "Enemy");

            var dmgSpawner = go.AddComponent<FloatingDamageSpawner>();
            SetRef(dmgSpawner, "_combatResolver", resolver);
            var vfxSpawner = go.AddComponent<ElementalVfxSpawner>();
            SetRef(vfxSpawner, "_combatResolver", resolver);

            var combat = go.AddComponent<PlayerCombatController>();
            SetRef(combat, "_input", input);
            SetRef(combat, "_party", party);
            SetRef(combat, "_combatResolver", resolver);
            SetRef(combat, "_damageSpawner", dmgSpawner);
            SetRef(combat, "_vfxSpawner", vfxSpawner);
            SetMask(combat, "_enemyLayerMask", "Enemy");

            go.AddComponent<HealthComponent>();
            var vitals = go.AddComponent<PlayerVitalsController>();
            SetRef(vitals, "_party", party);
            SetRef(vitals, "_movement", move);
            SetRef(vitals, "_stamina", stamina);
            SetRef(vitals, "_floatingText", dmgSpawner);
            var animDriver = go.AddComponent<CharacterAnimationDriver>();
            SetRef(animDriver, "_input", input);
            SetRef(animDriver, "_party", party);
            SetRef(animDriver, "_movement", move);
            SetRef(animDriver, "_climbing", climb);

            var starterWeapon = EnsureStarterWeaponAsset();
            var weaponBinder = go.AddComponent<WeaponSocketBinder>();
            SetRef(weaponBinder, "_party", party);
            SetRef(weaponBinder, "_defaultWeapon", starterWeapon);

            var desktop = go.AddComponent<DesktopInputAdapter>();
            SetRef(desktop, "_input", input);
            return go;
        }

        private static WeaponData EnsureStarterWeaponAsset()
        {
            EnsureFolder(SO_ROOT, "Weapons");
            string path = $"{SO_ROOT}/Weapons/wpn_iron_3.asset";
            var wpn = AssetDatabase.LoadAssetAtPath<WeaponData>(path);
            if (wpn != null) return wpn;
            wpn = ScriptableObject.CreateInstance<WeaponData>();
            wpn.WeaponId = "wpn_iron_3";
            wpn.DisplayName = "Aether Iron Blade";
            AssetDatabase.CreateAsset(wpn, path);
            return wpn;
        }

        private static void WireCamera(Transform target, CrossPlatformInputReader input)
        {
            if (Camera.main == null) return;
            var cam = Camera.main.gameObject.AddComponent<ThirdPersonOrbitCamera>();
            SetRef(cam, "_input", input);
            SetRef(cam, "_target", target);

            // Avoid colliding camera SphereCast with Player or Enemy colliders
            int excludeMask = 0;
            int pLayer = LayerMask.NameToLayer("Player");
            int eLayer = LayerMask.NameToLayer("Enemy");
            if (pLayer >= 0) excludeMask |= 1 << pLayer;
            if (eLayer >= 0) excludeMask |= 1 << eLayer;
            var so = new SerializedObject(cam);
            so.FindProperty("_obstacleLayers").intValue = ~excludeMask;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildEnemies()
        {
            var prefabs = ProceduralEnemyBuilder.BuildAllEnemyPrefabs();
            int enemyLayer = LayerMask.NameToLayer("Enemy");
            Vector3[] positions = { new(4f, 0f, 8f), new(-4f, 0f, 9f), new(0f, 0f, 11f) };

            for (int i = 0; i < positions.Length; i++)
            {
                var archetype = (EnemyArchetype)(i % 3);
                var affinity = (ElementType)((i % 3) + 1);

                var enemy = new GameObject($"Enemy_{archetype}_{i + 1}");
                enemy.transform.position = positions[i];
                if (enemyLayer >= 0) enemy.layer = enemyLayer;

                var col = enemy.AddComponent<CapsuleCollider>();
                col.center = new Vector3(0f, archetype == EnemyArchetype.MeleeSlime ? 0.6f : 1.05f, 0f);
                col.height = archetype == EnemyArchetype.MeleeSlime ? 1.2f : 2.1f;
                col.radius = archetype == EnemyArchetype.ShieldBruiser ? 0.72f : 0.55f;

                ProceduralEnemyBuilder.AttachVisual(enemy, ProceduralEnemyBuilder.GetPrefabForArchetype(prefabs, archetype), affinity);
                enemy.AddComponent<HealthComponent>();
                enemy.AddComponent<ElementalAuraComponent>();
                var ai = enemy.AddComponent<EnemyArchetypeAI>();
                var aso = new SerializedObject(ai);
                aso.FindProperty("_archetype").enumValueIndex = (int)archetype;
                aso.FindProperty("_affinity").enumValueIndex = (int)affinity;
                aso.ApplyModifiedPropertiesWithoutUndo();
                SetMask(ai, "_playerLayerMask", "Player");
                ArenaHudAndWorldBuilder.AttachOverheadHud(enemy, archetype == EnemyArchetype.MeleeSlime ? 1.65f : 2.65f);
            }
        }

        private static void BuildBackendAndMainHud(GameObject player, FloatVariable staminaVar, GachaBannerData banner)
        {
            var sys = new GameObject("GameSystems");
            sys.AddComponent<ProjectAether.Audio.ProceduralAudioManager>();
            sys.AddComponent<ProjectAether.Combat.CombatJuiceController>();
            sys.AddComponent<ProjectAether.UI.PerformanceOverlayHUD>();
            var mock = sys.AddComponent<LocalMockBackendService>();
            SetArrayRef(mock, "_banners", new Object[] { banner });
            var inv = sys.AddComponent<PlayerInventoryManager>();
            SetRef(inv, "_backendServiceComponent", mock);

            var hud = new GameObject("MainHUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            hud.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = hud.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var portraitGo = new GameObject("ActivePortrait", typeof(RectTransform), typeof(Image));
            portraitGo.transform.SetParent(hud.transform, false);
            var prt = portraitGo.GetComponent<RectTransform>();
            prt.anchorMin = prt.anchorMax = prt.pivot = new Vector2(0f, 1f);
            prt.anchoredPosition = new Vector2(20f, -20f);
            prt.sizeDelta = new Vector2(88f, 88f);
            var portraitImg = portraitGo.GetComponent<Image>();

            var activeText = CreateHudText(hud.transform, "ActiveCharText", new Vector2(120f, -38f), new Vector2(0f, 1f), 28);
            var reactText = CreateHudText(hud.transform, "ReactionText", new Vector2(0f, 140f), new Vector2(0.5f, 0.5f), 38);
            var party = player.GetComponent<PartyManager>();
            var feedback = hud.AddComponent<CombatFeedbackHudUI>();
            SetRef(feedback, "_party", party);
            SetRef(feedback, "_combatResolver", player.GetComponent<ElementalCombatResolver>());
            SetRef(feedback, "_activePortraitImage", portraitImg);
            SetRef(feedback, "_activeCharacterLabel", activeText);
            SetRef(feedback, "_reactionBannerLabel", reactText);

            ArenaHudAndWorldBuilder.AddStaminaBar(hud.transform, staminaVar);
            var rosterAsset = AssetDatabase.LoadAssetAtPath<CharacterRoster>($"{SO_ROOT}/Characters/MainCharacterRoster.asset");
            ArenaHudAndWorldBuilder.BuildWishAndUpgradeUi(hud.transform, inv, party, rosterAsset, banner);
            ArenaHudAndWorldBuilder.BuildBossAndTorchPuzzle(
                player.transform, inv,
                player.GetComponent<ElementalVfxSpawner>(),
                player.GetComponent<FloatingDamageSpawner>(),
                CreateCelMat("Mat_BossPyro", new Color(0.72f, 0.16f, 0.16f)),
                CreateCelMat("Mat_TorchUnlit", new Color(0.32f, 0.30f, 0.35f)),
                CreateCelMat("Mat_ChestLocked", new Color(0.35f, 0.28f, 0.42f)));
            PartySidebarHudBuilder.BuildPartySidebarHud(hud.transform, party);
            var statsModal = ArtifactAndCookingBuilder.BuildCampfiresAndModal(null, hud.transform, player.transform, inv, party);
            SetRef(player.GetComponent<PlayerCombatController>(), "_statsProvider", statsModal);
        }

        private static CharacterData WireCharPrefab(string assetPath, string tag, Color color)
        {
            var data = AssetDatabase.LoadAssetAtPath<CharacterData>(assetPath);
            if (data == null) return null;
            string prefabPath = $"Assets/_Project/Prefabs/Char_{tag}.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                var temp = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                Object.DestroyImmediate(temp.GetComponent<Collider>());
                temp.transform.localPosition = new Vector3(0f, 1f, 0f);
                temp.GetComponent<Renderer>().sharedMaterial = CreateCelMat($"Mat_{tag}", color);
                prefab = PrefabUtility.SaveAsPrefabAsset(temp, prefabPath);
                Object.DestroyImmediate(temp);
            }
            data.CharacterPrefab = prefab;
            EditorUtility.SetDirty(data);
            return data;
        }

        private static Material CreateCelMat(string name, Color tint)
        {
            string path = $"Assets/_Project/Materials/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            var shader = Shader.Find("ProjectAether/URP/AnimeCelLit") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(shader);
            mat.SetColor("_BaseColor", tint);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static GameObject CreateBlock(string name, Vector3 pos, Vector3 scale, Material mat, int layer)
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.SetPositionAndRotation(pos, Quaternion.identity);
            cube.transform.localScale = scale;
            cube.layer = layer;
            cube.GetComponent<Renderer>().sharedMaterial = mat;
            return cube;
        }

        private static Text CreateHudText(Transform parent, string name, Vector2 pos, Vector2 anchor, int size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(560f, 54f);
            var txt = go.GetComponent<Text>();
            txt.fontSize = size;
            txt.color = Color.white;
            return txt;
        }

        private static void SetRef(Object target, string field, Object value) { var so = new SerializedObject(target); so.FindProperty(field).objectReferenceValue = value; so.ApplyModifiedPropertiesWithoutUndo(); }
        private static void SetMask(Object target, string field, string layerName) { int l = LayerMask.NameToLayer(layerName); if (l < 0) return; var so = new SerializedObject(target); so.FindProperty(field).intValue = 1 << l; so.ApplyModifiedPropertiesWithoutUndo(); }
        private static void SetArrayRef(Object target, string field, Object[] values) { var so = new SerializedObject(target); var p = so.FindProperty(field); p.ClearArray(); for (int i = 0; i < values.Length; i++) { p.InsertArrayElementAtIndex(i); p.GetArrayElementAtIndex(i).objectReferenceValue = values[i]; } so.ApplyModifiedPropertiesWithoutUndo(); }
        private static void EnsureFolder(string parent, string child) { if (!AssetDatabase.IsValidFolder($"{parent}/{child}")) AssetDatabase.CreateFolder(parent, child); }
    }
}
#endif
