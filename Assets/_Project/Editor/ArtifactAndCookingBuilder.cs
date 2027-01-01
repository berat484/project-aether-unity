#if UNITY_EDITOR
using ProjectAether.Character;
using ProjectAether.Progression;
using ProjectAether.UI;
using ProjectAether.World;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectAether.EditorTools
{
    /// <summary>
    /// Editor builder that spawns the cel-shaded Windhaven campfire cooking stations
    /// and constructs the top-right STATS / COOK button plus the 900x540 Artifact &amp; Cooking modal.
    /// </summary>
    public static class ArtifactAndCookingBuilder
    {
        private const string MAT_ROOT = "Assets/_Project/Materials";

        private static readonly (string Name, Vector3 Position)[] CampfirePlacements =
        {
            ("Campfire_CoastalPier", new Vector3(-6f, 0.25f, -148f)),
            ("Campfire_CentralSanctuary", new Vector3(-12f, 0.85f, -12f))
        };

        /// <summary>
        /// Builds the Artifact &amp; Cooking modal under <paramref name="hudRoot"/> and (when
        /// <paramref name="worldRoot"/> is non-null) spawns 2 glowing cel-shaded Campfire stations.
        /// </summary>
        public static ArtifactAndCookingModalUI BuildCampfiresAndModal(
            Transform worldRoot,
            Transform hudRoot,
            Transform player,
            PlayerInventoryManager inv,
            PartyManager party)
        {
            if (hudRoot == null)
            {
                Debug.LogWarning("[ArtifactAndCookingBuilder] hudRoot is null; skipping modal and campfire build.");
                return null;
            }

            RemoveExistingChild(hudRoot, "Btn_OpenStatsCook");
            RemoveExistingChild(hudRoot, "FoodBuffStatusText");
            RemoveExistingChild(hudRoot, "ArtifactCookingModal");

            var modalComp = hudRoot.gameObject.GetComponent<ArtifactAndCookingModalUI>();
            if (modalComp == null)
            {
                modalComp = hudRoot.gameObject.AddComponent<ArtifactAndCookingModalUI>();
            }

            Font uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Top-right button clear of WISH / PARTY (-125) and DAILY / MENU (-360).
            var openBtn = CreateButton(
                hudRoot,
                "Btn_OpenStatsCook",
                "STATS / COOK (B)",
                new Vector2(-605f, -45f),
                new Vector2(225f, 52f),
                new Color(0.42f, 0.28f, 0.16f, 0.94f),
                uiFont,
                17);
            var openRt = openBtn.GetComponent<RectTransform>();
            openRt.anchorMin = openRt.anchorMax = new Vector2(1f, 1f);
            openRt.anchoredPosition = new Vector2(-605f, -45f);
            UnityEventTools.AddPersistentListener(openBtn.onClick, modalComp.ToggleModal);

            // Live buff timer readout tucked cleanly beneath the STATS / COOK button.
            var buffStatus = CreateText(
                hudRoot,
                "FoodBuffStatusText",
                new Vector2(-605f, -86f),
                new Vector2(320f, 26f),
                14,
                TextAnchor.MiddleCenter,
                uiFont);
            var buffRt = buffStatus.GetComponent<RectTransform>();
            buffRt.anchorMin = buffRt.anchorMax = new Vector2(1f, 1f);
            buffRt.anchoredPosition = new Vector2(-605f, -86f);
            buffStatus.color = new Color(1.0f, 0.86f, 0.45f, 1f);
            buffStatus.text = "Food Buff: None";
            buffStatus.raycastTarget = false;

            // Centered 900x540 modal (inactive at start).
            var panel = CreateUiImage(
                hudRoot,
                "ArtifactCookingModal",
                Vector2.zero,
                new Vector2(900f, 540f),
                new Color(0.08f, 0.10f, 0.14f, 0.96f)).gameObject;

            var statsHeader = CreateText(
                panel.transform,
                "StatsHeaderText",
                new Vector2(-18f, 212f),
                new Vector2(760f, 68f),
                16,
                TextAnchor.MiddleCenter,
                uiFont);
            statsHeader.color = new Color(1.0f, 0.92f, 0.72f, 1f);
            statsHeader.lineSpacing = 1.2f;

            UnityEventTools.AddPersistentListener(
                CreateButton(
                    panel.transform,
                    "Btn_TabArtifacts",
                    "1. ARTIFACTS",
                    new Vector2(-140f, 144f),
                    new Vector2(230f, 40f),
                    new Color(0.30f, 0.44f, 0.72f, 0.96f),
                    uiFont,
                    16).onClick,
                modalComp.OnSelectTabArtifacts);

            UnityEventTools.AddPersistentListener(
                CreateButton(
                    panel.transform,
                    "Btn_TabCooking",
                    "2. COOKING",
                    new Vector2(140f, 144f),
                    new Vector2(230f, 40f),
                    new Color(0.72f, 0.42f, 0.20f, 0.96f),
                    uiFont,
                    16).onClick,
                modalComp.OnSelectTabCooking);

            var listBody = CreateText(
                panel.transform,
                "ListBodyText",
                new Vector2(0f, -18f),
                new Vector2(820f, 260f),
                16,
                TextAnchor.UpperLeft,
                uiFont);
            listBody.horizontalOverflow = HorizontalWrapMode.Wrap;
            listBody.verticalOverflow = VerticalWrapMode.Truncate;
            listBody.lineSpacing = 1.18f;

            UnityEventTools.AddPersistentListener(
                CreateButton(
                    panel.transform,
                    "Btn_NextItem",
                    "Next Item",
                    new Vector2(-265f, -214f),
                    new Vector2(190f, 46f),
                    new Color(0.30f, 0.40f, 0.58f, 0.96f),
                    uiFont,
                    17).onClick,
                modalComp.OnNextItemClicked);

            UnityEventTools.AddPersistentListener(
                CreateButton(
                    panel.transform,
                    "Btn_EquipOrCook",
                    "Equip / Cook",
                    new Vector2(0f, -214f),
                    new Vector2(210f, 46f),
                    new Color(0.24f, 0.62f, 0.44f, 0.96f),
                    uiFont,
                    17).onClick,
                modalComp.OnEquipOrCookClicked);

            UnityEventTools.AddPersistentListener(
                CreateButton(
                    panel.transform,
                    "Btn_UpgradeOrEat",
                    "Upgrade / Eat",
                    new Vector2(265f, -214f),
                    new Vector2(210f, 46f),
                    new Color(0.84f, 0.52f, 0.18f, 0.96f),
                    uiFont,
                    17).onClick,
                modalComp.OnUpgradeOrEatClicked);

            UnityEventTools.AddPersistentListener(
                CreateButton(
                    panel.transform,
                    "Btn_CloseStatsCook",
                    "X",
                    new Vector2(416f, 236f),
                    new Vector2(44f, 44f),
                    new Color(0.75f, 0.22f, 0.22f, 0.96f),
                    uiFont,
                    18).onClick,
                modalComp.ToggleModal);

            var so = new SerializedObject(modalComp);
            SetObjectRef(so, "_inventory", inv);
            SetObjectRef(so, "_party", party);
            SetObjectRef(so, "_modalRoot", panel);
            SetObjectRef(so, "_statsHeaderText", statsHeader);
            SetObjectRef(so, "_listBodyText", listBody);
            SetObjectRef(so, "_buffStatusText", buffStatus);
            so.ApplyModifiedPropertiesWithoutUndo();

            panel.SetActive(false);

            if (worldRoot != null)
            {
                BuildCampfires(worldRoot, player, modalComp);
            }

            return modalComp;
        }

        private static void BuildCampfires(Transform worldRoot, Transform player, ArtifactAndCookingModalUI modalComp)
        {
            RemoveExistingChild(worldRoot, "Windhaven_Campfires");

            var campfiresRoot = new GameObject("Windhaven_Campfires").transform;
            campfiresRoot.SetParent(worldRoot, false);

            EnsureMaterialFolder();
            Material stoneMat = GetOrCreateCelMaterial("Mat_Campfire_Stone", new Color(0.46f, 0.48f, 0.50f, 1f), 0.3f, 0.004f);
            Material woodMat = GetOrCreateCelMaterial("Mat_Campfire_Wood", new Color(0.38f, 0.22f, 0.12f, 1f), 0.25f, 0.003f);
            Material ironMat = GetOrCreateCelMaterial("Mat_Campfire_Iron", new Color(0.20f, 0.22f, 0.26f, 1f), 0.45f, 0.003f);
            Material flameOuterMat = GetOrCreateCelMaterial("Mat_Campfire_FlameOuter", new Color(1.0f, 0.44f, 0.10f, 1f), 1.35f, 0f);
            Material flameCoreMat = GetOrCreateCelMaterial("Mat_Campfire_FlameCore", new Color(1.0f, 0.88f, 0.32f, 1f), 1.50f, 0f);

            for (int i = 0; i < CampfirePlacements.Length; i++)
            {
                var placement = CampfirePlacements[i];
                CreateCampfireStation(
                    campfiresRoot,
                    placement.Name,
                    placement.Position,
                    player,
                    modalComp,
                    stoneMat,
                    woodMat,
                    ironMat,
                    flameOuterMat,
                    flameCoreMat);
            }
        }

        private static void CreateCampfireStation(
            Transform parent,
            string name,
            Vector3 position,
            Transform player,
            ArtifactAndCookingModalUI modalComp,
            Material stoneMat,
            Material woodMat,
            Material ironMat,
            Material flameOuterMat,
            Material flameCoreMat)
        {
            var rootGo = new GameObject(name);
            rootGo.transform.SetParent(parent, false);
            rootGo.transform.position = position;

            // Stone ring (8 cel-shaded stones around the hearth).
            const int stoneCount = 8;
            for (int s = 0; s < stoneCount; s++)
            {
                float angle = (s / (float)stoneCount) * Mathf.PI * 2f;
                Vector3 localPos = new Vector3(Mathf.Cos(angle) * 0.85f, 0.12f, Mathf.Sin(angle) * 0.85f);
                var stone = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                stone.name = $"Stone_{s + 1}";
                stone.transform.SetParent(rootGo.transform, false);
                stone.transform.localPosition = localPos;
                stone.transform.localRotation = Quaternion.Euler(0f, s * 41f, 0f);
                stone.transform.localScale = new Vector3(0.46f, 0.28f, 0.38f);
                stone.GetComponent<Renderer>().sharedMaterial = stoneMat;
            }

            // Crossed wood logs (3 angled cylinders, colliders removed for smooth walking).
            for (int l = 0; l < 3; l++)
            {
                var log = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                log.name = $"Log_{l + 1}";
                log.transform.SetParent(rootGo.transform, false);
                log.transform.localPosition = new Vector3(0f, 0.16f, 0f);
                log.transform.localRotation = Quaternion.Euler(76f, l * 60f, 0f);
                log.transform.localScale = new Vector3(0.16f, 0.62f, 0.16f);
                log.GetComponent<Renderer>().sharedMaterial = woodMat;
                RemoveCollider(log);
            }

            // Glowing stylized flame body (outer sphere + inner bright core + spire tip).
            var flameOuter = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            flameOuter.name = "FlameOuter";
            flameOuter.transform.SetParent(rootGo.transform, false);
            flameOuter.transform.localPosition = new Vector3(0f, 0.46f, 0f);
            flameOuter.transform.localScale = new Vector3(0.60f, 0.86f, 0.60f);
            flameOuter.GetComponent<Renderer>().sharedMaterial = flameOuterMat;
            RemoveCollider(flameOuter);

            var flameTip = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            flameTip.name = "FlameTip";
            flameTip.transform.SetParent(rootGo.transform, false);
            flameTip.transform.localPosition = new Vector3(0f, 0.78f, 0f);
            flameTip.transform.localScale = new Vector3(0.28f, 0.42f, 0.28f);
            flameTip.GetComponent<Renderer>().sharedMaterial = flameOuterMat;
            RemoveCollider(flameTip);

            var flameCore = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            flameCore.name = "FlameCore";
            flameCore.transform.SetParent(rootGo.transform, false);
            flameCore.transform.localPosition = new Vector3(0f, 0.40f, 0f);
            flameCore.transform.localScale = new Vector3(0.34f, 0.56f, 0.34f);
            flameCore.GetComponent<Renderer>().sharedMaterial = flameCoreMat;
            RemoveCollider(flameCore);

            // Iron cooking pot perched cleanly beside the flame tip to signal cooking interaction.
            var pot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            pot.name = "CookingPot";
            pot.transform.SetParent(rootGo.transform, false);
            pot.transform.localPosition = new Vector3(0f, 1.08f, 0f);
            pot.transform.localScale = new Vector3(0.58f, 0.36f, 0.58f);
            pot.GetComponent<Renderer>().sharedMaterial = ironMat;
            RemoveCollider(pot);

            // Warm point light (no shadows for mobile budget).
            var lightGo = new GameObject("CampfireLight", typeof(Light));
            lightGo.transform.SetParent(rootGo.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 1.15f, 0f);
            var pointLight = lightGo.GetComponent<Light>();
            pointLight.type = LightType.Point;
            pointLight.color = new Color(1.0f, 0.62f, 0.24f, 1f);
            pointLight.range = 8.0f;
            pointLight.intensity = 2.6f;
            pointLight.shadows = LightShadows.None;

            var station = rootGo.AddComponent<CampfireCookingStation>();
            var so = new SerializedObject(station);
            SetObjectRef(so, "_playerTransform", player);
            SetObjectRef(so, "_modal", modalComp);
            var radiusProp = so.FindProperty("_interactRadius");
            if (radiusProp != null) radiusProp.floatValue = 3.8f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureMaterialFolder()
        {
            if (!AssetDatabase.IsValidFolder("Assets/_Project"))
            {
                AssetDatabase.CreateFolder("Assets", "_Project");
            }
            if (!AssetDatabase.IsValidFolder(MAT_ROOT))
            {
                AssetDatabase.CreateFolder("Assets/_Project", "Materials");
            }
        }

        private static Material GetOrCreateCelMaterial(string name, Color color, float rimStrength, float outlineWidth)
        {
            string path = $"{MAT_ROOT}/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            Shader shader = Shader.Find("ProjectAether/URP/AnimeCelLit")
                ?? Shader.Find("Universal Render Pipeline/Lit")
                ?? Shader.Find("Standard");
            var mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            else if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);

            if (mat.HasProperty("_ShadowColor")) mat.SetColor("_ShadowColor", color * 0.68f);
            if (mat.HasProperty("_RimStrength")) mat.SetFloat("_RimStrength", rimStrength);
            if (mat.HasProperty("_OutlineWidth")) mat.SetFloat("_OutlineWidth", outlineWidth);

            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static void RemoveCollider(GameObject go)
        {
            var col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
        }

        private static void RemoveExistingChild(Transform parent, string name)
        {
            if (parent == null) return;
            var existing = parent.Find(name);
            if (existing != null) Object.DestroyImmediate(existing.gameObject);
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

        private static Text CreateText(Transform parent, string name, Vector2 pos, Vector2 size, int fontSize, TextAnchor align, Font font)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var t = go.GetComponent<Text>();
            if (font != null) t.font = font;
            t.fontSize = fontSize;
            t.alignment = align;
            t.color = Color.white;
            return t;
        }

        private static Button CreateButton(Transform parent, string name, string label, Vector2 pos, Vector2 size, Color color, Font font, int fontSize)
        {
            var img = CreateUiImage(parent, name, pos, size, color);
            var btn = img.gameObject.AddComponent<Button>();
            var t = CreateText(img.transform, "Label", Vector2.zero, size, fontSize, TextAnchor.MiddleCenter, font);
            t.text = label;
            t.raycastTarget = false;
            return btn;
        }

        private static void SetObjectRef(SerializedObject so, string field, Object value)
        {
            var prop = so.FindProperty(field);
            if (prop == null)
            {
                Debug.LogError($"[ArtifactAndCookingBuilder] Missing serialized property '{field}' on {so.targetObject.GetType().Name}.");
                return;
            }
            prop.objectReferenceValue = value;
        }
    }
}
#endif
