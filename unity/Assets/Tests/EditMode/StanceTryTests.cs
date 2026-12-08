using System.IO;
using Drakepg.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Drakepg.Tests
{
    /// <summary>
    /// The class page's stance tries (job 7 of the 2026-12-07 playtest, tries only): the switch is off by default and then
    /// the cards show today's drawn hero; each class has two tries of its own, and each try keeps the brief's limits
    /// (elbows and knees bend the natural way, the sword arm never crosses the face, both soles on idle's ground line).
    /// The limits need the baked moves (Resources/DollMotion/doll.json, the designer's PC only); without them they are skipped.
    /// </summary>
    public class StanceTryTests
    {
        [OneTimeSetUp]
        public void Load()
        {
            Db.Load(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Data/game.json")));
        }

        [Test]
        public void TheSwitchIsOffByDefault()
        {
            Assert.AreEqual(0, CreateScreen.StanceTry);
            Assert.IsNull(CreateScreen.TryWeapon);
        }

        [Test]
        public void OffTheCardsShowTodaysDrawnHero()
        {
            var root = new GameObject("stance test");
            try
            {
                foreach (var cls in Db.Data.Classes)
                {
                    var fig = CreateScreen.CardFigure(root.transform, cls, 640, 500, 0.72f);
                    Assert.IsFalse(fig.IsDoll, cls.Id);
                    // the drawn hero in its weapon kind's ready stance (or the base picture), as before the tries
                    var (art, _) = Figure.Rest(cls.Look.Bare[0], Db.Item(cls.Weapon));
                    Assert.AreEqual(Art.Get(art), fig.Body.sprite, cls.Id);
                    Assert.IsNull(fig.PoseName, cls.Id);
                }
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void TheMatchedValueIsItsOwn()
        {
            // 4: the shirt and the third stance; the values before it keep their meaning
            Assert.AreEqual(4, CreateScreen.StanceMatch);
            Assert.AreEqual(-1, CreateScreen.StanceIndex(0));
            Assert.AreEqual(0, CreateScreen.StanceIndex(1));
            Assert.AreEqual(1, CreateScreen.StanceIndex(2));
            Assert.AreEqual(-1, CreateScreen.StanceIndex(CreateScreen.StanceControl));
            Assert.AreEqual(2, CreateScreen.StanceIndex(CreateScreen.StanceMatch));
        }

        [Test]
        public void MatchedEveryClassWearsTheShirtAndOnlyThere()
        {
            var was = CreateScreen.StanceTry;
            try
            {
                foreach (var cls in Db.Data.Classes)
                {
                    CreateScreen.StanceTry = CreateScreen.StanceMatch;
                    var p = CreateScreen.TryPlayer(cls);
                    var body = p.Data.Equipment["body"];
                    Assert.IsNotNull(body, cls.Id);
                    Assert.AreEqual("f", DollGear.KitOf(Items.GearDef(body), Db.Data.Doll), cls.Id + ": the shirt's kit");
                    foreach (var slot in DollGear.ArmorSlots)
                        if (slot != "body") Assert.IsNull(p.Data.Equipment[slot], cls.Id + " " + slot);
                    Assert.AreEqual(cls.Weapon, Items.GearDef(p.Data.Equipment["weapon"]).Id, cls.Id + ": the class's weapon");
                    // the other values dress a new hero of the class as before (no shirt)
                    foreach (var other in new[] { 1, 2, CreateScreen.StanceControl })
                    {
                        CreateScreen.StanceTry = other;
                        var q = CreateScreen.TryPlayer(cls);
                        var want = Player.CreateNew("Try", cls.Id);
                        Assert.AreEqual(want.Data.Equipment["body"] == null, q.Data.Equipment["body"] == null, cls.Id + " at " + other);
                    }
                }
            }
            finally { CreateScreen.StanceTry = was; }
        }

        [Test]
        public void MatchedEveryClassDrawsThePaperHero()
        {
            var path = Path.Combine(Application.dataPath, "Resources/DollMotion/doll.json");
            if (!File.Exists(path)) Assert.Ignore("no baked moves on this PC");
            var was = CreateScreen.StanceTry;
            var root = new GameObject("stance test");
            try
            {
                CreateScreen.StanceTry = CreateScreen.StanceMatch;
                foreach (var cls in Db.Data.Classes)
                {
                    var fig = CreateScreen.CardFigure(root.transform, cls, 640, 500, 0.72f);
                    Assert.IsTrue(fig.IsDoll, cls.Id);
                }
            }
            finally
            {
                CreateScreen.StanceTry = was;
                CreateScreen.FreeTries();
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void EveryClassHasThreeStancesOfItsOwn()
        {
            var stances = Db.Data.Doll.Stances;
            var seen = new System.Collections.Generic.HashSet<string>();
            foreach (var cls in Db.Data.Classes)
            {
                Assert.IsTrue(stances.TryGetValue(cls.Id, out var list), cls.Id);
                Assert.AreEqual(3, list.Count, cls.Id + ": try A, try B, the matched stance");
                foreach (var s in list) Assert.IsTrue(seen.Add(Newtonsoft.Json.JsonConvert.SerializeObject(s.Dirs) + s.Grip + s.Stride), cls.Id + ": a try the same as another");
            }
            // today's holds stay the default: the tries' grip turns are separate
            foreach (var kv in Db.Data.Doll.Held) Assert.AreEqual(0, kv.Value.Turn, kv.Key);
        }

        [Test]
        public void EveryTryKeepsTheLimits()
        {
            var path = Path.Combine(Application.dataPath, "Resources/DollMotion/doll.json");
            if (!File.Exists(path)) Assert.Ignore("no baked moves on this PC");
            var rig = DollRig.Make(Db.Data.Doll, JsonUtility.FromJson<DollMotionFile>(File.ReadAllText(path)), out var why);
            Assert.IsNotNull(rig, why);
            var idle = rig.Move("idle");
            var pose = new DollPose(rig);
            pose.Solve(idle, 0, null, 0, 0, 0);
            // each sole's height in idle (idle's two feet stand a few texels apart)
            var ground = new System.Collections.Generic.Dictionary<string, float>
            {
                ["near"] = DollStride.Sole(rig, pose, rig.IndexOf("foot_near")), ["far"] = DollStride.Sole(rig, pose, rig.IndexOf("foot_far")),
            };
            int I(string n) => rig.IndexOf(n);
            foreach (var kv in Db.Data.Doll.Stances)
                for (int t = 0; t < kv.Value.Count; t++)
                {
                    var s = kv.Value[t];
                    var name = kv.Key + " try " + (char)('A' + t);
                    pose.Stance(idle, (float)(s.Stride ?? 1), s.Dirs, (float)(s.Grip ?? 0));
                    foreach (var side in new[] { "near", "far" })
                    {
                        var elbow = Mathf.DeltaAngle(pose.Dir(I($"arm_{side}_upper")), pose.Dir(I($"arm_{side}_lower")));
                        Assert.That(elbow, Is.InRange(0f, 160f), $"{name}: {side} elbow bends backwards or folds through");
                        var knee = Mathf.DeltaAngle(pose.Dir(I($"leg_{side}_upper")), pose.Dir(I($"leg_{side}_lower")));
                        Assert.That(knee, Is.LessThanOrEqualTo(0.5f), $"{name}: {side} knee bends backwards");
                        var sole = DollStride.Sole(rig, pose, I("foot_" + side));
                        Assert.That(sole - ground[side], Is.InRange(-2f, 2f), $"{name}: {side} sole off idle's ground line");
                    }
                    Assert.IsFalse(pose.HeadOver, name + ": the sword arm crosses his face");
                }
        }
    }
}
