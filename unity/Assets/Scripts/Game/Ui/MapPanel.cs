using System;
using System.Collections.Generic;
using System.Linq;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// The map (M or the Map button), a port of src/ui/mapPanel.ts: one area at a time. Each page shows its area's own
    /// picture (`bg_map_<area>`, a paper-cut panorama from scripts/redo_art.py) framed in the paper; the rooms sit on it
    /// as round badges, a visited room showing a cut of its own background, joined by stitched thread. Rooms next to
    /// visited ones show as "?". Arrows lead to other pages.
    /// </summary>
    public static class MapPanel
    {
        const float W = 1180;
        const float H = 640;
        /// <summary>Where the node graph is drawn inside the panel.</summary>
        static readonly Rect Area = new Rect(50, 130, W - 100, H - 260);
        /// <summary>The page's picture, framed in the paper behind the rooms.</summary>
        static readonly Rect ArtRect = new Rect(36, 124, W - 72, 408);
        /// <summary>The picture is dimmed a little so the rooms, thread and names stand out on it.</summary>
        static readonly Color ArtTint = new Color(0.8f, 0.8f, 0.84f);
        static readonly Color NameBack = new Color(0.08f, 0.1f, 0.16f, 0.82f);
        const float NodeR = 30;
        static readonly Color GoldLine = Design.Hex(0xf1c40f);
        static readonly Color Dim = Design.Hex(0x6f6578);
        static readonly Color Road = Design.Hex(0x8a6d3b);
        static readonly Color Blocked = Design.Hex(0x7a3b33);
        static readonly Color HereGreen = Design.Hex(0x7dff9a);
        static readonly Color HereText = Design.Css("#b8ffcb");
        static readonly Color VisitedFill = Design.Hex(0x3b3350);
        static readonly Color UnknownFill = Design.Hex(0x15111c);

        /// <summary>Remembered while the game runs: the page you looked at last, if it's not the one you stand on.</summary>
        static string lastPage;

        /// <summary>Same as `OpenMap`.</summary>
        public static UiModal Open(Player player, string here, Action onRecall) => OpenMap(player, here, onRecall);

        /// <summary>
        /// The map for one goal (a hunt from the guild board, a row of the room's tracker): on the page that holds it, the rest
        /// dimmed, a pin on it and a dotted line from "you are here". `onBack` (the guild board) adds a "Back to the board" button.
        /// </summary>
        public static UiModal OpenGoal(Player player, string here, MapGoal goal, Action onBack = null) => OpenMap(player, here, null, goal, onBack);

        /// <summary>
        /// Opens the map on the page of the room `here` (or the page looked at last). `onRecall` reads a Recall Scroll;
        /// the map closes first. With `focus`, the map is that goal's (see OpenGoal).
        /// </summary>
        public static UiModal OpenMap(Player player, string here, Action onRecall, MapGoal focus = null, Action onBack = null)
        {
            var areas = WorldMap.KnownAreas(player, here);
            var way = focus != null ? WorldMap.FindWay(player, here, focus) : null;
            var page = focus != null ? way?.Page ?? WorldMap.AreaOf(here).Id : areas.Any(a => a.Id == lastPage) ? lastPage : WorldMap.AreaOf(here).Id;
            var modal = new UiModal(W, H, "Map", () => { }, log: focus != null ? "map_goal" : "map");
            // Looping tweens (markers, pulses) end with the page they belong to.
            var anims = new List<Anim.Handle>();
            PanelKit.StopOnClose(modal, anims);

            void Turn(string areaId)
            {
                page = areaId;
                if (focus == null) lastPage = page;
                Sfx.Menu("page");
                Render();
            }

            void Render()
            {
                var c = modal.Content;
                PanelKit.StopAll(anims);
                c.Clear();
                DrawPage(c, player, page, here, focus, way, anims, areas, Turn);
                Legend(c, focus != null);
                if (focus != null)
                {
                    Ui.Text(c, 50, H - 45, WorldMap.WayLine(way, focus), 19, Palette.TextGold, true, ay: 0.5f, wrap: onBack != null ? 760 : 1080);
                    if (onBack != null) new UiButton(c, W - 190, H - 45, "Back to the board", () => modal.Close(onBack), 300, 48, 17);
                }
                else RecallRow(c, player, here, () => modal.Close(onRecall));
            }

            Render();
            return modal;
        }

        /// <summary>
        /// A small copy of a goal's map for a hover (the guild board's rows): the page's picture with its rooms, the pin and the
        /// way, `width` px wide, its top-left at (x, y) in `parent`, with the page's name above. Its tweens go into `anims`.
        /// `dim`: the rooms off the way fade as on the big map (false: every room stays as lit, only the pin and the way show,
        /// so the guild board's map doesn't flicker between rows). `findWay`: false marks the goal's rooms on the page where
        /// you stand with no way or pin (the board's own hunts, several at once).
        /// </summary>
        public static VisualElement Preview(VisualElement parent, float x, float y, float width, Player player, string here, MapGoal goal, List<Anim.Handle> anims,
            bool dim = true, bool findWay = true)
        {
            var way = findWay ? WorldMap.FindWay(player, here, goal) : null;
            var page = way?.Page ?? WorldMap.AreaOf(here).Id;
            var s = width / ArtRect.width;
            const float head = 30;
            var box = new VisualElement { pickingMode = PickingMode.Ignore, name = "map-preview" };
            Ui.Place(box, x, y);
            Ui.Size(box, width + 12, ArtRect.height * s + head + 12);
            box.style.backgroundColor = Felt.Paper;
            Ui.Round(box, 12);
            Ui.Border(box, 3, Felt.Groove);
            box.style.overflow = Overflow.Hidden;
            parent.Add(box);
            var name = Db.Data.MapAreas.First(a => a.Id == page).Name;
            Ui.Text(box, (width + 6) / 2, head / 2 + 3, name, 16, Palette.Text, true, 0.5f, 0.5f);
            var inner = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Place(inner, 3 - ArtRect.x * s, head + 3 - ArtRect.y * s);
            Ui.Size(inner, W, H);
            inner.style.transformOrigin = new TransformOrigin(0, 0);
            inner.style.scale = new Scale(new Vector3(s, s, 1));
            box.Add(inner);
            DrawPage(inner, player, page, here, goal, way, anims, null, null, dim);
            return box;
        }

        /// <summary>
        /// One page of the map into `c` (W x H): its name, the page buttons (`areas`, null for none), the picture, the threads,
        /// the arrows to other pages and the rooms. With a goal: the rest dimmed, the dotted way, the pin or the "not found yet" arrow.
        /// </summary>
        static void DrawPage(VisualElement c, Player player, string page, string here, MapGoal focus, MapWay way, List<Anim.Handle> anims,
            List<MapAreaDef> areas, Action<string> turn, bool dim = true)
        {
            var map = WorldMap.Build(player, page, here, focus);
            var illustrated = PageArt(c, page);
            if (turn != null) Ui.Text(c, W / 2, 70, map.Area.Name, 22, Palette.Text, true, 0.5f, 0.5f); // the preview has its own

            // Other pages you know: one button each.
            if (areas != null && areas.Count > 1)
            {
                const float bw = 240;
                for (int i = 0; i < areas.Count; i++)
                {
                    var a = areas[i];
                    var x = W / 2 + (i - (areas.Count - 1) / 2f) * (bw + 10);
                    var b = new UiButton(c, x, 104, a.Name, () => turn?.Invoke(a.Id), bw, 32, 15);
                    if (a.Id == page) b.SetEnabled(false);
                }
            }

            // Grid to screen, sized so the whole area (found or not) fits and stays put as you explore.
            var cols = map.MaxX - map.MinX + 1;
            var rows = map.MaxY - map.MinY + 1;
            var cell = Mathf.Min(Area.width / (cols + 0.6f), Area.height / (rows + 0.4f), 210);
            var ox = Area.x + (Area.width - (cols - 1) * cell) / 2;
            var oy = Area.y + 20 + (Area.height - (rows - 1) * cell) / 2;
            Vector2 At(MapNode n) => new Vector2(ox + (n.X - map.MinX) * cell, oy + (n.Y - map.MinY) * cell);
            var byId = map.Nodes.ToDictionary(n => n.Room.Id);

            // A goal's map: what is not on the way (or a room of the goal) goes into a faded layer under the rest.
            var onWay = new HashSet<string>();
            if (way != null)
            {
                onWay.UnionWith(way.Rooms);
                if (way.Next != null) onWay.Add(way.Next);
            }
            var dimmed = dim && focus != null && way != null;
            bool Lit(MapNode n) => !dimmed || onWay.Contains(n.Room.Id) || n.Quest == "target";
            bool Step(string a, string b)
            {
                if (way == null) return false;
                var i = way.Full.IndexOf(a);
                var j = way.Full.IndexOf(b);
                return i >= 0 && j >= 0 && Math.Abs(i - j) == 1 && onWay.Contains(a) && onWay.Contains(b);
            }
            VisualElement faded = null;
            if (dimmed)
            {
                faded = new VisualElement { pickingMode = PickingMode.Ignore };
                Ui.Place(faded, 0, 0);
                Ui.Size(faded, W, H);
                faded.style.opacity = 0.38f;
                c.Add(faded);
            }

            var g = new PanelPaint(c, 0, 0, W, H);
            var gFaded = faded != null ? new PanelPaint(faded, 0, 0, W, H) : g;
            foreach (var link in map.Links)
            {
                var a = At(link.A);
                var b = At(link.B);
                var to = faded == null || Step(link.A.Room.Id, link.B.Room.Id) ? g : gFaded;
                if (illustrated) Thread(to, a, b, link.Open);
                else if (link.Open) to.Line(a.x, a.y, b.x, b.y, 7, Road);
                else to.Dashed(a.x, a.y, b.x, b.y, Blocked);
            }

            // Exits to other pages: an arrow off the node with where it goes. Where the way leaves the page, its arrow and words stay lit.
            var stubEnds = new Dictionary<MapStub, (Vector2 from, Vector2 tip)>();
            foreach (var stub in map.Stubs)
            {
                var p = At(stub.From);
                float dx = stub.Side == "left" ? -1 : stub.Side == "right" ? 1 : 0;
                float dy = stub.Side == "down" ? 1 : stub.Side == "left" || stub.Side == "right" ? 0 : -1;
                var len = Mathf.Min(cell * 0.55f, 90);
                var ex = p.x + dx * (NodeR + len);
                var ey = p.y + dy * (NodeR + len);
                stubEnds[stub] = (new Vector2(p.x + dx * NodeR, p.y + dy * NodeR), new Vector2(ex, ey));
                var lit = faded == null || Step(stub.From.Room.Id, stub.To);
                var gg = lit ? g : gFaded;
                var layer = lit ? c : faded;
                if (illustrated) Thread(gg, new Vector2(p.x + dx * NodeR, p.y + dy * NodeR), new Vector2(ex, ey), stub.Open);
                else if (stub.Open) gg.Line(p.x + dx * NodeR, p.y + dy * NodeR, ex, ey, 5, Road);
                else gg.Dashed(p.x + dx * NodeR, p.y + dy * NodeR, ex, ey, Blocked);
                var danger = stub.Danger > 0;
                gg.Triangle(ex + dx * 14, ey + dy * 14, ex - dy * 10, ey + dx * 10, ex + dy * 10, ey - dx * 10, !stub.Open ? Blocked : danger ? DangerRed : GoldLine);
                var known = areas != null && areas.Any(a => a.Id == stub.Area.Id);
                // Side arrows: the label sits under the arrow's tip, kept inside the panel on wide pages. Far too high: red, with the level.
                var text = danger ? $"{stub.Label}  ·  Lv {stub.Danger}+" : stub.Label;
                var label = Ui.Text(layer, ex, dx != 0 ? ey + 14 : ey + dy * 28, text, 15, danger ? DangerText : known ? Palette.TextGold : Palette.TextDim, true,
                    0.5f, dy < 0 ? 1 : 0, stroke: !illustrated);
                if (illustrated)
                {
                    // On the picture, the label sits on a dark tag like the room names.
                    label.style.backgroundColor = NameBack;
                    label.style.paddingLeft = label.style.paddingRight = 7;
                    label.style.paddingTop = 1;
                    label.style.paddingBottom = 2;
                    Ui.Round(label, 6);
                    if (danger) Ui.Border(label, 2, DangerRed);
                    label.AddToClassList(FeltPass.Keep);
                }
                var tipX = ex;
                label.RegisterCallback<GeometryChangedEvent>(_ =>
                {
                    var lw = label.resolvedStyle.width;
                    if (float.IsNaN(lw) || lw <= 0) return;
                    var cx = Mathf.Clamp(tipX, lw / 2 + 12, W - lw / 2 - 12);
                    if (Mathf.Abs(label.resolvedStyle.left - cx) > 0.5f) label.style.left = cx;
                });
                if (danger) Tooltip.Attach(label, $"Danger! Lv {stub.Danger}+", $"Monsters past here start at Lv {stub.Danger}. You are Lv {player.Level}.");
                // A page you know: tap the arrow to turn to it.
                if (known && turn != null)
                {
                    var to = stub.Area.Id;
                    PanelKit.OnClick(label, () => turn(to));
                }
            }

            // The way: gold dots from where you stand, room to room; off the page along its arrow.
            if (way != null)
            {
                var dots = new PanelPaint(c, 0, 0, W, H);
                for (int i = 0; i + 1 < way.Full.Count; i++)
                {
                    string a = way.Full[i], b = way.Full[i + 1];
                    if (!onWay.Contains(a) || !onWay.Contains(b)) continue;
                    var last = b == way.Next;
                    if (byId.TryGetValue(a, out var na) && byId.TryGetValue(b, out var nb))
                    {
                        var pa = At(na);
                        var pb = At(nb);
                        var dir = (pb - pa).normalized;
                        Dots(dots, pa + dir * (NodeR + 6), pb - dir * (NodeR + (last ? 30 : 6)));
                        if (last) WayArrow(c, pb - dir * (NodeR + 16), dir, anims);
                    }
                    else
                    {
                        // One end is off this page: along the arrow of the room that is on it.
                        var stub = map.Stubs.FirstOrDefault(s => (s.From.Room.Id == a && s.To == b) || (s.From.Room.Id == b && s.To == a));
                        if (stub == null || !stubEnds.TryGetValue(stub, out var ends)) continue;
                        var dir = (ends.tip - ends.from).normalized;
                        Dots(dots, ends.from + dir * 6, ends.tip - dir * 10);
                        if (last) WayArrow(c, ends.tip + dir * 30, dir, anims);
                    }
                }
            }

            foreach (var node in map.Nodes)
            {
                var layer = Lit(node) ? c : faded;
                if (illustrated) DrawBadge(layer, node, At(node), anims, Mathf.Min(170, cell - 12), player.Level, focus != null);
                else DrawNode(layer, node, At(node), anims, Mathf.Min(170, cell - 12));
            }

            // The pin on the room the way leads to.
            if (way != null && way.Found && byId.TryGetValue(way.Target, out var target)) Pin(c, At(target), anims, target.Here);
        }

        static readonly Color DangerRed = Design.Hex(0xd9453a);
        static readonly Color DangerText = Design.Css("#ff9a8a");
        static readonly Color WayGold = Design.Hex(0xffd34d);

        /// <summary>The way as round gold dots with a dark edge, about every 16 px.</summary>
        static void Dots(PanelPaint g, Vector2 a, Vector2 b)
        {
            var len = Vector2.Distance(a, b);
            if (len < 4) return;
            var n = Mathf.Max(1, Mathf.RoundToInt(len / 16));
            for (int i = 0; i <= n; i++)
            {
                var p = Vector2.Lerp(a, b, (float)i / n);
                g.Circle(p.x, p.y, 5.5f, Felt.Groove).Circle(p.x, p.y, 3.8f, WayGold);
            }
        }

        /// <summary>The way's end when the goal is not found yet: a big gold arrowhead past the last room known, pulsing.</summary>
        static void WayArrow(VisualElement c, Vector2 at, Vector2 dir, List<Anim.Handle> anims)
        {
            const float s = 40;
            var g = new PanelPaint(c, at.x - s, at.y - s, s * 2, s * 2);
            var n = new Vector2(-dir.y, dir.x);
            Vector2 P(float f, float side) => new Vector2(s, s) + dir * f + n * side;
            var tip = P(18, 0);
            var l = P(-12, 15);
            var r = P(-12, -15);
            g.Poly(Felt.Groove, tip + dir * 3, l + (l - tip).normalized * 3, r + (r - tip).normalized * 3);
            g.Poly(WayGold, tip, l, r);
            g.style.transformOrigin = new TransformOrigin(Length.Percent(50), Length.Percent(50));
            anims.Add(Anim.Float(0, 1, 0.55f, v =>
            {
                g.style.translate = new Translate(dir.x * 6 * v, dir.y * 6 * v);
            }, Ease.SineInOut, repeat: -1, yoyo: true));
        }

        /// <summary>A gold map pin standing on a room, bobbing a little. Higher when "You" is written over the room.</summary>
        static void Pin(VisualElement c, Vector2 p, List<Anim.Handle> anims, bool overYou)
        {
            const float w = 40, h = 56;
            var top = p.y - NodeR - (overYou ? 30 : 8) - h;
            var g = new PanelPaint(c, p.x - w / 2, top, w, h);
            // Head and point, a dark edge first.
            g.Circle(w / 2, 18, 17, Felt.Groove).Triangle(w / 2 - 12, 26, w / 2 + 12, 26, w / 2, h - 1, Felt.Groove);
            g.Circle(w / 2, 18, 14, WayGold).Triangle(w / 2 - 9.5f, 25, w / 2 + 9.5f, 25, w / 2, h - 5, WayGold);
            g.Circle(w / 2, 18, 5.5f, Felt.Groove);
            anims.Add(Anim.Float(top, top - 6, 0.6f, v => g.style.top = v, Ease.SineInOut, repeat: -1, yoyo: true));
        }

        /// <summary>The page's picture in a window in the paper: a dark groove around it and a ring of stitches inside. False without art.</summary>
        static bool PageArt(VisualElement c, string areaId)
        {
            var sprite = Art.Get("bg_map_" + areaId);
            if (sprite == null) return false;
            var r = ArtRect;
            var img = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Place(img, r.x, r.y);
            Ui.Size(img, r.width, r.height);
            Ui.Round(img, 16);
            img.style.backgroundImage = new StyleBackground(sprite);
            img.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover);
            img.style.unityBackgroundImageTintColor = ArtTint;
            img.AddToClassList(FeltPass.Keep);
            c.Add(img);
            // The groove covers the picture's rounded cut (UI Toolkit doesn't smooth a clipped image's corners).
            var rim = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Place(rim, r.x - 2, r.y - 2);
            Ui.Size(rim, r.width + 4, r.height + 4);
            Ui.Round(rim, 18);
            Ui.Border(rim, 6, Felt.Groove);
            rim.AddToClassList(FeltPass.Keep);
            c.Add(rim);
            var g = new PanelPaint(c, 0, 0, W, H);
            const float i = 12;
            var thread = PanelKit.WithAlpha(Felt.Stitch, 0.75f);
            g.Dashed(r.xMin + i + 10, r.yMin + i, r.xMax - i - 10, r.yMin + i, thread, 2);
            g.Dashed(r.xMin + i + 10, r.yMax - i, r.xMax - i - 10, r.yMax - i, thread, 2);
            g.Dashed(r.xMin + i, r.yMin + i + 10, r.xMin + i, r.yMax - i - 10, thread, 2);
            g.Dashed(r.xMax - i, r.yMin + i + 10, r.xMax - i, r.yMax - i - 10, thread, 2);
            return true;
        }

        /// <summary>A way between rooms as thread on the picture: a dark shadow, then running stitches (red when blocked).</summary>
        static void Thread(PanelPaint g, Vector2 a, Vector2 b, bool open)
        {
            g.Line(a.x, a.y, b.x, b.y, 10, PanelKit.WithAlpha(Felt.Groove, 0.75f));
            var len = Vector2.Distance(a, b);
            if (len < 1) return;
            var dir = (b - a) / len;
            const float dash = 11, gap = 6;
            var color = open ? Felt.Stitch : Design.Hex(0xe0604a);
            for (float s = 3; s < len - 3; s += dash + gap)
            {
                var e = Mathf.Min(len - 3, s + dash);
                g.Line(a.x + dir.x * s, a.y + dir.y * s, a.x + dir.x * e, a.y + dir.y * e, open ? 4 : 3.5f, color);
            }
        }

        /// <summary>
        /// A room on an illustrated page: a round badge with a cut of the room's own background when visited (a dark
        /// felt disc with "?" when not), a thread-colored rim, small badges for town, boss and campfire, its name on a
        /// dark tag.
        /// </summary>
        static void DrawBadge(VisualElement c, MapNode node, Vector2 p, List<Anim.Handle> anims, float nameWrap, int heroLevel, bool focused)
        {
            // Far above the hero's level: a red ring outside the badge and a red "Lv N+" tag at its top left; the words on hover.
            if (node.Danger > 0)
            {
                PanelKit.Circle(c, p.x, p.y, NodeR + 6, Color.clear, 4, DangerRed);
                var tag = Ui.Text(c, p.x - NodeR - 4, p.y - NodeR + 2, $"Lv {node.Danger}+", 13, Color.white, true, 1, 0.5f);
                tag.style.backgroundColor = DangerRed;
                tag.style.paddingLeft = tag.style.paddingRight = 5;
                tag.style.paddingBottom = 1;
                Ui.Round(tag, 5);
                tag.AddToClassList(FeltPass.Keep);
                var hover = new VisualElement();
                Ui.Place(hover, p.x - NodeR - 6, p.y - NodeR - 6);
                Ui.Size(hover, NodeR * 2 + 12, NodeR * 2 + 12);
                Ui.Round(hover, NodeR + 6);
                c.Add(hover);
                Tooltip.Attach(hover, $"Danger! Lv {node.Danger}+", $"Monsters here start at Lv {node.Danger}. You are Lv {heroLevel}.");
            }
            // On a goal's map the pin marks the room the way leads to; the goal's other rooms keep a still, thin ring.
            if (node.Quest == "target" && focused)
                PanelKit.Circle(c, p.x, p.y, NodeR + 9, Color.clear, 3, PanelKit.WithAlpha(GoldLine, 0.8f));
            else if (node.Quest == "target")
            {
                var ring = PanelKit.Circle(c, p.x, p.y, NodeR + 11, Color.clear, 4, PanelKit.WithAlpha(GoldLine, 0.95f));
                anims.Add(Anim.Float(0, 1, 0.7f, v =>
                {
                    ring.style.scale = new Scale(Vector3.one * (1 + 0.15f * v));
                    ring.style.opacity = 1 - 0.6f * v;
                }, Ease.SineInOut, repeat: -1, yoyo: true));
            }
            if (node.Here)
            {
                var pulse = PanelKit.Circle(c, p.x, p.y, NodeR + 5, PanelKit.WithAlpha(HereGreen, 0.3f));
                anims.Add(Anim.Float(0, 1, 1.1f, v =>
                {
                    pulse.style.scale = new Scale(Vector3.one * (1 + 0.5f * v));
                    pulse.style.opacity = 1 - v;
                }, Ease.Linear, repeat: -1));
            }
            var bg = node.Visited ? Art.Get(Art.Pick(node.Room.Background)) : null;
            if (bg != null)
            {
                var cut = new VisualElement { pickingMode = PickingMode.Ignore };
                Ui.Place(cut, p.x, p.y, 0.5f, 0.5f);
                Ui.Size(cut, NodeR * 2, NodeR * 2);
                Ui.Round(cut, NodeR);
                cut.style.backgroundImage = new StyleBackground(bg);
                cut.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover);
                cut.AddToClassList(FeltPass.Keep);
                c.Add(cut);
            }
            else PanelKit.Circle(c, p.x, p.y, NodeR, node.Visited ? VisitedFill : Felt.NavyDark);

            var g = new PanelPaint(c, p.x - 60, p.y - 60, 120, 120);
            const float o = 60;
            // The rim covers the cut's edge: dark outside, thread-colored inside (green where you stand).
            g.Ring(o, o, NodeR + 1.5f, 5, Felt.Groove);
            g.Ring(o, o, NodeR - 1, node.Here ? 4.5f : 3, node.Here ? HereGreen : node.Visited ? Felt.Stitch : Dim);
            if (!node.Visited) Ui.Text(c, p.x, p.y, "?", 30, Palette.TextDim, true, 0.5f, 0.5f);
            else if (bg == null && !node.Icons.Contains("town") && !node.Icons.Contains("boss")) g.Circle(o, o, 7, Road);

            // Corner badges: town or boss at the top right, a campfire at the bottom right.
            var bx = o + NodeR * 0.78f;
            if (node.Visited && node.Icons.Contains("town"))
            {
                g.Circle(bx, o - NodeR * 0.78f, 13, Felt.Groove).Circle(bx, o - NodeR * 0.78f, 11, Felt.Sand);
                g.House(bx, o - NodeR * 0.78f + 2, 0.55f);
            }
            else if (node.Visited && node.Icons.Contains("boss"))
            {
                g.Circle(bx, o - NodeR * 0.78f, 13, Felt.Groove).Circle(bx, o - NodeR * 0.78f, 11, Design.Hex(0x5a2a2a));
                g.Skull(bx, o - NodeR * 0.78f, Palette.TextBad, Design.Hex(0x5a2a2a), 0.62f);
            }
            if (node.Visited && node.Icons.Contains("campfire"))
            {
                g.Circle(bx, o + NodeR * 0.78f, 13, Felt.Groove).Circle(bx, o + NodeR * 0.78f, 11, Felt.NavyDark);
                g.Flame(bx, o + NodeR * 0.78f, 0.5f);
            }

            if (node.Visited)
            {
                var name = Ui.Text(c, p.x, p.y + NodeR + 7, node.Room.Name, 15, node.Here ? HereText : Palette.Text, node.Here, 0.5f, 0, nameWrap,
                    false, TextAnchor.UpperCenter);
                // The tag hugs the name (wrapping only past nameWrap).
                name.style.width = StyleKeyword.Auto;
                name.style.maxWidth = nameWrap;
                name.style.backgroundColor = NameBack;
                name.style.paddingLeft = name.style.paddingRight = 7;
                name.style.paddingTop = 1;
                name.style.paddingBottom = 2;
                Ui.Round(name, 6);
                name.AddToClassList(FeltPass.Keep);
            }
            if (node.Here) Ui.Text(c, p.x, p.y - NodeR - 8, "You", 15, HereText, true, 0.5f, 1, stroke: true);
            if (node.Quest == "!" || node.Quest == "?")
            {
                var y = p.y - NodeR * 0.9f;
                var mark = Ui.Text(c, p.x - NodeR * 0.85f, y, node.Quest, 28, Palette.TextGold, true, 0.5f, 0.5f, stroke: true);
                anims.Add(Anim.Float(y, y - 4, 0.5f, v => mark.style.top = v, Ease.SineInOut, repeat: -1, yoyo: true));
            }
        }

        static void DrawNode(VisualElement c, MapNode node, Vector2 p, List<Anim.Handle> anims, float nameWrap)
        {
            if (node.Quest == "target")
            {
                var ring = PanelKit.Circle(c, p.x, p.y, NodeR + 10, Color.clear, 4, PanelKit.WithAlpha(GoldLine, 0.9f));
                anims.Add(Anim.Float(0, 1, 0.7f, v =>
                {
                    ring.style.scale = new Scale(Vector3.one * (1 + 0.15f * v));
                    ring.style.opacity = 1 - 0.6f * v;
                }, Ease.SineInOut, repeat: -1, yoyo: true));
            }
            if (node.Here)
            {
                var pulse = PanelKit.Circle(c, p.x, p.y, NodeR + 4, PanelKit.WithAlpha(HereGreen, 0.25f));
                anims.Add(Anim.Float(0, 1, 1.1f, v =>
                {
                    pulse.style.scale = new Scale(Vector3.one * (1 + 0.5f * v));
                    pulse.style.opacity = 1 - v;
                }, Ease.Linear, repeat: -1));
            }
            var fill = node.Visited ? VisitedFill : UnknownFill;
            PanelKit.Circle(c, p.x, p.y, NodeR, fill, node.Here ? 5 : 3, node.Here ? HereGreen : node.Visited ? Road : Dim);

            var g = new PanelPaint(c, p.x - 60, p.y - 60, 120, 120);
            // The painter's own coordinates: the node's center is (60, 60).
            const float o = 60;
            if (!node.Visited) Ui.Text(c, p.x, p.y, "?", 30, Palette.TextDim, true, 0.5f, 0.5f);
            else if (node.Icons.Contains("town")) g.House(o, o);
            else if (node.Icons.Contains("boss")) g.Skull(o, o + 1, Palette.TextBad, fill, 1.1f);
            else g.Circle(o, o, 7, Road);
            if (node.Visited && node.Icons.Contains("campfire")) g.Flame(o + NodeR * 0.75f, o + NodeR * 0.7f, 0.8f);

            if (node.Visited)
                Ui.Text(c, p.x, p.y + NodeR + 8, node.Room.Name, 15, node.Here ? HereText : Palette.Text, node.Here, 0.5f, 0, nameWrap, true,
                    TextAnchor.UpperCenter);
            if (node.Here) Ui.Text(c, p.x, p.y - NodeR - 6, "You", 15, HereText, true, 0.5f, 1, stroke: true);
            if (node.Quest == "!" || node.Quest == "?")
            {
                var y = p.y - NodeR * 0.9f;
                var mark = Ui.Text(c, p.x + NodeR * 0.8f, y, node.Quest, 28, Palette.TextGold, true, 0.5f, 0.5f, stroke: true);
                anims.Add(Anim.Float(y, y - 4, 0.5f, v => mark.style.top = v, Ease.SineInOut, repeat: -1, yoyo: true));
            }
        }

        static void Legend(VisualElement c, bool focused)
        {
            const float y = H - 95;
            // A row that lays itself out: icon (28 px), 6 px, text, 26 px, next icon (the TS measured each text).
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Place(row, 50, y, 0, 0.5f);
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            c.Add(row);

            void Item(Action<VisualElement, PanelPaint> draw, string text)
            {
                var icon = new VisualElement { pickingMode = PickingMode.Ignore };
                Ui.Size(icon, 28, 28);
                icon.style.flexShrink = 0;
                row.Add(icon);
                draw(icon, new PanelPaint(icon, 0, 0, 28, 28));
                var t = new Label(text) { pickingMode = PickingMode.Ignore };
                t.style.fontSize = 15;
                t.style.color = Palette.TextDim;
                t.style.whiteSpace = WhiteSpace.NoWrap;
                t.style.marginLeft = 6;
                t.style.marginRight = 26;
                t.style.marginTop = t.style.marginBottom = 0;
                t.style.paddingLeft = t.style.paddingRight = t.style.paddingTop = t.style.paddingBottom = 0;
                row.Add(t);
            }

            // Icons are drawn around the box's center (14, 14), like the TS draws them at (x + 14, y).
            const float m = 14;
            Item((_, g) => g.Circle(m, m, 9, HereGreen), "You");
            Item((box, _) => Ui.Text(box, m, m, "?", 20, Palette.TextDim, true, 0.5f, 0.5f), "Not explored");
            Item((_, g) => g.House(m, m + 2, 0.75f), "Town");
            Item((_, g) => g.Skull(m, m, Palette.TextBad, Palette.Panel, 0.75f), "Boss");
            if (focused)
            {
                // A goal's map: the pin and the dotted way instead of the quest marks.
                Item((_, g) => g.Circle(m, m - 4, 8, Felt.Groove).Triangle(m - 6, m, m + 6, m, m, m + 12, Felt.Groove).Circle(m, m - 4, 6, WayGold)
                    .Triangle(m - 4.5f, m - 0.5f, m + 4.5f, m - 0.5f, m, m + 10, WayGold), "Goal");
                Item((_, g) =>
                {
                    for (int i = 0; i < 3; i++) g.Circle(m - 9 + i * 9, m, 4.5f, Felt.Groove).Circle(m - 9 + i * 9, m, 3, WayGold);
                }, "Your way");
            }
            else
            {
                Item((_, g) => g.Flame(m, m, 0.7f), "Campfire");
                Item((_, g) => g.Ring(m, m, 9, 3, GoldLine), "Quest or hunt");
                Item((box, _) => Ui.Text(box, m, m, "!", 20, Palette.TextGold, true, 0.5f, 0.5f), "New quest");
            }
            Item((_, g) => g.Ring(m, m, 9, 3, DangerRed), "Danger");
            Item((_, g) => g.Dashed(m - 12, m, m + 12, m, Blocked), "Blocked");
        }

        /// <summary>"Recall to Brindlemoor (5 scrolls)" or why you can't.</summary>
        static void RecallRow(VisualElement c, Player player, string here, Action read)
        {
            const float y = H - 45;
            var left = player.CountItem(Travel.RecallScroll);
            var (town, reason) = Travel.RecallCheck(player, here);
            var ok = reason == null;
            var label = ok ? $"Recall to {town.Name}" : "Recall Scroll";
            var btn = new UiButton(c, W - 190, y, label, read, 300, 48, 17, $"{left} scroll{(left == 1 ? "" : "s")} left");
            btn.SetEnabled(ok);
            var note = ok ? "One way: you walk back out. Shops sell more scrolls." : reason;
            Ui.Text(c, 50, y, note, 15, Palette.TextDim, ay: 0.5f, wrap: 760);
        }
    }
}
