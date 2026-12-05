using Microsoft.Xna.Framework;
using System.Text.Json;

namespace Sexy;

// PC StarField::Draw0x5d9096: three opaque nebula tiles, then native1px
// grayscale stars. The map adapts the1024x768 scene to cover the full display.
public sealed class PcStarfieldBackdrop:IDisposable
{
    private readonly Image atlas;
    private readonly TRect nebula,star;
    private int scrollTicks;
    private readonly int updateDivisor;
    private readonly Bejeweled2App app;
    private readonly Image? networkDigits;
    public PcStarfieldState State {get;}
    public PcStarfieldBackdrop(Bejeweled2App app,int updateDivisor=4,bool network=false)
    {
        this.updateDivisor=updateDivisor;
        this.app=app;
        if(network)networkDigits=app.GetImage("images/SecretCodes",true)??throw new IOException("Missing SecretCodes spritesheet.");
        atlas=app.GetImage("images/Starfield",true)??throw new IOException("Missing Starfield spritesheet; run tools/prepare-starfield-sprites.ps1.");
        using var data=JsonDocument.Parse(ContentFS.ReadAllBytes("images/Starfield.json"));
        TRect Region(string name){var r=data.RootElement.GetProperty(name);return new(r[0].GetInt32(),r[1].GetInt32(),r[2].GetInt32(),r[3].GetInt32());}
        nebula=Region("nebula");star=Region("star");
        // Cosmetic streams reproduce the PC generators without consuming
        // the live puzzle/global RNG or entering a save payload.
        uint seed=unchecked((uint)Environment.TickCount);var random=new MTRand(seed);var crt=new PcCrtRandom(seed);
        State=new(()=>unchecked((int)random.Next()),crt.Next,network?100:PcStarfieldState.NativeCount,network);
    }
    public void Update()
    {
        // User-requested map presentation: quarter-speed star/nebula drift.
        // Keep the translated PC simulation and other map animations intact.
        if(++scrollTicks==updateDivisor){scrollTicks=0;State.Update();}
    }
    public void Draw(Graphics g,int width,int height)
    {
        float scale=Math.Max(width/(float)PcStarfieldState.Width,height/(float)PcStarfieldState.Height);
        float x=(width-PcStarfieldState.Width*scale)*.5f,y=(height-PcStarfieldState.Height*scale)*.5f;
        Matrix transform=Matrix.CreateTranslation(-g.mTransX,-g.mTransY,0)*Matrix.CreateScale(scale,scale,1)*
            Matrix.CreateTranslation(g.mTransX+x,g.mTransY+y,0);
        OriginalGalaxyMap.DrawTransformed(g,transform,()=>
        {
            g.SetDrawMode(0);g.SetColorizeImages(true);g.SetColor(Color.White);
            if(State.Network)
            {
                g.SetColor(Color.Black);g.FillRect(0,0,1024,768);
                string[] streams=["101","0010","0101","1101","01101","110010","01001101","11100101011"];
                foreach(var point in State.Stars)
                {
                    int shade=(int)(point.Color&255);g.SetColor(new Color(shade,shade,shade,point.Pulse>0&&point.Pulse<=.5f?128:255));
                    int y=(int)point.Y;
                    foreach(char digit in streams[point.TextIndex])
                    {bool one=digit=='1';g.DrawImage(networkDigits!,new TRect((int)point.X+(one?-1:-5),y-20,one?14:20,29),new TRect(one?21:0,84,one?14:20,29));y+=20;}
                }
                return;
            }
            int offset=State.NebulaOffset(nebula.mWidth);
            for(int i=-1;i<=1;i++)g.DrawImage(atlas,new TRect(offset+i*nebula.mWidth,0,nebula.mWidth,nebula.mHeight),nebula);
            if(updateDivisor==1)for(int i=-1;i<=1;i++)app.SecretCodes.DrawNausea(g,atlas,new TRect(offset+i*nebula.mWidth,0,nebula.mWidth,nebula.mHeight),nebula,8);
            foreach(var point in State.Stars)
            {
                uint rgb=point.Color;g.SetColor(new Color((int)(rgb>>16&255),(int)(rgb>>8&255),(int)(rgb&255)));
                g.DrawImage(atlas,new TRect((int)point.X,(int)point.Y,1,1),star);
            }
        });
    }
    public void Dispose(){atlas.Dispose();networkDigits?.Dispose();}
}
