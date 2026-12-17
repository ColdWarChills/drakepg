using System;

namespace Drakepg.Rules
{
    public sealed partial class BlockFight
    {
        public Battle MarkedTarget { get; private set; }
        public int Marks { get; private set; }

        // A spell may kill the marked monster before Volley. Keep the earned arrows.
        // Lock onto the healthiest visible survivor and follow its Battle through promotion.
        void AcquireMark()
        {
            if (Marks == 0 || MarkedTarget != null || Over) return;
            foreach (var b in line)
                if (b.Enemy.Hp > 0 && OnScreen(b) && (MarkedTarget == null || b.Enemy.Hp > MarkedTarget.Enemy.Hp))
                    MarkedTarget = b;
        }

        void Shoot(int slot, int size)
        {
            var rule = Rules.Ranger;
            var shot = Kit.Shot(slot);
            bool Live(Battle b) => b.Enemy.Hp > 0 && OnScreen(b);
            void Fire(Battle b, int arrows)
            {
                double damage = 0;
                for (int i = 0; i < arrows && b.Enemy.Hp > 0; i++)
                    damage += b.WeaponHit("pierce", shot.Power[size - 1] * Plain(b, null));
                if (damage > 0) touches[b] = (touches.TryGetValue(b, out int n) ? n : 0) + 1;
                Events.Add(new BattleEvent { Kind = "shot", Source = "player", Move = shot.Name, MoveId = "bow",
                    DamageType = "pierce", Damage = damage, Place = line.IndexOf(b), ShotSlot = slot, Left = arrows });
            }

            if (slot == 1)
            {
                Marks = Math.Min(rule.Marks, Marks + size);
                MarkedTarget = null;
                AcquireMark();
                if (MarkedTarget != null) Fire(MarkedTarget, 1);
            }
            else if (slot == 2)
            {
                int left = shot.Targets[size - 1];
                foreach (var b in line)
                {
                    if (!Live(b)) continue;
                    Fire(b, 1);
                    if (--left == 0) break;
                }
            }
            else
            {
                if (MarkedTarget != null && !Live(MarkedTarget)) MarkedTarget = null;
                AcquireMark();
                var target = MarkedTarget ?? line.Find(Live);
                if (target == null) return;
                Fire(target, size + Marks);
                Marks = 0;
                MarkedTarget = null;
            }
        }
    }
}
