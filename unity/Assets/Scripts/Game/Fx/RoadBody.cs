using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.Rendering;

namespace Drakepg
{
    /// <summary>
    /// A hero's body on the road (2026-12-23, his "since you already have made mask bodies, you can probably add them"): his
    /// pieces (RoadDoll) as they stand right now (RoadPose), painted every frame into one picture with one dark line round the
    /// whole figure (2026-12-25), the way the monsters are (PaperMonster and its shader). For a moment after he is made stronger, and
    /// where a menu points at him, he has a gold edge round that line (Edge). A mask without a body goes on floating (RoadHero).
    /// </summary>
    internal sealed class RoadBody
    {
        /// <summary>The picture: px to each side of his feet, over and under the road.</summary>
        const float Left = 142, Right = 212, Above = 292, Below = 36;
        /// <summary>How many of its own px one px of the stage has: a little finer than this screen can show him. The screen's size, not
        /// the window's: that may still grow.</summary>
        static float Fine => Mathf.Clamp(1.5f * Mathf.Min(Screen.currentResolution.width / Design.Width, Screen.currentResolution.height / Design.Height), 1.8f, 2.7f);
        readonly float fine;
        /// <summary>The dark line round every figure of the road, px: from near three on the screen, two from as far as a fight is seen; the sheet has a
        /// little more of it along its own edge. And its colour. Whoever is small in the picture has it no thinner than this, px of the stage: as the houses beside him.</summary>
        public const float Border = 2.8f;
        const float Thinnest = 1.2f;
        /// <summary>The colour of his own line: far back in the picture the air lies on it.</summary>
        public Color Line = Ink;
        public static readonly Color Ink = Design.Hex(0x1a1322);
        /// <summary>Sheet px of air taken along round a piece, so that its edge stays soft; where the shadow of head and arm falls on him, px.</summary>
        const float Air = 4;
        static readonly Vector2 Falls = new Vector2(-3.4f, 4.6f);

        static Dictionary<string, RoadDoll> dolls;
        static Material material, golden;
        static MaterialPropertyBlock block;
        static readonly int GrowId = Shader.PropertyToID("_Grow"), BorderId = Shader.PropertyToID("_Border"), SpreadId = Shader.PropertyToID("_Spread"), GoldId = Shader.PropertyToID("_Gold"), RimId = Shader.PropertyToID("_Rim");

        public readonly RoadPose Pose;
        public readonly Sprite Picture;
        readonly RoadDoll doll;
        readonly Sprite sheet;
        readonly Texture2D live;
        readonly int w, h;
        bool still;

        // Ranger, Fire, Necro, Thorn, Storm, Frost, Stone, Shell, Ram, Fang, Hyena, Hare, Mosquito, Llama; then with the other weapon in his hand (RoadGains.Holds), and the third ones.
        static readonly string[] Names = { "ranger", "fire", null, "thorn", null, "frost", "stone", null, "ram", null, "hyena", "hare", "mosquito", "llama" },
            Armed = { "ranger_crossbow", "fire_lantern", null, "thorn_seeds", null, "frost_rod", "stone_thunder", null, "ram_hook", null, "hyena_box", "hare_bell", "mosquito_straw", "llama_scarf" };

        /// <summary>The name of his sheet with this weapon in his hand; null: he has no body.</summary>
        public static string Name(int kind, int arm)
        {
            if (kind < 0 || kind >= Names.Length) return null;
            string other = arm == 1 ? Armed[kind] : arm == 2 && kind == 6 ? "stone_pan" : arm == 3 && kind == 6 ? "stone_stick" : arm == 2 && kind == 3 ? "thorn_chilli" : arm == 2 && kind == 10 ? "hyena_darts" : null;
            return other != null && Art.Has("hero_" + other) ? other : Names[kind];
        }

        /// <summary>His body, or null: this mask has none (yet), or this machine cannot paint it. `part`: he is painted so much coarser, for he is small in the picture.</summary>
        public static RoadBody Make(int kind, int arm, int seat, GameObject owner, float part = 1)
        {
            if (!Drawn(kind, arm, out string name, out var doll, out var sheet)) return null;
            var body = new RoadBody(doll, sheet, name, kind, seat, Fine * part);
            owner.AddComponent<Keeper>().Of = body;
            return body;
        }

