#if UNITY_EDITOR
using ProjectAether.Character;
using ProjectAether.UI.Mobile;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ProjectAether.EditorTools
{
    /// <summary>
    /// Creates a ready-to-play Genshin-ergonomic Mobile Touch HUD Canvas in the active scene:
    /// Left Virtual Joystick, Right Camera Drag Pad, Thumb-Arc Combat Buttons, and Party Swap 1-4.
    /// </summary>
    public static class MobileHudBuilder
    {
        private const string INPUT_ASSET_PATH = "Assets/_Project/ScriptableObjects/Input/MainInputReader.asset";

        [MenuItem("Project Aether/Create Mobile Touch HUD in Scene")]
        public static void CreateMobileHud()
        {
            EnsureEventSystem();
            var inputReader = AssetDatabase.LoadAssetAtPath<CrossPlatformInputReader>(INPUT_ASSET_PATH);

            var canvasGo = new GameObject("MobileTouchHUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(PlatformHudVisibility));
            Undo.RegisterCreatedObjectUndo(canvasGo, "Create Mobile Touch HUD");

            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            BuildLookPad(canvasGo.transform, inputReader);
            BuildVirtualJoystick(canvasGo.transform, inputReader);

            // Right-bottom thumb-arc combat controls (Genshin ergonomic layout)
            BuildActionButton(canvasGo.transform, "Btn_Attack", "ATK", new Vector2(-180f, 180f), new Vector2(170f, 170f), MobileActionType.Attack, 0, inputReader, new Color(0.95f, 0.72f, 0.25f, 0.75f));
            BuildActionButton(canvasGo.transform, "Btn_Skill", "SKILL", new Vector2(-360f, 120f), new Vector2(120f, 120f), MobileActionType.Skill, 0, inputReader, new Color(0.25f, 0.72f, 0.95f, 0.75f));
            BuildActionButton(canvasGo.transform, "Btn_Burst", "BURST", new Vector2(-350f, 280f), new Vector2(120f, 120f), MobileActionType.Burst, 0, inputReader, new Color(0.85f, 0.35f, 0.95f, 0.75f));
            BuildActionButton(canvasGo.transform, "Btn_Jump", "JUMP", new Vector2(-140f, 380f), new Vector2(115f, 115f), MobileActionType.JumpOrGlide, 0, inputReader, new Color(0.35f, 0.90f, 0.65f, 0.75f));
            BuildActionButton(canvasGo.transform, "Btn_Sprint", "DASH", new Vector2(-280f, 410f), new Vector2(105f, 105f), MobileActionType.SprintHold, 0, inputReader, new Color(0.95f, 0.50f, 0.30f, 0.75f));

            // Right-edge party quick-swap slots (1-4)
            for (int i = 0; i < 4; i++)
            {
                float yOffset = -160f - i * 115f;
                var btn = BuildActionButton(canvasGo.transform, $"Btn_Party_{i + 1}", $"P{i + 1}", new Vector2(-95f, yOffset), new Vector2(130f, 92f), MobileActionType.PartySlot, i, inputReader, new Color(0.15f, 0.18f, 0.25f, 0.75f));
                var rt = btn.GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
                rt.anchoredPosition = new Vector2(-95f, yOffset);
            }

            Selection.activeGameObject = canvasGo;
            Debug.Log("[ProjectAether] MobileTouchHUD created in scene." +
                      (inputReader == null ? " (Run 'Setup MVP Assets' first to auto-wire MainInputReader.)" : " Auto-wired to MainInputReader."));
        }

        private static void BuildLookPad(Transform parent, CrossPlatformInputReader input)
        {
            var pad = CreatePanel(parent, "TouchLookPanel", new Vector2(0.45f, 0f), new Vector2(1f, 1f), new Color(0f, 0f, 0f, 0f));
            var comp = pad.AddComponent<MobileTouchLookPanel>();
            SetSerializedObjectRef(comp, "_input", input);
        }

        private static void BuildVirtualJoystick(Transform parent, CrossPlatformInputReader input)
        {
            var zone = CreatePanel(parent, "JoystickTouchZone", new Vector2(0f, 0f), new Vector2(0.45f, 0.85f), new Color(0f, 0f, 0f, 0f));
            var bg = CreateCircleUi(zone.transform, "JoystickBg", new Vector2(220f, 220f), new Color(1f, 1f, 1f, 0.22f));
            bg.anchorMin = bg.anchorMax = new Vector2(0f, 0f);
            bg.anchoredPosition = new Vector2(230f, 220f);

            var handle = CreateCircleUi(bg, "JoystickHandle", new Vector2(96f, 96f), new Color(1f, 1f, 1f, 0.65f));
            handle.anchoredPosition = Vector2.zero;

            var joy = zone.AddComponent<MobileVirtualJoystick>();
            SetSerializedObjectRef(joy, "_input", input);
            SetSerializedObjectRef(joy, "_background", bg);
            SetSerializedObjectRef(joy, "_handle", handle);
        }

        private static GameObject BuildActionButton(
            Transform parent, string name, string label, Vector2 anchoredPos, Vector2 size,
            MobileActionType actionType, int partySlot, CrossPlatformInputReader input, Color color)
        {
            var rect = CreateCircleUi(parent, name, size, color);
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 0f);
            rect.anchoredPosition = anchoredPos;

            var textGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            textGo.transform.SetParent(rect, false);
            var textRect = textGo.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = textRect.offsetMax = Vector2.zero;

            var txt = textGo.GetComponent<Text>();
            txt.text = label;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = Color.white;
            txt.fontSize = 24;
            txt.raycastTarget = false;

            var btn = rect.gameObject.AddComponent<MobileActionButton>();
            var so = new SerializedObject(btn);
            so.FindProperty("_input").objectReferenceValue = input;
            so.FindProperty("_actionType").enumValueIndex = (int)actionType;
            so.FindProperty("_partySlotIndex").intValue = partySlot;
            so.ApplyModifiedPropertiesWithoutUndo();
            return rect.gameObject;
        }

        private static GameObject CreatePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            go.GetComponent<Image>().color = color;
            return go;
        }

        private static RectTransform CreateCircleUi(Transform parent, string name, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = size;
            go.GetComponent<Image>().color = color;
            return rt;
        }

        private static void SetSerializedObjectRef(Object target, string propName, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(propName).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureEventSystem()
        {
            if (Object.FindAnyObjectByType<EventSystem>() != null) return;
#if ENABLE_INPUT_SYSTEM
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
#else
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
#endif
            Undo.RegisterCreatedObjectUndo(es, "Create EventSystem");
        }
    }
}
#endif
