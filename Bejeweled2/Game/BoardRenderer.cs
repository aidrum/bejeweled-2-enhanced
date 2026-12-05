using System.Globalization;
using Microsoft.Xna.Framework;

namespace Sexy;

// Original CBoardBej2 presentation, with resource/control ownership supplied by
// the host. The adapted Puzzle HUD is separate; board/effects/transitions share
// these passes, with its PC-only rock/bomb sprites bound by the host.
public sealed class BoardRenderer(BoardGemRenderer gems)
{
    public bool SuppressFrame; // Native board +0x3a61.
    public Font ScoreFont=Res.FONT_BIG_TEXT; // Native +0x33f4, constructor 0x000865fc.

    // Native 0x00071ac4, non-Puzzle HUD. Number separators come from the
    // original 0x0010ca14 grouping helper, not current OS number preferences.
    public void DrawHud(Graphics g,CBoardBej2State board)
    {
        if(board.PuzzleMode&&!board.CognitoMode)throw new InvalidOperationException("Puzzle uses its adapted HUD.");
        bool landscape=board.NativeAppWidth>board.NativeAppHeight;
        Font font=landscape && board.DisplayedScore>99999999?Res.FONT_TEXT:ScoreFont;
        string score=board.DisplayedScore<0?"":board.DisplayedScore.ToString("N0",CultureInfo.InvariantCulture);
        g.SetFont(font);g.SetColor(Color.White);g.DrawString(score,63-font.StringWidth(score)/2,30);
        string level="Level "+board.LevelDisplayNumber.ToString(CultureInfo.InvariantCulture);
        font=Res.FONT_TEXT;g.SetFont(font);
        g.DrawString(level,landscape?66-font.StringWidth(level)/2:315-font.StringWidth(level),landscape?55:30);
        if(board.EndlessMode && board.GameState!=9)
        {
            Image infinity=Res.IMAGE_INFINITY;
            g.SetColorizeImages(true);g.SetColor(new Color(255,255,255,160));
            int bottom=landscape?0:((Bejeweled2App)GlobalStaticVars.gSexyAppBase).Viewport.BottomOffset(board.NativeAppHeight);
            g.DrawImage(infinity,landscape?47:board.NativeAppWidth/2-infinity.mWidth/2,landscape?59:425+bottom);g.SetColorizeImages(false);
        }
    }

    // Native 0x00074808: frame/progress prefix and the original ordinary-board
    // piece passes. No host clipping is added: the native caller owns clipping.
    public void DrawBoard(Graphics g,CBoardBej2State board,TRect progress,bool noBack=false,bool noFront=false)
    {
        var grid=new TRect(board.SpawnOffset100,board.SpawnOffset104,board.BoardInputWidth,board.BoardInputHeight);
        g.mFastStretch=true;
        if((!board.PuzzleMode||board.CognitoMode)&&board.PauseCount==0 && !noFront)BoardFrameRenderer.DrawProgress(g,progress,board.ProgressPercent,board.TimerWarning);
        if(!noBack && !SuppressFrame&&!((Bejeweled2App)GlobalStaticVars.gSexyAppBase).SecretCodes.State.NoFrame)BoardFrameRenderer.DrawFrame(g,board.InputLayoutDirection,grid);
        if(board.TimerWarning && !noFront)BoardFrameRenderer.DrawTimerWarning(g,board.InputLayoutDirection,grid);
        g.mFastStretch=false;
        if(noFront)return;
        g.PushState();
        try
        {
            g.Translate(board.SpawnOffset100,board.SpawnOffset104);
            CPieceBej2[] ordered=board.GetPieceDrawOrder();board.PreparePieceLighting(ordered);
            foreach(CPieceBej2 piece in ordered)
            {
                if(!SpawningGemVisibility.Visible(board,piece))continue;
                gems.DrawBaseGem(g,board,piece);
                if(piece.Color<7&&!((Bejeweled2App)GlobalStaticVars.gSexyAppBase).SecretCodes.State.Oldskool)
                {using var scope=((Bejeweled2App)GlobalStaticVars.gSexyAppBase).SecretCodes.GemScope();gems.DrawRequests(g,board.BuildPieceLightingDraws(piece));}
            }
            foreach(CPieceBej2? piece in board.Grid)
                if(piece is not null&&SpawningGemVisibility.Visible(board,piece))gems.DrawRequests(g,board.BuildSparkleDraws(piece));
            gems.DrawRequests(g,board.BuildSelectionDraws());gems.DrawRequests(g,board.BuildHyperFlashDraws());
        }
        finally{g.PopState();}
    }

    // Native 0x00073248. The backdrop stays independent of the two opposing
    // interface translations. Controls are framework children in this path;
    // the explicit 0x00061360 call has no effect when its no-front argument is 1.
    public void DrawNormal(Graphics g,CBoardBej2State board,TRect progress,Action<Graphics> drawBackdrop,Action<Graphics>? drawHud=null)
    {
        int offset=(int)board.InterfaceCurve.GetOutVal();drawBackdrop(g);g.Translate(-offset,0);
        if(drawHud is null)DrawHud(g,board);else drawHud(g);
        if(!board.FieldA4)
        {
            g.Translate(unchecked(offset*2),0);DrawBoard(g,board,progress);g.Translate(-offset,0);
        }
        else DrawBoard(g,board,progress,false,true);
    }

