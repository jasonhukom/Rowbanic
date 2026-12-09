using System;
using Rowbanic.Core;
using Rowbanic.Persistence;
using UnityEngine;
using UnityEngine.UI;

namespace Rowbanic.UI
{
    /// <summary>
    /// Reusable audio & cross-platform controls settings panel shared by Main Menu and Pause Menu.
    /// </summary>
    public sealed class SettingsPanelController : MonoBehaviour
    {
        private GameObject _rootPanel;
        private Slider _masterSlider;
        private Slider _musicSlider;
        private Slider _sfxSlider;
        private Text _mobileModeButtonLabel;
        private Action _onCloseCallback;

        public bool IsOpen => _rootPanel != null && _rootPanel.activeSelf;

        public void BuildDefaultUi(Transform parent, Action onClose = null)
        {
            _onCloseCallback = onClose;

            Image overlay = UiHelpers.CreatePanel("SettingsPanel", parent, new Color(0.05f, 0.07f, 0.12f, 0.96f));
            RectTransform rect = overlay.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(760f, 580f);
            _rootPanel = overlay.gameObject;

            VerticalLayoutGroup layout = _rootPanel.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(40, 40, 32, 32);
            layout.spacing = 22f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            Text header = UiHelpers.CreateText(
                "Header",
                rect,
                "SETTINGS",
                36,
                TextAnchor.MiddleCenter,
                UiHelpers.AccentGold,
                FontStyle.Bold);
            header.rectTransform.sizeDelta = new Vector2(0f, 54f);

            GameSettingsData current = GameServices.Settings != null
                ? GameServices.Settings.Current
                : new GameSettingsData();

            _masterSlider = AddSliderRow(rect, "Master Volume", current.masterVolume, value =>
                GameServices.Settings?.UpdateAndSave(s => s.masterVolume = value));

            _musicSlider = AddSliderRow(rect, "Music Volume", current.musicVolume, value =>
                GameServices.Settings?.UpdateAndSave(s => s.musicVolume = value));

            _sfxSlider = AddSliderRow(rect, "SFX Volume", current.sfxVolume, value =>
                GameServices.Settings?.UpdateAndSave(s => s.sfxVolume = value));

            Button mobileModeBtn = UiHelpers.CreateButton(
                "MobileControlsModeButton",
                rect,
                FormatMobileModeLabel(current.mobileControlsMode),
                CycleMobileControlsMode,
                new Vector2(0f, 64f),
                26);
            _mobileModeButtonLabel = mobileModeBtn.GetComponentInChildren<Text>();

            UiHelpers.CreateButton(
                "CloseSettingsButton",
                rect,
                "Back",
                Close,
                new Vector2(0f, 64f),
                28);

            _rootPanel.SetActive(false);
        }

        public void Open()
        {
            if (_rootPanel == null)
                return;

            SyncFromSettings();
            _rootPanel.SetActive(true);
        }

        public void Close()
        {
            if (_rootPanel != null)
                _rootPanel.SetActive(false);

            _onCloseCallback?.Invoke();
        }

        private void SyncFromSettings()
        {
            if (GameServices.Settings == null)
                return;

            GameSettingsData current = GameServices.Settings.Current;
            if (_masterSlider != null) _masterSlider.SetValueWithoutNotify(current.masterVolume);
            if (_musicSlider != null) _musicSlider.SetValueWithoutNotify(current.musicVolume);
            if (_sfxSlider != null) _sfxSlider.SetValueWithoutNotify(current.sfxVolume);
            if (_mobileModeButtonLabel != null)
                _mobileModeButtonLabel.text = FormatMobileModeLabel(current.mobileControlsMode);
        }

        private void CycleMobileControlsMode()
        {
            if (GameServices.Settings == null)
                return;

            GameServices.Settings.UpdateAndSave(s =>
            {
                s.mobileControlsMode = (MobileControlsVisibilityMode)(((int)s.mobileControlsMode + 1) % 3);
            });

            if (_mobileModeButtonLabel != null)
                _mobileModeButtonLabel.text = FormatMobileModeLabel(GameServices.Settings.Current.mobileControlsMode);
        }

        private static string FormatMobileModeLabel(MobileControlsVisibilityMode mode)
        {
            return $"Touch Controls: {mode}";
        }

        private static Slider AddSliderRow(Transform parent, string label, float initialValue, Action<float> onChanged)
        {
            RectTransform row = UiHelpers.CreateRectTransform(label + "Row", parent);
            row.sizeDelta = new Vector2(0f, 48f);

            HorizontalLayoutGroup hLayout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hLayout.spacing = 20f;
            hLayout.childAlignment = TextAnchor.MiddleLeft;
            hLayout.childControlWidth = false;
            hLayout.childControlHeight = true;
            hLayout.childForceExpandWidth = false;

            Text text = UiHelpers.CreateText("Label", row, label, 26, TextAnchor.MiddleLeft);
            text.rectTransform.sizeDelta = new Vector2(260f, 44f);

            Slider slider = UiHelpers.CreateSlider("Slider", row, 0f, 1f, initialValue);
            slider.onValueChanged.AddListener(v => onChanged?.Invoke(v));
            return slider;
        }
    }
}
