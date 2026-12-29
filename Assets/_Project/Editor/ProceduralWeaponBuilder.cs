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

        public static WeaponData[] BuildAllElementalWeapons()
        {
            EnsureDir("Assets/_Project/Prefabs", "Weapons");
            EnsureDir("Assets/_Project/ScriptableObjects", "Weapons");
            EnsureDir("Assets/_Project", "Materials");

            var gold = GetMat("Mat_Wpn_Gold", new Color(0.95f, 0.78f, 0.30f));
            var grip = GetMat("Mat_Wpn_Grip", new Color(0.18f, 0.16f, 0.22f));

            var pyroPrefab = BuildSwordPrefab("Weapon_PyroBlade", GetMat("Mat_Wpn_Pyro", new Color(0.98f, 0.34f, 0.16f)), gold, grip, width: 0.15f, length: 1.18f);
            var anemoPrefab = BuildSwordPrefab("Weapon_AnemoSword", GetMat("Mat_Wpn_Anemo", new Color(0.28f, 0.92f, 0.76f)), gold, grip, width: 0.10f, length: 1.12f);
            var hydroPrefab = BuildCatalystPrefab("Weapon_HydroCatalyst", GetMat("Mat_Wpn_Hydro", new Color(0.22f, 0.74f, 1.0f)), gold);
            var electroPrefab = BuildBowPrefab("Weapon_ElectroBow", GetMat("Mat_Wpn_Electro", new Color(0.68f, 0.34f, 0.98f)), gold);

            return new[]
            {
                SaveWeaponData("wpn_pyro_blade", "Crimson Aether Blade", WeaponClass.Sword, 4, 48f, pyroPrefab),
                SaveWeaponData("wpn_hydro_catalyst", "Tidecaller Grimoire Orb", WeaponClass.Catalyst, 4, 44f, hydroPrefab),
                SaveWeaponData("wpn_electro_bow", "Stormpiercer Bow", WeaponClass.Bow, 4, 46f, electroPrefab),
                SaveWeaponData("wpn_anemo_sword", "Zephyr Gale Edge", WeaponClass.Sword, 4, 45f, anemoPrefab)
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
