using System.Collections;
using System.Collections.Generic;
using Rowbanic.Core;
using Rowbanic.Dialogue;
using Rowbanic.Gameplay;
using Rowbanic.Input;
using Rowbanic.PackTools;
using Rowbanic.Persistence;
using Rowbanic.Story;
using Rowbanic.UI;
using UnityEngine;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.UI;

namespace Rowbanic.Content
{
    /// <summary>
    /// Coordinates Pack-built chapter scenes at runtime: initializes GameServices, mounts HUD/DialogueView/PauseMenu
    /// inside the scene SafeArea, wires MobileControlsOverlay, updates RowbanicStoryBinding visibility & cafe door
    /// blockers, executes narrative FX/background swaps, and saves/advances chapters.
    /// </summary>
    public sealed class PackChapterSceneController : MonoBehaviour
    {
        [SerializeField] private string chapterId = string.Empty;
        [SerializeField] private string fallbackBackgroundKey = string.Empty;
        [SerializeField] private string fallbackMusicKey = string.Empty;

        private readonly List<RowbanicStoryBinding> _bindings = new List<RowbanicStoryBinding>();
        private HudController _hud;
        private DialogueView _dialogueView;
        private PauseMenuController _pauseMenu;
        private Image _fxOverlay;
        private Image _ambientTintOverlay;
        private SpriteRenderer _backgroundRenderer;
        private TopDownPlayerController2D _player;
        private CameraFollow2D _cameraFollow;
        private Coroutine _fxCoroutine;
        private Sprite[] _suitWalkSprites;
        private bool _suitApplied;
        private bool _visibilityDirty;

        public void Configure(string chapterIdValue, string backgroundKey = "", string musicKey = "")
        {
            chapterId = chapterIdValue ?? string.Empty;
            fallbackBackgroundKey = backgroundKey ?? string.Empty;
            fallbackMusicKey = musicKey ?? string.Empty;
        }

        private void Start()
        {
            GameBootstrapper bootstrapper = GameBootstrapper.EnsureInitialized();

            if (!string.IsNullOrWhiteSpace(chapterId) &&
                (GameServices.Story.ActiveChapter == null ||
                 GameServices.Story.ActiveChapter.chapterId != chapterId))
            {
                GameServices.Story.StartChapter(chapterId);
            }

            bootstrapper.SetState(GameState.Playing);

            _player = FindFirstObjectByType<TopDownPlayerController2D>();
            _cameraFollow = FindFirstObjectByType<CameraFollow2D>();
            if (_backgroundRenderer == null)
            {
                GameObject bgGo = GameObject.Find("Background");
                if (bgGo != null)
                    _backgroundRenderer = bgGo.GetComponent<SpriteRenderer>();
            }

            ApplySavedPositionIfMatching();
            EnsureSceneUiAndMobileControls();
            CollectAndSetupBindings();
            RefreshBindingStates(allowHideDuringDialogue: true);
            CheckRowbanicOutfitUpgrade();

            if (!string.IsNullOrWhiteSpace(fallbackMusicKey))
                GameServices.Audio?.PlayBgm(fallbackMusicKey);

            SubscribeEvents();
        }

        private void OnDestroy()
        {
            if (GameServices.Story != null)
                GameServices.Story.OnFlagChanged -= HandleFlagChanged;

            if (GameServices.Dialogue != null)
            {
                GameServices.Dialogue.OnLineEffectsRequested -= HandleLineEffectsRequested;
                GameServices.Dialogue.OnDialogueEnded -= HandleDialogueEnded;
            }
        }

        private void SubscribeEvents()
        {
            if (GameServices.Story != null)
                GameServices.Story.OnFlagChanged += HandleFlagChanged;

            if (GameServices.Dialogue != null)
            {
                GameServices.Dialogue.OnLineEffectsRequested += HandleLineEffectsRequested;
                GameServices.Dialogue.OnDialogueEnded += HandleDialogueEnded;
            }
        }

        private void ApplySavedPositionIfMatching()
        {
            if (_player == null || GameServices.SaveSystem == null || GameServices.Story?.ActiveChapter == null)
                return;

            if (!GameServices.SaveSystem.TryLoad(0, out SaveData saveData))
                return;

            string activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (saveData.sceneName == activeScene &&
                saveData.activeChapterId == GameServices.Story.ActiveChapter.chapterId)
            {
                Vector3 pos = new Vector3(saveData.playerPosX, saveData.playerPosY, saveData.playerPosZ);
                if (pos.sqrMagnitude > 0.001f)
                    _player.transform.position = pos;
            }
        }

