using Rowbanic.Core;
using UnityEngine;

namespace Rowbanic.UI
{
    /// <summary>
    /// Entry component for the Boot scene. Initializes core services and advances to MainMenu.
    /// </summary>
    public sealed class BootSceneEntry : MonoBehaviour
    {
        private void Start()
        {
            GameBootstrapper bootstrapper = GameBootstrapper.EnsureInitialized();
            bootstrapper.SetState(GameState.MainMenu);

            if (!GameServices.SceneFlow.LoadMainMenu())
            {
                var fallback = new GameObject("MainMenuController").AddComponent<MainMenuController>();
                fallback.InitializeUi();
            }
        }
    }
}
