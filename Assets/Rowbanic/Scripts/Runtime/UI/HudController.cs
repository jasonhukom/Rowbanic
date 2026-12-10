using Rowbanic.Core;
using Rowbanic.Gameplay;
using Rowbanic.Story;
using UnityEngine;
using UnityEngine.UI;

namespace Rowbanic.UI
{
    /// <summary>
    /// Displays active Story chapter & quest objective, contextual PC/Mobile interact prompts,
    /// toast feedback, and the Chapter Complete overlay.
    /// </summary>
    public sealed class HudController : MonoBehaviour
    {
        private Text _chapterTitleText;
        private Text _objectiveText;
        private GameObject _inventoryPanel;
        private Text _inventoryText;
        private GameObject _interactPromptBox;
        private Text _interactPromptText;
        private GameObject _toastBox;
        private Text _toastText;
        private GameObject _chapterCompleteOverlay;
        private Text _chapterCompleteTitle;
        private Button _nextChapterButton;
        private string _nextChapterId = string.Empty;

        private InteractionDetector2D _detector;
        private ChapterExitPortal _portal;
        private float _toastExpireTime;

        public void BuildDefaultUi(Transform safeAreaRoot)
        {
            // Top-left Chapter & Objective tracker
            Image questPanel = UiHelpers.CreatePanel("QuestTrackerPanel", safeAreaRoot, new Color(0.06f, 0.09f, 0.15f, 0.85f));
            RectTransform qRect = questPanel.rectTransform;
            qRect.anchorMin = new Vector2(0f, 1f);
            qRect.anchorMax = new Vector2(0f, 1f);
            qRect.pivot = new Vector2(0f, 1f);
            qRect.anchoredPosition = new Vector2(24f, -20f);
            qRect.sizeDelta = new Vector2(540f, 128f);

            _chapterTitleText = UiHelpers.CreateText(
                "ChapterTitle",
                qRect,
                "Chapter I",
                26,
                TextAnchor.UpperLeft,
                UiHelpers.AccentGold,
                FontStyle.Bold);
            _chapterTitleText.rectTransform.anchorMin = new Vector2(0f, 0.52f);
            _chapterTitleText.rectTransform.anchorMax = new Vector2(1f, 1f);
            _chapterTitleText.rectTransform.offsetMin = new Vector2(18f, 0f);
            _chapterTitleText.rectTransform.offsetMax = new Vector2(-18f, -14f);

            _objectiveText = UiHelpers.CreateText(
                "ObjectiveText",
                qRect,
                "Objective: Explore Rowbanic Valley",
                22,
                TextAnchor.UpperLeft,
                UiHelpers.TextPrimary);
            _objectiveText.rectTransform.anchorMin = new Vector2(0f, 0f);
            _objectiveText.rectTransform.anchorMax = new Vector2(1f, 0.54f);
            _objectiveText.rectTransform.offsetMin = new Vector2(18f, 12f);
            _objectiveText.rectTransform.offsetMax = new Vector2(-18f, 0f);

            // Top-left Collected Materials bar below Quest Tracker
            Image bagPanel = UiHelpers.CreatePanel("InventoryTrackerPanel", safeAreaRoot, new Color(0.06f, 0.09f, 0.15f, 0.80f));
            RectTransform bRect = bagPanel.rectTransform;
            bRect.anchorMin = new Vector2(0f, 1f);
            bRect.anchorMax = new Vector2(0f, 1f);
            bRect.pivot = new Vector2(0f, 1f);
            bRect.anchoredPosition = new Vector2(24f, -156f);
            bRect.sizeDelta = new Vector2(540f, 42f);
            _inventoryPanel = bagPanel.gameObject;

            _inventoryText = UiHelpers.CreateText(
                "InventorySummaryText",
                bRect,
                "Satchel: Empty (explore & collect materials)",
                18,
                TextAnchor.MiddleLeft,
                new Color(0.86f, 0.93f, 0.85f, 1f));
            UiHelpers.StretchFull(_inventoryText.rectTransform);
            _inventoryText.rectTransform.offsetMin = new Vector2(16f, 4f);
            _inventoryText.rectTransform.offsetMax = new Vector2(-16f, -4f);

            // Top-right Pause button (always clickable via Mouse or Touch)
            Button pauseBtn = UiHelpers.CreateButton(
                "HudPauseButton",
                safeAreaRoot,
                "Menu",
                () => GameServices.Input?.TriggerVirtualPause(),
                new Vector2(140f, 56f),
                24);
            RectTransform pBtnRect = pauseBtn.GetComponent<RectTransform>();
            pBtnRect.anchorMin = new Vector2(1f, 1f);
            pBtnRect.anchorMax = new Vector2(1f, 1f);
            pBtnRect.pivot = new Vector2(1f, 1f);
            pBtnRect.anchoredPosition = new Vector2(-24f, -20f);

            // Bottom-center Interact Prompt
            Image promptImg = UiHelpers.CreatePanel("InteractPrompt", safeAreaRoot, new Color(0.08f, 0.12f, 0.2f, 0.92f));
            RectTransform prRect = promptImg.rectTransform;
            prRect.anchorMin = new Vector2(0.5f, 0f);
            prRect.anchorMax = new Vector2(0.5f, 0f);
            prRect.pivot = new Vector2(0.5f, 0f);
            prRect.anchoredPosition = new Vector2(0f, 36f);
            prRect.sizeDelta = new Vector2(460f, 58f);
            _interactPromptBox = promptImg.gameObject;

            _interactPromptText = UiHelpers.CreateText(
                "PromptLabel",
                prRect,
                string.Empty,
                24,
                TextAnchor.MiddleCenter,
                UiHelpers.AccentGold,
                FontStyle.Bold);
            UiHelpers.StretchFull(_interactPromptText.rectTransform);
            _interactPromptBox.SetActive(false);

            // Toast Notification
            Image toastImg = UiHelpers.CreatePanel("ToastBanner", safeAreaRoot, new Color(0.1f, 0.14f, 0.22f, 0.94f));
            RectTransform tRect = toastImg.rectTransform;
            tRect.anchorMin = new Vector2(0.5f, 1f);
            tRect.anchorMax = new Vector2(0.5f, 1f);
            tRect.pivot = new Vector2(0.5f, 1f);
            tRect.anchoredPosition = new Vector2(0f, -24f);
            tRect.sizeDelta = new Vector2(600f, 54f);
            _toastBox = toastImg.gameObject;

            _toastText = UiHelpers.CreateText("ToastLabel", tRect, string.Empty, 22, TextAnchor.MiddleCenter);
            UiHelpers.StretchFull(_toastText.rectTransform);
            _toastBox.SetActive(false);

            BuildChapterCompleteOverlay(safeAreaRoot);
            RefreshQuestTracker();
            RefreshInventoryTracker();
        }