        private void EnsureSceneUiAndMobileControls()
        {
            Canvas canvas = null;
            Transform safeArea = null;

            GameObject canvasGo = GameObject.Find("UI Canvas");
            if (canvasGo != null)
            {
                canvas = canvasGo.GetComponent<Canvas>();
                safeArea = canvasGo.transform.Find("SafeArea");
            }

            if (canvas == null)
                canvas = UiHelpers.CreateResponsiveCanvas("StoryHudCanvas", 10);

            if (safeArea == null)
                safeArea = UiHelpers.CreateSafeAreaRoot(canvas.transform);

            // Full-screen low-cost tint & FX flash overlays placed at sibling index 0 inside SafeArea
            _ambientTintOverlay = CreateOverlayImage("AmbientTintOverlay", canvas.transform, 0, Color.clear);
            _fxOverlay = CreateOverlayImage("ScreenFxOverlay", canvas.transform, 1, Color.clear);

            InteractionDetector2D detector = _player != null ? _player.GetComponent<InteractionDetector2D>() : null;
            ChapterExitPortal portal = FindFirstObjectByType<ChapterExitPortal>();

            _hud = canvas.GetComponentInChildren<HudController>(true);
            if (_hud == null)
            {
                _hud = canvas.gameObject.AddComponent<HudController>();
                _hud.BuildDefaultUi(safeArea);
            }
            _hud.BindWorldTargets(detector, portal);

            _dialogueView = canvas.GetComponentInChildren<DialogueView>(true);
            if (_dialogueView == null)
            {
                _dialogueView = canvas.gameObject.AddComponent<DialogueView>();
                _dialogueView.BuildDefaultUi(safeArea);
            }

            _pauseMenu = canvas.GetComponentInChildren<PauseMenuController>(true);
            if (_pauseMenu == null)
            {
                _pauseMenu = canvas.gameObject.AddComponent<PauseMenuController>();
                _pauseMenu.BuildDefaultUi(safeArea, _player != null ? _player.transform : null, _hud);
            }

            // Wire Pack SceneBuilder's MobileControls into an always-active MobileControlsOverlay on the Canvas.
            Transform mcRoot = safeArea.Find("MobileControls");
            if (mcRoot != null)
            {
                MobileControlsOverlay strayOnContainer = mcRoot.GetComponent<MobileControlsOverlay>();
                if (strayOnContainer != null)
                    Destroy(strayOnContainer);

                MobileControlsOverlay overlay = canvas.GetComponent<MobileControlsOverlay>() ??
                                               canvas.gameObject.AddComponent<MobileControlsOverlay>();
                OnScreenStick stick = mcRoot.GetComponentInChildren<OnScreenStick>(true);
                Transform interactTf = mcRoot.Find("InteractButton");
                Transform skipTf = mcRoot.Find("SkipButton");

                OnScreenButton interactBtn = interactTf != null ? interactTf.GetComponent<OnScreenButton>() : null;
                OnScreenButton skipBtn = skipTf != null ? skipTf.GetComponent<OnScreenButton>() : null;

                // PauseButton already carries an OnScreenButton (<Gamepad>/start); passing null avoids double-triggering Pause.
                overlay.BindRuntimeElements(mcRoot.gameObject, stick, interactBtn, skipBtn, null, null);
            }
        }

        private void CollectAndSetupBindings()
        {
            _bindings.Clear();
            RowbanicStoryBinding[] found = FindObjectsByType<RowbanicStoryBinding>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            _bindings.AddRange(found);

            foreach (RowbanicStoryBinding binding in _bindings)
            {
                if (binding == null)
                    continue;

                if (binding.kind == BindingKind.TriggerZone && binding.id == "zone_cafe_blocked")
                {
                    if (binding.transform.Find("CafeDoorBlocker") == null)
                    {
                        var blocker = new GameObject("CafeDoorBlocker");
                        blocker.transform.SetParent(binding.transform, false);
                        blocker.transform.localPosition = new Vector3(0f, 1.5f, 0f);
                        BoxCollider2D col = blocker.AddComponent<BoxCollider2D>();
                        col.isTrigger = false;
                        col.size = new Vector2(2.8f, 0.8f);
                    }
                }
            }
        }

        private void HandleFlagChanged(string flagKey, bool value)
        {
            if (GameServices.Dialogue != null && GameServices.Dialogue.IsRunning)
            {
                _visibilityDirty = true;
            }
            else
            {
                RefreshBindingStates(allowHideDuringDialogue: true);
            }

            if (flagKey == "got_tie" && value)
                CheckRowbanicOutfitUpgrade();
        }

        private void HandleDialogueEnded()
        {
            if (_visibilityDirty)
            {
                _visibilityDirty = false;
                RefreshBindingStates(allowHideDuringDialogue: true);
            }
        }

        private void RefreshBindingStates(bool allowHideDuringDialogue)
        {
            if (GameServices.Story == null)
                return;

            foreach (RowbanicStoryBinding binding in _bindings)
            {
                if (binding == null)
                    continue;

                if (binding.kind == BindingKind.Npc || binding.kind == BindingKind.TriggerZone)
                {
                    bool visible = binding.IsVisible(GameServices.Story.HasFlag);
                    if (visible)
                        binding.gameObject.SetActive(true);
                    else if (allowHideDuringDialogue)
                        binding.gameObject.SetActive(false);
                }
            }
        }

