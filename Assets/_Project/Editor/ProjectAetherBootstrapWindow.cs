#if UNITY_EDITOR
using System.Collections.Generic;
using ProjectAether.Character;
using ProjectAether.Core.Events;
using ProjectAether.Economy;
using ProjectAether.Elements;
using UnityEditor;
using UnityEngine;

namespace ProjectAether.EditorTools
{
    /// <summary>
    /// One-click bootstrapper that creates all MVP ScriptableObject assets
    /// (Stamina, InputReader, 7 Elemental Reactions, ReactionDatabase, 4 Starter Characters, Gacha Banner).
    /// </summary>
    public class ProjectAetherBootstrapWindow : EditorWindow
    {
        private const string ROOT = "Assets/_Project/ScriptableObjects";

        [MenuItem("Project Aether/Setup MVP Assets")]
        public static void ShowWindow() => GetWindow<ProjectAetherBootstrapWindow>("Project Aether Setup");

        private void OnGUI()
        {
            GUILayout.Label("Project Aether — MVP Asset Bootstrapper", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Creates default ScriptableObjects for Stamina, Cross-Platform Input, 4-Element Reactions, " +
                "4 Starter Characters (Pyro/Hydro/Electro/Anemo), and a Standard Gacha Banner.",
                MessageType.Info);

            if (GUILayout.Button("Generate Default MVP ScriptableObjects", GUILayout.Height(36)))
            {
                GenerateAllAssets();
            }
        }

