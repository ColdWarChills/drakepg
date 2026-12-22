using System;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    // The bar at the foot of the city (2026-12-22): the run he is about to start, all of it in one place and on the same dark
    // card as the fight's row of blocks. Three windows, one a climb: its boss stands in it as a cut-out, lit when the climb is
    // the one picked, black while it is locked; its name, how far he got there and, once won, its depth. Right of them a fourth
    // window with the light of the tower's gate behind the word: it starts the climb, and stays dark and says what is missing
    // while something is; a run left at a boss has two, going on and starting new. What goes along on the run
    // (the printer's card, the bell's curse) stands on a small sheet beside the bar, each with its word.
    public sealed partial class MaskClimbRoom
    {
        static readonly Rect BarAll = new Rect(209, 588, 862, 120), BarButton = new Rect(841, 598, 220, 100);
        static Rect BarWindow(int i) => new Rect(219 + 207 * i, 598, 201, 100);

        VisualElement bar;
        readonly ClimbWindow[] windows = new ClimbWindow[3];
        GateKey climbKey, onKey;
        float barShown;

        void MakeBar()
        {
            bar = new VisualElement { pickingMode = PickingMode.Ignore, name = "room-bar" };
            Ui.Place(bar, 0, 0);
            Ui.Size(bar, 1280, 720);
            bar.style.opacity = 0;
            Root.Add(bar);
            var ground = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Place(ground, 0, 0);
            Ui.Size(ground, 1280, 720);
            ground.generateVisualContent += ctx =>
            {
                ClimbRack.Fall(ctx, 548, 80, 724);
                ClimbRack.Sheet(ctx, BarAll, 7);
                for (int i = 0; i < 3; i++) ClimbRack.Hole(ctx, BarWindow(i), 5);
            };
            bar.Add(ground);
            // The sheet itself keeps clicks from the ground behind it.
            Ui.Rect(bar, BarAll.x, BarAll.y, BarAll.width, BarAll.height, Color.clear, blocksClicks: true).RegisterCallback<PointerDownEvent>(e => e.StopPropagation());
            for (int i = 0; i < 3; i++)
            {
                int t = i + 1;
                var w = windows[i] = new ClimbWindow(bar, BarWindow(i), t) { name = "room-climb-" + t };
                Click(w, () => PickClimb(t));
                w.RegisterCallback<PointerEnterEvent>(_ => w.Hot = true);
                w.RegisterCallback<PointerLeaveEvent>(_ => w.Hot = false);
                Tooltip.Attach(w, () => t > P.Open ? (ClimbStore.BossName(t), "Beat " + ClimbStore.BossName(t - 1) + " to open it.")
                    : (ClimbStore.BossName(t), P.Wins[t - 1] > 0 ? WonNote(t - 1) : "Not won yet"));
            }
            var r = BarButton;
            if (ClimbStore.RunGoesOn)
            {
                // The run he left at a boss: on from there, with the masks and cards it has.
                onKey = new GateKey(bar, new Rect(r.x, r.y, r.width, 60), "room-climb-on", "Climb on", 28);
                Click(onKey, ClimbOn);
                climbKey = new GateKey(bar, new Rect(r.x, r.y + 66, r.width, 34), "room-climb", "New climb", 17);
            }
            else climbKey = new GateKey(bar, r, "room-climb", "Climb", 38);
            Click(climbKey, Climb);
            climbKey.RegisterCallback<PointerEnterEvent>(_ => plaqueHover = true);
            climbKey.RegisterCallback<PointerLeaveEvent>(_ => plaqueHover = false);
            // The tower's gate starts it too.
            var door = Ui.Rect(Root, Door.x, Door.y, Door.width, Door.height, Color.clear);
            door.name = "room-door";
            Click(door, Climb);
            door.RegisterCallback<PointerEnterEvent>(_ => plaqueHover = true);
            door.RegisterCallback<PointerLeaveEvent>(_ => plaqueHover = false);
        }

        void RefreshBar()
        {
            for (int i = 0; i < 3; i++)
            {
                int t = i + 1, far = P.Far != null && i < P.Far.Length ? P.Far[i] : 0;
                bool open = t <= P.Open;
                string note = !open ? "Beat " + ShortName(t - 1) : P.Wins[i] > 0 ? "Best " + ClimbStore.Clock(P.Best[i])
                    : far > 0 ? $"{far} of {MaskClimb.Last} floors" : ClimbBook.RoadWords(ClimbBook.RoadsOf(t));
                windows[i].Set(open, t == tier, P.Wins[i] > 0, note);
            }
            int missing = 3 - WornCount;
            climbKey.Set(missing == 0, onKey == null, missing == 0 ? "" : missing == 1 ? "Wear 1 more mask" : $"Wear {missing} more masks");
            onKey?.Set(true, true, "");
        }

        void StepBar(float dt)
        {
            barShown = Mathf.Clamp01((clock - TowerDue) / .45f);
            float e = 1 - Mathf.Pow(1 - barShown, 3);
            bar.style.opacity = barShown;
            bar.style.translate = new Translate(0, (1 - e) * 46);
            foreach (var w in windows) w.Step(dt);
            climbKey.Hot = plaqueHover;
            climbKey.Step(dt);
            onKey?.Step(dt);
            plaqueNudge = Mathf.MoveTowards(plaqueNudge, 0, dt * 3.5f);
            climbKey.style.translate = new Translate(Mathf.Sin(plaqueNudge * 30) * 6 * plaqueNudge, 0);
        }

        /// <summary>The card the next run starts with and the curse it takes along, on a small sheet beside the bar.</summary>
        void RefreshAlong()
        {
            if (!Town) return;
            along?.RemoveFromHierarchy();
            along = null;
            int print = P.PrintNow, toll = P.TollNow, n = (print >= 0 ? 1 : 0) + (toll >= 0 ? 1 : 0);
            if (n == 0) return;
            const float W = 168, RowH = 50;
            float h = 12 + n * RowH;
            along = Ui.Rect(bar, BarAll.xMax + 14, BarAll.y + (BarAll.height - h) * .5f, W, h, Color.clear);
            along.pickingMode = PickingMode.Ignore;
            new ClimbSheet(along, W, h, 6);
            float y = 6;
            void Row(int place, Action<VisualElement> art, string small, string big, Color colour, string tip, string tipWords)
            {
                var row = Ui.Rect(along, 6, y, W - 12, RowH, Color.clear);
                row.name = "room-along-" + place;
                art(row);
                Ui.Text(row, 48, 15, small, 11.5f, ClimbSkin.Quiet, true, 0, .5f);
                Fonts.Heavy(Ui.Text(row, 48, 32, big, 15, colour, true, 0, .5f));
                Tooltip.Attach(row, tip, tipWords);
                Click(row, () => OpenCard(place));
                y += RowH;
            }
            if (print >= 0) Row(ClimbTown.Printer, r => new RowCardArt(r, 24, RowH * .5f, 36, (RowCard)print), "Starts with", RowCards.Names[print], ClimbSkin.Gold,
                RowCards.Names[print], RowCards.Words((RowCard)print, 1));
            if (toll < 0) return;
            bool counts = TollCounts(toll);
            Row(ClimbTown.Bell, r => new RowCardArt(r, 24, RowH * .5f, 36, (ClimbCurse)toll), "Cursed", $"Ink x{(counts ? ClimbTown.TollPay(toll) : 1):0.#}", counts ? ClimbSkin.Bad : ClimbSkin.Quiet,
                ClimbBook.CurseWords((ClimbCurse)toll), counts ? $"Every climb pays x{ClimbTown.TollPay(toll):0.#} ink." : $"Depth {DepthPicked(tier)} has it already.");
        }

        /// <summary>A window in the bar with a climb's boss in it.</summary>
        sealed class ClimbWindow : VisualElement
        {
            const float Figure = 94;
            readonly VisualElement boss;
            readonly Label caption, title, note;
            readonly Color light;
            readonly float w, h;
            bool open, picked, hot;
            float glow, drawn = -1;

            public bool Hot { set => hot = value; }

            public ClimbWindow(VisualElement parent, Rect r, int t)
            {
                w = r.width; h = r.height;
                light = Color.Lerp(MaskClimbScreen.InksOf(t).Accent, new Color(1, .8f, .5f), .25f);
                pickingMode = PickingMode.Position;
                Ui.Place(this, r.x, r.y);
                Ui.Size(this, w, h);
                style.transformOrigin = new TransformOrigin(Length.Percent(50), Length.Percent(100));
                parent.Add(this);
                generateVisualContent += Draw;
                // The boss stands on the window's lower cut and looks out over its upper one.
                boss = Ui.Image(this, 2, h - 3 - 108, Figure, 108, "ui_town_boss_" + t);
                boss.style.backgroundPositionY = new BackgroundPosition(BackgroundPositionKeyword.Bottom);
                boss.style.transformOrigin = new TransformOrigin(Length.Percent(50), Length.Percent(100));
                caption = Ui.Text(this, Figure + 6, 17, "Climb " + Numerals[t - 1], 12, ClimbSkin.Quiet, true, 0, .5f);
                title = Ui.Text(this, Figure + 6, 36, ShortName(t), 17, ClimbSkin.Words, false, 0, .5f);
                Fonts.Title(title);
                note = Ui.Text(this, Figure + 6, 55, "", 12, ClimbSkin.Quiet, true, 0, .5f);
            }

            public void Set(bool isOpen, bool isPicked, bool won, string words)
            {
                open = isOpen; picked = isPicked;
                note.text = words;
                caption.style.color = picked ? ClimbSkin.Gold : ClimbSkin.Quiet;
                title.style.color = open ? ClimbSkin.Words : new Color(ClimbSkin.Quiet.r, ClimbSkin.Quiet.g, ClimbSkin.Quiet.b, .75f);
                // Once won the depth stands under the words, else they have the room to themselves.
                float down = won ? 0 : 13;
                Ui.Place(caption, Figure + 6, 17 + down, 0, .5f);
                Ui.Place(title, Figure + 6, 36 + down, 0, .5f);
                Ui.Place(note, Figure + 6, 55 + down, 0, .5f);
                drawn = -1;
            }

            public void Step(float dt)
            {
                glow = Mathf.MoveTowards(glow, picked ? 1 : hot && open ? .45f : 0, dt * 6);
                if (Mathf.Abs(glow - drawn) < .004f) return;
                drawn = glow;
                float lit = open ? .56f + .44f * glow : 0;
                boss.style.unityBackgroundImageTintColor = open ? new Color(lit, lit * .985f, lit * .97f) : new Color(.13f, .11f, .18f, 1);
                boss.style.scale = new Scale(Vector3.one * (.93f + .07f * glow));
                MarkDirtyRepaint();
            }

            void Draw(MeshGenerationContext ctx)
            {
                // The light in the box, from behind the figure, and the floor it stands on.
                var c = light;
                c.a = open ? .16f + .40f * glow : .05f;
                ClimbRack.Glow(ctx, new Vector2(Figure * .5f + 3, h * .54f), Figure * .5f, h * .45f, c);
                var shade = new Color(0, 0, 0, .55f);
                ClimbRack.Glow(ctx, new Vector2(Figure * .5f + 5, h - 9), Figure * .42f, 8, shade);
                if (glow <= .01f) return;
                var p = ctx.painter2D;
                p.lineJoin = LineJoin.Round;
                p.strokeColor = new Color(ClimbSkin.Gold.r, ClimbSkin.Gold.g, ClimbSkin.Gold.b, glow);
                p.lineWidth = 1 + glow;
                ClimbRack.Outline(p, new Rect(0, 0, w, h), 5);
                p.Stroke();
            }
        }

        /// <summary>A boss's name without its "The": beside its picture there is no room for it.</summary>
        static string ShortName(int t)
        {
            string name = ClimbStore.BossName(t);
            return name.StartsWith("The ") ? name.Substring(4) : name;
        }

        /// <summary>A key as a window with the gate's light behind it: burning when it is the thing to press, dark when it is not or
        /// cannot be yet.</summary>
        sealed class GateKey : VisualElement
        {
            static readonly Color CutOut = Design.Hex(0x2a1304);
            readonly Label word, note;
            readonly float w, h;
            bool warm, live, down;
            float light, drawn = -1, press;

            /// <summary>The pointer is on it, or on the gate itself.</summary>
            public bool Hot;

            public GateKey(VisualElement parent, Rect r, string name, string text, float size)
            {
                this.name = name;
                w = r.width; h = r.height;
                pickingMode = PickingMode.Position;
                Ui.Place(this, r.x, r.y);
                Ui.Size(this, w, h);
                parent.Add(this);
                generateVisualContent += ctx =>
                {
                    ClimbRack.Lantern(ctx, new Rect(0, 0, w, h), 5, light);
                    if (warm || !live) return;
                    // The quiet one of two: a line round it, brighter under the pointer.
                    var p = ctx.painter2D;
                    p.strokeColor = new Color(1, .90f, .74f, Hot ? .7f : .28f);
                    p.lineWidth = 1.2f;
                    ClimbRack.Outline(p, new Rect(0, 0, w, h), 5);
                    p.Stroke();
                };
                word = Ui.Text(this, w * .5f, h * .5f, text, size, ClimbSkin.Words, false, .5f, .5f);
                Fonts.Title(word);
                note = Ui.Text(this, w * .5f, h * .5f + 21, "", 14, ClimbSkin.Words, true, .5f, .5f);
                RegisterCallback<PointerDownEvent>(_ => down = live);
                RegisterCallback<PointerUpEvent>(_ => down = false);
                RegisterCallback<PointerEnterEvent>(_ => Hot = true);
                RegisterCallback<PointerLeaveEvent>(_ => Hot = down = false);
            }

            /// <summary>`isLive`: it can be pressed. `isWarm`: it is the one to press. `why`: what is missing.</summary>
            public void Set(bool isLive, bool isWarm, string why)
            {
                live = isLive; warm = isWarm;
                bool noted = why.Length > 0 && h > 70;
                word.style.color = live && warm ? CutOut : live ? ClimbSkin.Words : ClimbSkin.Quiet;
                word.style.top = h * .5f - (noted ? 11 : 0);
                note.text = why;
                note.style.display = noted ? DisplayStyle.Flex : DisplayStyle.None;
                drawn = -1;
            }

            public void Step(float dt)
            {
                light = Mathf.MoveTowards(light, !live || !warm ? 0 : Hot ? 1.25f : 1, dt * 4);
                press = Mathf.MoveTowards(press, down ? 1 : 0, dt * 14);
                word.style.scale = new Scale(Vector3.one * (1 - .05f * press));
                float now = light + (Hot ? 10 : 0);
                if (Mathf.Abs(now - drawn) < .004f) return;
                drawn = now;
                MarkDirtyRepaint();
            }
        }
    }
}
