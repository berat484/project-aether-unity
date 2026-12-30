#if UNITY_EDITOR
using ProjectAether.Character;
using ProjectAether.Progression;
using UnityEditor;
using UnityEngine;

namespace ProjectAether.EditorTools
{
    /// <summary>
    /// Builds 4 distinct stylized 3D elemental weapon prefabs using ProjectAether/URP/AnimeCelLit:
    /// Pyro Flameblade, Hydro Catalyst Orb, Electro Lightning Bow, and Anemo Gale Sword.
    /// </summary>
    public static class ProceduralWeaponBuilder
    {
        private const string PREFAB_DIR = "Assets/_Project/Prefabs/Weapons";
        private const string SO_DIR = "Assets/_Project/ScriptableObjects/Weapons";

        /// <summary>
        /// Builds 8 stylized 3D elemental weapon prefabs (4 starter 4★ + 4 launch 5★ signatures)
        /// using ProjectAether/URP/AnimeCelLit: Swords, Catalyst Orb, Lightning Bow, and Polearms.
        /// </summary>
        public static WeaponData[] BuildAllElementalWeapons()
        {
            EnsureDir("Assets/_Project/Prefabs", "Weapons");
            EnsureDir("Assets/_Project/ScriptableObjects", "Weapons");
            EnsureDir("Assets/_Project", "Materials");

            var gold = GetMat("Mat_Wpn_Gold", new Color(0.95f, 0.78f, 0.30f));
            var grip = GetMat("Mat_Wpn_Grip", new Color(0.18f, 0.16f, 0.22f));

            // 4-Star Starter Weapons
            var pyroPrefab = BuildSwordPrefab("Weapon_PyroBlade", GetMat("Mat_Wpn_Pyro", new Color(0.98f, 0.34f, 0.16f)), gold, grip, width: 0.15f, length: 1.18f);
            var anemoPrefab = BuildSwordPrefab("Weapon_AnemoSword", GetMat("Mat_Wpn_Anemo", new Color(0.28f, 0.92f, 0.76f)), gold, grip, width: 0.10f, length: 1.12f);
            var hydroPrefab = BuildCatalystPrefab("Weapon_HydroCatalyst", GetMat("Mat_Wpn_Hydro", new Color(0.22f, 0.74f, 1.0f)), gold);
            var electroPrefab = BuildBowPrefab("Weapon_ElectroBow", GetMat("Mat_Wpn_Electro", new Color(0.68f, 0.34f, 0.98f)), gold);

            // 5-Star Launch Signature Weapons
            var aureliaPolearm = BuildPolearmPrefab("Weapon_Aurelia5_Polearm", GetMat("Mat_Wpn_Aurelia5", new Color(0.32f, 0.98f, 0.82f)), gold, grip);
            var igniaSword = BuildSwordPrefab("Weapon_Ignia5_Greatsword", GetMat("Mat_Wpn_Ignia5", new Color(1.0f, 0.24f, 0.12f)), gold, grip, width: 0.20f, length: 1.38f);
            var caspianSword = BuildSwordPrefab("Weapon_Caspian5_Blade", GetMat("Mat_Wpn_Caspian5", new Color(0.16f, 0.62f, 1.0f)), gold, grip, width: 0.14f, length: 1.28f);
            var raikoPolearm = BuildPolearmPrefab("Weapon_Raiko5_Naginata", GetMat("Mat_Wpn_Raiko5", new Color(0.76f, 0.32f, 1.0f)), gold, grip);

            return new[]
            {
                SaveWeaponData("wpn_pyro_blade", "Crimson Aether Blade", WeaponClass.Sword, 4, 48f, pyroPrefab),
                SaveWeaponData("wpn_hydro_catalyst", "Tidecaller Grimoire Orb", WeaponClass.Catalyst, 4, 44f, hydroPrefab),
                SaveWeaponData("wpn_electro_bow", "Stormpiercer Bow", WeaponClass.Bow, 4, 46f, electroPrefab),
                SaveWeaponData("wpn_anemo_sword", "Zephyr Gale Edge", WeaponClass.Sword, 4, 45f, anemoPrefab),
                SaveWeaponData("wpn_aurelia_polearm_5", "Celestial Gale Halberd ★5", WeaponClass.Polearm, 5, 62f, aureliaPolearm),
                SaveWeaponData("wpn_ignia_sword_5", "Phoenix Sovereign Blade ★5", WeaponClass.Sword, 5, 66f, igniaSword),
                SaveWeaponData("wpn_caspian_sword_5", "Abyssal Tide Sabre ★5", WeaponClass.Sword, 5, 63f, caspianSword),
                SaveWeaponData("wpn_raiko_polearm_5", "Thunder Sovereign Naginata ★5", WeaponClass.Polearm, 5, 65f, raikoPolearm)
            };
        }

        private static GameObject BuildSwordPrefab(string name, Material bladeMat, Material guardMat, Material gripMat, float width, float length)
        {
            var root = new GameObject(name);
            AddPart(root.transform, "Grip", PrimitiveType.Cylinder, new Vector3(0f, -0.14f, 0f), new Vector3(0.055f, 0.16f, 0.055f), Vector3.zero, gripMat);
            AddPart(root.transform, "Pommel", PrimitiveType.Sphere, new Vector3(0f, -0.31f, 0f), new Vector3(0.09f, 0.09f, 0.09f), Vector3.zero, guardMat);
            AddPart(root.transform, "Crossguard", PrimitiveType.Cube, new Vector3(0f, 0.02f, 0f), new Vector3(width * 2.4f, 0.06f, 0.09f), Vector3.zero, guardMat);
            AddPart(root.transform, "Blade", PrimitiveType.Cube, new Vector3(0f, length * 0.5f + 0.04f, 0f), new Vector3(width, length, 0.035f), Vector3.zero, bladeMat);
            AddPart(root.transform, "BladeTip", PrimitiveType.Cube, new Vector3(0f, length + 0.09f, 0f), new Vector3(width * 0.72f, width * 0.72f, 0.034f), new Vector3(0f, 0f, 45f), bladeMat);
            return SaveAndDestroy(root, $"{PREFAB_DIR}/{name}.prefab");
        }

