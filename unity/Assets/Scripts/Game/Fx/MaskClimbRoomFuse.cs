using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;
using static Drakepg.ClimbMask;

namespace Drakepg
{
    // Two masks become one, on the square where they stand (2026-12-23, his "Fusing mask is unintuitive currently": it was a
    // card between two fights that changed nothing one could see). After a run's second fight the pins wait and gold rings
    // breathe round his three masks. He presses one and it rises; over any other the strip already says what the two would be.
    // He presses that one, it flies into the first, and one face of two halves stands there with the blocks it will drop. The
    // stand that came free asks for a third, the masks open beside it, and with that one in the pins drop in. Until then a
    // press on the fused mask takes it apart again. The rules: MaskClimb.Fuse.cs; nothing is kept before the third is in.
    public sealed partial class MaskClimbRoom
    {
        enum Fusion { Off, First, Second, Meeting, Third }
        Fusion fusing;
        // The two worn as one, or on their way to it; the stand the second one leaves.
        (int A, int B) pair = (-1, -1);
        int freeSlot = -1;
        // They have met: one face stands there.
        bool Joined => pair.B >= 0 && fusing != Fusion.Meeting;
        VisualElement fuseStrip, fuseBlocks;
        Label fuseTitle, fuseLine;
        SpriteRenderer fuseGlow;
        float fuseShown, fuseStays, fuseFlash, fuseX = 640, thirdIn;
        const float FuseTop = 293, StripHigh = 62;

        /// <summary>Two masks are to be put together first: no fight begins before that.</summary>
        public bool FusionUp => fusing != Fusion.Off || ClimbStore.FusionOwed;

        /// <summary>The square waits for the two to be pressed (for the driver).</summary>
        public bool Asks => fusing == Fusion.First;

        void MakeFuse()
        {
            pair = ClimbStore.Fused;
            var s = fuseStrip = new VisualElement { name = "room-fuse", pickingMode = PickingMode.Ignore };
            Ui.Place(s, 0, FuseTop);
            s.style.height = StripHigh;
            s.style.flexDirection = FlexDirection.Row;
            s.style.alignItems = Align.Center;
            s.style.paddingLeft = s.style.paddingRight = 24;
            s.style.opacity = 0;
            var card = new ClimbStrip(s) { Slant = 10 };
            card.style.left = card.style.right = card.style.top = card.style.bottom = 0;
            // Three of its blocks joined, as they will lie in the row.
            fuseBlocks = new VisualElement { pickingMode = PickingMode.Ignore };
            fuseBlocks.style.width = 111;
            fuseBlocks.style.height = 48;
            fuseBlocks.style.marginRight = 16;
            fuseBlocks.style.flexShrink = 0;
            s.Add(fuseBlocks);
            var words = new VisualElement { pickingMode = PickingMode.Ignore };
            words.style.alignItems = Align.Center;
            s.Add(words);
            fuseTitle = Ui.Text(words, 0, 0, "", 23, ClimbSkin.Words, false);
            fuseLine = Ui.Text(words, 0, 0, "", 15.5f, ClimbSkin.Words, false);
            fuseTitle.style.position = fuseLine.style.position = Position.Relative;
            Fonts.Title(fuseTitle);
            Root.Add(s);
            fuseGlow = Fx.Image(stage, Fx.Tex.Soft, 640, 360, 0xffd98a, 0, 1, true, Design.Depth(rowFeet.y + 6) + 58);
            Ready();
        }

        /// <summary>The boxes a pair's blocks are drawn on, loaded before they are asked for.</summary>
        void Ready()
        {
            if (pair.A >= 0) foreach (var key in PaperPiece.BareKeys(pair.A)) Art.Preload(key);
            else if (ClimbStore.FusionOwed) foreach (int k in slots) foreach (var key in PaperPiece.BareKeys(k)) Art.Preload(key);
        }

