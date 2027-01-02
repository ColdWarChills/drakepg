using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// What was in the raccoon's sack (2027-01-02; the rules: Rules/RoadFinds.cs): one board after the fight, before the one that says how it went. Its picture, its name, what it does, and whose
    /// block comes first and whose after it, for it is made for two. The gold press puts it into its hero's hand. If the other one is at home the same board says so then, and its gold press leads
    /// to where the three are chosen, with that one asked about already. Below its picture all there are, those not found yet as dark shapes.
    /// </summary>
    internal sealed class RoadFound : VisualElement
    {
        /// <summary>The press he was still making for a block counts for nothing.</summary>
        const float Deaf = .45f;
        const float W = 838, H = 440, X = (1280 - W) * .5f, Y = 122, In = 34, Top = Y + 112, PicW = 380, Right = X + In + PicW + 34, RightW = X + W - In - Right, Foot = Y + H - 70, LaterW = 104;
        /// <summary>A block here, so many times as big as in the fight; the middle of the first one and of the second from the column's left edge.</summary>
        const float Big = 1.22f, FirstAt = 52, ThenAt = 196;

        readonly VisualElement all;
        readonly RoadFind find;
        readonly RoadGains gains;
        readonly Action done;
        readonly Action<int> along;
        VisualElement words;
        /// <summary>He holds it, and these are at home: that is asked now.</summary>
        List<int> home;
        float time;
        bool over;

        /// <summary>A press counts now.</summary>
        public bool Ready => !over && time > Deaf;

        /// <summary>`done`: the board is closed, the fight's own comes; `along`: to where the three are chosen, and this one is to come along.</summary>
        public RoadFound(VisualElement root, RoadFind find, RoadGains gains, Action done, Action<int> along)
        {
            (this.find, this.gains, this.done, this.along) = (find, gains, done, along);
            name = "road-found";
            pickingMode = PickingMode.Position;
            Ui.Place(this, 0, 0);
            Ui.Size(this, 1280, 720);
            style.backgroundColor = new Color(RoadKit.Veil.r, RoadKit.Veil.g, RoadKit.Veil.b, .42f);
            RegisterCallback<PointerDownEvent>(e => e.StopPropagation());
            root.Add(this);
            all = RoadCut.Part(this, 0, 0, 1280, 720);
            all.usageHints = UsageHints.DynamicTransform;

            RoadKit.Frame(all, X, Y, W, H);
            var head = RoadKit.Row(all, X + In, Y + 15, W - 2 * In, 76, Justify.FlexStart);
            head.style.alignItems = Align.FlexStart;
            head.Add(RoadKit.NameIn("Found", 54, RoadKit.Gold));
            var where = RoadKit.In("in the raccoon's sack", 19, RoadKit.Dim, off: 16);
            where.style.marginTop = 33;
            head.Add(where);
            RoadKit.Line(all, X + In, Y + 92, W - 2 * In, RoadKit.Bronze);

            float high = RoadCrowd.High(PicW);
            RoadCut.Part(all, X + In, Top, PicW, high, ctx => RoadKit.Flat(ctx, 0, 0, PicW, high, RoadKit.Ink));
            RoadKit.Pic(all, Deed(find), X + In + 1.6f, Top + 1.6f, PicW - 3.2f, high - 3.2f).style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover);

            // All there are; the new one turns over.
            float y = Foot + 3, s = 42;
            int have = 0;
            for (int i = 0; i < RoadFinds.All.Length; i++)
            {
                var f = RoadFinds.All[i];
                bool his = gains.HasFind(f.Number);
                if (his) have++;
                var on = RoadCut.Part(all, X + In + i * (s + 8), y, s, s);
                if (f == find) RoadShape.Turn(on, RoadKit.Weapon(on, f.Kind, f.Arm, 0, 0, s, true), RoadKit.Weapon(on, f.Kind, f.Arm, 0, 0, s), .55f, "equip");
                else RoadKit.Weapon(on, f.Kind, f.Arm, 0, 0, s, !his);
            }
            RoadKit.Say(all, X + In + RoadFinds.All.Length * (s + 8) + 8, y + 10, $"{have} of {RoadFinds.All.Length} found", 18, RoadKit.Dim);

            Says();
            Step(0);
        }

        static string Deed(RoadFind f) => RoadTold.WeaponArt(f.Kind, f.Arm).Replace("weapon_", "ui_deed_");

        /// <summary>What it shows is read in while they fight.</summary>
        public static void Ahead(int loot)
        {
            if (loot < 0) return;
            Art.Preload(Deed(RoadFinds.All[loot]));
            foreach (var f in RoadFinds.All) Art.Preload(RoadTold.WeaponArt(f.Kind, f.Arm));
        }

        static string Called(int kind) => ClimbBook.MaskNames[kind];

        /// <summary>The right side and the presses: what it is, or who is missing for it.</summary>
        void Says()
        {
            words?.RemoveFromHierarchy();
            words = RoadCut.Part(all, 0, 0, 1280, 720);
            if (home == null)
            {
                RoadKit.Name(words, Right, Top - 9, RoadTold.Weapon(find.Kind, find.Arm), 34, RoadKit.Text);
                RoadKit.Lines(words, Right, Top + 42, RightW, RoadTownThing.Does(find.Kind, find.Arm), 20, RoadKit.Text);
                // Whose block first, and whose after it.
                float y = Top + 112;
                Block(FirstAt, y, "First", find.First);
                Block(ThenAt, y, "Then", find.Then);
                float ax = Right + (FirstAt + ThenAt) * .5f - 15, ay = y + 24 + RoadSkillSheet.PieceH * Big * .5f - 9;
                RoadCut.Part(words, ax, ay, 30, 18, ctx => RoadKit.Fill(ctx, RoadKit.Lit, 30, 9, 18, 18, 18, 11.6f, 0, 11.6f, 0, 6.4f, 18, 6.4f, 18, 0));
            }
            else
            {
                for (int i = 0; i < home.Count; i++) RoadKit.Tile(words, home[i], Right + i * 92, Top, 82, 82);
                RoadKit.Name(words, Right, Top + 94, home.Count > 1 ? $"{Called(home[0])} and {Called(home[1])} are at home" : $"{Called(home[0])} is at home", home.Count > 1 ? 25 : 30, RoadKit.Text);
                RoadKit.Lines(words, Right, Top + 138, RightW, $"It is made for {Called(find.Kind)} and {Called(find.With)} together.", 20, RoadKit.Text);
            }
            string yes = home == null ? "Give it to " + Called(find.Kind) : home.Count > 1 ? "Change the team" : $"Take {Called(home[0])} along";
            RoadKit.Button(words, Right, Foot, LaterW, 48, RoadKit.Push.Plain, home == null ? "Later" : "Not now", 20, home == null ? "road-found-later" : "road-found-stay", No);
            RoadKit.Button(words, Right + LaterW + 12, Foot, RightW - LaterW - 12, 48, RoadKit.Push.Pay, yes, 21, home == null ? "road-found-take" : "road-found-along", Yes);
        }

        void Block(float mid, float y, string word, int kind)
        {
            const float w = 130;
            RoadKit.Mid(words, Right + mid - w * .5f, y, w, word, 17, RoadKit.Dim);
            RoadSkillSheet.One(words, Right + mid - RoadSkillSheet.PieceW * Big * .5f, y + 24, Big, kind);
            RoadKit.Mid(words, Right + mid - w * .5f, y + 30 + RoadSkillSheet.PieceH * Big, w, Called(kind), 19, RoadKit.Text, true);
        }

        /// <summary>The gold press (Enter and Space too).</summary>
        public void Yes()
        {
            if (!Ready) return;
            if (home != null)
            {
                over = true;
                along(home[0]);
                return;
            }
            gains.Take(find);
            RoadStore.Save();
            PlayLog.RoadPage("found taken", find.Kind);
            Sfx.Play("equip");
            home = new List<int>();
            foreach (int kind in new[] { find.Kind, find.With }) if (!gains.Goes(kind)) home.Add(kind);
            if (home.Count == 0) { Closes(); return; }
            // (A second press of the same kind is a second answer: it waits as long as the first one.)
            time = Deaf - .25f;
            Says();
        }

        /// <summary>"Later", "Not now", and Esc.</summary>
        public void No()
        {
            if (!Ready) return;
            Sfx.Play("tap");
            Closes();
        }

        void Closes()
        {
            over = true;
            RemoveFromHierarchy();
            done();
        }

        public void Step(float dt)
        {
            time += dt;
            float u = MaskClimbScreen.Smooth(0, 1, Mathf.Clamp01(time / .18f));
            if (style.opacity != u) style.opacity = u;
            all.style.translate = new Translate(0, 18 * (1 - u));
        }
    }
}
