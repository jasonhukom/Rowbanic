using System.Collections.Generic;
using Rowbanic.Core;
using Rowbanic.Persistence;
using Rowbanic.Story;
using UnityEngine;
using UnityEngine.UI;

namespace Rowbanic.UI
{
    /// <summary>
    /// Pixel-art main menu. All actions route through the existing game services.
    /// </summary>
    public sealed class MainMenuController : MonoBehaviour
    {
        private const string ThemeKey = "Rowbanic_Menu_Night";
        private const int SaveSlotCount = 3;

        private GameObject _mainPanel;
        private GameObject _chapterPanel;
        private GameObject _savesPanel;
        private GameObject _confirmPanel;
        private GameObject _aboutPanel;
        private SettingsPanelController _settingsPanel;
        private Image _background;
        private Image _themeToggle;
        private Button _continueButton;
        private bool _isNight;

        public void InitializeUi()
        {
            if (transform.Find("MainMenuCanvas") != null)
                return;

            _isNight = PlayerPrefs.GetInt(ThemeKey, 0) == 1;
            Canvas canvas = UiHelpers.CreateResponsiveCanvas("MainMenuCanvas");
            RectTransform root = UiHelpers.CreateRectTransform("MenuRoot", canvas.transform);
            UiHelpers.StretchFull(root);

            _background = CreateImage("MenuBackground", root, "Art/Environment/Backgrounds/env_bg_menu_day",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1920f, 1080f));
            _background.preserveAspect = false;

            BuildMainPanel(root);
            BuildSavesPanel(root);
            BuildChapterPanel(root);
            BuildAboutPanel(root);
            BuildConfirmPanel(root);

            _settingsPanel = gameObject.AddComponent<SettingsPanelController>();
            _settingsPanel.BuildDefaultUi(root, () => ShowMain());

            RefreshTheme();
            RefreshButtons();
            GameServices.Audio?.PlayBgm(AssetCatalog.Audio.BgmMainMenu);
        }

        private void BuildMainPanel(Transform parent)
        {
            _mainPanel = new GameObject("MainMenuPanel", typeof(RectTransform));
            _mainPanel.transform.SetParent(parent, false);
            RectTransform main = _mainPanel.GetComponent<RectTransform>();
            UiHelpers.StretchFull(main);

            CreateImage("TitleLogo", main, "Art/UI/Logo/ui_logo_title",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 310f), new Vector2(1540f, 436f));

            _continueButton = CreateMenuButton(main, "ContinueButton", "CONTINUE",
                "Art/UI/Labels/ui_label_continue_normal", "Art/UI/Labels/ui_label_continue_hover",
                "Art/UI/Labels/ui_label_continue_disabled", new Vector2(0f, 64f), () => LoadSlot(0));

            CreateMenuButton(main, "NewGameButton", "NEW GAME",
                "Art/UI/Labels/ui_label_newgame_normal", "Art/UI/Labels/ui_label_newgame_hover", null,
                new Vector2(0f, 168f), StartNewGame);

            CreateMenuButton(main, "SavesButton", "SAVES",
                "Art/UI/Labels/ui_label_saves_normal", "Art/UI/Labels/ui_label_saves_hover",
                "Art/UI/Labels/ui_label_saves_disabled", new Vector2(0f, -40f), OpenSaves);

            CreateMenuButton(main, "OptionsButton", "OPTIONS",
                "Art/UI/Labels/ui_label_options_normal", "Art/UI/Labels/ui_label_options_hover", null,
                new Vector2(0f, -144f), OpenSettings);

            CreateMenuButton(main, "QuitButton", "QUIT",
                "Art/UI/Labels/ui_label_quit_normal", "Art/UI/Labels/ui_label_quit_hover", null,
                new Vector2(0f, -248f), OpenQuitConfirmation);

            CreateImage("Character", main, "Art/Characters/char_rowbanic_menu",
                Vector2.zero, Vector2.zero, new Vector2(150f, 118f), new Vector2(128f, 128f));

            Image version = CreateImage("VersionPlate", main, "Art/UI/Panels/ui_version_plate",
                Vector2.zero, Vector2.zero, new Vector2(220f, 42f), new Vector2(380f, 72f));
            Text versionText = UiHelpers.CreateText("VersionText", version.rectTransform, "V0.1.0 ALPHA",
                28, TextAnchor.MiddleCenter, UiHelpers.AccentGold, FontStyle.Bold);
            UiHelpers.StretchFull(versionText.rectTransform);

