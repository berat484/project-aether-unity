#if UNITY_EDITOR
using ProjectAether.UI;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectAether.EditorTools
{
    /// <summary>
    /// Editor builder that constructs the top-left interactive minimap widget and centered
    /// expandable WorldMapModal with 5 color-coded fast-travel waypoints.
    /// </summary>
    public static class InteractiveMinimapBuilder
    {
        private static readonly Vector2 WorldHalfExtents = new(220f, 220f);
        private static readonly Vector2 MinimapHalfSize = new(82f, 82f);
        private static readonly Vector2 OverviewHalfSize = new(148f, 148f);
        private static readonly Vector3 BossWorldPosition = new(0f, 3.8f, 160f);

        private readonly struct PoiDefinition
        {
            public readonly string Name;
            public readonly Vector3 Position;
            public readonly Color Color;

            public PoiDefinition(string name, Vector3 position, Color color)
            {
                Name = name;
                Position = position;
                Color = color;
            }
        }

        private static readonly PoiDefinition[] PoiDefinitions =
        {
            new("Coastal Pier", new Vector3(0f, 1.2f, -152f), new Color(0.28f, 0.78f, 0.96f, 1f)),
            new("Central Sanctuary", new Vector3(0f, 1.2f, -6f), new Color(0.98f, 0.84f, 0.28f, 1f)),
            new("Sunken Temple", new Vector3(-125f, 1.2f, 12f), new Color(0.32f, 0.86f, 0.58f, 1f)),
            new("Crystal Waterfall", new Vector3(102f, 1.2f, 15f), new Color(0.68f, 0.48f, 0.98f, 1f)),
            new("North Watchtower Boss", new Vector3(0f, 2.5f, 142f), new Color(0.98f, 0.54f, 0.22f, 1f))
        };

        private static readonly Color BossDotColor = new(0.96f, 0.20f, 0.20f, 1f);

        public static void BuildMinimapHud(Transform hudRoot, Transform player)
        {
            if (hudRoot == null) return;

            var ui = hudRoot.gameObject.AddComponent<InteractiveMinimapUI>();

            // Top-left MinimapFrame (180x180) anchored (0,1) at (110, -210) below ActivePortrait
            var minimapImg = CreateUiImage(hudRoot, "MinimapFrame", new Vector2(110f, -210f), new Vector2(180f, 180f), new Color(0.06f, 0.09f, 0.14f, 0.86f));
            var minimapRt = minimapImg.GetComponent<RectTransform>();
            minimapRt.anchorMin = minimapRt.anchorMax = new Vector2(0f, 1f);
            minimapRt.pivot = new Vector2(0.5f, 0.5f);
            minimapRt.anchoredPosition = new Vector2(110f, -210f);
            minimapImg.raycastTarget = false;

            CreateFrameBorder(minimapImg.transform, 180f, 180f, 2f, new Color(0.45f, 0.68f, 0.90f, 0.72f));
            CreateCrosshairAxes(minimapImg.transform, 164f, new Color(1f, 1f, 1f, 0.10f));

            var northLabel = CreateText(minimapImg.transform, "NorthLabel", new Vector2(0f, 77f), new Vector2(28f, 18f), 11, TextAnchor.MiddleCenter);
            northLabel.text = "N";
            northLabel.fontStyle = FontStyle.Bold;
            northLabel.color = new Color(0.85f, 0.92f, 1f, 0.85f);
            northLabel.raycastTarget = false;

            var mapHint = CreateText(minimapImg.transform, "MapHintText", new Vector2(68f, 77f), new Vector2(32f, 18f), 10, TextAnchor.MiddleCenter);
            mapHint.text = "[M]";
            mapHint.color = new Color(0.70f, 0.82f, 0.96f, 0.80f);
            mapHint.raycastTarget = false;

            // Static POI dots + red Boss dot on minimap
            for (int i = 0; i < PoiDefinitions.Length; i++)
            {
                Vector2 dotPos = WorldToMapPosition(PoiDefinitions[i].Position, WorldHalfExtents, MinimapHalfSize);
                CreateDot(minimapImg.transform, $"MinimapDot_{i}", dotPos, 8f, PoiDefinitions[i].Color, false);
            }
            Vector2 bossMiniPos = WorldToMapPosition(BossWorldPosition, WorldHalfExtents, MinimapHalfSize);
            CreateDot(minimapImg.transform, "MinimapDot_Boss", bossMiniPos, 11f, BossDotColor, true);

            // Player directional arrow (tip points +Y = North at Z rotation 0)
            var playerArrowRt = CreatePlayerArrow(minimapImg.transform);

            // Coordinate readout
            var coordsText = CreateText(minimapImg.transform, "CoordsText", new Vector2(0f, -76f), new Vector2(168f, 20f), 12, TextAnchor.MiddleCenter);
            coordsText.text = "(0, 0)";
            coordsText.color = new Color(0.92f, 0.95f, 1f, 0.95f);
            coordsText.raycastTarget = false;

            // Full-frame transparent Button overlay to open expanded world map
            var overlayImg = CreateUiImage(minimapImg.transform, "Btn_MinimapExpandOverlay", Vector2.zero, new Vector2(180f, 180f), new Color(0f, 0f, 0f, 0f));
            var overlayBtn = overlayImg.gameObject.AddComponent<Button>();
            overlayBtn.targetGraphic = overlayImg;
            UnityEventTools.AddPersistentListener(overlayBtn.onClick, ui.ToggleExpandedMap);

            // Centered WorldMapModal (680x520)
            var modalImg = CreateUiImage(hudRoot, "WorldMapModal", Vector2.zero, new Vector2(680f, 520f), new Color(0.07f, 0.10f, 0.16f, 0.96f));
            var modalGo = modalImg.gameObject;
            var modalRt = modalImg.GetComponent<RectTransform>();
            modalRt.anchorMin = modalRt.anchorMax = new Vector2(0.5f, 0.5f);
            modalRt.anchoredPosition = Vector2.zero;
            CreateFrameBorder(modalGo.transform, 680f, 520f, 2f, new Color(0.45f, 0.68f, 0.90f, 0.65f));

            var title = CreateText(modalGo.transform, "TitleText", new Vector2(-20f, 232f), new Vector2(540f, 36f), 20, TextAnchor.MiddleCenter);
            title.text = "WINDHAVEN ISLAND — WORLD MAP";
            title.fontStyle = FontStyle.Bold;
            title.color = new Color(0.90f, 0.95f, 1f, 1f);
            title.raycastTarget = false;

            var closeBtn = CreateButton(modalGo.transform, "Btn_CloseWorldMap", "X", new Vector2(308f, 232f), new Vector2(40f, 40f), new Color(0.76f, 0.22f, 0.22f, 1f));
            UnityEventTools.AddPersistentListener(closeBtn.onClick, ui.ToggleExpandedMap);

            // Left overview map card inside WorldMapModal
            var overviewBg = CreateUiImage(modalGo.transform, "WorldMapOverview", new Vector2(-140f, -10f), new Vector2(340f, 340f), new Color(0.05f, 0.08f, 0.13f, 0.95f));
            overviewBg.raycastTarget = false;
            CreateFrameBorder(overviewBg.transform, 340f, 340f, 1.5f, new Color(0.35f, 0.54f, 0.74f, 0.55f));
            CreateCrosshairAxes(overviewBg.transform, 316f, new Color(1f, 1f, 1f, 0.08f));

            var ovN = CreateText(overviewBg.transform, "Label_N", new Vector2(0f, 156f), new Vector2(30f, 18f), 12, TextAnchor.MiddleCenter);
            ovN.text = "N";
            ovN.fontStyle = FontStyle.Bold;
            ovN.raycastTarget = false;
            var ovS = CreateText(overviewBg.transform, "Label_S", new Vector2(0f, -156f), new Vector2(30f, 18f), 12, TextAnchor.MiddleCenter);
            ovS.text = "S";
            ovS.color = new Color(0.7f, 0.8f, 0.9f, 0.7f);
            ovS.raycastTarget = false;
            var ovW = CreateText(overviewBg.transform, "Label_W", new Vector2(-156f, 0f), new Vector2(30f, 18f), 12, TextAnchor.MiddleCenter);
            ovW.text = "W";
            ovW.color = new Color(0.7f, 0.8f, 0.9f, 0.7f);
            ovW.raycastTarget = false;
            var ovE = CreateText(overviewBg.transform, "Label_E", new Vector2(156f, 0f), new Vector2(30f, 18f), 12, TextAnchor.MiddleCenter);
            ovE.text = "E";
            ovE.color = new Color(0.7f, 0.8f, 0.9f, 0.7f);
            ovE.raycastTarget = false;

            for (int i = 0; i < PoiDefinitions.Length; i++)
            {
                Vector2 dotPos = WorldToMapPosition(PoiDefinitions[i].Position, WorldHalfExtents, OverviewHalfSize);
                CreateDot(overviewBg.transform, $"OverviewDot_{i}", dotPos, 12f, PoiDefinitions[i].Color, false);
                Vector2 labelOffset = (i == 2 || i == 3) ? new Vector2(0f, 18f) : new Vector2(0f, -18f);
                var dotLabel = CreateText(overviewBg.transform, $"OverviewLabel_{i}", dotPos + labelOffset, new Vector2(124f, 16f), 9, TextAnchor.MiddleCenter);
                dotLabel.text = PoiDefinitions[i].Name;
                dotLabel.color = new Color(0.90f, 0.94f, 1f, 0.90f);
                dotLabel.raycastTarget = false;
            }
            Vector2 bossOverviewPos = WorldToMapPosition(BossWorldPosition, WorldHalfExtents, OverviewHalfSize);
            CreateDot(overviewBg.transform, "OverviewDot_Boss", bossOverviewPos, 15f, BossDotColor, true);

            // Right column: 5 color-coded Fast-Travel buttons
            var ftHeader = CreateText(modalGo.transform, "FastTravelHeader", new Vector2(180f, 156f), new Vector2(260f, 28f), 15, TextAnchor.MiddleCenter);
            ftHeader.text = "FAST TRAVEL WAYPOINTS";
            ftHeader.fontStyle = FontStyle.Bold;
            ftHeader.color = new Color(0.75f, 0.90f, 1f, 1f);
            ftHeader.raycastTarget = false;

            for (int i = 0; i < PoiDefinitions.Length; i++)
            {
                var poi = PoiDefinitions[i];
                float yPos = 104f - i * 62f;
                Color bgColor = Color.Lerp(new Color(0.11f, 0.14f, 0.21f, 0.96f), poi.Color, 0.28f);
                string btnLabel = $"{poi.Name}\n({poi.Position.x:F0}, {poi.Position.y:F1}, {poi.Position.z:F0})";

                var btn = CreateFastTravelButton(modalGo.transform, $"Btn_FastTravel_{i}", btnLabel, new Vector2(180f, yPos), new Vector2(260f, 50f), bgColor, poi.Color);
                UnityEventTools.AddIntPersistentListener(btn.onClick, ui.TeleportToPoi, i);
            }

            var footer = CreateText(modalGo.transform, "FooterHint", new Vector2(0f, -234f), new Vector2(560f, 24f), 12, TextAnchor.MiddleCenter);
            footer.text = "Click a waypoint to teleport  |  Press [M] or X to close";
            footer.color = new Color(0.68f, 0.78f, 0.90f, 0.85f);
            footer.raycastTarget = false;

            // Wire every SerializedObject property to match InteractiveMinimapUI EXACTLY
            var so = new SerializedObject(ui);
            so.FindProperty("_playerTransform").objectReferenceValue = player;
            so.FindProperty("_playerArrow").objectReferenceValue = playerArrowRt;
            so.FindProperty("_expandedMapPanel").objectReferenceValue = modalGo;
            so.FindProperty("_coordsText").objectReferenceValue = coordsText;
            so.FindProperty("_worldHalfExtents").vector2Value = WorldHalfExtents;
            so.FindProperty("_minimapHalfSize").vector2Value = MinimapHalfSize;

            var posProp = so.FindProperty("_fastTravelPositions");
            posProp.arraySize = PoiDefinitions.Length;
            var nameProp = so.FindProperty("_fastTravelNames");
            nameProp.arraySize = PoiDefinitions.Length;
            for (int i = 0; i < PoiDefinitions.Length; i++)
            {
                posProp.GetArrayElementAtIndex(i).vector3Value = PoiDefinitions[i].Position;
                nameProp.GetArrayElementAtIndex(i).stringValue = PoiDefinitions[i].Name;
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            modalGo.SetActive(false);
        }

        private static Vector2 WorldToMapPosition(Vector3 worldPos, Vector2 worldHalfExtents, Vector2 mapHalfSize)
        {
            float nx = worldHalfExtents.x > 0.001f ? worldPos.x / worldHalfExtents.x : 0f;
            float nz = worldHalfExtents.y > 0.001f ? worldPos.z / worldHalfExtents.y : 0f;
            return new Vector2(
                Mathf.Clamp(nx * mapHalfSize.x, -mapHalfSize.x, mapHalfSize.x),
                Mathf.Clamp(nz * mapHalfSize.y, -mapHalfSize.y, mapHalfSize.y)
            );
        }

        private static RectTransform CreatePlayerArrow(Transform parent)
        {
            var arrowGo = new GameObject("PlayerArrow", typeof(RectTransform));
            arrowGo.transform.SetParent(parent, false);
            var rt = arrowGo.GetComponent<RectTransform>();
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(16f, 16f);

            var body = CreateUiImage(arrowGo.transform, "BodyDiamond", new Vector2(0f, -1f), new Vector2(8f, 8f), new Color(1f, 1f, 1f, 1f));
            body.rectTransform.localEulerAngles = new Vector3(0f, 0f, 45f);
            body.raycastTarget = false;

            var leftWing = CreateUiImage(arrowGo.transform, "LeftWing", new Vector2(-3f, 2f), new Vector2(3f, 9f), new Color(0.25f, 0.90f, 1f, 1f));
            leftWing.rectTransform.localEulerAngles = new Vector3(0f, 0f, -28f);
            leftWing.raycastTarget = false;

            var rightWing = CreateUiImage(arrowGo.transform, "RightWing", new Vector2(3f, 2f), new Vector2(3f, 9f), new Color(0.25f, 0.90f, 1f, 1f));
            rightWing.rectTransform.localEulerAngles = new Vector3(0f, 0f, 28f);
            rightWing.raycastTarget = false;

            var tip = CreateUiImage(arrowGo.transform, "ForwardTip", new Vector2(0f, 7f), new Vector2(4f, 4f), new Color(1f, 0.94f, 0.35f, 1f));
            tip.rectTransform.localEulerAngles = new Vector3(0f, 0f, 45f);
            tip.raycastTarget = false;

            return rt;
        }

        private static void CreateDot(Transform parent, string name, Vector2 pos, float size, Color color, bool diamond)
        {
            var outline = CreateUiImage(parent, $"{name}_Border", pos, new Vector2(size + 3f, size + 3f), new Color(0f, 0f, 0f, 0.85f));
            outline.raycastTarget = false;
            if (diamond) outline.rectTransform.localEulerAngles = new Vector3(0f, 0f, 45f);

            var dot = CreateUiImage(parent, name, pos, new Vector2(size, size), color);
            dot.raycastTarget = false;
            if (diamond) dot.rectTransform.localEulerAngles = new Vector3(0f, 0f, 45f);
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

        private static void CreateCrosshairAxes(Transform parent, float length, Color color)
        {
            CreateUiImage(parent, "AxisH", Vector2.zero, new Vector2(length, 1f), color).raycastTarget = false;
            CreateUiImage(parent, "AxisV", Vector2.zero, new Vector2(1f, length), color).raycastTarget = false;
        }

        private static Button CreateFastTravelButton(Transform parent, string name, string label, Vector2 pos, Vector2 size, Color bgColor, Color swatchColor)
        {
            var img = CreateUiImage(parent, name, pos, size, bgColor);
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;

            var swatch = CreateUiImage(img.transform, "ColorSwatch", new Vector2(-size.x * 0.5f + 4f, 0f), new Vector2(8f, size.y), swatchColor);
            swatch.raycastTarget = false;

            var text = CreateText(img.transform, "Label", new Vector2(6f, 0f), new Vector2(size.x - 18f, size.y - 4f), 13, TextAnchor.MiddleLeft);
            text.text = label;
            text.fontStyle = FontStyle.Bold;
            text.raycastTarget = false;

            return btn;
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

        private static Button CreateButton(Transform parent, string name, string label, Vector2 pos, Vector2 size, Color color)
        {
            var img = CreateUiImage(parent, name, pos, size, color);
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            var text = CreateText(img.transform, "Label", Vector2.zero, size, 16, TextAnchor.MiddleCenter);
            text.text = label;
            text.fontStyle = FontStyle.Bold;
            text.raycastTarget = false;
            return btn;
        }
    }
}
#endif
