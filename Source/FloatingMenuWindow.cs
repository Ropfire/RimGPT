using UnityEngine;
using Verse;

namespace RimGPT
{
    public class FloatingMenuWindow : Window
    {
        public override Vector2 InitialSize => new Vector2(240f, 65f);

        public FloatingMenuWindow()
        {
            this.draggable = true;
            this.preventCameraMotion = false;
            this.focusWhenOpened = false;
            this.closeOnCancel = false;
            this.closeOnAccept = false;
            this.layer = WindowLayer.GameUI;
        }

        protected override void SetInitialSizeAndPosition()
        {
            windowRect = new Rect(UI.screenWidth - InitialSize.x - 20f, UI.screenHeight / 2f, InitialSize.x, InitialSize.y);
        }

        public override void DoWindowContents(Rect inRect)
        {
            float btnWidth = 100f;
            float btnHeight = 30f;
            float totalWidth = btnWidth * 2f + 10f;
            float startX = (inRect.width - totalWidth) / 2f;

            Rect loreBtnRect = new Rect(startX, 10f, btnWidth, btnHeight);
            Rect chatBtnRect = new Rect(startX + btnWidth + 10f, 10f, btnWidth, btnHeight);

            if (Widgets.ButtonText(loreBtnRect, "Лорбук"))
            {
                ModMain.OpenLorebook();
            }

            if (Widgets.ButtonText(chatBtnRect, "Советник"))
            {
                ModMain.OpenChat();
            }
        }
    }
}
