#if UNITY_EDITOR
using ProjectAether.Elements;
using ProjectAether.Progression;
using ProjectAether.Quests;
using ProjectAether.UI;
using ProjectAether.World;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectAether.EditorTools
{
    /// <summary>
    /// Editor builder that attaches <see cref="QuestManager"/> to the player, builds the left-side
    /// Quest Tracker card and bottom Dialogue Panel wired to <see cref="DialogueAndQuestHudUI"/>,
    /// and spawns the 4 cel-shaded Windhaven Island NPCs with golden floating '!' quest markers.
    /// </summary>
    public static class WindhavenNpcAndQuestBuilder
    {
        private const string MAT_ROOT = "Assets/_Project/Materials";

        private readonly struct NpcSpec
        {
            public readonly string ObjectName;
            public readonly string NpcId;
            public readonly string DisplayName;
            public readonly Vector3 Position;
            public readonly float YawDegrees;
            public readonly Color RobeColor;
            public readonly Color TrimColor;
            public readonly Color HairColor;
            public readonly Color SkinColor;
            public readonly string[] DialogueLines;
            public readonly string ChoiceALabel;
            public readonly string ChoiceAReply;
            public readonly string ChoiceBLabel;
            public readonly string ChoiceBReply;

            public NpcSpec(
                string objectName,
                string npcId,
                string displayName,
                Vector3 position,
                float yawDegrees,
                Color robeColor,
                Color trimColor,
                Color hairColor,
                Color skinColor,
                string[] dialogueLines,
                string choiceALabel,
                string choiceAReply,
                string choiceBLabel,
                string choiceBReply)
            {
                ObjectName = objectName;
                NpcId = npcId;
                DisplayName = displayName;
                Position = position;
                YawDegrees = yawDegrees;
                RobeColor = robeColor;
                TrimColor = trimColor;
                HairColor = hairColor;
                SkinColor = skinColor;
                DialogueLines = dialogueLines;
                ChoiceALabel = choiceALabel;
                ChoiceAReply = choiceAReply;
                ChoiceBLabel = choiceBLabel;
                ChoiceBReply = choiceBReply;
            }
        }

        private static readonly NpcSpec[] NpcSpecs =
        {
            new(
                "NPC_ElderLyris",
                "npc_elder_lyris",
                "Elder Lyris",
                new Vector3(5f, 0.5f, -148f),
                -130f,
                new Color(0.20f, 0.54f, 0.52f, 1f),
                new Color(0.92f, 0.88f, 0.72f, 1f),
                new Color(0.84f, 0.86f, 0.90f, 1f),
                new Color(0.97f, 0.84f, 0.76f, 1f),
                new[]
                {
                    "Welcome to Windhaven Pier, Traveler. The winds grow restless ever since the Pyro Guardian awakened atop the North Watchtower.",
                    "Test your Elemental Synergy on the foes along the south road—trigger 2 Elemental Reactions, then seek Archivist Orin at the Statue of Aether."
                },
                "Any tips on elemental reactions?",
                "Apply one element first, then strike with another—Pyro meets Hydro for Vaporize, or Electro for Overload. Swap party members often to chain bursts!",
                "Where is Archivist Orin?",
                "Follow the sunlit stone road straight north to the Central Sanctuary. You cannot miss the glowing Statue of Aether—Orin waits beside it."
            ),
            new(
                "NPC_ArchivistOrin",
                "npc_archivist_orin",
                "Archivist Orin",
                new Vector3(6f, 0.9f, -6f),
                -140f,
                new Color(0.22f, 0.30f, 0.62f, 1f),
                new Color(0.92f, 0.74f, 0.28f, 1f),
                new Color(0.36f, 0.24f, 0.16f, 1f),
                new Color(0.96f, 0.82f, 0.72f, 1f),
                new[]
                {
                    "Ah, the Statue recognizes your resonance! Rest beside it anytime to restore your party's health and stamina.",
                    "Our records confirm the Pyro Guardian at the North Watchtower is fueling this storm. Head north past the approach camp and shatter its elemental shield!"
                },
                "How do I break the Pyro Guardian's shield?",
                "Counter Pyro with Hydro or Electro to rapidly drain its barrier. Once staggered, unleash your bursts before it rekindles its armor.",
                "What else hides in the Sanctuary?",
                "Two Pyro torches sit just southeast of the plaza—ignite them both to unlock a sealed chest. You can also ride the updraft behind the west cottage."
            ),
            new(
                "NPC_ScholarMira",
                "npc_scholar_mira",
                "Scholar Mira",
                new Vector3(-118f, 0.3f, 24f),
                -142f,
                new Color(0.46f, 0.24f, 0.60f, 1f),
                new Color(0.28f, 0.86f, 0.82f, 1f),
                new Color(0.16f, 0.18f, 0.32f, 1f),
                new Color(0.97f, 0.85f, 0.78f, 1f),
                new[]
                {
                    "Careful among these ruins—the Sunken Temple still hums with ancient Electro currents.",
                    "Step near the glowing Domain Gate on the north edge to begin the Trial of the Sunken Temple. Clear every wave and I will reward your research!"
                },
                "What awaits inside the Domain Trial?",
                "Waves of aura-charged guardians will test your reaction timing. Bring multiple elements and stay moving between pillars for cover.",
                "Have you studied the temple torches?",
                "Yes! Two dormant Electro torches stand along the west rim. Charge both with Electro energy to release the sealed chest between them."
            ),
            new(
                "NPC_CaptainVael",
                "npc_captain_vael",
                "Captain Vael",
                new Vector3(6f, 0.1f, 112f),
                -160f,
                new Color(0.62f, 0.18f, 0.20f, 1f),
                new Color(0.76f, 0.58f, 0.32f, 1f),
                new Color(0.32f, 0.15f, 0.12f, 1f),
                new Color(0.92f, 0.76f, 0.66f, 1f),
                new[]
                {
                    "Hold sharp, Traveler. Just beyond this ramp lies the Pyro Guardian's arena—and the climbable 120-meter Watchtower looming behind it.",
                    "My scouts also spotted unguarded supply caches across Windhaven. Open 2 Treasure Chests anywhere on the island to claim a captain's bounty."
                },
                "Where can I find chests quickly?",
                "Climb the pier wall to the south, light the Sanctuary Pyro torches, or ride the updrafts up the east Crystal Waterfall. Even the Watchtower summit holds a luxurious cache!",
                "Any advice for the boss ramp ahead?",
                "Check your party's health and burst gauges first. If you need a breather, open your map with [M] to fast-travel back to the Statue of Aether."
            )
        };

        /// <summary>
        /// Attaches/reuses <see cref="QuestManager"/> on <paramref name="player"/>, creates the left-side
        /// Quest Tracker card and bottom Dialogue Box wired to <see cref="DialogueAndQuestHudUI"/> on
        /// <paramref name="hudRoot"/>, and spawns 4 cel-shaded NPCs under <c>Windhaven_NPCs</c>.
        /// </summary>
        public static void BuildNpcsAndQuestSystem(
            Transform worldRoot,
            Transform hudRoot,
            GameObject player,
            PlayerInventoryManager inv)
        {
            if (player == null)
            {
                Debug.LogWarning("[WindhavenNpcQuest] player is null; skipping NPC and Quest setup.");
                return;
            }

            if (hudRoot == null)
            {
                Debug.LogWarning("[WindhavenNpcQuest] hudRoot is null; skipping Dialogue/Quest HUD setup.");
                return;
            }

            QuestManager questManager = SetupQuestManager(player, inv);
            DialogueAndQuestHudUI dialogueHud = BuildQuestTrackerAndDialogueHud(hudRoot, questManager);

            if (worldRoot == null)
            {
                Debug.LogWarning("[WindhavenNpcQuest] worldRoot is null; skipping NPC spawns.");
                return;
            }

            SpawnNpcs(worldRoot, player.transform, dialogueHud);
            Debug.Log("[WindhavenNpcQuest] Built QuestManager, QuestTrackerCard, DialoguePanel, and 4 Windhaven NPCs.");
        }

        private static QuestManager SetupQuestManager(GameObject player, PlayerInventoryManager inv)
        {
            var questManager = player.GetComponent<QuestManager>();
            if (questManager == null)
            {
                questManager = player.AddComponent<QuestManager>();
            }

            var so = new SerializedObject(questManager);
            SetObjectRef(so, "_inventory", inv);
            SetObjectRef(so, "_combatResolver", player.GetComponent<ElementalCombatResolver>());
            SetObjectRef(so, "_floatingText", player.GetComponent<FloatingDamageSpawner>());
            so.ApplyModifiedPropertiesWithoutUndo();

            return questManager;
        }

        private static DialogueAndQuestHudUI BuildQuestTrackerAndDialogueHud(Transform hudRoot, QuestManager questManager)
        {
            RemoveExistingChild(hudRoot, "QuestTrackerCard");
            RemoveExistingChild(hudRoot, "DialoguePanel");

            var dialogueHud = hudRoot.GetComponent<DialogueAndQuestHudUI>();
            if (dialogueHud == null)
            {
                dialogueHud = hudRoot.gameObject.AddComponent<DialogueAndQuestHudUI>();
            }

            // Left-side Quest Tracker card anchored (0,1) neatly below the 180x180 minimap (bottom at y=-300)
            var trackerImg = CreateUiImage(
                hudRoot,
                "QuestTrackerCard",
                new Vector2(20f, -316f),
                new Vector2(336f, 188f),
                new Color(0.06f, 0.09f, 0.14f, 0.84f));
            var trackerRt = trackerImg.rectTransform;
            trackerRt.anchorMin = trackerRt.anchorMax = new Vector2(0f, 1f);
            trackerRt.pivot = new Vector2(0f, 1f);
            trackerRt.anchoredPosition = new Vector2(20f, -316f);
            trackerImg.raycastTarget = false;

            CreateFrameBorder(trackerImg.transform, 336f, 188f, 1.5f, new Color(0.45f, 0.68f, 0.90f, 0.58f));

            var accentBar = CreateUiImage(
                trackerImg.transform,
                "AccentStripe",
                new Vector2(2f, 0f),
                new Vector2(4f, 188f),
                new Color(0.98f, 0.82f, 0.30f, 0.95f));
            accentBar.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            accentBar.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            accentBar.rectTransform.pivot = new Vector2(0f, 0.5f);
            accentBar.rectTransform.anchoredPosition = Vector2.zero;
            accentBar.raycastTarget = false;

            var trackerHeader = CreateText(
                trackerImg.transform,
                "QuestTrackerHeader",
                new Vector2(14f, -10f),
                new Vector2(306f, 20f),
                12,
                TextAnchor.MiddleLeft);
            SetTopLeftPivot(trackerHeader.rectTransform);
            trackerHeader.text = "QUEST TRACKER";
            trackerHeader.fontStyle = FontStyle.Bold;
            trackerHeader.color = new Color(0.98f, 0.84f, 0.36f, 1f);
            trackerHeader.raycastTarget = false;

            var trackerText = CreateText(
                trackerImg.transform,
                "QuestTrackerText",
                new Vector2(14f, -34f),
                new Vector2(308f, 144f),
                12,
                TextAnchor.UpperLeft);
            SetTopLeftPivot(trackerText.rectTransform);
            trackerText.text = "[MAIN] Echoes of Windhaven\n  - Speak with Elder Lyris at the Pier (0/1)";
            trackerText.color = new Color(0.92f, 0.95f, 1f, 0.96f);
            trackerText.horizontalOverflow = HorizontalWrapMode.Wrap;
            trackerText.verticalOverflow = VerticalWrapMode.Overflow;
            trackerText.lineSpacing = 1.15f;
            trackerText.raycastTarget = false;

            // Bottom Dialogue Box (980x220), anchored (0.5, 0), inactive at start
            var panelImg = CreateUiImage(
                hudRoot,
                "DialoguePanel",
                new Vector2(0f, 22f),
                new Vector2(980f, 220f),
                new Color(0.05f, 0.08f, 0.13f, 0.94f));
            var panelGo = panelImg.gameObject;
            var panelRt = panelImg.rectTransform;
            panelRt.anchorMin = panelRt.anchorMax = new Vector2(0.5f, 0f);
            panelRt.pivot = new Vector2(0.5f, 0f);
            panelRt.anchoredPosition = new Vector2(0f, 22f);
            panelImg.raycastTarget = true;

            CreateFrameBorder(panelGo.transform, 980f, 220f, 2f, new Color(0.86f, 0.72f, 0.36f, 0.82f));

            // Speaker name plate
            var speakerBadge = CreateUiImage(
                panelGo.transform,
                "SpeakerBadge",
                new Vector2(24f, -16f),
                new Vector2(260f, 34f),
                new Color(0.14f, 0.19f, 0.28f, 0.96f));
            SetTopLeftPivot(speakerBadge.rectTransform);
            speakerBadge.raycastTarget = false;

            var speakerText = CreateText(
                speakerBadge.transform,
                "SpeakerName",
                Vector2.zero,
                new Vector2(244f, 34f),
                18,
                TextAnchor.MiddleLeft);
            speakerText.text = "Speaker";
            speakerText.fontStyle = FontStyle.Bold;
            speakerText.color = new Color(0.99f, 0.85f, 0.38f, 1f);
            speakerText.raycastTarget = false;

            // Dialogue body text
            var bodyText = CreateText(
                panelGo.transform,
                "DialogueBody",
                new Vector2(28f, -58f),
                new Vector2(924f, 94f),
                16,
                TextAnchor.UpperLeft);
            SetTopLeftPivot(bodyText.rectTransform);
            bodyText.text = string.Empty;
            bodyText.color = new Color(0.95f, 0.96f, 0.99f, 1f);
            bodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            bodyText.verticalOverflow = VerticalWrapMode.Overflow;
            bodyText.lineSpacing = 1.18f;
            bodyText.raycastTarget = false;

            // Divider above choice buttons
            var divider = CreateUiImage(
                panelGo.transform,
                "ChoiceDivider",
                new Vector2(0f, -48f),
                new Vector2(924f, 1f),
                new Color(0.86f, 0.72f, 0.36f, 0.35f));
            divider.raycastTarget = false;

            // Choice A, Choice B, and Close buttons
            var choiceABtn = CreateButton(
                panelGo.transform,
                "ChoiceAButton",
                "Choice A",
                new Vector2(-286f, -76f),
                new Vector2(360f, 40f),
                new Color(0.18f, 0.34f, 0.56f, 0.96f),
                out Text choiceAText);
            choiceAText.name = "ChoiceAText";
            choiceAText.fontSize = 14;
            UnityEventTools.AddPersistentListener(choiceABtn.onClick, dialogueHud.OnChoiceAClicked);

            var choiceBBtn = CreateButton(
                panelGo.transform,
                "ChoiceBButton",
                "Choice B",
                new Vector2(96f, -76f),
                new Vector2(360f, 40f),
                new Color(0.24f, 0.44f, 0.42f, 0.96f),
                out Text choiceBText);
            choiceBText.name = "ChoiceBText";
            choiceBText.fontSize = 14;
            UnityEventTools.AddPersistentListener(choiceBBtn.onClick, dialogueHud.OnChoiceBClicked);

            var closeBtn = CreateButton(
                panelGo.transform,
                "CloseButton",
                "Close",
                new Vector2(388f, -76f),
                new Vector2(148f, 40f),
                new Color(0.56f, 0.22f, 0.22f, 0.96f),
                out _);
            UnityEventTools.AddPersistentListener(closeBtn.onClick, dialogueHud.OnCloseDialogueClicked);

            // Wire all SerializedObject properties to match DialogueAndQuestHudUI EXACTLY
            var so = new SerializedObject(dialogueHud);
            SetObjectRef(so, "_questManager", questManager);
            SetObjectRef(so, "_questTrackerText", trackerText);
            SetObjectRef(so, "_dialoguePanel", panelGo);
            SetObjectRef(so, "_speakerNameText", speakerText);
            SetObjectRef(so, "_dialogueBodyText", bodyText);
            SetObjectRef(so, "_choiceAButton", choiceABtn);
            SetObjectRef(so, "_choiceAText", choiceAText);
            SetObjectRef(so, "_choiceBButton", choiceBBtn);
            SetObjectRef(so, "_choiceBText", choiceBText);
            SetObjectRef(so, "_closeButton", closeBtn);
            so.ApplyModifiedPropertiesWithoutUndo();

            panelGo.SetActive(false);
            return dialogueHud;
        }

        private static void SpawnNpcs(Transform worldRoot, Transform playerTransform, DialogueAndQuestHudUI dialogueHud)
        {
            EnsureFolder("Assets/_Project", "Materials");
            RemoveExistingChild(worldRoot, "Windhaven_NPCs");

            Shader shader = Shader.Find("ProjectAether/URP/AnimeCelLit")
                ?? Shader.Find("Universal Render Pipeline/Lit")
                ?? Shader.Find("Standard");

            var eyeMat = GetOrCreateMaterial("Mat_Npc_Eyes", shader, new Color(0.10f, 0.12f, 0.18f, 1f), new Color(0.06f, 0.06f, 0.10f, 1f), 0.35f);
            var bootMat = GetOrCreateMaterial("Mat_Npc_Boots", shader, new Color(0.24f, 0.18f, 0.15f, 1f), new Color(0.14f, 0.10f, 0.09f, 1f), 0.25f);

            var npcsRoot = new GameObject("Windhaven_NPCs").transform;
            npcsRoot.SetParent(worldRoot, false);

            for (int i = 0; i < NpcSpecs.Length; i++)
            {
                NpcSpec spec = NpcSpecs[i];
                var npcGo = new GameObject(spec.ObjectName);
                npcGo.layer = 0; // Default layer so player attacks never target friendly NPCs
                npcGo.transform.SetParent(npcsRoot, false);
                npcGo.transform.position = spec.Position;
                npcGo.transform.rotation = Quaternion.Euler(0f, spec.YawDegrees, 0f);

                var col = npcGo.AddComponent<CapsuleCollider>();
                col.center = new Vector3(0f, 0.9f, 0f);
                col.radius = 0.38f;
                col.height = 1.8f;

                var robeMat = GetOrCreateMaterial($"Mat_Npc_{spec.NpcId}_Robe", shader, spec.RobeColor, spec.RobeColor * 0.62f, 0.45f);
                var trimMat = GetOrCreateMaterial($"Mat_Npc_{spec.NpcId}_Trim", shader, spec.TrimColor, spec.TrimColor * 0.65f, 0.55f);
                var hairMat = GetOrCreateMaterial($"Mat_Npc_{spec.NpcId}_Hair", shader, spec.HairColor, spec.HairColor * 0.65f, 0.50f);
                var skinMat = GetOrCreateMaterial($"Mat_Npc_{spec.NpcId}_Skin", shader, spec.SkinColor, new Color(0.84f, 0.68f, 0.64f, 1f), 0.30f);

                BuildStylizedNpcBody(npcGo.transform, robeMat, trimMat, hairMat, skinMat, bootMat, eyeMat);
                AttachQuestMarker(npcGo.transform, spec.DisplayName);

                var interactable = npcGo.AddComponent<NpcDialogueInteractable>();
                var so = new SerializedObject(interactable);
                so.FindProperty("_npcId").stringValue = spec.NpcId;
                so.FindProperty("_displayName").stringValue = spec.DisplayName;

                var linesProp = so.FindProperty("_dialogueLines");
                linesProp.arraySize = spec.DialogueLines.Length;
                for (int j = 0; j < spec.DialogueLines.Length; j++)
                {
                    linesProp.GetArrayElementAtIndex(j).stringValue = spec.DialogueLines[j];
                }

                so.FindProperty("_choiceALabel").stringValue = spec.ChoiceALabel;
                so.FindProperty("_choiceAReply").stringValue = spec.ChoiceAReply;
                so.FindProperty("_choiceBLabel").stringValue = spec.ChoiceBLabel;
                so.FindProperty("_choiceBReply").stringValue = spec.ChoiceBReply;
                SetObjectRef(so, "_playerTransform", playerTransform);
                SetObjectRef(so, "_dialogueHud", dialogueHud);
                so.FindProperty("_interactRadius").floatValue = 4.2f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void BuildStylizedNpcBody(
            Transform parent,
            Material robeMat,
            Material trimMat,
            Material hairMat,
            Material skinMat,
            Material bootMat,
            Material eyeMat)
        {
            // Boots / legs
            CreatePart(parent, "Boot_L", PrimitiveType.Capsule, new Vector3(-0.14f, 0.22f, 0f), Vector3.zero, new Vector3(0.18f, 0.22f, 0.22f), bootMat);
            CreatePart(parent, "Boot_R", PrimitiveType.Capsule, new Vector3(0.14f, 0.22f, 0f), Vector3.zero, new Vector3(0.18f, 0.22f, 0.22f), bootMat);

            // Stylized skirt / lower tunic + torso
            CreatePart(parent, "Tunic_Lower", PrimitiveType.Cylinder, new Vector3(0f, 0.58f, 0f), Vector3.zero, new Vector3(0.56f, 0.34f, 0.44f), robeMat);
            CreatePart(parent, "Torso", PrimitiveType.Capsule, new Vector3(0f, 1.05f, 0f), Vector3.zero, new Vector3(0.48f, 0.40f, 0.34f), robeMat);

            // Shoulder mantle / sash trim
            CreatePart(parent, "Mantle", PrimitiveType.Cube, new Vector3(0f, 1.28f, 0f), Vector3.zero, new Vector3(0.62f, 0.14f, 0.38f), trimMat);
            CreatePart(parent, "Sash", PrimitiveType.Cube, new Vector3(0f, 0.86f, 0.02f), Vector3.zero, new Vector3(0.52f, 0.09f, 0.38f), trimMat);

            // Arms
            CreatePart(parent, "Arm_L", PrimitiveType.Capsule, new Vector3(-0.34f, 1.02f, 0f), new Vector3(0f, 0f, 14f), new Vector3(0.14f, 0.28f, 0.14f), robeMat);
            CreatePart(parent, "Arm_R", PrimitiveType.Capsule, new Vector3(0.34f, 1.02f, 0f), new Vector3(0f, 0f, -14f), new Vector3(0.14f, 0.28f, 0.14f), robeMat);

            // Anime head + hair + eyes
            CreatePart(parent, "Head", PrimitiveType.Sphere, new Vector3(0f, 1.58f, 0f), Vector3.zero, new Vector3(0.42f, 0.44f, 0.40f), skinMat);
            CreatePart(parent, "Hair_Crown", PrimitiveType.Sphere, new Vector3(0f, 1.66f, -0.05f), Vector3.zero, new Vector3(0.46f, 0.38f, 0.44f), hairMat);
            CreatePart(parent, "Hair_Back", PrimitiveType.Cube, new Vector3(0f, 1.48f, -0.17f), new Vector3(12f, 0f, 0f), new Vector3(0.38f, 0.32f, 0.16f), hairMat);
            CreatePart(parent, "Eye_L", PrimitiveType.Sphere, new Vector3(-0.09f, 1.57f, 0.18f), Vector3.zero, new Vector3(0.06f, 0.09f, 0.04f), eyeMat);
            CreatePart(parent, "Eye_R", PrimitiveType.Sphere, new Vector3(0.09f, 1.57f, 0.18f), Vector3.zero, new Vector3(0.06f, 0.09f, 0.04f), eyeMat);
        }

        private static void AttachQuestMarker(Transform npcParent, string displayName)
        {
            var markerGo = new GameObject("QuestMarker", typeof(Canvas), typeof(BillboardToCamera));
            markerGo.transform.SetParent(npcParent, false);
            markerGo.transform.localPosition = new Vector3(0f, 2.45f, 0f);
            markerGo.transform.localScale = Vector3.one * 0.012f;

            var canvas = markerGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var crt = markerGo.GetComponent<RectTransform>();
            crt.sizeDelta = new Vector2(180f, 92f);

            var badgeImg = CreateUiImage(markerGo.transform, "ExclamationBadge", new Vector2(0f, 18f), new Vector2(44f, 44f), new Color(0.08f, 0.09f, 0.14f, 0.80f));
            badgeImg.rectTransform.localEulerAngles = new Vector3(0f, 0f, 45f);
            badgeImg.raycastTarget = false;

            var exclaimText = CreateText(markerGo.transform, "ExclamationText", new Vector2(0f, 18f), new Vector2(64f, 64f), 44, TextAnchor.MiddleCenter);
            exclaimText.text = "!";
            exclaimText.fontStyle = FontStyle.Bold;
            exclaimText.color = new Color(1.00f, 0.86f, 0.22f, 1f);
            exclaimText.raycastTarget = false;
            var exOutline = exclaimText.gameObject.AddComponent<Outline>();
            exOutline.effectColor = new Color(0.18f, 0.10f, 0.02f, 0.95f);
            exOutline.effectDistance = new Vector2(2f, -2f);

            var nameText = CreateText(markerGo.transform, "NameplateText", new Vector2(0f, -26f), new Vector2(176f, 28f), 17, TextAnchor.MiddleCenter);
            nameText.text = $"{displayName} [F]";
            nameText.fontStyle = FontStyle.Bold;
            nameText.color = new Color(0.98f, 0.96f, 0.88f, 0.98f);
            nameText.raycastTarget = false;
            var nameOutline = nameText.gameObject.AddComponent<Outline>();
            nameOutline.effectColor = new Color(0f, 0f, 0f, 0.90f);
            nameOutline.effectDistance = new Vector2(1.5f, -1.5f);
        }

        private static GameObject CreatePart(
            Transform parent,
            string name,
            PrimitiveType primitiveType,
            Vector3 localPos,
            Vector3 localEuler,
            Vector3 localScale,
            Material material)
        {
            var go = GameObject.CreatePrimitive(primitiveType);
            go.name = name;
            go.layer = 0;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            go.transform.localScale = localScale;
            go.GetComponent<Renderer>().sharedMaterial = material;

            var col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            return go;
        }

        private static Material GetOrCreateMaterial(string matName, Shader shader, Color baseColor, Color shadowColor, float rimStrength)
        {
            string path = $"{MAT_ROOT}/{matName}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;

            baseColor.a = 1f;
            shadowColor.a = 1f;

            mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
            else if (mat.HasProperty("_Color")) mat.SetColor("_Color", baseColor);

            if (mat.HasProperty("_ShadowColor")) mat.SetColor("_ShadowColor", shadowColor);
            if (mat.HasProperty("_RimStrength")) mat.SetFloat("_RimStrength", rimStrength);

            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static void CreateFrameBorder(Transform parent, float width, float height, float thickness, Color color)
        {
            float halfW = width * 0.5f;
            float halfH = height * 0.5f;
            CreateUiImage(parent, "BorderTop", new Vector2(0f, halfH - thickness * 0.5f), new Vector2(width, thickness), color).raycastTarget = false;
            CreateUiImage(parent, "BorderBottom", new Vector2(0f, -halfH + thickness * 0.5f), new Vector2(width, thickness), color).raycastTarget = false;
            CreateUiImage(parent, "BorderLeft", new Vector2(-halfW + thickness * 0.5f, 0f), new Vector2(thickness, height), color).raycastTarget = false;
            CreateUiImage(parent, "BorderRight", new Vector2(halfW - thickness * 0.5f, 0f), new Vector2(thickness, height), color).raycastTarget = false;
        }

        private static void SetTopLeftPivot(RectTransform rt)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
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
            var text = go.GetComponent<Text>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font != null) text.font = font;
            text.fontSize = fontSize;
            text.alignment = align;
            text.color = Color.white;
            return text;
        }

        private static Button CreateButton(
            Transform parent,
            string name,
            string label,
            Vector2 pos,
            Vector2 size,
            Color color,
            out Text labelText)
        {
            var img = CreateUiImage(parent, name, pos, size, color);
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            labelText = CreateText(img.transform, "Label", Vector2.zero, new Vector2(size.x - 16f, size.y - 4f), 15, TextAnchor.MiddleCenter);
            labelText.text = label;
            labelText.fontStyle = FontStyle.Bold;
            labelText.horizontalOverflow = HorizontalWrapMode.Wrap;
            labelText.raycastTarget = false;
            return btn;
        }

        private static void SetObjectRef(SerializedObject so, string fieldName, Object value)
        {
            var prop = so.FindProperty(fieldName);
            if (prop != null)
            {
                prop.objectReferenceValue = value;
            }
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
