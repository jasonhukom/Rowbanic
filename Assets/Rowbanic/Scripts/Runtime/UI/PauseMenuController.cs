using Rowbanic.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Rowbanic.UI
{
    /// <summary>
    /// Handles in-game pause menu, save progress action, settings submenu, and returning to Main Menu.
    /// </summary>
    public sealed class PauseMenuController : MonoBehaviour
    {
        private GameObject _pauseRoot;
        private SettingsPanelController _settingsPanel;
        private Transform _playerTransform;
        private HudController _hud;

        public void BuildDefaultUi(Transform safeAreaRoot, Transform playerTransform, HudController hud)
        {
            _playerTransform = playerTransform;
            _hud = hud;

            Image panel = UiHelpers.CreatePanel("PausePanel", safeAreaRoot, new Color(0.05f, 0.08f, 0.14f, 0.95f));
            RectTransform rect = panel.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(560f, 470f);
            _pauseRoot = panel.gameObject;

            VerticalLayoutGroup layout = _pauseRoot.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(40, 40, 32, 32);
            layout.spacing = 18f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            Text header = UiHelpers.CreateText(
                "Header",
                rect,
                "PAUSED",
                36,
                TextAnchor.MiddleCenter,
                UiHelpers.AccentGold,
                FontStyle.Bold);
            header.rectTransform.sizeDelta = new Vector2(0f, 52f);

            UiHelpers.CreateButton("ResumeButton", rect, "Resume", Resume, new Vector2(0f, 64f));
            UiHelpers.CreateButton("SaveButton", rect, "Save Progress", SaveGame, new Vector2(0f, 64f));
            UiHelpers.CreateButton("SettingsButton", rect, "Settings", OpenSettings, new Vector2(0f, 64f));
            UiHelpers.CreateButton("MainMenuButton", rect, "Return to Main Menu", ReturnToMainMenu, new Vector2(0f, 64f));

            _settingsPanel = gameObject.AddComponent<SettingsPanelController>();
            _settingsPanel.BuildDefaultUi(safeAreaRoot, () =>
            {
                if (_pauseRoot != null &&
                    GameServices.Bootstrapper != null &&
                    GameServices.Bootstrapper.CurrentState == GameState.Paused)
                {
                    _pauseRoot.SetActive(true);
                }
            });

            _pauseRoot.SetActive(false);
        }

        private void OnEnable()
        {
            if (GameServices.Input != null)
            {
                GameServices.Input.OnPausePressed -= TogglePause;
                GameServices.Input.OnPausePressed += TogglePause;
            }
        }

        private void Start()
        {
            OnEnable();
        }

        private void OnDisable()
        {
            if (GameServices.Input != null)
                GameServices.Input.OnPausePressed -= TogglePause;
        }

        public void TogglePause()
        {
            if (GameServices.Bootstrapper == null)
                return;

            GameState state = GameServices.Bootstrapper.CurrentState;
            if (state == GameState.Playing)
            {
                GameServices.Bootstrapper.SetState(GameState.Paused);
                if (_pauseRoot != null) _pauseRoot.SetActive(true);
            }
            else if (state == GameState.Paused)
            {
                Resume();
            }
        }

        public void Resume()
        {
            if (_settingsPanel != null && _settingsPanel.IsOpen)
                _settingsPanel.Close();

            if (_pauseRoot != null)
                _pauseRoot.SetActive(false);

            if (GameServices.Bootstrapper != null && GameServices.Bootstrapper.CurrentState == GameState.Paused)
                GameServices.Bootstrapper.SetState(GameState.Playing);
        }

        private void SaveGame()
        {
            Vector3 pos = _playerTransform != null ? _playerTransform.position : Vector3.zero;
            bool ok = GameServices.Bootstrapper != null && GameServices.Bootstrapper.SaveCurrentProgress(0, pos);
            _hud?.ShowToast(ok ? "Story Progress Saved!" : "Unable to save right now.");
        }

        private void OpenSettings()
        {
            if (_pauseRoot != null) _pauseRoot.SetActive(false);
            _settingsPanel?.Open();
        }

        private void ReturnToMainMenu()
        {
            if (GameServices.Bootstrapper != null)
                GameServices.Bootstrapper.SetState(GameState.MainMenu);

            GameServices.SceneFlow?.LoadMainMenu();
        }
    }
}
