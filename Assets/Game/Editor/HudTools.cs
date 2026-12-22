using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using DreamDuelArena.Diagnostics;
using DreamDuelArena.Presentation;
using UnityEditor;

namespace DreamDuelArena.Editor
{
    /// <summary>
    /// Builds the screen-space HUD that scenes share: own health bottom left, shurikens and dash bottom right,
    /// the opponent's health top right, score, clock and capture top centre, the banner in the middle.
    /// </summary>
    public static class HudTools
    {
        private const float ReferenceWidth = 1920f;
        private const float ReferenceHeight = 1080f;
        private const float Margin = 40f;
        private const float BarWidth = 480f;
        private const float BarHeight = 48f;
        private const float SmallBarWidth = 360f;
        private const float SmallBarHeight = 28f;
        private const float CaptureBarHeight = 16f;
        private const float BannerWidth = 1000f;
        private const float BannerHeight = 240f;
        private const float ResultsHeight = 480f;
        private const float ButtonWidth = 300f;
        private const float ButtonHeight = 72f;
        private const float ButtonGap = 40f;
        private const float KeyWidth = 240f;
        private const float KeyHeight = 56f;
        private const float KeyColumn = 330f;
        private const float KeyStep = 76f;
        private const float SliderWidth = 420f;
        private const float OverlayWidth = 760f;
        private const float OverlayHeight = 190f;
        private const float OverlayPadding = 12f;
        private const float SliderHeight = 24f;
        private const float HandleSize = 36f;
        private const string ControlsPath = "Assets/Game/Gameplay/Player/Input/PlayerControls.inputactions";
        private const float LineHeight = 1.4f; // label height per font size unit
        private const int LabelFontSize = 32;
        private const int CaptionFontSize = 24;
        private const int ScoreFontSize = 64;
        private const int ClockFontSize = 40;
        private const int TitleFontSize = 96;
        private const int DetailFontSize = 36;

        private static readonly Color BackColor = new Color(0f, 0f, 0f, 0.55f);
        private static readonly Color LocalCaptureColor = new Color(0.3f, 0.75f, 1f);
        private static readonly Color EnemyCaptureColor = new Color(1f, 0.35f, 0.3f);
        private static readonly Color PanelColor = new Color(0f, 0f, 0f, 0.8f);
        private static readonly Color SolidPanelColor = new Color(0.06f, 0.07f, 0.09f, 0.97f);
        private static readonly Color ButtonColor = new Color(0.2f, 0.45f, 0.75f);
        private static readonly Color FieldColor = new Color(0.12f, 0.12f, 0.15f);
        private static readonly Color HintColor = new Color(1f, 1f, 1f, 0.35f);

        /// <summary>The whole HUD under one canvas; returns the canvas object.</summary>
        public static GameObject CreateHud()
        {
            Transform canvas = CreateCanvas("Hud");
            CreateHealthBar(canvas, false);
            CreateHealthBar(canvas, true);
            CreateActionHud(canvas);
            CreateMatchHud(canvas);
            CreateResults(canvas);
            CreateConnection(canvas);
            CreatePause(canvas);
            CreateSettings(canvas);
            CreateNetworkOverlay(canvas);

            return canvas.gameObject;
        }

        /// <summary>Buttons need one EventSystem per scene; it reads the pointer through the Input System.</summary>
        public static GameObject CreateEventSystem() =>
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        /// <summary>The whole HUD; returns the local player's health bar.</summary>
        public static HealthHudComponent CreateHealthHud() => FindHealth(CreateHud(), false);

        public static HealthHudComponent CreateOpponentHealthHud() => FindHealth(CreateHud(), true);

        public static ActionHudComponent CreateActionHud() => CreateHud().GetComponentInChildren<ActionHudComponent>();

        public static MatchHudComponent CreateMatchHud() => CreateHud().GetComponentInChildren<MatchHudComponent>();

        public static ResultsHudComponent CreateResultsHud() =>
            CreateHud().GetComponentInChildren<ResultsHudComponent>(true);

        public static SettingsComponent CreateSettingsHud() =>
            CreateHud().GetComponentInChildren<SettingsComponent>(true);

        public static NetworkOverlayComponent CreateNetworkOverlay() =>
            CreateHud().GetComponentInChildren<NetworkOverlayComponent>(true);

        public static PauseHudComponent CreatePauseHud() =>
            CreateHud().GetComponentInChildren<PauseHudComponent>(true);

