using System.Collections.Generic;
using Rowbanic.Core;
using Rowbanic.Dialogue;
using UnityEngine;
using UnityEngine.UI;

namespace Rowbanic.UI
{
    /// <summary>
    /// Renders Story Mode dialogue sequences with speaker portraits, typewriter animation,
    /// cross-platform advance controls, and branching choice buttons.
    /// </summary>
    public sealed class DialogueView : MonoBehaviour
    {
        private GameObject _rootPanel;
        private GameObject _portraitFrame;
        private Image _portraitImage;
        private RectTransform _textColRect;
        private Text _speakerNameText;
        private Text _bodyText;
        private Text _continueHintText;
        private RectTransform _choicesContainer;

        private readonly List<Button> _spawnedChoiceButtons = new List<Button>();
        private DialogueLineData _currentLine;
        private IReadOnlyList<DialogueChoiceData> _currentChoices;
        private string _fullText = string.Empty;
        private float _revealedChars;
        private bool _isTyping;
        private float _acceptAdvanceTime;
        private int _lastBlipCharCount;

        public void BuildDefaultUi(Transform safeAreaRoot)
        {
            Sprite panelSprite = AssetCatalog.LoadOptionalSprite(AssetCatalog.PixelArt.DialoguePanel);
            Image box;
            if (panelSprite != null)
            {
                RectTransform boxRect = UiHelpers.CreateRectTransform("DialoguePanel", safeAreaRoot);
                box = boxRect.gameObject.AddComponent<Image>();
                box.sprite = panelSprite;
                box.type = Image.Type.Sliced;
                box.color = Color.white;
            }
            else
            {
                box = UiHelpers.CreatePanel("DialoguePanel", safeAreaRoot, new Color(0.06f, 0.08f, 0.14f, 0.95f));
            }
            RectTransform rect = box.rectTransform;
            rect.anchorMin = new Vector2(0.08f, 0.04f);
            rect.anchorMax = new Vector2(0.92f, 0.34f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            _rootPanel = box.gameObject;

            Button advanceArea = _rootPanel.AddComponent<Button>();
            advanceArea.transition = Selectable.Transition.None;
            advanceArea.onClick.AddListener(HandleAdvanceInput);

            // Portrait Frame
            Image portraitBg = UiHelpers.CreatePanel("PortraitFrame", rect, new Color(0.11f, 0.14f, 0.22f, 1f));
            _portraitFrame = portraitBg.gameObject;
            RectTransform pRect = portraitBg.rectTransform;
            pRect.anchorMin = new Vector2(0f, 0.1f);
            pRect.anchorMax = new Vector2(0f, 0.9f);
            pRect.pivot = new Vector2(0f, 0.5f);
            pRect.anchoredPosition = new Vector2(24f, 0f);
            pRect.sizeDelta = new Vector2(180f, 0f);

            RectTransform innerPortrait = UiHelpers.CreateRectTransform("PortraitImage", pRect);
            UiHelpers.StretchFull(innerPortrait);
            innerPortrait.offsetMin = new Vector2(8f, 8f);
            innerPortrait.offsetMax = new Vector2(-8f, -8f);
            _portraitImage = innerPortrait.gameObject.AddComponent<Image>();
            _portraitImage.preserveAspect = true;
            _portraitImage.raycastTarget = false;

            // Text Column
            RectTransform textCol = UiHelpers.CreateRectTransform("TextColumn", rect);
            _textColRect = textCol;
            textCol.anchorMin = new Vector2(0f, 0f);
            textCol.anchorMax = new Vector2(1f, 1f);
            textCol.offsetMin = new Vector2(230f, 20f);
            textCol.offsetMax = new Vector2(-24f, -18f);

            _speakerNameText = UiHelpers.CreateText(
                "SpeakerName",
                textCol,
                string.Empty,
                30,
                TextAnchor.UpperLeft,
                UiHelpers.AccentGold,
                FontStyle.Bold);
            _speakerNameText.rectTransform.anchorMin = new Vector2(0f, 0.78f);
            _speakerNameText.rectTransform.anchorMax = new Vector2(1f, 1f);
            _speakerNameText.rectTransform.offsetMin = Vector2.zero;
            _speakerNameText.rectTransform.offsetMax = Vector2.zero;
            _speakerNameText.raycastTarget = false;

            _bodyText = UiHelpers.CreateText(
                "BodyText",
                textCol,
                string.Empty,
                27,
                TextAnchor.UpperLeft,
                UiHelpers.TextPrimary);
            _bodyText.rectTransform.anchorMin = new Vector2(0f, 0.16f);
            _bodyText.rectTransform.anchorMax = new Vector2(1f, 0.76f);
            _bodyText.rectTransform.offsetMin = Vector2.zero;
            _bodyText.rectTransform.offsetMax = Vector2.zero;
            _bodyText.raycastTarget = false;

            _continueHintText = UiHelpers.CreateText(
                "ContinueHint",
                textCol,
                "Tap / Press [E] to continue",
                20,
                TextAnchor.LowerRight,
                UiHelpers.TextMuted);
            _continueHintText.rectTransform.anchorMin = new Vector2(0f, 0f);
            _continueHintText.rectTransform.anchorMax = new Vector2(1f, 0.18f);
            _continueHintText.rectTransform.offsetMin = Vector2.zero;
            _continueHintText.rectTransform.offsetMax = Vector2.zero;
            _continueHintText.raycastTarget = false;

            // Choices stack floating above dialogue panel
            _choicesContainer = UiHelpers.CreateRectTransform("ChoicesContainer", safeAreaRoot);
            _choicesContainer.anchorMin = new Vector2(0.28f, 0.36f);
            _choicesContainer.anchorMax = new Vector2(0.92f, 0.68f);
            _choicesContainer.offsetMin = Vector2.zero;
            _choicesContainer.offsetMax = Vector2.zero;

            VerticalLayoutGroup vLayout = _choicesContainer.gameObject.AddComponent<VerticalLayoutGroup>();
            vLayout.spacing = 12f;
            vLayout.childAlignment = TextAnchor.LowerRight;
            vLayout.childControlWidth = true;
            vLayout.childControlHeight = false;
            vLayout.childForceExpandWidth = true;
            vLayout.childForceExpandHeight = false;

            _rootPanel.SetActive(false);
            _choicesContainer.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            if (GameServices.Dialogue != null)
            {
                GameServices.Dialogue.OnDialogueStarted += HandleDialogueStarted;
                GameServices.Dialogue.OnLinePresented += HandleLinePresented;
                GameServices.Dialogue.OnDialogueEnded += HandleDialogueEnded;
            }

            if (GameServices.Input != null)
            {
                GameServices.Input.OnInteractPressed += HandleAdvanceInput;
                GameServices.Input.OnSubmitPressed += HandleAdvanceInput;
                GameServices.Input.OnAttackPressed += HandleAdvanceInput;
            }
        }

        private void OnDisable()
        {
            if (GameServices.Dialogue != null)
            {
                GameServices.Dialogue.OnDialogueStarted -= HandleDialogueStarted;
                GameServices.Dialogue.OnLinePresented -= HandleLinePresented;
                GameServices.Dialogue.OnDialogueEnded -= HandleDialogueEnded;
            }

            if (GameServices.Input != null)
            {
                GameServices.Input.OnInteractPressed -= HandleAdvanceInput;
                GameServices.Input.OnSubmitPressed -= HandleAdvanceInput;
                GameServices.Input.OnAttackPressed -= HandleAdvanceInput;
            }
        }

        private void Update()
        {
            if (!_isTyping || _bodyText == null)
                return;

            float cps = GameServices.Settings != null
                ? GameServices.Settings.Current.dialogueCharactersPerSecond
                : 45f;

            _revealedChars += Time.unscaledDeltaTime * cps;
            int visibleCount = Mathf.Min(_fullText.Length, Mathf.FloorToInt(_revealedChars));
            _bodyText.text = _fullText.Substring(0, visibleCount);

            if (visibleCount - _lastBlipCharCount >= 3 && visibleCount < _fullText.Length)
            {
                _lastBlipCharCount = visibleCount;
                string cue = _currentLine != null && !string.IsNullOrEmpty(_currentLine.voiceCueKey)
                    ? _currentLine.voiceCueKey
                    : AssetCatalog.Audio.SfxDialogueBlip;
                GameServices.Audio?.PlaySfx(cue, volumeScale: 0.4f);
            }

            if (visibleCount >= _fullText.Length)
                FinishTyping();
        }

        private void HandleDialogueStarted(DialogueSequenceData _)
        {
            if (_rootPanel != null)
                _rootPanel.SetActive(true);
        }

        private void HandleLinePresented(DialogueLineData line, IReadOnlyList<DialogueChoiceData> choices)
        {
            _currentLine = line;
            _currentChoices = choices;
            _acceptAdvanceTime = Time.unscaledTime + 0.12f;

            if (_speakerNameText != null)
                _speakerNameText.text = line.speakerName;

            if (_portraitImage != null)
            {
                Sprite portrait = AssetCatalog.LoadOptionalSprite(line.portraitResourceKey);
                _portraitImage.sprite = portrait;
                _portraitImage.enabled = portrait != null;
                if (_portraitFrame != null)
                    _portraitFrame.SetActive(portrait != null);
                if (_textColRect != null)
                    _textColRect.offsetMin = new Vector2(portrait != null ? 230f : 24f, 20f);
            }

            _fullText = line.text ?? string.Empty;
            _revealedChars = 0f;
            _lastBlipCharCount = 0;
            _isTyping = true;

            if (_bodyText != null)
                _bodyText.text = string.Empty;

            ClearChoiceButtons();
            if (_choicesContainer != null)
                _choicesContainer.gameObject.SetActive(false);

            UpdateContinueHint();
        }

        private void HandleDialogueEnded()
        {
            _isTyping = false;
            _currentLine = null;
            _currentChoices = null;
            ClearChoiceButtons();

            if (_choicesContainer != null)
                _choicesContainer.gameObject.SetActive(false);

            if (_rootPanel != null)
                _rootPanel.SetActive(false);
        }

        private void HandleAdvanceInput()
        {
            if (GameServices.Dialogue == null || !GameServices.Dialogue.IsRunning)
                return;

            if (Time.unscaledTime < _acceptAdvanceTime)
                return;

            if (_isTyping)
            {
                FinishTyping();
                return;
            }

            if (_currentChoices != null && _currentChoices.Count > 0)
                return;

            GameServices.Dialogue.Advance();
        }

        private void FinishTyping()
        {
            _isTyping = false;
            if (_bodyText != null)
                _bodyText.text = _fullText;

            if (_currentChoices != null && _currentChoices.Count > 0)
                ShowChoices(_currentChoices);

            UpdateContinueHint();
        }

        private void UpdateContinueHint()
        {
            if (_continueHintText == null)
                return;

            if (_currentChoices != null && _currentChoices.Count > 0 && !_isTyping)
            {
                _continueHintText.text = "Select a response";
                return;
            }

            bool touch = GameServices.Platform != null && GameServices.Platform.ShouldShowTouchControls;
            _continueHintText.text = touch ? "Tap box to continue" : "Press [E] / [Enter] or Click to continue";
        }

        private void ShowChoices(IReadOnlyList<DialogueChoiceData> choices)
        {
            if (_choicesContainer == null)
                return;

            ClearChoiceButtons();
            _choicesContainer.gameObject.SetActive(true);

            Sprite choiceNormal = AssetCatalog.LoadOptionalSprite(AssetCatalog.PixelArt.DialogueChoiceNormal);
            Sprite choiceHover = AssetCatalog.LoadOptionalSprite(AssetCatalog.PixelArt.DialogueChoiceHover);
            Sprite choiceDisabled = AssetCatalog.LoadOptionalSprite(AssetCatalog.PixelArt.DialogueChoiceDisabled);

            for (int i = 0; i < choices.Count; i++)
            {
                int choiceIdx = i;
                Button btn = UiHelpers.CreateButton(
                    $"Choice_{i}",
                    _choicesContainer,
                    choices[i].choiceText,
                    () => GameServices.Dialogue?.SelectChoice(choiceIdx),
                    new Vector2(0f, 68f),
                    24);
                if (choiceNormal != null)
                {
                    Image bg = btn.GetComponent<Image>();
                    bg.sprite = choiceNormal;
                    bg.type = Image.Type.Sliced;
                    bg.color = Color.white;
                    btn.transition = Selectable.Transition.SpriteSwap;
                    btn.spriteState = new SpriteState
                    {
                        highlightedSprite = choiceHover ?? choiceNormal,
                        pressedSprite = choiceHover ?? choiceNormal,
                        disabledSprite = choiceDisabled ?? choiceNormal
                    };
                }
                _spawnedChoiceButtons.Add(btn);
            }
        }

        private void ClearChoiceButtons()
        {
            foreach (Button btn in _spawnedChoiceButtons)
            {
                if (btn != null)
                    Destroy(btn.gameObject);
            }
            _spawnedChoiceButtons.Clear();
        }
    }
}
