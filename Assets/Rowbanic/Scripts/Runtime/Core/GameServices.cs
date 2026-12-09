using Rowbanic.Audio;
using Rowbanic.Dialogue;
using Rowbanic.Input;
using Rowbanic.Persistence;
using Rowbanic.Story;

namespace Rowbanic.Core
{
    /// <summary>
    /// Lightweight central service locator for core Rowbanic subsystems.
    /// </summary>
    public static class GameServices
    {
        public static PlatformService Platform { get; private set; }
        public static SettingsService Settings { get; private set; }
        public static SaveSystem SaveSystem { get; private set; }
        public static StoryDirector Story { get; private set; }
        public static DialogueRunner Dialogue { get; private set; }
        public static IGameInputSource Input { get; private set; }
        public static AudioManager Audio { get; private set; }
        public static SceneFlowController SceneFlow { get; private set; }
        public static GameBootstrapper Bootstrapper { get; private set; }

        public static bool IsInitialized { get; private set; }

        public static void RegisterCore(
            PlatformService platform,
            SettingsService settings,
            SaveSystem saveSystem,
            StoryDirector story,
            DialogueRunner dialogue,
            IGameInputSource input,
            AudioManager audio,
            SceneFlowController sceneFlow,
            GameBootstrapper bootstrapper)
        {
            Platform = platform;
            Settings = settings;
            SaveSystem = saveSystem;
            Story = story;
            Dialogue = dialogue;
            Input = input;
            Audio = audio;
            SceneFlow = sceneFlow;
            Bootstrapper = bootstrapper;
            IsInitialized = true;
        }

        public static void ResetForTesting()
        {
            Platform = null;
            Settings = null;
            SaveSystem = null;
            Story = null;
            Dialogue = null;
            Input = null;
            Audio = null;
            SceneFlow = null;
            Bootstrapper = null;
            IsInitialized = false;
        }
    }
}
