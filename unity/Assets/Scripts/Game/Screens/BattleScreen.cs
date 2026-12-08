using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using Random = UnityEngine.Random;

namespace Drakepg
{
    /// <summary>
    /// A turn-based fight (BattleScene.ts). The rules (Rules.Battle) resolve a whole turn at once; this screen plays
    /// its events back one by one: lunges, projectiles, numbers, statuses, the log.
    /// </summary>
    public class BattleScreen : GameScreen
    {
        const float GroundY = 500;
        /// <summary>The stage at its normal size: where the fighters stand, and how high above the feet hits land.</summary>
        const float PlayerHome = 330, EnemyHome = 950, ChestHome = 120;
        /// <summary>
        /// This fight's stage (Stage): where the fighters stand and where hits land. A monster too tall for the room
        /// under its sheet pulls the camera back: everything shrinks toward the middle of the ground line.
        /// </summary>
        static float PlayerX = PlayerHome, EnemyX = EnemyHome, Chest = ChestHome, StageScale = 1;
        /// <summary>The smallest the stage gets (the biggest bosses).</summary>
        const float MinStage = 0.66f;
        const int LogLines = 4;
        /// <summary>Painted backgrounds keep their ground low, mostly under the bottom panel: lift them so the fighters stand on it.</summary>
        const float BgRaise = 90;
        /// <summary>Skills shown per page of the Skills menu (the other slots are More / Back).</summary>
        const int SkillsPerPage = 4;
        const long GuardColor = 0x8ec5ff;
        /// <summary>Claw rakes and lunge trails of monster attacks without an element.</summary>
        const long MonsterHitColor = 0xff6b5a;
        const long EliteGlow = 0xffc23d, LuckyGlow = 0x7dffb0;
        /// <summary>How far off screen the HUD pieces start and leave to (the side sheets sideways, the runner down).</summary>
        static readonly Vector2 HudOff = new Vector2(470, 200);
        static readonly Color LuckyText = Design.Css("#8dffbe");
        static readonly Color ToughText = Design.Css("#ff9a4d");
        static readonly Color SetText = Design.Css("#7fe0c0");
        static readonly Color MpPaper = Design.Hex(0x3f6fb0), HeartInk = Design.Hex(0x3a0f08), DropInk = Design.Hex(0x0f1f3a);

        static readonly Dictionary<string, string> EffectLabels = new Dictionary<string, string>
        {
            ["weak"] = "Weak!", ["resisted"] = "Resisted", ["immune"] = "Immune", ["absorb"] = "Absorbs!",
        };
        static readonly Dictionary<string, string> EffectTags = new Dictionary<string, string>
        {
            ["weak"] = "WEAK!", ["resisted"] = "Resisted", ["immune"] = "Immune", ["absorb"] = "Absorbed",
        };
        static Color EffectColor(string effect) => effect == "weak" ? Palette.TextGood : Palette.TextBad;
        /// <summary>Where each hit's number pops in a combo, so quick hits don't cover each other.</summary>
        static readonly int[][] ComboSpots = { new[] { 0, 0 }, new[] { 70, -30 }, new[] { -70, -12 }, new[] { 36, -58 }, new[] { -36, -44 } };

        /// <summary>How a hit is animated.</summary>
        class Style
        {
            /// <summary>slash, heavy, bolt, proc, enemy-melee or enemy-spit.</summary>
            public string Kind;
            public long[] Colors;
            public string Element;
            public bool Big;
            /// <summary>A top skill (SkillDef.Epic): the hero takes drawn key poses for it.</summary>
            public bool Epic;
            /// <summary>The hero's weapon kind (sword, axe, hammer, dagger, staff, wand): how the blow is swung.</summary>
            public string Weapon;
        }

        /// <summary>Where a hit sits in a multi-hit move: lunge in on the first, stay in reach, go home after the last.</summary>
        struct Chain
        {
            public bool First, Last;
            /// <summary>The blow that ends the fight (slow motion, the camera closes in, a gush).</summary>
            public bool Finisher;
            /// <summary>A finisher with the full show (the scene darkens, slow motion, the camera closes in): a boss going
            /// down, or the hero. Trash dies with one long freeze, so farming stays quick.</summary>
            public bool Grand;
            public static readonly Chain Single = new Chain { First = true, Last = true };
        }

        class MenuButton
        {
            public string Label, Sub, Hover;
            public bool Enabled = true;
            public Action Run;
            /// <summary>Skills and items: a color of their own (the paper's tint) so they read apart at a glance.</summary>
            public Color? Accent;
            /// <summary>An ink icon (Resources/UiIcons), or an item's own art.</summary>
            public string Icon, ArtIcon;
            /// <summary>The red button (Attack).</summary>
            public bool Main;
            /// <summary>Damage skills: the expected damage, marked on the monster's HP bar while hovered.</summary>
            public double? Mark;
            /// <summary>A new skill worth pressing right now (Books.GlowsNow), or the Skills button holding one: a gold rim pulses round it.</summary>
            public bool Glow;
        }

        /// <summary>A fighter on screen: position, tilt and squash applied to its figure every frame.</summary>
        class Fighter
        {
            public Figure Fig;
            public float X, Y = GroundY, Angle, Sx = 1, Sy = 1, Breath = 1, Base = 1;
            public int Facing = 1;
            public readonly List<Anim.Handle> Tweens = new List<Anim.Handle>();
            public float[] WeaponAngles = new float[0];
            /// <summary>
            /// Degrees the weapons are turned from their rest angles (+ = cocked back, - = swung forward). Unwrapped, so a
            /// chop from far back to far forward goes the long way round, and a staff can twirl.
            /// </summary>
            public float WeaponTurn;

            public void ApplyWeapons()
            {
                if (Fig == null) return;
                for (int i = 0; i < Fig.Weapons.Count && i < WeaponAngles.Length; i++)
                    if (Fig.Weapons[i] != null)
                        Fig.Weapons[i].localRotation = Quaternion.Euler(0, 0, WeaponAngles[i] + WeaponTurn);
            }
            public readonly List<Anim.Handle> WeaponTweens = new List<Anim.Handle>();

            public void Apply()
            {
                if (Fig == null) return;
                Fig.transform.position = Design.World(X, Y);
                Fig.transform.localRotation = Quaternion.Euler(0, 0, -Angle);
                Fig.transform.localScale = new Vector3(Base * Sx * Facing, Base * Sy * Breath, 1);
                Fig.Order = Design.Depth(GroundY);
            }

            public Anim.Handle Track(Anim.Handle h)
            {
                Tweens.RemoveAll(t => t.IsDone);
                Tweens.Add(h);
                return h;
            }

            /// <summary>Bend the picture: lean (degrees, + = toward the foe) and crouch (0-1); `hold` > 0 springs back after it.</summary>
            public void Pose(float lean, float crouch, float hold = -1) => Fig?.Bend?.Pose(lean, crouch, hold);

            /// <summary>Swap the picture to a drawn key pose (null: standing); the weapons rest in the pose's hands. False if unchanged.</summary>
            public bool SetPose(string name)
            {
                if (Fig == null || !Fig.SetPose(name)) return false;
                foreach (var t in WeaponTweens) t.Stop();
                WeaponTweens.Clear();
                ReadWeapons();
                return true;
            }

            /// <summary>Shake with strain (degrees; 0 stops).</summary>
            public void Strain(float degrees)
            {
                if (Fig != null && Fig.Bend != null) Fig.Bend.Tremble = degrees;
            }

            public void Kill()
            {
                foreach (var t in Tweens) t.Stop();
                Tweens.Clear();
            }

            public void ReadWeapons()
            {
                WeaponAngles = Fig.Weapons.Select(w => w.localEulerAngles.z).ToArray();
                WeaponTurn = 0;
            }

            Anim.Handle shaping;

            /// <summary>The paper hero: stiff paper pieces, so no squash, stretch or breathing (its moves do the work).</summary>
            public bool Stiff => Fig != null && Fig.IsDoll;

            /// <summary>Ease the body's squash/stretch to (sx, sy) and hold it (feet stay planted: the pivot is at the feet).</summary>
            public void Shape(float sx, float sy, float seconds, Ease ease = Ease.QuadOut)
            {
                if (Stiff) return;
                shaping?.Stop();
                float fromX = Sx, fromY = Sy;
                shaping = Track(Anim.Float(0, 1, seconds, t =>
                {
                    Sx = Mathf.LerpUnclamped(fromX, sx, t);
                    Sy = Mathf.LerpUnclamped(fromY, sy, t);
                }, ease));
            }

            /// <summary>Snap to (sx, sy), then spring back to normal: landings, impacts, getting hit.</summary>
            public void Squash(float sx, float sy, float seconds = 0.22f)
            {
                if (Stiff) return;
                shaping?.Stop();
                Sx = sx;
                Sy = sy;
                Shape(1, 1, seconds, Ease.BackOut);
            }
        }

        readonly BattleSetup back;
        Battle battle;
        ZoneDef zone;
        /// <summary>The room fought in (null on Spire floors), and its paper parts when it is built from them.</summary>
        RoomDef room;
        RoomLayers layers;
        MonsterDef monster;
        Fighter hero, foe;
        FeltBar playerHp, playerMp, enemyHp;
        /// <summary>The HUD in three pieces that slide on and off together: the hero's patch, the enemy's sheet, the bottom runner.</summary>
        VisualElement heroHud, enemyHud, bottomHud;
        /// <summary>The log on the scroll: the last lines, newest darkest (or a hover note in their place).</summary>
        VisualElement logBox;
        readonly List<string> log = new List<string>();
        VisualElement menu;
        List<MenuButton> menuButtons = new List<MenuButton>();
        /// <summary>The list on the buttons now ("main", "skills", "items"; null while a turn plays): Esc in a list goes back.</summary>
        string menuShown;
        /// <summary>The holder of the button just used (it punches out while the others drop away).</summary>
        VisualElement pressedHolder;
        /// <summary>Status chips already on screen (side -> ids), so only new ones pop in.</summary>
        readonly Dictionary<string, HashSet<string>> chipsShown = new Dictionary<string, HashSet<string>>
        {
            ["player"] = new HashSet<string>(), ["enemy"] = new HashSet<string>(),
        };
        int skillPage;
        bool busy;
        bool twinFlip;
        /// <summary>Red glow while the enemy winds up a telegraphed attack.</summary>
        SpriteRenderer chargeAura;
        /// <summary>Blue bubble while the player defends.</summary>
        Shapes shield;
        VisualElement playerStatusRow, enemyStatusRow;
        Label shellLine, escapeLine;
        VisualElement affinityRow, weaponTag;
        float affinityY;
        /// <summary>The monster's next move on a parchment tag above it (hidden while a turn plays).</summary>
        VisualElement intentTag, intentMarker;
        Label intentText;
        float intentW, intentTop, intentRight;
        /// <summary>The tag hangs beside the monster's head (no room above it under the sheet).</summary>
        bool intentBeside;
        bool shellRegrew;
        /// <summary>Red power rising around a monster winding up a big attack.</summary>
        Fx.Flow chargeFlow;
        /// <summary>A dark veil over the backdrop for big moments (Dim).</summary>
        SpriteRenderer dim;
        Anim.Handle dimTween;
        /// <summary>This turn's killing blows (the last hit before each "defeated").</summary>
        readonly HashSet<BattleEvent> finishers = new HashSet<BattleEvent>();
        /// <summary>This turn's skills that already floated "COMBO!": it shows once per use, on the first hit that fed on the status.</summary>
        readonly HashSet<string> comboTagged = new HashSet<string>();
        Anim.Handle recoil;
        int comboHits;
        float enemyTextShift;
        /// <summary>The highest y a hit number's text may start at on each side: under the sheet and its status chips.</summary>
        float heroTextCeiling = float.NegativeInfinity, enemyTextCeiling = float.NegativeInfinity;
        /// <summary>Statuses as shown so far during playback (status id -> turns). The battle itself is already a turn ahead.</summary>
        readonly Dictionary<string, List<KeyValuePair<string, int>>> shown = new Dictionary<string, List<KeyValuePair<string, int>>>
        {
            ["player"] = new List<KeyValuePair<string, int>>(), ["enemy"] = new List<KeyValuePair<string, int>>(),
        };

        static IRng Rng => Dice.Rng;
        Look PlayerLook => battle.Player.Look;
        /// <summary>What spills from the monster (null: red blood).</summary>
        Blood MonsterBlood => monster.Look.Blood;
        /// <summary>The monster as paper (`Paper.On`, on unless switched off in the cheat menu), else null.</summary>
        Paper paper;
        /// <summary>Statuses shown on the fighters' bodies while they last (Fx/FxStatusLooks.cs), kept in step with the chips.</summary>
        Fx.StatusLooks statusLooks;
        /// <summary>Sorting order of things lying on the ground (splats, pools): under the fighters.</summary>
        static int GroundOrder => Design.Depth(GroundY) - 60;

        /// <summary>
        /// The paper hero (the "Paper hero" option, the moves baked: DollHero.For), else null: today's hero. It plays its
        /// moves on the beats the blows below give it (melee and pierce blows the attack, magic the cast: StyleOf picks
        /// slash or bolt by damage type); its figure shows the picture it draws, in the hero's gear.
        /// </summary>
        DollHero heroDoll;
        bool heroDollTried;

        /// <summary>The paper hero, if this fighter is the hero and fights as it.</summary>
        DollHero Doll(Fighter f) => f != null && f == hero ? heroDoll : null;

        /// <summary>The hero's figure: the paper hero's picture when it fights as one, else today's hero with the weapon.</summary>
        Figure HeroFigure(float x, ItemDef weapon, string sigil)
        {
            if (!heroDollTried)
            {
                heroDollTried = true;
                if (DollHero.For(Session.Player))
                {
                    var holder = new GameObject("paper hero");
                    holder.transform.SetParent(World, false);
                    heroDoll = DollHero.Make(holder.transform);
                    // dressed here, as each figure is made: a weapon swap shows when the spin rebuilds the figure
                    if (heroDoll != null) heroDoll.FollowGear = false;
                }
            }
            heroDoll?.Refresh();
            return heroDoll != null ? Figure.CreateDoll(World, x, GroundY, PlayerLook, heroDoll.Sprite)
                : Figure.Create(World, x, GroundY, PlayerLook, 1, weapon, sigil);
        }

        public BattleScreen(BattleSetup setup) => back = setup;

        public override void Enter()
        {
            zone = Db.Zone(back.ZoneId);
            var baseDef = back.TowerFloor > 0 ? Tower.FloorMonster(back.TowerFloor)
                : back.Mimic ? Monsters.MakeMimic(zone, Rng) : Monsters.IsLucky(back.MonsterId) ? Monsters.MakeImpling(zone) : Db.Monster(back.MonsterId);
            monster = back.TowerFloor > 0 ? baseDef : back.Elite != null ? Monsters.MakeElite(baseDef, back.Elite) : back.Heroic ? Monsters.MakeHeroic(baseDef) : baseDef;
            battle = new Battle(Session.Player, monster, Rng) { ZoneId = back.TowerFloor > 0 ? null : back.ZoneId };
            if (back.TowerFloor > 0) { }
            else if (monster.IsHeroic) battle.RewardScale = Db.B.Heroic.Rewards;
            // A boss no quest wants is a rematch, except a gate guard: that's only ever fought until beaten.
            else if (monster.Boss && !Quests.NeedsKill(Session.Player, monster.Id) && !Travel.IsGuard(Db.Room(back.RoomId))) battle.RewardScale = Db.B.BossRepeatRewards;
            // The gate guard's fight is the tutorial: low HP points at the potion, and the potion refills HP and MP (his note 3, 2026-12-06).
            // A hero out of health potions gets one, so the fight can't be failed for lack of it.
            var guardRoom = back.TowerFloor == 0 && Db.HasRoom(back.RoomId) ? Db.Room(back.RoomId) : null;
            var potionGiven = false;
            if (guardRoom != null && Travel.IsGuard(guardRoom) && !Session.Player.Data.GuardsBeaten.Contains(back.RoomId))
            {
                battle.Tutorial = true;
                // Said in the fight's log, so the potion doesn't just appear.
                potionGiven = Session.Player.CountItem("health_potion") == 0;
                if (potionGiven) Session.Player.AddItem("health_potion", 1);
            }
            busy = true;

            // Tower floors are fought in the Spire's hall for their flight.
            var background = back.TowerFloor > 0 ? Tower.FlightOf(back.TowerFloor).Background ?? zone.Background : zone.Background;
            // A room built from paper parts is fought in its own parts (still, the moving ones moving), lit by its light.
            room = back.TowerFloor > 0 || !Db.HasRoom(back.RoomId) ? null : Db.Room(back.RoomId);
            // The paper theatre test (World/Stage3D.cs, off unless Stage3D.On): the Thornheart fight only.
            var stage = back.TowerFloor == 0 && monster.Id == "thornheart" ? Stage3D.Begin(this, GroundY, -150, Design.Width / 2) : null;
            if (room?.Scene != null) layers = RoomLayers.Build(World, room.Scene, Design.Width / 2, BgRaise);
            else Backdrop.Draw(World, background, zone.Backdrop, BgRaise);
            var foeFigure = Figure.Create(World, Design.Width + 200, GroundY, monster.Look, -1);
            foeFigure.SetLight(Figure.LightOf(room));
            Stage(foeFigure);
            hero = new Fighter { Fig = HeroFigure(-200, Session.Player.Weapon, Session.Player.WeaponSigil), X = -200, Base = (float)PlayerLook.Scale * StageScale };
            hero.Fig.SetLight(Figure.LightOf(room));
            hero.Fig.EnableBend();
            hero.ReadWeapons();
            if (Session.Player.WeaponSigil != null && heroDoll == null) Fx.SigilGlow(hero.Fig, Session.Player.WeaponSigil);
            if (monster.Elite != null || monster.Lucky)
            {
                var color = monster.Lucky ? LuckyGlow : EliteGlow;
                var glow = Props.Glow(World, EnemyX, GroundY - 110 * StageScale, Design.Hex(color, 0), 7, 7, Design.Depth(GroundY) - 1);
                float alpha = 0;
                Anim.Float(0, 0.4f, 0.6f, a => alpha = a, Ease.Linear, 0.4f);
                Anim.Float(7, 8, 1.1f, s =>
                {
                    if (glow == null) return;
                    glow.transform.localScale = new Vector3(s / 2 * StageScale, s / 2 * StageScale, 1);
                    glow.color = Design.Hex(color, alpha);
                }, Ease.SineInOut, repeat: -1, yoyo: true);
            }
            foe = new Fighter { Fig = foeFigure, X = Design.Width + 200, Facing = -1, Base = (float)monster.Look.Scale * StageScale };
            foe.Fig.EnableBend();
            // Paper damage: its picture as paper, sized for the biggest it is drawn (2x screens, a close-up).
            paper = Paper.On ? Paper.Attach(foe.Fig, foe.Fig.DrawnHeight * foe.Base * 2.6f) : null;
            foe.ReadWeapons();
            hero.Apply();
            foe.Apply();
            if (stage != null) Stage3DSetup.Fight(stage, layers, () => hero?.Fig, () => foe?.Fig);

            heroHud = UiMotion.Layer(Root, "hero-hud");
            enemyHud = UiMotion.Layer(Root, "enemy-hud");
            bottomHud = UiMotion.Layer(Root, "bottom-hud");
            // Off screen until the intro slides them in.
            heroHud.style.translate = new Translate(HudOff.x * -1, 0);
            enemyHud.style.translate = new Translate(HudOff.x, 0);
            bottomHud.style.translate = new Translate(0, HudOff.y);
            DrawStatus();
            DrawBottomPanel();
            Anim.Speed = Saves.BattleSpeed;
            DrawSpeedButton();
            DrawMenuButton();
            RefreshBars(false);
            statusLooks = new Fx.StatusLooks(World);
            // A tower twist's starting statuses show from the first moment.
            if (battle.StartEvents.Count > 0) SyncStatuses();
            var elite = monster.Elite != null ? Db.Affix(monster.Elite.Affix) : null;
            if (monster.Tower != null)
            {
                PushLog($"Floor {monster.Tower.Floor}: {monster.Name} (Lv {monster.Level}). {string.Join(" ", monster.Tower.Twists.Select(id => Db.Twist(id)).Select(tw => $"{tw.Name}: {tw.Text}"))}");
                foreach (var e in battle.StartEvents.Where(e => e.Kind == "status"))
                    PushLog(e.Target == "enemy" ? $"{monster.Name} starts with {Db.Status(e.Status).Name}." : $"You start with {Db.Status(e.Status).Name}.");
            }
            else PushLog(monster.Boss
                ? $"{monster.Name} awakens! There is no running from this fight.{(battle.Grit > 0 ? $" Your grit from earlier tries: +{Math.Round(battle.Grit * 100)}% damage." : "")}"
                : elite != null
                    ? $"An Elite {monster.Name} (Lv {monster.Level}) blocks your path! {elite.Name}: {elite.Description}"
                    : monster.Lucky
                        ? $"A Lucky Impling (Lv {monster.Level}) jingles with gold! Catch it quick: it runs away on its {Ordinal(monster.EscapeAfter ?? 0)} turn."
                        : monster.Tough
                            ? $"A tough {monster.Name} (Lv {monster.Level}) blocks the way! Hit it where it is weak."
                            : $"A wild {monster.Name} (Lv {monster.Level}) appears in the {zone.Name}!");
            if (potionGiven) PushLog("You get a Health Potion for this fight.");
            PlayLog.FightStart(back, monster, battle.Player);
            Intro();
        }

        async void Intro()
        {
            // The fighters run in while the HUD pieces slide on: the runner first (the ground under the background is bare
            // without it), then the enemy's sheet, then the hero's.
            Sfx.Play("swish");
            UiMotion.SlideIn(bottomHud, new Vector2(0, HudOff.y), 0.34f, 0, Ease.CubicOut);
            UiMotion.SlideIn(enemyHud, new Vector2(HudOff.x, 0), 0.42f, 0.1f);
            UiMotion.SlideIn(heroHud, new Vector2(-HudOff.x, 0), 0.42f, 0.18f);
            await Task.WhenAll(
                hero.Track(Anim.Float(-200, PlayerX, 0.52f, v => hero.X = v, Ease.BackOut)).Task,
                foe.Track(Anim.Float(Design.Width + 200, EnemyX, 0.52f, v => foe.X = v, Ease.BackOut)).Task);
            Fx.Dust(World, PlayerX, GroundY, 6, Design.Depth(GroundY) + 1);
            Fx.Dust(World, EnemyX, GroundY, 6, Design.Depth(GroundY) + 1);
            hero.Squash(1.1f, 0.9f);
            foe.Squash(1.1f, 0.9f);
            hero.Pose(0, 0.8f, 0.14f);
            foe.Pose(0, 0.8f, 0.14f);
            if (monster.Boss)
            {
                Sfx.Play("warning");
                GameRoot.I.Shake(0.3f, 9);
                GameRoot.I.Flash(0.25f, new Color(120 / 255f, 0, 0));
                Fx.Shockwave(World, EnemyX, GroundY, 0xff4d4d, 4, 0.3f);
                await BossBanner();
            }
            Idle(hero);
            Idle(foe);
            busy = false;
            FadeIntent(true);
            ShowMenu("main", true);
            PlayLog.Ready();
        }

        /// <summary>A boss's name on a red paper band that sweeps across the screen, holds, and sweeps off.</summary>
        async Task BossBanner()
        {
            const float w = 1500, h = 110, y = 250;
            var band = Felt.MakePatch(Root, (Design.Width - w) / 2, y, w, h, 61,
                new Felt.Patch { Cloth = Felt.Red, Thick = 7, Wobble = 2.5f }, -3, false);
            var kindText = monster.IsHeroic ? "HEROIC BOSS" : "BOSS";
            if (monster.Tower != null) kindText = $"FLOOR {monster.Tower.Floor}  ·  {kindText}";
            var kind = Ui.Text(band.Content, w / 2, 26, kindText, 20, Felt.Cream, false, 0.5f, 0.5f);
            Fonts.Heavy(kind);
            kind.style.letterSpacing = 6;
            kind.style.opacity = 0.85f;
            var name = Ui.Text(band.Content, w / 2, 66, monster.Name, 54, Felt.Cream, false, 0.5f, 0.5f);
            Fonts.Title(name);
            var holder = band.Root;
            holder.style.opacity = 0;
            UiMotion.FadeIn(holder, 0.1f);
            Sfx.Play("swish");
            await UiMotion.SlideIn(holder, new Vector2(-Design.Width - 200, 0), 0.26f, 0, Ease.CubicOut).Task;
            GameRoot.I.Shake(0.15f, 5);
            Sfx.Play("hit");
            // The name drifts a little while it holds, so the band doesn't freeze.
            await UiMotion.Move(holder, new Vector2(24, 0), 0.75f, Ease.Linear).Task;
            Sfx.Play("swish");
            await UiMotion.SlideOut(holder, new Vector2(Design.Width + 300, 0), 0.22f).Task;
            holder.RemoveFromHierarchy();
        }

        /// <summary>Breathing: the bent picture breathes by itself (Bend), a stiff one stretches a little.</summary>
        static void Idle(Fighter f)
        {
            if (f.Fig != null && (f.Fig.Bend != null || f.Stiff)) return;
            f.Track(Anim.Float(1, 1.03f, 0.9f, v => f.Breath = v, Ease.SineInOut, repeat: -1, yoyo: true));
        }

        /// <summary>Left without an ending (a chat's Drive, play stopped): the record still closes the fight.</summary>
        public override void Exit() => PlayLog.FightLeft(battle?.Turn ?? 0);

