using System;
using System.Collections.Generic;
using System.Linq;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using Random = UnityEngine.Random;

namespace Drakepg
{
    /// <summary>
    /// A walkable screen (RoomScene.ts): move with WASD/arrows or by clicking, talk to NPCs, bump into monsters to
    /// fight. Characters and props are world sprites; names, prompts and menus are UI on top.
    /// </summary>
    public class RoomScreen : GameScreen
    {
        /// <summary>Characters are drawn a bit smaller on maps than in battle.</summary>
        const float MapScale = 0.85f;
        const float Edge = 36;
        /// <summary>Place names over the scene: cream Alegreya with an ink outline, like a map's lettering.</summary>
        static readonly Color MapLabel = Design.Hex(0xf6e7c1);
        static readonly Vector2 TalkRange = new Vector2(130, 80);
        static readonly Vector2 TouchRange = new Vector2(62, 34);
        /// <summary>Roaming monsters keep at least this far apart (x), unless they are on clearly different rows (y).</summary>
        static readonly Vector2 MobGap = new Vector2(150, 70);
        /// <summary>
        /// World order for exit arrows and other things drawn over everyone: above the room's front scene parts too
        /// (RoomLayers counts those up from 30000), so a near tree or fern never hides an exit.
        /// </summary>
        const int Overlay = 31000;
        const float LabelHeight = 21;
        /// <summary>
        /// Monster names that would lie on each other stack up (LabelLifts): the gap kept between two, how close sideways
        /// two already count as touching (so a name starts up before they meet), and how fast a name slides (px a second).
        /// </summary>
        const float LabelGap = 2, LabelNear = 24, LabelLiftSpeed = 200;
        static readonly Color EliteGlow = Design.Hex(0xffc23d);
        static readonly Color LuckyGlow = Design.Hex(0x7dffb0);
        static readonly Color LuckyText = Design.Css("#8dffbe");

        static readonly Dictionary<string, string> BlockerLabels = new Dictionary<string, string>
        {
            ["thorns"] = "Blocked by\nthorns", ["barricade"] = "Barricaded", ["reeds"] = "Flooded", ["snowdrift"] = "Snowed in",
        };

        static readonly Dictionary<string, string> BlockerBump = new Dictionary<string, string>
        {
            ["thorns"] = "A wall of thorns blocks the way.",
            ["barricade"] = "The road is barricaded. The Elder will know why.",
            ["reeds"] = "Deep water and thick reeds block the way.",
            ["snowdrift"] = "Snow is piled higher than your head. Someone in town might know a way through.",
        };

        static bool showedControls;

        class Actor
        {
            public Figure Fig;
            public float X, Y, Scale, Height, WalkT, Hop;
            public int Facing = 1;
            public bool Moving;
            public Label Label;
        }

        class Npc : Actor
        {
            public NpcDef Def;
            public Label Marker;
        }

        class Mob : Actor
        {
            public int Uid;
            public MonsterDef Def;
            public string Elite;
            public SpriteRenderer Aura;
            public Label Tag;
            public Transform Sparkle;
            /// <summary>idle, wander, alert, chase or run (a Lucky Impling running from you).</summary>
            public string State = "idle";
            public float Timer;
            public Vector2? Target;
            /// <summary>A monster that just wandered back neither notices nor touches you until then.</summary>
            public float CalmUntil;
            /// <summary>0 to 1 while it fades in (its aura and twinkles follow).</summary>
            public float Fade = 1;
            /// <summary>Its name's own spot this frame (Place), and how far up it is lifted off it so names don't lie on each other.</summary>
            public float PlainTop, Lift;
            public bool LiftSet;
        }

        class BossActor : Actor
        {
            public MonsterDef Def;
        }

        /// <summary>Things in a room you walk up to and use with E: a campfire, or something to look at.</summary>
        class Thing
        {
            public string Kind;
            public float X, Y;
            public InspectDef Def;
            public SpriteRenderer Star;
        }

        class ChestView
        {
            public Chest Data;
            public Transform Fig;
            public Transform Lid;
            public Hit Hit;
        }

        /// <summary>A clickable spot in the world (design px).</summary>
        class Hit
        {
            public Rect Area;
            public Action Click;
            public Action<bool> Hover;
            public int Order;
            public bool Hovered, Removed;
        }

        class Cutscene
        {
            public Action Next, Skip;
        }

        readonly RoomArrival data;
        RoomDef room;
        Actor player;
        /// <summary>The room's paper parts when it is built from parts (`RoomDef.Scene`), else null.</summary>
        RoomLayers layers;
        string playerGear = "";
        readonly List<Npc> npcs = new List<Npc>();
        /// <summary>The boxes of what stands still here (people, exit arrows and names): monsters and chests keep clear of them.</summary>
        readonly List<Rect> standing = new List<Rect>();
        readonly List<Mob> mobs = new List<Mob>();
        readonly List<Hit> hits = new List<Hit>();
        readonly List<Thing> things = new List<Thing>();
        BossActor boss;
        Hud hud;
        UiButton charBtn, invBtn;
        VisualElement pointsTag;
        Label pointsText;
        Anim.Handle charPulse;
        UiModal inventory, mapModal, spellbook;
        VisualElement labels, ui, tracker, prompt;
        /// <summary>The view's left edge in a room wider than the screen (always 0 in a one-screen room): it follows the hero.</summary>
        float viewX;
        /// <summary>What keeps to the screen while a wide room scrolls (the floating dust).</summary>
        Transform screenSpace;
        /// <summary>The room's width in design px (`RoomDef.Width`, one screen by default).</summary>
        float W => (float)(room.Width ?? Design.Width);
        /// <summary>Where the view wants to be: the hero in the middle, never past the room's ends.</summary>
        float ViewTarget => Mathf.Clamp(player.X - Design.Width / 2, 0, Mathf.Max(0, W - Design.Width));
        Label promptText;
        float wallBumpAt;
        bool bossAsked;
        Vector2? moveTarget;
        Npc pendingNpc;
        RoomExit pendingExit;
        Thing pendingThing;
        Cutscene cutscene;
        float safeUntil;
        bool leaving;
        float dustTimer;
        int nextUid = 1;
        /// <summary>This room's refill clock (RoomRefill, real seconds): when the next monster wanders back. Null while full.</summary>
        double? refillAt;
        float newsAt;
        ChestView chest;
        Hit pressed;
        readonly List<float> titleTaps = new List<float>();

        /// <summary>The dash's charges here (Rules/Dash.cs): free with no live monster in the room, else BALANCE.dash.charges.</summary>
        Dash dash;
        /// <summary>A burst under way: its whole move (design px, vertical already scaled as walking), the eased share done, its direction.</summary>
        bool dashing;
        Vector2 dashMove, dashDir;
        float dashDone;
        /// <summary>Where a burst toward a tapped spot stops (it arrives there, so a walk-and-talk still happens).</summary>
        Vector2? dashStop;
        /// <summary>The lean and stretch shown, 0 to 1: eased in at a burst's start, out after it.</summary>
        float dashLean;
        /// <summary>The room's quick bar (Ui/QuickBar.cs): Dash, Health Potion, Mana Potion, Recall Scroll.</summary>
        QuickBar quickBar;
        /// <summary>Dashes in this visit to `dashRoom` (a fight in the room is the same visit), for the play record's room line.</summary>
        static string dashRoom;
        static int dashCount;

        /// <summary>Dashes used in the visit to `roomId` just ended (PlayLog's room line), 0 for any other room.</summary>
        public static int DashesIn(string roomId) => roomId != null && roomId == dashRoom ? dashCount : 0;

        static IRng Rng => Dice.Rng;
        static Player P => Session.Player;
        float Now => Time.time;
        float Top => (float)room.Walk[0];
        float Bottom => (float)room.Walk[1];

        public RoomScreen(RoomArrival data) => this.data = data;

        public override void Enter()
        {
            room = Db.Room(data.RoomId);
            // Labels over heads sit under the menus: everything added to Root later draws above them.
            labels = Layer("labels");
            ui = Layer("ui");

            // The paper theatre test (World/Stage3D.cs, off unless Stage3D.On): Brindlemoor only. Its ground picture's
            // houses stand at row 560, the walk band's front is depth 1, the horizon high above (true sizes match today's).
            var stage = room.Id == "brindlemoor" ? Stage3D.Begin(this, Bottom, -400, W / 2) : null;
            if (room.Scene != null) layers = RoomLayers.Build(World, room.Scene, Design.Width / 2, 0, W);
            else Backdrop.Draw(World, room.Background, room.Backdrop);
            if (stage != null) Stage3DSetup.Room(stage, layers, W, 560);
            screenSpace = new GameObject("screen").transform;
            screenSpace.SetParent(World, false);
            if (room.Ambient != null) Fx.Ambient(screenSpace, room.Ambient);
            DrawExits();
            // A fight in the room doesn't end the visit; walking in again does (one campfire rest per visit).
            if (data.Via != "battle") Session.RestedAt = null;
            DrawThings();

            // Before the people: walking into a room can unlock a feature that brings one (the coach driver in a second town).
            var firstVisit = Travel.VisitRoom(P, room.Id);
            // Some people only show up once their chapter unlocks them (Hulda and her forge).
            foreach (var def in room.Npcs) if (def.Feature == null || Features.On(P, def.Feature)) AddNpc(def);
            SpawnPlayer();
            FollowView();
            layers?.Tick(player.X, 0, viewX);
            FadeExitNames(1);
            // A moment of safety on arrival so nothing jumps you mid-fade.
            if (data.Via != "spawn") safeUntil = Now + 1.2f;
            SpawnMonsters();
            SpawnBoss();
            // Full charges on entering (back from a fight too); free while no monster roams here.
            dash = new Dash(Db.B.Dash, mobs.Count == 0);
            BuildUi(data.Via != "battle");
            RefreshQuests();
            if (stage != null)
            {
                stage.Hero = () => player?.Fig;
                stage.FollowLabels(labels, prompt);
            }

            SaveLocation();
            PreloadNeighbours();
            // The record's room line counts the dashes of the visit it ends, so the count starts again only after it.
            PlayLog.EnterRoom(room.Id, data.Via);
            if (dashRoom != room.Id)
            {
                dashRoom = room.Id;
                dashCount = 0;
            }
            if (data.Via == "spawn" && data.Recalled)
            {
                Sfx.Play("recall");
                Fx.HealSparkles(World, player.X, player.Y, 0xffe9a8);
                Ui.Toast($"You arrive in {room.Name}.", Palette.TextGold);
            }
            // Waking after a lost fight (Travel.DeathOf): by a campfire he faces it, a warm glow as he gets up.
            if (data.Via == "spawn" && data.Woke)
            {
                if (room.Campfire != null) player.Facing = room.Campfire.X < player.X ? -1 : 1;
                Fx.HealSparkles(World, player.X, player.Y, 0xffb347);
            }
            // The visit is counted above either way, so a scene skipped with story text off never plays later.
            if (PlaysOpening(firstVisit, room, data.Via, Saves.StoryText))
            {
                // Wait out any popup, then play the room's opening lines (unless story text was switched off meanwhile).
                void Play()
                {
                    if (ModalOpen) Anim.After(0.3f, Play);
                    else if (Saves.StoryText) PlayFirstVisit();
                }
                Anim.After(0.6f, Play);
            }
            if (data.Via == "spawn" && data.Intro)
            {
                var elder = npcs.Find(n => n.Def.Role.Kind == "talk");
                // Wait out the "New!" popup (a new hero's first skill) so the greeting isn't skipped.
                void Greet()
                {
                    if (ModalOpen) Anim.After(0.3f, Greet);
                    else Interact(elder, true);
                }
                if (elder != null) Anim.After(0.5f, Greet);
            }
        }

        VisualElement Layer(string name)
        {
            var e = new VisualElement { name = name, pickingMode = PickingMode.Ignore };
            Ui.Place(e, 0, 0);
            Ui.Size(e, Design.Width, Design.Height);
            Root.Add(e);
            return e;
        }

        // --- Setup ---

        void SpawnPlayer()
        {
            float x, y;
            if (data.Via == "exit" && data.Side == "back")
            {
                // Step out of the doorway, just below it.
                x = data.HasX ? data.X : W / 2;
                y = Top + 24;
            }
            else if (data.Via == "exit" && data.Side == "down")
            {
                // Climb back up from the path at the bottom edge.
                x = data.HasX ? data.X : W / 2;
                y = Bottom - 24;
            }
            else if (data.Via == "exit")
            {
                x = data.Side == "left" ? Edge + 50 : W - Edge - 50;
                y = data.Y;
            }
            else
            {
                x = data.X;
                y = data.Y;
            }
            var fig = HeroFigure(x, y);
            player = MakeActor<Actor>(fig, x, y, (float)P.Look.Scale);
            playerGear = GearKey();
            if (data.Via == "exit") player.Facing = data.Side == "right" ? -1 : 1;
            ClampToWalk(player);
            Place(player);
        }

        void SpawnMonsters()
        {
            if (room.ZoneId == null) return;
            // The boss or gate guard (drawn after) stands where the room puts it: keep the chest and the monsters off it too.
            var bossId = room.Boss != null ? Travel.RoomBoss(P, room) : null;
            if (bossId != null) standing.AddRange(BossBoxes(Db.Monster(bossId), (float)room.Boss.X, (float)room.Boss.Y, Top, Bottom));
            var roaming = LayOut(out var chestData);
            foreach (var r in roaming) AddMob(r);
            StackLabels(0);
            if (chestData != null) AddChest(chestData);
        }

        /// <summary>Who stands where on arrival: the remembered or refilled monsters and chest, or a fresh fill, kept clear of everything.</summary>
        List<RoamingMonster> LayOut(out Chest chestOut)
        {
            var memory = Session.RoomMemory(room.Id);
            var count = room.MonsterCount ?? 0;
            var now = Time.realtimeSinceStartupAsDouble;
            refillAt = memory?.RefillAt;
            List<RoamingMonster> roaming = null;
            Chest chestData = null;
            if (data.Via == "battle")
            {
                var snap = Session.TakeRoom(room.Id);
                if (snap != null)
                {
                    // Beaten, or ran away (a Lucky Impling): either way it's gone.
                    var won = data.Outcome == "victory";
                    var gone = won || data.Outcome == "escaped";
                    roaming = snap.Monsters.ToList();
                    nextUid = snap.Monsters.Select(m => m.Uid).DefaultIfEmpty(0).Max() + 1;
                    // A beaten mimic is gone; a chest you didn't touch is still there.
                    chestData = won && snap.FightingUid == Monsters.MimicUid ? null : memory?.Chest;
                    // The room's clock stopped for the fight: it picks up where it was when the fight began...
                    if (refillAt is double due && snap.At > 0) refillAt = due + Math.Max(0, now - snap.At);
                    Refill(roaming, now, chestData);
                    // ...and starts now if this fight left the room short.
                    roaming.RemoveAll(m => gone && m.Uid == snap.FightingUid);
                    Refill(roaming, now, chestData);
                    if (data.Outcome == "fled")
                    {
                        safeUntil = Now + (float)Db.B.FleeGraceSeconds;
                        BlinkPlayer((float)Db.B.FleeGraceSeconds);
                    }
                    // A win gets the same calm as running away (no blink: the blink means you fled).
                    if (won || data.Outcome == "escaped") safeUntil = Now + (float)Db.B.FleeGraceSeconds;
                }
            }
            if (roaming == null && memory != null)
            {
                // Back in a room you cleared: the dead stay dead, and one monster wandered back per `respawnSeconds`
                // of the room's clock (RoomRefill), which kept running while you were away.
                roaming = memory.Monsters.Select(m => new RoamingMonster { Uid = m.Uid, MonsterId = m.MonsterId, Elite = m.Elite, X = m.X, Y = m.Y }).ToList();
                chestData = memory.Chest;
                nextUid = roaming.Select(m => m.Uid).DefaultIfEmpty(0).Max() + 1;
                var missing = Math.Max(0, count - roaming.Count);
                var had = roaming.Count;
                var back = Refill(roaming, now, chestData);
                // Fully refilled while you were away: another chance at a chest.
                var rolled = chestData == null && missing > 0 && back >= missing;
                if (rolled) chestData = NewChest(roaming);
                Rearrange(roaming, had, chestData, rolled);
            }

            if (roaming == null)
            {
                roaming = new List<RoamingMonster>();
                refillAt = null;
                for (int i = 0; i < count; i++) roaming.Add(NewRoamer(roaming, null));
                chestData = NewChest(roaming, true);
                // Testing: a new character's first monster room has a Lucky Impling.
                if (Session.LuckyNext && roaming.Count > 0 && !roaming.Any(m => Monsters.IsLucky(m.MonsterId)))
                {
                    Session.LuckyNext = false;
                    var last = roaming[roaming.Count - 1];
                    roaming[roaming.Count - 1] = new RoamingMonster { Uid = last.Uid, MonsterId = Monsters.LuckyId, X = last.X, Y = last.Y };
                }
                // A side room's own chest stays where the room puts it; a rolled one may move.
                Rearrange(roaming, 0, chestData, room.Chest == null);
            }
            // Give some room: nobody stays right next to you when you arrive. Back from a fight (won or fled)
            // they stand a little past the range they notice you from, so the next fight is one you walk into.
            var space = data.Via == "battle" ? (float)Db.B.MonsterAggroRange + 40 : 260;
            bool Out(float v) => v < 80 || v > W - 80;
            bool Clear(RoamingMonster m, float x) => !Out(x) && ClearAt(m, x, (float)m.Y, roaming, chestData) >= ClearGap;
            foreach (var m in roaming)
            {
                if (Math.Abs(m.X - player.X) >= space) continue;
                var away = m.X < player.X ? -1 : 1;
                float x = player.X + away * space, flip = player.X - away * space;
                // Straight out (or the other side), clear of everything. Neither clear: a clear spot that far from you elsewhere.
                float? to = Clear(m, x) ? x : Clear(m, flip) ? flip : (float?)null;
                if (to.HasValue) m.X = to.Value;
                else
                {
                    var p = SpotFor(m, roaming, chestData, space);
                    m.X = p.x;
                    m.Y = p.y;
                }
            }
            chestOut = chestData;
            return roaming;
        }

        /// <summary>A freshly spawned roaming monster (maybe an Elite, at most `BALANCE.elite.maxPerRoom` per room).</summary>
        RoamingMonster NewRoamer(List<RoamingMonster> taken, Chest chestData, float? minFromPlayer = null)
        {
            // Which monster first, then a spot that fits it (figure and name clear of the room, the chest and the others).
            var r = RollRoamer(taken);
            var p = SpotFor(r, taken, chestData, minFromPlayer);
            r.X = p.x;
            r.Y = p.y;
            return r;
        }

        /// <summary>Which monster comes (not placed yet).</summary>
        RoamingMonster RollRoamer(List<RoamingMonster> taken)
        {
            var zone = Db.Zone(room.ZoneId);
            // Monsters are visible, so tougher ones can appear; their level label warns you.
            // Now and then a Lucky Impling instead (at most one per room).
            if (!taken.Any(m => Monsters.IsLucky(m.MonsterId)) && Monsters.RollLucky(Rng))
                return new RoamingMonster { Uid = nextUid++, MonsterId = Monsters.LuckyId };
            var monsterId = Rng.WeightedPick(zone.Encounters, e => e.Weight).MonsterId;
            var elites = taken.Count(m => m.Elite != null);
            var elitesOn = (Features.On(P, "elites") && Monsters.EliteAllowed(Db.Monster(monsterId), P.Level)) || Cheats.Elites;
            var elite = elitesOn && (elites < Db.B.Elite.MaxPerRoom || Cheats.Elites)
                ? Monsters.RollElite(Rng, Quests.WantsElite(P) || Guild.HuntWantsElite(P))
                : null;
            return new RoamingMonster { Uid = nextUid++, MonsterId = monsterId, Elite = elite };
        }

        /// <summary>
        /// A spot where `r` may fade in while you are in the room: clear of everything and outside the range monsters
        /// notice you from. Null when there is none right now (it waits and tries again).
        /// </summary>
        Vector2? SpotWhileHere(RoamingMonster r, List<RoamingMonster> roaming, Chest c)
        {
            var aggro = (float)Db.B.MonsterAggroRange;
            var p = SpotFor(r, roaming, c, aggro);
            var far = Math.Abs(p.x - player.X) >= aggro;
            return far && ClearAt(r, p.x, p.y, roaming, c) >= ClearGap ? p : (Vector2?)null;
        }

        /// <summary>Run the room's refill clock (RoomRefill) up to `now`: add the monsters that came back (clear of `chestData`). Returns how many.</summary>
        int Refill(List<RoamingMonster> roaming, double now, Chest chestData, float? minFromPlayer = null)
        {
            var add = RoomRefill.Step(ref refillAt, now, roaming.Count, room.MonsterCount ?? 0, Db.B.RespawnSeconds);
            for (int i = 0; i < add; i++) roaming.Add(NewRoamer(roaming, chestData, minFromPlayer));
            return add;
        }

        /// <summary>The monster due back while you are here, rolled once and held until it has a spot.</summary>
        RoamingMonster comingBack;
        float comingBackTry;

        /// <summary>
        /// While you are in the room: a monster due on its clock fades in somewhere clear and outside the range it would
        /// notice you from (it waits out open menus, like the others). No such spot right now: it waits, a few tries a second.
        /// </summary>
        void RefillWhileHere()
        {
            if ((room.MonsterCount ?? 0) <= 0) return;
            var now = Time.realtimeSinceStartupAsDouble;
            if (!(refillAt is double due) || due > now || Now < comingBackTry) return;
            comingBackTry = Now + 0.25f;
            var roaming = Roamers();
            if (roaming.Count >= room.MonsterCount)
            {
                RoomRefill.Step(ref refillAt, now, roaming.Count, room.MonsterCount ?? 0, Db.B.RespawnSeconds);
                return;
            }
            comingBack ??= RollRoamer(roaming);
            var spot = SpotWhileHere(comingBack, roaming, chest?.Data);
            if (!spot.HasValue) return;
            // One comes back per due time on the room's clock; any others due are placed on the next tries.
            RoomRefill.Step(ref refillAt, due, roaming.Count, room.MonsterCount ?? 0, Db.B.RespawnSeconds);
            comingBack.X = spot.Value.x;
            comingBack.Y = spot.Value.y;
            AddMob(comingBack, true);
            comingBack = null;
        }

        /// <summary>Maybe a treasure chest, placed away from the monsters. A side room's own chest is always there on its first fill.</summary>
        Chest NewChest(List<RoamingMonster> taken, bool first = false)
        {
            if (!Features.On(P, "chests")) return null;
            // A sure chest with nothing named in it (Fallen Oak's) stands once per hero: its chest key, once opened, keeps it away.
            if (first && room.Chest != null && (room.Chest.Prize != null || !Prizes.Taken(P, Prizes.ChestKey(room.Id)))) return new Chest { X = room.Chest.X, Y = room.Chest.Y, Mimic = false, Book = room.Chest.Book };
            var roll = Monsters.RollChest(Rng);
            if (roll == null) return null;
            var pos = ChestSpot(taken);
            return new Chest { X = pos.x, Y = pos.y, Mimic = roll.Value && Features.On(P, "mimics") };
        }

        List<RoamingMonster> Roamers() =>
            mobs.Select(x => new RoamingMonster { Uid = x.Uid, MonsterId = x.Def.Id, Elite = x.Elite, X = x.X, Y = x.Y }).ToList();

