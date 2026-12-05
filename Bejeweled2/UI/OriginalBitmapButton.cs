using Microsoft.Xna.Framework;

namespace Sexy;

// Native bitmap PodImageButton ctor0x588bc/0x58ab4 and Draw0x568ac, used by
// Blitz Play/Back/Info/Add Coins. These callers pass no ring or text and use
// complete normal/selected bitmaps with zero cell offsets, not nine-slices.
public class OriginalBitmapButton : OriginalInterfaceButton
{
    private Image normal,selected;
    public OriginalBitmapButton(int id,ButtonListener listener,Image normal,Image selected,string label="",Font? font=null):base(id,listener)
    {this.normal=normal;this.selected=selected;mLabel=label;if(font is not null)SetFont(font);SetColor(0,Color.White);Resize(0,0,normal.mWidth,normal.mHeight);}
    // Facebook button0x5a5e4 exchanges images without changing widget geometry.
    public void SetImages(Image normal,Image selected){this.normal=normal;this.selected=selected;}
    public override void Draw(Graphics g)
    {
        g.SetColorizeImages(true);g.SetColor(new Color(255,255,255,unchecked((int)(Motion.Opacity*255f))));
        g.DrawImage(IsButtonDown()?selected:normal,0,0);
        // Label branch0x568ac, zero ring/cell offsets. Native ascent/6 uses
        // signed multiply-high0x2aaaaaab; font metrics here are nonnegative.
        int alpha=unchecked((int)(Motion.Opacity*255f));
        if(mLabel.Length!=0&&mFont is not null&&alpha!=0)
        {var color=GetColor(0);int ascent=mFont.GetAscent();g.SetFont(mFont);g.SetColor(new Color(color.R,color.G,color.B,alpha));
            g.DrawString(mLabel,(mWidth-mFont.StringWidth(mLabel))/2,(mHeight-1+ascent-ascent/6)/2);}
        g.SetColorizeImages(false);
    }
}
