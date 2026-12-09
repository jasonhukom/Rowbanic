using Rowbanic.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Rowbanic.UI
{
    /// <summary>
    /// Shared UGUI creation helpers so Menu, HUD, Dialogue, Pause, and Mobile Overlay share consistent styling.
    /// </summary>
    public static class UiHelpers
    {
        public static readonly Color AccentGold = new Color(0.92f, 0.75f, 0.34f, 1f);
        public static readonly Color PanelDark = new Color(0.08f, 0.11f, 0.17f, 0.92f);
        public static readonly Color ButtonNormal = new Color(0.16f, 0.22f, 0.34f, 0.96f);
        public static readonly Color ButtonHover = new Color(0.24f, 0.33f, 0.49f, 1f);
        public static readonly Color TextPrimary = new Color(0.95f, 0.96f, 0.99f, 1f);
        public static readonly Color TextMuted = new Color(0.72f, 0.78f, 0.88f, 1f);

        public static void EnsureEventSystem()
        {
            EventSystem existing = Object.FindFirstObjectByType<EventSystem>();
            if (existing != null)
            {
                if (existing.GetComponent<BaseInputModule>() == null)
                {
                    InputSystemUIInputModule added = existing.gameObject.AddComponent<InputSystemUIInputModule>();
                    added.AssignDefaultActions();
                }
                return;
            }

            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            InputSystemUIInputModule uiModule = go.AddComponent<InputSystemUIInputModule>();
            uiModule.AssignDefaultActions();
        }

        public static Canvas CreateResponsiveCanvas(string name, int sortingOrder = 0)
        {
            EnsureEventSystem();

            var go = new GameObject(name);
            Canvas canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            CanvasScaler scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static RectTransform CreateSafeAreaRoot(Transform parent, string name = "SafeAreaRoot")
        {
            RectTransform rect = CreateRectTransform(name, parent);
            StretchFull(rect);
            rect.gameObject.AddComponent<SafeAreaFitter>();
            return rect;
        }

        public static RectTransform CreateRectTransform(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        public static void StretchFull(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        public static Image CreatePanel(
            string name,
            Transform parent,
            Color? tint = null,
            bool useFrameSprite = true)
        {
            RectTransform rect = CreateRectTransform(name, parent);
            Image image = rect.gameObject.AddComponent<Image>();
            if (useFrameSprite)
            {
                Sprite frame = AssetCatalog.LoadSprite(AssetCatalog.Sprites.UiPanelFrame);
                image.sprite = frame;
                image.type = Image.Type.Sliced;
            }
            image.color = tint ?? PanelDark;
            return image;
        }

        public static Text CreateText(
            string name,
            Transform parent,
            string content,
            int fontSize = 28,
            TextAnchor alignment = TextAnchor.MiddleLeft,
            Color? color = null,
            FontStyle style = FontStyle.Normal)
        {
            RectTransform rect = CreateRectTransform(name, parent);
            Text text = rect.gameObject.AddComponent<Text>();
            text.font = AssetCatalog.LoadUiFont();
            text.text = content;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = color ?? TextPrimary;
            text.fontStyle = style;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        public static Button CreateButton(
            string name,
            Transform parent,
            string label,
            UnityEngine.Events.UnityAction onClick,
            Vector2? size = null,
            int fontSize = 28)
        {
            RectTransform rect = CreateRectTransform(name, parent);
            if (size.HasValue)
                rect.sizeDelta = size.Value;

            Image bg = rect.gameObject.AddComponent<Image>();
            bg.color = ButtonNormal;

            Button button = rect.gameObject.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = ButtonNormal;
            colors.highlightedColor = ButtonHover;
            colors.pressedColor = AccentGold;
            colors.selectedColor = ButtonHover;
            colors.disabledColor = new Color(0.15f, 0.17f, 0.22f, 0.45f);
            button.colors = colors;

            if (onClick != null)
            {
                button.onClick.AddListener(() =>
                {
                    GameServices.Audio?.PlaySfx(AssetCatalog.Audio.SfxUiClick);
                    onClick.Invoke();
                });
            }

            Text txt = CreateText("Label", rect, label, fontSize, TextAnchor.MiddleCenter, TextPrimary, FontStyle.Bold);
            StretchFull(txt.rectTransform);
            txt.raycastTarget = false;

            return button;
        }

        public static Slider CreateSlider(string name, Transform parent, float min, float max, float initialValue)
        {
            RectTransform root = CreateRectTransform(name, parent);
            root.sizeDelta = new Vector2(360f, 36f);

            Image bg = CreatePanel("Background", root, new Color(0.08f, 0.1f, 0.14f, 1f), useFrameSprite: false);
            StretchFull(bg.rectTransform);

            RectTransform fillArea = CreateRectTransform("Fill Area", root);
            StretchFull(fillArea);
            fillArea.offsetMin = new Vector2(6f, 6f);
            fillArea.offsetMax = new Vector2(-6f, -6f);

            Image fill = CreatePanel("Fill", fillArea, AccentGold, useFrameSprite: false);
            StretchFull(fill.rectTransform);

            RectTransform handleArea = CreateRectTransform("Handle Slide Area", root);
            StretchFull(handleArea);
            handleArea.offsetMin = new Vector2(10f, 0f);
            handleArea.offsetMax = new Vector2(-10f, 0f);

            Image handle = CreatePanel("Handle", handleArea, TextPrimary, useFrameSprite: false);
            handle.rectTransform.sizeDelta = new Vector2(24f, 36f);

            Slider slider = root.gameObject.AddComponent<Slider>();
            slider.minValue = min;
            slider.maxValue = max;
            slider.value = initialValue;
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;

            return slider;
        }
    }
}