        private static GameObject BuildPolearmPrefab(string name, Material bladeMat, Material goldMat, Material shaftMat)
        {
            var root = new GameObject(name);
            AddPart(root.transform, "Shaft", PrimitiveType.Cylinder, new Vector3(0f, 0.35f, 0f), new Vector3(0.045f, 0.92f, 0.045f), Vector3.zero, shaftMat);
            AddPart(root.transform, "ButtCap", PrimitiveType.Sphere, new Vector3(0f, -0.58f, 0f), new Vector3(0.08f, 0.11f, 0.08f), Vector3.zero, goldMat);
            AddPart(root.transform, "Collar", PrimitiveType.Cylinder, new Vector3(0f, 1.24f, 0f), new Vector3(0.11f, 0.06f, 0.11f), Vector3.zero, goldMat);
            AddPart(root.transform, "WingL", PrimitiveType.Cube, new Vector3(-0.11f, 1.32f, 0f), new Vector3(0.16f, 0.07f, 0.04f), new Vector3(0f, 0f, 32f), goldMat);
            AddPart(root.transform, "WingR", PrimitiveType.Cube, new Vector3(0.11f, 1.32f, 0f), new Vector3(0.16f, 0.07f, 0.04f), new Vector3(0f, 0f, -32f), goldMat);
            AddPart(root.transform, "SpearHead", PrimitiveType.Cube, new Vector3(0f, 1.56f, 0f), new Vector3(0.13f, 0.48f, 0.035f), Vector3.zero, bladeMat);
            AddPart(root.transform, "SpearTip", PrimitiveType.Cube, new Vector3(0f, 1.84f, 0f), new Vector3(0.095f, 0.095f, 0.034f), new Vector3(0f, 0f, 45f), bladeMat);
            return SaveAndDestroy(root, $"{PREFAB_DIR}/{name}.prefab");
        }

        private static GameObject BuildCatalystPrefab(string name, Material coreMat, Material ringMat)
        {
            var root = new GameObject(name);
            AddPart(root.transform, "CoreCrystal", PrimitiveType.Sphere, Vector3.zero, new Vector3(0.24f, 0.28f, 0.24f), Vector3.zero, coreMat);
            AddPart(root.transform, "RingA", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.42f, 0.015f, 0.42f), new Vector3(35f, 0f, 20f), ringMat);
            AddPart(root.transform, "RingB", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.36f, 0.015f, 0.36f), new Vector3(-35f, 40f, -20f), coreMat);
            return SaveAndDestroy(root, $"{PREFAB_DIR}/{name}.prefab");
        }

        private static GameObject BuildBowPrefab(string name, Material limbMat, Material accentMat)
        {
            var root = new GameObject(name);
            AddPart(root.transform, "Grip", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.05f, 0.16f, 0.05f), Vector3.zero, accentMat);
            AddPart(root.transform, "UpperLimb", PrimitiveType.Cube, new Vector3(0f, 0.38f, 0.12f), new Vector3(0.055f, 0.62f, 0.08f), new Vector3(-24f, 0f, 0f), limbMat);
            AddPart(root.transform, "LowerLimb", PrimitiveType.Cube, new Vector3(0f, -0.38f, 0.12f), new Vector3(0.055f, 0.62f, 0.08f), new Vector3(24f, 0f, 0f), limbMat);
            AddPart(root.transform, "EnergyString", PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.24f), new Vector3(0.014f, 0.62f, 0.014f), Vector3.zero, limbMat);
            return SaveAndDestroy(root, $"{PREFAB_DIR}/{name}.prefab");
        }

        private static WeaponData SaveWeaponData(string id, string title, WeaponClass cls, int stars, float baseAtk, GameObject prefab)
        {
            string path = $"{SO_DIR}/{id}.asset";
            var data = AssetDatabase.LoadAssetAtPath<WeaponData>(path);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<WeaponData>();
                AssetDatabase.CreateAsset(data, path);
            }
            data.WeaponId = id;
            data.DisplayName = title;
            data.Class = cls;
            data.RarityStars = stars;
            data.BaseAttack = baseAtk;
            data.WeaponModelPrefab = prefab;
            EditorUtility.SetDirty(data);
            return data;
        }

        private static void AddPart(Transform parent, string name, PrimitiveType type, Vector3 pos, Vector3 scale, Vector3 euler, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.transform.localEulerAngles = euler;
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static GameObject SaveAndDestroy(GameObject root, string path)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static Material GetMat(string name, Color tint)
        {
            string path = $"Assets/_Project/Materials/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                var shader = Shader.Find("ProjectAether/URP/AnimeCelLit") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", tint);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void EnsureDir(string parent, string child) { if (!AssetDatabase.IsValidFolder($"{parent}/{child}")) AssetDatabase.CreateFolder(parent, child); }
    }
}
#endif
