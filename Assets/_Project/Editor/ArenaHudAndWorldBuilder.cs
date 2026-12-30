#if UNITY_EDITOR
using ProjectAether.Combat;
using ProjectAether.Core.Events;
using ProjectAether.Economy;
using ProjectAether.Elements;
using ProjectAether.Progression;
using ProjectAether.UI;
using ProjectAether.VFX;
using ProjectAether.World;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectAether.EditorTools
{
    /// <summary>
    /// Companion builder invoked by GreyBoxArenaSceneBuilder to wire:
    /// Stamina Bar, Enemy Overhead Health+Aura Bars, Wish/Upgrade Modal, Mechanical Boss, and Torch+Chest Puzzle.
    /// </summary>
    public static class ArenaHudAndWorldBuilder
    {
        public static void AttachOverheadHud(GameObject target, float yOffset = 2.35f)
        {
            var canvasGo = new GameObject("OverheadHUD", typeof(Canvas), typeof(BillboardToCamera));
            canvasGo.transform.SetParent(target.transform, false);
            canvasGo.transform.localPosition = new Vector3(0f, yOffset, 0f);
            canvasGo.transform.localScale = Vector3.one * 0.01f;

            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var crt = canvasGo.GetComponent<RectTransform>();
            crt.sizeDelta = new Vector2(180f, 52f);

            var bg = CreateUiImage(canvasGo.transform, "HpBg", new Vector2(0f, 0f), new Vector2(150f, 16f), new Color(0.1f, 0.1f, 0.12f, 0.85f));
            var fill = CreateUiImage(bg.transform, "HpFill", Vector2.zero, new Vector2(146f, 12f), new Color(0.92f, 0.28f, 0.26f, 1f));
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;

            var badge = CreateUiImage(canvasGo.transform, "AuraBadge", new Vector2(0f, 22f), new Vector2(24f, 24f), Color.clear);

            var hud = canvasGo.AddComponent<EnemyOverheadHudUI>();
            SetRef(hud, "_health", target.GetComponent<HealthComponent>());
            SetRef(hud, "_aura", target.GetComponent<ElementalAuraComponent>());
            SetRef(hud, "_healthFill", fill);
            SetRef(hud, "_auraBadge", badge);
        }

        public static void AddStaminaBar(Transform hudRoot, FloatVariable staminaVar)
        {
            var container = new GameObject("StaminaBar", typeof(RectTransform), typeof(CanvasGroup));
            container.transform.SetParent(hudRoot, false);
            var rt = container.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 95f);
            rt.sizeDelta = new Vector2(280f, 18f);

            CreateUiImage(container.transform, "Bg", Vector2.zero, new Vector2(280f, 18f), new Color(0.1f, 0.1f, 0.12f, 0.75f));
            var fill = CreateUiImage(container.transform, "Fill", Vector2.zero, new Vector2(272f, 12f), new Color(0.98f, 0.84f, 0.24f, 1f));
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;

            var ui = container.AddComponent<StaminaBarUI>();
            SetRef(ui, "_staminaVariable", staminaVar);
            SetRef(ui, "_fillImage", fill);
            SetRef(ui, "_canvasGroup", container.GetComponent<CanvasGroup>());
        }

        public static void BuildWishAndUpgradeUi(Transform hudRoot, PlayerInventoryManager inv, ProjectAether.Character.PartyManager party, ProjectAether.Character.CharacterRoster rosterAsset, GachaBannerData banner)
        {
            var modalComp = hudRoot.gameObject.AddComponent<WishAndInventoryModalUI>();

            var openBtn = CreateButton(hudRoot, "Btn_OpenWishBag", "WISH / BAG (G)", new Vector2(-120f, -45f), new Vector2(200f, 52f), new Color(0.18f, 0.24f, 0.36f, 0.92f));
            var ort = openBtn.GetComponent<RectTransform>();
            ort.anchorMin = ort.anchorMax = new Vector2(1f, 1f);
            ort.anchoredPosition = new Vector2(-120f, -45f);
            UnityEventTools.AddPersistentListener(openBtn.onClick, modalComp.ToggleModal);

            var panel = CreateUiImage(hudRoot, "WishInventoryModal", Vector2.zero, new Vector2(960f, 580f), new Color(0.08f, 0.10f, 0.15f, 0.95f)).gameObject;
            var header = CreateText(panel.transform, "HeaderText", new Vector2(0f, 245f), new Vector2(880f, 44f), 22, TextAnchor.MiddleCenter);
            var roster = CreateText(panel.transform, "RosterText", new Vector2(-225f, 35f), new Vector2(440f, 340f), 17, TextAnchor.UpperLeft);
            var log = CreateText(panel.transform, "WishLogText", new Vector2(225f, 35f), new Vector2(440f, 340f), 17, TextAnchor.UpperLeft);
            log.text = "Press Wish x1 / x10 or +1600 Shards to pull 5★ heroes, then click 'Equip Active'!";

            UnityEventTools.AddPersistentListener(CreateButton(panel.transform, "Btn_Wish1", "Wish x1 (160)", new Vector2(-360f, -225f), new Vector2(145f, 46f), new Color(0.24f, 0.56f, 0.88f)).onClick, modalComp.OnWishOnceClicked);
            UnityEventTools.AddPersistentListener(CreateButton(panel.transform, "Btn_Wish10", "Wish x10 (1600)", new Vector2(-205f, -225f), new Vector2(150f, 46f), new Color(0.86f, 0.62f, 0.18f)).onClick, modalComp.OnWishTenClicked);
            UnityEventTools.AddPersistentListener(CreateButton(panel.transform, "Btn_AddShards", "+1600 Shards", new Vector2(-50f, -225f), new Vector2(140f, 46f), new Color(0.24f, 0.68f, 0.45f)).onClick, modalComp.OnGrantTestShardsClicked);
            UnityEventTools.AddPersistentListener(CreateButton(panel.transform, "Btn_NextChar", "Next Hero", new Vector2(95f, -225f), new Vector2(125f, 46f), new Color(0.32f, 0.42f, 0.62f)).onClick, modalComp.OnCycleSelectedCharacterClicked);
            UnityEventTools.AddPersistentListener(CreateButton(panel.transform, "Btn_EquipChar", "Equip Active", new Vector2(235f, -225f), new Vector2(135f, 46f), new Color(0.88f, 0.42f, 0.22f)).onClick, modalComp.OnEquipSelectedToActiveSlotClicked);
            UnityEventTools.AddPersistentListener(CreateButton(panel.transform, "Btn_UpChar", "LvUp Hero", new Vector2(375f, -225f), new Vector2(125f, 46f), new Color(0.55f, 0.35f, 0.85f)).onClick, modalComp.OnUpgradeSelectedCharacterClicked);
            UnityEventTools.AddPersistentListener(CreateButton(panel.transform, "Btn_Close", "X", new Vector2(445f, 255f), new Vector2(44f, 44f), new Color(0.75f, 0.22f, 0.22f)).onClick, modalComp.ToggleModal);

            SetRef(modalComp, "_inventory", inv);
            SetRef(modalComp, "_party", party);
            SetRef(modalComp, "_characterRoster", rosterAsset);
            SetRef(modalComp, "_activeBanner", banner);
            SetRef(modalComp, "_modalRoot", panel);
            SetRef(modalComp, "_currencyHeaderText", header);
            SetRef(modalComp, "_rosterStatusText", roster);
            SetRef(modalComp, "_wishLogText", log);
            panel.SetActive(false);
        }

        public static void BuildBossAndTorchPuzzle(Transform player, PlayerInventoryManager inv, ElementalVfxSpawner vfx, FloatingDamageSpawner dmg, Material bossMat, Material torchMat, Material chestMat)
        {
            int enemyLayer = LayerMask.NameToLayer("Enemy");
            int playerLayer = LayerMask.NameToLayer("Player");

            // Mechanical Boss with Pyro Shield (break with Hydro Lyra [2] -> Vaporize!)
            var boss = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            boss.name = "Boss_PyroGuardian";
            boss.transform.position = new Vector3(16f, 1.8f, 16f);
            boss.transform.localScale = new Vector3(1.8f, 1.8f, 1.8f);
            if (enemyLayer >= 0) boss.layer = enemyLayer;
            boss.GetComponent<Renderer>().sharedMaterial = bossMat;
            boss.AddComponent<HealthComponent>();
            boss.AddComponent<ElementalAuraComponent>();
            var bossAi = boss.AddComponent<ElementalShieldBossAI>();
            SetRef(bossAi, "_inventory", inv);
            if (playerLayer >= 0) { var so = new SerializedObject(bossAi); so.FindProperty("_playerLayerMask").intValue = 1 << playerLayer; so.ApplyModifiedPropertiesWithoutUndo(); }
            AttachOverheadHud(boss, 2.6f);

            // 2 Pyro Torches + Locked Treasure Chest Puzzle
            var t1 = CreateTorch("PyroTorch_1", new Vector3(8f, 0.8f, -5f), torchMat, enemyLayer);
            var t2 = CreateTorch("PyroTorch_2", new Vector3(12f, 0.8f, -5f), torchMat, enemyLayer);

            var chest = GameObject.CreatePrimitive(PrimitiveType.Cube);
            chest.name = "TreasureChest_Puzzle";
            chest.transform.position = new Vector3(10f, 0.55f, -7.5f);
            chest.transform.localScale = new Vector3(1.4f, 1.1f, 1.0f);
            chest.GetComponent<Renderer>().sharedMaterial = chestMat;
            var chestComp = chest.AddComponent<TreasureChestInteractable>();
            SetRef(chestComp, "_inventory", inv);
            SetRef(chestComp, "_playerTransform", player);
            SetRef(chestComp, "_chestRenderer", chest.GetComponent<Renderer>());
            SetRef(chestComp, "_vfxSpawner", vfx);
            SetRef(chestComp, "_floatingText", dmg);
            var cso = new SerializedObject(chestComp);
            var arr = cso.FindProperty("_requiredTorches");
            arr.ClearArray();
            arr.InsertArrayElementAtIndex(0); arr.GetArrayElementAtIndex(0).objectReferenceValue = t1;
            arr.InsertArrayElementAtIndex(1); arr.GetArrayElementAtIndex(1).objectReferenceValue = t2;
            cso.ApplyModifiedPropertiesWithoutUndo();
        }

        private static ElementalTorch CreateTorch(string name, Vector3 pos, Material mat, int enemyLayer)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.position = pos;
            go.transform.localScale = new Vector3(0.65f, 0.8f, 0.65f);
            if (enemyLayer >= 0) go.layer = enemyLayer;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            go.AddComponent<ElementalAuraComponent>();
            var torch = go.AddComponent<ElementalTorch>();
            SetRef(torch, "_flameRenderer", go.GetComponent<Renderer>());
            return torch;
        }

        private static Image CreateUiImage(Transform parent, string name, Vector2 pos, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.color = color;
            return img;
        }

        private static Text CreateText(Transform parent, string name, Vector2 pos, Vector2 size, int fontSize, TextAnchor align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var t = go.GetComponent<Text>();
            t.fontSize = fontSize;
            t.alignment = align;
            t.color = Color.white;
            return t;
        }

        private static Button CreateButton(Transform parent, string name, string label, Vector2 pos, Vector2 size, Color color)
        {
            var img = CreateUiImage(parent, name, pos, size, color);
            var btn = img.gameObject.AddComponent<Button>();
            var t = CreateText(img.transform, "Label", Vector2.zero, size, 18, TextAnchor.MiddleCenter);
            t.text = label;
            t.raycastTarget = false;
            return btn;
        }

        private static void SetRef(Object target, string field, Object value) { var so = new SerializedObject(target); so.FindProperty(field).objectReferenceValue = value; so.ApplyModifiedPropertiesWithoutUndo(); }
    }
}
#endif
