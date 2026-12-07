using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;

namespace Drakepg
{
    /// <summary>
    /// What the paper hero wears (week plan job 4): each piece the kit of the armor worn in its slot (ItemDef.Kit in
    /// src/data; plate and other heavy metal armor kit b, leather and hide kit c (job 5), cloth robes kit d, Thornwarden e, Traveler's Garb f, the Stormwatch helm g, the rest kit a: a stand-in until
    /// the art plan for gear looks),
    /// an empty slot kit a; the weapon in hand drawn in place of the kit's sword, its grip on the sword's pin in the near
    /// (right) fist, along the sword's axis. Scene-free (EditMode tests).
    /// </summary>
    public static class DollGear
    {
        /// <summary>The kit an empty slot (or armor naming no kit) wears.</summary>
        public const string BaseKit = "a";
        /// <summary>The armor slots that dress pieces (DollPieceDef.Slot and Over).</summary>
        public static readonly string[] ArmorSlots = { "helm", "body", "gloves", "legs", "boots" };
        /// <summary>A weapon's length (share of the hero's height) and grip when the item names none (Figure.cs's rule).</summary>
        public const double DefaultSize = 0.6, DefaultGrip = 0.85;

        /// <summary>The kit an armor piece puts on: its own when the doll has it, else kit a (none worn: kit a).</summary>
        public static string KitOf(ItemDef armor, DollDef doll) =>
            armor?.Kit != null && doll?.Kits != null && doll.Kits.Contains(armor.Kit) ? armor.Kit : BaseKit;

        /// <summary>The names of the pieces a worn armor piece dresses, whole or in part: its slot's, those it goes over,
        /// and those whose top it dresses (leggings: the knee at the top of each shin).</summary>
        public static List<string> PiecesOf(ItemDef armor, DollDef doll)
        {
            var slot = armor.Slot ?? "body";
            var list = new List<string>();
            foreach (var p in doll.Pieces)
                if (p.Slot == slot || p.Over == slot || (p.Top == slot && p.Cut > 0 && p.Cut < 1)) list.Add(p.Name);
            return list;
        }

        /// <summary>
        /// The armor that dresses piece `i`, from what is worn per slot (`worn(slot)`, null: nothing). Body armor leaves
        /// the legs alone, except a robe: armor whose kit draws a worn extra (`skirted`: the robe's skirt) also dresses
        /// the pieces that extra hangs from and swings with (the hips and thighs under the skirt) while nothing is worn
        /// in their own slot, so a robe alone doesn't stand on the pants beside its skirt.
        /// </summary>
        public static ItemDef Dresser(DollRig rig, int i, Func<string, ItemDef> worn, Func<ItemDef, bool> skirted = null)
        {
            var d = (rig.Over[i] != null ? worn(rig.Over[i]) : null) ?? worn(rig.Slots[i]);
            if (d != null || skirted == null) return d;
            foreach (var e in rig.Swaying)
            {
                if (rig.Parent[e] != i && Array.IndexOf(rig.SwayWith[e], i) < 0) continue;
                var robe = worn(rig.Slots[e]);
                if (robe != null && skirted(robe)) return robe;
            }
            return null;
        }

        /// <summary>The armor that dresses the top of piece `i` (DollRig.Top; null: nothing worn there, or a piece
        /// without a top).</summary>
        public static ItemDef TopDresser(DollRig rig, int i, Func<string, ItemDef> worn) => rig.Top[i] != null ? worn(rig.Top[i]) : null;

        /// <summary>How a weapon's kind sits in the fist (a kind the data lacks: as the kit's sword).</summary>
        public static DollHeld HeldOf(ItemDef weapon, DollDef doll) =>
            weapon != null && doll?.Held != null && doll.Held.TryGetValue(Db.WeaponKind(weapon), out var h) && h != null ? h : new DollHeld();

        /// <summary>
        /// The weapon's drawing in place of the kit's sword: its size and grip pin in the rig's drawing px (y down; the
        /// grip at the art's middle across, `Grip` down from its top) and its turn from the sword's angle. `art`: the
        /// weapon art's size (texels; upright, handle at the bottom). `heroTexels`: today's hero's height (its bare art)
        /// in texels of the doll's picture: the item's `Size` is a share of it, so the weapon is as long as in today's
        /// hero's hand (Figure.cs).
        /// </summary>
        public static (Vector2 size, Vector2 pin, float turn) Hold(DollRig rig, DollDef doll, ItemDef weapon, Vector2 art, float heroTexels)
        {
            var held = HeldOf(weapon, doll);
            var length = (float)((weapon.Size ?? DefaultSize) * (held.Size ?? 1)) * heroTexels;
            var k = length / Mathf.Max(1, art.y) / rig.Motion.scale;
            var size = art * k;
            var pin = new Vector2(art.x / 2, (float)(weapon.Grip ?? DefaultGrip) * art.y) * k;
            // the art's axis is straight up (90 degrees on its drawing), the sword's the rig's rest axis of that piece
            var axis = rig.Weapon >= 0 ? rig.Rest[rig.Weapon] - 90 : 0;
            return (size, pin, axis + (float)held.Turn);
        }