        public static void GenerateAllAssets()
        {
            EnsureFolders();

            CreateOrLoad<FloatVariable>($"{ROOT}/Variables/PlayerStamina.asset");
            CreateOrLoad<CrossPlatformInputReader>($"{ROOT}/Input/MainInputReader.asset");

            var reactions = new List<ElementReactionData>
            {
                CreateReaction("Vaporize", ElementType.Hydro, ElementType.Pyro, ReactionCategory.Amplifying, 1.5f, 0f, 0f, 1.0f, false, new Color(1f, 0.62f, 0.25f)),
                CreateReaction("ForwardVaporize", ElementType.Pyro, ElementType.Hydro, ReactionCategory.Amplifying, 2.0f, 0f, 0f, 1.5f, false, new Color(0.35f, 0.78f, 1f)),
                CreateReaction("ElectroCharged", ElementType.Hydro, ElementType.Electro, ReactionCategory.Transformative, 1f, 110f, 4f, 0.6f, false, new Color(0.75f, 0.45f, 1f)),
                CreateReaction("Overloaded", ElementType.Pyro, ElementType.Electro, ReactionCategory.Transformative, 1f, 200f, 5f, 1.0f, false, new Color(1f, 0.35f, 0.45f)),
                CreateReaction("SwirlPyro", ElementType.Pyro, ElementType.Anemo, ReactionCategory.Transformative, 1f, 80f, 6f, 0.8f, true, new Color(0.45f, 0.95f, 0.78f)),
                CreateReaction("SwirlHydro", ElementType.Hydro, ElementType.Anemo, ReactionCategory.Transformative, 1f, 80f, 6f, 0.8f, true, new Color(0.45f, 0.95f, 0.78f)),
                CreateReaction("SwirlElectro", ElementType.Electro, ElementType.Anemo, ReactionCategory.Transformative, 1f, 80f, 6f, 0.8f, true, new Color(0.45f, 0.95f, 0.78f))
            };

            var db = CreateOrLoad<ElementReactionDatabase>($"{ROOT}/Elements/ElementReactionDatabase.asset");
            var so = new SerializedObject(db);
            var prop = so.FindProperty("_reactions");
            prop.ClearArray();
            for (int i = 0; i < reactions.Count; i++)
            {
                prop.InsertArrayElementAtIndex(i);
                prop.GetArrayElementAtIndex(i).objectReferenceValue = reactions[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(db);

            // 4 Starter 4-Star Characters
            CreateCharacter("char_pyro_blade", "Kael (Pyro Blade)", ElementType.Pyro, WeaponClass.Sword, 1100f, 135f, 40f, 4);
            CreateCharacter("char_hydro_mage", "Lyra (Hydro Catalyst)", ElementType.Hydro, WeaponClass.Catalyst, 950f, 115f, 80f, 4);
            CreateCharacter("char_electro_bow", "Sera (Electro Archer)", ElementType.Electro, WeaponClass.Bow, 920f, 128f, 60f, 4);
            CreateCharacter("char_anemo_wind", "Sora (Anemo Gale)", ElementType.Anemo, WeaponClass.Sword, 1020f, 110f, 140f, 4);

            // 4 Launch 5-Star Banner Characters
            CreateCharacter("char_aether_5", "Aurelia ★5 (Celestial Anemo)", ElementType.Anemo, WeaponClass.Polearm, 1380f, 175f, 180f, 5);
            CreateCharacter("char_pyro_5", "Ignia ★5 (Phoenix Pyro)", ElementType.Pyro, WeaponClass.Sword, 1450f, 188f, 90f, 5);
            CreateCharacter("char_hydro_5", "Caspian ★5 (Abyssal Hydro)", ElementType.Hydro, WeaponClass.Sword, 1420f, 172f, 120f, 5);
            CreateCharacter("char_electro_5", "Raiko ★5 (Thunder Electro)", ElementType.Electro, WeaponClass.Polearm, 1360f, 184f, 110f, 5);

            var banner = CreateOrLoad<GachaBannerData>($"{ROOT}/Economy/Banner_WindsOfAether.asset");
            banner.StandardFiveStarIds = new[] { "char_pyro_5", "char_hydro_5", "char_electro_5" };
            EditorUtility.SetDirty(banner);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ProjectAether] Generated all MVP ScriptableObjects under " + ROOT);
        }

        private static ElementReactionData CreateReaction(
            string fileName, ElementType aura, ElementType trigger, ReactionCategory cat,
            float mult, float baseDmg, float aoe, float gauge, bool spread, Color color)
        {
            var r = CreateOrLoad<ElementReactionData>($"{ROOT}/Elements/Reaction_{fileName}.asset");
            r.ReactionName = fileName;
            r.ExistingAura = aura;
            r.TriggerElement = trigger;
            r.Category = cat;
            r.DamageMultiplier = mult;
            r.BaseTransformativeDamage = baseDmg;
            r.AreaOfEffectRadius = aoe;
            r.AuraGaugeConsumed = gauge;
            r.SpreadsExistingAura = spread;
            r.FloatingTextColor = color;
            EditorUtility.SetDirty(r);
            return r;
        }

        private static void CreateCharacter(string id, string title, ElementType el, WeaponClass wpn, float hp, float atk, float em, int rarityStars = 4)
        {
            var c = CreateOrLoad<CharacterData>($"{ROOT}/Characters/{id}.asset");
            c.CharacterId = id;
            c.DisplayName = title;
            c.Element = el;
            c.Weapon = wpn;
            c.RarityStars = rarityStars;
            c.MaxHealth = hp;
            c.BaseAttack = atk;
            c.ElementalMastery = em;
            EditorUtility.SetDirty(c);
        }

        private static T CreateOrLoad<T>(string assetPath) where T : ScriptableObject
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(assetPath);
            if (existing != null) return existing;
            var instance = CreateInstance<T>();
            AssetDatabase.CreateAsset(instance, assetPath);
            return instance;
        }

        private static void EnsureFolders()
        {
            string[] folders = { "Variables", "Input", "Elements", "Characters", "Economy" };
            if (!AssetDatabase.IsValidFolder("Assets/_Project")) AssetDatabase.CreateFolder("Assets", "_Project");
            if (!AssetDatabase.IsValidFolder(ROOT)) AssetDatabase.CreateFolder("Assets/_Project", "ScriptableObjects");
            foreach (var sub in folders)
            {
                if (!AssetDatabase.IsValidFolder($"{ROOT}/{sub}"))
                    AssetDatabase.CreateFolder(ROOT, sub);
            }
        }
    }
}
#endif
