using System;
using UnityEngine;
using UnityEngine.UI;

namespace Rowbanic.UI
{
    /// <summary>
    /// Builds and animates the layered, pixel-art title-screen landscape behind the menu UI.
    /// Uses pre-allocated sprite pools and Time.unscaledDeltaTime for mobile-friendly performance
    /// across desktop and narrow portrait aspect ratios.
    /// </summary>
    public sealed class AnimatedMenuBackground : MonoBehaviour
    {
        private const float ReferenceTileWidth = 1920f;
        private const float CloudWrapMargin = 260f;
        private const float HorizonGrassY = 196f;

        private struct CloudInstance
        {
            public RectTransform Rect;
            public Image Image;
            public Sprite DaySprite;
            public Sprite NightSprite;
            public float Speed;
            public float BaseYFromTop;
            public float BobAmplitude;
            public float BobFrequency;
            public float Phase;
            public bool MoveRight;
            public float BaseAlpha;
        }

        private struct TreeInstance
        {
            public RectTransform HostRect;
            public RectTransform TrunkRect;
            public RectTransform CanopyRect;
            public Image TrunkImage;
            public Image CanopyImage;
            public Sprite DayTrunk;
            public Sprite NightTrunk;
            public Sprite DayCanopy;
            public Sprite NightCanopy;
            public float BaseCanopyX;
            public float BaseCanopyY;
            public float GroundY;
            public float XNorm;
            public bool HideInPortrait;
            public float Phase;
            public float Speed;
            public float SwayAngles;
            public float SwayPixels;
        }

        private struct BushInstance
        {
            public RectTransform Rect;
            public Image Image;
            public Sprite DaySprite;
            public Sprite NightSprite;
            public float BaseX;
            public float GroundY;
            public float XNorm;
            public bool HideInPortrait;
            public float Phase;
            public float Speed;
        }

        private struct ThemedPropInstance
        {
            public Image Image;
            public Sprite DaySprite;
            public Sprite NightSprite;
            public float XNorm;
            public float GroundY;
            public bool HideInPortrait;
        }

        private enum AmbientKind
        {
            Mote,
            Leaf,
            WindWisp
        }

        private struct AmbientParticle
        {
            public RectTransform Rect;
            public Image Image;
            public AmbientKind Kind;
            public float XNorm;
            public float YPos;
            public float DriftXSpeed;
            public float DriftYSpeed;
            public float Phase;
            public float MaxAlpha;
            public float MinXNorm;
            public float MaxXNorm;
        }

        private RectTransform _backdropRoot;
        private Image _fallbackBackground;
        private Image _skyImage;
        private Sprite _daySkySprite;
        private Sprite _nightSkySprite;

        private Image _starsA;
        private Image _starsB;

        private RectTransform _celestialRect;
        private Image _celestialImage;
        private Sprite _sunSprite;
        private Sprite _moonSprite;
        private float _celestialBaseY;

        private readonly ThemedPropInstance[] _farHillTiles = new ThemedPropInstance[3];
        private readonly ThemedPropInstance[] _midHillTiles = new ThemedPropInstance[3];
        private readonly ThemedPropInstance[] _groundTiles = new ThemedPropInstance[3];

        private CloudInstance[] _clouds = Array.Empty<CloudInstance>();
        private TreeInstance[] _trees = Array.Empty<TreeInstance>();
        private BushInstance[] _bushes = Array.Empty<BushInstance>();
        private ThemedPropInstance[] _rocks = Array.Empty<ThemedPropInstance>();
        private AmbientParticle[] _ambient = Array.Empty<AmbientParticle>();

        private bool _isNight;
        private bool _hasLayeredSprites;
        private float _elapsed;
        private float _lastLayoutWidth = -1f;

        public bool IsNight => _isNight;
        public bool HasFallbackActive => !_hasLayeredSprites;
        public int CloudCount => _clouds.Length;
        public int TreeCount => _trees.Length;
        public int RockCount => _rocks.Length;
        public int AmbientParticleCount => _ambient.Length;

