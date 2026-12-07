using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// Keys for a window's buttons, one way for every window: the main (default) button answers to the talk key (E), Space
    /// and Enter; Cancel or Close to Esc; a few buttons to a letter of their own; a row of buttons (the title's) to a pick
    /// the arrows move. The key is drawn on the button (UiButton.KeyTag) and a key press goes the mouse's way
    /// (UiButton.Press: same sound, same action). Only the window on top listens (UiModal.Top, else the screen itself), and
    /// only to a press made after its button was made and after its wait (a held key, or the press that opened the window,
    /// does nothing). Screens call Handle first in their key code and stop there when it took the press.
    /// </summary>
    public static class UiKeys
    {
        public enum Kind { Confirm, Cancel, Key, Action }

        public class Binding
        {
            public UiButton Button;
            public Kind Kind;
            public Key Key;
            public string ActionId;
            /// <summary>The frame it was made on: only a press on a later frame counts.</summary>
            public int Frame;
            /// <summary>Unscaled time before which a press is swallowed but does nothing (a card that must be seen).</summary>
            public float From;
        }

        /// <summary>A row of buttons with one picked (a gold frame and the confirm key's tag): the arrows (or the walk keys) move the pick, the confirm keys press it.</summary>
        public class Row
        {
            public readonly List<UiButton> Buttons;
            public readonly bool Across;
            public readonly bool Digits;
            public int Picked = -1;
            public int Frame;

            public Row(List<UiButton> buttons, bool across, bool digits)
            {
                Buttons = buttons;
                Across = across;
                Digits = digits;
            }

            /// <summary>The next button on that side that can be pressed (the pick stays at an end).</summary>
            public int Step(int from, int dir)
            {
                for (int i = from + dir; i >= 0 && i < Buttons.Count; i += dir)
                    if (Buttons[i].Enabled) return i;
                return from;
            }

            public void Pick(int i)
            {
                if (i < 0 || i >= Buttons.Count || !Buttons[i].Enabled) return;
                if (Picked >= 0 && Picked < Buttons.Count)
                {
                    Buttons[Picked].Picked = false;
                    Buttons[Picked].KeyTag(Digits ? DigitTag(Picked) : null);
                }
                Picked = i;
                Buttons[i].Picked = true;
                Buttons[i].KeyTag(ConfirmLabel);
            }

            public UiButton Current => Picked >= 0 && Picked < Buttons.Count ? Buttons[Picked] : null;
        }

        /// <summary>
        /// A grid of cells filled from the first (the bag's, the shop's): the arrows (or the walk keys) move the pick over
        /// the filled cells, Tab / Shift+Tab step the window's tabs. The window keeps the pick and draws it (`Pick` is its
        /// click); the grid only knows how many cells are filled and which one is picked (-1: none).
        /// </summary>
        public class Grid
        {
            public VisualElement Owner;
            public int Cols;
            public Func<int> Count, Picked;
            public Action<int> Pick;
            /// <summary>Step the tabs by +1 / -1; null: Tab is not the grid's.</summary>
            public Action<int> Tab;
            public int Frame;
            /// <summary>The first cell of the page shown, and the cells on a page (0: one page): the first arrow starts there when nothing on it is picked.</summary>
            public Func<int> PageStart;
            public int PageSize;
        }

        static readonly List<Binding> bindings = new List<Binding>();
        static readonly List<Row> rows = new List<Row>();
        static readonly List<Grid> grids = new List<Grid>();

        static int Frame => Application.isPlaying ? Time.frameCount : 0;
        static float Now => Application.isPlaying ? Time.unscaledTime : 0;

        /// <summary>The confirm keys: the talk key (E unless changed), Space, Enter and the numpad's Enter.</summary>
        public static Key[] ConfirmKeys => new[] { Controls.KeyOf("talk"), Key.Space, Key.Enter, Key.NumpadEnter };

        /// <summary>The confirm key as drawn on a button: the talk key's letter.</summary>
        public static string ConfirmLabel => Controls.Short("talk");

        static string DigitTag(int i) => i < 6 ? Controls.Short("act" + (i + 1)) : null;

        public static Key[] KeysOf(Binding b) => b.Kind switch
        {
            Kind.Confirm => ConfirmKeys,
            Kind.Cancel => new[] { Key.Escape },
            Kind.Key => new[] { b.Key },
            _ => new[] { Controls.KeyOf(b.ActionId) },
        };

        static UiButton Add(UiButton b, Kind kind, Key key, string action, float delay, string tag, bool beside)
        {
            if (b == null) return null;
            bindings.Add(new Binding { Button = b, Kind = kind, Key = key, ActionId = action, Frame = Frame, From = Now + delay });
            if (tag != null) b.KeyTag(tag, beside);
            return b;
        }

        /// <summary>The window's main button: E, Space or Enter (after `delay` seconds). `tag` false: the letter is not drawn (it is in the words already).</summary>
        public static UiButton Confirm(UiButton b, float delay = 0, bool tag = true) =>
            Add(b, Kind.Confirm, Key.None, null, delay, tag ? ConfirmLabel : null, false);

        /// <summary>Cancel / Close: Esc. `tag`: draw "Esc" (left off when the same button is the confirm one too).</summary>
        public static UiButton Cancel(UiButton b, bool tag = true) => Add(b, Kind.Cancel, Key.None, null, 0, tag ? "Esc" : null, false);

        /// <summary>
        /// A key of its own that can't be changed in Options (Backspace for Undo, Q for Save and quit). Left off (no key, no
        /// tag) when it is the key of one of `live`, the Controls actions that also work in this window, or a confirm key.
        /// </summary>
        public static UiButton Fixed(UiButton b, Key key, string tag = null, bool beside = false, params string[] live)
        {
            if (b == null || Taken(key, live)) return b;
            return Add(b, Kind.Key, key, null, 0, tag ?? Controls.Name(key), beside);
        }

        /// <summary>
        /// A Controls action's key (bag, act1...): changes with Options. Left off when it is the key of one of `live` (an
        /// earlier action of the same window) or a confirm key. `tag` false: not drawn (the words already say it).
        /// </summary>
        public static UiButton Action(UiButton b, string action, bool tag = true, bool beside = false, params string[] live)
        {
            if (b == null) return null;
            var key = Controls.KeyOf(action);
            if (Taken(key, live)) return b;
            return Add(b, Kind.Action, key, action, 0, tag ? Controls.Short(action) : null, beside);
        }

        static bool Taken(Key key, string[] live) => ConfirmKeys.Contains(key) || key == Key.Escape || (live != null && live.Any(id => Controls.KeyOf(id) == key));

        /// <summary>
        /// A row the arrows move through (up / down, or left / right when `across`), the pick starting on `start` (or the
        /// first that can be pressed); the confirm keys press the pick, the pointer moves it too. `digits`: the fight's
        /// number keys (1-6) pick a button straight away and are drawn on each.
        /// </summary>
        public static Row MakeRow(IEnumerable<UiButton> buttons, int start = 0, bool across = false, bool digits = false)
        {
            var row = new Row(buttons.Where(b => b != null).ToList(), across, digits) { Frame = Frame };
            for (int i = 0; i < row.Buttons.Count; i++)
            {
                var index = i;
                var b = row.Buttons[i];
                if (digits && b.Enabled) b.KeyTag(DigitTag(i));
                b.RegisterCallback<PointerEnterEvent>(_ => { if (b.Enabled) row.Pick(index); });
            }
            var first = start >= 0 && start < row.Buttons.Count && row.Buttons[start].Enabled ? start : row.Step(-1, 1);
            if (first >= 0 && first < row.Buttons.Count && row.Buttons[first].Enabled) row.Pick(first);
            rows.Add(row);
            return row;
        }

        /// <summary>
        /// A grid for the window whose root is `owner` (made once, when the window opens). `tab` steps its tabs (+1 / -1);
        /// it is left off when Tab is a confirm key or the key of one of `live` (actions that also work in this window).
        /// </summary>
        public static Grid MakeGrid(VisualElement owner, int cols, Func<int> count, Func<int> picked, Action<int> pick, Action<int> tab = null,
            params string[] live)
        {
            var g = new Grid { Owner = owner, Cols = cols, Count = count, Picked = picked, Pick = pick, Tab = TabFree(live) ? tab : null, Frame = Frame };
            grids.Add(g);
            return g;
        }

        /// <summary>Whether Tab can step a window's tabs: not a confirm key, nor the key of one of `live`.</summary>
        public static bool TabFree(params string[] live) => !Taken(Key.Tab, live);

        /// <summary>
        /// Where an arrow takes the pick in a grid filled from its first cell (`count` filled, `cols` across; cells past a
        /// page carry on to the next): left / right one cell, up / down a row; down into a part-filled row lands on its
        /// last cell; at an edge the pick stays. Nothing picked (-1), or the pick on another page than the one shown
        /// (`pageStart`, `pageSize` cells; 0: one page): the first cell of the page shown.
        /// </summary>
        public static int GridStep(int at, int count, int cols, int dx, int dy, int pageStart = 0, int pageSize = 0)
        {
            if (count <= 0) return -1;
            var first = pageStart > 0 && pageStart < count ? pageStart : 0;
            if (at < 0 || at >= count) return first;
            if (pageSize > 0 && (at < first || at >= first + pageSize)) return first;
            if (dx != 0) return Mathf.Clamp(at + dx, 0, count - 1);
            if (dy < 0) return at - cols >= 0 ? at - cols : at;
            if (dy > 0)
            {
                if (at + cols < count) return at + cols;
                return (count - 1) / cols > at / cols ? count - 1 : at;
            }
            return at;
        }

        /// <summary>What a grid does with the pressed keys: (pick, tab step); null when it took nothing (another window is on top).</summary>
        public static (int pick, int tab)? DecideGrid(VisualElement scope, Grid g, Func<Key, bool> pressed, bool shift, int frame)
        {
            if (scope == null || g.Owner == null || !Under(g.Owner, scope)) return null;
            // A walk key that is also a confirm key stays the confirm key's.
            bool Walk(string id, Key arrow)
            {
                var k = Controls.KeyOf(id);
                return pressed(arrow) || k != Key.None && !ConfirmKeys.Contains(k) && pressed(k);
            }
            int dx = Walk("left", Key.LeftArrow) ? -1 : Walk("right", Key.RightArrow) ? 1 : 0;
            int dy = dx != 0 ? 0 : Walk("up", Key.UpArrow) ? -1 : Walk("down", Key.DownArrow) ? 1 : 0;
            var tab = g.Tab != null && pressed(Key.Tab);
            if (!tab && dx == 0 && dy == 0) return null;
            var at = g.Picked();
            // The press that opened the window: taken, nothing moves.
            if (frame <= g.Frame) return (at, 0);
            if (tab) return (at, shift ? -1 : 1);
            return (GridStep(at, g.Count(), g.Cols, dx, dy, g.PageStart?.Invoke() ?? 0, g.PageSize), 0);
        }

        /// <summary>Whether `e` is inside `scope` (or is it).</summary>
        public static bool Under(VisualElement e, VisualElement scope)
        {
            for (var p = e; p != null; p = p.hierarchy.parent)
                if (p == scope) return true;
            return false;
        }

        /// <summary>
        /// The decision, apart from Unity's clock and keyboard (tests call it): of `list`, the bindings under `scope`, the
        /// first one a pressed key belongs to. A pressed key of any binding under the scope is taken (`took`) even when the
        /// press is too early or the button is off, so it does nothing else on this frame.
        /// </summary>
        public static (Binding fire, bool took) Decide(VisualElement scope, IList<Binding> list, Func<Key, bool> pressed, int frame, float now)
        {
            var took = false;
            foreach (var b in list)
            {
                if (scope == null || !Under(b.Button, scope)) continue;
                if (!KeysOf(b).Any(pressed)) continue;
                took = true;
                if (frame > b.Frame && now >= b.From && b.Button.Enabled) return (b, true);
            }
            return (null, took);
        }

        /// <summary>What a row does with the pressed keys: (move the pick to, press the pick); null when the row took nothing.</summary>
        public static (int pick, bool press)? DecideRow(VisualElement scope, Row row, Func<Key, bool> pressed, int frame)
        {
            if (row.Buttons.Count == 0 || scope == null || !Under(row.Buttons[0], scope)) return null;
            if (frame <= row.Frame) return ConfirmKeys.Any(pressed) ? (row.Picked, false) : ((int, bool)?)null;
            if (ConfirmKeys.Any(pressed)) return (row.Picked, true);
            var back = row.Across ? pressed(Key.LeftArrow) || pressed(Controls.KeyOf("left")) : pressed(Key.UpArrow) || pressed(Controls.KeyOf("up"));
            var on = row.Across ? pressed(Key.RightArrow) || pressed(Controls.KeyOf("right")) : pressed(Key.DownArrow) || pressed(Controls.KeyOf("down"));
            if (back) return (row.Step(row.Picked, -1), false);
            if (on) return (row.Step(row.Picked, 1), false);
            if (row.Digits)
                for (int i = 0; i < row.Buttons.Count && i < 6; i++)
                    if (pressed(Controls.KeyOf("act" + (i + 1))))
                        return (row.Buttons[i].Enabled ? i : row.Picked, false);
            return null;
        }

        /// <summary>
        /// The top window's keys, once a frame from the screen's key code before anything else. True when a key press was
        /// taken (the screen then does nothing more with keys this frame).
        /// </summary>
        public static bool Handle()
        {
            var screen = GameRoot.I?.Screen;
            if (screen == null || !screen.InputEnabled) return false;
            var frame = Time.frameCount;
            // Buttons gone with their window or page.
            bindings.RemoveAll(b => b.Button.panel == null && frame > b.Frame + 1);
            rows.RemoveAll(r => r.Buttons.Count == 0 || r.Buttons[0].panel == null && frame > r.Frame + 1);
            var scope = UiModal.Top?.Root ?? screen.Root;
            bool Pressed(Key k) => k != Key.None && Keys.Pressed(k);
            foreach (var row in rows.ToList())
            {
                var d = DecideRow(scope, row, Pressed, frame);
                if (d == null) continue;
                var (pick, press) = d.Value;
                if (pick != row.Picked) row.Pick(pick);
                if (press) row.Current?.Press();
                return true;
            }
            grids.RemoveAll(g => g.Owner.panel == null && frame > g.Frame + 1);
            var shift = Keys.Held(Key.LeftShift) || Keys.Held(Key.RightShift);
            foreach (var g in grids.ToList())
            {
                var d = DecideGrid(scope, g, Pressed, shift, frame);
                if (d == null) continue;
                var (pick, tab) = d.Value;
                if (tab != 0) g.Tab?.Invoke(tab);
                else if (pick >= 0 && pick != g.Picked()) g.Pick(pick);
                return true;
            }
            var (fire, took) = Decide(scope, bindings.ToList(), Pressed, frame, Time.unscaledTime);
            fire?.Button.Press();
            return took;
        }

        /// <summary>Tests: forget every binding and row.</summary>
        public static void Clear()
        {
            bindings.Clear();
            rows.Clear();
            grids.Clear();
        }

        /// <summary>Tests and the audit: the bindings made so far.</summary>
        public static IList<Binding> All => bindings;
    }
}
