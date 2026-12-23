using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;
using static Drakepg.ClimbMask;

namespace Drakepg
{
    // What a climb did toward its masks' ways to lead (2026-12-22): on the end panel a bar a worn mask, filling from where
    // it was; and when one fills, its own page over the panel: the mask is crowned, its way is played on six blocks, and it
    // may lead from the next climb on, at once.
    public sealed partial class MaskClimbScreen
    {
        /// <summary>The three worn masks, each with its way's bar (a crown where the way is already earned).</summary>
        void DeedStrip(ClimbReward reward, float y)
        {
            if (ClimbLeads.Resting) return;
            var p = ClimbStore.Progress;
            const float CellW = 262, BarW = 186;
            for (int i = 0; i < 3; i++)
            {
                int k = Run.Worn[i];
                var cell = Ui.Rect(overlay, 640 + (i - 1) * CellW - CellW * .5f, y, CellW, 50, Color.clear);
                cell.name = "climb-deed-" + i;
                Tooltip.Attach(cell, ClimbLeads.Names[k], p.CanLead(k) ? ClimbLeads.Words(k) : $"{ClimbLeads.DeedWords(k)} ({p.Deeds[k]} so far), then {Names[k]} can lead: {ClimbLeads.Words(k)}");
                var face = new ClimbMask(cell, 30, 26, 42, k);
                var tint = ClimbSkin.Of(k);
                bool had = reward.DeedsWere == null || reward.DeedsWere[i] >= 1, has = p.CanLead(k);
                if (!has) face.style.opacity = .85f;
                Fonts.Title(Ui.Text(cell, 60, 14, ClimbLeads.Names[k], 16, has ? tint : Word(Muted), false, 0, .5f));
                if (had)
                {
                    new CrownMark(cell, 30, 2, 24);
                    Ui.Text(cell, 60, 35, Run.Lead == k ? (p.LeadDeep[k] > 0 ? $"led to depth {p.LeadDeep[k]}" : "led this run") : "can lead", 14, Word(Muted), true, 0, .5f);
                    continue;
                }
                float was = reward.DeedsWere[i], now = p.DeedShare(k);
                new ClimbBox(cell, 60, 30, BarW, 9, 4.5f).Set(new Color(tint.r, tint.g, tint.b, .16f), new Color(tint.r, tint.g, tint.b, .45f), 1);
                var bar = new ClimbBox(cell, 60, 30, 0, 9, 4.5f);
                bar.Set(tint, Color.clear, 0);
                void Fill(float u)
                {
                    float w = BarW * Mathf.Lerp(was, now, u);
                    bar.style.width = w;
                    bar.style.display = w < 1 ? DisplayStyle.None : DisplayStyle.Flex;
                }
                Fill(0);
                Anim.Float(0, 1, .9f, Fill, Ease.CubicOut, .35f + .15f * i);
            }
        }

        readonly bool[] deedTold = new bool[MaskClimb.Kinds];
        VisualElement deedNote;

        /// <summary>The moment a worn mask's deed is done, in the fight: a line over the row says it can lead now.</summary>
        void StepDeeds()
        {
            if (ClimbLeads.Resting) return;
            if (Run.Setup == null) return;
            var p = ClimbStore.Progress;
            foreach (int k in Run.Worn)
            {
                if (deedTold[k] || p.CanLead(k) || p.DeedsNow(Run, k) < ClimbLeads.DeedAt[k]) continue;
                deedTold[k] = true;
                // Told is earned: kept at once, however the climb goes on.
                ClimbStore.KeepDeeds(Run);
                deedNote?.RemoveFromHierarchy();
                var note = deedNote = Ui.Rect(Root, 236, 474, 330, 58, Color.clear);
                note.name = "climb-deed-done";
                note.pickingMode = PickingMode.Ignore;
                note.style.transformOrigin = new TransformOrigin(0, Length.Percent(100));
                new ClimbBox(note, 0, 0, 330, 58, 6).Set(Design.Hex(0x0d1118, .9f), Design.Hex(0xffc93c), 2);
                new ClimbMask(note, 34, 32, 46, k);
                new CrownMark(note, 34, 7, 26);
                Ui.Text(note, 68, 18, "NEW WAY TO PLAY", 13, Design.Hex(0xffc93c), true, 0, .5f);
                Fonts.Title(Ui.Text(note, 68, 39, ClimbLeads.Names[k], 21, Design.Hex(0xf6ecd8), false, 0, .5f));
                Sfx.Play("rare");
                Anim.Float(0, 1, 5, u =>
                {
                    float age = u * 5, pop = Mathf.Max(0, 1 - age * 2.6f);
                    note.style.scale = new Scale(Vector3.one * (1 + .3f * pop * pop));
                    note.style.opacity = Mathf.Clamp01((5 - age) * 2);
                }, Ease.Linear).OnComplete(() => note.RemoveFromHierarchy());
            }
        }