        public static ConnectionHudComponent CreateConnectionHud() =>
            CreateHud().GetComponentInChildren<ConnectionHudComponent>(true);

        /// <summary>A screen-space canvas scaled from the 1920x1080 reference; menus use it too.</summary>
        public static Transform CreateCanvas(string name)
        {
            GameObject canvasObject = new GameObject(
                name,
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(ReferenceWidth, ReferenceHeight);
            scaler.matchWidthOrHeight = 0.5f;

            return canvasObject.transform;
        }

        /// <summary>
        /// The settings screen over the whole canvas: sensitivity, field of view, the keys, Reset and Done. The menu
        /// and the arena both have one; it starts hidden.
        /// </summary>
        public static SettingsComponent CreateSettings(Transform canvas)
        {
            RectTransform root = CreateRect("Settings", canvas);
            Stretch(root);
            RectTransform panel = CreatePanel("Panel", root, SolidPanelColor);
            Stretch(panel);

            Text title = CreateText("Title", panel, ClockFontSize, new Vector2(0f, KeyStep * 5.5f), BannerWidth);
            title.text = "Настройки";
            Slider sensitivity = CreateSettingRow(panel, "Чувствительность", KeyStep * 4.3f, out Text sensitivityValue);
            sensitivity.minValue = SettingsSystem.MinSensitivity;
            sensitivity.maxValue = SettingsSystem.MaxSensitivity;
            Slider fieldOfView = CreateSettingRow(panel, "Поле зрения", KeyStep * 3.3f, out Text fieldOfViewValue);
            fieldOfView.minValue = SettingsSystem.MinFieldOfView;
            fieldOfView.maxValue = SettingsSystem.MaxFieldOfView;
            fieldOfView.wholeNumbers = true;

            KeyBindingRowComponent[] rows = CreateKeyRows(panel);
            Vector2 centre = new Vector2(0.5f, 0.5f);
            float bottom = -KeyStep * 5f;
            float side = (ButtonWidth + ButtonGap) * 0.5f;
            Button reset = CreateButton("ResetKeys", panel, "Сбросить клавиши", centre, new Vector2(-side, bottom));
            Button done = CreateButton("Done", panel, "Готово", centre, new Vector2(side, bottom));
            panel.gameObject.SetActive(false);

            SettingsComponent settings = root.gameObject.AddComponent<SettingsComponent>();
            SerializedObject fields = new SerializedObject(settings);
            fields.FindProperty("panel").objectReferenceValue = panel.gameObject;
            fields.FindProperty("controls").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<InputActionAsset>(ControlsPath);
            fields.FindProperty("sensitivity").objectReferenceValue = sensitivity;
            fields.FindProperty("sensitivityValue").objectReferenceValue = sensitivityValue;
            fields.FindProperty("fieldOfView").objectReferenceValue = fieldOfView;
            fields.FindProperty("fieldOfViewValue").objectReferenceValue = fieldOfViewValue;
            fields.FindProperty("resetKeys").objectReferenceValue = reset;
            fields.FindProperty("done").objectReferenceValue = done;
            SerializedProperty rowList = fields.FindProperty("rows");
            rowList.arraySize = rows.Length;

            for (int i = 0; i < rows.Length; i++)
                rowList.GetArrayElementAtIndex(i).objectReferenceValue = rows[i];

            fields.ApplyModifiedPropertiesWithoutUndo();

            return settings;
        }

        /// <summary>A button anchored at one point of its parent.</summary>
        public static Button CreateButton(
            string name,
            RectTransform parent,
            string caption,
            Vector2 anchor,
            Vector2 at) =>
            CreateButton(name, parent, caption, anchor, at, new Vector2(ButtonWidth, ButtonHeight));

        private static Button CreateButton(
            string name,
            RectTransform parent,
            string caption,
            Vector2 anchor,
            Vector2 at,
            Vector2 size)
        {
            RectTransform rect = CreatePanel(name, parent, ButtonColor);
            Place(rect, anchor, at, size);

            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();

            Text label = CreateLabel("Label", rect, LabelFontSize);
            label.text = caption;

            return button;
        }

        /// <summary>A centred label of one line.</summary>
        public static Text CreateText(string name, RectTransform parent, int fontSize, Vector2 at, float width)
        {
            Text text = CreateLabel(name, parent, fontSize);
            Place(text.rectTransform, new Vector2(0.5f, 0.5f), at, new Vector2(width, fontSize * LineHeight));

            return text;
        }

        /// <summary>A one-line text field centred at a point of its parent, with a hint while it is empty.</summary>
        public static InputField CreateInputField(string name, RectTransform parent, Vector2 at, string hint)
        {
            RectTransform rect = CreatePanel(name, parent, FieldColor);
            Place(rect, new Vector2(0.5f, 0.5f), at, new Vector2(ButtonWidth * 2f + ButtonGap, ButtonHeight));

            Text text = CreateLabel("Text", rect, LabelFontSize);
            text.supportRichText = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;

            Text placeholder = CreateLabel("Placeholder", rect, LabelFontSize);
            placeholder.text = hint;
            placeholder.color = HintColor;

            InputField field = rect.gameObject.AddComponent<InputField>();
            field.targetGraphic = rect.GetComponent<Image>();
            field.textComponent = text;
            field.placeholder = placeholder;
            field.lineType = InputField.LineType.SingleLine;

            return field;
        }

        /// <summary>A dark rectangle centred at a point of its parent.</summary>
        public static RectTransform CreateBox(string name, RectTransform parent, Vector2 at, Vector2 size)
        {
            RectTransform box = CreatePanel(name, parent, PanelColor);
            Place(box, new Vector2(0.5f, 0.5f), at, size);

            return box;
        }

        private static void CreateHealthBar(Transform canvas, bool isOpponent)
        {
            RectTransform back = CreatePanel(isOpponent ? "OpponentHealthBar" : "HealthBar", canvas, BackColor);

            if (isOpponent)
                Place(back, Vector2.one, new Vector2(-Margin, -Margin), new Vector2(BarWidth, BarHeight));
            else
                Place(back, Vector2.zero, new Vector2(Margin, Margin), new Vector2(BarWidth, BarHeight));

            RectTransform fill = CreateFill(back, HealthHudSystem.FullColor);
            Text label = CreateLabel("Label", back, LabelFontSize);

            if (isOpponent)
                CreateCaption("Caption", back, "Соперник", -BarHeight);

            HealthHudComponent hud = back.gameObject.AddComponent<HealthHudComponent>();
            SerializedObject fields = new SerializedObject(hud);
            fields.FindProperty("fill").objectReferenceValue = fill;
            fields.FindProperty("fillImage").objectReferenceValue = fill.GetComponent<Image>();
            fields.FindProperty("label").objectReferenceValue = label;
            fields.FindProperty("isOpponent").boolValue = isOpponent;
            fields.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateActionHud(Transform canvas)
        {
            RectTransform root = CreateRect("Actions", canvas);
            Place(root, new Vector2(1f, 0f), new Vector2(-Margin, Margin), new Vector2(SmallBarWidth, BarHeight * 3f));

            Text ammo = CreateLabel("Ammo", root, LabelFontSize);
            Place(ammo.rectTransform, Vector2.zero, Vector2.zero, new Vector2(SmallBarWidth, BarHeight));
            ammo.alignment = TextAnchor.MiddleRight;

            RectTransform dashBack = CreatePanel("DashBar", root, BackColor);
            Vector2 aboveAmmo = new Vector2(0f, BarHeight * 1.5f);
            Place(dashBack, Vector2.zero, aboveAmmo, new Vector2(SmallBarWidth, SmallBarHeight));
            RectTransform dashFill = CreateFill(dashBack, ActionHudSystem.DashReadyColor);
            Text dashLabel = CreateLabel("Label", dashBack, CaptionFontSize);

            ActionHudComponent hud = root.gameObject.AddComponent<ActionHudComponent>();
            SerializedObject fields = new SerializedObject(hud);
            fields.FindProperty("ammo").objectReferenceValue = ammo;
            fields.FindProperty("dashFill").objectReferenceValue = dashFill;
            fields.FindProperty("dashImage").objectReferenceValue = dashFill.GetComponent<Image>();
            fields.FindProperty("dashLabel").objectReferenceValue = dashLabel;
            fields.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateMatchHud(Transform canvas)
        {
            RectTransform root = CreateRect("Match", canvas);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;

            Text score = CreateTopLabel("Score", root, ScoreFontSize, Margin * 0.5f);
            Text clock = CreateTopLabel("Clock", root, ClockFontSize, Margin * 2.5f);
            Text phase = CreateTopLabel("Phase", root, CaptionFontSize, Margin * 3.75f);
            RectTransform capture = CreateCapture(root, out RectTransform localFill, out RectTransform enemyFill);
            RectTransform banner = CreateBanner(root, out Text title, out Text detail);

            score.gameObject.SetActive(false);
            clock.gameObject.SetActive(false);
            capture.gameObject.SetActive(false);
            banner.gameObject.SetActive(false);

            MatchHudComponent hud = root.gameObject.AddComponent<MatchHudComponent>();
            SerializedObject fields = new SerializedObject(hud);
            fields.FindProperty("score").objectReferenceValue = score;
            fields.FindProperty("clock").objectReferenceValue = clock;
            fields.FindProperty("phase").objectReferenceValue = phase;
            fields.FindProperty("banner").objectReferenceValue = banner.gameObject;
            fields.FindProperty("bannerTitle").objectReferenceValue = title;
            fields.FindProperty("bannerDetail").objectReferenceValue = detail;
            fields.FindProperty("capture").objectReferenceValue = capture.gameObject;
            fields.FindProperty("localCaptureFill").objectReferenceValue = localFill;
            fields.FindProperty("enemyCaptureFill").objectReferenceValue = enemyFill;
            fields.ApplyModifiedPropertiesWithoutUndo();
        }

        // The panel is hidden until the match ends; the component stays active so it can show it again.
        private static void CreateResults(Transform canvas)
        {
            RectTransform root = CreateRect("Results", canvas);
            Stretch(root);

            RectTransform panel = CreatePanel("Panel", root, PanelColor);
            Place(panel, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(BannerWidth, ResultsHeight));

            Text title = CreateLabel("Title", panel, TitleFontSize);
            title.rectTransform.anchorMin = new Vector2(0f, 0.65f);

            Text detail = CreateLabel("Detail", panel, DetailFontSize);
            detail.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            detail.rectTransform.anchorMax = new Vector2(1f, 0.65f);

            Text status = CreateLabel("Status", panel, CaptionFontSize);
            status.rectTransform.anchorMin = new Vector2(0f, 0.38f);
            status.rectTransform.anchorMax = new Vector2(1f, 0.5f);

            float offset = (ButtonWidth + ButtonGap) * 0.5f;
            Vector2 bottom = new Vector2(0.5f, 0f);
            Button rematch = CreateButton("Rematch", panel, "Реванш", bottom, new Vector2(-offset, Margin * 1.5f));
            Button leave = CreateButton("Leave", panel, "В меню", bottom, new Vector2(offset, Margin * 1.5f));
            panel.gameObject.SetActive(false);

            ResultsHudComponent results = root.gameObject.AddComponent<ResultsHudComponent>();
            SerializedObject fields = new SerializedObject(results);
            fields.FindProperty("panel").objectReferenceValue = panel.gameObject;
            fields.FindProperty("title").objectReferenceValue = title;
            fields.FindProperty("detail").objectReferenceValue = detail;
            fields.FindProperty("status").objectReferenceValue = status;
            fields.FindProperty("rematch").objectReferenceValue = rematch;
            fields.FindProperty("leave").objectReferenceValue = leave;
            fields.ApplyModifiedPropertiesWithoutUndo();
        }

        // Covers the arena until the match starts; hidden in scripted runs that never show it.
        private static void CreateConnection(Transform canvas)
        {
            RectTransform root = CreateRect("Connection", canvas);
            Stretch(root);

            RectTransform panel = CreatePanel("Panel", root, PanelColor);
            Stretch(panel);

            Text status = CreateText("Status", panel, DetailFontSize, new Vector2(0f, Margin * 2f), BannerWidth);
            Vector2 centre = new Vector2(0.5f, 0.5f);
            Button cancel = CreateButton("Cancel", panel, "Отмена", centre, new Vector2(0f, -Margin * 2f));
            panel.gameObject.SetActive(false);

            ConnectionHudComponent connection = root.gameObject.AddComponent<ConnectionHudComponent>();
            SerializedObject fields = new SerializedObject(connection);
            fields.FindProperty("panel").objectReferenceValue = panel.gameObject;
            fields.FindProperty("status").objectReferenceValue = status;
            fields.FindProperty("cancel").objectReferenceValue = cancel;
            fields.ApplyModifiedPropertiesWithoutUndo();
        }

        // Three buttons one above the other; the match runs on behind it.
        private static void CreatePause(Transform canvas)
        {
            RectTransform root = CreateRect("Pause", canvas);
            Stretch(root);

            RectTransform panel = CreatePanel("Panel", root, PanelColor);
            Stretch(panel);

            Vector2 centre = new Vector2(0.5f, 0.5f);
            float step = ButtonHeight + ButtonGap * 0.5f;
            Text title = CreateText("Title", panel, ClockFontSize, new Vector2(0f, step * 2f), BannerWidth);
            title.text = "Пауза";
            Button resume = CreateButton("Resume", panel, "Продолжить", centre, new Vector2(0f, step));
            Button settings = CreateButton("Settings", panel, "Настройки", centre, Vector2.zero);
            Button leave = CreateButton("Leave", panel, "В меню", centre, new Vector2(0f, -step));
            panel.gameObject.SetActive(false);

            PauseHudComponent pause = root.gameObject.AddComponent<PauseHudComponent>();
            SerializedObject fields = new SerializedObject(pause);
            fields.FindProperty("panel").objectReferenceValue = panel.gameObject;
            fields.FindProperty("resume").objectReferenceValue = resume;
            fields.FindProperty("settings").objectReferenceValue = settings;
            fields.FindProperty("leave").objectReferenceValue = leave;
            fields.ApplyModifiedPropertiesWithoutUndo();
        }

        // A caption on the left, a slider in the middle and its value on the right.
        private static Slider CreateSettingRow(RectTransform panel, string caption, float y, out Text value)
        {
            Text label = CreateText(caption, panel, LabelFontSize, new Vector2(-KeyColumn - 60f, y), SliderWidth);
            label.text = caption;
            label.alignment = TextAnchor.MiddleRight;
            value = CreateText("Value", panel, LabelFontSize, new Vector2(KeyColumn + 140f, y), KeyWidth);

            return CreateSlider(caption + "Slider", panel, new Vector2(KeyColumn * 0.3f, y));
        }

        private static Slider CreateSlider(string name, RectTransform parent, Vector2 at)
        {
            RectTransform root = CreatePanel(name, parent, FieldColor);
            Place(root, new Vector2(0.5f, 0.5f), at, new Vector2(SliderWidth, SliderHeight));

            RectTransform fillArea = CreateRect("Fill Area", root);
            Stretch(fillArea);
            RectTransform fill = CreatePanel("Fill", fillArea, ButtonColor);
            Stretch(fill);

            RectTransform handleArea = CreateRect("Handle Slide Area", root);
            Stretch(handleArea);
            RectTransform handle = CreatePanel("Handle", handleArea, Color.white);
            handle.sizeDelta = new Vector2(HandleSize, HandleSize);

            Slider slider = root.gameObject.AddComponent<Slider>();
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.direction = Slider.Direction.LeftToRight;

            return slider;
        }

        // Two columns of five: the caption of the key and a button with the key on it.
        private static KeyBindingRowComponent[] CreateKeyRows(RectTransform panel)
        {
            KeyBindingRow[] table = SettingsSystem.Rows;
            KeyBindingRowComponent[] rows = new KeyBindingRowComponent[table.Length];
            int perColumn = (table.Length + 1) / 2;

            for (int i = 0; i < table.Length; i++)
            {
                float x = i < perColumn ? -KeyColumn : KeyColumn;
                float y = KeyStep * (2f - i % perColumn);
                rows[i] = CreateKeyRow(panel, i, table[i].Caption, new Vector2(x, y));
            }

            return rows;
        }

        private static KeyBindingRowComponent CreateKeyRow(RectTransform panel, int row, string caption, Vector2 at)
        {
            Text label = CreateText(caption, panel, LabelFontSize, at + new Vector2(-KeyWidth * 0.55f, 0f), KeyWidth);
            label.text = caption;
            label.alignment = TextAnchor.MiddleRight;

            Vector2 centre = new Vector2(0.5f, 0.5f);
            Vector2 keyAt = at + new Vector2(KeyWidth * 0.55f, 0f);
            Vector2 size = new Vector2(KeyWidth, KeyHeight);
            Button button = CreateButton("Key" + row, panel, string.Empty, centre, keyAt, size);

            KeyBindingRowComponent component = button.gameObject.AddComponent<KeyBindingRowComponent>();
            SerializedObject fields = new SerializedObject(component);
            fields.FindProperty("row").intValue = row;
            fields.FindProperty("button").objectReferenceValue = button;
            fields.FindProperty("key").objectReferenceValue = button.GetComponentInChildren<Text>();
            fields.ApplyModifiedPropertiesWithoutUndo();

            return component;
        }

        // Top left under nothing else; hidden until F3. Development diagnostics, so plain and small.
        private static void CreateNetworkOverlay(Transform canvas)
        {
            RectTransform root = CreateRect("NetworkOverlay", canvas);
            Stretch(root);

            RectTransform panel = CreatePanel("Panel", root, BackColor);
            Vector2 size = new Vector2(OverlayWidth, OverlayHeight);
            Place(panel, new Vector2(0f, 1f), new Vector2(Margin * 0.5f, -Margin * 0.5f), size);

            Text text = CreateLabel("Text", panel, CaptionFontSize);
            text.alignment = TextAnchor.UpperLeft;
            text.rectTransform.offsetMin = new Vector2(OverlayPadding, OverlayPadding);
            text.rectTransform.offsetMax = new Vector2(-OverlayPadding, -OverlayPadding);
            panel.gameObject.SetActive(false);

            NetworkOverlayComponent overlay = root.gameObject.AddComponent<NetworkOverlayComponent>();
            SerializedObject fields = new SerializedObject(overlay);
            fields.FindProperty("panel").objectReferenceValue = panel.gameObject;
            fields.FindProperty("text").objectReferenceValue = text;
            fields.ApplyModifiedPropertiesWithoutUndo();
        }

        // Two thin bars under the phase line: own progress above, the opponent's below.
        private static RectTransform CreateCapture(
            RectTransform parent,
            out RectTransform localFill,
            out RectTransform enemyFill)
        {
            RectTransform root = CreateRect("Capture", parent);
            Place(root, new Vector2(0.5f, 1f), new Vector2(0f, -Margin * 5f), new Vector2(SmallBarWidth, BarHeight));

            RectTransform localBack = CreatePanel("Local", root, BackColor);
            Place(localBack, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(SmallBarWidth, CaptureBarHeight));
            localFill = CreateFill(localBack, LocalCaptureColor);

            RectTransform enemyBack = CreatePanel("Enemy", root, BackColor);
            Vector2 below = new Vector2(0f, -CaptureBarHeight * 1.5f);
            Place(enemyBack, new Vector2(0.5f, 1f), below, new Vector2(SmallBarWidth, CaptureBarHeight));
            enemyFill = CreateFill(enemyBack, EnemyCaptureColor);

            localFill.anchorMax = new Vector2(0f, 1f);
            enemyFill.anchorMax = new Vector2(0f, 1f);

            return root;
        }

        private static RectTransform CreateBanner(RectTransform parent, out Text title, out Text detail)
        {
            RectTransform banner = CreatePanel("Banner", parent, BackColor);
            Place(banner, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(BannerWidth, BannerHeight));
            banner.GetComponent<Image>().raycastTarget = false;

            title = CreateLabel("Title", banner, TitleFontSize);
            title.rectTransform.anchorMin = new Vector2(0f, 0.35f);

            detail = CreateLabel("Detail", banner, DetailFontSize);
            detail.rectTransform.anchorMax = new Vector2(1f, 0.35f);

            return banner;
        }

        private static Text CreateTopLabel(string name, RectTransform parent, int fontSize, float fromTop)
        {
            Text text = CreateLabel(name, parent, fontSize);
            Vector2 size = new Vector2(BannerWidth, fontSize * LineHeight);
            Place(text.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -fromTop), size);

            return text;
        }

        private static void CreateCaption(string name, RectTransform bar, string caption, float offset)
        {
            Text text = CreateLabel(name, bar, CaptionFontSize);
            text.text = caption;
            text.alignment = TextAnchor.MiddleRight;
            text.rectTransform.offsetMin = new Vector2(0f, offset);
            text.rectTransform.offsetMax = new Vector2(0f, offset);
        }

        /// <summary>Anchors the rectangle at one point of its parent; the pivot sits at the same point.</summary>
        private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static RectTransform CreateRect(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            return go.GetComponent<RectTransform>();
        }

        private static RectTransform CreatePanel(string name, Transform parent, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = color;

            return go.GetComponent<RectTransform>();
        }

        // A bar fill grows to the right: its right anchor is the share shown.
        private static RectTransform CreateFill(RectTransform back, Color color)
        {
            RectTransform fill = CreatePanel("Fill", back, color);
            Stretch(fill);

            return fill;
        }

        private static Text CreateLabel(string name, Transform parent, int fontSize)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            Stretch(go.GetComponent<RectTransform>());

            Text text = go.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;

            return text;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static HealthHudComponent FindHealth(GameObject canvas, bool isOpponent)
        {
            foreach (HealthHudComponent hud in canvas.GetComponentsInChildren<HealthHudComponent>())
            {
                if (hud.IsOpponent == isOpponent)
                    return hud;
            }

            return null;
        }
    }
}