        /// <summary>The pictures of the rooms next door (backgrounds, people, the monsters that live there) load in the background now.</summary>
        void PreloadNeighbours()
        {
            foreach (var exit in room.Exits)
            {
                if (Travel.ExitHidden(P, exit) || !Db.HasRoom(exit.To)) continue;
                var next = Db.Room(exit.To);
                Art.Preload(Art.Pick(next.Background));
                foreach (var npc in next.Npcs) Art.Preload(Art.Pick(npc.Look?.Art));
                if (next.ZoneId != null) foreach (var e in Db.Zone(next.ZoneId).Encounters) Art.Preload(Art.Pick(Db.Monster(e.MonsterId).Look?.Art));
                if (next.Boss != null) Art.Preload(Art.Pick(Db.Monster(next.Boss.MonsterId).Look?.Art));
            }
        }

        /// <summary>Keep this room's survivors and chest for when you come back.</summary>
        void RememberRoom()
        {
            if (room.ZoneId == null) return;
            Session.RememberRoom(room.Id, new RoomMemory { Monsters = Roamers(), Chest = chest?.Data, RefillAt = refillAt });
        }

        // --- Treasure chests ---

        /// <summary>A drawn chest. Mimics give themselves away a little: they breathe, and now and then their lid twitches.</summary>
        void AddChest(Chest c)
        {
            float x = (float)c.X, y = (float)c.Y;
            var fig = new GameObject("chest").transform;
            fig.SetParent(World, false);
            fig.position = Design.World(x, y);
            var order = Design.Depth(y);
            var body = Shapes.Create(fig, x, y, order);
            body.Ellipse(new Color(0, 0, 0, 0.35f), 0, 0, 90, 18);
            body.Rect(Design.Hex(0x8d5a2b), -38, -49, 76, 46).StrokeRect(Design.Hex(0x3e2723), 3, -38, -49, 76, 46);
            body.Rect(Design.Hex(0xd4a017), -38, -30, 76, 8);
            Shapes teeth = null;
            if (c.Mimic)
            {
                teeth = Shapes.Create(fig, x, y, order + 1, "teeth");
                for (int i = -3; i <= 3; i++) teeth.Tri(Design.Hex(0xf5f0e1), i * 10 - 4, -41, i * 10, -34, i * 10 + 4, -41);
                teeth.Alpha = 0;
            }
            var lid = Shapes.Create(fig, x, y - 52, order + 2, "lid");
            lid.Rect(Design.Hex(0x9c6631), -40, -11, 80, 22).StrokeRect(Design.Hex(0x3e2723), 3, -40, -11, 80, 22);
            lid.Rect(Design.Hex(0xd4a017), -40, -3, 80, 6);
            var lockShape = Shapes.Create(fig, x, y - 40, order + 3, "lock");
            lockShape.Rect(Design.Hex(0xf1c40f), -6, -7, 12, 14).StrokeRect(Design.Hex(0x3e2723), 2, -6, -7, 12, 14);
            var view = new ChestView { Data = c, Fig = fig, Lid = lid.transform };
            if (c.Mimic)
            {
                Anim.Float(1, 1.04f, 1.1f, s => { if (fig != null) fig.localScale = new Vector3(1, s, 1); }, Ease.SineInOut, repeat: -1, yoyo: true);
                void Twitch()
                {
                    if (fig == null || chest != view) return;
                    if (Math.Abs(player.X - x) <= 360)
                    {
                        teeth.Alpha = 1;
                        Anim.Float(0, 1, 0.12f, t =>
                        {
                            if (lid == null) return;
                            lid.transform.localPosition = new Vector3(0, (52 + 8 * t) / Design.PixelsPerUnit, 0);
                            lid.transform.localRotation = Quaternion.Euler(0, 0, 8 * t);
                        }, Ease.Linear, yoyo: true).OnComplete(() => { if (teeth != null) teeth.Alpha = 0; });
                    }
                    Anim.After(3.2f, Twitch);
                }
                Anim.After(3.2f, Twitch);
            }
            else
            {
                void Glint()
                {
                    if (fig == null || chest != view) return;
                    Fx.HitSparks(World, x + 20, y - 50, false, false);
                    Anim.After(2.6f, Glint);
                }
                Anim.After(2.6f, Glint);
            }
            view.Hit = AddHit(x, y - 35, 100, 80, () =>
            {
                if (ModalOpen || leaving) return;
                pendingNpc = null;
                pendingExit = null;
                moveTarget = new Vector2(x + (player.X < x ? -40 : 40), y);
            }, order + 4);
            chest = view;
        }

        /// <summary>
        /// "New!": systems this chapter just opened, shown once each. Skills get no "New!" card any more (a level's skill came
        /// on its book's card, OfferLevelBook; a book read in the bag said so there): a new one is marked seen quietly, carried
        /// if a slot is free, and its battle button glows "New" until it is pressed once (Books.GlowsNow).
        /// </summary>
        void ShowNews()
        {
            var news = Features.Unseen(P);
            if (!news.Any) return;
            Features.MarkSeen(P, news);
            PlayLog.News(news.Features.Select(f => f.Id), news.Skills.Select(s => s.Id));
            Save(false);
            if (news.Features.Count == 0) return;
            var cards = news.Features.Select(f => new NewsItem { Title = f.Name, Text = f.Text, Picture = f.Picture, Color = Palette.TextGold }).ToList();
            Sfx.Play("quest");
            NewsCard(cards, 0);
        }

        /// <summary>
        /// A pick of three he earned and left the game on (BlockBooks.Owed, a key in Prizes) comes back here, at a quiet
        /// moment, while map fights are block fights (BookPick.Offer).
        /// </summary>
        void OfferOwedPick()
        {
            if (ModalOpen || leaving || !BlockMode.Fights) return;
            var key = BlockBooks.Owed(P);
            if (key == null) return;
            moveTarget = null;
            BookPick.Offer(P, key, Refresh);
        }

        /// <summary>
        /// A level skill's book, when one is due (Books.HandOverLevelBook: its level reached, the last level book read and
        /// Balance.Books.LevelWait won fights since): into the bag, and one card at a quiet moment in the room with the skill,
        /// what it does, when to press it, and Read (learns it on the spot) or Later (the book waits in the bag, which is
        /// marked until it is read there). One book at a time, so at most one card after a fight.
        /// </summary>
        void OfferLevelBook()
        {
            if (ModalOpen || leaving) return;
            // A block hero's level books: only those that give a block book (docs/BOOKS_SPEC.md 6).
            var s = Books.HandOverLevelBook(P, BlockMode.Fights);
            if (s == null) return;
            moveTarget = null;
            PlayLog.BookGiven(s.Id, P.Level);
            Save(false);
            // The sheet's hint no longer says this book is coming: it names what is next.
            hud.Refresh(P);
            var bookId = Books.BookId(s.Id);
            const float w = 620, h = 500;
            void Later()
            {
                newsNext = null;
                Ui.Toast($"The book waits in your bag ({Controls.Label("bag")})", Palette.TextDim);
                Refresh();
            }
            // A block hero's card shows the block book it gives (BookPick.LevelCard), not the old skill.
            if (BlockMode.Fights && BlockBooks.LevelBlock(P, s.Id) is BlockMove given)
            {
                void ReadBlock()
                {
                    newsNext = null;
                    if (Books.ReadBook(P, bookId) == "ok")
                    {
                        Features.MarkSeen(P, new Features.News { Skills = { s } });
                        PlayLog.BookRead(s.Id, "card");
                        Sfx.Play("levelup");
                        BlockChoicePanel.SayIfBlock(P, s);
                        Save(false);
                    }
                    Refresh();
                }
                UiModal card = null;
                card = BookPick.LevelCard(P, s, given, ReadBlock, Later);
                newsNext = () => card.Close(ReadBlock);
                Sfx.Play("quest");
                return;
            }
            var modal = new UiModal(w, h, "New skill book", Later, log: "level_book");
            var box = modal.Content;
            // The book, and the skill it teaches.
            var frame = Ui.Rect(box, (w - 340) / 2, 66, 340, 150, new Color(0, 0, 0, 0.1f), 8, 3, Felt.Text);
            ItemUi.DrawItemIcon(frame, 85, 72, 104, Db.Item(bookId));
            Ui.Text(frame, 167, 72, "→", 34, Palette.TextDim, true, 0.5f, 0.5f);
            var icon = SkillUi.Icon(s);
            Felt.Icon(frame, 250 - 52, 72 - 52, 104, Felt.HasIcon(icon) ? icon : "book");
            // The card's own title already says "New skill book": here only the skill's name.
            var title = Ui.Text(box, w / 2, 252, s.Name, 26, Palette.TextMagic, true, 0.5f, 0.5f);
            Fonts.Title(title);
            var element = s.Element != null && s.Element != "weapon" ? $"  ·  {Db.Data.ElementLabels[s.Element]}" : "";
            var cd = s.Cooldown > 0 ? $"  ·  cooldown {s.Cooldown}" : "";
            Ui.Text(box, w / 2, 282, BlockMode.Fights ? (element + cd).TrimStart(' ', '·') : $"{s.MpCost} MP{element}{cd}", 16, Palette.TextDim, false, 0.5f, 0.5f);
            // What it does and when to press it (from its kind), and a note when the battle slots are full: stacked, so a
            // two-line description pushes the rest down.
            var lines = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Place(lines, 40, 304);
            lines.style.width = w - 80;
            box.Add(lines);
            void Line(string t, float size, Color color, bool bold, float gap)
            {
                var l = FlowText(t, size, color, bold, gap);
                l.style.unityTextAlign = TextAnchor.UpperCenter;
                lines.Add(l);
            }
            Line(s.FullDescription, 17, Palette.Text, false, 12);
            Line(Books.WhenToPress(s), 17, Palette.TextGold, true, 10);
            // A book that also gives a block for the row says so.
            if (BlockMode.Fights && BlockBooks.GivenBy(P.Data.ClassId, s.Id) is BlockMove block)
                Line($"It also gives you the {block.Name} block.", 16, Palette.Text, true, 10);
            if (P.Data.Loadout.Count >= Db.B.SkillSlots)
                Line($"Your {Db.B.SkillSlots} skill slots are full: carry it from the Spellbook ({Controls.Label("spellbook")}).", 15, Palette.TextDim, false, 0);
            void Read()
            {
                newsNext = null;
                if (Books.ReadBook(P, bookId) == "ok")
                {
                    // Learned now: seen, carried if a slot is free, and "New" on its battle button until pressed once.
                    Features.MarkSeen(P, new Features.News { Skills = { s } });
                    PlayLog.BookRead(s.Id, "card");
                    Sfx.Play("levelup");
                    Ui.Toast($"Learned {s.Name}!", Palette.TextMagic);
                    BlockChoicePanel.SayIfBlock(P, s);
                    Save(false);
                }
                Refresh();
            }
            // E / Space / Enter read it, Esc is Later; a key counts only a quarter second after the card is up (no card
            // waved away unseen by a key still being pressed for the fight's end).
            var read = UiKeys.Confirm(new UiButton(box, w / 2 - 110, h - 46, "Read", () => modal.Close(Read), 190, 50), 0.25f);
            var later = UiKeys.Cancel(new UiButton(box, w / 2 + 110, h - 46, "Later", () => modal.Close(Later), 160, 44, 18));
            // Long lines push the buttons down and the card grows (the same rule as a talk: text stays clear of the key tags).
            lines.RegisterCallback<GeometryChangedEvent>(_ =>
            {
                modal.Grow(UiModal.PushFor(lines.layout.yMax, h - 46 - 25 + modal.Grown));
                read.style.top = h - 46 - 25 + modal.Grown;
                later.style.top = h - 46 - 22 + modal.Grown;
            });
            newsNext = () => modal.Close(Read);
            Sfx.Play("quest");
        }

        /// <summary>
        /// The hero (this play session's Player) and the perk level the picker was last opened for by itself. Kept across
        /// rooms and fights, not saved: a closed picker isn't asked again until a new perk level is reached (or the game restarts).
        /// </summary>
        static Player perksAskedOf;
        static int perksAskedAt;

        /// <summary>The highest of the class's perk levels the hero has reached (0: none yet).</summary>
        public static int PerkLevelReached(Player p) =>
            Perks.Pairs(p).Where(pair => pair.Level <= p.Level).Select(pair => pair.Level).DefaultIfEmpty(0).Max();

        /// <summary>
        /// Whether the room opens the perk picker by itself: a pick is owed and the hero has reached a perk level above
        /// `askedAt` (the one it was last opened for; 0: never). Closing it picks nothing; the pick stays owed, on the
        /// room's tag and in the Character panel.
        /// </summary>
        public static bool PerkAskDue(Player p, int askedAt) => Perks.Pending(p) != null && PerkLevelReached(p) > askedAt;

        /// <summary>
        /// A level-up perk is owed: once the "New!" cards are done and nothing else is open, the picker opens, once per
        /// perk level reached (PerkAskDue), not on every room entry.
        /// </summary>
        void AskPerks()
        {
            if (ModalOpen || leaving || !PerkAskDue(P, perksAskedOf == P ? perksAskedAt : 0)) return;
            perksAskedOf = P;
            perksAskedAt = PerkLevelReached(P);
            moveTarget = null;
            PerkPanel.OpenPick(P, () =>
            {
                Save(false);
                Refresh();
            });
        }

        class NewsItem
        {
            public string Title, Sub, Text, Icon;
            public FeaturePicture Picture;
            public Color Color;
        }

        /// <summary>The "New!" or skill book card on screen and what its main button does (the test tools turn it), or null.</summary>
        Action newsNext;

        /// <summary>
        /// One "New!" card: its picture, name and what it does, then Next (the last one: Got it). X and Esc go to the
        /// next card too, so closing early loses nothing; each card opens as the last closes, so nothing waiting on
        /// the popup (the elder's greeting, a room's opening lines) starts in between. `heading` is the sheet's title
        /// ("New!", or "Found!" for a chest's named piece).
        /// </summary>
        void NewsCard(List<NewsItem> cards, int i, string heading = "New!")
        {
            var c = cards[i];
            var last = i == cards.Count - 1;
            void Next()
            {
                newsNext = null;
                if (last) Refresh();
                else NewsCard(cards, i + 1, heading);
            }
            // Tall enough for four lines of text (a long skill plus the slots-full note) above the button.
            const float w = 640, h = 610, picW = 480, picH = 300;
            var modal = new UiModal(w, h, heading, Next, log: "news");
            var box = modal.Content;
            NewsPicture(box, (w - picW) / 2, 70, picW, picH, c);
            var title = Ui.Text(box, w / 2, 402, c.Title, 26, c.Color, true, 0.5f, 0.5f);
            Fonts.Title(title);
            var y = 428f;
            if (c.Sub != null)
            {
                Ui.Text(box, w / 2, y + 4, c.Sub, 16, Palette.TextDim, false, 0.5f, 0.5f);
                y += 22;
            }
            Ui.Text(box, w / 2, y, c.Text, 17, Palette.Text, false, 0.5f, 0, wrap: 560, align: TextAnchor.UpperCenter);
            if (cards.Count > 1) Ui.Text(box, 40, h - 44, $"{i + 1} of {cards.Count}", 17, Palette.TextDim, false, 0, 0.5f);
            UiKeys.Confirm(new UiButton(box, w / 2, h - 44, last ? "Got it" : "Next", () => modal.Close(Next), 180, 48));
            newsNext = () => modal.Close(Next);
        }

        /// <summary>A card's picture in a frame: a snapshot of the game fills it; a figure, items or a skill's drawing stand on a darker sheet.</summary>
        static void NewsPicture(VisualElement parent, float x, float y, float w, float h, NewsItem c)
        {
            var frame = Ui.Rect(parent, x, y, w, h, new Color(0, 0, 0, 0.1f), 8, 3, Felt.Text);
            frame.style.overflow = Overflow.Hidden;
            // Inside the 3 px border.
            float iw = w - 6, ih = h - 6, cx = iw / 2, cy = ih / 2;
            var p = c.Picture;
            if (p?.Art != null && Art.Has(p.Art))
            {
                var size = Art.Size(Art.Get(p.Art));
                var aspect = size.y > 0 ? size.x / size.y : 1;
                if (Mathf.Abs(aspect - w / h) < 0.05f) Ui.Image(frame, 0, 0, iw, ih, p.Art);
                else
                {
                    // A figure: feet near the bottom, as tall as fits.
                    var fh = Mathf.Min(ih - 30, (iw - 40) / aspect);
                    Ui.Image(frame, cx, ih - 12, fh * aspect, fh, p.Art, 0.5f, 1);
                }
                return;
            }
            if (p?.Items != null && p.Items.Count > 0)
            {
                var n = p.Items.Count;
                for (int k = 0; k < n; k++)
                {
                    var ix = cx + (k - (n - 1) / 2f) * 200;
                    Ui.Rect(frame, ix - 70, cy - 70, 140, 140, new Color(0, 0, 0, 0.12f), 12, 3, p.Sigil != null ? ItemUi.SigilColors[p.Sigil].Color : Felt.Text);
                    var icon = ItemUi.DrawItemIcon(frame, ix, cy, 110, Db.Item(p.Items[k]));
                    if (p.Sigil != null) ItemUi.AnimateSigilIcon(icon, p.Sigil, 110);
                }
                if (n == 2) Felt.Icon(frame, cx - 24, cy - 24, 48, "swap");
                return;
            }
            if (Felt.HasIcon(c.Icon)) Felt.Icon(frame, cx - 90, cy - 90, 180, c.Icon);
        }

        static Label FlowText(string text, float size, Color color, bool bold, float gapBelow)
        {
            var l = new Label(text) { pickingMode = PickingMode.Ignore };
            l.style.fontSize = size;
            l.style.color = color;
            l.style.unityFontStyleAndWeight = bold ? FontStyle.Bold : FontStyle.Normal;
            l.style.whiteSpace = WhiteSpace.Normal;
            l.style.marginLeft = l.style.marginRight = l.style.marginTop = 0;
            l.style.paddingLeft = l.style.paddingRight = l.style.paddingTop = l.style.paddingBottom = 0;
            l.style.marginBottom = gapBelow;
            return l;
        }

        /// <summary>Walking into a chest opens it.</summary>
        void CheckChest()
        {
            var c = chest;
            if (c == null || ModalOpen) return;
            if (Math.Abs(player.X - c.Data.X) > 56 || Math.Abs(player.Y - c.Data.Y) > 34)
            {
                chestFullTold = false;
                return;
            }
            // A side room's sure chest may hold a named piece (one per hero) on top of its usual loot. It goes into the bag first,
            // the real way (unforced, Power 0): with no room the chest stays shut with nothing taken, said once per visit to it
            // (this runs every frame), and it opens by itself as soon as a slot is free.
            var prize = !c.Data.Mimic && room.Chest != null ? Prizes.ChestPrize(P, room) : null;
            if (prize != null)
            {
                // (Nothing is logged or tried while the bag is full: this runs every frame.)
                var fits = P.FreeSlots > 0;
                if (fits)
                {
                    PlayLog.Cause("chest");
                    fits = P.Receive(new ItemGrant { ItemId = prize });
                }
                if (!fits)
                {
                    if (!chestFullTold)
                    {
                        chestFullTold = true;
                        moveTarget = null;
                        Sfx.Play("denied");
                        Ui.Toast("Bag full. Make room and open it again.", Palette.TextBad);
                    }
                    return;
                }
                Prizes.TakeChestPrize(P, room);
            }
            chestFullTold = false;
            if (!c.Data.Mimic && room.Chest != null && room.Chest.Prize == null && c.Data.X == room.Chest.X && c.Data.Y == room.Chest.Y) Prizes.Take(P, Prizes.ChestKey(room.Id));
            chest = null;
            RemoveHit(c.Hit);
            if (c.Data.Mimic)
            {
                SpringMimic(c);
                return;
            }
            var rewards = Monsters.RollChestLoot(Db.Zone(room.ZoneId), Rng, Features.SigilCap(P) != null, Features.On(P, "materials"), Features.SigilCap(P) ?? "eclipse", BlockMode.Fights);
            var book = c.Data.Book != null ? Books.ChestBook(P, room) : null;
            if (book != null) rewards.Items.Add(new ItemGrant { ItemId = book });
            PlayLog.Cause("chest");
            var (_, lost) = P.GrantRewards(rewards, book != null);
            Sfx.Play("quest");
            var lid = c.Lid;
            var lidFrom = lid.localPosition;
            Anim.Float(0, 1, 0.22f, t =>
            {
                if (lid == null) return;
                lid.localPosition = lidFrom + new Vector3(0, 18 * t / Design.PixelsPerUnit, 0);
                lid.localRotation = Quaternion.Euler(0, 0, 25 * t);
            });
            Fx.HealSparkles(World, (float)c.Data.X, (float)c.Data.Y, 0xffd34d);
            var fig = c.Fig;
            Anim.Float(1, 0, 0.4f, a =>
            {
                if (fig == null) return;
                foreach (var s in fig.GetComponentsInChildren<Shapes>()) s.Alpha = a;
            }, Ease.Linear, 0.9f).OnComplete(() => { if (fig != null) UnityEngine.Object.Destroy(fig.gameObject); });
            var items = rewards.Items.Where(g => !lost.Contains(g)).ToList();
            // Stacks read as "Iron Scrap x2".
            var counts = new Dictionary<string, int>();
            var order = new List<string>();
            var names = new List<string>();
            foreach (var g in items)
            {
                var def = Db.Item(g.ItemId);
                if (g.Rolls != null) names.Add(ItemUi.LootName(def, g.Traits()));
                else
                {
                    if (!counts.ContainsKey(def.Name))
                    {
                        counts[def.Name] = 0;
                        order.Add(def.Name);
                    }
                    counts[def.Name]++;
                }
            }
            foreach (var n in order) names.Add(counts[n] > 1 ? $"{n} x{counts[n]}" : n);
            Ui.Toast("Treasure!", Palette.TextGold);
            Ui.Toast(string.Join("   ", new[] { $"+{rewards.Gold} gold" }.Concat(names)), Palette.TextGood);
            if (lost.Count > 0) Ui.Toast($"Bag full! {lost.Count} left behind", Palette.TextBad);
            _ = Fx.CoinShower(World, new Vector2((float)c.Data.X, (float)c.Data.Y - 60), new Vector2(320, 40), (int)Math.Ceiling(rewards.Gold / 8), () => Sfx.Play("coin"));
            Refresh();
            if (prize != null) ShowFound(prize);
        }

        /// <summary>The bag-full line has been said for the chest he stands at (the chest is checked every frame).</summary>
        bool chestFullTold;

        /// <summary>
        /// "Found!": the named piece a chest gave, as a "New!"-style card: its picture, its name, "One of a kind", then its
        /// plain numbers and its boon line (the item card's own lines, Power 0 like the piece in the bag).
        /// </summary>
        void ShowFound(string itemId)
        {
            var def = Db.Item(itemId);
            moveTarget = null;
            var card = new NewsItem
            {
                Title = def.Name, Sub = ItemUi.OneOfAKind, Color = Palette.TextGold,
                Text = string.Join(((char)10).ToString(), ItemUi.ItemLines(def, new GearTraits()).Where(l => !string.IsNullOrEmpty(l))),
                Picture = new FeaturePicture { Items = new List<string> { itemId } },
            };
            NewsCard(new List<NewsItem> { card }, 0, "Found!");
        }

