using Microsoft.Xna.Framework;

namespace Sexy;

// User's cropped Pod/PodLit artwork, with the original PC reveal/highlight
// and thumbnail tint from0x5d1c27/0x5d2004. Hit bounds remain mobile-sized.
public sealed class PcPuzzleButton(int id,ButtonListener listener,PcPuzzleSprites sprites):ButtonWidget(id,listener)
{
    public PcPuzzlePodAnimation Animation {get;}=new();
    public bool Selected {get=>Animation.Selected;set=>Animation.Selected=value;}
    public bool Solved {get=>Animation.Solved;set=>Animation.SetSolved(value);}
    public int Thumbnail;
    public override void Update(){base.Update();Animation.Update();MarkDirty();}
    public override void Draw(Graphics g)
    {
        float size=Math.Min(mWidth,mHeight),cx=mWidth*.5f,cy=mHeight*.5f;
        float scale=size/sprites.Region("pod").mWidth;
        g.PushState();
        try
        {
            if(Animation.Lit<1f)sprites.DrawCentered(g,"pod",cx,cy,scale,new Color(255,255,255,(int)((1f-Animation.Lit)*255f)));
            if(Animation.Lit>0)sprites.DrawCentered(g,"podLit",cx,cy,scale,new Color(255,255,255,(int)(Animation.Lit*255f)));
            if(Animation.Highlight>0){var c=Animation.HighlightColor;sprites.DrawCentered(g,"podGlow",cx,cy,scale,new Color(c.R,c.G,c.B),additive:true);}
            var tint=Animation.ThumbnailTint;
            // Original preview's visible39px span is centered in its44px cache.
            sprites.DrawCentered(g,"thumb"+Thumbnail.ToString("D2"),cx+2.5f*scale,cy+2.5f*scale,scale,new Color(tint.R,tint.G,tint.B,tint.A));
        }
        finally{g.PopState();}
    }
}

// Cropped user sphere plus PC vapor/glow/WARP layers. The surrounding PC
// medallion/iris housing is omitted for the adapted mobile layout.
public sealed class PcPuzzleWarpButton(int id,ButtonListener listener,PcPuzzleSprites sprites):ButtonWidget(id,listener)
{
    public PcPuzzleWarpAnimation Animation {get;}=new();
    public bool Unlocked;
    private readonly PcPuzzleWarpCover cover=new(sprites);
    public override void Update(){base.Update();Animation.Update(mIsOver||IsButtonDown());cover.Update(Animation.Open);MarkDirty();}
    public override void Draw(Graphics g)
    {
        var background=sprites.Region("warpBackground");
        float scale=Math.Min((float)mWidth/background.mWidth,(float)mHeight/background.mHeight);
        float cx=mWidth*.5f,cy=mHeight*.5f;
        g.PushState();
        try
        {
            sprites.DrawCentered(g,"warpBackground",cx,cy,scale,Color.White);
            NativeColor c=Animation.VaporColor1;
            sprites.DrawMasked(g,"vapor1",cx,cy,scale,new Color(c.R,c.G,c.B),Animation.Tick*.01,additive:true);
            c=Animation.VaporColor2;
            sprites.DrawMasked(g,"vapor2",cx,cy,scale,new Color(c.R,c.G,c.B),-Animation.Tick*.02,additive:true);
            if(Animation.GlowAlpha>0)sprites.DrawMasked(g,"warpGlow",cx,cy,scale,new Color(255,255,255,(int)(Animation.GlowAlpha*255f)),fit:false);
            // PC Draw0x5d2004 restores normal blending before this final
            // lettering layer. Keep it opaque on the cropped mobile button.
            // Busy matches disable input, not the unlocked appearance.
            if(Unlocked&&Animation.ReadyAlpha>0)sprites.DrawCentered(g,"warpLabel",cx,cy,scale,new Color(255,255,255,(int)(Animation.ReadyAlpha*255f)));
            if(Animation.Open<1f)
            {
                g.SetColorizeImages(false);g.SetDrawMode(0);
                g.DrawImage(cover.Image,new TRect((int)(cx-background.mWidth*scale*.5f),(int)(cy-background.mHeight*scale*.5f),(int)(background.mWidth*scale),(int)(background.mHeight*scale)),new TRect(0,0,67,67));
            }
        }
        finally{g.PopState();}
    }
    public override void Dispose(){cover.Dispose();base.Dispose();}
}