        public void BindWorldTargets(InteractionDetector2D detector, ChapterExitPortal portal)
        {
            if (_detector != null)
                _detector.OnTargetChanged -= HandleTargetChanged;

            if (_portal != null)
                _portal.OnPortalLockedFeedback -= ShowToast;

            if (GameServices.Story != null)
            {
                GameServices.Story.OnChapterStarted -= HandleChapterChanged;
                GameServices.Story.OnObjectiveAdded -= HandleObjectiveChanged;
                GameServices.Story.OnObjectiveCompleted -= HandleObjectiveChanged;
                GameServices.Story.OnFlagChanged -= HandleFlagChanged;
                GameServices.Story.OnInventoryChanged -= HandleInventoryChanged;
                GameServices.Story.OnStatChanged -= HandleStatChanged;
            }

            _detector = detector;
            _portal = portal;

            if (_detector != null)
            {
                _detector.OnTargetChanged += HandleTargetChanged;
                HandleTargetChanged(_detector.CurrentTarget);
            }

            if (_portal != null)
                _portal.OnPortalLockedFeedback += ShowToast;
        }

        private void OnEnable()
        {
            if (GameServices.Story != null)
            {
                GameServices.Story.OnChapterStarted += HandleChapterChanged;
                GameServices.Story.OnObjectiveAdded += HandleObjectiveChanged;
                GameServices.Story.OnObjectiveCompleted += HandleObjectiveChanged;
                GameServices.Story.OnFlagChanged += HandleFlagChanged;
                GameServices.Story.OnInventoryChanged += HandleInventoryChanged;
                GameServices.Story.OnStatChanged += HandleStatChanged;
            }

            if (GameServices.Platform != null)
                GameServices.Platform.OnTouchVisibilityChanged += RefreshInteractPrompt;

            if (GameServices.Bootstrapper != null)
                GameServices.Bootstrapper.OnGameStateChanged += HandleGameStateChanged;
        }

