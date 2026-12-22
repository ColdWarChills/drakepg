using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;
using static Drakepg.Rules.MaskClimb;
using Glyph = Drakepg.ClimbGlyphs.Glyph;
using Object = UnityEngine.Object;

namespace Drakepg
{
    // The bosses' moves on screen (2026-12-21, rules in Rules/MaskClimb.Boss.cs). Shown, never explained:
    //  - the Thornheart: its lane while it backs off and charges, and a chip of three joined blocks on it (gold in reach);
    //  - the Stormcoil: a brush ring and a lightning mark on the floor where its heavy will land, a bolt when it lands, a
    //    lightning chip on the serpent while the heavy stands;
    //  - the Frostbinder: a snowflake chip on it and a snowflake over the block it aims at while it casts, then a frost
    //    streak to the row; a frozen block wears ice with the joined-pair chip on it (cast a pair beside it).
    // Everything is made before the fight (WarmBoss); nothing here slows or holds the fight.
    public sealed partial class MaskClimbScreen
    {
        readonly VisualElement[] iceSheet = new VisualElement[Slots], iceChip = new VisualElement[Slots], iceAim = new VisualElement[Slots];
        int shownIce = -1;
        BrushRing callRing;
        CutPiece callSight, callZap;
        Transform callBolt;
        SpriteRenderer callBoltArt;
        static Sprite boltSprite;

        static readonly Color IceInk = Design.Hex(0x1c5aa0);

        /// <summary>The boss chip a monster wears now: 1 the Thornheart's charge, 2 the Stormcoil hasted or calling, 3 the
        /// Frostbinder casting; 0 none.</summary>
        int BossChip(Foe e)
        {
            if (!e.Boss) return 0;
            switch (Run.Move)
            {
                case BossMove.Charge: return (e.Pulling || e.Rushing) && !e.Aimed ? 1 : 0;
                case BossMove.Call: return Run.HelperUp || Run.Cue > 0 ? 2 : 0;
                case BossMove.Freeze: return Run.Cue > 0 ? 3 : 0;
            }
            return 0;
        }

        /// <summary>The ice and the aim marks on the row's tiles (made after the paper pieces, so they sit on top).</summary>
        void MakeBossHud()
        {
            // The Frostbinder's climb, and any climb whose blocks fall frozen (a deeper round's rule).
            if (Run.Move != BossMove.Freeze && !Run.Under(ClimbCurse.Frozen) && Run.Setup?.Lead != Frost) return;
            for (int i = 0; i < Slots; i++)
            {
                var tile = tiles[i];
                var sheet = iceSheet[i] = Ui.Rect(tile,1,1,85,112,Design.Hex(0xd6f1ff,.74f),12,2.5f,Design.Hex(0xf6fcff));
                sheet.pickingMode = PickingMode.Ignore;
                // Shards in the corner, and the joined pair on a paper chip in the middle: a pair beside it breaks the ice.
                var shards = Image(sheet,ClimbGlyphs.Of(Glyph.Ice),5,5,30);
                shards.style.unityBackgroundImageTintColor = Design.Hex(0x4d9ad6,.85f);
                var chip = Image(sheet,ClimbGlyphs.Disc,20.5f,16,44);
                chip.style.unityBackgroundImageTintColor = PaperCream;
                Image(chip,ClimbGlyphs.Rim,0,0,44).style.unityBackgroundImageTintColor = IceInk;
                Image(chip,ClimbGlyphs.Of(Glyph.Pair),6,6,32).style.unityBackgroundImageTintColor = Design.Hex(0x146f60);
                iceChip[i] = chip;
                // What frees it, on a dark strip across the foot of the block.
                var foot = Ui.Rect(chip,-19.5f,51,83,40,Design.Hex(0x10232b,.92f));
                var how = Ui.Text(foot,41.5f,2,"Cast two\nbeside it",15,Color.white,true,.5f,0);
                how.style.unityTextAlign = TextAnchor.UpperCenter;
                how.style.whiteSpace = WhiteSpace.PreWrap;
                Show(sheet,false);
                var aim = iceAim[i] = Image(tile,ClimbGlyphs.Of(Glyph.Snow),20.5f,-84,46);
                aim.style.unityBackgroundImageTintColor = Design.Hex(0x2f78b8);
                aim.usageHints = UsageHints.DynamicTransform;
                Show(aim,false);
            }
        }

        /// <summary>True (and the ice redrawn) when which blocks are frozen or aimed at changed.</summary>
        bool IceChanged()
        {
            if (iceSheet[0] == null) return false;
            int key = 0;
            for (int i = 0; i < Run.Row.Count && i < Slots; i++)
            {
                if (Run.Row[i].Ice > 0) key |= 1 << i;
                // The leader's own ice thaws by itself: no pair is asked for.
                Show(iceChip[i],!Run.Row[i].Kept);
                // On a painted block the ice is a thin pane: which mask is under it can still be read.
                if (!PaperLook) iceSheet[i].style.backgroundColor = Design.Hex(0xbfe6ff,Run.Row[i].Kept ? .24f : .42f);
                if (Run.Row[i].Marked) key |= 1 << (i+Slots);
            }
            if (key == shownIce) return false;
            shownIce = key;
            for (int i = 0; i < Slots; i++)
            {
                Show(iceSheet[i],(key & 1 << i) != 0);
                Show(iceAim[i],(key & 1 << (i+Slots)) != 0);
            }
            return true;
        }

