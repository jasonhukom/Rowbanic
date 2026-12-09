using System.Collections.Generic;
using NUnit.Framework;
using Rowbanic.Core;
using Rowbanic.Persistence;

namespace Rowbanic.Tests
{
    [TestFixture]
    public sealed class SettingsServiceTests
    {
        private sealed class MemorySettingsStorage : ISettingsStorage
        {
            private readonly Dictionary<string, string> _data = new Dictionary<string, string>();
            public string Read(string key) => _data.TryGetValue(key, out string v) ? v : string.Empty;
            public void Write(string key, string value) => _data[key] = value;
        }

        [Test]
        public void UpdateAndSave_ClampsValuesAndPersists()
        {
            var storage = new MemorySettingsStorage();
            var service = new SettingsService(storage);
            service.Load();

            bool eventFired = false;
            service.OnSettingsChanged += _ => eventFired = true;

            service.UpdateAndSave(s =>
            {
                s.masterVolume = 1.8f;
                s.musicVolume = -0.5f;
                s.dialogueCharactersPerSecond = 500f;
                s.mobileControlsMode = MobileControlsVisibilityMode.AlwaysShow;
            });

            Assert.IsTrue(eventFired);
            Assert.AreEqual(1f, service.Current.masterVolume, 0.001f);
            Assert.AreEqual(0f, service.Current.musicVolume, 0.001f);
            Assert.AreEqual(160f, service.Current.dialogueCharactersPerSecond, 0.001f);
            Assert.AreEqual(MobileControlsVisibilityMode.AlwaysShow, service.Current.mobileControlsMode);

            var reloaded = new SettingsService(storage);
            reloaded.Load();
            Assert.AreEqual(MobileControlsVisibilityMode.AlwaysShow, reloaded.Current.mobileControlsMode);
            Assert.AreEqual(1f, reloaded.Current.masterVolume, 0.001f);
        }
    }
}
