using System.Collections.Generic;
using System.Linq;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// New game in two steps (designer, 2026-10-17): first the character (name; looks come with the creator art),
    /// then the class. Class cards and the chapter picker are from CreateScene.ts.
    /// </summary>
    public class CreateScreen : GameScreen
    {
        static readonly string[] Names =
        {
            "Aldric", "Brynn", "Cassia", "Dorian", "Elowen", "Fenwick", "Gwyn", "Harlan", "Isolde", "Jory", "Kestrel", "Lorne", "Nyx",
            "Orrin", "Perrin", "Quill", "Rowan", "Sable", "Tamsin", "Ulric", "Vesper", "Wren",
        };
        const int MaxName = 14;
        const float CardW = 340, CardH = 400, CardY = 180, FigScale = 0.64f;

        class Card
        {
            public ClassDef Cls;
            public VisualElement Box;
            public SpriteRenderer Fill;
            /// <summary>The card's paper, plain and picked (on a green sheet).</summary>
            public Sprite Plain, Picked;
            public Figure Fig;
            public float X, FigY, Scale = 1;
            public Anim.Handle Tween, Hop;
        }

        readonly List<Card> cards = new List<Card>();
        string selected = "warrior";
        string heroName = "";
        bool starting;
        int chapter = 1;
        /// <summary>1: the character, 2: the class.</summary>
        int step;
        /// <summary>The "Start at" picker is on this class step (cheats only).</summary>
        bool pickerShown;
        NameBox nameInput;
        Transform stepWorld;
        VisualElement stepUi;

        public override void Enter()
        {
            const float w = Design.Width, h = Design.Height;
            // The title's valley at dusk, darker so the parchment cards and the hero stand out.
            var bg = Backdrop.Draw(World, new[] { "bg_title" });
            if (bg != null) Backdrop.Rect(World, w / 2, h / 2, w, h, new Color(0.05f, 0.03f, 0.02f, 0.5f), -31000);
            else Backdrop.Rect(World, w / 2, h / 2, w, h, Design.Hex(0x1e1610), -32001);
            Fx.Embers(World);
            // Clicking anywhere else stops typing, so number keys pick classes again.
            Root.RegisterCallback<PointerDownEvent>(e =>
            {
                if (nameInput != null && e.target != nameInput) nameInput.Unfocus();
            }, TrickleDown.TrickleDown);
            ShowStep(1);
        }

        void ShowStep(int which)
        {
            if (nameInput != null) heroName = nameInput.Value;
            stepUi?.RemoveFromHierarchy();
            if (stepWorld != null) Object.Destroy(stepWorld.gameObject);
            FreeTries();
            cards.Clear();
            nameInput = null;
            pickerShown = false;
            step = which;
            stepWorld = new GameObject("step " + which).transform;
            stepWorld.SetParent(World, false);
            stepUi = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Place(stepUi, 0, 0);
            Ui.Size(stepUi, Design.Width, Design.Height);
            Root.Add(stepUi);
            Steps();
            if (which == 1) BuildCharacterStep();
            else BuildClassStep();
            stepUi.style.opacity = 0;
            Anim.Float(0, 1, 0.2f, a => stepUi.style.opacity = a, Ease.Linear);
        }

        /// <summary>Lettering over the scene: cream Alegreya with an ink outline, like a map's.</summary>
        static readonly Color Lettering = Design.Hex(0xf6e7c1), LetteringDim = Design.Hex(0xb3a283);

        Label Heading(string text, float y)
        {
            var l = Ui.Text(stepUi, Design.Width / 2, y, text, 46, Lettering, false, 0.5f, 0.5f, stroke: true);
            Fonts.Title(l);
            l.style.unityTextOutlineColor = Felt.Ink;
            return l;
        }

        /// <summary>"1 Hero · 2 Class" under the title, the current step brighter.</summary>
        void Steps()
        {
            string Part(int n, string label) => Ui.Colored($"{n}  {label}", n == step ? Lettering : LetteringDim);
            var l = Ui.Text(stepUi, Design.Width / 2, 98, Part(1, "Hero") + Ui.Colored("     ·     ", LetteringDim) + Part(2, "Class"), 19, bold: true,
                ax: 0.5f, ay: 0.5f, stroke: true);
            l.style.unityTextOutlineColor = Felt.Ink;
        }

        // --- Step 1: the character ---

        void BuildCharacterStep()
        {
            const float w = Design.Width;
            Heading("Create Your Hero", 50);

            // The hero on a small lit stage, without a weapon: the class gives that.
            const float heroX = 420, feetY = 610;
            Props.Glow(stepWorld, heroX, feetY - 170, Design.Hex(0xffd9a0, 0.1f), 16, 18, -900);
            var floor = Shapes.Create(stepWorld, heroX, feetY, -800, "stage");
            floor.Ellipse(new Color(0, 0, 0, 0.3f), 0, 6, 300, 54);
            floor.Ellipse(Design.Hex(0x2a1d14, 0.75f), 0, 0, 280, 44);
            var look = Db.Data.Classes[0].Look;
            var hero = Figure.Create(stepWorld, heroX, feetY, look, 1);
            hero.SetScale(1.55f);
            // A slow breath so the preview isn't a still.
            Anim.Float(1, 1.02f, 1.1f, b =>
            {
                if (hero != null) hero.transform.localScale = new Vector3(1.55f, 1.55f * b, 1);
            }, Ease.SineInOut, repeat: -1, yoyo: true);

            // Right side: the name.
            const float panelX = 700, panelW = 480;
            var panel = Ui.Panel(stepUi, panelX, 220, panelW, 220, 0.9f, false);
            var label = Ui.Text(panel, 40, 30, "Name", 26, Palette.TextGold);
            Fonts.Title(label);
            nameInput = new NameBox(panel, 40, 76, 270, 50, "Hero", MaxName) { Value = heroName };
            new UiButton(panel, 40 + 270 + 75, 101, "Random", () =>
            {
                nameInput.Value = Names[Random.Range(0, Names.Length)];
                Sfx.Menu("open");
            }, 120, 50, 18);
            Ui.Text(panel, 40, 150, "Type a name. Your class comes next: it decides your weapon, skills and starting gear.",
                17, Palette.TextDim, wrap: panelW - 80);

            new UiButton(stepUi, 80, 40, "Back", () => GameRoot.I.Go(new TitleScreen()), 120, 44, 18);
            new UiButton(stepUi, w / 2 + 300, 668, "Next: Class", () => ShowStep(2), 280, 60, 24);
            nameInput.Focus();
        }

        // --- Step 2: the class ---

        void BuildClassStep()
        {
            const float w = Design.Width;
            var title = string.IsNullOrWhiteSpace(heroName) ? "Choose Your Class" : $"Choose {heroName.Trim()}'s Class";
            Heading(title, 50);
            var classes = Db.Data.Classes;
            for (int i = 0; i < classes.Count; i++) BuildCard(classes[i], w / 2 + (i - 1) * (CardW + 30), i);
            Select(selected, false);

            var begin = new UiButton(stepUi, w / 2, 668, "Begin Adventure", Begin, 300, 60, 24);
            if (Cheats.Unlocked) ShowChapterPicker();
            ClassStepKeys(begin, new UiButton(stepUi, 80, 40, "Back", () => ShowStep(1), 120, 44, 18));
        }

        /// <summary>
        /// The class page's keys, as every window's: Begin Adventure on E / Space / Enter, Back on Esc, drawn on them. The
        /// name page keeps Enter alone and no tag: E and Space are letters of the name being typed.
        /// </summary>
        public static void ClassStepKeys(UiButton begin, UiButton back)
        {
            UiKeys.Confirm(begin);
            UiKeys.Cancel(back);
        }

        void BuildCard(ClassDef cls, float x, int index)
        {
            var card = new Card { Cls = cls, X = x };
            var cy = CardY + CardH / 2;
            // A paper card in the world, so the hero (a world figure) stands on it; picked, laid on a green sheet.
            card.Plain = Felt.PatchSprite(CardW, CardH, 61 + index, Felt.Patch.Tag());
            card.Picked = Felt.PatchSprite(CardW, CardH, 61 + index, Felt.Patch.Menu());
            var go = new GameObject("card " + cls.Id);
            go.transform.SetParent(stepWorld, false);
            card.Fill = go.AddComponent<SpriteRenderer>();
            card.Fill.sprite = card.Plain;
            card.Fill.sortingOrder = -1000;
            go.transform.position = Design.World(x, cy, 4);
            card.FigY = CardY + 195;
            card.Fig = CardFigure(stepWorld, cls, x, card.FigY, FigScale);

            // The frame, texts and click area are UI over the world-drawn fill and hero.
            var box = new VisualElement { pickingMode = PickingMode.Position };
            Ui.Place(box, x - CardW / 2, CardY);
            Ui.Size(box, CardW, CardH);
            box.AddToClassList(FeltPass.Class);
            box.style.transformOrigin = new TransformOrigin(Length.Percent(50), Length.Percent(50));
            box.RegisterCallback<PointerUpEvent>(_ => Select(cls.Id));
            stepUi.Add(box);
            card.Box = box;
            const float mid = CardW / 2, top = CardH / 2;
            // Top to bottom, nothing touching: the hero (feet at 195), name, one line, three numbers, the three books.
            Fonts.Title(Ui.Text(box, mid, top + 20, cls.Name, 32, Palette.TextGold, false, 0.5f, 0.5f));
            Ui.Text(box, mid, top + 50, cls.Tagline, 16, Palette.Text, ax: 0.5f, ay: 0.5f, align: TextAnchor.MiddleCenter);
            SheetNumbers(box, cls, top + 80);
            StartBooks(box, cls, top + 98);
            // Its number key on a sewing button, like the battle buttons.
            Felt.SewnButton(box, -8, -10, $"{index + 1}", fontSize: 16);
            cards.Add(card);
        }

        /// <summary>A new hero whose fights are block fights starts with a health potion in place of the mana potion (Items.ManaSwap).</summary>
        public static void SwapStartMana(Player p)
        {
            foreach (var e in p.Data.Inventory.ToList())
            {
                var id = Items.ManaSwap(e.ItemId, out var gold);
                if (id == e.ItemId) continue;
                p.Data.Inventory.Remove(e);
                if (id != null) p.AddItem(id, e.Qty);
                else p.Data.Gold += gold * e.Qty;
            }
        }

        /// <summary>
        /// The class's level 1 numbers as his sheet shows them (2026-12-13: no STR, DEX, INT or END on screen): Health,
        /// Power and Crit in one row at `y`, read from a fresh hero of the class (Defense is 0 for all three at the start).
        /// </summary>
        static void SheetNumbers(VisualElement box, ClassDef cls, float y)
        {
            var p = Player.CreateNew("", cls.Id);
            var rows = new (string name, string value)[]
            {
                ("Health", PanelKit.Num(p.MaxHp)), ("Power", PanelKit.Num(p.Power)), ("Crit", $"{PanelKit.Fixed1(p.CritChance * 100)}%"),
            };
            var dim = "#" + ColorUtility.ToHtmlStringRGB(Palette.TextDim);
            for (int i = 0; i < rows.Length; i++)
                Ui.Text(box, CardW * (i + 1) / 4f, y, $"<color={dim}>{rows[i].name}</color> {rows[i].value}", 15, Palette.Text, true, 0.5f, 0.5f);
        }

        /// <summary>The class's three starting books (its block fight's start kinds): covers with their names, from `y`.</summary>
        static void StartBooks(VisualElement box, ClassDef cls, float y)
        {
            if (Db.Data.Blocks?.Classes == null || !Db.Data.Blocks.Classes.TryGetValue(cls.Id, out var shelf) || shelf.Start == null) return;
            var books = shelf.Start.Kinds.Select(id => BlockBooks.Find(cls.Id, id)).Where(b => b != null).ToList();
            const float h = 42, colW = 100;
            var left = CardW / 2 - colW * books.Count / 2;
            for (int i = 0; i < books.Count; i++)
            {
                var cx = left + colW * (i + 0.5f);
                BookCovers.Cover(box, cx - h * BookCovers.Aspect / 2, y, h, books[i]);
                Ui.Text(box, cx, y + h + 14, books[i].Name, 14, Palette.TextMagic, true, 0.5f, 0.5f);
            }
        }

        /// <summary>
        /// A class card's hero, feet at (x, y), at `scale`: today's drawn hero holding the class's weapon in its ready
        /// stance (StanceTry 0).
        /// </summary>
        public static Figure CardFigure(Transform parent, ClassDef cls, float x, float y, float scale)
        {
            if (StanceTry > 0)
            {
                var doll = TryFigure(parent, cls, x, y, scale);
                if (doll != null) return doll;
            }
            var weapon = Db.Item(cls.Weapon);
            var fig = Figure.Create(parent, x, y, cls.Look, 1, weapon);
            fig.SetScale(scale);
            if (weapon != null && Db.WeaponKind(weapon) is "staff" or "wand") HeldInFront(fig);
            return fig;
        }

        /// <summary>
        /// The class page's stance tries (job 7 of the 2026-12-07 playtest plan; tries only, waiting for his look): 0 today's
        /// drawn hero; 1 try A, 2 try B: the paper hero standing in a stance of its own per class; 3 the control; 4
        /// (StanceMatch) the paper hero in the shirt, standing like the drawn one. Read only by the class
        /// page; the fights, rooms and menus never read it.
        /// </summary>
        public static int StanceTry = 0;

        /// <summary>The tries' control: StanceTry at this shows the paper hero in idle's first frame (no stance), to judge
        /// a stance apart from the paper look.</summary>
        public const int StanceControl = 3;

        /// <summary>
        /// StanceTry at this: the paper hero made to look like the drawn one (his yes, 2026-12-08 evening): each class in
        /// the cream shirt (MatchShirt's kit f, whatever a new hero of the class starts with) and standing in the class's
        /// third stance, matched to its drawn figure. Off like the others until he decides.
        /// </summary>
        public const int StanceMatch = 4;

        /// <summary>The body armor the matched figures wear: Traveler's Garb, kit f (the cream linen shirt).</summary>
        public const string MatchShirt = "travel_garb";

        /// <summary>The stance (and held try) a switch value picks from a class's list: try A, try B, the matched one;
        /// -1 for the control and today.</summary>
        public static int StanceIndex(int stanceTry) => stanceTry == StanceMatch ? 2 : stanceTry is 1 or 2 ? stanceTry - 1 : -1;

        /// <summary>For the tries' pictures only: the weapon the tries hold instead of the class's (null: the class's).</summary>
        public static string TryWeapon;

        static readonly List<DollPaint> tryPaints = new List<DollPaint>();

        /// <summary>Frees what the tries made for the class page (nothing while StanceTry is 0).</summary>
        public static void FreeTries()
        {
            foreach (var p in tryPaints) p.Dispose();
            tryPaints.Clear();
        }

        public override void Exit() => FreeTries();

        /// <summary>
        /// The paper hero for a card while StanceTry is on: dressed as a new hero of the class starts, standing in the
        /// class's try (src/data/doll.ts `stances`) drawn once into its own picture (one picture, so a faded card fades it
        /// evenly). Null if the paper hero can't be drawn (then today's figure).
        /// </summary>
        static Figure TryFigure(Transform parent, ClassDef cls, float x, float y, float scale)
        {
            var rig = DollHero.Rig(out var why);
            if (rig == null) { Debug.Log("drakepg stance try: " + why); return null; }
            var doll = Db.Data.Doll;
            DollStance stance = null;
            var index = StanceIndex(StanceTry);
            if (StanceTry != StanceControl && (index < 0 || doll.Stances == null || !doll.Stances.TryGetValue(cls.Id, out var list)
                || list.Count <= index || (stance = list[index]) == null)) return null;
            var player = TryPlayer(cls);
            DollPaint paint;
            try { paint = new DollPaint(rig, DollHero.Look, DollHero.Kit, TryPad); }
            catch (System.Exception e) { Debug.Log("drakepg stance try: " + e.Message); return null; }
            tryPaints.Add(paint);
            var dress = new DollDress(rig, doll, paint, DollHero.Look, DollHero.Kit);
            dress.Dress(player);
            var pose = new DollPose(rig);
            var idle = rig.Move("idle");
            if (stance == null) pose.Solve(idle, 0, null, 0, 0, 0);
            else
            {
                var weapon = dress.Weapon;
                var held = weapon != null ? DollGear.HeldOf(weapon, doll) : null;
                var grip = held?.Tries != null && held.Tries.Count > index ? held.Tries[index] : stance.Grip ?? 0;
                pose.Stance(idle, (float)(stance.Stride ?? 1), stance.Dirs, (float)grip);
                // the rogue's second dagger: the same weapon square across the far fist
                var art = weapon?.Art != null && Art.Has(weapon.Art) ? Art.Get(weapon.Art) : null;
                var far = rig.IndexOf("hand_far");
                if (stance.OffGrip is double off && art != null && far >= 0)
                {
                    var (size, pin, _) = DollGear.Hold(rig, doll, weapon, art.textureRect.size, DollGear.HeroTexels(rig, player.Look));
                    var t = art.texture;
                    var px = art.textureRect;
                    // the near fist's grip spot mirrored across the far fist's drawing (the far fist is its mirror)
                    var gripAt = new Vector2(rig.Size[far].x - rig.At[rig.Weapon].x, rig.At[rig.Weapon].y);
                    paint.HoldOff(t, new Rect(px.x / t.width, px.y / t.height, px.width / t.width, px.height / t.height), size, pin, gripAt,
                        pose.Dir(far) + 90 + (float)off);
                }
            }
            paint.Draw(pose);
            var fig = Figure.CreateDoll(parent, x, y, cls.Look, paint.Sprite);
            fig.SetScale(scale);
            return fig;
        }

        /// <summary>
        /// The hero a try dresses: a new hero of the class (TryWeapon in his hand when set); at StanceMatch in the shirt
        /// (MatchShirt) and nothing else on the body slots.
        /// </summary>
        public static Player TryPlayer(ClassDef cls)
        {
            var player = Player.CreateNew("Try", cls.Id);
            void Put(string id)
            {
                var g = player.MakeGear(id);
                player.Data.Gear.Add(g);
                player.Equip(g.Uid);
            }
            if (TryWeapon != null) Put(TryWeapon);
            if (StanceTry == StanceMatch)
            {
                foreach (var slot in DollGear.ArmorSlots) player.Data.Equipment[slot] = null;
                Put(MatchShirt);
            }
            return player;
        }

        /// <summary>Room round the tries' picture for weapons held high or far out (texels: left, right, below, above).</summary>
        static readonly Vector4 TryPad = new Vector4(500, 500, 0, 500);

        /// <summary>
        /// A staff is held across the body in the near hand: its whole picture drawn over the body (Figure draws a weapon
        /// behind it, leaning away), still under the grip copy and the fist (orders 15 and 20). Playtest step 7: the
        /// mage's staff showed behind his chest.
        /// </summary>
        static void HeldInFront(Figure fig)
        {
            foreach (var pivot in fig.Weapons)
                foreach (var r in pivot.GetComponentsInChildren<SpriteRenderer>(true))
                    if (r.sortingOrder == StaffBehind) r.sortingOrder = StaffInFront;
        }

        /// <summary>Figure's order for a weapon behind the body (5; the body is 10), and the staff's here.</summary>
        const int StaffBehind = 5, StaffInFront = 12;

        void StepClass(int dir)
        {
            var classes = Db.Data.Classes;
            var i = classes.FindIndex(c => c.Id == selected);
            Select(classes[(i + dir + classes.Count) % classes.Count].Id);
        }

        void Select(string id, bool feedback = true)
        {
            selected = id;
            foreach (var card in cards)
            {
                var on = card.Cls.Id == id;
                card.Tween?.Stop();
                card.Fill.sprite = on ? card.Picked : card.Plain;
                var from = card.Scale;
                var to = on ? 1.04f : 0.96f;
                var alphaTo = on ? 1f : 0.88f;
                var alphaFrom = card.Box.resolvedStyle.opacity;
                var c = card;
                card.Tween = Anim.Float(0, 1, 0.18f, t =>
                {
                    if (c.Fig == null) return;
                    c.Scale = Mathf.LerpUnclamped(from, to, t);
                    var a = Mathf.Lerp(alphaFrom, alphaTo, Mathf.Clamp01(t));
                    c.Box.style.scale = new Scale(Vector3.one * c.Scale);
                    c.Box.style.opacity = a;
                    c.Fill.transform.localScale = new Vector3(c.Scale, c.Scale, 1);
                    c.Fill.color = new Color(1, 1, 1, a);
                    c.Fig.SetScale(FigScale * c.Scale);
                    // The hero stays solid on a card that is not picked (the card itself dims): faded part by part, the
                    // weapon showed through the hand and the grip's fist copy as a darker disc (his note, 2026-12-07).
                    PlaceFigure(c, 0);
                }, Ease.BackOut);
                if (on && feedback)
                {
                    card.Hop?.Stop();
                    card.Hop = Anim.Float(0, -16, 0.14f, v => { if (c.Fig != null) PlaceFigure(c, v); }, Ease.QuadOut, yoyo: true, repeat: 1);
                    Fx.Burst(stepWorld, card.X, CardY + 120, "fx_star", 10, 60, 200, 0.8f, 0.5f, Design.Hex(0xffe066), true);
                }
            }
            if (feedback) Sfx.Menu("open");
        }

        /// <summary>The hero sits in the card, scaled with it around the card's center, hopping by `hop`.</summary>
        void PlaceFigure(Card c, float hop)
        {
            var cy = CardY + CardH / 2;
            c.Fig.SetFeet(c.X, cy + (c.FigY - cy) * c.Scale + hop);
        }

        /// <summary>The picker in the class step's bottom left, once (cheats only: backtick or the cheat menu turns it on).</summary>
        void ShowChapterPicker()
        {
            if (pickerShown || step != 2) return;
            pickerShown = true;
            BuildChapterPicker(40, 668);
        }

        /// <summary>"Start at: Ch 1 / Ch 2 / Ch 3": skip ahead to test a later chapter with a fitting level and gear.</summary>
        void BuildChapterPicker(float x, float y)
        {
            Ui.Text(stepUi, x, y, "Start at", 19, LetteringDim, true, 0, 0.5f, stroke: true).style.unityTextOutlineColor = Felt.Ink;
            var starts = Db.Data.ChapterStarts;
            var buttons = new List<UiButton>();
            void Paint()
            {
                for (int i = 0; i < buttons.Count; i++) buttons[i].SetColor(starts[i].Chapter == chapter ? Design.Hex(0x6b5320) : Palette.Button);
            }
            for (int i = 0; i < starts.Count; i++)
            {
                var s = starts[i];
                buttons.Add(new UiButton(stepUi, x + 130 + i * 92, y, $"Ch {s.Chapter}", () =>
                {
                    chapter = s.Chapter;
                    Paint();
                }, 84, 44, 18));
            }
            Paint();
        }

        public override void Tick(float dt)
        {
            nameInput?.Tick(dt);
            if (!InputEnabled || UiModal.OpenCount > 0) return;
            // Backtick (the room's cheat menu key) turns cheats on for the session; the class step then shows "Start at".
            if (Keys.Pressed(Key.Backquote))
            {
                Cheats.Unlocked = true;
                ShowChapterPicker();
            }
            if (step == 1)
            {
                if (Keys.Pressed(Key.Enter) || Keys.Pressed(Key.NumpadEnter)) ShowStep(2);
                return;
            }
            if (UiKeys.Handle()) return;
            if (Keys.Pressed(Key.Digit1)) Select("warrior");
            if (Keys.Pressed(Key.Digit2)) Select("mage");
            if (Keys.Pressed(Key.Digit3)) Select("rogue");
            if (Keys.Pressed(Key.LeftArrow)) StepClass(-1);
            if (Keys.Pressed(Key.RightArrow)) StepClass(1);
            if (Keys.Pressed(Key.Escape)) ShowStep(1);
            else if (Keys.Pressed(Key.Enter) || Keys.Pressed(Key.NumpadEnter)) Begin();
        }

        void Begin()
        {
            if (starting) return;
            starting = true;
            var name = (heroName ?? "").Trim();
            if (name.Length == 0) name = "Hero";
            if (name.Length > MaxName) name = name.Substring(0, MaxName);
            Saves.Clear();
            var player = Player.CreateNew(name, selected);
            if (BlockMode.Fights) SwapStartMana(player);
            // Without cheats there is no picker: chapter 1, the prologue road.
            var chapter = Cheats.StartChapter(this.chapter);
            var start = Db.Data.ChapterStarts.Find(s => s.Chapter == chapter);
            if (start != null && start.Chapter > 1) DevTools.ApplyChapterStart(player, start);
            // A chapter start already knows its skills; a new hero's first skill is tagged NEW.
            Features.MarkSkillsSeen(player, start == null || start.Chapter == 1);
            // Chapter 1 begins on the prologue road; later chapter starts are already in town.
            var at = (chapter == 1 ? Db.Data.Start : Db.Data.TownStart).Clone();
            player.Data.Location = at.Clone();
            Session.Start(player, true);
            Saves.Save(player);
            Sfx.Play("quest");
            GameRoot.I.Go(new RoomScreen(RoomArrival.Spawn(at.RoomId, (float)at.X, (float)at.Y, chapter == 1)), 0.4f);
        }
    }
}
