using Rowbanic.Core;
using UnityEngine;

namespace Rowbanic.UI
{
    /// <summary>
    /// Entry component for the MainMenu scene.
    /// </summary>
    public sealed class MainMenuSceneEntry : MonoBehaviour
    {
        [SerializeField] private MainMenuController mainMenuOverride = null;

        private void Start()
        {
            GameBootstrapper bootstrapper = GameBootstrapper.EnsureInitialized();
            bootstrapper.SetState(GameState.MainMenu);

            MainMenuController controller = mainMenuOverride != null
                ? mainMenuOverride
                : FindFirstObjectByType<MainMenuController>();

            if (controller == null)
                controller = new GameObject("MainMenuController").AddComponent<MainMenuController>();

            controller.InitializeUi();
        }
    }
}
