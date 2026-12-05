using Microsoft.Xna.Framework;

namespace Sexy;

// FancyTextWidget binding. Core owns the native composition and
// Draw arithmetic; fonts, child motion and MonoGame graphics are host services.
public sealed class OriginalFancyTextWidget(params Font[] fonts) : OriginalInterfaceControl
{
    public NativeFancyText? Composition;
    public static NativeFancyFont Metrics(int id,Font font)=>new(id,font.GetAscent(),font.GetHeight(),font.GetLineSpacing(),
        font.StringWidth,(c,p)=>font.CharWidthKern(unchecked((char)c),unchecked((char)p)));
    public override void Draw(Graphics g)
    {
        if(Composition is null)return;
        foreach(var draw in Composition.BuildDraws(Motion.Opacity))
        {
            g.SetColor(new Color(draw.Color.R,draw.Color.G,draw.Color.B,draw.Color.A));
            if(draw.Image!=0)
            {
                g.SetColorizeImages(true);
                if(draw.Frame<0)g.DrawImage(Res.NativeImages[draw.Image],draw.X,draw.Y);
                else g.DrawImageCel(Res.NativeImages[draw.Image],draw.X,draw.Y,draw.Frame);
            }
            else {g.SetFont(fonts[draw.Font]);g.DrawString(draw.Text,draw.X,draw.Y);}
        }
    }
}
