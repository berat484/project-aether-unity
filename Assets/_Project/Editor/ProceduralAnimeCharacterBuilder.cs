#if UNITY_EDITOR
using ProjectAether.Character;
using ProjectAether.Progression;
using UnityEditor;
using UnityEngine;

namespace ProjectAether.EditorTools
{
    /// <summary>
    /// Generates 4 stylized articulated 3D anime characters (Kael, Lyra, Vex, Sora)
    /// with distinct hair silhouettes, capes, gold armor trim, glowing element emblems,
    /// pop-out 3D Glider Wings, mounted elemental weapons, and Sprite portraits.
    /// </summary>
    public static class ProceduralAnimeCharacterBuilder
    {
        private const string SO_CHAR_DIR = "Assets/_Project/ScriptableObjects/Characters";
        private const string PREFAB_DIR = "Assets/_Project/Prefabs/Characters";
        private const string PORTRAIT_DIR = "Assets/_Project/Art/UI/Portraits";

        [MenuItem("Project Aether/Build 3D Stylized Characters & Weapons", priority = 1)]
        public static CharacterData[] BuildAllCharactersAndWeapons()
        {
            ProjectAetherBootstrapWindow.GenerateAllAssets();
            EnsureDir("Assets/_Project/Prefabs", "Characters");
            EnsureDir("Assets/_Project", "Materials");

            var weapons = ProceduralWeaponBuilder.BuildAllElementalWeapons();

            // 4 Starter 4-Star Characters
            var kael = BuildChar("char_pyro_blade", "Kael", "portrait_kael.jpg", weapons[0],
                hairCol: new Color(0.82f, 0.18f, 0.16f), outfitCol: new Color(0.18f, 0.20f, 0.26f),
                accentCol: new Color(0.95f, 0.30f, 0.18f), eyeCol: new Color(1.0f, 0.70f, 0.18f),
                isFloatingWeapon: false, isFemale: false, isFiveStar: false);

            var lyra = BuildChar("char_hydro_mage", "Lyra", "portrait_lyra.jpg", weapons[1],
                hairCol: new Color(0.18f, 0.48f, 0.88f), outfitCol: new Color(0.92f, 0.95f, 0.98f),
                accentCol: new Color(0.20f, 0.74f, 0.98f), eyeCol: new Color(0.28f, 0.86f, 1.0f),
                isFloatingWeapon: true, isFemale: true, isFiveStar: false);

            var sera = BuildChar("char_electro_bow", "Sera", "portrait_sera.jpg", weapons[2],
                hairCol: new Color(0.36f, 0.20f, 0.58f), outfitCol: new Color(0.16f, 0.13f, 0.26f),
                accentCol: new Color(0.74f, 0.36f, 0.98f), eyeCol: new Color(0.84f, 0.46f, 1.0f),
                isFloatingWeapon: false, isFemale: true, isFiveStar: false);

            var sora = BuildChar("char_anemo_wind", "Sora", "portrait_sora.jpg", weapons[3],
                hairCol: new Color(0.22f, 0.68f, 0.60f), outfitCol: new Color(0.90f, 0.96f, 0.94f),
                accentCol: new Color(0.26f, 0.88f, 0.72f), eyeCol: new Color(0.32f, 0.95f, 0.76f),
                isFloatingWeapon: false, isFemale: false, isFiveStar: false);

            // 4 Launch 5-Star Banner Characters
            var aurelia = BuildChar("char_aether_5", "Aurelia5", "portrait_aurelia_5.jpg", weapons[4],
                hairCol: new Color(0.84f, 0.94f, 0.92f), outfitCol: new Color(0.95f, 0.96f, 0.98f),
                accentCol: new Color(0.22f, 0.90f, 0.72f), eyeCol: new Color(0.28f, 0.98f, 0.78f),
                isFloatingWeapon: false, isFemale: true, isFiveStar: true);

            var ignia = BuildChar("char_pyro_5", "Ignia5", "portrait_ignia_5.jpg", weapons[5],
                hairCol: new Color(0.88f, 0.14f, 0.16f), outfitCol: new Color(0.20f, 0.08f, 0.12f),
                accentCol: new Color(1.0f, 0.34f, 0.14f), eyeCol: new Color(1.0f, 0.78f, 0.18f),
                isFloatingWeapon: false, isFemale: true, isFiveStar: true);

            var caspian = BuildChar("char_hydro_5", "Caspian5", "portrait_caspian_5.jpg", weapons[6],
                hairCol: new Color(0.76f, 0.88f, 0.98f), outfitCol: new Color(0.12f, 0.20f, 0.38f),
                accentCol: new Color(0.20f, 0.72f, 1.0f), eyeCol: new Color(0.30f, 0.88f, 1.0f),
                isFloatingWeapon: false, isFemale: false, isFiveStar: true);

            var raiko = BuildChar("char_electro_5", "Raiko5", "portrait_raiko_5.jpg", weapons[7],
                hairCol: new Color(0.78f, 0.74f, 0.94f), outfitCol: new Color(0.14f, 0.10f, 0.26f),
                accentCol: new Color(0.72f, 0.34f, 1.0f), eyeCol: new Color(0.88f, 0.44f, 1.0f),
                isFloatingWeapon: false, isFemale: false, isFiveStar: true);

            SaveCharacterRoster(new[] { kael, lyra, sera, sora, aurelia, ignia, caspian, raiko });
            AssetDatabase.SaveAssets();
            Debug.Log("[ProjectAether] Built 8 stylized 3D characters (4x 4★ starters + 4x 5★ launch banner) + weapons + portraits!");
            return new[] { kael, lyra, sera, sora };
        }

