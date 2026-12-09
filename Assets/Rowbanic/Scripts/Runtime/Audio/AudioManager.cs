using Rowbanic.Core;
using Rowbanic.Persistence;
using UnityEngine;

namespace Rowbanic.Audio
{
    /// <summary>
    /// Plays looping BGM and one-shot SFX cues loaded by resource key or Inspector override.
    /// </summary>
    public sealed class AudioManager : MonoBehaviour
    {
        private AudioSource _bgmSource;
        private AudioSource _sfxSource;
        private string _currentBgmKey = string.Empty;

        private float _masterVolume = 0.85f;
        private float _musicVolume = 0.7f;
        private float _sfxVolume = 0.9f;

        private void Awake()
        {
            EnsureSources();
        }

        public void ApplySettings(GameSettingsData settings)
        {
            if (settings == null)
                return;

            _masterVolume = settings.masterVolume;
            _musicVolume = settings.musicVolume;
            _sfxVolume = settings.sfxVolume;
            UpdateVolumes();
        }

        public void PlayBgm(string resourceKey, AudioClip clipOverride = null)
        {
            EnsureSources();
            if (clipOverride == null && _currentBgmKey == resourceKey && _bgmSource.isPlaying)
                return;

            AudioClip clip = AssetCatalog.LoadAudioClip(resourceKey, clipOverride);
            if (clip == null)
                return;

            _currentBgmKey = resourceKey ?? clip.name;
            _bgmSource.clip = clip;
            _bgmSource.loop = true;
            UpdateVolumes();
            _bgmSource.Play();
        }

        public void StopBgm()
        {
            _currentBgmKey = string.Empty;
            if (_bgmSource != null)
                _bgmSource.Stop();
        }

        public void PlaySfx(string resourceKey, AudioClip clipOverride = null, float volumeScale = 1f)
        {
            EnsureSources();
            AudioClip clip = AssetCatalog.LoadAudioClip(resourceKey, clipOverride);
            if (clip == null)
                return;

            _sfxSource.PlayOneShot(clip, Mathf.Clamp01(_masterVolume * _sfxVolume * volumeScale));
        }

        private void EnsureSources()
        {
            if (_bgmSource == null)
            {
                _bgmSource = gameObject.AddComponent<AudioSource>();
                _bgmSource.playOnAwake = false;
                _bgmSource.loop = true;
            }

            if (_sfxSource == null)
            {
                _sfxSource = gameObject.AddComponent<AudioSource>();
                _sfxSource.playOnAwake = false;
                _sfxSource.loop = false;
            }

            UpdateVolumes();
        }

        private void UpdateVolumes()
        {
            if (_bgmSource != null)
                _bgmSource.volume = _masterVolume * _musicVolume;
        }
    }
}
