#if UNITY_EDITOR
using ProjectAether.Combat;
using ProjectAether.Elements;
using UnityEditor;
using UnityEngine;

namespace ProjectAether.EditorTools
{
    /// <summary>
    /// Builds 4 stylized anime cel-shaded 3D monster/boss prefabs using ProjectAether/URP/AnimeCelLit:
    /// - Bouncy Elemental Slime (glowing eyes + crest)
    /// - Arcane Elemental Mage (pointed hat, cloak, glowing staff, orbiting orb)
    /// - Horned Shield Bruiser Golem (armor plates, visor, elemental tower shield, warhammer)
    /// - Pyro Guardian Boss (towering volcanic guardian with fiery crown, magma core, pauldrons, and spinning halo)
    /// </summary>
    public static class ProceduralEnemyBuilder
    {
        private const string PREFAB_DIR = "Assets/_Project/Prefabs/Enemies";

        public struct EnemyPrefabSet
        {
            public GameObject SlimePrefab;
            public GameObject MagePrefab;
            public GameObject BruiserPrefab;
            public GameObject BossPrefab;
        }

        [MenuItem("Project Aether/Build 3D Stylized Monsters & Boss", priority = 2)]
        public static EnemyPrefabSet BuildAllEnemyPrefabs()
        {
            EnsureDir("Assets/_Project/Prefabs", "Enemies");
            EnsureDir("Assets/_Project", "Materials");

            var set = new EnemyPrefabSet
            {
                SlimePrefab = BuildSlimePrefab(),
                MagePrefab = BuildMagePrefab(),
                BruiserPrefab = BuildBruiserPrefab(),
                BossPrefab = BuildBossPrefab()
            };

            AssetDatabase.SaveAssets();
            Debug.Log("[ProjectAether] Built 4 stylized 3D monster/boss prefabs under " + PREFAB_DIR);
            return set;
        }

        public static GameObject GetPrefabForArchetype(in EnemyPrefabSet set, EnemyArchetype archetype) => archetype switch
        {
            EnemyArchetype.MeleeSlime => set.SlimePrefab,
            EnemyArchetype.ElementalMage => set.MagePrefab,
            _ => set.BruiserPrefab
        };

        /// <summary>
        /// Instantiates a stylized 3D monster visual prefab cleanly onto an enemy root (colliders stripped on visual child).
        /// </summary>
        public static void AttachVisual(GameObject enemyRoot, GameObject visualPrefab, ElementType affinity = ElementType.None)
        {
            if (enemyRoot == null || visualPrefab == null) return;
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(visualPrefab, enemyRoot.transform);
            instance.name = visualPrefab.name + "_Visual";
            instance.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            instance.transform.localScale = Vector3.one;

            if (affinity != ElementType.None)
            {
                Color accent = GetElementColor(affinity);
                foreach (var r in instance.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.gameObject.name.Contains("Accent") || r.gameObject.name.Contains("Orb") || r.gameObject.name.Contains("ShieldFace") || r.gameObject.name.Contains("SlimeBody"))
                    {
                        var mat = GetMat($"Mat_EnemyAccent_{affinity}_{r.gameObject.name}", accent);
                        r.sharedMaterial = mat;
                    }
                }
            }
        }

        private static GameObject BuildSlimePrefab()
        {
            var bodyMat = GetMat("Mat_Enemy_SlimeBody", new Color(0.24f, 0.72f, 0.96f));
            var darkMat = GetMat("Mat_Enemy_SlimeDark", new Color(0.10f, 0.14f, 0.24f));
            var eyeMat = GetMat("Mat_Enemy_GlowYellow", new Color(1.0f, 0.92f, 0.28f));

            var root = new GameObject("Enemy_Slime_3D");
            var rig = root.AddComponent<ProceduralEnemyRig>();
            rig.Style = EnemyVisualStyle.Slime;

            var body = CreatePivot(root.transform, "BodyPivot", new Vector3(0f, 0.55f, 0f));
            rig.BodyPivot = body;

            AddPart(body, "SlimeBody_Main", PrimitiveType.Sphere, Vector3.zero, new Vector3(1.15f, 0.88f, 1.15f), Vector3.zero, bodyMat);
            AddPart(body, "SlimeBody_Crest", PrimitiveType.Sphere, new Vector3(0f, 0.42f, -0.08f), new Vector3(0.42f, 0.36f, 0.42f), Vector3.zero, bodyMat);
            AddPart(body, "BrowBand", PrimitiveType.Cube, new Vector3(0f, 0.18f, 0.46f), new Vector3(0.58f, 0.08f, 0.16f), new Vector3(12f, 0f, 0f), darkMat);
            AddPart(body, "EyeL", PrimitiveType.Sphere, new Vector3(-0.18f, 0.06f, 0.50f), new Vector3(0.16f, 0.18f, 0.10f), Vector3.zero, eyeMat);
            AddPart(body, "EyeR", PrimitiveType.Sphere, new Vector3(0.18f, 0.06f, 0.50f), new Vector3(0.16f, 0.18f, 0.10f), Vector3.zero, eyeMat);
            AddPart(body, "HornL", PrimitiveType.Cube, new Vector3(-0.34f, 0.36f, 0.12f), new Vector3(0.12f, 0.28f, 0.12f), new Vector3(0f, 0f, 24f), darkMat);
            AddPart(body, "HornR", PrimitiveType.Cube, new Vector3(0.34f, 0.36f, 0.12f), new Vector3(0.12f, 0.28f, 0.12f), new Vector3(0f, 0f, -24f), darkMat);

            return SaveAndDestroy(root, $"{PREFAB_DIR}/Enemy_Slime_3D.prefab");
        }

