using Microsoft.Xna.Framework;

namespace Sexy;

// MonoGame adapter for original Blitz root/HUD/overlay requests. Owning widgets
// supply the actual background and deferred-overlay queue.
// This adapter does not enable an unfinished Blitz destination.
public sealed class BlitzBoardRenderer(BlitzHudProcessState process)
{
    public void Draw(Graphics g,CBoardBej3Session session,Action<int> deferOverlay,
        Action<Graphics> drawBackground)
    {
        session.Draw(process,ForegroundCalls(g,session.Board,deferOverlay),()=>drawBackground(g));
        if(session.Board.Rare is {} rare&&session.Board.Int(0xb8)!=3)
        {
            var board=session.Board;var app=(Bejeweled2App)GlobalStaticVars.gSexyAppBase;
            bool landscape=app.mWidth>app.mHeight;var icon=BlitzRareResources.Image(rare.Gem switch
                {BlitzRareGem.Moonstone=>"INGAME_MOONSTONE",BlitzRareGem.Catseye=>"INGAME_CATSEYE",_=>"INGAME_PRISM"});
            double fade=(1d-board.CurveAt(0x159c).GetOutVal())*255d*(double)board.Float(0x1b8)*(double)board.Float(0x1b4);
            int x=(int)board.CurveAt(0x144).GetOutVal();g.PushState();g.Translate(board.Int(0x100),board.Int(0x104));
            if(board.CurveAt(0x144).OutMax<board.CurveAt(0x144).OutMin)g.Translate(-2*x,0);
            g.SetColorizeImages(true);g.SetColor(new Color(255,255,255,(int)fade));
            g.DrawImage(icon,landscape?-85:145,(landscape?191:350+app.Viewport.BottomOffset(app.mHeight))+(int)((float)icon.mHeight/2.3f)*3);g.PopState();
        }
    }

    public void DrawOverlay(Graphics g,CBoardBej3Session session,Action<int> deferOverlay)
    {
        var board=session.Board;
        if(board.Rare is not null&&board.Int(0xb8)!=3)
        {
            var app=(Bejeweled2App)GlobalStaticVars.gSexyAppBase;bool landscape=app.mWidth>app.mHeight;
            // DrawProxyWidget 1.5.5 0x7e9d4 expands its clip BEFORE the
            // rare passes. The otherwise unsized proxy's inherited clip is
            // too small for the Phoenix/baby/feathers below the board.
            g.PushState();g.SetClipRect(app.Viewport.CanvasRect(new(0,0,landscape?480:320,landscape?320:480)));
            g.Translate(board.Int(0x100),board.Int(0x104));BlitzRareRenderer.DrawOverlay(g,board);g.PopState();
        }
        session.DrawOverlay(BottomCalls(g,deferOverlay));
    }

    private static BlitzForegroundDrawCalls ForegroundCalls(Graphics g,CBoardBej3State board,Action<int> deferOverlay)
    {
        var gems=new BlitzGemDrawCalls(BottomCalls(g,deferOverlay,board.Tick),key=>Res.NativeImages[key].mNumRows*Res.NativeImages[key].mNumCols,
            key=>{var image=Res.NativeImages[key];return new(image.mWidth/image.mNumCols,image.mHeight/image.mNumRows);},
            (key,x,y)=>g.DrawImageF(BlitzGemArtwork.Image(key),x,y),(key,x,y,angle)=>g.DrawImageRotated(BlitzGemArtwork.Image(key),x,y,angle))
            {PhoenixPiece=(piece,opacity)=>BlitzRareRenderer.DrawPiece(g,board,piece,opacity),
                VisiblePiece=piece=>SpawningGemVisibility.Visible(board,piece),
                StarGemArtwork=((Bejeweled2App)GlobalStaticVars.gSexyAppBase).Preferences.IosGraphics?null:
                    (piece,opacity)=>((Bejeweled2App)GlobalStaticVars.gSexyAppBase).BlitzStarGems.Draw(g,board,piece,opacity)};
        return new(gems,fast=>g.mFastStretch=fast,
            (progress,warning)=>board.DrawProgressNative(progress,warning,gems.Graphics,fast=>g.mFastStretch=fast),
            (key,x,y,r)=>g.DrawImageF(BlitzGemArtwork.Image(key),x,y,new TRect(r.X,r.Y,r.Width,r.Height)),
            storm=>board.LightningStormData(storm).DrawNative(gems.Graphics.Color,
                (a,b,c)=>g.DrawTriangle(new TriVertex(a.X,a.Y),new TriVertex(b.X,b.Y),new TriVertex(c.X,c.Y),g.mColor,g.mDrawMode)))
            {RareEffects=()=>BlitzRareRenderer.DrawBoard(g,board)};
    }

    private static BlitzBoardDrawCalls BottomCalls(Graphics g,Action<int> deferOverlay,int? hypercubeTick=null)
    {
        var app=(Bejeweled2App)GlobalStaticVars.gSexyAppBase;
        return Calls(g,deferOverlay,hypercubeTick) with{PortraitBottomOffset=app.mWidth>app.mHeight?0:app.Viewport.BottomOffset(app.mHeight)};
    }
    public static BlitzBoardDrawCalls Calls(Graphics g,Action<int> deferOverlay,int? hypercubeTick=null)=>new(
        g.Translate,g.PushState,g.PopState,g.SetDrawMode,g.SetColorizeImages,
        color=>g.SetColor(new Color(color.R,color.G,color.B,color.A)),
        key=>g.SetFont(Font(key)),(key,text)=>Font(key).StringWidth(text),
        g.DrawString,(key,x,y)=>g.DrawImage(BlitzGemArtwork.Image(key),x,y),
        (key,x,y,frame)=>
        {
            // Keep the native DrawHypergem call/counter mutations intact.
            // Only substitute its image submission at the graphics boundary.
            var app=(Bejeweled2App)GlobalStaticVars.gSexyAppBase;
            if(key==0x2f6194&&hypercubeTick is int tick&&app.Preferences.PcHypercube)
                app.GemRenderer.PcHypercubes.Draw(g,x,y,40,tick,g.mColor,sourceFrame:frame,artwork:BlitzGemArtwork.Image(key));
            else g.DrawImageCel(BlitzGemArtwork.Image(key),x,y,frame);
        },
        (key,x,y,r)=>g.DrawImage(BlitzGemArtwork.Image(key),x,y,new TRect(r.X,r.Y,r.Width,r.Height)),
        (key,x,y,w,h)=>g.DrawImage(BlitzGemArtwork.Image(key),x,y,w,h),
        r=>g.SetClipRect(CanvasRect(r)),r=>g.FillRect(CanvasRect(r)),deferOverlay,
        key=>new(Res.NativeImages[key].mWidth,Res.NativeImages[key].mHeight),NativeAtlasImageIds.Global,new(255,255,255,255));

    private static Font Font(uint key)=>Res.MobileFont(Res.MainResourceGlobals.First(entry=>entry.Address==key).Name);
    private static TRect CanvasRect(NativeSourceRect r)=>GlobalStaticVars.gSexyAppBase is Bejeweled2App app?
        app.Viewport.CanvasRect(r):new(r.X,r.Y,r.Width,r.Height);
}
