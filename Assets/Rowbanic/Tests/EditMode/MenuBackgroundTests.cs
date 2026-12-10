using System.Collections.Generic;
using NUnit.Framework;
using Rowbanic.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Rowbanic.Tests
{
    [TestFixture]
    public sealed class MenuBackgroundTests
    {
        private readonly List<GameObject> _createdObjects = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            for (int i = 0; i < _createdObjects.Count; i++)
            {
                if (_createdObjects[i] != null)
                    Object.DestroyImmediate(_createdObjects[i]);
            }
            _createdObjects.Clear();
        }

        [Test]
        public void AnimatedMenuBackground_LoadsAllLayersDisablesRaycastsAndTogglesDayNight()
        {
            var canvasGo = new GameObject("TestCanvas", typeof(Canvas));
            _createdObjects.Add(canvasGo);
            RectTransform bgRoot = UiHelpers.CreateRectTransform("BackgroundRoot", canvasGo.transform);
            UiHelpers.StretchFull(bgRoot);
            bgRoot.sizeDelta = new Vector2(1920f, 1080f);

            var fallbackGo = new GameObject("MenuBackground", typeof(RectTransform), typeof(Image));
            fallbackGo.transform.SetParent(bgRoot, false);
            Image fallbackImg = fallbackGo.GetComponent<Image>();
            fallbackImg.sprite = Resources.Load<Sprite>("Art/Environment/Backgrounds/env_bg_menu_day");
            fallbackImg.raycastTarget = false;

            AnimatedMenuBackground anim = bgRoot.gameObject.AddComponent<AnimatedMenuBackground>();
            anim.Initialize(bgRoot, fallbackImg, isNight: false);

            Assert.IsFalse(anim.HasFallbackActive, "Layered backdrop sprites should load from Resources.");
            Assert.GreaterOrEqual(anim.CloudCount, 7);
            Assert.GreaterOrEqual(anim.TreeCount, 7);
            Assert.GreaterOrEqual(anim.RockCount, 6);
            Assert.GreaterOrEqual(anim.AmbientParticleCount, 12);

            // Every background Graphic must keep raycastTarget disabled so menu buttons remain responsive.
            Graphic[] graphics = bgRoot.GetComponentsInChildren<Graphic>(includeInactive: true);
            foreach (Graphic g in graphics)
                Assert.IsFalse(g.raycastTarget, $"Backdrop graphic '{g.name}' must not block raycasts.");

            // Check sky & celestial sprites update between Day and Night.
            Image skyImg = bgRoot.Find("LayeredMenuBackdrop/Layer_Sky").GetComponent<Image>();
            Image celestialImg = bgRoot.Find("LayeredMenuBackdrop/Layer_Celestial").GetComponent<Image>();
            GameObject starsA = bgRoot.Find("LayeredMenuBackdrop/Layer_StarsA").gameObject;

            Assert.AreEqual("env_sky_day", skyImg.sprite.name);
            Assert.AreEqual("env_sun", celestialImg.sprite.name);
            Assert.IsFalse(starsA.activeSelf);

            anim.SetNightTheme(true);
            Assert.IsTrue(anim.IsNight);
            Assert.AreEqual("env_sky_night", skyImg.sprite.name);
            Assert.AreEqual("env_moon", celestialImg.sprite.name);
            Assert.IsTrue(starsA.activeSelf);

            // Check distinct rock silhouettes swap to night palettes cleanly.
            var rockSpriteNames = new HashSet<string>();
            foreach (Image img in bgRoot.GetComponentsInChildren<Image>(true))
            {
                if (img.gameObject.name.StartsWith("Rock_") && img.sprite != null)
                    rockSpriteNames.Add(img.sprite.name);
            }
            Assert.GreaterOrEqual(rockSpriteNames.Count, 5, "Rocks should use at least 5 distinct silhouettes.");
        }

        [Test]
        public void AnimatedMenuBackground_StepAnimationDriftsCloudsAndSwaysTreeCanopiesSeparately()
        {
            var canvasGo = new GameObject("TestCanvasAnim", typeof(Canvas));
            _createdObjects.Add(canvasGo);
            RectTransform bgRoot = UiHelpers.CreateRectTransform("BackgroundRoot", canvasGo.transform);
            UiHelpers.StretchFull(bgRoot);
            bgRoot.sizeDelta = new Vector2(1920f, 1080f);

            AnimatedMenuBackground anim = bgRoot.gameObject.AddComponent<AnimatedMenuBackground>();
            anim.Initialize(bgRoot, null, isNight: false);

            RectTransform farCloud = bgRoot.Find("LayeredMenuBackdrop/FarCloud_1").GetComponent<RectTransform>();
            RectTransform nearCloud = bgRoot.Find("LayeredMenuBackdrop/NearCloud_0").GetComponent<RectTransform>();
            RectTransform treeCanopy = bgRoot.Find("LayeredMenuBackdrop/Tree_LeftEdgePine/Canopy").GetComponent<RectTransform>();
            RectTransform treeTrunk = bgRoot.Find("LayeredMenuBackdrop/Tree_LeftEdgePine/Trunk").GetComponent<RectTransform>();

            float farStart = farCloud.anchoredPosition.x;
            float nearStart = nearCloud.anchoredPosition.x;
            Quaternion canopyRotBefore = treeCanopy.localRotation;

            for (int step = 0; step < 10; step++)
                anim.StepAnimation(0.1f);

            float farDelta = Mathf.Abs(farCloud.anchoredPosition.x - farStart);
            float nearDelta = Mathf.Abs(nearCloud.anchoredPosition.x - nearStart);

            Assert.Greater(farDelta, 1f, "Distant clouds should drift smoothly.");
            Assert.Greater(nearDelta, farDelta, "Near clouds should drift faster than distant clouds.");
            Assert.AreNotEqual(canopyRotBefore, treeCanopy.localRotation, "Tree canopy should sway with wind.");
            Assert.AreEqual(Vector2.zero, treeTrunk.anchoredPosition, "Tree trunk base must stay planted.");

            // Check narrow portrait width cleanly disables overlapping inner horizon props without errors.
            bgRoot.sizeDelta = new Vector2(1080f, 1920f);
            anim.StepAnimation(0.016f);
            Assert.IsFalse(bgRoot.Find("LayeredMenuBackdrop/Tree_LeftInnerRound").gameObject.activeSelf);
            Assert.IsTrue(bgRoot.Find("LayeredMenuBackdrop/Tree_LeftEdgePine").gameObject.activeSelf);
        }

        [Test]
        public void MainMenuController_InitializesAnimatedBackgroundBehindMenuControls()
        {
            var host = new GameObject("MenuHost");
            _createdObjects.Add(host);

            MainMenuController controller = host.AddComponent<MainMenuController>();
            controller.InitializeUi();

            GameObject canvasGo = GameObject.Find("MainMenuCanvas");
            Assert.IsNotNull(canvasGo);
            Transform canvas = canvasGo.transform;
            _createdObjects.Add(canvasGo);
            GameObject esGo = GameObject.Find("EventSystem");
            if (esGo != null)
                _createdObjects.Add(esGo);

            Transform bgRoot = canvas.Find("BackgroundRoot");
            Transform menuRoot = canvas.Find("MenuRoot");
            Assert.IsNotNull(bgRoot);
            Assert.IsNotNull(menuRoot);
            Assert.Less(bgRoot.GetSiblingIndex(), menuRoot.GetSiblingIndex(), "Backdrop must stay behind UI.");

            AnimatedMenuBackground anim = bgRoot.GetComponent<AnimatedMenuBackground>();
            Assert.IsNotNull(anim);
            Assert.IsFalse(anim.HasFallbackActive);

            Transform toggleBtn = menuRoot.Find("MainMenuPanel/DayNightToggle");
            Assert.IsNotNull(toggleBtn);
            Button btn = toggleBtn.GetComponent<Button>();
            bool wasNight = anim.IsNight;
            btn.onClick.Invoke();
            Assert.AreNotEqual(wasNight, anim.IsNight);
            btn.onClick.Invoke();
            Assert.AreEqual(wasNight, anim.IsNight);
        }
    }
}