        public override void Tick(float dt)
        {
            layers?.Tick(Design.Width / 2, dt);
            // The fight's menu: Esc opens it (once a flash or hit pause is over), closes Options over it, or resumes. In the
            // Skills or Items list it goes back to the main buttons first, as Esc goes back everywhere else.
            if (InputEnabled && Keys.Pressed(Key.Escape))
            {
                if (!paused && !busy && UiModal.Top == null && (menuShown == "skills" || menuShown == "items")) ShowMenu("main");
                else if (!paused) RequestPause();
                else if (UiModal.Top != null && UiModal.Top != pauseMenu) UiModal.Top.Escape();
                else Resume();
            }
            if (pauseWanted && !paused && !quitting && !finished && CanPause()) OpenPause();
            if (paused || quitting)
            {
                // Still while the menu is up (whatever set the clock since, a hit pause can't end it).
                if (paused) Anim.TimeScale = 0;
                return;
            }
            hero?.Apply();
            foe?.Apply();
            if (statusLooks != null)
            {
                try
                {
                    statusLooks.Step();
                    if (hero != null) statusLooks.Follow("player", hero.X, hero.Y, hero.Fig);
                    if (foe != null) statusLooks.Follow("enemy", foe.X, foe.Y, foe.Fig);
                }
                catch (Exception ex)
                {
                    // Once, not every frame: the looks go off for this fight.
                    Debug.LogWarning("drakepg: status looks off for this fight: " + ex.Message);
                    try
                    {
                        statusLooks.Clear("player");
                        statusLooks.Clear("enemy");
                    }
                    catch (Exception)
                    {
                        // Already failing: leave them.
                    }
                    statusLooks = null;
                }
            }
            // Battle speed works while a turn plays too.
            if (InputEnabled && Controls.Pressed("speed")) ToggleSpeed();
            if (InputEnabled && leavePayout != null && Time.time >= leavePayoutFrom
                && (Keys.Pressed(Key.Space) || Keys.Pressed(Key.Enter) || Controls.Pressed("talk"))) leavePayout();
            if (!InputEnabled || busy) return;
            for (int i = 0; i < 6; i++)
            {
                if (!Controls.Pressed("act" + (i + 1))) continue;
                if (i < menuButtons.Count && menuButtons[i].Enabled) menuButtons[i].Run();
                break;
            }
        }

        // --- Layout (the paper kit, Ui/Felt.cs) ---

        /// <summary>A line of text on parchment: Alegreya Sans bold, ink, shrunk to fit `maxWidth`.</summary>
        static Label PaperLine(VisualElement parent, float x, float y, string rich, float size, Color? color = null, float ax = 0, float ay = 0.5f, float maxWidth = 360)
        {
            var l = Ui.Text(parent, x, y, rich, size, color ?? Felt.Text, false, ax, ay);
            Fonts.Bold(l);
            FitWidth(l, maxWidth, ax);
            return l;
        }

        /// <summary>Text that sits in a row (flex), not at a fixed spot.</summary>
        static Label FlowText(string rich, float size, Color color)
        {
            var l = new Label(rich) { pickingMode = PickingMode.Ignore };
            l.style.fontSize = size;
            l.style.color = color;
            l.style.whiteSpace = WhiteSpace.NoWrap;
            Fonts.Bold(l);
            NoBox(l);
            return l;
        }

        /// <summary>Shrink an element to `max` px wide once it's laid out (long names, many resists).</summary>
        static void FitWidth(VisualElement e, float max, float originX = 0)
        {
            e.style.transformOrigin = new TransformOrigin(Length.Percent(originX * 100), Length.Percent(50));
            e.RegisterCallback<GeometryChangedEvent>(_ =>
            {
                var w = e.layout.width;
                var s = w > max ? max / w : 1;
                e.style.scale = new Scale(new Vector3(s, s, 1));
            });
        }

        /// <summary>"Wanderer  Lv 3": the name in Alegreya with the level in small Alegreya Sans after it.</summary>
        VisualElement NameRow(VisualElement parent, float x, float y, string name, string level, Color color, float maxWidth)
        {
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Place(row, x, y, 0, 0.5f);
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.FlexEnd;
            var n = new Label(name) { pickingMode = PickingMode.Ignore };
            n.style.fontSize = 28;
            n.style.color = color;
            Fonts.Title(n);
            NoBox(n);
            var lv = new Label(level) { pickingMode = PickingMode.Ignore };
            lv.style.fontSize = 19;
            lv.style.color = Felt.TextDim;
            Fonts.Bold(lv);
            NoBox(lv);
            lv.style.marginLeft = 10;
            lv.style.marginBottom = 3;
            row.Add(n);
            row.Add(lv);
            parent.Add(row);
            FitWidth(row, maxWidth);
            return row;
        }

        static void NoBox(Label l)
        {
            l.style.marginTop = l.style.marginBottom = l.style.marginLeft = l.style.marginRight = 0;
            l.style.paddingLeft = l.style.paddingRight = l.style.paddingTop = l.style.paddingBottom = 0;
        }

        const float EnemyPanelX = 1280 - 14 - 430, LineX = EnemyPanelX + 48, LineStep = 30;
        /// <summary>A status chip's height (Felt.Chip at font 15).</summary>
        const float ChipHeight = 15 + 9;

        /// <summary>An info line under the enemy's HP bar: an ink icon, then the text.</summary>
        Label EnemyLine(ref float y, string icon, string rich, float size = 18, Color? color = null)
        {
            if (icon != null) Felt.Icon(enemyHud, EnemyPanelX + 20, y - 12, 24, icon);
            var l = PaperLine(enemyHud, LineX, y, rich, size, color, maxWidth: 358);
            y += LineStep;
            return l;
        }

        void DrawStatus()
        {
            var p = battle.Player;
            var m = monster;

            // The hero's piece. HP and MP are shown once, as bars with the numbers on them (a bar answers both "do I
            // survive the next hit?" and "how far along is this fight?"); a small paper heart and drop label them.
            Felt.MakePatch(heroHud, 14, 16, 420, 122, 11, blocksClicks: false);
            NameRow(heroHud, 36, 44, p.Name, $"Lv {p.Level}", Felt.Text, 240);
            RefreshWeaponTag();
            playerHp = new FeltBar(heroHud, 52, 82, 360, 26, Felt.Hp, "", 21, 17);
            playerMp = new FeltBar(heroHud, 52, 112, 360, 21, Felt.Mp, "", 22, 15);
            Felt.Token(heroHud, 46, 82, 38, Felt.Heart, Felt.Red, 1, HeartInk);
            Felt.Token(heroHud, 46, 111, 29, Felt.Drop, MpPaper, 1, DropInk);

            // The enemy's sheet. Elites get a line for their affix, shelled bosses one for the shell, monsters with a
            // signature move one for that; most have a loot line. The next move hangs on a tag above the monster.
            var affix = m.Elite != null ? Db.Affix(m.Elite.Affix) : null;
            var heroic = m.IsHeroic && m.Heroic != null ? $"Heroic: {m.Heroic.Text}" : "";
            var hasAffinities = AffinityParts().Count > 0;
            var panelH = EnemyPanelHeight();
            Felt.MakePatch(enemyHud, EnemyPanelX, 16, 430, panelH, 12, blocksClicks: false);
            // Status names (the highest text, at GroundY - 280) start under the panel and its status chips.
            enemyTextShift = Mathf.Clamp(16 + panelH + 50 - (GroundY - 280), 0, 90);
            // One tag: an Elite or boss already reads as dangerous, and the weakness line shows the counter.
            var tag = m.Tower != null ? $"Floor {m.Tower.Floor}" : m.IsHeroic ? "Heroic" : m.Boss ? "Boss" : affix != null ? "Elite" : m.Lucky ? "Lucky" : m.Tough ? "Tough" : "";
            var headColor = m.Boss ? Felt.Bad : affix != null ? Felt.Gold : m.Lucky ? Felt.Readable(LuckyText) : m.Tough ? Felt.Readable(ToughText) : Felt.Text;
            NameRow(enemyHud, EnemyPanelX + 22, 44, m.Name, string.Join("  ·  ", new[] { $"Lv {m.Level}", tag }.Where(s => s != "")), headColor, 386);
            enemyHp = new FeltBar(enemyHud, EnemyPanelX + 38, 84, 370, 26, Felt.Hp, "", 23, 17);
            Felt.Token(enemyHud, EnemyPanelX + 32, 84, 38, Felt.Heart, Felt.Red, 1, HeartInk);

            // Two quiet rows instead of a line per fact: its element, weak spots and resists as icons, then a badge for each
            // rule it plays by (Elite affix, tower twists, signature move, Heroic move, loot). Hover or tap any of them
            // for the words and numbers, in the log's place.
            var y = 124f;
            if (hasAffinities)
            {
                affinityY = y;
                DrawAffinities();
                y += LineStep;
            }
            var badges = Badges(affix, heroic);
            if (badges.Count > 0)
            {
                DrawBadges(y, badges);
                y += LineStep;
            }
            // Lines only for what counts down during the fight.
            if (m.Shell != null)
            {
                shellLine = EnemyLine(ref y, "shield", "", 16, Felt.Magic);
                Tooltip.Attach(shellLine, ShellTip);
                RefreshShell();
            }
            if (m.EscapeAfter.HasValue && m.EscapeAfter > 0)
            {
                escapeLine = EnemyLine(ref y, "boot", "", 16);
                Tooltip.Attach(escapeLine, "Runs away", "Flees when the count ends. Stuns pause it.");
                RefreshEscape();
            }

            playerStatusRow = StatusRow(heroHud, 18, 16 + 122 + 12);
            enemyStatusRow = StatusRow(enemyHud, EnemyPanelX + 4, 16 + panelH + 12);
            // Hit numbers stay 10 px clear of each row of chips (a chip is 15 + 9 px tall), the sheet's jolt on a hit included.
            heroTextCeiling = 16 + 122 + 12 + ChipHeight + 10;
            enemyTextCeiling = 16 + panelH + 12 + ChipHeight + 10;
            DrawIntentTag(16 + panelH);
        }

        /// <summary>The enemy's sheet: 100 px plus a line for the affinity icons, the badges, the shell and the escape countdown.</summary>
        float EnemyPanelHeight()
        {
            var m = monster;
            var affix = m.Elite != null ? Db.Affix(m.Elite.Affix) : null;
            var heroic = m.IsHeroic && m.Heroic != null ? $"Heroic: {m.Heroic.Text}" : "";
            var lines = (AffinityParts().Count > 0 ? 1 : 0) + (Badges(affix, heroic).Count > 0 ? 1 : 0) + (m.Shell != null ? 1 : 0)
                        + (m.EscapeAfter.HasValue && m.EscapeAfter > 0 ? 1 : 0);
            return 100 + lines * LineStep;
        }

        /// <summary>A badge on the enemy's sheet: its icon, a ring in its kind's color, and its tooltip.</summary>
        struct BadgeInfo
        {
            public string Icon, Title, Note;
            public Color Ring;
            /// <summary>A word in place of the icon (the favoured gear slot: there are no slot icons).</summary>
            public string Word;
        }

        static readonly Dictionary<string, string> FavourWords = new Dictionary<string, string>
        {
            ["weapon"] = "Weapon", ["helm"] = "Helm", ["body"] = "Body", ["gloves"] = "Gloves", ["legs"] = "Legs", ["boots"] = "Boots",
            ["necklace"] = "Necklace", ["ring"] = "Ring",
        };

        /// <summary>The favoured slot's pieces in the hover line ("Drops rings more often").</summary>
        static readonly Dictionary<string, string> FavourPieces = new Dictionary<string, string>
        {
            ["weapon"] = "weapons", ["helm"] = "helms", ["body"] = "body armor", ["gloves"] = "gloves", ["legs"] = "leg armor", ["boots"] = "boots",
            ["necklace"] = "necklaces", ["ring"] = "rings",
        };

        /// <summary>The rules this monster plays by, one badge each: Elite affix, tower twists (a Shell is its own line), its signature move, its Heroic move, its loot.</summary>
        List<BadgeInfo> Badges(EliteAffixDef affix, string heroic)
        {
            var m = monster;
            var list = new List<BadgeInfo>();
            if (affix != null)
                list.Add(new BadgeInfo { Icon = Felt.HasIcon("twist_" + affix.Id) ? "twist_" + affix.Id : "star", Title = $"Elite · {affix.Name}", Note = affix.Description, Ring = Felt.Gold });
            foreach (var id in m.Tower?.Twists ?? new List<string>())
            {
                var tw = Db.Twist(id);
                if (tw.Shell != null) continue;
                list.Add(new BadgeInfo { Icon = TowerPanel.IconOf(tw), Title = tw.Name, Note = tw.Text, Ring = Felt.Gold });
            }
            if (m.Trait != null) list.Add(new BadgeInfo { Icon = "star", Title = "Signature move", Note = m.Trait, Ring = Felt.Trait });
            if (heroic != "") list.Add(new BadgeInfo { Icon = "star", Title = "Heroic", Note = m.Heroic.Text, Ring = Felt.Gold });
            if (m.Lucky && m.Loot != null) list.Add(new BadgeInfo { Icon = "bag", Title = "Lucky loot", Note = LuckyNote(), Ring = Felt.Readable(Design.Css("#ff9550")) });
            else if (m.Loot != null) list.Add(new BadgeInfo { Icon = "bag", Title = "Loot", Note = LootNote(m.Loot), Ring = Felt.TextDim });
            // Shown exactly where the rule applies: ordinary and Elite kills (not bosses, mimics, the Impling or Spire floors).
            if (m.Favours != null && m.Loot != null && m.Tower == null && !m.Boss && !m.ChestLoot && !m.Lucky)
            {
                var word = FavourWords.TryGetValue(m.Favours, out var w) ? w : m.Favours;
                list.Add(new BadgeInfo { Word = word, Title = "Favoured drop", Note = $"Drops {(FavourPieces.TryGetValue(m.Favours, out var pieces) ? pieces : m.Favours)} more often", Ring = Felt.TextDim });
            }
            return list;
        }

        /// <summary>The badge row, centered on y: small paper squares with an icon each; hover or tap one for its note.</summary>
        void DrawBadges(float y, List<BadgeInfo> badges)
        {
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Place(row, EnemyPanelX + 22, y, 0, 0.5f);
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            foreach (var info in badges)
            {
                var b = new VisualElement { pickingMode = PickingMode.Position };
                if (info.Word == null) b.style.width = 34;
                b.style.height = 28;
                b.style.marginRight = 7;
                b.style.backgroundColor = Design.Hex(0xebdcbd);
                Ui.Round(b, 7);
                Ui.Border(b, 1.5f, PanelKit.WithAlpha(info.Ring, 0.8f));
                b.AddToClassList(FeltPass.Keep);
                if (info.Word != null)
                {
                    var word = new Label(info.Word) { pickingMode = PickingMode.Ignore };
                    word.style.fontSize = 15;
                    word.style.color = Felt.Text;
                    word.style.unityTextAlign = TextAnchor.MiddleCenter;
                    word.style.height = 25;
                    word.style.marginLeft = word.style.marginRight = word.style.marginTop = word.style.marginBottom = 0;
                    word.style.paddingLeft = word.style.paddingRight = 8;
                    word.style.paddingTop = word.style.paddingBottom = 0;
                    Fonts.Bold(word);
                    b.Add(word);
                }
                else
                {
                    var ic = Felt.Icon(null, 0, 0, 22, info.Icon);
                    ic.style.position = Position.Relative;
                    ic.style.marginLeft = 4.5f;
                    ic.style.marginTop = 1.5f;
                    b.Add(ic);
                }
                Tooltip.Attach(b, info.Title, info.Note);
                row.Add(b);
            }
            enemyHud.Add(row);
        }

        /// <summary>
        /// Size the stage for this monster: if its head would reach into its sheet or the status chips under it, pull
        /// the camera back (both fighters smaller, standing closer to the middle, hits lower) just enough, down to
        /// MinStage. The backdrop stays as it is.
        /// </summary>
        void Stage(Figure foeFigure)
        {
            var room = GroundY - (16 + EnemyPanelHeight() + 44);
            var height = foeFigure.DrawnHeight * (float)monster.Look.Scale;
            StageScale = height > room ? Mathf.Max(MinStage, room / height) : 1;
            PlayerX = Design.Width / 2 + (PlayerHome - Design.Width / 2) * StageScale;
            EnemyX = Design.Width / 2 + (EnemyHome - Design.Width / 2) * StageScale;
            Chest = ChestHome * StageScale;
        }

        static VisualElement StatusRow(VisualElement parent, float x, float y)
        {
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Place(row, x, y);
            row.style.flexDirection = FlexDirection.Row;
            parent.Add(row);
            return row;
        }

        /// <summary>The tag for the monster's next move: just above its head, never over its sheet or the status chips under it.</summary>
        void DrawIntentTag(float panelBottom)
        {
            var (top, width) = BodyOf("enemy");
            intentBeside = top - 38 - 18 < panelBottom + 46;
            intentTop = intentBeside ? Mathf.Max(panelBottom + 46, top + 12) : top - 38 - 18;
            intentRight = EnemyX - width / 2 - 16;
            intentTag = new VisualElement { pickingMode = PickingMode.Ignore, name = "intent" };
            Ui.Place(intentTag, EnemyX - 60, intentTop);
            Ui.Size(intentTag, 120, 38);
            intentTag.style.transformOrigin = new TransformOrigin(Length.Percent(50), Length.Percent(100));
            // Hidden until the intro is over; it drops in with the hero's first turn.
            intentTag.style.opacity = 0;
            Root.Add(intentTag);
            // A badge's hover note opens clear of it.
            Tooltip.KeepClear(intentTag);
            intentTag.Add(new Felt.PatchView(Felt.Patch.Tag(), 91).Fill());
            // A small paper point on the tag, pointing at the monster.
            intentMarker = intentBeside
                ? new PanelPaint(intentTag, 0, 11, 10, 16).Triangle(0, 0, 0, 16, 9, 8, Felt.Paper)
                : new PanelPaint(intentTag, 0, 41, 16, 10).Triangle(0, 0, 16, 0, 8, 9, Felt.Paper);
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Place(row, 0, 0);
            row.style.width = Length.Percent(100);
            row.style.height = 38;
            row.style.flexDirection = FlexDirection.Row;
            row.style.justifyContent = Justify.Center;
            row.style.alignItems = Align.Center;
            intentTag.Add(row);
            var icon = Felt.Icon(null, 0, 0, 24, "claw");
            icon.style.position = Position.Relative;
            icon.style.marginRight = 8;
            row.Add(icon);
            intentText = FlowText("", 18, Felt.Intent);
            Fonts.Heavy(intentText);
            row.Add(intentText);
            intentText.RegisterCallback<GeometryChangedEvent>(_ => SizeIntentTag());
            RefreshIntent();
        }

        /// <summary>Fit the tag to its text (in 16 px steps, so few sizes get baked) and keep it on screen.</summary>
        void SizeIntentTag()
        {
            var w = intentText.layout.width;
            if (float.IsNaN(w)) return;
            var need = Mathf.Min(608, Mathf.Ceil((w + 24 + 8 + 40) / 16) * 16);
            if (need == intentW) return;
            intentW = need;
            if (intentBeside)
            {
                // Left of the monster's head, its marker pointing right at it.
                var at = Mathf.Max(12, intentRight - need);
                intentTag.style.left = at;
                intentTag.style.width = need;
                intentMarker.style.left = need + 3;
                return;
            }
            var left = Mathf.Clamp(EnemyX - need / 2, 12, Design.Width - 12 - need);
            intentTag.style.left = left;
            intentTag.style.width = need;
            intentMarker.style.left = EnemyX - left - 8;
        }

        Anim.Handle intentFade;

        /// <summary>
        /// The tag lifts away while a turn plays (its move is about to happen) and drops back in, swinging on its marker,
        /// with the next one.
        /// </summary>
        void FadeIntent(bool show)
        {
            RefreshPreview();
            if (intentTag == null) return;
            intentFade?.Stop();
            var from = intentTag.resolvedStyle.opacity;
            if (!show)
            {
                intentFade = Anim.Float(from, 0, 0.16f, v => intentTag.style.opacity = v, Ease.Linear);
                UiMotion.Move(intentTag, new Vector2(0, -14), 0.16f, Ease.QuadIn);
                return;
            }
            intentTag.style.rotate = new Rotate(0);
            intentFade = Anim.Float(from, 1, 0.12f, v => intentTag.style.opacity = v, Ease.Linear);
            UiMotion.SlideIn(intentTag, new Vector2(0, -30), 0.32f, 0, Ease.BackOut);
            UiMotion.Pop(intentTag, 0.75f, 0.32f);
            // A small swing as it lands.
            Anim.Float(0, 1, 0.5f, t => intentTag.style.rotate = new Rotate(Mathf.Sin(t * Mathf.PI * 3) * 4 * (1 - t)), Ease.Linear, 0.12f);
        }

        /// <summary>
        /// The monster's telegraphed hit as a pale chunk at the end of the hero's HP bar, so "will I survive?" is one
        /// glance (Into the Breach's damage preview). Not while a turn plays, not for a wind-up (it hits a turn later).
        /// </summary>
        void RefreshPreview()
        {
            if (playerHp == null) return;
            var b = battle;
            var a = b.Intent;
            double? dmg = null;
            if (!busy && !b.IsOver && a != null && (a.Windup == null || b.Charging == a)) dmg = b.IntentDamage();
            playerHp.Preview(b.Player.Hp, b.Player.MaxHp, dmg);
            // A turn starting or ending clears a hovered skill's mark (a clicked button may never get its pointer-leave).
            MarkEnemyHit(null);
        }

        /// <summary>
        /// A hovered skill's expected damage as the same pale chunk on the monster's HP bar (all that's left when it would
        /// kill). Null hides it. Only on the hero's turn.
        /// </summary>
        void MarkEnemyHit(double? damage)
        {
            if (enemyHp == null) return;
            var e = battle.Enemy;
            enemyHp.Preview(e.Hp, e.MaxHp, busy || battle.IsOver ? null : damage, true);
        }

        /// <summary>"Next: Root Crush ~31 dmg · Defend!" plus "Enrages in 3" / "Enraged +40%".</summary>
        void RefreshIntent()
        {
            if (intentText == null) return;
            var b = battle;
            var a = b.Intent;
            if (a == null)
            {
                intentText.text = "";
                intentTag.style.display = DisplayStyle.None;
                return;
            }
            intentTag.style.display = DisplayStyle.Flex;
            var charging = b.Charging == a;
            var dmg = b.IntentDamage();
            var statuses = (a.Applies ?? new List<Apply>()).Select(x => $"{Db.Status(x.Status).Name}{(x.Chance.HasValue && x.Chance < 1 ? $" {Math.Round(x.Chance.Value * 100)}%" : "")}").ToList();
            string detail;
            var color = Felt.Intent;
            if (a.Windup != null && !charging)
            {
                detail = "winds up a big attack";
                color = Felt.Readable(ToughText);
            }
            else if (a.Heal.HasValue && a.Heal > 0)
            {
                detail = $"heals {Math.Round(a.Heal.Value * 100)}% HP";
                color = Felt.Magic;
            }
            else if (dmg == null)
            {
                var self = (a.Applies ?? new List<Apply>()).All(x => x.Self);
                detail = statuses.Count > 0 ? $"{(self ? "buffs itself: " : "")}{string.Join(", ", statuses)}" : "prepares";
                color = Felt.Magic;
            }
            else
            {
                detail = string.Join(" ", new[] { $"~{JsMath.Str(dmg.Value)} dmg" }.Concat(statuses.Select(x => "+ " + x)));
                if (charging)
                {
                    detail += " · Defend or heal!";
                    color = Felt.Bad;
                }
                else if (a.Power >= 1.5) color = Felt.Readable(ToughText);
            }
            // The move in red ink (or its warning color), the detail lighter, like the mock's "Next: Gore ~6 dmg".
            var text = $"Next: {a.Name}  {Ui.Colored(detail, color == Felt.Intent ? Felt.TextDim : color)}";
            var left = b.TurnsToEnrage;
            var enrage = b.Enrage > 0 ? $"Enraged +{Math.Round(b.Enrage * 100)}%" : left <= Db.B.Enrage.Warn ? $"Enrages in {left}" : "";
            if (enrage != "") text += Ui.Colored($"  ·  {enrage}", Felt.Bad);
            intentText.text = text;
            intentText.style.color = color;
            RefreshPreview();
            FitOnce(intentText, 608 - 72);
        }

        /// <summary>Scale a label down to `max` px after its next layout.</summary>
        static void FitOnce(Label l, float max)
        {
            void Fit(GeometryChangedEvent _)
            {
                var w = l.layout.width;
                var s = w > max ? max / w : 1;
                l.style.scale = new Scale(new Vector3(s, s, 1));
            }
            l.UnregisterCallback<GeometryChangedEvent>(Fit);
            l.RegisterCallback<GeometryChangedEvent>(Fit);
            l.style.scale = new Scale(Vector3.one);
        }

        /// <summary>"Grit +20%  [Water · Weak!]": boss grit, then a chip with the weapon's element and how it lands now.</summary>
        void RefreshWeaponTag()
        {
            var p = battle.Player;
            weaponTag?.RemoveFromHierarchy();
            var element = p.WeaponElement;
            var effect = battle.EffectOn(element);
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Place(row, 412, 44, 1, 0.5f);
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            var grit = battle.Grit;
            if (grit > 0)
            {
                var g = FlowText($"Grit +{Math.Round(grit * 100)}%", 15, Felt.Gold);
                g.style.marginRight = 8;
                row.Add(g);
            }
            var color = element != null ? Palette.ElementText(element) : Design.Hex(0x9a8f78);
            var text = element != null ? Db.Data.ElementLabels[element] : "Neutral";
            if (effect != null) text += Ui.Colored($" · {EffectLabels[effect]}", effect == "weak" ? Felt.Good : Felt.Bad);
            row.Add(Felt.Chip(text, color, 15, 71));
            heroHud.Add(row);
            FitWidth(row, 150, 1);
            weaponTag = row;
        }

        /// <summary>"Frost Shell: 3 Fire hits to break", then "broken!" (the tooltip has the damage cut).</summary>
        void RefreshShell()
        {
            var shell = monster.Shell;
            if (shell == null || shellLine == null) return;
            var left = battle.Shell;
            var element = Db.Data.ElementLabels[shell.Element];
            var regrow = shell.ReformAt.HasValue ? $" Regrows at {Math.Round(shell.ReformAt.Value * 100)}% HP." : "";
            shellLine.text = left > 0
                ? $"{shell.Name}: {left} {element} hit{(left == 1 ? "" : "s")} to break"
                : $"{shell.Name}: broken!{(shellRegrew ? "" : regrow)}";
        }

        /// <summary>The shell's tooltip, read when it opens (the hits left change during the fight).</summary>
        (string, string) ShellTip()
        {
            var shell = monster.Shell;
            var left = battle.Shell;
            var element = Db.Data.ElementLabels[shell.Element];
            var regrow = shell.ReformAt.HasValue ? $" Regrows at {Math.Round(shell.ReformAt.Value * 100)}% HP." : "";
            return (shell.Name, left > 0
                ? $"Takes {Math.Round(shell.Reduction * 100)}% less until {left} more {element} hit{(left == 1 ? "" : "s")}.{regrow}"
                : $"Broken: full damage.{(shellRegrew ? "" : regrow)}");
        }

        /// <summary>"Runs away in 2 turns. A stun holds it."</summary>
        void RefreshEscape()
        {
            var left = battle.EscapeIn;
            if (!left.HasValue || escapeLine == null) return;
            escapeLine.text = left <= 1 ? "Runs away on its next turn! A stun holds it." : $"Runs away in {left} turns. A stun holds it.";
            escapeLine.style.color = left <= 1 ? Felt.Bad : Felt.Readable(LuckyText);
        }

