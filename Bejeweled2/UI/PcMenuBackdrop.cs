using Microsoft.Xna.Framework;
using System.Text.Json;

namespace Sexy;

// PC hardware FancyBackdrop0x5b9983/0x5b95ff. The1024x768 composition is
// covered against the right edge, preserving the rising planet in portrait.
public sealed class PcMenuBackdrop:IDisposable
{
    private readonly Bejeweled2App app;
    private readonly Image atlas;
    private MemoryImage? nauseaBackdrop;
    private readonly Dictionary<string,TRect> regions=[];
    private readonly MTRand random=new(unchecked((uint)Environment.TickCount));
    public PcMenuBackdropState State {get;}=new();
    public PcMenuBackdrop(Bejeweled2App app)
    {
        this.app=app;atlas=app.GetImage("images/PcMenu",true)??throw new IOException("Missing PC menu spritesheet; run tools/prepare-pc-menu.ps1.");
        using var data=JsonDocument.Parse(ContentFS.ReadAllBytes("images/PcMenu.json"));
        foreach(var p in data.RootElement.EnumerateObject()){var a=p.Value;regions.Add(p.Name,new(a[0].GetInt32(),a[1].GetInt32(),a[2].GetInt32(),a[3].GetInt32()));}
    }
    public void Update(bool prepareNausea=false)
    {
        State.Update(()=>unchecked((int)(random.Next()&0x7fffffff)));
        if(!prepareNausea)return;
        // Compose the animated menu before applying the PC strip effect.
        // Capture outside Draw, with the same right-aligned window framing.
        var bounds=app.DisplayRect;float scale=Math.Min(1024f/bounds.mWidth,1024f/bounds.mHeight);
        int width=Math.Max(1,(int)Math.Round(bounds.mWidth*scale)),height=Math.Max(1,(int)Math.Round(bounds.mHeight*scale));
        if(nauseaBackdrop is null||nauseaBackdrop.mWidth!=width||nauseaBackdrop.mHeight!=height)
        {nauseaBackdrop?.Dispose();nauseaBackdrop=new();nauseaBackdrop.Create(width,height);}
        bool begun=Graphics.IsSpriteBatchBegun();var target=Graphics.GetNew(nauseaBackdrop);
        try{target.Clear(Color.Transparent);DrawScene(target,new(0,0,width,height),1);}
        finally{target.EndOffscreen(begun);}
    }
    public void Draw(Graphics g,float opacity=1)
    {
        if(app.SecretCodes.State.Nausea&&nauseaBackdrop is not null){app.Viewport.DrawBackground(g,nauseaBackdrop);return;}
        DrawScene(g,app.Viewport.ClipBounds,opacity);
    }
    private void DrawScene(Graphics g,TRect bounds,float opacity)
    {
        float scale=Math.Max(bounds.mWidth/1024f,bounds.mHeight/768f);
        float x=bounds.mX+bounds.mWidth-1024*scale,y=bounds.mY+(bounds.mHeight-768*scale)*.5f;
        var transform=new XnaTransform2D(Matrix.CreateScale(scale,scale,1)*Matrix.CreateTranslation(x,y,0));
        g.PushState();Graphics.PushTransform(ref transform,true);
        try
        {
            Layer("sky",0,0);
            int scroll=(int)State.StarScroll;
            var stars=regions["stars"];stars.mY+=scroll;stars.mHeight-=scroll;
            Layer("stars",0,scroll+.5f-State.StarScroll,true,stars);
            Layer("stars",0,600.5f-State.StarScroll,true);
            if(State.Sparkle){var r=regions["sparkles"];r.mX+=State.SparkleFrame*20;r.mWidth=20;Layer("sparkles",State.SparkleX,State.SparkleY-State.StarScroll,true,r);}
            Layer("planet",840,450-State.PlanetRise);
            Layer("fogBack",(int)State.FogBack,420);Layer("fogBack",(int)State.FogBack-1024,420);
            Layer("mountains",0,520);
            Layer("fogFront",(int)State.FogFront,483);Layer("fogFront",(int)State.FogFront-1024,483);
        }
        finally{Graphics.PopTransform();g.PopState();}
        void Layer(string key,float px,float py,bool additive=false,TRect? source=null)
        {
            var r=source??regions[key];var matrix=new SexyMatrix3();matrix.m00=matrix.m11=matrix.m22=1;
            g.SetDrawMode(additive?1:0);g.SetColorizeImages(true);g.SetColor(new Color(255,255,255,(int)(Math.Clamp(opacity,0,1)*255)));
            g.DrawImageMatrix(atlas,matrix,r,px+r.mWidth*.5f,py+r.mHeight*.5f);
        }
    }
    public void Dispose(){atlas.Dispose();nauseaBackdrop?.Dispose();}
}