        /// <summary>
        /// Initializes all background layers inside bgRoot behind UI controls.
        /// </summary>
        public void Initialize(RectTransform bgRoot, Image fallbackBackground, bool isNight)
        {
            if (bgRoot == null)
                return;

            _backdropRoot = bgRoot;
            _fallbackBackground = fallbackBackground;
            _isNight = isNight;

            if (_fallbackBackground != null)
                _fallbackBackground.raycastTarget = false;

            _daySkySprite = Resources.Load<Sprite>("Art/Environment/Sky/env_sky_day");
            _nightSkySprite = Resources.Load<Sprite>("Art/Environment/Sky/env_sky_night");
            _hasLayeredSprites = _daySkySprite != null && _nightSkySprite != null;

            if (!_hasLayeredSprites)
                return;

            RectTransform layerHost = UiHelpers.CreateRectTransform("LayeredMenuBackdrop", _backdropRoot);
            UiHelpers.StretchFull(layerHost);

            BuildSkyAndStars(layerHost);
            BuildFarClouds(layerHost);
            BuildHorizonHills(layerHost);
            BuildNearClouds(layerHost);
            BuildGroundBand(layerHost);
            BuildTreelineAndBushes(layerHost);
            BuildForegroundRocks(layerHost);
            BuildAmbientPool(layerHost);

            // Keep static JPG available only if sky textures fail at runtime.
            if (_fallbackBackground != null)
                _fallbackBackground.enabled = false;

            float initialWidth = _backdropRoot.rect.width > 100f ? _backdropRoot.rect.width : ReferenceTileWidth;
            ApplyResponsiveHorizonLayout(initialWidth);

            SetNightTheme(isNight);
        }

        /// <summary>
        /// Updates every backdrop layer atomically between day and night themes.
        /// </summary>
        public void SetNightTheme(bool isNight)
        {
            _isNight = isNight;

            if (!_hasLayeredSprites)
            {
                if (_fallbackBackground != null)
                    _fallbackBackground.enabled = true;
                return;
            }

            if (_skyImage != null)
                _skyImage.sprite = isNight ? _nightSkySprite : _daySkySprite;

            if (_starsA != null) _starsA.gameObject.SetActive(isNight);
            if (_starsB != null) _starsB.gameObject.SetActive(isNight);

            if (_celestialImage != null)
            {
                Sprite celestial = isNight ? _moonSprite : _sunSprite;
                if (celestial != null)
                {
                    _celestialImage.sprite = celestial;
                    _celestialImage.SetNativeSize();
                    _celestialImage.rectTransform.sizeDelta = isNight
                        ? new Vector2(156f, 156f)
                        : new Vector2(172f, 172f);
                }
            }

            ApplyThemedArray(_farHillTiles, isNight);
            ApplyThemedArray(_midHillTiles, isNight);
            ApplyThemedArray(_groundTiles, isNight);
            ApplyThemedArray(_rocks, isNight);

            for (int i = 0; i < _clouds.Length; i++)
            {
                if (_clouds[i].Image != null)
                {
                    _clouds[i].Image.sprite = isNight ? _clouds[i].NightSprite : _clouds[i].DaySprite;
                    Color c = _clouds[i].Image.color;
                    c.a = _clouds[i].BaseAlpha;
                    _clouds[i].Image.color = c;
                }
            }

            for (int i = 0; i < _trees.Length; i++)
            {
                if (_trees[i].TrunkImage != null)
                    _trees[i].TrunkImage.sprite = isNight ? _trees[i].NightTrunk : _trees[i].DayTrunk;
                if (_trees[i].CanopyImage != null)
                    _trees[i].CanopyImage.sprite = isNight ? _trees[i].NightCanopy : _trees[i].DayCanopy;
            }

            for (int i = 0; i < _bushes.Length; i++)
            {
                if (_bushes[i].Image != null)
                    _bushes[i].Image.sprite = isNight ? _bushes[i].NightSprite : _bushes[i].DaySprite;
            }

            for (int i = 0; i < _ambient.Length; i++)
            {
                if (_ambient[i].Image == null)
                    continue;

                Color tint;
                switch (_ambient[i].Kind)
                {
                    case AmbientKind.Leaf:
                        tint = isNight
                            ? new Color(0.45f, 0.72f, 0.76f, _ambient[i].MaxAlpha)
                            : new Color(0.55f, 0.85f, 0.45f, _ambient[i].MaxAlpha);
                        break;
                    case AmbientKind.WindWisp:
                        tint = isNight
                            ? new Color(0.68f, 0.78f, 0.98f, _ambient[i].MaxAlpha)
                            : new Color(0.95f, 0.98f, 1.0f, _ambient[i].MaxAlpha);
                        break;
                    default:
                        tint = isNight
                            ? new Color(0.84f, 0.92f, 1.0f, _ambient[i].MaxAlpha)
                            : new Color(1.0f, 0.96f, 0.72f, _ambient[i].MaxAlpha);
                        break;
                }
                _ambient[i].Image.color = tint;
            }
        }

        private void Update()
        {
            StepAnimation(Time.unscaledDeltaTime);
        }