        static string Pct1(double v) => $"{Math.Round(v * 1000) / 10}%";

        /// <summary>One line on the scroll, wrapping at its width.</summary>
        Label LogLabel(string text, float size)
        {
            var l = new Label(text) { pickingMode = PickingMode.Ignore };
            l.style.fontSize = size;
            l.style.color = Felt.Ink;
            l.style.whiteSpace = WhiteSpace.Normal;
            l.style.width = 462;
            l.style.flexShrink = 0;
            NoBox(l);
            l.style.marginBottom = 3;
            Fonts.Body(l);
            logBox.Add(l);
            return l;
        }

        /// <summary>A note in the log's place (a button's or a loot line's details) until the pointer leaves.</summary>
        void ShowNote(string text, float size)
        {
            if (logBox == null) return;
            logBox.Clear();
            logBox.style.justifyContent = Justify.FlexStart;
            LogLabel(text, size);
        }

        /// <summary>The last lines, oldest faintest, the newest in heavy ink.</summary>
        void RestoreLog()
        {
            if (logBox == null) return;
            logBox.Clear();
            logBox.style.justifyContent = Justify.FlexStart;
            for (int i = 0; i < log.Count; i++)
            {
                var age = log.Count - 1 - i;
                var l = LogLabel(log[i], 19);
                if (age == 0) Fonts.Heavy(l);
                else l.style.opacity = age == 1 ? 0.75f : age == 2 ? 0.6f : 0.5f;
            }
            // Long lines wrap: when the newest would be cut off, show the bottom of the log instead.
            logBox.schedule.Execute(() =>
            {
                float sum = 0;
                foreach (var c in logBox.Children()) sum += c.layout.height + 3;
                if (sum > logBox.layout.height + 1) logBox.style.justifyContent = Justify.FlexEnd;
            });
        }

        /// <summary>A Lucky Impling's payout, for its loot badge: the Sigil odds and the gold.</summary>
        string LuckyNote()
        {
            var l = Db.B.Lucky;
            return $"✦ Sigil piece {Pct1(l.SigilChance)} · {l.Gold}x gold.";
        }

        /// <summary>This fight's drop odds (luck included), for its loot badge: one line, the items show when they drop.</summary>
        string LootNote(string tableId)
        {
            var m = monster;
            var source = m.Boss ? "boss" : m.Elite != null ? "elite" : m.ChestLoot ? "chest" : "mob";
            var misses = battle.Player.Data.LootPity.TryGetValue(tableId, out var mv) ? mv : 0;
            var odds = Loot.TierOdds(tableId, source, misses);
            var luck = Loot.PityBonus(misses);
            string Pct(double v) => v >= 0.1 ? $"{Math.Round(v * 100)}%" : $"{(v * 100).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)}%";
            var label = new Dictionary<string, string> { ["rare"] = "Rare", ["uncommon"] = "Uncommon", ["common"] = "Common" };
            // Elites and bosses: a chance at a piece of the area's set on top.
            var table = Db.LootTable(tableId);
            var setChance = table.Set != null && (source == "elite" || source == "boss") ? Cheats.Boosted(Db.B.SetDrop[source]) : 0;
            // Guild gather hunts: this area's hunt item, on top of everything else.
            var gather = Guild.GatherHere(battle.Player, zone.Id);

            var parts = Loot.Tiers.Where(t => odds[t] > 0).Select(t => $"{label[t]} {Pct(odds[t])}").ToList();
            if (setChance > 0) parts.Add($"Set {Pct(setChance)}");
            parts.AddRange(gather.Select(g => $"{Db.Item(g.hunt.ItemId).Name} {Pct(g.chance)}"));
            // Luck only when it's working: it's the one thing here that changes what you do (keep farming).
            var luckLine = luck > 0 ? $"\nLuck: +{Pct(luck)} Rare after {misses} dry kills." : "";
            return string.Join(" · ", parts) + luckLine;
        }

        /// <summary>
        /// "(its element)  Weak (fire)(wind)(hammer)  Resists (water)": the monster's element, weak spots, resists and
        /// absorbs as icons, two short words between them; hover or tap an icon for its number (empty if it has none).
        /// </summary>
        List<VisualElement> AffinityParts() => AffinityParts(monster);

        /// <summary>The affinity icons of any monster (also the Guild's Bosses page).</summary>
        public static List<VisualElement> AffinityParts(MonsterDef m)
        {
            var resists = m.Resists ?? new Dictionary<string, double>();
            double R(string e) => resists.TryGetValue(e, out var v) ? v : 0;
            // A bonus to every element (Warded Elites) is shown once as "All +25" instead of listing all eight.
            var all = R("all");
            var elements = Db.Data.Elements;
            var weak = elements.Where(e => R(e) + all <= -25).ToList();
            var strong = elements.Where(e => R(e) + all >= 25 && R(e) > 0 && R(e) + all <= 100).ToList();
            var absorbs = elements.Where(e => R(e) + all > 100).ToList();
            var parts = new List<VisualElement>();
            string Label(string e) => Db.Data.ElementLabels[e];
            void Word(string text)
            {
                var w = FlowText(text, 15, Felt.TextDim);
                w.style.marginLeft = parts.Count > 0 ? 6 : 0;
                w.style.marginRight = 4;
                parts.Add(w);
            }
            void Token(string icon, string title, string body)
            {
                var t = Felt.Icon(null, 0, 0, 25, icon);
                t.style.position = Position.Relative;
                t.style.marginRight = 3;
                Tooltip.Attach(t, title, body);
                parts.Add(t);
            }
            // Tooltips: a title, then the effect in a few words ("Takes 50% more from Water"), not the stat behind it.
            if (m.Element != null)
            {
                Token("el_" + m.Element, $"{Label(m.Element)} monster", $"Its attacks are {Label(m.Element)}.");
                var gap = new VisualElement { pickingMode = PickingMode.Ignore };
                gap.style.width = 6;
                parts.Add(gap);
            }
            // Weak spots: the elements, then Blunt skills and Poison.
            var spots = new List<(string icon, string title, string body)>();
            foreach (var e in weak) spots.Add(("el_" + e, $"Weak to {Label(e)}", $"Takes {JsMath.Str(-(R(e) + all))}% more from {Label(e)}."));
            if (m.WeakTo?.Blunt > 0) spots.Add(("spot_blunt", "Weak to Blunt", $"Takes {JsMath.Str(m.WeakTo.Blunt.Value)}% more from Blunt skills."));
            if (m.WeakTo?.Poison > 0) spots.Add(("spot_poison", "Weak to Poison", $"Poison hurts it {JsMath.Str(m.WeakTo.Poison.Value)}% more."));
            if (spots.Count > 0)
            {
                Word("Weak");
                foreach (var (icon, title, body) in spots) Token(icon, title, body);
            }
            if (strong.Count > 0)
            {
                Word("Resists");
                foreach (var e in strong)
                {
                    var r = R(e) + all;
                    if (r >= 100) Token("el_" + e, $"Immune to {Label(e)}", $"{Label(e)} does nothing.");
                    else Token("el_" + e, $"Resists {Label(e)}", $"Takes {JsMath.Str(r)}% less from {Label(e)}.");
                }
            }
            if (absorbs.Count > 0)
            {
                Word("Absorbs");
                foreach (var e in absorbs) Token("el_" + e, $"Absorbs {Label(e)}", $"{Label(e)} heals it.");
            }
            if (all != 0)
            {
                var chip = Felt.Chip($"All {(all > 0 ? "+" : "")}{JsMath.Str(all)}", Design.Hex(0xc9a520), 14, 80);
                chip.style.marginLeft = 4;
                Tooltip.Attach(chip, "Every element", all > 0 ? $"Takes {JsMath.Str(all)}% less from every element." : $"Takes {JsMath.Str(-all)}% more from every element.");
                parts.Add(chip);
            }
            return parts;
        }

        /// <summary>The affinity row (again after a boss changes form).</summary>
        void DrawAffinities()
        {
            if (affinityY <= 0) return;
            affinityRow?.RemoveFromHierarchy();
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Place(row, EnemyPanelX + 22, affinityY, 0, 0.5f);
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            foreach (var part in AffinityParts()) row.Add(part);
            enemyHud.Add(row);
            FitWidth(row, 386);
            affinityRow = row;
        }

        /// <summary>Catch the chips up with the battle (after a turn has finished playing).</summary>
        void SyncStatuses()
        {
            foreach (var side in new[] { "player", "enemy" })
                shown[side] = battle.Statuses(side).Select(s => new KeyValuePair<string, int>(s.Def.Id, s.Turns)).ToList();
            RefreshStatuses();
        }

        void SetShown(string side, string id, int turns)
        {
            var list = shown[side];
            var i = list.FindIndex(k => k.Key == id);
            if (i >= 0) list[i] = new KeyValuePair<string, int>(id, Math.Max(list[i].Value, turns));
            else list.Add(new KeyValuePair<string, int>(id, turns));
        }

        /// <summary>Chips under each patch: "Burn 2", "War Cry 3", on rose (harmful) or sage (helpful) paper.</summary>
        void RefreshStatuses()
        {
            foreach (var side in new[] { "player", "enemy" })
            {
                SyncLooks(side);
                var row = side == "player" ? playerStatusRow : enemyStatusRow;
                if (row == null) continue;
                row.Clear();
                var seed = side == "player" ? 100 : 120;
                var before = chipsShown[side];
                foreach (var kv in shown[side])
                {
                    var def = Db.Status(kv.Key);
                    var chip = Felt.IconChip($"{def.Name} {kv.Value}", def.Harmful ? Design.Hex(0xd9604a) : Design.Hex(0x6aa84f), SkillUi.StatusIcon(def), 15, seed++);
                    chip.style.marginRight = 6;
                    // Hover (or tap) opens a tooltip by the chip: what it does and the turns left.
                    Tooltip.Attach(chip, $"{def.Name} · {kv.Value} turn{(kv.Value == 1 ? "" : "s")}", def.Description);
                    row.Add(chip);
                    // A new status is laid on with a pop; the ones already there just change their number.
                    if (before.Contains(kv.Key)) continue;
                    chip.style.transformOrigin = new TransformOrigin(Length.Percent(50), Length.Percent(50));
                    UiMotion.Pop(chip, 0.2f, 0.28f);
                }
                chipsShown[side] = new HashSet<string>(shown[side].Select(k => k.Key));
            }
        }

        /// <summary>
        /// The statuses on `side`'s body, in step with its chips. Never throws into the turn that called it: a failure
        /// switches the looks off for this fight (a warning).
        /// </summary>
        void SyncLooks(string side)
        {
            if (statusLooks == null) return;
            try
            {
                var f = FighterOf(side);
                if (f == null) return;
                // The body as drawn (a rat is short; BodyOf's floor of 120 px is for marks over the head).
                var (_, width) = BodyOf(side);
                var height = f.Fig != null ? Mathf.Clamp(f.Fig.DrawnHeight * f.Base, 40, 320) : 120;
                var list = shown[side].Select(kv => Db.Status(kv.Key)).Where(d => d != null).Select(d => (d.Id, d.Harmful, StatusColor(d))).ToList();
                // Started at the fighter's home spot (a fire on the ground stays there while it dashes off).
                statusLooks.Sync(side, list, HomeX(side), f.Y, width, height, f.Facing, f.Fig);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("drakepg: status looks off for this fight: " + ex.Message);
                try
                {
                    statusLooks.Clear("player");
                    statusLooks.Clear("enemy");
                }
                catch (Exception)
                {
                    // Already failing: leave them.
                }
                statusLooks = null;
            }
        }

        /// <summary>The bottom: a green paper runner, the log on a cream sheet laid on it.</summary>
        void DrawBottomPanel()
        {
            Felt.Runner(bottomHud, 540, 3);
            var note = Felt.MakePatch(bottomHud, 22, 562, 520, 140, 14, Felt.Patch.Log(), 0, false);
            logBox = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Place(logBox, 26, 17);
            Ui.Size(logBox, 466, 108);
            logBox.style.overflow = Overflow.Hidden;
            logBox.style.flexDirection = FlexDirection.Column;
            note.Content.Add(logBox);
            menu = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Place(menu, 0, 0);
            bottomHud.Add(menu);
        }

        Label speedLabel;

        /// <summary>The battle speed toggle (x1 / x2, kept in the browser like the sound setting): top center, between the
        /// two panels, so it can be pressed while a turn plays. Key S.</summary>
        void DrawSpeedButton()
        {
            var b = new FeltButton(Root, Design.Width / 2, 40, $"x{Saves.BattleSpeed}", ToggleSpeed, 104, 46, null, "fast", null, 9, 0, Controls.Short("speed"), 21, 20);
            speedLabel = b.Q<Label>();
            Tooltip.Attach(b, "Battle speed", "x2 plays fights twice as fast.");
        }

        void ToggleSpeed()
        {
            Saves.BattleSpeed = Saves.BattleSpeed == 2 ? 1 : 2;
            Saves.SaveSettings();
            Anim.Speed = Saves.BattleSpeed;
            if (speedLabel != null) speedLabel.text = $"x{Saves.BattleSpeed}";
        }

        // --- The fight's menu (Ui/FightMenu.cs): Resume, Options, Quit to title ---

        UiModal pauseMenu, pauseOptions;
        /// <summary>The menu is up: the fight stands still (Anim.TimeScale 0).</summary>
        bool paused;
        /// <summary>Esc or the button was pressed while a flash, a hit pause or the screen's fade was running: it opens after.</summary>
        bool pauseWanted;
        /// <summary>Quit to title: the fight is dropped and nothing of it may be saved.</summary>
        bool quitting;
        /// <summary>The fight has ended (Finish ran, the save is written): no menu any more.</summary>
        bool finished;
        float timeScaleBefore = 1;

        /// <summary>The menu's button: top center left of the speed button (the room keeps its Menu in the right column,
        /// where a fight has the monster's sheet). Key Esc.</summary>
        void DrawMenuButton()
        {
            var b = new FeltButton(Root, Design.Width / 2 - 52 - 14 - 52, 40, "Menu", RequestPause, 104, 46, null, null, null, 10, 0, "Esc", 21, 20);
            Tooltip.Attach(b, "Menu", "Options or quit. The fight waits.");
        }

        void RequestPause()
        {
            if (paused || quitting || finished) return;
            pauseWanted = true;
        }

        /// <summary>
        /// Nothing running on the real clock that the freeze can't hold: no hit pause or slow motion (they end on real
        /// time and would set the clock back) and no flash or screen fade on top (GameRoot's, they would hang over the menu).
        /// </summary>
        bool CanPause()
        {
            if (Anim.TimeScale != 1) return false;
            foreach (var c in GameRoot.I.DesignRoot.Children())
            {
                if (c == Root || c.name == "tooltip" || c.name == "note" || c.resolvedStyle.display == DisplayStyle.None) continue;
                // Opacity not set by a tween yet: fully there.
                var o = c.style.opacity;
                if (o.keyword != StyleKeyword.Undefined || o.value > 0.001f) return false;
            }
            return true;
        }

        void OpenPause()
        {
            pauseWanted = false;
            paused = true;
            timeScaleBefore = Anim.TimeScale;
            Anim.TimeScale = 0;
            pauseMenu = FightMenu.Open(Resume, OpenPauseOptions, QuitToTitle);
        }

        void OpenPauseOptions()
        {
            if (!paused || pauseMenu == null) return;
            pauseMenu.Root.style.display = DisplayStyle.None;
            pauseOptions = FightMenu.Still(() => OptionsPanel.Open(() =>
            {
                pauseOptions = null;
                if (pauseMenu != null && !pauseMenu.Closed) pauseMenu.Root.style.display = DisplayStyle.Flex;
                if (speedLabel != null) speedLabel.text = $"x{Saves.BattleSpeed}";
            }));
        }

        /// <summary>The fight goes on exactly where it stood, at the battle speed Options left.</summary>
        void Resume()
        {
            if (!paused) return;
            paused = false;
            pauseOptions?.Close();
            pauseMenu?.Close();
            pauseOptions = pauseMenu = null;
            Anim.TimeScale = timeScaleBefore;
            Anim.Speed = Saves.BattleSpeed;
            if (speedLabel != null) speedLabel.text = $"x{Saves.BattleSpeed}";
        }

        /// <summary>
        /// Back to the title without the fight: its tweens stop (the turn waiting on them never ends) and Finish won't run,
        /// so the save keeps the hero as he was before it; Continue reloads that.
        /// </summary>
        void QuitToTitle()
        {
            if (quitting || finished) return;
            quitting = true;
            paused = pauseWanted = false;
            pauseOptions?.Close();
            pauseMenu?.Close();
            pauseOptions = pauseMenu = null;
            Anim.Clear(this);
            // The screen fade runs on the clock.
            Anim.TimeScale = 1;
            GameRoot.I.Go(new TitleScreen());
        }

        /// <summary>All bars caught up with the battle (the start, the end of a turn).</summary>
        void RefreshBars(bool animate = true)
        {
            var p = battle.Player;
            var e = battle.Enemy;
            hpShown["player"] = p.Hp;
            hpShown["enemy"] = e.Hp;
            playerHp.SetValue(p.Hp, p.MaxHp, animate);
            playerMp.SetValue(p.Mp, p.MaxMp, animate);
            enemyHp.SetValue(e.Hp, e.MaxHp, animate);
        }

        /// <summary>
        /// HP as shown while a turn plays back. The battle is already at the end of the turn, so each hit, heal and tick
        /// moves its side's bar by its own number (the hero's bar doesn't drop when the hero's blow lands).
        /// </summary>
        readonly Dictionary<string, double> hpShown = new Dictionary<string, double>();

        void ShowHp(string side, double delta)
        {
            var max = side == "player" ? battle.Player.MaxHp : battle.Enemy.MaxHp;
            var hp = Math.Max(0, Math.Min(max, (hpShown.TryGetValue(side, out var v) ? v : max) + delta));
            hpShown[side] = hp;
            (side == "player" ? playerHp : enemyHp).SetValue(hp, max);
            // Badly hurt fighters hunch and breathe hard.
            var bend = FighterOf(side)?.Fig?.Bend;
            if (bend != null) bend.Hurt = hp > 0 && hp < max * 0.3 ? 1 : 0;
            // A paper monster tears when badly hurt (not on the killing blow: it folds up instead).
            if (side == "enemy" && paper != null && hp > 0 && paper.Wounded((float)(hp / max)))
            {
                Sfx.Play("rip");
                var f = FighterOf(side);
                if (f != null) Spill(f.X, GroundY - Chest - 30, Random.value < 0.5f ? -1 : 1, 0.6f);
            }
        }

        /// <summary>The monster's spill at design (x, y): its blood, or red paper scraps when it is paper.</summary>
        void Spill(float x, float y, int dir, float amount)
        {
            if (paper != null) Fx.PaperScraps(World, x, y, dir, amount, GroundY, GroundOrder);
            else Fx.Bleed(World, x, y, dir, MonsterBlood, amount, GroundY, GroundOrder);
        }

        /// <summary>MP changes come from the hero's own moves, so the battle's value is the one to show.</summary>
        void ShowMp() => playerMp.SetValue(battle.Player.Mp, battle.Player.MaxMp);

        void PushLog(string line)
        {
            log.Add(line);
            if (log.Count > LogLines) log.RemoveAt(0);
            RestoreLog();
        }

        // --- Menus ---

        MenuButton SkillButton(SkillDef skill)
        {
            var cd = battle.CooldownLeft(skill.Id);
            // A new skill says NEW from the read until it is pressed once; its gold rim shows only when pressing it now is
            // worth it (Books.GlowsNow): a heal at full HP or a buff after the first turn waits without the rim.
            var glow = Books.GlowsNow(battle, skill);
            var fresh = battle.Player.Data.FreshSkills.Contains(skill.Id) ? "NEW · " : "";
            // A weapon-element skill (Staff Bolt) names the element of the weapon in hand.
            var element = battle.SkillElement(skill);
            // A heal says what it would heal now, as Attack says its damage (his note 11: "mend heal should show how much I will heal").
            var kind = skill.Element == "weapon" ? (element != null ? Db.Data.ElementLabels[element] : "Neutral")
                : skill.Kind == "heal" ? RestoreWord(HealNow(battle, skill), null) : SkillUi.KindWord(skill);
            // Teach weak spots: the button says when this skill lands on one; and when the weapon's element matches.
            var effect = battle.SkillEffect(skill);
            var match = battle.Matched(skill) ? $" · +{JsMath.Round(Db.B.Books.Match * 100)}%" : "";
            var hit = battle.ExpectedSkillHit(skill);
            // A live status payoff on a hit that deals damage (the number on the button already counts it): the skill's own
            // ("COMBO", sized with any status ring's and perk's part added) or only theirs ("+N%"). The first-hit bonus is not in it.
            var payoff = battle.SkillPayoff(skill);
            var deals = hit != null && !hit.Absorbed && hit.PerHit > 0;
            var gear = deals ? battle.GearPayoffNow() + battle.BoonPayoffNow() : 0;
            var combo = payoff != null && deals ? $" · COMBO {SkillUi.BonusSize(payoff.Bonus + gear)}" : gear > 0 ? $" · +{JsMath.Round(gear * 100)}%" : "";
            var sub = cd > 0 ? ReadyIn(cd) :$"{fresh}{JsMath.Str(skill.MpCost)} MP{(kind != null ? $" · {kind}" : "")}{(effect != null ? $" · {EffectLabels[effect]}" : "")}{match}{combo}";
            // Each skill's own drawing (scripts/ui_icons.py), else a related one or one by kind.
            var icon = SkillUi.Icon(skill);
            return new MenuButton
            {
                Label = skill.Name, Sub = sub, Enabled = battle.CanUseSkill(skill.Id), Hover = SkillHover(skill, hit),
                Mark = hit != null && hit.Total > 0 ? hit.Total : (double?)null,
                Run = () => Act(() => battle.UseSkill(skill.Id), "skill:" + skill.Id), Accent = SkillColor(skill), Icon = icon, Glow = glow,
            };
        }

        /// <summary>
        /// The skill's hover: what it does this turn, written like the monster's line ("Fire Bolt: ~22 Fire dmg + Burn 25%").
        /// Damage skills show the expected hit (average roll, no crit, this monster, your statuses and bonuses); heals
        /// and MP skills the amount they'd give now; the rest their short description. No build tips (the Spellbook has them).
        /// </summary>
        string SkillHover(SkillDef skill, Battle.HitPreview hit)
        {
            var p = battle.Player;
            var cooldown = skill.Cooldown > 0 ? $" · cooldown {skill.Cooldown}" : "";
            string what;
            if (hit != null)
            {
                var el = hit.Element != null ? $"{Db.Data.ElementLabels[hit.Element]} " : "";
                var neutral = skill.Element == "weapon" && hit.Element == null ? " (neutral weapon)" : "";
                if (hit.Absorbed) what = $"it absorbs {el.Trim()}: heals it";
                else if (hit.PerHit <= 0) what = $"no damage: immune to {el.Trim()}";
                // A shell breaking partway: the hits differ, so the sum.
                else if (hit.Hits > 1 && hit.Differ) what = $"{hit.Hits} hits, ~{JsMath.Str(hit.Total)} {el}dmg in all{neutral}";
                else if (hit.Hits > 1) what = $"{hit.Hits} hits, ~{JsMath.Str(hit.PerHit)} {el}dmg each{neutral}";
                else what = $"~{JsMath.Str(hit.PerHit)} {el}dmg{neutral}";
                // Crit and lifesteal only mean something on a hit that deals damage.
                var deals = !hit.Absorbed && hit.PerHit > 0;
                if (deals && (skill.CritBonus ?? 0) > 0) what += $" + {JsMath.Round(skill.CritBonus.Value * 100)}% crit";
                if (deals && (skill.Lifesteal ?? 0) > 0) what += $" + heals you {JsMath.Round(skill.Lifesteal.Value * (1 + p.HealBonus) * 100)}% of it";
                var type = battle.SkillDamageType(skill);
                foreach (var a in skill.Applies ?? new List<Apply>())
                {
                    var def = Db.Status(a.Status);
                    // Freeze shows its odds on this monster right now (they change with your stat, its Ice resist and Thawed).
                    // The odds on the monster include a perk's added chance (not for Freeze, whose odds are its own, nor on yourself).
                    var chance = def.Freeze ? battle.FreezeChance(type, a.Chance ?? 1) : a.Self ? a.Chance ?? 1 : Math.Min(1, (a.Chance ?? 1) + p.ApplyBonus(def.Id));
                    // A boss that shrugs it off (Battle.PushApply's immune rule): said, no odds.
                    var immune = battle.Enemy.Def.Immune ?? new List<string>();
                    if (!a.Self && (immune.Contains(def.Id) || (def.Stun && immune.Contains("stun")))) what += $" + {def.Name}: immune";
                    else what += $" + {def.Name}{(a.Self ? " on you" : "")}{(chance < 1 ? $" {JsMath.Round(chance * 100)}%" : "")}";
                }
            }
            else if (skill.Kind == "heal")
            {
                var heal = HealNow(battle, skill);
                what = heal > 0 ? $"heals {JsMath.Str(heal)} HP{(heal < battle.HealAmount(skill) ? " (to full)" : "")}" : "you are at full HP";
            }
            else if (skill.Kind == "mana")
            {
                var mp = Math.Min(battle.ManaAmount(skill), p.MaxMp - (p.Mp - skill.MpCost));
                what = mp > 0 ? $"restores {JsMath.Str(mp)} MP{(mp < battle.ManaAmount(skill) ? " (to full)" : "")}" : "your MP is full";
            }
            else what = skill.Description;
            // A status payoff, on a hit that deals damage: its size and status, or COMBO while the monster carries it (sized
            // with the status rings' and the perks' part); then the status rings and perks that pay on it right now, named as theirs.
            var combo = "";
            var deals2 = hit != null && !hit.Absorbed && hit.PerHit > 0;
            var ring = deals2 ? battle.GearPayoffNow() : 0;
            var perk = deals2 ? battle.BoonPayoffNow() : 0;
            var gear = ring + perk;
            // While the skill's own bonus is live the COMBO size is the total, so their share is named inside it
            // (not as a second "+N%" that reads as more on top).
            var live = deals2 && battle.SkillPayoff(skill) != null;
            if (deals2 && skill.Payoff != null)
            {
                var status = Db.Status(skill.Payoff.Status).Name;
                var parts = ring > 0 && perk > 0 ? $"ring +{JsMath.Round(ring * 100)}%, perk +{JsMath.Round(perk * 100)}%"
                    : ring > 0 ? $"ring +{JsMath.Round(ring * 100)}%" : $"perk +{JsMath.Round(perk * 100)}%";
                combo = live
                    ? $" · COMBO {SkillUi.BonusSize(skill.Payoff.Bonus + gear)}: it has {status}{(gear > 0 ? $" ({parts})" : "")}"
                    : $" · {SkillUi.PayoffSize(skill.Payoff)} on {status}";
            }
            if (gear > 0 && !live)
            {
                var on = battle.Statuses("enemy").Select(s => s.Def.Id).Distinct().Where(id => battle.Player.GearPayoff(id) > 0 || battle.Player.PerkPayoff(id) > 0).Select(id => Db.Status(id).Name);
                combo += $" · +{JsMath.Round(gear * 100)}% on {string.Join(" and ", on)} ({(ring > 0 && perk > 0 ? "ring and perk" : ring > 0 ? "ring" : "perk")})";
            }
            // What the perks change on this skill, then the first-hit bonus while it is unspent (the button's number counts it).
            var first = deals2 && battle.OpenerNow > 0 ? $" · first hit +{JsMath.Round(battle.OpenerNow * 100)}%" : "";
            return $"{skill.Name}: {what}{cooldown}{combo}{SkillUi.PerkSuffix(p, skill, true)}{first}";
        }

