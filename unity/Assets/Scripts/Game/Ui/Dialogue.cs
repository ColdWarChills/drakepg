using System;
using System.Collections.Generic;
using System.Linq;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>A button under a dialogue's last page. `Run` gets a `close` action that shuts the dialogue.</summary>
    public class DialogueAction
    {
        public string Label, Sublabel;
        public bool Enabled = true;
        public Action<Action> Run;

        public DialogueAction(string label, Action<Action> run, string sublabel = null, bool enabled = true)
        {
            Label = label;
            Run = run;
            Sublabel = sublabel;
            Enabled = enabled;
        }
    }

    /// <summary>NPC dialogue and narration boxes (openDialogue / openNarration in src/ui/panels.ts).</summary>
    public static class Dialogue
    {
        /// <summary>NPC dialogue box. Pages through `lines` (default: the NPC's own), then shows the actions.</summary>
        public static UiModal Open(NpcDef npc, List<DialogueAction> actions, List<string> lines = null) =>
            PagedText($"{npc.Name}, {npc.Title}", lines ?? npc.Dialogue, actions, "Goodbye", "dialogue:" + npc.Id);

        /// <summary>Narration with no speaker: a note you read, a campfire. Same box as dialogue.</summary>
        public static UiModal Narration(string title, List<string> lines, List<DialogueAction> actions = null, string closeLabel = "Close") =>
            PagedText(title, lines, actions ?? new List<DialogueAction>(), closeLabel, "narration");

        // A page's text starts at TextTop; the buttons' middle is at ButtonY (lower when the card has grown).
        const float TextTop = 80, ButtonY = 250, ButtonH = 60;

        static UiModal PagedText(string title, List<string> lines, List<DialogueAction> actions, string closeLabel, string log)
        {
            var modal = new UiModal(860, 320, title, log: log);
            var line = 0;
            if (lines == null || lines.Count == 0) lines = new List<string> { "" };
            var made = new List<UiButton>();

            Label Page(VisualElement parent, string words)
            {
                var t = Ui.Text(parent, 50, TextTop, words, 23, wrap: 760);
                t.style.unityParagraphSpacing = 6;
                return t;
            }

            // The card is sized once, for its tallest page: every page is laid out unseen, and when one runs into the key
            // tags the card grows and the buttons move down (the same rule on every talk; short talks keep their size).
            foreach (var words in lines.Distinct())
            {
                var probe = Page(modal.Panel, words);
                probe.style.visibility = Visibility.Hidden;
                probe.RegisterCallback<GeometryChangedEvent>(_ =>
                {
                    modal.Grow(UiModal.PushFor(TextTop + probe.layout.height, ButtonY - ButtonH / 2 + modal.Grown));
                    foreach (var b in made) b.style.top = ButtonY - ButtonH / 2 + modal.Grown;
                    probe.RemoveFromHierarchy();
                });
            }

            void Render()
            {
                modal.Clear();
                var c = modal.Content;
                Page(c, lines[line]);
                var isLast = line >= lines.Count - 1;
                var buttons = isLast
                    ? new List<DialogueAction>(actions) { new DialogueAction(closeLabel, _ => modal.Close()) }
                    : new List<DialogueAction> { new DialogueAction("Next", _ => { line += 1; Render(); }) };
                const float width = 220, gap = 16;
                var total = buttons.Count * width + (buttons.Count - 1) * gap;
                made.Clear();
                for (int i = 0; i < buttons.Count; i++)
                {
                    var b = buttons[i];
                    var x = (860 - total) / 2 + width / 2 + i * (width + gap);
                    var btn = new UiButton(c, x, ButtonY + modal.Grown, b.Label, () => b.Run(() => modal.Close()), width, ButtonH, 20, b.Sublabel);
                    if (!b.Enabled) btn.SetEnabled(false);
                    made.Add(btn);
                }
                // Keys: E / Space / Enter press the main button (Next; on the last page the first action that can be
                // taken, else the close button), Esc the close button.
                var main = MainButton(buttons.Select(b => b.Enabled).ToList(), isLast);
                UiKeys.Confirm(made[main]);
                if (isLast && main != made.Count - 1) UiKeys.Cancel(made[made.Count - 1]);
            }

            // Esc on an earlier page goes to the last one (where Accept, Browse wares or Rest wait), not out of the talk.
            modal.OnEscape = () =>
            {
                if (line >= lines.Count - 1) return false;
                line = lines.Count - 1;
                Render();
                return true;
            };
            Render();
            return modal;
        }

        /// <summary>
        /// Which of a talk page's buttons the confirm keys press: Next on an earlier page; on the last page the first action
        /// that can be taken (Browse wares, Accept, Rest), else the last button (Goodbye / Close).
        /// </summary>
        public static int MainButton(IList<bool> enabled, bool isLast)
        {
            if (!isLast) return 0;
            for (int i = 0; i < enabled.Count - 1; i++)
                if (enabled[i]) return i;
            return enabled.Count - 1;
        }
    }
}
