using Rowbanic.Core;
using Rowbanic.Story;
using UnityEngine;
using UnityEngine.UI;

namespace Rowbanic.UI
{
    /// <summary>
    /// Controls the Main Menu UI (Continue, New Story, Chapter Select, Settings, and PC Quit).
    /// Auto-builds clean responsive UGUI elements when Inspector references are not overridden.
    /// </summary>
    public sealed class MainMenuController : MonoBehaviour
    {
        private GameObject _mainPanel;
        private GameObject _chapterSelectPanel;
        private SettingsPanelController _settingsPanel;
        private Button _continueButton;
        private Text _platformBadgeText;

        public void InitializeUi()
        {
            Canvas canvas = UiHelpers.CreateResponsiveCanvas("MainMenuCanvas");
            RectTransform safeArea = UiHelpers.CreateSafeAreaRoot(canvas.transform);

            Image backdrop = UiHelpers.CreatePanel(
                "Backdrop",
                safeArea,
                new Color(0.05f, 0.08f, 0.14f, 1f),
                useFrameSprite: false);
            UiHelpers.StretchFull(backdrop.rectTransform);

            BuildMainPanel(safeArea);
            BuildChapterSelectPanel(safeArea);

            _settingsPanel = gameObject.AddComponent<SettingsPanelController>();
            _settingsPanel.BuildDefaultUi(safeArea, () =>
            {
                if (_mainPanel != null) _mainPanel.SetActive(true);
            });

            RefreshButtons();
            GameServices.Audio?.PlayBgm(AssetCatalog.Audio.BgmMainMenu);
        }

        private void BuildMainPanel(Transform parent)
        {
            Image panel = UiHelpers.CreatePanel("MainMenuPanel", parent, new Color(0.07f, 0.1f, 0.16f, 0.9f));
            RectTransform rect = panel.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(720f, 760f);
            _mainPanel = panel.gameObject;

            VerticalLayoutGroup layout = _mainPanel.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(48, 48, 36, 36);
            layout.spacing = 20f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            // Placeholder Logo Banner
            RectTransform logoRect = UiHelpers.CreateRectTransform("LogoBanner", rect);
            logoRect.sizeDelta = new Vector2(0f, 140f);
            Image logoImg = logoRect.gameObject.AddComponent<Image>();
            logoImg.sprite = AssetCatalog.LoadSprite(AssetCatalog.Sprites.UiLogo);
            logoImg.preserveAspect = true;

            Text subtitle = UiHelpers.CreateText(
                "Subtitle",
                rect,
                "STORY MODE",
                26,
                TextAnchor.MiddleCenter,
                UiHelpers.AccentGold,
                FontStyle.Bold);
            subtitle.rectTransform.sizeDelta = new Vector2(0f, 38f);

            _continueButton = UiHelpers.CreateButton(
                "ContinueButton",
                rect,
                "Continue Story",
                () => GameServices.Bootstrapper?.ContinueStory(0),
                new Vector2(0f, 68f));

            UiHelpers.CreateButton(
                "NewStoryButton",
                rect,
                "New Story",
                () => GameServices.Bootstrapper?.StartNewStory(0),
                new Vector2(0f, 68f));

            UiHelpers.CreateButton(
                "ChapterSelectButton",
                rect,
                "Chapters",
                OpenChapterSelect,
                new Vector2(0f, 68f));

            UiHelpers.CreateButton(
                "SettingsButton",
                rect,
                "Settings",
                OpenSettings,
                new Vector2(0f, 68f));

            if (GameServices.Platform == null || GameServices.Platform.CurrentPlatform == PlatformFamily.Desktop)
            {
                UiHelpers.CreateButton(
                    "QuitButton",
                    rect,
                    "Quit Game",
                    QuitApplication,
                    new Vector2(0f, 64f));
            }

            string platformLabel = GameServices.Platform != null
                ? $"Platform: {GameServices.Platform.CurrentPlatform}  |  Input: {(GameServices.Platform.ShouldShowTouchControls ? "Touch + Controller" : "Keyboard / Mouse / Gamepad")}"
                : "Rowbanic Template";

            _platformBadgeText = UiHelpers.CreateText(
                "PlatformBadge",
                rect,
                platformLabel,
                20,
                TextAnchor.MiddleCenter,
                UiHelpers.TextMuted);
            _platformBadgeText.rectTransform.sizeDelta = new Vector2(0f, 34f);
        }

        private void BuildChapterSelectPanel(Transform parent)
        {
            Image panel = UiHelpers.CreatePanel("ChapterSelectPanel", parent, new Color(0.06f, 0.09f, 0.15f, 0.96f));
            RectTransform rect = panel.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(780f, 620f);
            _chapterSelectPanel = panel.gameObject;

            VerticalLayoutGroup layout = _chapterSelectPanel.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(40, 40, 32, 32);
            layout.spacing = 18f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            Text header = UiHelpers.CreateText(
                "Header",
                rect,
                "SELECT CHAPTER",
                36,
                TextAnchor.MiddleCenter,
                UiHelpers.AccentGold,
                FontStyle.Bold);
            header.rectTransform.sizeDelta = new Vector2(0f, 52f);

            if (GameServices.Story != null)
            {
                foreach (StoryChapterData chapter in GameServices.Story.Chapters)
                {
                    bool unlocked = GameServices.Story.IsChapterUnlocked(chapter);
                    bool completed = GameServices.Story.IsChapterCompleted(chapter.chapterId);
                    string statusTag = completed ? " [Cleared]" : (unlocked ? string.Empty : " [Locked]");

                    string targetId = chapter.chapterId;
                    Button btn = UiHelpers.CreateButton(
                        "Chapter_" + chapter.chapterId,
                        rect,
                        $"{chapter.title}{statusTag}",
                        () => GameServices.Bootstrapper?.StartChapter(targetId),
                        new Vector2(0f, 74f),
                        25);
                    btn.interactable = unlocked;
                }
            }

            UiHelpers.CreateButton(
                "BackFromChaptersButton",
                rect,
                "Back",
                () =>
                {
                    _chapterSelectPanel.SetActive(false);
                    _mainPanel.SetActive(true);
                },
                new Vector2(0f, 64f));

            _chapterSelectPanel.SetActive(false);
        }

        private void RefreshButtons()
        {
            if (_continueButton != null)
                _continueButton.interactable = GameServices.SaveSystem != null && GameServices.SaveSystem.HasSave(0);
        }

        private void OpenChapterSelect()
        {
            if (_mainPanel != null) _mainPanel.SetActive(false);
            if (_chapterSelectPanel != null) _chapterSelectPanel.SetActive(true);
        }

        private void OpenSettings()
        {
            if (_mainPanel != null) _mainPanel.SetActive(false);
            _settingsPanel?.Open();
        }

        private static void QuitApplication()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