        private void OnDisable()
        {
            if (_detector != null)
                _detector.OnTargetChanged -= HandleTargetChanged;

            if (_portal != null)
                _portal.OnPortalLockedFeedback -= ShowToast;

            if (GameServices.Story != null)
            {
                GameServices.Story.OnChapterStarted -= HandleChapterChanged;
                GameServices.Story.OnObjectiveAdded -= HandleObjectiveChanged;
                GameServices.Story.OnObjectiveCompleted -= HandleObjectiveChanged;
                GameServices.Story.OnFlagChanged -= HandleFlagChanged;
                GameServices.Story.OnInventoryChanged -= HandleInventoryChanged;
                GameServices.Story.OnStatChanged -= HandleStatChanged;
            }

            if (GameServices.Platform != null)
                GameServices.Platform.OnTouchVisibilityChanged -= RefreshInteractPrompt;

            if (GameServices.Bootstrapper != null)
                GameServices.Bootstrapper.OnGameStateChanged -= HandleGameStateChanged;
        }

        private void Update()
        {
            if (_toastBox != null && _toastBox.activeSelf && Time.unscaledTime >= _toastExpireTime)
                _toastBox.SetActive(false);
        }

        public void ShowToast(string message) => ShowToast(message, 2.6f);

        public void ShowToast(string message, float durationSeconds)
        {
            if (_toastBox == null || _toastText == null)
                return;

            _toastText.text = message;
            _toastExpireTime = Time.unscaledTime + durationSeconds;
            _toastBox.SetActive(true);
        }

        private void BuildChapterCompleteOverlay(Transform parent)
        {
            Image panel = UiHelpers.CreatePanel("ChapterCompleteOverlay", parent, new Color(0.05f, 0.08f, 0.14f, 0.96f));
            RectTransform rect = panel.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(680f, 460f);
            _chapterCompleteOverlay = panel.gameObject;

            VerticalLayoutGroup layout = _chapterCompleteOverlay.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(40, 40, 36, 36);
            layout.spacing = 18f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            _chapterCompleteTitle = UiHelpers.CreateText(
                "Title",
                rect,
                "CHAPTER COMPLETE!",
                36,
                TextAnchor.MiddleCenter,
                UiHelpers.AccentGold,
                FontStyle.Bold);
            _chapterCompleteTitle.rectTransform.sizeDelta = new Vector2(0f, 56f);

            Text sub = UiHelpers.CreateText(
                "Body",
                rect,
                "Your progress in Rowbanic: Story Mode has been saved.",
                24,
                TextAnchor.MiddleCenter,
                UiHelpers.TextPrimary);
            sub.rectTransform.sizeDelta = new Vector2(0f, 60f);

            _nextChapterButton = UiHelpers.CreateButton(
                "NextChapterButton",
                rect,
                "Continue to Next Chapter",
                () =>
                {
                    if (!string.IsNullOrEmpty(_nextChapterId))
                        GameServices.Bootstrapper?.StartChapter(_nextChapterId);
                },
                new Vector2(0f, 64f));

            UiHelpers.CreateButton(
                "MainMenuButton",
                rect,
                "Return to Main Menu",
                () => GameServices.SceneFlow?.LoadMainMenu(),
                new Vector2(0f, 64f));

            UiHelpers.CreateButton(
                "ReplayButton",
                rect,
                "Replay Chapter",
                () =>
                {
                    string id = GameServices.Story?.ActiveChapter?.chapterId ?? GameServices.Story?.GetFirstChapter()?.chapterId ?? "ch01_girlfriend_quest";
                    GameServices.Bootstrapper?.StartChapter(id);
                },
                new Vector2(0f, 60f));

            _chapterCompleteOverlay.SetActive(false);
        }