        /// <summary>
        /// The Items button's small line, hover and whether it opens. An item keeps the turn, then items rest
        /// (Battle.ItemRestLeft): while they rest the button is off and reads "Ready in 2 turns" ("Ready in 1 turn"; a
        /// skill on cooldown says it the same way, ReadyIn). `hurt`: the gate lesson asks for its potion (only while items
        /// are ready). A No Potions floor: as before (it opens, its rows are off and say why).
        /// </summary>
        public static (string sub, string hover, bool enabled) ItemsButtonText(int restLeft, int rest, bool noItems, bool hurt)
        {
            if (noItems) return (null, null, true);
            if (restLeft > 0) return (ReadyIn(restLeft), ItemRuleLine(rest), false);
            if (hurt) return ("Drink a potion!", "Health Potion: refills all your HP and MP in this fight.", true);
            return (null, ItemRuleLine(rest), true);
        }

        /// <summary>A button's small line while it waits: "Ready in 2 turns", "Ready in 1 turn" (items resting, a skill's cooldown).</summary>
        public static string ReadyIn(int turns) => $"Ready in {turns} turn{(turns == 1 ? "" : "s")}";

        /// <summary>
        /// A several-strike Attack in the hover, in the words the Attack button and the weapon's card use (Items.AttackRule's
        /// Short, "2 strikes"); `hits` when the weapon has no rule of its own.
        /// </summary>
        public static string StrikesWords(ItemDef weapon, int hits) => Items.AttackRule(weapon)?.Short ?? $"{hits} strikes";

        /// <summary>The rule in one line, with the game's number: "A potion keeps your turn. Then potions rest 3 turns."</summary>
        public static string ItemRuleLine(int rest) =>
            rest > 0 ? $"A potion keeps your turn. Then potions rest {rest} turn{(rest == 1 ? "" : "s")}." : "A potion keeps your turn.";

        /// <summary>
        /// Attack's hover, written like a skill's: the expected hit right now (average roll, no crit, this monster, your
        /// statuses and bonuses), how its element lands, the weapon's on-hit effect and its odds, the first-hit bonus.
        /// </summary>
        string AttackHover(Battle.HitPreview hit)
        {
            var p = battle.Player;
            var el = hit.Element != null ? $"{Db.Data.ElementLabels[hit.Element]} " : "";
            string what;
            var effect = hit.Effect != null ? $" ({EffectLabels[hit.Effect]})" : "";
            if (hit.Absorbed) what = $"it absorbs {el.Trim()}: heals it";
            else if (hit.PerHit <= 0) what = $"no damage: immune to {el.Trim()}";
            // A dagger's strikes: each one's damage ("~2 x 14 dmg"), or the sum when a shell breaks partway.
            else if (hit.Hits > 1 && hit.Differ) what = $"{StrikesWords(p.Weapon, hit.Hits)}, ~{JsMath.Str(hit.Total)} {el}dmg in all{effect}";
            else if (hit.Hits > 1) what = $"{StrikesWords(p.Weapon, hit.Hits)}, ~{hit.Hits} x {JsMath.Str(hit.PerHit)} {el}dmg{effect}";
            else what = $"~{JsMath.Str(hit.PerHit)} {el}dmg{effect}";
            var deals = !hit.Absorbed && hit.PerHit > 0;
            var proc = p.Weapon?.Proc;
            if (deals && proc != null) what += $" + {proc.Name} {JsMath.Round(p.ProcChance * 100)}%{(hit.Hits > 1 ? " once" : "")}";
            // The weapon's own Attack rule in full (a staff's MP back; a dagger's strikes are already in the number).
            var rule = Items.AttackRule(p.Weapon);
            if (rule != null && rule.Mp > 0) what += $" · +{JsMath.Str(rule.Mp)} MP when it lands";
            var gear = deals ? battle.GearPayoffNow() + battle.BoonPayoffNow() : 0;
            if (gear > 0) what += $" · +{JsMath.Round(gear * 100)}% on its status";
            var first = deals && battle.OpenerNow > 0 ? $" · first hit +{JsMath.Round(battle.OpenerNow * 100)}%" : "";
            return $"Attack: {what}{first}";
        }

        /// <summary>
        /// A skill's color: green heals, gold buffs, attacks in their element's color (a weapon-element attack in the
        /// weapon's), poison green-yellow, plain attacks steel.
        /// </summary>
        Color SkillColor(SkillDef skill) => SkillUi.FightColor(skill, battle.Player);

        /// <summary>Swap to the spare weapon: its element and how it would land, or a hint when there's no spare.</summary>
        MenuButton SwapButton()
        {
            var p = battle.Player;
            var spare = p.SpareWeapon;
            var range = p.SpareAttackRange;
            if (p.Data.Equipment["spare"] == null || range == null)
                return new MenuButton
                {
                    Label = "Swap", Sub = "No spare", Enabled = false, Icon = "swap",
                    Hover = "Swap: put a second weapon in the Spare slot (Inventory) to switch to it mid-fight.", Run = () => { },
                };
            var element = spare?.Element;
            var effect = battle.EffectOn(element);
            var elName = element != null ? Db.Data.ElementLabels[element] : "Neutral";
            var name = spare?.Name ?? "bare hands";
            var type = Db.Data.DamageTypeLabels[spare?.DamageType ?? "melee"];
            return new MenuButton
            {
                Label = "Swap", Sub = $"{elName}{(effect != null ? $" · {EffectLabels[effect]}" : "")}", Enabled = battle.CanSwapWeapon, Icon = "swap",
                Hover = $"Swap to your {name} ({JsMath.Str(range[0])}-{JsMath.Str(range[1])} {type}, {elName}{(effect != null ? $", {EffectLabels[effect]}" : "")}). Costs your turn.",
                Run = () => Act(() => battle.SwapWeapon(), "swap"),
            };
        }

        /// <summary>`turnStart`: the hero's turn begins (Attack pops up with a ring and a sound, the rest slide up after it).</summary>
        void ShowMenu(string which, bool turnStart = false)
        {
            menuShown = which;
            menu.Clear();
            MarkEnemyHit(null);
            pressedHolder = null;
            var p = battle.Player;
            var buttons = new List<MenuButton>();

            if (which == "main")
            {
                // Carried new skills (not pressed yet) are counted on the Skills button ("2 NEW"); it glows only while one of
                // them is worth pressing right now (Books.GlowsNow).
                var fresh = p.CarriedSkills.Count(sk => p.Data.FreshSkills.Contains(sk.Id));
                var glowNow = p.CarriedSkills.Any(sk => Books.GlowsNow(battle, sk));
                // Attack's hover and the mark on the monster's HP bar, like a skill's: the expected hit right now.
                var attackHit = battle.ExpectedAttackHit();
                buttons.Add(new MenuButton
                {
                    Label = "Attack", Icon = "sword", Main = true, Run = () => Act(() => battle.Attack(), "attack"),
                    // The weapon's rule in a few words ("2 strikes", "+2 MP"); plain weapons have none.
                    Sub = Items.AttackRule(p.Weapon)?.Short,
                    Hover = AttackHover(attackHit), Mark = attackHit.Total > 0 ? attackHit.Total : (double?)null,
                });
                buttons.Add(new MenuButton { Label = "Skills", Icon = "book", Sub = fresh > 0 ? $"{fresh} NEW" : null, Glow = glowNow, Run = () => ShowMenu("skills") });
                // The tutorial fight: hurt (and items ready), the Items button asks for the potion (and says what it does).
                var hurt = battle.Tutorial && battle.ItemRestLeft == 0 && p.Hp < p.MaxHp * Db.B.Tutorial.PotionBelow && p.CountItem("health_potion") > 0;
                if (hurt && turnStart) PushLog("You are hurt. Open Items and drink the Health Potion: it refills your HP and MP.");
                // An item keeps the turn, then items rest (Battle.ItemRestLeft): the button counts it down like a skill's cooldown.
                var (itemsSub, itemsHover, itemsOn) = ItemsButtonText(battle.ItemRestLeft, battle.ItemRest, battle.NoItems, hurt);
                buttons.Add(new MenuButton
                {
                    Label = "Items", Icon = "bag", Run = () => ShowMenu("items"), Sub = itemsSub, Enabled = itemsOn,
                    Accent = hurt ? Palette.TextBad : (Color?)null, Hover = itemsHover,
                });
                buttons.Add(new MenuButton { Label = "Defend", Icon = "shield", Sub = "-60% dmg, +MP", Run = () => Act(() => battle.Defend(), "defend") });
                buttons.Add(new MenuButton
                {
                    Label = "Flee", Icon = "boot", Sub = battle.CanFlee ? $"{Math.Round(battle.FleeChance * 100)}%" : "Boss", Enabled = battle.CanFlee,
                    Run = () => Act(() => battle.Flee(), "flee"),
                });
                if (Features.On(p, "weapon_swap") || p.Data.Equipment["spare"] != null) buttons.Add(SwapButton());
            }
            else if (which == "skills")
            {
                var skills = p.CarriedSkills;
                if (skills.Count <= SkillsPerPage + 1) buttons.AddRange(skills.Select(SkillButton));
                else
                {
                    var pages = (int)Math.Ceiling(skills.Count / (double)SkillsPerPage);
                    skillPage %= pages;
                    buttons.AddRange(skills.Skip(skillPage * SkillsPerPage).Take(SkillsPerPage).Select(SkillButton));
                    buttons.Add(new MenuButton
                    {
                        Label = "More", Icon = "more", Sub = $"{skillPage + 1} / {pages}",
                        Run = () =>
                        {
                            skillPage += 1;
                            ShowMenu("skills");
                        },
                    });
                }
                buttons.Add(new MenuButton { Label = "Back", Icon = "back", Run = () => ShowMenu("main") });
            }
            else
            {
                // The tutorial fight lists the Health Potion first (key 1), the one its lesson asks for.
                var usable = p.Data.Inventory.Where(e => Db.Item(e.ItemId).Type == "consumable")
                    .OrderBy(e => battle.Tutorial && e.ItemId == "health_potion" ? 0 : 1).Take(5).ToList();
                // Each row says what it gives now; every item keeps the turn (Battle.ItemRest), the Items button holds the rest.
                var noItems = battle.NoItems;
                foreach (var entry in usable)
                {
                    var item = Db.Item(entry.ItemId);
                    // In the tutorial fight a healing potion refills everything, and its row and hover say so.
                    var fills = battle.Tutorial && item.Restore.Hp is double th && th != 0;
                    // What it gives now, as a heal skill says (his note 11).
                    var (hpNow, mpNow) = RestoreNow(battle.Player, item);
                    var (sub, hover) = ItemRowText(item.Name, item.Description, entry.Qty, fills, noItems, hpNow, mpNow);
                    buttons.Add(new MenuButton
                    {
                        Label = item.Name, Sub = sub, Hover = hover, Enabled = !noItems, Icon = "potion", ArtIcon = "icon_" + item.Id,
                        Accent = item.IconColor.HasValue ? Design.Hex(item.IconColor.Value) : (Color?)null,
                        Run = () =>
                        {
                            if (battle.NoItems) PushLog(NoPotionsLine + ".");
                            else if (!battle.CanUseItem(item.Id)) PushLog($"{item.Name} would have no effect right now.");
                            else Act(() => battle.UseItem(item.Id), "item:" + item.Id);
                        },
                    });
                }
                if (usable.Count == 0) PushLog("You have no usable items.");
                // A Spire floor with No Potions: the rows are off, and the log says why.
                else if (noItems) PushLog(NoPotionsLine + ".");
                buttons.Add(new MenuButton { Label = "Back", Icon = "back", Run = () => ShowMenu("main") });
            }

            // Paper buttons laid on the runner, an ink dot with its number key on each (1-6 work too).
            menuButtons = buttons;
            // The main menu leads with one big Attack, the rest smaller beside it; skill and item lists are an even 3 x 2
            // grid. All straight: the hierarchy comes from size and color (a lone tilted button reads as a mistake).
            var lead = which == "main";
            for (int i = 0; i < buttons.Count; i++)
            {
                var b = buttons[i];
                float x, y, w, h, size, iconSize, subSize, angle;
                if (lead && i == 0)
                {
                    (w, h, size, iconSize, subSize, angle) = (220f, 132f, 36f, 40f, 15f, 0f);
                    (x, y) = (560 + w / 2, 566 + h / 2);
                }
                else if (lead)
                {
                    var j = i - 1;
                    (w, h, size, iconSize, subSize, angle) = (150f, 60f, 21f, 22f, 15f, 0f);
                    (x, y) = (798 + j % 3 * 158 + w / 2, 568 + j / 3 * 70 + h / 2);
                }
                else
                {
                    (w, h, size, iconSize, subSize, angle) = (228f, 64f, b.Label.Length > 12 ? 20f : 23f, 26f, 15f, 0f);
                    (x, y) = (560 + i % 3 * 239 + w / 2, 566 + i / 3 * 74 + h / 2);
                }
                // Attack is red paper; skills and items are sand paper dyed toward their own color.
                Color? cloth = b.Main ? Felt.Red : b.Accent is Color accent ? Color.Lerp(Felt.Sand, accent, 0.38f) : (Color?)null;
                // Each button sits in a holder that does the moving (the button's own translate is its hover lift).
                var holder = new VisualElement { pickingMode = PickingMode.Ignore, name = "slot" };
                Ui.Place(holder, 0, 0);
                holder.style.transformOrigin = new TransformOrigin(new Length(x, LengthUnit.Pixel), new Length(y, LengthUnit.Pixel));
                menu.Add(holder);
                var run = b.Run;
                b.Run = () =>
                {
                    pressedHolder = holder;
                    run();
                };
                if (b.Glow) GlowRim(holder, x, y, w, h);
                var btn = new FeltButton(holder, x, y, b.Label, () => b.Run(), w, h, b.Sub, b.Icon, cloth, 31 + i,
                    angle, Controls.Short("act" + (i + 1)), size, iconSize, subSize);
                if (b.ArtIcon != null && Art.Has(b.ArtIcon))
                {
                    // An item's own picture instead of the generic potion.
                    var ic = btn.Q("icon " + b.Icon);
                    if (ic != null) ic.style.backgroundImage = new StyleBackground(Art.Get(b.ArtIcon));
                }
                // A very long small line ("NEW · 5 MP · Lightning · Weak!") takes 14 so it stays on the paper (bold 14 still
                // reaches 9 px on a Steam Deck); the longest ("6 MP · Lightning · Weak! · +15% · COMBO x2") keep the old 13.
                var subLength = b.Sub?.Length ?? 0;
                if (subLength > 34)
                {
                    var texts = btn.Query<Label>().ToList();
                    if (texts.Count > 1) texts[1].style.fontSize = subLength > 39 ? 13 : 14;
                }
                if (!b.Enabled) btn.SetEnabled(false);
                if (b.Hover != null)
                {
                    btn.RegisterCallback<PointerEnterEvent>(_ =>
                    {
                        ShowNote(b.Hover, 17);
                        MarkEnemyHit(b.Mark);
                    });
                    btn.RegisterCallback<PointerLeaveEvent>(_ =>
                    {
                        RestoreLog();
                        MarkEnemyHit(null);
                    });
                }
                if (turnStart && lead && i == 0)
                {
                    // Your turn: Attack springs up out of the runner, a cream ring bursts from it.
                    UiMotion.FadeIn(holder, 0.08f);
                    UiMotion.Pop(holder, 0.35f, 0.38f, 0, Ease.ElasticOut);
                    UiMotion.Ring(menu, x, y, 120, Felt.Cream, 5, 0.5f, 0.05f);
                    Sfx.Menu("turn");
                }
                else if (turnStart)
                {
                    UiMotion.FadeIn(holder, 0.14f, 0.1f + i * 0.045f);
                    UiMotion.SlideIn(holder, new Vector2(0, 46), 0.3f, 0.1f + i * 0.045f);
                }
                else
                {
                    // Into a submenu or back: the new buttons slide in from the right, one after another.
                    UiMotion.FadeIn(holder, 0.12f, i * 0.035f);
                    UiMotion.SlideIn(holder, new Vector2(54, 0), 0.26f, i * 0.035f);
                }
            }
        }

        /// <summary>The Items list's line when the Spire floor forbids potions (Battle.NoItems).</summary>
        public const string NoPotionsLine = "No potions on this floor";

        /// <summary>
        /// An Items row's small line and hover: how many and what it gives now, the tutorial's full refill; on a No Potions
        /// floor only that. No turn word: every item keeps the turn (Battle.ItemRest; the Items button says the rule).
        /// </summary>
        public static (string sub, string hover) ItemRowText(string name, string description, int qty, bool fills, bool noItems,
            double? hp = null, double? mp = null)
        {
            if (noItems) return (NoPotionsLine, $"{name}: {NoPotionsLine}.");
            // What it gives now ("+50 HP"), when known: the tutorial's full refill says so instead.
            var gives = fills ? "full HP + MP" : RestoreWord(hp, mp);
            var sub = gives != null ? $"x{qty} · {gives}" : $"x{qty}";
            var hover = $"{name}: {(fills ? "refills all your HP and MP in this fight." : description)}";
            return (sub, hover);
        }

        /// <summary>
        /// HP a heal skill would give now: the rule's amount (Battle.HealAmount) as Player.Heal caps it at max HP, the number
        /// UseSkill's heal event carries.
        /// </summary>
        public static double HealNow(Battle battle, SkillDef skill)
        {
            var p = battle.Player;
            return Math.Max(0, Math.Min(p.MaxHp, p.Hp + battle.HealAmount(skill)) - p.Hp);
        }

        /// <summary>
        /// HP and MP a potion would give now (null: it gives none of that): its amounts as Player.UseConsumable gives them,
        /// capped at max as Player.Heal and RestoreMp cap them.
        /// </summary>
        public static (double? hp, double? mp) RestoreNow(Player p, ItemDef item)
        {
            var r = item.Restore;
            double? hp = r?.Hp is double h && h != 0 ? Math.Max(0, Math.Min(p.MaxHp, p.Hp + h) - p.Hp) : (double?)null;
            double? mp = r?.Mp is double m && m != 0 ? Math.Max(0, Math.Min(p.MaxMp, p.Mp + m) - p.Mp) : (double?)null;
            return (hp, mp);
        }

        /// <summary>"+62 HP", "+30 MP", both ("+50 HP · +20 MP"), "HP full" when it would give none (your HP is full, not "fills it"); null with nothing to say.</summary>
        public static string RestoreWord(double? hp, double? mp)
        {
            var parts = new List<string>();
            if (hp.HasValue) parts.Add(hp.Value > 0 ? $"+{JsMath.Str(hp.Value)} HP" : "HP full");
            if (mp.HasValue) parts.Add(mp.Value > 0 ? $"+{JsMath.Str(mp.Value)} MP" : "MP full");
            return parts.Count > 0 ? string.Join(" · ", parts) : null;
        }

        /// <summary>
        /// The "New" glow round a button centred on (x, y): a gold rim that breathes until the menu is cleared (a new skill worth
        /// pressing now, Books.GlowsNow). The pulse runs on the rim's own scheduler, so it stops when the rim leaves the screen.
        /// </summary>
        static void GlowRim(VisualElement holder, float x, float y, float w, float h)
        {
            const float pad = 8;
            var gold = Design.Hex(0xffd34d);
            // A soft halo behind a bright rim: plain gold reads olive on the green felt.
            var halo = new VisualElement { pickingMode = PickingMode.Ignore, name = "glow" };
            Ui.Place(halo, x - w / 2 - pad - 6, y - h / 2 - pad - 6);
            Ui.Size(halo, w + pad * 2 + 12, h + pad * 2 + 12);
            Ui.Round(halo, 20);
            Ui.Border(halo, 6, new Color(gold.r, gold.g, gold.b, 0.35f));
            halo.style.transformOrigin = new TransformOrigin(Length.Percent(50), Length.Percent(50));
            var rim = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Place(rim, 0, 0); // inside the halo's 6 px border
            Ui.Size(rim, w + pad * 2, h + pad * 2);
            Ui.Round(rim, 14);
            Ui.Border(rim, 5, gold);
            rim.style.backgroundColor = new Color(gold.r, gold.g, gold.b, 0.18f);
            halo.Add(rim);
            holder.Add(halo);
            halo.schedule.Execute(() =>
            {
                var t = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4.2f);
                halo.style.opacity = Mathf.Lerp(0.6f, 1f, t);
                var s = Mathf.Lerp(1f, 1.04f, t);
                halo.style.scale = new Scale(new Vector3(s, s, 1));
            }).Every(16);
        }

        /// <summary>The buttons leave as a turn plays: the one used punches out, the others drop into the runner.</summary>
        void DropMenu()
        {
            var holders = menu.Children().ToList();
            for (int i = 0; i < holders.Count; i++)
            {
                var hd = holders[i];
                // No more clicks on the way out (Skills or Back would rebuild the menu mid-turn).
                foreach (var el in hd.Query<VisualElement>().ToList()) el.pickingMode = PickingMode.Ignore;
                var from = hd.resolvedStyle.opacity;
                if (hd == pressedHolder)
                {
                    Anim.Float(0, 1, 0.22f, t =>
                    {
                        var s = 1 + 0.1f * Mathf.Sin(Mathf.Min(1, t * 1.6f) * Mathf.PI) - 0.15f * Mathf.Max(0, t - 0.5f);
                        hd.style.scale = new Scale(new Vector3(s, s, 1));
                        hd.style.opacity = from * (t < 0.45f ? 1 : 1 - (t - 0.45f) / 0.55f);
                    }, Ease.Linear).OnComplete(hd.RemoveFromHierarchy);
                    continue;
                }
                Anim.Float(from, 0, 0.16f, v => hd.style.opacity = v, Ease.Linear, i * 0.02f);
                UiMotion.SlideOut(hd, new Vector2(0, 60), 0.16f, i * 0.02f, Ease.QuadIn).OnComplete(hd.RemoveFromHierarchy);
            }
        }

        /// <summary>The HUD pieces slide off at the end of the fight (before the results).</summary>
        void HudOut()
        {
            FadeIntent(false);
            Sfx.Play("swish");
            UiMotion.SlideOut(heroHud, new Vector2(-HudOff.x, 0), 0.32f, 0.05f);
            UiMotion.SlideOut(enemyHud, new Vector2(HudOff.x, 0), 0.32f);
            UiMotion.SlideOut(bottomHud, new Vector2(0, HudOff.y), 0.3f, 0.1f);
        }

        // --- Turn playback ---

        /// <param name="use">What it was, for the play record (attack, skill:id ...).</param>
        async void Act(Func<List<BattleEvent>> action, string use = null)
        {
            if (busy) return;
            PlayLog.Before(battle);
            var turnBefore = battle.Turn;
            var events = action();
            if (events.Count == 0) return;
            // An item (Battle.ItemRest): the turn goes on, nothing ticks, the hero still acts.
            var free = events.Any(e => e.Kind == "heal" && e.Free) && !battle.IsOver && battle.Turn == turnBefore;
            PlayLog.Used(use, free);
            busy = true;
            // A new round: wet paper dries a step, frost fades (looks only). Not on a free drink: no round passed.
            if (paper != null && !free) paper.Turn();
            menuButtons = new List<MenuButton>();
            menuShown = null;
            DropMenu();
            RestoreLog();
            if (!free) FadeIntent(false);
            finishers.Clear();
            comboTagged.Clear();
            for (int i = 0; i < events.Count; i++)
            {
                if (events[i].Kind != "defeated") continue;
                for (int j = i - 1; j >= 0; j--)
                {
                    if (events[j].Kind != "hit" || Other(events[j].Source) != events[i].Side) continue;
                    finishers.Add(events[j]);
                    break;
                }
            }
            for (int i = 0; i < events.Count; i++)
            {
                await Play(events[i], i > 0 ? events[i - 1] : null, i + 1 < events.Count ? events[i + 1] : null);
                // Quit to title from the fight's menu: the rest of the turn is dropped.
                if (quitting) return;
            }
            RefreshBars();
            SyncStatuses();
            RefreshIntent();
            RefreshEscape();
            RefreshWeaponTag();

            if (battle.IsOver)
            {
                statusLooks?.Clear("player");
                statusLooks?.Clear("enemy");
                await Anim.Wait(0.25f);
                HudOut();
                await Anim.Wait(0.45f);
                Finish();
            }
            else
            {
                busy = false;
                if (free)
                {
                    // Still the hero's turn: the menu comes back without the "your turn" pop and sound.
                    PushLog("Still your turn.");
                    ShowMenu("main");
                }
                else
                {
                    FadeIntent(true);
                    ShowMenu("main", true);
                }
                PlayLog.Ready();
            }
        }

        Fighter FighterOf(string side) => side == "player" ? hero : foe;
        static float HomeX(string side) => side == "player" ? PlayerX : EnemyX;
        string NameOf(string side) => side == "player" ? "You" : monster.Name;
        static long[] ColorsOf(string element) => element != null && Db.Data.ElementColors.TryGetValue(element, out var c) ? c : Db.Data.NeutralColors;
        static string Other(string side) => side == "player" ? "enemy" : "player";

        /// <summary>Top of a figure's body and its width, for marks over the head and death effects.</summary>
        (float top, float width) BodyOf(string side)
        {
            var f = FighterOf(side);
            var h = f.Fig != null ? f.Fig.DrawnHeight * f.Base : 120;
            var w = f.Fig != null ? f.Fig.DrawnWidth * f.Base : 80;
            return (Mathf.Clamp(GroundY - h, GroundY - 300, GroundY - 120), Mathf.Min(Mathf.Max(80, w), 260));
        }

