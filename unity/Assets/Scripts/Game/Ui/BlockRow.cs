using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// The hand along the bottom of the block fight: Defend and Potion on the left, the row of slots (BlockData.Slots, nine),
    /// the Next ring, the pocket's three sockets and the Special on the right. Every place comes from the constants below.
    /// The hand is independent of Anim.Speed. Keep the pointer captured even when the next block drops.
    /// </summary>
    internal sealed partial class BlockRow
    {
        // The row: slot i's left edge is Left + Pitch * i; a slot is Tile wide (a run of n: Pitch * n - Gap).
        public const float Left = 150, Pitch = 96, Gap = 8, Tile = Pitch - Gap, Top = 586, High = 104;
        // Left of the row: Defend and Potion.
        const float SideX = 78, SideW = 120;
        // Right of the row: the Next ring and its preview, the three sockets, the Special button.
        const float RingX = 1016, RingY = 597, RingD = 74, SocketX = 1102, SocketStep = 58, SocketW = 56, SocketH = 58;
        const float FireX = SocketX + (SocketStep * 2 + SocketW) / 2, FireY = 684;

        readonly BlockFight f;
        readonly Action<Func<bool>> act;
        readonly VisualElement panel, tiles, sockets, focus, lockBar, prompt;
        readonly Label focusText, help, caption, tip, promptText, nextLabel;
        readonly float rowWidth;
        string hover;
        float hoverTime;
        readonly UiButton defend, potion, fire;
        readonly Ring dropRing, shieldRing;
        readonly List<(VisualElement tile, float travel, bool merge, bool drop)> arrivals = new List<(VisualElement, float, bool, bool)>();
        readonly List<(VisualElement tile, int start)> groups = new List<(VisualElement, int)>();
        readonly List<int> previous = new List<int>();
        int oldSockets = -1, oldNext, removed = -1, removedCount;
        int pointer = -1;
        float age, lift;
        bool oldMode, oldWalking;
        int lit, weaves;
        VisualElement ghost, preview;
        bool dealt;
        Vector2 start;
        static readonly Color Honey = Design.Hex(0xffdb79), Ice = Design.Hex(0x86edf4);

        /// <summary>A slot's left edge.</summary>
        public static float SlotX(int i) => Left + Pitch * i;

        /// <summary>A kind's tile colour (its data's dye; lilac when it has none).</summary>
        public static Color Dye(BlockMove move) => Design.Hex(move?.Dye ?? 0xcbb0ee);

        /// <summary>A kind's icon (its data's; the smoke when it has none).</summary>
        public static string IconOf(BlockMove move) => move?.Icon != null && Felt.HasIcon(move.Icon) ? move.Icon : "skill_smoke_bomb";

        /// <summary>A kind tile: its icon, its name, its dye (`on`), or dark (not yet in the pocket). `w` x `h` design px.</summary>
        public static VisualElement Badge(VisualElement parent, float x, float y, BlockMove move, bool on, float w = 70, float h = 68, int seed = 61, int shot = 0)
        {
            var sheet = Felt.MakePatch(parent, x, y, w, h, seed,
                Felt.Patch.Button(on ? Dye(move) : Design.Hex(0x27483d)), blocksClicks: false);
            float k = h / 68f, icon = 36 * k;
            if (shot > 0) SpellArt.Shot(sheet.Content, (w-icon)/2,4*k,icon,shot);
            else SpellArt.Emblem(sheet.Content, (w - icon) / 2, 4 * k, icon, move);
            string title = shot > 0 ? Db.Data.Blocks.Ranger.Shots[shot-1].Name : move.Name;
            var name = Ui.Text(sheet.Content, w / 2, h - 16 * k, title, Mathf.Max(13, 16 * k), on ? Felt.Text : Felt.Cream, true, .5f, .5f);
            FitName(name, w);
            return sheet.Root;
        }

        // The small recipe and Next cards also have to fit names like Rallying Roar.
        static void FitName(Label label, float width)
        {
            label.RegisterCallback<GeometryChangedEvent>(e =>
            {
                if (e.newRect.width <= 0) return;
                float scale = Mathf.Min(1, (width - 7) / e.newRect.width);
                label.style.scale = new Scale(new Vector3(scale, Mathf.Sqrt(scale), 1));
            });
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
            rowWidth = SlotX(f.Rules.Slots - 1) + Tile - Left;
            panel = UiMotion.Layer(root, "hand");
            Felt.MakePatch(panel, -12, 539, 1304, 200, 46, new Felt.Patch { Cloth = Design.Hex(0x396549), Band = 5 });
            Ui.Rect(panel, Left - 1, 548, rowWidth + 2, 14, Design.Hex(0x152e2a), 5);
            focus = Ui.Rect(panel, Left + 2, 551, rowWidth - 4, 8, Ice, 3);
            focusText = Ui.Text(panel, SideX, 557, "", 17, Ice, true, .5f, .5f);
            help = Ui.Text(panel, Left + 2, 571, "", 16, Felt.Cream, true, 0, .5f);
            Ui.Text(panel, Left + rowWidth, 571, "Click a group to play", 16, Felt.Cream, true, 1, .5f);
            for (int i = 0; i < f.Rules.Slots; i++)
            {
                float x = SlotX(i);
                Ui.Rect(panel, x, Top, Tile, High, Design.Hex(0x1d3e31, .75f), 7, 2, Design.Hex(0x99b894, .48f));
                Diamond(panel, x + Tile / 2, Top + High / 2, 9, Design.Hex(0xa6c8a9, .28f));
            }
            tiles = UiMotion.Layer(panel, "groups");
            lockBar = Ui.Rect(panel, Left, 704, rowWidth, 4, Honey, 2);
            nextLabel = Ui.Text(panel, RingX + RingD / 2, 568, "Next", 19, Felt.Cream, true, .5f, .5f);
            dropRing = new Ring(panel, RingX, RingY, RingD);
            sockets = UiMotion.Layer(panel, "special");
            caption = Ui.Text(panel, FireX, 568, "", 15, Felt.Cream, true, .5f, .5f);

            defend = new UiButton(panel, SideX, 607, "Defend", () => act(f.Defend), SideW, 58, 19, "Ready");
            defend.name = "block-defend";
            shieldRing = new Ring(panel, SideX - SideW / 2 - 8, 594, 28);
            Felt.Icon(shieldRing, 5, 5, 18, "shield");
            potion = new UiButton(panel, SideX, 677, "Potion", () => act(f.Potion), SideW, 58, 18, $"+{f.PotionHeal:0} HP", Design.Hex(0xfaa288));
            potion.name = "block-potion";
            fire = new UiButton(panel, FireX, FireY, "", () =>
            {
                removed = f.Board ? f.Match : -1;
                removedCount = 3;
                act(f.Fire);
            }, SocketStep * 2 + SocketW, 42, 19, color: Honey);
            fire.name = "block-fire";
            tip = Ui.Text(panel, Left + rowWidth / 2, 517, "", 18, Felt.Cream, true, .5f, .5f, stroke: true);
            tip.style.backgroundColor = Design.Hex(0x162e29, .95f);
            tip.style.paddingLeft = tip.style.paddingRight = 13;
            tip.style.paddingTop = tip.style.paddingBottom = 5;
            Ui.Round(tip, 4);
            prompt = Felt.MakePatch(panel, 6, 500, 190, 34, 31, Felt.Patch.Button(Felt.Red), -2, false).Root;
            promptText = Ui.Text(prompt, 95, 15, "", 19, Felt.Cream, true, .5f, .5f);
            Tick(0);
        }

        static void Diamond(VisualElement parent, float cx, float cy, float size, Color dye)
        {
            var mark = Ui.Rect(parent, cx - size / 2, cy - size / 2, size, size, dye);
            mark.style.rotate = new Rotate(45);
        }

        BlockMove Kind(int slot) => f.Kit.Kinds[slot - 1];

        void Build()
        {
            hover = null;
            lit = f.LitSlots;
            bool reshaped = f.Weaves != weaves;
            int used = 0;
            if (reshaped && f.LastPlayedSlot < previous.Count)
            {
                int start = f.LastPlayedSlot;
                for (int j = start; j < previous.Count && j < start + 3 && previous[j] == previous[start]; j++)
                    used |= 1 << j;
            }
            weaves = f.Weaves;
            tiles.Clear();
            arrivals.Clear();
            groups.Clear();
            age = 0;
            for (int i = 0; i < f.Row.Count;)
            {
                int n = f.Run(i);
                float width = Pitch * n - Gap;
                var move = Kind(f.Row[i]);
                var chip = Felt.MakePatch(tiles, SlotX(i), Top, width, High, 40 + i,
                    new Felt.Patch { Cloth = Dye(move), Thick = 6, Snip = 8, Wobble = 1.8f });
                var e = chip.Content;
                e.name = "run-" + i;
                if (n > 1)
                {
                    Ui.Text(e, width - 12, 17, "x" + n, 23, Felt.Text, true, 1, .5f);
                    for (int j = 0; j < 2; j++)
                        SpellArt.Emblem(e, j == 0 ? 12 : width - 46, 40, 32, move).style.opacity = .29f;
                }
                if (f.Kit.Ranger)
                {
                    SpellArt.Shot(e,width/2-29,3,46,f.Row[i]);
                    SpellArt.Emblem(e,width/2+5,23,29,move);
                }
                else if (f.Necromancer)
                {
                    SpellArt.Emblem(e,width/2-17,1,34,move);
                    var tag = Ui.Rect(e,width/2-35,35,70,19,Design.Hex(0x174139),5);
                    tag.AddToClassList(FeltPass.Keep);
                    Fonts.Bold(Ui.Text(tag,35,9,n == 1 ? "Strike" : n == 2 ? "+1 attack" : "Sweep",14,Felt.Cream,true,.5f,.5f));
                }
                else SpellArt.Emblem(e, width / 2 - 23, 5, 46, move);
                // Keep the rank physically apart from the diamonds (run size) and upper-right gold link.
                int level = f.Battle.Spells?.LevelOf(move.Id) ?? 0;
                if (level > 0)
                {
                    bool master = level == SpellProgress.MaxLevel;
                    var tag = Ui.Rect(e, 4, 78, 30, 18, master ? Honey : Design.Hex(0x293535), 4);
                    tag.AddToClassList(FeltPass.Keep);
                    Fonts.Bold(Ui.Text(tag,15,9,"Lv "+level,12,master ? Felt.Ink : Felt.Cream,true,.5f,.5f));
                }
                string title = f.Kit.BlockName(f.Row[i]);
                var name = Ui.Text(e, width / 2, 67, title, title.Length > 6 ? 18 : 21, Felt.Text, false, .5f, .5f);
                Fonts.Title(name);
                if (n == 1) FitName(name, width);
                bool linked = (lit & (1 << i)) != 0;
                float centre = width / 2 + (linked && level > 0 ? 14 : 0);
                for (int j = 0; j < n; j++) Diamond(e, centre + (j - (n - 1) * .5f) * 16, 90, 8, Felt.Text);
                if (n == 3) Ui.Rect(e, 3, 3, width - 6, High - 7, Color.clear, 6, 3, Design.Hex(0xfff0a0));
                if (linked)
                {
                    Ui.Rect(e, 2, 2, width - 4, High - 5, Color.clear, 6, 4, Design.Hex(0xffe379));
                    var seal = Ui.Rect(e, width - 35, 1, 35, 27, Design.Hex(0x773623), 5, 2, Honey);
                    Ui.Text(seal, 17, 13, "x3", 17, Honey, true, .5f, .5f);
                    Diamond(e, centre - 16, 90, 8, Honey);
                    Diamond(e, centre + 16, 90, 8, Honey);
                }
                if (f.FastHand)
                {
                    // The drawing springs into place. Its whole destination accepts the next press immediately.
                    var slot = new VisualElement { name = "press-" + i, pickingMode = PickingMode.Position };
                    Ui.Place(slot, SlotX(i), Top);
                    Ui.Size(slot, width, High);
                    tiles.Add(slot);
                    e.pickingMode = PickingMode.Ignore;
                    Capture(slot, i, n);
                }
                else Capture(e, i, n);
                bool incoming = (!f.FastHand ? previous.Count > 0 : dealt) && i + n > previous.Count && removed < 0;
                float offset = removed >= 0 && i >= removed ? removedCount * Pitch
                    : incoming && n == 1 ? RingX - SlotX(i) : 0;
                // After a book moves the blocks, let them slide from their original
                // positions. New copies grow out of the row instead of sliding through it.
                bool merged = n > 1 && (incoming || (removed > i && removed < i + n));
                if (reshaped)
                {
                    float travel = 0;
                    for (int k = 0; k < n; k++)
                        for (int j = 0; j < previous.Count; j++)
                        {
                            if ((used & (1 << j)) != 0 || previous[j] != f.Row[i]) continue;
                            used |= 1 << j;
                            travel += j - (i + k);
                            break;
                        }
                    offset = travel * Pitch / n;
                    merged = true;
                }
                bool drop = f.FastHand && incoming;
                if (f.FastHand) offset = drop ? 0 : Mathf.Min(offset, Pitch * .42f);
                arrivals.Add((chip.Root, offset, merged, drop));
                groups.Add((chip.Root, i));
                i += n;
            }
            dealt = true;
            previous.Clear();
            previous.AddRange(f.Row);
            removed = -1;
            if (f.Board && f.Match >= 0)
            {
                float x = SlotX(f.Match), w = Pitch * 3 - Gap;
                Ui.Rect(tiles, x, Top - 4, w, 5, Honey);
                Ui.Rect(tiles, x, Top - 4, 5, 23, Honey);
                Ui.Rect(tiles, x + w - 5, Top - 4, 5, 23, Honey);
            }
            Grey();
        }

        // While the next monster walks in, groups that attack wait: they are greyed.
        void Grey()
        {
            foreach (var (tile, at) in groups)
                tile.style.opacity = f.Walking && at < f.Row.Count && (f.Kit.Ranger || !Kind(f.Row[at]).Harmless) ? .38f : 1;
        }

        string Describe(BlockMove move, int n)
        {
            string run = n == 1 ? "a single" : n == 2 ? "a pair" : "a run of 3";
            int level = f.Battle.Spells?.LevelOf(move.Id) ?? 0;
            string rank = level > 0 ? $" Lv {level}" : "";
            string line = $"{move.Name}{rank}, {run}:  {move.Text}";
            if (n == 3) line += $"   +{f.Rules.Refund:0.#}s Focus";
            if (f.Kit.Ranger)
            {
                var shot = f.Kit.Shot(Array.IndexOf(f.Kit.Kinds,move)+1);
                line = $"{shot.Name}   ·   {shot.Text}   {move.Name}{rank}   ·   {move.Job}";
            }
            if (f.Walking && (f.Kit.Ranger || !move.Harmless)) line = $"{move.Name} waits until the foe arrives";
            return line;
        }

        void Capture(VisualElement e, int i, int n)
        {
            var move = Kind(f.Row[i]);
            e.RegisterCallback<PointerEnterEvent>(_ =>
            {
                e.style.translate = new Translate(0, -3);
                hover = (lit & (1 << i)) != 0 ? f.Link.Name + "   •   " + Describe(move, 3) : Describe(move, n);
                hoverTime = 0;
            });
            e.RegisterCallback<PointerLeaveEvent>(_ => { e.style.translate = new Translate(0, 0); hover = null; });
            e.RegisterCallback<PointerDownEvent>(ev =>
            {
                if (ev.button != 0 || pointer >= 0 || !f.Ready) return;
                if (f.FastHand && f.Board)
                {
                    ev.StopPropagation();
                    PlayAt(i);
                    return;
                }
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
                ghost ??= Badge(panel, 0, 0, move, true,shot:f.Kit.Ranger ? Array.IndexOf(f.Kit.Kinds,move)+1 : 0);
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
            Grey();
        }

        /// <summary>Play the group at `index` as a click does (the drive helper; the same path as the mouse).</summary>
        public void PlayAt(int index)
        {
            if (!f.CanPlay(index)) return;
            removed = index;
            removedCount = f.Run(index);
            act(() => f.Play(index));
        }

        void Recipe()
        {
            sockets.Clear();
            for (int i = 0; i < 3; i++)
            {
                int index = i;
                int got = f.Board ? 0 : f.Pocket[i];
                int slot = got == 0 ? f.Kit.Special.Pattern[i] : got;
                float x = SocketX + SocketStep * i;
                var b = Badge(sockets, x, Top, Kind(slot), got != 0 || f.Armed, SocketW, SocketH, 61 + i,f.Kit.Ranger ? slot : 0);
                if (!f.Board && f.Wrong(i))
                {
                    Ui.Rect(b, 0, 0, SocketW, SocketH, Design.Hex(0xc23236, .34f), 5, 3, Felt.Red);
                    Ui.Rect(b, SocketW - 22, -8, 26, 26, Felt.Bad, 13, 2, Felt.Cream);
                    Ui.Text(b, SocketW - 9, 5, "X", 17, Felt.Cream, true, .5f, .5f);
                    b.pickingMode = PickingMode.Position;
                    b.RegisterCallback<PointerUpEvent>(e => { if (e.button == 0) act(() => f.Discard(index)); });
                }
                else if (got == 0 && !f.Armed)
                    Ui.Rect(b, 4, SocketH - 6, SocketW - 8, 3, Dye(Kind(slot)), 1);
            }
        }

        public void Tick(float dt)
        {
            Launch(dt);
            bool changed = previous.Count != f.Row.Count || oldMode != f.Board || lit != f.LitSlots;
            for (int i = 0; !changed && i < f.Row.Count; i++) changed = previous[i] != f.Row[i];
            if (changed && pointer < 0) Build();
            else if (oldWalking != f.Walking && pointer < 0) Grey();
            oldWalking = f.Walking;
            age += dt;
            float duration = !f.FastHand ? .18f : .13f;
            float t = Mathf.Clamp01(age / duration);
            if (age <= duration + dt)
                foreach (var a in arrivals)
                {
                    float bounce = Mathf.Sin(Mathf.PI * t);
                    float enter = a.drop ? 1 - Mathf.Min(1, t / .65f) : 0;
                    float pop = a.merge ? .08f : a.drop ? .06f : 0;
                    a.tile.style.translate = new Translate(a.travel * Mathf.Pow(1 - t, 3),
                        a.drop ? -High * .68f * enter * enter + 4 * bounce : 0);
                    a.tile.style.scale = new Scale(new Vector3(1 + pop * bounce - .16f * enter,
                        1 + pop * bounce + .13f * enter, 1));
                }

            if (oldNext != f.Next || preview == null)
            {
                preview?.RemoveFromHierarchy();
                oldNext = f.Next;
                preview = Badge(panel, RingX + (RingD - SocketW) / 2, RingY + (RingD - SocketH) / 2, Kind(f.Next), true, SocketW, SocketH, 77,f.Kit.Ranger ? f.Next : 0);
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
            bool canFire = f.Armed && (!f.Walking || f.Kit.Special.Harmless);
            caption.text = ghost != null ? (lift >= 60 ? "Release to pocket" : "Drag higher") :
                f.Armed && !canFire ? "Wait for the foe" :
                f.Armed ? "Special ready!" : f.Board ? "Match this order" :
                wrong ? "Click the X to discard" : f.PocketRest > 0 ? "Pocket closed" : "Drag a block up";
            fire.SetText(f.Kit.Special.Name + (f.Armed || f.Board ? "" : f.PocketRest > 0 ?
                $"  {Math.Ceiling(f.PocketRest)}s" : $"  {right}/3"));
            if (fire.Enabled != canFire) fire.SetEnabled(canFire);
            fire.style.opacity = canFire ? 1 : .72f;
            focus.style.width = (float)((rowWidth - 4) * f.Focus / f.Rules.Focus);
            focusText.text = $"Focus {f.Focus:0.0}s";
            help.text = f.Exhausted ? "Recharging..." : f.Slowed ? "Slow motion    /    20% speed" : "Hold right mouse or Space to slow time";
            lockBar.style.width = (float)(rowWidth * f.Lock / f.Rules.Hands);
            bool full = f.FastHand && f.Row.Count == f.Rules.Slots;
            nextLabel.text = full ? "Full" : "Next";
            nextLabel.style.color = full ? Honey : Felt.Cream;
            dropRing.Set(f.Drop / f.DropTime, full ? Felt.Red : Honey);
            var threat = f.NextAttacker;
            bool now = (f.Crowd ? threat.Intent.Power > 0 : f.Heavy)
                && !f.Walking && f.SecondsTo(threat) <= f.Rules.Defend && f.Rest <= 0;
            hoverTime += dt;
            tip.style.display = hover != null && hoverTime > .32f && pointer < 0 && !now ? DisplayStyle.Flex : DisplayStyle.None;
            tip.text = hover ?? "";
            prompt.style.display = now ? DisplayStyle.Flex : DisplayStyle.None;
            if (now) promptText.text = threat.Intent.Name + "!";
            prompt.style.scale = new Scale(Vector3.one * (1 + .055f * Mathf.Sin((float)f.Real * 17)));
            defend.style.scale = new Scale(Vector3.one * (now ? 1 + .04f * Mathf.Sin((float)f.Real * 17) : 1));
            defend.SetText(now ? "Defend!" : "Defend", f.Cover > 0 ? "Blocking" : f.Rest > 0 ? $"{f.Rest:0.0}s" : "Ready");
            shieldRing.style.display = now ? DisplayStyle.None : DisplayStyle.Flex;
            shieldRing.Set(f.Cover > 0 ? f.Cover / f.Rules.Defend : 1 - f.Rest / f.Rules.Rest, f.Cover > 0 ? Ice : Felt.Good);
            potion.SetText(f.Potions > 0 ? "Potion x" + f.Potions : "No potions", f.PotionRest > 0 ? $"{f.PotionRest:0.0}s" : $"+{f.PotionHeal:0} HP");
            bool canDrink = f.PotionRest <= 0 && f.Potions > 0 && f.Hero.Hp < f.Hero.MaxHp;
            if (potion.Enabled != canDrink) potion.SetEnabled(canDrink);
            potion.style.opacity = canDrink ? 1 : .7f;
        }
    }
}