        /// <summary>His pieces with this weapon in his hand. False: he has none, or this machine cannot paint them.</summary>
        static bool Drawn(int kind, int arm, out string name, out RoadDoll doll, out Sprite sheet)
        {
            doll = null;
            sheet = null;
            name = Name(kind, arm);
            if (name == null || !Art.Has("hero_" + name) || (SystemInfo.copyTextureSupport & CopyTextureSupport.RTToTexture) == 0) return false;
            if (dolls == null)
            {
                var file = Resources.Load<TextAsset>("Data/heroes");
                if (file == null) return false;
                dolls = RoadDoll.Read(file.text);
            }
            if (!Ready()) return false;
            sheet = Art.Get("hero_" + name);
            return sheet != null && dolls.TryGetValue(name, out doll);
        }

        /// <summary>A hero at rest as a picture for the UI, which lies over everything on the road: how wide and high it is, and where in it, from its
        /// upper left, the spot is he stands on (px of the screen).</summary>
        public sealed class Still { public Texture2D Picture; public float Wide, High; public Vector2 Feet; }
        static readonly Dictionary<string, Still> stills = new Dictionary<string, Still>();

        /// <summary>`tall`: how high he would stand on the road's own measure of 200. `dark`: only his shape (RoadShape): he is not his yet. Null
        /// where this machine cannot make it, or he has no body.</summary>
        public static Still Portrait(int kind, int arm, float tall, bool dark = false)
        {
            if (!Drawn(kind, arm, out string name, out var doll, out var sheet)) return null;
            string key = $"{name} {Mathf.RoundToInt(tall)}{(dark ? " dark" : "")}";
            if (stills.TryGetValue(key, out var had) && had.Picture != null) return had;
            var pose = new RoadPose(doll, kind, 0) { Resting = 1 };
            pose.Step(0, new Drakepg.Rules.RoadUnit { Kind = kind, Arm = arm }, 0, 0, true, 0, 0, 0, 0, 0, 0);
            Vector2 low = new Vector2(1e9f, 1e9f), up = -low;
            foreach (int i in Ahead)
            {
                var piece = Laid(doll, pose, i);
                if (piece == null) continue;
                // Its outline, not its box: that has air in its corners.
                foreach (var c in piece.Rim) { var p = pose.Put(i, piece, c + piece.Pin) - pose.Pan; low = Vector2.Min(low, p); up = Vector2.Max(up, p); }
            }
            float fine = Fine, k = tall / 200;
            var still = new Still { Wide = (up.x - low.x) * k + 2 * CutAir, High = (up.y - low.y) * k + 2 * CutAir, Feet = new Vector2(CutAir - low.x * k, CutAir - low.y * k) };
            int w = Mathf.CeilToInt(still.Wide * fine), h = Mathf.CeilToInt(still.High * fine);
            still.Picture = new Texture2D(w, h, TextureFormat.RGBA32, true, true) { name = "still " + key, filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            still.Picture.Apply(false, true);
            Paint(w, h, still.Picture, () =>
            {
                material.mainTexture = sheet.texture;
                material.SetPass(dark ? Shadowed : 0);
                GL.Begin(GL.QUADS);
                GL.Color(dark ? RoadShape.Dark : Color.white);
                foreach (int i in Ahead)
                {
                    var piece = Laid(doll, pose, i);
                    if (piece == null) continue;
                    var b = piece.Box;
                    var r = sheet.rect;
                    foreach (var (x, y) in new[] { (b.xMin - Air, b.yMin - Air), (b.xMax + Air, b.yMin - Air), (b.xMax + Air, b.yMax + Air), (b.xMin - Air, b.yMax + Air) })
                    {
                        var p = pose.Put(i, piece, new Vector2(x, y)) - pose.Pan;
                        GL.TexCoord2((r.x + x) / sheet.texture.width, (r.yMax - y) / sheet.texture.height);
                        GL.Vertex3((p.x * k + still.Feet.x) * fine, h - (p.y * k + still.Feet.y) * fine, 0);
                    }
                }
                GL.End();
            }, (dark ? RoadShape.Edge : 2.6f) * fine, dark ? RoadShape.Rim : Ink);
            return stills[key] = still;
        }

        // The pass that paints all of a figure in one dark colour (RoadShape).
        const int Shadowed = 5;

        static bool Ready()
        {
            if (material != null) return true;
            var shader = Resources.Load<Shader>("Fx/MonsterPaper");
            if (shader == null || !shader.isSupported) return false;
            material = new Material(shader) { name = "road body", hideFlags = HideFlags.DontSave };
            material.SetColor(BorderId, Ink);
            return true;
        }

        /// <summary>px of air round a cut-out.</summary>
        public const float CutAir = 7;

        static readonly Dictionary<Sprite, Sprite> shapes = new Dictionary<Sprite, Sprite>();
        static Material cutter;

        /// <summary>The dark shape (RoadShape) of a picture that stands in the town, `size` times as big as it is made: as big as that and standing on the same
        /// spot, so one takes the other's place. The soft shade such a picture is painted with is cut away. Null where this machine cannot make it.</summary>
        public static Sprite Shape(Sprite art, float size)
        {
            if (art == null || Fx.AlphaMaterial == null || (SystemInfo.copyTextureSupport & CopyTextureSupport.RTToTexture) == 0 || !Ready()) return null;
            if (shapes.TryGetValue(art, out var had) && had != null) return had;
            if (cutter == null)
            {
                // It lays no ink down, it takes away: what is there stays as far as the picture is solid.
                cutter = new Material(Fx.AlphaMaterial) { name = "cutter", hideFlags = HideFlags.DontSave };
                cutter.SetFloat("_SrcBlend", (float)BlendMode.Zero);
                cutter.SetFloat("_DstBlend", (float)BlendMode.SrcAlpha);
            }
            var r = art.rect;
            float tw = art.texture.width, th = art.texture.height;
            // Its own px for one of the stage's.
            float unit = art.pixelsPerUnit / Design.PixelsPerUnit / size;
            int air = Mathf.CeilToInt(RoadShape.Edge * unit) + 2, w = Mathf.RoundToInt(r.width) + 2 * air, h = Mathf.RoundToInt(r.height) + 2 * air;
            var made = new Texture2D(w, h, TextureFormat.RGBA32, true, true) { name = art.name + " dark", filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            made.Apply(false, true);
            void Lay()
            {
                foreach (var (x, y) in new[] { (0, 0), (1, 0), (1, 1), (0, 1) })
                {
                    GL.TexCoord2((r.x + x * r.width) / tw, (r.y + y * r.height) / th);
                    GL.Vertex3(air + x * r.width, air + y * r.height, 0);
                }
            }
            Paint(w, h, made, () =>
            {
                material.mainTexture = cutter.mainTexture = art.texture;
                material.SetPass(Shadowed);
                GL.Begin(GL.QUADS);
                GL.Color(RoadShape.Dark);
                Lay();
                GL.End();
                cutter.SetPass(0);
                GL.Begin(GL.QUADS);
                GL.Color(Color.white);
                for (int i = 0; i < 5; i++) Lay();
                GL.End();
            }, RoadShape.Edge * unit, RoadShape.Rim);
            var pin = art.pivot + new Vector2(air, air);
            var shape = Sprite.Create(made, new Rect(0, 0, w, h), new Vector2(pin.x / w, pin.y / h), art.pixelsPerUnit, 0, SpriteMeshType.FullRect, Vector4.zero, false);
            shape.hideFlags = HideFlags.DontSave;
            return shapes[art] = shape;
        }

        // The picture goes when the hero does.
        sealed class Keeper : MonoBehaviour
        {
            public RoadBody Of;
            void OnDestroy()
            {
                if (Of == null) return;
                Destroy(Of.Picture);
                Destroy(Of.live);
            }
        }

        RoadBody(RoadDoll doll, Sprite sheet, string name, int kind, int seat, float fine)
        {
            this.fine = fine;
            this.doll = doll;
            this.sheet = sheet;
            this.kind = kind;
            Pose = new RoadPose(doll, kind, seat);
            w = Mathf.CeilToInt((Left + Right) * fine);
            h = Mathf.CeilToInt((Above + Below) * fine);
            // Drawn finer than it is seen, with smaller copies of itself, so that its edge never crawls.
            live = new Texture2D(w, h, TextureFormat.RGBA32, true, true)
                { name = "road " + name, filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            live.Apply(false, true);
            Picture = Sprite.Create(live, new Rect(0, 0, w, h), new Vector2(Left * fine / w, Below * fine / h), fine * Design.PixelsPerUnit, 0, SpriteMeshType.FullRect);
            Picture.name = live.name;
        }

        /// <summary>Paint him as he stands now.</summary>
        public void Paint()
        {
            // He lies: the last picture stays, until Thorn brings him back.
            if (still && Pose.Lies) return;
            still = Pose.Lies;
            draw ??= Pieces;
            Paint(w, h, live, draw, (Dark ? RoadShape.Edge / Mathf.Max(.4f, Seen) : Mathf.Max(Border, Thinnest / Seen)) * fine, Dark ? RoadShape.Rim : Line);
        }

        /// <summary>He is only a shape of dark paper (RoadShape): not his yet. How big he is seen: the rim stays as thin as everywhere.</summary>
        public bool Dark;
        public float Seen = 1;

        /// <summary>What draws the gold edge (Shine): his own picture once more, right behind him, pushed out
        /// and filled with a flat gold no light changes (Resources/Fx/PaperGold.shader). Null where this machine cannot draw it.</summary>
        public SpriteRenderer Edge(Transform on)
        {
            if (golden == null)
            {
                var shader = Resources.Load<Shader>("Fx/PaperGold");
                if (shader == null || !shader.isSupported) return null;
                golden = new Material(shader) { name = "gold edge", hideFlags = HideFlags.DontSave };
            }
            var go = new GameObject("gold");
            go.transform.SetParent(on, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = Picture;
            r.sharedMaterial = golden;
            // Three of them share the material: each keeps its own picture.
            Fx.BindTexture(r);
            r.enabled = false;
            return r;
        }

        /// <summary>`wide` px of it past his dark line, `much` of it there (0 to 1); `rim`: so many px more of dark ink round it.</summary>
        public void Shine(SpriteRenderer edge, float wide, float much, float rim = 0)
        {
            if (edge == null) return;
            bool on = much > .01f;
            if (edge.enabled != on) edge.enabled = on;
            if (!on) return;
            block ??= new MaterialPropertyBlock();
            edge.GetPropertyBlock(block);
            block.SetVector(GoldId, new Vector4(fine / w, fine / h, wide, much));
            block.SetFloat(RimId, rim);
            edge.SetPropertyBlock(block);
        }

        /// <summary>He looks to the left (RoadHero.Way; the figure is turned over as a whole): his weapon stays in his right hand, and that arm is the far one now. It goes
        /// behind him, and the light still comes from the right.</summary>
        public bool Turned;
        static readonly int[] Ahead = { RoadDoll.FarWing, RoadDoll.NearWing, RoadDoll.Back, RoadDoll.FarLeg, RoadDoll.Leg, RoadDoll.Body, RoadDoll.Head, RoadDoll.Arm },
            Over = { RoadDoll.FarWing, RoadDoll.NearWing, RoadDoll.Back, RoadDoll.Arm, RoadDoll.FarLeg, RoadDoll.Leg, RoadDoll.Body, RoadDoll.Head };

        /// <summary>What hangs from the end of his weapon is out on the road right now (Ram's hook on its chain): it is not in his hand as well. The hyena's box the same.</summary>
        public bool Thrown;
        readonly int kind;

        System.Action draw;
        // Where the piece is laid, px beside its own place: its shadow.
        Vector2 off;
        void Pieces()
        {
            material.mainTexture = sheet.texture;
            foreach (int i in Turned ? Over : Ahead)
            {
                if (Now(i) == null) continue;
                if (!Dark && (i == RoadDoll.Head || i == RoadDoll.Arm && !Turned))
                {
                    off = Turned ? new Vector2(-Falls.x, Falls.y) : Falls;
                    Lay(i, 4);
                    off = Vector2.zero;
                }
                Lay(i, Dark ? Shadowed : 0);
            }
        }

        void Lay(int part, int pass)
        {
            material.SetPass(pass);
            GL.Begin(GL.QUADS);
            GL.Color(Dark ? RoadShape.Dark : Color.white);
            Piece(part);
            GL.End();
        }

        /// <summary>What `what` draws (px of the picture, from its lower left), on a card of `ink` that goes `wide` px further.</summary>
        static void Paint(int w, int h, Texture2D into, System.Action what, float wide, Color ink)
        {
            var old = RenderTexture.active;
            RenderTexture Room() => RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            RenderTexture figure = Room(), spread = Room();
            var done = RenderTexture.GetTemporary(new RenderTextureDescriptor(w, h, RenderTextureFormat.ARGB32, 0) { sRGB = false, useMipMap = true, autoGenerateMips = false });
            try
            {
                figure.wrapMode = spread.wrapMode = TextureWrapMode.Clamp;
                Graphics.SetRenderTarget(figure);
                GL.Clear(false, true, Color.clear);
                GL.PushMatrix();
                GL.LoadPixelMatrix(0, w, 0, h);
                what();
                GL.PopMatrix();
                // The outline of all of it together, pushed out in two halves; then the figure laid on that card.
                material.SetFloat(GrowId, wide);
                material.SetColor(BorderId, ink);
                Graphics.Blit(figure, spread, material, 2);
                material.SetTexture(SpreadId, spread);
                Graphics.Blit(figure, done, material, 3);
                done.GenerateMips();
                Graphics.CopyTexture(done, into);
            }
            finally
            {
                RenderTexture.active = old;
                RenderTexture.ReleaseTemporary(figure);
                RenderTexture.ReleaseTemporary(spread);
                RenderTexture.ReleaseTemporary(done);
            }
        }

        /// <summary>The piece that is seen in this place: laughing he has another head, full another belly, without his wool another body; null: he has none there.</summary>
        static RoadDoll.Piece Laid(RoadDoll doll, RoadPose pose, int part) => part >= RoadDoll.Parts ? doll.Wing : part == RoadDoll.Head && pose.Laughs && doll.Laugh != null ? doll.Laugh
            : part == RoadDoll.Back && pose.Round && doll.Full != null ? doll.Full : part == RoadDoll.Body && pose.Bare && doll.Bare != null ? doll.Bare : doll.Of[part];
        RoadDoll.Piece Now(int part) => Laid(doll, Pose, part);

        void Piece(int part)
        {
            var b = Now(part).Box;
            float x0 = b.xMin - Air, x1 = b.xMax + Air, y0 = b.yMin - Air, y1 = b.yMax + Air;
            if (Thrown && part == RoadDoll.Arm && kind == RoadFight.Hare)
            {
                // Only his arm and his fist: what he holds is under him, or out there (RoadFxHare.cs).
                Box(part, x0, y0, x1, doll.Of[part].Tip.y + doll.Of[part].Pin.y - HareFist);
                return;
            }
            if (part == RoadDoll.Arm && kind == RoadFight.Mosquito)
            {
                // On its head his straw goes in where that begins.
                Box(part, x0, y0, x1, Pose.Sits > .5f ? Mathf.Min(y1, doll.Of[part].Pin.y + StrawIn) : y1);
                return;
            }
            if (Thrown && part == RoadDoll.Arm && kind == RoadFight.Hyena)
            {
                // The hyena's box hangs under his fist: the arm as far as the elbow, what is over the box up to the wrist, and the fist.
                var box = doll.Of[part].Tip + doll.Of[part].Pin;
                Box(part, x0, y0, box.x - 146, y1);
                Box(part, box.x - 146, y0, box.x - 103, box.y + 17);
                Box(part, box.x - 103, y0, box.x - 63, box.y - 11);
                Box(part, box.x - 63, y0, x1, box.y - 46);
                return;
            }
            if (Thrown && part == RoadDoll.Arm)
            {
                // The ring at the end of the handle stays, the chain that hangs from it is left out.
                var ring = doll.Of[part].Tip + doll.Of[part].Pin;
                x1 = ring.x + 13;
                Box(part, x1, y0, ring.x + 36, ring.y + 24);
            }
            Box(part, x0, y0, x1, y1);
        }

        /// <summary>From the lower edge of what the hare holds up to right under his fingers, px of the sheet.</summary>
        const float HareFist = 186;
        /// <summary>So far under his shoulder the mosquito's straw ends when he sits on a head, px of the sheet.</summary>
        const float StrawIn = 206;

        void Box(int part, float x0, float y0, float x1, float y1)
        {
            Corner(part, x0, y0);
            Corner(part, x1, y0);
            Corner(part, x1, y1);
            Corner(part, x0, y1);
        }

        void Corner(int part, float x, float y)
        {
            var r = sheet.rect;
            var t = sheet.texture;
            var p = Pose.Put(part, Now(part), new Vector2(x, y)) - Pose.Pan + off;
            GL.TexCoord2((r.x + x) / t.width, (r.yMax - y) / t.height);
            GL.Vertex3((p.x + Left) * fine, (Below - p.y) * fine, 0);
        }
    }
}
