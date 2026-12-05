using Microsoft.Xna.Framework;

namespace Sexy;

// LabelWidget 0x00045cf0/0x00045994/0x00045a3c. No later Live text scale.
public sealed class OriginalLabelWidget : OriginalInterfaceControl
{
    public string Text;
    public readonly Font Font;
    public int Justification=-1,LineJustification=-1;
    public Insets ContentInsets=new(0,0,0,0);
    public OriginalLabelWidget(string text,Font font){Text=text;Font=font;mClip=false;SetColor(0,Color.Black);}
    public void SizeToFit()=>Resize(0,0,unchecked(Font.StringWidth(Text)+ContentInsets.mLeft+ContentInsets.mRight),unchecked(Font.GetHeight()+ContentInsets.mTop+ContentInsets.mBottom));
    public override void Draw(Graphics g)
    {
        int x=Justification switch
        {
            -1=>ContentInsets.mLeft,0=>unchecked(mWidth+ContentInsets.mLeft-ContentInsets.mRight-Font.StringWidth(Text))/2,
            1=>unchecked(mWidth-ContentInsets.mRight-Font.StringWidth(Text)),_=>0
        };
        int y=LineJustification switch
        {
            -1=>unchecked(ContentInsets.mTop+Font.GetAscent()),
            0=>unchecked(ContentInsets.mTop+(mHeight-ContentInsets.mTop-ContentInsets.mBottom-Font.GetHeight())/2+Font.GetAscent()),
            1=>unchecked(mHeight-ContentInsets.mBottom-Font.GetHeight()+Font.GetAscent()),_=>0
        };
        Color color=GetColor(0);int alpha=color.A;
        if(Motion.Opacity<1){alpha=(int)(Motion.Opacity*(float)alpha);g.SetColorizeImages(true);}
        g.SetFont(Font);g.SetColor(new Color(color.R,color.G,color.B,alpha));g.DrawString(Text,x,y);
    }
}
