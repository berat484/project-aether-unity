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

            var openBtn = CreateButton(hudRoot, "Btn_OpenWishBag", "WISH / PARTY (G)", new Vector2(-125f, -45f), new Vector2(215f, 52f), new Color(0.18f, 0.24f, 0.36f, 0.92f));
            var ort = openBtn.GetComponent<RectTransform>();
            ort.anchorMin = ort.anchorMax = new Vector2(1f, 1f);
            ort.anchoredPosition = new Vector2(-125f, -45f);
            UnityEventTools.AddPersistentListener(openBtn.onClick, modalComp.ToggleModal);

            var panel = CreateUiImage(hudRoot, "WishInventoryModal", Vector2.zero, new Vector2(1040f, 640f), new Color(0.08f, 0.10f, 0.15f, 0.96f)).gameObject;
            var header = CreateText(panel.transform, "HeaderText", new Vector2(0f, 275f), new Vector2(940f, 38f), 20, TextAnchor.MiddleCenter);
            var partyBar = CreateText(panel.transform, "PartySlotsText", new Vector2(0f, 232f), new Vector2(960f, 32f), 17, TextAnchor.MiddleCenter);
            partyBar.color = new Color(0.65f, 0.92f, 1f);

            // Top Tab Bar
            UnityEventTools.AddPersistentListener(CreateButton(panel.transform, "Btn_TabWish", "1. WISH & HEROES", new Vector2(-280f, 188f), new Vector2(220f, 40f), new Color(0.24f, 0.44f, 0.72f)).onClick, modalComp.OnSelectTabWish);
            UnityEventTools.AddPersistentListener(CreateButton(panel.transform, "Btn_TabParty", "2. PARTY SETUP", new Vector2(0f, 188f), new Vector2(220f, 40f), new Color(0.26f, 0.56f, 0.46f)).onClick, modalComp.OnSelectTabParty);
            UnityEventTools.AddPersistentListener(CreateButton(panel.transform, "Btn_TabWeapons", "3. WEAPONS", new Vector2(280f, 188f), new Vector2(220f, 40f), new Color(0.58f, 0.36f, 0.72f)).onClick, modalComp.OnSelectTabWeapons);

            var roster = CreateText(panel.transform, "RosterText", new Vector2(-245f, -5f), new Vector2(490f, 315f), 16, TextAnchor.UpperLeft);
            var log = CreateText(panel.transform, "WishLogText", new Vector2(255f, -5f), new Vector2(470f, 315f), 16, TextAnchor.UpperLeft);
            log.text = "Use tabs above for Wish (1x/10x), 4-Slot Party Setup, or Weapon Equip & Upgrade!";

            // Row 1: Wish & Hero Actions
            UnityEventTools.AddPersistentListener(CreateButton(panel.transform, "Btn_Wish1", "Wish x1 (160)", new Vector2(-415f, -205f), new Vector2(150f, 44f), new Color(0.24f, 0.56f, 0.88f)).onClick, modalComp.OnWishOnceClicked);
            UnityEventTools.AddPersistentListener(CreateButton(panel.transform, "Btn_Wish10", "Wish x10 (1600)", new Vector2(-255f, -205f), new Vector2(155f, 44f), new Color(0.86f, 0.62f, 0.18f)).onClick, modalComp.OnWishTenClicked);
            UnityEventTools.AddPersistentListener(CreateButton(panel.transform, "Btn_AddShards", "+1600 Shards", new Vector2(-95f, -205f), new Vector2(145f, 44f), new Color(0.24f, 0.68f, 0.45f)).onClick, modalComp.OnGrantTestShardsClicked);
            UnityEventTools.AddPersistentListener(CreateButton(panel.transform, "Btn_NextChar", "Next Hero", new Vector2(60f, -205f), new Vector2(140f, 44f), new Color(0.32f, 0.42f, 0.62f)).onClick, modalComp.OnCycleSelectedCharacterClicked);
            UnityEventTools.AddPersistentListener(CreateButton(panel.transform, "Btn_EquipChar", "Assign Slot", new Vector2(215f, -205f), new Vector2(145f, 44f), new Color(0.88f, 0.42f, 0.22f)).onClick, modalComp.OnEquipSelectedToActiveSlotClicked);
            UnityEventTools.AddPersistentListener(CreateButton(panel.transform, "Btn_UpChar", "LvUp Hero", new Vector2(375f, -205f), new Vector2(145f, 44f), new Color(0.55f, 0.35f, 0.85f)).onClick, modalComp.OnUpgradeSelectedCharacterClicked);

            // Row 2: Party Slot & Weapon Controls
            UnityEventTools.AddPersistentListener(CreateButton(panel.transform, "Btn_NextSlot", "Slot P1-P4", new Vector2(-335f, -262f), new Vector2(155f, 42f), new Color(0.24f, 0.52f, 0.56f)).onClick, modalComp.OnCyclePartySlotClicked);
            UnityEventTools.AddPersistentListener(CreateButton(panel.transform, "Btn_SwapSlot", "Swap Slot ->", new Vector2(-165f, -262f), new Vector2(160f, 42f), new Color(0.28f, 0.48f, 0.68f)).onClick, modalComp.OnSwapSelectedSlotNextClicked);
            UnityEventTools.AddPersistentListener(CreateButton(panel.transform, "Btn_NextWeapon", "Next Weapon", new Vector2(15f, -262f), new Vector2(165f, 42f), new Color(0.42f, 0.38f, 0.66f)).onClick, modalComp.OnCycleSelectedWeaponClicked);
            UnityEventTools.AddPersistentListener(CreateButton(panel.transform, "Btn_EquipWeapon", "Equip Weapon", new Vector2(195f, -262f), new Vector2(165f, 42f), new Color(0.76f, 0.48f, 0.22f)).onClick, modalComp.OnEquipSelectedWeaponClicked);
            UnityEventTools.AddPersistentListener(CreateButton(panel.transform, "Btn_UpWeapon", "LvUp Weapon", new Vector2(375f, -262f), new Vector2(165f, 42f), new Color(0.64f, 0.30f, 0.72f)).onClick, modalComp.OnUpgradeFirstWeaponClicked);

            UnityEventTools.AddPersistentListener(CreateButton(panel.transform, "Btn_Close", "X", new Vector2(485f, 285f), new Vector2(44f, 44f), new Color(0.75f, 0.22f, 0.22f)).onClick, modalComp.ToggleModal);

            // Animated Wish Meteor Reveal Overlay
            var revealOverlay = CreateUiImage(panel.transform, "WishRevealOverlay", Vector2.zero, new Vector2(1040f, 640f), new Color(1f, 0.85f, 0.25f, 0.9f));
            revealOverlay.raycastTarget = false;
            var revealText = CreateText(revealOverlay.transform, "WishRevealText", Vector2.zero, new Vector2(900f, 180f), 36, TextAnchor.MiddleCenter);
            revealText.fontStyle = FontStyle.Bold;
            revealText.color = Color.white;
            revealText.raycastTarget = false;
            revealOverlay.gameObject.SetActive(false);

            // Load all WeaponData assets for live 3D weapon equip
            string[] wpnGuids = AssetDatabase.FindAssets("t:WeaponData", new[] { "Assets/_Project/ScriptableObjects/Weapons" });
            var weaponAssets = new WeaponData[wpnGuids.Length];
            for (int i = 0; i < wpnGuids.Length; i++)
                weaponAssets[i] = AssetDatabase.LoadAssetAtPath<WeaponData>(AssetDatabase.GUIDToAssetPath(wpnGuids[i]));

            var binder = party != null ? party.GetComponent<ProjectAether.Character.WeaponSocketBinder>() : null;
            SetRef(modalComp, "_inventory", inv);
            SetRef(modalComp, "_party", party);
            SetRef(modalComp, "_weaponBinder", binder);
            SetRef(modalComp, "_characterRoster", rosterAsset);
            SetRef(modalComp, "_activeBanner", banner);
            SetRef(modalComp, "_modalRoot", panel);
            SetRef(modalComp, "_currencyHeaderText", header);
            SetRef(modalComp, "_rosterStatusText", roster);
            SetRef(modalComp, "_wishLogText", log);
            SetRef(modalComp, "_partySlotsText", partyBar);
            SetRef(modalComp, "_wishRevealOverlay", revealOverlay);
            SetRef(modalComp, "_wishRevealBannerText", revealText);
            var wso = new SerializedObject(modalComp);
            var wprop = wso.FindProperty("_weaponCatalog");
            wprop.arraySize = weaponAssets.Length;
            for (int i = 0; i < weaponAssets.Length; i++) wprop.GetArrayElementAtIndex(i).objectReferenceValue = weaponAssets[i];
            wso.ApplyModifiedPropertiesWithoutUndo();

            panel.SetActive(false);

            BuildDailyAndSettingsUi(hudRoot, inv, party, party != null ? party.GetComponent<ElementalCombatResolver>() : null);
        }

        public static void BuildDailyAndSettingsUi(Transform hudRoot, PlayerInventoryManager inv, ProjectAether.Character.PartyManager party, ElementalCombatResolver resolver)
        {
            var dailyComp = hudRoot.gameObject.AddComponent<DailyAndSettingsModalUI>();

            var openBtn = CreateButton(hudRoot, "Btn_OpenDailySettings", "DAILY / MENU (Esc)", new Vector2(-360f, -45f), new Vector2(225f, 52f), new Color(0.20f, 0.34f, 0.28f, 0.92f));
            var ort = openBtn.GetComponent<RectTransform>();
            ort.anchorMin = ort.anchorMax = new Vector2(1f, 1f);
            ort.anchoredPosition = new Vector2(-360f, -45f);
            UnityEventTools.AddPersistentListener(openBtn.onClick, dailyComp.ToggleModal);

            var panel = CreateUiImage(hudRoot, "DailyAndSettingsModal", Vector2.zero, new Vector2(920f, 520f), new Color(0.08f, 0.11f, 0.14f, 0.96f)).gameObject;
            var dailyText = CreateText(panel.transform, "DailyText", new Vector2(-220f, 45f), new Vector2(430f, 320f), 17, TextAnchor.UpperLeft);
            var settingsText = CreateText(panel.transform, "CosmeticSettingsText", new Vector2(220f, 45f), new Vector2(430f, 320f), 17, TextAnchor.UpperLeft);

            UnityEventTools.AddPersistentListener(CreateButton(panel.transform, "Btn_ClaimDailies", "Claim Dailies", new Vector2(-330f, -185f), new Vector2(175f, 44f), new Color(0.86f, 0.62f, 0.18f)).onClick, dailyComp.OnClaimDailiesClicked);
            UnityEventTools.AddPersistentListener(CreateButton(panel.transform, "Btn_NextGlider", "Next Glider", new Vector2(-145f, -185f), new Vector2(155f, 44f), new Color(0.26f, 0.48f, 0.72f)).onClick, dailyComp.OnNextGliderClicked);
            UnityEventTools.AddPersistentListener(CreateButton(panel.transform, "Btn_BuyGlider", "Buy/Equip Glider", new Vector2(35f, -185f), new Vector2(180f, 44f), new Color(0.24f, 0.66f, 0.46f)).onClick, dailyComp.OnBuyOrEquipGliderClicked);
            UnityEventTools.AddPersistentListener(CreateButton(panel.transform, "Btn_Fps", "Cycle FPS", new Vector2(215f, -185f), new Vector2(145f, 44f), new Color(0.36f, 0.38f, 0.56f)).onClick, dailyComp.OnCycleFpsClicked);
            UnityEventTools.AddPersistentListener(CreateButton(panel.transform, "Btn_Vol", "Audio Vol", new Vector2(365f, -185f), new Vector2(135f, 44f), new Color(0.52f, 0.36f, 0.66f)).onClick, dailyComp.OnCycleAudioVolumeClicked);
            UnityEventTools.AddPersistentListener(CreateButton(panel.transform, "Btn_Quality", "Quality", new Vector2(215f, -235f), new Vector2(145f, 38f), new Color(0.32f, 0.46f, 0.52f)).onClick, dailyComp.OnCycleQualityClicked);
            UnityEventTools.AddPersistentListener(CreateButton(panel.transform, "Btn_CloseDaily", "X", new Vector2(425f, 225f), new Vector2(44f, 44f), new Color(0.75f, 0.22f, 0.22f)).onClick, dailyComp.ToggleModal);

            SetRef(dailyComp, "_inventory", inv);
            SetRef(dailyComp, "_party", party);
            SetRef(dailyComp, "_combatResolver", resolver);
            SetRef(dailyComp, "_modalRoot", panel);
            SetRef(dailyComp, "_dailyText", dailyText);
            SetRef(dailyComp, "_cosmeticAndSettingsText", settingsText);
            panel.SetActive(false);
        }

        public static void BuildBossAndTorchPuzzle(Transform player, PlayerInventoryManager inv, ElementalVfxSpawner vfx, FloatingDamageSpawner dmg, Material bossMat, Material torchMat, Material chestMat)
        {
            int enemyLayer = LayerMask.NameToLayer("Enemy");
            int playerLayer = LayerMask.NameToLayer("Player");

            // Stylized 3D Mechanical Boss with Pyro Shield (break with Hydro Lyra [2] -> Vaporize!)
            var enemyPrefabs = ProceduralEnemyBuilder.BuildAllEnemyPrefabs();
            var boss = new GameObject("Boss_PyroGuardian");
            boss.transform.position = new Vector3(16f, 0f, 16f);
            if (enemyLayer >= 0) boss.layer = enemyLayer;
            var bossCol = boss.AddComponent<CapsuleCollider>();
            bossCol.center = new Vector3(0f, 2.0f, 0f);
            bossCol.height = 4.0f;
            bossCol.radius = 1.25f;
            ProceduralEnemyBuilder.AttachVisual(boss, enemyPrefabs.BossPrefab);
            _ = bossMat;
            boss.AddComponent<HealthComponent>();
            boss.AddComponent<ElementalAuraComponent>();
            var bossAi = boss.AddComponent<ElementalShieldBossAI>();
            SetRef(bossAi, "_inventory", inv);
            if (playerLayer >= 0) { var so = new SerializedObject(bossAi); so.FindProperty("_playerLayerMask").intValue = 1 << playerLayer; so.ApplyModifiedPropertiesWithoutUndo(); }
            AttachOverheadHud(boss, 4.6f);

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
