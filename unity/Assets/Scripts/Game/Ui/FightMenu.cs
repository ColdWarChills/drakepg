using System;

namespace Drakepg
{
    /// <summary>
    /// The fight's menu (Esc or the Menu button in a fight; BattleScreen holds the fight still while it is up): Resume,
    /// Options, Quit to title. Quitting drops the fight: nothing of it is saved.
    /// </summary>
    public static class FightMenu
    {
        const float W = 460, H = 336;

        /// <param name="resume">Also the X and Esc.</param>
        public static UiModal Open(Action resume, Action options, Action quit) => Still(() =>
        {
            var modal = new UiModal(W, H, "Menu", resume, log: "fight menu");
            var c = modal.Content;
            new UiButton(c, W / 2, 112, "Resume", resume, 300, 56, 22);
            new UiButton(c, W / 2, 182, "Options", options, 300, 56, 22);
            new UiButton(c, W / 2, 252, "Quit to title", quit, 300, 56, 22);
            Ui.Text(c, W / 2, 304, "This fight is not saved.", 17, Palette.TextDim, false, 0.5f, 0.5f);
            return modal;
        });

        /// <summary>
        /// Opens a window while the fight stands still (Anim.TimeScale 0): its fade-in and slide would hold at their
        /// first frame (see-through), so they are made under a throwaway tween owner, dropped, and the window shown as
        /// they would end.
        /// </summary>
        public static UiModal Still(Func<UiModal> make)
        {
            var owner = Anim.DefaultOwner;
            var token = new object();
            Anim.DefaultOwner = token;
            UiModal modal;
            try { modal = make(); }
            finally { Anim.DefaultOwner = owner; }
            Anim.Clear(token);
            modal.Root.style.opacity = 1;
            modal.Panel.style.top = (Design.Height - modal.Height) / 2;
            return modal;
        }
    }
}