        private static GameObject BuildMagePrefab()
        {
            var robeMat = GetMat("Mat_Enemy_MageRobe", new Color(0.22f, 0.16f, 0.36f));
            var trimMat = GetMat("Mat_Enemy_GoldTrim", new Color(0.94f, 0.76f, 0.28f));
            var accentMat = GetMat("Mat_Enemy_MageAccent", new Color(0.72f, 0.36f, 1.0f));
            var maskMat = GetMat("Mat_Enemy_DarkMask", new Color(0.08f, 0.07f, 0.12f));
            var eyeMat = GetMat("Mat_Enemy_GlowCyan", new Color(0.32f, 0.96f, 1.0f));

            var root = new GameObject("Enemy_Mage_3D");
            var rig = root.AddComponent<ProceduralEnemyRig>();
            rig.Style = EnemyVisualStyle.ElementalMage;

            var body = CreatePivot(root.transform, "BodyPivot", new Vector3(0f, 0.95f, 0f));
            rig.BodyPivot = body;

            // Robe & Mantle
            AddPart(body, "RobeSkirt", PrimitiveType.Cylinder, new Vector3(0f, -0.35f, 0f), new Vector3(0.68f, 0.55f, 0.62f), Vector3.zero, robeMat);
            AddPart(body, "RobeTorso", PrimitiveType.Capsule, new Vector3(0f, 0.16f, 0f), new Vector3(0.46f, 0.38f, 0.38f), Vector3.zero, robeMat);
            AddPart(body, "AccentCollar", PrimitiveType.Cylinder, new Vector3(0f, 0.44f, 0f), new Vector3(0.56f, 0.06f, 0.52f), Vector3.zero, trimMat);
            AddPart(body, "FaceMask", PrimitiveType.Sphere, new Vector3(0f, 0.66f, 0f), new Vector3(0.34f, 0.34f, 0.34f), Vector3.zero, maskMat);
            AddPart(body, "EyeL", PrimitiveType.Sphere, new Vector3(-0.08f, 0.68f, 0.15f), new Vector3(0.07f, 0.05f, 0.05f), Vector3.zero, eyeMat);
            AddPart(body, "EyeR", PrimitiveType.Sphere, new Vector3(0.08f, 0.68f, 0.15f), new Vector3(0.07f, 0.05f, 0.05f), Vector3.zero, eyeMat);

            // Pointed Wizard Hat
            AddPart(body, "HatBrim", PrimitiveType.Cylinder, new Vector3(0f, 0.84f, 0f), new Vector3(0.92f, 0.04f, 0.92f), new Vector3(-6f, 0f, 0f), robeMat);
            AddPart(body, "HatConeLow", PrimitiveType.Cylinder, new Vector3(0f, 1.04f, -0.04f), new Vector3(0.44f, 0.22f, 0.44f), new Vector3(-12f, 0f, 0f), robeMat);
            AddPart(body, "HatConeTip", PrimitiveType.Cube, new Vector3(0f, 1.30f, -0.14f), new Vector3(0.18f, 0.36f, 0.18f), new Vector3(-26f, 45f, 0f), accentMat);

            // Staff Arm
            var rightArm = CreatePivot(body, "RightArm", new Vector3(0.34f, 0.26f, 0.10f));
            rig.RightArm = rightArm;
            AddPart(rightArm, "StaffShaft", PrimitiveType.Cylinder, new Vector3(0.12f, 0.05f, 0.22f), new Vector3(0.06f, 0.88f, 0.06f), new Vector3(12f, 0f, 0f), trimMat);
            AddPart(rightArm, "StaffOrb", PrimitiveType.Sphere, new Vector3(0.12f, 0.96f, 0.38f), new Vector3(0.24f, 0.24f, 0.24f), Vector3.zero, accentMat);

            // Floating Elemental Orb
            var orbPivot = CreatePivot(root.transform, "FloatingOrb", new Vector3(0.62f, 1.35f, 0.28f));
            rig.FloatingOrb = orbPivot;
            AddPart(orbPivot, "OrbCore", PrimitiveType.Sphere, Vector3.zero, new Vector3(0.24f, 0.24f, 0.24f), Vector3.zero, accentMat);
            AddPart(orbPivot, "OrbRing", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.38f, 0.02f, 0.38f), new Vector3(30f, 0f, 20f), trimMat);