        public static CharacterRoster SaveCharacterRoster(CharacterData[] allChars)
        {
            string path = $"{SO_CHAR_DIR}/MainCharacterRoster.asset";
            var roster = AssetDatabase.LoadAssetAtPath<CharacterRoster>(path);
            if (roster == null)
            {
                roster = ScriptableObject.CreateInstance<CharacterRoster>();
                AssetDatabase.CreateAsset(roster, path);
            }
            roster.AllCharacters.Clear();
            foreach (var c in allChars)
            {
                if (c != null) roster.AllCharacters.Add(c);
            }
            EditorUtility.SetDirty(roster);
            return roster;
        }

        private static CharacterData BuildChar(
            string charId, string shortName, string portraitFile, WeaponData weapon,
            Color hairCol, Color outfitCol, Color accentCol, Color eyeCol, bool isFloatingWeapon, bool isFemale, bool isFiveStar)
        {
            var skin = GetMat("Mat_AnimeSkin", new Color(0.98f, 0.86f, 0.78f));
            var gold = GetMat("Mat_ArmorGold", new Color(0.94f, 0.78f, 0.32f));
            var boots = GetMat("Mat_DarkBoots", new Color(0.14f, 0.14f, 0.18f));
            var hair = GetMat($"Mat_{shortName}_Hair", hairCol);
            var outfit = GetMat($"Mat_{shortName}_Outfit", outfitCol);
            var accent = GetMat($"Mat_{shortName}_Accent", accentCol);
            var eyes = GetMat($"Mat_{shortName}_Eyes", eyeCol);

            var root = new GameObject($"Char_{shortName}_3D");
            var rig = root.AddComponent<ProceduralCharacterRig>();

            // Torso & silhouette (curvy hourglass for female characters, heroic broad-shouldered for male)
            var torso = CreatePivot(root.transform, "Torso", new Vector3(0f, 1.02f, 0f));
            rig.Torso = torso;
            if (isFemale)
            {
                AddPart(torso, "UpperTorso", PrimitiveType.Capsule, new Vector3(0f, 0.08f, 0f), new Vector3(0.34f, 0.28f, 0.24f), Vector3.zero, outfit);
                AddPart(torso, "Waist", PrimitiveType.Cylinder, new Vector3(0f, -0.14f, 0f), new Vector3(0.24f, 0.13f, 0.20f), Vector3.zero, outfit);
                AddPart(torso, "BustL", PrimitiveType.Sphere, new Vector3(-0.095f, 0.13f, 0.125f), new Vector3(0.21f, 0.19f, 0.21f), Vector3.zero, outfit);
                AddPart(torso, "BustR", PrimitiveType.Sphere, new Vector3(0.095f, 0.13f, 0.125f), new Vector3(0.21f, 0.19f, 0.21f), Vector3.zero, outfit);
                AddPart(torso, "HipsSkirt", PrimitiveType.Cylinder, new Vector3(0f, -0.32f, 0f), new Vector3(0.42f, 0.18f, 0.34f), Vector3.zero, accent);
                AddPart(torso, "NeckTrim", PrimitiveType.Cylinder, new Vector3(0f, 0.27f, 0f), new Vector3(0.22f, 0.045f, 0.20f), Vector3.zero, gold);
                AddPart(torso, "VisionGem", PrimitiveType.Sphere, new Vector3(0f, 0.22f, 0.14f), new Vector3(0.09f, 0.09f, 0.06f), Vector3.zero, accent);
            }
            else
            {
                AddPart(torso, "Chest", PrimitiveType.Capsule, Vector3.zero, new Vector3(0.42f, 0.36f, 0.28f), Vector3.zero, outfit);
                AddPart(torso, "ScarfCollar", PrimitiveType.Cylinder, new Vector3(0f, 0.28f, 0f), new Vector3(0.44f, 0.06f, 0.34f), Vector3.zero, accent);
                AddPart(torso, "VisionGem", PrimitiveType.Sphere, new Vector3(0.12f, 0.22f, 0.16f), new Vector3(0.11f, 0.11f, 0.07f), Vector3.zero, accent);
                AddPart(torso, "ShoulderL", PrimitiveType.Sphere, new Vector3(-0.27f, 0.24f, 0f), new Vector3(0.17f, 0.14f, 0.18f), Vector3.zero, gold);
                AddPart(torso, "ShoulderR", PrimitiveType.Sphere, new Vector3(0.27f, 0.24f, 0f), new Vector3(0.17f, 0.14f, 0.18f), Vector3.zero, gold);
            }

            if (isFiveStar)
            {
                AddPart(torso, "FiveStarHalo", PrimitiveType.Cylinder, new Vector3(0f, 0.34f, -0.22f), new Vector3(0.56f, 0.018f, 0.56f), new Vector3(90f, 0f, 0f), gold);
                AddPart(torso, "FiveStarBelt", PrimitiveType.Cylinder, new Vector3(0f, -0.18f, 0f), new Vector3(isFemale ? 0.30f : 0.44f, 0.04f, isFemale ? 0.25f : 0.32f), Vector3.zero, gold);
            }

            // Flowing Cape
            var cape = CreatePivot(torso, "CapePivot", new Vector3(0f, 0.24f, -0.15f));
            rig.Cape = cape;
            AddPart(cape, "CapeMesh", PrimitiveType.Cube, new Vector3(0f, -0.42f, -0.04f), new Vector3(isFemale ? 0.48f : 0.52f, isFiveStar ? 0.96f : 0.86f, 0.04f), Vector3.zero, accent);

            // Head, Anime Hair & Eyes
            var head = CreatePivot(torso, "Head", new Vector3(0f, 0.48f, 0f));
            rig.Head = head;
            AddPart(head, "Face", PrimitiveType.Sphere, Vector3.zero, new Vector3(0.35f, 0.37f, 0.33f), Vector3.zero, skin);
            AddPart(head, "HairCap", PrimitiveType.Sphere, new Vector3(0f, 0.05f, -0.02f), new Vector3(0.40f, 0.39f, 0.38f), Vector3.zero, hair);
            AddPart(head, "HairBack", PrimitiveType.Capsule, new Vector3(0f, isFemale ? -0.22f : -0.10f, -0.14f), new Vector3(0.36f, isFemale ? 0.44f : 0.26f, 0.20f), new Vector3(12f, 0f, 0f), hair);
            if (isFemale)
            {
                AddPart(head, "HairOrnament", PrimitiveType.Sphere, new Vector3(0.17f, 0.14f, 0.02f), new Vector3(0.10f, 0.14f, 0.08f), new Vector3(0f, 0f, -20f), gold);
                AddPart(head, "SideLockL", PrimitiveType.Capsule, new Vector3(-0.17f, -0.14f, 0.04f), new Vector3(0.09f, 0.24f, 0.09f), Vector3.zero, hair);
                AddPart(head, "SideLockR", PrimitiveType.Capsule, new Vector3(0.17f, -0.14f, 0.04f), new Vector3(0.09f, 0.24f, 0.09f), Vector3.zero, hair);
            }
            if (isFiveStar)
            {
                AddPart(head, "CrownTiara", PrimitiveType.Cube, new Vector3(0f, 0.22f, 0.11f), new Vector3(0.22f, 0.06f, 0.05f), new Vector3(-12f, 0f, 0f), gold);
            }
            AddPart(head, "HairBangL", PrimitiveType.Cube, new Vector3(-0.11f, 0.08f, 0.15f), new Vector3(0.10f, 0.18f, 0.08f), new Vector3(8f, 0f, 18f), hair);
            AddPart(head, "HairBangR", PrimitiveType.Cube, new Vector3(0.11f, 0.08f, 0.15f), new Vector3(0.10f, 0.18f, 0.08f), new Vector3(8f, 0f, -18f), hair);
            AddPart(head, "EyeL", PrimitiveType.Sphere, new Vector3(-0.08f, 0.00f, 0.155f), new Vector3(0.068f, 0.078f, 0.03f), Vector3.zero, eyes);
            AddPart(head, "EyeR", PrimitiveType.Sphere, new Vector3(0.08f, 0.00f, 0.155f), new Vector3(0.068f, 0.078f, 0.03f), Vector3.zero, eyes);

            // Articulated Arms & Legs
            float armOffset = isFemale ? 0.24f : 0.29f;
            float armRad = isFemale ? 0.105f : 0.13f;
            float legRad = isFemale ? 0.13f : 0.15f;
            rig.LeftArmPivot = BuildLimb(torso, "LeftArm", new Vector3(-armOffset, 0.20f, 0f), armRad, 0.54f, isFemale ? skin : outfit, skin);
            rig.RightArmPivot = BuildLimb(torso, "RightArm", new Vector3(armOffset, 0.20f, 0f), armRad, 0.54f, isFemale ? skin : outfit, skin);
            rig.LeftLegPivot = BuildLimb(root.transform, "LeftLeg", new Vector3(-0.11f, 0.72f, 0f), legRad, 0.72f, isFemale ? skin : outfit, boots);
            rig.RightLegPivot = BuildLimb(root.transform, "RightLeg", new Vector3(0.11f, 0.72f, 0f), legRad, 0.72f, isFemale ? skin : outfit, boots);

            // Fold-out 3D Glider Wings on back
            var wings = new GameObject("GliderWings");
            wings.transform.SetParent(torso, false);
            wings.transform.localPosition = new Vector3(0f, 0.30f, -0.22f);
            AddPart(wings.transform, "WingL", PrimitiveType.Cube, new Vector3(-0.85f, 0.12f, -0.05f), new Vector3(1.55f, 0.05f, 0.55f), new Vector3(10f, 12f, 12f), accent);
            AddPart(wings.transform, "WingR", PrimitiveType.Cube, new Vector3(0.85f, 0.12f, -0.05f), new Vector3(1.55f, 0.05f, 0.55f), new Vector3(10f, -12f, -12f), accent);
            AddPart(wings.transform, "WingCore", PrimitiveType.Sphere, Vector3.zero, new Vector3(0.22f, 0.22f, 0.22f), Vector3.zero, gold);
            wings.SetActive(false);
            rig.GliderWings = wings;

            // Attach signature 3D elemental weapon
            if (weapon?.WeaponModelPrefab != null)
            {
                if (isFloatingWeapon)
                {
                    var orbPivot = CreatePivot(root.transform, "FloatingCatalyst", new Vector3(0.58f, 1.25f, 0.25f));
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(weapon.WeaponModelPrefab);
                    inst.transform.SetParent(orbPivot, false);
                    rig.FloatingOrb = orbPivot;
                }
                else
                {
                    Transform handParent = weapon.Class == WeaponClass.Bow ? rig.LeftArmPivot : rig.RightArmPivot;
                    var mount = CreatePivot(handParent, "WeaponMount", new Vector3(0f, -0.52f, 0.06f));
                    mount.localEulerAngles = weapon.Class == WeaponClass.Bow
                        ? new Vector3(0f, 90f, 0f)
                        : (weapon.Class == WeaponClass.Polearm ? new Vector3(62f, 0f, 0f) : new Vector3(78f, 0f, 0f));
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(weapon.WeaponModelPrefab);
                    inst.transform.SetParent(mount, false);
                    rig.WeaponMount = mount;
                }
            }

            string prefabPath = $"{PREFAB_DIR}/Char_{shortName}_3D.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);

            var data = AssetDatabase.LoadAssetAtPath<CharacterData>($"{SO_CHAR_DIR}/{charId}.asset");
            if (data != null)
            {
                data.CharacterPrefab = prefab;
                data.PortraitIcon = LoadPortraitSprite($"{PORTRAIT_DIR}/{portraitFile}");
                EditorUtility.SetDirty(data);
            }
            return data;
        }

        private static Transform BuildLimb(Transform parent, string name, Vector3 pivotPos, float radius, float length, Material upperMat, Material lowerMat)
        {
            var pivot = CreatePivot(parent, name, pivotPos);
            AddPart(pivot, "Upper", PrimitiveType.Capsule, new Vector3(0f, -length * 0.28f, 0f), new Vector3(radius, length * 0.30f, radius), Vector3.zero, upperMat);
            AddPart(pivot, "Lower", PrimitiveType.Capsule, new Vector3(0f, -length * 0.72f, 0f), new Vector3(radius * 0.88f, length * 0.28f, radius * 0.88f), Vector3.zero, lowerMat);
            return pivot;
        }

        private static Sprite LoadPortraitSprite(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null && (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single))
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Transform CreatePivot(Transform parent, string name, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go.transform;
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
