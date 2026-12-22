using DreamDuelArena.Presentation;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace DreamDuelArena.Editor
{
    /// <summary>Builds the screen-space HUD objects that scenes share.</summary>
    public static class HudTools
    {
        private const float ReferenceWidth = 1920f;
        private const float ReferenceHeight = 1080f;
        private const float Margin = 40f;
        private const float BarWidth = 480f;
        private const float BarHeight = 48f;
        private const int LabelFontSize = 32;

        private static readonly Color BackColor = new Color(0f, 0f, 0f, 0.55f);

        public static HealthHudComponent CreateHealthHud()
        {
            GameObject canvasObject = new GameObject(
                "Hud",
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(ReferenceWidth, ReferenceHeight);
            scaler.matchWidthOrHeight = 0.5f;

            RectTransform back = CreatePanel("HealthBar", canvasObject.transform, BackColor);
            back.anchorMin = Vector2.zero;
            back.anchorMax = Vector2.zero;
            back.pivot = Vector2.zero;
            back.anchoredPosition = new Vector2(Margin, Margin);
            back.sizeDelta = new Vector2(BarWidth, BarHeight);

            RectTransform fill = CreatePanel("Fill", back, HealthHudSystem.FullColor);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.one;
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;

            Text label = CreateLabel(back);

            HealthHudComponent hud = back.gameObject.AddComponent<HealthHudComponent>();
            SerializedObject fields = new SerializedObject(hud);
            fields.FindProperty("fill").objectReferenceValue = fill;
            fields.FindProperty("fillImage").objectReferenceValue = fill.GetComponent<Image>();
            fields.FindProperty("label").objectReferenceValue = label;
            fields.ApplyModifiedPropertiesWithoutUndo();

            return hud;
        }

        private static RectTransform CreatePanel(string name, Transform parent, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = color;

            return go.GetComponent<RectTransform>();
        }

        private static Text CreateLabel(Transform parent)
        {
            GameObject go = new GameObject("Label", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            Text text = go.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = LabelFontSize;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.raycastTarget = false;

            return text;
        }
    }
}
