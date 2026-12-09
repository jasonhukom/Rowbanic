using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Rowbanic.Core
{
    /// <summary>
    /// Handles scene transitions across Boot, MainMenu, and Story Mode chapters.
    /// </summary>
    public sealed class SceneFlowController
    {
        public const string BootSceneName = "Boot";
        public const string MainMenuSceneName = "MainMenu";
        public const string Chapter01SceneName = "Chapter01_Prologue";

        public event Action<string> OnSceneLoadRequested;

        /// <summary>
        /// Loads a target scene if registered in Build Settings.
        /// </summary>
        public bool LoadScene(string sceneName)
        {
            if (string.IsNullOrWhiteSpace(sceneName))
            {
                Debug.LogWarning("[Rowbanic] Cannot load an empty scene name.");
                return false;
            }

            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogWarning(
                    $"[Rowbanic] Scene '{sceneName}' is not in Build Settings. " +
                    "Use Rowbanic -> Setup -> Sync Build Settings in Unity Editor.");
                return false;
            }

            OnSceneLoadRequested?.Invoke(sceneName);
            Time.timeScale = 1f;
            SceneManager.LoadScene(sceneName);
            return true;
        }

        public bool LoadMainMenu() => LoadScene(MainMenuSceneName);

        public bool LoadChapterScene(string sceneName) =>
            LoadScene(string.IsNullOrWhiteSpace(sceneName) ? Chapter01SceneName : sceneName);
    }
}
