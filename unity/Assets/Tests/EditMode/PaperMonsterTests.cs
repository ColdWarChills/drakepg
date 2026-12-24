using System.IO;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Drakepg.Tests
{
    public sealed class PaperMonsterTests
    {
        /// <summary>The climb's monsters (the floors its pools draw from): the picture painted for the climb, which the fight
        /// draws, and the monster's own, its fallback.</summary>
        [Test]
        public void EveryClimbMonsterHasArtAndMovableCuts()
        {
            Db.Load(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Data/game.json")));
            var ids = Db.Data.Floors.Select(f => f.MonsterId).Distinct().ToList();
            Assert.That(ids, Is.Not.Empty);
            foreach (var id in ids)
                foreach (var key in new[] { "mon_climb_" + id, Art.Pick(Db.Monster(id).Look.Art) })
                {
                    Assert.That(key, Does.StartWith("mon_"), id);
                    var sprite = Art.Get(key);
                    Assert.That(sprite, Is.Not.Null, key);
                    using var rig = new PaperMonster(key.Substring(4), sprite.rect.width / sprite.rect.height, sprite.rect);
                    Assert.That(rig.HasJoints, Is.True, key);
                }
        }

        /// <summary>The road's own monsters, cut from flat paper: each has its picture, and the big ones the sheet their loose pieces lie on.</summary>
        [Test]
        public void EveryRoadMonsterHasItsPictureAndPieces()
        {
            foreach (var kind in RoadKits.Foes)
            {
                Assert.That(Art.Has(kind.Art), Is.True, kind.Art);
                if (!kind.Art.StartsWith("mon_")) continue;
                Assert.That(Art.Has(kind.Art + "_parts"), Is.True, kind.Art);
                var sprite = Art.Get(kind.Art);
                using var rig = new PaperMonster(kind.Art.Substring(4), sprite.rect.width / sprite.rect.height, sprite.rect);
                Assert.That(rig.HasJoints, Is.True, kind.Art);
            }
        }

        [TestCase("bramble_bandit", 2)]
        [TestCase("thornback_boar", 4)]
        [TestCase("barkshell_beetle", 6)]
        [TestCase("hedge_pixie", 0)]
        public void PlantedLegsMatchTheCreature(string id, int feet)
        {
            using var rig = new PaperMonster(id, 1, new Rect(0,0,1,1));
            Assert.That(rig.FootCount, Is.EqualTo(feet));
        }

        [TestCase(.42f)]
        [TestCase(.21f)]
        public void FootStaysOnTheRoadThenLiftsAndReturns(float contact)
        {
            const float stride = 70;
            Vector2 Travel(float u) => PaperMonster.FootTravel(u, contact, stride, 40);
            float road = .42f * stride * .5f;
            Assert.That(Travel(0).x - Travel(contact*.5f).x, Is.EqualTo(road).Within(.001f));
            Assert.That(Travel(contact*.5f).y, Is.Zero);
            Assert.That(Travel((1+contact)*.5f).y, Is.LessThan(0));
            Assert.That((Travel(1)-Travel(0)).magnitude, Is.LessThan(.001f));
        }
    }
}
