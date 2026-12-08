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
            // Sound on, whatever the editor's setting is (a muted one loads no clip); TearDown puts it back.
            Saves.Muted = false;
            Saves.Volume = 100;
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
        [TestCase(false, false, false, "-runTests", false, TestName = "A test run (-runTests)")]
        [TestCase(true, true, false, "-runTests", false, TestName = "A test run, even with the switch on")]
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
            Assert.IsNull(plays[0].clip, "with Sound off no clip is loaded");
        }

        /// <summary>A splash that can't start (its host off, the kit failing) never keeps the Title away: Begin says it didn't play.</summary>
        [Test]
        public void ASplashThatCannotStartLeavesTheTitleToTheCaller()
        {
            BootSplash.Player = (done, clip, v) => throw new InvalidOperationException("no host");
            LogAssert.Expect(LogType.Warning, new Regex("studio splash skipped"));
            Assert.IsFalse(BootSplash.Begin(null, false, false, false, Plain), "the caller shows the Title at once");
            Assert.IsTrue(BootSplash.Asked, "and it is not tried again in this launch");
        }

        /// <summary>The black wait before the splash ends by real time, not by a count of frames (a slow machine is not kept 18 s).</summary>
        [Test]
        public void TheWaitIsCappedByRealTime()
        {
            Assert.IsTrue(BootSplash.KeepWaiting(1, 0.01f, false, 0, BootSplash.WaitCap), "two frames at least");
            Assert.IsFalse(BootSplash.KeepWaiting(2, 0.01f, false, 0.05f, BootSplash.WaitCap), "a short frame: go");
            Assert.IsTrue(BootSplash.KeepWaiting(5, 0.2f, false, 1f, BootSplash.WaitCap), "long frames: wait");
            Assert.IsTrue(BootSplash.KeepWaiting(5, 0.01f, true, 1f, BootSplash.WaitCap), "the clip still loading: wait");
            // Very slow frames (0.15 s): 14 frames are past the two seconds; the old cap of 120 frames was 18 s.
            Assert.IsFalse(BootSplash.KeepWaiting(14, 0.15f, true, 14 * 0.15f, BootSplash.WaitCap));
            Assert.IsFalse(BootSplash.KeepWaiting(8, 0.15f, false, 8 * 0.15f, BootSplash.DrawCap));
        }

        /// <summary>A new launch (or a Play Mode start with the domain reload off) forgets the last splash.</summary>
        [Test]
        public void ANewLaunchForgetsTheLastSplash()
        {
            var go = new GameObject("old splash");
            try
            {
                BootSplash.Playing = go.AddComponent<PaperTorchGames.PaperTorchSplash>();
                BootSplash.Asked = true;
                typeof(BootSplash).GetMethod("NewLaunch", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);
                Assert.IsNull(BootSplash.Playing);
                Assert.IsFalse(BootSplash.Asked);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
                BootSplash.Playing = null;
            }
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