        /// <summary>It was a mimic: it jumps up, and the fight starts.</summary>
        void SpringMimic(ChestView c)
        {
            if (leaving) return;
            leaving = true;
            ShowPrompt(false);
            Sfx.Play("warning");
            Ui.Toast("The chest has teeth!", Palette.TextBad);
            GameRoot.I.Shake(0.3f, 15);
            var fig = c.Fig;
            var home = fig.position;
            Anim.Float(0, -30, 0.16f, v => { if (fig != null) fig.position = home + new Vector3(0, -v / Design.PixelsPerUnit, 0); }, Ease.CubicOut, repeat: 1, yoyo: true);
            // Remember the room with the mimic still in it, in case you run away.
            Session.SaveRoom(new RoomSnapshot { RoomId = room.Id, FightingUid = Monsters.MimicUid, Monsters = Roamers(), At = Time.realtimeSinceStartupAsDouble });
            chest = new ChestView { Data = c.Data, Fig = fig, Lid = c.Lid };
            RememberRoom();
            SaveLocation();
            var setup = new BattleSetup { ZoneId = room.ZoneId, MonsterId = "mimic", Mimic = true, RoomId = room.Id, X = player.X, Y = player.Y };
            Anim.After(0.65f, () => GameRoot.I.Go(MapFight.Screen(setup), 0.2f));
        }

        // --- Where things stand: one gap rule for monsters, chests, people and exits ---

        /// <summary>Drawn room (design px) kept between two things in a room, edge to edge.</summary>
        public const float ClearGap = 20;

        /// <summary>A line of map lettering's width (design px), on the generous side of the drawn text.</summary>
        public static float TextWidth(string text, float size) => text.Length * size * 0.52f;

        /// <summary>The gap between two boxes, edge to edge: the larger of the across and the up-down gap (negative when they overlap).</summary>
        public static float Gap(Rect a, Rect b) =>
            Math.Max(Math.Max(a.xMin - b.xMax, b.xMin - a.xMax), Math.Max(a.yMin - b.yMax, b.yMin - a.yMax));

        static float Gap(IList<Rect> a, IList<Rect> b)
        {
            var g = float.PositiveInfinity;
            foreach (var x in a)
                foreach (var y in b)
                    g = Math.Min(g, Gap(x, y));
            return g;
        }

        /// <summary>A figure's drawn size before scaling (as Figure draws art without a weapon, or its stand-in shape).</summary>
        public static Vector2 FigureSize(Look look)
        {
            var key = Art.Pick(look.Art);
            if (key == null) return look.Shape == "humanoid" ? new Vector2(60, 200) : new Vector2(130, 140);
            var size = Art.Size(Art.Get(key));
            return size * Mathf.Min(Figure.ArtHeight / size.y, Figure.ArtMaxWidth / size.x);
        }

        /// <summary>How much bigger things draw lower on screen (as Place sizes them).</summary>
        static float DepthScale(float y, float top, float bottom) => 0.9f + 0.1f * Mathf.Clamp01((y - top) / (bottom - top));

        /// <summary>A roaming monster's name line. A shape as well as the color, so level vs yours reads without color: ▲▲ much higher, ▲ higher, ▼ much lower.</summary>
        static string MobLabelText(MonsterDef def, int level)
        {
            var diff = def.Level - level;
            var mark = diff >= 2 ? "▲▲ " : diff == 1 ? "▲ " : diff <= -2 ? "▼ " : "";
            return $"{def.Name}  {mark}Lv {def.Level}{(def.Tough ? "  ·  Tough" : "")}";
        }

        /// <summary>A roaming monster's boxes standing at x, y: its figure (with its walk bob), then its name line and any ELITE or LUCKY tag over it.</summary>
        public static Rect[] MobBoxes(MonsterDef def, bool tagged, int level, float x, float y, float top, float bottom)
        {
            var size = FigureSize(def.Look) * ((float)def.Look.Scale * 0.85f * MapScale * DepthScale(y, top, bottom));
            var lw = TextWidth(MobLabelText(def, level), 15);
            var lh = LabelHeight * (tagged ? 2 : 1);
            var labelBottom = y - size.y - 8;
            return new[] { new Rect(x - size.x / 2, y - size.y - 8, size.x, size.y + 8), new Rect(x - lw / 2, labelBottom - lh, lw, lh) };
        }

        /// <summary>A person's boxes: the figure (at least the 120 px click box wide), then the name with room for a quest marker over it.</summary>
        public static Rect[] PersonBoxes(NpcDef d, float top, float bottom)
        {
            float x = (float)d.X, y = (float)d.Y;
            var size = FigureSize(d.Look) * ((float)d.Look.Scale * MapScale * DepthScale(y, top, bottom));
            var half = Math.Max(size.x / 2, 60);
            var lw = Math.Max(TextWidth(d.Name, 17), 40);
            var lh = LabelHeight + 95;
            var labelBottom = y - size.y - 8;
            return new[] { new Rect(x - half, y - size.y, half * 2, size.y), new Rect(x - lw / 2, labelBottom - lh, lw, lh) };
        }

        /// <summary>A room boss's boxes (as SpawnBoss draws it): the figure (at least its 260 px click box wide), then its name line.</summary>
        public static Rect[] BossBoxes(MonsterDef def, float x, float y, float top, float bottom)
        {
            var size = FigureSize(def.Look) * ((float)def.Look.Scale * MapScale * DepthScale(y, top, bottom));
            var half = Math.Max(size.x / 2, 130);
            var lw = TextWidth($"{def.Name}  Lv {def.Level}  ·  Boss", 18);
            var labelBottom = y - size.y - 8;
            return new[] { new Rect(x - half, y - size.y, half * 2, size.y), new Rect(x - lw / 2, labelBottom - LabelHeight, lw, LabelHeight) };
        }

        /// <summary>
        /// Where an open exit draws (DrawExits, DrawBackExit and DrawDownExit use this, and so does ExitBoxes): its arrow, and
        /// its name's anchor point, `anchor` being how far along the name that point is (0 its left end, 0.5 its middle, 1 its right end).
        /// </summary>
        public static void ExitPlace(RoomExit exit, float top, float bottom, out Vector2 arrow, out Vector2 name, out float anchor, float width = Design.Width)
        {
            if (exit.Side == "back")
            {
                arrow = new Vector2((float)exit.X, top - 70);
                name = new Vector2(arrow.x, arrow.y - 46);
                anchor = 0.5f;
                return;
            }
            if (exit.Side == "down")
            {
                arrow = new Vector2((float)exit.X, bottom + 2);
                name = new Vector2(arrow.x + 34, arrow.y - 2);
                anchor = 0;
                return;
            }
            var right = exit.Side == "right";
            arrow = new Vector2(right ? width - 46 : 46, (top + bottom) / 2 - 70);
            name = new Vector2(right ? arrow.x - 10 : arrow.x + 10, arrow.y - 48);
            anchor = right ? 1 : 0;
        }

        /// <summary>An open exit's boxes: its arrow (all the way through its bob), then its name (as ExitPlace places them).</summary>
        public static Rect[] ExitBoxes(RoomExit exit, float top, float bottom, float width = Design.Width)
        {
            var w = TextWidth(exit.Label, 16);
            const float h = LabelHeight;
            ExitPlace(exit, top, bottom, out var a, out var n, out var anchor, width);
            var label = new Rect(n.x - anchor * w, n.y - h / 2, w, h);
            if (exit.Side == "back") return new[] { new Rect(a.x - 26, a.y - 28, 52, 42), label };
            if (exit.Side == "down") return new[] { new Rect(a.x - 22, a.y - 12, 44, 32), label };
            return new[] { exit.Side == "right" ? new Rect(a.x - 16, a.y - 26, 46, 52) : new Rect(a.x - 30, a.y - 26, 46, 52), label };
        }

        /// <summary>The hero's figure box standing at x, y on the map (as Place sizes it; the hero has no name line on the map).</summary>
        public static Rect HeroBox(Look look, float x, float y, float top, float bottom)
        {
            var size = FigureSize(look) * ((float)look.Scale * MapScale * DepthScale(y, top, bottom));
            return new Rect(x - size.x / 2, y - size.y, size.x, size.y);
        }

        /// <summary>A chest's box (body, lid and a mimic's twitch).</summary>
        public static Rect ChestBox(float x, float y) => new Rect(x - 45, y - 72, 90, 81);

        /// <summary>
        /// How clear a monster's boxes are of what stands in the room (people, exits), the chest and the other monsters.
        /// Between monsters only the names count: figures may overlap at different depths, a name must stay readable.
        /// </summary>
        public static float MobClearance(Rect[] mob, IList<Rect> standing, Rect? chest, IEnumerable<Rect[]> others)
        {
            var g = Gap(mob, standing);
            if (chest.HasValue) g = Math.Min(g, Gap(mob, new[] { chest.Value }));
            foreach (var o in others) g = Math.Min(g, Math.Min(Gap(mob[1], o[0]), Math.Min(Gap(mob[1], o[1]), Gap(mob[0], o[1]))));
            return g;
        }

        /// <summary>How clear a chest is of what stands in the room and of the monsters (figures and names).</summary>
        public static float ChestClearance(Rect chest, IList<Rect> standing, IEnumerable<Rect[]> mobs)
        {
            var one = new[] { chest };
            var g = Gap(one, standing);
            foreach (var m in mobs) g = Math.Min(g, Gap(one, m));
            return g;
        }

        /// <summary>
        /// A spot in the walk band: clear of everything by ClearGap (`clearAt`) first, at least `minFromPlayer` from the
        /// hero at `playerX` when that is asked, then away from the hero and from the monsters in `taken`. 80 random
        /// tries; when none is clear, the clearest wins. Never null: no refill is skipped.
        /// </summary>
        public static Vector2 PickSpot(float top, float bottom, float playerX, IList<Vector2> taken, Func<Vector2, float> clearAt, float minFromPlayer = 0, float width = Design.Width)
        {
            var best = new Vector2(640, (top + bottom) / 2);
            float bestClear = float.NegativeInfinity, bestScore = float.NegativeInfinity;
            var bestFar = false;
            for (int i = 0; i < 80; i++)
            {
                var p = new Vector2(Random.Range(180, (int)width - 140 + 1), Random.Range((int)top + 10, (int)bottom - 10 + 1));
                var fromPlayer = Math.Abs(p.x - playerX);
                var fromOthers = taken.Count == 0 ? float.PositiveInfinity : taken.Min(m => Math.Abs(m.x - p.x));
                var far = fromPlayer >= minFromPlayer;
                var clear = Math.Min(clearAt(p), ClearGap);
                if (far && clear >= ClearGap && fromPlayer > 320 && fromOthers > MobGap.x) return p;
                var score = Math.Min(fromPlayer, 320) + Math.Min(fromOthers, MobGap.x * 2);
                if (far != bestFar ? far : clear != bestClear ? clear > bestClear : score > bestScore)
                {
                    best = p;
                    bestFar = far;
                    bestClear = clear;
                    bestScore = score;
                }
            }
            return best;
        }

        /// <summary>A roaming monster's def (an Impling sized to the zone, an Elite made bigger), kept per kind while in the room.</summary>
        MonsterDef MobDef(string monsterId, string elite)
        {
            var key = monsterId + "|" + elite;
            if (mobDefs.TryGetValue(key, out var def)) return def;
            var baseDef = Monsters.IsLucky(monsterId) ? Monsters.MakeImpling(Db.Zone(room.ZoneId)) : Db.Monster(monsterId);
            def = elite != null ? Monsters.MakeElite(baseDef, elite) : baseDef;
            mobDefs[key] = def;
            return def;
        }

        readonly Dictionary<string, MonsterDef> mobDefs = new Dictionary<string, MonsterDef>();

        Rect[] BoxesAt(RoamingMonster r, float x, float y)
        {
            var def = MobDef(r.MonsterId, r.Elite);
            return MobBoxes(def, r.Elite != null || def.Lucky, P.Level, x, y, Top, Bottom);
        }

        static Rect? BoxOf(Chest c) => c == null ? (Rect?)null : ChestBox((float)c.X, (float)c.Y);

        /// <summary>How clear `r` would be standing at x, y, with the other monsters where they are.</summary>
        float ClearAt(RoamingMonster r, float x, float y, IEnumerable<RoamingMonster> all, Chest c) =>
            MobClearance(BoxesAt(r, x, y), standing, BoxOf(c), all.Where(o => o != r).Select(o => BoxesAt(o, (float)o.X, (float)o.Y)).ToList());

        /// <summary>
        /// A spot for `r` clear of the room, the chest `c` and the monsters in `others` (see PickSpot), out of the range
        /// monsters notice you from (or `minFromPlayer`) before anything else, so the arrival push leaves it alone.
        /// </summary>
        Vector2 SpotFor(RoamingMonster r, IList<RoamingMonster> others, Chest c, float? minFromPlayer = null)
        {
            var rest = others.Where(o => o != r).ToList();
            var boxes = rest.Select(o => BoxesAt(o, (float)o.X, (float)o.Y)).ToList();
            var chestBox = BoxOf(c);
            return PickSpot(Top, Bottom, player.X, rest.Select(o => new Vector2((float)o.X, (float)o.Y)).ToList(),
                p => MobClearance(BoxesAt(r, p.x, p.y), standing, chestBox, boxes), minFromPlayer ?? (float)Db.B.MonsterAggroRange, W);
        }

        /// <summary>The smallest gap in a room's layout: every monster against the room, the chest and each other.</summary>
        float FillGap(List<RoamingMonster> roaming, Chest c)
        {
            var g = float.PositiveInfinity;
            foreach (var r in roaming) g = Math.Min(g, ClearAt(r, (float)r.X, (float)r.Y, roaming, c));
            if (c != null) g = Math.Min(g, ChestClearance(BoxOf(c).Value, standing, roaming.Select(o => BoxesAt(o, (float)o.X, (float)o.Y))));
            return g;
        }

        /// <summary>
        /// Placing one at a time can leave no clear strip for the last: when the layout isn't clear, place the monsters
        /// from `from` on (and the chest, when `moveChest`) again a few times and keep the clearest. Only spots change.
        /// </summary>
        void Rearrange(List<RoamingMonster> roaming, int from, Chest c, bool moveChest)
        {
            var bestGap = FillGap(roaming, c);
            if (bestGap >= ClearGap || from >= roaming.Count && !(moveChest && c != null)) return;
            var best = roaming.Select(r => new Vector2((float)r.X, (float)r.Y)).ToList();
            var bestChest = c == null ? Vector2.zero : new Vector2((float)c.X, (float)c.Y);
            for (int k = 0; k < 20 && bestGap < ClearGap; k++)
            {
                for (int i = from; i < roaming.Count; i++)
                {
                    var p = SpotFor(roaming[i], roaming.Take(i).ToList(), moveChest ? null : c);
                    roaming[i].X = p.x;
                    roaming[i].Y = p.y;
                }
                if (moveChest && c != null)
                {
                    var p = ChestSpot(roaming);
                    c.X = p.x;
                    c.Y = p.y;
                }
                var g = FillGap(roaming, c);
                if (g <= bestGap) continue;
                bestGap = g;
                best = roaming.Select(r => new Vector2((float)r.X, (float)r.Y)).ToList();
                if (c != null) bestChest = new Vector2((float)c.X, (float)c.Y);
            }
            for (int i = 0; i < roaming.Count; i++)
            {
                roaming[i].X = best[i].x;
                roaming[i].Y = best[i].y;
            }
            if (c != null)
            {
                c.X = bestChest.x;
                c.Y = bestChest.y;
            }
        }

        /// <summary>A spot for a rolled chest: clear of the room's people, exits and monsters, then away from the hero and the monsters.</summary>
        Vector2 ChestSpot(List<RoamingMonster> taken)
        {
            var boxes = taken.Select(o => BoxesAt(o, (float)o.X, (float)o.Y)).ToList();
            return PickSpot(Top, Bottom, player.X, taken.Select(m => new Vector2((float)m.X, (float)m.Y)).ToList(),
                p => ChestClearance(ChestBox(p.x, p.y), standing, boxes), 0, W);
        }

        /// <summary>Push roaming monsters that crowd each other apart, a little each frame.</summary>
        void SeparateMobs(float dt)
        {
            var push = 90 * dt;
            for (int i = 0; i < mobs.Count; i++)
            {
                for (int j = i + 1; j < mobs.Count; j++)
                {
                    var a = mobs[i];
                    var b = mobs[j];
                    var dx = b.X - a.X;
                    if (Math.Abs(dx) >= MobGap.x || Math.Abs(b.Y - a.Y) >= MobGap.y) continue;
                    var dir = dx == 0 ? (a.Uid < b.Uid ? 1 : -1) : Math.Sign(dx);
                    // Chasers keep their pace; only the calmer one yields.
                    if (a.State != "chase") a.X -= dir * push;
                    if (b.State != "chase") b.X += dir * push;
                }
            }
        }

        /// <summary>What the hero's figure shows: the paper hero dresses itself in every gear change (DollDress), so a
        /// gear swap keeps its figure; today's hero changes with the weapon in hand and the body armor.</summary>
        string GearKey()
        {
            if (DollHero.For(P)) return "paper hero";
            var eq = P.Data.Equipment;
            return $"{eq[P.HandSlot]?.Uid}|{eq["body"]?.Uid}";
        }

        /// <summary>The one still picture of the paper hero (sword and pins drawn in, 2026-12-02): walks the rooms when its
        /// art is there and the live paper hero is off.</summary>
        const string PaperHero = "doll_hero";

        /// <summary>The live paper hero walking the rooms (the "Paper hero" option, DollHero.For), else null.</summary>
        DollHero playerDoll;

        Figure HeroFigure(float x, float y)
        {
            Figure fig;
            var who = DollHero.RoomHero(DollHero.For(P), Art.Has(PaperHero));
            if (who == DollHero.RoomLook.Doll && playerDoll == null)
            {
                var holder = new GameObject("paper hero");
                holder.transform.SetParent(World, false);
                playerDoll = DollHero.Make(holder.transform, true);
                if (playerDoll == null) UnityEngine.Object.Destroy(holder);
            }
            else if (who != DollHero.RoomLook.Doll && playerDoll != null)
            {
                UnityEngine.Object.Destroy(playerDoll.gameObject);
                playerDoll = null;
            }
            if (playerDoll != null)
            {
                // the moves move him: no walk bob, sway or breath (Place)
                fig = Figure.CreateDoll(World, x, y, P.Look, playerDoll.Sprite);
            }
            else if (who != DollHero.RoomLook.Today && Art.Has(PaperHero))
            {
                var look = P.Look.Clone();
                look.Art = new List<string> { PaperHero };
                look.Bare = null;
                fig = Figure.Create(World, x, y, look, 1);
            }
            else
            {
                fig = Figure.Create(World, x, y, P.Look, 1, P.Weapon, P.WeaponSigil);
                if (P.WeaponSigil != null) Fx.SigilGlow(fig, P.WeaponSigil);
            }
            fig.SetLight(Figure.LightOf(room));
            return fig;
        }

        /// <summary>The hero holds the equipped weapon and wears the armor's outfit, so redraw them after a gear swap.</summary>
        void RedrawPlayerIfRearmed()
        {
            var key = GearKey();
            if (key == playerGear) return;
            playerGear = key;
            var old = player.Fig;
            player.Fig = HeroFigure(player.X, player.Y);
            player.Height = player.Fig.DrawnHeight;
            player.Scale = (float)P.Look.Scale * MapScale;
            UnityEngine.Object.Destroy(old.gameObject);
            Place(player);
        }

        T MakeActor<T>(Figure fig, float x, float y, float scale) where T : Actor, new() =>
            new T { Fig = fig, X = x, Y = y, Scale = scale * MapScale, Height = fig.DrawnHeight, Facing = 1 };

        Label WorldLabel(string text, float size, Color color) => Ui.Text(labels, 0, 0, text, size, color, true, 0.5f, 1, stroke: true);

        void AddNpc(NpcDef def)
        {
            float x = (float)def.X, y = (float)def.Y;
            var fig = Figure.Create(World, x, y, def.Look, 1);
            fig.SetLight(Figure.LightOf(room));
            var npc = MakeActor<Npc>(fig, x, y, (float)def.Look.Scale);
            npc.Def = def;
            npc.Label = WorldLabel(def.Name, 17, Palette.Text);
            npcs.Add(npc);
            standing.AddRange(PersonBoxes(def, Top, Bottom));
            Place(npc);
            var h = npc.Height * npc.Scale;
            AddHit(x, y - h * 0.5f, 120, h, () =>
            {
                if (ModalOpen || leaving) return;
                if (InTalkRange(npc)) Interact(npc);
                else
                {
                    pendingNpc = npc;
                    var side = player.X < npc.X ? -1 : 1;
                    moveTarget = new Vector2(npc.X + side * 90, npc.Y + 10);
                }
            }, Design.Depth(y) + 1, on => npc.Label.style.color = on ? Palette.TextGold : Palette.Text);
        }

        /// <summary>A walking monster. `arriving`: it just wandered back while you are here, so it fades in (name, aura and all) and stays calm a moment.</summary>
        void AddMob(RoamingMonster r, bool arriving = false)
        {
            var zone = Db.Zone(room.ZoneId);
            var baseDef = Monsters.IsLucky(r.MonsterId) ? Monsters.MakeImpling(zone) : Db.Monster(r.MonsterId);
            var def = r.Elite != null ? Monsters.MakeElite(baseDef, r.Elite) : baseDef;
            float x = (float)r.X, y = (float)r.Y;
            var fig = Figure.Create(World, x, y, def.Look, 1);
            fig.SetLight(Figure.LightOf(room));
            var mob = MakeActor<Mob>(fig, x, y, (float)def.Look.Scale * 0.85f);
            var diff = def.Level - P.Level;
            var color = diff >= 2 ? Palette.TextBad : diff == 1 ? Palette.TextGold : diff <= -2 ? Palette.TextDim : Palette.Text;
            mob.Label = WorldLabel(MobLabelText(def, P.Level), 15, color);
            mob.Uid = r.Uid;
            mob.Def = def;
            mob.Timer = Random.Range(0.3f, 1.5f);
            mob.Facing = r.X > player.X ? -1 : 1;
            if (r.Elite != null)
            {
                mob.Elite = r.Elite;
                mob.Aura = Props.Glow(World, x, y, EliteGlow, 5, 5, Design.Depth(y) - 1);
                Pulse(mob.Aura, EliteGlow, 0.3f, 0.55f, 5, 5.8f, 0.9f, () => mob.Fade);
                mob.Tag = WorldLabel("ELITE", 15, Palette.TextGold);
            }
            if (def.Lucky)
            {
                mob.Aura = Props.Glow(World, x, y, LuckyGlow, 3.5f, 3.5f, Design.Depth(y) - 1);
                Pulse(mob.Aura, LuckyGlow, 0.3f, 0.6f, 3.5f, 4.2f, 0.6f, () => mob.Fade);
                mob.Tag = WorldLabel("LUCKY", 15, LuckyText);
                mob.Sparkle = Twinkles(Design.Depth(y) + 2, () => mob.Fade);
            }
            mobs.Add(mob);
            Place(mob);
            LiftLabel(mob);
            PlaceEliteMarks(mob);
            fig.SetAlpha(0);
            if (arriving)
            {
                // Wandering back: fade in where you can see it coming, and give you a moment before it notices you.
                mob.CalmUntil = Now + 1;
                mob.Fade = 0;
                void Show(float a)
                {
                    mob.Fade = a;
                    if (fig != null) fig.SetAlpha(a);
                    mob.Label.style.opacity = a;
                    if (mob.Tag != null) mob.Tag.style.opacity = a;
                }
                Show(0);
                Anim.Float(0, 1, 0.4f, Show, Ease.Linear);
                return;
            }
            // Pop in.
            Anim.Float(0, 1, 0.3f, a => { if (fig != null) fig.SetAlpha(a); }, Ease.Linear, 0.15f);
        }