        /// <summary>
        /// Room around the baked picture (left, right, bottom, top texels) so every one of `weapons` stays in the picture
        /// through every move: how far its two ends (and half its width) reach past the picture's edges, at most. Below
        /// the feet nothing is added: a weapon pointing into the ground (a staff as he falls) ends a little under them.
        /// </summary>
        public static Vector4 Reach(DollRig rig, DollDef doll, IEnumerable<ItemDef> weapons, float heroTexels)
        {
            var w = rig.Weapon;
            var m = rig.Motion;
            if (w < 0 || m.moves == null) return Vector4.zero;
            // the sword piece's pin and angle in every baked frame (the same whatever is held)
            var pose = new DollPose(rig);
            var at = new List<Vector2>();
            var angle = new List<float>();
            foreach (var mv in m.moves)
            {
                int count = mv.frames.Length / (DollRig.FrameHead + rig.Baked);
                for (int f = 0; f < count; f++)
                {
                    pose.Solve(mv, f / m.fps, null, 0, 0, 0);
                    at.Add(pose.P[w] + new Vector2(m.targetX, m.targetY));
                    angle.Add(pose.A[w]);
                }
            }
            float l = 0, r = 0, top = 0;
            foreach (var item in weapons)
            {
                var art = item?.Art != null && Art.Has(item.Art) ? Art.Get(item.Art) : null;
                if (art == null) continue;
                var (size, pin, turn) = Hold(rig, doll, item, art.textureRect.size, heroTexels);
                var s = m.scale;
                var half = size.x / 2 * s;
                for (int k = 0; k < at.Count; k++)
                {
                    var up = DollPose.Rot(Vector2.up, angle[k] + turn);
                    foreach (var end in new[] { at[k] + up * (pin.y * s), at[k] - up * ((size.y - pin.y) * s) })
                    {
                        l = Mathf.Max(l, half - end.x);
                        r = Mathf.Max(r, end.x + half - m.w);
                        top = Mathf.Max(top, end.y + half - m.h);
                    }
                }
            }
            return new Vector4(Mathf.Ceil(l), Mathf.Ceil(r), 0, Mathf.Ceil(top));
        }

        /// <summary>Today's hero's height in texels of the doll's picture: the first bare art of `look` (its pixels per
        /// unit are the picture's, DollMotionFile.ppu), else the kit's sword taken as a default-length weapon.</summary>
        public static float HeroTexels(DollRig rig, Look look)
        {
            var bare = look?.Bare?.Find(b => b != null && Art.Has(b.Art));
            var sprite = bare != null ? Art.Get(bare.Art) : null;
            if (sprite != null) return Art.Size(sprite).y * rig.Motion.ppu / Design.PixelsPerUnit;
            return rig.Weapon >= 0 ? rig.Size[rig.Weapon].y * rig.Motion.scale / (float)DefaultSize : rig.Motion.h;
        }
    }

    /// <summary>
    /// Dresses one paper hero's drawing (DollPaint) in a hero's gear: each call compares the worn pieces with the ones
    /// dressed last (no garbage when nothing changed) and swaps only the drawings that change. No new textures: the
    /// pieces and weapons are the game's art.
    /// </summary>
    public sealed class DollDress
    {
        readonly DollRig rig;
        readonly DollDef doll;
        readonly DollPaint paint;
        readonly Func<string, string, (Texture tex, Rect uv)> look;
        /// <summary>The kit each piece wears now (null: the weapon piece, and a worn extra its kit has no drawing of,
        /// drawn as nothing).</summary>
        public readonly string[] Kits;
        /// <summary>Per piece with a top (DollRig.Top): the kit its top wears now (null for the other pieces).</summary>
        public readonly string[] TopKits;
        /// <summary>The gear dressed last: the armor slots (DollGear.ArmorSlots), then the hand's.</summary>
        readonly Gear[] seen = new Gear[DollGear.ArmorSlots.Length + 1];
        bool dressed;
        /// <summary>The weapon in his fist (null: an empty hand) and its Sigil (null: none).</summary>
        public ItemDef Weapon { get; private set; }
        public string Sigil { get; private set; }
        /// <summary>How often the drawings were changed (for checks).</summary>
        public int Changes { get; private set; }

