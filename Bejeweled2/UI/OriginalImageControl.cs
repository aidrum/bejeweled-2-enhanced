using Microsoft.Xna.Framework;

namespace Sexy;

// Original ImageControl ctor0xd30e8 / Draw0xd3130. The shared image remains
// resource-owned; this widget owns only its original bounds/motion/style.
public sealed class OriginalImageControl : OriginalInterfaceControl
{
    private readonly Image image;
    private readonly int style;
    public OriginalImageControl(Image image,int style=0)
    {this.image=image;this.style=style;Resize(0,0,image.mWidth,image.mHeight);}
    public override void Draw(Graphics g)
    {
        base.Draw(g);g.SetColor(new Color(255,255,255,(int)(Motion.Opacity*255f)));g.SetColorizeImages(true);
        if(style==0)g.DrawImageBox(new TRect(0,0,mWidth,mHeight),image);
        else if(style==1)g.DrawImage(image,(mWidth-image.mWidth)/2,(mHeight-image.mHeight)/2);
    }
}