        /// <summary>
        /// Advances all animated menu layers by an unscaled time step. Exposed for deterministic testing.
        /// </summary>
        public void StepAnimation(float unscaledDeltaTime)
        {
            if (!_hasLayeredSprites || unscaledDeltaTime <= 0f)
                return;

            float dt = Mathf.Min(unscaledDeltaTime, 0.1f);
            _elapsed += dt;

            float viewWidth = _backdropRoot != null && _backdropRoot.rect.width > 100f
                ? _backdropRoot.rect.width
                : ReferenceTileWidth;
            if (Mathf.Abs(viewWidth - _lastLayoutWidth) > 1f)
                ApplyResponsiveHorizonLayout(viewWidth);

            float halfW = viewWidth * 0.5f;

            // 1. Celestial slow hover + calm star twinkle
            if (_celestialRect != null)
            {
                float hover = Mathf.Sin(_elapsed * 0.55f) * 5.5f;
                Vector2 pos = _celestialRect.anchoredPosition;
                pos.y = _celestialBaseY + hover;
                _celestialRect.anchoredPosition = pos;
            }

            if (_isNight && _starsA != null && _starsB != null)
            {
                float wave = 0.5f + 0.5f * Mathf.Sin(_elapsed * 1.15f);
                Color ca = _starsA.color;
                Color cb = _starsB.color;
                ca.a = 0.55f + 0.45f * wave;
                cb.a = 0.55f + 0.45f * (1f - wave);
                _starsA.color = ca;
                _starsB.color = cb;
            }

            // 2. Seamless multi-tier cloud drift
            float wrapSpan = viewWidth + CloudWrapMargin * 2f;
            float minX = -halfW - CloudWrapMargin;
            float maxX = halfW + CloudWrapMargin;

            for (int i = 0; i < _clouds.Length; i++)
            {
                ref CloudInstance cloud = ref _clouds[i];
                if (cloud.Rect == null)
                    continue;

                Vector2 pos = cloud.Rect.anchoredPosition;
                float dir = cloud.MoveRight ? 1f : -1f;
                pos.x += dir * cloud.Speed * dt;

                if (cloud.MoveRight && pos.x > maxX)
                    pos.x -= wrapSpan;
                else if (!cloud.MoveRight && pos.x < minX)
                    pos.x += wrapSpan;

                pos.y = cloud.BaseYFromTop + Mathf.Sin(_elapsed * cloud.BobFrequency + cloud.Phase) * cloud.BobAmplitude;
                cloud.Rect.anchoredPosition = pos;
            }

            // 3. Staggered canopy-only tree wind sway (trunks stay grounded)
            for (int i = 0; i < _trees.Length; i++)
            {
                ref TreeInstance tree = ref _trees[i];
                if (tree.CanopyRect == null)
                    continue;

                float gust = Mathf.Sin(_elapsed * tree.Speed + tree.Phase)
                           + 0.45f * Mathf.Sin(_elapsed * (tree.Speed * 1.7f) + tree.Phase * 1.4f);

                Vector2 canopyPos = tree.CanopyRect.anchoredPosition;
                canopyPos.x = tree.BaseCanopyX + gust * tree.SwayPixels;
                canopyPos.y = tree.BaseCanopyY - Mathf.Abs(gust) * 0.4f;
                tree.CanopyRect.anchoredPosition = canopyPos;

                tree.CanopyRect.localRotation = Quaternion.Euler(0f, 0f, -gust * tree.SwayAngles);

                if (tree.TrunkRect != null)
                    tree.TrunkRect.localRotation = Quaternion.Euler(0f, 0f, -gust * 0.18f);
            }

            // 4. Subtle staggered shrub rustle
            for (int i = 0; i < _bushes.Length; i++)
            {
                ref BushInstance bush = ref _bushes[i];
                if (bush.Rect == null)
                    continue;

                float rustle = Mathf.Sin(_elapsed * bush.Speed + bush.Phase);
                Vector2 bPos = bush.Rect.anchoredPosition;
                bPos.x = bush.BaseX + rustle * 0.9f;
                bush.Rect.anchoredPosition = bPos;
                bush.Rect.localScale = new Vector3(1f + rustle * 0.012f, 1f - rustle * 0.01f, 1f);
            }

            // 5. Restrained low-contrast ambient motes, leaves, and wisps
            for (int i = 0; i < _ambient.Length; i++)
            {
                ref AmbientParticle p = ref _ambient[i];
                if (p.Rect == null || p.Image == null)
                    continue;

                p.XNorm += p.DriftXSpeed * dt;
                p.YPos += p.DriftYSpeed * dt;

                if (p.XNorm > p.MaxXNorm)
                    p.XNorm = p.MinXNorm;
                else if (p.XNorm < p.MinXNorm)
                    p.XNorm = p.MaxXNorm;

                if (p.Kind == AmbientKind.Leaf && p.YPos < HorizonGrassY + 12f)
                {
                    p.YPos = 680f + (i * 37f % 160f);
                }
                else if (p.Kind == AmbientKind.Mote && (p.YPos > 760f || p.YPos < HorizonGrassY + 24f))
                {
                    p.YPos = HorizonGrassY + 60f + (i * 41f % 240f);
                }

                float swayX = Mathf.Sin(_elapsed * 1.4f + p.Phase) * (p.Kind == AmbientKind.Leaf ? 14f : 4f);
                float swayY = Mathf.Cos(_elapsed * 1.1f + p.Phase) * (p.Kind == AmbientKind.WindWisp ? 3f : 6f);

                p.Rect.anchorMin = new Vector2(p.XNorm, 0f);
                p.Rect.anchorMax = new Vector2(p.XNorm, 0f);
                p.Rect.anchoredPosition = new Vector2(swayX, p.YPos + swayY);

                Color c = p.Image.color;
                float pulse = 0.55f + 0.45f * Mathf.Sin(_elapsed * 1.6f + p.Phase);
                c.a = p.MaxAlpha * pulse;
                p.Image.color = c;
            }
        }

