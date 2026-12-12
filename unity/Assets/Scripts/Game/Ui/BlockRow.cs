using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>The hand is independent of Anim.Speed. Keep the pointer captured even when the next block drops.</summary>
    internal sealed class BlockRow
    {
        readonly BlockFight f;
        readonly Action<Func<bool>> act;
        readonly VisualElement panel, tiles, sockets, focus, lockBar, prompt;
        readonly Label focusText, help, caption, tip;
        string hover;
        float hoverTime;
        readonly UiButton defend, potion, fire;
        readonly Ring dropRing, shieldRing;
        readonly List<(VisualElement tile, float travel, bool merge)> arrivals = new List<(VisualElement, float, bool)>();
        readonly List<int> previous = new List<int>();
        int oldSockets = -1, oldNext, removed = -1, removedCount;
        int pointer = -1;
        float age, lift;
        bool oldMode;
        VisualElement ghost, preview;
        Vector2 start;
        static readonly Color Honey = Design.Hex(0xffdb79), Ice = Design.Hex(0x86edf4);

        public static (string icon, long dye) Art(string name) => name switch
        {
            "Strike" => ("skill_heavy_strike", 0xf3a168),
            "Guard" => ("skill_shield_bash", 0x86c8dd),
            "Shout" => ("skill_war_cry", 0xffd66b),
            "Wind" => ("skill_gale", 0x76d9cb),
            "Fire" => ("skill_ember_bolt", 0xff9164),
            "Support" => ("skill_mend", 0xffd978),
            "Poison" => ("skill_envenom", 0xadd96b),
            "Cut" => ("skill_twin_cut", 0xfe9f7e),
            _ => ("skill_smoke_bomb", 0xcbb0ee)
        };

        public static VisualElement Badge(VisualElement parent, float x, float y, string name, bool on)
        {
            var art = Art(name);
            var sheet = Felt.MakePatch(parent, x, y, 70, 68, 61,
                Felt.Patch.Button(on ? Design.Hex(art.dye) : Design.Hex(0x27483d)), blocksClicks: false);
            Felt.Icon(sheet.Content, 17, 4, 36, art.icon, !on);
            Ui.Text(sheet.Content, 35, 52, name, 16, on ? Felt.Text : Felt.Cream, true, .5f, .5f);
            return sheet.Root;
        }

        sealed class Ring : VisualElement
        {
            public float Ratio;
            public Color Tint;
            public Ring(VisualElement parent, float x, float y, float diameter)
            {
                pickingMode = PickingMode.Ignore;
                Ui.Place(this, x, y);
                Ui.Size(this, diameter, diameter);
                parent.Add(this);
                generateVisualContent += ctx =>
                {
                    var p = ctx.painter2D;
                    float r = diameter / 2;
                    void Arc(float part, Color color, float width)
                    {
                        if (part <= 0) return;
                        p.BeginPath();
                        p.lineWidth = width;
                        p.strokeColor = color;
                        p.Arc(new Vector2(r, r), r - 4, Angle.Degrees(-90), Angle.Degrees(-90 + 359.9f * part));
                        p.Stroke();
                    }
                    Arc(1, Design.Hex(0x142824, .66f), 7);
                    Arc(Mathf.Clamp01(Ratio), Tint, 5);
                };
            }

            public void Set(double progress, Color color)
            {
                Tint = color;
                Ratio = (float)progress;
                MarkDirtyRepaint();
            }
        }

        public BlockRow(VisualElement root, BlockFight fight, Action<Func<bool>> action)
        {
            f = fight;
            act = action;
            panel = UiMotion.Layer(root, "hand");
            Felt.MakePatch(panel, -12, 539, 1304, 200, 46, new Felt.Patch { Cloth = Design.Hex(0x396549), Band = 5 });
            Ui.Rect(panel, 169, 548, 714, 14, Design.Hex(0x152e2a), 5);
            focus = Ui.Rect(panel, 172, 551, 708, 8, Ice, 3);
            focusText = Ui.Text(panel, 90, 557, "", 18, Ice, true, .5f, .5f);
            help = Ui.Text(panel, 172, 571, "", 16, Felt.Cream, true, 0, .5f);
            Ui.Text(panel, 880, 571, "Click a group to play", 16, Felt.Cream, true, 1, .5f);
            for (int i = 0; i < f.Rules.Slots; i++)
            {
                float x = 170 + 120 * i;
                Ui.Rect(panel, x, 585, 112, 111, Design.Hex(0x1d3e31, .75f), 7, 2, Design.Hex(0x99b894, .48f));
                Diamond(panel, x + 56, 641, 10, Design.Hex(0xa6c8a9, .28f));
            }
            tiles = UiMotion.Layer(panel, "groups");
            lockBar = Ui.Rect(panel, 170, 708, 712, 4, Honey, 2);
            Ui.Text(panel, 941, 565, "Next", 21, Felt.Cream, true, .5f, .5f);
            dropRing = new Ring(panel, 890, 588, 102);
            sockets = UiMotion.Layer(panel, "special");
            caption = Ui.Text(panel, 1132, 563, "", 17, Felt.Cream, true, .5f, .5f);

            defend = new UiButton(panel, 90, 607, "Defend", () => act(f.Defend), 134, 60, 20, "Ready");
            shieldRing = new Ring(panel, 26, 592, 31);
            Felt.Icon(shieldRing, 6, 6, 19, "shield");
            potion = new UiButton(panel, 90, 679, "Potion", () => act(f.Potion), 134, 60, 19, "+40 HP", Design.Hex(0xfaa288));
            fire = new UiButton(panel, 1131, 684, "", () =>
            {
                removed = f.Board ? f.Match : -1;
                removedCount = 3;
                act(f.Fire);
            }, 250, 43, 21, color: Honey);
            tip = Ui.Text(panel, 526, 517, "", 18, Felt.Cream, true, .5f, .5f, stroke: true);
            tip.style.backgroundColor = Design.Hex(0x162e29, .95f);
            tip.style.paddingLeft = tip.style.paddingRight = 13;
            tip.style.paddingTop = tip.style.paddingBottom = 5;
            Ui.Round(tip, 4);
            prompt = Felt.MakePatch(panel, 15, 500, 151, 34, 31, Felt.Patch.Button(Felt.Red), -2, false).Root;
            Ui.Text(prompt, 75, 15, "Root Crush!", 21, Felt.Cream, true, .5f, .5f);
            Tick(0);
        }

        static void Diamond(VisualElement parent, float cx, float cy, float size, Color dye)
        {
            var mark = Ui.Rect(parent, cx - size / 2, cy - size / 2, size, size, dye);
            mark.style.rotate = new Rotate(45);
        }

        string Name(int slot) => f.Kit.Kinds[slot - 1].Name;

        void Build()
        {
            hover = null;
            tiles.Clear();
            arrivals.Clear();
            age = 0;
            for (int i = 0; i < f.Row.Count;)
            {
                int n = f.Run(i);
                float width = 120 * n - 8;
                var art = Art(Name(f.Row[i]));
                var chip = Felt.MakePatch(tiles, 170 + i * 120, 585, width, 107, 40 + i,
                    new Felt.Patch { Cloth = Design.Hex(art.dye), Thick = 6, Snip = 8, Wobble = 1.8f });
                var e = chip.Content;
                e.name = "run-" + i;
                if (n > 1)
                {
                    Ui.Text(e, width - 18, 19, "x" + n, 25, Felt.Text, true, 1, .5f);
                    for (int j = 0; j < 2; j++)
                        Felt.Icon(e, (j == 0 ? 20 : width - 55), 42, 35, art.icon).style.opacity = .22f;
                }
                Felt.Icon(e, width / 2 - 26, 3, 52, art.icon);
                Fonts.Title(Ui.Text(e, width / 2, 69, Name(f.Row[i]), 24, Felt.Text, false, .5f, .5f));
                for (int j = 0; j < n; j++) Diamond(e, width / 2 + (j - (n - 1) * .5f) * 17, 93, 8, Felt.Text);
                if (n == 3) Ui.Rect(e, 3, 3, width - 6, 100, Color.clear, 6, 3, Design.Hex(0xfff0a0));
                Capture(e, i, n);
                bool incoming = previous.Count > 0 && i + n > previous.Count && removed < 0;
                float offset = removed >= 0 && i >= removed ? removedCount * 120 : incoming && n == 1 ? 900 - 170 - i * 120 : 0;
                arrivals.Add((chip.Root, offset, n > 1 && (incoming || (removed > i && removed < i + n))));
                i += n;
            }
            previous.Clear();
            previous.AddRange(f.Row);
            removed = -1;
            if (f.Board && f.Match >= 0)
            {
                float x = 170 + f.Match * 120;
                Ui.Rect(tiles, x, 581, 352, 5, Honey);
                Ui.Rect(tiles, x, 581, 5, 23, Honey);
                Ui.Rect(tiles, x + 347, 581, 5, 23, Honey);
            }
        }

        string Describe(BlockMove move, int n)
        {
            int k = n - 1;
            var parts = new List<string>();
            if (move.Power != null) parts.Add($"{move.Power[k]:0.##}x hit");
            if (move.Heal != null && move.Heal[k] > 0) parts.Add($"Heal {move.Heal[k] * 100:0}% HP");
            if (move.Guard != null) parts.Add($"Next hit deals {100 * (1 - move.Guard[k]):0}% less");
            if (move.Shield && n == 3) parts.Add($"Shield for {f.Rules.Shield:0.#}s");
            if (move.Payoff != null) parts.Add("+50% against Poison");
            double odds = move.Odds?[k] ?? 1;
            if (move.Status != null && odds > 0)
            {
                string name = move.Status == "evasive" ? "Smoke" : Db.Status(move.Status).Name;
                string chance = odds < 1 ? $"{100 * odds:0}% " : "";
                parts.Add($"{chance}{name} for {move.Turns[k] * f.Rules.Turn:0.#}s");
            }
            if (n == 3) parts.Add("+0.8s Focus");
            return string.Join("    /    ", parts);
        }

        void Capture(VisualElement e, int i, int n)
        {
            var move = f.Kit.Kinds[f.Row[i] - 1];
            string detail = Describe(move, n);
            e.RegisterCallback<PointerEnterEvent>(_ =>
            {
                e.style.translate = new Translate(0, -3);
                hover = detail;
                hoverTime = 0;
            });
            e.RegisterCallback<PointerLeaveEvent>(_ => { e.style.translate = new Translate(0, 0); hover = null; });
            e.RegisterCallback<PointerDownEvent>(ev =>
            {
                if (ev.button != 0 || pointer >= 0 || !f.Ready) return;
                start = panel.WorldToLocal(ev.position);
                pointer = ev.pointerId;
                e.CapturePointer(pointer);
                e.style.opacity = .82f;
                ev.StopPropagation();
            });
            e.RegisterCallback<PointerMoveEvent>(ev =>
            {
                if (pointer != ev.pointerId || f.Board) return;
                Vector2 pos = panel.WorldToLocal(ev.position);
                lift = start.y - pos.y;
                if (lift < 10 && ghost == null) return;
                ghost ??= Badge(panel, 0, 0, Name(f.Row[i]), true);
                ghost.style.translate = new Translate(pos.x - 35, pos.y - 37);
                ghost.style.opacity = lift >= 60 ? 1 : .65f;
            });
            e.RegisterCallback<PointerUpEvent>(ev =>
            {
                if (ev.button != 0 || pointer != ev.pointerId) return;
                Vector2 pos = panel.WorldToLocal(ev.position);
                e.ReleasePointer(pointer);
                EndDrag(e);
                if (start.y - pos.y >= 60 && !f.Board)
                {
                    removed = i;
                    removedCount = 1;
                    int count = f.Stored;
                    act(() => f.Store(i));
                    if (count == f.Stored) removed = -1;
                    else Sfx.Play("glint");
                }
                else if (Vector2.Distance(pos, start) < 18 && f.Run(i) == n)
                {
                    removed = i;
                    removedCount = n;
                    act(() => f.Play(i));
                }
                ev.StopPropagation();
            });
            e.RegisterCallback<PointerCaptureOutEvent>(_ => EndDrag(e));
        }

        void EndDrag(VisualElement e)
        {
            pointer = -1;
            e.style.opacity = 1;
            ghost?.RemoveFromHierarchy();
            ghost = null;
        }

        void Recipe()
        {
            sockets.Clear();
            for (int i = 0; i < 3; i++)
            {
                int index = i;
                int got = f.Board ? 0 : f.Pocket[i];
                int slot = got == 0 ? f.Kit.Special.Pattern[i] : got;
                float x = 1006 + 91 * i;
                var b = Badge(sockets, x, 585, Name(slot), got != 0 || f.Armed);
                if (!f.Board && f.Wrong(i))
                {
                    Ui.Rect(b, 0, 0, 70, 68, Design.Hex(0xc23236, .34f), 5, 3, Felt.Red);
                    Ui.Rect(b, 45, -7, 29, 29, Felt.Bad, 15, 2, Felt.Cream);
                    Ui.Text(b, 59, 6, "X", 19, Felt.Cream, true, .5f, .5f);
                    b.pickingMode = PickingMode.Position;
                    b.RegisterCallback<PointerUpEvent>(e => { if (e.button == 0) act(() => f.Discard(index)); });
                }
                else if (got == 0 && !f.Armed)
                    Ui.Rect(b, 4, 62, 62, 3, Design.Hex(Art(Name(slot)).dye), 1);
            }
        }

        public void Tick(float dt)
        {
            bool changed = previous.Count != f.Row.Count || oldMode != f.Board;
            for (int i = 0; !changed && i < f.Row.Count; i++) changed = previous[i] != f.Row[i];
            if (changed && pointer < 0) Build();
            age += dt;
            float t = Mathf.Clamp01(age / .18f);
            if (age <= .18f + dt)
                foreach (var a in arrivals)
                {
                    a.tile.style.translate = new Translate(a.travel * Mathf.Pow(1 - t, 3), 0);
                    a.tile.style.scale = new Scale(Vector3.one * (1 + (a.merge ? .08f : 0) * Mathf.Sin(Mathf.PI * t)));
                }

            if (oldNext != f.Next)
            {
                preview?.RemoveFromHierarchy();
                oldNext = f.Next;
                preview = Badge(panel, 906, 604, Name(f.Next), true);
                preview.style.scale = new Scale(Vector3.one * .84f);
            }
            int key = f.Pocket[0] * 16 + f.Pocket[1] * 4 + f.Pocket[2] + (f.Armed ? 64 : 0);
            if (oldSockets != key || oldMode != f.Board)
            {
                Recipe();
                oldSockets = key;
            }
            oldMode = f.Board;
            int right = 0;
            bool wrong = false;
            for (int i = 0; i < 3; i++)
                if (f.Wrong(i)) wrong = true;
                else if (f.Pocket[i] != 0) right++;
            caption.text = ghost != null ? (lift >= 60 ? "Release to pocket" : "Drag higher") :
                f.Armed ? "Special ready!" : f.Board ? "Match this order in the row" :
                wrong ? "Click the X to discard" : f.PocketRest > 0 ? "Pocket closed" : "Drag a block up to pocket it";
            fire.SetText(f.Kit.Special.Name + (f.Armed || f.Board ? "" : f.PocketRest > 0 ?
                $"   {Math.Ceiling(f.PocketRest)}s" : $"   {right} / 3"));
            if (fire.Enabled != f.Armed) fire.SetEnabled(f.Armed);
            fire.style.opacity = f.Armed ? 1 : .72f;
            focus.style.width = (float)(708 * f.Focus / f.Rules.Focus);
            focusText.text = $"Focus   {f.Focus:0.0}s";
            help.text = f.Exhausted ? "Recharging..." : f.Slowed ? "Slow motion    /    20% speed" : "Hold right mouse or Space to slow time";
            lockBar.style.width = (float)(712 * f.Lock / f.Rules.Hands);
            dropRing.Set(f.Drop / f.DropTime, Honey);
            bool now = f.Heavy && f.UntilHit <= f.Rules.Defend && f.Rest <= 0;
            hoverTime += dt;
            tip.style.display = hover != null && hoverTime > .32f && pointer < 0 && !now ? DisplayStyle.Flex : DisplayStyle.None;
            tip.text = hover ?? "";
            prompt.style.display = now ? DisplayStyle.Flex : DisplayStyle.None;
            prompt.style.scale = new Scale(Vector3.one * (1 + .055f * Mathf.Sin((float)f.Real * 17)));
            defend.style.scale = new Scale(Vector3.one * (now ? 1 + .04f * Mathf.Sin((float)f.Real * 17) : 1));
            defend.SetText(now ? "Defend now!" : "Defend", f.Cover > 0 ? "Blocking" : f.Rest > 0 ? $"{f.Rest:0.0}s" : "Ready");
            shieldRing.style.display = now ? DisplayStyle.None : DisplayStyle.Flex;
            shieldRing.Set(f.Cover > 0 ? f.Cover / f.Rules.Defend : 1 - f.Rest / f.Rules.Rest, f.Cover > 0 ? Ice : Felt.Good);
            potion.SetText("Potion  x" + f.Potions, f.PotionRest > 0 ? $"{f.PotionRest:0.0}s" : "+40 HP");
            bool canDrink = f.PotionRest <= 0 && f.Potions > 0 && f.Hero.Hp < f.Hero.MaxHp;
            if (potion.Enabled != canDrink) potion.SetEnabled(canDrink);
            potion.style.opacity = canDrink ? 1 : .7f;
        }
    }
}