        /// <summary>A glow breathing between two alphas and sizes (sizes like the web's fx_soft scale); `fade` dims it (a monster fading in).</summary>
        static void Pulse(SpriteRenderer glow, Color color, float a0, float a1, float s0, float s1, float seconds, Func<float> fade = null)
        {
            Anim.Float(0, 1, seconds, t =>
            {
                if (glow == null) return;
                glow.color = new Color(color.r, color.g, color.b, Mathf.Lerp(a0, a1, t) * (fade?.Invoke() ?? 1));
                var s = Mathf.Lerp(s0, s1, t) / 2;
                glow.transform.localScale = new Vector3(s, s, 1);
            }, Ease.SineInOut, repeat: -1, yoyo: true);
        }

        /// <summary>Gold twinkles rising around a Lucky Impling (moved with it).</summary>
        Transform Twinkles(int order, Func<float> fade)
        {
            var root = new GameObject("twinkles").transform;
            root.SetParent(World, false);
            Color[] tints = { Design.Hex(0xffe066), Design.Hex(0xfff6c4), Design.Hex(0x8dffbe) };
            for (int i = 0; i < 6; i++)
            {
                var star = Props.Glow(root, 0, 0, tints[i % 3], 0.55f, 0.55f, order);
                star.transform.localPosition = Vector3.zero;
                var tint = tints[i % 3];
                float ox = 0, oy = 0, rise = 0;
                Anim.Float(0, 1, 0.7f, t =>
                {
                    if (star == null) return;
                    if (t < 0.02f)
                    {
                        ox = Random.Range(-40f, 40f);
                        oy = Random.Range(-90f, 0f);
                        rise = Random.Range(10f, 30f);
                    }
                    star.transform.localPosition = new Vector3(ox, -(oy - rise * t), 0) / Design.PixelsPerUnit;
                    star.color = new Color(tint.r, tint.g, tint.b, (1 - t) * fade());
                    var s = 0.55f * (1 - t) / 2;
                    star.transform.localScale = new Vector3(s, s, 1);
                }, Ease.Linear, i * 0.11f, -1);
            }
            return root;
        }

        /// <summary>Keep an Elite's (or Lucky Impling's) aura, tag and twinkles with it.</summary>
        void PlaceEliteMarks(Mob m)
        {
            if (m.Aura != null)
            {
                m.Aura.transform.position = Design.World(m.X, m.Y - m.Height * m.Scale * 0.45f, 1);
                m.Aura.sortingOrder = Design.Depth(m.Y) - 1;
            }
            if (m.Tag != null)
            {
                m.Tag.style.left = m.X;
                m.Tag.style.top = m.Label.style.top.value.value - LabelHeight;
            }
            if (m.Sparkle != null) m.Sparkle.position = Design.World(m.X, m.Y);
        }

        /// <summary>Right after Place: keep the name's own spot and hold it at its current lift (its tag follows in PlaceEliteMarks).</summary>
        void LiftLabel(Mob m)
        {
            m.PlainTop = m.Label.style.top.value.value;
            m.Label.style.top = m.PlainTop - m.Lift;
        }

        /// <summary>
        /// After every monster has its name's own spot: names that would lie on each other stack up (LabelLifts), sliding
        /// there at LabelLiftSpeed and back down when the monsters part. `dt` 0 and a monster's first frame: straight there.
        /// The people's and the boss's names stay out: wandering monsters already keep clear of them (`standing`).
        /// </summary>
        void StackLabels(float dt)
        {
            if (mobs.Count == 0) return;
            var boxes = new Rect[mobs.Count];
            for (int i = 0; i < mobs.Count; i++)
            {
                var m = mobs[i];
                var w = m.Label.resolvedStyle.width;
                if (float.IsNaN(w) || w <= 0) w = TextWidth(m.Label.text, 15);
                var h = LabelHeight * (m.Tag != null ? 2 : 1);
                boxes[i] = new Rect(m.Label.style.left.value.value - w / 2, m.PlainTop - h, w, h);
            }
            var lifts = LabelLifts(boxes, LabelGap, LabelNear, 0);
            for (int i = 0; i < mobs.Count; i++)
            {
                var m = mobs[i];
                m.Lift = m.LiftSet ? EaseLift(m.Lift, lifts[i], dt) : lifts[i];
                m.LiftSet = true;
                m.Label.style.top = m.PlainTop - m.Lift;
                if (m.Tag != null) m.Tag.style.top = m.PlainTop - m.Lift - LabelHeight;
            }
        }

        /// <summary>A name's lift one frame on: toward `target` at LabelLiftSpeed, no faster.</summary>
        public static float EaseLift(float current, float target, float dt) => Mathf.MoveTowards(current, target, LabelLiftSpeed * dt);

        /// <summary>
        /// How far up each name box (y down, a name with any tag over it) must go so none lies on another: the box lowest
        /// on screen stays (a tie: the earlier in the list), and each next one rises just clear of those already placed,
        /// `gap` between. Boxes `near` or closer sideways count as side by side (a name starts up before two meet); none
        /// is lifted above `minTop` (a pile that high stops at the edge). A box with nothing near it gets 0.
        /// </summary>
        public static float[] LabelLifts(IList<Rect> boxes, float gap, float near, float minTop)
        {
            var n = boxes.Count;
            var lifts = new float[n];
            var order = Enumerable.Range(0, n).OrderByDescending(i => boxes[i].yMax).ThenBy(i => i).ToList();
            var placed = new List<Rect>();
            foreach (var i in order)
            {
                var b = boxes[i];
                var y = b.y;
                // Each placed box can push this one up once (after that it is above it): rescan until none does.
                for (int pass = 0; pass <= placed.Count; pass++)
                {
                    var moved = false;
                    foreach (var p in placed)
                    {
                        if (b.xMax + near <= p.xMin || p.xMax + near <= b.xMin) continue;
                        if (y + b.height + gap <= p.yMin || p.yMax + gap <= y) continue;
                        y = p.yMin - gap - b.height;
                        moved = true;
                    }
                    if (!moved) break;
                }
                y = Math.Max(y, Math.Min(b.y, minTop));
                lifts[i] = b.y - y;
                placed.Add(new Rect(b.x, y, b.width, b.height));
            }
            return lifts;
        }

        // --- Exits ---

        /// <summary>A way into an area far above the hero's level (Travel.DangerLevel): its arrow and name go red and say the level.</summary>
        int DangerOf(RoomExit exit) => Travel.DangerLevel(P, exit.To);

        string ExitText(RoomExit exit) => DangerOf(exit) is int low && low > 0 ? $"{exit.Label}  ·  Danger! Lv {low}+" : exit.Label;

        Color ExitColor(RoomExit exit) => DangerOf(exit) > 0 ? Palette.TextBad : Palette.Text;

        Shapes Arrow(float x, float y, Vector2[] pts, RoomExit danger = null)
        {
            var g = Shapes.Create(World, x, y, Overlay);
            g.Poly(danger != null && DangerOf(danger) > 0 ? Design.Hex(0xd9453a) : Palette.Gold, pts);
            g.Stroke(Design.Hex(0x3e2723), 4, true, pts);
            return g;
        }

        /// <summary>Open exits' names and arrows, each with the box it is drawn in (ExitBoxes) and how to set its alpha.</summary>
        readonly List<(Action<float> set, Rect box)> exitNames = new List<(Action<float>, Rect)>();
        readonly List<float> exitNameAlpha = new List<float>();

        /// <summary>An open exit's boxes join what stands in the room; its name and arrow join the ones that fade under the hero.</summary>
        void AddExitName(RoomExit exit, Label label, Shapes arrow)
        {
            var boxes = ExitBoxes(exit, Top, Bottom, W);
            standing.AddRange(boxes);
            exitNames.Add((a => label.style.opacity = a, boxes[1]));
            exitNameAlpha.Add(1);
            exitNames.Add((a =>
            {
                if (arrow == null) return;
                arrow.Alpha = a;
                // The way's gold mark rides on its arrow and fades with it.
                if (wayMark != null && wayMarkOn == arrow) wayMark.Alpha = a;
            }, boxes[0]));
            exitNameAlpha.Add(1);
        }

        /// <summary>
        /// The hero stands in front of the exits, never under them: an exit's name, and its arrow, each fade out while his
        /// figure covers it (walking in at an exit puts him right there) and come back once he steps off. `dt` 1 or more: at once.
        /// </summary>
        void FadeExitNames(float dt)
        {
            if (player == null) return;
            // HeroBox leaves out the weapon in his hand (up to about 30 px past it, either way he faces).
            var hero = HeroBox(P.Look, player.X, player.Y, Top, Bottom);
            hero.xMin -= 30;
            hero.xMax += 30;
            for (int i = 0; i < exitNames.Count; i++)
            {
                var to = Gap(hero, exitNames[i].box) < 0 ? 0f : 1f;
                if (exitNameAlpha[i] == to) continue;
                exitNameAlpha[i] = Mathf.MoveTowards(exitNameAlpha[i], to, dt / 0.2f);
                exitNames[i].set(exitNameAlpha[i]);
            }
        }

        /// <summary>Every open exit's arrow, with where the way's gold mark sits on it (from the arrow's middle, toward the room).</summary>
        readonly List<(RoomExit exit, Shapes arrow, Vector2 at)> wayArrows = new List<(RoomExit, Shapes, Vector2)>();
        /// <summary>The gold mark on the exit toward the tracked goal (WorldMap.Tracked), and the arrow it rides on.</summary>
        Shapes wayMark, wayMarkOn;

        /// <summary>
        /// The exit that leads toward the tracked goal (the first story quest, else the first hunt...) gets a small gold pin on
        /// its arrow, beside a red danger arrow too; none when the goal is in this room. Redone whenever the tracker is.
        /// </summary>
        void RefreshWayMark()
        {
            var goal = WorldMap.Tracked(P);
            var first = goal != null ? WorldMap.FindWay(P, room.Id, goal)?.FirstStep : null;
            var on = first == null ? default : wayArrows.FirstOrDefault(w => w.exit.To == first && w.arrow != null);
            if (on.arrow == wayMarkOn && wayMark != null) return;
            if (wayMark != null) UnityEngine.Object.Destroy(wayMark.gameObject);
            wayMark = wayMarkOn = null;
            if (on.arrow == null) return;
            var m = Shapes.Create(on.arrow.transform, 0, 0, on.arrow.Order + 1, "way mark");
            m.transform.localPosition = new Vector3(on.at.x / Design.PixelsPerUnit, -on.at.y / Design.PixelsPerUnit, 0);
            var edge = Design.Hex(0x3e2723);
            var gold = Design.Hex(0xffd34d);
            m.Circle(edge, 0, -9, 15).Tri(edge, -11.5f, -2, 11.5f, -2, 0, 21);
            m.Circle(gold, 0, -9, 12).Tri(gold, -8.5f, -3, 8.5f, -3, 0, 16.5f);
            m.Circle(edge, 0, -9, 4.5f);
            m.Alpha = on.arrow.Alpha;
            wayMark = m;
            wayMarkOn = on.arrow;
        }

        void DrawExits()
        {
            foreach (var exit in room.Exits)
            {
                if (exit.Side == "back")
                {
                    DrawBackExit(exit);
                    continue;
                }
                if (exit.Side == "down")
                {
                    DrawDownExit(exit);
                    continue;
                }
                var dir = exit.Side == "right" ? 1 : -1;
                if (!ExitOpen(exit))
                {
                    ExitPlace(exit, Top, Bottom, out _, out var blockedName, out _, W);
                    DrawBlocker(exit.Side, exit.Blocker ?? "thorns", blockedName.y);
                    continue;
                }
                ExitPlace(exit, Top, Bottom, out var at, out var nameAt, out var anchor, W);
                float x = at.x, y = at.y;
                var arrow = Arrow(x, y, new[] { new Vector2(-16 * dir, -26), new Vector2(22 * dir, 0), new Vector2(-16 * dir, 26) }, exit);
                wayArrows.Add((exit, arrow, new Vector2(-46 * dir, -4)));
                AddExitName(exit, Ui.Text(labels, nameAt.x, nameAt.y, ExitText(exit), 16, ExitColor(exit), true, anchor, 0.5f, stroke: true,
                    align: exit.Side == "right" ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft), arrow);
                Anim.Float(0, 8 * dir, 0.5f, v => { if (arrow != null) arrow.SetPosition(x + v, y); }, Ease.SineInOut, repeat: -1, yoyo: true);
                var e = exit;
                AddHit(x, y, 90, 90, () =>
                {
                    if (ModalOpen || leaving) return;
                    pendingNpc = null;
                    moveTarget = new Vector2(e.Side == "right" ? W + 40 : -40, player.Y);
                }, Overlay);
            }
        }

        /// <summary>A bobbing up-arrow and label over a doorway in the art; tap it to walk in. A closed one gets its blocker drawn instead.</summary>
        void DrawBackExit(RoomExit exit)
        {
            var x = (float)exit.X;
            // A sealed way you can't open yet is just clutter: show it once its quest can be picked up (or its system opens).
            if (Travel.ExitHidden(P, exit)) return;
            if (exit.Frame != null) DrawDoorway(x, exit.Frame);
            if (!ExitOpen(exit))
            {
                DrawBackBlocker(x, exit.Blocker ?? "barricade");
                return;
            }
            ExitPlace(exit, Top, Bottom, out var at, out var nameAt, out var anchor, W);
            var y = at.y;
            var arrow = Arrow(x, y, new[] { new Vector2(-26, 14), new Vector2(0, -20), new Vector2(26, 14) }, exit);
            wayArrows.Add((exit, arrow, new Vector2(48, 0)));
            AddExitName(exit, Ui.Text(labels, nameAt.x, nameAt.y, ExitText(exit), 16, ExitColor(exit), true, anchor, 0.5f, stroke: true, align: TextAnchor.MiddleCenter), arrow);
            Anim.Float(0, -8, 0.5f, v => { if (arrow != null) arrow.SetPosition(x, y + v); }, Ease.SineInOut, repeat: -1, yoyo: true);
            AddHit(x, y - 10, 120, 100, () =>
            {
                if (ModalOpen || leaving) return;
                pendingNpc = null;
                pendingExit = exit;
                moveTarget = new Vector2(x, Top);
            }, Overlay);
        }

        /// <summary>A bobbing down-arrow at the bottom edge where a path leads off (side rooms); tap it to walk there.</summary>
        void DrawDownExit(RoomExit exit)
        {
            if (!ExitOpen(exit)) return;
            ExitPlace(exit, Top, Bottom, out var at, out var nameAt, out var anchor, W);
            float x = at.x, y = at.y;
            // A worn path running off the bottom of the screen.
            var path = Shapes.Create(World, 0, 0, 1);
            path.Ellipse(Design.Hex(0x3b2a1a, 0.45f), x, Bottom + 14, 170, 40);
            path.Ellipse(Design.Hex(0x3b2a1a, 0.3f), x, Bottom - 14, 120, 26);
            var arrow = Arrow(x, y, new[] { new Vector2(-22, -12), new Vector2(0, 14), new Vector2(22, -12) }, exit);
            wayArrows.Add((exit, arrow, new Vector2(-46, -2)));
            AddExitName(exit, Ui.Text(labels, nameAt.x, nameAt.y, ExitText(exit), 16, ExitColor(exit), true, anchor, 0.5f, stroke: true), arrow);
            Anim.Float(0, 6, 0.5f, v => { if (arrow != null) arrow.SetPosition(x, y + v); }, Ease.SineInOut, repeat: -1, yoyo: true);
            AddHit(x, y - 10, 140, 70, () =>
            {
                if (ModalOpen || leaving) return;
                pendingNpc = null;
                pendingThing = null;
                pendingExit = exit;
                moveTarget = new Vector2(x, Bottom);
            }, Overlay);
        }

        /// <summary>The down exit whose path the player is standing on (at the bottom of the walkable strip).</summary>
        RoomExit DownExitAt(Actor p) =>
            room.Exits.FirstOrDefault(e => e.Side == "down" && ExitOpen(e) && Math.Abs(p.X - (float)e.X) < 70 && p.Y >= Bottom - 8);

        /// <summary>A gate or cave mouth drawn at the top of the walkable strip, behind everyone.</summary>
        void DrawDoorway(float x, string frame)
        {
            var top = Top;
            var g = Shapes.Create(World, 0, 0, Design.Depth(top) - 8);
            if (frame == "cave")
            {
                g.Ellipse(Design.Hex(0x4a4146), x, top - 70, 220, 190);
                g.Ellipse(Design.Hex(0x151012), x, top - 55, 170, 150);
                g.Ellipse(Design.Hex(0xff8a3d, 0.25f), x, top - 20, 120, 50);
                g.Rect(Design.Hex(0x4a4146), x - 120, top + 6, 240, 14);
                return;
            }
            // Stone posts, a lintel and open wooden doors on a dark passage.
            g.Rect(Design.Hex(0x1d1a18), x - 60, top - 170, 120, 176);
            g.Rect(Design.Hex(0x8d8478), x - 86, top - 190, 28, 196).Rect(Design.Hex(0x8d8478), x + 58, top - 190, 28, 196);
            g.Rect(Design.Hex(0x6f675c), x - 96, top - 212, 192, 30);
            g.Rect(Design.Hex(0x6d4c33), x - 58, top - 166, 22, 170).Rect(Design.Hex(0x6d4c33), x + 36, top - 166, 22, 170);
            g.StrokeRect(Design.Hex(0x3e2723), 3, x - 96, top - 212, 192, 30);
        }

        /// <summary>The back exit whose doorway the player is standing in (it sits at the top of the walkable strip).</summary>
        RoomExit BackExitAt(Actor p) =>
            room.Exits.FirstOrDefault(e => e.Side == "back" && Math.Abs(p.X - (float)e.X) < 50 && p.Y <= Top + 8 &&
                !Travel.ExitHidden(P, e));

        bool ExitOpen(RoomExit exit) => Travel.ExitOpen(P, room, exit);

        /// <summary>Thorns, a barricade or flooded reeds across a locked exit; its word goes where the way's name would be (`nameY`).</summary>
        void DrawBlocker(string side, string kind, float nameY)
        {
            float top = Top, bottom = Bottom;
            var x0 = side == "right" ? W - 90 : 0;
            var g = Shapes.Create(World, 0, 0, Design.Depth(bottom) + 4);
            if (BlockerArt(kind, side, 0, bottom + 10, bottom - top + (kind == "barricade" ? 140 : 220), Design.Depth(bottom) + 4)) { }
            else if (kind == "thorns")
            {
                for (int i = 0; i < 70; i++)
                {
                    var x = x0 + i * 37 % 90;
                    var y = top - 260 + i * 53 % (bottom - top + 280);
                    g.Line(Design.Hex(i % 3 != 0 ? 0x2b1d14 : 0x1f3a1c), 6, x, y, x + i * 29 % 50 - 25, y + 40);
                    g.Tri(Design.Hex(0x4a3426), x - 4, y + 10, x + 4, y + 10, x + (i % 2 == 1 ? 12 : -12), y + 2);
                }
            }
            else if (kind == "barricade")
            {
                // Posts, then planks nailed across them.
                for (int i = 0; i < 3; i++)
                {
                    g.Rect(Design.Hex(0x4e342e), x0 + 10 + i * 30, top - 230, 18, bottom - top + 250);
                    g.Tri(Design.Hex(0x3e2723), x0 + 10 + i * 30, top - 230, x0 + 19 + i * 30, top - 250, x0 + 28 + i * 30, top - 230);
                }
                for (int i = 0; i < 7; i++)
                {
                    var y = top - 200 + i * ((bottom - top + 200) / 7);
                    var tilt = i % 2 == 1 ? 14 : -14;
                    g.Poly(Design.Hex(i % 2 == 1 ? 0x8d6e63 : 0x795548),
                        new Vector2(x0 - 4, y + tilt), new Vector2(x0 + 94, y - tilt), new Vector2(x0 + 94, y - tilt + 22), new Vector2(x0 - 4, y + tilt + 22));
                    g.StrokeRect(Design.Hex(0x3e2723), 2, x0 + 2, y - 6, 86, 2);
                }
            }
            else if (kind == "snowdrift") DrawSnowdrift(g, x0 + 45, bottom + 10, 110, bottom - top + 200);
            else
            {
                // Deep water with tall reeds and cattails.
                g.Rect(Design.Hex(0x24485a, 0.85f), x0, top - 20, 90, bottom - top + 40);
                for (int i = 0; i < 40; i++)
                {
                    var x = x0 + i * 41 % 90;
                    var b = bottom + 10 - i * 23 % 60;
                    var h = 160 + i * 67 % 220;
                    g.Line(Design.Hex(i % 3 != 0 ? 0x5d7a3a : 0x47602b), 4, x, b, x + i * 13 % 20 - 10, b - h);
                    if (i % 3 == 0) g.Ellipse(Design.Hex(0x5d3a1e), x + i * 13 % 20 - 10, b - h + 16, 10, 30);
                }
            }
            Ui.Text(labels, side == "right" ? W - 50 : 50, nameY, BlockerLabels[kind], 15, Palette.TextDim, true, 0.5f, 0.5f,
                stroke: true, align: TextAnchor.MiddleCenter);
        }

        /// <summary>Snow piled into a mound: `cx` center, `b` bottom y, `w` x `h`.</summary>
        static void DrawSnowdrift(Shapes g, float cx, float b, float w, float h)
        {
            // Overlapping humps on a flat base, shaded darker at the bottom.
            float[][] humps = { new[] { -0.32f, 0.55f, 0.5f }, new[] { 0.28f, 0.6f, 0.55f }, new[] { 0f, 1f, 0.6f } };
            foreach (var p in humps) g.Ellipse(Design.Hex(0xc9d7e4), cx + p[0] * w, b - h * p[1] / 2, w * p[2], h * p[1]);
            foreach (var p in humps) g.Ellipse(Design.Hex(0xf4f8fc), cx + p[0] * w - w * 0.04f, b - h * p[1] / 2 - h * 0.06f, w * p[2] * 0.85f, h * p[1] * 0.8f);
            g.Ellipse(Color.white, cx - w * 0.06f, b - h * 0.78f, w * 0.22f, h * 0.14f);
            g.Rect(Design.Hex(0xb3c4d6), cx - w * 0.6f, b - 8, w * 1.2f, 10);
        }