        private void BuildSkyAndStars(Transform root)
        {
            _skyImage = CreateLayerImage("Layer_Sky", root, _daySkySprite,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            UiHelpers.StretchFull(_skyImage.rectTransform);
            _skyImage.preserveAspect = false;

            Sprite starsASprite = Resources.Load<Sprite>("Art/Environment/Sky/env_stars_a");
            Sprite starsBSprite = Resources.Load<Sprite>("Art/Environment/Sky/env_stars_b");

            _starsA = CreateLayerImage("Layer_StarsA", root, starsASprite,
                new Vector2(0f, 0.28f), Vector2.one, Vector2.zero, Vector2.zero);
            _starsA.preserveAspect = false;

            _starsB = CreateLayerImage("Layer_StarsB", root, starsBSprite,
                new Vector2(0f, 0.28f), Vector2.one, Vector2.zero, Vector2.zero);
            _starsB.preserveAspect = false;

            _sunSprite = Resources.Load<Sprite>("Art/Environment/Sky/env_sun");
            _moonSprite = Resources.Load<Sprite>("Art/Environment/Sky/env_moon");

            _celestialBaseY = -275f;
            _celestialImage = CreateLayerImage("Layer_Celestial", root, _sunSprite,
                new Vector2(0.84f, 1f), new Vector2(0.84f, 1f), new Vector2(0f, _celestialBaseY), new Vector2(172f, 172f));
            _celestialRect = _celestialImage.rectTransform;
        }

        private void BuildHorizonHills(Transform root)
        {
            BuildTiledStrip(
                root,
                "Layer_HillsFar",
                "Art/Environment/Menu/menu_hills_far_day",
                "Art/Environment/Menu/menu_hills_far_night",
                155f,
                440f,
                _farHillTiles);

            BuildTiledStrip(
                root,
                "Layer_HillsMid",
                "Art/Environment/Menu/menu_hills_mid_day",
                "Art/Environment/Menu/menu_hills_mid_night",
                135f,
                384f,
                _midHillTiles);
        }

        private void BuildGroundBand(Transform root)
        {
            BuildTiledStrip(
                root,
                "Layer_Ground",
                "Art/Environment/Menu/menu_ground_strip_day",
                "Art/Environment/Menu/menu_ground_strip_night",
                -72f,
                304f,
                _groundTiles);
        }

        private static void BuildTiledStrip(
            Transform parent,
            string groupName,
            string dayPath,
            string nightPath,
            float yOffsetFromBottom,
            float height,
            ThemedPropInstance[] targetArray)
        {
            RectTransform group = UiHelpers.CreateRectTransform(groupName, parent);
            group.anchorMin = new Vector2(0.5f, 0f);
            group.anchorMax = new Vector2(0.5f, 0f);
            group.pivot = new Vector2(0.5f, 0f);
            group.anchoredPosition = new Vector2(0f, yOffsetFromBottom);
            group.sizeDelta = new Vector2(ReferenceTileWidth * 3f, height);

            Sprite daySprite = Resources.Load<Sprite>(dayPath);
            Sprite nightSprite = Resources.Load<Sprite>(nightPath);

            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * ReferenceTileWidth;
                Image img = CreateLayerImage(
                    $"{groupName}_Tile{i}",
                    group,
                    daySprite,
                    new Vector2(0.5f, 0f),
                    new Vector2(0.5f, 0f),
                    new Vector2(x, 0f),
                    new Vector2(ReferenceTileWidth + 2f, height));
                img.rectTransform.pivot = new Vector2(0.5f, 0f);
                img.preserveAspect = false;

                targetArray[i] = new ThemedPropInstance
                {
                    Image = img,
                    DaySprite = daySprite,
                    NightSprite = nightSprite
                };
            }
        }

