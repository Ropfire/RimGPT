using Verse;

namespace RimGPT
{
    public class FloatingMenuHandler : GameComponent
    {
        private bool windowShown;

        public FloatingMenuHandler(Game game)
        {
        }

        public override void ExposeData()
        {
            Scribe_Values.Look(ref windowShown, "windowShown", false);
        }

        public override void GameComponentTick()
        {
            if (windowShown) return;
            if (Current.Game == null) return;
            if (Find.WindowStack == null) return;

            ShowMenu();
        }

        private void ShowMenu()
        {
            var menu = new FloatingMenuWindow();
            Find.WindowStack.Add(menu);
            windowShown = true;
        }
    }
}
