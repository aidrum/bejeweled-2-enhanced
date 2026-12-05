using Microsoft.Xna.Framework;

namespace Sexy;

// Development-only content probe selected by --inspect-resources. This is not
// a replacement menu or gameplay screen and has no gameplay logic.
public sealed class ResourceInspectionWidget : Widget
{
    private int page;
    public override void MouseDown(int x, int y, int clicks) { page = (page + 1) % 3; MarkDirty(); }

    public override void Draw(Graphics g)
    {
        g.SetColor(Color.White);
        g.DrawImage(Res.Image("IMAGE_MAINMENU_BKG_PORTRAIT"), 0, 0);
        g.SetFont(Res.Font("FONT_TEXT"));
        g.DrawString("Original resource inspection", 8, 24);
        if (page == 0)
        {
            g.DrawImage(Res.IMAGE_MAINMENU_LOGO, 10, 32);
            Image[] gems = [Res.IMAGE_GEM0,Res.IMAGE_GEM1,Res.IMAGE_GEM2,Res.IMAGE_GEM3,Res.IMAGE_GEM4,Res.IMAGE_GEM5,Res.IMAGE_GEM6];
            for (int i = 0; i < gems.Length; i++) g.DrawImageCel(gems[i], 15 + (i % 4) * 76, 175 + i / 4 * 60, 0);
            string[] fonts = ["FONT_BUTTON", "FONT_TEXT", "FONT_BIG_TEXT", "FONT_STATS", "FONT_CURRENCY", "FONT_FLOAT_POINTS"];
            for (int i = 0; i < fonts.Length; i++)
            {
                g.SetFont(Res.Font(fonts[i]));
                g.DrawString("0123456789 AaZz", 10, 325 + i * 24);
            }
        }
        else
        {
            int first = (page - 1) * 70;
            for (int i = first; i < Math.Min(first + 70, Res.AtlasEntries.Length); i++)
            {
                Image image = Res.AtlasImages[i];
                int col = (i - first) % 7, row = (i - first) / 7;
                int width = Math.Min(40, image.GetCelWidth()), height = Math.Min(36, image.GetCelHeight());
                g.DrawImageCel(image, new TRect(6 + col * 45, 35 + row * 43, width, height), 0);
            }
        }
    }
}