        private void BuildFarClouds(Transform root)
        {
            Sprite c5d = Resources.Load<Sprite>("Art/Environment/Clouds/env_cloud_5_day");
            Sprite c5n = Resources.Load<Sprite>("Art/Environment/Clouds/env_cloud_5_night");
            Sprite c3d = Resources.Load<Sprite>("Art/Environment/Clouds/env_cloud_3_day");
            Sprite c3n = Resources.Load<Sprite>("Art/Environment/Clouds/env_cloud_3_night");
            Sprite c6d = Resources.Load<Sprite>("Art/Environment/Menu/menu_cloud_6_day");
            Sprite c6n = Resources.Load<Sprite>("Art/Environment/Menu/menu_cloud_6_night");
            Sprite c1d = Resources.Load<Sprite>("Art/Environment/Clouds/env_cloud_1_day");
            Sprite c1n = Resources.Load<Sprite>("Art/Environment/Clouds/env_cloud_1_night");

            Sprite c2d = Resources.Load<Sprite>("Art/Environment/Clouds/env_cloud_2_day");
            Sprite c2n = Resources.Load<Sprite>("Art/Environment/Clouds/env_cloud_2_night");
            Sprite c4d = Resources.Load<Sprite>("Art/Environment/Clouds/env_cloud_4_day");
            Sprite c4n = Resources.Load<Sprite>("Art/Environment/Clouds/env_cloud_4_night");
            Sprite c7d = Resources.Load<Sprite>("Art/Environment/Menu/menu_cloud_7_day");
            Sprite c7n = Resources.Load<Sprite>("Art/Environment/Menu/menu_cloud_7_night");

            // Keep center logo region (y -80..-280) clean by routing clouds along flanking corridors & varied heights.
            _clouds = new[]
            {
                // Distant slower clouds
                MakeCloud(root, "FarCloud_0", c6d, c6n, new Vector2(-780f, -110f), new Vector2(280f, 80f), 8.2f, 2.0f, 0.35f, 0.5f, false, 0.80f),
                MakeCloud(root, "FarCloud_1", c5d, c5n, new Vector2(-460f, -135f), new Vector2(160f, 76f), 9.4f, 1.5f, 0.42f, 1.9f, true, 0.78f),
                MakeCloud(root, "FarCloud_2", c3d, c3n, new Vector2(540f, -120f), new Vector2(190f, 92f), 10.5f, 2.5f, 0.38f, 3.1f, false, 0.82f),
                MakeCloud(root, "FarCloud_3", c1d, c1n, new Vector2(790f, -430f), new Vector2(240f, 110f), 11.8f, 2.2f, 0.32f, 4.4f, true, 0.85f),

                // Nearer slightly faster clouds (created later inside BuildNearClouds -> placed in front of far hills!)
                MakeCloud(root, "NearCloud_0", c4d, c4n, new Vector2(-690f, -420f), new Vector2(390f, 142f), 16.5f, 3.0f, 0.36f, 0.8f, true, 0.96f),
                MakeCloud(root, "NearCloud_1", c7d, c7n, new Vector2(410f, -470f), new Vector2(228f, 122f), 18.4f, 3.5f, 0.40f, 2.5f, true, 0.94f),
                MakeCloud(root, "NearCloud_2", c2d, c2n, new Vector2(720f, -210f), new Vector2(300f, 120f), 15.2f, 2.8f, 0.34f, 5.1f, true, 0.95f)
            };

            // Far clouds stay attached right after sky/stars; near clouds reparent after BuildHorizonHills via BuildNearClouds.
        }

        private void BuildNearClouds(Transform root)
        {
            for (int i = 4; i < _clouds.Length; i++)
            {
                if (_clouds[i].Rect != null)
                    _clouds[i].Rect.SetAsLastSibling();
            }
        }

        private static CloudInstance MakeCloud(
            Transform parent,
            string name,
            Sprite daySprite,
            Sprite nightSprite,
            Vector2 startPos,
            Vector2 size,
            float speed,
            float bobAmp,
            float bobFreq,
            float phase,
            bool moveRight,
            float alpha)
        {
            Image img = CreateLayerImage(name, parent, daySprite,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), startPos, size);
            Color c = img.color;
            c.a = alpha;
            img.color = c;

            return new CloudInstance
            {
                Rect = img.rectTransform,
                Image = img,
                DaySprite = daySprite,
                NightSprite = nightSprite,
                Speed = speed,
                BaseYFromTop = startPos.y,
                BobAmplitude = bobAmp,
                BobFrequency = bobFreq,
                Phase = phase,
                MoveRight = moveRight,
                BaseAlpha = alpha
            };
        }

