using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// The room's quick bar (his note 6, 2026-12-07): four small paper slots in a row, the fight's buttons' family made small
    /// and quiet. Dash, Health Potion, Mana Potion, Recall Scroll; each its picture, its key on an ink tag (the key bound
    /// in Options) and, for items, how many are left. A slot's click and its key run the same action (`Use`). The room
    /// (RoomScreen) says what each slot can do now (`SetItem`, `SetDash`) and hides the row under a window.
    /// </summary>
    public class QuickBar
    {
        /// <summary>The slots' Controls actions, left to right.</summary>
        public static readonly string[] Actions = { "dash", "potion", "mana", "recall" };

        /// <summary>The slot's side and the space between two slots (design px).</summary>
        public const float Size = 60, Gap = 14;
        public const float Width = 4 * Size + 3 * Gap;

        /// <summary>Back from a fight, the slots' keys wait this long (real seconds) and for their key to be let go first.</summary>
        public const float KeyCalm = 0.5f;

        public enum Spot { TopRight, BottomCentre }

        /// <summary>Where the row sits: under the Menu button, right-aligned with it (picked; see the report of 2026-12-07), or bottom centre.</summary>
        public static Spot Where = Spot.TopRight;

        /// <summary>The row's top-left corner (design px) for a spot.</summary>
        public static Vector2 Corner(Spot spot) => spot == Spot.TopRight
            ? new Vector2(Design.Width - 16 - Width, 252)
            : new Vector2((Design.Width - Width) / 2, Design.Height - 14 - Size);

        public readonly VisualElement Root;
        readonly FeltButton[] slots = new FeltButton[4];
        readonly Action[] runs;
        readonly VisualElement[] tags = new VisualElement[4];
        readonly string[] tagShown = new string[4];
        readonly Label[] counts = new Label[4];
        readonly string[] shown = new string[4];
        VisualElement sweep, pipRow;
        VisualElement[] pips = new VisualElement[0];

        /// <param name="runs">What each slot does (the room's own code for the dash, a health potion, a mana potion, the Recall question).</param>
        /// <param name="tips">Each slot's hover note (title, one line), read when it opens.</param>
        public QuickBar(VisualElement parent, Action[] runs, Func<(string title, string body)>[] tips, Spot? spot = null)
        {
            this.runs = runs;
            Root = new VisualElement { name = "quick bar", pickingMode = PickingMode.Ignore };
            var at = Corner(spot ?? Where);
            Ui.Place(Root, at.x, at.y);
            Ui.Size(Root, Width, Size);
            for (int i = 0; i < 4; i++)
            {
                var index = i;
                var b = new FeltButton(Root, i * (Size + Gap) + Size / 2, Size / 2, "", () => runs[index]?.Invoke(), Size, Size, seed: 61 + i);
                b.name = "quick slot " + Actions[i];
                if (i == 0) DashMark(b);
                else Picture(b, i == 1 ? "icon_health_potion" : i == 2 ? "icon_mana_potion" : "icon_recall_scroll");
                if (i > 0)
                {
                    var n = new Label("") { pickingMode = PickingMode.Ignore, name = "count" };
                    n.style.position = Position.Absolute;
                    n.style.right = 4;
                    n.style.bottom = 1;
                    n.style.fontSize = 16;
                    n.style.color = Felt.Brown;
                    n.style.marginLeft = n.style.marginRight = n.style.marginTop = n.style.marginBottom = 0;
                    n.style.paddingLeft = n.style.paddingRight = n.style.paddingTop = n.style.paddingBottom = 0;
                    Fonts.Heavy(n);
                    b.Add(n);
                    counts[i] = n;
                }
                if (tips != null && tips[i] != null) Tooltip.Attach(b, tips[i]);
                slots[i] = b;
            }
            DashRest = slots[0].style.left.value.value;
            BuildDashState(slots[0]);
            RefreshKeys();
            parent?.Add(Root);
        }

        public FeltButton Slot(int i) => slots[i];

        /// <summary>Takes slot `i` off the bar (the mana slot while fights are block fights); the slots after it move left.</summary>
        public void HideSlot(int i)
        {
            if (slots[i].style.display == DisplayStyle.None) return;
            slots[i].style.display = DisplayStyle.None;
            for (int j = i + 1; j < slots.Length; j++)
                slots[j].style.left = slots[j].style.left.value.value - (Size + Gap);
        }

        /// <summary>Slot `i`'s key or click: its action (a key also runs it on an off slot, which says why: "HP is full").</summary>
        public void Use(int i) => runs[i]?.Invoke();

        // --- Keys held over from a fight (a 1 pressed for Attack as the fight ends must not drink a potion) ---

        double keysBackAt = double.NegativeInfinity;
        readonly bool[] letGo = { true, true, true, true };

        /// <summary>
        /// Whether a slot's key press counts: `sinceBack` real seconds after the room came back from a fight (huge when
        /// it didn't), and `letGo`: the key was seen up since then. A click on a slot never asks.
        /// </summary>
        public static bool KeyAllowed(double sinceBack, bool letGo) => sinceBack >= KeyCalm && letGo;

        /// <summary>The room came back from a fight at real time `now`: the four keys wait (KeyAllowed).</summary>
        public void HoldKeys(double now)
        {
            keysBackAt = now;
            for (int i = 0; i < letGo.Length; i++) letGo[i] = false;
        }

        /// <summary>Every frame: which slots' keys are up now (the raw key, not Controls.Held, which reads false while typing).</summary>
        public void WatchKeys(Func<int, bool> down)
        {
            for (int i = 0; i < letGo.Length; i++)
                if (!letGo[i] && !down(i)) letGo[i] = true;
        }

        /// <summary>Does a press of slot `i`'s key count at real time `now`?</summary>
        public bool KeyLets(int i, double now) => KeyAllowed(now - keysBackAt, letGo[i]);

        public bool Shown
        {
            get => Root.style.display != DisplayStyle.None;
            set => Root.style.display = value ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>The key tags follow Options (redrawn only when a key changed).</summary>
        public void RefreshKeys()
        {
            for (int i = 0; i < 4; i++)
            {
                var text = TagText(Actions[i]);
                if (text == tagShown[i]) continue;
                tagShown[i] = text;
                tags[i]?.RemoveFromHierarchy();
                tags[i] = Felt.SewnButton(slots[i], -7, -9, text);
            }
        }

        /// <summary>A slot's key as its tag reads: the key's printed name ("Space", "1"), Shift for either Shift.</summary>
        public static string TagText(string action)
        {
            var key = Controls.KeyOf(action);
            if (key == UnityEngine.InputSystem.Key.LeftShift || key == UnityEngine.InputSystem.Key.RightShift) return "Shift";
            return Controls.Label(action);
        }

        /// <summary>The tag drawn on slot `i` (tests and pictures).</summary>
        public string TagOf(int i) => tags[i]?.Q<Label>()?.text;

        /// <summary>An item slot: "x{count}", off when it can't be used now (none left, HP full, no scroll to read here).</summary>
        public void SetItem(int i, int count, bool on)
        {
            var s = $"{count}|{on}";
            if (s == shown[i]) return;
            shown[i] = s;
            counts[i].text = $"x{count}";
            slots[i].SetEnabled(on);
        }

        public string CountOf(int i) => counts[i]?.text;

        /// <summary>
        /// The dash slot: off (faded) until a burst can start; where monsters roam, a pip per charge under the mark, and
        /// with no charge left a shade over the slot that draws back as the next one returns.
        /// </summary>
        public void SetDash(Rules.Dash dash)
        {
            if (dash == null) return;
            var s = DashLook(dash);
            pipRow.style.display = dash.Free ? DisplayStyle.None : DisplayStyle.Flex;
            for (int i = 0; i < pips.Length; i++)
            {
                var f = i < dash.Charges ? 1 : i == dash.Charges ? (float)dash.Fill : 0;
                pips[i].style.scale = new Scale(new Vector3(f, f, 1));
                pips[i].style.opacity = i < dash.Charges ? 1 : 0.6f;
            }
            sweep.style.display = s.shade > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            sweep.style.height = Size * s.shade;
            if (shown[0] != s.on.ToString())
            {
                shown[0] = s.on.ToString();
                slots[0].SetEnabled(s.on);
            }
        }

        /// <summary>What the dash slot shows: on (a burst can start) and the shade's share of the slot (0: none; 1: a charge just spent).</summary>
        public static (bool on, float shade) DashLook(Rules.Dash dash) =>
            (dash.Ready, !dash.Free && dash.Charges <= 0 ? 1 - (float)dash.Fill : 0);

        /// <summary>No charge (or still in the gap): the dash slot gives a small shake, nothing else happens.</summary>
        public void Deny()
        {
            // Around the slot's place in the row (never its offset mid-shake): a second press stops the first shake.
            var b = slots[0];
            shake?.Stop();
            b.style.left = DashRest;
            shake = Anim.Float(0, 1, 0.28f, t => b.style.left = DashRest + Mathf.Sin(t * Mathf.PI * 4) * 5 * (1 - t), Ease.Linear)
                .OnComplete(() => b.style.left = DashRest);
        }

        Anim.Handle shake;

        /// <summary>The dash slot's left edge at rest (design px in the row), where a shake starts and ends.</summary>
        public float DashRest { get; private set; }

        void BuildDashState(VisualElement b)
        {
            sweep = new VisualElement { pickingMode = PickingMode.Ignore, name = "dash shade" };
            sweep.style.position = Position.Absolute;
            sweep.style.left = 3;
            sweep.style.right = 3;
            sweep.style.top = 3;
            sweep.style.height = 0;
            sweep.style.maxHeight = Size - 6;
            sweep.style.backgroundColor = new Color(Felt.Ink.r, Felt.Ink.g, Felt.Ink.b, 0.38f);
            Ui.Round(sweep, 6);
            sweep.style.display = DisplayStyle.None;
            b.Add(sweep);
            pipRow = new VisualElement { pickingMode = PickingMode.Ignore, name = "dash pips" };
            pipRow.style.position = Position.Absolute;
            pipRow.style.left = 0;
            pipRow.style.right = 0;
            pipRow.style.bottom = 4;
            pipRow.style.flexDirection = FlexDirection.Row;
            pipRow.style.justifyContent = Justify.Center;
            b.Add(pipRow);
            var max = Rules.Db.B?.Dash?.Charges ?? 2;
            pips = new VisualElement[max];
            for (int i = 0; i < max; i++)
            {
                const float ring = 11, dot = 6;
                var pip = new VisualElement { pickingMode = PickingMode.Ignore };
                pip.style.width = pip.style.height = ring;
                pip.style.marginLeft = pip.style.marginRight = 2;
                Ui.Round(pip, ring / 2);
                Ui.Border(pip, 1.5f, Felt.Gold);
                var fill = new VisualElement { pickingMode = PickingMode.Ignore };
                fill.style.position = Position.Absolute;
                fill.style.left = fill.style.top = (ring - 3 - dot) / 2;
                fill.style.width = fill.style.height = dot;
                Ui.Round(fill, dot / 2);
                fill.style.backgroundColor = Felt.Gold;
                pip.Add(fill);
                pipRow.Add(pip);
                pips[i] = fill;
            }
        }

        /// <summary>An item's own picture, centred a little above the count.</summary>
        static void Picture(VisualElement b, string art)
        {
            var icon = new VisualElement { pickingMode = PickingMode.Ignore, name = "slot icon" };
            icon.style.position = Position.Absolute;
            Ui.Place(icon, (Size - 40) / 2, 5);
            Ui.Size(icon, 40, 40);
            if (Art.Has(art)) icon.style.backgroundImage = new StyleBackground(Art.Get(art));
            b.Add(icon);
        }

        /// <summary>The dash's mark, drawn flat like the HUD: two ink chevrons with three speed lines trailing behind.</summary>
        static void DashMark(VisualElement b)
        {
            var mark = new VisualElement { pickingMode = PickingMode.Ignore, name = "dash mark" };
            mark.style.position = Position.Absolute;
            Ui.Place(mark, 10, 11);
            Ui.Size(mark, Size - 16, 36);
            mark.generateVisualContent += ctx =>
            {
                var p = ctx.painter2D;
                p.strokeColor = Felt.Brown;
                p.lineCap = LineCap.Round;
                p.lineJoin = LineJoin.Round;
                p.lineWidth = 4.5f;
                void Chevron(float x)
                {
                    p.BeginPath();
                    p.MoveTo(new Vector2(x, 8));
                    p.LineTo(new Vector2(x + 10, 18));
                    p.LineTo(new Vector2(x, 28));
                    p.Stroke();
                }
                Chevron(21);
                Chevron(31);
                p.lineWidth = 3;
                foreach (var (y, x0) in new[] { (11f, 6f), (18f, 2f), (25f, 6f) })
                {
                    p.BeginPath();
                    p.MoveTo(new Vector2(x0, y));
                    p.LineTo(new Vector2(15, y));
                    p.Stroke();
                }
            };
            b.Add(mark);
        }
    }
}
