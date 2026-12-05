using Microsoft.Xna.Framework;

namespace Sexy;

// Shared graphics binding for the original circle reveal. Ordinary/Puzzle
// PC backdrops use identical crop, white tint and normal/additive boundaries.
public static class OriginalBoardIntroRenderer
{
    public static void Draw(Graphics g,Bejeweled2App app,NativeBoardIntro intro,int tick,Image image,Image? previous=null)
    {
        g.PushState();g.SetColorizeImages(false);g.SetDrawMode(0);g.SetColor(Color.White);
        try
        {
            bool animated=app.SecretCodes.ReplacesTransitionBackdrop;
            intro.Draw(tick,app.mWidth,app.mHeight,
                ()=>{if(animated)app.Viewport.DrawBackground(g,image);else if(previous is null)app.DrawDefaultMenuBackdrop(g);else app.Viewport.DrawBackground(g,previous);},
                ()=>new(app.mWidth,app.mHeight),(d,s)=>{if(!animated)app.Viewport.DrawBackdropRegion(g,image,Rect(d),Rect(s));},
                (d,s)=>app.Viewport.DrawSceneImage(g,Res.IMAGE_FIRE_RING,Rect(d),Rect(s)),g.SetDrawMode,b=>g.mFastStretch=b);
        }
        finally{g.PopState();}
    }
    private static TRect Rect(NativeSourceRect r)=>new(r.X,r.Y,r.Width,r.Height);
}