        /// <summary>What stands on the square changed from outside (the run given up, a cheat).</summary>
        void ForgetFuse()
        {
            fusing = Fusion.Off;
            pair = ClimbStore.Fused;
            freeSlot = -1;
            fuseStays = thirdIn = 0;
        }

        void Ask()
        {
            fusing = Fusion.First;
            pair = (-1, -1);
            freeSlot = -1;
            RefreshRow();
            FuseWords();
        }

        /// <summary>A press on one of the three stands.</summary>
        public void PressRow(int slot)
        {
            int k = slots[slot];
            switch (fusing)
            {
                case Fusion.Off:
                    // The fused one stays as it is for this run; under the pointer it says what it is.
                    if (pair.A >= 0 && k == pair.A) { ClosePanel(); figs[k].PopSpeed = 3; Sfx.Play("click"); return; }
                    if (!ClimbStore.FusionOwed) OpenMasks(slot);
                    else if (fresh.Count == 0)
                    {
                        // Quicker than the words over the place he just won: his press is the first one.
                        toldLeft = Mathf.Min(toldLeft, .3f);
                        Ask();
                        PressRow(slot);
                    }
                    return;
                case Fusion.First:
                    pair = (k, -1);
                    fusing = Fusion.Second;
                    Sfx.Play("equip", 1.1f);
                    break;
                case Fusion.Second when k == pair.A:
                    Sfx.Play("click");
                    Ask();
                    return;
                case Fusion.Second:
                    pair = (pair.A, k);
                    fusing = Fusion.Meeting;
                    freeSlot = slot;
                    slots[slot] = -1;
                    Retarget();
                    Sfx.Play("swish", .9f);
                    break;
                case Fusion.Third when slot == freeSlot:
                    OpenMasks(slot);
                    return;
                case Fusion.Third when k == pair.A:
                    TakeApart();
                    return;
                default:
                    return;
            }
            RefreshRow();
            FuseWords();
        }

        // The second one is in: one face, a burst in both colours.
        void Met()
        {
            fusing = Fusion.Third;
            var at = wornAt[SlotOf(pair.A)];
            figs[pair.B].Shown = 0;
            figs[pair.A].Pop = .1f;
            figs[pair.A].PopSpeed = 7.5f;
            fuseFlash = 1;
            foreach (long tint in new[] { Tints[pair.A], Tints[pair.B], 0xffe28cL }) Sparks(at, 16, 60, 270, tint);
            Sfx.Play("levelup");
            thirdIn = 1.1f;
            RefreshRow();
            FuseWords();
        }

        void TakeApart()
        {
            ClosePanel();
            slots[freeSlot] = pair.B;
            var m = figs[pair.B];
            m.Shown = 1;
            m.At = wornAt[SlotOf(pair.A)];
            Ask();
            Retarget();
            Sfx.Play("page");
        }

        /// <summary>The masks that may take the free stand.</summary>
        public bool CanFill(int kind) => fusing == Fusion.Third && P.Owns(kind) && !held[kind] && kind != pair.B && SlotOf(kind) < 0;

        /// <summary>The third one is chosen: the run goes on with the two as one.</summary>
        public void Fill(int kind)
        {
            if (!CanFill(kind) || !ClimbStore.Fuse(pair.A, pair.B, kind)) { Sfx.Play("denied"); if (panel != null) Nudge(panel); return; }
            ClosePanel();
            fusing = Fusion.Off;
            freeSlot = -1;
            fuseStays = .5f;
            System.Array.Copy(ClimbStore.Worn, slots, 3);
            Sfx.Play("swish", 1.1f);
            Retarget();
            Refresh();
            DropPins();
        }

        /// <summary>The words under the pointer on a stand: the fused one says what it is.</summary>
        (string, string) RowTold(int slot) => fusing == Fusion.Off && pair.B >= 0 && slots[slot] == pair.A
            ? (ClimbBook.FusedName(pair.A, pair.B), ClimbBook.FusedWords(pair.A, pair.B)) : ("", "");

