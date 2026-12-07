using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Drakepg.Tests
{
    /// <summary>The studio splash before the Title (Core/BootSplash.cs): when it plays, at what volume, and its clip's place in Sfx.</summary>
    public class BootSplashTests
    {
        bool asked, muted;
        int volume;
        Action<Action, AudioClip, float> player;
        readonly List<(AudioClip clip, float volume)> plays = new List<(AudioClip, float)>();

        [SetUp]
        public void SetUp()
        {
            asked = BootSplash.Asked;
            player = BootSplash.Player;
            muted = Saves.Muted;
            volume = Saves.Volume;
            BootSplash.Asked = false;
            plays.Clear();
            BootSplash.Player = (done, clip, v) => plays.Add((clip, v));
        }

        [TearDown]
        public void TearDown()
        {
            BootSplash.Asked = asked;
            BootSplash.Player = player;
            Saves.Muted = muted;
            Saves.Volume = volume;
            Sfx.ResetCache();
        }

        static readonly string[] Plain = { "drakepg.exe" };

        [Test]
        public void ABuiltGamePlaysItOncePerLaunch()
        {
            Assert.IsTrue(BootSplash.Begin(null, false, false, false, Plain), "the launch");
            Assert.IsFalse(BootSplash.Begin(null, false, false, false, Plain), "back to the title later");
            Assert.IsFalse(BootSplash.Begin(null, false, false, false, Plain));
            Assert.AreEqual(1, plays.Count, "played once");
            Assert.IsNotNull(plays[0].clip, "with its clip (Resources/" + BootSplash.Clip + ")");
            Assert.AreEqual("paper_torch_splash_sfx", plays[0].clip.name);
        }

        [Test]
        public void TheTitleComesStraightAwayWhenItDoesNotPlay()
        {
            Assert.IsFalse(BootSplash.Begin(null, true, false, false, Plain), "editor, switch off");
            Assert.AreEqual(0, plays.Count);
        }

        [TestCase(true, false, false, null, false, TestName = "Editor Play Mode, switch off")]
        [TestCase(true, true, false, null, true, TestName = "Editor Play Mode, switch on")]
        [TestCase(false, false, false, null, true, TestName = "Built game")]
        [TestCase(false, false, true, null, false, TestName = "Batch mode (tests, builds from the command line)")]
        [TestCase(false, false, false, "-selftest", false, TestName = "Self-test build run")]
        [TestCase(true, true, false, "-selftest", false, TestName = "Self-test, even with the switch on")]
        [TestCase(true, true, true, null, false, TestName = "Batch mode, even with the switch on")]
        public void WhenItPlays(bool editor, bool editorSwitch, bool batch, string arg, bool plays)
        {
            var args = arg == null ? Plain : new[] { "drakepg.exe", arg, "C:/x", "title" };
            Assert.AreEqual(plays, BootSplash.ShouldPlay(editor, editorSwitch, batch, args, false));
            Assert.IsFalse(BootSplash.ShouldPlay(editor, editorSwitch, batch, args, true), "never a second time in a launch");
        }

        [Test]
        public void ItsVolumeIsTheSoundSetting()
        {
            Saves.Muted = false;
            Saves.Volume = 75;
            BootSplash.Begin(null, false, false, false, Plain);
            Assert.AreEqual(0.75f, plays[0].volume, 1e-4f);
            Saves.Volume = 100;
            Assert.AreEqual(1f, BootSplash.Volume, 1e-4f);
            Saves.Volume = 25;
            Assert.AreEqual(0.25f, BootSplash.Volume, 1e-4f);
        }

        [Test]
        public void SoundOffIsSilent()
        {
            Saves.Muted = true;
            Saves.Volume = 100;
            BootSplash.Begin(null, false, false, false, Plain);
            Assert.AreEqual(0f, plays[0].volume);
        }

        /// <summary>A file in Resources/Sfx replaces the synth sound of its name; the splash clip is no synth sound's name or take.</summary>
        [Test]
        public void TheClipIsNeverASynthTake()
        {
            const string name = "paper_torch_splash_sfx";
            Assert.IsNotNull(Sfx.DefaultLoadFile(name), "the file is there");
            var all = (string[])typeof(Sfx).GetField("AllNames", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
            Assert.That(all.Length, Is.GreaterThan(10));
            foreach (var sound in all)
                Assert.IsFalse(name == sound || Regex.IsMatch(name, "^" + Regex.Escape(sound) + "_[0-9]+$"), sound + " would pick it as a take");
            LogAssert.Expect(LogType.Warning, "Sfx: no sound named '" + name + "'");
            Assert.IsNull(Sfx.ClipFor(name, out _, out _), "not a sound of its own either");
        }
    }
}
