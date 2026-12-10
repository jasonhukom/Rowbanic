using System;
using System.Collections.Generic;
using Rowbanic.Core;
using Rowbanic.Gameplay;
using Rowbanic.Persistence;
using Rowbanic.Story;
using UnityEngine;
using UnityEngine.EventSystems;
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
        private RectTransform _chapterListRoot;
        private GameObject _savesPanel;
        private GameObject _confirmPanel;
        private GameObject _aboutPanel;
        private SettingsPanelController _settingsPanel;
        private Image _background;
        private AnimatedMenuBackground _animatedBackground;
        private Image _themeToggle;
        private Image _characterImage;
        private Text _characterChoiceLabel;
        private Button _characterChoiceButton;
        private GameObject _characterOptionsPanel;
        private Button[] _characterOptionButtons;
        private Button _continueButton;
        private MenuLabelRelay _continueRelay;
        private readonly Button[] _saveSlotButtons = new Button[SaveSlotCount];
        private readonly Text[] _saveSlotLabels = new Text[SaveSlotCount];
        private readonly List<Button> _chapterButtons = new List<Button>();
        private bool _isNight;
        private Action _pendingConfirm;

        public void InitializeUi()
        {
            if (transform.Find("MainMenuCanvas") != null)
                return;

            _isNight = PlayerPrefs.GetInt(ThemeKey, 0) == 1;
            Canvas canvas = UiHelpers.CreateResponsiveCanvas("MainMenuCanvas");

            RectTransform bgRoot = UiHelpers.CreateRectTransform("BackgroundRoot", canvas.transform);
            UiHelpers.StretchFull(bgRoot);

            _background = CreateImage(
                "MenuBackground",
                bgRoot,
                "Art/Environment/Backgrounds/env_bg_menu_day",
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero);
            UiHelpers.StretchFull(_background.rectTransform);
            _background.preserveAspect = false;

            _animatedBackground = bgRoot.gameObject.AddComponent<AnimatedMenuBackground>();
            _animatedBackground.Initialize(bgRoot, _background, _isNight);

            RectTransform safeRoot = UiHelpers.CreateSafeAreaRoot(canvas.transform, "MenuRoot");

            BuildMainPanel(safeRoot);
            BuildSavesPanel(safeRoot);
            BuildChapterPanel(safeRoot);
            BuildAboutPanel(safeRoot);
            BuildConfirmPanel(safeRoot);

            _settingsPanel = gameObject.AddComponent<SettingsPanelController>();
            _settingsPanel.BuildDefaultUi(safeRoot, ShowMain);

            RefreshTheme();
            RefreshButtons();
            GameServices.Audio?.PlayBgm(AssetCatalog.Audio.BgmMainMenu);
        }

        private void OnEnable()
        {
            if (GameServices.Input != null)
                GameServices.Input.OnCancelPressed += HandleCancelPressed;
        }

        private void OnDisable()
        {
            if (GameServices.Input != null)
                GameServices.Input.OnCancelPressed -= HandleCancelPressed;
        }

        private void HandleCancelPressed()
        {
            if (_confirmPanel != null && _confirmPanel.activeSelf)
            {
                _confirmPanel.SetActive(false);
                _pendingConfirm = null;
                return;
            }

            if (_characterOptionsPanel != null && _characterOptionsPanel.activeSelf)
            {
                CloseCharacterOptions();
                return;
            }

            if ((_savesPanel != null && _savesPanel.activeSelf) ||
                (_chapterPanel != null && _chapterPanel.activeSelf) ||
                (_aboutPanel != null && _aboutPanel.activeSelf) ||
                (_settingsPanel != null && _settingsPanel.IsOpen))
            {
                ShowMain();
            }
        }

        private void BuildMainPanel(Transform parent)
        {
            _mainPanel = new GameObject("MainMenuPanel", typeof(RectTransform));
            _mainPanel.transform.SetParent(parent, false);
            RectTransform main = _mainPanel.GetComponent<RectTransform>();
            UiHelpers.StretchFull(main);

            CreateImage(
                "TitleLogo",
                main,
                "Art/UI/Logo/ui_logo_title",
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, 348f),
                new Vector2(1016f, 288f));

            CreateMenuButton(
                main,
                "NewGameButton",
                "NEW GAME",
                "Art/UI/Labels/ui_label_newgame_normal",
                "Art/UI/Labels/ui_label_newgame_hover",
                null,
                new Vector2(0f, 136f),
                StartNewGame);

            _continueButton = CreateMenuButton(
                main,
                "ContinueButton",
                "CONTINUE",
                "Art/UI/Labels/ui_label_continue_normal",
                "Art/UI/Labels/ui_label_continue_hover",
                "Art/UI/Labels/ui_label_continue_disabled",
                new Vector2(0f, 32f),
                ContinueLatestSave);
            _continueRelay = _continueButton.GetComponent<MenuLabelRelay>();

            CreateMenuButton(
                main,
                "SavesButton",
                "SAVES",
                "Art/UI/Labels/ui_label_saves_normal",
                "Art/UI/Labels/ui_label_saves_hover",
                "Art/UI/Labels/ui_label_saves_disabled",
                new Vector2(0f, -72f),
                OpenSaves);

            CreateMenuButton(
                main,
                "OptionsButton",
                "OPTIONS",
                "Art/UI/Labels/ui_label_options_normal",
                "Art/UI/Labels/ui_label_options_hover",
                null,
                new Vector2(0f, -176f),
                OpenSettings);

            CreateMenuButton(
                main,
                "QuitButton",
                "QUIT",
                "Art/UI/Labels/ui_label_quit_normal",
                "Art/UI/Labels/ui_label_quit_hover",
                null,
                new Vector2(0f, -280f),
                OpenQuitConfirmation);

            _characterImage = CreateImage(
                "Character",
                main,
                "Art/Characters/char_rowbanic_menu",
                Vector2.zero,
                Vector2.zero,
                new Vector2(264f, 260f),
                new Vector2(128f, 128f));

            BuildCharacterPicker(main);

            Image version = CreateImage(
                "VersionPlate",
                main,
                "Art/UI/Panels/ui_version_plate",
                Vector2.zero,
                Vector2.zero,
                new Vector2(220f, 62f),
                new Vector2(384f, 64f));
            Text versionText = UiHelpers.CreateText(
                "VersionText",
                version.rectTransform,
                "V0.1.0 ALPHA",
                26,
                TextAnchor.MiddleCenter,
                UiHelpers.AccentGold,
                FontStyle.Bold);
            UiHelpers.StretchFull(versionText.rectTransform);

            Button themeButton = CreateIconButton(
                main,
                "DayNightToggle",
                "Art/UI/Controls/ui_toggle_daynight_day",
                null,
                null,
                new Vector2(1f, 1f),
                new Vector2(-148f, -88f),
                new Vector2(224f, 112f),
                ToggleTheme);
            _themeToggle = themeButton.GetComponent<Image>();

            CreateIconButton(
                main,
                "AboutButton",
                "Art/UI/Icons/ui_icon_about_normal",
                "Art/UI/Icons/ui_icon_about_hover",
                "Art/UI/Icons/ui_icon_about_pressed",
                new Vector2(1f, 0f),
                new Vector2(-92f, 92f),
                new Vector2(112f, 112f),
                OpenAbout);
        }

        private void BuildSavesPanel(Transform parent)
        {
            _savesPanel = CreateOverlayPanel(parent, "SavesPanel", "SELECT SAVE SLOT", new Vector2(960f, 700f));
            RectTransform panel = _savesPanel.GetComponent<RectTransform>();
            Sprite slotNormal = Resources.Load<Sprite>("Art/UI/Panels/ui_save_slot_normal");
            Sprite slotHover = Resources.Load<Sprite>("Art/UI/Panels/ui_save_slot_hover");
            Sprite slotPressed = Resources.Load<Sprite>("Art/UI/Panels/ui_save_slot_selected");

            for (int i = 0; i < SaveSlotCount; i++)
            {
                int slot = i;
                Button button = CreatePixelPanelButton(
                    "SaveSlot" + slot,
                    panel,
                    string.Empty,
                    () => OnSaveSlotClicked(slot),
                    new Vector2(640f, 92f),
                    24,
                    slotNormal,
                    slotHover,
                    slotPressed);
                button.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 132f - (slot * 108f));
                _saveSlotButtons[i] = button;
                _saveSlotLabels[i] = button.GetComponentInChildren<Text>();
            }

            Button chapterBtn = CreatePixelPanelButton(
                "ChapterSelectFromSaves",
                panel,
                "CHAPTER SELECT",
                OpenChapterSelect,
                new Vector2(420f, 72f),
                26);
            chapterBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -196f);

            CreateOverlayBackButton(panel, "BackFromSaves", -286f, ShowMain);
            RefreshSaveSlots();
            _savesPanel.SetActive(false);
        }

        private void BuildCharacterPicker(Transform parent)
        {
            Text heading = UiHelpers.CreateText(
                "CharacterStyleHeading",
                parent,
                "CHOOSE YOUR STYLE",
                23,
                TextAnchor.MiddleCenter,
                UiHelpers.AccentGold,
                FontStyle.Bold);
            heading.rectTransform.anchorMin = heading.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            heading.rectTransform.anchoredPosition = new Vector2(520f, 270f);
            heading.rectTransform.sizeDelta = new Vector2(360f, 40f);

            _characterChoiceButton = UiHelpers.CreateButton(
                "CharacterStyleDropdown",
                parent,
                string.Empty,
                ToggleCharacterOptions,
                new Vector2(360f, 68f),
                25);
            RectTransform choiceRect = _characterChoiceButton.GetComponent<RectTransform>();
            choiceRect.anchorMin = choiceRect.anchorMax = new Vector2(0.5f, 0.5f);
            choiceRect.anchoredPosition = new Vector2(520f, 218f);

            _characterChoiceLabel = _characterChoiceButton.GetComponentInChildren<Text>();
            if (_characterChoiceLabel != null)
            {
                _characterChoiceLabel.text = string.Empty;
                _characterChoiceLabel.color = UiHelpers.TextPrimary;
                _characterChoiceLabel.fontSize = 25;
                _characterChoiceLabel.alignment = TextAnchor.MiddleCenter;
            }

            RectTransform optionsRect = UiHelpers.CreateRectTransform("CharacterStyleOptions", parent);
            optionsRect.anchorMin = optionsRect.anchorMax = new Vector2(0.5f, 0.5f);
            optionsRect.anchoredPosition = new Vector2(520f, 58f);
            optionsRect.sizeDelta = new Vector2(360f, 188f);
            Image optionsBackground = optionsRect.gameObject.AddComponent<Image>();
            optionsBackground.color = UiHelpers.PanelDark;
            _characterOptionsPanel = optionsRect.gameObject;

            _characterOptionButtons = new Button[3];
            CreateCharacterOption(optionsRect, 0, RowbanicCharacterVariant.Default, 58f);
            CreateCharacterOption(optionsRect, 1, RowbanicCharacterVariant.Minecraft, 0f);
            CreateCharacterOption(optionsRect, 2, RowbanicCharacterVariant.Roblox, -58f);

            RefreshCharacterPicker();
            _characterOptionsPanel.SetActive(false);
        }

        private void CreateCharacterOption(RectTransform parent, int index, RowbanicCharacterVariant variant, float y)
        {
            Button option = UiHelpers.CreateButton(
                "CharacterStyleOption_" + variant,
                parent,
                RowbanicCharacterSelection.DisplayName(variant),
                () => SelectCharacter(variant),
                new Vector2(340f, 52f),
                23);
            RectTransform rect = option.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(0f, y);
            _characterOptionButtons[index] = option;
        }

        private void ToggleCharacterOptions()
        {
            if (_characterOptionsPanel == null)
                return;

            bool open = !_characterOptionsPanel.activeSelf;
            _characterOptionsPanel.SetActive(open);
            if (open && _characterOptionButtons != null && _characterOptionButtons.Length > 0 &&
                EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(_characterOptionButtons[0].gameObject);
            }
        }

        private void SelectCharacter(RowbanicCharacterVariant variant)
        {
            RowbanicCharacterSelection.Select(variant);
            RefreshCharacterPicker();
            CloseCharacterOptions();
        }

        private void RefreshCharacterPicker()
        {
            if (_characterChoiceLabel != null)
                _characterChoiceLabel.text = RowbanicCharacterSelection.DisplayName(RowbanicCharacterSelection.Current) + "   ▼";

            if (_characterImage != null)
            {
                RowbanicSpriteAnimator animator = _characterImage.GetComponent<RowbanicSpriteAnimator>();
                if (animator == null)
                    animator = _characterImage.gameObject.AddComponent<RowbanicSpriteAnimator>();

                if (RowbanicCharacterSelection.UsesAnimatedSheet)
                {
                    animator.enabled = true;
                    animator.Configure(null, _characterImage, 100f, enableAutoBlink: true, unscaledTime: true);
                    animator.Play("idle", 6f, loop: true);
                }
                else
                {
                    animator.enabled = false;
                    Sprite sprite = RowbanicCharacterSelection.LoadCurrentSprite();
                    if (sprite != null)
                        _characterImage.sprite = sprite;
                }
            }
        }

        private void CloseCharacterOptions()
        {
            if (_characterOptionsPanel != null)
                _characterOptionsPanel.SetActive(false);

            if (_characterChoiceButton != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(_characterChoiceButton.gameObject);
        }

        private void BuildChapterPanel(Transform parent)
        {
            _chapterPanel = CreateOverlayPanel(parent, "ChapterSelectPanel", "SELECT CHAPTER", new Vector2(1000f, 760f));
            RectTransform panel = _chapterPanel.GetComponent<RectTransform>();

            _chapterListRoot = UiHelpers.CreateRectTransform("ChapterList", panel);
            _chapterListRoot.anchorMin = new Vector2(0.5f, 0.5f);
            _chapterListRoot.anchorMax = new Vector2(0.5f, 0.5f);
            _chapterListRoot.anchoredPosition = new Vector2(0f, 10f);
            _chapterListRoot.sizeDelta = new Vector2(820f, 430f);

            VerticalLayoutGroup layout = _chapterListRoot.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 18f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            CreateOverlayBackButton(panel, "BackFromChapters", -300f, ShowMain);
            RefreshChapterButtons();
            _chapterPanel.SetActive(false);
        }

        private void BuildAboutPanel(Transform parent)
        {
            _aboutPanel = CreateOverlayPanel(parent, "AboutPanel", "ABOUT ROWBANIC", new Vector2(900f, 560f));
            RectTransform panel = _aboutPanel.GetComponent<RectTransform>();
            Text about = UiHelpers.CreateText(
                "AboutText",
                panel,
                "A story-driven pixel-art adventure.\nExplore the world, meet its characters, and take one small step at a time.",
                28,
                TextAnchor.MiddleCenter,
                UiHelpers.TextPrimary);
            about.rectTransform.sizeDelta = new Vector2(740f, 180f);
            about.rectTransform.anchoredPosition = new Vector2(0f, 20f);
            CreateOverlayBackButton(panel, "BackFromAbout", -186f, ShowMain);
            _aboutPanel.SetActive(false);
        }

        private void BuildConfirmPanel(Transform parent)
        {
            _confirmPanel = CreateOverlayPanel(parent, "ConfirmPanel", "ARE YOU SURE?", new Vector2(760f, 420f));
            RectTransform panel = _confirmPanel.GetComponent<RectTransform>();
            Text prompt = UiHelpers.CreateText(
                "ConfirmPrompt",
                panel,
                "Start a new story?",
                28,
                TextAnchor.MiddleCenter,
                UiHelpers.TextPrimary);
            prompt.rectTransform.sizeDelta = new Vector2(640f, 80f);
            prompt.rectTransform.anchoredPosition = new Vector2(0f, 44f);

            Button yesBtn = CreatePixelPanelButton("ConfirmYes", panel, "YES", ConfirmPendingAction, new Vector2(240f, 76f), 26);
            yesBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(-145f, -92f);

            Button noBtn = CreatePixelPanelButton("ConfirmNo", panel, "NO", CancelConfirmation, new Vector2(240f, 76f), 26);
            noBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(145f, -92f);

            _confirmPanel.SetActive(false);
        }

        private void RefreshSaveSlots()
        {
            for (int i = 0; i < SaveSlotCount; i++)
            {
                if (_saveSlotLabels[i] == null)
                    continue;

                if (GameServices.SaveSystem != null && GameServices.SaveSystem.TryLoad(i, out SaveData data))
                {
                    string chapterTitle = data.activeChapterId;
                    if (GameServices.Story != null && GameServices.Story.TryGetChapter(data.activeChapterId, out StoryChapterData ch))
                        chapterTitle = ch.title;

                    _saveSlotLabels[i].text = $"SLOT {i + 1}  •  {chapterTitle.ToUpperInvariant()}";
                }
                else
                {
                    _saveSlotLabels[i].text = $"SLOT {i + 1}  •  EMPTY (NEW GAME)";
                }
            }
        }

        private void RefreshChapterButtons()
        {
            for (int i = 0; i < _chapterButtons.Count; i++)
            {
                if (_chapterButtons[i] != null)
                    Destroy(_chapterButtons[i].gameObject);
            }
            _chapterButtons.Clear();

            if (_chapterListRoot == null || GameServices.Story == null)
                return;

            foreach (StoryChapterData chapter in GameServices.Story.Chapters)
            {
                bool unlocked = GameServices.Story.IsChapterUnlocked(chapter);
                bool completed = GameServices.Story.IsChapterCompleted(chapter.chapterId);
                string chapterId = chapter.chapterId;
                string status = completed ? "  •  CLEARED" : (unlocked ? string.Empty : "  •  LOCKED");

                Button button = CreatePixelPanelButton(
                    "Chapter_" + chapterId,
                    _chapterListRoot,
                    chapter.title.ToUpperInvariant() + status,
                    () => GameServices.Bootstrapper?.StartChapter(chapterId),
                    new Vector2(720f, 84f),
                    24);
                button.interactable = unlocked;
                _chapterButtons.Add(button);
            }
        }

        private void OnSaveSlotClicked(int slot)
        {
            if (GameServices.SaveSystem != null && GameServices.SaveSystem.HasSave(slot))
                LoadSlot(slot);
            else
                StartNewGameInSlot(slot);
        }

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

        private void ContinueLatestSave()
        {
            int slot = FindContinueSlot();
            if (slot >= 0)
                LoadSlot(slot);
            else
                RefreshButtons();
        }

        private int FindContinueSlot()
        {
            if (GameServices.SaveSystem == null)
                return -1;

            if (GameServices.SaveSystem.HasSave(0))
                return 0;

            for (int i = 1; i < SaveSlotCount; i++)
            {
                if (GameServices.SaveSystem.HasSave(i))
                    return i;
            }

            return -1;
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
            RefreshSaveSlots();
            _savesPanel.SetActive(true);
        }

        private void OpenChapterSelect()
        {
            HideAllPanels();
            RefreshChapterButtons();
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

        private void AskConfirmation(string message, Action action)
        {
            _pendingConfirm = action;
            Text prompt = _confirmPanel.transform.Find("ConfirmPrompt")?.GetComponent<Text>();
            if (prompt != null)
                prompt.text = message;

            _confirmPanel.SetActive(true);
        }

        private void CancelConfirmation()
        {
            _pendingConfirm = null;
            if (_confirmPanel != null)
                _confirmPanel.SetActive(false);
        }

        private void ConfirmPendingAction()
        {
            Action action = _pendingConfirm;
            _pendingConfirm = null;
            if (_confirmPanel != null)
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
            if (_background != null && background != null)
                _background.sprite = background;

            _animatedBackground?.SetNightTheme(_isNight);

            Sprite toggle = Resources.Load<Sprite>(_isNight
                ? "Art/UI/Controls/ui_toggle_daynight_night"
                : "Art/UI/Controls/ui_toggle_daynight_day");
            if (_themeToggle != null && toggle != null)
                _themeToggle.sprite = toggle;
        }

        private void RefreshButtons()
        {
            if (_continueButton != null)
            {
                _continueButton.interactable = FindContinueSlot() >= 0;
                _continueRelay?.Refresh();
            }
        }

        private void ShowMain()
        {
            HideAllPanels();
            _mainPanel?.SetActive(true);
            RefreshButtons();
            RefreshCharacterPicker();
        }

        private void HideAllPanels()
        {
            _characterOptionsPanel?.SetActive(false);
            _mainPanel?.SetActive(false);
            _chapterPanel?.SetActive(false);
            _savesPanel?.SetActive(false);
            _aboutPanel?.SetActive(false);
            _confirmPanel?.SetActive(false);
            if (_settingsPanel != null && _settingsPanel.IsOpen)
                _settingsPanel.Close();
        }

        private static Image CreateImage(
            string name,
            Transform parent,
            string resource,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 position,
            Vector2 size)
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

        private static Button CreateMenuButton(
            Transform parent,
            string name,
            string fallbackLabel,
            string normalLabelKey,
            string hoverLabelKey,
            string disabledLabelKey,
            Vector2 position,
            UnityEngine.Events.UnityAction onClick)
        {
            RectTransform rect = UiHelpers.CreateRectTransform(name, parent);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(512f, 88f);

            Image background = rect.gameObject.AddComponent<Image>();
            Sprite normalSprite = Resources.Load<Sprite>("Art/UI/Buttons/ui_button_normal");
            background.sprite = normalSprite;
            background.type = normalSprite != null ? Image.Type.Sliced : Image.Type.Simple;
            if (normalSprite == null)
                background.color = UiHelpers.ButtonNormal;

            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            if (normalSprite != null)
            {
                button.transition = Selectable.Transition.SpriteSwap;
                button.spriteState = new SpriteState
                {
                    highlightedSprite = Resources.Load<Sprite>("Art/UI/Buttons/ui_button_hover"),
                    pressedSprite = Resources.Load<Sprite>("Art/UI/Buttons/ui_button_pressed"),
                    disabledSprite = Resources.Load<Sprite>("Art/UI/Buttons/ui_button_disabled")
                };
            }

            button.interactable = onClick != null;
            if (onClick != null)
            {
                button.onClick.AddListener(() =>
                {
                    GameServices.Audio?.PlaySfx(AssetCatalog.Audio.SfxUiClick);
                    onClick.Invoke();
                });
            }

            Image label = new GameObject("Label", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            label.transform.SetParent(rect, false);
            label.sprite = Resources.Load<Sprite>(normalLabelKey);
            label.preserveAspect = true;
            label.raycastTarget = false;
            if (label.sprite == null)
                label.enabled = false;

            RectTransform labelRect = label.rectTransform;
            labelRect.anchorMin = labelRect.anchorMax = new Vector2(0.5f, 0.5f);
            labelRect.sizeDelta = new Vector2(440f, 72f);

            MenuLabelRelay relay = rect.gameObject.AddComponent<MenuLabelRelay>();
            relay.Configure(button, label, normalLabelKey, hoverLabelKey, disabledLabelKey, fallbackLabel);
            return button;
        }

        private static Button CreatePixelPanelButton(
            string name,
            Transform parent,
            string label,
            UnityEngine.Events.UnityAction onClick,
            Vector2 size,
            int fontSize,
            Sprite normalOverride = null,
            Sprite hoverOverride = null,
            Sprite pressedOverride = null)
        {
            Sprite normal = normalOverride ?? Resources.Load<Sprite>("Art/UI/Buttons/ui_button_normal");
            if (normal == null)
                return UiHelpers.CreateButton(name, parent, label, onClick, size, fontSize);

            RectTransform rect = UiHelpers.CreateRectTransform(name, parent);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;

            Image bg = rect.gameObject.AddComponent<Image>();
            bg.sprite = normal;
            bg.type = Image.Type.Sliced;

            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState
            {
                highlightedSprite = hoverOverride ?? Resources.Load<Sprite>("Art/UI/Buttons/ui_button_hover"),
                pressedSprite = pressedOverride ?? Resources.Load<Sprite>("Art/UI/Buttons/ui_button_pressed"),
                disabledSprite = Resources.Load<Sprite>("Art/UI/Buttons/ui_button_disabled")
            };

            if (onClick != null)
            {
                button.onClick.AddListener(() =>
                {
                    GameServices.Audio?.PlaySfx(AssetCatalog.Audio.SfxUiClick);
                    onClick.Invoke();
                });
            }

            Text txt = UiHelpers.CreateText("Label", rect, label, fontSize, TextAnchor.MiddleCenter, UiHelpers.AccentGold, FontStyle.Bold);
            UiHelpers.StretchFull(txt.rectTransform);
            txt.rectTransform.offsetMin = new Vector2(18f, 6f);
            txt.rectTransform.offsetMax = new Vector2(-18f, -6f);
            txt.raycastTarget = false;
            return button;
        }

        private static Button CreateIconButton(
            Transform parent,
            string name,
            string normalSpriteKey,
            string hoverSpriteKey,
            string pressedSpriteKey,
            Vector2 anchor,
            Vector2 position,
            Vector2 size,
            UnityEngine.Events.UnityAction action)
        {
            RectTransform rect = UiHelpers.CreateRectTransform(name, parent);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = Resources.Load<Sprite>(normalSpriteKey);
            image.preserveAspect = true;

            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            Sprite hover = !string.IsNullOrEmpty(hoverSpriteKey) ? Resources.Load<Sprite>(hoverSpriteKey) : null;
            Sprite pressed = !string.IsNullOrEmpty(pressedSpriteKey) ? Resources.Load<Sprite>(pressedSpriteKey) : null;
            if (hover != null || pressed != null)
            {
                button.transition = Selectable.Transition.SpriteSwap;
                button.spriteState = new SpriteState
                {
                    highlightedSprite = hover,
                    pressedSprite = pressed ?? hover
                };
            }

            button.onClick.AddListener(() =>
            {
                GameServices.Audio?.PlaySfx(AssetCatalog.Audio.SfxUiClick);
                action?.Invoke();
            });
            return button;
        }

        private static GameObject CreateOverlayPanel(Transform parent, string name, string heading, Vector2 size)
        {
            Sprite panelSprite = Resources.Load<Sprite>("Art/UI/Panels/ui_panel_large");
            Image panel = CreateImage(
                name,
                parent,
                "Art/UI/Panels/ui_panel_large",
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                size);
            panel.preserveAspect = false;
            panel.type = panelSprite != null ? Image.Type.Sliced : Image.Type.Simple;
            if (panelSprite == null)
                panel.color = UiHelpers.PanelDark;
            panel.raycastTarget = true;

            Text title = UiHelpers.CreateText(
                "Heading",
                panel.transform,
                heading,
                40,
                TextAnchor.MiddleCenter,
                UiHelpers.AccentGold,
                FontStyle.Bold);
            title.rectTransform.sizeDelta = new Vector2(size.x - 120f, 76f);
            title.rectTransform.anchoredPosition = new Vector2(0f, size.y * 0.36f);
            return panel.gameObject;
        }

        private static void CreateOverlayBackButton(Transform parent, string name, float y, UnityEngine.Events.UnityAction action)
        {
            Button back = CreatePixelPanelButton(name, parent, "BACK", action, new Vector2(360f, 72f), 26);
            back.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, y);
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

    /// <summary>Swaps pixel label artwork to match the button's interaction and selection state.</summary>
    public sealed class MenuLabelRelay : MonoBehaviour,
        IPointerEnterHandler,
        IPointerExitHandler,
        IPointerDownHandler,
        IPointerUpHandler,
        ISelectHandler,
        IDeselectHandler
    {
        private Image _label;
        private Button _button;
        private string _normal;
        private string _hover;
        private string _disabled;
        private string _pressed;
        private bool _isHovered;
        private bool _isSelected;

        public void Configure(Button button, Image label, string normal, string hover, string disabled, string fallback)
        {
            _button = button;
            _label = label;
            _normal = normal;
            _hover = hover;
            _disabled = disabled;
            _pressed = string.IsNullOrEmpty(normal) ? string.Empty : normal.Replace("_normal", "_pressed");

            if (_label != null && _label.sprite == null)
            {
                Text text = new GameObject("FallbackText", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
                text.transform.SetParent(_label.transform.parent, false);
                text.font = AssetCatalog.LoadUiFont();
                text.text = fallback;
                text.alignment = TextAnchor.MiddleCenter;
                text.color = UiHelpers.AccentGold;
                text.fontSize = 36;
                text.rectTransform.anchorMin = Vector2.zero;
                text.rectTransform.anchorMax = Vector2.one;
                text.rectTransform.offsetMin = Vector2.zero;
                text.rectTransform.offsetMax = Vector2.zero;
            }

            Refresh();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _isHovered = true;
            Refresh();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _isHovered = false;
            Refresh();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_button == null || !_button.interactable)
                return;

            if (!TrySet(_pressed))
                TrySet(_hover);
        }

        public void OnPointerUp(PointerEventData eventData) => Refresh();

        public void OnSelect(BaseEventData eventData)
        {
            _isSelected = true;
            Refresh();
        }

        public void OnDeselect(BaseEventData eventData)
        {
            _isSelected = false;
            Refresh();
        }

        public void Refresh()
        {
            if (_button != null && !_button.interactable)
            {
                if (!TrySet(_disabled))
                    TrySet(_normal);
                return;
            }

            if ((_isHovered || _isSelected) && TrySet(_hover))
                return;

            TrySet(_normal);
        }

        private bool TrySet(string key)
        {
            if (_label == null || string.IsNullOrEmpty(key))
                return false;

            Sprite sprite = Resources.Load<Sprite>(key);
            if (sprite == null)
                return false;

            _label.enabled = true;
            _label.sprite = sprite;
            return true;
        }
    }
}