        private void BuildTreelineAndBushes(Transform root)
        {
            Sprite rtDay = Resources.Load<Sprite>("Art/Environment/Menu/menu_tree_round_trunk_day");
            Sprite rtNight = Resources.Load<Sprite>("Art/Environment/Menu/menu_tree_round_trunk_night");
            Sprite rcDay = Resources.Load<Sprite>("Art/Environment/Menu/menu_tree_round_canopy_day");
            Sprite rcNight = Resources.Load<Sprite>("Art/Environment/Menu/menu_tree_round_canopy_night");

            Sprite ptDay = Resources.Load<Sprite>("Art/Environment/Menu/menu_tree_pine_trunk_day");
            Sprite ptNight = Resources.Load<Sprite>("Art/Environment/Menu/menu_tree_pine_trunk_night");
            Sprite pcDay = Resources.Load<Sprite>("Art/Environment/Menu/menu_tree_pine_canopy_day");
            Sprite pcNight = Resources.Load<Sprite>("Art/Environment/Menu/menu_tree_pine_canopy_night");

            Sprite bushDay = Resources.Load<Sprite>("Art/Environment/Props/env_bush_day");
            Sprite bushNight = Resources.Load<Sprite>("Art/Environment/Props/env_bush_night");

            // Frame left & right skyline edges cleanly without overlapping center menu buttons or character sprite.
            // Mid-left props auto-hide on narrow portrait screens so they never collide with Rowbanic at (264, 260).
            _trees = new[]
            {
                MakeTree(root, "Tree_LeftEdgePine", 0.042f, 186f, 188f, false, ptDay, ptNight, pcDay, pcNight, 0.2f, 0.72f, 1.35f, 1.6f),
                MakeTree(root, "Tree_LeftInnerRound", 0.242f, 188f, 178f, true, rtDay, rtNight, rcDay, rcNight, 1.8f, 0.64f, 1.15f, 1.4f),
                MakeTree(root, "Tree_LeftMidPine", 0.318f, 184f, 196f, true, ptDay, ptNight, pcDay, pcNight, 3.1f, 0.80f, 1.45f, 1.7f),
                MakeTree(root, "Tree_RightMidRound", 0.678f, 186f, 184f, true, rtDay, rtNight, rcDay, rcNight, 1.1f, 0.68f, 1.25f, 1.5f),
                MakeTree(root, "Tree_RightMidPine", 0.768f, 188f, 192f, false, ptDay, ptNight, pcDay, pcNight, 2.7f, 0.76f, 1.40f, 1.6f),
                MakeTree(root, "Tree_RightOuterRound", 0.862f, 184f, 174f, false, rtDay, rtNight, rcDay, rcNight, 4.2f, 0.62f, 1.10f, 1.3f),
                MakeTree(root, "Tree_RightEdgePine", 0.952f, 186f, 198f, false, ptDay, ptNight, pcDay, pcNight, 5.0f, 0.82f, 1.50f, 1.8f)
            };

            _bushes = new[]
            {
                MakeBush(root, "Bush_LeftOuter", 0.088f, 186f, 118f, false, bushDay, bushNight, 0.5f, 0.92f),
                MakeBush(root, "Bush_LeftInner", 0.282f, 184f, 108f, true, bushDay, bushNight, 2.2f, 0.84f),
                MakeBush(root, "Bush_RightInner", 0.725f, 185f, 112f, true, bushDay, bushNight, 1.6f, 0.88f),
                MakeBush(root, "Bush_RightOuter", 0.908f, 184f, 120f, false, bushDay, bushNight, 3.4f, 0.96f)
            };
        }

        private static TreeInstance MakeTree(
            Transform parent,
            string name,
            float xNorm,
            float groundY,
            float sizePx,
            bool hideInPortrait,
            Sprite dayTrunk,
            Sprite nightTrunk,
            Sprite dayCanopy,
            Sprite nightCanopy,
            float phase,
            float speed,
            float swayAngles,
            float swayPixels)
        {
            RectTransform host = UiHelpers.CreateRectTransform(name, parent);
            host.anchorMin = new Vector2(xNorm, 0f);
            host.anchorMax = new Vector2(xNorm, 0f);
            host.pivot = new Vector2(0.5f, 0f);
            host.anchoredPosition = new Vector2(0f, groundY);
            host.sizeDelta = new Vector2(sizePx, sizePx);

            Image trunkImg = CreateLayerImage("Trunk", host, dayTrunk,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(sizePx, sizePx));
            trunkImg.rectTransform.pivot = new Vector2(0.5f, 0f);

            // Pivot around crown base (~0.24) so foliage bends slightly relative to trunk neck.
            float canopyAnchorY = sizePx * 0.24f;
            Image canopyImg = CreateLayerImage("Canopy", host, dayCanopy,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, canopyAnchorY), new Vector2(sizePx, sizePx));
            canopyImg.rectTransform.pivot = new Vector2(0.5f, 0.24f);