        /// <summary>The strip over the square: what is asked now, or what the two are.</summary>
        void FuseWords()
        {
            int over = rowAt >= 0 ? slots[rowAt] : -1;
            var now = pair.B >= 0 ? pair : fusing == Fusion.Second && over >= 0 && over != pair.A ? (pair.A, over) : (-1, -1);
            fuseTitle.text = now.Item1 >= 0 ? ClimbBook.FusedName(now.Item1, now.Item2) : fusing == Fusion.Second ? Names[pair.A] + " and ..." : "Fuse two masks";
            fuseLine.text = now.Item1 >= 0 ? ClimbBook.FusedWords(now.Item1, now.Item2) : fusing == Fusion.Second ? "Press the second one." : "Press the two that become one.";
            fuseBlocks.style.display = now.Item1 >= 0 ? DisplayStyle.Flex : DisplayStyle.None;
            fuseBlocks.Clear();
            if (now.Item1 < 0) return;
            for (int i = 0; i < 3; i++)
                new PaperPiece(fuseBlocks, i * 37, 0, 37, 48, now.Item1) { Guest = now.Item2 }.Set(now.Item1, i == 0, i == 2, false, 1.5f);
        }

        void StepFuse(float dt)
        {
            // One thing said at a time: the words over the place just won go first.
            if (fusing == Fusion.Off && ClimbStore.FusionOwed && fresh.Count == 0 && toldLeft < .3f && clock > .9f && InputEnabled) Ask();
            if (fusing == Fusion.Meeting && figs[pair.B].Fly >= 1) Met();
            if (thirdIn > 0 && (thirdIn -= dt) <= 0 && fusing == Fusion.Third && panel == null && InputEnabled) OpenMasks(freeSlot);
            if (fusing == Fusion.Off) fuseStays -= dt;
            fuseShown = Mathf.MoveTowards(fuseShown, fusing != Fusion.Off || fuseStays > 0 ? 1 : 0, dt * 5);
            // Beside the open panel, not under it.
            float half = fuseStrip.layout.width > 0 ? fuseStrip.layout.width * .5f : 160;
            fuseX = Mathf.Lerp(fuseX, panel != null ? Mathf.Min(640, PanelAt.x - 14 - half) : 640, 1 - Mathf.Exp(-12 * dt));
            fuseStrip.style.left = fuseX - half;
            fuseStrip.style.opacity = fuseShown;
            fuseStrip.style.translate = new Translate(0, (1 - fuseShown) * 10);
            // A burst of light as they meet, then a soft halo while the third is awaited.
            fuseFlash = Mathf.MoveTowards(fuseFlash, 0, dt / .55f);
            bool halo = pair.A >= 0 && SlotOf(pair.A) >= 0;
            float soft = fusing == Fusion.Third ? .30f + .10f * Mathf.Sin(clock * 3) : fusing == Fusion.Second ? .22f : 0;
            var c = fuseGlow.color;
            c.a = halo ? Mathf.Max(soft, fuseFlash * .95f) : 0;
            fuseGlow.color = c;
            if (!halo) return;
            var at = figs[pair.A].At;
            fuseGlow.transform.position = Design.World(at.x, at.y);
            float wide = wornSide * (2.1f + 2.2f * fuseFlash);
            Stretch(fuseGlow, wide, wide);
        }

        /// <summary>How the ring round a stand shows while two masks are chosen (0 to 1).</summary>
        float FuseRing(int slot)
        {
            float breath = .62f + .30f * Mathf.Sin(clock * 4);
            bool over = rowAt == slot;
            return fusing switch
            {
                Fusion.First => over ? 1 : breath,
                Fusion.Second => over || slots[slot] == pair.A ? 1 : breath,
                Fusion.Third => slot == freeSlot ? breath : over && slots[slot] == pair.A ? 1 : 0,
                _ => 0
            };
        }
    }
}
