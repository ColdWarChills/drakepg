using System;
using System.Collections.Generic;
using System.Linq;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// Grid inventory (I) and the shop, a port of src/ui/inventory.ts. Both share the grid, the tabs and the item card:
    /// - bag:  hero with 8 equipment slots around it on the left; equip by double-click, the card's button, or drag.
    /// - shop: Buy (the merchant's stock, always Standard) and Sell (your bag) on the left.
    /// </summary>
    public static class InventoryPanel
    {
        /// <summary>
        /// The inventory (openInventory). `onChange` runs after every change and when it closes; `onRecall`: reading a
        /// Recall Scroll (the room handles the trip; without it the scroll can't be read here).
        /// </summary>
        public static UiModal Open(Player player, Action onChange, Action onRecall = null) =>
            new View(player, "bag", "Inventory", new List<string>(), onChange, onRecall).Modal;

        /// <summary>The filter tabs' bottom edge (the row over the grid at y 96, 40 tall), in the window's content px.</summary>
        public const float MarkTabsBottom = 116;

        /// <summary>
        /// Where a mark's small note goes (its top-left) for a hovered cell: centred above the cell, 4 px clear; below it
        /// instead when it would reach into the filter tabs (or past the window's top); never past the window's sides.
        /// </summary>
        public static Vector2 MarkNoteSpot(Rect cell, Vector2 note, float windowWidth, float tabsBottom = MarkTabsBottom)
        {
            const float gap = 4, margin = 8;
            var x = Mathf.Max(margin, Mathf.Min(cell.center.x - note.x / 2, windowWidth - margin - note.x));
            var y = cell.yMin - gap - note.y;
            if (y < tabsBottom) y = cell.yMax + gap;
            return new Vector2(x, y);
        }

        /// <summary>Same as `Open`, named like the TS.</summary>
        public static UiModal OpenInventory(Player player, Action onChange, Action onRecall = null) => Open(player, onChange, onRecall);

        /// <summary>A merchant's shop (openShop): Buy from `stock` (item ids), Sell from the bag.</summary>
        public static UiModal OpenShop(Player player, string title, List<string> stock, Action onChange) =>
            new View(player, "buy", title, stock ?? new List<string>(), onChange, null).Modal;

        /// <summary>
        /// A still hero for menus, feet at (x, y), like drawFigure: the outfit art 240 px tall (at most 300 wide) times the
        /// look's scale and `scale`, the weapon in its fists when both have art (Figure.cs's rules), a soft shadow.
        /// Missing art falls back to a simple shape. Not clickable.
        /// </summary>
        public static VisualElement HeroFigure(VisualElement parent, float x, float y, Look look, ItemDef weapon = null, float scale = 1)
        {
            var root = new VisualElement { pickingMode = PickingMode.Ignore, name = "hero" };
            Ui.Place(root, 0, 0);
            parent?.Add(root);
            if (look == null) return root;
            var k = (float)look.Scale * scale;
            var bare = look.Bare?.Find(b => b != null && Art.Has(b.Art));
            var weaponArt = weapon?.Art != null && Art.Has(weapon.Art) ? weapon.Art : null;
            var key = bare != null && weaponArt != null ? bare.Art : Art.Pick(look.Art);
            var size = key != null ? Art.Size(Art.Get(key)) : Vector2.zero;
            if (size.x <= 0 || size.y <= 0)
            {
                // Placeholder: a body and head in the look's colors (Figure.BuildShape).
                var humanoid = look.Shape == "humanoid";
                float bw = (humanoid ? 60 : 130) * k, bh = (humanoid ? 150 : 90) * k, head = (humanoid ? 56 : 50) * k;
                Shadow(root, x, y, 110 * k, 26 * k);
                Ui.Rect(root, x - bw / 2, y - bh, bw, bh, Design.Hex(look.Color), bw / 2);
                var hx = humanoid ? x : x + 60 * k;
                var hy = humanoid ? y - bh - 20 * k : y - bh * 0.8f;
                Ui.Rect(root, hx - head / 2, hy - head / 2, head, head, humanoid ? Design.Hex(0xf0c8a0) : Design.Hex(look.Accent), head / 2);
                return root;
            }
            var s = Mathf.Min(Figure.ArtHeight / size.y, Figure.ArtMaxWidth / size.x);
            float w = size.x * s * k, h = size.y * s * k, top = y - h;
            Shadow(root, x, y, w * 0.7f, 26 * k);
            if (bare != null && weaponArt != null)
            {
                // Like Figure: each weapon whole behind the body (hands are 1x art pixels from the top-left), the body,
                // the weapon's grip end again in front (clipped from the guard down), then each fist over the grip.
                var wSize = Art.Size(Art.Get(weaponArt));
                var wh = (float)(weapon.Size ?? 0.6) * size.y * s * k;
                var ww = wSize.y > 0 ? wSize.x * wh / wSize.y : 0;
                var grip = (float)(weapon.Grip ?? 0.85);
                // The picture the hero rests in with this weapon (its kind's ready stance, else the bare art): drawn at
                // the bare art's scale, centered on the same figure, feet on the same line.
                var (restArt, hands) = Figure.Rest(bare, weapon);
                hands ??= new List<Hand>();
                key = restArt;
                size = Art.Size(Art.Get(key));
                top = y - size.y * s * k;
                // The hands that hold a weapon: as many as the class has fists for (a cover hand only hides the shaft).
                var holding = hands.FindAll(fist => !fist.Cover);
                var fists = bare.Hands?.Fists().Count ?? 0;
                if (holding.Count > fists) holding.RemoveRange(fists, holding.Count - fists);
                foreach (var hand in holding)
                {
                    var hx = x + ((float)hand.X - size.x / 2) * s * k;
                    var hy = top + (float)hand.Y * s * k;
                    var img = Ui.Image(root, hx - ww / 2, hy - grip * wh, ww, wh, weaponArt);
                    img.style.transformOrigin = new TransformOrigin(new Length(ww / 2, LengthUnit.Pixel), new Length(grip * wh, LengthUnit.Pixel));
                    img.style.rotate = new Rotate(Angle.Degrees((float)hand.Angle));
                }
                Ui.Image(root, x - size.x * s * k / 2, top, size.x * s * k, size.y * s * k, key);
                foreach (var hand in holding)
                {
                    var hx = x + ((float)hand.X - size.x / 2) * s * k;
                    var hy = top + (float)hand.Y * s * k;
                    // How far above the fist the front copy reaches (Figure.GuardRoom, or the hand's own), as a
                    // fraction of the weapon: the weapon is Size x 240 design px tall there.
                    var room = hand.Front is double f ? (float)f * s : Figure.GuardRoom;
                    var cut = Mathf.Max(0, grip - room / ((float)(weapon.Size ?? 0.6) * Figure.ArtHeight)) * wh;
                    var clip = new VisualElement { pickingMode = PickingMode.Ignore, name = "grip" };
                    Ui.Place(clip, hx - ww / 2, hy - grip * wh + cut);
                    Ui.Size(clip, ww, wh - cut);
                    clip.style.overflow = Overflow.Hidden;
                    clip.style.transformOrigin = new TransformOrigin(new Length(ww / 2, LengthUnit.Pixel), new Length(grip * wh - cut, LengthUnit.Pixel));
                    clip.style.rotate = new Rotate(Angle.Degrees((float)hand.Angle));
                    Ui.Image(clip, 0, -cut, ww, wh, weaponArt);
                    root.Add(clip);
                }
                var body = Art.Get(key);
                foreach (var hand in hands)
                {
                    // The fingers that wrap the handle on top, like Figure; a hand without them gets a circle of the fist.
                    if (hand.Fingers != null && Art.Has(hand.Fingers.Art))
                    {
                        var fs = Art.Size(Art.Get(hand.Fingers.Art));
                        Ui.Image(root, x + ((float)hand.Fingers.X - size.x / 2) * s * k, top + (float)hand.Fingers.Y * s * k, fs.x * s * k, fs.y * s * k,
                            hand.Fingers.Art);
                        continue;
                    }
                    var circle = new List<Vector2>();
                    for (int i = 0; i < 24; i++)
                    {
                        var ang = i / 24f * Mathf.PI * 2;
                        circle.Add(new Vector2((float)hand.X + Mathf.Cos(ang) * Figure.FistRadius, (float)hand.Y + Mathf.Sin(ang) * Figure.FistRadius));
                    }
                    if (body != null) root.Add(new HandOverGrip(body, size, circle, x - size.x / 2 * s * k, top, s * k));
                }
                return root;
            }
            Ui.Image(root, x - w / 2, top, w, h, key);
            return root;
        }

        /// <summary>
        /// The paper hero standing in a menu, feet at (x, y), as big as HeroFigure draws today's hero (the bare art's
        /// scale times the look's scale and `scale`), on a soft shadow. Null when it can't be drawn (then today's hero).
        /// </summary>
        public static VisualElement DollFigure(VisualElement parent, float x, float y, Look look, float scale = 1)
        {
            var bare = look?.Bare?.Find(b => b != null && Art.Has(b.Art));
            if (bare == null) return null;
            var size = Art.Size(Art.Get(bare.Art));
            var k = (float)look.Scale * scale;
            var s = Mathf.Min(Figure.ArtHeight / size.y, Figure.ArtMaxWidth / size.x);
            return DollPicture(parent, x, y, s * k, () => Shadow(null, x, y, size.x * s * k * 0.7f, 26 * k));
        }

        /// <summary>
        /// The paper hero's picture in a menu (DollHero.PanelPicture: the one on the screen, else one drawn standing for
        /// this menu, freed when it closes), its feet spot at (x, y), `perPx` menu px per design px of art (the bare
        /// art's scale). `under`: drawn first (a shadow). Null when it can't be drawn.
        /// </summary>
        public static VisualElement DollPicture(VisualElement parent, float x, float y, float perPx, Func<VisualElement> under = null)
        {
            var root = new VisualElement { pickingMode = PickingMode.Ignore, name = "paper hero" };
            Ui.Place(root, 0, 0);
            var tex = DollHero.PanelPicture(root, out var sprite) as Texture2D;
            if (tex == null || sprite == null) return null;
            if (under != null) root.Add(under());
            var art = Art.Size(sprite);
            float w = art.x * perPx, h = art.y * perPx;
            var img = new VisualElement { pickingMode = PickingMode.Ignore, name = "picture" };
            // the sprite's pivot (the feet, as on today's hero's art) on the spot
            Ui.Place(img, x - sprite.pivot.x / sprite.rect.width * w, y - (1 - sprite.pivot.y / sprite.rect.height) * h);
            Ui.Size(img, w, h);
            img.style.backgroundImage = new StyleBackground(tex);
            img.style.backgroundSize = new BackgroundSize(Length.Percent(100), Length.Percent(100));
            root.Add(img);
            parent?.Add(root);
            return root;
        }

        /// <summary>
        /// The menus' version of Figure's circle of the fist over the grip (hands without a fingers sprite): the body's own
        /// pixels inside `poly` (1x art px from the art's top-left) as a textured mesh. The art's top-left is drawn at
        /// (left, top) with `scale` UI px per 1x px.
        /// </summary>
        sealed class HandOverGrip : VisualElement
        {
            public HandOverGrip(Sprite body, Vector2 size, List<Vector2> poly, float left, float top, float scale)
            {
                pickingMode = PickingMode.Ignore;
                name = "fist";
                Ui.Place(this, left, top);
                Ui.Size(this, size.x * scale, size.y * scale);
                var tex = body.texture;
                var k = body.rect.width / size.x;
                // UI meshes are wound clockwise (y down).
                float area = 0;
                for (int i = 0; i < poly.Count; i++) area += poly[i].x * poly[(i + 1) % poly.Count].y - poly[(i + 1) % poly.Count].x * poly[i].y;
                if (area < 0) poly = Enumerable.Reverse(poly).ToList();
                generateVisualContent += ctx =>
                {
                    if (poly.Count < 3) return;
                    var mesh = ctx.Allocate(poly.Count, (poly.Count - 2) * 3, tex);
                    foreach (var p in poly)
                        mesh.SetNextVertex(new Vertex
                        {
                            position = new Vector3(p.x * scale, p.y * scale, Vertex.nearZ),
                            tint = Color.white,
                            // The texture's own 0..1 coordinates: the renderer remaps them into an atlas itself (Unity 6).
                            uv = new Vector2((body.rect.x + p.x * k) / tex.width, (body.rect.y + (size.y - p.y) * k) / tex.height),
                        });
                    for (int i = 1; i + 1 < poly.Count; i++)
                    {
                        mesh.SetNextIndex(0);
                        mesh.SetNextIndex((ushort)i);
                        mesh.SetNextIndex((ushort)(i + 1));
                    }
                };
            }
        }

        static VisualElement Shadow(VisualElement parent, float x, float y, float w, float h)
        {
            var e = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Place(e, x - w / 2, y - h / 2);
            Ui.Size(e, w, h);
            e.style.backgroundImage = new StyleBackground(Art.Soft);
            e.style.backgroundSize = new BackgroundSize(Length.Percent(100), Length.Percent(100));
            e.style.unityBackgroundImageTintColor = new Color(0, 0, 0, 0.45f);
            parent?.Add(e);
            return e;
        }

        /// <summary>The padlock drawn on locked gear, centered on (x, y) (lockBadge).</summary>
        public static VisualElement LockBadge(VisualElement parent, float x, float y) =>
            ItemUi.Paint(parent, x - 10, y - 10, 20, 20, g =>
            {
                var c = Design.Hex(0xe8d9a8);
                g.StrokeCircle(c, 2.5f, 0, -3, 5);
                g.FillRect(c, -7, -2, 14, 10);
                g.FillRect(Design.Hex(0x2a2236), -1, 1, 2, 4);
            });

        // --- Flow layout helpers: stacked text whose height is only known after layout ---

        static VisualElement Flow(VisualElement parent)
        {
            var e = new VisualElement { pickingMode = PickingMode.Ignore };
            e.style.flexShrink = 0;
            parent?.Add(e);
            return e;
        }

        /// <summary>A fixed-height row; its children are placed absolutely inside it.</summary>
        static VisualElement Row(VisualElement parent, float height)
        {
            var r = Flow(parent);
            r.style.height = height;
            return r;
        }

        /// <summary>A label in a flow column (below the previous one).</summary>
        static Label FlowText(VisualElement parent, string text, float size, Color? color = null, bool bold = false, float wrap = 0)
        {
            var l = Ui.Text(null, 0, 0, text, size, color, bold, wrap: wrap);
            l.style.position = Position.Relative;
            l.style.flexShrink = 0;
            parent?.Add(l);
            return l;
        }

        static string N(double v) => JsMath.Str(v);

        enum EntryKind { Gear, Stack, Stock }

        /// <summary>A grid cell's item: owned gear (worn when `Slot` is set), a stack of consumables, or shop stock.</summary>
        sealed class Entry
        {
            public EntryKind Kind;
            public string Key;
            public Gear Gear;
            public ItemDef Def;
            public string Slot;
            public int Qty;
            /// <summary>A piece sold this shop visit (the Sold tab): bought back for its gold.</summary>
            public SoldPiece Sold;
            public bool IsGear => Kind == EntryKind.Gear;
        }

        /// <summary>
        /// Which of an item card's buttons answers to E / Space / Enter: the first that isn't Lock / Unlock (Equip, Read,
        /// Use, Buy, Sell ...), and only while the card shows the cell picked by a click or an arrow; none for a sale that
        /// always asks (`alwaysAsks`: selling that by key would skip its question). -1: none.
        /// </summary>
        public static int CardKey(IList<string> labels, bool pickedCell, bool alwaysAsks)
        {
            if (!pickedCell || alwaysAsks) return -1;
            for (int i = 0; i < labels.Count; i++)
                if (labels[i] != "Lock" && labels[i] != "Unlock") return i;
            return -1;
        }

        sealed class CardButton
        {
            public string Label;
            public Action Run;
            public bool Enabled = true;
        }

        sealed class View
        {
            const float W = 1240, H = 680;
            const float Cell = 80, Gap = 8;
            const int Cols = 6, Rows = 5, PerPage = Cols * Rows;
            const float GridX = 316, GridY = 132, GridW = Cols * Cell + (Cols - 1) * Gap;
            const float CardX = 858, CardY = 70, CardW = 358, CardH = 590;
            /// <summary>The price line, from the card's foot: high enough that the main button's key tag stays UiModal.TextGap clear of it.</summary>
            const float PriceY = 112;
            /// <summary>The hero's equipment slot size.</summary>
            const float EqSize = 58;
            const float GhostSize = 70;
            /// <summary>A small move turns a press into a drag; less than that is a click (design px).</summary>
            const float DragThreshold = 10;
            /// <summary>Grades below this are offered by "Sell junk" (Standard and Fair).</summary>
            const double JunkBelow = 40;

            static readonly Color SlotBg = ItemUi.SlotBg;
            static readonly Color SlotHover = Design.Hex(0x3a3050);
            static readonly Color EmptyBorder = Design.Hex(0x4a3f5a);
            static readonly Color ActiveButton = Design.Hex(0x6b5320);
            static readonly Color CardBg = Design.Hex(0x241d30);
            static readonly Color BarBg = Design.Hex(0x111111);
            static readonly Color NewDot = Design.Hex(0xffd34d);
            /// <summary>An empty worn slot on the Buy tab, and a shop piece that would fill one.</summary>
            static readonly Color Want = Design.Hex(0xd9a441);
            static readonly Color AskRed = Design.Hex(0xc8402e);
            static readonly Color MarkGood = Design.Hex(0x3f9a4a);
            static readonly Color MarkOwned = Design.Hex(0x5d6b8c);
            static readonly Color TipBg = new Color(Felt.Paper.r, Felt.Paper.g, Felt.Paper.b, 0.98f);

            /// <summary>The hero's equipment slots: left column armor, right column weapon and jewelry; the spare weapon beside the weapon.</summary>
            static readonly Dictionary<string, Vector2> EqPos = new Dictionary<string, Vector2>
            {
                ["helm"] = new Vector2(42, 112),
                ["body"] = new Vector2(42, 172),
                ["gloves"] = new Vector2(42, 232),
                ["legs"] = new Vector2(42, 292),
                ["boots"] = new Vector2(42, 352),
                ["weapon"] = new Vector2(258, 112),
                ["necklace"] = new Vector2(258, 172),
                ["ring1"] = new Vector2(258, 232),
                ["ring2"] = new Vector2(258, 292),
                ["offhand"] = new Vector2(192, 112),
                ["spare"] = new Vector2(126, 112),
            };

            static readonly (string tab, string label)[] Tabs =
            {
                ("all", "All"), ("weapon", "Weapons"), ("armor", "Armor"), ("accessory", "Jewelry"), ("consumable", "Items"), ("material", "Materials"),
            };

            static readonly (string sort, string label)[] Sorts = { ("newest", "Newest"), ("grade", "Grade"), ("type", "Type"), ("value", "Value") };

            static readonly Dictionary<string, int> TypeOrder = new Dictionary<string, int>
            {
                ["weapon"] = 0, ["armor"] = 1, ["accessory"] = 2, ["consumable"] = 3, ["book"] = 4, ["scroll"] = 5, ["material"] = 6,
            };

            static readonly Dictionary<string, string> NonGearKind = new Dictionary<string, string>
            {
                ["material"] = "Material", ["consumable"] = "Potion", ["scroll"] = "Scroll", ["book"] = "Skill book",
            };

            /// <summary>Remembered while the game runs, so the inventory reopens the way you left it.</summary>
            static string rememberedTab = "all", rememberedSort = "newest";

            static readonly IRng rng = new SystemRng();

            public readonly UiModal Modal;
            readonly Player player;
            readonly List<string> stock;
            readonly Action onChange, onRecall;
            string mode;
            int page;
            string selected;
            VisualElement card;
            List<Entry> entries = new List<Entry>();
            readonly List<(string slot, VisualElement bg)> equipSlots = new List<(string slot, VisualElement bg)>();
            VisualElement gridZone;
            bool dragging, finished;
            VisualElement dragBg, ghost;
            Vector2 pressAt;
            float lastDragEnd = -10;
            string lastClickKey = "";
            float lastClickTime = -10;
            /// <summary>Where each item sits in this render (grid cells by key, the hero's slots by slot), for things flying between them.</summary>
            readonly Dictionary<string, (Vector2 at, VisualElement view)> cells = new Dictionary<string, (Vector2, VisualElement)>();
            readonly Dictionary<string, VisualElement> slotViews = new Dictionary<string, VisualElement>();
            VisualElement heroView;
            /// <summary>The hero's stat lines before an equip, so the render after it can light up the ones that changed.</summary>
            List<string> statsBefore;
            /// <summary>HP and MP before a potion drunk in the bag, so the render after it fills the bars from there.</summary>
            double? hpBefore, mpBefore;
            /// <summary>Pieces sold in this shop visit, bought back for the same gold until the shop closes (one per window, never static).</summary>
            readonly SoldList sold = new SoldList();
            /// <summary>The words of a cell's mark, over the cell while it is hovered.</summary>
            VisualElement tip;

            static float Now => Time.realtimeSinceStartup;
            static bool InputBlocked => GameRoot.I != null && GameRoot.I.Screen?.InputEnabled == false;

            public View(Player player, string mode, string title, List<string> stock, Action onChange, Action onRecall)
            {
                this.player = player;
                this.mode = mode;
                // Block fights have no MP: mana potions aren't sold (the ones he owns stay in the bag).
                this.stock = BlockMode.Fights && stock != null ? stock.Where(id => !ItemUi.IsMana(Db.Item(id))).ToList() : stock;
                this.onChange = onChange;
                this.onRecall = onRecall;
                Modal = new UiModal(W, H, title, () => { }, log: mode == "bag" ? "inventory" : "shop");
                Modal.Root.RegisterCallback<DetachFromPanelEvent>(e =>
                {
                    if ((object)e.target != Modal.Root || finished) return;
                    finished = true;
                    CancelDragVisuals();
                    // Leaving the shop: nothing sold can be bought back any more.
                    sold.Clear();
                    // Everything seen while open is no longer new.
                    foreach (var g in player.Data.Gear) g.IsNew = null;
                    // Skip when the whole screen is going away (the modal wasn't closed, its screen was).
                    if (!Modal.Closed) return;
                    onChange?.Invoke();
                });
                // Keys: Esc closes (drawn by the X); the arrows pick a cell as a click does, E / Space / Enter press the
                // card's main button; Tab steps the tabs (the bag's All / Weapons ..., the shop's Buy / Sell / Rework).
                Modal.EscTag();
                var grid = UiKeys.MakeGrid(Modal.Root, Cols, () => entries.Count, () => entries.FindIndex(e => e.Key == selected), KeyPick, TabStep, TabLive);
                // Paged with the mouse and nothing picked on this page: the first arrow starts on this page, not page 1.
                grid.PageStart = () => page * PerPage;
                grid.PageSize = PerPage;
                Render();
            }

            /// <summary>The bag's key (I) closes the bag, so in the bag Tab can't be it.</summary>
            string[] TabLive => mode == "bag" ? new[] { "bag" } : new string[0];

            /// <summary>An arrow picked cell `i`: what a click on it does (the white frame, its card), on its page.</summary>
            void KeyPick(int i)
            {
                if (i < 0 || i >= entries.Count) return;
                selected = entries[i].Key;
                page = i / PerPage;
                Sfx.Menu("click");
                Render();
            }

            /// <summary>The bag's item tabs shown now.</summary>
            List<(string tab, string label)> ItemTabs()
            {
                var hasMaterials = player.Data.Inventory.Any(e => Db.Item(e.ItemId).Type == "material");
                return Tabs.Where(t => t.tab != "material" || hasMaterials || Features.On(player, "materials")).ToList();
            }

            /// <summary>The shop's tabs: Buy, Sell, Sold (once something is sold this visit), Rework.</summary>
            List<(string mode, string label)> ShopModes()
            {
                var modes = new List<(string, string)> { ("buy", "Buy"), ("sell", "Sell") };
                if (sold.Pieces.Count > 0) modes.Add(("sold", "Sold"));
                modes.Add(("rework", "Rework"));
                return modes;
            }

            /// <summary>Tab (+1) or Shift+Tab (-1): the next tab, as its click does; round at the ends.</summary>
            void TabStep(int d)
            {
                if (mode == "bag")
                {
                    var tabs = ItemTabs();
                    var at = Math.Max(0, tabs.FindIndex(t => t.tab == rememberedTab));
                    SetTab(tabs[(at + d + tabs.Count) % tabs.Count].tab);
                }
                else
                {
                    var modes = ShopModes();
                    var at = Math.Max(0, modes.FindIndex(m => m.mode == mode));
                    SetMode(modes[(at + d + modes.Count) % modes.Count].mode);
                }
            }

            void SetTab(string tab)
            {
                rememberedTab = tab;
                page = 0;
                Render();
            }

            void SetMode(string m)
            {
                mode = m;
                PlayLog.PanelTab("shop:" + m);
                page = 0;
                selected = null;
                Render();
            }

            // --- Data ---

            Gear Worn(string slot) => player.Data.Equipment != null && player.Data.Equipment.TryGetValue(slot, out var g) ? g : null;

            List<Entry> BagEntries()
            {
                var list = player.Data.Gear.Select(g => new Entry { Kind = EntryKind.Gear, Key = g.Uid, Gear = g, Def = Items.GearDef(g) }).ToList();
                // Newest first; uids count up.
                list.Reverse();
                list.AddRange(player.Data.Inventory.Select(e => new Entry { Kind = EntryKind.Stack, Key = "stack:" + e.ItemId, Def = Db.Item(e.ItemId), Qty = e.Qty }));
                return list;
            }

            /// <summary>Rework: the worn pieces first, then the bag's gear; only pieces with a line the counter can roll.</summary>
            List<Entry> ReworkEntries()
            {
                var list = HeroSlots.Select(EquippedEntry).Where(e => e != null).ToList();
                list.AddRange(BagEntries().Where(e => e.IsGear));
                return list.Where(e => Rework.ReworkLines(e.Gear).Count > 0).ToList();
            }

            /// <summary>The Sold tab: this visit's sales, newest first, gear as the very piece it was.</summary>
            List<Entry> SoldEntries() => sold.Pieces.Select((p, i) => p.Gear != null
                ? new Entry { Kind = EntryKind.Gear, Key = "sold:" + p.Gear.Uid, Gear = p.Gear, Def = Items.GearDef(p.Gear), Sold = p }
                : new Entry { Kind = EntryKind.Stack, Key = $"sold:{p.ItemId}:{i}", Def = Db.Item(p.ItemId), Qty = p.Qty, Sold = p }).ToList();

            Entry EquippedEntry(string slot)
            {
                var g = Worn(slot);
                return g != null ? new Entry { Kind = EntryKind.Gear, Key = g.Uid, Gear = g, Def = Items.GearDef(g), Slot = slot } : null;
            }

            List<Entry> Shown()
            {
                var all = mode == "buy"
                    ? stock.Select(id => new Entry { Kind = EntryKind.Stock, Key = "stock:" + id, Def = Db.Item(id) }).ToList()
                    : mode == "rework" ? ReworkEntries() : mode == "sold" ? SoldEntries() : BagEntries();
                // Materials live in their own pouch (no bag slots), so only their tab shows them.
                // Scrolls and books sit with the potions under Items.
                string TabOf(string t) => t == "scroll" || t == "book" ? "consumable" : t;
                var filtered = rememberedTab == "all"
                    ? all.Where(e => e.Def.Type != "material").ToList()
                    : all.Where(e => TabOf(e.Def.Type) == rememberedTab).ToList();
                // Sigils rank above every grade: Eclipse 300+, Dusk 200+, Dawn 100+.
                double SigilRank(Entry e) => e.IsGear && e.Gear.Sigil != null ? (Array.IndexOf(Items.SigilTiers, e.Gear.Sigil) + 1) * 100 : 0;
                double GradeOf(Entry e) => e.IsGear ? SigilRank(e) + Items.Grade(e.Def, e.Gear.Rolls, e.Gear.Sigil) : -1;
                double ValueOf(Entry e) => e.IsGear ? Items.SellValue(e.Def, e.Gear) : e.Kind == EntryKind.Stack ? Items.SellValue(e.Def) : e.Def.Price;
                int TypeOf(Entry e) => TypeOrder.TryGetValue(e.Def.Type, out var o) ? o : 99;
                switch (rememberedSort)
                {
                    case "grade":
                        return filtered.OrderByDescending(e => GradeOf(e)).ThenBy(e => TypeOf(e)).ToList();
                    case "type":
                        return filtered.OrderBy(e => TypeOf(e)).ThenBy(e => e.Def.Name, StringComparer.InvariantCulture).ThenByDescending(e => GradeOf(e)).ToList();
                    case "value":
                        return filtered.OrderByDescending(e => ValueOf(e)).ToList();
                    default:
                        return filtered;
                }
            }

            /// <summary>The hero's slots: the worn ones, plus the spare weapon once weapon swaps are open (or one is already carried).</summary>
            string[] HeroSlots => Features.On(player, "weapon_swap") || Worn("spare") != null ? Items.AllSlots : Items.EquipSlots;

            Entry Find(string key)
            {
                if (key == null) return null;
                var e = entries.FirstOrDefault(x => x.Key == key);
                if (e != null) return e;
                foreach (var slot in HeroSlots)
                {
                    var q = EquippedEntry(slot);
                    if (q != null && q.Key == key) return q;
                }
                return null;
            }

            // --- Layout ---

            void Render()
            {
                if (dragging)
                {
                    dragging = false;
                    CancelDragVisuals();
                }
                var c = Modal.Content;
                c.Clear();
                equipSlots.Clear();
                cells.Clear();
                slotViews.Clear();
                heroView = null;
                tip = null;
                // Everything bought back: back to the bag.
                if (mode == "sold" && sold.Pieces.Count == 0) mode = "sell";
                entries = Shown();
                if (selected != null && Find(selected) == null) selected = null;

                if (mode == "bag") RenderHero();
                else RenderShopSide();

                // Tabs. Materials tab once materials drop, or as soon as you carry one (a quest item).
                var tabs = ItemTabs();
                if (!tabs.Any(t => t.tab == rememberedTab)) rememberedTab = "all";
                for (int i = 0; i < tabs.Count; i++)
                {
                    var t = tabs[i];
                    var active = rememberedTab == t.tab;
                    var b = new UiButton(c, GridX + 42 + i * 88, 96, t.label, () => SetTab(t.tab), 84, 40, 15, null, active ? ActiveButton : Palette.Button);
                    // In the bag Tab steps this row: its key on the row's first tab. (In the shop Tab steps Buy / Sell / Rework.)
                    if (i == 0 && mode == "bag" && UiKeys.TabFree(TabLive)) b.KeyTag("Tab");
                }

                // Grid area (also the drop target for unequipping).
                gridZone = Ui.Rect(c, GridX - 6, GridY - 6, GridW + 12, Rows * Cell + (Rows - 1) * Gap + 12, new Color(0, 0, 0, 0.18f), 10);
                var pages = Math.Max(1, (int)Math.Ceiling(entries.Count / (double)PerPage));
                page = Math.Max(0, Math.Min(page, pages - 1));
                var onPage = entries.Skip(page * PerPage).Take(PerPage).ToList();
                for (int i = 0; i < PerPage; i++)
                {
                    var x = GridX + (i % Cols) * (Cell + Gap) + Cell / 2;
                    var y = GridY + (i / Cols) * (Cell + Gap) + Cell / 2;
                    Slot(c, x, y, i < onPage.Count ? onPage[i] : null);
                }

                // Bottom row: sort, pages, capacity.
                var sortIndex = Math.Max(0, Array.FindIndex(Sorts, s => s.sort == rememberedSort));
                new UiButton(c, GridX + 85, 606, $"Sort: {Sorts[sortIndex].label}", () =>
                {
                    rememberedSort = Sorts[(sortIndex + 1) % Sorts.Length].sort;
                    Render();
                }, 170, 42, 17);
                if (pages > 1)
                {
                    var mid = GridX + GridW / 2 + 40;
                    Ui.Text(c, mid, 606, $"{page + 1} / {pages}", 16, Palette.TextDim, ax: 0.5f, ay: 0.5f);
                    new UiButton(c, mid - 60, 606, "<", () =>
                    {
                        page -= 1;
                        Render();
                    }, 44, 38).SetEnabled(page > 0);
                    new UiButton(c, mid + 60, 606, ">", () =>
                    {
                        page += 1;
                        Render();
                    }, 44, 38).SetEnabled(page < pages - 1);
                }
                if (mode != "buy")
                {
                    var used = player.UsedSlots;
                    var full = used >= Db.B.BagSlots;
                    Ui.Text(c, GridX + GridW, 606, $"Bag {used} / {Db.B.BagSlots}", 18, full ? Palette.TextBad : Palette.TextDim, full, 1, 0.5f);
                }

                card = new VisualElement { pickingMode = PickingMode.Ignore, name = "item-card" };
                Ui.Place(card, CardX, CardY);
                Ui.Size(card, CardW, CardH);
                c.Add(card);
                ShowCard(Find(selected));
            }

            /// <summary>The hero in what he wears and the worn slots around him, `dy` lower than in the bag (the shop's Buy tab).</summary>
            void RenderWorn(float dy)
            {
                var c = Modal.Content;
                // the paper hero when it is on (in the gear just put on: DollHero.PanelPicture), else today's hero in the gear
                heroView = (DollHero.For(player) ? DollFigure(c, 150, 352 + dy, player.Look, 0.8f) : null) ?? HeroFigure(c, 150, 352 + dy, player.Look, player.Weapon, 0.8f);

                foreach (var slot in HeroSlots) Slot(c, EqPos[slot].x, EqPos[slot].y + dy, EquippedEntry(slot), slot, EqSize);
                // A filled spare slot looks like any weapon: name it.
                if (Worn("spare") != null) Ui.Text(c, EqPos["spare"].x, EqPos["spare"].y + dy - EqSize / 2 - 3, "Spare", 15, Palette.TextDim, ax: 0.5f, ay: 1);
                // Filled hand slots look alike: name them. An off-hand piece beside a two-handed weapon waits.
                if (Worn("offhand") != null)
                    Ui.Text(c, EqPos["offhand"].x, EqPos["offhand"].y + dy - EqSize / 2 - 3, player.OffhandIdle ? "Waits" : "Off hand", 15, Palette.TextDim, ax: 0.5f, ay: 1);
            }

            void RenderHero()
            {
                var c = Modal.Content;
                RenderWorn(0);

                var lines = StatLines();
                var col = Flow(c);
                Ui.Place(col, 20, 388);
                col.style.width = 284;
                // HP and MP now, as on the room screen: a potion drunk here fills them without closing the bag
                var bars = Row(col, 60);
                bars.style.marginBottom = 8;
                Bar(bars, 12, Palette.Hp, "HP ", player.Hp, player.MaxHp, hpBefore);
                // Block fights have no MP: only the HP bar.
                if (BlockMode.Fights) bars.style.height = 28;
                else Bar(bars, 44, Palette.Mp, "MP ", player.Mp, player.MaxMp, mpBefore);
                hpBefore = mpBefore = null;
                for (int i = 0; i < lines.Count; i++)
                {
                    var l = FlowText(col, lines[i], 15, null, false, 284);
                    if (i > 0) l.style.marginTop = 5;
                    // A line an equip just changed glows gold and fades back.
                    if (statsBefore == null || (i < statsBefore.Count && statsBefore[i] == lines[i])) continue;
                    Anim.Float(0, 1, 1.4f, t => l.style.color = Color.Lerp(Palette.TextGold, Palette.Text, t), Ease.QuadIn, 0.25f);
                }
                statsBefore = null;
                // Sets being worn, and what they switch on.
                var active = Sets.ActiveSetBonuses(player.Data.Equipment);
                var first = true;
                foreach (var (id, count) in Sets.SetCounts(player.Data.Equipment))
                {
                    var set = Db.Set(id);
                    var t = FlowText(col, $"{set.Name} set {count}/{set.Pieces.Count}", 15, Palette.TextGold, true);
                    t.style.marginTop = first ? 8 : 0;
                    t.style.marginBottom = 2;
                    first = false;
                    foreach (var b in set.Bonuses)
                    {
                        var on = active.Any(a => a.set.Id == id && ReferenceEquals(a.bonus, b));
                        var bt = FlowText(col, $"({b.Pieces}) {ItemUi.SetBonusText(b)}", 15, on ? Palette.TextGood : Palette.TextDim, false, 270);
                        bt.style.marginLeft = 8;
                        bt.style.marginBottom = 2;
                    }
                }
            }

            /// <summary>A bar with "cur / max"; from `before` it fills to now.</summary>
            static void Bar(VisualElement parent, float y, Color color, string prefix, double now, double max, double? before)
            {
                var bar = new UiBar(parent, 0, y, 284, 24, color, prefix);
                bar.SetValue(before ?? now, max, false);
                if (before != null && before.Value != now) bar.SetValue(now, max);
            }

            /// <summary>The hero's stat lines under the HP and MP bars: attack, spare, crit, defense, gold.</summary>
            List<string> StatLines()
            {
                var range = player.AttackRange;
                var element = player.WeaponElement;
                var spare = player.SpareWeapon;
                var spareRange = player.SpareAttackRange;
                var lines = new List<string>
                {
                    $"Attack {N(range[0])}-{N(range[1])} {ItemUi.DamageTypeLabel(player.WeaponDamageType)} · {(element != null ? ItemUi.ElementLabel(element) : "Neutral")}",
                };
                if (spare != null && spareRange != null)
                    lines.Add($"Spare {N(spareRange[0])}-{N(spareRange[1])} {ItemUi.DamageTypeLabel(spare.DamageType)} · {(spare.Element != null ? ItemUi.ElementLabel(spare.Element) : "Neutral")}");
                var damage = player.DamageBonus != 0 ? $" · Damage +{N(JsMath.Round(player.DamageBonus * 100))}%" : "";
                lines.Add($"Crit {(player.CritChance * 100).ToString("F1", System.Globalization.CultureInfo.InvariantCulture)}%{damage}");
                lines.Add(ItemUi.DefenseText(player.DefenseFor("melee"), player.DefenseFor("pierce"), player.DefenseFor("magic")));
                lines.Add($"Gold {N(player.Gold)}");
                return lines;
            }

            void RenderShopSide()
            {
                var c = Modal.Content;
                Ui.Text(c, 30, 70, $"Gold: {N(player.Gold)}", 26, Palette.TextGold, true);
                // A Sold tab once something is sold this visit (buy it back until the shop closes).
                var modes = ShopModes();
                var four = modes.Count > 3;
                // Tab steps these tabs: its key on the first one, the row 4 px in so the key stays on the sheet
                // and Rework keeps a gap to the shelf.
                var tabKey = UiKeys.TabFree(TabLive);
                var dx = tabKey ? 4 : 0;
                for (int i = 0; i < modes.Count; i++)
                {
                    var (m, label) = modes[i];
                    var b = new UiButton(c, (four ? 46 + i * 72 : 62 + i * 96) + dx, 150, label, () => SetMode(m),
                        four ? 68 : 90, 48, four ? 17 : 20, null, mode == m ? ActiveButton : Palette.Button);
                    if (i == 0 && tabKey) b.KeyTag("Tab");
                }
                // Buy: the hero in what he wears, under the tabs, so each shop piece reads against it.
                const float wornDy = 118;
                if (mode == "buy") RenderWorn(wornDy);
                var hint = mode == "buy" ? "Shop gear is always Standard (0%). Gear from monsters can roll better."
                    : mode == "sell" ? "Right-click sells. Better grades and Sigils sell for more. Locked items are never sold."
                    : mode == "sold" ? "Sold this visit: buy it back for the same gold until you leave."
                    : "Roll a line again for gold: the new value replaces the old. Each rework of a piece costs more.";
                Ui.Text(c, 30, mode == "buy" ? 520 : 196, hint, 16, Palette.TextDim, wrap: 260);

                if (mode == "sell")
                {
                    // Never a piece that always asks on a right click (for an empty slot, or better than worn).
                    var junk = Shop.Junk(player, JunkBelow);
                    var value = junk.Sum(g => Items.SellValue(Items.GearDef(g), g));
                    new UiButton(c, 150, 310, "Sell junk", () =>
                    {
                        double gold = 0;
                        PlayLog.Cause("shop_sell");
                        foreach (var g in junk) gold += sold.SellGear(player, g.Uid);
                        PlayLog.ShopSell("junk", junk.Count, gold, "junk");
                        Sfx.Menu("coin");
                        Ui.Toast($"Sold {junk.Count} item{(junk.Count > 1 ? "s" : "")} for {N(gold)} g", Palette.TextGold);
                        Changed();
                    }, 250, 60, 22, junk.Count > 0 ? $"{junk.Count} Standard/Fair · {N(value)} g" : "Nothing to sell").SetEnabled(junk.Count > 0);
                }
            }

            /// <summary>One grid cell, centered on (x, y). `equipSlot` marks the hero's equipment slots (drawn at `size`).</summary>
            VisualElement Slot(VisualElement parent, float x, float y, Entry entry, string equipSlot = null, float size = Cell)
            {
                var s = new VisualElement { pickingMode = PickingMode.Ignore };
                Ui.Place(s, x - size / 2, y - size / 2);
                Ui.Size(s, size, size);
                parent.Add(s);
                var info = entry != null ? ItemUi.GradeInfo(entry.Def, entry.IsGear ? entry.Gear : null) : null;
                // The Buy tab: an empty worn slot stands out (not the spare or the off hand, empty by choice), and so does a
                // shop piece that would fill one.
                var wanted = mode == "buy" && (equipSlot != null ? entry == null && equipSlot != "spare" && equipSlot != "offhand"
                    : entry != null && entry.Kind == EntryKind.Stock && Shop.Mark(player, entry.Def) == Shop.Empty);
                var bg = Ui.Rect(s, 0, 0, size, size, SlotBg, 8, entry != null || wanted ? 3 : 2, wanted ? Want : info != null ? info.Frame : EmptyBorder, true);
                s.style.transformOrigin = new TransformOrigin(Length.Percent(50), Length.Percent(50));
                if (equipSlot != null)
                {
                    equipSlots.Add((equipSlot, bg));
                    slotViews[equipSlot] = s;
                }
                else if (entry != null) cells[entry.Key] = (new Vector2(x, y), s);
                if (entry == null)
                {
                    if (equipSlot != null && Items.SlotLabels.TryGetValue(equipSlot, out var label))
                        Ui.Text(s, size / 2, size / 2, label, 15, wanted ? Want : Palette.TextDim, ax: 0.5f, ay: 0.5f, align: TextAnchor.MiddleCenter);
                    return s;
                }

                if (entry.Key == selected) Ui.Rect(s, -4, -4, size + 8, size + 8, Color.clear, 11, 3, Color.white);
                var iconSize = Mathf.Round(size * 0.75f);
                // A shop cell lifts its icon (same size) so the price fits under it instead of over its foot.
                var stock = entry.Kind == EntryKind.Stock;
                var icon = ItemUi.DrawItemIcon(s, size / 2, stock || entry.Sold != null ? size / 2 - 9 : size / 2, iconSize, entry.Def);
                if (info.Sigil != null)
                {
                    ItemUi.AnimateSigilIcon(icon, info.Sigil, iconSize);
                    Ui.Text(s, 5, size - 2, "✦", 16, ItemUi.SigilColors[info.Sigil].TextColor, true, 0, 1, stroke: true);
                }
                if (entry.Kind == EntryKind.Stack && entry.Qty > 1)
                {
                    // On the Sold tab the price sits at the foot, so the count goes to the top right.
                    if (entry.Sold != null) Ui.Text(s, size - 6, 4, "x" + entry.Qty, 17, null, true, 1, 0, stroke: true);
                    else Ui.Text(s, size / 2 + Cell / 2 - 6, size / 2 + Cell / 2 - 4, entry.Qty.ToString(), 17, null, true, 1, 1, stroke: true);
                }
                if (stock)
                    Ui.Text(s, size / 2, size - 1, $"{N(entry.Def.Price)} g", 15, Palette.TextGold, true, 0.5f, 1, stroke: true);
                // The Sold tab: what buying it back costs.
                if (entry.Sold != null)
                    Ui.Text(s, size / 2, size - 1, $"{N(entry.Sold.Gold)} g", 15, Palette.TextGold, true, 0.5f, 1, stroke: true);
                VisualElement newDot = null;
                if (entry.IsGear)
                {
                    if (entry.Gear.Locked == true) LockBadge(s, 13, 13);
                    if (entry.Gear.IsNew == true) newDot = Ui.Rect(s, size - 16, 4, 12, 12, NewDot, 6, 2, Color.black);
                    if (equipSlot == null && entry.Sold == null && info.Tier != "standard")
                        Ui.Text(s, size / 2 + Cell / 2 - 5, size / 2 + Cell / 2 - 3, $"{N(info.Grade)}%", 15, info.TextColor, true, 1, 1, stroke: true);
                }

                // The shop's marks, in the padlock's corner (a locked piece is never sold): red on a Sell-tab piece that
                // always asks before a right-click sale; on a Buy-tab piece worn, owned, for an empty slot or better. Words on hover.
                string markWords = null;
                if (equipSlot == null && mode == "sell" && entry.Kind != EntryKind.Stock && !(entry.IsGear && entry.Gear.Locked == true) && !Player.IsLevelBook(entry.Def.Id))
                {
                    var why = Shop.AlwaysAsk(player, entry.Def, entry.IsGear ? entry.Gear : null);
                    if (why != null)
                    {
                        AskMark(s, 14, 14);
                        markWords = "Always asks: " + AskWords(why, entry.Def);
                    }
                }
                else if (equipSlot == null && stock)
                {
                    var mark = Shop.Mark(player, entry.Def);
                    if (mark != null)
                    {
                        ShopMarkIcon(s, 14, 14, mark);
                        markWords = MarkWords(mark, entry.Def);
                    }
                }

                Interactive(bg, entry, mode == "bag" && entry.IsGear, newDot, markWords, new Rect(x - size / 2, y - size / 2, size, size));
                return s;
            }

            /// <summary>Hover shows the card (and a mark's words over the cell), a click selects (double-click equips/uses), and bag gear drags.</summary>
            void Interactive(VisualElement bg, Entry entry, bool draggable, VisualElement newDot, string markWords = null, Rect tipCell = default)
            {
                bg.RegisterCallback<PointerEnterEvent>(_ =>
                {
                    if (dragging) return;
                    bg.style.backgroundColor = SlotHover;
                    ShowTip(markWords, tipCell);
                    if (entry.IsGear && entry.Gear.IsNew == true)
                    {
                        entry.Gear.IsNew = null;
                        newDot?.RemoveFromHierarchy();
                    }
                    ShowCard(entry);
                });
                bg.RegisterCallback<PointerLeaveEvent>(_ =>
                {
                    bg.style.backgroundColor = SlotBg;
                    ShowTip(null, default);
                    if (!dragging) ShowCard(Find(selected));
                });
                bg.RegisterCallback<PointerDownEvent>(e =>
                {
                    // Right-click in the bag does what a double-click does: read a book, drink a potion, equip.
                    if (e.button == 1 && mode == "bag" && entry != null && !InputBlocked)
                    {
                        e.StopPropagation();
                        selected = entry.Key;
                        Primary(entry);
                        return;
                    }
                    // Right-click on the Sell tab sells (asking first, see RightSell); on the Sold tab it buys back.
                    if (e.button == 1 && mode == "sell" && entry != null && entry.Kind != EntryKind.Stock && entry.Slot == null && !InputBlocked)
                    {
                        e.StopPropagation();
                        selected = entry.Key;
                        RightSell(entry, e.shiftKey);
                        return;
                    }
                    if (e.button == 1 && mode == "sold" && entry?.Sold != null && !InputBlocked)
                    {
                        e.StopPropagation();
                        BuyBack(entry);
                        return;
                    }
                    if (e.button != 0 || InputBlocked) return;
                    pressAt = Local(e.position);
                    bg.CapturePointer(e.pointerId);
                    e.StopPropagation();
                });
                bg.RegisterCallback<PointerMoveEvent>(e =>
                {
                    if (!draggable || !bg.HasPointerCapture(e.pointerId)) return;
                    var at = Local(e.position);
                    if (!dragging)
                    {
                        if ((at - pressAt).sqrMagnitude < DragThreshold * DragThreshold) return;
                        StartDrag(bg, entry, at);
                    }
                    if (ghost != null)
                    {
                        ghost.style.left = at.x - GhostSize / 2;
                        ghost.style.top = at.y - GhostSize / 2;
                    }
                });
                bg.RegisterCallback<PointerUpEvent>(e =>
                {
                    if (!bg.HasPointerCapture(e.pointerId)) return;
                    var wasDragging = dragging && dragBg == bg;
                    var pos = (Vector2)e.position;
                    if (wasDragging) dragging = false;
                    bg.ReleasePointer(e.pointerId);
                    e.StopPropagation();
                    if (wasDragging)
                    {
                        EndDrag(entry, pos);
                        return;
                    }
                    if (InputBlocked || Now - lastDragEnd < 0.08f || !bg.worldBound.Contains(pos)) return;
                    Click(entry);
                });
                bg.RegisterCallback<PointerCaptureOutEvent>(_ =>
                {
                    // Capture lost mid-drag (window focus, the element went away): put everything back.
                    if (!dragging || dragBg != bg) return;
                    dragging = false;
                    lastDragEnd = Now;
                    CancelDragVisuals();
                    Render();
                });
            }

            /// <summary>A panel-space pointer position in the modal's content coordinates (design px from the panel's top-left).</summary>
            Vector2 Local(Vector2 panelPos) => Modal.Content.WorldToLocal(panelPos);

            // --- The shop's marks ---

            /// <summary>A mark's words on a small note (the look of Tooltip's) by the hovered `cell`, placed by MarkNoteSpot once its size is known (null words: the note goes).</summary>
            void ShowTip(string words, Rect cell)
            {
                tip?.RemoveFromHierarchy();
                tip = null;
                if (words == null) return;
                // Sized by its words; `no-felt` keeps the paper pass from repainting its fill and ink.
                tip = new VisualElement { pickingMode = PickingMode.Ignore, name = "mark-words" };
                tip.style.backgroundColor = TipBg;
                tip.style.paddingLeft = tip.style.paddingRight = 10;
                tip.style.paddingTop = 4;
                tip.style.paddingBottom = 5;
                Ui.Round(tip, 8);
                Ui.Border(tip, 1.5f, new Color(Felt.Trim.r, Felt.Trim.g, Felt.Trim.b, 0.9f));
                tip.AddToClassList(FeltPass.Keep);
                var words_ = Ui.Text(null, 0, 0, words, 16, Felt.Ink);
                words_.style.position = Position.Relative;
                Fonts.Body(words_);
                tip.Add(words_);
                // Hidden until laid out, then put by its own size (above the cell, or below it when the tabs are in the way).
                Ui.Place(tip, cell.center.x, cell.yMin);
                tip.style.opacity = 0;
                var shown = tip;
                tip.RegisterCallback<GeometryChangedEvent>(_ =>
                {
                    if (shown != tip) return;
                    var size = new Vector2(shown.resolvedStyle.width, shown.resolvedStyle.height);
                    if (float.IsNaN(size.x) || float.IsNaN(size.y)) return;
                    var at = MarkNoteSpot(cell, size, W);
                    shown.style.left = at.x;
                    shown.style.top = at.y;
                    shown.style.opacity = 1;
                });
                Modal.Content.Add(tip);
            }

            /// <summary>The red mark of a piece that always asks before a right-click sale, centered on (x, y).</summary>
            static VisualElement AskMark(VisualElement parent, float x, float y) =>
                ItemUi.Paint(parent, x - 11, y - 11, 22, 22, g =>
                {
                    g.FillCircle(AskRed, 0, 0, 9.5f);
                    g.StrokeCircle(Design.Hex(0x2a2236), 1.5f, 0, 0, 9.5f);
                    g.FillRect(Color.white, -1.5f, -6, 3, 7.5f);
                    g.FillCircle(Color.white, 0, 4.6f, 1.9f);
                });

            /// <summary>A shop piece's mark centered on (x, y): a tick (worn), a bag (owned), a plus (empty slot), an up arrow (better).</summary>
            static VisualElement ShopMarkIcon(VisualElement parent, float x, float y, string mark) =>
                ItemUi.Paint(parent, x - 11, y - 11, 22, 22, g =>
                {
                    var fill = mark == Shop.Owned ? MarkOwned : mark == Shop.Empty ? Want : MarkGood;
                    g.FillCircle(fill, 0, 0, 9.5f);
                    g.StrokeCircle(Design.Hex(0x2a2236), 1.5f, 0, 0, 9.5f);
                    var w = Color.white;
                    switch (mark)
                    {
                        case Shop.Worn:
                            g.Line(w, 2.6f, -4.5f, 0.2f, -1.2f, 3.8f);
                            g.Line(w, 2.6f, -1.2f, 3.8f, 4.8f, -3.6f);
                            break;
                        case Shop.Owned:
                            g.FillCircle(w, 0, 2, 4.4f);
                            g.FillRect(w, -2, -5.2f, 4, 3.4f);
                            break;
                        case Shop.Empty:
                            g.FillRect(w, -5.5f, -1.5f, 11, 3);
                            g.FillRect(w, -1.5f, -5.5f, 3, 11);
                            break;
                        default:
                            g.FillTriangle(w, 0, -6.5f, -5.5f, 0.5f, 5.5f, 0.5f);
                            g.FillRect(w, -1.8f, 0, 3.6f, 6);
                            break;
                    }
                });

            string WornName(ItemDef def)
            {
                var worn = Shop.WornFor(player, def);
                return worn != null ? Items.GearDef(worn).Name : "";
            }

            /// <summary>Why a sale always asks, in a few words.</summary>
            string AskWords(string why, ItemDef def) => why switch
            {
                Shop.Sigil => "it has a Sigil",
                Shop.Better => $"better than your {WornName(def)}",
                Shop.Empty => "nothing worn there",
                _ => "a skill book",
            };

            /// <summary>A shop piece's mark, in a few words.</summary>
            string MarkWords(string mark, ItemDef def) => mark switch
            {
                Shop.Worn => "You wear one",
                Shop.Owned => "One is in your bag",
                Shop.Empty => "Nothing worn there",
                _ => $"Better than your {WornName(def)}",
            };

            /// <summary>Drag bag gear onto the hero side to equip it; drag equipped gear onto the grid to take it off.</summary>
            void StartDrag(VisualElement bg, Entry entry, Vector2 at)
            {
                dragging = true;
                dragBg = bg;
                ghost = ItemUi.DrawItemIcon(Modal.Content, at.x, at.y, GhostSize, entry.Def);
                ghost.style.opacity = 0.85f;
                bg.style.opacity = 0.4f;
                foreach (var t in equipSlots)
                    if (entry.Slot == null && Items.FitsSlot(entry.Def, t.slot)) Ui.Border(t.bg, 4, Color.white);
            }

            void CancelDragVisuals()
            {
                ghost?.RemoveFromHierarchy();
                ghost = null;
                if (dragBg != null) dragBg.style.opacity = 1;
                dragBg = null;
            }

            void EndDrag(Entry entry, Vector2 panelPos)
            {
                lastDragEnd = Now;
                CancelDragVisuals();
                var heroSide = Local(panelPos).x < 300;
                // Dropped on a slot it fits (a ring on the second ring slot, a weapon on the spare slot): there. Anywhere else on
                // the hero side: its usual slot. The weapon in hand dropped on the spare slot (or back) swaps the two.
                string target = null;
                foreach (var t in equipSlots)
                {
                    if (!t.bg.worldBound.Contains(panelPos)) continue;
                    target = t.slot;
                    break;
                }
                var swap = (entry.Slot == "weapon" && target == "spare") || (entry.Slot == "spare" && target == "weapon");
                // One hand dropped on the other changes hands.
                var hands = (entry.Slot == "weapon" && target == "offhand") || (entry.Slot == "offhand" && target == "weapon");
                if (entry.Slot == null && heroSide) Equip(entry, target, Local(panelPos));
                else if (swap) SwapWeapons();
                else if (hands) SwapHands();
                else if (entry.Slot != null && gridZone != null && gridZone.worldBound.Contains(panelPos)) Unequip(entry.Slot);
                else Render();
            }

            void Click(Entry entry)
            {
                var now = Now;
                var twice = lastClickKey == entry.Key && now - lastClickTime < 0.35f;
                lastClickKey = entry.Key;
                lastClickTime = now;
                selected = entry.Key;
                if (twice && mode == "bag")
                {
                    Primary(entry);
                    return;
                }
                Render();
            }

            /// <summary>Double-click action in the bag: equip, unequip or use.</summary>
            void Primary(Entry entry)
            {
                if (entry.IsGear)
                {
                    if (entry.Slot != null) Unequip(entry.Slot);
                    else Equip(entry);
                }
                else if (entry.Kind == EntryKind.Stack && entry.Def.Type == "consumable") Use(entry.Def);
                else if (entry.Kind == EntryKind.Stack && entry.Def.Type == "scroll") onRecall?.Invoke();
                else if (entry.Kind == EntryKind.Stack && entry.Def.Type == "book") Read(entry.Def);
                else Render();
            }

            // --- Actions ---

            void Changed()
            {
                onChange?.Invoke();
                Render();
            }

            /// <summary>Pay and roll the line again: the new value replaces the old, unless an Anchor Stone undoes a worse roll.</summary>
            void StartRework(Gear piece, string key)
            {
                PlayLog.Cause("rework");
                var res = Rework.Run(player, piece, key, rng);
                if (res == null) return;
                var (before, after) = res.Value;
                Sfx.Play(after > before ? "levelup" : "coin");
                Changed();
                var line = $"{ItemUi.RollLabel(key)}: {N(before)}% → {N(after)}%";
                if (!Rework.CanAnchor(player, before, after))
                {
                    Ui.Toast(line, after >= before ? Palette.TextGood : Palette.TextBad);
                    return;
                }
                // A worse roll and an Anchor Stone in the pouch: keep the new value (closing does that too) or undo it.
                var ask = new UiModal(460, 290, "Rework", () => { }, log: "rework_undo");
                var c = ask.Content;
                Ui.Text(c, 230, 100, line, 26, Palette.TextBad, true, 0.5f, 0.5f);
                Ui.Text(c, 230, 140, $"Anchor Stones: {player.CountItem(Rework.AnchorStone)}", 16, Palette.TextDim, false, 0.5f, 0.5f);
                // Keeping is what closing does too, so it is the keys' default; Undo spends a stone and stays the mouse's.
                UiKeys.Confirm(new UiButton(c, 125, 215, $"Keep {N(after)}%", () => ask.Close(), 190, 60, 20));
                new UiButton(c, 335, 215, $"Undo: {N(before)}%", () =>
                {
                    Rework.Anchor(player, piece, key, before);
                    Sfx.Play("levelup");
                    ask.Close();
                    Changed();
                }, 190, 60, 20, "1 Anchor Stone");
            }

            /// <summary>`from`: where the item was let go (a drag), else its grid cell.</summary>
            void Equip(Entry entry, string slot = null, Vector2? from = null)
            {
                var start = from ?? (cells.TryGetValue(entry.Key, out var cell) ? cell.at : (Vector2?)null);
                var before = Numbers();
                statsBefore = StatLines();
                if (!player.Equip(entry.Gear.Uid, slot))
                {
                    statsBefore = null;
                    Render();
                    return;
                }
                Sfx.Menu("equip");
                selected = entry.Gear.Uid;
                Changed();
                var landed = HeroSlots.FirstOrDefault(sl => Worn(sl)?.Uid == entry.Gear.Uid);
                if (landed != null && slotViews.TryGetValue(landed, out var view))
                {
                    Fly(entry.Def, start, EqPos[landed], view, EqSize);
                    HeroHop();
                }
                StatFloats(before);
            }

            /// <summary>The spare weapon into the hand and the old one to the spare slot (either may be empty).</summary>
            void SwapWeapons()
            {
                var before = Numbers();
                statsBefore = StatLines();
                if (!player.SwapWeapons())
                {
                    statsBefore = null;
                    Render();
                    return;
                }
                Sfx.Menu("equip");
                Changed();
                foreach (var sl in new[] { "weapon", "spare" })
                    if (slotViews.TryGetValue(sl, out var view)) Land(view, EqPos[sl], EqSize);
                HeroHop();
                StatFloats(before);
            }

            /// <summary>The main-hand weapon to the off hand and the other one back.</summary>
            void SwapHands()
            {
                var before = Numbers();
                statsBefore = StatLines();
                if (!player.SwapHands())
                {
                    statsBefore = null;
                    Sfx.Menu("denied");
                    Ui.Toast("That weapon needs both hands", Palette.TextBad);
                    Render();
                    return;
                }
                Sfx.Menu("equip");
                Changed();
                foreach (var sl in new[] { "weapon", "offhand" })
                    if (slotViews.TryGetValue(sl, out var view)) Land(view, EqPos[sl], EqSize);
                HeroHop();
                StatFloats(before);
            }

            void Unequip(string slot)
            {
                var gear = Worn(slot);
                var before = Numbers();
                statsBefore = StatLines();
                if (!player.Unequip(slot))
                {
                    statsBefore = null;
                    Sfx.Menu("denied");
                    Ui.Toast("Your bag is full", Palette.TextBad);
                    return;
                }
                Sfx.Menu("equip");
                Changed();
                // Back into the bag: it flies from the slot to its cell (when that cell is on this page).
                if (gear != null && cells.TryGetValue(gear.Uid, out var cell)) Fly(Items.GearDef(gear), EqPos[slot], cell.at, cell.view, Cell);
                StatFloats(before);
            }

            // --- Equip feedback ---

            /// <summary>An item's icon flies from `from` to `to` in an arc; the place it lands in stays empty until then.</summary>
            void Fly(ItemDef def, Vector2? from, Vector2 to, VisualElement landing, float landSize)
            {
                if (from == null || (from.Value - to).sqrMagnitude < 4)
                {
                    Land(landing, to, landSize);
                    return;
                }
                var a = from.Value;
                landing.style.opacity = 0;
                const float size = 64;
                var flyer = ItemUi.DrawItemIcon(Modal.Content, a.x, a.y, size, def);
                flyer.style.transformOrigin = new TransformOrigin(Length.Percent(50), Length.Percent(50));
                var lift = Mathf.Min(90, 30 + Vector2.Distance(a, to) * 0.18f);
                var end = landSize * 0.75f / size;
                Sfx.Menu("whoosh");
                Anim.Float(0, 1, 0.3f, t =>
                {
                    var p = Vector2.LerpUnclamped(a, to, t) + Vector2.down * Mathf.Sin(t * Mathf.PI) * lift;
                    flyer.style.left = p.x - size / 2;
                    flyer.style.top = p.y - size / 2;
                    var s = Mathf.Lerp(1.1f, end, t);
                    flyer.style.scale = new Scale(new Vector3(s, s, 1));
                    flyer.style.rotate = new Rotate(Mathf.Sin(t * Mathf.PI) * -14);
                }, Ease.CubicInOut).OnComplete(() =>
                {
                    flyer.RemoveFromHierarchy();
                    Land(landing, to, landSize);
                });
            }

            /// <summary>An item arriving in its place: the slot pops and a gold ring bursts from it.</summary>
            void Land(VisualElement view, Vector2 at, float size)
            {
                view.style.opacity = 1;
                Anim.Float(1.3f, 1, 0.32f, s => view.style.scale = new Scale(new Vector3(s, s, 1)), Ease.BackOut);
                UiMotion.Ring(Modal.Content, at.x, at.y, size * 0.75f, Palette.TextGold, 3, 0.4f);
            }

            /// <summary>The hero in the panel hops a little in the new gear.</summary>
            void HeroHop()
            {
                var hero = heroView;
                if (hero == null) return;
                Anim.Float(0, 1, 0.34f, t => hero.style.translate = new Translate(0, -16 * Mathf.Sin(t * Mathf.PI)), Ease.Linear, 0.18f);
                UiMotion.Ring(Modal.Content, 150, 340, 70, Palette.TextGold, 3, 0.45f, 0.3f);
            }

            /// <summary>What an equip changes, in the numbers a player compares.</summary>
            Dictionary<string, double> Numbers()
            {
                var r = player.AttackRange;
                return new Dictionary<string, double>
                {
                    ["Attack"] = r != null && r.Length > 1 ? Math.Round((r[0] + r[1]) / 2) : 0,
                    ["Defense"] = Math.Round(player.DefenseFor("melee") + player.DefenseFor("pierce") + player.DefenseFor("magic")),
                    ["Max HP"] = player.MaxHp,
                    ["Max MP"] = BlockMode.Fights ? 0 : player.MaxMp,
                    ["Crit %"] = Math.Round(player.CritChance * 1000) / 10,
                };
            }

            /// <summary>"+4 Attack", "-2 Defense": the changes float up from the hero, green up, red down.</summary>
            void StatFloats(Dictionary<string, double> before)
            {
                var after = Numbers();
                var changes = after.Where(kv => Math.Abs(kv.Value - before[kv.Key]) > 0.001).Take(4).ToList();
                for (int i = 0; i < changes.Count; i++)
                {
                    var d = changes[i].Value - before[changes[i].Key];
                    var text = $"{(d > 0 ? "+" : "")}{N(Math.Round(d * 10) / 10)} {changes[i].Key}";
                    // From the hero's chest, under the spare-weapon slot.
                    var y = 200 + i * 26f;
                    var l = Ui.Text(Modal.Content, 150, y, text, 20, d > 0 ? Palette.TextGood : Palette.TextBad, true, 0.5f, 0.5f, stroke: true);
                    l.style.opacity = 0;
                    Anim.Float(0, 1, 1.3f, t =>
                    {
                        l.style.top = y - 40 * t;
                        l.style.opacity = t < 0.15f ? t / 0.15f : t > 0.7f ? (1 - t) / 0.3f : 1;
                    }, Ease.QuadOut, 0.25f + i * 0.12f).OnComplete(l.RemoveFromHierarchy);
                }
            }

            void Use(ItemDef def)
            {
                hpBefore = player.Hp;
                mpBefore = player.Mp;
                var r = player.UseConsumable(def.Id);
                if (r == null) hpBefore = mpBefore = null;
                if (r != null)
                {
                    PlayLog.Drink(def.Id, "bag", r.Value.hp, r.Value.mp);
                    Sfx.Play("heal");
                    Ui.Toast(ItemUi.RestoreText(r.Value.hp, r.Value.mp), Palette.TextGood);
                }
                else Ui.Toast("Already full", Palette.TextDim);
                Changed();
            }

            /// <summary>Learn a skill book's skill (the book is used up; the skill goes into a free battle slot).</summary>
            void Read(ItemDef def)
            {
                var skill = Books.BookSkill(def);
                var result = Books.ReadBook(player, def.Id);
                if (result == "ok")
                {
                    Sfx.Play("levelup");
                    Ui.Toast($"Learned {skill.Name}!", Palette.TextMagic);
                    BlockChoicePanel.SayIfBlock(player, skill);
                    if (Player.IsLevelBook(def.Id)) PlayLog.BookRead(skill.Id, "bag");
                }
                else
                {
                    Sfx.Menu("denied");
                    Ui.Toast(result switch
                    {
                        "class" => "Another class's book",
                        "level" => $"Needs level {Books.ReadLevelOf(skill)}",
                        _ => "You know this already",
                    }, Palette.TextBad);
                }
                Changed();
            }

            void Buy(ItemDef def)
            {
                PlayLog.Cause("shop_buy");
                var result = player.Buy(def.Id);
                if (result == "ok")
                {
                    Sfx.Menu("coin");
                    Ui.Toast($"Bought {def.Name}", Palette.TextGood);
                }
                else
                {
                    Sfx.Menu("denied");
                    Ui.Toast(result == "gold" ? "Not enough gold" : "Your bag is full", Palette.TextBad);
                }
                Changed();
            }

            /// <summary>The card's Sell button: one piece (one of a stack) at once, as before.</summary>
            void Sell(Entry entry) => DoSell(entry, 1, "card");

            /// <summary>Sell `qty` (gear: the piece) and keep it on the Sold tab for buying back. `via` is for the play log.</summary>
            void DoSell(Entry entry, int qty, string via)
            {
                PlayLog.Cause("shop_sell");
                var gold = entry.IsGear ? sold.SellGear(player, entry.Gear.Uid) : entry.Kind == EntryKind.Stack ? sold.SellItem(player, entry.Def.Id, qty) : 0;
                if (gold <= 0) return;
                var count = entry.IsGear ? 1 : (int)Math.Round(gold / Math.Max(1, Items.SellValue(entry.Def)));
                PlayLog.ShopSell(entry.Def.Id, count, gold, via);
                Sfx.Menu("coin");
                Ui.Toast($"Sold {entry.Def.Name}{(count > 1 ? $" x{count}" : "")} for {N(gold)} g", Palette.TextGold);
                Changed();
            }

            /// <summary>What selling `qty` of this entry fetches.</summary>
            static double SaleValue(Entry entry, int qty) => entry.IsGear ? Items.SellValue(entry.Def, entry.Gear) : Items.SellValue(entry.Def) * qty;

            /// <summary>
            /// A right click on the Sell tab: a stack sells one (Shift: the whole stack). The first time a sheet asks, until
            /// "Don't ask again" is ticked (Saves.SellAsk); pieces that matter always ask (Shop.AlwaysAsk). Locked pieces and
            /// level books are never sold.
            /// </summary>
            void RightSell(Entry entry, bool shift)
            {
                if (entry.IsGear && entry.Gear.Locked == true || Player.IsLevelBook(entry.Def.Id))
                {
                    Sfx.Menu("denied");
                    Ui.Toast(entry.IsGear ? "Locked: unlock it to sell it" : "Read it: it can't be sold", Palette.TextBad);
                    Render();
                    return;
                }
                var qty = entry.Kind == EntryKind.Stack && shift ? Math.Max(1, entry.Qty) : 1;
                var why = Shop.AlwaysAsk(player, entry.Def, entry.IsGear ? entry.Gear : null);
                if (why == null && !Saves.SellAsk)
                {
                    DoSell(entry, qty, "right");
                    return;
                }
                AskSell(entry, qty, why);
            }

            /// <summary>
            /// The small sheet before a right-click sale: "Sell X for N g?", Sell and Cancel. A piece that always asks says why
            /// (with its red mark); any other carries the "Don't ask again" tick.
            /// </summary>
            void AskSell(Entry entry, int qty, string why)
            {
                Render();
                var gold = SaleValue(entry, qty);
                var ask = new UiModal(500, 320, "Sell", () => { }, log: "shop_sell_ask");
                var c = ask.Content;
                var name = ItemUi.ItemName(entry.Def, entry.IsGear ? entry.Gear : null) + (qty > 1 ? $" x{qty}" : "");
                ItemUi.Icon(c, 70, 128, 64, entry.Def, entry.IsGear ? entry.Gear : null);
                Ui.Text(c, 118, 128, $"Sell {name} for {N(gold)} g?", 20, Palette.Text, true, 0, 0.5f, wrap: 350);
                var dontAsk = false;
                if (why != null)
                {
                    AskMark(c, 52, 194);
                    Ui.Text(c, 70, 194, "Always asks: " + AskWords(why, entry.Def), 16, AskRed, true, 0, 0.5f);
                }
                else
                {
                    // The tick: a box and its words, both clickable.
                    var row = new VisualElement { name = "dont-ask" };
                    Ui.Place(row, 40, 180);
                    Ui.Size(row, 260, 30);
                    c.Add(row);
                    var box = Ui.Rect(row, 0, 3, 24, 24, Color.white, 4, 2, Design.Hex(0x6b5a2e));
                    var check = ItemUi.Paint(box, 0, 0, 24, 24, g =>
                    {
                        g.Line(Design.Hex(0x3f7a3a), 3, -6, 0, -2, 5);
                        g.Line(Design.Hex(0x3f7a3a), 3, -2, 5, 7, -6);
                    });
                    check.style.display = DisplayStyle.None;
                    Ui.Text(row, 34, 15, "Don't ask again", 17, Palette.Text, false, 0, 0.5f);
                    row.RegisterCallback<PointerDownEvent>(e =>
                    {
                        if (e.button != 0) return;
                        e.StopPropagation();
                        dontAsk = !dontAsk;
                        check.style.display = dontAsk ? DisplayStyle.Flex : DisplayStyle.None;
                        Sfx.Menu("click");
                    });
                }
                var sell = new UiButton(c, 150, 268, "Sell", () =>
                {
                    if (dontAsk)
                    {
                        Saves.SellAsk = false;
                        Saves.SaveSettings();
                    }
                    ask.Close();
                    DoSell(entry, qty, "asked");
                }, 170, 56, 20);
                var cancel = new UiButton(c, 350, 268, "Cancel", () => ask.Close(), 170, 56, 20);
                // Keys: Esc cancels. E / Space / Enter sell, but a piece that always asks (the red mark) takes them as
                // Cancel: selling it needs the mouse.
                if (why == null)
                {
                    UiKeys.Confirm(sell);
                    UiKeys.Cancel(cancel);
                }
                else
                {
                    UiKeys.Confirm(cancel);
                    UiKeys.Cancel(cancel, false);
                }
            }

            /// <summary>A piece sold this visit back into the bag for the gold it fetched.</summary>
            void BuyBack(Entry entry)
            {
                var piece = entry.Sold;
                var result = sold.BuyBack(player, piece);
                if (result == "ok")
                {
                    PlayLog.BuyBack(piece.ItemId, piece.Qty, piece.Gold);
                    Sfx.Menu("coin");
                    Ui.Toast($"Bought back {entry.Def.Name}{(piece.Qty > 1 ? $" x{piece.Qty}" : "")}", Palette.TextGood);
                    selected = null;
                }
                else
                {
                    Sfx.Menu("denied");
                    Ui.Toast(result == "gold" ? "Not enough gold" : "Your bag is full", Palette.TextBad);
                }
                Changed();
            }

            // --- Item card ---

            void ShowCard(Entry entry)
            {
                if (card == null || card.parent == null) return;
                card.Clear();
                var gear = entry != null && entry.IsGear ? entry.Gear : null;
                var info = entry != null ? ItemUi.GradeInfo(entry.Def, gear) : null;
                var border = info != null && (info.Sigil != null || info.Tier != "standard") ? info.Frame : Palette.PanelBorder;
                Ui.Rect(card, 0, 0, CardW, CardH, CardBg, 12, info?.Sigil != null ? 3 : 2, border);
                if (entry == null || info == null)
                {
                    var hint = mode == "bag" ? "Hover or tap an item.\n\nDouble-click or drag gear\nonto the hero to equip it.\nRight-click to use or read."
                        : mode == "sell" ? "Hover or tap an item.\n\nRight-click to sell.\nShift + right-click: a whole stack."
                        : mode == "sold" ? "Hover or tap an item.\n\nRight-click to buy it back." : "Hover or tap an item.";
                    Ui.Text(card, CardW / 2, CardH / 2, hint, 18, Palette.TextDim, ax: 0.5f, ay: 0.5f, align: TextAnchor.MiddleCenter);
                    return;
                }

                const float left = 20;
                ItemUi.Icon(card, left + 38, 56, 76, entry.Def, gear);

                // Everything below the icon flows down; heights are only known after layout.
                var body = new VisualElement { pickingMode = PickingMode.Ignore };
                Ui.Place(body, 0, 0);
                body.style.width = CardW;
                body.style.paddingTop = 18;
                body.style.paddingLeft = left;
                body.style.paddingRight = left;
                card.Add(body);

                // Header: name, Sigil, kind and grade beside the icon; the lines start below whichever is lower.
                var header = Flow(body);
                header.style.flexDirection = FlexDirection.Row;
                header.style.alignItems = Align.FlexStart;
                var iconSpace = Flow(header);
                Ui.Size(iconSpace, 92, 76);
                iconSpace.style.marginBottom = 18;
                var head = Flow(header);
                // The header's lines wrap inside the card: what is left of its width beside the icon.
                const float headW = CardW - 2 * left - 92;
                head.style.width = headW;
                head.style.marginBottom = 10;
                FlowText(head, ItemUi.ItemName(entry.Def, gear), 22, info.NameColor, true, headW).style.marginBottom = 2;
                if (info.Sigil != null) FlowText(head, ItemUi.SigilLabel(info.Sigil), 17, ItemUi.SigilColors[info.Sigil].TextColor, true, headW).style.marginBottom = 2;
                // A named find carries its mark once, under the name.
                if (ItemUi.IsNamed(entry.Def)) FlowText(head, ItemUi.OneOfAKind, 17, Palette.TextGold, true, headW).style.marginBottom = 2;
                var kind = entry.Def.IsGear ? Items.KindLabel(entry.Def) : NonGearKind.TryGetValue(entry.Def.Type, out var k) ? k : entry.Def.Type;
                // Gear shows its tier, which also sets how many modifier lines it can carry.
                var tiered = entry.Def.IsGear ? $"Tier {entry.Def.Tier} {kind}" : kind;
                var wornText = entry.IsGear && entry.Slot != null ? (entry.Slot == "spare" ? " · Spare" : entry.Slot == "offhand" ? " · Off hand" : entry.Slot == "weapon" ? " · Main hand" : " · Equipped") : "";
                var sub = entry.IsGear ? $"{tiered} · {ItemUi.GradeLabel(info)}{wornText}" : entry.Kind == EntryKind.Stack ? $"{kind} · x{entry.Qty}" : tiered;
                FlowText(head, sub, 15, Palette.TextDim, false, headW);

                Label Line(string text, Color color, float size = 16)
                {
                    var t = FlowText(body, text, size, color, false, CardW - 40);
                    t.style.marginBottom = 4;
                    return t;
                }

                var traits = entry.IsGear ? (GearTraits)entry.Gear : new GearTraits();
                foreach (var l in ItemUi.ItemLines(entry.Def, traits)) Line(l, Palette.Text);
                // A weapon's special puts its status on the enemy through the same rules as a skill's, so the hero's bonuses change it
                // (the card's own numbers don't say turns or ticks): said for a weapon he could swing (the hand or the bag, not the off hand or the spare).
                if (entry.IsGear && entry.Def.IsWeapon && entry.Def.Proc != null && (entry.Slot == null || entry.Slot == "weapon"))
                {
                    var procNotes = SkillUi.ProcNotes(player, entry.Def.Proc);
                    if (procNotes.Count > 0) Line("Bonus: " + string.Join(", ", procNotes), Palette.TextMagic, 15);
                }
                // A skill book says whether you can read it now.
                if (Books.BookSkill(entry.Def) is SkillDef bookSkill)
                {
                    var check = Books.CanRead(player, bookSkill);
                    if (check == "ok") Line("You can read it now.", Palette.TextGood);
                    else Line(check switch
                    {
                        "level" => $"Needs level {Books.ReadLevelOf(bookSkill)} (you are {player.Level}).",
                        "known" => "You know this skill already: sell it.",
                        _ => "Another class's book: sell it.",
                    }, Palette.TextBad);
                }

                if (entry.Def.IsGear)
                {
                    Row(body, 6);
                    foreach (var r in ItemUi.RollLines(entry.Def, traits.Rolls, traits.Sigil))
                    {
                        var row = Row(body, 24);
                        Ui.Text(row, 0, 0, r.Label, 15, Palette.TextDim);
                        Ui.Text(row, 118, 0, r.Effect, 15, null, true);
                        Ui.Rect(row, 178, 5, 100, 8, BarBg);
                        if (r.Quality > 0) Ui.Rect(row, 178, 5, (float)Math.Min(100, r.Quality), 8, ItemUi.QualityColor(r.Quality));
                        Ui.Text(row, CardW - 40, 0, $"{N(r.Quality)}%", 15, Palette.TextDim, ax: 1);
                    }
                    // The shop counter's rework: a button per line it can roll again.
                    if (mode == "rework" && entry.IsGear)
                    {
                        var piece = entry.Gear;
                        var price = Rework.Price(piece);
                        foreach (var key in Rework.ReworkLines(piece))
                        {
                            var row = Row(body, 36);
                            new UiButton(row, 159, 15, $"Rework {ItemUi.RollLabel(key)}: {N(price)} g", () => StartRework(piece, key), 318, 30, 15)
                                .SetEnabled(player.Gold >= price);
                        }
                        Line($"Anchor Stones: {player.CountItem(Rework.AnchorStone)} (undo a bad roll)", Palette.TextDim, 15);
                    }
                    // Mods: the blue lines.
                    foreach (var m in ItemUi.ModLines(traits))
                    {
                        var row = Row(body, 24);
                        Ui.Text(row, 0, 0, m.Text, 15, ItemUi.ModColor, true);
                        Ui.Rect(row, 178, 5, 100, 8, BarBg);
                        if (m.Quality > 0) Ui.Rect(row, 178, 5, (float)Math.Min(100, m.Quality), 8, ItemUi.ModBarColor);
                        Ui.Text(row, CardW - 40, 0, $"{N(m.Quality)}%", 15, Palette.TextDim, ax: 1);
                    }
                }

                Row(body, 6);
                // Potions and materials already show their description as their item line.
                if (entry.Def.Type != "consumable" && entry.Def.Type != "material") Line(entry.Def.Description ?? "", Palette.TextDim, 15);
                if (entry.IsGear && entry.Slot == "spare")
                    Line("Spare weapon: its lines count once it is in your hand. Swap in battle (costs your turn) or here.", Palette.TextMagic, 15);
                // The two hands: what a weapon does in each (every rule is on the card).
                if (entry.Def.IsWeapon)
                {
                    var off = N(JsMath.Round(Db.B.Hands.OffhandDamage * 100));
                    var both = N(JsMath.Round((Db.B.Hands.TwoHandedDamage - 1) * 100));
                    if (entry.IsGear && entry.Slot == "offhand" && player.OffhandIdle)
                        Line("Off hand: waits while a two-handed weapon is in the main hand.", Palette.TextBad, 15);
                    else if (Items.TwoHanded(entry.Def)) Line($"Two-handed: hits {both}% harder, and the off hand stays empty.", Palette.TextMagic, 15);
                    else Line($"In the off hand: adds {off}% of its damage; its stats and added lines count, its special and element don't.", Palette.TextMagic, 15);
                }

                // The item's set: pieces (worn ones ticked) and bonuses (active ones lit).
                var set = entry.Def.IsGear ? ItemUi.SetCard(entry.Def.Id, player.Data.Equipment) : null;
                if (set != null)
                {
                    Row(body, 4);
                    Line(set.Title, Palette.TextGold, 15);
                    foreach (var l in set.Lines) Line(l.Text, l.On ? Palette.TextGood : Palette.TextDim, 15);
                }

                // Compare with what is worn in the slot it would go to, for gear that isn't worn.
                if (entry.Kind != EntryKind.Stack && entry.Def.IsGear && !(entry.IsGear && entry.Slot != null))
                {
                    var slot = player.SlotFor(entry.Def);
                    var worn = Worn(slot);
                    var wornDef = worn != null ? Items.GearDef(worn) : null;
                    double StatBonus(string t) => Math.Floor(player.StatForType(t) * Db.B.StatDamageScale);
                    var piece = entry.IsGear ? entry.Gear : new Gear { Uid = "", ItemId = entry.Def.Id, Rolls = new Dictionary<string, double>() };
                    var diff = ItemUi.CompareGear(entry.Def, traits, wornDef, worn, StatBonus);
                    // A named piece's boon (or the one it would lose) is part of the difference, so "Same as equipped" stays true.
                    diff.InsertRange(0, ItemUi.BoonCompareLines(entry.Def, traits, wornDef, worn));
                    diff.AddRange(ItemUi.SetCompareLines(player.Data.Equipment, slot, piece));
                    Row(body, 6);
                    Line(worn != null ? $"Compared to your {wornDef.Name}:" : "Nothing equipped in that slot.", Palette.TextGold, 15);
                    var shown = diff.Take(6).ToList();
                    if (worn != null && shown.Count == 0) Line("Same as equipped.", Palette.TextDim, 15);
                    var labels = shown.Select(d => Line(d.Text, ItemUi.ToneColor(d.Tone), 15)).ToList();
                    // As many lines as fit above the price (about 20 px each), at least one.
                    if (labels.Count > 1)
                    {
                        labels[0].RegisterCallback<GeometryChangedEvent>(_ =>
                        {
                            var y0 = labels[0].layout.y;
                            if (float.IsNaN(y0)) return;
                            var room = Math.Max(1, (int)Math.Floor((CardH - PriceY - 8 - y0) / 20));
                            for (int i = room; i < labels.Count; i++)
                                if (labels[i].resolvedStyle.display != DisplayStyle.None) labels[i].style.display = DisplayStyle.None;
                        });
                    }
                }

                // Value and buttons.
                // A level book is never sold, so it shows no price.
                var valueText = entry.Kind == EntryKind.Stock
                    ? $"Price {N(entry.Def.Price)} g"
                    : entry.Sold != null ? $"Sold for {N(entry.Sold.Gold)} g"
                    : Player.IsLevelBook(entry.Def?.Id) ? null
                    : $"Sells for {N(entry.IsGear ? Items.SellValue(entry.Def, entry.Gear) : Items.SellValue(entry.Def))} g";
                if (valueText != null) Ui.Text(card, left, CardH - PriceY, valueText, 16, Palette.TextGold);

                var buttons = new List<CardButton>();
                void Add(string label, Action run, bool enabled = true) => buttons.Add(new CardButton { Label = label, Run = run, Enabled = enabled });
                if (mode == "bag")
                {
                    if (entry.IsGear)
                    {
                        if (entry.Slot != null) Add("Unequip", () => Unequip(entry.Slot));
                        else Add("Equip", () => Equip(entry));
                        // Weapons: a one-handed one into the off hand; carry one as the spare, or swap the hand and the spare.
                        if (entry.Def.IsWeapon && entry.Slot == null && !Items.TwoHanded(entry.Def)) Add("Off hand", () => Equip(entry, "offhand"));
                        var spareOpen = HeroSlots.Contains("spare");
                        if (spareOpen && entry.Def.IsWeapon && entry.Slot == null) Add("As spare", () => Equip(entry, "spare"));
                        if (spareOpen && (entry.Slot == "spare" || (entry.Slot == "weapon" && Worn("spare") != null))) Add("Swap", SwapWeapons);
                    }
                    else if (entry.Kind == EntryKind.Stack && entry.Def.Type == "consumable")
                    {
                        var def = entry.Def;
                        Add("Use", () => Use(def));
                    }
                    else if (entry.Kind == EntryKind.Stack && entry.Def.Type == "scroll" && onRecall != null)
                    {
                        Add("Read", () => onRecall());
                    }
                    else if (entry.Kind == EntryKind.Stack && entry.Def.Type == "book")
                    {
                        var def = entry.Def;
                        Add("Read", () => Read(def));
                    }
                }
                else if (mode == "buy" && entry.Kind == EntryKind.Stock)
                {
                    Add($"Buy {N(entry.Def.Price)} g", () => Buy(entry.Def), player.Gold >= entry.Def.Price);
                }
                else if (mode == "sold" && entry.Sold != null)
                {
                    Add($"Buy back {N(entry.Sold.Gold)} g", () => BuyBack(entry), player.Gold >= entry.Sold.Gold);
                }
                else if (mode == "sell" && entry.Kind != EntryKind.Stock)
                {
                    var locked = entry.IsGear && entry.Gear.Locked == true || Player.IsLevelBook(entry.Def?.Id);
                    Add(locked ? "Locked" : "Sell", () => Sell(entry), !locked);
                }
                if (entry.IsGear && entry.Sold == null)
                {
                    Add(entry.Gear.Locked == true ? "Unlock" : "Lock", () =>
                    {
                        player.ToggleLock(entry.Gear.Uid);
                        Sfx.Menu("click");
                        Changed();
                    });
                }
                var bw = buttons.Count > 2 ? 104f : 150f;
                var gap = buttons.Count > 2 ? 8f : 12f;
                var font = 18f;
                // Four buttons (a weapon in the bag: Equip, Off hand, As spare, Lock) share the card's width inside its edges.
                if (buttons.Count > 3)
                {
                    gap = 6;
                    bw = (CardW - 2 * 12 - (buttons.Count - 1) * gap) / buttons.Count;
                    font = 16;
                }
                // The main button answers to E / Space / Enter while the card shows the picked cell (not a hovered one, not a
                // worn piece: its first button is Unequip); a sale that always asks (the red mark) stays the mouse's.
                var keyed = CardKey(buttons.Select(b => b.Label).ToList(), entries.Contains(entry) && entry.Key == selected,
                    mode == "sell" && entry.Kind != EntryKind.Stock && Shop.AlwaysAsk(player, entry.Def, entry.IsGear ? entry.Gear : null) != null);
                for (int i = 0; i < buttons.Count; i++)
                {
                    var b = buttons[i];
                    var x = CardW / 2 + (i - (buttons.Count - 1) / 2f) * (bw + gap);
                    var made = new UiButton(card, x, CardH - 40, b.Label, b.Run, bw, 48, font).SetEnabled(b.Enabled);
                    if (i == keyed) UiKeys.Confirm(made);
                }
            }
        }
    }
}