        /// <summary>Color of a status's visuals: its own tint, else its damage element's, else red or green.</summary>
        static long StatusColor(StatusDef def, string element = null)
        {
            if (def.Tint.HasValue) return def.Tint.Value;
            var el = element ?? (def.Dot?.Element != null && def.Dot.Element != "weapon" ? def.Dot.Element : null);
            if (el != null) return ColorsOf(el)[1];
            return def.Harmful ? 0xff6b6b : 0x7dff9a;
        }

        Style StyleOf(BattleEvent e)
        {
            var colors = ColorsOf(e.Element);
            if (e.Source == "enemy")
                return new Style
                {
                    Kind = e.DamageType == "magic" ? "enemy-spit" : "enemy-melee",
                    Colors = e.Element != null ? colors : new[] { 0xffffffL, monster.Look.Color, monster.Look.Accent }, Element = e.Element,
                };
            if (e.MoveId == "proc") return new Style { Kind = "proc", Colors = colors, Element = e.Element };
            var weapon = HeroWeaponKind();
            if (e.MoveId == "attack") return new Style { Kind = e.DamageType == "magic" ? "bolt" : "slash", Colors = colors, Element = e.Element, Weapon = weapon };
            var skill = Db.Skill(e.MoveId);
            if (e.DamageType == "magic") return new Style { Kind = "bolt", Colors = colors, Element = e.Element, Big = skill.Fx == "heavy", Weapon = weapon };
            return new Style { Kind = skill.Fx == "heavy" ? "heavy" : "slash", Colors = colors, Element = e.Element, Epic = skill.Epic, Weapon = weapon };
        }

        /// <summary>The kind of the hero's weapon in hand (its data, else from its damage type; fists swing like a sword).</summary>
        string HeroWeaponKind()
        {
            var w = battle.Player.Weapon;
            return w == null ? "sword" : Db.WeaponKind(w);
        }

        /// <summary>Player hits of the same skill in a row (multi-hit skills); monster moves and weapon specials stand alone.</summary>
        static bool SameMove(BattleEvent a, BattleEvent b)
        {
            if (a == null || (a.Kind != "hit" && a.Kind != "miss") || (b.Kind != "hit" && b.Kind != "miss")) return false;
            return a.Source == "player" && b.Source == "player" && a.MoveId == b.MoveId && a.MoveId != "proc";
        }

        async Task Play(BattleEvent e, BattleEvent prev, BattleEvent next)
        {
            // Paper theatre test: the card turns once round as its move starts (not waited for: timing as before).
            if (Stage3D.Current is Stage3D stage && !SameMove(prev, e) && (e.Kind == "hit" || e.Kind == "miss") && FighterOf(e.Source)?.Fig is Figure actor)
                stage.Flip(actor);
            await PlayEvent(e, new Chain { First = !SameMove(prev, e), Last = next == null || !SameMove(e, next), Finisher = finishers.Contains(e),
                Grand = finishers.Contains(e) && (monster.Boss || e.Source == "enemy") });
            // An enemy action resolves the player's guard and the boss's wind-up.
            var enemyActed = e.Kind == "windup" || ((e.Kind == "hit" || e.Kind == "miss" || e.Kind == "buff") && e.Source == "enemy");
            if (!enemyActed) return;
            if (e.Kind != "windup" && chargeAura != null)
            {
                UnityEngine.Object.Destroy(chargeAura.gameObject);
                chargeAura = null;
                chargeFlow?.Stop();
                chargeFlow = null;
                foe.Strain(0);
                Dim(0, 0.4f);
            }
            if (shield != null)
            {
                var s = shield;
                shield = null;
                hero.Pose(0, 0);
                Anim.Float(0, 1, 0.25f, t =>
                {
                    if (s == null) return;
                    s.Alpha = 1 - t;
                    s.transform.localScale = Vector3.one * (1 + 0.4f * t);
                }).OnComplete(() => { if (s != null) UnityEngine.Object.Destroy(s.gameObject); });
            }
        }

        /// <summary>
        /// Floating text over a side; `underChips` (hit and tick numbers, "FINISH!"): it stays under that side's sheet and
        /// status chips its whole life, and never starts on one still up on that side (`FreeSpot`).
        /// </summary>
        void Float(float x, float y, string text, Color color, float size, string tag = null, bool underChips = false)
        {
            if (!underChips)
            {
                Ui.FloatText(x, y, text, color, size, tag);
                return;
            }
            var side = x > Design.Width / 2;
            var ceiling = side ? enemyTextCeiling : heroTextCeiling;
            var jitter = Random.Range(-24f, 24f);
            y = Ui.FloatStartY(y, size, tag, ceiling, out _);
            var box = FreeSpot(side, ref x, ref y, jitter, text, size, tag);
            var label = Ui.FloatText(x, y, text, color, size, tag, ceiling, jitter);
            if (label != null) floating.Add((label, side, box));
        }

        /// <summary>Numbers and words floating now ("FINISH!", hits, ticks, misses): their label, side and the box they started in.</summary>
        readonly List<(Label label, bool side, Rect box)> floating = new List<(Label, bool, Rect)>();

        /// <summary>
        /// A spot where a new floating number (with its tag and sideways drift) touches none still up on its side: the
        /// wanted one, else a step sideways (right, left, further out), else a row lower. A box counts as taken while the
        /// new one would start above its bottom (the older one only rises away from anything under it). Returns the box.
        /// </summary>
        Rect FreeSpot(bool side, ref float x, ref float y, float jitter, string text, float size, string tag)
        {
            floating.RemoveAll(f => f.label.parent == null);
            const float gap = 10;
            // Letters about 0.6 of the size wide; the tag line's letters 0.55 of its half size, tilted 8 degrees.
            var half = Mathf.Max(0.3f * size * text.Length, tag == null ? 0 : 0.5f * 0.55f * Mathf.Round(size * 0.5f) * tag.Length);
            var top = tag == null ? y - 0.32f * size * 1.3f : y - size * 0.9f - Ui.TagHalf(tag, size);
            var bottom = y + 0.32f * size * 1.3f;
            // The drift takes it 0.6 of its wobble further the same way.
            var y0 = y;
            Rect BoxAt(float cx, float cy) => Rect.MinMaxRect(cx + Mathf.Min(jitter, jitter * 1.6f) - half, top + cy - y0,
                cx + Mathf.Max(jitter, jitter * 1.6f) + half, bottom + cy - y0);
            bool Free(Rect r) => !floating.Any(f => f.side == side && r.xMin < f.box.xMax + gap && r.xMax > f.box.xMin - gap && r.yMin < f.box.yMax + 4);
            var step = 2 * half + Mathf.Abs(jitter) * 0.6f + gap;
            var rowStep = bottom - top + 4;
            for (int row = 0; row < 4; row++)
            {
                foreach (var k in new[] { 0, 1, -1, 2, -2 })
                {
                    var cx = x + k * step;
                    var cy = y + row * rowStep;
                    var r = BoxAt(cx, cy);
                    if (!Free(r)) continue;
                    x = cx;
                    y = cy;
                    return r;
                }
            }
            return BoxAt(x, y);
        }

        static string RestoreText(double hp, double mp)
        {
            var parts = new List<string>();
            if (hp != 0) parts.Add($"+{JsMath.Str(hp)} HP");
            if (mp != 0) parts.Add($"+{JsMath.Str(mp)} MP");
            return parts.Count > 0 ? string.Join(", ", parts) : "No effect";
        }

        async Task PlayEvent(BattleEvent e, Chain chain)
        {
            var enemyName = monster.Name;
            switch (e.Kind)
            {
                case "hit":
                case "miss":
                {
                    comboHits = chain.First ? 0 : comboHits + 1;
                    var style = StyleOf(e);
                    var target = Other(e.Source);
                    // Skills gather power first (spells do it in their own cast); plain attacks stay quick.
                    if (e.Source == "player" && chain.First && e.MoveId != "attack" && e.MoveId != "proc" && (style.Kind == "slash" || style.Kind == "heavy"))
                        await SkillCharge(hero, style, style.Kind == "heavy");
                    await AttackAnim(e.Source, style, () =>
                    {
                        if (e.Kind == "hit") Impact(e, style, chain);
                        else Dodge(target);
                    }, chain);
                    // A drawn key pose never outlasts its move.
                    if (chain.Last && e.Source == "player") hero.SetPose(null);
                    var who = e.Source == "player" ? "You use" : $"{enemyName} uses";
                    if (e.Kind == "hit" && e.ShellLeft.HasValue && monster.Shell != null)
                    {
                        var broke = e.ShellLeft == 0;
                        Sfx.Play(broke ? "explode" : "hit");
                        if (broke)
                        {
                            Fx.Shockwave(World, EnemyX, GroundY, 0xbfe9ff, 3, 0.3f);
                            Fx.ElementBurst(World, EnemyX, GroundY - Chest, "ice", 1);
                        }
                        Float(EnemyX, TextY("enemy", GroundY - 300), broke ? $"{monster.Shell.Name} broken!" : "Cracked!", Design.Css("#bfe9ff"), broke ? 34 : 26);
                        RefreshShell();
                    }
                    var dmg = JsMath.Str(e.Damage);
                    if (e.Kind == "hit" && e.Absorbed)
                        PushLog($"{who} {e.Move}, but {(e.Source == "player" ? enemyName : "you")} absorb{(e.Source == "player" ? "s" : "")} it: +{dmg} HP!");
                    else if (e.Kind == "hit")
                    {
                        var notes = (e.Crit ? " Critical!" : "") + (e.Effect == "weak" ? " Weak spot!" : "") + (e.Payoff != null ? " Combo!" : "") + (e.Opener ? " First hit!" : "") + (e.Effect == "resisted" ? " Resisted." : "") + (e.Effect == "immune" ? " Immune!" : "");
                        PushLog(e.MoveId == "proc" ? $"{e.Move}! {dmg} damage.{notes}" : $"{who} {e.Move}: {dmg} damage.{notes}");
                    }
                    else PushLog(e.Source == "player" ? $"You use {e.Move}, but miss." : $"{enemyName} uses {e.Move}, but misses.");
                    // Combo hits follow each other quickly; the last one gets the usual pause.
                    await Anim.Wait(!chain.Last ? 0.12f : e.MoveId == "proc" ? 0.2f : 0.34f);
                    break;
                }
                case "heal":
                {
                    var x = HomeX(e.Source);
                    var f = FighterOf(e.Source);
                    var isSkill = Db.HasSkill(e.MoveId) || e.MoveId == "proc" || e.Source == "enemy";
                    long color = e.Mp > 0 && e.Hp == 0 ? 0x7ec8ff : isSkill ? 0x7dff9a : 0xff8a8a;
                    // Lifesteal and weapon specials heal right after the blow, without a wind-up.
                    var lifesteal = Db.HasSkill(e.MoveId) && Db.Skill(e.MoveId).Kind == "damage";
                    var afterHit = e.MoveId == "proc" || lifesteal;
                    if (lifesteal)
                    {
                        // Life pulled out of the target into the attacker.
                        Fx.Drain(World, new Vector2(HomeX(Other(e.Source)), GroundY - Chest), new Vector2(x, GroundY - Chest), 0xff6b8a);
                        await Anim.Wait(0.26f);
                    }
                    else if (!afterHit && isSkill)
                    {
                        Sfx.Play("charge");
                        Fx.CastCircle(World, x, GroundY, color, 280);
                        if (e.Source == "player") await ChargeOnWeapon(f, HeroWeaponKind(), color, 280);
                        else await Fx.ChargeUp(World, x + 30, GroundY - Chest, color, 280);
                    }
                    else if (!afterHit)
                    {
                        // A potion: a little hop.
                        await f.Track(Anim.Float(GroundY, GroundY - 20, 0.12f, v => f.Y = v, Ease.CubicOut, yoyo: true)).Task;
                        f.Y = GroundY;
                    }
                    Sfx.Play("heal");
                    Fx.HealSparkles(World, x, GroundY, color);
                    Fx.HealPluses(World, x, GroundY, color);
                    Fx.WhiteFlash(f.Fig, 140, color);
                    var restore = RestoreText(e.Hp, e.Mp);
                    Float(x, TextY(e.Source, GroundY - 220), restore, Palette.TextGood, 30);
                    ShowHp(e.Source, e.Hp);
                    ShowMp();
                    var user = e.Source == "player" ? "You use" : $"{enemyName} uses";
                    PushLog(afterHit ? $"{e.Move} restores {restore}." : $"{user} {e.Move}: {restore}.");
                    await Anim.Wait(afterHit ? 0.35f : 0.6f);
                    break;
                }
                case "buff":
                {
                    var x = HomeX(e.Source);
                    if (e.MoveId == "proc")
                    {
                        Float(EnemyX, TextY("enemy", GroundY - 270), $"{e.Move}!", Palette.TextGold, 26);
                        PushLog($"{e.Move}!");
                        await Anim.Wait(0.25f);
                        break;
                    }
                    var color = e.Source == "player" ? 0xffe08a : monster.Look.Accent;
                    Sfx.Play("charge");
                    Fx.CastCircle(World, x, GroundY, color, 320);
                    if (e.Source == "player") await ChargeOnWeapon(FighterOf(e.Source), HeroWeaponKind(), color, 320);
                    else await Fx.ChargeUp(World, x, GroundY - Chest, color, 320);
                    Fx.Shockwave(World, x, GroundY, color, 2.2f, 0.35f);
                    Fx.Aura(World, x, GroundY, color);
                    PushLog($"{(e.Source == "player" ? "You use" : $"{enemyName} uses")} {e.Move}.");
                    await Anim.Wait(0.2f);
                    break;
                }
                case "status" when e.Status == "thawed":
                {
                    // Thawing is quiet: just the chip and a line (the "Frozen!" float is still up).
                    SetShown(e.Target, e.Status, e.Turns);
                    RefreshStatuses();
                    PushLog($"{enemyName} thaws out: it can't be frozen again until it has acted.");
                    await Anim.Wait(0.2f);
                    break;
                }
                case "status":
                {
                    var def = Db.Status(e.Status);
                    var x = HomeX(e.Target);
                    var color = StatusColor(def);
                    var head = BodyOf(e.Target).top;
                    Float(x, TextY(e.Target, GroundY - 280), def.Name, def.Harmful ? Palette.TextBad : Palette.TextGood, 26);
                    if (def.Freeze)
                    {
                        // Frozen solid: a burst of frost instead of stars.
                        Sfx.Play("freeze");
                        Fx.StatusPuff(World, x, GroundY - Chest, color);
                    }
                    else if (def.Stun)
                    {
                        Sfx.Play("stun");
                        // The lasting stars (status looks) take over from the short burst when they are on.
                        if (statusLooks == null || !Fx.StatusLooksOn) Fx.StunStars(World, x, head - 10);
                    }
                    else
                    {
                        if (def.Harmful) Sfx.Play("debuff");
                        Fx.StatusMark(World, x, head - 20, color, !def.Harmful);
                        // Bleed opens a wound (on a monster: its own blood); other harmful statuses burst in their color.
                        if (def.Harmful && e.Target == "enemy" && e.Status == "bleed") Spill(x - 20, GroundY - Chest, 1, 0.4f);
                        else if (def.Harmful) Fx.StatusPuff(World, x, GroundY - Chest, color);
                    }
                    SetShown(e.Target, def.Id, e.Turns);
                    RefreshStatuses();
                    var target = e.Target == "player" ? "You are" : $"{enemyName} is";
                    PushLog($"{target} affected by {def.Name} for {e.Turns} turn{(e.Turns > 1 ? "s" : "")}.");
                    await Anim.Wait(0.3f);
                    break;
                }
                case "immune":
                {
                    Sfx.Play("block");
                    Float(HomeX(e.Target), TextY(e.Target, GroundY - 280), "Immune", Palette.TextDim, 26);
                    PushLog($"{NameOf(e.Target)} shrugs off {Db.Status(e.Status).Name}.");
                    await Anim.Wait(0.3f);
                    break;
                }
                case "tick":
                {
                    var def = Db.Status(e.Status);
                    var x = HomeX(e.Target);
                    var f = FighterOf(e.Target);
                    if (e.Damage > 0 || e.Heal == 0)
                    {
                        var color = e.Element != null ? Palette.ElementText(e.Element) : Palette.TextBad;
                        var tint = StatusColor(def, e.Element);
                        // Burn flickers with flames, Spores puff earth, Poison bubbles, Bleed drips.
                        if (e.Element != null && !def.Tint.HasValue) Fx.ElementBurst(World, x, GroundY - Chest, e.Element, 0.25f);
                        else if (!(e.Target == "enemy" && e.Status == "bleed")) Fx.StatusPuff(World, x, GroundY - Chest, tint);
                        Fx.HitSparks(World, x, GroundY - Chest, true, false, def.Tint.HasValue ? new[] { 0xffffffL, tint, tint } : ColorsOf(e.Element));
                        Fx.WhiteFlash(f.Fig, 100, 0xffffff, tint);
                        if (e.Target == "enemy" && e.Status == "bleed")
                        {
                            Spill(x - 20, GroundY - Chest, Random.value < 0.5f ? -1 : 1, 0.3f);
                            Sfx.Play(paper != null ? "crinkle" : "splat");
                        }
                        Sfx.Play("hit");
                        var tilt = e.Target == "player" ? -4 : 4;
                        f.Track(Anim.Float(0, tilt, 0.06f, v => f.Angle = v, Ease.CubicOut, yoyo: true)).OnComplete(() => f.Angle = 0);
                        f.Squash(0.95f, 1.04f, 0.2f);
                        UiMotion.Jolt(e.Target == "player" ? heroHud : enemyHud, 3);
                        Float(x, TextY(e.Target, GroundY - 220), JsMath.Str(e.Damage), color, 28, e.Effect != null ? EffectTags[e.Effect] : def.Name, true);
                        PushLog($"{def.Name}: {JsMath.Str(e.Damage)} damage to {(e.Target == "player" ? "you" : enemyName)}.{(e.Effect == "weak" ? " Weak spot!" : "")}");
                    }
                    else
                    {
                        Fx.HealSparkles(World, x, GroundY, 0x7dff9a);
                        Fx.HealPluses(World, x, GroundY, 0x7dff9a);
                        Float(x, TextY(e.Target, GroundY - 220), $"+{JsMath.Str(e.Heal)}", Palette.TextGood, 28, def.Name);
                        PushLog($"{def.Name}: {(e.Target == "player" ? "you heal" : $"{enemyName} heals")} {JsMath.Str(e.Heal)} HP.");
                    }
                    ShowHp(e.Target, e.Damage > 0 || e.Heal == 0 ? -e.Damage : e.Heal);
                    await Anim.Wait(0.38f);
                    break;
                }
                case "expire":
                {
                    shown[e.Target].RemoveAll(k => k.Key == e.Status);
                    RefreshStatuses();
                    break;
                }
                case "stunned":
                {
                    var f = FighterOf(e.Side);
                    // A Freeze is used up before a plain stun is shown: say which it was.
                    var frozen = shown[e.Side].Any(k => Db.Status(k.Key).Freeze);
                    Sfx.Play(frozen ? "freeze" : "stun");
                    if (!frozen) Fx.StunStars(World, HomeX(e.Side), BodyOf(e.Side).top - 10, 700);
                    Float(HomeX(e.Side), TextY(e.Side, GroundY - 280), frozen ? "Frozen!" : "Stunned!", frozen ? Design.Hex(0x9fe8ff) : Palette.TextGold, 30);
                    PushLog(e.Side == "player" ? "You are stunned and lose your turn!" : frozen ? $"{enemyName} is frozen solid!" : $"{enemyName} is stunned!");
                    shown[e.Side].RemoveAll(k => Db.Status(k.Key).Stun);
                    RefreshStatuses();
                    await f.Track(Anim.Float(0, e.Side == "player" ? -6 : 6, 0.09f, v => f.Angle = v, Ease.CubicOut, repeat: 2, yoyo: true)).Task;
                    f.Angle = 0;
                    await Anim.Wait(0.25f);
                    break;
                }
                case "defend":
                {
                    Sfx.Play("open");
                    if (shield != null) UnityEngine.Object.Destroy(shield.gameObject);
                    var s = Shapes.Create(World, PlayerX, GroundY - 110, Design.Depth(GroundY) + 10, "shield");
                    s.Circle(Design.Hex(GuardColor, 0.12f), 0, 0, 120);
                    s.StrokeEllipse(Design.Hex(GuardColor, 0.9f), 6, 0, 0, 240, 240, 48);
                    s.transform.localScale = Vector3.one * 0.2f;
                    shield = s;
                    Anim.Float(0.2f, 1, 0.22f, v => { if (s != null) s.transform.localScale = new Vector3(v, v, 1); }, Ease.BackOut);
                    // A slow shimmer while it holds.
                    Anim.Float(1, 0.75f, 0.5f, a => { if (s != null && shield == s) s.Alpha = a; }, Ease.SineInOut, 0.22f, -1, true);
                    Fx.Aura(World, PlayerX, GroundY, GuardColor);
                    hero.Pose(-3, 0.45f);
                    Float(PlayerX, GroundY - 290, e.Mp > 0 ? $"Defend  +{JsMath.Str(e.Mp)} MP" : "Defend", Palette.TextMagic, 28);
                    PushLog("You brace yourself.");
                    ShowMp();
                    await Anim.Wait(0.35f);
                    break;
                }
                case "swap":
                {
                    // A quick turn: the hero spins away, comes back holding the other weapon.
                    var p = battle.Player;
                    hero.Kill();
                    Sfx.Play("equip");
                    await hero.Track(Anim.Float(1, 0, 0.11f, v => hero.Sx = v, Ease.QuadIn)).Task;
                    UnityEngine.Object.Destroy(hero.Fig.gameObject);
                    hero.Fig = HeroFigure(PlayerX, p.Weapon, p.WeaponSigil);
                    hero.Fig.SetLight(Figure.LightOf(room));
                    hero.Fig.EnableBend();
                    hero.Base = (float)PlayerLook.Scale * StageScale;
                    hero.ReadWeapons();
                    if (p.WeaponSigil != null && heroDoll == null) Fx.SigilGlow(hero.Fig, p.WeaponSigil);
                    hero.Sx = 0;
                    hero.Apply();
                    await hero.Track(Anim.Float(0, 1, 0.14f, v => hero.Sx = v, Ease.BackOut)).Task;
                    hero.Sx = 1;
                    Idle(hero);
                    var color = e.Element != null ? ColorsOf(e.Element)[1] : 0xffffff;
                    Fx.Aura(World, PlayerX, GroundY, color);
                    if (e.Element != null) Fx.ElementBurst(World, PlayerX + 60, GroundY - Chest, e.Element, 0.4f);
                    var label = e.Effect != null ? $"{e.Weapon}  {EffectLabels[e.Effect]}" : e.Weapon;
                    Float(PlayerX, GroundY - 290, label, e.Element != null ? Palette.ElementText(e.Element) : Palette.Text, 28);
                    var how = new Dictionary<string, string>
                    {
                        ["weak"] = $" {enemyName} is weak to it!", ["resisted"] = $" {enemyName} resists it.", ["immune"] = $" {enemyName} is immune to it.",
                        ["absorb"] = $" {enemyName} absorbs it!",
                    };
                    var said = e.Effect != null ? how[e.Effect] : "";
                    PushLog($"You swap to your {e.Weapon}{(e.Element != null ? $" ({Db.Data.ElementLabels[e.Element]})" : "")}.{said}");
                    RefreshWeaponTag();
                    await Anim.Wait(0.35f);
                    break;
                }
                case "windup":
                {
                    Sfx.Play("warning");
                    PushLog(e.Text);
                    GameRoot.I.Shake(0.25f, 5);
                    Float(EnemyX, TextY("enemy", GroundY - 260), $"{e.Move}!", Palette.TextBad, 34);
                    if (chargeAura == null)
                    {
                        var aura = Props.Glow(World, EnemyX, GroundY - 120, Design.Hex(0xff3b3b, 0.5f), 8, 8, Design.Depth(GroundY) - 1);
                        chargeAura = aura;
                        Anim.Float(0, 1, 0.45f, t =>
                        {
                            if (aura == null) return;
                            var sc = Mathf.Lerp(8, 10, t) / 2;
                            aura.transform.localScale = new Vector3(sc, sc, 1);
                            aura.color = Design.Hex(0xff3b3b, Mathf.Lerp(0.5f, 0.8f, t));
                        }, Ease.Linear, 0, -1, true);
                    }
                    foe.Track(Anim.Float(EnemyX, EnemyX + 25, 0.18f, v => foe.X = v, Ease.QuadOut, yoyo: true));
                    // It sinks back and strains, shaking, while red power rises around it and gathers in its body; it
                    // holds the pose until it lets go next turn.
                    foe.Pose(-10, 0.8f);
                    foe.Strain(2.4f);
                    Dim(0.22f, 0.3f);
                    Sfx.Play("charge");
                    Fx.Dust(World, EnemyX - 60, GroundY, 4, Design.Depth(GroundY) + 1);
                    Fx.Dust(World, EnemyX + 60, GroundY, 4, Design.Depth(GroundY) + 1);
                    var body = BodyOf("enemy");
                    if (chargeFlow == null)
                        chargeFlow = Fx.Stream(World, EnemyX, GroundY, Fx.Tex.Soft, new Fx.Emit
                        {
                            Zone = new Rect(-body.width / 2, -12, body.width, 24),
                            SpeedY = Fx.Val.Rand(-300, -140),
                            SpeedX = Fx.Val.Rand(-20, 20),
                            Scale = Fx.Val.Life(1.6f, 0.2f),
                            Alpha = Fx.Val.Life(0.9f, 0),
                            Lifespan = 800,
                            Tints = new[] { 0xff2a2aL, 0xff6a3a, 0xc81e1e },
                            Frequency = 22,
                        });
                    await Fx.ChargeUp(World, EnemyX - 20, (body.top + GroundY) / 2, 0xff3b3b, 520);
                    Fx.Glint(World, EnemyX - 20, (body.top + GroundY) / 2, 0xffd0c0, 2.2f);
                    Sfx.Play("glint");
                    await Anim.Wait(0.25f);
                    break;
                }
                case "enrage":
                {
                    Sfx.Play("warning");
                    GameRoot.I.Flash(0.2f, new Color(140 / 255f, 0, 0));
                    Float(EnemyX, TextY("enemy", GroundY - 290), $"Enraged! +{Math.Round(e.Bonus * 100)}% damage", Palette.TextBad, 30);
                    PushLog($"The fight drags on: {enemyName} is enraged (+{Math.Round(e.Bonus * 100)}% damage).");
                    RefreshIntent();
                    await Anim.Wait(0.5f);
                    break;
                }
                case "rage":
                {
                    Float(PlayerX + 70, GroundY - 170, $"Rage +{JsMath.Str(e.Mp)} MP", Palette.TextMagic, 22);
                    ShowMp();
                    break;
                }
                case "boon" when e.Boon == "weaponMp":
                {
                    // A staff's or wand's Attack landed: its MP back, small on the hero like Rage's.
                    Float(PlayerX + 70, GroundY - 170, $"+{JsMath.Str(e.Mp)} MP", Palette.TextMagic, 22);
                    PushLog($"Your {battle.Player.Weapon?.Name ?? "weapon"}: +{JsMath.Str(e.Mp)} MP.");
                    ShowMp();
                    break;
                }
                case "boon":
                {
                    // A boon's own gain (a COMBO hit gives MP back), shown like Rage's, under the name of where it comes from: the perk
                    // (Momentum), the worn piece (Echo Pendant), or just COMBO when both (or more than one) give it.
                    var sources = battle.Player.Data.Perks.Select(Db.Perk).Where(pk => pk.Boon.Kind == e.Boon).Select(pk => pk.Name)
                        .Concat(battle.Player.WornPieces.Where(w => w.def.IsAccessory && w.def.Boons != null && w.def.Boons.Any(bn => bn.Kind == e.Boon)).Select(w => w.def.Name))
                        .ToList();
                    var perkName = sources.Count == 1 ? sources[0] : "COMBO";
                    Float(PlayerX + 70, GroundY - 170, $"{perkName} +{JsMath.Str(e.Mp)} MP", Palette.TextMagic, 22);
                    PushLog($"Combo: +{JsMath.Str(e.Mp)} MP.");
                    ShowMp();
                    break;
                }
                case "phase":
                {
                    // The battle already holds the new form; catch the screen's copy up and show it off.
                    monster = battle.Enemy.Def;
                    var colors = ColorsOf(e.Element);
                    Sfx.Play("warning");
                    GameRoot.I.Flash(0.35f, Design.Hex(colors[1]));
                    GameRoot.I.Shake(0.3f, 9);
                    Fx.Shockwave(World, EnemyX, GroundY, colors[1], 4, 0.4f);
                    Fx.Explosion(World, EnemyX, GroundY - Chest, colors);
                    Fx.ElementBurst(World, EnemyX, GroundY - Chest, e.Element, 1);
                    foe.Fig.SetTint(Design.Hex(colors[1]));
                    Float(EnemyX, TextY("enemy", GroundY - 290), $"{Db.Data.ElementLabels[e.Element]} form!", Palette.ElementText(e.Element), 40);
                    PushLog(e.Text);
                    DrawAffinities();
                    RefreshIntent();
                    RefreshWeaponTag();
                    await Anim.Wait(1.1f);
                    break;
                }
                case "shell":
                {
                    shellRegrew = true;
                    Sfx.Play("warning");
                    Fx.Shockwave(World, EnemyX, GroundY, 0xbfe9ff, 4, 0.35f);
                    Float(EnemyX, TextY("enemy", GroundY - 290), $"{monster.Shell?.Name ?? "Shell"} grows back!", Design.Css("#bfe9ff"), 32);
                    PushLog(e.Text);
                    RefreshShell();
                    await Anim.Wait(0.9f);
                    break;
                }
                case "flee":
                {
                    var f = hero;
                    if (e.Success)
                    {
                        PushLog("You got away safely.");
                        Sfx.Play("miss");
                        f.Kill();
                        f.Facing = -1;
                        for (int i = 0; i < 4; i++) Anim.After(i * 0.09f, () => Fx.Dust(World, f.X, GroundY, 3, Design.Depth(GroundY) + 1));
                        await f.Track(Anim.Float(f.X, -200, 0.52f, v => f.X = v, Ease.CubicIn)).Task;
                    }
                    else
                    {
                        PushLog("You couldn't get away!");
                        f.Facing = -1;
                        await f.Track(Anim.Float(PlayerX, PlayerX - 60, 0.18f, v => f.X = v, Ease.QuadOut)).Task;
                        f.Facing = 1;
                        Fx.Dust(World, f.X, GroundY, 5, Design.Depth(GroundY) + 1);
                        await f.Track(Anim.Float(PlayerX - 60, PlayerX, 0.22f, v => f.X = v, Ease.BackOut)).Task;
                    }
                    break;
                }
                case "escape":
                {
                    var f = foe;
                    f.Kill();
                    PushLog($"{enemyName} darts away with its gold!");
                    Sfx.Play("miss");
                    Float(EnemyX, TextY("enemy", GroundY - 260), "Got away!", LuckyText, 34);
                    Fx.HealSparkles(World, f.X, GroundY, 0xffe066);
                    await f.Track(Anim.Float(GroundY, GroundY - 60, 0.16f, v => f.Y = v, Ease.QuadOut, yoyo: true)).Task;
                    f.Y = GroundY;
                    for (int i = 0; i < 4; i++) Anim.After(i * 0.08f, () => Fx.Dust(World, f.X, GroundY, 3, Design.Depth(GroundY) + 1));
                    await f.Track(Anim.Float(f.X, Design.Width + 220, 0.48f, v => f.X = v, Ease.CubicIn)).Task;
                    break;
                }
                case "defeated":
                {
                    var f = FighterOf(e.Side);
                    statusLooks?.Clear(e.Side);
                    f.Kill();
                    recoil = null;
                    if (e.Side == "enemy")
                    {
                        var m = monster;
                        var body = BodyOf("enemy");
                        var colors = m.Element != null ? ColorsOf(m.Element) : new[] { 0xffffffL, m.Look.Color, m.Look.Accent };
                        PushLog($"{enemyName} is defeated!");
                        Fx.HitStop(m.Boss ? 260 : 90);
                        Fx.WhiteFlash(f.Fig, 140);
                        var bend = f.Fig.Bend;
                        if (bend != null)
                        {
                            bend.Idle = false;
                            bend.Hurt = 0;
                        }
                        var blood = MonsterBlood;
                        var kind = blood?.Kind ?? "liquid";
                        var gold = battle.Rewards?.Gold ?? 0;
                        // Rocked back off balance by the blow.
                        f.Pose(-22, 0.25f);
                        var fromX = f.X;
                        await f.Track(Anim.Float(0, 1, 0.22f, t =>
                        {
                            f.X = Mathf.Lerp(fromX, EnemyX + 40, t);
                            f.Angle = 8 * t;
                        }, Ease.QuadOut)).Task;
                        if (m.Boss)
                        {
                            // A boss goes down in a chain of blasts, shaking, spilling with each.
                            f.Strain(3);
                            for (int i = 0; i < 3; i++)
                            {
                                var bx = EnemyX + Random.Range(-body.width / 2, body.width / 2);
                                var by = Random.Range(body.top + 20, GroundY - 40);
                                Fx.Explosion(World, bx, by, colors);
                                Spill(bx, by, Random.value < 0.5f ? -1 : 1, 1.2f);
                                Fx.WhiteFlash(f.Fig, 90);
                                Sfx.Play("explode");
                                GameRoot.I.Shake(0.12f, 7);
                                await Anim.Wait(0.2f);
                            }
                            f.Strain(0);
                            GameRoot.I.Flash(0.26f, Color.white);
                            Fx.Shockwave(World, EnemyX, GroundY, colors[1], 5, 0.3f);
                        }
                        // The camera eases back out so the whole fall shows.
                        ViewOut(0.5f);
                        if (paper != null) await PaperFold(f, colors, gold);
                        else if (kind == "chips") await Shatter(f, body, blood, colors, gold);
                        else if (kind == "wisps") await FadeAway(f, body, blood, colors, gold);
                        else if (m.Look.Shape == "humanoid") await Topple(f, blood, colors, gold);
                        else await Slump(f, body, blood, colors, gold);
                    }
                    else
                    {
                        PushLog("You collapse...");
                        Sfx.Play("defeat");
                        GameRoot.I.Flash(0.3f, new Color(160 / 255f, 0, 0));
                        GameRoot.I.Shake(0.25f, 8);
                        if (heroDoll != null)
                        {
                            // The paper hero falls in its own move (no tilt of the whole picture), fading a little; the
                            // defeat keeps its 0.6 s, the fall plays on to its end by itself.
                            heroDoll.Play("die");
                            recoil?.Stop();
                            f.Angle = 0;
                            await f.Track(Anim.Float(0, 1, 0.6f, t => f.Fig.SetAlpha(1 - 0.5f * t), Ease.QuadOut)).Task;
                        }
                        else
                            await f.Track(Anim.Float(0, 1, 0.6f, t =>
                            {
                                f.Angle = -80 * t;
                                f.Fig.SetAlpha(1 - 0.5f * t);
                            }, Ease.BounceOut)).Task;
                        ViewOut();
                    }
                    break;
                }
            }
        }