        public DollDress(DollRig rig, DollDef doll, DollPaint paint, Func<string, string, (Texture tex, Rect uv)> look, string kit)
        {
            this.rig = rig;
            this.doll = doll;
            this.paint = paint;
            this.look = look;
            Kits = new string[rig.N];
            TopKits = new string[rig.N];
            for (int i = 0; i < rig.N; i++)
            {
                Kits[i] = i == rig.Weapon || paint.Wearing(i) == null ? null : kit;
                // the drawing's top as its bottom: one drawing, nothing drawn over it
                if (rig.Top[i] != null && Kits[i] != null) TopKits[i] = kit;
            }
        }

        /// <summary>Put on what `p` wears now; true when a drawing changed (the picture needs drawing again).</summary>
        public bool Dress(Player p)
        {
            if (p == null) return false;
            var eq = p.Data.Equipment;
            var same = dressed;
            int n = DollGear.ArmorSlots.Length;
            for (int k = 0; k < n; k++)
            {
                eq.TryGetValue(DollGear.ArmorSlots[k], out var g);
                if (!ReferenceEquals(g, seen[k])) { same = false; seen[k] = g; }
            }
            eq.TryGetValue(p.HandSlot, out var hand);
            if (!ReferenceEquals(hand, seen[n])) { same = false; seen[n] = hand; }
            if (!ReferenceEquals(hand?.Sigil, Sigil)) { same = false; Sigil = hand?.Sigil; }
            if (same) return false;
            dressed = true;
            Put(p, eq, hand);
            Changes++;
            return true;
        }

        /// <summary>The drawings for what is worn now (only on a change: its closure would be garbage every frame).</summary>
        void Put(Player p, Dictionary<string, Gear> eq, Gear hand)
        {
            ItemDef Worn(string slot) => slot != null && eq.TryGetValue(slot, out var g) && g != null ? Items.GearDef(g) : null;
            // armor whose kit draws a worn extra (a robe's skirt)
            bool Skirted(ItemDef armor)
            {
                foreach (var e in rig.Swaying)
                    if (look(DollGear.KitOf(armor, doll), rig.Names[e]).tex != null) return true;
                return false;
            }
            for (int i = 0; i < rig.N; i++)
            {
                if (i == rig.Weapon) continue;
                var kit = DollGear.KitOf(DollGear.Dresser(rig, i, Worn, Skirted), doll);
                if (kit == Kits[i]) continue;
                var (t, r) = look(kit, rig.Names[i]);
                if (t == null && rig.Extra[i])
                {
                    // a worn extra that kit has no drawing of (the skirt under anything but a robe): none drawn, not kit a's
                    paint.Wear(i, null, default);
                    Kits[i] = null;
                    continue;
                }
                if (t == null && kit != DollGear.BaseKit)
                {
                    // that kit's drawing of this piece is missing: kit a's
                    kit = DollGear.BaseKit;
                    (t, r) = look(kit, rig.Names[i]);
                }
                if (t == null || kit == Kits[i]) continue;
                paint.Wear(i, t, r);
                Kits[i] = kit;
            }
            // the tops (the leggings' knee over each boot): drawn over the piece only when their kit differs from it
            for (int i = 0; i < rig.N; i++)
            {
                if (rig.Top[i] == null || Kits[i] == null) continue;
                var kit = DollGear.KitOf(DollGear.TopDresser(rig, i, Worn), doll);
                var (t, r) = look(kit, rig.Names[i]);
                if (t == null && kit != DollGear.BaseKit)
                {
                    kit = DollGear.BaseKit;
                    (t, r) = look(kit, rig.Names[i]);
                }
                if (t == null) kit = Kits[i];
                paint.WearTop(i, kit == Kits[i] ? null : t, r, rig.Cut[i]);
                TopKits[i] = kit;
            }
            var w = hand != null ? Items.GearDef(hand) : null;
            if (rig.Weapon >= 0 && (w != Weapon || Changes == 0))
            {
                var art = w?.Art != null && Art.Has(w.Art) ? Art.Get(w.Art) : null;
                if (art == null) paint.Hold(rig.Weapon, null, default, default, default, 0);
                else
                {
                    var t = art.texture;
                    var px = art.textureRect;
                    var uv = new Rect(px.x / t.width, px.y / t.height, px.width / t.width, px.height / t.height);
                    var (size, pin, turn) = DollGear.Hold(rig, doll, w, px.size, DollGear.HeroTexels(rig, p.Look));
                    paint.Hold(rig.Weapon, t, uv, size, pin, turn);
                }
                Weapon = w;
            }
        }
    }
}