        /// <summary>Every frame: the aimed block's snowflake beats and turns; ice going soft fades in its last second.</summary>
        void StepIceMarks()
        {
            if (iceSheet[0] == null || shownIce <= 0) return;
            for (int i = 0; i < Run.Row.Count && i < Slots; i++)
            {
                var t = Run.Row[i];
                if (t.Marked)
                {
                    float beat = 1+.16f*Mathf.Abs(Mathf.Sin(maskClock*9));
                    iceAim[i].style.scale = new Scale(new Vector3(beat,beat,1));
                    iceAim[i].style.rotate = new Rotate(maskClock*60);
                }
                if (t.Ice > 0) iceSheet[i].style.opacity = Mathf.Clamp01((t.Kept ? .7f : .35f)+t.Ice);
            }
        }

        /// <summary>Every frame: the Stormcoil's landing mark while it calls.</summary>
        void BossStep(float dt)
        {
            if (callRing == null) return;
            var h = Run.Calling;
            if (h == null || Run.Cue <= 0 || Run.State != Phase.Fighting)
            {
                HideCall();
                return;
            }
            Reserve(h);
            var at = view.Floor(Run.CallX,SpotOf(h));
            float u = 1-Run.Cue/CueTime;
            if (place != null && cuts != null)
            {
                // In the paper places a ring of gold card lies on the floor there and closes, a folded bolt standing in it.
                float beat = 1+.05f*Mathf.Sin(maskClock*31), high = Mathf.Lerp(86,128,u)*beat;
                SightAt(ref callSight,at,Mathf.Lerp(118,78,u*u),0xffc21a,10,Mathf.Lerp(12,24,u),Mathf.Lerp(3.4f,5.2f,u),view.Under+30,maskClock*36);
                callSight.Flat = .42f;
                if (callZap == null || !callZap.Alive)
                {
                    callZap = Raise(PaperShape.Zap,at.x,at.y,high,Ream(Storm),1,0,turn: 90,thick: 2.6f,up: .12f);
                    callZap.Held = true;
                }
                callZap.At = new Vector2(at.x,at.y-high*.62f);
                callZap.Size = high;
                callZap.Order = view.FigureOrder(at.y,-3);
                return;
            }
            var ink = PaperLook ? Design.Hex(0x6b3f00) : Design.Hex(0xffd84a);
            float d = Mathf.Lerp(250,170,u*u);
            // Laid flat on the floor (squashed, not spun, so it never tilts), heavier as the landing comes.
            PlaceBrush(callRing,at,d,ink,.8f+.2f*u,Mathf.SmoothStep(.3f,1,u),view.Under+30,0);
            var s = callRing.Root.localScale;
            callRing.Root.localScale = new Vector3(s.x,s.y*.4f,1);
            if (!callBolt.gameObject.activeSelf) callBolt.gameObject.SetActive(true);
            float k = Mathf.Lerp(.55f,.85f,u)*(1+.06f*Mathf.Sin(maskClock*31));
            callBolt.localScale = new Vector3(k,k,1);
            callBolt.position = Design.World(at.x,at.y-62*k);
            float flick = .75f+.25f*Mathf.Abs(Mathf.Sin(maskClock*23));
            callBoltArt.color = new Color(ink.r,ink.g,ink.b,(.75f+.25f*u)*flick);
            callBoltArt.sortingOrder = view.FigureOrder(at.y,-3);
        }

        void HideCall()
        {
            HideBrush(callRing);
            DropSight(ref callSight);
            DropSight(ref callZap);
            if (callBolt != null && callBolt.gameObject.activeSelf) callBolt.gameObject.SetActive(false);
        }

        /// <summary>The called heavy's spot round the hero, given before it lands so the mark is where it comes down: the
        /// serpent's own line turned toward the front (where it is seen, the far edge is under the header), never from
        /// below, where the row is.</summary>
        void Reserve(Foe h)
        {
            if (spots.ContainsKey(h)) return;
            var boss = Run.BossFoe;
            var s = boss != null ? SpotOf(boss) : default;
            float up = Mathf.DeltaAngle(0,s.Angle-40), down = Mathf.DeltaAngle(0,s.Angle+40);
            float a = Mathf.Sin(up*Mathf.Deg2Rad) > Mathf.Sin(down*Mathf.Deg2Rad) ? up : down;
            if (a > 25 && a < 155) a = Mathf.Cos(a*Mathf.Deg2Rad) >= 0 ? 25 : 155;
            s.Angle = a;
            s.Lateral = Mathf.Clamp(s.Lateral+150,-420,420);
            s.Offset = 0;
            spots[h] = s;
        }

