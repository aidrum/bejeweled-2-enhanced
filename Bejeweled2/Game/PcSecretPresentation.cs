using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Sexy;

// Host services for the PC cheats. Source atlases are never mutated: UI
// render-target generation and NORMAL always retain the original artwork.
public sealed class PcSecretPresentation(Bejeweled2App app):IDisposable
{
    public PcSecretCodeState State {get;}=new();
    public bool ActiveInScene=>!app.IsBlitzArtwork&&(MenuVisible||app.SelectedMode!=MobileGameMode.Blitz&&app.CurrentBoard is not null);
    public bool ReplacesTransitionBackdrop=>ActiveInScene&&
        State.Backdrop!=PcSecretBackdrop.Normal;
    private readonly HashSet<Texture2D> backdrops=[];
    private readonly Dictionary<(Texture2D,bool),Image> filtered=[];
    private int revision=-1,gemDepth,backgroundDepth,lastBoardTick=-1;
    private CBoardBej2State? lastBoard;
    private PcStarfieldBackdrop? starfield;
    private PcSecretBackdrop starfieldKind;
    private Image? oldGems;
    private bool enabled;
    private int animationTick;
    public bool MenuVisible {get;private set;}
    private readonly PcChristmasSnow snow=CreateSnow();
    private static PcChristmasSnow CreateSnow()
    {var random=new MTRand(unchecked((uint)Environment.TickCount));return new(()=>unchecked((int)random.Next()));}
    public void RegisterBackdrop(Image image)=>backdrops.Add(image.Texture);
    public void BeginFrame()
    {
        enabled=true;
        if(revision!=State.ImageRevision){ClearFiltered();revision=State.ImageRevision;}
        foreach(var key in filtered.Keys.Where(k=>k.Item1.IsDisposed).ToArray())
        {filtered[key].Dispose();filtered.Remove(key);}
        backdrops.RemoveWhere(t=>t.IsDisposed);
        PrimitiveBatch.TextureResolver=Resolve;
    }
    public void EndFrame(){PrimitiveBatch.TextureResolver=null;enabled=false;}
    private Image Resolve(Image source)
    {
        if(!enabled||Graphics.IsOffscreen||backgroundDepth!=0||State.ImageCodes.Count==0||backdrops.Contains(source.Texture))return source;
        bool gem=gemDepth>0||IsGemImage(source);
        if(!gem&&State.ImageCodes.All(c=>c==PcImageCode.ColorSwap))return source;
        var key=(source.Texture,gem);
        if(filtered.TryGetValue(key,out var ready))return ready;
        var texture=source.Texture;var pixels=new Microsoft.Xna.Framework.Color[texture.Width*texture.Height];texture.GetData(pixels);
        for(int i=0;i<pixels.Length;i++)
        {
            var c=pixels[i];int a=c.A;
            if(a==0&&c.R==0&&c.G==0&&c.B==0)continue;
            // Additive sprites can carry RGB with zero alpha. Preserve that
            // convention; ordinary pixels use premultiplied-alpha storage.
            int divisor=a==0?255:a;
            uint input=(uint)(a<<24|Math.Min(255,c.R*255/divisor)<<16|Math.Min(255,c.G*255/divisor)<<8|Math.Min(255,c.B*255/divisor));
            uint output=State.Filter(input,gem);
            pixels[i]=new((byte)((output>>16&255)*divisor/255),(byte)((output>>8&255)*divisor/255),(byte)((output&255)*divisor/255),(byte)a);
        }
        var replacement=new Texture2D(texture.GraphicsDevice,texture.Width,texture.Height,false,SurfaceFormat.Color);replacement.SetData(pixels);
        ready=new(replacement);filtered.Add(key,ready);return ready;
    }
    private static bool IsGemImage(Image source)
    {
        // The PC callback changes the gem images themselves, so their Help
        // and Galaxy Map uses inherit the palette as well as the live board.
        ReadOnlySpan<uint> ids=[0x2f61b8,0x2f6190,0x2f61bc,0x2f61c0,0x2f61c4,0x2f61c8,0x2f61cc,
            0x2f61d4,0x2f61d8,0x2f61dc,0x2f61e0,0x2f61e4,0x2f61e8,0x2f61ec,0x2f62bc,0x2f62c4];
        foreach(uint id in ids)
            if(Res.NativeImages.TryGetValue(id,out var image)&&(ReferenceEquals(source,image)||ReferenceEquals(source,image.ArtworkOverride)))return true;
        return false;
    }
    public Scope GemScope()=>new(this,false);
    public Scope BackgroundScope()=>new(this,true);
    public readonly struct Scope:IDisposable
    {
        private readonly PcSecretPresentation owner;private readonly bool background;
        public Scope(PcSecretPresentation owner,bool background)
        {this.owner=owner;this.background=background;if(background)owner.backgroundDepth++;else owner.gemDepth++;}
        public void Dispose(){if(background)owner.backgroundDepth--;else owner.gemDepth--;}
    }
    public bool DrawOldGem(Graphics g,CBoardBej2State board,CPieceBej2 piece)
    {
        if(!State.Oldskool||piece.Color is <0 or >6)return false;
        oldGems??=app.GetImage("images/SecretCodes",true)??throw new IOException("Missing SecretCodes spritesheet.");
        using var scope=GemScope();
        int size=oldGems.mWidth/7;
        g.PushState();g.SetDrawMode(0);g.SetColorizeImages(true);
        try
        {
            // PC0x59df5c's OLDSKOOL branch scales its one static cel using
            // the collection counter instead of selecting shrink-sheet cels.
            int pcSize=piece.Shrinking?Math.Max(0,((6-piece.ShrinkSize)*84/7)&~1):84;
            float scale=40f/84f*pcSize/84f;
            var matrix=new SexyMatrix3();matrix.m00=matrix.m11=scale;matrix.m22=1;
            g.SetColor(new Color(255,255,255,(int)(255*board.PauseFade*board.GemShowPercent)));
            if(pcSize>0)g.DrawImageMatrix(oldGems,matrix,new TRect(piece.Color*size,0,size,size),piece.X+20,piece.Y+20);
        }
        finally{g.PopState();}
        return true;
    }
    public void Update(bool menuVisible)
    {
        MenuVisible=menuVisible;
        var board=app.CurrentBoard;if(!menuVisible&&app.SelectedMode==MobileGameMode.Blitz)return;
        if(board is not null)board.PcSecretSlomo=State.Slomo;
        if(!ReferenceEquals(board,lastBoard)){lastBoard=board;lastBoardTick=board?.Tick??0;}
        int steps=menuVisible?1:board is null?0:Math.Clamp(unchecked(board.Tick-lastBoardTick),0,16);
        if(board is not null)lastBoardTick=board.Tick;
        if(State.Backdrop!=starfieldKind)
        {starfield?.Dispose();starfield=null;starfieldKind=State.Backdrop;}
        for(int i=0;i<steps;i++)
        {
            animationTick=unchecked(animationTick+1);
            if(menuVisible||board?.PauseCount==0)snow.Update(State.Xmas);
            if(State.Backdrop!=PcSecretBackdrop.Normal)
            {starfield??=new(app,1,State.Backdrop==PcSecretBackdrop.Network);starfield.Update();}
        }
    }
    public bool DrawBackdrop(Graphics g,Image image,TRect frame)
    {
        if(!ActiveInScene)return false;
        using var scope=BackgroundScope();
        if(State.Backdrop!=PcSecretBackdrop.Normal)
        {
            if(State.Backdrop!=starfieldKind){starfield?.Dispose();starfield=null;starfieldKind=State.Backdrop;}
            starfield??=new(app,1,State.Backdrop==PcSecretBackdrop.Network);
            g.PushState();g.Translate(frame.mX,frame.mY);
            try{starfield.Draw(g,frame.mWidth,frame.mHeight);}finally{g.PopState();}
            return true;
        }
        return false;
    }
    // PC0x5983e3:40 horizontal strips,19 native pixels each, with the
    // top/bottom left undisturbed. This is distinct from the portal mesh.
    // PC0x5a2c1b draws the flat backdrop underneath these displaced strips.
    public void DrawNausea(Graphics g,Image image,TRect frame,TRect? source=null,float strength=3.5f)
    {
        if(!State.Nausea||!ActiveInScene)return;
        using var scope=BackgroundScope();
        var region=source??new TRect(0,0,image.mWidth,image.mHeight);
        for(int i=0;i<40;i++)
        {
            int y=i*19;if((uint)(y-81)>=659)continue;
            float phase=(float)(((animationTick+i*15)*2)*3.141590118408203/180.0);
            float offset=MathF.Sin(phase)*strength;
            float top=frame.mY+(y+offset)*frame.mHeight/768f,bottom=top+19*frame.mHeight/768f;
            float u=region.mX/(float)image.mWidth,right=(region.mX+region.mWidth)/(float)image.mWidth,
                v=(region.mY+y*region.mHeight/768f)/image.mHeight,end=(region.mY+(y+19)*region.mHeight/768f)/image.mHeight;
            var a=new TriVertex(frame.mX,top,u,v);var b=new TriVertex(frame.mX+frame.mWidth,top,right,v);
            var c=new TriVertex(frame.mX,bottom,u,end);var d=new TriVertex(frame.mX+frame.mWidth,bottom,right,end);
            g.DrawTriangleTex(a,b,c,Color.White,Graphics.DrawMode.DRAWMODE_NORMAL,image);
            g.DrawTriangleTex(b,d,c,Color.White,Graphics.DrawMode.DRAWMODE_NORMAL,image);
        }
    }
    public void Reset()
    {
        State.Reset();if(app.CurrentBoard is {} board)board.PcSecretSlomo=false;
        snow.Clear();
        starfield?.Dispose();starfield=null;starfieldKind=PcSecretBackdrop.Normal;
    }
    private void ClearFiltered(){foreach(var image in filtered.Values)image.Dispose();filtered.Clear();}
    public void DrawSnow(Graphics g,CBoardBej2State board)
    {
        if(snow.Flakes.Count==0||board.PauseCount!=0)return;
        DrawSnow(g);
    }
    public void DrawMenuSnow(Graphics g)
    {if(MenuVisible)DrawSnow(g);}
    private void DrawSnow(Graphics g)
    {
        if(snow.Flakes.Count==0)return;
        var frame=app.DisplayRect;float scale=Math.Max(frame.mWidth/1024f,frame.mHeight/768f);
        float left=frame.mX+(frame.mWidth-1024*scale)*.5f,top=frame.mY+(frame.mHeight-768*scale)*.5f;
        g.PushState();g.SetDrawMode(0);g.SetColor(Color.White);
        try{foreach(var p in snow.Flakes)g.FillRect((int)(left+p.X*scale),(int)(top+p.Y*scale),Math.Max(1,(int)(2*scale)),Math.Max(1,(int)(2*scale)));}
        finally{g.PopState();}
    }
    public void Dispose(){EndFrame();ClearFiltered();starfield?.Dispose();oldGems?.Dispose();backdrops.Clear();}
}
