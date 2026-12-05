using Microsoft.Xna.Framework;

namespace Sexy;

// Original mobile purple PodButton, uniformly reduced to the adapted HUD.
public sealed class OriginalPuzzleMapButton(int id,ButtonListener listener,string label="GALAXY MAP")
    :OriginalPodButton(id,listener,Res.IMAGE_SMALL_BUTTONS,new(0,52,105,52),Res.IMAGE_SMALL_BUTTON_RING,label,Res.FONT_BUTTON)
{
    protected override void ComputeFrames()
    {
        float scale=mHeight/(float)ring.mHeight;
        geometry.Width=(int)Math.Round(mWidth/scale);geometry.Height=ring.mHeight;
        geometry.NormalRect=new(mNormalRect.mX,mNormalRect.mY,mNormalRect.mWidth,mNormalRect.mHeight);
        geometry.ComputeFrames(new(0,0,ring.mWidth,ring.mHeight),new(mFont.StringWidth(mLabel),mFont.GetAscent(),mFont.GetHeight()));
    }
    public override void Draw(Graphics g)
    {
        float scale=mHeight/(float)ring.mHeight;
        Matrix local=Matrix.CreateScale(scale,scale,1);
        Matrix absolute=Matrix.CreateTranslation(-g.mTransX,-g.mTransY,0)*local*Matrix.CreateTranslation(g.mTransX,g.mTransY,0);
        // As with the PC bomb font, clip in the coordinates used before scale.
        TRect clip=g.mClipRect;Matrix inverse=Matrix.Invert(absolute);
        Vector2[] corners=[new(clip.mX,clip.mY),new(clip.mX+clip.mWidth,clip.mY),new(clip.mX,clip.mY+clip.mHeight),new(clip.mX+clip.mWidth,clip.mY+clip.mHeight)];
        var points=corners.Select(v=>Vector2.Transform(v,inverse)).ToArray();
        int left=(int)Math.Floor(points.Min(v=>v.X)),top=(int)Math.Floor(points.Min(v=>v.Y)),right=(int)Math.Ceiling(points.Max(v=>v.X)),bottom=(int)Math.Ceiling(points.Max(v=>v.Y));
        g.mClipRect=new(left,top,right-left,bottom-top);var transform=new XnaTransform2D(absolute);
        Graphics.PushTransform(ref transform,true);
        try{base.Draw(g);}finally{Graphics.PopTransform();g.mClipRect=clip;}
    }
}
