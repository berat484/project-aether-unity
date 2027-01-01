#if UNITY_EDITOR
using ProjectAether.World;
using UnityEditor;
using UnityEngine;

namespace ProjectAether.EditorTools
{
    /// <summary>
    /// Populates Windhaven Island with mobile-friendly stylized cel-shaded environment props
    /// (shared materials, 24 trees, 14 mossy boulder clusters, 2 wooden bridges, 3 floating sky
    /// islands with Aether crystals and an updraft column, and 10 roadside lanterns) plus the
    /// DayNightAtmosphereController.
    /// </summary>
    public static class WindhavenEnvironmentPropsBuilder
    {
        private const string MAT_ROOT = "Assets/_Project/Materials";

        private struct PropMaterials
        {
            public Material Trunk;
            public Material FoliageBright;
            public Material FoliageDark;
            public Material FoliageBlossom;
            public Material MossRock;
            public Material BridgeWood;
            public Material Iron;
            public Material LanternGlow;
            public Material SkyIslandStone;
            public Material AetherCrystal;
            public Material Updraft;
        }

        private readonly struct TreePlacement
        {
            public readonly Vector2 PosXZ;
            public readonly float Scale;
            public readonly int Variant; // 0 = bright sphere canopy, 1 = dark cube-tiered canopy, 2 = blossom canopy

            public TreePlacement(float x, float z, float scale, int variant)
            {
                PosXZ = new Vector2(x, z);
                Scale = scale;
                Variant = variant;
            }
        }

        private readonly struct BoulderPlacement
        {
            public readonly Vector2 PosXZ;
            public readonly float Scale;
            public readonly float Yaw;

            public BoulderPlacement(float x, float z, float scale, float yaw)
            {
                PosXZ = new Vector2(x, z);
                Scale = scale;
                Yaw = yaw;
            }
        }

        private readonly struct SkyIslandPlacement
        {
            public readonly string Name;
            public readonly Vector3 Position;
            public readonly Vector2 RadiusXZ;
            public readonly float Depth;
            public readonly int CrystalCount;

            public SkyIslandPlacement(string name, Vector3 position, float radiusX, float radiusZ, float depth, int crystalCount)
            {
                Name = name;
                Position = position;
                RadiusXZ = new Vector2(radiusX, radiusZ);
                Depth = depth;
                CrystalCount = crystalCount;
            }
        }

        /// <summary>
        /// Builds the DayNightCycle controller and Windhaven_Props hierarchy under <paramref name="worldRoot"/>.
        /// Safe to call repeatedly; replaces any previous DayNightCycle / Windhaven_Props children.
        /// </summary>
        public static void BuildEnvironmentProps(Transform worldRoot, Light sunLight)
        {
            if (worldRoot == null)
            {
                Debug.LogWarning("[WindhavenProps] worldRoot is null; skipping environment prop generation.");
                return;
            }

            RemoveExistingChild(worldRoot, "DayNightCycle");
            RemoveExistingChild(worldRoot, "Windhaven_Props");

            AttachDayNightController(worldRoot, sunLight);

            var propsRoot = new GameObject("Windhaven_Props").transform;
            propsRoot.SetParent(worldRoot, false);

            var mats = CreateOrLoadSharedMaterials();

            BuildTrees(propsRoot, mats);
            BuildBoulderClusters(propsRoot, mats);
            BuildBridges(propsRoot, mats);
            BuildFloatingSkyIslands(propsRoot, mats);
            BuildRoadsideLanterns(propsRoot, mats);

            Debug.Log("[WindhavenProps] Built DayNightCycle + 24 trees, 14 boulder clusters, 2 bridges, 3 sky islands (+updraft), and 10 lanterns.");
        }

