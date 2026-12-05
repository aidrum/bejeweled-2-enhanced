namespace Sexy;

public readonly record struct NativeTriangleDraw(NativePoint A,NativePoint B,NativePoint C,NativeColor Color,bool Additive);

public sealed partial class CBoardBej2State
{
    // Native static initializer 0x00008b3c, palette at 0x0033c420.
    private static readonly NativeColor[] LightningColors=
    [new(255,255,64),new(200,200,200),new(64,128,255),new(255,100,100),new(255,64,255),
     new(255,128,64),new(64,255,64),new(64,64,64),new(64,64,64),new(255,255,255),new(0,0,0)];

    // PC BeginPairSwap0x5a85bc retains the other hypercube's color as its
    // lightning target. DrawLightning0x5989c7 reads PC color9 at0x679860:
    // zero-initialized BSS beyond the eight colors set by0x627e5a. Mobile
    // color10 is that PC hypercube; preserve its zero RGB instead of throwing
    // on the managed palette boundary. Targeting and damage are unchanged.

    // Complete original 0x0006176c. Each of seven strip segments has two
    // palette-colored outer triangles and two inset white triangles.
    public IReadOnlyList<NativeTriangleDraw> BuildLightningDraws()
    {
        var result=new List<NativeTriangleDraw>(LightningBolts.Count*28);
        foreach(float[] bolt in LightningBolts)
        {
            float fade=Math.Min((1f-bolt[32])*8f,1f);
            NativeColor source=LightningColors[HyperTargetColor];
            NativeColor outer=new((int)(source.R*fade),(int)(source.G*fade),(int)(source.B*fade));
            int brightness=(int)((double)fade*255.0);NativeColor inner=new(brightness,brightness,brightness);
            for(int segment=0;segment<7;segment++)
            {
                int at=segment*4;
                float ax=bolt[at],ay=bolt[at+1],bx=bolt[at+2],by=bolt[at+3],
                    cx=bolt[at+4],cy=bolt[at+5],dx=bolt[at+6],dy=bolt[at+7];
                Triangle(ax,ay,dx,dy,cx,cy,outer);Triangle(ax,ay,bx,by,dx,dy,outer);
                float qx=ax*.3f+bx*.7f,qy=ay*.3f+by*.7f,
                    rx=dx*.3f+cx*.7f,ry=dy*.3f+cy*.7f,
                    sx=cx*.3f+dx*.7f,sy=cy*.3f+dy*.7f;
                Triangle(qx,qy,rx,ry,sx,sy,inner);
                Triangle(qx,qy,bx*.3f+ax*.7f,by*.3f+ay*.7f,rx,ry,inner);
            }
        }
        return result;
        void Triangle(float ax,float ay,float bx,float by,float cx,float cy,NativeColor color)=>
            result.Add(new(new((int)ax,(int)ay),new((int)bx,(int)by),new((int)cx,(int)cy),color,true));
    }
}
