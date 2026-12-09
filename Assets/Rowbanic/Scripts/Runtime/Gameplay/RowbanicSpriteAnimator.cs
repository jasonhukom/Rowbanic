using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Rowbanic.Gameplay
{
    /// <summary>
    /// Runtime sprite-sheet animator for Rowbanic (char_rowbanic_sheet + char_rowbanic_sheet.json).
    /// Slices 64x64 animation rows from Resources on demand and drives either a SpriteRenderer or UI Image.
    /// </summary>
    public sealed class RowbanicSpriteAnimator : MonoBehaviour
    {
        private const string SheetResourcePath = "Art/Characters/char_rowbanic_sheet";
        private const string FallbackMenuSpritePath = "Art/Characters/char_rowbanic_menu";
        private const float DefaultBlinkFps = 10f;

#pragma warning disable 0649
        [Serializable]
        private sealed class SpriteSheetManifest
        {
            public int cell_width;
            public int cell_height;
            public int columns;
            public int rows;
            public AnimationEntry[] animations;
        }

        [Serializable]
        private sealed class AnimationEntry
        {
            public string name;
            public int row;
            public int frames;
        }
#pragma warning restore 0649

        private readonly struct CacheKey : IEquatable<CacheKey>
        {
            public readonly int TextureInstanceId;
            public readonly int PpuHundredths;

            public CacheKey(int textureInstanceId, int ppuHundredths)
            {
                TextureInstanceId = textureInstanceId;
                PpuHundredths = ppuHundredths;
            }

            public bool Equals(CacheKey other) =>
                TextureInstanceId == other.TextureInstanceId && PpuHundredths == other.PpuHundredths;

            public override bool Equals(object obj) => obj is CacheKey other && Equals(other);
            public override int GetHashCode() => (TextureInstanceId * 397) ^ PpuHundredths;
        }

        private static readonly Dictionary<CacheKey, Dictionary<string, Sprite[]>> SheetCache =
            new Dictionary<CacheKey, Dictionary<string, Sprite[]>>();

        [SerializeField] private SpriteRenderer targetRenderer;
        [SerializeField] private Image targetImage;
        [SerializeField] private float pixelsPerUnit = 32f;
        [SerializeField] private bool autoBlinkOnIdle = true;
        [SerializeField] private bool useUnscaledTime;

        private Dictionary<string, Sprite[]> _animations;
        private string _currentAnimation = string.Empty;
        private float _currentFps = 8f;
        private bool _loop = true;
        private bool _isPlayingBlink;
        private int _frameIndex;
        private float _frameTimer;
        private float _nextBlinkTimer = 3.2f;
        private bool _initialized;

        public string CurrentAnimation => _currentAnimation;

        /// <summary>
        /// Explicitly binds targets and PPU, then ensures the sprite sheet is loaded.
        /// </summary>
        public void Configure(
            SpriteRenderer spriteRenderer,
            Image uiImage = null,
            float targetPixelsPerUnit = 32f,
            bool enableAutoBlink = true,
            bool unscaledTime = false)
        {
            targetRenderer = spriteRenderer;
            targetImage = uiImage;
            pixelsPerUnit = Mathf.Max(1f, targetPixelsPerUnit);
            autoBlinkOnIdle = enableAutoBlink;
            useUnscaledTime = unscaledTime;

            if (targetImage != null)
                targetImage.preserveAspect = true;

            _initialized = false;
            EnsureInitialized();
            if (string.IsNullOrEmpty(_currentAnimation))
                Play("idle", 6f, loop: true);
            else
                ApplyCurrentFrame();
        }

        /// <summary>
        /// Plays the named animation from char_rowbanic_sheet.json.
        /// </summary>
        public void Play(string animationName, float fps = 8f, bool loop = true, bool resetIfSame = false)
        {
            if (string.IsNullOrEmpty(animationName))
                animationName = "idle";

            EnsureInitialized();

            if (_animations == null || !_animations.ContainsKey(animationName))
            {
                if (_animations != null && _animations.ContainsKey("idle"))
                    animationName = "idle";
                else
                    return;
            }

            if (animationName != "idle")
                _isPlayingBlink = false;

            if (!resetIfSame && !_isPlayingBlink && _currentAnimation == animationName)
            {
                _currentFps = Mathf.Max(0.1f, fps);
                _loop = loop;
                return;
            }

            _currentAnimation = animationName;
            _currentFps = Mathf.Max(0.1f, fps);
            _loop = loop;
            _isPlayingBlink = false;
            _frameIndex = 0;
            _frameTimer = 0f;
            ApplyCurrentFrame();
        }

        private void Awake()
        {
            if (targetRenderer == null)
                targetRenderer = GetComponent<SpriteRenderer>();

            if (targetImage == null)
                targetImage = GetComponent<Image>();

            if (targetImage != null && targetRenderer == null)
            {
                if (Mathf.Approximately(pixelsPerUnit, 32f))
                    pixelsPerUnit = 100f;
                targetImage.preserveAspect = true;
                useUnscaledTime = true;
            }

            EnsureInitialized();
            if (string.IsNullOrEmpty(_currentAnimation))
                Play("idle", 6f, loop: true);
        }

        private void Update()
        {
            EnsureInitialized();
            if (_animations == null || _animations.Count == 0)
                return;

            float dt = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            if (dt <= 0f)
                return;

            if (autoBlinkOnIdle && !_isPlayingBlink && _currentAnimation == "idle" && _animations.ContainsKey("blink"))
            {
                _nextBlinkTimer -= dt;
                if (_nextBlinkTimer <= 0f)
                {
                    _isPlayingBlink = true;
                    _frameIndex = 0;
                    _frameTimer = 0f;
                    _nextBlinkTimer = UnityEngine.Random.Range(2.8f, 4.6f);
                    ApplyCurrentFrame();
                }
            }

            string activeName = _isPlayingBlink ? "blink" : _currentAnimation;
            if (!_animations.TryGetValue(activeName, out Sprite[] frames) || frames == null || frames.Length == 0)
                return;

            float fps = _isPlayingBlink ? DefaultBlinkFps : _currentFps;
            float frameDuration = 1f / Mathf.Max(0.1f, fps);
            _frameTimer += dt;

            if (_frameTimer < frameDuration)
                return;

            int steps = Mathf.FloorToInt(_frameTimer / frameDuration);
            _frameTimer -= steps * frameDuration;

            if (_isPlayingBlink)
            {
                _frameIndex += steps;
                if (_frameIndex >= frames.Length)
                {
                    _isPlayingBlink = false;
                    _frameIndex = 0;
                }

                ApplyCurrentFrame();
                return;
            }

            if (frames.Length == 1)
                return;

            if (_loop)
            {
                _frameIndex = (_frameIndex + steps) % frames.Length;
            }
            else
            {
                _frameIndex = Mathf.Min(_frameIndex + steps, frames.Length - 1);
            }

            ApplyCurrentFrame();
        }

        private void EnsureInitialized()
        {
            if (_initialized)
                return;

            _initialized = true;
            _animations = LoadOrBuildAnimations(pixelsPerUnit);

            if (_animations == null || _animations.Count == 0)
            {
                Sprite fallback = Resources.Load<Sprite>(FallbackMenuSpritePath);
                if (fallback != null)
                {
                    _animations = new Dictionary<string, Sprite[]>(StringComparer.OrdinalIgnoreCase)
                    {
                        { "idle", new[] { fallback } }
                    };
                }
            }
        }

        private void ApplyCurrentFrame()
        {
            if (_animations == null)
                return;

            string activeName = _isPlayingBlink && _animations.ContainsKey("blink")
                ? "blink"
                : _currentAnimation;

            if (string.IsNullOrEmpty(activeName) || !_animations.TryGetValue(activeName, out Sprite[] frames) || frames == null || frames.Length == 0)
            {
                if (!_animations.TryGetValue("idle", out frames) || frames == null || frames.Length == 0)
                    return;
            }

            int idx = Mathf.Clamp(_frameIndex, 0, frames.Length - 1);
            Sprite sprite = frames[idx];
            if (sprite == null)
                return;

            if (targetRenderer != null)
                targetRenderer.sprite = sprite;

            if (targetImage != null)
                targetImage.sprite = sprite;
        }

        private static Dictionary<string, Sprite[]> LoadOrBuildAnimations(float ppu)
        {
            Texture2D texture = Resources.Load<Texture2D>(SheetResourcePath);
            TextAsset jsonAsset = Resources.Load<TextAsset>(SheetResourcePath);
            if (texture == null || jsonAsset == null || string.IsNullOrEmpty(jsonAsset.text))
                return null;

            CacheKey key = new CacheKey(texture.GetInstanceID(), Mathf.RoundToInt(ppu * 100f));
            if (SheetCache.TryGetValue(key, out Dictionary<string, Sprite[]> cached) && IsCacheValid(cached))
                return cached;

            SpriteSheetManifest manifest = JsonUtility.FromJson<SpriteSheetManifest>(jsonAsset.text);
            if (manifest == null || manifest.animations == null || manifest.animations.Length == 0)
                return null;

            int cellW = manifest.cell_width > 0 ? manifest.cell_width : 64;
            int cellH = manifest.cell_height > 0 ? manifest.cell_height : 64;
            int texWidth = texture.width;
            int texHeight = texture.height;

            var dict = new Dictionary<string, Sprite[]>(StringComparer.OrdinalIgnoreCase);
            foreach (AnimationEntry entry in manifest.animations)
            {
                if (entry == null || string.IsNullOrEmpty(entry.name) || entry.frames <= 0)
                    continue;

                // JSON row 0 is at the top of the image; Unity textures have (0,0) at the bottom-left.
                float rectY = texHeight - (entry.row + 1) * cellH;
                if (rectY < 0f || rectY + cellH > texHeight)
                    continue;

                var list = new List<Sprite>(entry.frames);
                for (int col = 0; col < entry.frames; col++)
                {
                    float rectX = col * cellW;
                    if (rectX < 0f || rectX + cellW > texWidth)
                        break;

                    Sprite frame = Sprite.Create(
                        texture,
                        new Rect(rectX, rectY, cellW, cellH),
                        new Vector2(0.5f, 0.5f),
                        ppu,
                        0,
                        SpriteMeshType.FullRect);
                    frame.name = $"char_rowbanic_{entry.name}_{col}";
                    list.Add(frame);
                }

                if (list.Count > 0)
                    dict[entry.name] = list.ToArray();
            }

            if (dict.Count > 0)
                SheetCache[key] = dict;

            return dict;
        }

        private static bool IsCacheValid(Dictionary<string, Sprite[]> cached)
        {
            if (cached == null || cached.Count == 0)
                return false;

            foreach (KeyValuePair<string, Sprite[]> kv in cached)
            {
                if (kv.Value != null && kv.Value.Length > 0 && kv.Value[0] != null)
                    return true;
            }

            return false;
        }
    }
}
