using Microsoft.Xna.Framework;

namespace Sexy;

// Native ImageWidget 0x000d30e8 / 0x000d3130. Mode 0 stretches the original
// nine-slice box, mode 1 centers the unscaled bitmap within the widget bounds.
public sealed class OriginalImageWidget : OriginalInterfaceControl
{
    public Image Image {get;}
    public int Mode {get;}
    public OriginalImageWidget(Image image,int mode=1){Image=image;Mode=mode;Resize(0,0,image.mWidth,image.mHeight);}
    public override void Draw(Graphics g)
    {
        g.SetColor(new Color(255,255,255,(int)(Motion.Opacity*255f)));g.SetColorizeImages(true);
        if(Mode==0)g.DrawImageBox(new TRect(0,0,mWidth,mHeight),Image);
        else if(Mode==1)g.DrawImage(Image,unchecked(mWidth-Image.mWidth)/2,unchecked(mHeight-Image.mHeight)/2);
    }
}
