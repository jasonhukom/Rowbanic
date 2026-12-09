using NUnit.Framework;
using Rowbanic.Core;

namespace Rowbanic.Tests
{
    [TestFixture]
    public sealed class PlatformServiceTests
    {
        [Test]
        public void DesktopWithoutTouch_HidesTouchControlsInAutoMode()
        {
            var svc = new PlatformService(isMobilePlatform: false, hasTouchDevice: false, MobileControlsVisibilityMode.Auto);

            Assert.AreEqual(PlatformFamily.Desktop, svc.CurrentPlatform);
            Assert.IsFalse(svc.ShouldShowTouchControls);
            Assert.AreEqual("Press [E]", svc.InteractPromptHint);
        }

        [Test]
        public void MobileRuntime_ShowsTouchControlsInAutoMode()
        {
            var svc = new PlatformService(isMobilePlatform: true, hasTouchDevice: true, MobileControlsVisibilityMode.Auto);

            Assert.AreEqual(PlatformFamily.Mobile, svc.CurrentPlatform);
            Assert.IsTrue(svc.ShouldShowTouchControls);
            Assert.AreEqual("Tap Interact", svc.InteractPromptHint);
        }

        [Test]
        public void VisibilityOverrides_ControlTouchDisplayAndEmitEvent()
        {
            var svc = new PlatformService(isMobilePlatform: false, hasTouchDevice: false, MobileControlsVisibilityMode.Auto);
            int eventCount = 0;
            svc.OnTouchVisibilityChanged += () => eventCount++;

            svc.VisibilityMode = MobileControlsVisibilityMode.AlwaysShow;
            Assert.IsTrue(svc.ShouldShowTouchControls);
            Assert.AreEqual(1, eventCount);

            svc.VisibilityMode = MobileControlsVisibilityMode.AlwaysHide;
            Assert.IsFalse(svc.ShouldShowTouchControls);
            Assert.AreEqual(2, eventCount);
        }
    }
}
