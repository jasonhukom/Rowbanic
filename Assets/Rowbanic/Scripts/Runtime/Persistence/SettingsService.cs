using System;
using Rowbanic.Core;
using UnityEngine;

namespace Rowbanic.Persistence
{
    /// <summary>
    /// Persistent user preferences for audio, dialogue speed, and cross-platform controls.
    /// </summary>
    [Serializable]
    public sealed class GameSettingsData
    {
        public float masterVolume = 0.85f;
        public float musicVolume = 0.7f;
        public float sfxVolume = 0.9f;
        public float dialogueCharactersPerSecond = 45f;
        public MobileControlsVisibilityMode mobileControlsMode = MobileControlsVisibilityMode.Auto;
        public bool fullscreenOnDesktop = true;

        public void Clamp()
        {
            masterVolume = Mathf.Clamp01(masterVolume);
            musicVolume = Mathf.Clamp01(musicVolume);
            sfxVolume = Mathf.Clamp01(sfxVolume);
            dialogueCharactersPerSecond = Mathf.Clamp(dialogueCharactersPerSecond, 15f, 160f);
        }

        public GameSettingsData Clone()
        {
            return new GameSettingsData
            {
                masterVolume = masterVolume,
                musicVolume = musicVolume,
                sfxVolume = sfxVolume,
                dialogueCharactersPerSecond = dialogueCharactersPerSecond,
                mobileControlsMode = mobileControlsMode,
                fullscreenOnDesktop = fullscreenOnDesktop
            };
        }
    }

    public interface ISettingsStorage
    {
        string Read(string key);
        void Write(string key, string value);
    }

    public sealed class PlayerPrefsSettingsStorage : ISettingsStorage
    {
        public string Read(string key) => PlayerPrefs.GetString(key, string.Empty);

        public void Write(string key, string value)
        {
            PlayerPrefs.SetString(key, value);
            PlayerPrefs.Save();
        }
    }

    /// <summary>
    /// Manages loading, updating, clamping, and persisting user settings.
    /// </summary>
    public sealed class SettingsService
    {
        private const string StorageKey = "Rowbanic_Settings_V1";
        private readonly ISettingsStorage _storage;

        public GameSettingsData Current { get; private set; } = new GameSettingsData();

        public event Action<GameSettingsData> OnSettingsChanged;

        public SettingsService(ISettingsStorage storage)
        {
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
        }

        public void Load()
        {
            string raw = _storage.Read(StorageKey);
            if (!string.IsNullOrWhiteSpace(raw))
            {
                try
                {
                    GameSettingsData parsed = JsonUtility.FromJson<GameSettingsData>(raw);
                    if (parsed != null)
                    {
                        parsed.Clamp();
                        Current = parsed;
                        return;
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[Rowbanic] Failed to parse settings JSON, restoring defaults: {ex.Message}");
                }
            }

            Current = new GameSettingsData();
            Current.Clamp();
        }

        public void UpdateAndSave(Action<GameSettingsData> mutator)
        {
            if (mutator == null)
                throw new ArgumentNullException(nameof(mutator));

            GameSettingsData next = Current.Clone();
            mutator(next);
            next.Clamp();
            Current = next;

            _storage.Write(StorageKey, JsonUtility.ToJson(Current));
            OnSettingsChanged?.Invoke(Current);
        }
    }
}
