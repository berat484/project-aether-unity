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
using ProjectAether.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace ProjectAether.EditorTools
{
    /// <summary>
    /// 1-Click Vertical Slice builder for the 500m x 500m "Windhaven Island" (Rüzgarlı Sığınak Adası)
    /// defined in docs/GDD.md: 5 POIs, 12 Treasure Chests, 4 Elemental Torch Puzzles,
    /// 3 Enemy Camps, Repeatable Domain Gate, Wind Current Updrafts, Statue of Aether,
    /// and the 120m Ancient Watchtower + Elemental Shield Boss Arena.
    /// </summary>
    public static class WindhavenIslandSceneBuilder
    {
        private const string SO_ROOT = "Assets/_Project/ScriptableObjects";
        private const string SCENE_PATH = "Assets/_Project/Scenes/WindhavenIsland.unity";
        private const string URP_ASSET_PATH = "Assets/_Project/Settings/ProjectAether_URPAsset.asset";
        private static ProceduralEnemyBuilder.EnemyPrefabSet _enemyPrefabs;

        [MenuItem("Project Aether/1-Click Build Windhaven Island (500m Vertical Slice)", priority = 0)]
        public static void BuildWindhavenIsland()
        {
            EnsureUrpPipeline();
            ProjectAetherBootstrapWindow.GenerateAllAssets();
            EnsureFolder("Assets/_Project", "Materials");
            EnsureFolder("Assets/_Project", "Prefabs");
            EnsureFolder("Assets/_Project", "Scenes");

            var input = AssetDatabase.LoadAssetAtPath<CrossPlatformInputReader>($"{SO_ROOT}/Input/MainInputReader.asset");
            var staminaVar = AssetDatabase.LoadAssetAtPath<FloatVariable>($"{SO_ROOT}/Variables/PlayerStamina.asset");
            var reactionDb = AssetDatabase.LoadAssetAtPath<ElementReactionDatabase>($"{SO_ROOT}/Elements/ElementReactionDatabase.asset");
            var banner = AssetDatabase.LoadAssetAtPath<GachaBannerData>($"{SO_ROOT}/Economy/Banner_WindsOfAether.asset");
            var roster = ProceduralAnimeCharacterBuilder.BuildAllCharactersAndWeapons();
            _enemyPrefabs = ProceduralEnemyBuilder.BuildAllEnemyPrefabs();
            var rosterAsset = AssetDatabase.LoadAssetAtPath<CharacterRoster>($"{SO_ROOT}/Characters/MainCharacterRoster.asset");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.68f, 0.84f, 0.96f, 1f);
            RenderSettings.fogDensity = 0.0022f;

            var mats = CreateIslandMaterials();
            var worldRoot = new GameObject("WindhavenIsland_World").transform;

            BuildBaseTerrainAndRoads(worldRoot, mats);
            var player = BuildPlayer(input, staminaVar, reactionDb, roster, new Vector3(0f, 1.2f, -152f));
            var orbitCam = WireCamera(player.transform, input);
            var vfx = player.GetComponent<ElementalVfxSpawner>();
            var dmg = player.GetComponent<FloatingDamageSpawner>();

            var sys = new GameObject("GameSystems");
            sys.AddComponent<ProjectAether.Audio.ProceduralAudioManager>();
            sys.AddComponent<ProjectAether.Combat.CombatJuiceController>();
            sys.AddComponent<ProjectAether.UI.PerformanceOverlayHUD>();
            var mock = sys.AddComponent<LocalMockBackendService>();
            SetArrayRef(mock, "_banners", new Object[] { banner });
            var inv = sys.AddComponent<PlayerInventoryManager>();
            SetRef(inv, "_backendServiceComponent", mock);

            // Build all 5 GDD POIs
            BuildSouthPierOnboarding(worldRoot, player.transform, inv, vfx, dmg, mats);
            Transform statueTransform = BuildCentralSanctuary(worldRoot, player, inv, vfx, dmg, mats);
            var vitals = player.AddComponent<PlayerVitalsController>();
            SetRef(vitals, "_party", player.GetComponent<PartyManager>());
            SetRef(vitals, "_movement", player.GetComponent<ThirdPersonMovementController>());
            SetRef(vitals, "_stamina", player.GetComponent<StaminaController>());
            SetRef(vitals, "_floatingText", dmg);
            SetRef(vitals, "_respawnPoint", statueTransform);
            BuildWestSunkenTemple(worldRoot, player.transform, inv, vfx, dmg, mats);
            BuildEastCrystalWaterfall(worldRoot, player.transform, inv, vfx, dmg, mats);
            BuildNorthWatchtowerAndBoss(worldRoot, player.transform, inv, vfx, dmg, mats);

            // Populate cel-shaded environment props and Day/Night atmosphere cycle
            Light sunLight = null;
            foreach (var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (light.type == LightType.Directional)
                {
                    sunLight = light;
                    break;
                }
            }
            WindhavenEnvironmentPropsBuilder.BuildEnvironmentProps(worldRoot, sunLight);

            // Build HUD + Compass + Wish/Party/Weapon Modal + Party Sidebar + Minimap + NPCs/Quests + Artifacts/Cooking + Mobile HUD
            var hud = BuildMainHud(worldRoot, player, staminaVar, inv, rosterAsset, banner, statueTransform);
            _ = hud;
            _ = orbitCam;
            MobileHudBuilder.CreateMobileHud();

            EditorSceneManager.SaveScene(scene, SCENE_PATH);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(SCENE_PATH, true),
                new EditorBuildSettingsScene("Assets/_Project/Scenes/GreyBoxArena.unity", true)
            };
            AssetDatabase.SaveAssets();
            Debug.Log("[ProjectAether] Windhaven Island (500m Vertical Slice) ready at " + SCENE_PATH + ". Press Play!");
        }

        private struct IslandMaterials
        {
            public Material Ocean, Grass, Cliff, Road, Wood, TempleStone, Waterfall, Crystal, Updraft, Enemy, Boss, Torch, Chest;
        }

        private static IslandMaterials CreateIslandMaterials() => new()
        {
            Ocean = CreateCelMat("Mat_WH_Ocean", new Color(0.14f, 0.46f, 0.72f)),
            Grass = CreateCelMat("Mat_WH_Grass", new Color(0.34f, 0.62f, 0.34f)),
            Cliff = CreateCelMat("Mat_WH_Cliff", new Color(0.54f, 0.50f, 0.46f)),
            Road = CreateCelMat("Mat_WH_Road", new Color(0.76f, 0.70f, 0.56f)),
            Wood = CreateCelMat("Mat_WH_Wood", new Color(0.52f, 0.34f, 0.20f)),
            TempleStone = CreateCelMat("Mat_WH_TempleStone", new Color(0.42f, 0.46f, 0.54f)),
            Waterfall = CreateCelMat("Mat_WH_Waterfall", new Color(0.28f, 0.78f, 0.98f)),
            Crystal = CreateCelMat("Mat_WH_Crystal", new Color(0.28f, 0.96f, 0.80f)),
            Updraft = CreateCelMat("Mat_WH_Updraft", new Color(0.45f, 0.95f, 0.84f)),
            Enemy = CreateCelMat("Mat_Enemy", new Color(0.28f, 0.24f, 0.34f)),
            Boss = CreateCelMat("Mat_BossPyro", new Color(0.72f, 0.16f, 0.16f)),
            Torch = CreateCelMat("Mat_TorchUnlit", new Color(0.32f, 0.30f, 0.35f)),
            Chest = CreateCelMat("Mat_ChestLocked", new Color(0.35f, 0.28f, 0.42f))
        };

        private static void BuildBaseTerrainAndRoads(Transform root, IslandMaterials m)
        {
            int climbLayer = GetClimbLayer();
            CreateBlock(root, "Ocean_Plane", new Vector3(0f, -3.5f, 0f), new Vector3(900f, 1f, 900f), m.Ocean, 0);
            CreateBlock(root, "Island_MainGround", new Vector3(0f, -0.5f, 0f), new Vector3(440f, 1f, 440f), m.Grass, 0);

            // Connecting roads (South -> Center -> West / East / North)
            CreateBlock(root, "Road_SouthToCenter", new Vector3(0f, 0.04f, -72f), new Vector3(7f, 0.1f, 144f), m.Road, 0);
            CreateBlock(root, "Road_CenterToWest", new Vector3(-62f, 0.04f, 8f), new Vector3(124f, 0.1f, 6f), m.Road, 0);
            CreateBlock(root, "Road_CenterToEast", new Vector3(62f, 0.04f, 8f), new Vector3(124f, 0.1f, 6f), m.Road, 0);
            CreateBlock(root, "Road_CenterToNorth", new Vector3(0f, 0.04f, 76f), new Vector3(8f, 0.1f, 140f), m.Road, 0);

            // Scenic perimeter hills
            CreateBlock(root, "Cliff_SW", new Vector3(-160f, 12f, -120f), new Vector3(55f, 24f, 45f), m.Cliff, climbLayer);
            CreateBlock(root, "Cliff_SE", new Vector3(160f, 14f, -120f), new Vector3(55f, 28f, 45f), m.Cliff, climbLayer);
            CreateBlock(root, "Cliff_NW", new Vector3(-155f, 18f, 130f), new Vector3(60f, 36f, 50f), m.Cliff, climbLayer);
            CreateBlock(root, "Cliff_NE", new Vector3(155f, 20f, 130f), new Vector3(60f, 40f, 50f), m.Cliff, climbLayer);
        }

        private static void BuildSouthPierOnboarding(Transform root, Transform player, PlayerInventoryManager inv, ElementalVfxSpawner vfx, FloatingDamageSpawner dmg, IslandMaterials m)
        {
            var poi = new GameObject("POI_1_SouthCoastalPier").transform;
            poi.SetParent(root);
            int climbLayer = GetClimbLayer();

            // Wooden pier & arch
            CreateBlock(poi, "CoastalPier_Deck", new Vector3(0f, 0.2f, -162f), new Vector3(12f, 0.5f, 28f), m.Wood, 0);
            CreateBlock(poi, "Onboarding_ClimbWall", new Vector3(-14f, 4.5f, -135f), new Vector3(10f, 9f, 3f), m.Cliff, climbLayer);
            CreateBlock(poi, "Onboarding_GlidePlatform", new Vector3(-14f, 9.2f, -130f), new Vector3(10f, 0.6f, 8f), m.Road, 0);
            CreateUpdraft(poi, "Updraft_SouthOnboarding", new Vector3(12f, 6f, -135f), 12f, m.Updraft);

            // First Vaporize tutorial enemy pair + Starter Chest #1
            SpawnEnemyCamp(poi, "Camp_Onboarding", new Vector3(0f, 1f, -112f), 2, m.Enemy, 450f);
            CreateChest(poi, "Chest_01_PierWelcome", new Vector3(-14f, 10.1f, -129f), player, inv, vfx, dmg, m.Chest, null, 3000, 80, 3);
        }

        private static Transform BuildCentralSanctuary(Transform root, GameObject player, PlayerInventoryManager inv, ElementalVfxSpawner vfx, FloatingDamageSpawner dmg, IslandMaterials m)
        {
            var poi = new GameObject("POI_2_CentralSanctuary").transform;
            poi.SetParent(root);

            // Plaza + Statue of Aether
            CreateBlock(poi, "Sanctuary_Plaza", new Vector3(0f, 0.4f, 0f), new Vector3(36f, 0.8f, 36f), m.Road, 0);
            var statueBase = CreateBlock(poi, "StatueOfAether", new Vector3(0f, 3.8f, 0f), new Vector3(3.2f, 6.4f, 3.2f), m.Crystal, 0);
            CreateBlock(poi, "Statue_Crown", new Vector3(0f, 7.6f, 0f), new Vector3(1.6f, 1.6f, 1.6f), m.Crystal, 0);

            var statueComp = statueBase.AddComponent<StatueOfAetherInteractable>();
            SetRef(statueComp, "_playerTransform", player.transform);
            SetRef(statueComp, "_party", player.GetComponent<PartyManager>());
            SetRef(statueComp, "_stamina", player.GetComponent<StaminaController>());
            SetRef(statueComp, "_vfxSpawner", vfx);
            SetRef(statueComp, "_floatingText", dmg);

            // Village cottages
            CreateBlock(poi, "VillageHouse_West", new Vector3(-24f, 3f, -10f), new Vector3(9f, 6f, 8f), m.Wood, 0);
            CreateBlock(poi, "VillageHouse_East", new Vector3(24f, 3f, -10f), new Vector3(9f, 6f, 8f), m.Wood, 0);
            CreateUpdraft(poi, "Updraft_VillageRoof", new Vector3(-24f, 6f, -2f), 12f, m.Updraft);

            // Open village chests (#2, #3)
            CreateChest(poi, "Chest_02_VillageRoof", new Vector3(-24f, 6.6f, -10f), player.transform, inv, vfx, dmg, m.Chest, null, 3500, 80, 4);
            CreateChest(poi, "Chest_03_EastGarden", new Vector3(26f, 0.6f, 8f), player.transform, inv, vfx, dmg, m.Chest, null, 3500, 80, 4);

            // Puzzle #1: 2 Pyro Torches -> Chest #4
            var t1 = CreateTorch(poi, "Puzzle1_PyroTorch_A", new Vector3(14f, 1.4f, -14f), ElementType.Pyro, m.Torch);
            var t2 = CreateTorch(poi, "Puzzle1_PyroTorch_B", new Vector3(18f, 1.4f, -14f), ElementType.Pyro, m.Torch);
            CreateChest(poi, "Chest_04_PyroPuzzle", new Vector3(16f, 1.4f, -17f), player.transform, inv, vfx, dmg, m.Chest, new[] { t1, t2 }, 5000, 160, 6);

            return statueBase.transform;
        }

        private static void BuildWestSunkenTemple(Transform root, Transform player, PlayerInventoryManager inv, ElementalVfxSpawner vfx, FloatingDamageSpawner dmg, IslandMaterials m)
        {
            var poi = new GameObject("POI_3_WestSunkenTemple").transform;
            poi.SetParent(root);

            CreateBlock(poi, "Temple_Floor", new Vector3(-125f, 0.1f, 15f), new Vector3(44f, 0.4f, 44f), m.TempleStone, 0);
            CreateBlock(poi, "Temple_Pillar_NW", new Vector3(-140f, 6f, 30f), new Vector3(3.5f, 12f, 3.5f), m.TempleStone, GetClimbLayer());
            CreateBlock(poi, "Temple_Pillar_NE", new Vector3(-110f, 6f, 30f), new Vector3(3.5f, 12f, 3.5f), m.TempleStone, GetClimbLayer());
            CreateBlock(poi, "Temple_Pillar_SW", new Vector3(-140f, 6f, 0f), new Vector3(3.5f, 12f, 3.5f), m.TempleStone, GetClimbLayer());
            CreateBlock(poi, "Temple_Pillar_SE", new Vector3(-110f, 6f, 0f), new Vector3(3.5f, 12f, 3.5f), m.TempleStone, GetClimbLayer());

            // Repeatable Domain Gate
            var gate = CreateBlock(poi, "DomainGate_SunkenTrial", new Vector3(-125f, 3.5f, 32f), new Vector3(7f, 7f, 1.6f), m.Crystal, 0);
            var domainComp = gate.AddComponent<DomainChallengeGate>();
            SetRef(domainComp, "_playerTransform", player);
            SetRef(domainComp, "_inventory", inv);
            SetRef(domainComp, "_vfxSpawner", vfx);
            SetRef(domainComp, "_floatingText", dmg);
            SetRef(domainComp, "_enemyMaterial", m.Enemy);
            SetRef(domainComp, "_enemyVisualPrefab", _enemyPrefabs.MagePrefab);

            // Enemy Camp #1 + Puzzle #2 (Electro Torches -> Chest #5) + Open Chest #6
            SpawnEnemyCamp(poi, "Camp_TempleRuins", new Vector3(-125f, 1f, 12f), 3, m.Enemy, 700f);
            var e1 = CreateTorch(poi, "Puzzle2_ElectroTorch_A", new Vector3(-136f, 1.1f, 15f), ElementType.Electro, m.Torch);
            var e2 = CreateTorch(poi, "Puzzle2_ElectroTorch_B", new Vector3(-136f, 1.1f, 20f), ElementType.Electro, m.Torch);
            CreateChest(poi, "Chest_05_ElectroPuzzle", new Vector3(-141f, 0.9f, 17.5f), player, inv, vfx, dmg, m.Chest, new[] { e1, e2 }, 6000, 160, 6);
            CreateChest(poi, "Chest_06_TemplePillar", new Vector3(-110f, 12.6f, 30f), player, inv, vfx, dmg, m.Chest, null, 4500, 100, 5);
        }

        private static void BuildEastCrystalWaterfall(Transform root, Transform player, PlayerInventoryManager inv, ElementalVfxSpawner vfx, FloatingDamageSpawner dmg, IslandMaterials m)
        {
            var poi = new GameObject("POI_4_EastCrystalWaterfall").transform;
            poi.SetParent(root);
            int climbLayer = GetClimbLayer();

            // Two-tier waterfall cliff + water column + pool
            CreateBlock(poi, "Waterfall_LowerCliff", new Vector3(132f, 6f, 15f), new Vector3(36f, 12f, 44f), m.Cliff, climbLayer);
            CreateBlock(poi, "Waterfall_UpperCliff", new Vector3(144f, 14f, 15f), new Vector3(24f, 16f, 32f), m.Cliff, climbLayer);
            CreateBlock(poi, "Waterfall_Stream", new Vector3(114f, 11f, 15f), new Vector3(2.2f, 22f, 9f), m.Waterfall, 0);
            CreateBlock(poi, "Waterfall_Pool", new Vector3(106f, 0.08f, 15f), new Vector3(18f, 0.2f, 24f), m.Waterfall, 0);

            // Updrafts for gliding up the waterfall
            CreateUpdraft(poi, "Updraft_WaterfallLow", new Vector3(108f, 8f, 2f), 16f, m.Updraft);
            CreateUpdraft(poi, "Updraft_WaterfallHigh", new Vector3(124f, 17f, 28f), 14f, m.Updraft);

            // Enemy Camp #2 + Puzzle #3 (Hydro Torches -> Chest #7) + Cliff Chests #8 & #9
            SpawnEnemyCamp(poi, "Camp_WaterfallBasin", new Vector3(92f, 1f, 15f), 3, m.Enemy, 700f);
            var h1 = CreateTorch(poi, "Puzzle3_HydroTorch_A", new Vector3(124f, 12.8f, 8f), ElementType.Hydro, m.Torch);
            var h2 = CreateTorch(poi, "Puzzle3_HydroTorch_B", new Vector3(124f, 12.8f, 22f), ElementType.Hydro, m.Torch);
            CreateChest(poi, "Chest_07_HydroPuzzle", new Vector3(126f, 12.6f, 15f), player, inv, vfx, dmg, m.Chest, new[] { h1, h2 }, 6000, 160, 6);
            CreateChest(poi, "Chest_08_WaterfallSummit", new Vector3(144f, 22.6f, 15f), player, inv, vfx, dmg, m.Chest, null, 5500, 120, 5);
            CreateChest(poi, "Chest_09_BasinShore", new Vector3(102f, 0.6f, 30f), player, inv, vfx, dmg, m.Chest, null, 3500, 80, 4);
        }

        private static void BuildNorthWatchtowerAndBoss(Transform root, Transform player, PlayerInventoryManager inv, ElementalVfxSpawner vfx, FloatingDamageSpawner dmg, IslandMaterials m)
        {
            var poi = new GameObject("POI_5_NorthAncientWatchtower").transform;
            poi.SetParent(root);
            int climbLayer = GetClimbLayer();

            // Approach camp (#3)
            SpawnEnemyCamp(poi, "Camp_NorthApproach", new Vector3(0f, 1f, 95f), 3, m.Enemy, 750f);

            // Boss Arena Platform
            CreateBlock(poi, "BossArena_Floor", new Vector3(0f, 1.0f, 155f), new Vector3(48f, 2f, 48f), m.TempleStone, 0);
            CreateBlock(poi, "BossArena_Ramp", new Vector3(0f, 0.6f, 126f), new Vector3(12f, 1.2f, 14f), m.Road, 0);

            // 120m Ancient Watchtower Landmark behind the Boss Arena (climbable + 3 chained updrafts)
            CreateBlock(poi, "Watchtower_120m_Spire", new Vector3(0f, 60f, 192f), new Vector3(14f, 120f, 14f), m.Cliff, climbLayer);
            CreateBlock(poi, "Watchtower_SummitDeck", new Vector3(0f, 120.5f, 192f), new Vector3(18f, 1f, 18f), m.Crystal, 0);
            CreateUpdraft(poi, "Updraft_TowerTier1", new Vector3(-11f, 22f, 185f), 42f, m.Updraft);
            CreateUpdraft(poi, "Updraft_TowerTier2", new Vector3(11f, 62f, 185f), 44f, m.Updraft);
            CreateUpdraft(poi, "Updraft_TowerTier3", new Vector3(0f, 102f, 180f), 42f, m.Updraft);

            // Stylized 3D Mechanical Elemental Shield Boss
            int enemyLayer = LayerMask.NameToLayer("Enemy");
            int playerLayer = LayerMask.NameToLayer("Player");
            var boss = new GameObject("Boss_PyroGuardian");
            boss.transform.SetParent(poi);
            boss.transform.position = new Vector3(0f, 2.0f, 160f);
            if (enemyLayer >= 0) boss.layer = enemyLayer;
            var bossCol = boss.AddComponent<CapsuleCollider>();
            bossCol.center = new Vector3(0f, 2.0f, 0f);
            bossCol.height = 4.0f;
            bossCol.radius = 1.25f;
            ProceduralEnemyBuilder.AttachVisual(boss, _enemyPrefabs.BossPrefab);
            boss.AddComponent<HealthComponent>();
            boss.AddComponent<ElementalAuraComponent>();
            var bossAi = boss.AddComponent<ElementalShieldBossAI>();
            SetRef(bossAi, "_inventory", inv);
            if (playerLayer >= 0)
            {
                var so = new SerializedObject(bossAi);
                so.FindProperty("_playerLayerMask").intValue = 1 << playerLayer;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            ArenaHudAndWorldBuilder.AttachOverheadHud(boss, 4.6f);

            // Puzzle #4 (Anemo Torches -> Chest #11), Summit Luxurious Chest #10, Boss Chest #12
            var a1 = CreateTorch(poi, "Puzzle4_AnemoTorch_A", new Vector3(-18f, 2.8f, 150f), ElementType.Anemo, m.Torch);
            var a2 = CreateTorch(poi, "Puzzle4_AnemoTorch_B", new Vector3(18f, 2.8f, 150f), ElementType.Anemo, m.Torch);
            CreateChest(poi, "Chest_10_WatchtowerSummit120m", new Vector3(0f, 121.6f, 192f), player, inv, vfx, dmg, m.Chest, null, 15000, 320, 12);
            CreateChest(poi, "Chest_11_AnemoPuzzle", new Vector3(0f, 2.6f, 144f), player, inv, vfx, dmg, m.Chest, new[] { a1, a2 }, 6500, 160, 6);
            CreateChest(poi, "Chest_12_BossSanctum", new Vector3(0f, 2.6f, 174f), player, inv, vfx, dmg, m.Chest, null, 10000, 240, 10);
        }

        private static GameObject BuildPlayer(CrossPlatformInputReader input, FloatVariable staminaVar, ElementReactionDatabase db, CharacterData[] roster, Vector3 spawnPos)
        {
            var go = new GameObject("Player");
            int pLayer = LayerMask.NameToLayer("Player");
            if (pLayer >= 0) go.layer = pLayer;
            go.transform.position = spawnPos;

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
            var animDriver = go.AddComponent<CharacterAnimationDriver>();
            SetRef(animDriver, "_input", input);
            SetRef(animDriver, "_party", party);
            SetRef(animDriver, "_movement", move);
            SetRef(animDriver, "_climbing", climb);

            var starterWeapon = AssetDatabase.LoadAssetAtPath<WeaponData>($"{SO_ROOT}/Weapons/wpn_pyro_blade.asset");
            var weaponBinder = go.AddComponent<WeaponSocketBinder>();
            SetRef(weaponBinder, "_party", party);
            SetRef(weaponBinder, "_defaultWeapon", starterWeapon);

            var desktop = go.AddComponent<DesktopInputAdapter>();
            SetRef(desktop, "_input", input);
            return go;
        }

        private static ThirdPersonOrbitCamera WireCamera(Transform target, CrossPlatformInputReader input)
        {
            if (Camera.main == null) return null;
            Camera.main.farClipPlane = 1200f;
            var cam = Camera.main.gameObject.AddComponent<ThirdPersonOrbitCamera>();
            SetRef(cam, "_input", input);
            SetRef(cam, "_target", target);

            int excludeMask = 0;
            int pLayer = LayerMask.NameToLayer("Player");
            int eLayer = LayerMask.NameToLayer("Enemy");
            if (pLayer >= 0) excludeMask |= 1 << pLayer;
            if (eLayer >= 0) excludeMask |= 1 << eLayer;
            var so = new SerializedObject(cam);
            so.FindProperty("_obstacleLayers").intValue = ~excludeMask;
            so.ApplyModifiedPropertiesWithoutUndo();
            return cam;
        }

        private static GameObject BuildMainHud(Transform worldRoot, GameObject player, FloatVariable staminaVar, PlayerInventoryManager inv, CharacterRoster rosterAsset, GachaBannerData banner, Transform statueTransform)
        {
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

            PartyManager party = player.GetComponent<PartyManager>();
            var activeText = CreateHudText(hud.transform, "ActiveCharText", new Vector2(120f, -38f), new Vector2(0f, 1f), 26);
            var reactText = CreateHudText(hud.transform, "ReactionText", new Vector2(0f, 140f), new Vector2(0.5f, 0.5f), 38);
            var feedback = hud.AddComponent<CombatFeedbackHudUI>();
            SetRef(feedback, "_party", party);
            SetRef(feedback, "_combatResolver", player.GetComponent<ElementalCombatResolver>());
            SetRef(feedback, "_activePortraitImage", portraitGo.GetComponent<Image>());
            SetRef(feedback, "_activeCharacterLabel", activeText);
            SetRef(feedback, "_reactionBannerLabel", reactText);

            // Top-center Exploration Compass HUD
            var compassText = CreateHudText(hud.transform, "IslandCompassText", new Vector2(0f, -26f), new Vector2(0.5f, 1f), 20);
            compassText.alignment = TextAnchor.MiddleCenter;
            compassText.GetComponent<RectTransform>().sizeDelta = new Vector2(920f, 36f);
            var compass = hud.AddComponent<IslandCompassHudUI>();
            SetRef(compass, "_playerTransform", player.transform);
            SetRef(compass, "_statueTeleportTarget", statueTransform);
            SetRef(compass, "_compassText", compassText);

            var cso = new SerializedObject(compass);
            var pois = cso.FindProperty("_pointsOfInterest");
            var markers = new[]
            {
                ("South: Coastal Pier", new Vector3(0f, 0f, -155f), 36f),
                ("Center: Sanctuary & Statue", new Vector3(0f, 0f, 0f), 38f),
                ("West: Sunken Temple & Domain", new Vector3(-125f, 0f, 15f), 40f),
                ("East: Crystal Waterfall", new Vector3(125f, 0f, 15f), 42f),
                ("North: 120m Watchtower & Boss", new Vector3(0f, 0f, 155f), 48f)
            };
            pois.arraySize = markers.Length;
            for (int i = 0; i < markers.Length; i++)
            {
                var elem = pois.GetArrayElementAtIndex(i);
                elem.FindPropertyRelative("DisplayName").stringValue = markers[i].Item1;
                elem.FindPropertyRelative("WorldPosition").vector3Value = markers[i].Item2;
                elem.FindPropertyRelative("DiscoveryRadius").floatValue = markers[i].Item3;
            }
            cso.ApplyModifiedPropertiesWithoutUndo();

            ArenaHudAndWorldBuilder.AddStaminaBar(hud.transform, staminaVar);
            ArenaHudAndWorldBuilder.BuildWishAndUpgradeUi(hud.transform, inv, party, rosterAsset, banner);
            PartySidebarHudBuilder.BuildPartySidebarHud(hud.transform, party);
            InteractiveMinimapBuilder.BuildMinimapHud(hud.transform, player.transform);
            WindhavenNpcAndQuestBuilder.BuildNpcsAndQuestSystem(worldRoot, hud.transform, player, inv);
            var statsModal = ArtifactAndCookingBuilder.BuildCampfiresAndModal(worldRoot, hud.transform, player.transform, inv, party);
            SetRef(player.GetComponent<PlayerCombatController>(), "_statsProvider", statsModal);
            return hud;
        }

        private static void SpawnEnemyCamp(Transform parent, string campName, Vector3 center, int count, Material mat, float hp)
        {
            _ = mat;
            int enemyLayer = LayerMask.NameToLayer("Enemy");
            for (int i = 0; i < count; i++)
            {
                float angle = (i / (float)count) * Mathf.PI * 2f;
                Vector3 pos = new(center.x + Mathf.Cos(angle) * 4.8f, 0f, center.z + Mathf.Sin(angle) * 4.8f);
                var archetype = (EnemyArchetype)(i % 3);
                var affinity = (ElementType)((i % 3) + 1); // Pyro, Hydro, Electro

                var enemy = new GameObject($"{campName}_{archetype}_{i + 1}");
                enemy.transform.SetParent(parent);
                enemy.transform.position = pos;
                if (enemyLayer >= 0) enemy.layer = enemyLayer;

                var col = enemy.AddComponent<CapsuleCollider>();
                col.center = new Vector3(0f, archetype == EnemyArchetype.MeleeSlime ? 0.6f : 1.05f, 0f);
                col.height = archetype == EnemyArchetype.MeleeSlime ? 1.2f : 2.1f;
                col.radius = archetype == EnemyArchetype.ShieldBruiser ? 0.72f : 0.55f;

                ProceduralEnemyBuilder.AttachVisual(enemy, ProceduralEnemyBuilder.GetPrefabForArchetype(_enemyPrefabs, archetype), affinity);

                var hc = enemy.AddComponent<HealthComponent>();
                var hso = new SerializedObject(hc);
                hso.FindProperty("_maxHealth").floatValue = archetype == EnemyArchetype.ShieldBruiser ? hp * 1.45f : hp;
                hso.ApplyModifiedPropertiesWithoutUndo();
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

        private static ElementalTorch CreateTorch(Transform parent, string name, Vector3 pos, ElementType element, Material mat)
        {
            int enemyLayer = LayerMask.NameToLayer("Enemy");
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(0.75f, 0.9f, 0.75f);
            if (enemyLayer >= 0) go.layer = enemyLayer;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            go.AddComponent<ElementalAuraComponent>();
            var torch = go.AddComponent<ElementalTorch>();
            var so = new SerializedObject(torch);
            so.FindProperty("_requiredElement").enumValueIndex = (int)element;
            so.FindProperty("_flameRenderer").objectReferenceValue = go.GetComponent<Renderer>();
            so.FindProperty("_litColor").colorValue = ElementalVfxSpawner.GetElementColor(element);
            so.ApplyModifiedPropertiesWithoutUndo();
            return torch;
        }

        private static void CreateChest(Transform parent, string name, Vector3 pos, Transform player, PlayerInventoryManager inv, ElementalVfxSpawner vfx, FloatingDamageSpawner dmg, Material mat, ElementalTorch[] torches, int gold, int shards, int xpBooks)
        {
            var chest = GameObject.CreatePrimitive(PrimitiveType.Cube);
            chest.name = name;
            chest.transform.SetParent(parent);
            chest.transform.position = pos;
            chest.transform.localScale = new Vector3(1.4f, 1.1f, 1.0f);
            chest.GetComponent<Renderer>().sharedMaterial = mat;
            var comp = chest.AddComponent<TreasureChestInteractable>();
            var so = new SerializedObject(comp);
            so.FindProperty("_inventory").objectReferenceValue = inv;
            so.FindProperty("_playerTransform").objectReferenceValue = player;
            so.FindProperty("_chestRenderer").objectReferenceValue = chest.GetComponent<Renderer>();
            so.FindProperty("_vfxSpawner").objectReferenceValue = vfx;
            so.FindProperty("_floatingText").objectReferenceValue = dmg;
            so.FindProperty("_goldReward").intValue = gold;
            so.FindProperty("_shardReward").intValue = shards;
            so.FindProperty("_xpBookReward").intValue = xpBooks;
            if (torches != null && torches.Length > 0)
            {
                var arr = so.FindProperty("_requiredTorches");
                arr.arraySize = torches.Length;
                for (int i = 0; i < torches.Length; i++)
                    arr.GetArrayElementAtIndex(i).objectReferenceValue = torches[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateUpdraft(Transform parent, string name, Vector3 pos, float height, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(4.5f, height * 0.5f, 4.5f);
            go.GetComponent<Renderer>().sharedMaterial = mat;
            var col = go.GetComponent<Collider>();
            if (col != null) col.isTrigger = true;
            go.AddComponent<WindCurrentUpdraft>();
        }

        private static GameObject CreateBlock(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, int layer)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent);
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.layer = layer;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static Text CreateHudText(Transform parent, string name, Vector2 pos, Vector2 anchor, int size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(600f, 52f);
            var text = go.GetComponent<Text>();
            text.fontSize = size;
            text.color = Color.white;
            text.alignment = TextAnchor.MiddleLeft;
            return text;
        }

        private static int GetClimbLayer()
        {
            int l = LayerMask.NameToLayer("Climbable");
            return l >= 0 ? l : 0;
        }

        private static void EnsureUrpPipeline()
        {
            if (GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset existing)
            {
                QualitySettings.renderPipeline = existing;
                return;
            }
            EnsureFolder("Assets/_Project", "Settings");
            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(URP_ASSET_PATH);
            if (urp == null)
            {
                var r = ScriptableObject.CreateInstance<UniversalRendererData>();
                r.name = "ProjectAether_URPRenderer";
                urp = UniversalRenderPipelineAsset.Create(r);
                AssetDatabase.CreateAsset(urp, URP_ASSET_PATH);
                AssetDatabase.AddObjectToAsset(r, urp);
                AssetDatabase.SaveAssets();
            }
            GraphicsSettings.defaultRenderPipeline = urp;
            QualitySettings.renderPipeline = urp;
        }

        private static Material CreateCelMat(string name, Color color)
        {
            string path = $"Assets/_Project/Materials/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            Shader shader = Shader.Find("ProjectAether/URP/AnimeCelLit") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(shader);
            mat.SetColor("_BaseColor", color);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static void EnsureFolder(string parent, string child) { if (!AssetDatabase.IsValidFolder($"{parent}/{child}")) AssetDatabase.CreateFolder(parent, child); }
        private static void SetRef(Object target, string field, Object value) { var so = new SerializedObject(target); so.FindProperty(field).objectReferenceValue = value; so.ApplyModifiedPropertiesWithoutUndo(); }
        private static void SetArrayRef(Object target, string field, Object[] values)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            prop.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        private static void SetMask(Object target, string field, string layerName)
        {
            int layer = LayerMask.NameToLayer(layerName);
            if (layer < 0) return;
            var so = new SerializedObject(target);
            so.FindProperty(field).intValue = 1 << layer;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
#endif