        private void CheckRowbanicOutfitUpgrade()
        {
            if (_suitApplied || GameServices.Story == null || !GameServices.Story.HasFlag("got_tie"))
                return;

            if (RowbanicCharacterSelection.Current != RowbanicCharacterVariant.Default || _player == null)
                return;

            SimpleDirectionalSpriteAnimator anim = _player.GetComponent<SimpleDirectionalSpriteAnimator>();
            if (anim == null)
                return;

            if (_suitWalkSprites == null)
            {
                var list = new List<Sprite>(16);
                for (int i = 0; i < 16; i++)
                {
                    Sprite frame = PackArtCatalog.TryGetSprite("rowbanic_suit_walk_" + i);
                    if (frame != null)
                        list.Add(frame);
                }
                _suitWalkSprites = list.ToArray();
            }

            if (_suitWalkSprites.Length >= 16)
            {
                anim.sheet = _suitWalkSprites;
                _suitApplied = true;
            }
        }

        private void HandleLineEffectsRequested(DialogueLineData line)
        {
            if (line == null)
                return;

            if (!string.IsNullOrWhiteSpace(line.giveItem) && _hud != null)
            {
                string itemName = GameServices.Story != null
                    ? GameServices.Story.GetItemDisplayName(line.giveItem)
                    : line.giveItem;
                _hud.ShowToast($"Obtained: {itemName}", 2.4f);
            }

            if (!string.IsNullOrWhiteSpace(line.background) && _backgroundRenderer != null)
            {
                Sprite nextBg = PackArtCatalog.TryGetSprite(line.background);
                if (nextBg != null)
                    _backgroundRenderer.sprite = nextBg;
            }

            if (!string.IsNullOrWhiteSpace(line.fx))
            {
                if (_fxCoroutine != null)
                    StopCoroutine(_fxCoroutine);
                _fxCoroutine = StartCoroutine(PlayFxRoutine(line.fx));
            }
        }

        private IEnumerator PlayFxRoutine(string fx)
        {
            switch (fx)
            {
                case "screenshake":
                    yield return ShakeCamera(0.28f, 0.22f);
                    break;
                case "glitch":
                    StartCoroutine(FlashOverlay(new Color(1f, 0.25f, 0.68f, 0.28f), 0.22f));
                    yield return ShakeCamera(0.22f, 0.14f);
                    break;
                case "flash_white":
                    yield return FlashOverlay(new Color(1f, 1f, 1f, 0.72f), 0.35f);
                    break;
                case "fade_dusk":
                    SetAmbientTint(new Color(0.18f, 0.12f, 0.30f, 0.24f));
                    break;
                case "tint_dark":
                    SetAmbientTint(new Color(0.03f, 0.04f, 0.10f, 0.42f));
                    break;
                case "sunrise":
                    SetAmbientTint(new Color(1f, 0.85f, 0.48f, 0.08f));
                    yield return FlashOverlay(new Color(1f, 0.90f, 0.55f, 0.55f), 0.55f);
                    break;
                case "sparkle":
                    yield return FlashOverlay(new Color(0.45f, 0.92f, 1f, 0.34f), 0.35f);
                    break;
            }
        }

        private void SetAmbientTint(Color color)
        {
            if (_ambientTintOverlay != null)
                _ambientTintOverlay.color = color;
        }

        private IEnumerator FlashOverlay(Color startColor, float duration)
        {
            if (_fxOverlay == null)
                yield break;

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                Color c = startColor;
                c.a = Mathf.Lerp(startColor.a, 0f, t);
                _fxOverlay.color = c;
                yield return null;
            }

            _fxOverlay.color = Color.clear;
        }

        private IEnumerator ShakeCamera(float duration, float magnitude)
        {
            Camera cam = Camera.main;
            if (cam == null)
                yield break;

            if (_cameraFollow != null)
                _cameraFollow.enabled = false;

            Vector3 origin = cam.transform.position;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float damp = 1f - Mathf.Clamp01(elapsed / duration);
                float dx = Mathf.Sin(elapsed * 75f) * magnitude * damp;
                float dy = Mathf.Cos(elapsed * 63f) * magnitude * damp;
                cam.transform.position = new Vector3(origin.x + dx, origin.y + dy, origin.z);
                yield return null;
            }

            cam.transform.position = origin;
            if (_cameraFollow != null)
                _cameraFollow.enabled = true;
        }

        private static Image CreateOverlayImage(string name, Transform parent, int siblingIndex, Color color)
        {
            RectTransform rect = UiHelpers.CreateRectTransform(name, parent);
            rect.SetSiblingIndex(siblingIndex);
            UiHelpers.StretchFull(rect);
            Image img = rect.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }
    }
}