        /// <summary>Cue, Summon, Freeze and Thaw.</summary>
        void ReactBoss(Effect effect,Foe e,int amount)
        {
            Actor a = null;
            if (e != null) actors.TryGetValue(e,out a);
            Vector2 floor = e != null ? FloorOf(e) : view.Hero;
            float body = floor.y-(a?.Fig.TopY ?? 180)*.52f-(e?.Height ?? 0);
            switch (effect)
            {
                case Effect.Cue:
                    if (amount == (int)BossMove.Charge)
                    {
                        RingAt(floor.x,body,0xd0452a,1.6f,.8f);
                        DustAt(floor.x,floor.y,4);
                        Sfx.Once("boss_charge",1,.4f);
                    }
                    else if (amount == (int)BossMove.Call)
                    {
                        if (Run.Calling != null) Reserve(Run.Calling);
                        RingAt(floor.x,body,0xffd23c,1.8f,.8f);
                        Sfx.Once("boss_call",1,.4f);
                    }
                    else
                    {
                        RingAt(floor.x,body,0x9fe8ff,1.8f,.8f);
                        Sfx.Once("boss_freeze",1,.4f);
                    }
                    if (a != null) a.Hurt = Mathf.Max(a.Hurt,.75f);
                    return;
                case Effect.Summon:
                {
                    // The heavy comes down on its mark in a bolt from the sky.
                    var at = view.Floor(e.X,SpotOf(e));
                    SkyBolt(at.x,at.y-260,at.y);
                    RingAt(at.x,at.y-10,0xffd23c,2f,.45f);
                    DustAt(at.x,at.y,5);
                    GameRoot.I.Kick(0,4);
                    Sfx.Once("zap",.8f,.2f);
                    HideCall();
                    return;
                }
                case Effect.Freeze:
                    FrostStreak(e,a,amount);
                    return;
                case Effect.Thaw:
                    Sfx.Once("shatter",amount < 0 ? 1.15f : 1.45f,.15f);
                    if (amount < 0 && e != null) RingAt(floor.x,body,0x9fe8ff,1.4f,.8f);
                    return;
            }
        }

        /// <summary>A few snowflakes fly from the sorcerer down to the frozen block of the row.</summary>
        void FrostStreak(Foe e,Actor a,int slot)
        {
            Vector2 from = a != null ? new Vector2(a.MeterX+47,a.MeterY+70) : new Vector2(640,300);
            var to = new Vector2(139+Pitch*Mathf.Clamp(slot,0,Slots-1)+43.5f,540+25+57);
            for (int i = 0; i < 4; i++)
            {
                float delay = i*.045f, size = 34-i*5;
                var flake = Image(Root,ClimbGlyphs.Of(Glyph.Snow),from.x-size*.5f,from.y-size*.5f,size);
                flake.style.unityBackgroundImageTintColor = PaperLook ? Design.Hex(0x2f78b8) : Design.Hex(0xbfe8ff);
                flake.pickingMode = PickingMode.Ignore;
                flake.usageHints = UsageHints.DynamicTransform;
                flake.style.opacity = 0;
                float bow = -120-30*i;
                Anim.Float(0,1,.34f+delay,u =>
                {
                    float t = Mathf.Clamp01((u*(.34f+delay)-delay)/.34f);
                    var p = Vector2.Lerp(from,to,t)+new Vector2(0,bow*4*t*(1-t));
                    flake.style.translate = new Translate(p.x-from.x,p.y-from.y);
                    flake.style.rotate = new Rotate(t*240);
                    flake.style.opacity = t <= 0 ? 0 : t < .85f ? 1 : (1-t)/.15f;
                },Ease.Linear).OnComplete(() => flake.RemoveFromHierarchy());
            }
            Anim.After(.33f,() => Sfx.Once("freeze",1.1f,.2f));
        }

        /// <summary>Made before the fight: the landing mark and its bolt drawn once unseen, the bosses' sounds rendered.</summary>
        void WarmBoss()
        {
            ClimbGlyphs.Make();
            if (boltSprite == null)
            {
                var tex = ClimbGlyphs.Of(Glyph.Bolt);
                boltSprite = Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
                boltSprite.name = "climb boss bolt";
            }
            callRing = MakeBrush("boss call mark");
            var go = new GameObject("boss call bolt");
            go.transform.SetParent(World,false);
            callBoltArt = go.AddComponent<SpriteRenderer>();
            callBoltArt.sprite = boltSprite;
            callBoltArt.sharedMaterial = Fx.AlphaMaterial;
            Fx.BindTexture(callBoltArt);
            callBolt = go.transform;
            // Drawn once all but unseen, then put away.
            PlaceBrush(callRing,view.Centre,80,Color.white,.004f,.5f,Fx.OrderFx,0);
            callBolt.position = Design.World(view.Centre.x,view.Centre.y);
            callBoltArt.color = new Color(1,1,1,.004f);
            Anim.After(.3f,() =>
            {
                HideBrush(callRing);
                if (callBolt != null) callBolt.gameObject.SetActive(false);
            });
        }
    }
}