        private void HandleTargetChanged(IInteractable _)
        {
            RefreshInteractPrompt();
        }

        private void HandleGameStateChanged(GameState state)
        {
            RefreshInteractPrompt();

            if (_chapterCompleteOverlay != null)
            {
                bool showComplete = state == GameState.ChapterComplete;
                _chapterCompleteOverlay.SetActive(showComplete);
                if (showComplete && _chapterCompleteTitle != null && GameServices.Story?.ActiveChapter != null)
                {
                    _chapterCompleteTitle.text = $"{GameServices.Story.ActiveChapter.title} Complete!";
                    RefreshNextChapterButton();
                }
            }
        }

        private void RefreshNextChapterButton()
        {
            _nextChapterId = string.Empty;
            if (_nextChapterButton == null || GameServices.Story == null || GameServices.Story.ActiveChapter == null)
                return;

            int activeOrder = GameServices.Story.ActiveChapter.chapterNumber;
            foreach (StoryChapterData candidate in GameServices.Story.Chapters)
            {
                if (candidate.chapterNumber > activeOrder && GameServices.Story.IsChapterUnlocked(candidate))
                {
                    _nextChapterId = candidate.chapterId;
                    break;
                }
            }

            _nextChapterButton.gameObject.SetActive(!string.IsNullOrEmpty(_nextChapterId));
        }

        private void RefreshInteractPrompt()
        {
            if (_interactPromptBox == null || _interactPromptText == null)
                return;

            bool canShow = _detector != null &&
                           _detector.CurrentTarget != null &&
                           (GameServices.Bootstrapper == null ||
                            GameServices.Bootstrapper.CurrentState == GameState.Playing);

            _interactPromptBox.SetActive(canShow);
            if (!canShow)
                return;

            string hint = GameServices.Platform != null ? GameServices.Platform.InteractPromptHint : "Press [E]";
            _interactPromptText.text = $"{hint}  —  {_detector.CurrentTarget.DisplayPrompt}";
        }

        private void HandleChapterChanged(StoryChapterData _)
        {
            RefreshQuestTracker();
            RefreshInventoryTracker();
        }

        private void HandleObjectiveChanged(string _) => RefreshQuestTracker();
        private void HandleFlagChanged(string _, bool __) => RefreshQuestTracker();
        private void HandleInventoryChanged(string _, int __) => RefreshInventoryTracker();
        private void HandleStatChanged(string _, int __) => RefreshInventoryTracker();

        private void RefreshInventoryTracker()
        {
            if (_inventoryText == null || _inventoryPanel == null || GameServices.Story == null)
                return;

            var parts = new System.Collections.Generic.List<string>();
            foreach (System.Collections.Generic.KeyValuePair<string, int> stat in GameServices.Story.Progress.Stats)
                parts.Add($"{stat.Key.ToUpperInvariant()}: {stat.Value}");

            int total = GameServices.Story.GetTotalInventoryCount();
            foreach (System.Collections.Generic.KeyValuePair<string, int> pair in GameServices.Story.Progress.InventoryCounts)
            {
                if (pair.Value <= 0)
                    continue;

                string label = GameServices.Story.GetItemDisplayName(pair.Key);
                parts.Add($"{label}: {pair.Value}");
            }

            if (parts.Count == 0)
            {
                _inventoryText.text = "Satchel: Empty — press [E] near interactive objects";
                return;
            }

            _inventoryText.text = total > 0
                ? string.Join("  •  ", parts)
                : $"{string.Join("  •  ", parts)}  •  Satchel: Empty";
        }

        private void RefreshQuestTracker()
        {
            if (_chapterTitleText == null || _objectiveText == null || GameServices.Story == null)
                return;

            StoryChapterData active = GameServices.Story.ActiveChapter;
            if (active == null)
            {
                _chapterTitleText.text = "Rowbanic: Story Mode";
                _objectiveText.text = "Explore the world.";
                return;
            }

            _chapterTitleText.text = active.title;
            StoryObjectiveData nextObj = GameServices.Story.GetCurrentActiveObjective();
            _objectiveText.text = nextObj != null
                ? $"Objective: {nextObj.title}"
                : "All chapter objectives complete!";
        }
    }
}
