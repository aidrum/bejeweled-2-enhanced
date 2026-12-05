using Microsoft.Xna.Framework;
using System.Text.Json;

namespace Sexy;

// Native generated image and graphics adapter for the board's base gem passes.
// Subsequent original shine/sparkle/selection passes remain separate.
public sealed class BoardGemRenderer : IDisposable
{
    private MemoryImage? powerCache;
    private MemoryImage? highResolutionPowerCache;
    private Image? puzzleSprites;
    private Font? puzzleBombFont;
    private TRect rockSource,bombSource;
    public PcHypercubeRenderer PcHypercubes {get;}=new();
    public void SetPuzzleSprites(Image? image,Font? bombFont=null)
    {
        puzzleSprites=image;puzzleBombFont=bombFont;
        if(image is null)return;
        using var json=JsonDocument.Parse(ContentFS.ReadAllBytes("images/Game2.json"));
        TRect Region(string name){var a=json.RootElement.GetProperty(name);return new(a[0].GetInt32(),a[1].GetInt32(),a[2].GetInt32(),a[3].GetInt32());}
        rockSource=Region("rock");bombSource=Region("bomb");
    }

    // GameApp 0x00036d40. Build outside a board/offscreen Draw so the shared
    // graphics backend can finish this target before returning to the screen.
    public void PreparePowerGemCache()
    {
        if(powerCache is not null)return;
        powerCache=BuildCache(1,false);
        highResolutionPowerCache=BuildCache(75f/40f,true);
        powerCache.ArtworkOverride=new Image(highResolutionPowerCache,0,0,400,280){TexelScaleX=75f/40f,TexelScaleY=75f/40f};
    }
    private static MemoryImage BuildCache(float scale,bool artwork)
    {
        var cache=new MemoryImage();cache.Create((int)(400*scale),(int)(280*scale));
        bool wasInFrame=Graphics.IsSpriteBatchBegun();
        Graphics g=Graphics.GetNew(cache);g.UseArtworkOverrides=artwork;
        // Android additive sheets use opaque black outside the gem. Keep
        // their emitted RGB while retaining the base gem's alpha silhouette.
        // The existing iOS cache (including Blitz) remains unchanged.
        g.PreserveAdditiveDestinationAlpha=artwork;
        var transform=new XnaTransform2D(Matrix.CreateScale(scale,scale,1));Graphics.PushTransform(ref transform,true);
        try
        {
            g.Clear(Color.Transparent);
            Image[] gems=[Res.IMAGE_GEM0,Res.IMAGE_GEM1,Res.IMAGE_GEM2,Res.IMAGE_GEM3,Res.IMAGE_GEM4,Res.IMAGE_GEM5,Res.IMAGE_GEM6];
            for(int color=0;color<7;color++)for(int intensity=0;intensity<10;intensity++)
            {
                int x=intensity*40,y=color*40,shade=(int)(((intensity+1)/10f)*255f);
                g.DrawImage(gems[color],x,y,new TRect(0,0,40,40));
                g.SetDrawMode(1);g.SetColorizeImages(true);g.SetColor(new Color(shade,shade,shade));
                g.DrawImage(Res.IMAGE_GEM_ADD,x,y,new TRect(0,y,40,40));
                g.SetColorizeImages(false);g.SetDrawMode(0);
            }
        }
        finally{Graphics.PopTransform();g.EndOffscreen(wasInFrame);}
        return cache;
    }