            return SaveAndDestroy(root, $"{PREFAB_DIR}/Enemy_Mage_3D.prefab");
        }

        private static GameObject BuildBruiserPrefab()
        {
            var armorMat = GetMat("Mat_Enemy_GolemArmor", new Color(0.26f, 0.28f, 0.34f));
            var darkMat = GetMat("Mat_Enemy_GolemDark", new Color(0.14f, 0.14f, 0.18f));
            var goldMat = GetMat("Mat_Enemy_GoldTrim", new Color(0.94f, 0.76f, 0.28f));
            var shieldMat = GetMat("Mat_Enemy_BruiserAccent", new Color(0.98f, 0.42f, 0.18f));

            var root = new GameObject("Enemy_ShieldBruiser_3D");
            var rig = root.AddComponent<ProceduralEnemyRig>();
            rig.Style = EnemyVisualStyle.ShieldBruiser;

            var body = CreatePivot(root.transform, "BodyPivot", new Vector3(0f, 1.15f, 0f));
            rig.BodyPivot = body;

            // Heavy Armored Torso & Legs
            AddPart(body, "ChestArmor", PrimitiveType.Cube, new Vector3(0f, 0.22f, 0f), new Vector3(0.96f, 0.84f, 0.62f), Vector3.zero, armorMat);
            AddPart(body, "CoreAccent", PrimitiveType.Sphere, new Vector3(0f, 0.25f, 0.31f), new Vector3(0.26f, 0.26f, 0.14f), Vector3.zero, shieldMat);
            AddPart(body, "Waist", PrimitiveType.Cylinder, new Vector3(0f, -0.32f, 0f), new Vector3(0.68f, 0.24f, 0.50f), Vector3.zero, darkMat);
            AddPart(body, "LegL", PrimitiveType.Cube, new Vector3(-0.24f, -0.78f, 0f), new Vector3(0.28f, 0.68f, 0.30f), Vector3.zero, armorMat);
            AddPart(body, "LegR", PrimitiveType.Cube, new Vector3(0.24f, -0.78f, 0f), new Vector3(0.28f, 0.68f, 0.30f), Vector3.zero, armorMat);

            // Horned Helmet + Glowing Visor
            AddPart(body, "Helmet", PrimitiveType.Cube, new Vector3(0f, 0.82f, 0.04f), new Vector3(0.46f, 0.44f, 0.46f), Vector3.zero, armorMat);
            AddPart(body, "VisorAccent", PrimitiveType.Cube, new Vector3(0f, 0.84f, 0.27f), new Vector3(0.32f, 0.10f, 0.06f), Vector3.zero, shieldMat);
            AddPart(body, "HornL", PrimitiveType.Cube, new Vector3(-0.28f, 1.06f, 0.06f), new Vector3(0.12f, 0.36f, 0.12f), new Vector3(10f, 0f, 28f), goldMat);
            AddPart(body, "HornR", PrimitiveType.Cube, new Vector3(0.28f, 1.06f, 0.06f), new Vector3(0.12f, 0.36f, 0.12f), new Vector3(10f, 0f, -28f), goldMat);

            // Left Arm + Elemental Tower Shield
            var leftArm = CreatePivot(body, "LeftArm", new Vector3(-0.62f, 0.36f, 0.05f));
            rig.LeftArm = leftArm;
            AddPart(leftArm, "PauldronL", PrimitiveType.Sphere, Vector3.zero, new Vector3(0.44f, 0.38f, 0.44f), Vector3.zero, goldMat);
            AddPart(leftArm, "ShieldFrame", PrimitiveType.Cube, new Vector3(-0.14f, -0.26f, 0.44f), new Vector3(0.86f, 1.24f, 0.14f), new Vector3(0f, -20f, 0f), darkMat);
            AddPart(leftArm, "ShieldFace", PrimitiveType.Cube, new Vector3(-0.16f, -0.26f, 0.51f), new Vector3(0.68f, 1.04f, 0.06f), new Vector3(0f, -20f, 0f), shieldMat);

            // Right Arm + Warhammer
            var rightArm = CreatePivot(body, "RightArm", new Vector3(0.62f, 0.36f, 0.05f));
            rig.RightArm = rightArm;
            AddPart(rightArm, "PauldronR", PrimitiveType.Sphere, Vector3.zero, new Vector3(0.44f, 0.38f, 0.44f), Vector3.zero, goldMat);
            AddPart(rightArm, "ArmR", PrimitiveType.Cube, new Vector3(0.06f, -0.34f, 0.10f), new Vector3(0.24f, 0.56f, 0.24f), Vector3.zero, armorMat);
            AddPart(rightArm, "HammerShaft", PrimitiveType.Cylinder, new Vector3(0.10f, -0.45f, 0.44f), new Vector3(0.07f, 0.64f, 0.07f), new Vector3(72f, 0f, 0f), darkMat);
            AddPart(rightArm, "HammerHead", PrimitiveType.Cube, new Vector3(0.10f, -0.26f, 0.96f), new Vector3(0.42f, 0.34f, 0.34f), Vector3.zero, goldMat);

            return SaveAndDestroy(root, $"{PREFAB_DIR}/Enemy_ShieldBruiser_3D.prefab");
        }

        private static GameObject BuildBossPrefab()
        {
            var obsidianMat = GetMat("Mat_Boss_Obsidian", new Color(0.16f, 0.12f, 0.18f));
            var crimsonMat = GetMat("Mat_Boss_CrimsonArmor", new Color(0.68f, 0.14f, 0.16f));
            var magmaMat = GetMat("Mat_Boss_MagmaCore", new Color(1.0f, 0.46f, 0.12f));
            var goldMat = GetMat("Mat_Boss_CrownGold", new Color(0.98f, 0.80f, 0.26f));

            var root = new GameObject("Boss_PyroGuardian_3D");
            var rig = root.AddComponent<ProceduralEnemyRig>();
            rig.Style = EnemyVisualStyle.PyroGuardianBoss;

            var body = CreatePivot(root.transform, "BodyPivot", new Vector3(0f, 1.95f, 0f));
            rig.BodyPivot = body;

            // Towering Armored Chassis
            AddPart(body, "UpperChest", PrimitiveType.Cube, new Vector3(0f, 0.42f, 0f), new Vector3(1.75f, 1.35f, 1.05f), Vector3.zero, obsidianMat);
            AddPart(body, "CrimsonPlate", PrimitiveType.Cube, new Vector3(0f, 0.55f, 0.48f), new Vector3(1.42f, 0.92f, 0.24f), Vector3.zero, crimsonMat);
            AddPart(body, "MagmaCore", PrimitiveType.Sphere, new Vector3(0f, 0.45f, 0.60f), new Vector3(0.56f, 0.56f, 0.32f), Vector3.zero, magmaMat);
            AddPart(body, "WaistCore", PrimitiveType.Cylinder, new Vector3(0f, -0.46f, 0f), new Vector3(1.12f, 0.42f, 0.86f), Vector3.zero, crimsonMat);
            AddPart(body, "LegL", PrimitiveType.Cube, new Vector3(-0.46f, -1.28f, 0f), new Vector3(0.46f, 1.24f, 0.52f), Vector3.zero, obsidianMat);
            AddPart(body, "LegR", PrimitiveType.Cube, new Vector3(0.46f, -1.28f, 0f), new Vector3(0.46f, 1.24f, 0.52f), Vector3.zero, obsidianMat);

            // Crowned Boss Head
            AddPart(body, "Head", PrimitiveType.Cube, new Vector3(0f, 1.44f, 0.08f), new Vector3(0.74f, 0.72f, 0.72f), Vector3.zero, obsidianMat);
            AddPart(body, "BossVisor", PrimitiveType.Cube, new Vector3(0f, 1.48f, 0.45f), new Vector3(0.56f, 0.16f, 0.08f), Vector3.zero, magmaMat);
            AddPart(body, "CrownCenter", PrimitiveType.Cube, new Vector3(0f, 2.02f, 0.12f), new Vector3(0.22f, 0.58f, 0.16f), Vector3.zero, goldMat);
            AddPart(body, "CrownHornL", PrimitiveType.Cube, new Vector3(-0.44f, 1.92f, 0.08f), new Vector3(0.18f, 0.62f, 0.18f), new Vector3(8f, 0f, 26f), goldMat);
            AddPart(body, "CrownHornR", PrimitiveType.Cube, new Vector3(0.44f, 1.92f, 0.08f), new Vector3(0.18f, 0.62f, 0.18f), new Vector3(8f, 0f, -26f), goldMat);

            // Massive Arms & Flame Pauldrons
            var leftArm = CreatePivot(body, "LeftArm", new Vector3(-1.18f, 0.68f, 0f));
            rig.LeftArm = leftArm;
            AddPart(leftArm, "PauldronL", PrimitiveType.Sphere, new Vector3(-0.08f, 0.14f, 0f), new Vector3(0.84f, 0.72f, 0.84f), Vector3.zero, crimsonMat);
            AddPart(leftArm, "SpikeL", PrimitiveType.Cube, new Vector3(-0.34f, 0.52f, 0f), new Vector3(0.22f, 0.54f, 0.22f), new Vector3(0f, 0f, 28f), goldMat);
            AddPart(leftArm, "GauntletL", PrimitiveType.Cube, new Vector3(-0.06f, -0.76f, 0.18f), new Vector3(0.48f, 1.12f, 0.48f), Vector3.zero, obsidianMat);
            AddPart(leftArm, "KnuckleFlameL", PrimitiveType.Sphere, new Vector3(-0.06f, -1.32f, 0.22f), new Vector3(0.44f, 0.44f, 0.44f), Vector3.zero, magmaMat);

            var rightArm = CreatePivot(body, "RightArm", new Vector3(1.18f, 0.68f, 0f));
            rig.RightArm = rightArm;
            AddPart(rightArm, "PauldronR", PrimitiveType.Sphere, new Vector3(0.08f, 0.14f, 0f), new Vector3(0.84f, 0.72f, 0.84f), Vector3.zero, crimsonMat);
            AddPart(rightArm, "SpikeR", PrimitiveType.Cube, new Vector3(0.34f, 0.52f, 0f), new Vector3(0.22f, 0.54f, 0.22f), new Vector3(0f, 0f, -28f), goldMat);
            AddPart(rightArm, "GauntletR", PrimitiveType.Cube, new Vector3(0.06f, -0.76f, 0.18f), new Vector3(0.48f, 1.12f, 0.48f), Vector3.zero, obsidianMat);
            AddPart(rightArm, "KnuckleFlameR", PrimitiveType.Sphere, new Vector3(0.06f, -1.32f, 0.22f), new Vector3(0.44f, 0.44f, 0.44f), Vector3.zero, magmaMat);

            // Spinning Solar Halo Ring behind Boss back
            var halo = CreatePivot(body, "HaloRing", new Vector3(0f, 0.95f, -0.82f));
            rig.HaloRing = halo;
            for (int i = 0; i < 8; i++)
            {
                float rad = (i / 8f) * Mathf.PI * 2f;
                Vector3 p = new(Mathf.Cos(rad) * 1.45f, Mathf.Sin(rad) * 1.45f, 0f);
                AddPart(halo, $"HaloNode_{i}", PrimitiveType.Cube, p, new Vector3(0.28f, 0.28f, 0.14f), new Vector3(0f, 0f, i * 45f), i % 2 == 0 ? goldMat : magmaMat);
            }

            return SaveAndDestroy(root, $"{PREFAB_DIR}/Boss_PyroGuardian_3D.prefab");
        }

        private static Transform CreatePivot(Transform parent, string name, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go.transform;
        }

        private static void AddPart(Transform parent, string name, PrimitiveType primitive, Vector3 pos, Vector3 scale, Vector3 euler, Material mat)
        {
            var go = GameObject.CreatePrimitive(primitive);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.transform.localEulerAngles = euler;
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static GameObject SaveAndDestroy(GameObject root, string prefabPath)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static Color GetElementColor(ElementType element) => element switch
        {
            ElementType.Pyro => new Color(0.98f, 0.36f, 0.16f),
            ElementType.Hydro => new Color(0.22f, 0.72f, 1.0f),
            ElementType.Electro => new Color(0.72f, 0.36f, 1.0f),
            ElementType.Anemo => new Color(0.28f, 0.92f, 0.76f),
            _ => new Color(0.5f, 0.5f, 0.6f)
        };

        private static Material GetMat(string name, Color color)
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

        private static void EnsureDir(string parent, string child)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{child}"))
                AssetDatabase.CreateFolder(parent, child);
        }
    }
}
#endif
