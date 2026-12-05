using Microsoft.Xna.Framework;

namespace Sexy;

// Uniform presentation scaling around the original PodButton geometry,
// lettering, alpha and transition model. Mode dispatch remains unchanged.
public sealed class OriginalMainMenuModeButton(int id,ButtonListener listener,int cel,string label)
    :OriginalPodButton(id,listener,Res.IMAGE_MAINMENU_BUTTONS,new(0,cel*123,265,123),Res.IMAGE_MAINMENU_BUTTON_RING,label,Res.FONT_BIG_BUTTON)
{
    public float ContentScale {get;private set;}=1;
    private float hitWidth=265,hitHeight=123;
    private Image? labelImage;
    private TRect labelSource;
    public void SetLabel(string text,Image? image=null,TRect source=default)
    {mLabel=text;labelImage=image;labelSource=source;ComputeFrames();}
    protected override void DrawLabel(Graphics g)
    {
        if(labelImage is not null)
        {
            float scale=Math.Min(206f/labelSource.mWidth,45f/labelSource.mHeight);
            int width=(int)Math.Round(labelSource.mWidth*scale),height=(int)Math.Round(labelSource.mHeight*scale);
            g.DrawImage(labelImage,new((265-width)/2,(123-height)/2,width,height),labelSource);return;
        }
        base.DrawLabel(g);
    }
    public void SetArtwork(Image image,TRect source)
    {mButtonImage=image;mNormalRect=source;ComputeFrames();}
    public void SetPresentation(float scale,float width,float height)
    {
        ContentScale=scale;hitWidth=width;hitHeight=height;
        Resize(mX,mY,(int)Math.Round(265*scale),(int)Math.Round(123*scale));
    }
    protected override void ComputeFrames()
    {
        geometry.Width=265;geometry.Height=123;
        geometry.NormalRect=new(mNormalRect.mX,mNormalRect.mY,mNormalRect.mWidth,mNormalRect.mHeight);
        geometry.ComputeFrames(new(0,0,ring.mWidth,ring.mHeight),new(mFont.StringWidth(mLabel),mFont.GetAscent(),mFont.GetHeight()));
    }
    public override bool IsPointVisible(int x,int y)
    {
        // Exclude the source sprite's transparent halo so neighboring mode
        // rows cannot steal taps from the visible button above them.
        float left=(mWidth-hitWidth)*.5f,top=(mHeight-hitHeight)*.5f;
        return x>=left&&x<mWidth-left&&y>=top&&y<mHeight-top;
    }
    public override void Draw(Graphics g)
    {
        DrawScaled(g,ContentScale,()=>base.Draw(g));
    }
    internal static void DrawScaled(Graphics g,float scale,Action draw)
    {
        if(scale==1f){draw();return;}
        Matrix absolute=Matrix.CreateTranslation(-g.mTransX,-g.mTransY,0)*Matrix.CreateScale(scale,scale,1)*Matrix.CreateTranslation(g.mTransX,g.mTransY,0);
        TRect clip=g.mClipRect;Matrix inverse=Matrix.Invert(absolute);
        Vector2[] corners=[new(clip.mX,clip.mY),new(clip.mX+clip.mWidth,clip.mY),new(clip.mX,clip.mY+clip.mHeight),new(clip.mX+clip.mWidth,clip.mY+clip.mHeight)];
        var points=corners.Select(v=>Vector2.Transform(v,inverse)).ToArray();
        int left=(int)Math.Floor(points.Min(v=>v.X)),top=(int)Math.Floor(points.Min(v=>v.Y)),right=(int)Math.Ceiling(points.Max(v=>v.X)),bottom=(int)Math.Ceiling(points.Max(v=>v.Y));
        g.PushState();g.mClipRect=new(left,top,right-left,bottom-top);var transform=new XnaTransform2D(absolute);
        Graphics.PushTransform(ref transform,true);
        try{draw();}finally{Graphics.PopTransform();g.PopState();}
    }
}

// Resize the presentation, retaining the native105x52 pill/ring geometry.
// Narrowing its nine-slice frame alone makes the two rounded ends overlap.
public sealed class OriginalSecretToggleButton(int id,ButtonListener listener)
    :OriginalPodButton(id,listener,Res.IMAGE_SMALL_BUTTONS,new(0,52,105,52),Res.IMAGE_SMALL_BUTTON_RING,"?",Res.FONT_BUTTON)
{
    private float scale=1;
    public void SetPresentation(float value)
    {
        // The ring is taller than the pill/hit box. Allow its native halo to
        // extend outside this widget; the actual display still clips it.
        mClip=false;scale=value;Resize(mX,mY,(int)Math.Round(105*value),(int)Math.Round(52*value));
    }
    protected override void ComputeFrames()
    {
        geometry.Width=105;geometry.Height=52;geometry.NormalRect=new(0,52,105,52);
        geometry.ComputeFrames(new(0,0,ring.mWidth,ring.mHeight),new(mFont.StringWidth(mLabel),mFont.GetAscent(),mFont.GetHeight()));
    }
    public override void Draw(Graphics g)=>OriginalMainMenuModeButton.DrawScaled(g,scale,()=>base.Draw(g));
}