    public void DrawBaseGem(Graphics g,CBoardBej2State board,CPieceBej2 piece)
    {
        var codes=((Bejeweled2App)GlobalStaticVars.gSexyAppBase).SecretCodes;
        if(codes.DrawOldGem(g,board,piece))
        {DrawRequests(g,board.BuildPowerGemEffectDraws(piece));return;}
        using var gemScope=piece.Color is >=0 and <7?codes.GemScope():default(PcSecretPresentation.Scope?);
        if(piece.Color==10&&((Bejeweled2App)GlobalStaticVars.gSexyAppBase).Preferences.PcHypercube)
        {
            float fade=piece.EffectNum==1?1f-piece.EffectPercent:1f;
            PcHypercubes.Draw(g,(int)piece.X,(int)piece.Y,40,board.Tick,
                new Color(255,255,255,(int)(board.GemShowPercent*board.PauseFade*fade*255f)),board.GemShowPercent);
            return;
        }
        if((board.PuzzleMode||board.LegacyScoreVariant)&&piece.Color is 8 or 9)
        {
            var sheet=puzzleSprites??throw new InvalidOperationException("Puzzle Game2 sprites are not bound.");
            int x=(int)piece.X,y=(int)piece.Y;
            g.PushState();g.SetDrawMode(0);g.SetColorizeImages(true);
            int alpha=(int)(board.PauseFade*board.GemShowPercent*255);
            g.SetColor(new Color(255,255,255,alpha));
            // PC DoUpdate0x5ab4d7 stores shake offsets in84-pixel gem units.
            // Scale only drawing, retaining native thresholds, timing and RNG.
            const float scale=40f/84f;
            var jitter=new XnaTransform2D(Matrix.CreateTranslation(piece.Int(0x68)*scale,piece.Int(0x6c)*scale,0));
            Graphics.PushTransform(ref jitter,true);
            try{g.DrawImage(sheet,new TRect(x,y,40,40),piece.Color==8?rockSource:bombSource);}
            finally{Graphics.PopTransform();}
            g.SetColorizeImages(false);
            if(piece.Color==9)
            {
                // PC Draw0x59df5c, 0x59ffe8..0x5a00da: original BombFont,
                // white tint preserving its green pixels, center42/baseline56.
                // The number stays at the piece position, without shake.
                var f=puzzleBombFont??throw new InvalidOperationException("PC BombFont is not bound.");
                string count=piece.BombCountdown.ToString(System.Globalization.CultureInfo.InvariantCulture);
                int originX=x+g.mTransX,originY=y+g.mTransY;
                var fontTransform=new XnaTransform2D(Matrix.CreateScale(scale,scale,1)*Matrix.CreateTranslation(originX*(1-scale),originY*(1-scale),0));
                // DrawImage clips glyph rectangles before the GPU transform.
                // Express the inherited clip in unscaled font coordinates so
                // PC-sized glyphs at board edges survive their40/84 reduction.
                TRect clip=g.mClipRect;
                int left=(int)Math.Floor(originX+(clip.mX-originX)/(double)scale),
                    top=(int)Math.Floor(originY+(clip.mY-originY)/(double)scale),
                    right=(int)Math.Ceiling(originX+(clip.mX+clip.mWidth-originX)/(double)scale),
                    bottom=(int)Math.Ceiling(originY+(clip.mY+clip.mHeight-originY)/(double)scale);
                g.mClipRect=new(left,top,right-left,bottom-top);
                Graphics.PushTransform(ref fontTransform,true);
                try{g.SetFont(f);g.SetColor(new Color(255,255,255,alpha));g.DrawString(count,x+42-f.StringWidth(count)/2,y+56);}
                finally{Graphics.PopTransform();g.mClipRect=clip;}
            }
            g.PopState();return;
        }
        DrawRequests(g,board.BuildBaseGemDraws(piece));
    }

    public void DrawRequests(Graphics g,IReadOnlyList<NativeGemDraw> draws)
    {
        foreach(NativeGemDraw draw in draws)
        {
            if(draw.ImageGlobal==uint.MaxValue)
            {
                g.SetDrawMode(draw.Additive?1:0);g.SetColor(new Color(draw.Color.R,draw.Color.G,draw.Color.B,draw.Color.A));
                g.FillRect(draw.X,draw.Y,draw.Source.Width,draw.Source.Height);g.SetDrawMode(0);continue;
            }
            Image image=draw.ImageGlobal==0?powerCache??throw new InvalidOperationException("Prepare the original power-gem cache before drawing."):
                Res.NativeImages[draw.ImageGlobal];
            g.SetColorizeImages(true);g.SetColor(new Color(draw.Color.R,draw.Color.G,draw.Color.B,draw.Color.A));
            g.SetDrawMode(draw.Additive?1:0);
            if(draw.Rotated)
            {
                if(draw.Source.Width>0 && draw.Source.Height>0)
                    g.DrawImageRotated(image,draw.X,draw.Y,draw.Angle,new TRect(draw.Source.X,draw.Source.Y,draw.Source.Width,draw.Source.Height));
                else g.DrawImageRotated(image,draw.X,draw.Y,draw.Angle);
            }
            else g.DrawImage(image,draw.X,draw.Y,new TRect(draw.Source.X,draw.Source.Y,draw.Source.Width,draw.Source.Height));
            g.SetColorizeImages(false);g.SetDrawMode(0);
        }
    }
    public void Dispose(){powerCache?.Dispose();powerCache=null;highResolutionPowerCache?.Dispose();highResolutionPowerCache=null;}

    public void DrawTriangles(Graphics g,IReadOnlyList<NativeTriangleDraw> triangles)
    {
        foreach(NativeTriangleDraw triangle in triangles)
            g.DrawTriangle(new TriVertex(triangle.A.X,triangle.A.Y),new TriVertex(triangle.B.X,triangle.B.Y),new TriVertex(triangle.C.X,triangle.C.Y),
                new Color(triangle.Color.R,triangle.Color.G,triangle.Color.B,triangle.Color.A),
                triangle.Additive?Graphics.DrawMode.DRAWMODE_ADDITIVE:Graphics.DrawMode.DRAWMODE_NORMAL);
        g.SetDrawMode(0);
    }
}