        /// <summary>
        /// Turn the weapons a figure holds through `steps` one after another: each to an offset from rest (+ = back,
        /// - = forward) over its seconds with its ease. A new call cuts the last one short.
        /// </summary>
        static void Turns(Fighter f, params (float to, float seconds, Ease ease)[] steps)
        {
            foreach (var t in f.WeaponTweens) t.Stop();
            f.WeaponTweens.Clear();
            void Run(int i)
            {
                if (i >= steps.Length || f.Fig == null) return;
                var (to, seconds, ease) = steps[i];
                var from = f.WeaponTurn;
                var h = Anim.Float(0, 1, Mathf.Max(0.001f, seconds), t =>
                {
                    f.WeaponTurn = Mathf.LerpUnclamped(from, to, t);
                    f.ApplyWeapons();
                }, ease);
                h.OnComplete(() => Run(i + 1));
                f.WeaponTweens.Add(h);
            }
            Run(0);
        }

        /// <summary>Cock the weapons a figure holds back (if its art shows them) `back` degrees, ready to swing.</summary>
        static void Cock(Fighter f, float seconds, float back = 40) => Turns(f, (back, seconds, Ease.CubicOut));

        /// <summary>Swing the weapons a figure holds through the target and settle back.</summary>
        static void Swing(Fighter f, bool big = false) =>
            Turns(f, (big ? -110 : -80, big ? 0.11f : 0.08f, Ease.QuadIn), (0, big ? 0.22f : 0.16f, Ease.QuadOut));

        /// <summary>How a weapon kind swings in the hero's hands: the four beats' timing and the weapon's arc.</summary>
        sealed class Blow
        {
            /// <summary>Anticipation (s), its held beat (s), how big (0-1), how far the weapon is cocked back (degrees).</summary>
            public float Antic, Hold, Power, Back;
            /// <summary>Where the swing ends (degrees, - = forward) and how slowly it goes back after.</summary>
            public float Through, SwingOut;
            /// <summary>The lunge: its time, its hop, how much closer than usual it stops (px).</summary>
            public float Lunge, Hop, Closer;
            /// <summary>Follow-through: how far it carries on past (px) and how long it stays down; then the recovery (s).</summary>
            public float Follow, FollowHold, Recover;
            /// <summary>How far into the lunge the swing starts (0-1), so it lands as the body arrives.</summary>
            public float SwingAt = 0.6f;
        }

        static readonly Dictionary<string, Blow> Blows = new Dictionary<string, Blow>
        {
            // A wide arc: cocked behind the head, through and past.
            ["sword"] = new Blow { Antic = 0.14f, Hold = 0.04f, Power = 0.4f, Back = 75, Through = -110, SwingOut = 0.22f, Lunge = 0.11f, Hop = 14, Follow = 22, Recover = 0.3f },
            // An overhead chop: raised high, brought straight down, held low a beat.
            ["axe"] = new Blow { Antic = 0.2f, Hold = 0.06f, Power = 0.8f, Back = 80, Through = -95, SwingOut = 0.3f, Lunge = 0.12f, Hop = 20, Follow = 14, FollowHold = 0.12f, Recover = 0.32f, SwingAt = 0.45f },
            // The heaviest: a long raise behind the head, a jump in, a slam into the ground.
            ["hammer"] = new Blow { Antic = 0.26f, Hold = 0.09f, Power = 1, Back = 85, Through = -100, SwingOut = 0.36f, Lunge = 0.16f, Hop = 34, Follow = 8, FollowHold = 0.18f, Recover = 0.36f, SwingAt = 0.4f },
            // Quick: a short pull back, a dash in close and a straight stab.
            ["dagger"] = new Blow { Antic = 0.08f, Hold = 0.02f, Power = 0.25f, Back = 25, Through = -90, SwingOut = 0.16f, Lunge = 0.09f, Hop = 6, Closer = 34, Follow = 12, Recover = 0.22f, SwingAt = 0.7f },
            // A staff in a melee blow: an overhead bonk, slower than a sword.
            ["staff"] = new Blow { Antic = 0.18f, Hold = 0.05f, Power = 0.6f, Back = 100, Through = -80, SwingOut = 0.26f, Lunge = 0.12f, Hop = 16, Follow = 16, FollowHold = 0.06f, Recover = 0.3f, SwingAt = 0.5f },
            // A wand in a melee blow: a quick jab.
            ["wand"] = new Blow { Antic = 0.1f, Hold = 0.03f, Power = 0.3f, Back = 40, Through = -70, SwingOut = 0.18f, Lunge = 0.1f, Hop = 8, Closer = 20, Follow = 12, Recover = 0.24f, SwingAt = 0.65f },
        };

        static Blow BlowOf(string kind) => kind != null && Blows.TryGetValue(kind, out var b) ? b : Blows["sword"];

        /// <summary>
        /// The hero's blow with the weapon in hand, in the four beats, shaped by its kind: anticipation (cocked back by its
        /// own amount, held), the lunge (the swing starts on the way in, so it lands as the body arrives), contact, follow-
        /// through (held down a beat by the heavy ones; an axe or hammer hits the ground), recovery.
        /// </summary>
        async Task WeaponBlow(Fighter f, string source, int dir, float home, Vector2 target, long trail, Action onContact, Chain chain, string kind)
        {
            var b = BlowOf(kind);
            var reach = target.x - (170 * StageScale - b.Closer) * dir;
            // Drawn key poses for this weapon kind (wind-up, lunge step, strike), when the hero has them: the arms and
            // legs move between them, the bend and the weapon's turn add the in-between motion. A kind without a usable
            // wind-up picture winds up in its ready stance.
            var posed = PoseOf(f, kind, "strike") != null;
            if (chain.Grand)
            {
                // The last blow: the scene darkens and the camera leans in as it winds up, a glint, then it strikes.
                Dim(0.35f, 0.18f);
                ViewIn((home + target.x) / 2, GroundY - 150, 1.08f, 0.2f);
            }
            if (posed && PoseOf(f, kind, "wind") is string wind) SwapPose(f, source, wind);
            // The paper hero raises the sword over the wind-up, holds it, strikes over the lunge and lands it on contact.
            var doll = Doll(f);
            doll?.Wind("attack", b.Antic + (chain.Grand ? 0.06f : 0));
            await Anticipate(f, dir, b.Antic + (chain.Grand ? 0.06f : 0), b.Hold + (chain.Grand ? 0.06f : 0), chain.Grand ? 1 : b.Power, posed,
                posed ? 14 : b.Back);
            if (chain.Grand)
            {
                var tip = BladeTip(f);
                if (tip.HasValue) Fx.Glint(World, tip.Value.x, tip.Value.y, 0xffffff, 2);
                Sfx.Play("glint");
            }
            var stepPose = posed ? PoseOf(f, kind, "step") : null;
            doll?.Strike(b.Lunge);
            var lunge = Lunge(f, source, dir, reach, b.Lunge, stepPose == "leap" ? Mathf.Max(b.Hop, 60) : b.Hop, trail);
            if (stepPose != null) Anim.After(b.Lunge * 0.15f, () => SwapPose(f, source, stepPose));
            // The swing ends right at contact, so the freeze on impact holds the blow at its extreme. With drawn poses
            // the strike pose is the swing; the weapon only snaps a little further through and settles.
            if (!posed)
                Anim.After(b.Lunge * b.SwingAt, () => Turns(f, (b.Through, b.Lunge * (1 - b.SwingAt), Ease.QuadIn), (b.Through, 0.06f + b.FollowHold, Ease.Linear),
                    (0, b.SwingOut, Ease.QuadOut)));
            await lunge;
            if (posed)
            {
                SwapPose(f, source, PoseOf(f, kind, "strike"));
                Turns(f, (-16, 0.05f, Ease.QuadOut), (-16, 0.06f + b.FollowHold, Ease.Linear), (0, b.SwingOut, Ease.QuadOut));
            }
            Fx.Dust(World, reach, GroundY, 3, Design.Depth(GroundY) + 1);
            Sfx.Play("slash");
            if (kind == "hammer" || kind == "axe")
            {
                // Down into the ground in front: a ring of dust across it and a thud.
                var at = reach + 110 * StageScale * dir;
                Fx.Shockwave(World, at, GroundY, 0xd9c8a9, kind == "hammer" ? 3.4f : 2.4f, 0.28f);
                Fx.Dust(World, at, GroundY, kind == "hammer" ? 10 : 6, Design.Depth(GroundY) + 1);
                GameRoot.I.Kick(2 * dir, kind == "hammer" ? 9 : 6);
                Sfx.Play("thud");
            }
            doll?.Impact();
            onContact();
            doll?.Recover(0.09f + b.FollowHold + (chain.Last ? b.Recover : 0.05f));
            await FollowThrough(f, dir, b.Follow, 0.09f);
            if (b.FollowHold > 0) await Anim.Wait(b.FollowHold);
            if (posed && chain.Last) await Anim.Wait(0.08f);
            if (chain.Last)
            {
                if (posed) SwapPose(f, source, null);
                await Recover(f, home, b.Recover);
            }
        }

        /// <summary>Stand-ins for a weapon kind's beats it has no drawn pose of (the hammer jumps in like the epic leap).</summary>
        static readonly Dictionary<string, string> PoseStandIns = new Dictionary<string, string> { ["hammer_step"] = "leap" };

        /// <summary>The hero's drawn key pose for a weapon kind's beat ("wind", "step", "strike"), or null without one.</summary>
        static string PoseOf(Fighter f, string kind, string beat)
        {
            if (f?.Fig == null || kind == null) return null;
            var name = kind + "_" + beat;
            if (f.Fig.HasPose(name)) return name;
            return PoseStandIns.TryGetValue(name, out var stand) && f.Fig.HasPose(stand) ? stand : null;
        }

        /// <summary>
        /// Swap to a drawn key pose (null: standing). The pose it leaves stays a moment as a fading afterimage, so the
        /// jump between two drawings reads as fast motion instead of a cut.
        /// </summary>
        void SwapPose(Fighter f, string side, string pose)
        {
            if (f?.Fig == null || f.Fig.PoseName == pose) return;
            Ghost(side, 0xffffff, 0.28f, 110);
            f.SetPose(pose);
        }

        /// <summary>Close the camera in on (x, y) at `zoom`, kept inside the picture (no black edges past the backdrop).</summary>
        static Anim.Handle ViewIn(float x, float y, float zoom, float seconds, Ease ease = Ease.QuadOut)
        {
            float halfW = Design.Width / 2f / zoom, halfH = Design.Height / 2f / zoom;
            return GameRoot.I.View(Mathf.Clamp(x, halfW, Design.Width - halfW), Mathf.Clamp(y, halfH, Design.Height - halfH), zoom, seconds, ease);
        }

        static void ViewOut(float seconds = 0.45f) => GameRoot.I.View(Design.Width / 2, Design.Height / 2, 1, seconds, Ease.CubicInOut);

        // --- Monster deaths ---

        /// <summary>A body hitting the ground along `length` px centered at x: a thud, a shake and dust along it.</summary>
        void BodyLands(float x, float length)
        {
            Sfx.Play("thud");
            GameRoot.I.Shake(0.16f, 7);
            for (int i = 0; i < 5; i++) Fx.Dust(World, x - length / 2 + length * i / 4f, GroundY + 4, 4, Design.Depth(GroundY) + 1);
        }

        /// <summary>The remains go up in smoke and motes over `w` x `h` px centered at x, the gold flies to the counter, and the body fades.</summary>
        async Task Vanish(Fighter f, float x, float w, float h, long[] colors, double gold, float fade = 0.4f)
        {
            Fx.DeathPoof(World, x, GroundY - h / 2, monster.Look.Color);
            Fx.Dissolve(World, x, GroundY, w, h, colors);
            Sfx.Play("explode");
            _ = Fx.CoinShower(World, new Vector2(x, GroundY - 100), new Vector2(60, 40), (int)Math.Ceiling(gold / 2), () => Sfx.Play("coin"));
            await f.Track(Anim.Float(0, 1, fade, t => f.Fig.SetAlpha(1 - t), Ease.CubicIn)).Task;
        }

        /// <summary>Upright monsters: the knees give, it pitches forward onto its face, bounces once, and a pool spreads under it.</summary>
        async Task Topple(Fighter f, Blood blood, long[] colors, double gold)
        {
            f.Pose(12, 1);
            await Anim.Wait(0.16f);
            var length = Mathf.Min(f.Fig.DrawnHeight * f.Base * 0.92f, 400);
            var from = f.Angle;
            Sfx.Play("whoosh");
            await f.Track(Anim.Float(0, 1, 0.42f, t => f.Angle = Mathf.LerpUnclamped(from, -84, t), Ease.CubicIn)).Task;
            var mid = f.X - length / 2;
            BodyLands(mid, length);
            f.Track(Anim.Float(-84, -77, 0.09f, v => f.Angle = v, Ease.QuadOut, yoyo: true));
            Fx.Pool(World, f.X - length * 0.45f, GroundY + 4, length * 0.85f, blood, GroundOrder);
            await Anim.Wait(0.6f);
            await Vanish(f, mid, length, 70, colors, gold);
        }

        /// <summary>Beasts, blobs and chests: it sags flat, head down, and a pool spreads under it.</summary>
        async Task Slump(Fighter f, (float top, float width) body, Blood blood, long[] colors, double gold)
        {
            f.Pose(26, 1);
            await f.Track(Anim.Float(0, 1, 0.34f, t =>
            {
                f.Angle = Mathf.LerpUnclamped(8, -5, t);
                f.Sy = 1 - 0.24f * t;
                f.Sx = 1 + 0.08f * t;
            }, Ease.BounceOut)).Task;
            BodyLands(f.X, body.width);
            Fx.Pool(World, f.X - 10, GroundY + 6, body.width, blood, GroundOrder);
            await Anim.Wait(0.6f);
            await Vanish(f, f.X, body.width * 0.8f, (GroundY - body.top) * 0.6f, colors, gold);
        }

        /// <summary>Paper monsters: it folds up along the fight's creases and drops as a packet.</summary>
        async Task PaperFold(Fighter f, long[] colors, double gold)
        {
            await paper.Fold(GroundY, (x, width) =>
            {
                Sfx.Play("thud");
                GameRoot.I.Shake(0.1f, 4);
                for (int i = 0; i < 3; i++) Fx.Dust(World, x - width / 2 + width * i / 2f, GroundY + 4, 3, Design.Depth(GroundY) + 1);
                Fx.PaperScraps(World, x - width / 4, GroundY - 24, -1, 0.5f, GroundY, GroundOrder);
                Fx.PaperScraps(World, x + width / 4, GroundY - 24, 1, 0.5f, GroundY, GroundOrder);
            });
            await Anim.Wait(0.04f);
            var (mid, w, h) = paper.Packet();
            // It goes in a puff of paper: cream dust and bits of its paper and red scraps, not its blood.
            Fx.DeathPoof(World, mid.x, mid.y, 0xe9e0c9);
            Fx.Dissolve(World, mid.x, GroundY, Mathf.Max(60, w), Mathf.Max(40, h), new long[] { 0xefe7d2, 0xd9ceb3, 0xc8372d, 0xe0483a });
            Sfx.Play("explode");
            _ = Fx.CoinShower(World, new Vector2(mid.x, GroundY - 100), new Vector2(60, 40), (int)Math.Ceiling(gold / 2), () => Sfx.Play("coin"));
            var folded = paper;
            await f.Track(Anim.Float(0, 1, 0.3f, t =>
            {
                f.Fig.SetAlpha(1 - t);
                folded.SetAlpha(1 - t);
            }, Ease.CubicIn)).Task;
        }

        /// <summary>Stone, bark, shell and wood: it shakes, cracks white, and bursts into bits.</summary>
        async Task Shatter(Fighter f, (float top, float width) body, Blood blood, long[] colors, double gold)
        {
            // Cracks of light: a few quick flashes while it shakes.
            f.Strain(4);
            Sfx.Play("quake");
            for (int i = 0; i < 3; i++)
            {
                Fx.WhiteFlash(f.Fig, 60, 0xffffff);
                await Anim.Wait(0.13f);
            }
            f.Strain(0);
            for (int i = 0; i < 4; i++)
                Fx.Bleed(World, f.X + Random.Range(-body.width / 2, body.width / 2), Random.Range(body.top + 20, GroundY - 30), i % 2 == 0 ? -1 : 1, blood, 2,
                    GroundY, GroundOrder);
            Fx.Shockwave(World, f.X, GroundY, blood?.Color ?? 0xffffff, 4, 0.3f);
            GameRoot.I.Shake(0.18f, 8);
            Sfx.Play("thud");
            f.Track(Anim.Float(0, 1, 0.18f, t =>
            {
                f.Sx = 1 + 0.3f * t;
                f.Sy = 1 - 0.5f * t;
            }, Ease.QuadOut));
            await Vanish(f, f.X, body.width * 0.8f, GroundY - body.top, colors, gold, 0.18f);
        }

        /// <summary>Spirits: it shudders and rises, its essence pouring off in bursts, and thins away.</summary>
        async Task FadeAway(Fighter f, (float top, float width) body, Blood blood, long[] colors, double gold)
        {
            f.Strain(2);
            f.Pose(-12, 0);
            Sfx.Play("void");
            for (int i = 0; i < 3; i++)
                Anim.After(i * 0.18f, () => Fx.Bleed(World, f.X + Random.Range(-body.width / 3, body.width / 3), Random.Range(body.top + 20, GroundY - 40),
                    Random.value < 0.5f ? -1 : 1, blood, 1.6f, GroundY, GroundOrder));
            await f.Track(Anim.Float(0, 1, 0.6f, t =>
            {
                f.Y = GroundY - 50 * t;
                f.Sx = 1 - 0.3f * t;
                f.Sy = 1 + 0.2f * t;
            }, Ease.QuadIn)).Task;
            f.Strain(0);
            await Vanish(f, f.X, body.width * 0.8f, GroundY - body.top, colors, gold, 0.3f);
        }

        /// <summary>Where a fighter's weapon hand is (design px), or in front of its chest when it holds nothing drawn.</summary>
        static Vector2 HandPoint(Fighter f, int dir)
        {
            if (f.Fig != null && f.Fig.Weapons.Count > 0 && f.Fig.Weapons[0] != null) return Design.FromWorld(f.Fig.Weapons[0].position);
            return new Vector2(f.X + 50 * dir, GroundY - Chest - 10);
        }

