using NUnit.Framework;

namespace Drakepg.Tests
{
    /// <summary>The two sound groups' volumes (Sfx.Level, SfxSynth.cs): the game's "Sound" and "Menu sounds" apart.</summary>
    public class SfxGroupTests
    {
        bool muted;
        int volume, menuVolume;

        [SetUp]
        public void SetUp()
        {
            muted = Saves.Muted;
            volume = Saves.Volume;
            menuVolume = Saves.MenuVolume;
        }

        [TearDown]
        public void TearDown()
        {
            Saves.Muted = muted;
            Saves.Volume = volume;
            Saves.MenuVolume = menuVolume;
        }

        [Test]
        public void MenuOffLeavesTheGameOn()
        {
            Saves.Muted = false;
            Saves.Volume = 75;
            Saves.MenuVolume = 0;
            Assert.AreEqual(0f, Sfx.Level(true));
            Assert.AreEqual(0.75f, Sfx.Level(false), 1e-6f);
        }

        [Test]
        public void GameOffLeavesTheMenusOn()
        {
            Saves.Muted = true;
            Saves.Volume = 100;
            Saves.MenuVolume = 50;
            Assert.AreEqual(0f, Sfx.Level(false));
            Assert.AreEqual(0.5f, Sfx.Level(true), 1e-6f);
        }

        [Test]
        public void EachGroupFollowsOnlyItsOwnSetting()
        {
            Saves.Muted = false;
            Saves.Volume = 25;
            Saves.MenuVolume = 100;
            Assert.AreEqual(0.25f, Sfx.Level(false), 1e-6f);
            Assert.AreEqual(1f, Sfx.Level(true), 1e-6f);
            Saves.MenuVolume = 25;
            Assert.AreEqual(0.25f, Sfx.Level(false), 1e-6f, "the game's level doesn't move with the menus'");
        }
    }
}
