namespace Sexy;

public sealed class OriginalSparklyLogoWidget(BoardGemRenderer renderer) : Widget
{
    public NativeSparklyLogo State {get;}=new();
    public override void Resize(int x,int y,int width,int height)
    {
        base.Resize(x,y,width,height);State.X=x;State.Y=y;State.Width=width;State.Height=height;
    }
    public void SetLayout(int direction)=>State.SetLayout(direction);
    public void SlideIn(int direction,float start,float end)
    {
        State.ParentWidth=mParent.mWidth;State.ParentHeight=mParent.mHeight;State.SlideIn(direction,start,end);
    }
    public void FadeOut(float start,float end)=>State.FadeOut(start,end);
    public override void Update()
    {
        base.Update();State.Visible=mVisible;State.Update(Move);MarkDirty();
    }
    public override void Draw(Graphics g)
    {
        var draws=State.BuildDraws();var image=Res.IMAGE_MAINMENU_LOGO;
        var artwork=image.ResolveArtwork(g.UseArtworkOverrides);
        // Android's565x144 logo differs in aspect from iOS301x71. Keep
        // its full source artwork uniformly scaled inside the native box.
        float density=Math.Max(artwork.TexelScaleX,artwork.TexelScaleY);
        float sx=artwork.TexelScaleX/density,sy=artwork.TexelScaleY/density;
        if(sx==sy){renderer.DrawRequests(g,draws);return;}
        float left=(mWidth-image.mWidth*sx)*.5f,top=(mHeight-image.mHeight*sy)*.5f;
        foreach(var draw in draws)
        {
            if(draw.ImageGlobal==0x2f5ea8)
            {
                g.PushState();g.SetDrawMode(0);g.SetColorizeImages(true);
                g.SetColor(new Microsoft.Xna.Framework.Color(draw.Color.R,draw.Color.G,draw.Color.B,draw.Color.A));
                var matrix=new SexyMatrix3();matrix.m00=sx;matrix.m11=sy;matrix.m22=1;
                g.DrawImageMatrix(image,matrix,mWidth*.5f,mHeight*.5f);g.PopState();
            }
            else
            {
                // Map native sparkle anchor positions onto the fitted logo;
                // their own sprites, size, rotations and pulses stay native.
                var sparkle=Res.NativeImages[draw.ImageGlobal];
                int cx=sparkle.mWidth/2,cy=sparkle.mHeight/2;
                renderer.DrawRequests(g,[draw with{X=(int)Math.Round(left+(draw.X+cx)*sx-cx),Y=(int)Math.Round(top+(draw.Y+cy)*sy-cy)}]);
            }
        }
    }
}