        /// <summary>Where a held weapon's tip is (design px): up its blade from the hand. Null without one.</summary>
        static Vector2? BladeTip(Fighter f)
        {
            if (f.Fig == null || f.Fig.Weapons.Count == 0 || f.Fig.Weapons[0] == null) return null;
            var pivot = f.Fig.Weapons[0];
            var reach = f.Fig.DrawnHeight * f.Base * 0.38f / Design.PixelsPerUnit;
            return Design.FromWorld(pivot.position + pivot.up * reach);
        }

        /// <summary>
        /// Where the hero's weapon is now (design px): its grip and its far end (a blade's tip, a staff's head). The paper
        /// hero from his pose, today's hero from the weapon drawn in his hand. False with none drawn.
        /// </summary>
        bool WeaponEnds(Fighter f, out Vector2 grip, out Vector2 tip)
        {
            grip = tip = default;
            if (f == null || f.Fig == null) return false;
            var doll = Doll(f);
            if (doll != null) return f.Fig.Body != null && doll.WeaponEnds(f.Fig.Body.transform, out grip, out tip);
            var t = BladeTip(f);
            if (t == null) return false;
            grip = HandPoint(f, f.Facing);
            tip = t.Value;
            return true;
        }

        /// <summary>
        /// Where a skill gathers on a fighter, read again every frame as it moves: a staff's or wand's head; a blade's
        /// handle, the light running down to it from `from`, the tip; the weapon hand when it is empty. Monsters: in front
        /// of the chest, as before.
        /// </summary>
        (Func<Vector2> at, Func<Vector2> from) FocusOf(Fighter f, string weapon)
        {
            if (f == null) return (() => new Vector2(HomeX("player") + 50, GroundY - Chest - 10), null);
            Func<Vector2> chest = () => new Vector2(f.X + 50 * f.Facing, GroundY - Chest - 10);
            if (f != hero) return (chest, null);
            Func<Vector2> hand = () =>
            {
                var doll = Doll(f);
                if (doll != null && f.Fig != null && f.Fig.Body != null && doll.HandAt(f.Fig.Body.transform, out var h)) return h;
                return HandPoint(f, f.Facing);
            };
            if (!WeaponEnds(f, out _, out _)) return (hand, null);
            Func<Vector2> grip = () => WeaponEnds(f, out var g, out _) ? g : hand();
            Func<Vector2> tip = () => WeaponEnds(f, out _, out var t) ? t : hand();
            if (weapon == "staff" || weapon == "wand") return (tip, null);
            if (weapon == "bow") return (grip, null);
            return (grip, tip);
        }

        /// <summary>The charge of a skill on its weapon (see FocusOf); in front of the chest, as before, if that fails.</summary>
        Task ChargeOnWeapon(Fighter f, string weapon, long color, float ms)
        {
            try
            {
                var (at, from) = FocusOf(f, weapon);
                return Fx.ChargeOn(World, at, color, ms, from);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("drakepg: the charge on the weapon failed, at the chest instead: " + ex.Message);
                return Fx.ChargeUp(World, f.X + 50 * f.Facing, GroundY - Chest - 10, color, ms);
            }
        }

        /// <summary>Where the hero's spell leaves from: the weapon's head (a staff's, a wand's, a blade's tip), else the hand.</summary>
        Vector2 SpellStart(Fighter f)
        {
            try
            {
                return FocusOf(f, "staff").at();
            }
            catch (Exception ex)
            {
                Debug.LogWarning("drakepg: the spell's start on the weapon failed, at the chest instead: " + ex.Message);
                return new Vector2(f.X + 50 * f.Facing, GroundY - Chest - 10);
            }
        }

        /// <summary>
        /// A skill gathering power before the blow: the hero sinks into a crouch and strains (shaking), the weapon
        /// cocks, power in the skill's color gathers to the weapon hand over a glow on the ground, and a glint runs to the
        /// tip as it peaks.
        /// </summary>
        async Task SkillCharge(Fighter f, Style style, bool heavy)
        {
            var dir = f == hero ? 1 : -1;
            long color = style.Element != null ? style.Colors[1] : 0xffe08a;
            Sfx.Play("charge");
            Dim(0.25f, 0.15f);
            // Top skills: the hero drops into a drawn power stance (the bend only adds the strain on top).
            var posed = style.Epic && f.SetPose("charge");
            // Other skills: the weapon kind's drawn wind-up pose, when the hero has it.
            var kindWind = !posed && f == hero ? PoseOf(f, style.Weapon, "wind") : null;
            if (kindWind != null)
            {
                SwapPose(f, "player", kindWind);
                posed = true;
            }
            if (posed) f.Squash(1.1f, 0.9f, 0.24f);
            // The paper hero raises the sword and holds it through the charge; the blow strikes from there.
            Doll(f)?.Wind("attack", 0.2f);
            f.Pose(posed ? -3 : -7, posed ? 0.15f : heavy ? 0.9f : 0.6f);
            f.Strain(heavy ? 2.2f : 1.4f);
            Cock(f, 0.2f, posed ? 10 : 40);
            Fx.CastCircle(World, f.X, GroundY, color, heavy ? 520 : 380);
            Fx.Dust(World, f.X - 50, GroundY, 3, Design.Depth(GroundY) + 1);
            Fx.Dust(World, f.X + 50, GroundY, 3, Design.Depth(GroundY) + 1);
            await ChargeOnWeapon(f, style.Weapon, color, heavy ? 520 : 380);
            f.Strain(0);
            var tip = WeaponEnds(f, out _, out var end) ? end : BladeTip(f) ?? HandPoint(f, dir);
            Fx.Glint(World, tip.x, tip.y, 0xffffff, heavy ? 2.2f : 1.7f);
            Sfx.Play("glint");
            Dim(0, 0.35f);
        }

        // --- A blow in four beats (Disney's principles): anticipation, action, follow-through, recovery ---

        /// <summary>
        /// Anticipation: ease back into a coiled pose (weight back and down, leaning away, the weapon cocked far back;
        /// slow into it), then hold a beat with the muscles straining so the eye reads what's coming. `power` 0-1 is how
        /// big the coming blow is: deeper, further back, longer. `drawn`: the figure is in a drawn key pose that already
        /// crouches, so the bend only leans it back.
        /// </summary>
        static async Task Anticipate(Fighter f, int dir, float seconds, float hold, float power, bool drawn = false, float back = -1)
        {
            Cock(f, seconds, back >= 0 ? back : 40 + 30 * power);
            f.Shape(1.06f + 0.07f * power, 0.94f - 0.07f * power, seconds, Ease.CubicOut);
            f.Pose(-(7 + 7 * power), drawn ? 0.1f : 0.45f + 0.5f * power);
            var fromX = f.X;
            var toX = f.X - (20 + 18 * power) * dir;
            var toA = -(6 + 6 * power) * dir;
            await f.Track(Anim.Float(0, 1, seconds, t =>
            {
                f.X = Mathf.Lerp(fromX, toX, t);
                f.Angle = toA * t;
            }, Ease.CubicOut)).Task;
            if (hold <= 0) return;
            f.Strain(0.8f + power);
            await Anim.Wait(hold);
            f.Strain(0);
        }

        /// <summary>
        /// The action: a push-off, then fast in (accelerating) to `to` on a low arc, stretched long along the motion and
        /// leaning in, with afterimages and speed lines behind.
        /// </summary>
        Task Lunge(Fighter f, string side, int dir, float to, float seconds, float hop, long trail)
        {
            Sfx.Play("whoosh");
            Fx.Dust(World, f.X - 20 * dir, GroundY, 3, Design.Depth(GroundY) + 1);
            Afterimages(side, seconds * 1000, trail);
            Fx.SpeedLines(World, f.X, GroundY, dir, trail);
            f.Shape(1.2f, 0.86f, seconds * 0.6f);
            f.Pose(16, 0.15f);
            var fromX = f.X;
            var fromA = f.Angle;
            return Tw(f, seconds, t =>
            {
                f.X = Mathf.LerpUnclamped(fromX, to, Anim.Apply(Ease.QuadIn, t));
                f.Y = GroundY - Mathf.Sin(t * Mathf.PI) * hop;
                f.Angle = Mathf.Lerp(fromA, 5 * dir, t);
            }, Ease.Linear);
        }

        /// <summary>Follow-through: the body squashes on contact and carries on past the blow, pitched in, then settles.</summary>
        async Task FollowThrough(Fighter f, int dir, float distance, float seconds)
        {
            f.Y = GroundY;
            f.Squash(0.9f, 1.08f, 0.22f);
            f.Pose(24, 0.4f);
            var fromX = f.X;
            await Tw(f, seconds, t => f.X = fromX + distance * dir * t, Ease.QuadOut);
            f.Pose(10, 0.25f);
        }

        /// <summary>Recovery: back home on a little hop (an arc, slow out and slow in), landing with a small squash.</summary>
        async Task Recover(Fighter f, float home, float seconds, float hop = 16)
        {
            f.Pose(-3, 0);
            var fromX = f.X;
            var fromA = f.Angle;
            await Tw(f, seconds, t =>
            {
                var e = Anim.Apply(Ease.SineInOut, t);
                f.X = Mathf.LerpUnclamped(fromX, home, e);
                f.Y = GroundY - Mathf.Sin(t * Mathf.PI) * hop;
                f.Angle = Mathf.Lerp(fromA, 0, e);
            }, Ease.Linear);
            f.Y = GroundY;
            f.Squash(1.06f, 0.94f, 0.18f);
            f.Pose(0, 0);
        }

        /// <summary>
        /// Staging: darken the backdrop (not the fighters or effects) to `alpha` over `seconds`, so a big moment stands
        /// out. 0 brings it back.
        /// </summary>
        void Dim(float alpha, float seconds = 0.2f)
        {
            if (dim == null)
            {
                var go = new GameObject("dim");
                go.transform.SetParent(World, false);
                go.transform.position = Design.World(Design.Width / 2, Design.Height / 2);
                go.transform.localScale = new Vector3(Design.Width * 1.6f, Design.Height * 1.6f, 1);
                dim = go.AddComponent<SpriteRenderer>();
                dim.sprite = Art.White;
                dim.sharedMaterial = Fx.AlphaMaterial;
                dim.sortingOrder = GroundOrder + 5;
                dim.color = new Color(0.04f, 0.03f, 0.08f, 0);
            }
            var d = dim;
            var from = d.color.a;
            dimTween?.Stop();
            dimTween = Anim.Float(from, alpha, seconds, a =>
            {
                if (d != null) d.color = new Color(0.04f, 0.03f, 0.08f, a);
            }, Ease.QuadOut);
        }

        /// <summary>A fading silhouette of a figure where it stands now (behind it).</summary>
        void Ghost(string side, long color, float alpha = 0.4f, float ms = 240)
        {
            var f = FighterOf(side);
            if (f.Fig == null) return;
            // The paper hero leaves a copy of the picture it shows right now.
            var copy = side == "player" && heroDoll != null ? Figure.CreateDoll(World, f.X, f.Y, PlayerLook, heroDoll.Snapshot())
                : side == "player" ? Figure.Create(World, f.X, f.Y, PlayerLook, 1, Session.Player.Weapon)
                : Figure.Create(World, f.X, f.Y, monster.Look, -1);
            copy.transform.localScale = f.Fig.transform.localScale;
            copy.transform.localRotation = f.Fig.transform.localRotation;
            copy.SetPose(f.Fig.PoseName);
            if (f.Fig.Bend != null) copy.EnableBend()?.Freeze(f.Fig.Bend);
            copy.Order = f.Fig.Order - 1;
            Fx.FadeGhost(copy, color, alpha, ms);
        }

        /// <summary>Afterimages trailing a lunge that takes `ms`.</summary>
        void Afterimages(string side, float ms, long color)
        {
            for (int i = 0; i < 3; i++)
            {
                var k = i;
                Anim.After((ms / 3 * k + 20) / 1000f, () => Ghost(side, color, 0.35f - k * 0.07f, 220));
            }
        }

        Task Tw(Fighter f, float seconds, Action<float> step, Ease ease, bool yoyo = false) => f.Track(Anim.Float(0, 1, seconds, step, ease, yoyo: yoyo)).Task;

        Task MoveX(Fighter f, float to, float seconds, Ease ease, float angleTo = float.NaN)
        {
            var fromX = f.X;
            var fromA = f.Angle;
            return Tw(f, seconds, t =>
            {
                f.X = Mathf.LerpUnclamped(fromX, to, t);
                if (!float.IsNaN(angleTo)) f.Angle = Mathf.LerpUnclamped(fromA, angleTo, t);
            }, ease);
        }

        // Where the current blow lands on the target's body, picked fresh for every hit.
        Vector2 aim, lastAim;

        /// <summary>A spot on the side's body for the next blow: head to thighs, on the side facing the attacker, and
        /// well away from the last one so a combo doesn't strike the same place twice.</summary>
        Vector2 HitSpot(string side, int dir)
        {
            var (top, width) = BodyOf(side);
            var h = GroundY - top;
            var spot = new Vector2(HomeX(side), GroundY - Chest);
            for (var i = 0; i < 8; i++)
            {
                spot = new Vector2(HomeX(side) - dir * width * Random.Range(-0.1f, 0.3f), Random.Range(top + 0.15f * h, GroundY - 0.3f * h));
                if ((spot - lastAim).sqrMagnitude > 0.09f * h * h) break;
            }
            lastAim = spot;
            return spot;
        }

        /// <summary>Attacker's animation. `onContact` fires at the moment the blow lands.</summary>
        async Task AttackAnim(string source, Style style, Action onContact, Chain chain)
        {
            var f = FighterOf(source);
            var dir = source == "player" ? 1 : -1;
            var home = HomeX(source);
            var target = new Vector2(HomeX(Other(source)), GroundY - Chest);
            aim = HitSpot(Other(source), dir);
            long trail = style.Element != null ? style.Colors[1] : source == "player" ? 0x9fd3ff : MonsterHitColor;
            var reach = target.x - 170 * StageScale * dir;

            // Combo hits after the first: already in reach, a quick step back and in, then the next blow.
            if (!chain.First && style.Kind != "bolt" && style.Kind != "proc")
            {
                // A small step back (a quick anticipation), then in again.
                var fromX = f.X;
                var back = reach - 32 * dir;
                var blow = BlowOf(style.Weapon);
                var comboPosed = source == "player" && PoseOf(f, style.Weapon, "wind") != null && PoseOf(f, style.Weapon, "strike") != null;
                if (comboPosed) SwapPose(f, source, PoseOf(f, style.Weapon, "wind"));
                var comboDoll = Doll(f);
                comboDoll?.Wind("attack", 0.05f);
                f.Pose(-5, 0.35f);
                Cock(f, 0.05f, comboPosed ? 10 : blow.Back * 0.6f);
                await Tw(f, 0.05f, t => f.X = Mathf.LerpUnclamped(fromX, back, t), Ease.CubicOut);
                comboDoll?.Strike(0.05f);
                f.Pose(18, 0.3f);
                if (!comboPosed) Turns(f, (blow.Through, 0.06f, Ease.QuadIn), (0, blow.SwingOut, Ease.QuadOut));
                await Tw(f, 0.05f, t => f.X = Mathf.LerpUnclamped(back, reach, t), Ease.QuadIn);
                if (comboPosed)
                {
                    SwapPose(f, source, PoseOf(f, style.Weapon, "strike"));
                    Turns(f, (-14, 0.04f, Ease.QuadOut), (0, blow.SwingOut, Ease.QuadOut));
                }
                Sfx.Play("slash");
                comboDoll?.Impact();
                onContact();
                comboDoll?.Recover(0.06f + (chain.Last ? 0.28f : 0.05f));
                await FollowThrough(f, dir, 12, 0.06f);
                if (chain.Last)
                {
                    if (comboPosed) SwapPose(f, source, null);
                    await Recover(f, home, 0.28f);
                }
                return;
            }

            switch (style.Kind)
            {
                case "slash":
                case "enemy-melee":
                {
                    if (style.Kind == "slash" && source == "player")
                    {
                        await WeaponBlow(f, source, dir, home, target, trail, onContact, chain, style.Weapon);
                        break;
                    }
                    // Monsters take longer to wind up, so you can see them coming; big ones longest (timing sells weight).
                    var monsterBlow = style.Kind == "enemy-melee";
                    var heavyMonster = monsterBlow && (monster.Boss || monster.Look.Scale >= 1.25);
                    if (chain.Grand)
                    {
                        // The last blow: the scene darkens and the camera leans in as it winds up, a glint, then it strikes.
                        Dim(0.35f, 0.18f);
                        ViewIn((home + target.x) / 2, GroundY - 150, 1.08f, 0.2f);
                        await Anticipate(f, dir, 0.2f, 0.1f, 1);
                        var tip = BladeTip(f);
                        if (tip.HasValue) Fx.Glint(World, tip.Value.x, tip.Value.y, 0xffffff, 2);
                        Sfx.Play("glint");
                    }
                    else if (monsterBlow) await Anticipate(f, dir, heavyMonster ? 0.3f : 0.22f, heavyMonster ? 0.1f : 0.07f, heavyMonster ? 1 : 0.6f);
                    else await Anticipate(f, dir, 0.14f, 0.04f, 0.4f);
                    await Lunge(f, source, dir, reach, monsterBlow ? 0.13f : 0.11f, monsterBlow ? 10 : 14, trail);
                    Fx.Dust(World, reach, GroundY, 3, Design.Depth(GroundY) + 1);
                    Sfx.Play("slash");
                    Swing(f);
                    onContact();
                    await FollowThrough(f, dir, heavyMonster ? 28 : 22, 0.09f);
                    if (chain.Last) await Recover(f, home, 0.3f);
                    break;
                }
                case "heavy":
                {
                    // Crouch, leap, crash down.
                    if (chain.Grand)
                    {
                        Dim(0.35f, 0.18f);
                        ViewIn((home + target.x) / 2, GroundY - 170, 1.08f, 0.2f);
                    }
                    // Top skills keep their drawn poses: the power stance coils a little more, then the leap and the landing.
                    var posed = style.Epic && f.Fig != null && f.Fig.PoseName == "charge";
                    // The paper hero: the sword up over the crouch, held through the rise, brought down as it drops.
                    var heavyDoll = Doll(f);
                    heavyDoll?.Wind("attack", 0.18f);
                    await Anticipate(f, dir, 0.18f, 0.08f, posed ? 0.3f : 1, posed);
                    if (heavyDoll != null) Anim.After(0.23f, () => heavyDoll.Strike(0.11f));
                    Fx.Dust(World, f.X, GroundY, 6, Design.Depth(GroundY) + 1);
                    Sfx.Play("whoosh");
                    var kindPosed = !posed && source == "player" && PoseOf(f, style.Weapon, "wind") != null && PoseOf(f, style.Weapon, "strike") != null;
                    if (posed) f.SetPose("leap");
                    else if (kindPosed) SwapPose(f, source, PoseOf(f, style.Weapon, "step") ?? PoseOf(f, style.Weapon, "wind"));
                    Afterimages(source, 340, trail);
                    var startX = f.X;
                    var endX = target.x - 180 * StageScale * dir;
                    // Tall and thin on take-off; a true parabola, so it hangs at the top before it comes down. The drawn
                    // leap is taller (arms overhead) and already tucked: a lower arc keeps it on screen.
                    f.Shape(posed ? 0.95f : 0.86f, posed ? 1.05f : 1.16f, 0.12f);
                    f.Pose(-6, 0);
                    var hop = posed ? 90 : 150;
                    await Tw(f, 0.34f, t =>
                    {
                        f.X = Mathf.Lerp(startX, endX, t);
                        f.Y = GroundY - 4 * hop * t * (1 - t);
                        f.Angle = Mathf.Lerp(-10, 14, t) * dir;
                        if (t > 0.55f) f.Pose(22, 0);
                    }, Ease.Linear);
                    f.Y = GroundY;
                    Sfx.Play("slash");
                    // Posed: the landing pose is the blow already struck, the weapon down in the ground in front.
                    if (kindPosed)
                    {
                        SwapPose(f, source, PoseOf(f, style.Weapon, "strike"));
                        Turns(f, (-16, 0.05f, Ease.QuadOut), (-16, 0.2f, Ease.Linear), (0, 0.3f, Ease.QuadOut));
                    }
                    else if (!(posed && f.SetPose("land"))) Swing(f, true);
                    // Flattened on landing and held low a moment: the weight of it.
                    f.Squash(posed ? 1.12f : 1.22f, posed ? 0.9f : 0.8f, 0.3f);
                    if (posed) f.Pose(6, 0.3f, 0.3f);
                    else f.Pose(26, 1, 0.3f);
                    heavyDoll?.Impact();
                    onContact();
                    heavyDoll?.Recover((posed ? 0.3f : 0.16f) + (chain.Last ? 0.34f : 0.05f));
                    Fx.Dust(World, f.X, GroundY, 12, Design.Depth(GroundY) + 1);
                    GameRoot.I.Shake(0.12f, 6);
                    GameRoot.I.Kick(0, 6);
                    await Anim.Wait(posed ? 0.3f : 0.16f);
                    if (chain.Last)
                    {
                        // Back to standing as he springs up for the hop home.
                        if (f.SetPose(null)) f.Squash(0.92f, 1.08f, 0.2f);
                        await Recover(f, home, 0.34f, 22);
                    }
                    break;
                }
                case "bolt":
                case "enemy-spit":
                {
                    var spit = style.Kind == "enemy-spit";
                    // The paper hero gathers the spell over the charge and throws it as it leaves (combo bolts: thrown at once).
                    var castDoll = Doll(f);
                    if (chain.First)
                    {
                        // Gathering the spell: drawn up tall.
                        var gather = 0.12f + (style.Big ? 520 : 300) / 1000f;
                        castDoll?.Wind("cast", gather - 0.07f);
                        if (castDoll != null) Anim.After(gather - 0.07f, () => castDoll.Strike(0.07f));
                        f.Shape(0.95f, 1.06f, 0.12f);
                        f.Pose(-8, 0.25f);
                        await MoveX(f, home - 20 * dir, 0.12f, Ease.CubicOut);
                        var charge = spit ? 180 : style.Big ? 520 : 300;
                        Sfx.Play("charge");
                        Fx.CastCircle(World, home, GroundY, style.Colors[1], charge);
                        var gatherPose = !spit && source == "player" ? PoseOf(f, style.Weapon, "wind") : null;
                        if (gatherPose != null)
                        {
                            // The drawn pose already raises or cocks the weapon: only a small sway on top (turning it
                            // further pointed the wand flat out behind his head).
                            SwapPose(f, source, gatherPose);
                            Turns(f, (5, charge / 2000f, Ease.SineInOut), (-3, charge / 2000f, Ease.SineInOut));
                        }
                        else if (!spit && style.Weapon == "staff") Turns(f, (400, charge / 1000f, Ease.SineInOut));
                        else if (!spit && style.Weapon == "wand") Turns(f, (55, 0.14f, Ease.CubicOut));
                        f.Strain(spit ? 1.4f : style.Big ? 2.2f : 1.2f);
                        if (!spit && source == "player") await ChargeOnWeapon(f, style.Weapon, style.Colors[1], charge);
                        else await Fx.ChargeUp(World, f.X + 50 * dir, GroundY - Chest - 10, style.Colors[1], charge);
                        f.Strain(0);
                    }
                    var castPosed = !spit && source == "player" && PoseOf(f, style.Weapon, "strike") != null;
                    if (castPosed)
                    {
                        // Step into it, then the cast itself: the staff or wand thrust at the foe. The spell leaves from its tip.
                        if (f.WeaponTurn > 180) f.WeaponTurn -= 360;
                        var stepIn = PoseOf(f, style.Weapon, "step");
                        if (stepIn != null && chain.First)
                        {
                            SwapPose(f, source, stepIn);
                            Turns(f, (0, 0.06f, Ease.QuadOut));
                            await Anim.Wait(0.07f);
                        }
                        SwapPose(f, source, PoseOf(f, style.Weapon, "strike"));
                        Turns(f, (-10, 0.05f, Ease.QuadOut), (0, 0.3f, Ease.QuadOut));
                    }
                    else if (!spit && (style.Weapon == "staff" || style.Weapon == "wand"))
                    {
                        // Release: the staff stops pointing at the foe; the wand flicks. The spell leaves from the tip.
                        if (f.WeaponTurn > 180) f.WeaponTurn -= 360;
                        var point = style.Weapon == "staff" ? -70 : -65;
                        Turns(f, (point, style.Weapon == "staff" ? 0.07f : 0.05f, Ease.QuadIn), (point, 0.12f, Ease.Linear), (0, 0.28f, Ease.QuadOut));
                        await Anim.Wait(0.05f);
                    }
                    // The spell leaves from the weapon's head (a staff's, a wand's, a blade's tip), else the hand.
                    var hand = source == "player" ? SpellStart(f) : new Vector2(f.X + 50 * dir, GroundY - Chest - 10);
                    Sfx.Play(style.Element == "energy" ? "zap" : "fireball");
                    // Combo bolts fly faster, without a new wind-up.
                    var flight = !chain.First ? 260 : spit ? 360 : style.Big ? 520 : 420;
                    var flying = Fx.Projectile(World, hand, aim, style.Colors, flight, style.Element);
                    if (castDoll != null)
                    {
                        if (!chain.First) castDoll.Wind("cast", 0.01f);
                        castDoll.Impact();
                        castDoll.Recover();
                    }
                    f.Squash(1.1f, 0.92f, 0.2f);
                    f.Pose(16, 0.2f, 0.3f);
                    GameRoot.I.Kick(-3 * dir, 0);
                    if (chain.First) await Task.WhenAll(MoveX(f, home + 20 * dir, 0.12f, Ease.BackOut), flying);
                    else await flying;
                    Sfx.Play("explode");
                    if (style.Big)
                    {
                        Fx.Explosion(World, aim.x, aim.y, style.Colors);
                        GameRoot.I.Shake(0.18f, 8);
                    }
                    onContact();
                    if (chain.Last)
                    {
                        if (castPosed) SwapPose(f, source, null);
                        await Recover(f, home, 0.24f, 8);
                    }
                    break;
                }
                case "proc":
                {
                    // Weapon special: a burst at the target right after the blow.
                    Fx.Explosion(World, aim.x, aim.y, style.Colors);
                    onContact();
                    break;
                }
            }
        }