            Button themeButton = CreateIconButton(main, "DayNightToggle",
                "Art/UI/Controls/ui_toggle_daynight_day", new Vector2(1f, 1f),
                new Vector2(-150f, -90f), new Vector2(220f, 112f), ToggleTheme);
            _themeToggle = themeButton.GetComponent<Image>();

            CreateIconButton(main, "AboutButton", "Art/UI/Icons/ui_icon_about_normal",
                new Vector2(1f, 0f), new Vector2(-92f, 92f), new Vector2(112f, 112f), OpenAbout);
        }

        private void BuildSavesPanel(Transform parent)
        {
            _savesPanel = CreateOverlayPanel(parent, "SavesPanel", "SELECT SAVE SLOT", new Vector2(960f, 700f));
            RectTransform panel = _savesPanel.GetComponent<RectTransform>();
            for (int i = 0; i < SaveSlotCount; i++)
            {
                int slot = i;
                bool exists = GameServices.SaveSystem != null && GameServices.SaveSystem.TryLoad(slot, out SaveData data);
                string title = exists ? $"SLOT {slot + 1}  •  CONTINUE" : $"SLOT {slot + 1}  •  EMPTY";
                Button button = UiHelpers.CreateButton("SaveSlot" + slot, panel, title,
                    () => { if (exists) LoadSlot(slot); else StartNewGameInSlot(slot); },
                    new Vector2(0f, 104f), 26);
                button.transform.localPosition = new Vector3(0f, 150f - (slot * 124f), 0f);
            }
            UiHelpers.CreateButton("ChapterSelectFromSaves", panel, "CHAPTER SELECT", OpenChapterSelect,
                new Vector2(420f, 72f), 26).transform.localPosition = new Vector3(0f, -205f, 0f);
            CreateOverlayBackButton(panel, "BackFromSaves", -292f, () => ShowMain());
            _savesPanel.SetActive(false);
        }

        private void BuildChapterPanel(Transform parent)
        {
            _chapterPanel = CreateOverlayPanel(parent, "ChapterSelectPanel", "SELECT CHAPTER", new Vector2(1000f, 760f));
            RectTransform panel = _chapterPanel.GetComponent<RectTransform>();
            int index = 0;
            if (GameServices.Story != null)
            {
                foreach (StoryChapterData chapter in GameServices.Story.Chapters)
                {
                    bool unlocked = GameServices.Story.IsChapterUnlocked(chapter);
                    bool completed = GameServices.Story.IsChapterCompleted(chapter.chapterId);
                    string chapterId = chapter.chapterId;
                    string status = completed ? "  •  CLEARED" : (unlocked ? string.Empty : "  •  LOCKED");
                    Button button = UiHelpers.CreateButton("Chapter_" + chapterId, panel,
                        chapter.title.ToUpperInvariant() + status,
                        () => GameServices.Bootstrapper?.StartChapter(chapterId),
                        new Vector2(0f, 92f), 25);
                    button.interactable = unlocked;
                    button.transform.localPosition = new Vector3(0f, 190f - index * 108f, 0f);
                    index++;
                }
            }
            CreateOverlayBackButton(panel, "BackFromChapters", -300f, ShowMain);
            _chapterPanel.SetActive(false);
        }

        private void BuildAboutPanel(Transform parent)
        {
            _aboutPanel = CreateOverlayPanel(parent, "AboutPanel", "ABOUT ROWBANIC", new Vector2(900f, 560f));
            RectTransform panel = _aboutPanel.GetComponent<RectTransform>();
            Text about = UiHelpers.CreateText("AboutText", panel,
                "A story-driven adventure.
Explore the world, meet its characters, and shape the journey.",
                30, TextAnchor.MiddleCenter, UiHelpers.TextPrimary);
            about.rectTransform.sizeDelta = new Vector2(720f, 180f);
            about.rectTransform.anchoredPosition = new Vector2(0f, 30f);
            CreateOverlayBackButton(panel, "BackFromAbout", -180f, ShowMain);
            _aboutPanel.SetActive(false);
        }

        private void BuildConfirmPanel(Transform parent)
        {
            _confirmPanel = CreateOverlayPanel(parent, "ConfirmPanel", "ARE YOU SURE?", new Vector2(760f, 420f));
            RectTransform panel = _confirmPanel.GetComponent<RectTransform>();
            Text prompt = UiHelpers.CreateText("ConfirmPrompt", panel, "Start a new story?", 30,
                TextAnchor.MiddleCenter, UiHelpers.TextPrimary);
            prompt.rectTransform.sizeDelta = new Vector2(620f, 70f);
            prompt.rectTransform.anchoredPosition = new Vector2(0f, 80f);
            UiHelpers.CreateButton("ConfirmYes", panel, "YES", ConfirmPendingAction,
                new Vector2(260f, 76f), 28).transform.localPosition = new Vector3(-150f, -60f, 0f);
            UiHelpers.CreateButton("ConfirmNo", panel, "NO", () => _confirmPanel.SetActive(false),
                new Vector2(260f, 76f), 28).transform.localPosition = new Vector3(150f, -60f, 0f);
            _confirmPanel.SetActive(false);
        }

        private System.Action _pendingConfirm;

        private void StartNewGame()
        {
            if (GameServices.SaveSystem != null && GameServices.SaveSystem.HasSave(0))
                AskConfirmation("Start a new story and replace Slot 1?", () => StartNewGameInSlot(0));
            else
                StartNewGameInSlot(0);
        }

        private void StartNewGameInSlot(int slot)
        {
            _confirmPanel?.SetActive(false);
            GameServices.Bootstrapper?.StartNewStory(slot);
        }

        private void LoadSlot(int slot)
        {
            if (GameServices.Bootstrapper != null && GameServices.Bootstrapper.ContinueStory(slot))
                return;
            RefreshButtons();
        }

        private void OpenSaves()
        {
            HideAllPanels();
            _savesPanel.SetActive(true);
        }

        private void OpenChapterSelect()
        {
            HideAllPanels();
            _chapterPanel.SetActive(true);
        }

        private void OpenSettings()
        {
            HideAllPanels();
            _settingsPanel?.Open();
        }

        private void OpenAbout()
        {
            HideAllPanels();
            _aboutPanel.SetActive(true);
        }

        private void OpenQuitConfirmation()
        {
            AskConfirmation("Quit Rowbanic?", QuitApplication);
        }

        private void AskConfirmation(string message, System.Action action)
        {
            _pendingConfirm = action;
            Text prompt = _confirmPanel.GetComponentInChildren<Text>();
            if (prompt != null) prompt.text = message;
            _confirmPanel.SetActive(true);
        }

        private void ConfirmPendingAction()
        {
            System.Action action = _pendingConfirm;
            _pendingConfirm = null;
            _confirmPanel.SetActive(false);
            action?.Invoke();
        }

        private void ToggleTheme()
        {
            _isNight = !_isNight;
            PlayerPrefs.SetInt(ThemeKey, _isNight ? 1 : 0);
            PlayerPrefs.Save();
            RefreshTheme();
        }

        private void RefreshTheme()
        {
            Sprite background = Resources.Load<Sprite>(_isNight
                ? "Art/Environment/Backgrounds/env_bg_menu_night"
                : "Art/Environment/Backgrounds/env_bg_menu_day");
            if (_background != null && background != null) _background.sprite = background;

            Sprite toggle = Resources.Load<Sprite>(_isNight
                ? "Art/UI/Controls/ui_toggle_daynight_night"
                : "Art/UI/Controls/ui_toggle_daynight_day");
            if (_themeToggle != null && toggle != null) _themeToggle.sprite = toggle;
        }

        private void RefreshButtons()
        {
            if (_continueButton != null)
                _continueButton.interactable = GameServices.SaveSystem != null && GameServices.SaveSystem.HasSave(0);
        }

        private void ShowMain()
        {
            HideAllPanels();
            _mainPanel?.SetActive(true);
            RefreshButtons();
        }

        private void HideAllPanels()
        {
            _mainPanel?.SetActive(false);
            _chapterPanel?.SetActive(false);
            _savesPanel?.SetActive(false);
            _aboutPanel?.SetActive(false);
            _confirmPanel?.SetActive(false);
            if (_settingsPanel != null && _settingsPanel.IsOpen) _settingsPanel.Close();
        }

        private static Image CreateImage(string name, Transform parent, string resource,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size)
        {
            RectTransform rect = UiHelpers.CreateRectTransform(name, parent);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = Resources.Load<Sprite>(resource);
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        private static Button CreateMenuButton(Transform parent, string name, string fallbackLabel,
            string normalLabelKey, string hoverLabelKey, string disabledLabelKey,
            Vector2 position, UnityEngine.Events.UnityAction onClick)
        {
            RectTransform rect = UiHelpers.CreateRectTransform(name, parent);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(1024f, 176f);

            Image background = rect.gameObject.AddComponent<Image>();
            background.sprite = Resources.Load<Sprite>("Art/UI/Buttons/ui_button_normal");
            background.type = Image.Type.Sliced;

            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState
            {
                highlightedSprite = Resources.Load<Sprite>("Art/UI/Buttons/ui_button_hover"),
                pressedSprite = Resources.Load<Sprite>("Art/UI/Buttons/ui_button_pressed"),
                disabledSprite = Resources.Load<Sprite>("Art/UI/Buttons/ui_button_disabled")
            };
            button.interactable = onClick != null;
            if (onClick != null)
                button.onClick.AddListener(() =>
                {
                    GameServices.Audio?.PlaySfx(AssetCatalog.Audio.SfxUiClick);
                    onClick.Invoke();
                });

            Image label = new GameObject("Label", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            label.transform.SetParent(rect, false);
            label.sprite = Resources.Load<Sprite>(normalLabelKey);
            label.preserveAspect = true;
            label.raycastTarget = false;
            RectTransform labelRect = label.rectTransform;
            labelRect.anchorMin = labelRect.anchorMax = new Vector2(0.5f, 0.5f);
            labelRect.sizeDelta = new Vector2(720f, 112f);

            EventTriggerRelay relay = rect.gameObject.AddComponent<EventTriggerRelay>();
            relay.Configure(button, label, normalLabelKey, hoverLabelKey, disabledLabelKey, fallbackLabel);
            return button;
        }

        private static Button CreateIconButton(Transform parent, string name, string spriteKey,
            Vector2 anchor, Vector2 position, Vector2 size, UnityEngine.Events.UnityAction action)
        {
            RectTransform rect = UiHelpers.CreateRectTransform(name, parent);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = Resources.Load<Sprite>(spriteKey);
            image.preserveAspect = true;
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            return button;
        }

        private static GameObject CreateOverlayPanel(Transform parent, string name, string heading, Vector2 size)
        {
            Image panel = CreateImage(name, parent, "Art/UI/Panels/ui_panel_large",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
            panel.type = Image.Type.Sliced;
            panel.raycastTarget = true;
            Text title = UiHelpers.CreateText("Heading", panel.transform, heading, 42,
                TextAnchor.MiddleCenter, UiHelpers.AccentGold, FontStyle.Bold);
            title.rectTransform.sizeDelta = new Vector2(size.x - 120f, 80f);
            title.rectTransform.anchoredPosition = new Vector2(0f, size.y * 0.34f);
            return panel.gameObject;
        }

        private static void CreateOverlayBackButton(Transform parent, string name, float y, UnityEngine.Events.UnityAction action)
        {
            UiHelpers.CreateButton(name, parent, "BACK", action, new Vector2(420f, 76f), 28)
                .transform.localPosition = new Vector3(0f, y, 0f);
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

    /// <summary>Swaps pixel label artwork to match the button's actual interaction state.</summary>
    public sealed class EventTriggerRelay : MonoBehaviour, UnityEngine.EventSystems.IPointerEnterHandler,
        UnityEngine.EventSystems.IPointerExitHandler, UnityEngine.EventSystems.IPointerDownHandler,
        UnityEngine.EventSystems.IPointerUpHandler
    {
        private Image _label;
        private Button _button;
        private string _normal;
        private string _hover;
        private string _disabled;\n        private string _pressed;

        public void Configure(Button button, Image label, string normal, string hover, string disabled, string fallback)
        {
            _button = button;
            _label = label;
            _normal = normal;
            _hover = hover;
            _disabled = disabled;\n            _pressed = normal.Replace("_normal", "_pressed");
            if (_label != null && _label.sprite == null)
            {
                Text text = new GameObject("FallbackText", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
                text.transform.SetParent(_label.transform.parent, false);
                text.font = AssetCatalog.LoadUiFont();
                text.text = fallback;
                text.alignment = TextAnchor.MiddleCenter;
                text.color = UiHelpers.AccentGold;
                text.fontSize = 44;
                text.rectTransform.anchorMin = Vector2.zero;
                text.rectTransform.anchorMax = Vector2.one;
                text.rectTransform.offsetMin = Vector2.zero;
                text.rectTransform.offsetMax = Vector2.zero;
            }
            Refresh();
        }

        public void OnPointerEnter(UnityEngine.EventSystems.PointerEventData eventData) => Set(_hover);
        public void OnPointerExit(UnityEngine.EventSystems.PointerEventData eventData) => Refresh();
        public void OnPointerDown(UnityEngine.EventSystems.PointerEventData eventData) { }
        public void OnPointerUp(UnityEngine.EventSystems.PointerEventData eventData) => Refresh();

        private void Refresh() => Set(_button != null && !_button.interactable && !string.IsNullOrEmpty(_disabled) ? _disabled : _normal);
        private void Set(string key)
        {
            if (_label == null || string.IsNullOrEmpty(key)) return;
            Sprite sprite = Resources.Load<Sprite>(key);
            if (sprite != null) _label.sprite = sprite;
        }
    }
}
