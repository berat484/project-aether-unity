#if UNITY_EDITOR
using ProjectAether.Character;
using ProjectAether.UI;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectAether.EditorTools
{
    /// <summary>
    /// Editor builder that constructs the right-center 4-slot PartySidebarHUD
    /// and wires every serialized reference onto PartySidebarHudUI.
    /// </summary>
    public static class PartySidebarHudBuilder
    {
        private const int SlotCount = 4;
        private const float SidebarWidth = 236f;
        private const float RowHeight = 68f;
        private const float RowSpacing = 10f;
        private const float SidebarHeight = SlotCount * RowHeight + (SlotCount - 1) * RowSpacing;

        private static readonly Color CardBgColor = new(0.08f, 0.11f, 0.17f, 0.90f);
        private static readonly Color ActiveFrameColor = new(1.0f, 0.84f, 0.30f, 1.0f);
        private static readonly Color PortraitBgColor = new(0.14f, 0.18f, 0.26f, 1.0f);
        private static readonly Color BarBgColor = new(0.05f, 0.06f, 0.09f, 0.92f);
        private static readonly Color HpFillColor = new(0.28f, 0.88f, 0.42f, 1.0f);
        private static readonly Color BurstFillColor = new(0.28f, 0.78f, 1.0f, 1.0f);
        private static readonly Color CooldownBadgeColor = new(0.14f, 0.20f, 0.30f, 0.92f);

        public static GameObject BuildPartySidebarHud(Transform hudRoot, ProjectAether.Character.PartyManager party)
        {
            if (hudRoot == null)
            {
                Debug.LogWarning("[ProjectAether] BuildPartySidebarHud called with a null hudRoot.");
                return null;
            }

            var rootGo = new GameObject("PartySidebarHUD", typeof(RectTransform), typeof(PartySidebarHudUI));
            rootGo.transform.SetParent(hudRoot, false);

            var rootRt = rootGo.GetComponent<RectTransform>();
            rootRt.anchorMin = new Vector2(1f, 0.5f);
            rootRt.anchorMax = new Vector2(1f, 0.5f);
            rootRt.pivot = new Vector2(1f, 0.5f);
            rootRt.anchoredPosition = new Vector2(-18f, 55f);
            rootRt.sizeDelta = new Vector2(SidebarWidth, SidebarHeight);

            var ui = rootGo.GetComponent<PartySidebarHudUI>();
            Sprite fillSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

            var portraits = new Object[SlotCount];
            var hpFills = new Object[SlotCount];
            var burstFills = new Object[SlotCount];
            var activeFrames = new Object[SlotCount];
            var labels = new Object[SlotCount];
            var cooldownTexts = new Object[SlotCount];

            float topCenterY = (SidebarHeight - RowHeight) * 0.5f;

            for (int i = 0; i < SlotCount; i++)
            {
                float rowY = topCenterY - i * (RowHeight + RowSpacing);
                var rowGo = new GameObject($"PartySlot_{i + 1}", typeof(RectTransform), typeof(Image), typeof(Button));
                rowGo.transform.SetParent(rootGo.transform, false);

                var rowRt = rowGo.GetComponent<RectTransform>();
                rowRt.anchorMin = rowRt.anchorMax = rowRt.pivot = new Vector2(0.5f, 0.5f);
                rowRt.anchoredPosition = new Vector2(0f, rowY);
                rowRt.sizeDelta = new Vector2(SidebarWidth, RowHeight);

                // Transparent root image serves purely as the clickable hit area for the whole row.
                var hitArea = rowGo.GetComponent<Image>();
                hitArea.color = new Color(1f, 1f, 1f, 0f);
                hitArea.raycastTarget = true;

                // Drawn first so it frames the outer 3px perimeter behind CardBg.
                var activeFrame = CreateStretchedImage(rowGo.transform, "ActiveFrame", ActiveFrameColor, -3f);
                activeFrame.raycastTarget = false;
                activeFrame.enabled = i == 0;

                var cardBg = CreateStretchedImage(rowGo.transform, "CardBg", CardBgColor, 0f);
                cardBg.raycastTarget = false;

                var btn = rowGo.GetComponent<Button>();
                btn.targetGraphic = cardBg;
                var colors = btn.colors;
                colors.normalColor = new Color(0.88f, 0.88f, 0.88f, 1f);
                colors.highlightedColor = Color.white;
                colors.pressedColor = new Color(0.72f, 0.72f, 0.72f, 1f);
                colors.selectedColor = new Color(0.95f, 0.95f, 0.95f, 1f);
                btn.colors = colors;
                UnityEventTools.AddIntPersistentListener(btn.onClick, ui.OnSlotClicked, i);

                var portraitBg = CreateUiImage(rowGo.transform, "PortraitBg", new Vector2(-82f, 0f), new Vector2(54f, 54f), PortraitBgColor);
                portraitBg.raycastTarget = false;

                var portrait = CreateUiImage(portraitBg.transform, "Portrait", Vector2.zero, new Vector2(50f, 50f), Color.white);
                portrait.preserveAspect = true;
                portrait.raycastTarget = false;
                portrait.enabled = false;

                var label = CreateText(rowGo.transform, "Label", new Vector2(11f, 12f), new Vector2(114f, 24f), 15, TextAnchor.MiddleLeft);
                label.fontStyle = FontStyle.Bold;
                label.horizontalOverflow = HorizontalWrapMode.Wrap;
                label.verticalOverflow = VerticalWrapMode.Truncate;
                label.resizeTextForBestFit = true;
                label.resizeTextMinSize = 10;
                label.resizeTextMaxSize = 15;
                label.text = $"[{i + 1}] Slot {i + 1}";
                label.raycastTarget = false;

                var cdBadge = CreateUiImage(rowGo.transform, "CooldownBadge", new Vector2(90f, 12f), new Vector2(36f, 22f), CooldownBadgeColor);
                cdBadge.raycastTarget = false;

                var cdText = CreateText(cdBadge.transform, "SkillCooldownText", Vector2.zero, new Vector2(36f, 22f), 12, TextAnchor.MiddleCenter);
                cdText.fontStyle = FontStyle.Bold;
                cdText.text = "E";
                cdText.color = new Color(1.0f, 0.94f, 0.68f, 1.0f);
                cdText.raycastTarget = false;

                var hpBg = CreateUiImage(rowGo.transform, "HpBg", new Vector2(31f, -7f), new Vector2(154f, 10f), BarBgColor);
                hpBg.raycastTarget = false;
                var hpFill = CreateFilledBar(hpBg.transform, "HpFill", new Vector2(150f, 7f), HpFillColor, 1f, fillSprite);

                var burstBg = CreateUiImage(rowGo.transform, "BurstBg", new Vector2(31f, -20f), new Vector2(154f, 7f), BarBgColor);
                burstBg.raycastTarget = false;
                var burstFill = CreateFilledBar(burstBg.transform, "BurstFill", new Vector2(150f, 5f), BurstFillColor, 0f, fillSprite);

                portraits[i] = portrait;
                hpFills[i] = hpFill;
                burstFills[i] = burstFill;
                activeFrames[i] = activeFrame;
                labels[i] = label;
                cooldownTexts[i] = cdText;
            }

            var so = new SerializedObject(ui);
            SetObjectRef(so, "_party", party);
            SetObjectArray(so, "_slotPortraits", portraits);
            SetObjectArray(so, "_slotHpFills", hpFills);
            SetObjectArray(so, "_slotBurstFills", burstFills);
            SetObjectArray(so, "_slotActiveFrames", activeFrames);
            SetObjectArray(so, "_slotLabels", labels);
            SetObjectArray(so, "_slotCooldownTexts", cooldownTexts);
            so.ApplyModifiedPropertiesWithoutUndo();

            return rootGo;
        }

        private static Image CreateStretchedImage(Transform parent, string name, Color color, float inset)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
            var img = go.GetComponent<Image>();
            img.color = color;
            return img;
        }

        private static Image CreateFilledBar(Transform parent, string name, Vector2 size, Color color, float initialFill, Sprite sprite)
        {
            var fill = CreateUiImage(parent, name, Vector2.zero, size, color);
            if (sprite != null) fill.sprite = sprite;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            fill.fillAmount = initialFill;
            fill.raycastTarget = false;
            return fill;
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

        private static void SetObjectRef(SerializedObject so, string field, Object value)
        {
            var prop = so.FindProperty(field);
            if (prop == null)
            {
                Debug.LogError($"[ProjectAether] Missing serialized property '{field}' on {so.targetObject.GetType().Name}.");
                return;
            }
            prop.objectReferenceValue = value;
        }

        private static void SetObjectArray(SerializedObject so, string field, Object[] values)
        {
            var prop = so.FindProperty(field);
            if (prop == null)
            {
                Debug.LogError($"[ProjectAether] Missing serialized property '{field}' on {so.targetObject.GetType().Name}.");
                return;
            }
            prop.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
        }
    }
}
#endif
