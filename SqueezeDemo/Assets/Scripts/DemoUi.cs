using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SqueezeDemo
{
    public class DemoUi
    {
        public Canvas canvas;
        public GameObject configPanel;
        public GameObject qtePanel;
        public GameObject resultPanel;

        public Text fillingText;
        public Text addonText;
        public Text decoText;
        public Text bagText;
        public Text infoText;
        public Text eventsText;

        public Text eventNameText;
        public Text comboText;
        public Text feedbackText;
        public Text recText;

        public GameObject gaugeRoot;
        public Image gaugeFill;
        public Image gaugeZone;
        public Image gaugePerfect;
        public Text gaugeHintText;

        public Text resultScoreText;
        public Text resultDetailsText;
        public Text resultPriceText;

        private static Sprite _whiteSprite;
        private static Font _uiFont;

        private static Sprite WhiteSprite
        {
            get
            {
                if (_whiteSprite == null)
                {
                    var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                    texture.SetPixel(0, 0, Color.white);
                    texture.Apply();
                    _whiteSprite = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 100f);
                }
                return _whiteSprite;
            }
        }

        private static Font UiFont
        {
            get
            {
                if (_uiFont == null)
                {
                    _uiFont = Font.CreateDynamicFontFromOSFont(
                        new[] { "Microsoft YaHei", "Microsoft YaHei UI", "SimHei", "Noto Sans CJK SC", "Arial" }, 32);
                    if (_uiFont == null)
                    {
                        _uiFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
                    }
                }
                return _uiFont;
            }
        }

        public DemoUi(
            DemoConfig config,
            Action onStart,
            Action onRetry,
            Action onBack,
            Action<int> onPreset,
            Action<int> onCycleFilling,
            Action<int> onCycleAddon,
            Action<int> onCycleDeco,
            Action<int> onCycleBag)
        {
            BuildCanvas();
            BuildConfigPanel(config, onStart, onPreset, onCycleFilling, onCycleAddon, onCycleDeco, onCycleBag);
            BuildQtePanel();
            BuildResultPanel(onRetry, onBack);
            ShowConfig();
        }

        private void BuildCanvas()
        {
            var canvasGo = new GameObject("DemoCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() == null)
            {
                new GameObject("DemoEventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            }
        }

        private static RectTransform SetRect(GameObject go, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 pivot, Vector2 anchoredPosition, Vector2 size)
        {
            var rect = go.GetComponent<RectTransform>();
            if (rect == null) rect = go.AddComponent<RectTransform>();
            if (parent != null) go.transform.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;
            return rect;
        }

        private static Image CreateImage(string name, Transform parent, Color color, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 pivot, Vector2 anchoredPosition, Vector2 size, bool raycastTarget = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            SetRect(go, parent, anchorMin, anchorMax, pivot, anchoredPosition, size);
            var image = go.GetComponent<Image>();
            image.sprite = WhiteSprite;
            image.type = Image.Type.Simple;
            image.color = color;
            image.raycastTarget = raycastTarget;
            return image;
        }

        private static Image CreateStretchImage(string name, Transform parent, Color color)
        {
            var image = CreateImage(name, parent, color, new Vector2(0f, 0f), new Vector2(1f, 1f),
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            image.rectTransform.offsetMin = Vector2.zero;
            image.rectTransform.offsetMax = Vector2.zero;
            return image;
        }

        private static Text CreateText(string name, Transform parent, string content, int fontSize, Color color,
            TextAnchor alignment, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPosition, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            SetRect(go, parent, anchorMin, anchorMax, pivot, anchoredPosition, size);
            var text = go.GetComponent<Text>();
            text.font = UiFont;
            text.text = content;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = alignment;
            text.supportRichText = true;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        private static Button CreateButton(string name, Transform parent, string label, Vector2 anchorMin,
            Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPosition, Vector2 size, Action onClick, int fontSize = 24)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            SetRect(go, parent, anchorMin, anchorMax, pivot, anchoredPosition, size);
            var image = go.GetComponent<Image>();
            image.sprite = WhiteSprite;
            image.color = new Color(0.95f, 0.43f, 0.58f, 1f);
            image.raycastTarget = true;

            var button = go.GetComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.9f, 0.95f, 1f, 1f);
            colors.pressedColor = new Color(0.78f, 0.78f, 0.82f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 1f);
            button.colors = colors;
            if (onClick != null) button.onClick.AddListener(() => onClick());

            CreateText("Label", go.transform, label, fontSize, Color.white, TextAnchor.MiddleCenter,
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            return button;
        }

        private static void SetStretch(RectTransform rect)
        {
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private void BuildConfigPanel(DemoConfig config, Action onStart, Action<int> onPreset,
            Action<int> onCycleFilling, Action<int> onCycleAddon, Action<int> onCycleDeco, Action<int> onCycleBag)
        {
            var panelImage = CreateImage("ConfigPanel", canvas.transform, new Color(0.07f, 0.055f, 0.1f, 0.92f),
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(720f, 0f), true);
            configPanel = panelImage.gameObject;

            CreateText("Title", configPanel.transform, "捏捏试捏评分 Demo", 40, Color.white, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -32f), new Vector2(640f, 64f));
            CreateText("Subtitle", configPanel.transform, "两周原型：只验证材料组合、试捏手感与评分", 19,
                new Color(0.8f, 0.78f, 0.88f, 1f), TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -100f), new Vector2(650f, 40f));

            CreateRecipeRow("主馅", -160f, onCycleFilling, out fillingText);
            CreateRecipeRow("加料", -222f, onCycleAddon, out addonText);
            CreateRecipeRow("装饰", -284f, onCycleDeco, out decoText);
            CreateRecipeRow("袋子", -346f, onCycleBag, out bagText);

            infoText = CreateText("Info", configPanel.transform, string.Empty, 23, new Color(1f, 0.9f, 0.65f, 1f),
                TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(40f, -420f), new Vector2(650f, 100f));
            eventsText = CreateText("Events", configPanel.transform, string.Empty, 22, new Color(0.85f, 0.92f, 1f, 1f),
                TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(40f, -520f), new Vector2(650f, 80f));

            CreateText("PresetTitle", configPanel.transform, "快速配方", 22, new Color(0.85f, 0.85f, 0.9f, 1f),
                TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(40f, -610f), new Vector2(300f, 36f));

            if (config.presets != null)
            {
                for (var i = 0; i < config.presets.Length && i < 6; i++)
                {
                    var index = i;
                    var x = 40f + (i % 2) * 310f;
                    var y = -660f - (i / 2) * 62f;
                    CreateButton("Preset" + i, configPanel.transform, config.presets[i].name,
                        new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, y),
                        new Vector2(280f, 50f), () => onPreset(index), 22);
                }
            }

            CreateButton("Start", configPanel.transform, "开始试捏", new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(0f, 0f), new Vector2(40f, 40f), new Vector2(380f, 72f), onStart, 28);

            CreateText("Footer", configPanel.transform, "按住鼠标左键控制压力，进入爽点区后松开。", 18,
                new Color(0.65f, 0.65f, 0.72f, 1f), TextAnchor.LowerLeft,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(440f, 54f),
                new Vector2(280f, 60f));
        }

        private void CreateRecipeRow(string label, float y, Action<int> onCycle, out Text valueText)
        {
            CreateText(label + "Label", configPanel.transform, label, 24, new Color(0.85f, 0.85f, 0.92f, 1f),
                TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(40f, y), new Vector2(90f, 54f));
            valueText = CreateText(label + "Value", configPanel.transform, string.Empty, 25, Color.white,
                TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(130f, y), new Vector2(330f, 54f));
            CreateButton(label + "Prev", configPanel.transform, "<", new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, 1f), new Vector2(468f, y), new Vector2(48f, 48f), () => onCycle(-1), 26);
            CreateButton(label + "Next", configPanel.transform, ">", new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, 1f), new Vector2(524f, y), new Vector2(48f, 48f), () => onCycle(1), 26);
        }

        private void BuildQtePanel()
        {
            var root = new GameObject("QtePanel", typeof(RectTransform));
            SetRect(root, canvas.transform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);
            var rootRect = root.GetComponent<RectTransform>();
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;
            qtePanel = root;

            recText = CreateText("Rec", qtePanel.transform, "● REC", 22, new Color(1f, 0.25f, 0.3f, 1f),
                TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(40f, -30f), new Vector2(400f, 40f));
            eventNameText = CreateText("EventName", qtePanel.transform, string.Empty, 42, Color.white,
                TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -60f), new Vector2(1100f, 70f));
            feedbackText = CreateText("Feedback", qtePanel.transform, string.Empty, 32, new Color(1f, 0.86f, 0.35f, 1f),
                TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -140f), new Vector2(1100f, 60f));
            comboText = CreateText("Combo", qtePanel.transform, string.Empty, 27, new Color(0.85f, 0.95f, 1f, 1f),
                TextAnchor.UpperRight, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-40f, -30f), new Vector2(400f, 50f));

            var gaugeBackground = CreateImage("Gauge", qtePanel.transform, new Color(0.1f, 0.08f, 0.14f, 0.9f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 86f),
                new Vector2(760f, 34f));
            gaugeBackground.raycastTarget = false;
            gaugeRoot = gaugeBackground.gameObject;

            gaugeFill = CreateStretchImage("GaugeFill", gaugeBackground.transform, new Color(0.35f, 0.8f, 1f, 0.45f));
            gaugeFill.type = Image.Type.Filled;
            gaugeFill.fillMethod = Image.FillMethod.Horizontal;
            gaugeFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            gaugeFill.fillAmount = 0f;

            gaugeZone = CreateStretchImage("GaugeZone", gaugeBackground.transform, new Color(1f, 0.85f, 0.3f, 0.35f));
            gaugeZone.rectTransform.anchorMin = new Vector2(0.4f, 0f);
            gaugeZone.rectTransform.anchorMax = new Vector2(0.6f, 1f);
            gaugeZone.rectTransform.offsetMin = Vector2.zero;
            gaugeZone.rectTransform.offsetMax = Vector2.zero;

            gaugePerfect = CreateStretchImage("GaugePerfect", gaugeBackground.transform, new Color(1f, 1f, 1f, 0.5f));
            gaugePerfect.rectTransform.anchorMin = new Vector2(0.45f, 0f);
            gaugePerfect.rectTransform.anchorMax = new Vector2(0.55f, 1f);
            gaugePerfect.rectTransform.offsetMin = Vector2.zero;
            gaugePerfect.rectTransform.offsetMax = Vector2.zero;

            gaugeHintText = CreateText("GaugeHint", qtePanel.transform, "按住捏捏并拖动，松手回弹", 20,
                new Color(0.88f, 0.88f, 0.95f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 32f),
                new Vector2(1100f, 40f));
        }

        private void BuildResultPanel(Action onRetry, Action onBack)
        {
            var overlay = CreateImage("ResultPanel", canvas.transform, new Color(0f, 0f, 0f, 0.68f),
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, true);
            resultPanel = overlay.gameObject;
            SetStretch(overlay.rectTransform);

            var card = CreateImage("ResultCard", resultPanel.transform, new Color(0.08f, 0.065f, 0.12f, 0.98f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(920f, 660f), true);

            CreateText("ResultTitle", card.transform, "试捏完成", 40, Color.white, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(60f, -36f),
                new Vector2(800f, 60f));

            resultScoreText = CreateText("ResultScore", card.transform, string.Empty, 50, new Color(1f, 0.86f, 0.35f, 1f),
                TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(60f, -110f), new Vector2(800f, 80f));

            resultDetailsText = CreateText("ResultDetails", card.transform, string.Empty, 24, new Color(0.88f, 0.9f, 0.96f, 1f),
                TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(60f, -210f), new Vector2(800f, 250f));

            resultPriceText = CreateText("ResultPrice", card.transform, string.Empty, 32, new Color(0.55f, 0.95f, 0.75f, 1f),
                TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(60f, -490f), new Vector2(800f, 60f));

            CreateButton("Retry", card.transform, "再来一次", new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(0f, 0f), new Vector2(60f, 40f), new Vector2(360f, 68f), onRetry, 26);
            CreateButton("Back", card.transform, "换配方", new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(0f, 0f), new Vector2(450f, 40f), new Vector2(360f, 68f), onBack, 26);
        }

        public void ShowConfig()
        {
            configPanel.SetActive(true);
            qtePanel.SetActive(false);
            resultPanel.SetActive(false);
        }

        public void ShowQte()
        {
            configPanel.SetActive(false);
            qtePanel.SetActive(true);
            resultPanel.SetActive(false);
            feedbackText.text = string.Empty;
        }

        public void ShowResult()
        {
            configPanel.SetActive(false);
            qtePanel.SetActive(false);
            resultPanel.SetActive(true);
        }

        public void SetRecipeTexts(string filling, string addon, string deco, string bag)
        {
            fillingText.text = filling;
            addonText.text = addon;
            decoText.text = deco;
            bagText.text = bag;
        }

        public void SetInfo(string info, string events)
        {
            infoText.text = info;
            eventsText.text = events;
        }

        public void SetEventName(string eventName)
        {
            eventNameText.text = eventName;
        }

        public void SetFeedback(string text, Color color)
        {
            feedbackText.text = text;
            feedbackText.color = color;
        }

        public void SetCombo(int combo, int bonus)
        {
            comboText.text = combo > 0 ? "连击 " + combo + "   连击加成 +" + bonus : string.Empty;
        }

        public void SetRecTime(float seconds)
        {
            recText.text = "● REC  " + seconds.ToString("0.0") + "s";
        }

        public void SetGaugeVisible(bool visible)
        {
            if (gaugeRoot != null) gaugeRoot.SetActive(visible);
        }

        public void SetHint(string hint)
        {
            if (gaugeHintText != null) gaugeHintText.text = hint;
        }

        public void SetGauge(float pressure, float low, float high, float perfectLow, float perfectHigh)
        {
            gaugeFill.fillAmount = Mathf.Clamp01(pressure / 100f);
            gaugeZone.rectTransform.anchorMin = new Vector2(Mathf.Clamp01(low / 100f), 0f);
            gaugeZone.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(high / 100f), 1f);
            gaugeZone.rectTransform.offsetMin = Vector2.zero;
            gaugeZone.rectTransform.offsetMax = Vector2.zero;
            gaugePerfect.rectTransform.anchorMin = new Vector2(Mathf.Clamp01(perfectLow / 100f), 0f);
            gaugePerfect.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(perfectHigh / 100f), 1f);
            gaugePerfect.rectTransform.offsetMin = Vector2.zero;
            gaugePerfect.rectTransform.offsetMax = Vector2.zero;
        }

        public void SetResult(string score, string details, string price)
        {
            resultScoreText.text = score;
            resultDetailsText.text = details;
            resultPriceText.text = price;
        }
    }
}