    // Original root Draw 0x00073348 effects section. Native Points coordinates
    // are board-local; the enclosing Spawn translation must also be retained.
    public void DrawEffects(Graphics g,CBoardBej2State board)
    {
        if(board.PauseCount==board.VisiblePauseCount && board.PauseCount!=0)return;
        ((Bejeweled2App)GlobalStaticVars.gSexyAppBase).SecretCodes.DrawSnow(g,board);
        gems.DrawRequests(g,board.BuildParticleDraws());
        g.PushState();g.Translate(board.SpawnOffset100,board.SpawnOffset104);
        foreach(NativeScoreText text in board.ScoreTexts)
        {
            NativeTextDraw draw=text.Draw(Res.FONT_FLOAT_POINTS.GetAscent());
            g.SetFont(Res.FONT_FLOAT_POINTS);g.SetColor(new Color(draw.Color.R,draw.Color.G,draw.Color.B,draw.Color.A));
            g.DrawString(draw.Text,unchecked(text.X+draw.X),unchecked(text.Y+draw.Y));
        }
        g.PopState();gems.DrawTriangles(g,board.BuildLightningDraws());
    }

    // Root Draw 0x00073348 finish at 0x00073628/0x00073874. The transition
    // start sound is requested by Draw, not by the level-completion update.
    public static void FinishDraw(CBoardBej2State board,Action playWhirlpoolStart)
    {
        if(board.FieldCD5)board.FieldCD5=false;
        if(board.Field332C){playWhirlpoolStart();board.Field332C=false;}
    }

    // Native 0x00072184. The original transform calculations are shared Core
    // routines; push/pop and child drawing are platform services.
    public void DrawDropping(Graphics g,CBoardBej2State board,TRect progress,Action<Graphics> drawBackdrop,Action<Graphics> drawControls,Vector2 anchorCorrection=default)
    {
        // The native function resets brightness before drawing the backdrop.
        var passes=board.BuildDroppingDraws();drawBackdrop(g);DrawPasses(g,board,progress,drawControls,passes,anchorCorrection);
    }

    // Native 0x000725a4. A loading Hyperspace widget covers the backdrop; the
    // foreground/black-hole passes still execute in their original order.
    public void DrawWhirlpool(Graphics g,CBoardBej2State board,TRect progress,Image backdrop,Action<Graphics> drawControls,bool backgroundDrawn=false)
    {
        var app=(Bejeweled2App)GlobalStaticVars.gSexyAppBase;var viewport=app.Viewport;
        // The native mesh samples the ordinary still image. Keep animated
        // cheat backdrops underneath the portal instead of exposing that image.
        bool animated=app.SecretCodes.ReplacesTransitionBackdrop;
        if(animated&&!backgroundDrawn)viewport.DrawBackground(g,backdrop);
        bool pushed=viewport.PushSceneTransform();
        var mapping=viewport.BackdropSceneMapping(backdrop,board.NativeAppWidth,board.NativeAppHeight);
        try
        {
        if(!animated&&board.LevelCompleteWidget?.Loading!=true)
            foreach(NativeTextureTriangle triangle in board.BuildWhirlpoolBackdropDraws())
                g.DrawTriangleTex(Vertex(triangle.A),Vertex(triangle.B),Vertex(triangle.C),Color.White,Graphics.DrawMode.DRAWMODE_NORMAL,backdrop);
        // Loading marks the tunnel interior after its full-screen entrance.
        // Normally the emerging still image covers the entrance portal. The
        // replacement backdrops omit that image, so retire the portal here.
        if(!animated||board.LevelCompleteWidget?.Loading!=true)gems.DrawRequests(g,board.BuildBlackHoleDraws());
        }
        finally{if(pushed)Graphics.PopTransform();}
        DrawPasses(g,board,progress,drawControls,board.BuildWhirlpoolForegroundDraws());
        TriVertex Vertex(NativeTextureVertex value)=>new(value.X,value.Y,mapping.X+value.U*mapping.Z,mapping.Y+value.V*mapping.W);
    }

    private void DrawPasses(Graphics g,CBoardBej2State board,TRect progress,Action<Graphics> drawControls,IReadOnlyList<NativeBoardTransformDraw> passes,Vector2 anchorCorrection=default)
    {
        foreach(NativeBoardTransformDraw pass in passes)
        {
            float[] m=pass.Transform.Values;
            var matrix=new Matrix(m[0],m[3],0,m[6],m[1],m[4],0,m[7],0,0,1,0,m[2]+anchorCorrection.X,m[5]+anchorCorrection.Y,0,m[8]);
            var transform=new XnaTransform2D(matrix);
            Graphics.PushTransform(ref transform,true);g.Translate(pass.TranslateX,pass.TranslateY);
            try
            {
                if(pass.Pass==NativeBoardDrawPass.Board)DrawBoard(g,board,progress);
                else if(pass.Pass==NativeBoardDrawPass.Hud){if(!board.PuzzleMode||board.CognitoMode)DrawHud(g,board);}
                else drawControls(g);
            }
            finally{g.Translate(-pass.TranslateX,-pass.TranslateY);Graphics.PopTransform();}
        }
    }
}