        /// <summary>The page of each way earned in this climb, one after another, over the end panel.</summary>
        void NewWays(ClimbReward reward, int at = 0)
        {
            if (reward.Leads == null || at >= reward.Leads.Count || Run.Setup == null) return;
            int k = reward.Leads[at];
            var after = main;
            main = null;
            var tint = ClimbSkin.Of(k);
            var page = Ui.Rect(Root, 0, 0, 1280, 720, ClimbSkin.Paper ? PaperCream : Design.Hex(0x090c13), blocksClicks: true);
            page.name = "climb-new-way";
            var glow = new ClimbBox(page, 640 - 110, 92, 220, 220, 110);
            glow.Set(ClimbSkin.Wash(k, .22f), new Color(tint.r, tint.g, tint.b, .8f), 2);
            Ui.Text(page, 640, 58, "A NEW WAY TO PLAY", 20, Word(Brass), true, .5f, .5f);
            var face = new ClimbMask(page, 640, 208, 178, k);
            var crown = new CrownMark(page, 640, 104, 84);
            Title(page, 640, 352, ClimbLeads.Names[k], 54, tint);
            Ui.Text(page, 640, 402, ClimbLeads.Words(k), 21, Word(Cream), false, .5f, .5f);
            new ClimbLeadDemo(page, 640, 448, k).style.scale = new Scale(Vector3.one * 1.3f);
            // The crown comes down onto it.
            crown.style.opacity = 0;
            Anim.Float(0, 1, .45f, u =>
            {
                crown.style.opacity = Mathf.Clamp01(u * 3);
                crown.style.translate = new Translate(0, -130 * (1 - u));
                if (u >= 1) face.style.scale = new Scale(Vector3.one);
            }, Ease.CubicIn, .35f).OnComplete(() =>
            {
                Sfx.Play("rare");
                Anim.Float(0, 1, .4f, u =>
                {
                    float s = Mathf.Sin(u * Mathf.PI) * (1 - u);
                    face.style.scale = new Scale(new Vector3(1 + .14f * s, 1 - .14f * s, 1));
                    glow.style.scale = new Scale(Vector3.one * (1 + .22f * s));
                }, Ease.Linear);
            });
            void Close(bool lead)
            {
                if (page.parent == null) return;
                if (lead) ClimbStore.Crown(Run.Setup, k, reward.Won);
                page.RemoveFromHierarchy();
                main = after;
                mainFrom = Time.unscaledTime + .3f;
                NewWays(reward, at + 1);
            }
            // A beat late, so the last clicks of the fight never answer it.
            Anim.After(.7f, () =>
            {
                if (page.parent == null) return;
                PaperUi.Button(page, 640, 610, "Let it lead", () => Close(true), 280, 64, 28, ClimbSkin.Paper ? Tone.Accent : ClimbSkin.Gold, ClimbSkin.Paper ? Tone.Ink : ClimbSkin.Gold).name = "way-take";
                PaperUi.Button(page, 640, 672, "Not now", () => Close(false), 160, 38, 17, Tone.Accent, Tone.Ink, false).name = "way-later";
            });
        }
    }
}
