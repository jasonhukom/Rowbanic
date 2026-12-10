using System;
using System.IO;
using Rowbanic.Audio;
using Rowbanic.Dialogue;
using Rowbanic.Input;
using Rowbanic.Persistence;
using Rowbanic.Story;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Rowbanic.Core
{
    /// <summary>
    /// Root persistent bootstrapper initializing all Rowbanic: Story Mode subsystems.
    /// Safe to call from any scene (Boot, MainMenu, or directly inside a Chapter scene).
    /// </summary>
    [DefaultExecutionOrder(-500)]
    public sealed class GameBootstrapper : MonoBehaviour
    {
        [Header("Optional Inspector Overrides")]
        [SerializeField] private InputActionAsset inputActionsOverride = null;

        private UnityGameInputSource _ownedInputSource;

        public GameState CurrentState { get; private set; } = GameState.Boot;

        public event Action<GameState> OnGameStateChanged;

        /// <summary>
        /// Ensures core services are initialized exactly once across scenes.
        /// </summary>
        public static GameBootstrapper EnsureInitialized()
        {
            if (GameServices.IsInitialized && GameServices.Bootstrapper != null)
                return GameServices.Bootstrapper;

            GameBootstrapper existing = FindFirstObjectByType<GameBootstrapper>();
            if (existing != null)
            {
                existing.InitializeIfNeeded();
                return existing;
            }

            var root = new GameObject("RowbanicGameRoot");
            DontDestroyOnLoad(root);
            GameBootstrapper bootstrapper = root.AddComponent<GameBootstrapper>();
            bootstrapper.InitializeIfNeeded();
            return bootstrapper;
        }

        private void Awake()
        {
            if (GameServices.IsInitialized && GameServices.Bootstrapper != null && GameServices.Bootstrapper != this)
            {
                Destroy(gameObject);
                return;
            }

            DontDestroyOnLoad(gameObject);
            InitializeIfNeeded();
        }

        private void OnDestroy()
        {
            if (_ownedInputSource != null)
            {
                _ownedInputSource.Dispose();
                _ownedInputSource = null;
            }

            if (GameServices.Bootstrapper == this)
                GameServices.ResetForTesting();
        }

        public void InitializeIfNeeded()
        {
            if (GameServices.IsInitialized)
                return;

            var settings = new SettingsService(new PlayerPrefsSettingsStorage());
            settings.Load();

            var platform = PlatformService.CreateFromUnityEnvironment(settings.Current.mobileControlsMode);
            platform.ApplyPlatformPerformanceDefaults();

            string saveDirectory = Path.Combine(Application.persistentDataPath, "Saves");
            var saveSystem = new SaveSystem(saveDirectory);

            var story = new StoryDirector();
            story.LoadChaptersFromResources();

            var dialogue = new DialogueRunner(story);
            dialogue.LoadSequencesFromResources();

            var inputSource = new UnityGameInputSource(inputActionsOverride);
            _ownedInputSource = inputSource;
            inputSource.Enable();

            AudioManager audio = GetComponent<AudioManager>();
            if (audio == null)
                audio = gameObject.AddComponent<AudioManager>();
            audio.ApplySettings(settings.Current);

            var sceneFlow = new SceneFlowController();

            GameServices.RegisterCore(
                platform,
                settings,
                saveSystem,
                story,
                dialogue,
                inputSource,
                audio,
                sceneFlow,
                this);

            settings.OnSettingsChanged += OnSettingsUpdated;
            dialogue.OnDialogueStarted += _ => SetState(GameState.Dialogue);
            dialogue.OnDialogueEnded += HandleDialogueEnded;
        }

        private void OnSettingsUpdated(GameSettingsData data)
        {
            if (GameServices.Platform != null)
                GameServices.Platform.VisibilityMode = data.mobileControlsMode;

            if (GameServices.Audio != null)
                GameServices.Audio.ApplySettings(data);
        }

        private void HandleDialogueEnded()
        {
            if (CurrentState == GameState.Dialogue)
                SetState(GameState.Playing);
        }

        /// <summary>
        /// Updates the active game state and adjusts Time.timeScale when pausing.
        /// </summary>
        public void SetState(GameState nextState)
        {
            if (CurrentState == nextState)
                return;

            CurrentState = nextState;
            Time.timeScale = nextState == GameState.Paused ? 0f : 1f;
            OnGameStateChanged?.Invoke(nextState);
        }

        /// <summary>
        /// Starts a fresh Story Mode playthrough from Chapter 1.
        /// </summary>
        public bool StartNewStory(int saveSlot = 0)
        {
            InitializeIfNeeded();
            StoryChapterData firstChapter = GameServices.Story.GetFirstChapter();
            if (firstChapter == null)
            {
                Debug.LogError("[Rowbanic] No chapter definitions found under Resources/Data/Chapters.");
                return false;
            }

            GameServices.Story.ResetProgress();
            GameServices.Story.StartChapter(firstChapter.chapterId);

            SaveData initialSave = GameServices.Story.CreateSaveSnapshot(
                firstChapter.sceneName,
                Vector3.zero);
            GameServices.SaveSystem.Save(saveSlot, initialSave);

            SetState(GameState.Playing);
            return GameServices.SceneFlow.LoadChapterScene(firstChapter.sceneName);
        }

        /// <summary>
        /// Loads saved Story Mode progress from the specified slot and enters its scene.
        /// </summary>
        public bool ContinueStory(int saveSlot = 0)
        {
            InitializeIfNeeded();
            if (!GameServices.SaveSystem.TryLoad(saveSlot, out SaveData saveData))
                return false;

            GameServices.Story.ApplySaveSnapshot(saveData);
            SetState(GameState.Playing);
            return GameServices.SceneFlow.LoadChapterScene(saveData.sceneName);
        }

        /// <summary>
        /// Starts a specific unlocked chapter directly (used by Chapter Select).
        /// </summary>
        public bool StartChapter(string chapterId)
        {
            InitializeIfNeeded();
            if (!GameServices.Story.TryGetChapter(chapterId, out StoryChapterData chapter))
                return false;

            GameServices.Story.StartChapter(chapterId);
            SetState(GameState.Playing);
            return GameServices.SceneFlow.LoadChapterScene(chapter.sceneName);
        }

        /// <summary>
        /// Saves the current Story Mode state to the specified save slot.
        /// </summary>
        public bool SaveCurrentProgress(int saveSlot = 0, Vector3? playerPosition = null)
        {
            if (!GameServices.IsInitialized || GameServices.Story.ActiveChapter == null)
                return false;

            string activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            Vector3 pos = playerPosition ?? Vector3.zero;
            SaveData snapshot = GameServices.Story.CreateSaveSnapshot(activeScene, pos);
            return GameServices.SaveSystem.Save(saveSlot, snapshot);
        }
    }
}