        /// <summary>
        /// A blocker's paper cut-out (art `prop_<kind>`; at a screen edge `prop_<kind>_tall` when there is one), `h` tall
        /// with its bottom at `b`; false without art (the shapes are drawn instead).
        /// </summary>
        bool BlockerArt(string kind, string side, float x, float b, float h, int order)
        {
            var key = side != "back" && Art.Has($"prop_{kind}_tall") ? $"prop_{kind}_tall" : $"prop_{kind}";
            if (!Art.Has(key)) return false;
            var sprite = Art.Get(key);
            var size = Art.Size(sprite);
            var s = h / size.y;
            var w = size.x * s;
            // At a screen edge it stands partly past the edge, cut off by it.
            var cx = side == "right" ? W - w * 0.3f : side == "left" ? w * 0.3f : x;
            var go = new GameObject(key);
            go.transform.SetParent(World, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            r.sortingOrder = order;
            r.flipX = side == "left";
            go.transform.localScale = new Vector3(s, s, 1);
            go.transform.position = Design.World(cx, b - h / 2, 4);
            return true;
        }

        /// <summary>What blocks a closed back exit, drawn over its doorway.</summary>
        void DrawBackBlocker(float x, string kind)
        {
            var top = Top;
            var g = Shapes.Create(World, 0, 0, Design.Depth(top) - 4);
            if (BlockerArt(kind, "back", x, top + 14, kind == "snowdrift" ? 120 : 170, Design.Depth(top) - 4)) { }
            else if (kind == "snowdrift") DrawSnowdrift(g, x, top + 14, 200, 150);
            else
            {
                for (int i = 0; i < 4; i++)
                {
                    g.Rect(Design.Hex(i % 2 == 1 ? 0x8d6e63 : 0x795548), x - 70, top - 130 + i * 34, 140, 22);
                    g.StrokeRect(Design.Hex(0x3e2723), 2, x - 70, top - 130 + i * 34, 140, 22);
                }
            }
            Ui.Text(labels, x, top - 190, BlockerLabels[kind].Replace("\n", " "), 15, Palette.TextDim, true, 0.5f, 0.5f, stroke: true);
        }

        void BumpWall(RoomExit exit)
        {
            if (Now < wallBumpAt) return;
            wallBumpAt = Now + 2;
            Sfx.Play("denied");
            GameRoot.I.Shake(0.12f, 5);
            var guard = exit.Guarded && boss != null ? $"The {StripThe(boss.Def.Name)} blocks the way. Beat it to get through." : null;
            Ui.Toast(guard ?? BlockerBump[exit.Blocker ?? (exit.Side == "back" ? "barricade" : "thorns")], Palette.TextDim);
        }

        static string StripThe(string name) => name.StartsWith("The ") ? name.Substring(4) : name;

        void SpawnBoss()
        {
            var b = room.Boss;
            var monsterId = Travel.RoomBoss(P, room);
            if (b == null || monsterId == null) return;
            var def = Db.Monster(monsterId);
            float x = (float)b.X, y = (float)b.Y;
            // Bosses face the middle of the room, where the player comes from.
            var faceLeft = x > W / 2;
            var fig = Figure.Create(World, x, y, def.Look, faceLeft ? -1 : 1);
            fig.SetLight(Figure.LightOf(room));
            boss = MakeActor<BossActor>(fig, x, y, (float)def.Look.Scale);
            boss.Facing = faceLeft ? -1 : 1;
            boss.Def = def;
            boss.Label = WorldLabel($"{def.Name}  Lv {def.Level}  ·  Boss", 18, Palette.TextBad);
            Place(boss);
            var aura = Props.Glow(World, x, y - 120, Design.Hex(0x7dff9a, 0.25f), 9, 9, Design.Depth(y) - 1);
            Pulse(aura, Design.Hex(0x7dff9a), 0.25f, 0.45f, 9, 10, 1.4f);
            var h = boss.Height * boss.Scale;
            AddHit(x, y - h * 0.5f, 260, h, () =>
            {
                if (ModalOpen || leaving) return;
                if (NearestTarget() is BossActor) ConfirmBoss();
                else moveTarget = new Vector2(x + (faceLeft ? -170 : 170), y);
            }, Design.Depth(y) + 1);
        }

        void EnterStage(OpeningRun stage)
        {
            if (ModalOpen || leaving) return;
            if (BlockBooks.Owed(P) != null) { OfferOwedPick(); return; }
            SaveLocation();
            leaving = true;
            GameRoot.I.Go(new BlockBattleScreen(stage, P));
        }

        void BuildUi(bool titleCard)
        {
            hud = new Hud(ui, 16, 16, P);
            hud.Refresh(P, false);

            var right = Design.Width - 16;
            UiButton Btn(float y, string label, Action run) => new UiButton(ui, right - 70, y, label, run, 140, 48, 19);
            charBtn = Btn(40, "Character", OpenCharacter);
            // Unspent stat points, in words: a paper tag left of the Character button (clear of its pulse), filled by RefreshQuests.
            pointsTag = new VisualElement { name = "points tag" };
            Ui.Place(pointsTag, right - 140 - 14, 40, 1, 0.5f);
            pointsTag.style.paddingLeft = pointsTag.style.paddingRight = 12;
            pointsTag.style.paddingTop = pointsTag.style.paddingBottom = 6;
            Felt.CardBehind(pointsTag, 7);
            pointsText = new Label { pickingMode = PickingMode.Ignore };
            pointsText.style.fontSize = 17;
            pointsText.style.color = Palette.TextGold;
            pointsText.style.unityFontStyleAndWeight = FontStyle.Bold;
            pointsText.style.marginLeft = pointsText.style.marginRight = pointsText.style.marginTop = pointsText.style.marginBottom = 0;
            pointsText.style.paddingLeft = pointsText.style.paddingRight = pointsText.style.paddingTop = pointsText.style.paddingBottom = 0;
            pointsTag.Add(pointsText);
            pointsTag.RegisterCallback<ClickEvent>(_ => OpenCharacter());
            pointsTag.style.display = DisplayStyle.None;
            ui.Add(pointsTag);
            invBtn = Btn(98, "Inventory", ToggleInventory);
            Btn(156, "Map", ToggleMap);
            Btn(214, "Menu", OpenMenu);
            if (room.Id == Db.Data.TownStart.RoomId && OpeningRun.Wood.Cleared(P))
            {
                var bridge = OpeningRun.Bridge;
                new UiButton(ui, 477, 96, "Blocks", ToggleSpellbook, 136, 44, 19);
                new UiButton(ui, 640, 96, bridge.Cleared(P) ? "Replay bridge" : "The bridge",
                    () => EnterStage(bridge), 162, 46, 20, color: Felt.Leaf);
                new UiButton(ui, 805, 96, "Thornwood", () => EnterStage(OpeningRun.Wood), 140, 44, 19);
            }

            var title = Ui.Text(ui, Design.Width / 2, 36, room.Name, 32, MapLabel, false, 0.5f, 0.5f, stroke: true);
            Fonts.Title(title);
            title.style.unityTextOutlineColor = Felt.Ink;
            title.pickingMode = PickingMode.Position;
            // Hidden testing menu on touch screens: tap the room name 5 times.
            title.RegisterCallback<PointerUpEvent>(_ =>
            {
                var now = Now;
                titleTaps.RemoveAll(t => now - t >= 2.5f);
                titleTaps.Add(now);
                if (titleTaps.Count >= 5)
                {
                    titleTaps.Clear();
                    OpenCheats();
                }
            });

            if (titleCard) TitleCard();

            if (!showedControls)
            {
                showedControls = true;
                var hint = Ui.Text(ui, Design.Width / 2, Design.Height - 18,
                    $"{WalkKeys()} / arrows: move    {QuickBar.TagText("dash")}: dash    {Controls.Label("talk")}: talk    {Controls.Label("character")}: character    " +
                    $"{Controls.Label("bag")}: inventory    {Controls.Label("spellbook")}: spellbook    {Controls.Label("map")}: map    Click: walk there",
                    17, Palette.Text, ax: 0.5f, ay: 1, stroke: true);
                Anim.Float(1, 0, 1, a => hint.style.opacity = a, Ease.Linear, 9).OnComplete(hint.RemoveFromHierarchy);
            }

            tracker = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Place(tracker, 16, 176);
            ui.Add(tracker);
            BuildQuickBar();

            // "E Talk" bubble shown over the nearest NPC.
            prompt = Ui.Rect(ui, 0, 0, 110, 34, Color.clear);
            Felt.CardBehind(prompt, 41);
            prompt.style.translate = new Translate(Length.Percent(-50), Length.Percent(-50));
            promptText = Ui.Text(prompt, 55, 17, "", 17, Palette.TextGold, true, 0.5f, 0.5f);
            prompt.style.display = DisplayStyle.None;
            Anim.Float(1, 1.06f, 0.45f, s => prompt.style.scale = new Scale(new Vector3(s, s, 1)), Ease.SineInOut, repeat: -1, yoyo: true);
        }

        // --- The quick bar (Ui/QuickBar.cs): the dash and three items, each by its key (Space, 1, 2, 3) or a click ---

        /// <summary>
        /// Which health potion the bar drinks: the strongest that the missing HP takes in full, else the weakest (so
        /// nothing big is spent on a scratch). Null when the bag holds none.
        /// </summary>
        public static string RoomPotion(Player p) => RoomPick(p, d => d.Restore?.Hp ?? 0, p.MaxHp - p.Hp);

        /// <summary>Which mana potion the bar drinks, by RoomPotion's rule for MP. Null when the bag holds none.</summary>
        public static string RoomManaPotion(Player p) => RoomPick(p, d => d.Restore?.Mp ?? 0, p.MaxMp - p.Mp);

        static string RoomPick(Player p, Func<ItemDef, double> restores, double missing)
        {
            var kinds = p.Data.Inventory.Select(e => Db.Item(e.ItemId)).Where(d => d != null && d.Type == "consumable" && restores(d) > 0)
                .GroupBy(d => d.Id).Select(g => g.First()).OrderBy(restores).ToList();
            if (kinds.Count == 0) return null;
            return (kinds.LastOrDefault(d => restores(d) <= missing) ?? kinds[0]).Id;
        }

        /// <summary>Health potions in the bag, every kind together (the number on the slot).</summary>
        public static int HealthPotions(Player p) => p.Data.Inventory.Where(e => Db.Item(e.ItemId) is ItemDef d && d.Type == "consumable" && (d.Restore?.Hp ?? 0) > 0).Sum(e => e.Qty);

        /// <summary>Mana potions in the bag, every kind together.</summary>
        public static int ManaPotions(Player p) => p.Data.Inventory.Where(e => Db.Item(e.ItemId) is ItemDef d && d.Type == "consumable" && (d.Restore?.Mp ?? 0) > 0).Sum(e => e.Qty);

        /// <summary>
        /// What the three item slots show: (count, on). A potion is off with none left or its bar full; the scroll is off
        /// where it can't be read (none left, no town yet, in its town).
        /// </summary>
        public static (int count, bool on)[] ItemSlots(Player p, string roomId) => new[]
        {
            (HealthPotions(p), HealthPotions(p) > 0 && p.Hp < p.MaxHp),
            (ManaPotions(p), ManaPotions(p) > 0 && p.Mp < p.MaxMp),
            (p.CountItem(Travel.RecallScroll), Travel.RecallCheck(p, roomId).reason == null),
        };

        void BuildQuickBar()
        {
            quickBar = new QuickBar(ui, new Action[] { () => StartDash(null), DrinkPotion, DrinkMana, UseRecallSlot },
                new Func<(string, string)>[] { DashTip, PotionTip, ManaTip, RecallTip });
            // Back from a fight (won, fled, or woken after a loss): a key still down from it does nothing here.
            if (data.Via == "battle" || data.Woke) quickBar.HoldKeys(Time.realtimeSinceStartupAsDouble);
            if (BlockMode.Fights) quickBar.HideSlot(2);
            RefreshQuickBar();
        }

        /// <summary>Is slot `i`'s key down right now (the raw key; an unbound key is up)?</summary>
        static bool SlotKeyDown(int i)
        {
            var key = Controls.KeyOf(QuickBar.Actions[i]);
            var kb = UnityEngine.InputSystem.Keyboard.current;
            return kb != null && key != Key.None && kb[key].isPressed;
        }

        (string title, string body) DashTip() => DashTipText(dash, QuickBar.TagText("dash"));
        (string title, string body) PotionTip() => PotionTipText(P, Controls.Label("potion"));
        (string title, string body) ManaTip() => ManaTipText(P, Controls.Label("mana"));
        (string title, string body) RecallTip() => RecallTipText(P, room.Id, Controls.Label("recall"));

        // The quick bar's hovers (tidy 2026-12-08): the title is the thing's name and its key ("Health Potion · Key 1"); the
        // first line always says what it does (a potion: its bag card's words); a second line says why it can't be used
        // now, when that is so.

        static string KeyTitle(string name, string key) => $"{name} · Key {key}";

        static string Lines(string does, string why) => why == null ? does : does + "\n" + why;

        public static (string title, string body) DashTipText(Rules.Dash dash, string key)
        {
            var t = Db.B.Dash;
            var does = $"A quick burst the way you walk. Free where no monster roams; else {t.Charges} charges, each back in {JsMath.Str(t.RechargeSeconds)} s.";
            return (KeyTitle("Dash", key), Lines(does, dash != null && !dash.Ready ? "No charge yet: wait for one to come back." : null));
        }

        public static (string title, string body) PotionTipText(Player p, string key) =>
            DrinkTip(p, key, RoomPotion(p) ?? "health_potion", HealthPotions(p), p.Hp >= p.MaxHp, "Your HP is full.");

        public static (string title, string body) ManaTipText(Player p, string key) =>
            DrinkTip(p, key, RoomManaPotion(p) ?? "mana_potion", ManaPotions(p), p.Mp >= p.MaxMp, "Your MP is full.");

        static (string title, string body) DrinkTip(Player p, string key, string id, int count, bool full, string fullText)
        {
            var d = Db.Item(id);
            var why = count <= 0 ? "None left. Shops sell them." : full ? fullText : null;
            return (KeyTitle(d.Name, key), Lines(d.Description, why));
        }

        public static (string title, string body) RecallTipText(Player p, string roomId, string key)
        {
            var d = Db.Item(Travel.RecallScroll);
            var town = p.Data.LastTown != null ? Db.Room(p.Data.LastTown) : null;
            var does = town != null ? $"Back to {town.Name}, one way." : "Back to the last town you visited, one way.";
            return (KeyTitle(d.Name, key), Lines(does, Travel.RecallCheck(p, roomId).reason));
        }

        /// <summary>Counts, off states, the dash's charges and the keys follow the bag, HP/MP and Options (redrawn only on a change); hidden under a window.</summary>
        void RefreshQuickBar()
        {
            if (quickBar == null) return;
            // Hidden under anything open (a window, talk, scene, reward card, the open note box); the note box's picture is
            // taken before its box opens, so the bar stays in the picture he sees.
            quickBar.Shown = !QuickBarOff(ModalOpen, leaving, RewardCards.Active, NoteBox.IsOpen);
            var items = ItemSlots(P, room.Id);
            for (int i = 0; i < items.Length; i++) quickBar.SetItem(i + 1, items[i].count, items[i].on);
            quickBar.SetDash(dash);
            quickBar.RefreshKeys();
        }

        /// <summary>The health potion slot or its key: one health potion (RoomPotion's pick), as the bag drinks it.</summary>
        void DrinkPotion() => DrinkFor(RoomPotion(P), P.Hp >= P.MaxHp, "No health potions", "HP is full", true);

        /// <summary>The mana potion slot or its key: one mana potion (RoomManaPotion's pick).</summary>
        void DrinkMana()
        {
            // Block fights have no MP: no mana slot, and its key does nothing.
            if (BlockMode.Fights) return;
            DrinkFor(RoomManaPotion(P), P.Mp >= P.MaxMp, "No mana potions", "MP is full", false);
        }

        /// <param name="log">The play record counts health potions drunk in rooms (PlayLog.RoomPotion); a mana potion is not one.</param>
        void DrinkFor(string id, bool full, string none, string fullText, bool log)
        {
            if (SomethingOpen) return;
            if (id == null || full)
            {
                Sfx.Play("denied");
                Ui.Toast(id == null ? none : fullText, Palette.TextDim);
                return;
            }
            var r = P.UseConsumable(id);
            if (r == null) return;
            Sfx.Play("heal");
            Ui.Toast(ItemUi.RestoreText(r.Value.hp, r.Value.mp), Palette.TextGood);
            if (log) PlayLog.RoomPotion();
            PlayLog.Drink(id, "room", r.Value.hp, r.Value.mp);
            Refresh();
            RefreshQuickBar();
        }

        /// <summary>The Recall slot or its key: today's Recall question (the same window and keys), never over another window.</summary>
        void UseRecallSlot()
        {
            if (SomethingOpen) return;
            ReadRecall();
        }

        /// <summary>Big room name that fades in and out on arrival.</summary>
        void TitleCard()
        {
            var card = Ui.Text(ui, Design.Width / 2, 250, room.Name, 64, MapLabel, false, 0.5f, 0.5f, stroke: true);
            Fonts.Title(card);
            card.style.unityTextOutlineColor = Felt.Ink;
            card.style.opacity = 0;
            card.style.scale = new Scale(Vector3.one * 0.8f);
            Anim.Float(0, 1, 0.35f, t =>
            {
                card.style.opacity = Mathf.Clamp01(t);
                var s = Mathf.LerpUnclamped(0.8f, 1, t);
                card.style.scale = new Scale(new Vector3(s, s, 1));
            }, Ease.BackOut).OnComplete(() =>
                Anim.Float(0, 1, 0.6f, t =>
                {
                    card.style.opacity = 1 - t;
                    card.style.top = 250 - 30 * t;
                }, Ease.Linear, 0.9f).OnComplete(card.RemoveFromHierarchy));
        }

        // --- Frame loop ---

        /// <summary>
        /// A room wider than the screen: the view slides after the hero (`dt` 0: straight there), the labels and the
        /// screen's dust with it. A one-screen room never moves.
        /// </summary>
        void FollowView(float dt = 0)
        {
            if (W <= Design.Width) return;
            var target = ViewTarget;
            viewX = dt > 0 ? Mathf.Lerp(viewX, target, 1 - Mathf.Exp(-6 * dt)) : target;
            if (Mathf.Abs(viewX - target) < 0.05f) viewX = target;
            GameRoot.I.Pan(viewX);
            labels.style.translate = new Translate(-viewX, 0);
            screenSpace.localPosition = new Vector3(viewX / Design.PixelsPerUnit, 0, 0);
        }

        public override void Tick(float dt)
        {
            dt = Mathf.Min(dt, 0.1f);
            HandleKeys();
            HandlePointer();
            RefreshQuickBar();
            if (leaving)
            {
                // the screen fades out with him where he is: the paper hero's run holds too
                playerDoll?.Hold();
                // a burst's streaks don't hang in the air through the fade (MovePlayer, which moves them, stops here)
                dashTrail?.Remove();
                dashTrail = null;
                return;
            }
            var blocked = ModalOpen;
            TickDash(dt, blocked);
            MovePlayer(dt, blocked);
            if (cutscene == null) FollowView(dt);
            layers?.Tick(player.X, dt, viewX);
            FadeExitNames(dt);
            if (leaving) return;
            foreach (var npc in npcs) UpdateNpc(npc);
            if (!blocked) SeparateMobs(dt);
            foreach (var mob in mobs.ToList())
            {
                UpdateMob(mob, dt, blocked);
                if (leaving) return;
            }
            StackLabels(dt);
            if (!blocked && !leaving) CheckChest();
            if (!blocked && !leaving) RefillWhileHere();
            if (!blocked && !leaving && Now > newsAt)
            {
                newsAt = Now + 0.5f;
                ShowNews();
                OfferLevelBook();
                OfferOwedPick();
                AskPerks();
            }
            UpdatePrompt(blocked);
        }

        void HandleKeys()
        {
            quickBar?.WatchKeys(SlotKeyDown);
            if (!InputEnabled) return;
            // Whether anything was open as this frame's keys came in: a press that closes a window, ends a talk's last page
            // or a scene still belongs to it (no dash, no potion on the same press).
            var open = SomethingOpen;
            // The top window's own keys first (its main button on E / Space / Enter, Cancel on Esc, its letters): a press
            // it takes does nothing else this frame (no second talk, no page toggled shut again).
            if (UiKeys.Handle()) return;
            // Esc closes what is on top; with nothing open it opens the Menu page (one or the other per press).
            if (Keys.Pressed(Key.Escape))
            {
                if (ModalOpen) CloseTopModal();
                else OpenMenu();
            }
            // Nothing else (the bag, the map) opens over a hand-in's reward card.
            if (RewardCards.HandleKeys()) return;
            // The perk picker takes 1 and 2 (the options); its Take is the main button (UiKeys).
            if (PerkPanel.HandleKeys()) return;
            if (Controls.Pressed("character")) OpenCharacter();
            if (Controls.Pressed("bag")) ToggleInventory();
            if (Controls.Pressed("map")) ToggleMap();
            if (Controls.Pressed("spellbook")) ToggleSpellbook();
            if (Keys.Pressed(Key.Backquote)) OpenCheats();
            if (Controls.Pressed("talk") || Keys.Pressed(Key.Space) && !SpaceDashes(open)) Talk();
            // The quick bar's keys (the dash on Space unless moved): only with nothing open, through the slot's own action.
            if (!open && quickBar != null)
                for (int i = 0; i < QuickBar.Actions.Length; i++)
                    if (Controls.Pressed(QuickBar.Actions[i]) && quickBar.KeyLets(i, Time.realtimeSinceStartupAsDouble)) quickBar.Use(i);
        }

        /// <summary>A window, talk, card, scene or the note box is up, or the room is being left: Space is "yes" there, never the dash.</summary>
        bool SomethingOpen => QuickBarOff(ModalOpen, leaving, RewardCards.Active, NoteBox.Busy);

        /// <summary>
        /// Anything open (a window, talk or first-visit scene: `modalOrScene`, which is ModalOpen; leaving; a reward card;
        /// the note box): the quick bar is hidden, its four actions (and the dash by click or key) do nothing.
        /// </summary>
        public static bool QuickBarOff(bool modalOrScene, bool leaving, bool rewardCard, bool noteBox) => modalOrScene || leaving || rewardCard || noteBox;

        /// <summary>Space in a room: the dash's (its default key) when nothing is open; else, and when the dash was moved off it, talk and go on.</summary>
        public static bool SpaceDashes(bool open) => !open && Controls.KeyOf("dash") == Key.Space;

        /// <summary>The four walking keys for the hint line: "WASD", or spaced when any is longer than a letter.</summary>
        static string WalkKeys()
        {
            var k = new[] { Controls.Label("up"), Controls.Label("left"), Controls.Label("down"), Controls.Label("right") };
            return k.All(s => s.Length == 1) ? string.Concat(k) : string.Join(" ", k);
        }

        void Talk()
        {
            if (cutscene != null)
            {
                cutscene.Next();
                return;
            }
            if (ModalOpen || leaving) return;
            var target = NearestTarget();
            if (target is BossActor) ConfirmBoss();
            else if (target is Npc npc) Interact(npc);
            else
            {
                var thing = NearestThing();
                if (thing != null) UseThing(thing);
            }
        }

        Hit AddHit(float cx, float cy, float w, float h, Action click, int order, Action<bool> hover = null)
        {
            var hit = new Hit { Area = new Rect(cx - w / 2, cy - h / 2, w, h), Click = click, Order = order, Hover = hover };
            hits.Add(hit);
            return hit;
        }

        void RemoveHit(Hit hit)
        {
            if (hit == null) return;
            hit.Removed = true;
            hits.Remove(hit);
        }

        Hit HitAt(Vector2 p)
        {
            Hit best = null;
            foreach (var h in hits)
                if (h.Area.Contains(p) && (best == null || h.Order > best.Order)) best = h;
            return best;
        }

        void HandlePointer()
        {
            var pointer = Pointer.current;
            if (pointer == null || !InputEnabled) return;
            var at = GameRoot.I.PointerDesign();
            var overUi = GameRoot.I.PointerOverUi();
            // Hover: names light up gold.
            var hover = at.HasValue && !overUi && !ModalOpen ? HitAt(at.Value) : null;
            foreach (var h in hits)
            {
                var on = h == hover;
                if (on == h.Hovered) continue;
                h.Hovered = on;
                h.Hover?.Invoke(on);
            }
            // A right click on the ground dashes toward the pointer (the right button does nothing else in a room).
            if (pointer is Mouse mouse && mouse.rightButton.wasPressedThisFrame && at.HasValue && !overUi && !ModalOpen && !leaving)
                StartDash(at.Value);
            if (pointer.press.wasPressedThisFrame)
            {
                if (cutscene != null)
                {
                    cutscene.Next();
                    return;
                }
                if (!at.HasValue || overUi || ModalOpen || leaving) return;
                pressed = HitAt(at.Value);
                if (pressed == null) GroundClick(at.Value);
            }
            if (pointer.press.wasReleasedThisFrame && pressed != null)
            {
                var h = pressed;
                pressed = null;
                if (!h.Removed && at.HasValue && h.Area.Contains(at.Value)) h.Click();
            }
        }

        void GroundClick(Vector2 at)
        {
            pendingNpc = null;
            pendingThing = null;
            var target = new Vector2(at.x, Mathf.Clamp(at.y, Top, Bottom));
            moveTarget = target;
            // Little marker where you clicked.
            var ring = Shapes.Create(World, target.x, target.y, 2, "ring");
            ring.StrokeEllipse(Palette.Gold, 3, 0, 0, 40, 14);
            Anim.Float(0, 1, 0.45f, t =>
            {
                if (ring == null) return;
                var s = 1 + 0.6f * t;
                ring.transform.localScale = new Vector3(s, s, 1);
                ring.Alpha = 1 - t;
            }, Ease.CubicOut).OnComplete(() => { if (ring != null) UnityEngine.Object.Destroy(ring.gameObject); });
        }

        void MovePlayer(float dt, bool blocked)
        {
            var p = player;
            float x0 = p.X, y0 = p.Y;
            float vx = 0, vy = 0;
            if (!blocked)
            {
                vx = (Controls.Held("right") || Keys.Held(Key.RightArrow) ? 1 : 0) - (Controls.Held("left") || Keys.Held(Key.LeftArrow) ? 1 : 0);
                vy = (Controls.Held("down") || Keys.Held(Key.DownArrow) ? 1 : 0) - (Controls.Held("up") || Keys.Held(Key.UpArrow) ? 1 : 0);
                if (vx != 0 || vy != 0)
                {
                    moveTarget = null;
                    pendingNpc = null;
                    pendingThing = null;
                }
                else if (moveTarget.HasValue)
                {
                    var dx = moveTarget.Value.x - p.X;
                    var dy = moveTarget.Value.y - p.Y;
                    if (Math.Abs(dx) < 6 && Math.Abs(dy) < 6)
                    {
                        moveTarget = null;
                        if (pendingNpc != null && InTalkRange(pendingNpc)) Interact(pendingNpc);
                        if (pendingThing != null && ThingInRange(pendingThing)) UseThing(pendingThing);
                        pendingNpc = null;
                        pendingThing = null;
                    }
                    else
                    {
                        var l = Mathf.Sqrt(dx * dx + dy * dy);
                        vx = dx / l;
                        vy = dy / l;
                    }
                }
            }

            // A burst under way takes over from walking: its own direction, moved by the eased share done this frame.
            var burst = dashing;
            Vector2 meant = default;
            if (burst)
            {
                var f = (float)dash.Progress;
                var share = DashEase(f) - DashEase(dashDone);
                dashDone = f;
                meant = dashMove * share;
                if (dashStop.HasValue)
                {
                    // Toward a tapped spot: it arrives there and stops (the walk there is done).
                    var left = dashStop.Value - new Vector2(p.X, p.Y);
                    if (left.sqrMagnitude <= meant.sqrMagnitude)
                    {
                        meant = left;
                        moveTarget = dashStop;
                        EndDash();
                    }
                }
                vx = dashDir.x;
                vy = dashDir.y;
                if (dashing && !dash.Bursting) dashing = false;
            }

            var len = Mathf.Sqrt(vx * vx + vy * vy);
            p.Moving = len > 0;
            if (burst)
            {
                MoveDashing(p, meant);
                if (Math.Abs(dashDir.x) > 0.1f) p.Facing = dashDir.x > 0 ? 1 : -1;
                p.WalkT += dt * 26;
            }
            else if (p.Moving)
            {
                var speed = (float)Db.B.WalkSpeed;
                p.X += vx / len * speed * dt;
                p.Y += vy / len * speed * 0.7f * dt;
                if (Math.Abs(vx) > 0.1f) p.Facing = vx > 0 ? 1 : -1;
                p.WalkT += dt * 13;
                dustTimer -= dt;
                if (dustTimer <= 0)
                {
                    dustTimer = 0.22f;
                    Fx.Dust(World, p.X - p.Facing * 20, p.Y, 2);
                    Sfx.Play("step");
                }
            }

            // Exits.
            var exitL = room.Exits.FirstOrDefault(e => e.Side == "left" && ExitOpen(e));
            var exitR = room.Exits.FirstOrDefault(e => e.Side == "right" && ExitOpen(e));
            if (exitR != null && p.X > W - Edge / 2)
            {
                Leave(exitR);
                return;
            }
            if (exitL != null && p.X < Edge / 2)
            {
                Leave(exitL);
                return;
            }
            var shutR = exitR != null ? null : room.Exits.FirstOrDefault(e => e.Side == "right");
            var shutL = exitL != null ? null : room.Exits.FirstOrDefault(e => e.Side == "left");
            var maxX = exitR != null ? W : shutR != null ? W - 110 : W - Edge;
            var minX = exitL != null ? 0 : shutL != null ? 110 : Edge;
            if (shutR != null && p.X >= maxX && vx > 0) BumpWall(shutR);
            if (shutL != null && p.X <= minX && vx < 0) BumpWall(shutL);
            // Back exits: walk up into the doorway (or arrive there after tapping it).
            var back = BackExitAt(p);
            if (back != null && (vy < 0 || pendingExit == back))
            {
                pendingExit = null;
                if (ExitOpen(back))
                {
                    Leave(back);
                    return;
                }
                BumpWall(back);
            }
            // Down exits: walk off the bottom edge along the path (or arrive there after tapping it).
            var down = DownExitAt(p);
            if (down != null && (vy > 0 || pendingExit == down))
            {
                pendingExit = null;
                Leave(down);
                return;
            }
            ClampToWalk(p, minX, maxX);
            // A wall or an edge ends a burst that can't go on (the no-fight moment with it).
            if (burst && dashing && meant.magnitude > 2 && new Vector2(p.X - x0, p.Y - y0).magnitude < meant.magnitude * 0.3f) EndDash();
            Place(p);
            DashLook(p, dt);
            FollowDashTrail(p, dt);
            WalkDoll(p, x0, y0, dt);
            if (boss != null)
            {
                Place(boss);
                var dx = Math.Abs(boss.X - p.X);
                if (dx > 280) bossAsked = false;
                else if (!blocked && !bossAsked && dx < 130 && Math.Abs(boss.Y - p.Y) < 70)
                {
                    bossAsked = true;
                    moveTarget = null;
                    ConfirmBoss();
                }
            }
        }

        /// <summary>
        /// The paper hero runs at the pace he really moved this frame (from x0, y0; placed already), so his planted foot
        /// keeps its place on the ground; standing (or pushing against a wall) he stands.
        /// </summary>
        void WalkDoll(Actor p, float x0, float y0, float dt)
        {
            if (playerDoll == null || p.Fig == null || !p.Fig.IsDoll) return;
            var moved = new Vector2(p.X - x0, p.Y - y0).magnitude;
            if (!p.Moving || moved < 0.01f || dt <= 0)
            {
                playerDoll.Stand();
                return;
            }
            // design px per texel of his picture, at his size here
            var sprite = p.Fig.Body.sprite;
            var px = Design.PixelsPerUnit / sprite.pixelsPerUnit * p.Fig.Body.transform.localScale.y * Mathf.Abs(p.Fig.transform.localScale.y);
            // A dash runs the legs faster, but at most twice the walk's pace (faster strobes); the lean sells the rest.
            var speed = moved / dt;
            if (dashLean > 0) speed = Mathf.Min(speed, (float)Db.B.WalkSpeed * DashLegs);
            // the walk's leaps smoothed, the dash's drawn bounce kept (playtest step 7)
            playerDoll.SmoothLeaps = dashLean <= 0;
            playerDoll.Walk(DollHero.Pace(speed, px));
        }

        // --- The dash (Rules/Dash.cs, BALANCE.dash) ---

        /// <summary>The legs run at most this many times the walk's pace in a dash; the lean leans this far (degrees) at full tilt.</summary>
        const float DashLegs = 2, DashLeanDeg = 9;
        /// <summary>The dash's afterimages and streaks: the room's cream lettering.</summary>
        const long DashTint = 0xf6e7c1;

        /// <summary>Share of the burst's way covered at `f` (0-1) of its time: fast off the mark, easing into the stop.</summary>
        static float DashEase(float f) => 1 - (1 - f) * (1 - f);

        /// <summary>The dash's clock runs with the room (not under a window, which also ends a burst); free once no monster roams here.</summary>
        void TickDash(float dt, bool blocked)
        {
            if (dash == null) return;
            dash.SetFree(mobs.Count == 0);
            if (blocked)
            {
                if (dashing) EndDash();
            }
            else dash.Tick(dt);
            quickBar?.SetDash(dash);
        }

        /// <summary>
        /// A dash: the way he walks (held keys, else toward the tapped spot, stopping there), standing still the way he
        /// faces; `toward` (a right click) aims it at that spot instead. Nothing happens without a charge or in the gap.
        /// </summary>
        void StartDash(Vector2? toward)
        {
            if (dash == null || SomethingOpen || player == null) return;
            var p = player;
            var from = new Vector2(p.X, p.Y);
            var kx = (Controls.Held("right") || Keys.Held(Key.RightArrow) ? 1 : 0) - (Controls.Held("left") || Keys.Held(Key.LeftArrow) ? 1 : 0);
            var ky = (Controls.Held("down") || Keys.Held(Key.DownArrow) ? 1 : 0) - (Controls.Held("up") || Keys.Held(Key.UpArrow) ? 1 : 0);
            Vector2 dir;
            Vector2? stop = null;
            if (toward.HasValue) dir = new Vector2(toward.Value.x, Mathf.Clamp(toward.Value.y, Top, Bottom)) - from;
            else if (kx != 0 || ky != 0) dir = new Vector2(kx, ky);
            else if (moveTarget.HasValue)
            {
                dir = moveTarget.Value - from;
                stop = moveTarget;
            }
            else dir = new Vector2(p.Facing, 0);
            // A spot's direction with its height undone: he covers height at 0.7 of the pace, as walking does.
            if (toward.HasValue || stop.HasValue) dir.y /= 0.7f;
            if (dir.sqrMagnitude < 1)
            {
                dir = new Vector2(p.Facing, 0);
                stop = null;
            }
            if (!dash.TryStart())
            {
                DenyDash();
                return;
            }
            dir.Normalize();
            dashDir = dir;
            dashMove = new Vector2(dir.x, dir.y * 0.7f) * (float)Db.B.Dash.Distance;
            dashDone = 0;
            dashStop = stop;
            dashing = true;
            dashCount++;
            if (Math.Abs(dir.x) > 0.1f) p.Facing = dir.x > 0 ? 1 : -1;
            DashFx(p);
            quickBar?.SetDash(dash);
        }

        void EndDash()
        {
            dash?.Stop();
            dashing = false;
        }

        /// <summary>
        /// The burst's move this frame. Sampled every 20 px so it can't hop over a chest at a low frame rate: it stops on
        /// the chest for this frame (CheckChest opens it, as walking onto it does) and goes on next frame.
        /// </summary>
        void MoveDashing(Actor p, Vector2 meant)
        {
            var c = chest;
            if (c != null)
            {
                bool On(Vector2 at) => Math.Abs(at.x - (float)c.Data.X) <= 56 && Math.Abs(at.y - (float)c.Data.Y) <= 34;
                var start = new Vector2(p.X, p.Y);
                if (!On(start))
                {
                    var n = Mathf.CeilToInt(meant.magnitude / 20f);
                    for (int i = 1; i < n; i++)
                    {
                        var at = start + meant * i / n;
                        if (!On(at)) continue;
                        p.X = at.x;
                        p.Y = at.y;
                        return;
                    }
                }
            }
            p.X += meant.x;
            p.Y += meant.y;
        }

        /// <summary>The look of a burst on the hero (after Place): a lean into a sideways dash and a slight stretch, eased in and out.</summary>
        void DashLook(Actor p, float dt)
        {
            dashLean = Mathf.MoveTowards(dashLean, dashing ? 1 : 0, dt / (dashing ? 0.05f : 0.14f));
            if (dashLean <= 0 || p.Fig == null) return;
            var k = dashLean * dashLean * (3 - 2 * dashLean);
            var side = Mathf.Abs(dashDir.x);
            var t = p.Fig.transform;
            // a negative x scale (facing left) doesn't turn the lean round: it follows the dash's own way
            t.localRotation = Quaternion.Euler(0, 0, -Mathf.Sign(dashDir.x) * DashLeanDeg * k * side) * t.localRotation;
            var s = t.localScale;
            t.localScale = new Vector3(s.x * (1 + 0.05f * k * side), s.y * (1 - 0.03f * k * side), s.z);
        }

        /// <summary>A burst's start: the whoosh, paper scraps kicked back from the feet, streaks behind a sideways one, two fading copies.</summary>
        void DashFx(Actor p)
        {
            Sfx.Play("dash");
            dashTrail?.Remove();
            dashTrail = null;
            dashFrom = new Vector2(p.X, p.Y);
            Fx.DashScraps(World, p.X, p.Y, -new Vector2(dashDir.x, dashDir.y * 0.7f));
            // streaks for a sideways or slanted burst; straight up or down they would lie along his own body
            if (Math.Abs(dashDir.x) > 0.3f) dashTrail = new Fx.DashTrail(World, DashTint);
            Anim.After(0.04f, () => DashGhost(0.3f));
            Anim.After(0.1f, () => DashGhost(0.2f));
        }

        /// <summary>The streaks of the burst under way (or still thinning out after it), and where it began.</summary>
        Fx.DashTrail dashTrail;
        Vector2 dashFrom;
        float trailFade = 1;

        /// <summary>The burst's streaks follow him while it lasts (after Place), then thin out quickly.</summary>
        void FollowDashTrail(Actor p, float dt)
        {
            var trail = dashTrail;
            if (trail == null) return;
            if (p.Fig == null || leaving)
            {
                trail.Remove();
                dashTrail = null;
                return;
            }
            if (!dashing)
            {
                trailFade -= dt / 0.08f;
                trail.Fade(trailFade);
                if (trail.Gone)
                {
                    dashTrail = null;
                    return;
                }
            }
            else trailFade = 1;
            // his height as Place draws him
            var t = Mathf.Clamp01((p.Y - Top) / (Bottom - Top));
            var height = p.Height * p.Scale * (0.9f + 0.1f * t);
            var covered = new Vector2(p.X - dashFrom.x, p.Y - dashFrom.y).magnitude;
            var grow = dash != null && dashing ? Mathf.SmoothStep(0, 1, Mathf.Clamp01((float)dash.Progress / 0.35f)) : 1;
            trail.Follow(p.X, p.Y, height, new Vector2(dashDir.x, dashDir.y * 0.7f), covered, p.Fig.Order, grow);
        }

        /// <summary>A see-through copy of the hero where he is now, fading behind him (the paper hero leaves a copy of its picture).</summary>
        void DashGhost(float alpha)
        {
            var f = player?.Fig;
            if (f == null || leaving) return;
            if (playerDoll != null && f.IsDoll)
            {
                var copy = Figure.CreateDoll(World, player.X, player.Y, P.Look, playerDoll.Snapshot());
                copy.transform.position = f.transform.position;
                copy.transform.localScale = f.transform.localScale;
                copy.transform.localRotation = f.transform.localRotation;
                copy.Order = f.Order - 1;
                Fx.FadeGhost(copy, DashTint, alpha, 200);
            }
            else Fx.Ghost(f, DashTint, alpha, 200);
        }

        /// <summary>No charge (or still in the gap): the dash slot gives a small shake, nothing else happens.</summary>
        void DenyDash()
        {
            if (quickBar == null || dash.Bursting) return;
            quickBar.Deny();
        }

        void UpdateNpc(Npc npc)
        {
            // Turn toward the player when they're close.
            if (Math.Abs(npc.X - player.X) < 260) npc.Facing = player.X < npc.X ? -1 : 1;
            Place(npc);
            if (npc.Marker != null)
            {
                npc.Marker.style.left = npc.X;
                npc.Marker.style.top = npc.Label.style.top.value.value - LabelHeight - 8 + Mathf.Sin(Now * 5) * 5;
            }
        }

        void UpdateMob(Mob m, float dt, bool blocked)
        {
            float startX = m.X, startY = m.Y;
            var p = player;
            var dx = p.X - m.X;
            var dy = p.Y - m.Y;
            var dist = Mathf.Sqrt(dx * dx + dy * 1.6f * dy * 1.6f);
            var safe = Now < safeUntil || Now < m.CalmUntil;
            float speed = 0;
            Vector2? target = null;
            var aggro = (float)Db.B.MonsterAggroRange;

            if (!blocked && m.Def.Lucky)
            {
                // A Lucky Impling runs from you instead, and slips along the walls when cornered.
                if (dist < aggro * 1.15f)
                {
                    if (m.State != "run") AlertPop(m);
                    m.State = "run";
                    target = RunTarget(m);
                    speed = (float)Db.B.Lucky.RunSpeed;
                }
                else if (m.State == "run")
                {
                    m.State = "idle";
                    m.Timer = 0.6f;
                }
            }
            if (!blocked && m.State != "run")
            {
                if (!safe && m.State != "chase" && m.State != "alert" && dist < aggro)
                {
                    m.State = "alert";
                    m.Timer = 0.45f;
                    AlertPop(m);
                }
                switch (m.State)
                {
                    case "alert":
                        m.Facing = dx < 0 ? -1 : 1;
                        m.Timer -= dt;
                        if (m.Timer <= 0) m.State = "chase";
                        break;
                    case "chase":
                        if (safe || dist > aggro * 1.6f)
                        {
                            m.State = "idle";
                            m.Timer = 1;
                        }
                        else
                        {
                            target = new Vector2(p.X, p.Y);
                            speed = (float)Db.B.MonsterChaseSpeed;
                        }
                        break;
                    case "idle":
                        m.Timer -= dt;
                        if (m.Timer <= 0)
                        {
                            // Wander somewhere clear of the people, the exits, the chest and the others' names (where they
                            // stand and where they are heading), best where no other monster is standing.
                            var tagged = m.Tag != null;
                            var others = mobs.Where(o => o != m).ToList();
                            var boxes = others.Select(o => MobBoxes(o.Def, o.Tag != null, P.Level, o.X, o.Y, Top, Bottom))
                                .Concat(others.Where(o => o.State == "wander" && o.Target.HasValue)
                                    .Select(o => MobBoxes(o.Def, o.Tag != null, P.Level, o.Target.Value.x, o.Target.Value.y, Top, Bottom)))
                                .ToList();
                            var chestBox = BoxOf(chest?.Data);
                            float Clear(Vector2 t) => Math.Min(MobClearance(MobBoxes(m.Def, tagged, P.Level, t.x, t.y, Top, Bottom), standing, chestBox, boxes), ClearGap);
                            Vector2? pick = null;
                            float pickClear = float.NegativeInfinity;
                            var pickSpaced = false;
                            for (int i = 0; i < 10; i++)
                            {
                                var t = new Vector2(Mathf.Clamp(m.X + Random.Range(-220, 221), 120, W - 120), Random.Range((int)Top + 5, (int)Bottom - 5 + 1));
                                // While you're safe (just back from a fight) none wanders into the range it would notice you from.
                                if (safe && new Vector2(p.X - t.x, (p.Y - t.y) * 1.6f).magnitude < aggro) continue;
                                var c = Clear(t);
                                var spaced = mobs.All(o => o == m || Math.Abs(o.X - t.x) >= MobGap.x || Math.Abs(o.Y - t.y) >= MobGap.y);
                                if (c > pickClear || (c == pickClear && spaced && !pickSpaced))
                                {
                                    pick = t;
                                    pickClear = c;
                                    pickSpaced = spaced;
                                }
                                if (c >= ClearGap && spaced) break;
                            }
                            // No roll clear: stay a while where it stands, unless a roll is clearer than that (pushed or chased onto something).
                            if (pickClear < ClearGap && Clear(new Vector2(m.X, m.Y)) >= pickClear) pick = null;
                            if (pick.HasValue)
                            {
                                m.Target = pick;
                                m.State = "wander";
                            }
                            else m.Timer = Random.Range(1f, 2.5f);
                        }
                        break;
                    case "wander":
                        target = m.Target;
                        speed = (float)Db.B.MonsterWanderSpeed;
                        if (!target.HasValue || (Math.Abs(target.Value.x - m.X) < 5 && Math.Abs(target.Value.y - m.Y) < 5))
                        {
                            m.State = "idle";
                            m.Timer = Random.Range(1f, 2.5f);
                            target = null;
                        }
                        break;
                }
            }

            m.Moving = false;
            if (target.HasValue && speed > 0)
            {
                var tx = target.Value.x - m.X;
                var ty = target.Value.y - m.Y;
                var len = Mathf.Sqrt(tx * tx + ty * ty);
                if (len > 1)
                {
                    var step = Math.Min(len, speed * dt);
                    m.X += tx / len * step;
                    m.Y += ty / len * step * 0.8f;
                    m.Facing = tx < 0 ? -1 : 1;
                    m.Moving = true;
                    m.WalkT += dt * (m.State == "chase" || m.State == "run" ? 14 : 8);
                }
            }
            ClampToWalk(m, 60, W - 60);
            if (!blocked && m.Fig?.Monster != null)
                m.Fig.Monster.Pose(dt, Vector2.Distance(new Vector2(startX,startY), new Vector2(m.X,m.Y)),
                    m.Fig.TopY, m.State == "alert" ? .55f : 0, 0, 0, false);
            Place(m);
            LiftLabel(m);
            PlaceEliteMarks(m);

            // No fight starts by touch during a dash: that is how you slip past (ending on one starts it as usual).
            if (!blocked && !safe && !dashing && Math.Abs(dx) < TouchRange.x && Math.Abs(dy) < TouchRange.y) StartBattle(m);
        }

        /// <summary>Where a running Lucky Impling heads: away from you; along the wall once it's backed into one.</summary>
        Vector2 RunTarget(Mob m)
        {
            var p = player;
            var away = m.X == p.X ? (m.Uid % 2 != 0 ? 1 : -1) : Math.Sign(m.X - p.X);
            var x = m.X + away * 200;
            var y = m.Y + (m.Y - p.Y >= 0 ? 60 : -60);
            const float margin = 90;
            if (x < margin || x > W - margin)
            {
                // Cornered: dash past you on the roomier side.
                x = Mathf.Clamp(x, margin, W - margin);
                y = m.Y - Top > Bottom - m.Y ? Top : Bottom;
                if (Math.Abs(m.X - p.X) < 140) x = p.X - away * 220;
            }
            return new Vector2(x, Mathf.Clamp(y, Top, Bottom));
        }

        void ShowPrompt(bool on) => prompt.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;

        void PromptAt(string verb, float x, float y)
        {
            promptText.text = Controls.Label("talk") + "  " + verb;
            prompt.style.left = x - viewX;
            prompt.style.top = y;
            ShowPrompt(true);
        }

        void UpdatePrompt(bool blocked)
        {
            var near = blocked ? null : NearestTarget();
            if (near == null)
            {
                var thing = blocked ? null : NearestThing();
                if (thing == null)
                {
                    ShowPrompt(false);
                    return;
                }
                PromptAt(thing.Kind == "campfire" ? "Rest" : "Look", thing.X, thing.Y - (thing.Kind == "campfire" ? 130 : 80));
                return;
            }
            if (near is BossActor)
            {
                PromptAt("Fight", boss.X, boss.Label.style.top.value.value - LabelHeight - 22);
                return;
            }
            var npc = (Npc)near;
            var q = Quests.ForNpc(P, npc.Def.Id);
            var kind = npc.Def.Role.Kind;
            var verb = q?.status == "ready" || (kind == "guild" && Guild.AnyHuntReady(P)) ? "Turn in"
                : q?.status == "available" ? "Quest"
                : kind == "shop" ? "Shop"
                : kind == "forge" ? "Forge"
                : kind == "inn" ? "Rest"
                : kind == "guild" ? "Hunts"
                : kind == "tower" ? "Climb"
                : kind == "coach" ? "Travel"
                : "Talk";
            var marker = npc.Marker;
            var above = marker != null && marker.style.display != DisplayStyle.None
                ? marker.style.top.value.value - 40 - 46
                : npc.Label.style.top.value.value - LabelHeight - 22;
            PromptAt(verb, npc.X, above);
        }

        /// <summary>Closest thing the player can interact with: an NPC, or the boss.</summary>
        Actor NearestTarget()
        {
            if (boss != null && Math.Abs(boss.X - player.X) < 280 && Math.Abs(boss.Y - player.Y) < 110) return boss;
            return NearestNpc();
        }

        // --- Helpers ---

        /// <summary>Position, depth, scale and walk bob of an actor. Lower on screen = closer = bigger and in front.</summary>
        void Place(Actor a)
        {
            var t = Mathf.Clamp01((a.Y - Top) / (Bottom - Top));
            var s = a.Scale * (0.9f + 0.1f * t);
            if (a.Fig == null) return;
            // the paper hero's own moves bob, sway and breathe him
            var still = a.Fig.IsDoll || a.Fig.Monster != null;
            var bob = a.Moving && !still ? -Mathf.Abs(Mathf.Sin(a.WalkT)) * 8 : 0;
            var breathe = a.Moving || still ? 1 : 1 + Mathf.Sin(Now * 3 + a.X * 0.01f) * 0.015f;
            a.Fig.transform.position = Design.World(a.X, a.Y + bob + a.Hop);
            a.Fig.Order = Design.Depth(a.Y);
            a.Fig.Facing = a.Facing;
            a.Fig.transform.localScale = new Vector3(s * a.Facing, s * breathe, 1);
            a.Fig.transform.localRotation = Quaternion.Euler(0, 0, a.Moving && !still ? -Mathf.Sin(a.WalkT) * 0.05f * Mathf.Rad2Deg : 0);
            if (a.Label != null)
            {
                a.Label.style.left = a.X;
                a.Label.style.top = a.Y - a.Height * s - 8;
            }
            // Paper theatre test: where it stands on the stage, at its true size (the stage's perspective does the shrink).
            Stage3D.Current?.Ground(a.Fig, a.Y, s / Mathf.Max(0.01f, a.Scale));
        }

        void ClampToWalk(Actor a, float minX = Edge, float maxX = float.NaN)
        {
            if (float.IsNaN(maxX)) maxX = W - Edge;
            a.Y = Mathf.Clamp(a.Y, Top, Bottom);
            a.X = Mathf.Clamp(a.X, minX, maxX);
        }

        bool InTalkRange(Npc npc) => Math.Abs(npc.X - player.X) < TalkRange.x && Math.Abs(npc.Y - player.Y) < TalkRange.y;

        Npc NearestNpc()
        {
            Npc best = null;
            var bestD = float.PositiveInfinity;
            foreach (var npc in npcs)
            {
                if (!InTalkRange(npc)) continue;
                var d = Math.Abs(npc.X - player.X);
                if (d < bestD)
                {
                    best = npc;
                    bestD = d;
                }
            }
            return best;
        }

        bool ModalOpen => cutscene != null || UiModal.OpenCount > 0;

        void CloseTopModal()
        {
            if (cutscene != null)
            {
                cutscene.Skip();
                return;
            }
            UiModal.Top?.Escape();
        }

        void AlertPop(Mob m)
        {
            Sfx.Play(m.Def.Lucky ? "coin" : "alert");
            var y0 = m.Y - m.Height * m.Scale - 30;
            var mark = Ui.Text(labels, m.X, y0, "!", 44, m.Def.Lucky ? LuckyText : Palette.TextBad, true, 0.5f, 0.5f, stroke: true);
            mark.style.scale = new Scale(Vector3.zero);
            Anim.Float(0, 1.3f, 0.14f, s => mark.style.scale = new Scale(new Vector3(s, s, 1)), Ease.BackOut)
                .OnComplete(() => Anim.Float(1.3f, 1, 0.1f, s => mark.style.scale = new Scale(new Vector3(s, s, 1)))
                    .OnComplete(() => Anim.Float(0, 1, 0.3f, t =>
                    {
                        mark.style.opacity = 1 - t;
                        mark.style.top = y0 - 20 * t;
                    }, Ease.Linear, 0.3f).OnComplete(mark.RemoveFromHierarchy)));
            Anim.Float(0, -18, 0.12f, v => m.Hop = v, Ease.CubicOut, yoyo: true).OnComplete(() => m.Hop = 0);
        }

        /// <summary>The hero blinks for `seconds` (the safe moment after fleeing).</summary>
        void BlinkPlayer(float seconds)
        {
            var fig = player.Fig;
            Anim.Float(1, 0.35f, 0.12f, a => { if (player.Fig != null) player.Fig.SetAlpha(a); }, Ease.Linear,
                repeat: Mathf.RoundToInt(seconds * 1000 / 240), yoyo: true).OnComplete(() => { if (player.Fig != null) player.Fig.SetAlpha(1); });
        }

        // --- Transitions ---

        void Leave(RoomExit exit)
        {
            if (leaving) return;
            leaving = true;
            ShowPrompt(false);
            // Arrive at the way back: the destination's exit to this room, else the opposite edge (through a door at the
            // back with no way back, in from the front).
            var back = Db.Room(exit.To).Exits.FirstOrDefault(e => e.To == room.Id);
            var side = back?.Side ?? (exit.Side == "back" ? "down" : exit.Side == "right" ? "left" : "right");
            var next = RoomArrival.Exit(exit.To, side, player.Y, back?.X is double bx ? (float)bx : (float?)null);
            RememberRoom();
            GameRoot.I.Go(new RoomScreen(next));
        }

        void StartBattle(Mob m)
        {
            if (leaving) return;
            leaving = true;
            ShowPrompt(false);
            Session.SaveRoom(new RoomSnapshot { RoomId = room.Id, FightingUid = m.Uid, Monsters = Roamers(), At = Time.realtimeSinceStartupAsDouble });
            RememberRoom();
            SaveLocation();

            Sfx.Play(m.Elite != null ? "warning" : m.Def.Lucky ? "coin" : "encounter");
            // the paper hero stops as the monster jumps him
            playerDoll?.Stand();
            Fx.WhiteFlash(m.Fig, 140);
            Fx.HitSparks(World, (m.X + player.X) / 2, m.Y - 80, false, true);
            labels.style.display = DisplayStyle.None;
            GameRoot.I.Shake(0.25f, 15);
            GameRoot.I.Flash(0.18f, Color.white);
            GameRoot.I.View((m.X + player.X) / 2, m.Y - 120, 1.6f, 0.45f, Ease.CubicIn, 0.08f);
            var setup = new BattleSetup { ZoneId = room.ZoneId, MonsterId = m.Def.Id, Elite = m.Elite, RoomId = room.Id, X = player.X, Y = player.Y };
            Anim.After(0.38f, () => GameRoot.I.Go(MapFight.Screen(setup), 0.2f));
        }

        // --- NPCs and menus ---

        void Refresh()
        {
            hud.Refresh(P);
            RedrawPlayerIfRearmed();
            if (tracker != null) RefreshQuests();
            Save(false);
        }

        void SaveLocation()
        {
            P.Data.Location = new Location { RoomId = room.Id, X = Math.Round(player.X), Y = Math.Round(player.Y) };
            Saves.Save(P);
        }

        void Save(bool announce)
        {
            P.Data.Location = new Location { RoomId = room.Id, X = Math.Round(player.X), Y = Math.Round(player.Y) };
            var ok = Saves.Save(P);
            if (announce) Ui.Toast(ok ? "Game saved" : "Save failed (storage blocked?)", ok ? Palette.TextGood : Palette.TextBad);
        }

        void SaveAndQuit()
        {
            Save(false);
            leaving = true;
            GameRoot.I.Go(new TitleScreen());
        }

        /// <summary>Save, Options (keys, screen, sound, story text) and back to the title, so the screen stays clear.</summary>
        void OpenMenu()
        {
            if (ModalOpen || leaving) return;
            moveTarget = null;
            // The Menu page (HubPanel): each entry closes it, then runs the same opener as its HUD button or key.
            HubPanel.Open(P, new HubHooks
            {
                Character = OpenCharacter,
                Inventory = ToggleInventory,
                Skills = ToggleSpellbook,
                Map = ToggleMap,
                Save = () => Save(true),
                // Keys, screen and sound (OptionsPanel); it opens once the Menu has closed.
                Options = () => OptionsPanel.Open(),
                Quit = SaveAndQuit,
                ServiceHere = ServiceHere,
            });
        }

        /// <summary>
        /// The Menu page's town entry: the service whose person stands in this room (only present people are in `npcs`),
        /// opened as talking to them does: the shop's wares (its "Browse wares"), else the talk itself. Null when nobody here.
        /// </summary>
        (Action open, string person)? ServiceHere(string kind)
        {
            // The first trip is on foot. Once a floor is beaten, every town can send
            // this hero back to the Warden and bring them home to the same spot.
            if (kind == "tower" && room.Town != null && P.Data.Tower.Best > 0 && Features.On(P, "tower"))
            {
                var warden = Db.Room("spire_foot").Npcs.First(n => n.Role?.Kind == "tower");
                return (() =>
                {
                    SaveLocation();
                    TowerPanel.Open(P, warden, Refresh);
                }, "Hunt");
            }
            // The bank has no person: it opens from the Menu in any town.
            if (kind == "bank") return Bank.CanOpen(P, room) ? ((Action)(() => BankPanel.Open(P, Refresh)), (string)null) : null;
            var npc = npcs.FirstOrDefault(n => n.Def.Role?.Kind == kind);
            if (npc == null) return null;
            return (kind == "shop" ? () => OpenShop(npc.Def) : (Action)(() => Interact(npc)), npc.Def.Name);
        }

        void OpenShop(NpcDef def) => InventoryPanel.OpenShop(P, $"{def.Name}'s Shop", Books.ShopStock(P, def.Role), Refresh);

        void OpenCharacter()
        {
            if (ModalOpen || leaving) return;
            CharacterPanel.OpenCharacterPanel(P, Refresh, ToggleInventory, ToggleSpellbook);
        }

        /// <summary>K (or the Character panel's button) opens the spellbook (the books page in block fights), and closes it again.</summary>
        void ToggleSpellbook()
        {
            if (spellbook != null && !spellbook.Closed)
            {
                spellbook.Escape();
                return;
            }
            if (ModalOpen || leaving) return;
            moveTarget = null;
            // A hero whose fights are block fights: his books page (its Old skills button opens the spellbook).
            spellbook = BlockMode.Fights ? BlockChoicePanel.Open(P, () => spellbook = SpellbookPanel.Open(P, Refresh)) : SpellbookPanel.Open(P, Refresh);
        }

        void OpenCheats()
        {
            if (ModalOpen || leaving) return;
            moveTarget = null;
            CheatMenu.OpenCheatMenu(P, new CheatHooks
            {
                OnChange = Refresh,
                Travel = (roomId, x, y) =>
                {
                    var r = Db.Room(roomId);
                    leaving = true;
                    Save(false);
                    GameRoot.I.Go(new RoomScreen(RoomArrival.Spawn(roomId, x ?? 640, y ?? (float)((r.Walk[0] + r.Walk[1]) / 2))));
                },
                ResetCharacter = () =>
                {
                    var old = P;
                    var fresh = Player.CreateNew(old.Name, old.Data.ClassId);
                    if (BlockMode.Fights) CreateScreen.SwapStartMana(fresh);
                    Session.Start(fresh, true);
                    Saves.Save(fresh);
                    leaving = true;
                    var start = Db.Data.Start;
                    GameRoot.I.Go(new RoomScreen(RoomArrival.Spawn(start.RoomId, (float)start.X, (float)start.Y)));
                },
            });
        }

        /// <summary>I opens the inventory, and closes it again.</summary>
        void ToggleInventory()
        {
            if (inventory != null && !inventory.Closed)
            {
                inventory.Escape();
                return;
            }
            if (ModalOpen || leaving) return;
            moveTarget = null;
            inventory = InventoryPanel.Open(P, Refresh, ReadRecall);
        }

        /// <summary>M or the Map button opens the map, and closes it again.</summary>
        void ToggleMap()
        {
            if (mapModal != null && !mapModal.Closed)
            {
                mapModal.Escape();
                return;
            }
            if (ModalOpen || leaving) return;
            moveTarget = null;
            mapModal = MapPanel.Open(P, room.Id, ReadRecall);
        }

        // --- Recall Scroll ---

        /// <summary>Asks first (it's one way), then reads a scroll. Called from the inventory and the map.</summary>
        void ReadRecall()
        {
            if (leaving) return;
            var (town, reason) = Travel.RecallCheck(P, room.Id);
            if (reason != null)
            {
                Sfx.Menu("denied");
                Ui.Toast(reason, Palette.TextDim);
                return;
            }
            if (inventory != null && !inventory.Closed) inventory.Close();
            if (mapModal != null && !mapModal.Closed) mapModal.Close();
            var left = P.CountItem(Travel.RecallScroll);
            var modal = new UiModal(640, 280, "Recall Scroll", log: "recall");
            var text = $"Read a scroll and return to {town.Name}?\nOne way: you walk back out from there.\n({left} scroll{(left == 1 ? "" : "s")} left)";
            Ui.Text(modal.Content, 320, 120, text, 20, ax: 0.5f, ay: 0.5f, wrap: 580, align: TextAnchor.MiddleCenter);
            new UiButton(modal.Content, 200, 225, "Read it", () =>
            {
                modal.Close();
                RecallTo();
            }, 220);
            RecallKeys(new UiButton(modal.Content, 440, 225, "Not now", () => modal.Close(), 220));
        }

        /// <summary>The Recall question's keys: E / Space / Enter and Esc answer Not now; Read it spends a scroll, so it is the mouse's.</summary>
        public static void RecallKeys(UiButton notNow)
        {
            UiKeys.Confirm(notNow);
            UiKeys.Cancel(notNow, false);
        }

        void RecallTo()
        {
            var dest = Travel.UseRecall(P, room.Id);
            if (dest == null || leaving) return;
            leaving = true;
            ShowPrompt(false);
            RememberRoom();
            Sfx.Play("recall");
            Fx.HealSparkles(World, player.X, player.Y, 0xffe9a8);
            var fig = player.Fig;
            var sy = fig.transform.localScale.y;
            Anim.Float(0, 1, 0.5f, t =>
            {
                if (fig == null) return;
                fig.SetAlpha(1 - t);
                var s = fig.transform.localScale;
                fig.transform.localScale = new Vector3(s.x, sy * (1 + 0.3f * t), 1);
            }, Ease.CubicIn);
            GameRoot.I.Flash(0.4f, new Color(1, 0.94f, 0.78f));
            // Save where you'll land, so a reload mid-fade doesn't undo the trip (the scroll is already spent).
            P.Data.Location = dest.Clone();
            Saves.Save(P);
            Anim.After(0.45f, () => GameRoot.I.Go(new RoomScreen(RoomArrival.Spawn(dest.RoomId, (float)dest.X, (float)dest.Y, recalled: true)), 0.3f));
        }

        /// <summary>A driver's ride (CoachPanel; the fare is paid): a slow fade, and you stand in that town's square.</summary>
        void RideTo(Location dest)
        {
            if (leaving) return;
            leaving = true;
            ShowPrompt(false);
            RememberRoom();
            Sfx.Play("whoosh");
            // Save where you'll land, so a reload mid-fade doesn't undo the trip (the fare is already paid).
            P.Data.Location = dest.Clone();
            Saves.Save(P);
            GameRoot.I.Go(new RoomScreen(RoomArrival.Spawn(dest.RoomId, (float)dest.X, (float)dest.Y)), 0.6f);
        }

        // --- Campfires and things to look at ---

        void DrawThings()
        {
            var cf = room.Campfire;
            if (cf != null)
            {
                Props.Campfire(World, (float)cf.X, (float)cf.Y);
                var thing = new Thing { Kind = "campfire", X = (float)cf.X, Y = (float)cf.Y };
                things.Add(thing);
                ThingHit(thing, 150, 120);
            }
            foreach (var def in room.Inspect ?? new List<InspectDef>())
            {
                Props.Prop(World, def, !Session.Inspected.Contains(def.Id), out var star);
                var thing = new Thing { Kind = "inspect", Def = def, X = (float)def.X, Y = (float)def.Y, Star = star };
                things.Add(thing);
                Ui.Text(labels, thing.X, thing.Y - (def.Look == "sign" ? 110 : 44) - (float)def.Rise, def.Label, 15, Palette.TextDim, true, 0.5f, 1, stroke: true);
                ThingHit(thing, 130, 90 + (float)def.Rise);
            }
        }

        /// <summary>Tap a campfire or note: walk next to it, then use it.</summary>
        void ThingHit(Thing thing, float w, float h)
        {
            AddHit(thing.X, thing.Y - h / 2, w, h, () =>
            {
                if (ModalOpen || leaving) return;
                if (ThingInRange(thing))
                {
                    UseThing(thing);
                    return;
                }
                pendingNpc = null;
                pendingExit = null;
                pendingThing = thing;
                var side = player.X < thing.X ? -1 : 1;
                moveTarget = new Vector2(thing.X + side * 90, Mathf.Clamp(thing.Y, Top, Bottom));
            }, Design.Depth(thing.Y) + 1);
        }

        bool ThingInRange(Thing thing) => Math.Abs(thing.X - player.X) < TalkRange.x && Math.Abs(thing.Y - player.Y) < TalkRange.y;

        Thing NearestThing()
        {
            Thing best = null;
            foreach (var t in things)
                if (ThingInRange(t) && (best == null || Math.Abs(t.X - player.X) < Math.Abs(best.X - player.X))) best = t;
            return best;
        }

        void UseThing(Thing thing)
        {
            if (ModalOpen || leaving) return;
            moveTarget = null;
            player.Facing = thing.X < player.X ? -1 : 1;
            if (thing.Kind == "campfire")
            {
                RestAtFire();
                return;
            }
            Sfx.Play("page");
            if (!Session.Inspected.Contains(thing.Def.Id))
            {
                Session.Inspected.Add(thing.Def.Id);
                // The glint goes once it's been read.
                if (thing.Star != null) UnityEngine.Object.Destroy(thing.Star.gameObject);
                thing.Star = null;
            }
            Dialogue.Narration(thing.Def.Label, thing.Def.Lines);
        }

        /// <summary>One rest per visit: full HP and MP, free.</summary>
        void RestAtFire()
        {
            if (Session.RestedAt == room.Id)
            {
                Ui.Toast("The fire has burned low. Come back another time.", Palette.TextDim);
                return;
            }
            if (P.Hp >= P.MaxHp && (BlockMode.Fights || P.Mp >= P.MaxMp))
            {
                Ui.Toast("You are already rested.", Palette.TextDim);
                return;
            }
            Session.RestedAt = room.Id;
            P.RestoreFull();
            GameRoot.I.Blink(0.3f, 0.6f, () =>
            {
                Fx.HealSparkles(World, player.X, player.Y, 0xffb347);
                Sfx.Play("heal");
                Ui.Toast(BlockMode.Fights ? "You rest by the fire. HP restored." : "You rest by the fire. HP and MP restored.", Palette.TextGood);
                Refresh();
            });
        }

        // --- First visit ---

        /// <summary>
        /// Whether walking in plays the room's opening scene: only on the first visit, not back from a fight, and only
        /// with story text on (off, the scene is skipped and the room still counts as visited).
        /// </summary>
        public static bool PlaysOpening(bool firstVisit, RoomDef room, string via, bool story) =>
            story && firstVisit && room?.FirstVisit != null && via != "battle";

        /// <summary>A quiet room's opening: dark bars, a low sound, the camera drifts toward what's ahead, and a few lines.</summary>
        void PlayFirstVisit()
        {
            var fv = room.FirstVisit;
            if (fv == null || leaving || cutscene != null) return;
            moveTarget = null;
            Sfx.Play("omen");

            var layer = Layer("first visit");
            var topBar = Ui.Rect(layer, 0, -70, Design.Width, 70, Color.black);
            var bottomBar = Ui.Rect(layer, 0, Design.Height, Design.Width, 150, new Color(0, 0, 0, 0.88f));
            var text = Ui.Text(layer, Design.Width / 2, Design.Height - 88, "", 24, ax: 0.5f, ay: 0.5f, wrap: 1040, align: TextAnchor.MiddleCenter);
            text.style.opacity = 0;
            var hint = Ui.Text(layer, Design.Width - 24, Design.Height - 16, $"{Controls.Label("talk")} / Space / click: continue", 15, Palette.TextDim, ax: 1, ay: 1);
            hint.style.opacity = 0;
            // The room's own buttons and labels would zoom too: hide them for the scene.
            labels.style.display = DisplayStyle.None;
            ui.style.display = DisplayStyle.None;

            Anim.Float(-70, 0, 0.4f, v => topBar.style.top = v);
            Anim.Float(Design.Height, Design.Height - 150, 0.4f, v => bottomBar.style.top = v);
            const float zoom = 1.15f;
            var half = Design.Width / (2 * zoom);
            var panX = Mathf.Clamp(fv.PanTo.HasValue ? (float)fv.PanTo.Value : viewX + Design.Width / 2, half, W - half);
            GameRoot.I.View(panX, Design.Height / 2 + 20, zoom, 2.4f, Ease.SineInOut);

            var lines = fv.Lines;
            void Show(int i)
            {
                text.text = lines[i];
                text.style.opacity = 0;
                Anim.Float(0, 1, 0.45f, a => text.style.opacity = a, Ease.Linear);
            }
            void Finish()
            {
                if (cutscene == null) return;
                cutscene = null;
                GameRoot.I.View(viewX + Design.Width / 2, Design.Height / 2, 1, 0.6f, Ease.SineInOut);
                Anim.Float(0, -70, 0.4f, v => topBar.style.top = v);
                Anim.Float(1, 0, 0.4f, a =>
                {
                    bottomBar.style.opacity = a;
                    text.style.opacity = Math.Min(a, text.resolvedStyle.opacity);
                    hint.style.opacity = Math.Min(a, hint.resolvedStyle.opacity);
                }, Ease.Linear).OnComplete(() =>
                {
                    layer.RemoveFromHierarchy();
                    labels.style.display = DisplayStyle.Flex;
                    ui.style.display = DisplayStyle.Flex;
                });
            }
            // A short pause before taps count, so the key that walked you in doesn't skip the first line.
            var ready = Now + 0.7f;
            var line = 0;
            cutscene = new Cutscene
            {
                Next = () =>
                {
                    if (Now < ready) return;
                    ready = Now + 0.25f;
                    line += 1;
                    if (line >= lines.Count) Finish();
                    else Show(line);
                },
                Skip = Finish,
            };
            Anim.After(0.4f, () =>
            {
                Show(0);
                Anim.Float(0, 1, 0.4f, a => hint.style.opacity = a, Ease.Linear, 0.6f);
            });
        }

        void NpcHop(Npc npc) => Anim.Float(0, -10, 0.1f, v => npc.Hop = v, Ease.CubicOut, yoyo: true).OnComplete(() => npc.Hop = 0);

        void Interact(Npc npc, bool intro = false)
        {
            if (ModalOpen) return;
            var role = npc.Def.Role;
            var actions = new List<DialogueAction>();
            // Story text off: one line of small talk, and quests say what to do instead of telling the story.
            var story = Saves.StoryText;
            var lines = story ? npc.Def.Dialogue : npc.Def.Dialogue.Take(1).ToList();

            if (role.Kind == "guild")
            {
                moveTarget = null;
                player.Facing = npc.X < player.X ? -1 : 1;
                NpcHop(npc);
                GuildPanel.OpenGuild(P, npc.Def, room.Id, Refresh, HuntTurnedIn);
                return;
            }
            if (role.Kind == "tower")
            {
                moveTarget = null;
                player.Facing = npc.X < player.X ? -1 : 1;
                NpcHop(npc);
                TowerPanel.Open(P, npc.Def, Refresh);
                return;
            }
            if (role.Kind == "coach")
            {
                moveTarget = null;
                player.Facing = npc.X < player.X ? -1 : 1;
                NpcHop(npc);
                CoachPanel.Open(P, npc.Def, room.Id, RideTo);
                return;
            }

            var q = Quests.ForNpc(P, npc.Def.Id);
            if (q?.status == "ready")
            {
                var quest = q.Value.quest;
                // Story text off still keeps the giver's voice: their first thank-you line.
                lines = story ? quest.Complete : new List<string> { $"{quest.Name}: done!  {quest.Complete[0]}" };
                actions.Add(new DialogueAction("Complete", close =>
                {
                    close();
                    CompleteQuest(quest, npc);
                }));
                moveTarget = null;
                NpcHop(npc);
                Dialogue.Open(npc.Def, actions, lines);
                return;
            }
            if (q?.status == "available")
            {
                var quest = q.Value.quest;
                var offer = $"New quest: {quest.Name}.  {quest.Reminder}";
                // Story text off, meeting a quest giver (none of their quests taken yet): their own first line says hello first.
                var firstMeeting = npc.Def.Dialogue.Count > 0 && !Db.Quests().Any(x => x.Giver == npc.Def.Id && Quests.Started(P, x.Id));
                if (firstMeeting) offer = $"{npc.Def.Dialogue[0]}\n{offer}";
                lines = story ? (intro ? npc.Def.Dialogue.Concat(quest.Offer).ToList() : quest.Offer) : new List<string> { offer };
                // The pay is on the last page, next to Accept (his note 17).
                lines = new List<string>(lines);
                lines[lines.Count - 1] += "\n\nReward: " + QuestRewardLine(quest);
                actions.Add(new DialogueAction("Accept", close =>
                {
                    close();
                    Quests.Accept(P, quest);
                    Sfx.Play("quest");
                    Ui.Toast($"New quest: {quest.Name}", Palette.TextGold);
                    RefreshQuests();
                    Save(false);
                }));
            }
            else if (q?.status == "active")
            {
                var quest = q.Value.quest;
                lines = new List<string> { $"{quest.Reminder}  ({quest.Goal}: {Quests.Progress(P, quest)}/{quest.Objective.Count})" };
            }
            else if (q?.status == "rank")
            {
                lines = new List<string>
                {
                    $"I have work for you, but not for a Rank {Guild.RankId(P.Data.Guild.Rank)}. Come back once the Adventurers' Guild ranks you {q.Value.quest.RequiresRank}: take their hunts (a Guild Clerk in any town).",
                };
            }
            moveTarget = null;
            player.Facing = npc.X < player.X ? -1 : 1;
            NpcHop(npc);

            if (role.Kind == "shop")
            {
                actions.Add(new DialogueAction("Browse wares", close =>
                {
                    close();
                    OpenShop(npc.Def);
                }));
            }
            else if (role.Kind == "forge")
            {
                actions.Add(new DialogueAction("Use the forge", close =>
                {
                    close();
                    ForgePanel.OpenForge(P, $"{npc.Def.Name}'s Forge", role.Recipes, Refresh);
                }));
            }
            else if (role.Kind == "inn")
            {
                var rested = P.Hp >= P.MaxHp && P.Mp >= P.MaxMp;
                var cost = Db.B.InnCost;
                actions.Add(new DialogueAction("Rest", close =>
                {
                    PlayLog.Cause("inn");
                    P.Data.Gold -= cost;
                    P.RestoreFull();
                    close();
                    GameRoot.I.Blink(0.3f, 0.5f, () =>
                    {
                        Fx.HealSparkles(World, player.X, player.Y, 0x7dff9a);
                        Sfx.Play("heal");
                        Ui.Toast("You feel refreshed.", Palette.TextGood);
                        Refresh();
                    });
                }, rested ? "Already rested" : $"{cost} g", !rested && P.Gold >= cost));
            }

            Dialogue.Open(npc.Def, actions, lines);
        }

        // --- Quests ---

        /// <summary>Update NPC markers, the quest tracker, and the stat-point hint on the Character button.</summary>
        void RefreshQuests()
        {
            // "Stock up" (QuestDef.Prep): the seller wears a "$" until the hero carries enough; it counts itself done.
            var prep = Quests.Prep(P);
            foreach (var npc in npcs)
            {
                var q = Quests.ForNpc(P, npc.Def.Id);
                var huntDone = npc.Def.Role.Kind == "guild" && Guild.AnyHuntReady(P);
                var symbol = q?.status == "ready" || huntDone ? "?" : q?.status == "available" ? "!" : prep != null && prep.NpcId == npc.Def.Id ? "$" : "";
                if (npc.Marker == null) npc.Marker = Ui.Text(labels, npc.X, 0, "", 40, Palette.TextGold, true, 0.5f, 1, stroke: true);
                npc.Marker.text = symbol;
                npc.Marker.style.display = symbol != "" ? DisplayStyle.Flex : DisplayStyle.None;
            }

            tracker.Clear();
            var quests = Quests.Active(P);
            var hunts = Guild.ActiveHunts(P);
            var waiting = quests.Count == 0 ? Quests.WaitingOnRank(P) : null;
            // The big goal: the lowest-level story boss still standing, once in town and while no boss quest is on the list.
            var next = P.Data.LastTown == null || quests.Any(q => Quests.IsBossQuest(q.quest)) ? null : Quests.NextBoss(P);
            tracker.style.display = DisplayStyle.None;
            if (quests.Count > 0 || hunts.Count > 0 || waiting != null || next != null || prep != null)
            {
                // Each row opens its goal's map (a click); the row the exits' gold mark follows (WorldMap.Tracked) wears the pin.
                var rows = new List<(string text, MapGoal goal)>();
                var tracked = -1;
                if (prep != null) rows.Add(($"Stock up: {prep.ItemName} {prep.Have}/{prep.Need} ({prep.NpcName}, {prep.Room})", MapGoal.Person(prep.NpcId, prep.NpcName)));
                foreach (var q in quests)
                {
                    if (tracked < 0) tracked = rows.Count;
                    rows.Add((q.status == "ready" ? $"{q.quest.Name}: done! Return to {GiverName(q.quest)}" : $"{q.quest.Name}: {q.quest.Goal} {q.count}/{q.quest.Objective.Count}",
                        MapGoal.ForQuest(q.quest, q.status)));
                }
                foreach (var h in hunts)
                {
                    if (tracked < 0) tracked = rows.Count;
                    rows.Add((h.Ready ? $"Hunt ({Guild.RankId(h.Hunt.Rank)}): done! Return to a Guild Clerk" : $"Hunt ({Guild.RankId(h.Hunt.Rank)}): {Guild.Goal(h.Hunt)} {h.Count}/{h.Hunt.Count}",
                        MapGoal.ForHunt(h.Hunt, h.Ready)));
                }
                if (waiting != null) rows.Add(($"Next: reach Guild Rank {waiting.RequiresRank} (you are {Guild.RankId(P.Data.Guild.Rank)})",
                    new MapGoal { Label = "Guild Clerk", IsTarget = r => r.Npcs.Any(n => n.Role.Kind == "guild") }));
                else if (next != null)
                {
                    if (tracked < 0) tracked = rows.Count;
                    rows.Add(($"Next boss: {StripThe(next.Value.monster.Name)} (Lv {next.Value.monster.Level}) in {next.Value.room.Name}",
                        MapGoal.Room(next.Value.room.Id, next.Value.monster.Name)));
                }
                if (tracked < 0 && prep != null) tracked = 0;
                tracker.style.display = DisplayStyle.Flex;
                tracker.style.minWidth = 340;
                tracker.style.paddingLeft = tracker.style.paddingRight = 12;
                tracker.style.paddingTop = tracker.style.paddingBottom = 8;
                if (tracker.Q("card") == null) Felt.CardBehind(tracker, 42);
                var shown = Math.Min(5, rows.Count);
                for (int i = 0; i < shown; i++) tracker.Add(TrackerRow(rows[i].text, rows[i].goal, i == tracked, i < shown - 1));
            }
            RefreshWayMark();

            var points = P.Data.StatPoints;
            charBtn.SetText("Character");
            if (pointsTag != null)
            {
                // An owed perk (the picker only opens by itself once per perk level); stat points place themselves (2026-12-13).
                var perkOwed = Perks.Pending(P) != null;
                pointsText.text = "Pick a perk";
                pointsTag.style.display = perkOwed ? DisplayStyle.Flex : DisplayStyle.None;
            }
            var fresh = P.Data.Gear.Count(g => g.IsNew == true);
            invBtn.SetText(fresh > 0 ? $"Inventory ({fresh})" : "Inventory");
            BookMark();
            charPulse?.Stop();
            charBtn.style.scale = new Scale(Vector3.one);
            if (points > 0) charPulse = Anim.Float(1, 1.07f, 0.5f, s => charBtn.style.scale = new Scale(new Vector3(s, s, 1)), Ease.Linear, repeat: -1, yoyo: true);
        }

        VisualElement bookMark;
        Anim.Handle bookPulse;

        /// <summary>
        /// A level book handed over but not read yet (its card closed with Later) sits in the bag: a gold book badge on the
        /// Inventory button's corner, breathing, until it is read there.
        /// </summary>
        void BookMark()
        {
            var held = Books.HeldLevelBook(P, BlockMode.Fights);
            var unread = held != null && P.CountItem(Books.BookId(held.Id)) > 0;
            bookPulse?.Stop();
            bookPulse = null;
            if (!unread)
            {
                if (bookMark != null) bookMark.style.display = DisplayStyle.None;
                return;
            }
            if (bookMark == null || bookMark.parent != invBtn)
            {
                bookMark = new VisualElement { pickingMode = PickingMode.Ignore, name = "book mark" };
                Ui.Place(bookMark, 140 - 22, -14);
                Ui.Size(bookMark, 32, 32);
                Ui.Round(bookMark, 16);
                Ui.Border(bookMark, 2, Felt.Ink);
                bookMark.style.backgroundColor = Palette.TextGold;
                bookMark.style.transformOrigin = new TransformOrigin(Length.Percent(50), Length.Percent(50));
                Felt.Icon(bookMark, 4, 4, 20, "book");
                invBtn.Add(bookMark);
            }
            bookMark.style.display = DisplayStyle.Flex;
            var mark = bookMark;
            bookPulse = Anim.Float(1, 1.15f, 0.55f, s => mark.style.scale = new Scale(new Vector3(s, s, 1)), Ease.Linear, repeat: -1, yoyo: true);
        }

        /// <summary>
        /// One tracker row: a small gold pin in front when the exits' gold mark follows it, then its words. A click opens the
        /// map for its goal (focused: its page, the rest dimmed, the pin and the way); hovered, it turns gold.
        /// </summary>
        VisualElement TrackerRow(string text, MapGoal goal, bool tracked, bool gapBelow)
        {
            var line = new VisualElement { pickingMode = PickingMode.Position, name = "tracker-row" };
            line.style.flexDirection = FlexDirection.Row;
            line.style.alignItems = Align.Center;
            if (gapBelow) line.style.marginBottom = 6;
            var slot = new VisualElement { pickingMode = PickingMode.Ignore };
            slot.style.width = 18;
            slot.style.height = 20;
            slot.style.flexShrink = 0;
            line.Add(slot);
            if (tracked)
            {
                var gold = Design.Hex(0xffd34d);
                var edge = Felt.Groove;
                new PanelPaint(slot, 1, 0, 16, 20).Circle(7, 7, 6.5f, edge).Triangle(1.5f, 10, 12.5f, 10, 7, 19, edge).Circle(7, 7, 5, gold)
                    .Triangle(3, 9.5f, 11, 9.5f, 7, 17, gold).Circle(7, 7, 2, edge);
            }
            var label = FlowText(text, 16, Palette.Text, false, 0);
            label.pickingMode = PickingMode.Ignore;
            line.Add(label);
            if (goal != null)
            {
                line.RegisterCallback<PointerEnterEvent>(_ => label.style.color = Palette.TextGold);
                line.RegisterCallback<PointerLeaveEvent>(_ => label.style.color = Palette.Text);
                PanelKit.OnClick(line, () => OpenGoalMap(goal));
            }
            return line;
        }

        /// <summary>A tracker row clicked: the map for its goal (not over another menu, not while leaving).</summary>
        void OpenGoalMap(MapGoal goal)
        {
            if (ModalOpen || leaving) return;
            moveTarget = null;
            Sfx.Menu("page");
            mapModal = MapPanel.OpenGoal(P, room.Id, goal);
        }

        /// <summary>"+250 XP · +150 g · Thornheart Blade": what a quest pays this hero (their class's piece, and the plain items).</summary>
        string QuestRewardLine(QuestDef quest)
        {
            var parts = new List<string> { $"+{PanelKit.Num(quest.Rewards.Xp * Cheats.Rates)} XP", $"+{PanelKit.Num(quest.Rewards.Gold * Cheats.Rates)} g" };
            string classItem = null;
            quest.Rewards.ClassItems?.TryGetValue(P.Data.ClassId, out classItem);
            if (classItem != null) parts.Add(Db.Item(classItem).Name);
            if (quest.Rewards.Items != null) parts.AddRange(quest.Rewards.Items.GroupBy(i => i).Select(g => (g.Count() > 1 ? $"{g.Count()} x " : "") + Db.Item(g.Key).Name));
            return string.Join("  ·  ", parts);
        }

        static string GiverName(QuestDef quest) => Quests.GiverName(quest);

        /// <summary>The line on the boss's ask card and the loss card; always null since stat points place themselves (2026-12-13).</summary>
        public static string PointsHint(Player player)
        {
            return null; // stat points place themselves since 2026-12-13
        }

        /// <summary>A level from a quest: the burst and one toast. Its skill comes as a book on a card of its own (OfferLevelBook).</summary>
        void LevelUpToasts(int levelsGained, float delay)
        {
            if (levelsGained <= 0) return;
            Anim.After(delay, () =>
            {
                Fx.LevelUpBurst(World, player.X, player.Y);
                Sfx.Play("levelup");
                Ui.Toast($"Level up! Now level {P.Level}.", Palette.TextGood);
            });
        }

        /// <summary>
        /// Hunts handed in at a clerk (one, or all finished ones at once): one payout card over the board, then the level
        /// page once. It's saved now; the board and the room (HUD, tracker) redraw once the last card closes (`redraw`
        /// refreshes the room too). A skill the level brought comes as its book's card once the cards and the board are closed
        /// (OfferLevelBook waits for no modal).
        /// </summary>
        void HuntTurnedIn(RewardRun run, Action redraw)
        {
            RewardCards.Show(run, () => Save(false), redraw);
            Save(false);
        }

        void CompleteQuest(QuestDef quest, Npc npc)
        {
            PlayLog.Cause("quest");
            var result = Quests.TurnIn(P, quest, Rng);
            if (result == null) return;
            Sfx.Play("quest");
            var rewards = result.Rewards;
            Ui.Toast($"Quest complete: {quest.Name}", Palette.TextGold);
            var items = rewards.Items.Select(g => ItemUi.LootName(Db.Item(g.ItemId), g.Traits()));
            Ui.Toast(string.Join("   ", new[] { $"+{rewards.Xp} XP", $"+{rewards.Gold} gold" }.Concat(items)), Palette.TextGood);
            _ = Fx.CoinShower(World, new Vector2(npc.X, npc.Y - 120), new Vector2(320, 40), (int)Math.Ceiling(rewards.Gold / 6), () => Sfx.Play("coin"));
            LevelUpToasts(result.LevelsGained, 0.5f);
            Refresh();
            RefreshQuests();
            if (quest.EndsChapter != null) Anim.After(1.4f, () => ChapterComplete(quest.EndsChapter));
        }

        void ChapterComplete(string title)
        {
            var layer = Layer("chapter complete");
            layer.pickingMode = PickingMode.Position;
            layer.style.backgroundColor = new Color(0, 0, 0, 0.7f);
            var head = Ui.Text(layer, Design.Width / 2, 220, "Chapter Complete!", 72, Palette.TextGold, true, 0.5f, 0.5f, stroke: true);
            Ui.Text(layer, Design.Width / 2, 300, title, 30, Palette.Text, ax: 0.5f, ay: 0.5f);
            Ui.Text(layer, Design.Width / 2, 370, "Thanks for playing this early build. More chapters are on the way.\nYou can keep exploring, leveling and shopping.",
                20, Palette.TextDim, ax: 0.5f, ay: 0.5f, align: TextAnchor.MiddleCenter);
            Anim.Float(0.3f, 1, 0.6f, s => head.style.scale = new Scale(new Vector3(s, s, 1)), Ease.BackOut);
            Sfx.Play("victory");
            Fx.Confetti(World);
            long[] pops = { 0xffd75e, 0x7ec8ff, 0xff7b9c, 0x7dff9a };
            for (int i = 0; i < 6; i++)
            {
                Anim.After(i * 0.35f, () =>
                {
                    var x = Random.Range(200, (int)Design.Width - 200 + 1);
                    var y = Random.Range(120, 421);
                    Fx.Explosion(World, x, y, new long[] { 0xffffff, pops[Random.Range(0, pops.Length)], 0xffffff });
                    Sfx.Play("explode");
                });
            }
            new UiButton(layer, Design.Width / 2, 480, "Continue", layer.RemoveFromHierarchy, 240, 60);
        }

        // --- Boss ---

        void ConfirmBoss()
        {
            if (boss == null || ModalOpen) return;
            var def = boss.Def;
            // A gate guard is only ever fought until it's beaten, then it's gone.
            var rematch = !Travel.IsGuard(room) && !Quests.NeedsKill(P, def.Id);
            var heroic = rematch && def.Heroic != null;
            var h = Db.B.Heroic;
            // Unspent stat points get a line over the buttons (the card grows to hold it).
            var hint = PointsHint(P);
            var extra = hint != null ? 40 : 0;
            // Its weak spots and resists under the name, as on the battle's monster sheet (the same icons and hover words),
            // so the counter is known before the fight starts.
            var affinities = BattleScreen.AffinityParts(def);
            var row = affinities.Count > 0 ? 40 : 0;
            var modal = new UiModal(760, (heroic ? 350 : 300) + extra + row, rematch ? $"{def.Name} (rematch)" : def.Name, log: "boss:" + def.Id);
            if (row > 0)
            {
                var icons = new VisualElement { pickingMode = PickingMode.Ignore };
                Ui.Place(icons, 380, 78, 0.5f, 0.5f);
                icons.style.flexDirection = FlexDirection.Row;
                icons.style.alignItems = Align.Center;
                foreach (var part in affinities) icons.Add(part);
                modal.Content.Add(icons);
            }
            var intro = room.Boss?.Intro ?? "It turns toward you.";
            // Story text off: the card keeps only what the fight means, not the boss's opening line.
            var opening = Saves.StoryText ? $"{intro}\n" : "";
            var text = rematch
                ? $"It is back. There is no running from this fight.\nRematch: {Math.Round(Db.B.BossRepeatRewards * 100)}% XP and gold, full loot{(Features.On(P, "sigils") ? " (Sigils drop more often from bosses)" : "")}." +
                  (heroic
                      ? $"\n{HeroicLine(h, def.Heroic.Text)}" +
                        $"\nHeroic pays full XP and gold, {h.LootRolls} gear rolls."
                      : "")
                : $"{opening}There is no running from this fight.";
            Ui.Text(modal.Content, 380, (heroic ? 135 : 110) + row, text, rematch ? 18 : 22, ax: 0.5f, ay: 0.5f, wrap: 700, align: TextAnchor.MiddleCenter);
            var y = (heroic ? 280 : 230) + extra + row;
            if (hint != null) Ui.Text(modal.Content, 380, y - 64, hint, 20, Palette.TextGold, true, 0.5f, 0.5f);
            // E / Space / Enter: Fight; Esc: Not yet. Heroic stays the mouse's (a harder fight is never a key's default).
            if (heroic)
            {
                UiKeys.Confirm(new UiButton(modal.Content, 150, y, "Fight", () => { modal.Close(); StartBossBattle(); }, 200));
                new UiButton(modal.Content, 380, y, "Heroic", () => { modal.Close(); StartBossBattle(true); }, 200);
                UiKeys.Cancel(new UiButton(modal.Content, 610, y, "Not yet", () => modal.Close(), 200));
            }
            else
            {
                UiKeys.Confirm(new UiButton(modal.Content, 260, y, "Fight", () => { modal.Close(); StartBossBattle(); }, 220));
                UiKeys.Cancel(new UiButton(modal.Content, 500, y, "Not yet", () => modal.Close(), 220));
            }
        }

        /// <summary>
        /// The rematch card's Heroic line: "Heroic: +3 levels, +25% damage and a new move (Seed Burst every 4th move: Spores
        /// and Poison at once)." Its last two words are held together (a no-break space), so a wrapped line never leaves
        /// "once)." alone.
        /// </summary>
        public static string HeroicLine(HeroicTuning h, string move)
        {
            var line = $"Heroic: +{h.Levels} levels, +{Math.Round((h.Damage - 1) * 100)}% damage and a new move ({move.TrimEnd('.', ' ')}).";
            var last = line.LastIndexOf(' ');
            return last > 0 ? line.Substring(0, last) + " " + line.Substring(last + 1) : line;
        }

        void StartBossBattle(bool heroic = false)
        {
            if (boss == null || leaving) return;
            leaving = true;
            ShowPrompt(false);
            Session.SaveRoom(new RoomSnapshot { RoomId = room.Id, FightingUid = -1 });
            RememberRoom();
            SaveLocation();
            Sfx.Play("encounter");
            labels.style.display = DisplayStyle.None;
            GameRoot.I.Shake(0.5f, 19);
            GameRoot.I.Flash(0.3f, new Color(1, 0.235f, 0.235f));
            GameRoot.I.View(viewX + Design.Width / 2, Design.Height / 2, 1.4f, 0.6f, Ease.CubicIn);
            var setup = new BattleSetup { ZoneId = room.ZoneId, MonsterId = boss.Def.Id, RoomId = room.Id, X = player.X, Y = player.Y, Heroic = heroic };
            Anim.After(0.6f, () => GameRoot.I.Go(MapFight.Screen(setup), 0.3f));
        }
    }
}
