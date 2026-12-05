using Microsoft.Xna.Framework;

namespace Sexy;

// Native PopCap/more-games button, constructor 0x000582ec, badge geometry
// 0x00056ae0 and Draw 0x00056528. The badge means new content, not a game hint.
public sealed class OriginalBadgePodButton(int id,ButtonListener listener)
    :OriginalPodIconButton(id,listener,Res.IMAGE_POPCAP_BUTTON)
{
    private bool badge;
    private int badgeX,badgeY;
    protected override void DrawPill(Graphics g)
    {
        // The supplied logo includes its own metal rim. Give its visible
        // circle the same52px footprint as the neighboring pause/options art.
        // Blitz retains the unmodified iOS graphic and native placement.
        if(g.UseArtworkOverrides)g.DrawImage(mButtonImage,new(geometry.PillFrame.X-4,geometry.PillFrame.Y-4,52,52),mNormalRect);
        else base.DrawPill(g);
    }
    public void SetBadge(bool value)
    {
        int width=Math.Max(mNormalRect.mWidth,ring.mWidth),height=Math.Max(mNormalRect.mHeight,ring.mHeight);
        badge=value;
        if(value)
        {
            Image image=Res.IMAGE_MORE_GAMES_NEW_CONTENT;
            badgeX=unchecked(width-unchecked(image.mWidth*3)/4);badgeY=unchecked(height-image.mHeight);
            width=unchecked(image.mWidth+badgeX);height=unchecked(image.mHeight+badgeY);
        }
        Resize(mX,mY,width,height);
    }
    public override void Draw(Graphics g)
    {
        base.Draw(g);
        if(!badge)return;
        g.SetColorizeImages(true);g.SetColor(new Color(255,255,255,(int)(Motion.Opacity*255f)));g.SetDrawMode(0);
        g.DrawImage(Res.IMAGE_MORE_GAMES_NEW_CONTENT,badgeX,badgeY);
    }
}