            return new TreeInstance
            {
                HostRect = host,
                TrunkRect = trunkImg.rectTransform,
                CanopyRect = canopyImg.rectTransform,
                TrunkImage = trunkImg,
                CanopyImage = canopyImg,
                DayTrunk = dayTrunk,
                NightTrunk = nightTrunk,
                DayCanopy = dayCanopy,
                NightCanopy = nightCanopy,
                BaseCanopyX = 0f,
                BaseCanopyY = canopyAnchorY,
                GroundY = groundY,
                XNorm = xNorm,
                HideInPortrait = hideInPortrait,
                Phase = phase,
                Speed = speed,
                SwayAngles = swayAngles,
                SwayPixels = swayPixels
            };
        }

        private static BushInstance MakeBush(
            Transform parent,
            string name,
            float xNorm,
            float groundY,
            float sizePx,
            bool hideInPortrait,
            Sprite daySprite,
            Sprite nightSprite,
            float phase,
            float speed)
        {
            Image img = CreateLayerImage(name, parent, daySprite,
                new Vector2(xNorm, 0f), new Vector2(xNorm, 0f), new Vector2(0f, groundY), new Vector2(sizePx, sizePx));
            img.rectTransform.pivot = new Vector2(0.5f, 0f);

            return new BushInstance
            {
                Rect = img.rectTransform,
                Image = img,
                DaySprite = daySprite,
                NightSprite = nightSprite,
                BaseX = 0f,
                GroundY = groundY,
                XNorm = xNorm,
                HideInPortrait = hideInPortrait,
                Phase = phase,
                Speed = speed
            };
        }

        private void BuildForegroundRocks(Transform root)
        {
            Sprite flatDay = Resources.Load<Sprite>("Art/Environment/Menu/menu_rock_flat_day");
            Sprite flatNight = Resources.Load<Sprite>("Art/Environment/Menu/menu_rock_flat_night");
            Sprite jagDay = Resources.Load<Sprite>("Art/Environment/Menu/menu_rock_jagged_day");
            Sprite jagNight = Resources.Load<Sprite>("Art/Environment/Menu/menu_rock_jagged_night");
            Sprite mossyDay = Resources.Load<Sprite>("Art/Environment/Menu/menu_rock_mossy_day");
            Sprite mossyNight = Resources.Load<Sprite>("Art/Environment/Menu/menu_rock_mossy_night");
            Sprite pebDay = Resources.Load<Sprite>("Art/Environment/Menu/menu_rock_pebbles_day");
            Sprite pebNight = Resources.Load<Sprite>("Art/Environment/Menu/menu_rock_pebbles_night");
            Sprite smoothDay = Resources.Load<Sprite>("Art/Environment/Props/env_rock_day");
            Sprite smoothNight = Resources.Load<Sprite>("Art/Environment/Props/env_rock_night");

            // 6 placements covering 5 genuinely distinct silhouettes, keeping center controls & Rowbanic clear.
            _rocks = new[]
            {
                MakeRock(root, "Rock_FlatSlabLeft", 0.068f, 182f, new Vector2(128f, 68f), false, flatDay, flatNight),
                MakeRock(root, "Rock_PebbleLeft", 0.214f, 184f, new Vector2(76f, 44f), true, pebDay, pebNight),
                MakeRock(root, "Rock_MossyLeft", 0.280f, 184f, new Vector2(114f, 88f), true, mossyDay, mossyNight),
                MakeRock(root, "Rock_JaggedRight", 0.712f, 184f, new Vector2(112f, 98f), true, jagDay, jagNight),
                MakeRock(root, "Rock_PebbleRight", 0.818f, 183f, new Vector2(72f, 42f), false, pebDay, pebNight),
                MakeRock(root, "Rock_SmoothRight", 0.884f, 182f, new Vector2(112f, 112f), false, smoothDay, smoothNight)
            };
        }

        private static ThemedPropInstance MakeRock(
            Transform parent,
            string name,
            float xNorm,
            float yPos,
            Vector2 size,
            bool hideInPortrait,
            Sprite daySprite,
            Sprite nightSprite)
        {
            Image img = CreateLayerImage(name, parent, daySprite,
                new Vector2(xNorm, 0f), new Vector2(xNorm, 0f), new Vector2(0f, yPos), size);
            img.rectTransform.pivot = new Vector2(0.5f, 0f);

            return new ThemedPropInstance
            {
                Image = img,
                DaySprite = daySprite,
                NightSprite = nightSprite,
                XNorm = xNorm,
                GroundY = yPos,
                HideInPortrait = hideInPortrait
            };
        }

        private void ApplyResponsiveHorizonLayout(float viewWidth)
        {
            _lastLayoutWidth = viewWidth;
            bool isPortraitOrNarrow = viewWidth < 1380f;

            for (int i = 0; i < _trees.Length; i++)
            {
                if (_trees[i].HostRect != null)
                    _trees[i].HostRect.gameObject.SetActive(!isPortraitOrNarrow || !_trees[i].HideInPortrait);
            }

            for (int i = 0; i < _bushes.Length; i++)
            {
                if (_bushes[i].Rect != null)
                    _bushes[i].Rect.gameObject.SetActive(!isPortraitOrNarrow || !_bushes[i].HideInPortrait);
            }

            for (int i = 0; i < _rocks.Length; i++)
            {
                if (_rocks[i].Image != null)
                    _rocks[i].Image.gameObject.SetActive(!isPortraitOrNarrow || !_rocks[i].HideInPortrait);
            }
        }

        private void BuildAmbientPool(Transform root)
        {
            Sprite moteSprite = Resources.Load<Sprite>("Art/Environment/Menu/menu_particle_mote");
            Sprite leafSprite = Resources.Load<Sprite>("Art/Environment/Menu/menu_particle_leaf");
            Sprite wispSprite = Resources.Load<Sprite>("Art/Environment/Menu/menu_wind_wisp");

            const int moteCount = 8;
            const int leafCount = 4;
            const int wispCount = 3;
            _ambient = new AmbientParticle[moteCount + leafCount + wispCount];

            int idx = 0;

            // Left & right ambient motes/fireflies avoiding central menu stack and Rowbanic's lower-left slot.
            for (int i = 0; i < moteCount; i++)
            {
                bool rightSide = (i % 2) == 1;
                float minX = rightSide ? 0.72f : 0.03f;
                float maxX = rightSide ? 0.96f : 0.30f;
                float startX = Mathf.Lerp(minX, maxX, ((i * 37) % 100) / 100f);
                float startY = 290f + ((i * 73) % 410);

                Image img = CreateLayerImage($"AmbientMote_{i}", root, moteSprite,
                    new Vector2(startX, 0f), new Vector2(startX, 0f), new Vector2(0f, startY), new Vector2(14f, 14f));

                _ambient[idx++] = new AmbientParticle
                {
                    Rect = img.rectTransform,
                    Image = img,
                    Kind = AmbientKind.Mote,
                    XNorm = startX,
                    YPos = startY,
                    DriftXSpeed = rightSide ? 0.004f : -0.003f,
                    DriftYSpeed = 7f + (i % 3) * 3f,
                    Phase = i * 1.15f,
                    MaxAlpha = 0.40f,
                    MinXNorm = minX,
                    MaxXNorm = maxX
                };
            }

            // Gentle drifting pixel leaves across left & right outer canopies
            for (int i = 0; i < leafCount; i++)
            {
                bool rightSide = i >= 2;
                float minX = rightSide ? 0.70f : 0.03f;
                float maxX = rightSide ? 0.96f : 0.31f;
                float startX = Mathf.Lerp(minX, maxX, (i % 2) == 0 ? 0.25f : 0.75f);
                float startY = 480f + (i * 45f);

                Image img = CreateLayerImage($"AmbientLeaf_{i}", root, leafSprite,
                    new Vector2(startX, 0f), new Vector2(startX, 0f), new Vector2(0f, startY), new Vector2(18f, 12f));

                _ambient[idx++] = new AmbientParticle
                {
                    Rect = img.rectTransform,
                    Image = img,
                    Kind = AmbientKind.Leaf,
                    XNorm = startX,
                    YPos = startY,
                    DriftXSpeed = 0.011f + (i % 2) * 0.004f,
                    DriftYSpeed = -18f - (i % 2) * 5f,
                    Phase = i * 1.7f,
                    MaxAlpha = 0.42f,
                    MinXNorm = minX,
                    MaxXNorm = maxX
                };
            }

            // Faint wind wisps gliding near outer treeline skies
            for (int i = 0; i < wispCount; i++)
            {
                bool rightSide = i != 1;
                float minX = rightSide ? 0.68f : 0.02f;
                float maxX = rightSide ? 0.97f : 0.32f;
                float startX = (minX + maxX) * 0.5f;
                float startY = 390f + i * 120f;

                Image img = CreateLayerImage($"AmbientWisp_{i}", root, wispSprite,
                    new Vector2(startX, 0f), new Vector2(startX, 0f), new Vector2(0f, startY), new Vector2(96f, 20f));

                _ambient[idx++] = new AmbientParticle
                {
                    Rect = img.rectTransform,
                    Image = img,
                    Kind = AmbientKind.WindWisp,
                    XNorm = startX,
                    YPos = startY,
                    DriftXSpeed = 0.022f + i * 0.005f,
                    DriftYSpeed = 0f,
                    Phase = i * 2.1f,
                    MaxAlpha = 0.22f,
                    MinXNorm = minX,
                    MaxXNorm = maxX
                };
            }
        }

        private static void ApplyThemedArray(ThemedPropInstance[] items, bool isNight)
        {
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i].Image != null)
                    items[i].Image.sprite = isNight ? items[i].NightSprite : items[i].DaySprite;
            }
        }

        private static Image CreateLayerImage(
            string name,
            Transform parent,
            Sprite sprite,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 anchoredPos,
            Vector2 size)
        {
            RectTransform rect = UiHelpers.CreateRectTransform(name, parent);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;

            Image img = rect.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }
    }
}
