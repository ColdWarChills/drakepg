using System.IO;
using Drakepg.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Drakepg.Tests
{
    public sealed class PaperMonsterTests
    {
        [Test]
        public void EveryMonsterHasArtAndMovableCuts()
        {
            Db.Load(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Data/game.json")));
            Assert.That(Db.Data.Monsters, Is.Not.Empty);
            foreach (var monster in Db.Data.Monsters)
            {
                string key = Art.Pick(monster.Look.Art);
                Assert.That(key, Does.StartWith("mon_"), monster.Id);
                var sprite = Art.Get(key);
                Assert.That(sprite, Is.Not.Null, key);
                using var rig = new PaperMonster(key.Substring(4), sprite.rect.width / sprite.rect.height, sprite.rect);
                Assert.That(rig.HasJoints, Is.True, key);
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