        /// <summary>Paper theatre test: the card springs back, the camera pushes in on a crit, paper scraps and coins fly.</summary>
        void StageHit(Stage3D stage, BattleEvent e, Fighter f, string targetSide, float hx, float hy, int dir, float weight, bool big, bool soft, bool finisher)
        {
            stage.Bend(f.Fig, dir, soft ? 0.1f : Mathf.Clamp01(weight * 1.6f + (big ? 0.35f : 0)));
            if (e.Crit) stage.CritPush(dir);
            var enemy = targetSide == "enemy";
            var colors = enemy ? new[] { Design.Hex(monster.Look.Color), Design.Hex(monster.Look.Accent), Design.Hex(monster.Look.Color) * 1.3f } : null;
            var scraps = soft ? 3 : Mathf.RoundToInt(7 + weight * 22 + (e.Crit ? 8 : 0) + (finisher ? 16 : 0));
            var coins = enemy && !soft ? (finisher ? 9 : e.Crit ? 4 : 2) : 0;
            stage.Burst(new Vector2(hx, hy), 1, colors, scraps, coins, dir);
        }

        void Impact(BattleEvent e, Style style, Chain chain)
        {
            var targetSide = Other(e.Source);
            var f = FighterOf(targetSide);
            var dir = e.Source == "player" ? 1 : -1;
            var x = HomeX(targetSide);
            var y = GroundY - Chest;
            // Where this blow lands: the spot picked when the attack began; a Defend bubble takes it at the chest.
            var guarded = targetSide == "player" && shield != null;
            var (hx, hy) = guarded ? (x, y) : (aim.x, aim.y);
            var magic = e.DamageType == "magic";
            var maxHp = targetSide == "enemy" ? battle.Enemy.MaxHp : battle.Player.MaxHp;
            var weight = Mathf.Clamp((float)(e.Damage / maxHp), 0.05f, 0.6f);
            var palette = e.Element != null ? style.Colors : null;
            if (e.Absorbed)
            {
                // The element soaks in and heals it.
                Fx.AbsorbInto(World, hx, hy, style.Colors);
                Fx.HealSparkles(World, x, GroundY, 0x7dff9a);
                Fx.WhiteFlash(f.Fig, 160, 0x7dff9a);
                Sfx.Play("heal");
                Float(x, TextY(targetSide, GroundY - 230), $"+{JsMath.Str(e.Damage)}", Palette.TextGood, 40, EffectTags["absorb"], true);
                ShowHp(targetSide, e.Damage);
                ShowMp();
                return;
            }
            var dull = e.Effect == "resisted" || e.Effect == "immune";
            // A status payoff ("COMBO!") lands as big as a crit or a weak spot.
            var combo = e.Payoff != null;
            // The first hit of a fight (the First Blood perk) lands as big as a COMBO.
            var landsBig = combo || e.Opener;
            var big = e.Crit || e.Effect == "weak" || landsBig || style.Kind == "heavy" || style.Big;
            // Combo hits in the middle of a chain land lighter, so long skills stay snappy.
            var quick = !chain.Last;

            // The blow itself: a crescent from the hero's weapon, claw rakes from a monster.
            if (style.Kind == "slash")
            {
                // The weapon's mark: a sword's crescent, an axe's near-upright cleave, a dagger's stab, a hammer's crush.
                long color = e.Element != null ? style.Colors[1] : 0xffffff;
                twinFlip = !twinFlip;
                if (style.Weapon == "axe") Fx.Slash(World, hx, hy, dir, color, twinFlip ? 1.15f : 1.25f, true);
                else if (style.Weapon == "dagger" || style.Weapon == "wand") Fx.Stab(World, hx, hy, dir, color);
                else if (style.Weapon == "hammer" || style.Weapon == "staff") Fx.Impact(World, hx, hy, color, 1.7f);
                else Fx.Slash(World, hx, hy, dir, color, twinFlip ? 0.35f : -0.35f);
            }
            else if (style.Kind == "enemy-melee") Fx.ClawMarks(World, hx, hy, dir, e.Element != null ? style.Colors[1] : MonsterHitColor);
            else if (style.Kind == "heavy")
            {
                long color = e.Element != null ? style.Colors[1] : 0xffe08a;
                Fx.Slash(World, hx, hy, dir, color, 0.6f, true);
                Fx.Shockwave(World, x, GroundY, color, 3, 0.3f);
            }

            // Sparks, then the element on top: flames, shards, splash, gust, rocks, crackle, light or shadow.
            Fx.HitSparks(World, hx, hy, magic, e.Crit, dull ? new[] { 0xddddddL, 0x999999L, 0x666666L } : palette);
            if (e.Element != null && !dull)
            {
                float pw = big ? 1 : 0.35f + weight;
                var body = f.Fig != null ? f.Fig.Body : null;
                // Fire and ice land as game effects on the body they hit; the rest as the paper pop, spreading over the
                // body following its shape.
                if (!(Saves.PaperHits && Fx.BodyHit(World, body, hx, hy, e.Element, pw)))
                {
                    Fx.ElementBurst(World, hx, hy, e.Element, pw);
                    if (Saves.PaperHits) Fx.BodySplash(World, body, hx, hy, e.Element, pw);
                }
            }
            if (e.Effect == "weak") Fx.Shockwave(World, hx, hy, palette != null ? palette[1] : 0xffe08a, 3.2f, 1);
            if (e.Crit)
            {
                Fx.CritFlare(World, hx, hy, palette != null ? palette[1] : 0xffe08a);
                GameRoot.I.View(Design.Width / 2, Design.Height / 2, 1.03f, 0.06f, Ease.QuadOut)
                    .OnComplete(() => GameRoot.I.View(Design.Width / 2, Design.Height / 2, 1, 0.18f, Ease.QuadOut));
            }
            if (guarded)
            {
                // The Defend bubble takes the blow.
                Fx.Deflect(World, x - 90 * dir, y, dir, GuardColor);
                var s = shield;
                Anim.Float(1.08f, 1, 0.09f, v => { if (s != null) s.transform.localScale = new Vector3(v, v, 1); });
                Sfx.Play("block");
            }

            Sfx.Play(big ? "crit" : "hit");
            if (e.Element != null && !dull && Sfx.ElementSfx.TryGetValue(e.Element, out var elementSound)) Sfx.Play(elementSound);
            Fx.WhiteFlash(f.Fig, big ? 140 : 100, 0xffffff, palette != null && !dull ? palette[1] : (long?)null);
            // The freeze grows with the blow (long ones only against bosses: trash fights keep moving); the camera is
            // knocked the way the blow travels and springs back.
            var stop = quick ? 40 : e.Crit ? 150 : big ? 130 : Mathf.Min(150, 70 + weight * 120);
            Fx.HitStop(monster.Boss ? stop : Mathf.Min(stop, 70));
            GameRoot.I.Shake(e.Crit || landsBig ? 0.14f : 0.09f, ((guarded || dull ? 0.001f : 0.002f) + weight * (quick ? 0.005f : 0.011f)) * Design.Width);
            var kickPx = (guarded || dull ? 2 : 4 + weight * 14 + (e.Crit ? 4 : 0)) * (quick ? 0.5f : 1);
            GameRoot.I.Kick(kickPx * dir, big ? 2 : 1);
            if (big && !quick) Sfx.Play("thud");

            // Knocked back: snapped away fast (lifted off its feet by a big one), then a slow recovery home, feet
            // dragging dust. A new blow cuts the last one's short.
            recoil?.Stop();
            f.X = x;
            f.Y = GroundY;
            f.Angle = 0;
            var push = guarded ? 8 : 18 + weight * 70 + (e.Crit ? 20 : 0);
            var tilt = (guarded ? 2 : 6 + weight * 12) * dir;
            var lift = guarded || !big ? 0 : 10 + weight * 30;
            var snap = f.Track(Anim.Float(0, 1, 0.06f, t =>
            {
                f.X = x + push * dir * t;
                f.Angle = tilt * t;
                f.Y = GroundY - lift * Mathf.Sin(t * Mathf.PI / 2);
            }, Ease.CubicOut));
            recoil = snap;
            snap.OnComplete(() =>
            {
                if (push > 26) Fx.Dust(World, x + push * dir, GroundY, 3, Design.Depth(GroundY) + 1);
                recoil = f.Track(Anim.Float(1, 0, 0.3f, t =>
                {
                    f.X = x + push * dir * t;
                    f.Angle = tilt * t;
                    f.Y = GroundY - lift * t;
                }, Ease.SineInOut, 0.05f));
            });

            // The paper hero flinches (a guarded blow only rocks it).
            if (targetSide == "player" && !guarded) heroDoll?.Play("hit");
            // The body gives under the blow (squashed, then springing back), and the target's HUD piece shakes with it.
            f.Squash(guarded ? 0.97f : 0.86f - weight * 0.12f, guarded ? 1.02f : 1.08f + weight * 0.08f, 0.26f);
            // Rocked back by the blow, the head snapping after.
            f.Pose(guarded ? -3 : -(9 + weight * 34 + (e.Crit ? 8 : 0)), guarded ? 0.5f : 0.2f + weight, 0.16f);
            if (Stage3D.Current is Stage3D stage) StageHit(stage, e, f, targetSide, hx, hy, dir, weight, big, guarded || e.Effect == "immune" || e.Damage <= 0, chain.Finisher);
            UiMotion.Jolt(targetSide == "player" ? heroHud : enemyHud, (guarded || dull ? 3 : 5) + weight * 22 + (e.Crit ? 5 : 0));

            // Monsters spill blood (or chips, or wisps): more for heavier blows, a gush for the last one.
            if (targetSide == "enemy" && e.Effect != "immune" && paper != null)
            {
                // Ice and energy act on the paper too (Paper.Elements.cs; water is off); fire that only melts frost burns no hole.
                var shows = paper.Hit(x, y, weight, e.Element);
                if (e.Element == "fire" && shows == null) Anim.After(0.12f, () => Fx.PaperEmbers(World, x, y));
            }
            if (targetSide == "enemy" && e.Effect != "immune")
            {
                var amount = (0.2f + weight * 1.6f + (e.Crit ? 0.35f : 0) + (e.Effect == "weak" || landsBig ? 0.2f : 0)) * (e.Effect == "resisted" ? 0.5f : 1);
                if (chain.Finisher) amount = 2;
                Spill(x - 40 * dir, y + Random.Range(-20f, 20f), dir, amount);
                if (paper != null) Anim.After(0.03f, () => Sfx.Play("crinkle"));
                else if ((MonsterBlood?.Kind ?? "liquid") == "liquid") Anim.After(0.06f, () => Sfx.Play("splat"));
            }
            if (chain.Finisher) FinishingBlow(targetSide, x, y, dir, style, e, chain.Grand);

            var color2 = e.Element != null ? Palette.ElementText(e.Element) : magic ? Palette.TextMagic : e.Source == "enemy" ? Palette.TextBad : Color.white;
            // "COMBO!" once per skill use: the later hits keep their numbers and other tags.
            var comboTag = combo && comboTagged.Add(e.Source + ":" + e.MoveId);
            var tags = string.Join(" ", new[] { e.Crit ? "CRIT!" : "", e.Opener ? "FIRST HIT!" : "", e.Effect != null ? EffectTags[e.Effect] : "", comboTag ? "COMBO!" : "", guarded ? "Guarded" : "" }.Where(s => s != ""));
            var spot = NumberSpot();
            Float(x + spot[0], TextY(targetSide, GroundY - 230) + spot[1], JsMath.Str(e.Damage), color2, e.Crit || e.Effect == "weak" || landsBig ? 50 : 36, tags != "" ? tags : null, true);
            ShowHp(targetSide, -e.Damage);
            ShowMp();
        }

        /// <summary>
        /// The blow that ends the fight: a longer freeze, a white flash, a second slash and a ring across the ground.
        /// `grand` (a boss or the hero going down): then slow motion while the camera closes in on the one going down.
        /// ("defeated" plays the fall and resets the camera.)
        /// </summary>
        void FinishingBlow(string targetSide, float x, float y, int dir, Style style, BattleEvent e, bool grand)
        {
            long color = e.Element != null ? style.Colors[1] : 0xffe08a;
            Fx.HitStop(grand ? 170 : 120);
            if (grand)
            {
                Fx.SlowMo(0.3f, 950);
                Dim(0, 0.6f);
                ViewIn(x - 70 * dir, GroundY - 150, 1.2f, 0.14f);
            }
            GameRoot.I.Flash(0.1f, new Color(1, 1, 1, grand ? 0.55f : 0.35f));
            if (style.Kind == "slash" || style.Kind == "heavy") Fx.Slash(World, x, y, dir, color, -0.6f, true);
            Fx.CritFlare(World, x, y, color);
            Fx.Shockwave(World, x, GroundY, color, 5, 0.3f);
            Sfx.Play("crit");
            Sfx.Play("explode");
            // Under the chips like the hit text, and never on the killing hit's number (Float keeps them apart).
            if (targetSide == "enemy") Float(x, TextY("enemy", GroundY - 300), "FINISH!", Design.Css("#ffd36b"), 50, null, true);
        }

        void Dodge(string side)
        {
            Sfx.Play("miss");
            var f = FighterOf(side);
            var away = side == "enemy" ? 1 : -1;
            // An afterimage stays where it stood as it sidesteps.
            Ghost(side, 0x9fd3ff, 0.45f, 300);
            Fx.Slash(World, HomeX(side) - 60 * away, GroundY - Chest, -away, 0xffffff, 0);
            Fx.Dust(World, HomeX(side), GroundY, 4, Design.Depth(GroundY) + 1);
            var home = HomeX(side);
            f.Pose(-14, 0.5f, 0.22f);
            f.Track(Anim.Float(0, 1, 0.12f, t => f.X = home + 60 * away * t, Ease.QuadOut))
                .OnComplete(() => f.Track(Anim.Float(1, 0, 0.12f, t => f.X = home + 60 * away * t, Ease.QuadOut, 0.12f)));
            var spot = NumberSpot();
            Float(home + spot[0], TextY(side, GroundY - 220) + spot[1], "Miss", Palette.TextDim, 30, null, true);
        }

        /// <summary>Where floating text over a side starts: the enemy's starts lower under a tall info panel.</summary>
        float TextY(string side, float y) => side == "enemy" ? y + enemyTextShift : y;

        /// <summary>Offset for this hit's number: the usual spot, or the next free one in a combo.</summary>
        int[] NumberSpot() => ComboSpots[comboHits % ComboSpots.Length];

        // --- Outcome ---

        /// <summary>A tower floor: the first clear pays, HP and MP go back to what you came in with, no inn on a loss.</summary>
        void FinishTower()
        {
            var player = battle.Player;
            var won = battle.State == "victory";
            PlayLog.Cause("tower");
            var clear = won ? Tower.ClearFloor(player, back.TowerFloor, Rng) : null;
            // HP and MP as the floor ended, before they go back to what you came in with.
            PlayLog.FightEnd(PlayLog.Result(battle.State), player, battle.Turn, 0, 0, clear?.Items.Select(i => i.ItemId));
            Books.FightOver(player, battle.State);
            player.Data.Hp = back.EntryHp;
            player.Data.Mp = back.EntryMp;
            player.ClampVitals();
            Saves.Save(player);
            var arrival = RoomArrival.Battle(back.RoomId, won ? "victory" : "fled", back.X, back.Y);
            if (battle.State == "fled")
            {
                GameRoot.I.Go(new RoomScreen(arrival));
                return;
            }
            GameRoot.I.Go(new ResultScreen(new BattleResult
            {
                Outcome = won ? "victory" : "defeat", MonsterName = monster.Name, Rewards = new Rewards(), Lost = clear?.Lost ?? new List<ItemGrant>(), Back = arrival,
                Tower = new TowerOutcome { Floor = back.TowerFloor, Clear = clear, Next = Tower.NextFloor(player), Twists = monster.Tower.Twists },
            }));
        }

        void Finish()
        {
            // Quit to title from the fight's menu: nothing of this fight is saved.
            if (quitting) return;
            // Saved from here on: a menu asked for during the last blow doesn't open any more.
            finished = true;
            pauseWanted = false;
            if (back.TowerFloor > 0)
            {
                FinishTower();
                return;
            }
            var player = battle.Player;
            var monsterName = monster.Name;
            var backTo = RoomArrival.Battle(back.RoomId, "victory", back.X, back.Y);
            // Before the rewards land and HP is restored.
            var won = battle.State == "victory" ? battle.Rewards : null;
            // A loss: where he wakes and the gold it takes (Travel.DeathOf), worked out before the record's line, done after it.
            var death = battle.State == "defeat" ? Travel.DeathOf(player, back.RoomId, monster.Id) : null;
            PlayLog.FightEnd(PlayLog.Result(battle.State), player, battle.Turn, won?.Xp ?? 0, won?.Gold ?? 0, won?.Items.Select(i => i.ItemId), death);
            PlayLog.Cause("fight");
            // A win brings the next level skill's book closer (Books.cs; saved with the fight's rewards below).
            Books.FightOver(player, battle.State);

            switch (battle.State)
            {
                case "victory":
                {
                    var rewards = battle.Rewards ?? new Rewards();
                    var before = HeroBefore.Of(player);
                    var levelBefore = before.Level;
                    var (levelsGained, lost) = player.GrantRewards(rewards);
                    var guards = player.Data.GuardsBeaten.Count;
                    Travel.RecordGuard(player, back.RoomId, monster.Id);
                    var kills = Quests.RecordKill(player, monster);
                    var firstKill = FirstKill.Of(monster, battle.Turn, kills, player.Data.GuardsBeaten.Count > guards, back.RoomId);
                    var quests = kills
                        .Select(q => new QuestTick { Name = q.Quest.Name, Goal = q.Quest.Goal, Count = q.Count, Target = q.Target, TurnIn = Quests.GiverName(q.Quest), Quest = q.Quest }).ToList();
                    // Guild hunts: kills counted, and gather items picked up this fight.
                    string HuntName(int rank) => $"Hunt ({Guild.RankId(rank)})";
                    foreach (var u in Guild.RecordHuntKill(player, monster))
                        quests.Add(new QuestTick { Name = HuntName(u.Hunt.Rank), Goal = Guild.Goal(u.Hunt), Count = u.Count, Target = u.Target, TurnIn = "a Guild Clerk" });
                    foreach (var s in player.Data.Guild.Hunts)
                    {
                        var h = Guild.HuntDef(s.Key);
                        if (h?.Kind != "gather" || !rewards.Items.Any(i => i.ItemId == h.ItemId)) continue;
                        quests.Add(new QuestTick
                        {
                            Name = HuntName(h.Rank), Goal = Guild.Goal(h), Count = Math.Min(h.Count, player.CountItem(h.ItemId)), Target = h.Count, TurnIn = "a Guild Clerk",
                        });
                    }
                    if (Db.B.RestoreAfterBattle) player.RestoreFull();
                    Saves.Save(player);
                    var newSkills = player.SkillsLearnedSince(levelBefore).Select(s => s.Name).ToList();
                    var result = new BattleResult
                    {
                        Outcome = "victory", MonsterName = monsterName, Rewards = rewards, Lost = lost, LevelsGained = levelsGained, NewSkills = newSkills,
                        Quests = quests, Back = backTo, Before = before, FirstKill = firstKill,
                    };
                    // An everyday win pays out right here; a boss, a level-up or gear gets the Victory card.
                    var big = monster.Boss || levelsGained > 0 || lost.Count > 0
                        || rewards.Items.Any(i => Db.Item(i.ItemId).IsGear || Db.Item(i.ItemId).Type == "book");
                    if (big) GameRoot.I.Go(new ResultScreen(result));
                    else PayOut(result);
                    break;
                }
                case "defeat":
                {
                    // He wakes by the nearest campfire he has found, rested, a share of his gold gone; saved before the
                    // card shows, so leaving the game on it changes nothing.
                    Travel.ApplyDeath(player, death);
                    Saves.Save(player);
                    GameRoot.I.Go(new ResultScreen(new BattleResult
                    {
                        Outcome = "defeat", MonsterName = monsterName, Wake = death.Location, Fire = death.Fire, GoldLost = death.GoldLost,
                        Grit = monster.Boss ? battle.Grit : (double?)null,
                        Recap = battle.Recap, Monster = battle.Enemy.Def,
                    }));
                    break;
                }
                case "fled":
                    Saves.Save(player);
                    GameRoot.I.Go(new RoomScreen(RoomArrival.Battle(back.RoomId, "fled", back.X, back.Y)));
                    break;
                case "escaped":
                    Saves.Save(player);
                    GameRoot.I.Go(new RoomScreen(RoomArrival.Battle(back.RoomId, "escaped", back.X, back.Y)));
                    break;
            }
        }

        /// <summary>Leaves the payout slip for the room (Space, Enter, E or a click skip the wait).</summary>
        Action leavePayout;
        float leavePayoutFrom;

        /// <summary>
        /// An everyday win pays out on the battlefield: a slip of paper where the menu was counts up the XP and gold and
        /// fills the XP bar, small loot hops over from the body, hunt and quest counters tick; then it is straight back
        /// to the room. (Level-ups, gear and bosses get the Victory card: ResultScreen.)
        /// </summary>
        void PayOut(BattleResult r)
        {
            var player = battle.Player;
            // Stacking loot (potions, hunt items) as one icon each, "x2".
            var stacks = new List<(ItemDef def, int qty)>();
            foreach (var g in r.Rewards.Items)
            {
                var at = stacks.FindIndex(s => s.def.Id == g.ItemId);
                if (at >= 0) stacks[at] = (stacks[at].def, stacks[at].qty + 1);
                else stacks.Add((Db.Item(g.ItemId), 1));
            }
            const float w = 520;
            var h = 98f + (stacks.Count > 0 ? 40 : 0) + r.Quests.Count * 26;
            var left = (Design.Width - w) / 2;
            var top = Design.Height - 34 - h;
            const float cx = Design.Width / 2;

            var layer = UiMotion.Layer(Root, "payout");
            // A click anywhere skips the wait.
            var hit = Ui.Rect(layer, 0, 0, Design.Width, Design.Height, new Color(0, 0, 0, 0), blocksClicks: true);
            hit.RegisterCallback<PointerDownEvent>(_ => { if (Time.time >= leavePayoutFrom) leavePayout?.Invoke(); });
            Felt.MakePatch(layer, left, top, w, h, 23, blocksClicks: false);
            UiMotion.SlideIn(layer, new Vector2(0, 90), 0.28f);

            void CountUp(Label text, double to, string suffix, float delay, string sound)
            {
                Anim.Float(0, (float)to, 0.4f, v => text.text = $"+{Math.Round(v)}{suffix}", Ease.CubicOut, delay).OnComplete(() =>
                {
                    text.text = $"+{JsMath.Str(to)}{suffix}";
                    if (to > 0 && sound != null) Sfx.Play(sound);
                    Anim.Float(1, 1.2f, 0.09f, s => text.style.scale = new Scale(new Vector3(s, s, 1)), Ease.Linear, yoyo: true);
                });
            }
            var xpText = Ui.Text(layer, cx - 110, top + 32, "+0 XP", 28, Felt.Good, true, 0.5f, 0.5f);
            var goldText = Ui.Text(layer, cx + 110, top + 32, "+0 gold", 28, Felt.Gold, true, 0.5f, 0.5f);
            CountUp(xpText, r.Rewards.Xp, " XP", 0.1f, null);
            CountUp(goldText, r.Rewards.Gold, " gold", 0.2f, "coin");

            // The XP bar fills from where it stood before this fight.
            var bar = new FeltBar(layer, left + 30, top + 68, w - 60, 22, Design.Hex(0xc9a227), "XP ", 31, 15);
            bar.SetValue(r.Before.Xp, r.Before.XpNeeded, false);
            Anim.After(0.3f, () => bar.SetValue(player.Xp, player.XpNeeded));

            // Small loot hops from where the monster fell to its place on the slip.
            var y = top + 98;
            if (stacks.Count > 0)
            {
                var step = Mathf.Min(170, (w - 60) / stacks.Count);
                for (int i = 0; i < stacks.Count; i++)
                {
                    var (def, qty) = stacks[i];
                    var x = cx + (i - (stacks.Count - 1) / 2f) * step;
                    var item = new VisualElement { pickingMode = PickingMode.Ignore };
                    Ui.Place(item, x, y + 8);
                    layer.Add(item);
                    var name = stacks.Count <= 3 ? $"{def.Name}{(qty > 1 ? $" x{qty}" : "")}" : qty > 1 ? $"x{qty}" : "";
                    ItemUi.DrawItemIcon(item, name != "" ? -step / 2 + 26 : 0, 0, 32, def);
                    if (name != "") Ui.Text(item, -step / 2 + 48, 0, name, 15, Felt.Text, false, 0, 0.5f, step - 52);
                    var from = new Vector2(EnemyX - x, GroundY - 60 - (y + 8));
                    item.style.opacity = 0;
                    Anim.Float(0, 1, 0.34f, t =>
                    {
                        item.style.opacity = Mathf.Clamp01(t * 4);
                        item.style.translate = new Translate(from.x * (1 - t), from.y * (1 - t) - 90 * Mathf.Sin(t * Mathf.PI));
                    }, Ease.QuadOut, 0.25f + i * 0.1f).OnComplete(() => Sfx.Play("click"));
                }
                y += 40;
            }
            for (int i = 0; i < r.Quests.Count; i++)
            {
                var q = r.Quests[i];
                var done = q.Count >= q.Target;
                var line = Ui.Text(layer, cx, y + 4 + i * 26, $"{q.Name}: {q.Goal} {q.Count}/{q.Target}{(done ? $"  ✔ Return to {q.TurnIn ?? "the quest giver"}" : "")}",
                    17, done ? Felt.Good : Felt.Gold, done, 0.5f, 0.5f);
                line.style.opacity = 0;
                Anim.Float(0, 1, 0.25f, a => line.style.opacity = a, Ease.Linear, 0.45f + i * 0.12f);
                if (done) Anim.After(0.45f + i * 0.12f, () => Sfx.Play("quest"));
            }

            var gone = false;
            leavePayout = () =>
            {
                if (gone) return;
                gone = true;
                GameRoot.I.Go(new RoomScreen(r.Back));
            };
            leavePayoutFrom = Time.time + 0.3f;
            // Long enough to read at either battle speed: x2 plays the slip faster but holds it about a second.
            var hold = 1.25f + (stacks.Count > 0 ? 0.3f : 0) + (r.Quests.Count > 0 ? 0.5f : 0);
            Anim.After(Anim.Speed > 1 ? (hold - 0.25f) * Anim.Speed : hold, () => leavePayout?.Invoke());
        }

        /// <summary>1st, 2nd, 3rd, 4th...</summary>
        static string Ordinal(int n)
        {
            var suffix = n % 100 >= 11 && n % 100 <= 13 ? "th" : (n % 10) switch { 1 => "st", 2 => "nd", 3 => "rd", _ => "th" };
            return $"{n}{suffix}";
        }
    }
}