        private static void AttachDayNightController(Transform worldRoot, Light sunLight)
        {
            var dayNightGo = new GameObject("DayNightCycle");
            dayNightGo.transform.SetParent(worldRoot, false);
            var controller = dayNightGo.AddComponent<DayNightAtmosphereController>();

            if (sunLight != null)
            {
                var so = new SerializedObject(controller);
                var sunProp = so.FindProperty("_sunLight");
                if (sunProp != null)
                {
                    sunProp.objectReferenceValue = sunLight;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }

        private static PropMaterials CreateOrLoadSharedMaterials()
        {
            EnsureFolder("Assets/_Project", "Materials");
            Shader shader = Shader.Find("ProjectAether/URP/AnimeCelLit")
                ?? Shader.Find("Universal Render Pipeline/Lit")
                ?? Shader.Find("Standard");

            Material existingUpdraft = AssetDatabase.LoadAssetAtPath<Material>($"{MAT_ROOT}/Mat_WH_Updraft.mat");

            return new PropMaterials
            {
                Trunk = GetOrCreateMaterial("Mat_Prop_Trunk", shader, new Color(0.42f, 0.27f, 0.16f, 1f), new Color(0.24f, 0.14f, 0.10f, 1f), 0.25f),
                FoliageBright = GetOrCreateMaterial("Mat_Prop_FoliageBright", shader, new Color(0.26f, 0.62f, 0.28f, 1f), new Color(0.16f, 0.36f, 0.24f, 1f), 0.40f),
                FoliageDark = GetOrCreateMaterial("Mat_Prop_FoliageDark", shader, new Color(0.18f, 0.46f, 0.24f, 1f), new Color(0.11f, 0.26f, 0.20f, 1f), 0.35f),
                FoliageBlossom = GetOrCreateMaterial("Mat_Prop_FoliageBlossom", shader, new Color(0.92f, 0.62f, 0.72f, 1f), new Color(0.58f, 0.36f, 0.50f, 1f), 0.55f),
                MossRock = GetOrCreateMaterial("Mat_Prop_MossRock", shader, new Color(0.44f, 0.47f, 0.42f, 1f), new Color(0.26f, 0.28f, 0.30f, 1f), 0.25f),
                BridgeWood = GetOrCreateMaterial("Mat_Prop_BridgeWood", shader, new Color(0.48f, 0.31f, 0.18f, 1f), new Color(0.28f, 0.17f, 0.12f, 1f), 0.25f),
                Iron = GetOrCreateMaterial("Mat_Prop_Iron", shader, new Color(0.22f, 0.23f, 0.27f, 1f), new Color(0.12f, 0.12f, 0.16f, 1f), 0.50f),
                LanternGlow = GetOrCreateMaterial("Mat_Prop_LanternGlow", shader, new Color(1.00f, 0.80f, 0.36f, 1f), new Color(0.96f, 0.72f, 0.30f, 1f), 1.00f),
                SkyIslandStone = GetOrCreateMaterial("Mat_Prop_SkyIslandStone", shader, new Color(0.52f, 0.54f, 0.60f, 1f), new Color(0.32f, 0.34f, 0.44f, 1f), 0.40f),
                AetherCrystal = GetOrCreateMaterial("Mat_Prop_AetherCrystal", shader, new Color(0.26f, 0.96f, 0.86f, 1f), new Color(0.22f, 0.82f, 0.78f, 1f), 1.15f),
                Updraft = existingUpdraft != null
                    ? existingUpdraft
                    : GetOrCreateMaterial("Mat_Prop_Updraft", shader, new Color(0.45f, 0.95f, 0.84f, 1f), new Color(0.35f, 0.82f, 0.76f, 1f), 1.00f)
            };
        }

        private static Material GetOrCreateMaterial(string matName, Shader shader, Color baseColor, Color shadowColor, float rimStrength)
        {
            string path = $"{MAT_ROOT}/{matName}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;

            mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
            else if (mat.HasProperty("_Color")) mat.SetColor("_Color", baseColor);

            if (mat.HasProperty("_ShadowColor")) mat.SetColor("_ShadowColor", shadowColor);
            if (mat.HasProperty("_RimStrength")) mat.SetFloat("_RimStrength", rimStrength);

            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static void BuildTrees(Transform parent, PropMaterials mats)
        {
            var group = new GameObject("Trees").transform;
            group.SetParent(parent, false);

            // 24 trees positioned along roads, Sanctuary perimeter, waterfall shore, and pier cliffs.
            // Strictly clear of road centers (x ~= 0, z ~= 8), POIs, and the boss arena (x in [-26,26], z in [128,185]).
            var placements = new TreePlacement[]
            {
                // South road flanks (6)
                new(-14f, -102f, 1.05f, 0),
                new( 14f, -100f, 0.95f, 1),
                new(-12f,  -74f, 1.15f, 1),
                new( 13f,  -70f, 1.00f, 0),
                new(-15f,  -44f, 1.10f, 0),
                new( 14f,  -42f, 1.02f, 1),

                // Sanctuary perimeter (6)
                new(-28f, -24f, 1.15f, 2),
                new( 28f, -24f, 1.10f, 2),
                new(-36f,  -6f, 1.05f, 0),
                new( 36f,  -6f, 1.08f, 1),
                new(-24f,  24f, 1.12f, 2),
                new( 24f,  24f, 1.16f, 2),

                // North road flanks south of Boss Arena z=128 (4)
                new(-14f, 44f, 1.05f, 1),
                new( 14f, 48f, 1.12f, 0),
                new(-16f, 86f, 1.18f, 0),
                new( 16f, 92f, 1.04f, 1),

                // Waterfall shore & East road flanks (4)
                new( 56f, -4f, 1.08f, 0),
                new( 72f, 22f, 1.14f, 1),
                new( 94f, 34f, 1.02f, 2),
                new( 92f, -8f, 1.10f, 0),

                // Coastal Pier cliffs & West road flanks (4)
                new(-24f, -152f, 1.20f, 1),
                new( 24f, -152f, 1.16f, 0),
                new(-64f,   -4f, 1.06f, 1),
                new(-78f,   22f, 1.12f, 0)
            };

            for (int i = 0; i < placements.Length; i++)
            {
                TreePlacement tp = placements[i];
                var tree = new GameObject($"Tree_{i + 1:00}").transform;
                tree.SetParent(group, false);
                tree.position = new Vector3(tp.PosXZ.x, 0f, tp.PosXZ.y);
                tree.rotation = Quaternion.Euler(0f, (i * 47f) % 360f, 0f);
                tree.localScale = Vector3.one * tp.Scale;

                // Cylinder trunk (retains collider for grounding/feel)
                var trunk = CreatePrimitivePart(tree, "Trunk", PrimitiveType.Cylinder,
                    new Vector3(0f, 1.8f, 0f), Vector3.zero, new Vector3(0.55f, 1.8f, 0.55f), mats.Trunk, keepCollider: true);
                _ = trunk;

                Material foliageMat = tp.Variant switch
                {
                    1 => mats.FoliageDark,
                    2 => mats.FoliageBlossom,
                    _ => mats.FoliageBright
                };

                if (tp.Variant == 1)
                {
                    // Stacked stylized cube pine/cypress canopy
                    CreatePrimitivePart(tree, "Canopy_Low", PrimitiveType.Cube,
                        new Vector3(0f, 3.6f, 0f), new Vector3(0f, 12f, 0f), new Vector3(2.8f, 1.3f, 2.8f), foliageMat, false);
                    CreatePrimitivePart(tree, "Canopy_Mid", PrimitiveType.Cube,
                        new Vector3(0f, 4.9f, 0f), new Vector3(0f, 48f, 0f), new Vector3(2.1f, 1.25f, 2.1f), foliageMat, false);
                    CreatePrimitivePart(tree, "Canopy_Top", PrimitiveType.Cube,
                        new Vector3(0f, 6.0f, 0f), new Vector3(0f, 25f, 0f), new Vector3(1.2f, 1.1f, 1.2f), mats.FoliageBright, false);
                }
                else
                {
                    // Stacked stylized anime sphere puff canopy
                    CreatePrimitivePart(tree, "Canopy_Base", PrimitiveType.Sphere,
                        new Vector3(0f, 3.9f, 0f), Vector3.zero, new Vector3(3.1f, 2.2f, 3.1f), foliageMat, false);
                    CreatePrimitivePart(tree, "Canopy_Upper", PrimitiveType.Sphere,
                        new Vector3(0.35f, 5.1f, -0.25f), Vector3.zero, new Vector3(2.3f, 1.9f, 2.3f), foliageMat, false);
                    CreatePrimitivePart(tree, "Canopy_Side", PrimitiveType.Sphere,
                        new Vector3(-0.75f, 4.4f, 0.45f), Vector3.zero, new Vector3(1.75f, 1.55f, 1.75f), foliageMat, false);
                }
            }
        }

        private static void BuildBoulderClusters(Transform parent, PropMaterials mats)
        {
            var group = new GameObject("BoulderClusters").transform;
            group.SetParent(parent, false);

            var placements = new BoulderPlacement[]
            {
                // Around West Sunken Temple perimeter (4)
                new(-154f,  18f, 1.30f,  18f),
                new(-134f, -16f, 1.15f,  72f),
                new(-114f,  44f, 1.25f, 134f),
                new( -98f, -14f, 1.00f, 215f),

                // Around SW & SE cliffs (4)
                new(-124f, -108f, 1.35f,  40f),
                new(-126f, -138f, 1.10f, 110f),
                new( 124f, -108f, 1.40f, 250f),
                new( 126f, -138f, 1.15f, 310f),

                // Around NW & NE cliffs (4)
                new(-116f, 118f, 1.45f,  55f),
                new(-118f, 148f, 1.25f, 165f),
                new( 116f, 118f, 1.35f, 225f),
                new( 118f, 148f, 1.20f, 295f),

                // Around East Waterfall cliff flanks (2)
                new(116f, -14f, 1.20f,  85f),
                new(118f,  44f, 1.30f, 195f)
            };

            for (int i = 0; i < placements.Length; i++)
            {
                BoulderPlacement bp = placements[i];
                var cluster = new GameObject($"BoulderCluster_{i + 1:00}").transform;
                cluster.SetParent(group, false);
                cluster.position = new Vector3(bp.PosXZ.x, 0f, bp.PosXZ.y);
                cluster.rotation = Quaternion.Euler(0f, bp.Yaw, 0f);
                cluster.localScale = Vector3.one * bp.Scale;

                CreatePrimitivePart(cluster, "Rock_Main", PrimitiveType.Sphere,
                    new Vector3(0f, 0.7f, 0f), new Vector3(8f, 0f, 12f), new Vector3(2.8f, 1.9f, 2.3f), mats.MossRock, true);
                CreatePrimitivePart(cluster, "Rock_Side", PrimitiveType.Cube,
                    new Vector3(1.55f, 0.45f, 0.7f), new Vector3(12f, 34f, 18f), new Vector3(1.4f, 1.1f, 1.3f), mats.MossRock, true);
                CreatePrimitivePart(cluster, "Rock_Pebble", PrimitiveType.Sphere,
                    new Vector3(-1.35f, 0.35f, -0.6f), Vector3.zero, new Vector3(1.1f, 0.85f, 1.0f), mats.MossRock, false);
                CreatePrimitivePart(cluster, "MossCap", PrimitiveType.Sphere,
                    new Vector3(-0.1f, 1.48f, 0.05f), Vector3.zero, new Vector3(1.9f, 0.42f, 1.6f), mats.FoliageDark, false);
            }
        }

        private static void BuildBridges(Transform parent, PropMaterials mats)
        {
            var group = new GameObject("WoodenBridges").transform;
            group.SetParent(parent, false);

            // Bridge 1: East-West span over the Waterfall Pool centered at (106, 0.45, 5).
            BuildWoodenBridge(group, "Bridge_WaterfallPool", new Vector3(106f, 0.45f, 5f), 90f, 20f, 3.2f, mats);

            // Bridge 2: North-South link bridging the Coastal Pier deck edge (z=-148) onto the South Road (z=-144).
            BuildWoodenBridge(group, "Bridge_CoastalPierEdge", new Vector3(0f, 0.35f, -146.5f), 0f, 8.5f, 7.2f, mats);
        }

        private static void BuildWoodenBridge(Transform parent, string name, Vector3 center, float yawDegrees, float length, float width, PropMaterials mats)
        {
            var bridge = new GameObject(name).transform;
            bridge.SetParent(parent, false);
            bridge.position = center;
            bridge.rotation = Quaternion.Euler(0f, yawDegrees, 0f);

            // Walkable deck (keeps BoxCollider)
            CreatePrimitivePart(bridge, "Deck", PrimitiveType.Cube,
                Vector3.zero, Vector3.zero, new Vector3(width, 0.25f, length), mats.BridgeWood, true);

            // Side curbs / railings
            float sideOffset = (width * 0.5f) - 0.16f;
            CreatePrimitivePart(bridge, "Rail_Left", PrimitiveType.Cube,
                new Vector3(-sideOffset, 0.85f, 0f), Vector3.zero, new Vector3(0.16f, 0.14f, length), mats.BridgeWood, false);
            CreatePrimitivePart(bridge, "Rail_Right", PrimitiveType.Cube,
                new Vector3(sideOffset, 0.85f, 0f), Vector3.zero, new Vector3(0.16f, 0.14f, length), mats.BridgeWood, false);

            // Posts & support pilings along both sides
            int pairs = Mathf.Max(2, Mathf.RoundToInt(length / 5f) + 1);
            for (int i = 0; i < pairs; i++)
            {
                float zLocal = Mathf.Lerp(-length * 0.46f, length * 0.46f, i / (float)(pairs - 1));
                for (int s = -1; s <= 1; s += 2)
                {
                    float xLocal = s * sideOffset;
                    CreatePrimitivePart(bridge, $"Post_{i}_{s}", PrimitiveType.Cube,
                        new Vector3(xLocal, 0.52f, zLocal), Vector3.zero, new Vector3(0.26f, 1.15f, 0.26f), mats.Trunk, false);
                    CreatePrimitivePart(bridge, $"Piling_{i}_{s}", PrimitiveType.Cylinder,
                        new Vector3(xLocal, -0.55f, zLocal), Vector3.zero, new Vector3(0.32f, 0.55f, 0.32f), mats.Trunk, false);
                }
            }
        }

        private static void BuildFloatingSkyIslands(Transform parent, PropMaterials mats)
        {
            var group = new GameObject("FloatingSkyIslands").transform;
            group.SetParent(parent, false);

            var islands = new SkyIslandPlacement[]
            {
                new("FloatingSkyIsland_West",       new Vector3(-58f, 48f, 42f), 14f, 12f, 6.5f, 3),
                new("FloatingSkyIsland_East",       new Vector3( 62f, 60f, 56f), 12f, 11f, 5.5f, 3),
                new("FloatingSkyIsland_SouthCrown", new Vector3(-32f, 72f, 78f), 15f, 13f, 7.0f, 4)
            };

            for (int i = 0; i < islands.Length; i++)
            {
                SkyIslandPlacement cfg = islands[i];
                var island = new GameObject(cfg.Name).transform;
                island.SetParent(group, false);
                island.position = cfg.Position;

                // Walkable upper grass/stone plateau (keeps collider so gliding players can land)
                CreatePrimitivePart(island, "TopDeck", PrimitiveType.Cylinder,
                    new Vector3(0f, 1.6f, 0f), Vector3.zero, new Vector3(cfg.RadiusXZ.x, 1.0f, cfg.RadiusXZ.y), mats.FoliageBright, true);
                CreatePrimitivePart(island, "RockCore", PrimitiveType.Cube,
                    new Vector3(0f, -0.8f, 0f), new Vector3(0f, 22f, 0f), new Vector3(cfg.RadiusXZ.x * 0.72f, cfg.Depth * 0.55f, cfg.RadiusXZ.y * 0.72f), mats.SkyIslandStone, true);
                CreatePrimitivePart(island, "RockSpire", PrimitiveType.Cube,
                    new Vector3(0f, -cfg.Depth * 0.55f, 0f), new Vector3(45f, 38f, 45f), new Vector3(cfg.RadiusXZ.x * 0.40f, cfg.RadiusXZ.y * 0.40f, cfg.RadiusXZ.x * 0.40f), mats.SkyIslandStone, false);

                // Glowing Aether crystals decorating the floating island
                for (int c = 0; c < cfg.CrystalCount; c++)
                {
                    float angle = (c / (float)cfg.CrystalCount) * Mathf.PI * 2f + 0.4f;
                    float dist = Mathf.Min(cfg.RadiusXZ.x, cfg.RadiusXZ.y) * 0.30f;
                    Vector3 localPos = new(Mathf.Cos(angle) * dist, 3.6f, Mathf.Sin(angle) * dist);
                    Vector3 localRot = new((c % 2 == 0 ? 12f : -10f), angle * Mathf.Rad2Deg, (c % 2 == 0 ? -8f : 10f));
                    Vector3 localScale = new(0.85f, 2.2f + (c % 2) * 0.8f, 0.85f);

                    CreatePrimitivePart(island, $"AetherCrystal_{c + 1}", PrimitiveType.Cube,
                        localPos, localRot, localScale, mats.AetherCrystal, false);
                }
            }

            // Extra WindCurrentUpdraft column pointing toward the West Floating Sky Island (glide hub to all 3).
            var updraftGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            updraftGo.name = "Updraft_FloatingSkyIslands";
            updraftGo.transform.SetParent(group, false);
            updraftGo.transform.position = new Vector3(-48f, 27f, 36f);
            updraftGo.transform.localScale = new Vector3(5.5f, 27f, 5.5f);
            updraftGo.GetComponent<Renderer>().sharedMaterial = mats.Updraft;

            var col = updraftGo.GetComponent<Collider>();
            if (col != null) col.isTrigger = true;

            var updraft = updraftGo.AddComponent<WindCurrentUpdraft>();
            var so = new SerializedObject(updraft);
            var liftProp = so.FindProperty("_upwardLiftSpeed");
            if (liftProp != null)
            {
                liftProp.floatValue = 14f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void BuildRoadsideLanterns(Transform parent, PropMaterials mats)
        {
            var group = new GameObject("RoadsideLanterns").transform;
            group.SetParent(parent, false);

            // 10 lantern posts lining South->Center (6) and Center->North (4) roads.
            var positions = new Vector3[]
            {
                // South -> Center road flanks (road width 7m)
                new(-5.2f, 0f, -132f),
                new( 5.2f, 0f, -132f),
                new(-5.2f, 0f,  -86f),
                new( 5.2f, 0f,  -86f),
                new(-5.2f, 0f,  -34f),
                new( 5.2f, 0f,  -34f),

                // Center -> North road flanks (road width 8m)
                new(-5.8f, 0f, 34f),
                new( 5.8f, 0f, 34f),
                new(-5.8f, 0f, 72f),
                new( 5.8f, 0f, 72f)
            };

            for (int i = 0; i < positions.Length; i++)
            {
                Vector3 pos = positions[i];
                float inwardSign = pos.x < 0f ? 1f : -1f;

                var post = new GameObject($"LanternPost_{i + 1:00}").transform;
                post.SetParent(group, false);
                post.position = pos;

                CreatePrimitivePart(post, "Pole", PrimitiveType.Cylinder,
                    new Vector3(0f, 1.85f, 0f), Vector3.zero, new Vector3(0.18f, 1.85f, 0.18f), mats.Iron, true);
                CreatePrimitivePart(post, "Base", PrimitiveType.Cube,
                    new Vector3(0f, 0.22f, 0f), Vector3.zero, new Vector3(0.50f, 0.44f, 0.50f), mats.MossRock, false);
                CreatePrimitivePart(post, "Arm", PrimitiveType.Cube,
                    new Vector3(inwardSign * 0.45f, 3.55f, 0f), Vector3.zero, new Vector3(0.95f, 0.14f, 0.14f), mats.Iron, false);
                CreatePrimitivePart(post, "LanternGlow", PrimitiveType.Cube,
                    new Vector3(inwardSign * 0.80f, 3.18f, 0f), Vector3.zero, new Vector3(0.38f, 0.48f, 0.38f), mats.LanternGlow, false);
                CreatePrimitivePart(post, "Cap", PrimitiveType.Cube,
                    new Vector3(inwardSign * 0.80f, 3.46f, 0f), Vector3.zero, new Vector3(0.52f, 0.12f, 0.52f), mats.Iron, false);
            }
        }

        private static GameObject CreatePrimitivePart(
            Transform parent,
            string name,
            PrimitiveType primitiveType,
            Vector3 localPos,
            Vector3 localEuler,
            Vector3 localScale,
            Material material,
            bool keepCollider)
        {
            var go = GameObject.CreatePrimitive(primitiveType);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            go.transform.localScale = localScale;
            go.GetComponent<Renderer>().sharedMaterial = material;

            if (!keepCollider)
            {
                var col = go.GetComponent<Collider>();
                if (col != null) Object.DestroyImmediate(col);
            }

            return go;
        }

        private static void RemoveExistingChild(Transform parent, string childName)
        {
            Transform existing = parent.Find(childName);
            if (existing != null)
            {
                Object.DestroyImmediate(existing.gameObject);
            }
        }

        private static void EnsureFolder(string parent, string child)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{child}"))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }
    }
}
#endif
